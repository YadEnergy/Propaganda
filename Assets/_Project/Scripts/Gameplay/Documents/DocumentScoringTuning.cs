using System;
using UnityEngine;

namespace ProjectTruth.Gameplay
{
    [Serializable]
    public sealed class DocumentScoringTuning
    {
        [Header("Required Active Target Tradeoff")]
        [SerializeField] private int correctRequiredTrustDelta = -1;
        [SerializeField] private int correctRequiredLoyaltyDelta = 1;
        [SerializeField] private int nonCompliantRequiredTrustDelta = 1;
        [SerializeField] private int nonCompliantRequiredLoyaltyDelta = -1;

        [Header("Unnecessary Edit Penalties")]
        [SerializeField, Min(0)] private int unnecessaryPencilLoyaltyPenalty = 1;
        [SerializeField, Min(0)] private int unnecessaryRedactionLoyaltyPenalty = 1;
        [SerializeField, Min(0)] private int unnecessaryRedactionTrustPenalty = 1;

        [Header("Per-Document Safety Limits")]
        [SerializeField] private int minimumLoyaltyModifier = -12;
        [SerializeField] private int maximumLoyaltyModifier = 12;
        [SerializeField] private int minimumTrustModifier = -12;
        [SerializeField] private int maximumTrustModifier = 12;

        public int CorrectRequiredTrustDelta => correctRequiredTrustDelta;
        public int CorrectRequiredLoyaltyDelta => correctRequiredLoyaltyDelta;
        public int NonCompliantRequiredTrustDelta => nonCompliantRequiredTrustDelta;
        public int NonCompliantRequiredLoyaltyDelta => nonCompliantRequiredLoyaltyDelta;
        public int UnnecessaryPencilLoyaltyPenalty => unnecessaryPencilLoyaltyPenalty;
        public int UnnecessaryRedactionLoyaltyPenalty => unnecessaryRedactionLoyaltyPenalty;
        public int UnnecessaryRedactionTrustPenalty => unnecessaryRedactionTrustPenalty;
        public int MinimumLoyaltyModifier => minimumLoyaltyModifier;
        public int MaximumLoyaltyModifier => maximumLoyaltyModifier;
        public int MinimumTrustModifier => minimumTrustModifier;
        public int MaximumTrustModifier => maximumTrustModifier;

        public void Validate()
        {
            unnecessaryPencilLoyaltyPenalty = Mathf.Max(0, unnecessaryPencilLoyaltyPenalty);
            unnecessaryRedactionLoyaltyPenalty = Mathf.Max(0, unnecessaryRedactionLoyaltyPenalty);
            unnecessaryRedactionTrustPenalty = Mathf.Max(0, unnecessaryRedactionTrustPenalty);
            if (minimumLoyaltyModifier > maximumLoyaltyModifier)
                minimumLoyaltyModifier = maximumLoyaltyModifier;
            if (minimumTrustModifier > maximumTrustModifier)
                minimumTrustModifier = maximumTrustModifier;
        }
    }
}
