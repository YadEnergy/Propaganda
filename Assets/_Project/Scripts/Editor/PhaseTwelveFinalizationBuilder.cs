#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ProjectTruth.Core;
using ProjectTruth.Data;
using ProjectTruth.Gameplay;
using ProjectTruth.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProjectTruth.Editor
{
    [InitializeOnLoad]
    internal static class PhaseTwelveFinalizationBuilder
    {
        private const string SessionKey = "ProjectTruth.Phase12.Finalization.v1";
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string CampaignPath = "Assets/_Project/Data/Tests/Test_Campaign.asset";
        private const float BottomBarHeight = 72f;
        private static readonly Vector2 MonitorSafeAnchorMin = new Vector2(124f / 2048f, 126f / 1152f);
        private static readonly Vector2 MonitorSafeAnchorMax = Vector2.one - MonitorSafeAnchorMin;

        private static readonly string[] ResponsivePrefabPaths =
        {
            "Assets/_Project/Prefabs/Applications/MailWindow.prefab",
            "Assets/_Project/Prefabs/Applications/BrowserWindow.prefab",
            "Assets/_Project/Prefabs/Applications/NotebookWindow.prefab",
            "Assets/_Project/Prefabs/Applications/MailMessageListItem.prefab",
            "Assets/_Project/Prefabs/Applications/ChoiceOption.prefab",
            "Assets/_Project/Prefabs/Applications/EditorSection.prefab",
            "Assets/_Project/Prefabs/Applications/PostCard.prefab",
            "Assets/_Project/Prefabs/Applications/NarrativeItem.prefab"
        };

        static PhaseTwelveFinalizationBuilder()
        {
            EditorApplication.delayCall += RunOnceAfterReload;
        }

        [MenuItem("Tools/Project Truth/Finalize and Validate Phase 12")]
        public static void FinalizeAndValidate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            ConfigureResponsivePrefabs();
            ConfigureMainScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ValidateProject();
        }

        [MenuItem("Tools/Project Truth/Validate Phase 12 Content Only")]
        public static void ValidateProject()
        {
            CampaignDefinition campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignPath);
            if (campaign == null)
            {
                Debug.LogError("[ProjectTruth] Phase 12 validation cannot find the Campaign.");
                return;
            }

            int errors = 0;
            errors += ValidateCampaign(campaign);
            errors += ValidateResolvedSchedule(campaign);
            errors += ValidateRuntimeThresholds(campaign);
            errors += ValidateSceneAndPrefabs();
            if (errors == 0)
            {
                Debug.Log("[ProjectTruth] Phase 12 validation passed: campaign, content, schedule, scene, and prefabs are structurally valid.");
            }
            else
            {
                Debug.LogError($"[ProjectTruth] Phase 12 validation found {errors} error(s).");
            }
        }

        private static void RunOnceAfterReload()
        {
            if (SessionState.GetBool(SessionKey, false))
            {
                return;
            }

            SessionState.SetBool(SessionKey, true);
            FinalizeAndValidate();
        }

        private static void ConfigureResponsivePrefabs()
        {
            foreach (string path in ResponsivePrefabPaths)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null)
                {
                    Debug.LogError($"[ProjectTruth] Missing responsive prefab '{path}'.");
                    continue;
                }

                try
                {
                    foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                    {
                        text.enableAutoSizing = false;
                        text.textWrappingMode = TextWrappingModes.Normal;
                    }

                    if (path.EndsWith("MailMessageListItem.prefab", StringComparison.Ordinal))
                    {
                        TMP_Text sender = root.transform.Find("SenderText")?.GetComponent<TMP_Text>();
                        TMP_Text subject = root.transform.Find("SubjectText")?.GetComponent<TMP_Text>();
                        if (sender != null)
                        {
                            sender.textWrappingMode = TextWrappingModes.NoWrap;
                            sender.overflowMode = TextOverflowModes.Ellipsis;
                        }

                        if (subject != null)
                        {
                            subject.textWrappingMode = TextWrappingModes.Normal;
                            subject.overflowMode = TextOverflowModes.Ellipsis;
                        }
                    }

                    foreach (ScrollRect scroll in root.GetComponentsInChildren<ScrollRect>(true))
                    {
                        scroll.horizontal = false;
                        scroll.vertical = true;
                        scroll.movementType = ScrollRect.MovementType.Clamped;
                    }

                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private static void ConfigureMainScene()
        {
            Scene scene = SceneManager.GetSceneByPath(MainScenePath);
            bool openedForSetup = !scene.IsValid() || !scene.isLoaded;
            if (openedForSetup)
            {
                scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Additive);
            }
            else if (scene.isDirty)
            {
                Debug.LogWarning("[ProjectTruth] Save MainGame before running Phase 12 finalization.");
                return;
            }

            Transform main = FindRoot(scene, "MainGame");
            RectTransform canvasRect = main?.Find("UI/Canvas") as RectTransform;
            if (canvasRect == null)
            {
                Debug.LogError("[ProjectTruth] MainGame Canvas is missing.");
                CloseIfNeeded(scene, openedForSetup);
                return;
            }

            Canvas canvas = canvasRect.GetComponent<Canvas>();
            CanvasScaler scaler = canvasRect.GetComponent<CanvasScaler>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2048f, 1152f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform desktopRoot = canvasRect.Find("DesktopRoot") as RectTransform;
            RectTransform windowRoot = canvasRect.Find("WindowRoot") as RectTransform;
            RectTransform bottomBar = canvasRect.Find("BottomSystemBar") as RectTransform;
            RectTransform transitionRoot = canvasRect.Find("TransitionRoot") as RectTransform;
            if (desktopRoot == null || windowRoot == null || bottomBar == null || transitionRoot == null)
            {
                Debug.LogError("[ProjectTruth] MainGame is missing a required responsive UI root.");
                CloseIfNeeded(scene, openedForSetup);
                return;
            }

            ConfigureSafeArea(desktopRoot);
            windowRoot.anchorMin = MonitorSafeAnchorMin;
            windowRoot.anchorMax = MonitorSafeAnchorMax;
            windowRoot.pivot = Vector2.one * 0.5f;
            windowRoot.anchoredPosition = new Vector2(0f, BottomBarHeight * 0.5f);
            windowRoot.sizeDelta = new Vector2(0f, -BottomBarHeight);
            Stretch(transitionRoot);

            bottomBar.anchorMin = new Vector2(MonitorSafeAnchorMin.x, MonitorSafeAnchorMin.y);
            bottomBar.anchorMax = new Vector2(MonitorSafeAnchorMax.x, MonitorSafeAnchorMin.y);
            bottomBar.pivot = new Vector2(0.5f, 0f);
            bottomBar.anchoredPosition = Vector2.zero;
            bottomBar.sizeDelta = new Vector2(0f, BottomBarHeight);

            ConfigureSafeArea(canvasRect.Find("NotificationRoot") as RectTransform);

            RectTransform background = desktopRoot?.Find("DesktopBackground") as RectTransform;
            if (background != null)
            {
                background.anchorMin = Vector2.zero;
                background.anchorMax = Vector2.one;
                background.offsetMin = Vector2.one * 8f;
                background.offsetMax = Vector2.one * -8f;
            }
            ConfigureDesktopIcon(desktopRoot?.Find("MailIcon") as RectTransform, new Vector2(56f, -52f));
            ConfigureDesktopIcon(desktopRoot?.Find("BrowserIcon") as RectTransform, new Vector2(56f, -200f));
            ConfigureDesktopIcon(desktopRoot?.Find("DocumentsIcon") as RectTransform, new Vector2(56f, -348f));
            ConfigureDesktopIcon(desktopRoot?.Find("NotebookIcon") as RectTransform, new Vector2(56f, -496f));

            RectTransform fadeOverlay = transitionRoot?.Find("FadeOverlay") as RectTransform;
            Stretch(fadeOverlay);
            ConfigureCenteredOverlayLabel(transitionRoot?.Find("DayLabel") as RectTransform, 760f, 140f, 80f);
            ConfigureCenteredOverlayLabel(transitionRoot?.Find("LowStatWarningLabel") as RectTransform, 980f, 260f, -130f);
            ConfigureCenteredOverlayLabel(transitionRoot?.Find("FailureLabel") as RectTransform, 1120f, 520f, 0f);

            AppWindowDragHandle[] handles = windowRoot.GetComponentsInChildren<AppWindowDragHandle>(true);
            DesktopWorkArea workArea = windowRoot.GetComponent<DesktopWorkArea>();
            if (workArea == null)
            {
                workArea = windowRoot.gameObject.AddComponent<DesktopWorkArea>();
            }

            SerializedObject serializedArea = new SerializedObject(workArea);
            serializedArea.FindProperty("workArea").objectReferenceValue = windowRoot;
            SerializedProperty serializedHandles = serializedArea.FindProperty("windowDragHandles");
            serializedHandles.arraySize = handles.Length;
            for (int index = 0; index < handles.Length; index++)
            {
                serializedHandles.GetArrayElementAtIndex(index).objectReferenceValue = handles[index];
                SerializedObject serializedHandle = new SerializedObject(handles[index]);
                serializedHandle.FindProperty("dragBoundary").objectReferenceValue = windowRoot;
                serializedHandle.ApplyModifiedPropertiesWithoutUndo();
            }

            serializedArea.ApplyModifiedPropertiesWithoutUndo();
            bottomBar.SetAsLastSibling();
            transitionRoot.SetAsLastSibling();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            CloseIfNeeded(scene, openedForSetup);
        }

        private static int ValidateCampaign(CampaignDefinition campaign)
        {
            int errors = 0;
            errors += Require(campaign.Days.Count == 7, "Campaign must contain seven Days.");
            errors += Require(campaign.StartDay == 1 && campaign.StartMonth == 8 && campaign.StartYear == 2007,
                "Campaign start date must be 01/08/2007.");
            errors += Require(campaign.Narratives.Count == 5, "Campaign must contain five Narratives.");
            errors += Require(campaign.Directives.Count == 10, "Campaign must contain ten Directives.");
            errors += Require(campaign.ConditionCombinations.Count == 18,
                "Campaign must contain eighteen Condition Combinations.");

            int[] expectedDraws = { 1, 2, 5, 5, 5, 5, 5 };
            HashSet<ReportData> reports = new HashSet<ReportData>();
            HashSet<ConditionDefinition> conditions = new HashSet<ConditionDefinition>();
            HashSet<NarrativeDefinition> usedNarratives = new HashSet<NarrativeDefinition>();
            HashSet<ReportPoolDefinition> pools = new HashSet<ReportPoolDefinition>();
            HashSet<string> stableIds = new HashSet<string>();
            int sectionCount = 0;
            int choiceCount = 0;
            for (int dayIndex = 0; dayIndex < campaign.Days.Count && dayIndex < expectedDraws.Length; dayIndex++)
            {
                DayDefinition day = campaign.Days[dayIndex];
                errors += Require(day != null, $"Day {dayIndex + 1} is missing.");
                if (day == null) continue;
                errors += Require(day.ReportsToDraw == expectedDraws[dayIndex],
                    $"Day {dayIndex + 1} has an incorrect Report draw count.");
                errors += Require(day.ReportPool != null, $"Day {dayIndex + 1} has no Report Pool.");
                if (day.ReportPool != null) pools.Add(day.ReportPool);
            }

            foreach (ReportPoolDefinition pool in pools)
            {
                foreach (ReportData report in pool.Reports)
                {
                    errors += Require(report != null && reports.Add(report),
                        $"Pool '{pool.name}' contains a null or duplicate Report.");
                }
            }

            errors += Require(pools.Count == 3, "Campaign must use exactly three Report Pools.");
            errors += Require(reports.Count == 28, "Campaign must contain 28 unique Reports.");
            foreach (ReportData report in reports)
            {
                errors += ValidateReport(report, campaign.ConditionCombinations, conditions, usedNarratives,
                    ref sectionCount, ref choiceCount);
                errors += ValidateStableId(report, stableIds);
            }

            errors += Require(sectionCount == 140, "Campaign must contain 140 Report Sections.");
            errors += Require(choiceCount == 420, "Campaign must contain 420 Choices.");
            errors += Require(conditions.Count == 12, "Campaign choices must use twelve Conditions.");
            errors += Require(usedNarratives.Count == 5, "Campaign choices must use all five Narratives.");
            errors += ValidatePublicationPaths(campaign, reports);

            HashSet<DirectiveDefinition> directives = new HashSet<DirectiveDefinition>();
            foreach (DirectiveDefinition directive in campaign.Directives)
            {
                errors += Require(directive != null && directives.Add(directive),
                    "Campaign contains a null or duplicate Directive.");
                if (directive == null) continue;
                errors += ValidateStableId(directive, stableIds);
                errors += Require(directive.MailMessage != null &&
                    directive.MailMessage.MessageType == MailMessageType.Directive,
                    $"Directive '{directive.name}' has invalid Mail.");
                errors += Require(directive.Rules.Count > 0, $"Directive '{directive.name}' has no rules.");
                foreach (DirectiveRuleData rule in directive.Rules)
                {
                    errors += Require(rule != null && rule.TargetNarrative != null,
                        $"Directive '{directive.name}' has a broken rule.");
                }
            }

            foreach (ConditionCombinationDefinition combination in campaign.ConditionCombinations)
            {
                errors += Require(combination != null && combination.RequiredConditions.Count >= 2,
                    "Campaign contains an invalid Condition Combination.");
                if (combination != null) errors += ValidateStableId(combination, stableIds);
            }

            foreach (NarrativeDefinition narrative in campaign.Narratives)
            {
                errors += Require(narrative != null, "Campaign contains a missing Narrative.");
                if (narrative != null) errors += ValidateStableId(narrative, stableIds);
            }

            return errors;
        }

        private static int ValidateReport(
            ReportData report,
            IReadOnlyList<ConditionCombinationDefinition> combinations,
            HashSet<ConditionDefinition> conditions,
            HashSet<NarrativeDefinition> narratives,
            ref int sectionCount,
            ref int choiceCount)
        {
            int errors = 0;
            errors += Require(!string.IsNullOrWhiteSpace(report.InternalTitle) &&
                !string.IsNullOrWhiteSpace(report.InternalBody), $"Report '{report.name}' has empty source text.");
            errors += Require(report.Sections.Count == 5, $"Report '{report.name}' must have five Sections.");
            int headlineCount = 0;
            bool hasNoEventPath = false;
            for (int sectionIndex = 0; sectionIndex < report.Sections.Count; sectionIndex++)
            {
                EditorSectionData section = report.Sections[sectionIndex];
                sectionCount++;
                errors += Require(section != null, $"Report '{report.name}' contains a null Section.");
                if (section == null) continue;
                if (section.OutputRole == PublicationOutputRole.Headline) headlineCount++;
                errors += Require(section.Choices.Count == 3,
                    $"Report '{report.name}' Section '{section.SectionTitle}' must have three Choices.");
                int conditionedChoices = 0;
                foreach (ChoiceData choice in section.Choices)
                {
                    choiceCount++;
                    errors += Require(choice != null && !string.IsNullOrWhiteSpace(choice.DisplayText) &&
                        !string.IsNullOrWhiteSpace(choice.PlayerHint) &&
                        !string.IsNullOrWhiteSpace(choice.PublicationText),
                        $"Report '{report.name}' has incomplete Choice text.");
                    if (choice == null) continue;
                    if (choice.HiddenConditions.Count > 0) conditionedChoices++;
                    foreach (ConditionDefinition condition in choice.HiddenConditions)
                        if (condition != null) conditions.Add(condition);
                    foreach (NarrativeEffectData effect in choice.NarrativeEffects)
                        if (effect != null && effect.Narrative != null) narratives.Add(effect.Narrative);
                }

                int expected = sectionIndex == report.Sections.Count - 1 ? 3 : 1;
                errors += Require(conditionedChoices == expected,
                    $"Report '{report.name}' Section {sectionIndex + 1} has incorrect hidden Condition distribution.");
                if (sectionIndex == report.Sections.Count - 1)
                {
                    foreach (ChoiceData choice in section.Choices)
                    {
                        if (choice != null && choice.HiddenConditions.Count == 1 &&
                            !SingleConditionTriggersCombination(choice.HiddenConditions[0], combinations))
                        {
                            hasNoEventPath = true;
                        }
                    }
                }
            }

            errors += Require(headlineCount == 1, $"Report '{report.name}' must have one Headline Section.");
            errors += Require(hasNoEventPath, $"Report '{report.name}' has no valid no-event path.");
            return errors;
        }

        private static bool SingleConditionTriggersCombination(
            ConditionDefinition condition,
            IReadOnlyList<ConditionCombinationDefinition> combinations)
        {
            foreach (ConditionCombinationDefinition combination in combinations)
            {
                if (combination != null && combination.RequiredConditions.Count == 1 &&
                    combination.RequiredConditions[0] == condition)
                {
                    return true;
                }
            }

            return false;
        }

        private static int ValidateResolvedSchedule(CampaignDefinition campaign)
        {
            GameObject sessionObject = new GameObject("Phase12ValidationSession");
            try
            {
                GameSession session = sessionObject.AddComponent<GameSession>();
                SetPrivateField(session, "campaign", campaign);
                if (!session.StartNewGame()) return Require(false, "GameSession failed to start.");
                List<List<ReportData>> reportSchedule = GetPrivateField<List<List<ReportData>>>(session,
                    "resolvedDayReports");
                List<DirectiveDefinition> directives = GetPrivateField<List<DirectiveDefinition>>(session,
                    "resolvedDirectives");
                int errors = Require(reportSchedule.Count == 7 && directives.Count == 7,
                    "Resolved campaign schedule must contain seven Days.");
                HashSet<ReportData> uniqueReports = new HashSet<ReportData>();
                HashSet<DirectiveDefinition> uniqueDirectives = new HashSet<DirectiveDefinition>();
                foreach (List<ReportData> dayReports in reportSchedule)
                    foreach (ReportData report in dayReports) uniqueReports.Add(report);
                foreach (DirectiveDefinition directive in directives)
                    if (directive != null) uniqueDirectives.Add(directive);
                errors += Require(uniqueReports.Count == 28,
                    "Resolved Report schedule contains duplicates or omissions.");
                errors += Require(uniqueDirectives.Count == 7,
                    "Resolved Directive schedule must use seven unique Directives.");
                return errors;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(sessionObject);
            }
        }

        private static int ValidateRuntimeThresholds(CampaignDefinition campaign)
        {
            GameObject sessionObject = new GameObject("Phase12ThresholdValidationSession");
            try
            {
                GameSession session = sessionObject.AddComponent<GameSession>();
                SetPrivateField(session, "campaign", campaign);
                int errors = 0;

                session.StartNewGame();
                SetPrivateField(session, "publicTrust", 0);
                SetPrivateField(session, "ministryLoyalty", 0);
                SetPrivateField(session, "directiveViolationCount", 12);
                InvokePrivate(session, "EvaluateFailureState");
                errors += Require(session.FailureReason == GameFailureReason.BothZero,
                    "Both-zero failure must have highest priority.");

                session.StartNewGame();
                SetPrivateField(session, "publicTrust", 0);
                SetPrivateField(session, "ministryLoyalty", 50);
                SetPrivateField(session, "directiveViolationCount", 12);
                InvokePrivate(session, "EvaluateFailureState");
                errors += Require(session.FailureReason == GameFailureReason.PublicTrustZero,
                    "Trust-zero failure priority is invalid.");

                session.StartNewGame();
                SetPrivateField(session, "publicTrust", 50);
                SetPrivateField(session, "ministryLoyalty", 0);
                SetPrivateField(session, "directiveViolationCount", 12);
                InvokePrivate(session, "EvaluateFailureState");
                errors += Require(session.FailureReason == GameFailureReason.MinistryLoyaltyZero,
                    "Loyalty-zero failure priority is invalid.");

                session.StartNewGame();
                SetPrivateField(session, "directiveViolationCount", 12);
                InvokePrivate(session, "EvaluateFailureState");
                errors += Require(session.FailureReason == GameFailureReason.DirectiveNoncompliance,
                    "Directive failure must trigger at twelve violations.");

                session.StartNewGame();
                int initialMail = session.ReceivedMail.Count;
                SetPrivateField(session, "directiveViolationCount", 2);
                InvokePrivate(session, "EvaluateDirectiveWarnings");
                errors += Require(session.ReceivedMail.Count == initialMail,
                    "Directive warning arrived before three violations.");
                SetPrivateField(session, "directiveViolationCount", 3);
                InvokePrivate(session, "EvaluateDirectiveWarnings");
                InvokePrivate(session, "EvaluateDirectiveWarnings");
                errors += Require(session.ReceivedMail.Count == initialMail + 1,
                    "First Directive warning must arrive exactly once at three violations.");
                SetPrivateField(session, "directiveViolationCount", 8);
                InvokePrivate(session, "EvaluateDirectiveWarnings");
                InvokePrivate(session, "EvaluateDirectiveWarnings");
                errors += Require(session.ReceivedMail.Count == initialMail + 2,
                    "Final Directive warning must arrive exactly once at eight violations.");

                session.StartNewGame();
                initialMail = session.ReceivedMail.Count;
                SetPrivateField(session, "publicTrust", 20);
                SetPrivateField(session, "ministryLoyalty", 20);
                InvokePrivate(session, "EvaluateLowStatWarnings");
                errors += Require(session.ReceivedMail.Count == initialMail,
                    "Low-stat warning threshold must be below, not equal to, twenty.");
                SetPrivateField(session, "publicTrust", 19);
                InvokePrivate(session, "EvaluateLowStatWarnings");
                InvokePrivate(session, "EvaluateLowStatWarnings");
                errors += Require(session.ReceivedMail.Count == initialMail + 1,
                    "Low-Trust warning must arrive exactly once.");

                ReceivedMailEntry temporaryWarning = session.ReceivedMail[session.ReceivedMail.Count - 1];
                session.MarkMailAsViewed(temporaryWarning);
                errors += Require(session.ReceivedMail.Contains(temporaryWarning),
                    "Viewing temporary warning Mail must not remove it immediately.");
                errors += Require(session.ReceivedMail.Contains(temporaryWarning),
                    "Viewed Mail must remain permanently archived after close cleanup.");

                session.StartNewGame();
                initialMail = session.ReceivedMail.Count;
                SetPrivateField(session, "publicTrust", 80);
                SetPrivateField(session, "ministryLoyalty", 80);
                InvokePrivate(session, "EvaluateHighStatMail");
                errors += Require(session.ReceivedMail.Count == initialMail,
                    "High-stat Mail threshold must be above, not equal to, eighty.");
                SetPrivateField(session, "publicTrust", 81);
                SetPrivateField(session, "ministryLoyalty", 81);
                InvokePrivate(session, "EvaluateHighStatMail");
                InvokePrivate(session, "EvaluateHighStatMail");
                errors += Require(session.ReceivedMail.Count == initialMail + 2,
                    "High-stat feedback Mail must arrive once per stat.");
                return errors;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(sessionObject);
            }
        }

        private static int ValidateSceneAndPrefabs()
        {
            int errors = 0;
            Scene scene = SceneManager.GetSceneByPath(MainScenePath);
            bool openedForValidation = !scene.IsValid() || !scene.isLoaded;
            if (!scene.IsValid() || !scene.isLoaded)
                scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Additive);
            Transform main = FindRoot(scene, "MainGame");
            Transform canvasTransform = main?.Find("UI/Canvas");
            Canvas canvas = canvasTransform?.GetComponent<Canvas>();
            CanvasScaler scaler = canvasTransform?.GetComponent<CanvasScaler>();
            errors += Require(canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay,
                "Canvas must use Screen Space Overlay.");
            errors += Require(scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize &&
                scaler.referenceResolution == new Vector2(2048f, 1152f) &&
                scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand,
                "Canvas Scaler configuration is invalid.");
            RectTransform windowRoot = canvasTransform?.Find("WindowRoot") as RectTransform;
            errors += Require(windowRoot != null && windowRoot.GetComponent<DesktopWorkArea>() != null,
                "Desktop work area is missing.");
            errors += Require(canvasTransform?.Find("BottomSystemBar") != null,
                "Bottom System Bar is missing.");
            errors += Require(canvasTransform?.Find("TransitionRoot/FadeOverlay") != null,
                "Full-screen Fade Overlay is missing.");
            foreach (string path in ResponsivePrefabPaths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                errors += Require(prefab != null, $"Required prefab '{path}' is missing.");
            }

            CloseIfNeeded(scene, openedForValidation);
            return errors;
        }

        private static int ValidatePublicationPaths(
            CampaignDefinition campaign,
            IEnumerable<ReportData> reports)
        {
            List<NarrativeRuntimeState> narrativeStates = new List<NarrativeRuntimeState>();
            foreach (NarrativeDefinition narrative in campaign.Narratives)
                if (narrative != null) narrativeStates.Add(new NarrativeRuntimeState(narrative));

            PublicationProcessor processor = new PublicationProcessor();
            int errors = 0;
            foreach (ReportData report in reports)
            {
                int pathCount = 1;
                foreach (EditorSectionData section in report.Sections)
                    pathCount *= section.Choices.Count;

                for (int path = 0; path < pathCount; path++)
                {
                    int remaining = path;
                    List<SectionChoiceSelection> selections =
                        new List<SectionChoiceSelection>(report.Sections.Count);
                    foreach (EditorSectionData section in report.Sections)
                    {
                        int choiceIndex = remaining % section.Choices.Count;
                        remaining /= section.Choices.Count;
                        selections.Add(new SectionChoiceSelection(section, section.Choices[choiceIndex]));
                    }

                    PublicationSelection selection = new PublicationSelection(selections);
                    PublicationResult baseResult = processor.Calculate(
                        report, selection, narrativeStates, 0, 0, campaign.ConditionCombinations);
                    if (!baseResult.IsSuccess || string.IsNullOrWhiteSpace(baseResult.Headline) ||
                        string.IsNullOrWhiteSpace(baseResult.Body))
                    {
                        errors += Require(false,
                            $"Report '{report.name}' has an invalid publication path ({path}).");
                        break;
                    }

                    HashSet<ConditionCombinationDefinition> triggered =
                        new HashSet<ConditionCombinationDefinition>();
                    foreach (TriggeredConditionConsequence consequence in
                        baseResult.TriggeredConditionConsequences)
                    {
                        if (consequence == null || consequence.Source == null ||
                            !triggered.Add(consequence.Source))
                        {
                            errors += Require(false,
                                $"Report '{report.name}' produced a duplicate Condition consequence.");
                            break;
                        }
                    }

                    foreach (DirectiveDefinition directive in campaign.Directives)
                    {
                        PublicationResult directed = processor.Calculate(
                            report, selection, narrativeStates, 0, 0,
                            campaign.ConditionCombinations, directive);
                        if (!directed.IsSuccess)
                        {
                            errors += Require(false,
                                $"Directive '{directive.name}' failed on Report '{report.name}'.");
                            continue;
                        }

                        int expectedModifier = 0;
                        bool expectedViolation = false;
                        foreach (DirectiveRuleEvaluation evaluation in directed.DirectiveRuleEvaluations)
                        {
                            expectedModifier += evaluation.LoyaltyModifier;
                            expectedViolation |= evaluation.Outcome == DirectiveRuleOutcome.Violated;
                            if (evaluation.Outcome == DirectiveRuleOutcome.Neutral &&
                                evaluation.LoyaltyModifier != 0)
                            {
                                errors += Require(false,
                                    $"Directive '{directive.name}' rewards or penalizes a neutral rule.");
                            }
                        }

                        if (directed.DirectiveLoyaltyModifier != expectedModifier ||
                            directed.PublicationViolatedDirective != expectedViolation ||
                            directed.FinalTrustDelta != baseResult.FinalTrustDelta)
                        {
                            errors += Require(false,
                                $"Directive '{directive.name}' produced inconsistent aggregate effects.");
                        }
                    }
                }
            }

            return errors;
        }

        private static int ValidateStableId(StableIdentifiedScriptableObject asset, HashSet<string> ids)
        {
            return Require(asset != null && !string.IsNullOrWhiteSpace(asset.StableId) && ids.Add(asset.StableId),
                asset == null ? "A content asset is missing." : $"Asset '{asset.name}' has an empty or duplicate stable ID.");
        }

        private static int Require(bool condition, string message)
        {
            if (condition) return 0;
            Debug.LogError("[ProjectTruth] " + message);
            return 1;
        }

        private static void ConfigureDesktopIcon(RectTransform icon, Vector2 anchoredPosition)
        {
            if (icon == null) return;
            icon.anchorMin = new Vector2(0f, 1f);
            icon.anchorMax = new Vector2(0f, 1f);
            icon.pivot = new Vector2(0f, 1f);
            icon.anchoredPosition = anchoredPosition;
        }

        private static void ConfigureSafeArea(RectTransform rect)
        {
            if (rect == null) return;
            rect.anchorMin = MonitorSafeAnchorMin;
            rect.anchorMax = MonitorSafeAnchorMax;
            rect.pivot = Vector2.one * 0.5f;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }

        private static void ConfigureCenteredOverlayLabel(RectTransform label, float width, float height, float y)
        {
            if (label == null) return;
            label.anchorMin = new Vector2(0.5f, 0.5f);
            label.anchorMax = new Vector2(0.5f, 0.5f);
            label.pivot = new Vector2(0.5f, 0.5f);
            label.anchoredPosition = new Vector2(0f, y);
            label.sizeDelta = new Vector2(width, height);
        }

        private static void Stretch(RectTransform rect)
        {
            if (rect == null) return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Transform FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == name) return root.transform;
            return null;
        }

        private static void CloseIfNeeded(Scene scene, bool openedForSetup)
        {
            if (openedForSetup && scene.IsValid() && scene.isLoaded)
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void SetPrivateField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new MissingFieldException(target.GetType().FullName, name);
            field.SetValue(target, value);
        }

        private static T GetPrivateField<T>(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new MissingFieldException(target.GetType().FullName, name);
            return (T)field.GetValue(target);
        }

        private static void InvokePrivate(object target, string name)
        {
            MethodInfo method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (method == null) throw new MissingMethodException(target.GetType().FullName, name);
            method.Invoke(target, null);
        }
    }
}
#endif
