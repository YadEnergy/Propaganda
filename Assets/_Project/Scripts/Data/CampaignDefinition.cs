using System.Collections.Generic;
using UnityEngine;

namespace ProjectTruth.Data
{
    [CreateAssetMenu(fileName = "Campaign", menuName = "Project Truth/Content/Campaign")]
    public sealed class CampaignDefinition : StableIdentifiedScriptableObject
    {
        [Header("Initial Primary State")]
        [SerializeField, Range(0, 100)] private int startingPublicTrust = 50;
        [SerializeField, Range(0, 100)] private int startingMinistryLoyalty = 50;

        [Header("Ordered Playable Days")]
        [SerializeField] private List<DayDefinition> days = new List<DayDefinition>();

        [Header("Complete Narrative Set")]
        [SerializeField, Tooltip("Every Narrative used by this Campaign is initialized when a new session starts.")]
        private List<NarrativeDefinition> narratives = new List<NarrativeDefinition>();

        public int StartingPublicTrust => startingPublicTrust;
        public int StartingMinistryLoyalty => startingMinistryLoyalty;
        public IReadOnlyList<DayDefinition> Days => days;
        public IReadOnlyList<NarrativeDefinition> Narratives => narratives;

        protected override void OnValidate()
        {
            base.OnValidate();
            startingPublicTrust = Mathf.Clamp(startingPublicTrust, 0, 100);
            startingMinistryLoyalty = Mathf.Clamp(startingMinistryLoyalty, 0, 100);

            if (days.Count == 0)
            {
                Debug.LogWarning($"Campaign '{name}' has no playable Days.", this);
            }

            for (int dayIndex = 0; dayIndex < days.Count; dayIndex++)
            {
                if (days[dayIndex] == null)
                {
                    Debug.LogWarning(
                        $"Campaign '{name}' has a missing Day reference at index {dayIndex}.",
                        this);
                }
            }

            HashSet<NarrativeDefinition> uniqueNarratives = new HashSet<NarrativeDefinition>();
            foreach (NarrativeDefinition narrative in narratives)
            {
                if (narrative != null && !uniqueNarratives.Add(narrative))
                {
                    Debug.LogWarning(
                        $"Campaign '{name}' contains Narrative '{narrative.name}' more than once.",
                        this);
                }
            }
        }
    }
}
