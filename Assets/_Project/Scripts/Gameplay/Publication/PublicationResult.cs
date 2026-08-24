using System.Collections.Generic;
using ProjectTruth.Data;

namespace ProjectTruth.Gameplay
{
    public sealed class PublicationResult
    {
        private readonly List<NarrativePublicationChange> narrativeChanges;
        private readonly List<NarrativeEvaluationResult> narrativeEvaluations;

        public bool IsSuccess { get; }
        public PublicationFailureReason FailureReason { get; }
        public string FailureMessage { get; }
        public ReportData SourceReport { get; }
        public int SourceDayIndex { get; }
        public int SourceReportIndex { get; }
        public string Headline { get; }
        public string Body { get; }
        public int BaseTrustDelta { get; }
        public int BaseLoyaltyDelta { get; }
        public int NarrativeTrustModifier { get; }
        public int NarrativeLoyaltyModifier { get; }
        public int FinalTrustDelta { get; }
        public int FinalLoyaltyDelta { get; }
        public IReadOnlyList<NarrativePublicationChange> NarrativeChanges => narrativeChanges;
        public IReadOnlyList<NarrativeEvaluationResult> NarrativeEvaluations => narrativeEvaluations;

        private PublicationResult(
            bool isSuccess,
            PublicationFailureReason failureReason,
            string failureMessage,
            ReportData sourceReport,
            int sourceDayIndex,
            int sourceReportIndex,
            string headline,
            string body,
            int baseTrustDelta,
            int baseLoyaltyDelta,
            int narrativeTrustModifier,
            int narrativeLoyaltyModifier,
            int finalTrustDelta,
            int finalLoyaltyDelta,
            IEnumerable<NarrativePublicationChange> narrativeChanges,
            IEnumerable<NarrativeEvaluationResult> narrativeEvaluations)
        {
            IsSuccess = isSuccess;
            FailureReason = failureReason;
            FailureMessage = failureMessage ?? string.Empty;
            SourceReport = sourceReport;
            SourceDayIndex = sourceDayIndex;
            SourceReportIndex = sourceReportIndex;
            Headline = headline ?? string.Empty;
            Body = body ?? string.Empty;
            BaseTrustDelta = baseTrustDelta;
            BaseLoyaltyDelta = baseLoyaltyDelta;
            NarrativeTrustModifier = narrativeTrustModifier;
            NarrativeLoyaltyModifier = narrativeLoyaltyModifier;
            FinalTrustDelta = finalTrustDelta;
            FinalLoyaltyDelta = finalLoyaltyDelta;
            this.narrativeChanges = narrativeChanges == null
                ? new List<NarrativePublicationChange>()
                : new List<NarrativePublicationChange>(narrativeChanges);
            this.narrativeEvaluations = narrativeEvaluations == null
                ? new List<NarrativeEvaluationResult>()
                : new List<NarrativeEvaluationResult>(narrativeEvaluations);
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
                0,
                0,
                0,
                0,
                0,
                0,
                null,
                null);
        }

        internal static PublicationResult Success(
            ReportData sourceReport,
            int sourceDayIndex,
            int sourceReportIndex,
            string headline,
            string body,
            int baseTrustDelta,
            int baseLoyaltyDelta,
            int narrativeTrustModifier,
            int narrativeLoyaltyModifier,
            int finalTrustDelta,
            int finalLoyaltyDelta,
            IEnumerable<NarrativePublicationChange> narrativeChanges,
            IEnumerable<NarrativeEvaluationResult> narrativeEvaluations)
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
                baseTrustDelta,
                baseLoyaltyDelta,
                narrativeTrustModifier,
                narrativeLoyaltyModifier,
                finalTrustDelta,
                finalLoyaltyDelta,
                narrativeChanges,
                narrativeEvaluations);
        }
    }
}
