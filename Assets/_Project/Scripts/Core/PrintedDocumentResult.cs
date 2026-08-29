using System;
using System.Collections.Generic;
using ProjectTruth.Data;
using ProjectTruth.Gameplay;
using UnityEngine;

namespace ProjectTruth.Core
{
    [Serializable]
    public sealed class PrintedDocumentResult
    {
        [SerializeField] private DocumentDefinition definition;
        [SerializeField] private string frozenTitle;
        [SerializeField] private int sourceDayIndex;
        [SerializeField] private int printedOrder;
        [SerializeField] private int trustDelta;
        [SerializeField] private int loyaltyDelta;
        [SerializeField] private bool violatedDirective;
        [SerializeField] private bool applied;
        [SerializeField] private List<DocumentSegmentEditState> frozenSegmentStates =
            new List<DocumentSegmentEditState>();
        [SerializeField] private List<string> frozenRenderedSegments = new List<string>();
        [SerializeField] private List<int> missedRequiredSegmentIndices = new List<int>();
        [NonSerialized] private DocumentEvaluationResult evaluation;

        public DocumentDefinition Definition => definition;
        public string FrozenTitle => definition == null ? frozenTitle : definition.Title;
        public int SourceDayIndex => sourceDayIndex;
        public int PrintedOrder => printedOrder;
        public int TrustDelta => trustDelta;
        public int LoyaltyDelta => loyaltyDelta;
        public bool ViolatedDirective => violatedDirective;
        public bool Applied => applied;
        public IReadOnlyList<DocumentSegmentEditState> FrozenSegmentStates => frozenSegmentStates;
        public int SegmentCount => frozenRenderedSegments.Count;
        public IReadOnlyList<int> MissedRequiredSegmentIndices => missedRequiredSegmentIndices;
        public DocumentEvaluationResult Evaluation => evaluation;

        public PrintedDocumentResult(
            DocumentRuntimeState runtimeState,
            DocumentEvaluationResult evaluation,
            DirectiveDefinition directive,
            int printedOrder)
        {
            definition = runtimeState?.Definition;
            frozenTitle = definition == null ? string.Empty : definition.Title;
            sourceDayIndex = evaluation == null ? -1 : evaluation.SourceDayIndex;
            this.printedOrder = printedOrder;
            trustDelta = evaluation == null ? 0 : evaluation.TrustModifier;
            loyaltyDelta = evaluation == null ? 0 : evaluation.LoyaltyModifier;
            violatedDirective = evaluation != null && evaluation.ViolatedDirective;
            this.evaluation = evaluation;

            if (runtimeState == null || definition == null)
                return;

            HashSet<LanguageRuleDefinition> activeRules = new HashSet<LanguageRuleDefinition>();
            if (directive != null)
            {
                foreach (LanguageRuleDefinition rule in directive.LanguageRules)
                    if (rule != null) activeRules.Add(rule);
            }

            for (int index = 0; index < definition.ContentSegments.Count; index++)
            {
                DocumentSegmentEditState state = runtimeState.GetSegmentState(index);
                frozenSegmentStates.Add(state);
                DocumentTextSegmentData segment = definition.ContentSegments[index];
                string rendered = segment == null ? string.Empty : segment.Text;
                if (
                    state == DocumentSegmentEditState.Replaced &&
                    segment != null &&
                    !string.IsNullOrEmpty(segment.PencilAlternativeText))
                {
                    rendered = segment.PencilAlternativeText;
                }
                frozenRenderedSegments.Add(rendered);
                LanguageRuleDefinition rule = segment?.RequiredLanguageRule;
                bool requiredToday =
                    segment != null &&
                    segment.Interactive &&
                    rule != null &&
                    activeRules.Contains(rule);
                bool correctlyHandled = requiredToday &&
                    ((rule.RuleType == LanguageRuleType.Replace &&
                        state == DocumentSegmentEditState.Replaced &&
                        string.Equals(
                            segment.RawPencilAlternativeText?.Trim(),
                            rule.RawReplacementText?.Trim(),
                            StringComparison.Ordinal)) ||
                    (rule.RuleType == LanguageRuleType.Redact &&
                        state == DocumentSegmentEditState.Redacted));
                if (requiredToday && !correctlyHandled)
                {
                    missedRequiredSegmentIndices.Add(index);
                }
            }
        }

        public DocumentSegmentEditState GetSegmentState(int index)
        {
            return index >= 0 && index < frozenSegmentStates.Count
                ? frozenSegmentStates[index]
                : DocumentSegmentEditState.Original;
        }

        public bool IsMissedRequiredSegment(int index)
        {
            return missedRequiredSegmentIndices.Contains(index);
        }

        public string GetRenderedSegmentText(int index)
        {
            if (definition != null && index >= 0 && index < definition.ContentSegments.Count)
            {
                DocumentTextSegmentData segment = definition.ContentSegments[index];
                if (segment != null)
                {
                    return GetSegmentState(index) == DocumentSegmentEditState.Replaced &&
                           !string.IsNullOrEmpty(segment.PencilAlternativeText)
                        ? segment.PencilAlternativeText
                        : segment.Text;
                }
            }
            return index >= 0 && index < frozenRenderedSegments.Count
                ? frozenRenderedSegments[index]
                : string.Empty;
        }

        internal bool MarkApplied()
        {
            if (applied)
                return false;
            applied = true;
            return true;
        }
    }
}
