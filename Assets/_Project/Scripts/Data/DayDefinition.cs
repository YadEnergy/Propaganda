using System.Collections.Generic;
using ProjectTruth.Localization;
using UnityEngine;

namespace ProjectTruth.Data
{
    [CreateAssetMenu(fileName = "Day", menuName = "Project Truth/Content/Day")]
    public sealed class DayDefinition : StableIdentifiedScriptableObject
    {
        [Header("Day Identity")]
        [SerializeField] private string displayName;

        [Header("Day Content")]
        [SerializeField] private ReportPoolDefinition reportPool;
        [SerializeField, Min(0)] private int reportsToDraw;
        [SerializeField, Min(0), Tooltip("Required newspaper drafts for Documents gameplay on this Day.")]
        private int documentsToProcess;
        [SerializeField] private List<MailMessageData> startOfDayMail = new List<MailMessageData>();

        [Header("Notebook Flavor")]
        [SerializeField, TextArea(3, 8)] private string personalNotebookEntry;

        public string DisplayName => LocalizedContent.Get(
            "UI", $"day.{StableId}.display_name", displayName);
        public ReportPoolDefinition ReportPool => reportPool;
        public int ReportsToDraw => reportsToDraw;
        public int DocumentsToProcess => documentsToProcess;
        public IReadOnlyList<MailMessageData> StartOfDayMail => startOfDayMail;
        public string PersonalNotebookEntry => LocalizedContent.Get(
            "Notebook", $"day.{StableId}.diary", personalNotebookEntry);

        protected override void OnValidate()
        {
            base.OnValidate();
            reportsToDraw = Mathf.Max(0, reportsToDraw);
            documentsToProcess = Mathf.Max(0, documentsToProcess);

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
