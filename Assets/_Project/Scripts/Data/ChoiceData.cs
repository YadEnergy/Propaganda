using System;
using System.Collections.Generic;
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

        public string DisplayText => displayText;
        public string PlayerHint => playerHint;
        public string PublicationText => publicationText;
        public int PublicTrustDelta => publicTrustDelta;
        public int MinistryLoyaltyDelta => ministryLoyaltyDelta;
        public IReadOnlyList<NarrativeEffectData> NarrativeEffects => narrativeEffects;
        public IReadOnlyList<ConditionDefinition> HiddenConditions => hiddenConditions;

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
