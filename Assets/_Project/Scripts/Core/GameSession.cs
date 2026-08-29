using System;
using System.Collections.Generic;
using ProjectTruth.Data;
using ProjectTruth.Gameplay;
using UnityEngine;

namespace ProjectTruth.Core
{
    [DisallowMultipleComponent]
    public sealed class GameSession : MonoBehaviour
    {
        private const int PrimaryStateMinimum = 0;
        private const int PrimaryStateMaximum = 100;

        [Header("Authored Campaign")]
        [SerializeField] private CampaignDefinition campaign;

        [Header("Current Content (Runtime Read-Only)")]
        [SerializeField] private DayDefinition currentDay;
        [SerializeField] private ReportData currentReport;
        [SerializeField] private int currentDayIndex = -1;
        [SerializeField] private int currentReportIndex = -1;
        [SerializeField] private int reportsCompletedToday;
        [SerializeField] private bool currentReportSeen;
        [SerializeField] private List<ReportData> currentDayReports = new List<ReportData>();
        [SerializeField] private List<int> currentDayReportPresentationMinutes = new List<int>();
        [SerializeField] private DirectiveDefinition currentDirective;

        [Header("Documents Gameplay (Runtime Read-Only)")]
        [SerializeField] private List<DocumentRuntimeState> currentDayDocuments =
            new List<DocumentRuntimeState>();
        [SerializeField] private int documentsPrintedToday;
        [SerializeField] private List<PrintedDocumentResult> pendingPrintedDocumentResults =
            new List<PrintedDocumentResult>();
        [SerializeField] private bool pendingDocumentResultsApplied;
        [SerializeField] private GameFailureReason pendingNewspaperFailureReason;
        [SerializeField] private DocumentScoringTuning documentScoring =
            new DocumentScoringTuning();

        [Header("Primary State (Runtime Read-Only)")]
        [SerializeField] private int publicTrust;
        [SerializeField] private int previousPublicTrust;
        [SerializeField] private int ministryLoyalty;
        [SerializeField] private int previousMinistryLoyalty;

        [Header("Session Collections (Runtime Read-Only)")]
        [SerializeField] private List<ReceivedMailEntry> receivedMail = new List<ReceivedMailEntry>();
        [SerializeField] private List<NarrativeRuntimeState> narrativeStates = new List<NarrativeRuntimeState>();
        [SerializeField] private List<PublishedPost> allPublishedPosts = new List<PublishedPost>();
        [SerializeField] private List<DirectiveDefinition> recordedDirectiveNotes =
            new List<DirectiveDefinition>();

        [Header("Progress Flags (Runtime Read-Only)")]
        [SerializeField] private bool canEndDay;
        [SerializeField] private bool isCampaignComplete;
        [SerializeField] private bool isGameOver;
        [SerializeField] private GameFailureReason failureReason;
        [SerializeField] private bool trustLowWarningSent;
        [SerializeField] private bool loyaltyLowWarningSent;
        [SerializeField] private int directiveViolationCount;
        [SerializeField] private bool firstDirectiveWarningSent;
        [SerializeField] private bool finalDirectiveWarningSent;
        [SerializeField] private bool highTrustMailSent;
        [SerializeField] private bool highLoyaltyMailSent;

        private readonly HashSet<int> directiveReceivedDayIndexes = new HashSet<int>();
        private readonly HashSet<int> startMailReceivedDayIndexes = new HashSet<int>();
        private readonly List<List<ReportData>> resolvedDayReports = new List<List<ReportData>>();
        private readonly List<DirectiveDefinition> resolvedDirectives = new List<DirectiveDefinition>();
        private readonly List<List<int>> resolvedReportPresentationMinutes = new List<List<int>>();
        private readonly List<List<DocumentRuntimeState>> resolvedDayDocuments =
            new List<List<DocumentRuntimeState>>();
        private readonly List<TopNewsDefinition> resolvedTopNews = new List<TopNewsDefinition>();

        public event Action<int, int> PublicTrustChanged;
        public event Action<int, int> MinistryLoyaltyChanged;
        public event Action<DayDefinition, int> DayChanged;
        public event Action<ReportData, int> ReportChanged;
        public event Action<bool> CurrentReportSeenChanged;
        public event Action<NarrativeDefinition, int, int> NarrativeChanged;
        public event Action<ReceivedMailEntry> MailReceived;
        public event Action<ReceivedMailEntry> MailReadStateChanged;
        public event Action<int> UnreadMailCountChanged;
        public event Action<bool> CanEndDayChanged;
        public event Action CampaignCompleted;
        public event Action<PublishedPost> PublishedPostAdded;
        public event Action<PublicationResult> PublicationApplied;
        public event Action<DirectiveDefinition> DirectiveNotebookEntryRecorded;
        public event Action CurrentDocumentsChanged;
        public event Action<DocumentRuntimeState> DocumentStateChanged;
        public event Action<DocumentRuntimeState, DocumentEvaluationResult> DocumentPrinted;
        public event Action<DocumentEvaluationResult> DocumentEvaluationApplied;
        public event Action<GameFailureReason> GameOver;
        public event Action SessionReset;

