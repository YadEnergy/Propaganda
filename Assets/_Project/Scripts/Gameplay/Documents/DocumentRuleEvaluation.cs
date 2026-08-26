using ProjectTruth.Data;

namespace ProjectTruth.Gameplay
{
    public sealed class DocumentRuleEvaluation
    {
        public LanguageRuleDefinition Rule { get; }
        public int RequiredTargets { get; }
        public int CorrectTargets { get; }
        public bool Complied { get; }

        public DocumentRuleEvaluation(
            LanguageRuleDefinition rule,
            int requiredTargets,
            int correctTargets,
            bool complied)
        {
            Rule = rule;
            RequiredTargets = requiredTargets;
            CorrectTargets = correctTargets;
            Complied = complied;
        }
    }
}
