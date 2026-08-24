using System;
using UnityEngine;

namespace ProjectTruth.Data
{
    [Serializable]
    public sealed class DirectiveRuleData
    {
        [SerializeField] private NarrativeDefinition targetNarrative;
        [SerializeField] private DirectiveRuleDirection desiredDirection;
        [SerializeField] private int complianceLoyaltyReward = 2;
        [SerializeField] private int violationLoyaltyPenalty = -3;
        public NarrativeDefinition TargetNarrative => targetNarrative;
        public DirectiveRuleDirection DesiredDirection => desiredDirection;
        public int ComplianceLoyaltyReward => complianceLoyaltyReward;
        public int ViolationLoyaltyPenalty => violationLoyaltyPenalty;
    }
}