        public CampaignDefinition Campaign => campaign;
        public DayDefinition CurrentDay => currentDay;
        public ReportData CurrentReport => currentReport;
        public int CurrentDayIndex => currentDayIndex;
        public int CurrentReportIndex => currentReportIndex;
        public IReadOnlyList<ReportData> CurrentDayReports => currentDayReports;
        public IReadOnlyList<DirectiveDefinition> RecordedDirectiveNotes => recordedDirectiveNotes;
        public DirectiveDefinition CurrentDirective => currentDirective;
        public TopNewsDefinition CurrentTopNews =>
            currentDayIndex >= 0 && currentDayIndex < resolvedTopNews.Count
                ? resolvedTopNews[currentDayIndex]
                : null;
        public IReadOnlyList<DocumentRuntimeState> CurrentDayDocuments => currentDayDocuments;
        public IReadOnlyList<PrintedDocumentResult> PendingPrintedDocumentResults =>
            pendingPrintedDocumentResults;
        public bool PendingDocumentResultsApplied => pendingDocumentResultsApplied;
        public GameFailureReason PendingNewspaperFailureReason => pendingNewspaperFailureReason;
        public int DocumentsPrintedToday => documentsPrintedToday;
        public bool DocumentsWorkUnlocked => currentDay != null && currentDay.DocumentsToProcess > 0;
        public int ReportsCompletedToday => reportsCompletedToday;
        public bool CurrentReportSeen => currentReportSeen;
        public int PublicTrust => publicTrust;
        public int PreviousPublicTrust => previousPublicTrust;
        public int MinistryLoyalty => ministryLoyalty;
        public int PreviousMinistryLoyalty => previousMinistryLoyalty;
        public IReadOnlyList<ReceivedMailEntry> ReceivedMail => receivedMail;
        public int UnreadMailCount
        {
            get
            {
                int count = 0;
                foreach (ReceivedMailEntry entry in receivedMail)
                {
                    if (entry != null && !entry.IsRead)
                    {
                        count++;
                    }
                }

                return count;
            }
        }
        public int RemainingReportsToday => Mathf.Max(
            0,
            currentDayReports.Count - reportsCompletedToday);
        public IReadOnlyList<NarrativeRuntimeState> NarrativeStates => narrativeStates;
        public IReadOnlyList<PublishedPost> AllPublishedPosts => allPublishedPosts;
        public bool HasMoreReports =>
            currentDay != null &&
            currentReportIndex >= 0 &&
            currentReportIndex < currentDayReports.Count;
        public bool CanEndDay => canEndDay;
        public bool IsCampaignComplete => isCampaignComplete;
        public bool IsGameOver => isGameOver;
        public GameFailureReason FailureReason => failureReason;
        public bool TrustLowWarningSent => trustLowWarningSent;
        public bool LoyaltyLowWarningSent => loyaltyLowWarningSent;
        public int DirectiveViolationCount => directiveViolationCount;
        public bool HighTrustMailSent => highTrustMailSent;
        public bool HighLoyaltyMailSent => highLoyaltyMailSent;

        public bool IsDocumentWorkActiveForDay(int dayIndex)
        {
            return
                campaign != null &&
                dayIndex >= 0 &&
                dayIndex < campaign.Days.Count &&
                campaign.Days[dayIndex] != null &&
                campaign.Days[dayIndex].DocumentsToProcess > 0;
        }

        public bool StartNewGame()
        {
            ResetRuntimeState();
            SessionReset?.Invoke();

            if (campaign == null)
            {
                Debug.LogError("GameSession cannot start because no CampaignDefinition is assigned.", this);
                return false;
            }

            publicTrust = Mathf.Clamp(
                campaign.StartingPublicTrust,
                PrimaryStateMinimum,
                PrimaryStateMaximum);
            previousPublicTrust = publicTrust;
            ministryLoyalty = Mathf.Clamp(
                campaign.StartingMinistryLoyalty,
                PrimaryStateMinimum,
                PrimaryStateMaximum);
            previousMinistryLoyalty = ministryLoyalty;

            InitializeNarratives();
            ResolveCampaignSchedule();

            if (campaign.Days.Count == 0)
            {
                isCampaignComplete = true;
                CampaignCompleted?.Invoke();
                return true;
            }

            currentDayIndex = 0;
            currentDay = campaign.Days[currentDayIndex];
            DayChanged?.Invoke(currentDay, currentDayIndex);
            return StartDay();
        }

        public void ResetToUnstarted()
        {
            ResetRuntimeState();
            SessionReset?.Invoke();
            CurrentDocumentsChanged?.Invoke();
            ReportChanged?.Invoke(null, -1);
            CanEndDayChanged?.Invoke(false);
        }

        public bool StartDay()
        {
            if (campaign == null || isCampaignComplete || isGameOver || currentDay == null)
            {
                return false;
            }

            currentReportIndex = 0;
            reportsCompletedToday = 0;
            documentsPrintedToday = 0;
            pendingPrintedDocumentResults.Clear();
            pendingDocumentResultsApplied = false;
            pendingNewspaperFailureReason = GameFailureReason.None;
            currentDayReports.Clear();
            currentDayReportPresentationMinutes.Clear();
            currentDayDocuments.Clear();
            if (currentDayIndex >= 0 && currentDayIndex < resolvedDayReports.Count)
            {
                currentDayReports.AddRange(resolvedDayReports[currentDayIndex]);
            }
            if (currentDayIndex >= 0 && currentDayIndex < resolvedReportPresentationMinutes.Count)
            {
                currentDayReportPresentationMinutes.AddRange(
                    resolvedReportPresentationMinutes[currentDayIndex]);
            }

            currentDirective = currentDayIndex >= 0 && currentDayIndex < resolvedDirectives.Count
                ? resolvedDirectives[currentDayIndex]
                : null;
            if (currentDayIndex >= 0 && currentDayIndex < resolvedDayDocuments.Count)
            {
                currentDayDocuments.AddRange(resolvedDayDocuments[currentDayIndex]);
                foreach (DocumentRuntimeState document in currentDayDocuments)
                    if (document != null && document.Printed) documentsPrintedToday++;
            }

            if (startMailReceivedDayIndexes.Add(currentDayIndex))
            {
                foreach (MailMessageData message in currentDay.StartOfDayMail)
                {
                    ReceiveMail(message);
                }
            }

            MailMessageData directiveMail = currentDirective == null
                ? null
                : currentDirective.MailMessage;
            if (directiveReceivedDayIndexes.Add(currentDayIndex) && directiveMail != null)
            {
                ReceiveMail(directiveMail, currentDirective);
            }

            UpdateCurrentReport();
            CurrentDocumentsChanged?.Invoke();
            UpdateCanEndDay();
            return true;
        }

        public bool AdvanceReport()
        {
            if (isCampaignComplete || isGameOver || currentDay == null || !HasMoreReports)
            {
                return false;
            }

            reportsCompletedToday = Mathf.Min(
                reportsCompletedToday + 1,
                currentDayReports.Count);
            currentReportIndex++;
            UpdateCurrentReport();
            UpdateCanEndDay();
            return true;
        }

        public bool EndDay()
        {
            if (campaign == null || isCampaignComplete || isGameOver || !canEndDay)
            {
                return false;
            }

            int nextDayIndex = currentDayIndex + 1;
            if (nextDayIndex >= campaign.Days.Count)
            {
                isCampaignComplete = true;
                currentReport = null;
                currentDayDocuments.Clear();
                CurrentDocumentsChanged?.Invoke();
                SetCurrentReportSeen(false);
                ReportChanged?.Invoke(currentReport, currentReportIndex);
                CampaignCompleted?.Invoke();
                return true;
            }

            currentDayIndex = nextDayIndex;
            currentDay = campaign.Days[currentDayIndex];
            DayChanged?.Invoke(currentDay, currentDayIndex);
            return StartDay();
        }

