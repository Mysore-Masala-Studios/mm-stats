using System;
using System.Collections.Generic;

namespace StatAttributes
{
    public enum StatKind { Value, Resource }
    public enum StatOperation { Grant, Add, Relative, Multiply }
    public enum GrantRule { Sum, HighestPriority }

    public readonly struct StatDefinition
    {
        public readonly string Id;
        public readonly StatKind Kind;
        public readonly GrantRule Grants;
        public readonly double Minimum;
        public readonly double Maximum;

        public StatDefinition(string id, StatKind kind, GrantRule grants = GrantRule.Sum,
            double minimum = double.NegativeInfinity, double maximum = double.PositiveInfinity)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("A stat needs an ID.", nameof(id));
            if (!Enum.IsDefined(typeof(StatKind), kind))
                throw new ArgumentOutOfRangeException(nameof(kind));
            if (!Enum.IsDefined(typeof(GrantRule), grants))
                throw new ArgumentOutOfRangeException(nameof(grants));
            if (kind == StatKind.Resource)
                minimum = Math.Max(0, minimum);
            if (double.IsNaN(minimum) || double.IsNaN(maximum) || minimum > maximum ||
                double.IsPositiveInfinity(minimum) || double.IsNegativeInfinity(maximum))
                throw new ArgumentException($"Invalid bounds for {id}.");

            Id = id;
            Kind = kind;
            Grants = grants;
            Minimum = minimum;
            Maximum = maximum;
        }
    }

    public readonly struct StatEntry
    {
        public readonly string StatId;
        public readonly StatOperation Operation;
        public readonly double Amount;
        public readonly string RequiredTag;
        public readonly int Priority;

        public StatEntry(string statId, StatOperation operation, double amount,
            string requiredTag = null, int priority = 0)
        {
            StatId = statId;
            Operation = operation;
            Amount = amount;
            RequiredTag = requiredTag;
            Priority = priority;
        }
    }

    public readonly struct StatContribution
    {
        public readonly string Source;
        public readonly StatEntry Entry;

        public StatContribution(string source, StatEntry entry)
        {
            Source = source;
            Entry = entry;
        }
    }

    public sealed class StatSet
    {
        private readonly Dictionary<string, StatDefinition> definitions = new(StringComparer.Ordinal);
        private readonly Dictionary<string, StatEntry[]> sources = new(StringComparer.Ordinal);
        private readonly Dictionary<string, double> balances = new(StringComparer.Ordinal);

        public StatSet(IEnumerable<StatDefinition> catalog)
        {
            if (catalog == null)
                throw new ArgumentNullException(nameof(catalog));

            foreach (var definition in catalog)
            {
                if (string.IsNullOrWhiteSpace(definition.Id))
                    throw new ArgumentException("The catalog contains an uninitialized stat definition.", nameof(catalog));
                if (!definitions.TryAdd(definition.Id, definition))
                    throw new ArgumentException($"Duplicate stat ID '{definition.Id}'.", nameof(catalog));
            }
        }

        /// <summary>Validates and copies entries before adding or replacing the source.</summary>
        public void SetSource(string source, IEnumerable<StatEntry> entries)
        {
            if (string.IsNullOrWhiteSpace(source))
                throw new ArgumentException("A source needs an instance ID.", nameof(source));
            if (entries == null)
                throw new ArgumentNullException(nameof(entries));

            var snapshot = new List<StatEntry>();
            foreach (var entry in entries)
            {
                if (entry.StatId == null || !definitions.TryGetValue(entry.StatId, out var definition))
                    throw new ArgumentException($"Unknown stat ID '{entry.StatId}'.", nameof(entries));
                if (!IsFinite(entry.Amount) || !Enum.IsDefined(typeof(StatOperation), entry.Operation))
                    throw new ArgumentException($"Invalid contribution for '{entry.StatId}'.", nameof(entries));
                if (!string.IsNullOrEmpty(entry.RequiredTag) &&
                    (entry.Operation == StatOperation.Grant || definition.Kind == StatKind.Resource))
                    throw new ArgumentException("Grants and resource capacity entries apply in every context.", nameof(entries));
                snapshot.Add(entry);
            }

            sources[source] = snapshot.ToArray();
            RefreshResources();
        }

        public bool RemoveSource(string source)
        {
            if (!sources.Remove(source))
                return false;
            RefreshResources();
            return true;
        }

        /// <summary>
        /// Evaluates an active stat in the given context and appends its entries to the optional list on success.
        /// </summary>
        public bool TryRead(string statId, out double value, string tag = null,
            List<StatContribution> contributions = null)
        {
            value = default;
            if (statId == null || !definitions.TryGetValue(statId, out var definition))
                return false;

            double grantAmount = 0;
            double flatBonus = 0;
            double relativeBonus = 0;
            double multiplier = 1;
            var hasSummedGrant = false;
            var usePriorityGrants = definition.Grants == GrantRule.HighestPriority;
            StatContribution? preferredGrant = null;
            var contributionStart = contributions?.Count ?? 0;

            foreach (var source in sources)
            {
                foreach (var entry in source.Value)
                {
                    if (entry.StatId != statId ||
                        (!string.IsNullOrEmpty(entry.RequiredTag) && entry.RequiredTag != tag))
                        continue;

                    var contribution = new StatContribution(source.Key, entry);
                    if (usePriorityGrants && entry.Operation == StatOperation.Grant)
                    {
                        if (!preferredGrant.HasValue || HasGrantPriority(contribution, preferredGrant.Value))
                            preferredGrant = contribution;
                        continue;
                    }

                    contributions?.Add(contribution);
                    switch (entry.Operation)
                    {
                        case StatOperation.Grant:
                            hasSummedGrant = true;
                            grantAmount += entry.Amount;
                            break;
                        case StatOperation.Add:
                            flatBonus += entry.Amount;
                            break;
                        case StatOperation.Relative:
                            relativeBonus += entry.Amount;
                            break;
                        case StatOperation.Multiply:
                            multiplier *= entry.Amount;
                            break;
                    }
                }
            }

            if (preferredGrant.HasValue)
                grantAmount = preferredGrant.Value.Entry.Amount;

            var result = (grantAmount + flatBonus) * (1 + relativeBonus) * multiplier;
            if ((!hasSummedGrant && !preferredGrant.HasValue) || !IsFinite(result))
            {
                contributions?.RemoveRange(contributionStart, contributions.Count - contributionStart);
                return false;
            }

            if (preferredGrant.HasValue)
                contributions?.Insert(contributionStart, preferredGrant.Value);
            value = Math.Max(definition.Minimum, Math.Min(definition.Maximum, result));
            return true;
        }

        public bool TryGetResource(string statId, out double current, out double capacity)
        {
            current = capacity = default;
            if (statId == null || !balances.TryGetValue(statId, out var balance) ||
                !TryRead(statId, out capacity))
                return false;
            current = balance;
            return true;
        }

        public bool TrySpend(string statId, double amount)
        {
            if (!IsFinite(amount) || amount < 0 ||
                !TryGetResource(statId, out var current, out _) || amount > current)
                return false;

            balances[statId] = current - amount;
            return true;
        }

        public bool TryRestore(string statId, double amount)
        {
            if (!IsFinite(amount) || amount < 0 ||
                !TryGetResource(statId, out var current, out var capacity))
                return false;

            balances[statId] = Math.Min(capacity, current + amount);
            return true;
        }

        private void RefreshResources()
        {
            foreach (var definition in definitions.Values)
            {
                if (definition.Kind != StatKind.Resource || !TryRead(definition.Id, out var capacity))
                    continue;

                // A pool starts full on its first grant. Temporarily absent pools keep their balance.
                balances[definition.Id] = balances.TryGetValue(definition.Id, out var current)
                    ? Math.Min(current, capacity)
                    : capacity;
            }
        }

        private static bool HasGrantPriority(StatContribution candidate, StatContribution current)
        {
            if (candidate.Entry.Priority != current.Entry.Priority)
                return candidate.Entry.Priority > current.Entry.Priority;

            // Equal priorities prefer the ordinal source ID, then keep the first row of that source.
            return string.CompareOrdinal(candidate.Source, current.Source) < 0;
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
