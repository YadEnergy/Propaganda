using System;
using UnityEngine;

namespace ProjectTruth.Gameplay
{
    [Serializable]
    public sealed class DocumentScoringTuning
    {
        [Header("Final Segment State Tradeoff")]
        [SerializeField] private int finalEditedTrustDelta = -1;
        [SerializeField] private int finalEditedLoyaltyDelta = 1;
        [SerializeField] private int finalOriginalTrustDelta = 1;
        [SerializeField] private int finalOriginalLoyaltyDelta = 0;

        [Header("Per-Document Safety Limits")]
        [SerializeField] private int minimumLoyaltyModifier = -12;
        [SerializeField] private int maximumLoyaltyModifier = 12;
        [SerializeField] private int minimumTrustModifier = -12;
        [SerializeField] private int maximumTrustModifier = 12;

        public int FinalEditedTrustDelta => finalEditedTrustDelta;
        public int FinalEditedLoyaltyDelta => finalEditedLoyaltyDelta;
        public int FinalOriginalTrustDelta => finalOriginalTrustDelta;
        public int FinalOriginalLoyaltyDelta => finalOriginalLoyaltyDelta;
        public int MinimumLoyaltyModifier => minimumLoyaltyModifier;
        public int MaximumLoyaltyModifier => maximumLoyaltyModifier;
        public int MinimumTrustModifier => minimumTrustModifier;
        public int MaximumTrustModifier => maximumTrustModifier;

        public void Validate()
        {
            if (minimumLoyaltyModifier > maximumLoyaltyModifier)
                minimumLoyaltyModifier = maximumLoyaltyModifier;
            if (minimumTrustModifier > maximumTrustModifier)
                minimumTrustModifier = maximumTrustModifier;
        }
    }
}
