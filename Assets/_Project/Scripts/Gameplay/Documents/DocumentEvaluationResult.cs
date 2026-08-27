using System.Collections.Generic;
using ProjectTruth.Core;

namespace ProjectTruth.Gameplay
{
    public sealed class DocumentEvaluationResult
    {
        public DocumentRuntimeState SourceDocument { get; }
        public int SourceDayIndex { get; }
        public int CorrectRequiredEdits { get; }
        public int MissedRequiredEdits { get; }
        public int IncorrectRequiredEdits { get; }
        public int CorrectRequiredTargetCount => CorrectRequiredEdits;
        public int NonCompliantRequiredTargetCount =>
            MissedRequiredEdits + IncorrectRequiredEdits;
        public int UnnecessaryEdits { get; }
        public int UnnecessaryRedactions { get; }
        public int LoyaltyModifier { get; }
        public int TrustModifier { get; }
        public int TrustDelta => TrustModifier;
        public int LoyaltyDelta => LoyaltyModifier;
        public bool ViolatedDirective { get; }
        public IReadOnlyList<DocumentRuleEvaluation> PerRuleEvaluations { get; }

        public DocumentEvaluationResult(
            DocumentRuntimeState sourceDocument,
            int sourceDayIndex,
            int correctRequiredEdits,
            int missedRequiredEdits,
            int incorrectRequiredEdits,
            int unnecessaryEdits,
            int unnecessaryRedactions,
            int loyaltyModifier,
            int trustModifier,
            bool violatedDirective,
            IReadOnlyList<DocumentRuleEvaluation> perRuleEvaluations)
        {
            SourceDocument = sourceDocument;
            SourceDayIndex = sourceDayIndex;
            CorrectRequiredEdits = correctRequiredEdits;
            MissedRequiredEdits = missedRequiredEdits;
            IncorrectRequiredEdits = incorrectRequiredEdits;
            UnnecessaryEdits = unnecessaryEdits;
            UnnecessaryRedactions = unnecessaryRedactions;
            LoyaltyModifier = loyaltyModifier;
            TrustModifier = trustModifier;
            ViolatedDirective = violatedDirective;
            PerRuleEvaluations = perRuleEvaluations ?? new List<DocumentRuleEvaluation>();
        }
    }
}
