using System;
using UnityEngine;

namespace StatAttributes.Unity
{
    /// <summary>Reusable balancing settings for a single-die damage calculation.</summary>
    [CreateAssetMenu(menuName = "Stats/Damage Rule")]
    public sealed class DamageRuleAsset : ScriptableObject
    {
        public enum CriticalRule { HighestFace, AtOrAboveFace, Disabled }

        [Min(2)] public int sides = 20;
        [Tooltip("Damage factor at the lowest face. The highest face uses this plus Spread Width.")]
        public double minimumSpread = 0.8;
        public double spreadWidth = 0.4;
        [Tooltip("Defense equal to this positive number halves the damage before rounding.")]
        public double defenseScale = 20;
        [Tooltip("An extra multiplier for this action. Use 1 for unchanged damage.")]
        public double actionScale = 1;
        [Range(0, 15)] public int decimalPlaces = 2;
        public CriticalRule criticalRule = CriticalRule.HighestFace;
        [Tooltip("Smallest critical face under At Or Above Face. Use a face on this die.")]
        public int minimumCriticalFace = 20;
        public double criticalMultiplier = 1.5;

        public Die CreateDie() => new(sides);

        public DamageRule CreateRule() => new(minimumSpread, spreadWidth, defenseScale, decimalPlaces);

        /// <summary>Calculates damage for a chosen face. The caller applies the result.</summary>
        public double Resolve(int face, double attack, double defense)
        {
            var die = CreateDie();
            if (criticalRule == CriticalRule.AtOrAboveFace &&
                (minimumCriticalFace < 1 || minimumCriticalFace > die.Sides))
                throw new ArgumentOutOfRangeException(nameof(minimumCriticalFace), "Choose a critical face on this die.");
            if (criticalMultiplier < 0 || double.IsNaN(criticalMultiplier) || double.IsInfinity(criticalMultiplier))
                throw new ArgumentOutOfRangeException(nameof(criticalMultiplier), "Use a finite, nonnegative multiplier.");

            var isCritical = criticalRule switch
            {
                CriticalRule.HighestFace => die.IsHighestFace(face),
                CriticalRule.AtOrAboveFace => face >= minimumCriticalFace,
                CriticalRule.Disabled => false,
                _ => throw new ArgumentOutOfRangeException(nameof(criticalRule))
            };

            return CreateRule().Resolve(die, face, attack, actionScale, defense, isCritical ? criticalMultiplier : 1);
        }
    }
}
