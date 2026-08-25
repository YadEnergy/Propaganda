using ProjectTruth.Core;
using ProjectTruth.Data;
using System;
using System.Collections.Generic;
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
        [SerializeField] private GameObject metadataRoot;
        [SerializeField] private TMP_Text metadataText;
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
                if (metadataRoot != null)
                {
                    metadataRoot.SetActive(false);
                }
                titleText.text = string.Empty;
                bodyText.text = string.Empty;
                return;
            }

            int totalReports = session.CurrentDay == null ? 0 : session.CurrentDayReports.Count;
            progressText.text = $"REPORT {session.CurrentReportIndex + 1} / {totalReports}";
            RefreshMetadata(session, report);
            titleText.text = report.InternalTitle;
            bodyText.text = report.InternalBody;
            Canvas.ForceUpdateCanvases();
            bodyScroll.verticalNormalizedPosition = 1f;
        }

        private void RefreshMetadata(GameSession session, ReportData report)
        {
            if (metadataRoot == null || metadataText == null)
            {
                return;
            }

            List<string> lines = new List<string>();
            AddMetadata(lines, "SOURCE", report.Source);
            AddMetadata(lines, "DEPARTMENT", report.Department);
            AddMetadata(lines, "LOCATION", report.Location);
            AddMetadata(lines, "CLASSIFICATION", report.Classification);
            AddMetadata(lines, "REFERENCE", report.ReferenceCode);

            DateTime date = session.Campaign.GetStartDateOrFallback().AddDays(session.CurrentDayIndex);
            int totalMinutes = session.GetCurrentReportPresentationMinutes();
            int hour = Mathf.Clamp(totalMinutes / 60, 0, 23);
            int minute = Mathf.Clamp(totalMinutes % 60, 0, 59);
            lines.Add($"RECEIVED: {date:dd/MM/yyyy}  {hour:00}:{minute:00}");

            metadataRoot.SetActive(lines.Count > 0);
            metadataText.text = string.Join("\n", lines);
        }

        private static void AddMetadata(List<string> lines, string label, string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                lines.Add($"{label}: {value.Trim()}");
            }
        }
    }
}
