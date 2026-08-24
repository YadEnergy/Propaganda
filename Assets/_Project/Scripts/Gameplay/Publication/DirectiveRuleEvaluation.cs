using ProjectTruth.Data;

namespace ProjectTruth.Gameplay
{
    public enum DirectiveRuleOutcome { Neutral = 0, Complied = 1, Violated = 2 }

    public sealed class DirectiveRuleEvaluation
    {
        public DirectiveRuleData Rule { get; }
        public int NarrativeChange { get; }
        public DirectiveRuleOutcome Outcome { get; }
        public int LoyaltyModifier { get; }
        public DirectiveRuleEvaluation(DirectiveRuleData rule, int change, DirectiveRuleOutcome outcome, int modifier)
        {
            Rule = rule;
            NarrativeChange = change;
            Outcome = outcome;
            LoyaltyModifier = modifier;
        }
    }
}