        public bool ApplyTrustChange(int amount)
        {
            int nextValue = ClampPrimaryStateChange(publicTrust, amount);
            previousPublicTrust = publicTrust;

            if (nextValue == publicTrust)
            {
                return false;
            }

            publicTrust = nextValue;
            PublicTrustChanged?.Invoke(previousPublicTrust, publicTrust);
            return true;
        }

        public bool ApplyLoyaltyChange(int amount)
        {
            int nextValue = ClampPrimaryStateChange(ministryLoyalty, amount);
            previousMinistryLoyalty = ministryLoyalty;

            if (nextValue == ministryLoyalty)
            {
                return false;
            }

            ministryLoyalty = nextValue;
            MinistryLoyaltyChanged?.Invoke(previousMinistryLoyalty, ministryLoyalty);
            return true;
        }

        public bool MarkDocumentOpened(DocumentRuntimeState document)
        {
            if (!IsCurrentDocument(document) || document.Printed)
                return false;
            bool changed = document.MarkOpened();
            if (changed)
                DocumentStateChanged?.Invoke(document);
            return true;
        }

        public bool TryEditDocument(
            DocumentRuntimeState document,
            int segmentIndex,
            DocumentSegmentEditState editState)
        {
            if (!IsCurrentDocument(document) || document.Printed || isGameOver || isCampaignComplete)
                return false;
            if (!document.TryEdit(segmentIndex, editState))
                return false;
            DocumentStateChanged?.Invoke(document);
            return true;
        }

        public bool TryRevertDocument(DocumentRuntimeState document, int segmentIndex)
        {
            if (!IsCurrentDocument(document) || document.Printed || isGameOver || isCampaignComplete)
                return false;
            if (!document.TryRevert(segmentIndex))
                return false;
            DocumentStateChanged?.Invoke(document);
            return true;
        }

        public bool TryPrintDocument(
            DocumentRuntimeState document,
            out DocumentEvaluationResult result,
            out string failureMessage)
        {
            result = null;
            failureMessage = string.Empty;
            if (document == null)
            {
                failureMessage = "Document runtime state is missing.";
                return false;
            }
            if (!IsCurrentDocument(document))
            {
                failureMessage = "The Document is not assigned to the current Day.";
                return false;
            }
            if (document.Printed)
            {
                failureMessage = "The Document has already been printed.";
                return false;
            }
            if (isGameOver || isCampaignComplete || currentDay == null || !DocumentsWorkUnlocked)
            {
                failureMessage = "The session cannot accept a Document now.";
                return false;
            }

            result = new DocumentEvaluator().Calculate(
                document,
                currentDirective,
                currentDayIndex,
                documentScoring);
            if (!document.MarkPrinted())
            {
                result = null;
                failureMessage = "The Document could not be finalized.";
                return false;
            }

            PrintedDocumentResult frozenResult = new PrintedDocumentResult(
                document,
                result,
                currentDirective,
                pendingPrintedDocumentResults.Count);
            pendingPrintedDocumentResults.Add(frozenResult);
            documentsPrintedToday = Mathf.Min(
                documentsPrintedToday + 1,
                currentDayDocuments.Count);
            DocumentStateChanged?.Invoke(document);
            DocumentPrinted?.Invoke(document, result);

            UpdateCanEndDay();
            return true;
        }

        public bool ApplyPendingDocumentResultsForNewspaper()
        {
            if (
                pendingDocumentResultsApplied ||
                currentDay == null ||
                currentDayDocuments.Count == 0 ||
                pendingPrintedDocumentResults.Count != currentDayDocuments.Count)
            {
                return false;
            }

            pendingPrintedDocumentResults.Sort(
                (left, right) => left.PrintedOrder.CompareTo(right.PrintedOrder));
            foreach (PrintedDocumentResult frozenResult in pendingPrintedDocumentResults)
            {
                if (frozenResult == null || !frozenResult.MarkApplied())
                    continue;
                ApplyTrustChange(frozenResult.TrustDelta);
                ApplyLoyaltyChange(frozenResult.LoyaltyDelta);
                if (frozenResult.ViolatedDirective)
                    directiveViolationCount++;
                DocumentEvaluationApplied?.Invoke(frozenResult.Evaluation);
            }

            pendingDocumentResultsApplied = true;
            EvaluateDirectiveWarnings();
            EvaluateLowStatWarnings();
            EvaluateHighStatMail();
            pendingNewspaperFailureReason = DetermineFailureReason();
            return true;
        }

        public bool CommitPendingNewspaperFailure()
        {
            if (pendingNewspaperFailureReason == GameFailureReason.None || isGameOver)
                return false;
            isGameOver = true;
            failureReason = pendingNewspaperFailureReason;
            canEndDay = false;
            CanEndDayChanged?.Invoke(false);
            GameOver?.Invoke(failureReason);
            return true;
        }

        public bool ModifyNarrative(NarrativeDefinition narrative, int amount)
        {
            if (narrative == null)
            {
                return false;
            }

            NarrativeRuntimeState runtimeState = FindNarrativeState(narrative);
            if (runtimeState == null || !runtimeState.ApplyChange(amount, out int previousStrength))
            {
                return false;
            }

            NarrativeChanged?.Invoke(narrative, previousStrength, runtimeState.CurrentStrength);
            return true;
        }

        public NarrativeRuntimeState FindNarrativeState(NarrativeDefinition narrative)
        {
            foreach (NarrativeRuntimeState state in narrativeStates)
            {
                if (state.Definition == narrative)
                {
                    return state;
                }
            }

            return null;
        }

        public bool ReceiveMail(
            MailMessageData message,
            DirectiveDefinition sourceDirective = null)
        {
            if (message == null)
            {
                return false;
            }

            ReceivedMailEntry entry = new ReceivedMailEntry(
                message,
                currentDayIndex,
                sourceDirective);
            receivedMail.Add(entry);
            MailReceived?.Invoke(entry);
            UnreadMailCountChanged?.Invoke(UnreadMailCount);
            return true;
        }

