using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectTruth.Data
{
    public enum CampaignContentStage
    {
        Early,
        Middle,
        Late
    }

    [CreateAssetMenu(fileName = "Campaign", menuName = "Project Truth/Content/Campaign")]
    public sealed class CampaignDefinition : StableIdentifiedScriptableObject
    {
        [Header("Initial Primary State")]
        [SerializeField, Range(0, 100)] private int startingPublicTrust = 50;
        [SerializeField, Range(0, 100)] private int startingMinistryLoyalty = 50;

        [Header("Campaign Calendar")]
        [SerializeField, Min(1)] private int startDay = 1;
        [SerializeField, Range(1, 12)] private int startMonth = 1;
        [SerializeField, Min(1)] private int startYear = 2000;

        [Header("Ordered Playable Days")]
        [SerializeField] private List<DayDefinition> days = new List<DayDefinition>();

        [Header("Complete Narrative Set")]
        [SerializeField, Tooltip("Every Narrative used by this Campaign is initialized when a new session starts.")]
        private List<NarrativeDefinition> narratives = new List<NarrativeDefinition>();

        [Header("Ordered Hidden Condition Rules")]
        [SerializeField] private List<ConditionCombinationDefinition> conditionCombinations =
            new List<ConditionCombinationDefinition>();

        [Header("Low-Stat Warning Mail")]
        [SerializeField] private MailMessageData lowPublicTrustWarning;
        [SerializeField] private MailMessageData lowMinistryLoyaltyWarning;

        [Header("Random Directive Pool")]
        [SerializeField] private List<DirectiveDefinition> directives = new List<DirectiveDefinition>();

        [Header("Documents Content Library")]
        [SerializeField] private List<DocumentDefinition> documents = new List<DocumentDefinition>();

        [Header("Document Campaign Stage Pools")]
        [SerializeField] private List<DocumentDefinition> earlyDocuments = new List<DocumentDefinition>();
        [SerializeField] private List<DocumentDefinition> middleDocuments = new List<DocumentDefinition>();
        [SerializeField] private List<DocumentDefinition> lateDocuments = new List<DocumentDefinition>();

        [Header("Newspaper Content")]
        [SerializeField] private NewspaperContentDefinition newspaperContent;

        [Header("Directive Discipline Mail")]
        [SerializeField] private MailMessageData firstDirectiveWarning;
        [SerializeField] private MailMessageData finalDirectiveWarning;

        [Header("High-Stat Feedback Mail")]
        [SerializeField] private MailMessageData highPublicTrustMail;
        [SerializeField] private MailMessageData highMinistryLoyaltyMail;

        public int StartingPublicTrust => startingPublicTrust;
        public int StartingMinistryLoyalty => startingMinistryLoyalty;
        public int StartDay => startDay;
        public int StartMonth => startMonth;
        public int StartYear => startYear;
        public IReadOnlyList<DayDefinition> Days => days;
        public IReadOnlyList<NarrativeDefinition> Narratives => narratives;
        public IReadOnlyList<ConditionCombinationDefinition> ConditionCombinations => conditionCombinations;
        public MailMessageData LowPublicTrustWarning => lowPublicTrustWarning;
        public MailMessageData LowMinistryLoyaltyWarning => lowMinistryLoyaltyWarning;
        public IReadOnlyList<DirectiveDefinition> Directives => directives;
        public IReadOnlyList<DocumentDefinition> Documents => documents;
        public IReadOnlyList<DocumentDefinition> EarlyDocuments => earlyDocuments;
        public IReadOnlyList<DocumentDefinition> MiddleDocuments => middleDocuments;
        public IReadOnlyList<DocumentDefinition> LateDocuments => lateDocuments;
        public NewspaperContentDefinition NewspaperContent => newspaperContent;
        public MailMessageData FirstDirectiveWarning => firstDirectiveWarning;
        public MailMessageData FinalDirectiveWarning => finalDirectiveWarning;
        public MailMessageData HighPublicTrustMail => highPublicTrustMail;
        public MailMessageData HighMinistryLoyaltyMail => highMinistryLoyaltyMail;

        public CampaignContentStage GetContentStageForDay(int dayIndex)
        {
            if (dayIndex <= 3)
                return CampaignContentStage.Early;
            return dayIndex <= 5 ? CampaignContentStage.Middle : CampaignContentStage.Late;
        }

        public IReadOnlyList<DocumentDefinition> GetDocumentPoolForDay(int dayIndex)
        {
            switch (GetContentStageForDay(dayIndex))
            {
                case CampaignContentStage.Early:
                    return earlyDocuments;
                case CampaignContentStage.Middle:
                    return middleDocuments;
                default:
                    return lateDocuments;
            }
        }

        public bool TryGetStartDate(out DateTime startDate)
        {
            try
            {
                startDate = new DateTime(startYear, startMonth, startDay);
                return true;
            }
            catch (ArgumentOutOfRangeException)
            {
                startDate = new DateTime(2000, 1, 1);
                return false;
            }
        }

        public DateTime GetStartDateOrFallback()
        {
            TryGetStartDate(out DateTime startDate);
            return startDate;
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            startingPublicTrust = Mathf.Clamp(startingPublicTrust, 0, 100);
            startingMinistryLoyalty = Mathf.Clamp(startingMinistryLoyalty, 0, 100);

            if (!TryGetStartDate(out _))
            {
                Debug.LogWarning(
                    $"Campaign '{name}' has an invalid start date " +
                    $"({startDay}/{startMonth}/{startYear}). Runtime display will use 01/01/2000.",
                    this);
            }

            if (days.Count == 0)
            {
                Debug.LogWarning($"Campaign '{name}' has no playable Days.", this);
            }

            for (int dayIndex = 0; dayIndex < days.Count; dayIndex++)
            {
                if (days[dayIndex] == null)
                {
                    Debug.LogWarning(
                        $"Campaign '{name}' has a missing Day reference at index {dayIndex}.",
                        this);
                }
            }

            HashSet<NarrativeDefinition> uniqueNarratives = new HashSet<NarrativeDefinition>();
            foreach (NarrativeDefinition narrative in narratives)
            {
                if (narrative != null && !uniqueNarratives.Add(narrative))
                {
                    Debug.LogWarning(
                        $"Campaign '{name}' contains Narrative '{narrative.name}' more than once.",
                        this);
                }
            }

            ValidateConditionCombinations();
            ValidateDirectives();
            ValidateDocuments();
            ValidateDocumentPools();
            ValidateDocumentDayConfiguration();
            if (newspaperContent == null)
                Debug.LogWarning($"Campaign '{name}' has no Newspaper Content assigned.", this);
        }

        private void ValidateDirectives()
        {
            HashSet<DirectiveDefinition> uniqueDirectives = new HashSet<DirectiveDefinition>();
            HashSet<string> stableIds = new HashSet<string>();
            foreach (DirectiveDefinition directive in directives)
            {
                if (directive == null)
                {
                    Debug.LogWarning($"Campaign '{name}' has a null Directive.", this);
                    continue;
                }

                if (!uniqueDirectives.Add(directive))
                {
                    Debug.LogWarning(
                        $"Campaign '{name}' contains Directive '{directive.name}' more than once.",
                        this);
                }

                if (!stableIds.Add(directive.StableId))
                {
                    Debug.LogWarning(
                        $"Campaign '{name}' contains duplicate Directive stable ID " +
                        $"'{directive.StableId}'.",
                        this);
                }
            }
        }

        private void ValidateDocuments()
        {
            if (documents.Count != 20)
            {
                Debug.LogWarning(
                    $"Campaign '{name}' should contain exactly 20 Documents; found {documents.Count}.",
                    this);
            }

            HashSet<DocumentDefinition> uniqueDocuments = new HashSet<DocumentDefinition>();
            HashSet<string> stableIds = new HashSet<string>();
            foreach (DocumentDefinition document in documents)
            {
                if (document == null)
                {
                    Debug.LogWarning($"Campaign '{name}' has a null Document.", this);
                    continue;
                }
                if (!uniqueDocuments.Add(document))
                    Debug.LogWarning($"Campaign '{name}' repeats Document '{document.name}'.", this);
                if (!stableIds.Add(document.StableId))
                    Debug.LogWarning(
                        $"Campaign '{name}' contains duplicate Document stable ID '{document.StableId}'.",
                        this);
            }
        }

        private void ValidateDocumentPools()
        {
            ValidateDocumentPool("Early", earlyDocuments, 9);
            ValidateDocumentPool("Middle", middleDocuments, 8);
            ValidateDocumentPool("Late", lateDocuments, 3);

            HashSet<DocumentDefinition> library = new HashSet<DocumentDefinition>();
            foreach (DocumentDefinition document in documents)
                if (document != null) library.Add(document);

            HashSet<DocumentDefinition> pooled = new HashSet<DocumentDefinition>();
            AddDocumentPoolToSet("Early", earlyDocuments, library, pooled);
            AddDocumentPoolToSet("Middle", middleDocuments, library, pooled);
            AddDocumentPoolToSet("Late", lateDocuments, library, pooled);
            if (pooled.Count != library.Count)
            {
                Debug.LogWarning(
                    $"Campaign '{name}' pools reference {pooled.Count}/{library.Count} Documents.",
                    this);
            }
        }

        private void ValidateDocumentPool(
            string poolName,
            IReadOnlyList<DocumentDefinition> pool,
            int expectedCount)
        {
            if (pool.Count != expectedCount)
            {
                Debug.LogWarning(
                    $"Campaign '{name}' {poolName} Document pool should contain {expectedCount} " +
                    $"Documents; found {pool.Count}.",
                    this);
            }
        }

        private void AddDocumentPoolToSet(
            string poolName,
            IReadOnlyList<DocumentDefinition> pool,
            HashSet<DocumentDefinition> library,
            HashSet<DocumentDefinition> pooled)
        {
            foreach (DocumentDefinition document in pool)
            {
                if (document == null)
                {
                    Debug.LogWarning(
                        $"Campaign '{name}' {poolName} Document pool contains a null reference.",
                        this);
                    continue;
                }
                if (!library.Contains(document))
                {
                    Debug.LogWarning(
                        $"Campaign '{name}' {poolName} Document pool contains '{document.name}', " +
                        "which is missing from the complete Document library.",
                        this);
                }
                if (!pooled.Add(document))
                {
                    Debug.LogWarning(
                        $"Campaign '{name}' assigns Document '{document.name}' to more than one stage.",
                        this);
                }
            }
        }

        private void ValidateDocumentDayConfiguration()
        {
            for (int dayIndex = 0; dayIndex < days.Count; dayIndex++)
            {
                DayDefinition day = days[dayIndex];
                if (day == null)
                    continue;
                int expected = dayIndex < 2 ? 0 : 3;
                if (day.DocumentsToProcess != expected)
                {
                    Debug.LogWarning(
                        $"Campaign '{name}' Day {dayIndex + 1} should request {expected} Documents; " +
                        $"found {day.DocumentsToProcess}.",
                        this);
                }
            }
        }

        private void ValidateConditionCombinations()
        {
            HashSet<string> stableIds = new HashSet<string>();
            Dictionary<string, ConditionDefinition> conditionsByStableId =
                new Dictionary<string, ConditionDefinition>();
            HashSet<string> conditionSets = new HashSet<string>();
            foreach (ConditionCombinationDefinition combination in conditionCombinations)
            {
                if (combination == null)
                {
                    Debug.LogWarning($"Campaign '{name}' has a null Condition Combination.", this);
                    continue;
                }

                if (!stableIds.Add(combination.StableId))
                {
                    Debug.LogWarning(
                        $"Campaign '{name}' contains duplicate Condition Combination stable ID '{combination.StableId}'.",
                        this);
                }

                List<string> requiredIds = new List<string>();
                foreach (ConditionDefinition condition in combination.RequiredConditions)
                {
                    if (condition != null)
                    {
                        requiredIds.Add(condition.StableId);
                        if (
                            conditionsByStableId.TryGetValue(
                                condition.StableId,
                                out ConditionDefinition existingCondition) &&
                            existingCondition != condition)
                        {
                            Debug.LogWarning(
                                $"Campaign '{name}' references different Conditions with duplicate stable ID " +
                                $"'{condition.StableId}'.",
                                this);
                        }
                        else
                        {
                            conditionsByStableId[condition.StableId] = condition;
                        }
                    }
                }

                requiredIds.Sort();
                string setKey = string.Join("|", requiredIds);
                if (!string.IsNullOrEmpty(setKey) && !conditionSets.Add(setKey))
                {
                    Debug.LogWarning(
                        $"Campaign '{name}' has multiple Condition Combinations with the same required set.",
                        this);
                }
            }
        }
    }
}
