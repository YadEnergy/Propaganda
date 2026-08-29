using System.Collections.Generic;
using ProjectTruth.Localization;
using UnityEngine;

namespace ProjectTruth.Data
{
    [CreateAssetMenu(fileName = "Directive", menuName = "Project Truth/Content/Directive")]
    public sealed class DirectiveDefinition : StableIdentifiedScriptableObject
    {
        [SerializeField] private string designerName;
        [SerializeField] private MailMessageData mailMessage;
        [SerializeField, TextArea(3, 8)] private string notebookSummary;
        [SerializeField] private List<DirectiveRuleData> rules = new List<DirectiveRuleData>();
        [SerializeField] private List<LanguageRuleDefinition> languageRules =
            new List<LanguageRuleDefinition>();
        [SerializeField] private List<DocumentDefinition> compatibleDocuments =
            new List<DocumentDefinition>();
        public string DesignerName => LocalizedContent.Get(
            "Directives", $"directive.{StableId}.title", designerName);
        public MailMessageData MailMessage => mailMessage;
        public string NotebookSummary => LocalizedContent.Get(
            "Directives", $"directive.{StableId}.notebook_summary", notebookSummary);
        public IReadOnlyList<DirectiveRuleData> Rules => rules;
        public IReadOnlyList<LanguageRuleDefinition> LanguageRules => languageRules;
        public IReadOnlyList<DocumentDefinition> CompatibleDocuments => compatibleDocuments;

        protected override void OnValidate()
        {
            base.OnValidate();
            if (mailMessage == null || mailMessage.MessageType != MailMessageType.Directive)
                Debug.LogWarning($"Directive '{name}' requires a Directive-type Mail Message.", this);
            if (rules.Count == 0)
                Debug.LogWarning($"Directive '{name}' has no rules.", this);
            foreach (DirectiveRuleData rule in rules)
                if (rule == null || rule.TargetNarrative == null)
                    Debug.LogWarning($"Directive '{name}' has an invalid Narrative rule.", this);

            if (languageRules.Count == 0)
                Debug.LogWarning($"Directive '{name}' has no Language Rules for Documents gameplay.", this);
            HashSet<LanguageRuleDefinition> uniqueRules = new HashSet<LanguageRuleDefinition>();
            foreach (LanguageRuleDefinition languageRule in languageRules)
            {
                if (languageRule == null)
                    Debug.LogWarning($"Directive '{name}' has a null Language Rule.", this);
                else if (!uniqueRules.Add(languageRule))
                    Debug.LogWarning($"Directive '{name}' repeats Language Rule '{languageRule.name}'.", this);
            }

            if (compatibleDocuments.Count < 3)
                Debug.LogWarning($"Directive '{name}' requires at least three compatible Documents.", this);
            HashSet<DocumentDefinition> uniqueDocuments = new HashSet<DocumentDefinition>();
            foreach (DocumentDefinition document in compatibleDocuments)
            {
                if (document == null)
                    Debug.LogWarning($"Directive '{name}' has a null compatible Document.", this);
                else if (!uniqueDocuments.Add(document))
                    Debug.LogWarning($"Directive '{name}' repeats compatible Document '{document.name}'.", this);
            }

            foreach (LanguageRuleDefinition languageRule in uniqueRules)
            {
                bool covered = false;
                foreach (DocumentDefinition document in uniqueDocuments)
                {
                    if (document.ContainsRule(languageRule))
                    {
                        covered = true;
                        break;
                    }
                }
                if (!covered)
                    Debug.LogWarning(
                        $"Directive '{name}' compatible Documents do not cover Language Rule '{languageRule.name}'.",
                        this);
            }
        }
    }
}