        public bool MarkMailAsRead(ReceivedMailEntry entry)
        {
            if (entry == null || !receivedMail.Contains(entry) || !entry.MarkAsRead())
            {
                return false;
            }

            MailReadStateChanged?.Invoke(entry);
            UnreadMailCountChanged?.Invoke(UnreadMailCount);
            RecordDirectiveNotebookEntry(entry.SourceDirective);
            return true;
        }

        public int GetCurrentReportPresentationMinutes()
        {
            return currentReportIndex >= 0 &&
                currentReportIndex < currentDayReportPresentationMinutes.Count
                    ? currentDayReportPresentationMinutes[currentReportIndex]
                    : 8 * 60;
        }

        public bool MarkMailAsViewed(ReceivedMailEntry entry)
        {
            if (entry == null || !receivedMail.Contains(entry))
            {
                return false;
            }

            entry.MarkAsViewed();
            return true;
        }

        public bool MarkCurrentReportSeen()
        {
            if (currentReport == null || currentReportSeen)
            {
                return false;
            }

            SetCurrentReportSeen(true);
            return true;
        }

        public bool ApplyPublication(PublicationResult result)
        {
            return TryApplyPublication(result, out _);
        }

        public bool TryApplyPublication(PublicationResult result, out string failureMessage)
        {
            failureMessage = ValidatePublicationApplication(result);
            if (!string.IsNullOrEmpty(failureMessage))
            {
                return false;
            }

            ApplyTrustChange(result.FinalTrustDelta);
            ApplyLoyaltyChange(result.FinalLoyaltyDelta);

            foreach (NarrativePublicationChange change in result.NarrativeChanges)
            {
                if (change.StrengthChange != 0)
                {
                    ModifyNarrative(change.Narrative, change.StrengthChange);
                }
            }

            PublishedPost post = new PublishedPost(
                result.Headline,
                result.Body,
                result.PublishedChoices,
                currentDayIndex,
                GetNextPublicationOrderForCurrentDay(),
                currentDay,
                result.SourceReport,
                result.FinalTrustDelta,
                result.FinalLoyaltyDelta,
                result.TriggeredConditionConsequences);
            allPublishedPosts.Add(post);
            PublishedPostAdded?.Invoke(post);

            if (result.PublicationViolatedDirective)
            {
                directiveViolationCount++;
            }

            EvaluateFailureState();
            if (!isGameOver)
            {
                EvaluateDirectiveWarnings();
                EvaluateLowStatWarnings();
                EvaluateHighStatMail();
                AdvanceReport();
            }

            PublicationApplied?.Invoke(result);
            return true;
        }

        private void InitializeNarratives()
        {
            HashSet<NarrativeDefinition> initializedDefinitions = new HashSet<NarrativeDefinition>();
            foreach (NarrativeDefinition definition in campaign.Narratives)
            {
                if (definition != null && initializedDefinitions.Add(definition))
                {
                    narrativeStates.Add(new NarrativeRuntimeState(definition));
                }
            }
        }

        private void UpdateCurrentReport()
        {
            currentReport = HasMoreReports
                ? currentDayReports[currentReportIndex]
                : null;
            SetCurrentReportSeen(false);
            ReportChanged?.Invoke(currentReport, currentReportIndex);
        }

        private void UpdateCanEndDay()
        {
            bool nextCanEndDay =
                currentDay != null &&
                reportsCompletedToday >= currentDayReports.Count &&
                documentsPrintedToday >= currentDayDocuments.Count;

            if (nextCanEndDay == canEndDay)
            {
                return;
            }

            canEndDay = nextCanEndDay;
            CanEndDayChanged?.Invoke(canEndDay);
        }

        private void ResetRuntimeState()
        {
            currentDay = null;
            currentReport = null;
            currentDayIndex = -1;
            currentReportIndex = -1;
            reportsCompletedToday = 0;
            currentReportSeen = false;
            currentDayReports.Clear();
            currentDayReportPresentationMinutes.Clear();
            currentDirective = null;
            currentDayDocuments.Clear();
            documentsPrintedToday = 0;
            pendingPrintedDocumentResults.Clear();
            pendingDocumentResultsApplied = false;
            pendingNewspaperFailureReason = GameFailureReason.None;
            publicTrust = 0;
            previousPublicTrust = 0;
            ministryLoyalty = 0;
            previousMinistryLoyalty = 0;
            receivedMail.Clear();
            narrativeStates.Clear();
            allPublishedPosts.Clear();
            recordedDirectiveNotes.Clear();
            directiveReceivedDayIndexes.Clear();
            startMailReceivedDayIndexes.Clear();
            resolvedDayReports.Clear();
            resolvedDirectives.Clear();
            resolvedReportPresentationMinutes.Clear();
            resolvedDayDocuments.Clear();
            resolvedTopNews.Clear();
            canEndDay = false;
            isCampaignComplete = false;
            isGameOver = false;
            failureReason = GameFailureReason.None;
            trustLowWarningSent = false;
            loyaltyLowWarningSent = false;
            directiveViolationCount = 0;
            firstDirectiveWarningSent = false;
            finalDirectiveWarningSent = false;
            highTrustMailSent = false;
            highLoyaltyMailSent = false;
        }

        private bool IsCurrentDocument(DocumentRuntimeState document)
        {
            return document != null && currentDayDocuments.Contains(document);
        }

        private void EvaluateFailureState()
        {
            GameFailureReason nextReason = DetermineFailureReason();

            if (nextReason == GameFailureReason.None)
            {
                return;
            }

            isGameOver = true;
            failureReason = nextReason;
            if (canEndDay)
            {
                canEndDay = false;
                CanEndDayChanged?.Invoke(false);
            }

            GameOver?.Invoke(failureReason);
        }

        private GameFailureReason DetermineFailureReason()
        {
            if (publicTrust == 0 && ministryLoyalty == 0)
                return GameFailureReason.BothZero;
            if (publicTrust == 0)
                return GameFailureReason.PublicTrustZero;
            if (ministryLoyalty == 0)
                return GameFailureReason.MinistryLoyaltyZero;
            if (directiveViolationCount >= 12)
                return GameFailureReason.DirectiveNoncompliance;
            return GameFailureReason.None;
        }

