using ProjectTruth.Data;

namespace ProjectTruth.Gameplay
{
    public sealed class NarrativeEvaluationResult
    {
        public NarrativeDefinition Narrative { get; }
        public int CurrentStrength { get; }
        public int AggregatedChange { get; }
        public NarrativeEvaluationType Evaluation { get; }
        public int TrustModifier { get; }
        public int LoyaltyModifier { get; }
        public NarrativeStateData ResolvedState { get; }
        public string Diagnostic { get; }

        public NarrativeEvaluationResult(
            NarrativeDefinition narrative,
            int currentStrength,
            int aggregatedChange,
            NarrativeEvaluationType evaluation,
            int trustModifier,
            int loyaltyModifier,
            NarrativeStateData resolvedState,
            string diagnostic)
        {
            Narrative = narrative;
            CurrentStrength = currentStrength;
            AggregatedChange = aggregatedChange;
            Evaluation = evaluation;
            TrustModifier = trustModifier;
            LoyaltyModifier = loyaltyModifier;
            ResolvedState = resolvedState;
            Diagnostic = diagnostic ?? string.Empty;
        }
    }
}
