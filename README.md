# MM Stats for Unity

**By Mysore Masala Studios** · **v0.1.5 preview** · **MIT license**

A game keeps track of numbers. A character might have 10 attack, a sword might add 2 attack, and a crate might have 36 points of structural integrity. MM Stats helps the game remember where those numbers come from, work out the total, and change it when something happens. The same sword could grant mana if that is how you want your game to work.

This guide starts with a Unity setup you can do in the Inspector, then walks through the actual code that makes it work. You can follow the examples with a pencil. The package contains the C# framework, the Unity integration, and documentation. You build the objects and rules for your own game.

- [Install it and make your first stat](#1-install-it-and-make-your-first-stat)
- [Read your first C# example](#2-read-your-first-c-example)
- [Follow the stat code](#3-how-the-core-keeps-track-of-stats)
- [Work through the dice and damage formulas](#4-dice-and-damage)
- [Follow the Unity scripts and events](#5-how-unity-connects-to-the-core)
- [See what is in the package](#6-what-is-in-the-package)
- [Read the MIT license in plain language](#7-the-mit-license)
- [Credits](#8-credits)

If there’s something you’d change or a use case the system doesn’t handle well, feel free to open an issue. No pull request needed.

## 1. Install it and make your first stat

Open [MM Stats Releases on GitHub](https://github.com/Mysore-Masala-Studios/mm-stats/releases) and download `MM-Stats-v0.1.5.tgz` from the **v0.1.5** preview. In Unity, open **Window → Package Manager**, click **+**, choose **Install package from tarball…**, and select the file. Look for **MM Stats 0.1.5**. The preview targets **Unity 6000.6.9f1 on Windows**. If you have checked out the repository, you can instead use **Install package from disk…** and select `package.json`.

You can give a crate its own integrity pool in the Inspector. In the Project window, right-click and use **Create → Stats** for the first three steps.

1. Create a **Stat Definition** named Integrity. Set **Id** to `integrity` and **Kind** to **Resource**. Leave **Grant Rule** on **Sum** and leave both bound checkboxes unchecked.
2. Create a **Stat Catalog**. Put the Integrity definition into the **Definitions** list. The catalog tells the crate which stat IDs it can accept.
3. Create a **Stat Profile**. Add one enabled row, drag Integrity into **Stat**, choose **Grant**, and enter **36** for **Amount**.
4. Select the crate GameObject and add **Stat Holder**. Assign the catalog and the profile to **Catalog** and **Starting Profile**. On its first use, that holder starts with **36 out of 36** integrity.

The definition describes the kind of number. The catalog lists allowed stat names. The profile is a recipe for changing numbers. The holder keeps the crate's current numbers while the game runs. Two crates can share one definition and one profile, but each crate gets its own 36-point pool. The walkthrough below shows how to read and change the pool from code.

### Words this guide uses

| Word | Example |
| --- | --- |
| **Stat ID** | `integrity` or `jump.height`. This is the exact name code uses to look up a stat. |
| **Value** | A single number, such as a jump height of 3. |
| **Resource** | A current amount and a capacity. A crate could have 29.6 integrity left out of a capacity of 36. |
| **Source ID** | `base-crate`, `equipment.sword`, or `progression.level-2`. This is the name of the thing contributing the change. It can have several rows for different stats. |
| **Grant** | Gives the object a stat it can use and supplies a starting number. |
| **Modifier** | Adds to the number, adds a percentage adjustment, or multiplies it. A grant must be present for the stat to be available. |
| **Tag** | A label such as `charged`. A value modifier can require that exact label when code reads the stat. |

A stat ID answers “Which number?” A source ID answers “Where did this change come from?” That separation lets you take off a sword without removing the numbers from a level reward.

## 2. Read your first C# example

This is a complete small C# class you can save as `CrateExample.cs`. Put `CrateExample.Run();` inside a method in a script that already runs, such as a Unity component's `Start` method. The fixed die face makes the example repeatable.

```csharp
using System;
using StatAttributes;

public static class CrateExample
{
    public static double Run()
    {
        var crate = new StatSet(new[]
        {
            new StatDefinition("integrity", StatKind.Resource)
        });
        crate.SetSource("base-crate", new[]
        {
            new StatEntry("integrity", StatOperation.Grant, 36)
        });

        var die = new Die(20);
        var rule = new DamageRule(0.8, 0.4, 20);
        const int face = 20;
        var criticalFactor = die.IsHighestFace(face) ? 1.5 : 1.0;
        var damage = rule.Resolve(die, face, 12, 1, 10, criticalFactor);

        if (crate.TryGetResource("integrity", out var current, out _))
            crate.TrySpend("integrity", Math.Min(current, damage));

        crate.TryGetResource("integrity", out var remaining, out _);
        return remaining;
    }
}
```

1. `using` makes names from another group of code available. `System` gives us `Math`. `StatAttributes` gives us the framework types. A **class** groups related code. `public` makes it accessible to other code, and `static` lets you call `Run` without first building a `CrateExample` object. `double` is the kind of number the method returns, and it can hold decimals.
2. `new StatSet(…)` makes the crate's record. `new[] { … }` makes an array, which is a row of items. Here the array has one definition. `var` asks C# to work out the variable's type from what you put in it.
3. `SetSource` gives the array of stat entries a source ID, `base-crate`. The `Grant` entry supplies a capacity of 36 for integrity. This is the resource's first active grant, so its current amount starts at 36.
4. `new Die(20)` describes a 20-sided die. `new DamageRule(0.8, 0.4, 20)` sets the smallest damage factor, the width of the range, and a defense scale. `const int face = 20` fixes the die face to the whole number 20. The `? :` expression picks `1.5` if the face is the highest, or `1.0` otherwise.
5. `Resolve` calculates damage from an attack of 12, an action scale of 1, target defense of 10, and the chosen critical multiplier. These are inputs your game supplies. The result is **14.4**.
6. `TryGetResource` answers `true` if the resource is available. `out var current` gives the method a place to put the current amount. `out _` discards the capacity because this line only needs the amount left. `Math.Min(current, damage)` picks the smaller number, so the crate never spends more integrity than it has.
7. The last two lines read and return what is left. The example gives **36 − 14.4 = 21.6** integrity. In this example the resource is still available even if its balance reaches zero.

### A few symbols you will see in the real code

- `{}` groups instructions. `()` surrounds the inputs to a method. A semicolon ends many C# instructions. `//` starts a comment for the reader. `///` documents a type or method.
- `=` puts a value into a variable. `==` asks whether two values are equal. `!=` asks whether they differ. `+=` adds to a running total, and `*=` multiplies a running total.
- `if` runs instructions when a test is true. `else` handles the other case. `&&` means both tests must be true. The double pipe operator means either test can be true. `!` reverses a true-or-false value. In a few Unity lines, `!object` checks for a missing or destroyed Unity object.
- A **method** is a named set of instructions. `return` hands back its result or leaves the method early. `void` means a method returns no value. `bool` is either `true` or `false`. `null` means there is no object or text value there. `throw` reports a problem by raising an exception.
- A **namespace** groups related names. A `readonly struct` is a small value made of fields or properties that this code sets at construction. A `sealed class` cannot be used as a parent class for a new class. `private` limits access to the class that owns the code. Square brackets on lines such as `[SerializeField]` add instructions for tools such as Unity.
- `foreach` repeats instructions for every item in a group. `continue` skips to the next item. `switch` picks instructions based on a value. `case` is one choice and `break` leaves the switch when that choice finishes.

The snippets in the rest of the guide come from the repo. Some show one method or a few lines at a time so you can see why each part is there.

## 3. How the core keeps track of stats

Most of the work is in [StatSet.cs](Runtime/Core/StatSet.cs). The core is ordinary C#. It can create stat records and do the calculations by itself. The Unity scripts are the link between these records and the objects in your scene.

### StatDefinition tells the set what a stat means

```csharp
public enum StatKind { Value, Resource }
public enum StatOperation { Grant, Add, Relative, Multiply }
public enum GrantRule { Sum, HighestPriority }
```

An `enum` is a list of named choices. `StatKind` says what kind of number this is. `StatOperation` says what a change does to it. `GrantRule` says what to do when several sources grant the same stat. **Sum** adds their amounts. **HighestPriority** chooses one grant. The modifiers then work the same way in both cases.

```csharp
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
```

- The five fields store the name, kind, grant rule, and the two bounds. A **bound** is a floor or ceiling for the finished value.
- A method with the same name as the type is its **constructor**. These inputs say that grants default to `Sum` and the bounds default to “no floor” and “no ceiling.” The special infinity values are markers for those open ends.
- The first three checks reject a blank ID and numbers that do not match the named enum choices. `nameof(id)` gives the error the name of the input it is talking about. `typeof(StatKind)` tells `Enum.IsDefined` which list of choices to check.
- `Math.Max(0, minimum)` puts a resource's capacity floor at 0 or higher. A capacity of 0 is allowed. A normal `Value` can be negative unless its bounds say otherwise.
- `NaN` means “not a number.” The next check rejects that as a bound, a floor above the ceiling, a positive-infinity floor, or a negative-infinity ceiling after the resource adjustment. The dollar sign in `$"Invalid bounds for {id}."` lets the message show the actual ID.
- The last five assignments copy the checked settings into the definition. For example, `Id = id` stores the incoming `id` in the field called `Id`.

### StatEntry describes one instruction and StatContribution records its source

```csharp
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
```

`StatId` tells the entry which stat to touch. `Operation` tells it how. `Amount` could be 36 for a grant, −2 for an add, `0.25` for +25%, or `1.5` for a ×1.5 multiplier. `RequiredTag` defaults to no required label. `Priority` defaults to 0 and is used only when comparing grants for a stat that uses `HighestPriority`. This constructor simply stores the five inputs. The set checks whether the instruction is valid for this object when it receives the source.

```csharp
public readonly string Source;
public readonly StatEntry Entry;

public StatContribution(string source, StatEntry entry)
{
    Source = source;
    Entry = entry;
}
```

When the game asks why a number changed, each `StatContribution` can tell it both the entry and the source that supplied it. Think of it as a receipt line that says “sword added 2 attack.”

### StatSet keeps three dictionaries

```csharp
private readonly Dictionary<string, StatDefinition> definitions = new(StringComparer.Ordinal);
private readonly Dictionary<string, StatEntry[]> sources = new(StringComparer.Ordinal);
private readonly Dictionary<string, double> balances = new(StringComparer.Ordinal);
```

A **dictionary** is a set of labeled drawers. The part before the comma tells you what the label is made of. Here all labels are strings, which means text. The part after the comma tells you what goes inside.

| Dictionary | Drawer label | What is inside |
| --- | --- | --- |
| `definitions` | Stat ID such as `integrity` | The stat's kind, grant rule and bounds |
| `sources` | Source ID such as `equipment.sword` | The whole array of entries from that source |
| `balances` | Resource stat ID such as `integrity` | The last current amount of the resource |

`new(StringComparer.Ordinal)` makes each dictionary compare text exactly, including uppercase and lowercase. `mana` and `Mana` are different IDs. `readonly` keeps these fields pointing at their dictionaries. The set can still add and remove drawer contents.

```csharp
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
```

`IEnumerable` means a sequence the loop can read one item at a time. An empty catalog is allowed. A missing catalog, a default definition that never received an ID, or two definitions with the same exact ID cause an error. `TryAdd` answers false if that drawer label is already taken. This constructor creates one state record, so two sets built with the same catalog still have separate sources and balances.

### SetSource and RemoveSource handle the life of a source

```csharp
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
```

1. The two opening checks ask for a real source name and a sequence to read. An empty sequence can replace an existing source with zero entries.
2. The loop checks each entry. The stat ID must exist in the catalog, the amount must be finite, and the operation must be one of the four named choices. `IsFinite` returns true when a number is neither `NaN` nor either infinity.
3. A nonempty tag is allowed only on a modifier to a `Value`. Grants are counted regardless of the query's tag, and the capacity of a resource is shared across contexts.
4. Each checked entry goes into `snapshot`, a fresh list. `sources[source] = snapshot.ToArray()` copies the snapshot into that source's drawer after **every** entry passed. If a row is invalid, the source already stored under that ID stays as it was. Edits to the original list or Unity profile afterwards take effect when the source is applied again.
5. Writing the same source ID replaces its whole previous array. Writing a different source ID gives it a separate drawer. `RefreshResources()` checks the resource capacities after the change.

```csharp
public bool RemoveSource(string source)
{
    if (!sources.Remove(source))
        return false;
    RefreshResources();
    return true;
}
```

`Remove` returns false if the source ID is absent. On success, the set checks its resources again and returns true. Repeating a removal with the same ID is safe and returns false the second time. Supply a non-null source ID. It is the key for the dictionary.

### TryRead builds a stat value one piece at a time

The method accepts a stat ID, an output location for the value, an optional tag, and an optional list for contribution receipts.

```csharp
public bool TryRead(string statId, out double value, string tag = null,
    List<StatContribution> contributions = null)
```

The first two inputs are required. The last two default to `null`, so you can ask `stats.TryRead("attack", out var attack)` for an ordinary read. Pass a tag such as `"charged"` to include matching tagged modifiers. Pass a `List<StatContribution>` if you want the receipt lines as well.

```csharp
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
```

- `default` is 0 for a `double`. No known stat ID means the method returns false with that fallback, so always check the true-or-false answer. A real stat can also have a value of 0.
- The addition totals start at 0. The multiplier starts at 1 because multiplying by 1 leaves a number as it is. `hasSummedGrant` records whether the sum received a grant at all. That matters when a valid grant itself is 0.
- The question mark on `StatContribution?` lets `preferredGrant` start empty. It will contain the best grant found so far in **Highest Priority** mode.
- `contributions?.Count ?? 0` reads the starting length if a list was supplied. The code uses that length to leave earlier receipt lines alone.

```csharp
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
```

1. The outside loop opens every source drawer. The inside loop reads each entry in its array. The `if` skips entries for another stat and entries that require a tag different from the one requested. Without a tag, the query still sees unconditional entries. An exact `charged` query sees both unconditional entries and entries labeled `charged`.
2. `source.Key` is the source ID, so the method can record it with the entry. In **Highest Priority** mode, a grant reaches the special branch. The method keeps it if there is no winner yet or if it beats the current winner, then moves to the next entry.
3. Other entries go into the optional receipt list. The `switch` adds grants, flat additions and relative percentages into their own totals. It multiplies the factors together. `GrantRule.HighestPriority` changes which grant supplies the base. It still lets every eligible modifier contribute.

```csharp
private static bool HasGrantPriority(StatContribution candidate, StatContribution current)
{
    if (candidate.Entry.Priority != current.Entry.Priority)
        return candidate.Entry.Priority > current.Entry.Priority;

    // Equal priorities prefer the ordinal source ID, then keep the first row of that source.
    return string.CompareOrdinal(candidate.Source, current.Source) < 0;
}
```

Priority 8 beats priority 3. If they tie, the source ID that sorts earlier using the exact string comparison wins. For example, `gear.a` beats `gear.b` at the same priority. If both entries are from `gear.a` and have the same priority, the comparison returns 0, so the first row stays the winner.

```csharp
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
```

- If the query picked a winning grant, its amount becomes the base.
- The formula is **(grant + sum of Add) × (1 + sum of Relative) × product of Multiply**. A **sum** is everything added together. A **product** is everything multiplied together. Additions may be negative. So can relative modifiers and multipliers, subject to the stat's final bounds.
- A modifier alone cannot make a stat available. With no grant or an unrepresentable result such as infinity, the method removes the receipt lines it added during this query and returns false.
- If this is a successful priority query, the winning grant goes at the start of the receipt lines for this read. The other matching grant amounts are not part of the result.
- Last, `Math.Min` enforces the ceiling and `Math.Max` enforces the floor. The method stores the final number in `value` and returns true. Stat values are not rounded by this calculation.

#### Work the stat formula by hand

Say the base grant for attack is **12**, two bonuses add **3** and **1**, two relative bonuses are **+20%** and **+5%**, and two multiplier factors are **1.5** and **0.5**.

```text
Grant and flat additions   = 12 + 3 + 1             = 16
Relative factor            = 1 + 0.20 + 0.05        = 1.25
Multiply factors           = 1.5 × 0.5              = 0.75
Result before any limits   = 16 × 1.25 × 0.75        = 15
With a maximum of 14       = 14
```

Suppose the **+5%** requires `charged`. Without that tag, leave the `0.05` out of the relative factor. Reading the stat with `charged` includes it. Checking a different tag changes what this read sees. It does not replace the source or delete the modifier.

### Resource methods keep spendable amounts separate from capacity

For a resource, `TryRead` gives the capacity. `TryGetResource` gives both the current amount and capacity.

```csharp
public bool TryGetResource(string statId, out double current, out double capacity)
{
    current = capacity = default;
    if (statId == null || !balances.TryGetValue(statId, out var balance) ||
        !TryRead(statId, out capacity))
        return false;
    current = balance;
    return true;
}
```

The method starts both outputs at zero. It checks whether the resource has a recorded balance and an active, valid capacity. A resource whose grant disappeared might still have a remembered balance, but `TryRead` returns false until a grant is active again. With both checks passed, `capacity` was filled in by `TryRead` and `current` receives the saved balance.

```csharp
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
```

- **Spend** checks for a finite, nonnegative amount, an available resource and enough in the pool. A failed check changes nothing. A successful spend uses **current − amount**.
- **Restore** checks for a finite, nonnegative amount and an available resource. It uses **the smaller of capacity and (current + amount)**. It returns true even when the resource was already full. Spending or restoring 0 is allowed on an available resource.

```csharp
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
```

```csharp
private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
```

- `definitions.Values` visits each definition without asking for its drawer label. The loop skips normal values and resources that cannot currently be read. The skipped resources keep any stored balance.
- The `? :` picks the old balance capped at the new capacity, or the full capacity when this resource had no recorded balance yet. Raising capacity alone keeps the current amount. Lowering it can reduce the current amount. Temporarily losing the last grant hides the resource until a grant comes back.
- `=>` is a short way to say “return the result of the expression.” The `IsFinite` check refuses both infinities and `NaN`.

For example, a crate first gets **36 / 36** integrity. It spends 7 and has **29 / 36**. A debuff drops the capacity to 20, giving **20 / 20**. Removing the debuff restores the capacity to 36, giving **20 / 36**. If the last grant disappears and later comes back with room for 36, the crate is still at **20 / 36**. `TryRestore("integrity", 100)` then fills it to **36 / 36**.


## 4. Dice and damage

The framework can tell you what a die face means and calculate damage from it. Set up a damage rule in C# or use the [Unity Damage Rule asset](#damageruleasset-sets-up-damage-in-the-inspector) to configure its critical policy, spread and precision in the Inspector. Your game decides when to roll and where to apply the result.

### Die rolls and describes a face

[Die.cs](Runtime/Core/Die.cs) has one piece of state, the number of sides. A 6-sided die can return the face numbers 1 through 6. The constructor asks for at least two sides.

```csharp
public int Sides { get; }

public Die(int sides)
{
    if (sides < 2)
        throw new ArgumentOutOfRangeException(nameof(sides), "A die needs at least two faces.");
    Sides = sides;
}

public int Roll(Random random)
{
    if (Sides < 2)
        throw new InvalidOperationException("Initialize the die first.");
    if (random == null)
        throw new ArgumentNullException(nameof(random));
    return random.Next(Sides) + 1;
}
```

- `{ get; }` lets other code read `Sides`. The constructor fills it in once. A default `Die` starts with 0 sides, which explains why `Roll` also checks that the die was initialized.
- `Roll` expects the caller to supply a `System.Random` object. `random.Next(6)` picks a number from 0 through 5. Adding 1 moves those answers to 1 through 6. With the normal random generator, the six intended faces are equally likely.
- Keep the generator if you are making more rolls. For a test or a repeatable example, you can pass a known face to the methods below.

To roll in your own method, make a generator and pass it to the die. Reuse the same `random` variable for the next roll.

```csharp
var die = new Die(6);
var random = new System.Random();
int face = die.Roll(random);
```

```csharp
public bool IsHighestFace(int face)
{
    ValidateFace(face);
    return face == Sides;
}

public double NormalizeFace(int face)
{
    ValidateFace(face);
    return (face - 1.0) / (Sides - 1.0);
}

private void ValidateFace(int face)
{
    if (Sides < 2)
        throw new InvalidOperationException("Initialize the die first.");
    if (face < 1 || face > Sides)
        throw new ArgumentOutOfRangeException(nameof(face), "The face must belong to this die.");
}
```

- Both methods start by checking that the die was initialized and that the given face is from 1 through `Sides`. A d6 rejects face 0 and face 7.
- `IsHighestFace` answers whether the face equals the number of sides. A game can use that as its critical-hit check. If it does, exactly one face is a critical, so a fair d20 has a **1 in 20**, or **5%**, chance.
- `NormalizeFace` turns the face into a decimal position between 0 and 1. Subtracting 1 from both the face and the number of sides counts the steps from the lowest face. The `1.0` values make this decimal division, so the method can return a fraction.

```text
Position = (face − 1) ÷ (sides − 1)

On a d6, face 1 gives 0 ÷ 5 = 0.0
          face 3 gives 2 ÷ 5 = 0.4
          face 6 gives 5 ÷ 5 = 1.0
```

### DamageRule stores the settings for damage

[DamageRule.cs](Runtime/Core/DamageRule.cs) uses the die's position to pick a factor along a range. The **minimum spread** is the first factor. The **spread width** is how much bigger the last factor is. For `new DamageRule(0.8, 0.4, 20)`, the range goes from **0.8×** to **1.2×**, the **defense scale** is **20**, and the result is rounded to **two decimal places**.

```csharp
public double MinimumSpread { get; }
public double SpreadWidth { get; }
public double DefenseScale { get; }
public int DecimalPlaces { get; }

public DamageRule(double minimumSpread, double spreadWidth, double defenseScale)
    : this(minimumSpread, spreadWidth, defenseScale, 2)
{
}

public DamageRule(double minimumSpread, double spreadWidth, double defenseScale, int decimalPlaces)
{
    RequireNonnegativeFinite(minimumSpread, nameof(minimumSpread));
    RequireNonnegativeFinite(spreadWidth, nameof(spreadWidth));
    RequireNonnegativeFinite(defenseScale, nameof(defenseScale));
    if (double.IsInfinity(minimumSpread + spreadWidth))
        throw new ArgumentOutOfRangeException(nameof(spreadWidth), "The maximum spread must be finite.");
    if (defenseScale == 0)
        throw new ArgumentOutOfRangeException(nameof(defenseScale), "The defense scale must be positive.");
    if (decimalPlaces < 0 || decimalPlaces > 15)
        throw new ArgumentOutOfRangeException(nameof(decimalPlaces), "Choose between 0 and 15 decimal places.");

    MinimumSpread = minimumSpread;
    SpreadWidth = spreadWidth;
    DefenseScale = defenseScale;
    DecimalPlaces = decimalPlaces;
}
```

The three-argument constructor passes 2 to the four-argument constructor. To use whole numbers, pass `decimalPlaces: 0`. The rule accepts 0 through 15 decimal places. The spread must start at a finite number at least 0, with a finite nonnegative width and a finite upper endpoint. The defense scale must be finite and greater than 0, so the denominator is positive even when defense is 0.

### Resolve turns an attack into damage

```csharp
public double Resolve(Die die, int face, double attack, double actionScale, double defense,
    double criticalMultiplier = 1)
{
    if (DefenseScale == 0)
        throw new InvalidOperationException("Initialize the damage rule first.");
    RequireNonnegativeFinite(attack, nameof(attack));
    RequireNonnegativeFinite(actionScale, nameof(actionScale));
    RequireNonnegativeFinite(defense, nameof(defense));
    RequireNonnegativeFinite(criticalMultiplier, nameof(criticalMultiplier));

    var spread = MinimumSpread + SpreadWidth * die.NormalizeFace(face);
    var scaledAttack = attack * actionScale * spread * criticalMultiplier;
    var defenseTotal = DefenseScale + defense;

    // Keep this evaluation order to preserve results near rounding boundaries.
    var damage = scaledAttack * DefenseScale / defenseTotal;
    if (double.IsInfinity(defenseTotal) || double.IsNaN(damage) || double.IsInfinity(damage))
        throw new ArithmeticException("The damage calculation exceeded the supported numeric range.");

    return Math.Round(damage, DecimalPlaces, MidpointRounding.ToEven);
}

private static void RequireNonnegativeFinite(double value, string name)
{
    if (value < 0 || double.IsNaN(value) || double.IsInfinity(value))
        throw new ArgumentOutOfRangeException(name, "The value must be finite and nonnegative.");
}
```

1. A default, uninitialized rule has a defense scale of 0. The first `if` stops that case. The helper checks the four amounts so negative numbers, infinities and `NaN` cannot reach the formula. `die.NormalizeFace(face)` checks the die and face.
2. `spread` picks a spot evenly along the damage-factor range. At the lowest face the position is 0, so the factor is the minimum. At the highest face the position is 1, so the factor is the minimum plus the width.
3. `scaledAttack` multiplies the attack by the action scale, spread and critical multiplier. A normal hit can use the default critical multiplier of 1. The game supplies a different factor if it chooses. The function does not roll a die or decide whether the hit is critical.
4. `defenseTotal` is the defense scale plus the target's defense. The next line multiplies by the scale and divides by that total. That makes more defense reduce the damage. If defense is 0, the defense factor is 1. If defense equals the scale, the factor is ½. Defense above the scale reduces the factor below ½.
5. If the total or calculation becomes too large for a finite number, the method reports an `ArithmeticException`. The code uses the original multiplication and division order because changing it can affect which way a value near a rounding boundary rounds.
6. `Math.Round(damage, DecimalPlaces, MidpointRounding.ToEven)` rounds the final result to the configured precision. At an exact halfway point, it picks the result whose last kept digit is even. With two decimal places, **1.125 → 1.12** and **1.375 → 1.38**. C# stores `double` numbers in binary, so what looks halfway as decimal text can be a tiny bit above or below halfway internally.

#### Work the damage formula by hand

```text
Position        = (face − 1) ÷ (sides − 1)
Spread          = minimum spread + spread width × position
Scaled attack   = attack × action scale × spread × critical multiplier
Damage          = scaled attack × defense scale ÷ (defense scale + defense)
Result          = damage rounded to the chosen decimal places, midpoint to even
```

Use attack **12**, action scale **1**, the **0.8 to 1.2** spread, defense scale **20**, and target defense **10**. For this example, face 20 is a critical and multiplies the damage by **1.5**.

| Picked face | Position | Spread | Scaled attack | Damage after defense |
| --- | --- | --- | --- | --- |
| 1 on a d20 | (1 − 1) ÷ 19 = 0 | 0.8 + 0.4 × 0 = 0.8 | 12 × 1 × 0.8 × 1 = 9.6 | 9.6 × 20 ÷ 30 = **6.4** |
| 20 on a d20 | (20 − 1) ÷ 19 = 1 | 0.8 + 0.4 × 1 = 1.2 | 12 × 1 × 1.2 × 1.5 = 21.6 | 21.6 × 20 ÷ 30 = **14.4** |

If the crate has only 5 integrity left, the game can spend the smaller of 5 and 14.4. The example in [section 2](#2-read-your-first-c-example) uses `Math.Min` and `TrySpend` to do that. Nothing in `DamageRule` changes a resource on its own.

## 5. How Unity connects to the core

Unity can show buttons and fields for writing down the same data you saw in the C# example. A **GameObject** is something in the scene. A **component** is a piece you attach to a GameObject. A **ScriptableObject** is reusable data you can save as an asset. In this package the definitions, catalog, profile, source event and damage rule are assets. A Stat Holder is a component. Each holder keeps the living stat record for its own object.

### StatDefinitionAsset turns Inspector fields into a StatDefinition

[StatDefinitionAsset.cs](Runtime/Unity/StatDefinitionAsset.cs) supplies the first item in **Create → Stats**.

```csharp
[CreateAssetMenu(menuName = "Stats/Stat Definition")]
public sealed class StatDefinitionAsset : ScriptableObject
{
    [Tooltip("Stable ID used by code. Keep it unique within the catalog.")]
    public string id;
    public StatKind kind;
    public GrantRule grantRule;
    public bool useMinimum;
    public double minimum;
    public bool useMaximum;
    public double maximum;

    public StatDefinition ToDefinition() => new(id, kind, grantRule,
        useMinimum ? minimum : double.NegativeInfinity,
        useMaximum ? maximum : double.PositiveInfinity);
}
```

- `[CreateAssetMenu]` tells Unity where it can create the asset. The colon in `: ScriptableObject` means this class is a kind of `ScriptableObject`. `[Tooltip]` adds help text to a field in the Inspector.
- `id`, `kind` and `grantRule` are the fields passed straight to the core definition. The two Boolean fields are the bound checkboxes. Each number field stores a chosen floor or ceiling.
- `ToDefinition` calls the same core constructor from [section 3](#3-how-the-core-keeps-track-of-stats). For each bound it picks the number you entered if the checkbox is on, or the open-ended marker if it is off. The core validates those values in both cases.

### StatCatalog makes a fresh set

[StatCatalog.cs](Runtime/Unity/StatCatalog.cs) holds allowed definitions and builds them into a new `StatSet`.

```csharp
public StatDefinitionAsset[] definitions = Array.Empty<StatDefinitionAsset>();

public StatSet CreateStatSet()
{
    if (definitions == null)
        throw new InvalidOperationException($"The stat catalog {name} has no definitions array.");

    var catalog = new List<StatDefinition>(definitions.Length);
    foreach (var definition in definitions)
    {
        if (!definition)
            throw new InvalidOperationException($"The stat catalog {name} contains a missing definition.");
        catalog.Add(definition.ToDefinition());
    }
    return new StatSet(catalog);
}
```

- The array starts empty and can have entries added in the Inspector. An empty array is a real list of zero items. A missing array triggers the first error.
- `new List<StatDefinition>(definitions.Length)` reserves room for the converted entries. The loop checks that each Unity asset exists, and `ToDefinition` creates the core version for it. A blank slot in the asset array triggers a named error.
- `return new StatSet(catalog)` makes the state record and checks the IDs for duplicates. Calling `CreateStatSet` again makes another record with its own empty source and balance dictionaries.

### StatProfile lists the instructions from a source

[StatProfile.cs](Runtime/Unity/StatProfile.cs) shows reusable instructions as rows in the Inspector. One profile could be the starting stats of a crate. Another could be the bonuses from a sword.

```csharp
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
```

1. `[Serializable]` lets Unity store each row's data with the asset and display it in the Inspector. Rows start enabled. Each row points to a stat and supplies the operation, amount, optional tag and optional grant priority.
2. `ActiveEntries` is ready to hand you one core entry at a time. A missing rows array or a null row is an error. The method skips a disabled row, so it can have an empty stat field. An enabled row must point to a definition.
3. `yield return` hands back the converted entry so the caller can read it. The next time the caller asks for an entry, the loop continues. The conversion takes the stat asset's **ID** and copies the rest of the row's settings.
4. `StatSet.SetSource` finishes checking the entries against the recipient's catalog and stores the snapshot. Editing a profile asset afterwards changes what it will send the next time it is applied.

### StatHolder gives a GameObject its own state

[StatHolder.cs](Runtime/Unity/StatHolder.cs) puts the core's `StatSet` on one object. The **Disallow Multiple Component** attribute allows one of these holders on a GameObject.

```csharp
[SerializeField] private StatCatalog catalog;
[SerializeField] private StatProfile startingProfile;
private StatSet stats;

public StatSet Stats => stats ??= CreateStats();

public void SetProfile(string sourceId, StatProfile profile)
{
    if (profile)
        Stats.SetSource(sourceId, profile.ActiveEntries());
    else
        Stats.RemoveSource(sourceId);
}
```

- `[SerializeField]` lets Unity save and show the two private asset references. The `stats` field holds the live record.
- `stats ??= CreateStats()` means “if `stats` is missing, create it and remember it.” The first request for `Stats` builds the record. Later requests use that same record.
- `SetProfile` uses `Stats.SetSource` when it receives a profile. It uses `Stats.RemoveSource` for the given ID when the profile reference is empty. Reusing the same ID replaces those instructions.

```csharp
public void ResetStats() => stats = CreateStats();

private StatSet CreateStats()
{
    if (!catalog)
        throw new InvalidOperationException($"Assign a stat catalog on {name}.");
    var result = catalog.CreateStatSet();
    if (startingProfile)
        result.SetSource("Base profile", startingProfile.ActiveEntries());
    return result;
}
```

`CreateStats` needs a catalog. Its starting profile is optional. If there is one, the code applies it under the exact source ID `Base profile`. Pick other source IDs for gear and rewards so they stay in their own drawers. `ResetStats` replaces the live record with a new one from the current catalog and starting profile. Previously applied sources and spent amounts belong to the old record. If you are loading game progress, reapply the saved sources to the new record.

### StatSourceEvent describes a message that a holder can receive

[StatSourceEvent.cs](Runtime/Unity/StatSourceEvent.cs) adds **Create → Stats → Stat Source Event**. This asset is a reusable description of a change. Your game picks a receiver and decides when to send it.

```csharp
public enum SourceAction { ApplyProfile, RemoveSource }

[Tooltip("Apply replaces the profile under this ID. Remove uses the same ID.")]
public string sourceId;
public SourceAction action;
[Tooltip("The profile to apply. Remove Source uses only the source ID.")]
public StatProfile profile;
```

The enum offers two actions. `sourceId` names the drawer to write or remove. `profile` is the bundle of instructions when the action is **Apply Profile**. These three fields contain the message data, so the same message can be sent to different holders.

```csharp
public void ReceiveStatSourceEvent(StatSourceEvent sourceEvent)
{
    if (!sourceEvent)
        throw new ArgumentNullException(nameof(sourceEvent));
    if (string.IsNullOrWhiteSpace(sourceEvent.sourceId))
        throw new ArgumentException($"The stat source event {sourceEvent.name} needs a source ID.", nameof(sourceEvent));

    switch (sourceEvent.action)
    {
        case StatSourceEvent.SourceAction.ApplyProfile:
            if (!sourceEvent.profile)
                throw new ArgumentException($"Assign a profile to the stat source event {sourceEvent.name}.", nameof(sourceEvent));
            SetProfile(sourceEvent.sourceId, sourceEvent.profile);
            break;
        case StatSourceEvent.SourceAction.RemoveSource:
            SetProfile(sourceEvent.sourceId, null);
            break;
        default:
            throw new ArgumentException($"The stat source event {sourceEvent.name} has an invalid action.", nameof(sourceEvent));
    }
}
```

- The first two checks reject a missing message or a blank source ID. The message's Unity asset name shows up in the error where one is available.
- The first `case` checks that the profile exists before applying it. This catches a setup mistake before replacing a source. The second `case` uses `SetProfile` with `null` to remove the source. It only needs the matching ID.
- The `default` branch rejects a value outside the two named actions. The method only changes the receiving holder.

A **UnityEvent** is a place you can connect a sender to a method in Unity's Inspector. On an existing UnityEvent such as a button's click event, add the receiving Stat Holder, select `ReceiveStatSourceEvent` under **Static Parameters**, and assign the event asset as its argument. Your own game code can send the same message.

```csharp
// holder is the receiving StatHolder. levelTwoReward is a StatSourceEvent asset.
holder.ReceiveStatSourceEvent(levelTwoReward);
```

| When something happens in your game | What to send |
| --- | --- |
| A character reaches level 2 | Apply a profile under `progression.level-2`. To add to attack, put an attack grant in the character's base profile and use **Add** in the reward. |
| The same reward is sent twice | Using `progression.level-2` twice writes one drawer twice. The boost is counted once. |
| A character earns another level reward | Use a different ID such as `progression.level-3`. Both sets of eligible modifiers contribute. |
| A sword is equipped or removed | Apply the sword profile on equip. Send **Remove Source** with the same ID on unequip. Give two separately removable swords different IDs. |
| An object enters or leaves a zone | Apply the zone profile on entry. Remove that source on exit. |

A lasting reward stays active for the life of that stat record unless its source is removed or replaced. Your game decides who earns it and what to save. When a new holder is created or its stats are reset, send its earned rewards again to restore them.

### DamageRuleAsset sets up damage in the Inspector

In the Project window, choose **Create → Stats → Damage Rule**. Keep the defaults to match the d20 example above. To make a rule for whole-number damage, change **Decimal Places** to **0**. To change which hits are critical, set **Critical Rule** to **Highest Face**, **At Or Above Face**, or **Disabled**. In **At Or Above Face**, set **Minimum Critical Face** to the first face that counts. For example, on a d20, a value of 19 counts both 19 and 20.

Your script can hold a reference to this asset and pass it an existing die face, an attack value and a defense value.

```csharp
// damageRuleAsset is a StatAttributes.Unity.DamageRuleAsset assigned in the Inspector.
var damage = damageRuleAsset.Resolve(face: 20, attack: 12, defense: 10);
```

The defaults give **14.4** damage for that call. These two methods turn the Inspector settings into C# values.

```csharp
public Die CreateDie() => new(sides);

public DamageRule CreateRule() => new(minimumSpread, spreadWidth, defenseScale, decimalPlaces);
```

For random faces, call `CreateDie()` and roll it with your game's `System.Random`. `CreateRule()` gives code the plain C# rule when it needs to choose its own critical multiplier. Both `Resolve` methods return a number for your game to apply to its target. [DamageRuleAsset.cs](Runtime/Unity/DamageRuleAsset.cs) · [Damage rule settings](Documentation~/Rules.md#unity-damage-rule-asset)

## 6. What is in the package

Unity's Package Manager reads [package.json](package.json) as the package's label. `name` is the stable ID `com.statattributes.system`. `displayName` is **MM Stats** in the Package Manager. `version` is `0.1.5`. The description says what the framework does and the author entry credits **Mysore Masala Studios**. `unity` and `unityRelease` together specify Unity `6000.6.9f1` as the package's minimum editor version. The license is `MIT`. The runtime declares no other package dependencies.

Unity reads **assembly definition** files to decide which scripts go in each compiled group and which groups can refer to each other.

| File | How to read it |
| --- | --- |
| [StatAttributes.Core.asmdef](Runtime/Core/StatAttributes.Core.asmdef) | Names the group `StatAttributes.Core`, gives it the root namespace `StatAttributes`, and uses `noEngineReferences: true` so the core can work without Unity engine code. |
| [StatAttributes.Unity.asmdef](Runtime/Unity/StatAttributes.Unity.asmdef) | Names the group `StatAttributes.Unity`, gives it the root namespace `StatAttributes.Unity`, and lists `StatAttributes.Core` as a group it can use. |

**`.meta` files** travel with Unity files and folders. `fileFormatVersion` is the metadata format version. The `guid` is Unity's stable ID for an item, which helps an asset keep pointing to the right script or file. A folder's metadata may include `folderAsset` and default importer settings. These files tell Unity how to recognize the shipped files. Keep them beside their matching files when you copy or move the package.

The release covers user-defined stats, source-based modifiers, resource balances, dice and configurable damage calculations, and Unity assets and events for using them. It works with numbers your game supplies. Your game owns combat and progression decisions, hit application, saving, networking and presentation. Resources are held in memory. A damage rule maps single-die faces linearly across a spread. Custom face tables and formulas that automatically link one stat to another are possible future work.

For a compact reference, see the [rules](Documentation~/Rules.md). The [changelog](CHANGELOG.md) records what changed, the [roadmap](ROADMAP.md) lists possible future work, and the [contribution guide](CONTRIBUTING.md) explains how to share improvements.

## 7. The MIT license

LazySakana built MM Stats in India through Mysore Masala Studios, an independent game development initiative. The [full MIT license](LICENSE) begins with **Copyright (c) 2026 Mysore Masala Studios and LazySakana**.

- **What you can do.** Use the software and its documentation in a hobby project or a commercial game. Copy them, change them, combine the software with your own code, share it, or sell it. You may keep your own game code private.
- **Reverse engineering and other engines.** The license expressly allows you to inspect, analyze, and reverse engineer the framework, and to port, adapt, or use it with any engine. Use the plain C# core as a starting point for a port.
- **What travels with it.** Include the copyright notice and permission notice when you give someone a copy or a substantial portion of the software. Keep the full `LICENSE` file with the parts of the framework you redistribute.
- **What the authors promise.** The license supplies the software “as is,” without warranties, and includes its limits on the authors' and copyright holders' liability.

Read the [actual license text](LICENSE) for the complete terms.

## 8. Credits

- **Developer** · [LazySakana](https://github.com/SakanaLazy) of [Mysore Masala Studios](https://github.com/Mysore-Masala-Studios)
- **Collaborator** · [@pavankthere](https://github.com/pavankthere)
