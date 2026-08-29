using System;
using ProjectTruth.Localization;
using UnityEngine;

namespace ProjectTruth.Data
{
    [Serializable]
    public sealed class NarrativeStateData
    {
        [Header("Inclusive Strength Range")]
        [SerializeField] private int minStrength;
        [SerializeField] private int maxStrength;

        [Header("Notebook Presentation")]
        [SerializeField, TextArea(2, 6)] private string displayText;
        [SerializeField] private bool visibleInNotebook = true;

        [Header("Future Supporting Modifiers")]
        [SerializeField] private int supportingTrustModifier;
        [SerializeField] private int supportingLoyaltyModifier;

        [Header("Future Contradicting Modifiers")]
        [SerializeField] private int contradictingTrustModifier;
        [SerializeField] private int contradictingLoyaltyModifier;

        public int MinStrength => minStrength;
        public int MaxStrength => maxStrength;
        [NonSerialized] private string localizationKey;

        public string DisplayText => string.IsNullOrEmpty(localizationKey)
            ? displayText
            : LocalizedContent.Get("Notebook", localizationKey, displayText);
        public bool VisibleInNotebook => visibleInNotebook;
        public int SupportingTrustModifier => supportingTrustModifier;
        public int ContradictingTrustModifier => contradictingTrustModifier;
        public int SupportingLoyaltyModifier => supportingLoyaltyModifier;
        public int ContradictingLoyaltyModifier => contradictingLoyaltyModifier;

        internal void BindLocalizationContext(string narrativeId, int stateIndex)
        {
            localizationKey = $"narrative.{narrativeId}.state.{stateIndex + 1:00}";
        }

        public NarrativeStateData()
        {
        }

        public NarrativeStateData(
            int minStrength,
            int maxStrength,
            string displayText,
            bool visibleInNotebook,
            int supportingTrustModifier = 0,
            int contradictingTrustModifier = 0,
            int supportingLoyaltyModifier = 0,
            int contradictingLoyaltyModifier = 0)
        {
            this.minStrength = minStrength;
            this.maxStrength = maxStrength;
            this.displayText = displayText;
            this.visibleInNotebook = visibleInNotebook;
            this.supportingTrustModifier = supportingTrustModifier;
            this.contradictingTrustModifier = contradictingTrustModifier;
            this.supportingLoyaltyModifier = supportingLoyaltyModifier;
            this.contradictingLoyaltyModifier = contradictingLoyaltyModifier;
        }
    }
}
