#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using ProjectTruth.Data;
using UnityEditor;
using UnityEngine;

namespace ProjectTruth.Editor
{
    [InitializeOnLoad]
    public static class PhaseThirteenBuilder
    {
        static PhaseThirteenBuilder()
        {
            EditorApplication.delayCall += Build;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode)
                return;

            GameObject browserWindow = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Applications/BrowserWindow.prefab");
            bool artPassMissing = browserWindow == null ||
                browserWindow.transform.Find(
                    "ContentRoot/BrowserContent/TabContent/IncomingReportRoot/" +
                    "ReportContent/ReportScroll/Viewport/ScrollContent/ReportPaper/" +
                    "SignatoryArea/SignatoryRoot") == null;
            if (artPassMissing)
                EditorApplication.delayCall += Build;
        }

        [MenuItem("Tools/Project Truth/Build Phase 13.1 Document & Notification Polish")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            try
            {
                PhaseThirteenContentBuilder.Build();
                PhaseThirteenUiBuilder.Build();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                int errors = ValidateCurrentCampaign();
                if (errors == 0)
                {
                    Debug.Log(
                        "[ProjectTruth] Phase 13.1 document tools, contextual cursor, permanent Mail, " +
                        "and notification semantics are present; Phase 13 content remains validated.");
                }
                else
                {
                    Debug.LogError($"[ProjectTruth] Phase 13 validation found {errors} error(s).");
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private static int ValidateCurrentCampaign()
        {
            int errors = 0;
            CampaignDefinition campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(
                PhaseThirteenContentBuilder.CampaignPath);
            if (campaign == null)
                return Error("Current Campaign asset is missing.");

            errors += Require(campaign.Documents.Count == 20,
                $"Campaign must contain exactly 20 Documents; found {campaign.Documents.Count}.");
            string[] documentGuids = AssetDatabase.FindAssets(
                "t:DocumentDefinition",
                new[] { PhaseThirteenContentBuilder.DocumentsRoot });
            errors += Require(documentGuids.Length == 20,
                $"Exactly 20 DocumentDefinition assets are required; found {documentGuids.Length}.");
            string[] ruleGuids = AssetDatabase.FindAssets(
                "t:LanguageRuleDefinition",
                new[] { PhaseThirteenContentBuilder.RulesRoot });
            errors += Require(ruleGuids.Length >= 15 && ruleGuids.Length <= 20,
                $"Expected 15-20 Language Rules; found {ruleGuids.Length}.");

            HashSet<DocumentDefinition> uniqueDocuments = new HashSet<DocumentDefinition>();
            HashSet<string> documentIds = new HashSet<string>();
            foreach (DocumentDefinition document in campaign.Documents)
            {
                errors += Require(document != null, "Campaign contains a null Document.");
                if (document == null) continue;
                errors += Require(uniqueDocuments.Add(document), $"Document '{document.name}' is duplicated.");
                errors += Require(documentIds.Add(document.StableId),
                    $"Document stable ID '{document.StableId}' is duplicated.");
                int wordCount = 0;
                int interactive = 0;
                foreach (DocumentTextSegmentData segment in document.ContentSegments)
                {
                    if (segment == null) continue;
                    wordCount += CountWords(segment.Text);
                    if (segment.Interactive) interactive++;
                }
                errors += Require(wordCount >= 180 && wordCount <= 350,
                    $"Document '{document.name}' has {wordCount} words; expected 180-350.");
                errors += Require(interactive >= 5,
                    $"Document '{document.name}' needs several interactive spans; found {interactive}.");
            }

            errors += Require(campaign.Days.Count == 7, "Campaign must retain seven Days.");
            for (int dayIndex = 0; dayIndex < campaign.Days.Count; dayIndex++)
            {
                DayDefinition day = campaign.Days[dayIndex];
                if (day == null)
                {
                    errors += Error($"Day {dayIndex + 1} is missing.");
                    continue;
                }
                int expected = dayIndex < 2 ? 0 : 3;
                errors += Require(day.DocumentsToProcess == expected,
                    $"Day {dayIndex + 1} requires {expected} Documents, found {day.DocumentsToProcess}.");
            }

            errors += Require(campaign.Directives.Count == 10,
                "Campaign must retain ten DirectiveDefinitions.");
            foreach (DirectiveDefinition directive in campaign.Directives)
            {
                if (directive == null)
                {
                    errors += Error("Campaign contains a null Directive.");
                    continue;
                }
                errors += Require(directive.LanguageRules.Count >= 2 && directive.LanguageRules.Count <= 4,
                    $"Directive '{directive.name}' must contain 2-4 Language Rules.");
                errors += Require(directive.CompatibleDocuments.Count >= 3,
                    $"Directive '{directive.name}' needs at least three compatible Documents.");
                HashSet<DocumentDefinition> compatible =
                    new HashSet<DocumentDefinition>(directive.CompatibleDocuments);
                errors += Require(compatible.Count == directive.CompatibleDocuments.Count,
                    $"Directive '{directive.name}' repeats a compatible Document.");
                foreach (LanguageRuleDefinition rule in directive.LanguageRules)
                {
                    bool covered = false;
                    foreach (DocumentDefinition document in compatible)
                    {
                        if (document != null && document.ContainsRule(rule))
                        {
                            covered = true;
                            break;
                        }
                    }
                    errors += Require(covered,
                        $"Directive '{directive.name}' cannot cover Language Rule '{rule?.name}'.");
                }
            }

            errors += Require(
                AssetDatabase.LoadAssetAtPath<GameObject>(PhaseThirteenUiBuilder.DocumentsWindowPath) != null,
                "DocumentsWindow prefab is missing.");
            errors += Require(
                AssetDatabase.LoadAssetAtPath<GameObject>(PhaseThirteenUiBuilder.DocumentCardPath) != null,
                "DocumentSheetCard prefab is missing.");
            return errors;
        }

        private static int CountWords(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;
            return System.Text.RegularExpressions.Regex.Matches(text, @"\b[\w'-]+\b").Count;
        }

        private static int Require(bool condition, string message)
        {
            return condition ? 0 : Error(message);
        }

        private static int Error(string message)
        {
            Debug.LogError($"[ProjectTruth] Phase 13 validation: {message}");
            return 1;
        }
    }
}
#endif
