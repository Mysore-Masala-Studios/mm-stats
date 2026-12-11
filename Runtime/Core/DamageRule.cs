using System;

namespace StatAttributes
{
    /// <summary>Resolves a damage amount from a die face, an attack and a defense value.</summary>
    public readonly struct DamageRule
    {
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

        /// <summary>
        /// Returns damage at the configured precision, using midpoint-to-even rounding.
        /// The caller supplies the critical multiplier and applies the result.
        /// </summary>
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
    }
}
