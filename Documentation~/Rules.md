# Stat and probability rules

## Definitions, sources and queries

A `StatSet` takes a catalog of `StatDefinition` entries. IDs are nonblank, case-sensitive strings compared ordinally. Use the same ID spelling in definitions, entries and queries. A stat is a **Value** or a **Resource**. A definition selects the grant rule and can set minimum and maximum bounds. Resource capacity has a lower bound of at least zero.

`SetSource` snapshots a group of entries under a caller-owned source ID. Set the ID again to replace the group, or call `RemoveSource` to remove it. Two independently removable instances need different IDs. The same operation applies to equipment, ambient conditions, ability effects and an object’s starting values.

A grant is required to make the stat available. **Sum** adds all grants. **HighestPriority** selects the highest integer priority, then the lowest ordinal source ID if priorities tie. The first matching row wins a tie within that source.

```text
effective = (grant + sum(Add)) × (1 + sum(Relative)) × product(Multiply)
```

Apply bounds after evaluation. Stats keep their floating-point precision. A modifier with a required tag applies only when a Value query supplies that exact tag. Grants and resource-capacity entries apply in every context. Pass a list to `TryRead` to receive the contributing entries.

### Unity stat source events

Create a **Stat Source Event** asset to describe a source change. **Apply Profile** needs a source ID and a profile. **Remove Source** uses the ID to remove that contribution. Send the asset to `StatHolder.ReceiveStatSourceEvent` from a UnityEvent or from your game code. The sender chooses the recipient, and the message uses that Stat Holder’s catalog. A single asset can be sent to multiple holders with separate balances and contributions. In plain C#, use `SetSource` and `RemoveSource` directly.

| Your game event | Source setup |
| --- | --- |
| Level reward or permanent perk | Apply each reward under its own ID, such as `progression.level-2`. Delivering the same reward twice replaces one contribution. Different reward IDs can stack. For an Add reward, grant the stat in the base profile. |
| Equip or unequip | Apply the item profile on equip and send Remove Source with the same ID on unequip. Give separately removable items separate IDs. |
| Enter or leave a zone, start or end a temporary effect | Apply the profile when the effect begins and remove its ID when it ends. Your game owns the trigger and duration. |

Contributions live in the recipient’s current `StatSet`. For a lasting reward, leave its source active. When the game recreates or resets the holder, use saved progression to send the earned rewards again. Neither the stat set nor the event asset writes to disk.

### Resource lifecycle

- A resource starts full when its first grant becomes active.
- A capacity increase leaves the current amount where it is. A decrease clamps the current amount to the new capacity.
- Removing all grants hides the pool and preserves its balance. A later grant makes that balance available again, clamped to capacity.
- `TrySpend` rejects absent pools and insufficient funds. `TryRestore` adds up to capacity. Both require a finite nonnegative amount.

An available stat can be zero. Check the Boolean from `TryRead` or `TryGetResource` to distinguish that value from an unavailable result.

## Dice and damage

`Die(sides)` takes an integer of at least two. `Roll(System.Random)` returns a uniformly sampled integer face from 1 to `sides` inclusive. Supply a known face for reproducible outcomes. `IsHighestFace(face)` tests whether that face is the highest. If your game uses it as the critical rule, the chance is `1 / sides`.

`DamageRule(minimumSpread, spreadWidth, defenseScale)` maps a face linearly from the minimum spread to the minimum plus the spread width, inclusive. The minimum spread, width and calculated upper endpoint must be finite and nonnegative. The defense scale is finite and positive. The attack, action scale, defense and critical multiplier passed to `Resolve` must be finite and nonnegative. Use the four-argument constructor to set `decimalPlaces` from 0 through 15. The three-argument constructor uses 2.

```text
normalizedFace = (face − 1) / (sides − 1)
spread         = minimumSpread + spreadWidth × normalizedFace
damage         = attack × actionScale × spread × criticalMultiplier
                 × defenseScale / (defenseScale + defense)
result         = round damage to DecimalPlaces, midpoint to even
```

At zero defense the defense factor is 1. At defense equal to the configured scale, the factor is 0.5. A critical multiplier of 1 leaves the result unchanged. The caller can choose a critical multiplier using the same face or an independent chance. This is one die with evenly spaced spread outcomes.

For an attack value of 12, action scale 1, minimum spread 0.8, spread width 0.4, defense scale 20 and target defense 10, d20 face 1 produces 6.4 with a critical multiplier of 1. Face 20 produces 14.4 with a critical multiplier of 1.5. The host game can cap that result to the remaining target resource before calling `TrySpend`.

Faces outside the die’s range and invalid numeric arguments are rejected. A calculation outside the supported finite numeric range throws `ArithmeticException`.

### Unity Damage Rule asset

Use **Create → Stats → Damage Rule** to save a reusable `StatAttributes.Unity.DamageRuleAsset`. The asset supplies the settings below independently of any stat holder.

| Setting | Default | Effect |
| --- | ---: | --- |
| Sides | 20 | The die accepts faces from 1 through this number. At least 2 sides are required. |
| Minimum Spread | 0.8 | The lowest face's damage factor. |
| Spread Width | 0.4 | Added to Minimum Spread for the highest face. |
| Defense Scale | 20 | Defense equal to this amount halves damage. |
| Action Scale | 1 | Multiplies attack for the action. |
| Decimal Places | 2 | Rounds the final damage to a precision from 0 through 15, midpoint to even. |
| Critical Rule | Highest Face | **Highest Face** uses the die maximum. **At Or Above Face** uses a threshold. **Disabled** applies a factor of 1. |
| Minimum Critical Face | 20 | First critical face in **At Or Above Face**, within 1 through Sides. |
| Critical Multiplier | 1.5 | The factor for a face that meets the critical rule. Use a finite value of at least 0. |

`CreateDie()` provides a die for your game to roll and `CreateRule()` provides the core rule with the spread, defense scale and rounding settings. `Resolve(face, attack, defense)` uses the asset's action scale and critical settings with the face supplied by the caller. The game reads any stats it needs, chooses how to obtain the face and applies the returned damage.
