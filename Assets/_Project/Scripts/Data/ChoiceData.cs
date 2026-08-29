using System;
using System.Collections.Generic;
using ProjectTruth.Localization;
using UnityEngine;

namespace ProjectTruth.Data
{
    [Serializable]
    public sealed class ChoiceData
    {
        [Header("Player-Facing Content")]
        [SerializeField, TextArea(2, 5), Tooltip("Selectable option text shown to the player.")]
        private string displayText;
        [SerializeField, TextArea(2, 5), Tooltip("Always-authored qualitative consequence hint. Do not expose raw values here.")]
        private string playerHint;

        [Header("Publication Content")]
        [SerializeField, TextArea(3, 8), Tooltip("Authored text contributed according to the section's output role.")]
        private string publicationText;

        [Header("Gameplay Effects")]
        [SerializeField] private int publicTrustDelta;
        [SerializeField] private int ministryLoyaltyDelta;
        [SerializeField] private List<NarrativeEffectData> narrativeEffects = new List<NarrativeEffectData>();
        [SerializeField, Tooltip("Hidden publication-local Conditions. Never display these automatically.")]
        private List<ConditionDefinition> hiddenConditions = new List<ConditionDefinition>();

        [NonSerialized] private string localizationPrefix;

        public string DisplayText => Localized("text", displayText);
        public string PlayerHint => Localized("hint", playerHint);
        public string PublicationText => Localized("publication", publicationText);
        public string PublicationLocalizationKey => string.IsNullOrEmpty(localizationPrefix)
            ? null
            : $"{localizationPrefix}.publication";
        public int PublicTrustDelta => publicTrustDelta;
        public int MinistryLoyaltyDelta => ministryLoyaltyDelta;
        public IReadOnlyList<NarrativeEffectData> NarrativeEffects => narrativeEffects;
        public IReadOnlyList<ConditionDefinition> HiddenConditions => hiddenConditions;

        internal void BindLocalizationContext(string sectionPrefix, int choiceIndex)
        {
            localizationPrefix = $"{sectionPrefix}.choice.{choiceIndex + 1:00}";
        }

        private string Localized(string slot, string fallback) => string.IsNullOrEmpty(localizationPrefix)
            ? fallback
            : LocalizedContent.Get("Reports", $"{localizationPrefix}.{slot}", fallback);

        public ChoiceData()
        {
        }

        public ChoiceData(
            string displayText,
            string playerHint,
            string publicationText,
            int publicTrustDelta,
            int ministryLoyaltyDelta,
            params NarrativeEffectData[] narrativeEffects)
        {
            this.displayText = displayText;
            this.playerHint = playerHint;
            this.publicationText = publicationText;
            this.publicTrustDelta = publicTrustDelta;
            this.ministryLoyaltyDelta = ministryLoyaltyDelta;
            this.narrativeEffects = new List<NarrativeEffectData>(narrativeEffects);
        }
    }
}
