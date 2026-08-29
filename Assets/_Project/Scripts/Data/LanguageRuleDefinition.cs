using ProjectTruth.Localization;
using UnityEngine;

namespace ProjectTruth.Data
{
    [CreateAssetMenu(fileName = "LanguageRule", menuName = "Project Truth/Content/Language Rule")]
    public sealed class LanguageRuleDefinition : StableIdentifiedScriptableObject
    {
        [SerializeField] private string designerName;
        [SerializeField] private LanguageRuleType ruleType;
        [SerializeField, TextArea(2, 5)] private string directiveInstructionText;
        [SerializeField, TextArea(2, 4)] private string notebookSummaryText;
        [SerializeField] private string replacementText;
        [SerializeField, Min(0)] private int complianceLoyaltyReward = 1;
        [SerializeField, Min(0)] private int violationLoyaltyPenalty = 2;

        public string DesignerName => LocalizedContent.Get(
            "Directives", $"language_rule.{StableId}.title", designerName);
        public LanguageRuleType RuleType => ruleType;
        public string DirectiveInstructionText => LocalizedContent.Get(
            "Directives", $"language_rule.{StableId}.instruction", directiveInstructionText);
        public string NotebookSummaryText => LocalizedContent.Get(
            "Directives", $"language_rule.{StableId}.notebook_summary", notebookSummaryText);
        public string ReplacementText => LocalizedContent.Get(
            "Directives", $"language_rule.{StableId}.replacement", replacementText);
        public string RawReplacementText => replacementText;
        public int ComplianceLoyaltyReward => complianceLoyaltyReward;
        public int ViolationLoyaltyPenalty => violationLoyaltyPenalty;

        protected override void OnValidate()
        {
            base.OnValidate();
            complianceLoyaltyReward = Mathf.Max(0, complianceLoyaltyReward);
            violationLoyaltyPenalty = Mathf.Max(0, violationLoyaltyPenalty);

            if (string.IsNullOrWhiteSpace(StableId))
                Debug.LogWarning($"Language Rule '{name}' is missing a stable ID.", this);
            if (string.IsNullOrWhiteSpace(designerName))
                Debug.LogWarning($"Language Rule '{name}' is missing its Designer Name.", this);
            if (string.IsNullOrWhiteSpace(directiveInstructionText))
                Debug.LogWarning($"Language Rule '{name}' is missing Directive Instruction Text.", this);
            if (string.IsNullOrWhiteSpace(notebookSummaryText))
                Debug.LogWarning($"Language Rule '{name}' is missing Notebook Summary Text.", this);
            if (ruleType == LanguageRuleType.Replace && string.IsNullOrWhiteSpace(replacementText))
                Debug.LogWarning($"Replace Language Rule '{name}' requires Replacement Text.", this);
            if (complianceLoyaltyReward == 0 && violationLoyaltyPenalty == 0)
                Debug.LogWarning($"Language Rule '{name}' has no gameplay tuning.", this);
        }
    }
}
