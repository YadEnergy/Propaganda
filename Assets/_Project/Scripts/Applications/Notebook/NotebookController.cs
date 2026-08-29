using System;
using System.Collections.Generic;
using System.Globalization;
using ProjectTruth.Core;
using ProjectTruth.Data;
using ProjectTruth.Gameplay;
using ProjectTruth.Localization;
using ProjectTruth.UI;
using TMPro;
using UnityEngine;

namespace ProjectTruth.Applications.Notebook
{
    [DisallowMultipleComponent]
    public sealed class NotebookController : MonoBehaviour
    {
        [Header("Runtime State")]
        [SerializeField] private GameSession gameSession;
        [SerializeField] private AppWindow notebookWindow;

        [Header("Authored Notebook")]
        [SerializeField] private RectTransform narrativeContent;
        [SerializeField] private NarrativeItemView narrativeItemPrefab;
        [SerializeField] private string neutralPlaceholder = "—";

        [Header("Authored Pages")]
        [SerializeField] private NotebookPageButton directivesButton;
        [SerializeField] private NotebookPageButton restrictedWordsButton;
        [SerializeField] private NotebookPageButton stateButton;
        [SerializeField] private NotebookPageButton personalButton;
        [SerializeField] private GameObject directivesPage;
        [SerializeField] private GameObject restrictedWordsPage;
        [SerializeField] private GameObject statePage;
        [SerializeField] private GameObject personalPage;
        [SerializeField] private TMP_Text directivesText;
        [SerializeField] private TMP_Text restrictedWordsText;
        [SerializeField] private TMP_Text personalText;
        [SerializeField] private string emptyDirectivesText = "No directives recorded.";
        [SerializeField, TextArea(2, 5)] private string unreadPolicyText =
            "TODAY'S LANGUAGE POLICY HAS NOT BEEN RECORDED.\n\nRead the current Ministry directive.";

        [Header("Notebook Tab Notifications")]
        [SerializeField] private NotificationBadge directivesTabBadge;
        [SerializeField] private NotificationBadge restrictedWordsTabBadge;
        [SerializeField] private NotificationBadge narrativeTabBadge;

        [Header("Desktop Notification")]
        [SerializeField] private NotificationBadge notificationBadge;

        private readonly Dictionary<NarrativeDefinition, NarrativeItemView> rows =
            new Dictionary<NarrativeDefinition, NarrativeItemView>();
        private readonly Dictionary<NarrativeDefinition, int> acknowledgedDisplayStates =
            new Dictionary<NarrativeDefinition, int>();
        private readonly HashSet<NarrativeDefinition> pendingNarrativeTabChanges =
            new HashSet<NarrativeDefinition>();
        private bool baselineInitialized;
        private int acknowledgedDirectiveCount;
        private int acknowledgedDirectiveTabCount;
        private int acknowledgedRestrictedWordsDayIndex = -1;
        private NotebookPage selectedPage = NotebookPage.State;

        private void OnEnable()
        {
            if (gameSession != null)
            {
                gameSession.NarrativeChanged += HandleNarrativeChanged;
                gameSession.DayChanged += HandleDayChanged;
                gameSession.DirectiveNotebookEntryRecorded += HandleDirectiveRecorded;
            }

            if (notebookWindow != null)
            {
                notebookWindow.BroughtToFront += HandleNotebookBroughtToFront;
            }

            LocalizedContent.LocaleChanged += HandleLocaleChanged;

            if (baselineInitialized)
            {
                RefreshTextPages();
                RefreshTabBadges();
                UpdateCombinedBadge(RefreshRowsAndFindChanges().Count);
            }
        }

        private void Start()
        {
            InitializePageButtons();
            SelectPage(NotebookPage.State, false);
            InitializeNotebook(false);
        }

