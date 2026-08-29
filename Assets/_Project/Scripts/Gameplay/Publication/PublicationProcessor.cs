using System;
using System.Collections.Generic;
using ProjectTruth.Core;
using ProjectTruth.Data;

namespace ProjectTruth.Gameplay
{
    public sealed class PublicationProcessor
    {
        public PublicationResult Calculate(GameSession session, PublicationSelection selection)
        {
            if (session == null)
            {
                return PublicationResult.Failure(
                    PublicationFailureReason.MissingSession,
                    "A GameSession is required for an application-ready publication calculation.");
            }

            return Calculate(
                session.CurrentReport,
                selection,
                session.NarrativeStates,
                session.CurrentDayIndex,
                session.CurrentReportIndex,
                session.Campaign == null ? null : session.Campaign.ConditionCombinations,
                session.CurrentDirective);
        }

        public PublicationResult Calculate(
            ReportData report,
            PublicationSelection selection,
            IReadOnlyList<NarrativeRuntimeState> narrativeStates,
            int sourceDayIndex = -1,
            int sourceReportIndex = -1,
            IReadOnlyList<ConditionCombinationDefinition> conditionCombinations = null,
            DirectiveDefinition directive = null)
        {
            PublicationResult validationFailure = ValidateAndOrderSelections(
                report,
                selection,
                sourceDayIndex,
                sourceReportIndex,
                out List<ChoiceData> orderedChoices);

            if (validationFailure != null)
            {
                return validationFailure;
            }

            string headline = string.Empty;
            List<string> bodyFragments = new List<string>();
            long baseTrust = 0L;
            long baseLoyalty = 0L;
            Dictionary<NarrativeDefinition, long> aggregatedEffects =
                new Dictionary<NarrativeDefinition, long>();
            List<NarrativeDefinition> narrativeOrder = new List<NarrativeDefinition>();
            HashSet<ConditionDefinition> presentConditionSet = new HashSet<ConditionDefinition>();
            List<ConditionDefinition> presentConditionOrder = new List<ConditionDefinition>();

            for (int sectionIndex = 0; sectionIndex < report.Sections.Count; sectionIndex++)
            {
                EditorSectionData section = report.Sections[sectionIndex];
                ChoiceData choice = orderedChoices[sectionIndex];

                if (section.OutputRole == PublicationOutputRole.Headline)
                {
                    headline = choice.PublicationText;
                }
                else if (
                    section.OutputRole == PublicationOutputRole.Body &&
                    !string.IsNullOrWhiteSpace(choice.PublicationText))
                {
                    bodyFragments.Add(choice.PublicationText);
                }

                baseTrust += choice.PublicTrustDelta;
                baseLoyalty += choice.MinistryLoyaltyDelta;

                foreach (ConditionDefinition condition in choice.HiddenConditions)
                {
                    if (condition != null && presentConditionSet.Add(condition))
                    {
                        presentConditionOrder.Add(condition);
                    }
                }

                foreach (NarrativeEffectData effect in choice.NarrativeEffects)
                {
                    if (effect == null || effect.Narrative == null)
                    {
                        return PublicationResult.Failure(
                            PublicationFailureReason.MissingNarrativeDefinition,
                            $"Choice in section '{section.SectionTitle}' contains a Narrative effect without a definition.",
                            report,
                            sourceDayIndex,
                            sourceReportIndex);
                    }

                    if (!aggregatedEffects.ContainsKey(effect.Narrative))
                    {
                        aggregatedEffects.Add(effect.Narrative, 0L);
                        narrativeOrder.Add(effect.Narrative);
                    }

                    aggregatedEffects[effect.Narrative] += effect.StrengthChange;
                }
            }

            if (!FitsInt(baseTrust) || !FitsInt(baseLoyalty))
            {
                return NumericOverflow(report, sourceDayIndex, sourceReportIndex);
            }

            Dictionary<NarrativeDefinition, NarrativeRuntimeState> runtimeStateByNarrative =
                BuildNarrativeLookup(narrativeStates);
            List<NarrativePublicationChange> narrativeChanges =
                new List<NarrativePublicationChange>();
            List<NarrativeEvaluationResult> evaluations =
                new List<NarrativeEvaluationResult>();
            long narrativeTrustModifier = 0L;
            long narrativeLoyaltyModifier = 0L;

            foreach (NarrativeDefinition narrative in narrativeOrder)
            {
                long aggregatedChange = aggregatedEffects[narrative];
                if (!FitsInt(aggregatedChange))
                {
                    return NumericOverflow(report, sourceDayIndex, sourceReportIndex);
                }

                if (!runtimeStateByNarrative.TryGetValue(narrative, out NarrativeRuntimeState runtimeState))
                {
                    return PublicationResult.Failure(
                        PublicationFailureReason.MissingNarrativeRuntimeState,
                        $"Narrative '{narrative.name}' is affected by the publication but is not initialized in the active Campaign.",
                        report,
                        sourceDayIndex,
                        sourceReportIndex);
                }

                int strengthChange = (int)aggregatedChange;
                narrativeChanges.Add(new NarrativePublicationChange(narrative, strengthChange));
                NarrativeEvaluationResult evaluation = EvaluateNarrative(runtimeState, strengthChange);
                evaluations.Add(evaluation);
                narrativeTrustModifier += evaluation.TrustModifier;
                narrativeLoyaltyModifier += evaluation.LoyaltyModifier;
            }

            List<TriggeredConditionConsequence> triggeredConsequences =
                new List<TriggeredConditionConsequence>();
            HashSet<ConditionCombinationDefinition> triggeredRules =
                new HashSet<ConditionCombinationDefinition>();
            long conditionTrustModifier = 0L;
            long conditionLoyaltyModifier = 0L;
            if (conditionCombinations != null)
            {
                foreach (ConditionCombinationDefinition combination in conditionCombinations)
                {
                    if (
                        combination == null ||
                        combination.RequiredConditions.Count == 0 ||
                        !triggeredRules.Add(combination) ||
                        !AllConditionsPresent(combination.RequiredConditions, presentConditionSet))
                    {
                        continue;
                    }

                    TriggeredConditionConsequence consequence =
                        new TriggeredConditionConsequence(combination);
                    triggeredConsequences.Add(consequence);
                    conditionTrustModifier += consequence.TrustDelta;
                    conditionLoyaltyModifier += consequence.LoyaltyDelta;
                }
            }

            List<DirectiveRuleEvaluation> directiveEvaluations = new List<DirectiveRuleEvaluation>();
            long directiveLoyaltyModifier = 0L;
            bool violatedDirective = false;
            if (directive != null)
            {
                foreach (DirectiveRuleData rule in directive.Rules)
                {
                    if (rule == null || rule.TargetNarrative == null)
                    {
                        continue;
                    }

                    int change = aggregatedEffects.TryGetValue(rule.TargetNarrative, out long rawChange)
                        ? (int)rawChange
                        : 0;
                    DirectiveRuleOutcome outcome = DirectiveRuleOutcome.Neutral;
                    int modifier = 0;
                    if (change != 0)
                    {
                        bool positiveDesired = rule.DesiredDirection == DirectiveRuleDirection.Positive;
                        bool complied = positiveDesired ? change > 0 : change < 0;
                        outcome = complied ? DirectiveRuleOutcome.Complied : DirectiveRuleOutcome.Violated;
                        modifier = complied
                            ? rule.ComplianceLoyaltyReward
                            : rule.ViolationLoyaltyPenalty;
                        violatedDirective |= !complied;
                        directiveLoyaltyModifier += modifier;
                    }

                    directiveEvaluations.Add(new DirectiveRuleEvaluation(rule, change, outcome, modifier));
                }
            }

            long finalTrust = baseTrust + narrativeTrustModifier + conditionTrustModifier;
            long finalLoyalty = baseLoyalty + narrativeLoyaltyModifier +
                conditionLoyaltyModifier + directiveLoyaltyModifier;
            if (
                !FitsInt(narrativeTrustModifier) ||
                !FitsInt(narrativeLoyaltyModifier) ||
                !FitsInt(conditionTrustModifier) ||
                !FitsInt(conditionLoyaltyModifier) ||
                !FitsInt(directiveLoyaltyModifier) ||
                !FitsInt(finalTrust) ||
                !FitsInt(finalLoyalty))
            {
                return NumericOverflow(report, sourceDayIndex, sourceReportIndex);
            }

            return PublicationResult.Success(
                report,
                sourceDayIndex,
                sourceReportIndex,
                headline,
                string.Join(" ", bodyFragments),
                orderedChoices,
                (int)baseTrust,
                (int)baseLoyalty,
                (int)narrativeTrustModifier,
                (int)narrativeLoyaltyModifier,
                (int)conditionTrustModifier,
                (int)conditionLoyaltyModifier,
                directive,
                (int)directiveLoyaltyModifier,
                violatedDirective,
                (int)finalTrust,
                (int)finalLoyalty,
                narrativeChanges,
                evaluations,
                presentConditionOrder,
                triggeredConsequences,
                directiveEvaluations);
        }