        private void EvaluateLowStatWarnings()
        {
            if (publicTrust < 20 && !trustLowWarningSent)
            {
                trustLowWarningSent = true;
                ReceiveMail(campaign.LowPublicTrustWarning);
            }

            if (ministryLoyalty < 20 && !loyaltyLowWarningSent)
            {
                loyaltyLowWarningSent = true;
                ReceiveMail(campaign.LowMinistryLoyaltyWarning);
            }
        }

        private void EvaluateDirectiveWarnings()
        {
            if (directiveViolationCount >= 3 && !firstDirectiveWarningSent)
            {
                firstDirectiveWarningSent = true;
                ReceiveMail(campaign.FirstDirectiveWarning);
            }

            if (directiveViolationCount >= 8 && !finalDirectiveWarningSent)
            {
                finalDirectiveWarningSent = true;
                ReceiveMail(campaign.FinalDirectiveWarning);
            }
        }

        private void EvaluateHighStatMail()
        {
            if (publicTrust > 80 && !highTrustMailSent)
            {
                highTrustMailSent = true;
                ReceiveMail(campaign.HighPublicTrustMail);
            }

            if (ministryLoyalty > 80 && !highLoyaltyMailSent)
            {
                highLoyaltyMailSent = true;
                ReceiveMail(campaign.HighMinistryLoyaltyMail);
            }
        }

        private void ResolveCampaignSchedule()
        {
            System.Random random = new System.Random(Guid.NewGuid().GetHashCode());
            Dictionary<ReportPoolDefinition, List<ReportData>> shuffledPools =
                new Dictionary<ReportPoolDefinition, List<ReportData>>();
            Dictionary<ReportPoolDefinition, int> poolOffsets =
                new Dictionary<ReportPoolDefinition, int>();

            foreach (DayDefinition day in campaign.Days)
            {
                List<ReportData> scheduled = new List<ReportData>();
                if (day != null && day.ReportPool != null)
                {
                    if (!shuffledPools.TryGetValue(day.ReportPool, out List<ReportData> pool))
                    {
                        pool = new List<ReportData>();
                        HashSet<ReportData> unique = new HashSet<ReportData>();
                        foreach (ReportData report in day.ReportPool.Reports)
                        {
                            if (report != null && unique.Add(report))
                            {
                                pool.Add(report);
                            }
                        }

                        Shuffle(pool, random);
                        shuffledPools.Add(day.ReportPool, pool);
                        poolOffsets.Add(day.ReportPool, 0);
                    }

                    int offset = poolOffsets[day.ReportPool];
                    int available = Math.Max(0, pool.Count - offset);
                    int drawCount = Math.Min(day.ReportsToDraw, available);
                    for (int index = 0; index < drawCount; index++)
                    {
                        scheduled.Add(pool[offset + index]);
                    }

                    poolOffsets[day.ReportPool] = offset + drawCount;
                    if (drawCount < day.ReportsToDraw)
                    {
                        Debug.LogError(
                            $"Report Pool '{day.ReportPool.name}' cannot satisfy Day '{day.name}' draw count.",
                            day);
                    }
                }
                else if (day != null)
                {
                    Debug.LogError($"Day '{day.name}' has no Report Pool assigned.", day);
                }

                resolvedDayReports.Add(scheduled);

                resolvedReportPresentationMinutes.Add(
                    BuildReportPresentationSchedule(scheduled.Count));
            }

            ResolveTopNewsSchedule(random);

            List<DirectiveDefinition> directives = new List<DirectiveDefinition>();
            HashSet<DirectiveDefinition> uniqueDirectives = new HashSet<DirectiveDefinition>();
            foreach (DirectiveDefinition directive in campaign.Directives)
            {
                if (directive != null && uniqueDirectives.Add(directive))
                {
                    directives.Add(directive);
                }
            }

            resolvedDirectives.Clear();
            for (int dayIndex = 0; dayIndex < campaign.Days.Count; dayIndex++)
                resolvedDirectives.Add(null);

            List<int> directiveSelectionOrder = BuildDirectiveSelectionOrder();
            if (TryResolveDirectiveAndDocumentSchedule(
                random,
                directives,
                directiveSelectionOrder,
                0,
                new HashSet<DirectiveDefinition>()))
            {
                return;
            }

            Debug.LogError(
                $"Campaign '{campaign.name}' could not produce a valid staged Directive and " +
                "Document schedule. Using the safest available fallback.",
                campaign);
            ResolveDirectiveScheduleFallback(directives);
            ResolveDocumentScheduleFallback();
        }

        private List<int> BuildDirectiveSelectionOrder()
        {
            List<int> documentDays = new List<int>();
            List<int> nonDocumentDays = new List<int>();
            for (int dayIndex = campaign.Days.Count - 1; dayIndex >= 0; dayIndex--)
            {
                DayDefinition day = campaign.Days[dayIndex];
                if (day != null && day.DocumentsToProcess > 0)
                    documentDays.Add(dayIndex);
                else
                    nonDocumentDays.Add(dayIndex);
            }
            documentDays.AddRange(nonDocumentDays);
            return documentDays;
        }

        private bool TryResolveDirectiveAndDocumentSchedule(
            System.Random random,
            IReadOnlyList<DirectiveDefinition> directives,
            IReadOnlyList<int> selectionOrder,
            int selectionIndex,
            HashSet<DirectiveDefinition> usedDirectives)
        {
            if (selectionIndex >= selectionOrder.Count)
                return ResolveDocumentSchedule(random);

            int dayIndex = selectionOrder[selectionIndex];
            List<DirectiveDefinition> candidates = new List<DirectiveDefinition>();
            foreach (DirectiveDefinition directive in directives)
            {
                if (
                    directive != null &&
                    !usedDirectives.Contains(directive) &&
                    CanDirectiveCoverDay(directive, dayIndex))
                {
                    candidates.Add(directive);
                }
            }
            Shuffle(candidates, random);

            foreach (DirectiveDefinition directive in candidates)
            {
                resolvedDirectives[dayIndex] = directive;
                usedDirectives.Add(directive);
                if (TryResolveDirectiveAndDocumentSchedule(
                    random,
                    directives,
                    selectionOrder,
                    selectionIndex + 1,
                    usedDirectives))
                {
                    return true;
                }
                usedDirectives.Remove(directive);
                resolvedDirectives[dayIndex] = null;
            }
            return false;
        }