        private void OnDisable()
        {
            if (gameSession != null)
            {
                gameSession.NarrativeChanged -= HandleNarrativeChanged;
                gameSession.DayChanged -= HandleDayChanged;
                gameSession.DirectiveNotebookEntryRecorded -= HandleDirectiveRecorded;
            }

            if (notebookWindow != null)
            {
                notebookWindow.BroughtToFront -= HandleNotebookBroughtToFront;
            }
            LocalizedContent.LocaleChanged -= HandleLocaleChanged;
        }

        private void HandleDayChanged(DayDefinition day, int dayIndex)
        {
            if (dayIndex == 0)
            {
                baselineInitialized = false;
                acknowledgedDisplayStates.Clear();
                acknowledgedDirectiveCount = 0;
                acknowledgedDirectiveTabCount = 0;
                acknowledgedRestrictedWordsDayIndex = -1;
                pendingNarrativeTabChanges.Clear();
            }

            SelectPage(NotebookPage.State, false);
            RefreshTextPages();
            InitializeNotebook(dayIndex == 0);
        }

        private void HandleNarrativeChanged(
            NarrativeDefinition narrative,
            int previousStrength,
            int currentStrength)
        {
            if (!InitializeNotebook(false))
            {
                return;
            }

            List<NarrativeDefinition> changedNarratives = RefreshRowsAndFindChanges();
            foreach (NarrativeDefinition changedNarrative in changedNarratives)
            {
                if (changedNarrative != null)
                {
                    pendingNarrativeTabChanges.Add(changedNarrative);
                }
            }
            RefreshTabBadges();
            if (notebookWindow != null && notebookWindow.IsFrontMost)
            {
                HighlightAndAcknowledge(changedNarratives);
            }
            else
            {
                if (changedNarratives.Count > 0)
                    GameAudioManager.Instance?.PlayNotebookNotification();
                UpdateCombinedBadge(changedNarratives.Count);
            }
        }

        private void HandleNotebookBroughtToFront()
        {
            if (!InitializeNotebook(false))
            {
                return;
            }

            HighlightAndAcknowledge(RefreshRowsAndFindChanges());
        }

        private void HandleDirectiveRecorded(DirectiveDefinition directive)
        {
            GameAudioManager.Instance?.PlayNotebookNotification();
            RefreshDirectivePage();
            RefreshRestrictedWordsPage();
            RefreshTabBadges();
            if (notebookWindow != null && notebookWindow.IsFrontMost)
            {
                acknowledgedDirectiveCount = gameSession.RecordedDirectiveNotes.Count;
            }

            UpdateCombinedBadge(RefreshRowsAndFindChanges().Count);
        }

        private bool InitializeNotebook(bool resetBaseline)
        {
            if (
                gameSession == null ||
                gameSession.Campaign == null ||
                gameSession.NarrativeStates.Count == 0 ||
                narrativeContent == null ||
                narrativeItemPrefab == null)
            {
                return false;
            }

            SynchronizeRows();
            if (!baselineInitialized || resetBaseline)
            {
                SnapshotAcknowledgedStates();
                acknowledgedDirectiveCount = gameSession.RecordedDirectiveNotes.Count;
                acknowledgedDirectiveTabCount = gameSession.RecordedDirectiveNotes.Count;
                pendingNarrativeTabChanges.Clear();
                baselineInitialized = true;
                UpdateCombinedBadge(0);
            }
            else
            {
                UpdateCombinedBadge(RefreshRowsAndFindChanges().Count);
            }

            RefreshTextPages();
            RefreshTabBadges();

            return true;
        }