        private static PublicationResult ValidateAndOrderSelections(
            ReportData report,
            PublicationSelection selection,
            int sourceDayIndex,
            int sourceReportIndex,
            out List<ChoiceData> orderedChoices)
        {
            orderedChoices = null;

            if (report == null)
            {
                return PublicationResult.Failure(
                    PublicationFailureReason.MissingReport,
                    "A Report is required to calculate a publication.",
                    null,
                    sourceDayIndex,
                    sourceReportIndex);
            }

            if (selection == null)
            {
                return PublicationResult.Failure(
                    PublicationFailureReason.MissingSelections,
                    "Publication selections were not provided.",
                    report,
                    sourceDayIndex,
                    sourceReportIndex);
            }

            int headlineSections = 0;
            foreach (EditorSectionData section in report.Sections)
            {
                if (section == null)
                {
                    return PublicationResult.Failure(
                        PublicationFailureReason.InvalidReportStructure,
                        "The Report contains a missing Section reference.",
                        report,
                        sourceDayIndex,
                        sourceReportIndex);
                }

                if (section.OutputRole == PublicationOutputRole.Headline)
                {
                    headlineSections++;
                }
            }

            if (headlineSections != 1)
            {
                return PublicationResult.Failure(
                    PublicationFailureReason.InvalidReportStructure,
                    $"The Report must contain exactly one Headline Section, but contains {headlineSections}.",
                    report,
                    sourceDayIndex,
                    sourceReportIndex);
            }

            Dictionary<EditorSectionData, SectionChoiceSelection> submittedBySection =
                new Dictionary<EditorSectionData, SectionChoiceSelection>();

            foreach (SectionChoiceSelection submitted in selection.Sections)
            {
                if (submitted == null || submitted.Section == null)
                {
                    return PublicationResult.Failure(
                        PublicationFailureReason.ForeignSection,
                        "A submitted selection does not identify a valid Report Section.",
                        report,
                        sourceDayIndex,
                        sourceReportIndex);
                }

                if (!ContainsReference(report.Sections, submitted.Section))
                {
                    return PublicationResult.Failure(
                        PublicationFailureReason.ForeignSection,
                        $"Submitted Section '{submitted.Section.SectionTitle}' does not belong to Report '{report.name}'.",
                        report,
                        sourceDayIndex,
                        sourceReportIndex);
                }

                if (submittedBySection.ContainsKey(submitted.Section))
                {
                    return PublicationResult.Failure(
                        PublicationFailureReason.MultipleSelectionsForSection,
                        $"Section '{submitted.Section.SectionTitle}' was submitted more than once.",
                        report,
                        sourceDayIndex,
                        sourceReportIndex);
                }

                submittedBySection.Add(submitted.Section, submitted);
            }

            orderedChoices = new List<ChoiceData>(report.Sections.Count);
            foreach (EditorSectionData section in report.Sections)
            {
                if (!submittedBySection.TryGetValue(section, out SectionChoiceSelection submitted))
                {
                    return PublicationResult.Failure(
                        PublicationFailureReason.MissingSectionSelection,
                        $"Section '{section.SectionTitle}' has no submitted Choice.",
                        report,
                        sourceDayIndex,
                        sourceReportIndex);
                }

                if (submitted.SelectedChoices.Count != 1)
                {
                    return PublicationResult.Failure(
                        submitted.SelectedChoices.Count == 0
                            ? PublicationFailureReason.MissingSectionSelection
                            : PublicationFailureReason.MultipleSelectionsForSection,
                        $"Section '{section.SectionTitle}' must have exactly one Choice, but has {submitted.SelectedChoices.Count}.",
                        report,
                        sourceDayIndex,
                        sourceReportIndex);
                }

                ChoiceData choice = submitted.SelectedChoices[0];
                if (choice == null || !ContainsReference(section.Choices, choice))
                {
                    return PublicationResult.Failure(
                        PublicationFailureReason.ForeignChoice,
                        $"The submitted Choice does not belong to Section '{section.SectionTitle}'.",
                        report,
                        sourceDayIndex,
                        sourceReportIndex);
                }

                if (
                    section.OutputRole == PublicationOutputRole.Headline &&
                    string.IsNullOrWhiteSpace(choice.PublicationText))
                {
                    return PublicationResult.Failure(
                        PublicationFailureReason.MissingHeadline,
                        $"The selected headline Choice in Section '{section.SectionTitle}' has no Publication Text.",
                        report,
                        sourceDayIndex,
                        sourceReportIndex);
                }

                orderedChoices.Add(choice);
            }

            return null;
        }

