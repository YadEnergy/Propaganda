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
        [SerializeField] private ReportPoolDefinition reportPool;
        [SerializeField, Min(0)] private int reportsToDraw;
        [SerializeField, Min(0), Tooltip("Required newspaper drafts for Documents gameplay on this Day.")]
        private int documentsToProcess;
        [SerializeField] private List<MailMessageData> startOfDayMail = new List<MailMessageData>();

        [Header("Notebook Flavor")]
        [SerializeField, TextArea(3, 8)] private string personalNotebookEntry;
        [SerializeField, TextArea(2, 6)] private string shoppingList;

        public string DisplayName => displayName;
        public MailMessageData Directive => directive;
        public IReadOnlyList<ReportData> Reports => reports;
        public ReportPoolDefinition ReportPool => reportPool;
        public int ReportsToDraw => reportsToDraw;
        public int DocumentsToProcess => documentsToProcess;
        public IReadOnlyList<MailMessageData> StartOfDayMail => startOfDayMail;
        public string PersonalNotebookEntry => personalNotebookEntry;
        public string ShoppingList => shoppingList;

        protected override void OnValidate()
        {
            base.OnValidate();
            reportsToDraw = Mathf.Max(0, reportsToDraw);
            documentsToProcess = Mathf.Max(0, documentsToProcess);

            if (directive != null && directive.MessageType != MailMessageType.Directive)
            {
                Debug.LogWarning(
                    $"Day '{name}' references mail '{directive.name}' as its Directive, but that message is typed " +
                    $"as {directive.MessageType}.",
                    this);
            }

            if (reportPool != null && reportsToDraw > reportPool.Reports.Count)
            {
                Debug.LogWarning(
                    $"Day '{name}' requests {reportsToDraw} Reports from Pool " +
                    $"'{reportPool.name}', which contains only {reportPool.Reports.Count}.",
                    this);
            }
        }
    }
}