        private void SynchronizeRows()
        {
            IReadOnlyList<NarrativeDefinition> narratives = gameSession.Campaign.Narratives;
            HashSet<NarrativeDefinition> campaignNarratives =
                new HashSet<NarrativeDefinition>(narratives);
            List<NarrativeDefinition> staleNarratives = new List<NarrativeDefinition>();
            foreach (NarrativeDefinition narrative in rows.Keys)
            {
                if (!campaignNarratives.Contains(narrative))
                {
                    staleNarratives.Add(narrative);
                }
            }

            foreach (NarrativeDefinition staleNarrative in staleNarratives)
            {
                NarrativeItemView staleRow = rows[staleNarrative];
                rows.Remove(staleNarrative);
                acknowledgedDisplayStates.Remove(staleNarrative);
                if (staleRow != null)
                {
                    staleRow.gameObject.SetActive(false);
                    Destroy(staleRow.gameObject);
                }
            }

            for (int index = 0; index < narratives.Count; index++)
            {
                NarrativeDefinition narrative = narratives[index];
                if (narrative == null)
                {
                    continue;
                }

                if (!rows.TryGetValue(narrative, out NarrativeItemView row))
                {
                    row = Instantiate(narrativeItemPrefab, narrativeContent);
                    row.name = $"Narrative_{narrative.name}";
                    rows.Add(narrative, row);
                }

                row.transform.SetSiblingIndex(index);
                DisplayCurrentState(narrative, row);

                if (baselineInitialized && !acknowledgedDisplayStates.ContainsKey(narrative))
                {
                    acknowledgedDisplayStates.Add(narrative, ResolveDisplayIdentity(narrative));
                }
            }
        }

        private List<NarrativeDefinition> RefreshRowsAndFindChanges()
        {
            SynchronizeRows();
            List<NarrativeDefinition> changedNarratives = new List<NarrativeDefinition>();
            foreach (NarrativeDefinition narrative in gameSession.Campaign.Narratives)
            {
                if (narrative == null)
                {
                    continue;
                }

                int currentIdentity = ResolveDisplayIdentity(narrative);
                if (
                    acknowledgedDisplayStates.TryGetValue(narrative, out int acknowledgedIdentity) &&
                    currentIdentity != acknowledgedIdentity)
                {
                    changedNarratives.Add(narrative);
                }
            }

            return changedNarratives;
        }

        private void HighlightAndAcknowledge(IReadOnlyList<NarrativeDefinition> changedNarratives)
        {
            foreach (NarrativeDefinition narrative in changedNarratives)
            {
                if (narrative != null && rows.TryGetValue(narrative, out NarrativeItemView row))
                {
                    row.PlayChangedHighlight();
                }
            }

            SnapshotAcknowledgedStates();
            acknowledgedDirectiveCount = gameSession.RecordedDirectiveNotes.Count;
            UpdateCombinedBadge(0);
        }

        private void SnapshotAcknowledgedStates()
        {
            acknowledgedDisplayStates.Clear();
            foreach (NarrativeDefinition narrative in gameSession.Campaign.Narratives)
            {
                if (narrative != null)
                {
                    acknowledgedDisplayStates.Add(narrative, ResolveDisplayIdentity(narrative));
                }
            }
        }

        private void DisplayCurrentState(NarrativeDefinition narrative, NarrativeItemView row)
        {
            NarrativeStateResolution resolution = Resolve(narrative);
            string displayedState =
                resolution.IsUnique &&
                resolution.State != null &&
                resolution.State.VisibleInNotebook
                    ? resolution.State.DisplayText
                    : neutralPlaceholder;
            row.Display(narrative.NotebookLabel, displayedState);
        }

        private int ResolveDisplayIdentity(NarrativeDefinition narrative)
        {
            return NarrativeStateResolver.GetNotebookDisplayStateIdentity(Resolve(narrative));
        }

        private NarrativeStateResolution Resolve(NarrativeDefinition narrative)
        {
            NarrativeRuntimeState runtimeState = gameSession.FindNarrativeState(narrative);
            return NarrativeStateResolver.Resolve(
                narrative,
                runtimeState == null ? narrative.InitialStrength : runtimeState.CurrentStrength);
        }

        private void UpdateBadge(int changedCategoryCount)
        {
            if (notificationBadge == null)
            {
                return;
            }

            notificationBadge.SetCount(changedCategoryCount);
            if (changedCategoryCount > 0)
            {
                notificationBadge.Show();
            }
            else
            {
                notificationBadge.Hide();
            }
        }

