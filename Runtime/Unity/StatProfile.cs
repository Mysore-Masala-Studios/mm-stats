using System;
using System.Collections.Generic;
using UnityEngine;

namespace StatAttributes.Unity
{
    [CreateAssetMenu(menuName = "Stats/Stat Profile")]
    public sealed class StatProfile : ScriptableObject
    {
        [Serializable]
        public sealed class Row
        {
            public bool enabled = true;
            public StatDefinitionAsset stat;
            public StatOperation operation;
            [Tooltip("Relative uses a fraction (0.25 = +25%). Multiply uses a factor (1.25 = ×1.25).")]
            public double amount;
            [Tooltip("Optional exact tag for value modifiers. Grants and resource capacities are always active.")]
            public string requiredTag;
            [Tooltip("Applies to Grant entries when the stat uses Highest Priority.")]
            public int priority;
        }

        public Row[] rows = Array.Empty<Row>();

        public IEnumerable<StatEntry> ActiveEntries()
        {
            if (rows == null)
                throw new InvalidOperationException($"The stat profile {name} has no rows array.");

            foreach (var row in rows)
            {
                if (row == null)
                    throw new InvalidOperationException($"The stat profile {name} contains a missing row.");
                if (!row.enabled)
                    continue;
                if (!row.stat)
                    throw new InvalidOperationException($"An enabled row on {name} has no stat definition.");
                yield return new StatEntry(row.stat.id, row.operation, row.amount, row.requiredTag, row.priority);
            }
        }
    }
}