        private bool CanDirectiveCoverDay(DirectiveDefinition directive, int dayIndex)
        {
            DayDefinition day = dayIndex >= 0 && dayIndex < campaign.Days.Count
                ? campaign.Days[dayIndex]
                : null;
            int requested = day == null ? 0 : day.DocumentsToProcess;
            if (requested <= 0)
                return true;

            HashSet<DocumentDefinition> allowedDocuments =
                new HashSet<DocumentDefinition>(campaign.GetDocumentPoolForDay(dayIndex));
            List<DocumentDefinition> candidates = new List<DocumentDefinition>();
            HashSet<DocumentDefinition> uniqueCandidates = new HashSet<DocumentDefinition>();
            foreach (DocumentDefinition document in directive.CompatibleDocuments)
            {
                if (
                    document != null &&
                    allowedDocuments.Contains(document) &&
                    uniqueCandidates.Add(document))
                {
                    candidates.Add(document);
                }
            }

            HashSet<LanguageRuleDefinition> activeRules = new HashSet<LanguageRuleDefinition>();
            foreach (LanguageRuleDefinition rule in directive.LanguageRules)
                if (rule != null) activeRules.Add(rule);
            return FindCoveringDocumentCombination(
                candidates,
                activeRules,
                requested,
                0,
                new List<DocumentDefinition>());
        }

        private void ResolveDirectiveScheduleFallback(IReadOnlyList<DirectiveDefinition> directives)
        {
            resolvedDirectives.Clear();
            HashSet<DirectiveDefinition> used = new HashSet<DirectiveDefinition>();
            for (int dayIndex = 0; dayIndex < campaign.Days.Count; dayIndex++)
            {
                DirectiveDefinition selected = null;
                foreach (DirectiveDefinition directive in directives)
                {
                    if (directive != null && used.Add(directive))
                    {
                        selected = directive;
                        break;
                    }
                }
                resolvedDirectives.Add(selected);
            }
        }

        private bool ResolveDocumentSchedule(System.Random random)
        {
            List<List<DocumentDefinition>> scheduledDocuments =
                new List<List<DocumentDefinition>>(campaign.Days.Count);
            for (int dayIndex = 0; dayIndex < campaign.Days.Count; dayIndex++)
                scheduledDocuments.Add(new List<DocumentDefinition>());

            Dictionary<DocumentDefinition, int> documentIndexes =
                new Dictionary<DocumentDefinition, int>();
            foreach (DocumentDefinition document in campaign.Documents)
            {
                if (document != null && !documentIndexes.ContainsKey(document))
                    documentIndexes.Add(document, documentIndexes.Count);
            }
            HashSet<ulong> failedStates = new HashSet<ulong>();
            if (TryResolveDocumentSchedule(
                0,
                random,
                0UL,
                scheduledDocuments,
                documentIndexes,
                failedStates))
            {
                foreach (List<DocumentDefinition> dayDocuments in scheduledDocuments)
                {
                    List<DocumentRuntimeState> runtimeStates = new List<DocumentRuntimeState>();
                    foreach (DocumentDefinition document in dayDocuments)
                        runtimeStates.Add(new DocumentRuntimeState(document));
                    resolvedDayDocuments.Add(runtimeStates);
                }
                return true;
            }

            return false;
        }

        private bool TryResolveDocumentSchedule(
            int dayIndex,
            System.Random random,
            ulong usedDocumentMask,
            List<List<DocumentDefinition>> scheduledDocuments,
            Dictionary<DocumentDefinition, int> documentIndexes,
            HashSet<ulong> failedStates)
        {
            if (dayIndex >= campaign.Days.Count)
                return true;

            ulong stateKey = ((ulong)(byte)dayIndex << 56) |
                (usedDocumentMask & 0x00FFFFFFFFFFFFFFUL);
            if (failedStates.Contains(stateKey))
                return false;

            DayDefinition day = campaign.Days[dayIndex];
            int requested = day == null ? 0 : day.DocumentsToProcess;
            if (requested <= 0)
            {
                bool remainingResolved = TryResolveDocumentSchedule(
                    dayIndex + 1,
                    random,
                    usedDocumentMask,
                    scheduledDocuments,
                    documentIndexes,
                    failedStates);
                if (!remainingResolved) failedStates.Add(stateKey);
                return remainingResolved;
            }

            DirectiveDefinition directive = dayIndex < resolvedDirectives.Count
                ? resolvedDirectives[dayIndex]
                : null;
            if (directive == null)
            {
                failedStates.Add(stateKey);
                return false;
            }

            HashSet<LanguageRuleDefinition> activeRules = new HashSet<LanguageRuleDefinition>();
            foreach (LanguageRuleDefinition rule in directive.LanguageRules)
                if (rule != null) activeRules.Add(rule);

            List<DocumentDefinition> candidates = new List<DocumentDefinition>();
            HashSet<DocumentDefinition> uniqueCandidates = new HashSet<DocumentDefinition>();
            HashSet<DocumentDefinition> allowedDocuments = new HashSet<DocumentDefinition>();
            foreach (DocumentDefinition document in campaign.GetDocumentPoolForDay(dayIndex))
                if (document != null) allowedDocuments.Add(document);
            foreach (DocumentDefinition document in directive.CompatibleDocuments)
            {
                if (
                    document != null &&
                    allowedDocuments.Contains(document) &&
                    documentIndexes.TryGetValue(document, out int documentIndex) &&
                    documentIndex < 56 &&
                    (usedDocumentMask & (1UL << documentIndex)) == 0UL &&
                    uniqueCandidates.Add(document))
                {
                    candidates.Add(document);
                }
            }
            Shuffle(candidates, random);

            bool resolved = TrySelectDocumentsForDay(
                dayIndex,
                candidates,
                activeRules,
                requested,
                0,
                new List<DocumentDefinition>(),
                random,
                usedDocumentMask,
                scheduledDocuments,
                documentIndexes,
                failedStates);
            if (!resolved) failedStates.Add(stateKey);
            return resolved;
        }

