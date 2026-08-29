using System.Collections.Generic;
using ProjectTruth.Data;

namespace ProjectTruth.Gameplay
{
    public sealed class PublicationResult
    {
        private readonly List<NarrativePublicationChange> narrativeChanges;
        private readonly List<NarrativeEvaluationResult> narrativeEvaluations;
        private readonly List<ConditionDefinition> collectedConditions;
        private readonly List<TriggeredConditionConsequence> triggeredConditionConsequences;
        private readonly List<DirectiveRuleEvaluation> directiveRuleEvaluations;
        private readonly List<ChoiceData> publishedChoices;

        public bool IsSuccess { get; }
        public PublicationFailureReason FailureReason { get; }
        public string FailureMessage { get; }
        public ReportData SourceReport { get; }
        public int SourceDayIndex { get; }
        public int SourceReportIndex { get; }
        public string Headline { get; }
        public string Body { get; }
        public IReadOnlyList<ChoiceData> PublishedChoices => publishedChoices;
        public int BaseTrustDelta { get; }
        public int BaseLoyaltyDelta { get; }
        public int NarrativeTrustModifier { get; }
        public int NarrativeLoyaltyModifier { get; }
        public int ConditionTrustModifier { get; }
        public int ConditionLoyaltyModifier { get; }
        public DirectiveDefinition Directive { get; }
        public int DirectiveLoyaltyModifier { get; }
        public bool PublicationViolatedDirective { get; }
        public int FinalTrustDelta { get; }
        public int FinalLoyaltyDelta { get; }
        public IReadOnlyList<NarrativePublicationChange> NarrativeChanges => narrativeChanges;
        public IReadOnlyList<NarrativeEvaluationResult> NarrativeEvaluations => narrativeEvaluations;
        public IReadOnlyList<ConditionDefinition> CollectedConditions => collectedConditions;
        public IReadOnlyList<TriggeredConditionConsequence> TriggeredConditionConsequences =>
            triggeredConditionConsequences;
        public IReadOnlyList<DirectiveRuleEvaluation> DirectiveRuleEvaluations => directiveRuleEvaluations;

        private PublicationResult(
            bool isSuccess,
            PublicationFailureReason failureReason,
            string failureMessage,
            ReportData sourceReport,
            int sourceDayIndex,
            int sourceReportIndex,
            string headline,
            string body,
            IEnumerable<ChoiceData> publishedChoices,
            int baseTrustDelta,
            int baseLoyaltyDelta,
            int narrativeTrustModifier,
            int narrativeLoyaltyModifier,
            int conditionTrustModifier,
            int conditionLoyaltyModifier,
            DirectiveDefinition directive,
            int directiveLoyaltyModifier,
            bool publicationViolatedDirective,
            int finalTrustDelta,
            int finalLoyaltyDelta,
            IEnumerable<NarrativePublicationChange> narrativeChanges,
            IEnumerable<NarrativeEvaluationResult> narrativeEvaluations,
            IEnumerable<ConditionDefinition> collectedConditions,
            IEnumerable<TriggeredConditionConsequence> triggeredConditionConsequences,
            IEnumerable<DirectiveRuleEvaluation> directiveRuleEvaluations)
        {
            IsSuccess = isSuccess;
            FailureReason = failureReason;
            FailureMessage = failureMessage ?? string.Empty;
            SourceReport = sourceReport;
            SourceDayIndex = sourceDayIndex;
            SourceReportIndex = sourceReportIndex;
            Headline = headline ?? string.Empty;
            Body = body ?? string.Empty;
            this.publishedChoices = publishedChoices == null
                ? new List<ChoiceData>()
                : new List<ChoiceData>(publishedChoices);
            BaseTrustDelta = baseTrustDelta;
            BaseLoyaltyDelta = baseLoyaltyDelta;
            NarrativeTrustModifier = narrativeTrustModifier;
            NarrativeLoyaltyModifier = narrativeLoyaltyModifier;
            ConditionTrustModifier = conditionTrustModifier;
            ConditionLoyaltyModifier = conditionLoyaltyModifier;
            Directive = directive;
            DirectiveLoyaltyModifier = directiveLoyaltyModifier;
            PublicationViolatedDirective = publicationViolatedDirective;
            FinalTrustDelta = finalTrustDelta;
            FinalLoyaltyDelta = finalLoyaltyDelta;
            this.narrativeChanges = narrativeChanges == null
                ? new List<NarrativePublicationChange>()
                : new List<NarrativePublicationChange>(narrativeChanges);
            this.narrativeEvaluations = narrativeEvaluations == null
                ? new List<NarrativeEvaluationResult>()
                : new List<NarrativeEvaluationResult>(narrativeEvaluations);
            this.collectedConditions = collectedConditions == null
                ? new List<ConditionDefinition>()
                : new List<ConditionDefinition>(collectedConditions);
            this.triggeredConditionConsequences = triggeredConditionConsequences == null
                ? new List<TriggeredConditionConsequence>()
                : new List<TriggeredConditionConsequence>(triggeredConditionConsequences);
            this.directiveRuleEvaluations = directiveRuleEvaluations == null
                ? new List<DirectiveRuleEvaluation>()
                : new List<DirectiveRuleEvaluation>(directiveRuleEvaluations);
        }

        internal static PublicationResult Failure(
            PublicationFailureReason reason,
            string message,
            ReportData sourceReport = null,
            int sourceDayIndex = -1,
            int sourceReportIndex = -1)
        {
            return new PublicationResult(
                false,
                reason,
                message,
                sourceReport,
                sourceDayIndex,
                sourceReportIndex,
                string.Empty,
                string.Empty,
                null,
                0,
                0,
                0,
                0,
                0,
                0,
                null,
                0,
                false,
                0,
                0,
                null,
                null,
                null,
                null,
                null);
        }

        internal static PublicationResult Success(
            ReportData sourceReport,
            int sourceDayIndex,
            int sourceReportIndex,
            string headline,
            string body,
            IEnumerable<ChoiceData> publishedChoices,
            int baseTrustDelta,
            int baseLoyaltyDelta,
            int narrativeTrustModifier,
            int narrativeLoyaltyModifier,
            int conditionTrustModifier,
            int conditionLoyaltyModifier,
            DirectiveDefinition directive,
            int directiveLoyaltyModifier,
            bool publicationViolatedDirective,
            int finalTrustDelta,
            int finalLoyaltyDelta,
            IEnumerable<NarrativePublicationChange> narrativeChanges,
            IEnumerable<NarrativeEvaluationResult> narrativeEvaluations,
            IEnumerable<ConditionDefinition> collectedConditions,
            IEnumerable<TriggeredConditionConsequence> triggeredConditionConsequences,
            IEnumerable<DirectiveRuleEvaluation> directiveRuleEvaluations)
        {
            return new PublicationResult(
                true,
                PublicationFailureReason.None,
                string.Empty,
                sourceReport,
                sourceDayIndex,
                sourceReportIndex,
                headline,
                body,
                publishedChoices,
                baseTrustDelta,
                baseLoyaltyDelta,
                narrativeTrustModifier,
                narrativeLoyaltyModifier,
                conditionTrustModifier,
                conditionLoyaltyModifier,
                directive,
                directiveLoyaltyModifier,
                publicationViolatedDirective,
                finalTrustDelta,
                finalLoyaltyDelta,
                narrativeChanges,
                narrativeEvaluations,
                collectedConditions,
                triggeredConditionConsequences,
                directiveRuleEvaluations);
        }
    }
}
