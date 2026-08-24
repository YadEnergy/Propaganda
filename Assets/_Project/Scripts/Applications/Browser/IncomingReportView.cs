using ProjectTruth.Core;
using ProjectTruth.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.Applications.Browser
{
    [DisallowMultipleComponent]
    public sealed class IncomingReportView : MonoBehaviour
    {
        [SerializeField] private GameObject reportContent;
        [SerializeField] private GameObject emptyState;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private ScrollRect bodyScroll;

        public void Refresh(GameSession session)
        {
            ReportData report = session == null ? null : session.CurrentReport;
            bool hasReport = report != null;
            reportContent.SetActive(hasReport);
            emptyState.SetActive(!hasReport);

            if (!hasReport)
            {
                progressText.text = string.Empty;
                titleText.text = string.Empty;
                bodyText.text = string.Empty;
                return;
            }

            int totalReports = session.CurrentDay == null ? 0 : session.CurrentDay.Reports.Count;
            progressText.text = $"REPORT {session.CurrentReportIndex + 1} / {totalReports}";
            titleText.text = report.InternalTitle;
            bodyText.text = report.InternalBody;
            Canvas.ForceUpdateCanvases();
            bodyScroll.verticalNormalizedPosition = 1f;
        }
    }
}