        private void UpdateCombinedBadge(int changedCategoryCount)
        {
            int newDirectiveCount = gameSession == null
                ? 0
                : Mathf.Max(
                    0,
                    gameSession.RecordedDirectiveNotes.Count - acknowledgedDirectiveCount);
            UpdateBadge(
                changedCategoryCount +
                newDirectiveCount +
                GetRestrictedWordsUnreadCount());
        }

        private void InitializePageButtons()
        {
            directivesButton?.Initialize(() => SelectPage(NotebookPage.Directives, true));
            restrictedWordsButton?.Initialize(() => SelectPage(NotebookPage.RestrictedWords, true));
            stateButton?.Initialize(() => SelectPage(NotebookPage.State, true));
            personalButton?.Initialize(() => SelectPage(NotebookPage.Personal, true));
        }

        private void SelectPage(NotebookPage page, bool acknowledgeTab)
        {
            selectedPage = page;
            directivesPage?.SetActive(page == NotebookPage.Directives);
            restrictedWordsPage?.SetActive(page == NotebookPage.RestrictedWords);
            statePage?.SetActive(page == NotebookPage.State);
            personalPage?.SetActive(page == NotebookPage.Personal);
            directivesButton?.SetSelected(page == NotebookPage.Directives);
            restrictedWordsButton?.SetSelected(page == NotebookPage.RestrictedWords);
            stateButton?.SetSelected(page == NotebookPage.State);
            personalButton?.SetSelected(page == NotebookPage.Personal);

            if (acknowledgeTab)
            {
                if (page == NotebookPage.Directives)
                {
                    acknowledgedDirectiveTabCount = gameSession == null
                        ? 0
                        : gameSession.RecordedDirectiveNotes.Count;
                }
                else if (page == NotebookPage.State)
                {
                    pendingNarrativeTabChanges.Clear();
                }
                else if (page == NotebookPage.RestrictedWords && gameSession != null)
                {
                    acknowledgedRestrictedWordsDayIndex = gameSession.CurrentDayIndex;
                }

                RefreshTabBadges();
                UpdateCombinedBadge(RefreshRowsAndFindChanges().Count);
            }
        }

        public void ShowNarrativeStateForTutorial()
        {
            SelectPage(NotebookPage.State, false);
        }

        public void ShowRecordedDirectivesForTutorial()
        {
            SelectPage(NotebookPage.Directives, true);
        }

        public void ShowRestrictedWordsForTutorial()
        {
            RefreshRestrictedWordsPage();
            SelectPage(NotebookPage.RestrictedWords, true);
        }

        public RectTransform DirectivesTabTransform => directivesButton == null
            ? null
            : directivesButton.transform as RectTransform;

        private void RefreshTabBadges()
        {
            int directiveCount = gameSession == null
                ? 0
                : Mathf.Max(
                    0,
                    gameSession.RecordedDirectiveNotes.Count - acknowledgedDirectiveTabCount);
            SetBadge(directivesTabBadge, directiveCount);
            SetBadge(restrictedWordsTabBadge, GetRestrictedWordsUnreadCount());
            SetBadge(narrativeTabBadge, pendingNarrativeTabChanges.Count);
        }

        private int GetRestrictedWordsUnreadCount()
        {
            if (
                gameSession == null ||
                !gameSession.DocumentsWorkUnlocked ||
                gameSession.CurrentDirective == null ||
                gameSession.CurrentDirective.LanguageRules.Count == 0 ||
                acknowledgedRestrictedWordsDayIndex == gameSession.CurrentDayIndex)
            {
                return 0;
            }

            foreach (DirectiveDefinition directive in gameSession.RecordedDirectiveNotes)
            {
                if (directive == gameSession.CurrentDirective)
                    return 1;
            }

            return 0;
        }

        private static void SetBadge(NotificationBadge badge, int count)
        {
            if (badge == null)
            {
                return;
            }

            badge.SetCount(count);
            if (count > 0)
            {
                badge.Show();
            }
            else
            {
                badge.Hide();
            }
        }

        private void RefreshTextPages()
        {
            RefreshDirectivePage();
            RefreshRestrictedWordsPage();
            RefreshPersonalPage();
        }

