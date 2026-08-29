using ProjectTruth.Core;
using ProjectTruth.Data;
using ProjectTruth.Localization;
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

        private bool missingReferencesReported;
        private GameSession boundSession;

        private void Awake()
        {
            ResolveAuthoredReferences();
        }

        private void OnEnable()
        {
            LocalizedContent.LocaleChanged += RefreshBoundSession;
        }

        private void OnDisable()
        {
            LocalizedContent.LocaleChanged -= RefreshBoundSession;
        }

        public void Refresh(GameSession session)
        {
            boundSession = session;
            RefreshPresentation(session, true);
        }

        private void RefreshPresentation(GameSession session, bool resetScroll)
        {
            if (!ResolveAuthoredReferences())
            {
                if (!missingReferencesReported)
                {
                    Debug.LogError(
                        "IncomingReportView could not resolve the authored Browser report hierarchy.",
                        this);
                    missingReferencesReported = true;
                }
                return;
            }
            missingReferencesReported = false;
            ReportData report = session == null ? null : session.CurrentReport;
            bool hasReport = report != null;
            reportContent.SetActive(hasReport);
            emptyState.SetActive(!hasReport);

            if (!hasReport)
            {
                progressText.text = string.Empty;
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
            progressText.text = LocalizedContent.Get(
                "UI", "ui.report.progress", "REPORT {0} / {1}",
                session.CurrentReportIndex + 1, totalReports);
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
            if (resetScroll && bodyScroll != null)
            {
                bodyScroll.verticalNormalizedPosition = 1f;
            }
        }

        public bool ResolveAuthoredReferences(Transform incomingRoot = null)
        {
            if (incomingRoot == null)
            {
                incomingRoot = transform.root.Find(
                    "UI/Canvas/WindowRoot/BrowserWindow/ContentRoot/BrowserContent/" +
                    "TabContent/IncomingReportRoot");
            }
            Transform authoredReportContent = incomingRoot?.Find("ReportContent");
            Transform scroll = authoredReportContent?.Find("ReportScroll");
            Transform paper = scroll?.Find("Viewport/ScrollContent/ReportPaper");
            Transform header = paper?.Find("HeaderRoot");
            Transform main = paper?.Find("MainContentRoot");
            Transform signatory = paper?.Find("SignatoryArea/SignatoryRoot");
            Transform footer = paper?.Find("FooterMetadataRoot");
            if (authoredReportContent == null || paper == null)
                return false;

            reportContent = authoredReportContent.gameObject;
            emptyState = incomingRoot.Find("EmptyState")?.gameObject;
            progressText = authoredReportContent.Find("ProgressText")?.GetComponent<TMP_Text>();
            emblemImage = header?.Find("EmblemImage")?.GetComponent<Image>();
            ministryNameText = header?.Find("MinistryNameText")?.GetComponent<TMP_Text>();
            countryNameText = header?.Find("CountryNameText")?.GetComponent<TMP_Text>();
            internalReportLabelText = header?.Find("InternalReportLabelText")?.GetComponent<TMP_Text>();
            classificationStampText = header?.Find(
                "ClassificationStamp/ClassificationStampText")?.GetComponent<TMP_Text>();
            titleText = main?.Find("TitleText")?.GetComponent<TMP_Text>();
            bodyText = main?.Find("BodyText")?.GetComponent<TMP_Text>();
            signatoryRoleText = signatory?.Find("SignatoryRoleText")?.GetComponent<TMP_Text>();
            signatoryNameText = signatory?.Find("SignatoryNameText")?.GetComponent<TMP_Text>();
            ministrySealImage = signatory?.Find("MinistrySealImage")?.GetComponent<Image>();
            dateText = footer?.Find("DateText")?.GetComponent<TMP_Text>();
            reportNumberText = footer?.Find("ReportNumberText")?.GetComponent<TMP_Text>();
            classificationText = footer?.Find("ClassificationText")?.GetComponent<TMP_Text>();
            bodyScroll = scroll.GetComponent<ScrollRect>();
            return
                emptyState != null &&
                progressText != null &&
                titleText != null &&
                bodyText != null &&
                bodyScroll != null;
        }

        private void ApplyCanonicalHeader()
        {
            SetText(ministryNameText, LocalizedContent.Get(
                "UI", "ui.browser.ministry_name", "MINISTRY OF TRUTH"));
            SetText(countryNameText, LocalizedContent.Get(
                "UI", "ui.browser.country_name", "DEMOCRATIC REPUBLIC OF KURVASTAN"));
            SetText(internalReportLabelText, LocalizedContent.Get(
                "UI", "ui.browser.internal_report", "INTERNAL REPORT"));
        }

        private void RefreshDocumentMetadata(GameSession session, ReportData report)
        {
            DateTime date = session.Campaign == null
                ? new DateTime(2000, 1, 1)
                : session.Campaign.GetStartDateOrFallback().AddDays(session.CurrentDayIndex);
            string classification = string.IsNullOrWhiteSpace(report.Classification)
                ? LocalizedContent.Get("UI", "ui.browser.classified", "CLASSIFIED")
                : report.Classification.Trim().ToUpperInvariant();
            string reference = string.IsNullOrWhiteSpace(report.ReferenceCode)
                ? "—"
                : report.ReferenceCode.Trim();

            SetText(dateText, LocalizedContent.Get(
                "UI", "ui.browser.date", "<b>DATE:</b>    {0}",
                LocalizedContent.Get(
                    "UI", "ui.date.report", "{0:d MMMM yyyy}", date)));
            SetText(reportNumberText, LocalizedContent.Get(
                "UI", "ui.browser.report_number", "<b>REPORT NO:</b>    {0}", reference));
            SetText(classificationText, LocalizedContent.Get(
                "UI", "ui.browser.classification", "<b>CLASSIFICATION:</b>    {0}", classification));
            SetText(classificationStampText, LocalizedContent.Get(
                "UI", "ui.browser.classification_stamp", "{0}\nCLASSIFIED", classification));
        }

        private void RefreshBoundSession()
        {
            if (boundSession != null)
                RefreshPresentation(boundSession, false);
        }

        private static void SetText(TMP_Text target, string value)
        {
            if (target != null)
                target.text = value;
        }
    }
}
