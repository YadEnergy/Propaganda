using ProjectTruth.Core;
using ProjectTruth.Data;
using System;
using System.Globalization;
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
        [SerializeField] private Image emblemImage;
        [SerializeField] private Sprite emblemSprite;
        [SerializeField] private TMP_Text ministryNameText;
        [SerializeField] private TMP_Text countryNameText;
        [SerializeField] private TMP_Text internalReportLabelText;
        [SerializeField] private TMP_Text classificationStampText;
        [SerializeField] private GameObject metadataRoot;
        [SerializeField] private TMP_Text metadataText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text signatoryRoleText;
        [SerializeField] private TMP_Text signatoryNameText;
        [SerializeField] private Image ministrySealImage;
        [SerializeField] private Sprite ministrySealSprite;
        [SerializeField] private TMP_Text dateText;
        [SerializeField] private TMP_Text reportNumberText;
        [SerializeField] private TMP_Text classificationText;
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
                SetText(signatoryRoleText, string.Empty);
                SetText(signatoryNameText, string.Empty);
                SetText(dateText, string.Empty);
                SetText(reportNumberText, string.Empty);
                SetText(classificationText, string.Empty);
                SetText(classificationStampText, string.Empty);
                return;
            }

            int totalReports = session.CurrentDay == null ? 0 : session.CurrentDayReports.Count;
            progressText.text = $"REPORT {session.CurrentReportIndex + 1} / {totalReports}";
            ApplyCanonicalHeader();
            RefreshDocumentMetadata(session, report);
            titleText.text = report.InternalTitle;
            bodyText.text = report.InternalBody;
            SetText(signatoryRoleText, report.SignatoryRole);
            SetText(signatoryNameText, report.SignatoryName);
            if (emblemImage != null && emblemSprite != null)
            {
                emblemImage.sprite = emblemSprite;
                emblemImage.preserveAspect = true;
            }
            if (ministrySealImage != null && ministrySealSprite != null)
            {
                ministrySealImage.sprite = ministrySealSprite;
                ministrySealImage.preserveAspect = true;
            }
            Canvas.ForceUpdateCanvases();
            if (bodyScroll != null)
            {
                bodyScroll.verticalNormalizedPosition = 1f;
            }
        }

        private void ApplyCanonicalHeader()
        {
            SetText(ministryNameText, "MINISTRY OF TRUTH");
            SetText(countryNameText, "DEMOCRATIC REPUBLIC OF KURVASTAN");
            SetText(internalReportLabelText, "INTERNAL REPORT");
            if (metadataRoot != null)
                metadataRoot.SetActive(false);
        }

        private void RefreshDocumentMetadata(GameSession session, ReportData report)
        {
            DateTime date = session.Campaign == null
                ? new DateTime(2000, 1, 1)
                : session.Campaign.GetStartDateOrFallback().AddDays(session.CurrentDayIndex);
            string classification = string.IsNullOrWhiteSpace(report.Classification)
                ? "CLASSIFIED"
                : report.Classification.Trim().ToUpperInvariant();
            string reference = string.IsNullOrWhiteSpace(report.ReferenceCode)
                ? "—"
                : report.ReferenceCode.Trim();

            SetText(
                dateText,
                $"<b>DATE:</b>    {date.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)}");
            SetText(reportNumberText, $"<b>REPORT NO:</b>    {reference}");
            SetText(classificationText, $"<b>CLASSIFICATION:</b>    {classification}");
            SetText(classificationStampText, $"{classification}\nCLASSIFIED");
        }

        private static void SetText(TMP_Text target, string value)
        {
            if (target != null)
                target.text = value;
        }
    }
}