        private bool TrySelectDocumentsForDay(
            int dayIndex,
            IReadOnlyList<DocumentDefinition> candidates,
            HashSet<LanguageRuleDefinition> activeRules,
            int requested,
            int startIndex,
            List<DocumentDefinition> selected,
            System.Random random,
            ulong usedDocumentMask,
            List<List<DocumentDefinition>> scheduledDocuments,
            Dictionary<DocumentDefinition, int> documentIndexes,
            HashSet<ulong> failedStates)
        {
            if (selected.Count == requested)
            {
                if (!CoversAllRules(selected, activeRules))
                    return false;

                ulong nextUsedMask = usedDocumentMask;
                foreach (DocumentDefinition document in selected)
                    nextUsedMask |= 1UL << documentIndexes[document];
                scheduledDocuments[dayIndex].AddRange(selected);

                if (TryResolveDocumentSchedule(
                    dayIndex + 1,
                    random,
                    nextUsedMask,
                    scheduledDocuments,
                    documentIndexes,
                    failedStates))
                {
                    return true;
                }

                scheduledDocuments[dayIndex].Clear();
                return false;
            }

            int remainingNeeded = requested - selected.Count;
            if (candidates.Count - startIndex < remainingNeeded)
                return false;

            for (int index = startIndex; index < candidates.Count; index++)
            {
                selected.Add(candidates[index]);
                if (TrySelectDocumentsForDay(
                    dayIndex,
                    candidates,
                    activeRules,
                    requested,
                    index + 1,
                    selected,
                    random,
                    usedDocumentMask,
                    scheduledDocuments,
                    documentIndexes,
                    failedStates))
                {
                    return true;
                }
                selected.RemoveAt(selected.Count - 1);
            }
            return false;
        }

        private void ResolveDocumentScheduleFallback()
        {
            HashSet<DocumentDefinition> usedDocuments = new HashSet<DocumentDefinition>();
            for (int dayIndex = 0; dayIndex < campaign.Days.Count; dayIndex++)
            {
                DayDefinition day = campaign.Days[dayIndex];
                int requested = day == null ? 0 : day.DocumentsToProcess;
                List<DocumentRuntimeState> runtimeStates = new List<DocumentRuntimeState>();
                if (requested <= 0)
                {
                    resolvedDayDocuments.Add(runtimeStates);
                    continue;
                }

                DirectiveDefinition directive = dayIndex < resolvedDirectives.Count
                    ? resolvedDirectives[dayIndex]
                    : null;
                HashSet<LanguageRuleDefinition> activeRules = new HashSet<LanguageRuleDefinition>();
                if (directive != null)
                {
                    foreach (LanguageRuleDefinition rule in directive.LanguageRules)
                        if (rule != null) activeRules.Add(rule);
                }

                List<DocumentDefinition> candidates = new List<DocumentDefinition>();
                HashSet<DocumentDefinition> uniqueCandidates = new HashSet<DocumentDefinition>();
                IReadOnlyList<DocumentDefinition> allowedDocuments =
                    campaign.GetDocumentPoolForDay(dayIndex);
                HashSet<DocumentDefinition> allowedDocumentSet =
                    new HashSet<DocumentDefinition>(allowedDocuments);
                if (directive != null)
                {
                    foreach (DocumentDefinition document in directive.CompatibleDocuments)
                    {
                        if (
                            document != null &&
                            allowedDocumentSet.Contains(document) &&
                            !usedDocuments.Contains(document) &&
                            uniqueCandidates.Add(document))
                        {
                            candidates.Add(document);
                        }
                    }
                }

                List<DocumentDefinition> selected = new List<DocumentDefinition>();
                bool found = FindCoveringDocumentCombination(
                    candidates,
                    activeRules,
                    requested,
                    0,
                    selected);
                if (!found)
                {
                    Debug.LogError(
                        $"Directive '{(directive == null ? "<missing>" : directive.name)}' cannot provide " +
                        $"{requested} unique unused compatible Documents covering all active Language Rules " +
                        $"for Day {dayIndex + 1}. Using the safest available fallback.",
                        directive == null ? day : directive);
                    selected = BuildBestDocumentFallback(
                        candidates,
                        activeRules,
                        requested,
                        usedDocuments,
                        allowedDocuments);
                }

                foreach (DocumentDefinition document in selected)
                {
                    if (document == null || !usedDocuments.Add(document))
                        continue;
                    runtimeStates.Add(new DocumentRuntimeState(document));
                }
                if (runtimeStates.Count < requested)
                {
                    Debug.LogError(
                        $"Day {dayIndex + 1} resolved only {runtimeStates.Count}/{requested} Documents.",
                        day);
                }
                if (!CoversAllRules(selected, activeRules))
                {
                    Debug.LogError(
                        $"Day {dayIndex + 1} Document fallback does not cover every active Language Rule.",
                        directive == null ? day : directive);
                }
                resolvedDayDocuments.Add(runtimeStates);
            }
        }

        private bool FindCoveringDocumentCombination(
            IReadOnlyList<DocumentDefinition> candidates,
            HashSet<LanguageRuleDefinition> activeRules,
            int requested,
            int startIndex,
            List<DocumentDefinition> selected)
        {
            if (selected.Count == requested)
                return CoversAllRules(selected, activeRules);
            int remainingNeeded = requested - selected.Count;
            if (candidates.Count - startIndex < remainingNeeded)
                return false;

            for (int index = startIndex; index < candidates.Count; index++)
            {
                selected.Add(candidates[index]);
                if (FindCoveringDocumentCombination(
                    candidates,
                    activeRules,
                    requested,
                    index + 1,
                    selected))
                {
                    return true;
                }
                selected.RemoveAt(selected.Count - 1);
            }
            return false;
        }

        private List<DocumentDefinition> BuildBestDocumentFallback(
            List<DocumentDefinition> compatibleCandidates,
            HashSet<LanguageRuleDefinition> activeRules,
            int requested,
            HashSet<DocumentDefinition> usedDocuments,
            IReadOnlyList<DocumentDefinition> allowedDocuments)
        {
            List<DocumentDefinition> available = new List<DocumentDefinition>(compatibleCandidates);
            HashSet<DocumentDefinition> availableSet = new HashSet<DocumentDefinition>(available);
            foreach (DocumentDefinition document in allowedDocuments)
            {
                if (
                    document != null &&
                    !usedDocuments.Contains(document) &&
                    availableSet.Add(document))
                {
                    available.Add(document);
                }
            }

            List<DocumentDefinition> selected = new List<DocumentDefinition>();
            HashSet<LanguageRuleDefinition> covered = new HashSet<LanguageRuleDefinition>();
            while (selected.Count < requested && available.Count > 0)
            {
                DocumentDefinition best = null;
                int bestNewCoverage = -1;
                foreach (DocumentDefinition candidate in available)
                {
                    int newCoverage = 0;
                    foreach (LanguageRuleDefinition rule in activeRules)
                        if (!covered.Contains(rule) && candidate.ContainsRule(rule)) newCoverage++;
                    if (newCoverage > bestNewCoverage)
                    {
                        best = candidate;
                        bestNewCoverage = newCoverage;
                    }
                }
                if (best == null)
                    break;
                selected.Add(best);
                available.Remove(best);
                foreach (LanguageRuleDefinition rule in activeRules)
                    if (best.ContainsRule(rule)) covered.Add(rule);
            }
            return selected;
        }

