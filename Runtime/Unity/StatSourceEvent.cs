using UnityEngine;

namespace StatAttributes.Unity
{
    /// <summary>A reusable message that applies or removes a profile on the receiving Stat Holder.</summary>
    [CreateAssetMenu(menuName = "Stats/Stat Source Event")]
    public sealed class StatSourceEvent : ScriptableObject
    {
        public enum SourceAction { ApplyProfile, RemoveSource }

        [Tooltip("Apply replaces the profile under this ID. Remove uses the same ID.")]
        public string sourceId;
        public SourceAction action;
        [Tooltip("The profile to apply. Remove Source uses only the source ID.")]
        public StatProfile profile;
    }
}
