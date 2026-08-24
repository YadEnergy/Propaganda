#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ProjectTruth.Data;
using UnityEditor;
using UnityEngine;

namespace ProjectTruth.Editor
{
    [InitializeOnLoad]
    internal static class PhaseTwoTestContentBuilder
    {
        private const string TestDataRoot = "Assets/_Project/Data/Tests";
        private const string ArmyNarrativePath = TestDataRoot + "/Test_ArmyStrength.asset";
        private const string StabilityNarrativePath = TestDataRoot + "/Test_GovernmentStability.asset";
        private const string DirectivePath = TestDataRoot + "/Test_Directive.asset";
        private const string ReportPath = TestDataRoot + "/Test_Report.asset";
        private const string DayPath = TestDataRoot + "/Test_Day.asset";

        static PhaseTwoTestContentBuilder()
        {
            EditorApplication.delayCall += CreateMissingTestContent;
        }

        [MenuItem("Tools/Project Truth/Create Missing Phase 2 Test Content")]
        public static void CreateMissingTestContent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            Directory.CreateDirectory(TestDataRoot);
            AssetDatabase.Refresh();

            NarrativeDefinition armyNarrative = LoadOrCreateNarrative(
                ArmyNarrativePath,
                "Army Strength",
                "The army is seen as broken.",
                "The army is seen as strong.");

            NarrativeDefinition stabilityNarrative = LoadOrCreateNarrative(
                StabilityNarrativePath,
                "Government Stability",
                "The government appears unstable.",
                "The government provides stability.");

            MailMessageData directive = LoadOrCreateDirective();
            ReportData report = LoadOrCreateReport(armyNarrative, stabilityNarrative);
            LoadOrCreateDay(directive, report);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectTruth] Phase 2 test content is present and ready.");
        }

        private static NarrativeDefinition LoadOrCreateNarrative(
            string path,
            string designerName,
            string negativeText,
            string positiveText)
        {
            NarrativeDefinition existing = AssetDatabase.LoadAssetAtPath<NarrativeDefinition>(path);
            if (existing != null)
            {
                return existing;
            }

            NarrativeDefinition narrative = ScriptableObject.CreateInstance<NarrativeDefinition>();
            SetField(narrative, "designerName", designerName);
            SetField(narrative, "minimumStrength", -10);
            SetField(narrative, "initialStrength", 0);
            SetField(narrative, "maximumStrength", 10);
            SetField(
                narrative,
                "states",
                new List<NarrativeStateData>
                {
                    new NarrativeStateData(-10, -3, negativeText, true, 1, -2, 0, -1),
                    new NarrativeStateData(-2, 2, string.Empty, false),
                    new NarrativeStateData(3, 10, positiveText, true, 2, -3, 1, -2)
                });

            AssetDatabase.CreateAsset(narrative, path);
            return narrative;
        }

        private static MailMessageData LoadOrCreateDirective()
        {
            MailMessageData existing = AssetDatabase.LoadAssetAtPath<MailMessageData>(DirectivePath);
            if (existing != null)
            {
                return existing;
            }

            MailMessageData directive = ScriptableObject.CreateInstance<MailMessageData>();
            SetField(directive, "messageType", MailMessageType.Directive);
            SetField(directive, "sender", "Office of Information Coordination");
            SetField(directive, "subject", "Daily Guidance — Maintain Public Confidence");
            SetField(
                directive,
                "body",
                "Present state institutions as capable and orderly. Avoid language that suggests a loss of control.");
            SetField(directive, "keepInArchive", true);
            AssetDatabase.CreateAsset(directive, DirectivePath);
            return directive;
        }

        private static ReportData LoadOrCreateReport(
            NarrativeDefinition armyNarrative,
            NarrativeDefinition stabilityNarrative)
        {
            ReportData existing = AssetDatabase.LoadAssetAtPath<ReportData>(ReportPath);
            if (existing != null)
            {
                return existing;
            }

            ChoiceData confidentHeadline = new ChoiceData(
                "Announce a swift government response",
                "Increases Ministry Loyalty. May slightly reduce Public Trust.",
                "Government Responds Swiftly to Regional Disruption",
                -1,
                2,
                new NarrativeEffectData(stabilityNarrative, 1));

            ChoiceData measuredHeadline = new ChoiceData(
                "Use a measured factual headline",
                "May increase Public Trust.",
                "Services Resume Following Regional Disruption",
                2,
                0);

            ChoiceData institutionalFraming = new ChoiceData(
                "Credit coordinated state institutions",
                "Increases Ministry Loyalty.",
                "Coordinated action by state institutions restored essential services.",
                0,
                2,
                new NarrativeEffectData(armyNarrative, 1),
                new NarrativeEffectData(stabilityNarrative, 2));

            ChoiceData sabotageFraming = new ChoiceData(
                "Blame unidentified foreign saboteurs",
                "Increases Ministry Loyalty. May reduce Public Trust.",
                "Officials believe the disruption was caused by foreign-backed saboteurs.",
                -2,
                4,
                new NarrativeEffectData(armyNarrative, 1),
                new NarrativeEffectData(stabilityNarrative, 1));

            ChoiceData reassuringTone = new ChoiceData(
                "Use a reassuring tone",
                "May increase Public Trust.",
                string.Empty,
                1,
                0,
                new NarrativeEffectData(stabilityNarrative, 1));

            ChoiceData forcefulTone = new ChoiceData(
                "Use a forceful tone",
                "The Ministry will approve this tone.",
                string.Empty,
                -1,
                2,
                new NarrativeEffectData(armyNarrative, 1));

            ReportData report = ScriptableObject.CreateInstance<ReportData>();
            SetField(report, "internalTitle", "Temporary interruption of regional services");
            SetField(
                report,
                "internalBody",
                "A short interruption affected transport and communications in one region. Services have resumed. " +
                "The cause remains under investigation, and no responsible party has been identified.");
            SetField(
                report,
                "sections",
                new List<EditorSectionData>
                {
                    new EditorSectionData(
                        "Headline",
                        PublicationOutputRole.Headline,
                        confidentHeadline,
                        measuredHeadline),
                    new EditorSectionData(
                        "Framing",
                        PublicationOutputRole.Body,
                        institutionalFraming,
                        sabotageFraming),
                    new EditorSectionData(
                        "Tone",
                        PublicationOutputRole.None,
                        reassuringTone,
                        forcefulTone)
                });

            AssetDatabase.CreateAsset(report, ReportPath);
            return report;
        }

        private static void LoadOrCreateDay(MailMessageData directive, ReportData report)
        {
            if (AssetDatabase.LoadAssetAtPath<DayDefinition>(DayPath) != null)
            {
                return;
            }

            DayDefinition day = ScriptableObject.CreateInstance<DayDefinition>();
            SetField(day, "displayName", "Test Day 1");
            SetField(day, "directive", directive);
            SetField(day, "reports", new List<ReportData> { report });
            AssetDatabase.CreateAsset(day, DayPath);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
            {
                throw new MissingFieldException(target.GetType().FullName, fieldName);
            }

            field.SetValue(target, value);
            if (target is UnityEngine.Object unityObject)
            {
                EditorUtility.SetDirty(unityObject);
            }
        }
    }
}
#endif
