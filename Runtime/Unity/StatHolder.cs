using System;
using UnityEngine;

namespace StatAttributes.Unity
{
    [DisallowMultipleComponent]
    public sealed class StatHolder : MonoBehaviour
    {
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

        /// <summary>Applies a source event sent from code or a UnityEvent.</summary>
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
    }
}
