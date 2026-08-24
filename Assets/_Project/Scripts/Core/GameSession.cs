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
        [SerializeField] private DirectiveDefinition currentDirective;

        [Header("Primary State (Runtime Read-Only)")]
        [SerializeField] private int publicTrust;
        [SerializeField] private int previousPublicTrust;
        [SerializeField] private int ministryLoyalty;
        [SerializeField] private int previousMinistryLoyalty;

        [Header("Session Collections (Runtime Read-Only)")]
        [SerializeField] private List<ReceivedMailEntry> receivedMail = new List<ReceivedMailEntry>();
        [SerializeField] private List<NarrativeRuntimeState> narrativeStates = new List<NarrativeRuntimeState>();
        [SerializeField] private List<PublishedPost> allPublishedPosts = new List<PublishedPost>();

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

        public event Action<int, int> PublicTrustChanged;
        public event Action<int, int> MinistryLoyaltyChanged;
        public event Action<DayDefinition, int> DayChanged;
        public event Action<ReportData, int> ReportChanged;
        public event Action<bool> CurrentReportSeenChanged;
        public event Action<NarrativeDefinition, int, int> NarrativeChanged;
        public event Action<ReceivedMailEntry> MailReceived;
        public event Action<ReceivedMailEntry> MailReadStateChanged;
        public event Action<ReceivedMailEntry> MailRemoved;
        public event Action<int> UnreadMailCountChanged;
        public event Action<bool> CanEndDayChanged;
        public event Action CampaignCompleted;
        public event Action<PublishedPost> PublishedPostAdded;
        public event Action<PublicationResult> PublicationApplied;
        public event Action<GameFailureReason> GameOver;

        public CampaignDefinition Campaign => campaign;
        public DayDefinition CurrentDay => currentDay;
        public ReportData CurrentReport => currentReport;
        public int CurrentDayIndex => currentDayIndex;
        public int CurrentReportIndex => currentReportIndex;
        public IReadOnlyList<ReportData> CurrentDayReports => currentDayReports;
        public DirectiveDefinition CurrentDirective => currentDirective;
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

        private void Start()
        {
            StartNewGame();
        }

        public bool StartNewGame()
        {
            ResetRuntimeState();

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

        public bool StartDay()
        {
            if (campaign == null || isCampaignComplete || isGameOver || currentDay == null)
            {
                return false;
            }

            currentReportIndex = 0;
            reportsCompletedToday = 0;
            currentDayReports.Clear();
            if (currentDayIndex >= 0 && currentDayIndex < resolvedDayReports.Count)
            {
                currentDayReports.AddRange(resolvedDayReports[currentDayIndex]);
            }

            currentDirective = currentDayIndex >= 0 && currentDayIndex < resolvedDirectives.Count
                ? resolvedDirectives[currentDayIndex]
                : null;

            if (startMailReceivedDayIndexes.Add(currentDayIndex))
            {
                foreach (MailMessageData message in currentDay.StartOfDayMail)
                {
                    ReceiveMail(message);
                }
            }

            MailMessageData directiveMail = currentDirective == null
                ? currentDay.Directive
                : currentDirective.MailMessage;
            if (directiveReceivedDayIndexes.Add(currentDayIndex) && directiveMail != null)
            {
                ReceiveMail(directiveMail);
            }

            UpdateCurrentReport();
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

        public bool ReceiveMail(MailMessageData message)
        {
            if (message == null)
            {
                return false;
            }

            ReceivedMailEntry entry = new ReceivedMailEntry(message, currentDayIndex);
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
            return true;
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

        public int RemoveViewedTemporaryMail()
        {
            int removedCount = 0;
            for (int index = receivedMail.Count - 1; index >= 0; index--)
            {
                ReceivedMailEntry entry = receivedMail[index];
                if (
                    entry == null ||
                    entry.Message == null ||
                    entry.Message.KeepInArchive ||
                    !entry.HasBeenViewed)
                {
                    continue;
                }

                receivedMail.RemoveAt(index);
                removedCount++;
                MailRemoved?.Invoke(entry);
            }

            if (removedCount > 0)
            {
                UnreadMailCountChanged?.Invoke(UnreadMailCount);
            }

            return removedCount;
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
                reportsCompletedToday >= currentDayReports.Count;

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
            currentDirective = null;
            publicTrust = 0;
            previousPublicTrust = 0;
            ministryLoyalty = 0;
            previousMinistryLoyalty = 0;
            receivedMail.Clear();
            narrativeStates.Clear();
            allPublishedPosts.Clear();
            directiveReceivedDayIndexes.Clear();
            startMailReceivedDayIndexes.Clear();
            resolvedDayReports.Clear();
            resolvedDirectives.Clear();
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

        private void EvaluateFailureState()
        {
            GameFailureReason nextReason = GameFailureReason.None;
            if (publicTrust == 0 && ministryLoyalty == 0)
            {
                nextReason = GameFailureReason.BothZero;
            }
            else if (publicTrust == 0)
            {
                nextReason = GameFailureReason.PublicTrustZero;
            }
            else if (ministryLoyalty == 0)
            {
                nextReason = GameFailureReason.MinistryLoyaltyZero;
            }
            else if (directiveViolationCount >= 12)
            {
                nextReason = GameFailureReason.DirectiveNoncompliance;
            }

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
                    scheduled.AddRange(day.Reports);
                }

                resolvedDayReports.Add(scheduled);
            }

            List<DirectiveDefinition> directives = new List<DirectiveDefinition>();
            HashSet<DirectiveDefinition> uniqueDirectives = new HashSet<DirectiveDefinition>();
            foreach (DirectiveDefinition directive in campaign.Directives)
            {
                if (directive != null && uniqueDirectives.Add(directive))
                {
                    directives.Add(directive);
                }
            }

            Shuffle(directives, random);
            for (int dayIndex = 0; dayIndex < campaign.Days.Count; dayIndex++)
            {
                resolvedDirectives.Add(dayIndex < directives.Count ? directives[dayIndex] : null);
            }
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

        private void SetCurrentReportSeen(bool seen)
        {
            if (currentReportSeen == seen)
            {
                return;
            }

            currentReportSeen = seen;
            CurrentReportSeenChanged?.Invoke(currentReportSeen);
        }

        [ContextMenu("Debug/Start New Game")]
        private void DebugStartNewGame()
        {
            StartNewGame();
        }

        [ContextMenu("Debug/Advance Report")]
        private void DebugAdvanceReport()
        {
            AdvanceReport();
        }

        [ContextMenu("Debug/End Day")]
        private void DebugEndDay()
        {
            EndDay();
        }

        [ContextMenu("Debug/Add 10 Public Trust")]
        private void DebugAddTrust()
        {
            ApplyTrustChange(10);
        }

        [ContextMenu("Debug/Subtract 10 Public Trust")]
        private void DebugSubtractTrust()
        {
            ApplyTrustChange(-10);
        }

        [ContextMenu("Debug/Add 10 Ministry Loyalty")]
        private void DebugAddLoyalty()
        {
            ApplyLoyaltyChange(10);
        }

        [ContextMenu("Debug/Subtract 10 Ministry Loyalty")]
        private void DebugSubtractLoyalty()
        {
            ApplyLoyaltyChange(-10);
        }

        [ContextMenu("Debug/Increase First Narrative")]
        private void DebugIncreaseFirstNarrative()
        {
            if (narrativeStates.Count > 0)
            {
                ModifyNarrative(narrativeStates[0].Definition, 1);
            }
        }

        [ContextMenu("Debug/Decrease First Narrative")]
        private void DebugDecreaseFirstNarrative()
        {
            if (narrativeStates.Count > 0)
            {
                ModifyNarrative(narrativeStates[0].Definition, -1);
            }
        }

        [ContextMenu("Debug/Publish First Choice From Every Section")]
        private void DebugPublishFirstChoices()
        {
            if (currentReport == null)
            {
                Debug.LogWarning("No active Report is available for debug publication.", this);
                return;
            }

            List<SectionChoiceSelection> selections = new List<SectionChoiceSelection>();
            foreach (EditorSectionData section in currentReport.Sections)
            {
                if (section == null || section.Choices.Count == 0)
                {
                    Debug.LogWarning("The active Report cannot provide one debug Choice per Section.", this);
                    return;
                }

                selections.Add(new SectionChoiceSelection(section, section.Choices[0]));
            }

            PublicationResult result = new PublicationProcessor().Calculate(
                this,
                new PublicationSelection(selections));

            if (!TryApplyPublication(result, out string failureMessage))
            {
                Debug.LogWarning($"Debug publication failed: {failureMessage}", this);
            }
        }
    }
}
