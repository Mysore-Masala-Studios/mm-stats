using UnityEngine;

namespace StatAttributes.Unity
{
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
}
