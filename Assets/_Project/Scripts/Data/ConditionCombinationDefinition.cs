using System.Collections.Generic;
using ProjectTruth.Localization;
using UnityEngine;

namespace ProjectTruth.Data
{
    [CreateAssetMenu(fileName = "ConditionCombination", menuName = "Project Truth/Content/Condition Combination")]
    public sealed class ConditionCombinationDefinition : StableIdentifiedScriptableObject
    {
        [SerializeField] private string designerName;
        [SerializeField] private List<ConditionDefinition> requiredConditions = new List<ConditionDefinition>();
        [SerializeField] private int publicTrustDelta;
        [SerializeField] private int ministryLoyaltyDelta;
        [SerializeField, TextArea(2, 6)] private string consequenceText;

        public string DesignerName => designerName;
        public IReadOnlyList<ConditionDefinition> RequiredConditions => requiredConditions;
        public int PublicTrustDelta => publicTrustDelta;
        public int MinistryLoyaltyDelta => ministryLoyaltyDelta;
        public string ConsequenceText => LocalizedContent.Get(
            "Reports", $"condition.{StableId}.consequence", consequenceText);

        protected override void OnValidate()
        {
            base.OnValidate();
            if (requiredConditions.Count == 0)
            {
                Debug.LogWarning($"Condition Combination '{name}' has no required Conditions.", this);
            }

            HashSet<ConditionDefinition> unique = new HashSet<ConditionDefinition>();
            foreach (ConditionDefinition condition in requiredConditions)
            {
                if (condition == null)
                {
                    Debug.LogWarning($"Condition Combination '{name}' has a null required Condition.", this);
                }
                else if (!unique.Add(condition))
                {
                    Debug.LogWarning(
                        $"Condition Combination '{name}' repeats Condition '{condition.name}'.",
                        this);
                }
            }
        }
    }
}
