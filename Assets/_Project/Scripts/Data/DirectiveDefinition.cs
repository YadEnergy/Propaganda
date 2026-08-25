using System.Collections.Generic;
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
        public string DesignerName => designerName;
        public MailMessageData MailMessage => mailMessage;
        public string NotebookSummary => notebookSummary;
        public IReadOnlyList<DirectiveRuleData> Rules => rules;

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
        }
    }
}
