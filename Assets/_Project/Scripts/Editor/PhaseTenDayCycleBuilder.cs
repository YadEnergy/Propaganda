#if UNITY_EDITOR
using System;
using ProjectTruth.Applications.Browser;
using ProjectTruth.Applications.Mail;
using ProjectTruth.Core;
using ProjectTruth.Data;
using ProjectTruth.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProjectTruth.Editor
{
    internal static class PhaseTenDayCycleBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string CampaignPath = "Assets/_Project/Data/Tests/Test_Campaign.asset";
        private const string DirectivePath = "Assets/_Project/Data/Tests/Test_Directive.asset";
        private const string ReportPath = "Assets/_Project/Data/Tests/Test_Report.asset";
        private const string BottomBarPath = "Assets/_Project/Prefabs/UI/BottomSystemBar.prefab";
        private const float BottomBarHeight = 72f;

        [MenuItem("Tools/Project Truth/Build Missing Phase 10 Day Cycle")]
        public static void BuildMissingDayCycle()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            CampaignDefinition campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignPath);
            MailMessageData directive = AssetDatabase.LoadAssetAtPath<MailMessageData>(DirectivePath);
            ReportData report = AssetDatabase.LoadAssetAtPath<ReportData>(ReportPath);
            if (campaign == null || directive == null || report == null)
            {
                Debug.LogWarning("[ProjectTruth] Phase 10 is waiting for the existing test Campaign content.");
                return;
            }

            ConfigureCampaign(campaign, directive, report);
            CreateBottomSystemBarPrefab();
            AssetDatabase.SaveAssets();
            WireMainGameScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectTruth] Phase 10 day cycle, system bar, and seven-Day test Campaign are present.");
        }

        private static void ConfigureCampaign(
            CampaignDefinition campaign,
            MailMessageData directive,
            ReportData report)
        {
            DayDefinition[] days = new DayDefinition[7];
            days[0] = EnsureDay("Assets/_Project/Data/Tests/Test_Day.asset", 1, directive, report);
            days[1] = EnsureDay("Assets/_Project/Data/Tests/Test_Day2.asset", 2, directive, report);
            for (int dayNumber = 3; dayNumber <= days.Length; dayNumber++)
            {
                days[dayNumber - 1] = EnsureDay(
                    $"Assets/_Project/Data/Tests/Test_Day{dayNumber}.asset",
                    dayNumber,
                    directive,
                    report);
            }

            SerializedObject serializedCampaign = new SerializedObject(campaign);
            serializedCampaign.FindProperty("startDay").intValue = 1;
            serializedCampaign.FindProperty("startMonth").intValue = 8;
            serializedCampaign.FindProperty("startYear").intValue = 2007;
            SerializedProperty dayList = serializedCampaign.FindProperty("days");
            dayList.arraySize = days.Length;
            for (int index = 0; index < days.Length; index++)
            {
                dayList.GetArrayElementAtIndex(index).objectReferenceValue = days[index];
            }

            serializedCampaign.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(campaign);
        }

        private static DayDefinition EnsureDay(
            string path,
            int dayNumber,
            MailMessageData directive,
            ReportData report)
        {
            DayDefinition day = AssetDatabase.LoadAssetAtPath<DayDefinition>(path);
            if (day == null)
            {
                day = ScriptableObject.CreateInstance<DayDefinition>();
                day.name = System.IO.Path.GetFileNameWithoutExtension(path);
                AssetDatabase.CreateAsset(day, path);
                SerializedObject newDay = new SerializedObject(day);
                newDay.FindProperty("stableId").stringValue = Guid.NewGuid().ToString("N");
                newDay.ApplyModifiedPropertiesWithoutUndo();
            }

            SerializedObject serializedDay = new SerializedObject(day);
            serializedDay.FindProperty("displayName").stringValue = $"DAY {dayNumber}";
            serializedDay.FindProperty("directive").objectReferenceValue = directive;
            SerializedProperty reports = serializedDay.FindProperty("reports");
            reports.arraySize = 1;
            reports.GetArrayElementAtIndex(0).objectReferenceValue = report;
            serializedDay.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(day);
            return day;
        }

        private static void CreateBottomSystemBarPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(BottomBarPath) != null)
            {
                return;
            }

            GameObject root = CreateUiObject(
                "BottomSystemBar",
                typeof(Image),
                typeof(BottomSystemBarView));
            root.GetComponent<Image>().color = new Color32(30, 42, 44, 255);

            GameObject endDay = CreateUiObject(
                "EndDayButton",
                typeof(Button),
                typeof(EndDayButtonView));
            endDay.transform.SetParent(root.transform, false);
            RectTransform buttonRect = endDay.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0f, 0.5f);
            buttonRect.anchorMax = new Vector2(0f, 0.5f);
            buttonRect.pivot = new Vector2(0f, 0.5f);
            buttonRect.anchoredPosition = new Vector2(40f, 0f);
            buttonRect.sizeDelta = new Vector2(210f, 48f);
            Button button = endDay.GetComponent<Button>();
            button.transition = Selectable.Transition.None;

            GameObject disabled = CreateVisual("DisabledVisual", endDay.transform, new Color32(76, 82, 83, 255));
            GameObject active = CreateVisual("ActiveVisual", endDay.transform, new Color32(45, 126, 69, 255));
            GameObject glow = CreateVisual("GlowVisual", endDay.transform, new Color32(105, 238, 126, 220));
            active.GetComponent<CanvasGroup>().alpha = 0f;
            glow.GetComponent<CanvasGroup>().alpha = 0f;
            glow.GetComponent<Image>().raycastTarget = false;
            CreateButtonLabel(disabled.transform, new Color32(163, 169, 168, 255));
            CreateButtonLabel(active.transform, Color.white);

            GameObject dateObject = CreateText(
                "DateText",
                "01/08/2007",
                24f,
                TextAlignmentOptions.Right,
                new Color32(225, 230, 224, 255));
            dateObject.transform.SetParent(root.transform, false);
            RectTransform dateRect = dateObject.GetComponent<RectTransform>();
            dateRect.anchorMin = new Vector2(1f, 0f);
            dateRect.anchorMax = new Vector2(1f, 1f);
            dateRect.pivot = new Vector2(1f, 0.5f);
            dateRect.anchoredPosition = new Vector2(-44f, 0f);
            dateRect.sizeDelta = new Vector2(260f, 0f);
            dateObject.GetComponent<TextMeshProUGUI>().raycastTarget = false;

            SerializedObject serializedButton = new SerializedObject(endDay.GetComponent<EndDayButtonView>());
            serializedButton.FindProperty("button").objectReferenceValue = button;
            serializedButton.FindProperty("disabledVisual").objectReferenceValue = disabled.GetComponent<CanvasGroup>();
            serializedButton.FindProperty("activeVisual").objectReferenceValue = active.GetComponent<CanvasGroup>();
            serializedButton.FindProperty("glowVisual").objectReferenceValue = glow.GetComponent<CanvasGroup>();
            serializedButton.FindProperty("animatedRoot").objectReferenceValue = buttonRect;
            serializedButton.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject serializedBar = new SerializedObject(root.GetComponent<BottomSystemBarView>());
            serializedBar.FindProperty("endDayButton").objectReferenceValue = endDay.GetComponent<EndDayButtonView>();
            serializedBar.FindProperty("dateText").objectReferenceValue = dateObject.GetComponent<TextMeshProUGUI>();
            serializedBar.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, BottomBarPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static GameObject CreateVisual(string name, Transform parent, Color color)
        {
            GameObject visual = CreateUiObject(name, typeof(CanvasGroup), typeof(Image));
            visual.transform.SetParent(parent, false);
            Stretch(visual.GetComponent<RectTransform>());
            visual.GetComponent<Image>().color = color;
            visual.GetComponent<Image>().raycastTarget = true;
            return visual;
        }

        private static void CreateButtonLabel(Transform parent, Color color)
        {
            GameObject labelObject = CreateText(
                "Label",
                "END DAY",
                22f,
                TextAlignmentOptions.Center,
                color);
            labelObject.transform.SetParent(parent, false);
            Stretch(labelObject.GetComponent<RectTransform>());
            TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
            label.fontStyle = FontStyles.Bold;
            label.raycastTarget = false;
        }

        private static void WireMainGameScene()
        {
            Scene scene = SceneManager.GetSceneByPath(MainScenePath);
            bool openedForSetup = !scene.IsValid() || !scene.isLoaded;
            if (openedForSetup)
            {
                scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Additive);
            }
            else if (scene.isDirty)
            {
                Debug.LogWarning(
                    "[ProjectTruth] MainGame has unsaved changes, so Phase 10 scene wiring was skipped. " +
                    "Save it and run Tools/Project Truth/Build Missing Phase 10 Day Cycle.");
                return;
            }

            Transform mainGame = FindRoot(scene, "MainGame");
            Transform systems = mainGame == null ? null : mainGame.Find("Systems");
            Transform canvas = mainGame == null ? null : mainGame.Find("UI/Canvas");
            RectTransform windowRoot = canvas == null ? null : canvas.Find("WindowRoot") as RectTransform;
            Transform transitionRoot = canvas == null ? null : canvas.Find("TransitionRoot");
            GameSession session = systems == null ? null : systems.GetComponentInChildren<GameSession>(true);
            if (systems == null || canvas == null || windowRoot == null || transitionRoot == null || session == null)
            {
                Debug.LogError("[ProjectTruth] MainGame is missing a required Phase 10 foundation reference.");
                CloseIfNeeded(scene, openedForSetup);
                return;
            }

            Vector2 safeAnchorMin = new Vector2(124f / 2048f, 126f / 1152f);
            Vector2 safeAnchorMax = Vector2.one - safeAnchorMin;
            windowRoot.anchorMin = safeAnchorMin;
            windowRoot.anchorMax = safeAnchorMax;
            windowRoot.pivot = Vector2.one * 0.5f;
            windowRoot.anchoredPosition = new Vector2(0f, BottomBarHeight * 0.5f);
            windowRoot.sizeDelta = new Vector2(0f, -BottomBarHeight);

            Transform existingBar = canvas.Find("BottomSystemBar");
            GameObject barObject = existingBar == null
                ? (GameObject)PrefabUtility.InstantiatePrefab(
                    AssetDatabase.LoadAssetAtPath<GameObject>(BottomBarPath),
                    canvas)
                : existingBar.gameObject;
            barObject.name = "BottomSystemBar";
            RectTransform barRect = barObject.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(safeAnchorMin.x, safeAnchorMin.y);
            barRect.anchorMax = new Vector2(safeAnchorMax.x, safeAnchorMin.y);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta = new Vector2(0f, BottomBarHeight);

            BottomSystemBarView bottomBar = barObject.GetComponent<BottomSystemBarView>();
            SerializedObject serializedBar = new SerializedObject(bottomBar);
            serializedBar.FindProperty("gameSession").objectReferenceValue = session;
            serializedBar.ApplyModifiedPropertiesWithoutUndo();

            Transform mailIcon = canvas.Find("DesktopRoot/MailIcon");
            Transform browserIcon = canvas.Find("DesktopRoot/BrowserIcon");
            AppWindow[] windows = windowRoot.GetComponentsInChildren<AppWindow>(true);
            MailController mailController = mailIcon == null ? null : mailIcon.GetComponent<MailController>();
            BrowserController browserController = browserIcon == null ? null : browserIcon.GetComponent<BrowserController>();
            DayTransitionView transition = transitionRoot.GetComponent<DayTransitionView>();
            if (mailController == null || browserController == null || transition == null || windows.Length == 0)
            {
                Debug.LogError("[ProjectTruth] Phase 10 could not find the existing application controllers or windows.");
                CloseIfNeeded(scene, openedForSetup);
                return;
            }

            Transform flowTransform = systems.Find("DayFlow");
            GameObject flowObject = flowTransform == null
                ? new GameObject("DayFlow", typeof(DayFlowController))
                : flowTransform.gameObject;
            if (flowTransform == null)
            {
                flowObject.transform.SetParent(systems, false);
            }

            DayFlowController flow = flowObject.GetComponent<DayFlowController>();
            SerializedObject serializedFlow = new SerializedObject(flow);
            serializedFlow.FindProperty("gameSession").objectReferenceValue = session;
            serializedFlow.FindProperty("bottomSystemBar").objectReferenceValue = bottomBar;
            serializedFlow.FindProperty("dayTransition").objectReferenceValue = transition;
            SerializedProperty serializedWindows = serializedFlow.FindProperty("applicationWindows");
            serializedWindows.arraySize = windows.Length;
            for (int index = 0; index < windows.Length; index++)
            {
                serializedWindows.GetArrayElementAtIndex(index).objectReferenceValue = windows[index];
            }

            serializedFlow.FindProperty("browserController").objectReferenceValue = browserController;
            serializedFlow.FindProperty("mailController").objectReferenceValue = mailController;
            serializedFlow.ApplyModifiedPropertiesWithoutUndo();

            barObject.transform.SetAsLastSibling();
            transitionRoot.SetAsLastSibling();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            CloseIfNeeded(scene, openedForSetup);
        }

        private static Transform FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root.transform;
                }
            }

            return null;
        }

        private static void CloseIfNeeded(Scene scene, bool openedForSetup)
        {
            if (openedForSetup)
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static GameObject CreateUiObject(string name, params Type[] additionalComponents)
        {
            Type[] components = new Type[additionalComponents.Length + 1];
            components[0] = typeof(RectTransform);
            additionalComponents.CopyTo(components, 1);
            return new GameObject(name, components);
        }

        private static GameObject CreateText(
            string name,
            string value,
            float fontSize,
            TextAlignmentOptions alignment,
            Color color)
        {
            GameObject textObject = CreateUiObject(name, typeof(TextMeshProUGUI));
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            return textObject;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
#endif
