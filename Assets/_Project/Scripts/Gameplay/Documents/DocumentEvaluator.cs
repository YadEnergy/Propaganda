using System.Collections.Generic;
using ProjectTruth.Core;
using ProjectTruth.Data;
using UnityEngine;

namespace ProjectTruth.Gameplay
{
    public sealed class DocumentEvaluator
    {
        public DocumentEvaluationResult Calculate(
            DocumentRuntimeState runtimeState,
            DirectiveDefinition directive,
            int dayIndex,
            DocumentScoringTuning tuning)
        {
            tuning = tuning ?? new DocumentScoringTuning();
            DocumentDefinition document = runtimeState?.Definition;
            HashSet<LanguageRuleDefinition> activeRules = new HashSet<LanguageRuleDefinition>();
            if (directive != null)
            {
                foreach (LanguageRuleDefinition rule in directive.LanguageRules)
                    if (rule != null) activeRules.Add(rule);
            }

            Dictionary<LanguageRuleDefinition, int> required =
                new Dictionary<LanguageRuleDefinition, int>();
            Dictionary<LanguageRuleDefinition, int> correct =
                new Dictionary<LanguageRuleDefinition, int>();
            int correctEdits = 0;
            int missedEdits = 0;
            int incorrectEdits = 0;
            int unnecessaryEdits = 0;
            int unnecessaryRedactions = 0;

            if (document != null)
            {
                for (int index = 0; index < document.ContentSegments.Count; index++)
                {
                    DocumentTextSegmentData segment = document.ContentSegments[index];
                    if (segment == null || !segment.Interactive)
                        continue;

                    DocumentSegmentEditState state = runtimeState.GetSegmentState(index);
                    LanguageRuleDefinition rule = segment.RequiredLanguageRule;
                    bool requiredToday = rule != null && activeRules.Contains(rule);
                    if (!requiredToday)
                    {
                        if (state != DocumentSegmentEditState.Original)
                        {
                            unnecessaryEdits++;
                            if (state == DocumentSegmentEditState.Redacted)
                                unnecessaryRedactions++;
                        }
                        continue;
                    }

                    required[rule] = required.TryGetValue(rule, out int requiredCount)
                        ? requiredCount + 1
                        : 1;
                    bool isCorrect =
                        (rule.RuleType == LanguageRuleType.Replace &&
                            state == DocumentSegmentEditState.Replaced &&
                            string.Equals(
                                segment.RawPencilAlternativeText?.Trim(),
                                rule.RawReplacementText?.Trim(),
                                System.StringComparison.Ordinal)) ||
                        (rule.RuleType == LanguageRuleType.Redact &&
                            state == DocumentSegmentEditState.Redacted);
                    if (isCorrect)
                    {
                        correctEdits++;
                        correct[rule] = correct.TryGetValue(rule, out int correctCount)
                            ? correctCount + 1
                            : 1;
                    }
                    else if (state == DocumentSegmentEditState.Original)
                    {
                        missedEdits++;
                    }
                    else
                    {
                        incorrectEdits++;
                    }
                }
            }

            List<DocumentRuleEvaluation> perRule = new List<DocumentRuleEvaluation>();
            int loyalty =
                correctEdits * tuning.CorrectRequiredLoyaltyDelta +
                (missedEdits + incorrectEdits) * tuning.NonCompliantRequiredLoyaltyDelta;
            int trust =
                correctEdits * tuning.CorrectRequiredTrustDelta +
                (missedEdits + incorrectEdits) * tuning.NonCompliantRequiredTrustDelta;
            if (directive != null)
            {
                foreach (LanguageRuleDefinition rule in directive.LanguageRules)
                {
                    if (rule == null || !required.TryGetValue(rule, out int targetCount))
                        continue;
                    int correctCount = correct.TryGetValue(rule, out int value) ? value : 0;
                    bool complied = correctCount == targetCount;
                    perRule.Add(new DocumentRuleEvaluation(rule, targetCount, correctCount, complied));
                }
            }

            int unnecessaryPencils = unnecessaryEdits - unnecessaryRedactions;
            loyalty -= unnecessaryPencils * tuning.UnnecessaryPencilLoyaltyPenalty;
            loyalty -= unnecessaryRedactions * tuning.UnnecessaryRedactionLoyaltyPenalty;
            trust -= unnecessaryRedactions * tuning.UnnecessaryRedactionTrustPenalty;
            loyalty = Mathf.Clamp(
                loyalty,
                tuning.MinimumLoyaltyModifier,
                tuning.MaximumLoyaltyModifier);
            trust = Mathf.Clamp(
                trust,
                tuning.MinimumTrustModifier,
                tuning.MaximumTrustModifier);
            // Directive compliance only concerns edits required by the active rules.
            // Unnecessary edits retain their ordinary trust/loyalty penalties above,
            // but they are not themselves a directive violation.
            bool violated = missedEdits > 0 || incorrectEdits > 0;

            return new DocumentEvaluationResult(
                runtimeState,
                dayIndex,
                correctEdits,
                missedEdits,
                incorrectEdits,
                unnecessaryEdits,
                unnecessaryRedactions,
                loyalty,
                trust,
                violated,
                perRule);
        }
    }
}