        private static NarrativeEvaluationResult EvaluateNarrative(
            NarrativeRuntimeState runtimeState,
            int aggregatedChange)
        {
            NarrativeDefinition narrative = runtimeState.Definition;
            NarrativeStateResolution resolution = NarrativeStateResolver.Resolve(
                narrative,
                runtimeState.CurrentStrength);
            NarrativeStateData resolvedState = resolution.State;
            int matchingStates = resolution.MatchingStateCount;

            if (aggregatedChange == 0)
            {
                return EvaluationWithoutModifier(
                    runtimeState,
                    aggregatedChange,
                    resolvedState,
                    matchingStates == 1 ? "" : "Current Narrative State could not be resolved uniquely.");
            }

            if (matchingStates != 1)
            {
                return EvaluationWithoutModifier(
                    runtimeState,
                    aggregatedChange,
                    resolvedState,
                    "Current Narrative State could not be resolved uniquely; no modifier was applied.");
            }

            if (!resolvedState.VisibleInNotebook)
            {
                return EvaluationWithoutModifier(
                    runtimeState,
                    aggregatedChange,
                    resolvedState,
                    "The current Narrative State is hidden and not established; no modifier was applied.");
            }

            if (resolvedState.MinStrength < 0 && resolvedState.MaxStrength > 0)
            {
                return EvaluationWithoutModifier(
                    runtimeState,
                    aggregatedChange,
                    resolvedState,
                    "The visible Narrative State crosses zero and has ambiguous direction; no modifier was applied.");
            }

            int currentDirection = Math.Sign(runtimeState.CurrentStrength);
            if (currentDirection == 0)
            {
                return EvaluationWithoutModifier(
                    runtimeState,
                    aggregatedChange,
                    resolvedState,
                    "The established Narrative is at neutral strength and has no direction; no modifier was applied.");
            }

            bool supports = currentDirection == Math.Sign(aggregatedChange);
            NarrativeEvaluationType evaluation = supports
                ? NarrativeEvaluationType.Support
                : NarrativeEvaluationType.Contradiction;
            int trustModifier = supports
                ? resolvedState.SupportingTrustModifier
                : resolvedState.ContradictingTrustModifier;
            // Narrative alignment represents the public's established expectations.
            // It modifies Public Trust only; Ministry Loyalty remains exclusively
            // driven by authored choices, Directives, Documents, and Conditions.
            const int loyaltyModifier = 0;

            return new NarrativeEvaluationResult(
                narrative,
                runtimeState.CurrentStrength,
                aggregatedChange,
                evaluation,
                trustModifier,
                loyaltyModifier,
                resolvedState,
                string.Empty);
        }