        private void RefreshDirectivePage()
        {
            if (directivesText == null || gameSession == null)
            {
                return;
            }

            IReadOnlyList<DirectiveDefinition> notes = gameSession.RecordedDirectiveNotes;
            if (notes.Count == 0)
            {
                directivesText.text = LocalizedContent.Get(
                    "UI", "ui.notebook.no_directives", emptyDirectivesText);
                return;
            }

            List<string> entries = new List<string>();
            for (int index = 0; index < notes.Count; index++)
            {
                DirectiveDefinition directive = notes[index];
                if (directive == null)
                {
                    continue;
                }

                string summary = string.IsNullOrWhiteSpace(directive.NotebookSummary)
                    ? directive.DesignerName
                    : directive.NotebookSummary.Trim();
                entries.Add($"{index + 1}. {summary}");
            }
            directivesText.text = string.Join("\n\n", entries);
        }

        private void RefreshPersonalPage()
        {
            if (personalText == null || gameSession == null || gameSession.Campaign == null)
            {
                return;
            }

            List<string> entries = new List<string>();
            int finalDay = Mathf.Min(
                gameSession.CurrentDayIndex,
                gameSession.Campaign.Days.Count - 1);
            for (int dayIndex = 0; dayIndex <= finalDay; dayIndex++)
            {
                DayDefinition day = gameSession.Campaign.Days[dayIndex];
                if (day != null && !string.IsNullOrWhiteSpace(day.PersonalNotebookEntry))
                {
                    entries.Add(LocalizedContent.Get(
                        "UI", "ui.notebook.day_entry", "DAY {0}\n{1}",
                        dayIndex + 1, day.PersonalNotebookEntry.Trim()));
                }
            }
            personalText.text = entries.Count == 0
                ? LocalizedContent.Get("UI", "ui.notebook.empty", "—")
                : string.Join("\n\n", entries);
        }

        private void RefreshRestrictedWordsPage()
        {
            if (restrictedWordsText == null || gameSession == null || gameSession.Campaign == null)
            {
                return;
            }

            if (!gameSession.DocumentsWorkUnlocked)
            {
                restrictedWordsText.text = LocalizedContent.Get(
                    "UI", "ui.notebook.documents_inactive",
                    "DOCUMENT REVIEW IS NOT ACTIVE TODAY.");
                return;
            }

            DirectiveDefinition current = gameSession.CurrentDirective;
            bool recorded = false;
            foreach (DirectiveDefinition directive in gameSession.RecordedDirectiveNotes)
            {
                if (directive == current)
                {
                    recorded = true;
                    break;
                }
            }
            if (current == null || !recorded)
            {
                restrictedWordsText.text = LocalizedContent.Get(
                    "UI", "ui.notebook.unread_policy", unreadPolicyText);
                return;
            }

            DateTime date = gameSession.Campaign
                .GetStartDateOrFallback()
                .AddDays(gameSession.CurrentDayIndex);
            List<string> summaries = new List<string>();
            for (int index = 0; index < current.LanguageRules.Count; index++)
            {
                LanguageRuleDefinition rule = current.LanguageRules[index];
                if (rule == null || string.IsNullOrWhiteSpace(rule.NotebookSummaryText))
                    continue;
                summaries.Add($"{summaries.Count + 1}. {rule.NotebookSummaryText.Trim()}");
            }

            restrictedWordsText.text = LocalizedContent.Get(
                "UI", "ui.notebook.restricted_policy",
                "RESTRICTED LANGUAGE\n{0}\n\n{1}",
                LocalizedContent.Get("UI", "ui.date.desktop", "{0:dd/MM/yyyy}", date),
                summaries.Count == 0
                    ? LocalizedContent.Get("UI", "ui.notebook.empty", "—")
                    : string.Join("\n\n", summaries));
        }

        private void HandleLocaleChanged()
        {
            if (!baselineInitialized)
                return;
            RefreshTextPages();
            RefreshRowsAndFindChanges();
        }
    }
}
