using System.Collections.Generic;
using UnityEngine;

namespace ProjectTruth.Data
{
    [CreateAssetMenu(fileName = "Day", menuName = "Project Truth/Content/Day")]
    public sealed class DayDefinition : StableIdentifiedScriptableObject
    {
        [Header("Day Identity")]
        [SerializeField] private string displayName;

        [Header("Day Content")]
        [SerializeField, Tooltip("Normal authored days use one Mail Message whose type is Directive.")]
        private MailMessageData directive;
        [SerializeField, Tooltip("Ordered reports for this day. The count is intentionally flexible.")]
        private List<ReportData> reports = new List<ReportData>();

        public string DisplayName => displayName;
        public MailMessageData Directive => directive;
        public IReadOnlyList<ReportData> Reports => reports;

        protected override void OnValidate()
        {
            base.OnValidate();

            if (directive != null && directive.MessageType != MailMessageType.Directive)
            {
                Debug.LogWarning(
                    $"Day '{name}' references mail '{directive.name}' as its Directive, but that message is typed " +
                    $"as {directive.MessageType}.",
                    this);
            }
        }
    }
}
