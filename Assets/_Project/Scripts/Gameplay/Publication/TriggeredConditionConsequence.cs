using ProjectTruth.Data;

namespace ProjectTruth.Gameplay
{
    public sealed class TriggeredConditionConsequence
    {
        public ConditionCombinationDefinition Source { get; }
        public int TrustDelta { get; }
        public int LoyaltyDelta { get; }
        public string ConsequenceText { get; }

        public TriggeredConditionConsequence(ConditionCombinationDefinition source)
        {
            Source = source;
            TrustDelta = source == null ? 0 : source.PublicTrustDelta;
            LoyaltyDelta = source == null ? 0 : source.MinistryLoyaltyDelta;
            ConsequenceText = source == null ? string.Empty : source.ConsequenceText ?? string.Empty;
        }
    }
}
