using System;
using UnityEngine;

namespace ProjectTruth.Gameplay
{
    [Serializable]
    public sealed class DocumentScoringTuning
    {
        [SerializeField, Min(0)] private int unnecessaryPencilLoyaltyPenalty = 1;
        [SerializeField, Min(0)] private int unnecessaryRedactionLoyaltyPenalty = 1;
        [SerializeField, Min(0)] private int unnecessaryRedactionTrustPenalty = 1;
        [SerializeField] private int minimumLoyaltyModifier = -5;
        [SerializeField] private int maximumLoyaltyModifier = 3;
        [SerializeField] private int minimumTrustModifier = -3;
        [SerializeField] private int maximumTrustModifier;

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
