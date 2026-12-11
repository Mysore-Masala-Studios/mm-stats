# Changelog

## 0.1.5 preview

### Added

- `DamageRule` provides deterministic dice spread and defense calculations, with configurable midpoint-to-even rounding from 0 through 15 decimal places. Its three-argument constructor uses two decimal places.
- The Unity Damage Rule asset configures die sides, spread, action and defense scales, precision, and a highest-face, threshold or disabled critical rule in the Inspector.
- Unity Stat Source Events apply or remove a profile on any compatible Stat Holder from game code or an Inspector-wired UnityEvent. Stable source IDs support repeat-safe progression rewards and removable effects.
- The Unity package includes the C# runtime, installation and contribution guides, and the MIT license.

### Changed

- Package display name is **MM Stats**. Package ID `com.statattributes.system`, namespaces, assembly names and existing stat APIs are retained.
- Invalid definitions, malformed Unity asset entries and invalid numeric evaluations receive explicit handling. A value that evaluates to a non-finite number is unavailable even when it has finite bounds.

### Compatibility and limits

- The preview targets Unity 6000.6.9f1.
- The core maps each die face linearly across an inclusive spread. Custom face bands and stat-to-stat formula graphs remain future work.
- The application decides when to roll, what an action costs and how to apply the calculated damage. Resource balances exist for the lifetime of a stat set.

## 0.1.0 prototype

- Added a Unity-independent stat set and die, plus Unity assets for definitions, catalogs and profiles.
- Supported source replacement and removal, priority grants, tagged value modifiers, and per-instance resource balances.
