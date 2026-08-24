#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using ProjectTruth.Core;
using ProjectTruth.Data;
using ProjectTruth.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectTruth.Editor
{
    [InitializeOnLoad]
    internal static class PhaseFourValidationRunner
    {
        private const string CampaignPath = "Assets/_Project/Data/Tests/Test_Campaign.asset";
        private const string SessionValidationKey = "ProjectTruth.PhaseFourValidationComplete.10_5";

        static PhaseFourValidationRunner()
        {
            EditorApplication.delayCall += RunOncePerEditorSession;
        }

        [MenuItem("Tools/Project Truth/Validate Phase 4 Publication System")]
        public static void ValidatePublicationSystem()
        {
            CampaignDefinition campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignPath);
            if (campaign == null)
            {
                Debug.LogWarning("[ProjectTruth] Phase 4 validation is waiting for Test_Campaign.asset.");
                return;
            }

            GameObject sessionObject = new GameObject("PhaseFourValidationSession");
            sessionObject.hideFlags = HideFlags.HideAndDontSave;
            GameSession session = sessionObject.AddComponent<GameSession>();
            List<ReportData> temporaryReports = new List<ReportData>();

            try
            {
                AssignCampaign(session, campaign);
                Require(session.StartNewGame(), "Test GameSession failed to start.");
                ValidateSelectionAndBaseCalculation(session);
                ValidateNarrativeEvaluation(session, temporaryReports);

                session.StartNewGame();
                ValidateApplication(session);
                ValidatePrimaryAndNarrativeClamping(session);
                Debug.Log("[ProjectTruth] Phase 4 publication validation passed.");
            }
            catch (Exception exception)
            {
                Debug.LogError($"[ProjectTruth] Phase 4 publication validation failed: {exception}");
            }
            finally
            {
                foreach (ReportData report in temporaryReports)
                {
                    UnityEngine.Object.DestroyImmediate(report);
                }

                UnityEngine.Object.DestroyImmediate(sessionObject);
            }
        }

        private static void RunOncePerEditorSession()
        {
            if (SessionState.GetBool(SessionValidationKey, false) || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignPath) == null)
            {
                return;
            }

            SessionState.SetBool(SessionValidationKey, true);
            ValidatePublicationSystem();
        }

        private static void ValidateSelectionAndBaseCalculation(GameSession session)
        {
            ReportData report = session.CurrentReport;
            PublicationProcessor processor = new PublicationProcessor();
            PublicationSelection validSelection = SelectChoiceIndex(report, 0);

            int trustBefore = session.PublicTrust;
            int loyaltyBefore = session.MinistryLoyalty;
            int reportIndexBefore = session.CurrentReportIndex;
            PublicationResult result = processor.Calculate(session, validSelection);

            Require(result.IsSuccess, result.FailureMessage);
            Require(result.Headline == report.Sections[0].Choices[0].PublicationText, "Headline assembly is incorrect.");
            Require(result.Body == report.Sections[1].Choices[0].PublicationText, "Body assembly/order is incorrect.");
            Require(result.BaseTrustDelta == 0, "Unexpected base Trust total for test Choices.");
            Require(result.BaseLoyaltyDelta == 4, "Unexpected base Loyalty total for test Choices.");
            Require(result.NarrativeTrustModifier == 0, "Hidden neutral Narratives applied a Trust modifier.");
            Require(result.NarrativeLoyaltyModifier == 0, "Hidden neutral Narratives applied a Loyalty modifier.");
            Require(result.NarrativeChanges.Count == 2, "Multiple Narratives were not aggregated independently.");
            Require(FindChange(result, "Army") == 1, "Army Narrative aggregation is incorrect.");
            Require(FindChange(result, "Public Mood") == 4, "Public Mood Narrative aggregation is incorrect.");
            Require(result.CollectedConditions.Count == 3, "Hidden Conditions were not collected and deduplicated.");
            Require(result.TriggeredConditionConsequences.Count == 3, "Matching Condition rules did not all trigger.");
            Require(result.ConditionTrustModifier == -5, "Condition Trust modifiers are incorrect.");
            Require(result.ConditionLoyaltyModifier == -3, "Condition Loyalty modifiers are incorrect.");
            Require(result.FinalTrustDelta == -5, "Final Trust total does not include Condition effects.");
            Require(result.FinalLoyaltyDelta == 1, "Final Loyalty total does not include Condition effects.");
            Require(session.PublicTrust == trustBefore, "Calculate mutated Public Trust.");
            Require(session.MinistryLoyalty == loyaltyBefore, "Calculate mutated Ministry Loyalty.");
            Require(session.CurrentReportIndex == reportIndexBefore, "Calculate advanced the Report.");

            List<SectionChoiceSelection> missing = BuildSelections(report, 0);
            missing.RemoveAt(missing.Count - 1);
            RequireFailure(
                processor.Calculate(session, new PublicationSelection(missing)),
                PublicationFailureReason.MissingSectionSelection);

            List<SectionChoiceSelection> multiple = BuildSelections(report, 0);
            EditorSectionData firstSection = report.Sections[0];
            multiple[0] = new SectionChoiceSelection(
                firstSection,
                firstSection.Choices[0],
                firstSection.Choices[1]);
            RequireFailure(
                processor.Calculate(session, new PublicationSelection(multiple)),
                PublicationFailureReason.MultipleSelectionsForSection);

            List<SectionChoiceSelection> foreign = BuildSelections(report, 0);
            foreign[0] = new SectionChoiceSelection(firstSection, report.Sections[1].Choices[0]);
            RequireFailure(
                processor.Calculate(session, new PublicationSelection(foreign)),
                PublicationFailureReason.ForeignChoice);
        }

        private static void ValidateNarrativeEvaluation(
            GameSession session,
            List<ReportData> temporaryReports)
        {
            NarrativeDefinition army = FindNarrative(session, "Army");
            NarrativeDefinition stability = FindNarrative(session, "Public Mood");
            PublicationProcessor processor = new PublicationProcessor();

            session.ModifyNarrative(army, 7);
            ReportData positiveEffect = CreateNarrativeReport(
                temporaryReports,
                new NarrativeEffectData(army, 1));
            PublicationResult positiveSupport = CalculateTemporary(processor, session, positiveEffect);
            RequireEvaluation(positiveSupport, NarrativeEvaluationType.Support, 2, 1);

            ReportData negativeEffect = CreateNarrativeReport(
                temporaryReports,
                new NarrativeEffectData(army, -1));
            PublicationResult positiveContradiction = CalculateTemporary(processor, session, negativeEffect);
            RequireEvaluation(positiveContradiction, NarrativeEvaluationType.Contradiction, -3, -2);

            session.ModifyNarrative(army, -14);
            PublicationResult negativeSupport = CalculateTemporary(processor, session, negativeEffect);
            RequireEvaluation(negativeSupport, NarrativeEvaluationType.Support, 2, 1);
            PublicationResult negativeContradiction = CalculateTemporary(processor, session, positiveEffect);
            RequireEvaluation(negativeContradiction, NarrativeEvaluationType.Contradiction, -3, -2);

            session.ModifyNarrative(army, 7);
            PublicationResult hiddenNeutral = CalculateTemporary(processor, session, positiveEffect);
            RequireEvaluation(hiddenNeutral, NarrativeEvaluationType.None, 0, 0);

            session.ModifyNarrative(army, 7);
            ReportData repeatedNarrative = CreateNarrativeReport(
                temporaryReports,
                new NarrativeEffectData(army, 2),
                new NarrativeEffectData(army, 3));
            PublicationResult repeatedResult = CalculateTemporary(processor, session, repeatedNarrative);
            Require(FindChange(repeatedResult, "Army") == 5, "Repeated Narrative effects did not aggregate.");
            RequireEvaluation(repeatedResult, NarrativeEvaluationType.Support, 2, 1);

            ReportData zeroSum = CreateNarrativeReport(
                temporaryReports,
                new NarrativeEffectData(army, 2),
                new NarrativeEffectData(army, -2));
            PublicationResult zeroResult = CalculateTemporary(processor, session, zeroSum);
            Require(FindChange(zeroResult, "Army") == 0, "Zero-sum Narrative was not retained as neutral debug data.");
            RequireEvaluation(zeroResult, NarrativeEvaluationType.None, 0, 0);

            session.ModifyNarrative(stability, 7);
            ReportData multipleNarratives = CreateNarrativeReport(
                temporaryReports,
                new NarrativeEffectData(army, 1),
                new NarrativeEffectData(stability, 1));
            PublicationResult multipleNarrativeResult = CalculateTemporary(processor, session, multipleNarratives);
            Require(multipleNarrativeResult.NarrativeEvaluations.Count == 2, "Multiple Narrative evaluations are missing.");
            Require(multipleNarrativeResult.NarrativeTrustModifier == 4, "Multiple Narrative Trust modifiers did not combine.");
            Require(multipleNarrativeResult.NarrativeLoyaltyModifier == 2, "Multiple Narrative Loyalty modifiers did not combine.");

            ReportData invalidHeadline = CreateNarrativeReport(
                temporaryReports,
                new NarrativeEffectData(army, 1));
            SetField(
                invalidHeadline,
                "sections",
                new List<EditorSectionData>
                {
                    new EditorSectionData(
                        "Not a Headline",
                        PublicationOutputRole.Body,
                        new ChoiceData("Choice", "Hint", "Body", 0, 0))
                });
            PublicationResult invalidHeadlineResult = processor.Calculate(
                invalidHeadline,
                SelectChoiceIndex(invalidHeadline, 0),
                session.NarrativeStates);
            RequireFailure(invalidHeadlineResult, PublicationFailureReason.InvalidReportStructure);
        }

        private static void ValidateApplication(GameSession session)
        {
            NarrativeDefinition army = FindNarrative(session, "Army");
            NarrativeDefinition stability = FindNarrative(session, "Public Mood");
            int armyInitial = army.InitialStrength;
            int stabilityInitial = stability.InitialStrength;
            ReportData sourceReport = session.CurrentReport;
            PublicationResult result = new PublicationProcessor().Calculate(
                session,
                SelectChoiceIndex(sourceReport, 0));

            Require(session.TryApplyPublication(result, out string failure), failure);
            Require(session.PublicTrust == 45, "Applied Trust result is incorrect.");
            Require(session.MinistryLoyalty == 51, "Applied Loyalty result is incorrect.");
            Require(session.FindNarrativeState(army).CurrentStrength == 1, "Army runtime strength was not applied.");
            Require(session.FindNarrativeState(stability).CurrentStrength == 4, "Stability runtime strength was not applied.");
            Require(session.AllPublishedPosts.Count == 1, "PublishedPost was not stored.");
            Require(session.AllPublishedPosts[0].PublicationOrder == 0, "PublishedPost order is not deterministic.");
            Require(session.AllPublishedPosts[0].DayIndex == 0, "PublishedPost Day association is incorrect.");
            Require(session.CurrentReport == null && session.CanEndDay, "Successful publication did not advance the Report.");
            Require(army.InitialStrength == armyInitial, "Publication mutated the Army Narrative asset.");
            Require(stability.InitialStrength == stabilityInitial, "Publication mutated the Stability Narrative asset.");

            int postCount = session.AllPublishedPosts.Count;
            int loyalty = session.MinistryLoyalty;
            Require(!session.ApplyPublication(result), "A stale PublicationResult was applied twice.");
            Require(session.AllPublishedPosts.Count == postCount, "Failed stale application created a Post.");
            Require(session.MinistryLoyalty == loyalty, "Failed stale application mutated state.");
        }

        private static void ValidatePrimaryAndNarrativeClamping(GameSession session)
        {
            session.ApplyTrustChange(int.MaxValue);
            Require(session.PublicTrust == 100, "Public Trust did not clamp at 100.");
            session.ApplyTrustChange(int.MinValue);
            Require(session.PublicTrust == 0, "Public Trust did not clamp at 0.");
            session.ApplyLoyaltyChange(int.MaxValue);
            Require(session.MinistryLoyalty == 100, "Ministry Loyalty did not clamp at 100.");
            session.ApplyLoyaltyChange(int.MinValue);
            Require(session.MinistryLoyalty == 0, "Ministry Loyalty did not clamp at 0.");

            NarrativeRuntimeState state = session.NarrativeStates[0];
            session.ModifyNarrative(state.Definition, int.MaxValue);
            Require(state.CurrentStrength == state.Definition.MaximumStrength, "Narrative did not clamp at its maximum.");
            session.ModifyNarrative(state.Definition, int.MinValue);
            Require(state.CurrentStrength == state.Definition.MinimumStrength, "Narrative did not clamp at its minimum.");
        }

        private static ReportData CreateNarrativeReport(
            List<ReportData> temporaryReports,
            params NarrativeEffectData[] effects)
        {
            ReportData report = ScriptableObject.CreateInstance<ReportData>();
            report.hideFlags = HideFlags.HideAndDontSave;
            report.name = "PhaseFourTemporaryReport";

            List<EditorSectionData> sections = new List<EditorSectionData>();
            for (int effectIndex = 0; effectIndex < effects.Length; effectIndex++)
            {
                PublicationOutputRole role = effectIndex == 0
                    ? PublicationOutputRole.Headline
                    : PublicationOutputRole.Body;
                sections.Add(
                    new EditorSectionData(
                        effectIndex == 0 ? "Headline" : $"Body {effectIndex}",
                        role,
                        new ChoiceData(
                            "Choice",
                            "Hint",
                            effectIndex == 0 ? "Test Headline" : $"Body fragment {effectIndex}.",
                            0,
                            0,
                            effects[effectIndex])));
            }

            SetField(report, "internalTitle", "Temporary validation report");
            SetField(report, "internalBody", "Temporary validation body.");
            SetField(report, "sections", sections);
            temporaryReports.Add(report);
            return report;
        }

        private static PublicationResult CalculateTemporary(
            PublicationProcessor processor,
            GameSession session,
            ReportData report)
        {
            PublicationResult result = processor.Calculate(
                report,
                SelectChoiceIndex(report, 0),
                session.NarrativeStates);
            Require(result.IsSuccess, result.FailureMessage);
            return result;
        }

        private static PublicationSelection SelectChoiceIndex(ReportData report, int choiceIndex)
        {
            return new PublicationSelection(BuildSelections(report, choiceIndex));
        }

        private static List<SectionChoiceSelection> BuildSelections(ReportData report, int choiceIndex)
        {
            List<SectionChoiceSelection> selections = new List<SectionChoiceSelection>();
            foreach (EditorSectionData section in report.Sections)
            {
                selections.Add(new SectionChoiceSelection(section, section.Choices[choiceIndex]));
            }

            return selections;
        }

        private static int FindChange(PublicationResult result, string designerName)
        {
            foreach (NarrativePublicationChange change in result.NarrativeChanges)
            {
                if (change.Narrative.DesignerName == designerName)
                {
                    return change.StrengthChange;
                }
            }

            throw new InvalidOperationException($"Narrative change '{designerName}' was not found.");
        }

        private static NarrativeDefinition FindNarrative(GameSession session, string designerName)
        {
            foreach (NarrativeRuntimeState state in session.NarrativeStates)
            {
                if (state.Definition.DesignerName == designerName)
                {
                    return state.Definition;
                }
            }

            throw new InvalidOperationException($"Narrative '{designerName}' was not initialized.");
        }

        private static void RequireEvaluation(
            PublicationResult result,
            NarrativeEvaluationType evaluation,
            int trustModifier,
            int loyaltyModifier)
        {
            Require(result.IsSuccess, result.FailureMessage);
            Require(result.NarrativeEvaluations.Count > 0, "Narrative evaluation is missing.");
            NarrativeEvaluationResult actual = result.NarrativeEvaluations[0];
            Require(actual.Evaluation == evaluation, $"Expected {evaluation}, received {actual.Evaluation}.");
            Require(actual.TrustModifier == trustModifier, "Narrative Trust modifier is incorrect.");
            Require(actual.LoyaltyModifier == loyaltyModifier, "Narrative Loyalty modifier is incorrect.");
        }

        private static void RequireFailure(PublicationResult result, PublicationFailureReason reason)
        {
            Require(!result.IsSuccess, "An invalid publication unexpectedly succeeded.");
            Require(result.FailureReason == reason, $"Expected failure {reason}, received {result.FailureReason}.");
        }

        private static void AssignCampaign(GameSession session, CampaignDefinition campaign)
        {
            SerializedObject serializedSession = new SerializedObject(session);
            serializedSession.FindProperty("campaign").objectReferenceValue = campaign;
            serializedSession.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
            {
                throw new MissingFieldException(target.GetType().FullName, fieldName);
            }

            field.SetValue(target, value);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
#endif
