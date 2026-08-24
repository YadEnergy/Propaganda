using System;
using System.Collections.Generic;
using ProjectTruth.Core;
using ProjectTruth.Data;
using ProjectTruth.Gameplay;
using TMPro;
using UnityEngine;

namespace ProjectTruth.Applications.Browser
{
    [DisallowMultipleComponent]
    public sealed class BrowserEditorView : MonoBehaviour
    {
        [Header("Authored Form")]
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private GameObject noReportState;
        [SerializeField] private RectTransform sectionContainer;
        [SerializeField] private EditorSectionView sectionPrefab;
        [SerializeField] private ChoiceOptionView choicePrefab;
        [SerializeField] private PublishButtonView publishButton;

        private readonly Dictionary<EditorSectionData, ChoiceData> selections =
            new Dictionary<EditorSectionData, ChoiceData>();
        private readonly List<EditorSectionView> sectionViews = new List<EditorSectionView>();
        private readonly PublicationProcessor publicationProcessor = new PublicationProcessor();
        private GameSession gameSession;
        private ReportData boundReport;
        private int boundDayIndex = -1;
        private int boundReportIndex = -1;
        private bool hasBoundReportState;
        private bool initialized;

        public event Action PublicationSucceeded;

        public void Initialize(GameSession session)
        {
            gameSession = session;
            if (!initialized)
            {
                publishButton.Initialize(Publish);
                initialized = true;
            }

            SetReport(gameSession == null ? null : gameSession.CurrentReport);
        }

        public void SetReport(ReportData report)
        {
            int nextDayIndex = gameSession == null ? -1 : gameSession.CurrentDayIndex;
            int nextReportIndex = gameSession == null ? -1 : gameSession.CurrentReportIndex;
            if (
                hasBoundReportState &&
                ReferenceEquals(boundReport, report) &&
                boundDayIndex == nextDayIndex &&
                boundReportIndex == nextReportIndex)
            {
                RefreshProgress();
                RefreshPublishAvailability();
                return;
            }

            hasBoundReportState = true;
            boundReport = report;
            boundDayIndex = nextDayIndex;
            boundReportIndex = nextReportIndex;
            selections.Clear();
            ClearSections();
            bool hasReport = boundReport != null;
            noReportState.SetActive(!hasReport);
            progressText.gameObject.SetActive(hasReport);
            sectionContainer.gameObject.SetActive(hasReport);

            if (hasReport)
            {
                foreach (EditorSectionData section in boundReport.Sections)
                {
                    EditorSectionView view = Instantiate(sectionPrefab, sectionContainer);
                    view.name = "EditorSection";
                    view.Initialize(section, choicePrefab, SetSelection);
                    sectionViews.Add(view);
                }
            }

            RefreshProgress();
            RefreshPublishAvailability();
        }

        private void SetSelection(EditorSectionData section, ChoiceData choice)
        {
            if (section == null || choice == null || boundReport == null)
            {
                return;
            }

            selections[section] = choice;
            RefreshPublishAvailability();
        }

        private void Publish()
        {
            if (!IsComplete())
            {
                return;
            }

            List<SectionChoiceSelection> submitted =
                new List<SectionChoiceSelection>(boundReport.Sections.Count);
            foreach (EditorSectionData section in boundReport.Sections)
            {
                submitted.Add(new SectionChoiceSelection(section, selections[section]));
            }

            PublicationResult result = publicationProcessor.Calculate(
                gameSession,
                new PublicationSelection(submitted));
            if (!result.IsSuccess)
            {
                Debug.LogError($"Browser publication calculation failed: {result.FailureMessage}", this);
                return;
            }

            if (!gameSession.TryApplyPublication(result, out string failureMessage))
            {
                Debug.LogError($"Browser publication application failed: {failureMessage}", this);
                return;
            }

            PublicationSucceeded?.Invoke();
        }

        private bool IsComplete()
        {
            if (boundReport == null || boundReport.Sections.Count == 0)
            {
                return false;
            }

            foreach (EditorSectionData section in boundReport.Sections)
            {
                if (section == null || !selections.ContainsKey(section))
                {
                    return false;
                }
            }

            return true;
        }

        private void RefreshProgress()
        {
            if (boundReport == null || gameSession == null)
            {
                progressText.text = string.Empty;
                return;
            }

            int totalReports = gameSession.CurrentDay == null
                ? 0
                : gameSession.CurrentDay.Reports.Count;
            progressText.text = $"REPORT {gameSession.CurrentReportIndex + 1} / {totalReports}";
        }

        private void RefreshPublishAvailability()
        {
            publishButton.SetAvailable(IsComplete());
        }

        private void ClearSections()
        {
            foreach (EditorSectionView view in sectionViews)
            {
                if (view != null)
                {
                    view.gameObject.SetActive(false);
                    Destroy(view.gameObject);
                }
            }

            sectionViews.Clear();
        }
    }
}