        private static NarrativeEvaluationResult EvaluationWithoutModifier(
            NarrativeRuntimeState runtimeState,
            int aggregatedChange,
            NarrativeStateData resolvedState,
            string diagnostic)
        {
            return new NarrativeEvaluationResult(
                runtimeState.Definition,
                runtimeState.CurrentStrength,
                aggregatedChange,
                NarrativeEvaluationType.None,
                0,
                0,
                resolvedState,
                diagnostic);
        }

        private static Dictionary<NarrativeDefinition, NarrativeRuntimeState> BuildNarrativeLookup(
            IReadOnlyList<NarrativeRuntimeState> narrativeStates)
        {
            Dictionary<NarrativeDefinition, NarrativeRuntimeState> lookup =
                new Dictionary<NarrativeDefinition, NarrativeRuntimeState>();

            if (narrativeStates == null)
            {
                return lookup;
            }

            foreach (NarrativeRuntimeState state in narrativeStates)
            {
                if (
                    state != null &&
                    state.Definition != null &&
                    !lookup.ContainsKey(state.Definition))
                {
                    lookup.Add(state.Definition, state);
                }
            }

            return lookup;
        }

        private static bool ContainsReference<T>(IReadOnlyList<T> items, T target)
            where T : class
        {
            foreach (T item in items)
            {
                if (ReferenceEquals(item, target))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool AllConditionsPresent(
            IReadOnlyList<ConditionDefinition> required,
            HashSet<ConditionDefinition> present)
        {
            foreach (ConditionDefinition condition in required)
            {
                if (condition == null || !present.Contains(condition))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool FitsInt(long value)
        {
            return value >= int.MinValue && value <= int.MaxValue;
        }

        private static PublicationResult NumericOverflow(
            ReportData report,
            int sourceDayIndex,
            int sourceReportIndex)
        {
            return PublicationResult.Failure(
                PublicationFailureReason.NumericOverflow,
                "Authored publication effects exceed the supported signed integer range.",
                report,
                sourceDayIndex,
                sourceReportIndex);
        }
    }
}