        private void ResolveTopNewsSchedule(System.Random random)
        {
            NewspaperContentDefinition newspaperContent = campaign.NewspaperContent;
            if (newspaperContent == null)
            {
                Debug.LogError(
                    $"Campaign '{campaign.name}' has no Newspaper Content assigned.",
                    campaign);
                for (int dayIndex = 0; dayIndex < campaign.Days.Count; dayIndex++)
                    resolvedTopNews.Add(null);
                return;
            }

            Dictionary<CampaignContentStage, List<TopNewsDefinition>> stagePools =
                new Dictionary<CampaignContentStage, List<TopNewsDefinition>>();
            Dictionary<CampaignContentStage, int> stageOffsets =
                new Dictionary<CampaignContentStage, int>();

            for (int dayIndex = 0; dayIndex < campaign.Days.Count; dayIndex++)
            {
                if (dayIndex < 2)
                {
                    resolvedTopNews.Add(null);
                    continue;
                }

                CampaignContentStage stage = campaign.GetContentStageForDay(dayIndex);
                if (!stagePools.TryGetValue(stage, out List<TopNewsDefinition> pool))
                {
                    pool = new List<TopNewsDefinition>();
                    HashSet<TopNewsDefinition> unique = new HashSet<TopNewsDefinition>();
                    foreach (TopNewsDefinition story in newspaperContent.GetTopNewsPool(stage))
                        if (story != null && unique.Add(story)) pool.Add(story);
                    Shuffle(pool, random);
                    stagePools.Add(stage, pool);
                    stageOffsets.Add(stage, 0);
                }

                int offset = stageOffsets[stage];
                if (offset >= pool.Count)
                {
                    Debug.LogError(
                        $"Newspaper Content '{newspaperContent.name}' {stage} Top News pool " +
                        $"cannot provide a unique story for Day {dayIndex + 1}.",
                        newspaperContent);
                    resolvedTopNews.Add(null);
                    continue;
                }

                resolvedTopNews.Add(pool[offset]);
                stageOffsets[stage] = offset + 1;
            }
        }

        private static bool CoversAllRules(
            IReadOnlyList<DocumentDefinition> documents,
            HashSet<LanguageRuleDefinition> activeRules)
        {
            foreach (LanguageRuleDefinition rule in activeRules)
            {
                bool covered = false;
                foreach (DocumentDefinition document in documents)
                {
                    if (document != null && document.ContainsRule(rule))
                    {
                        covered = true;
                        break;
                    }
                }
                if (!covered)
                    return false;
            }
            return true;
        }

        private static void Shuffle<T>(List<T> items, System.Random random)
        {
            for (int index = items.Count - 1; index > 0; index--)
            {
                int swapIndex = random.Next(index + 1);
                T temporary = items[index];
                items[index] = items[swapIndex];
                items[swapIndex] = temporary;
            }
        }

        private static List<int> BuildReportPresentationSchedule(int reportCount)
        {
            List<int> minutes = new List<int>(Mathf.Max(0, reportCount));
            if (reportCount <= 0)
            {
                return minutes;
            }

            int firstArrival = 8 * 60 + 20;
            int lastArrival = reportCount == 1 ? firstArrival : 16 * 60 + 25;
            for (int index = 0; index < reportCount; index++)
            {
                float progress = reportCount == 1 ? 0f : index / (float)(reportCount - 1);
                minutes.Add(Mathf.RoundToInt(Mathf.Lerp(firstArrival, lastArrival, progress)));
            }

            return minutes;
        }

        private string ValidatePublicationApplication(PublicationResult result)
        {
            if (result == null)
            {
                return "PublicationResult is missing.";
            }

            if (!result.IsSuccess)
            {
                return $"PublicationResult is not successful: {result.FailureMessage}";
            }

            if (isCampaignComplete || isGameOver || currentDay == null || !HasMoreReports)
            {
                return "The session has no active Report to publish.";
            }

            if (
                result.SourceDayIndex != currentDayIndex ||
                result.SourceReportIndex != currentReportIndex ||
                result.SourceReport != currentReport)
            {
                return "PublicationResult is stale or belongs to a different active Report.";
            }

            foreach (NarrativePublicationChange change in result.NarrativeChanges)
            {
                if (
                    change == null ||
                    change.Narrative == null ||
                    FindNarrativeState(change.Narrative) == null)
                {
                    return "PublicationResult contains a Narrative that is not initialized in this session.";
                }
            }

            return string.Empty;
        }

        private int GetNextPublicationOrderForCurrentDay()
        {
            int publicationOrder = 0;
            foreach (PublishedPost post in allPublishedPosts)
            {
                if (post != null && post.DayIndex == currentDayIndex)
                {
                    publicationOrder++;
                }
            }

            return publicationOrder;
        }

        private static int ClampPrimaryStateChange(int currentValue, int amount)
        {
            long changedValue = (long)currentValue + amount;
            return (int)Math.Max(
                PrimaryStateMinimum,
                Math.Min(PrimaryStateMaximum, changedValue));
        }

        private void RecordDirectiveNotebookEntry(DirectiveDefinition directive)
        {
            if (directive == null || recordedDirectiveNotes.Contains(directive))
            {
                return;
            }

            recordedDirectiveNotes.Add(directive);
            DirectiveNotebookEntryRecorded?.Invoke(directive);
        }

        private void SetCurrentReportSeen(bool seen)
        {
            if (currentReportSeen == seen)
            {
                return;
            }

            currentReportSeen = seen;
            CurrentReportSeenChanged?.Invoke(currentReportSeen);
        }

        private void OnValidate()
        {
            if (documentScoring == null)
                documentScoring = new DocumentScoringTuning();
            documentScoring.Validate();
        }
    }
}
