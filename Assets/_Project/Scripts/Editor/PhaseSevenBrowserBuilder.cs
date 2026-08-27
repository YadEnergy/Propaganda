#if UNITY_EDITOR
using ProjectTruth.Applications.Browser;
using ProjectTruth.Core;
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
    internal static class PhaseSevenBrowserBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string BrowserWindowPath = "Assets/_Project/Prefabs/Applications/BrowserWindow.prefab";
        private const string EditorSectionPath = "Assets/_Project/Prefabs/Applications/EditorSection.prefab";
        private const string ChoiceOptionPath = "Assets/_Project/Prefabs/Applications/ChoiceOption.prefab";
        private const string NotificationBadgePath = "Assets/_Project/Prefabs/UI/NotificationBadge.prefab";

        private static readonly Color Paper = new Color32(225, 224, 207, 255);
        private static readonly Color Panel = new Color32(198, 200, 187, 255);
        private static readonly Color Ink = new Color32(31, 38, 39, 255);
        private static readonly Color MutedInk = new Color32(77, 84, 82, 255);
        private static readonly Color TabInactive = new Color32(151, 158, 151, 255);
        private static readonly Color TabActive = new Color32(218, 220, 204, 255);
        private static readonly Color SelectedChoice = new Color32(112, 157, 126, 150);

        static PhaseSevenBrowserBuilder()
        {
            EditorApplication.delayCall += BuildMissingBrowserGameplay;
        }

        [MenuItem("Tools/Project Truth/Build Missing Phase 7 Browser Gameplay")]
        public static void BuildMissingBrowserGameplay()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (
                AssetDatabase.LoadAssetAtPath<GameObject>(BrowserWindowPath) == null ||
                AssetDatabase.LoadAssetAtPath<GameObject>(NotificationBadgePath) == null ||
                AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath) == null)
            {
                Debug.LogWarning("[ProjectTruth] Phase 7 is waiting for its Phase 5 Browser shell and notification assets.");
                return;
            }

            CreateChoiceOptionPrefab();
            CreateEditorSectionPrefab();
            CreateOrUpdateBrowserWindow();
            AssetDatabase.SaveAssets();
            WireMainGameScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectTruth] Phase 7 Browser gameplay assets and wiring are present.");
        }

        private static void CreateChoiceOptionPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ChoiceOptionPath) != null)
            {
                return;
            }

            GameObject root = CreateUiObject(
                "ChoiceOption",
                typeof(Image),
                typeof(Button),
                typeof(LayoutElement),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter),
                typeof(ChoiceOptionView));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(900f, 96f);
            Image rootImage = root.GetComponent<Image>();
            rootImage.color = Color.clear;

            LayoutElement rootLayout = root.GetComponent<LayoutElement>();
            rootLayout.minHeight = 88f;
            VerticalLayoutGroup vertical = root.GetComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset(48, 18, 12, 12);
            vertical.spacing = 5f;
            vertical.childControlWidth = true;
            vertical.childControlHeight = true;
            vertical.childForceExpandWidth = true;
            vertical.childForceExpandHeight = false;
            root.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject unselected = CreateLayoutIgnoredVisual(
                "UnselectedVisual",
                root.transform,
                new Color32(181, 184, 174, 255));
            GameObject selected = CreateLayoutIgnoredVisual(
                "SelectedVisual",
                root.transform,
                SelectedChoice);

            GameObject selectionMark = CreateUiObject("SelectionMark", typeof(Image), typeof(LayoutElement));
            selectionMark.transform.SetParent(selected.transform, false);
            RectTransform markRect = selectionMark.GetComponent<RectTransform>();
            markRect.anchorMin = new Vector2(0f, 0.5f);
            markRect.anchorMax = new Vector2(0f, 0.5f);
            markRect.pivot = new Vector2(0.5f, 0.5f);
            markRect.anchoredPosition = new Vector2(22f, 0f);
            markRect.sizeDelta = new Vector2(16f, 46f);
            selectionMark.GetComponent<Image>().color = new Color32(50, 111, 70, 255);
            selectionMark.GetComponent<Image>().raycastTarget = false;
            selectionMark.GetComponent<LayoutElement>().ignoreLayout = true;

            GameObject displayObject = CreateText(
                "DisplayText",
                "Choice display text",
                20f,
                TextAlignmentOptions.Left,
                Ink);
            displayObject.transform.SetParent(root.transform, false);
            displayObject.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

            GameObject hintObject = CreateText(
                "PlayerHintText",
                "Authored player hint remains visible.",
                16f,
                TextAlignmentOptions.Left,
                MutedInk);
            hintObject.transform.SetParent(root.transform, false);

            Button button = root.GetComponent<Button>();
            button.targetGraphic = rootImage;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color32(225, 232, 220, 255);
            colors.pressedColor = new Color32(190, 206, 192, 255);
            button.colors = colors;

            SerializedObject serializedView = new SerializedObject(root.GetComponent<ChoiceOptionView>());
            serializedView.FindProperty("button").objectReferenceValue = button;
            serializedView.FindProperty("displayText").objectReferenceValue = displayObject.GetComponent<TextMeshProUGUI>();
            serializedView.FindProperty("playerHintText").objectReferenceValue = hintObject.GetComponent<TextMeshProUGUI>();
            serializedView.FindProperty("selectedVisual").objectReferenceValue = selected;
            serializedView.FindProperty("unselectedVisual").objectReferenceValue = unselected;
            serializedView.FindProperty("animatedRoot").objectReferenceValue = rootRect;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, ChoiceOptionPath);
            Object.DestroyImmediate(root);
        }

        private static void CreateEditorSectionPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(EditorSectionPath) != null)
            {
                return;
            }

            GameObject root = CreateUiObject(
                "EditorSection",
                typeof(Image),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter),
                typeof(EditorSectionView));
            root.GetComponent<Image>().color = new Color32(210, 211, 197, 255);
            VerticalLayoutGroup vertical = root.GetComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset(14, 14, 12, 14);
            vertical.spacing = 10f;
            vertical.childControlWidth = true;
            vertical.childControlHeight = true;
            vertical.childForceExpandWidth = true;
            vertical.childForceExpandHeight = false;
            root.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject titleObject = CreateText(
                "SectionTitle",
                "SECTION",
                24f,
                TextAlignmentOptions.Left,
                Ink);
            titleObject.transform.SetParent(root.transform, false);
            titleObject.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
            LayoutElement titleLayout = titleObject.AddComponent<LayoutElement>();
            titleLayout.minHeight = 36f;

            GameObject choices = CreateUiObject(
                "ChoiceContainer",
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            choices.transform.SetParent(root.transform, false);
            VerticalLayoutGroup choiceLayout = choices.GetComponent<VerticalLayoutGroup>();
            choiceLayout.spacing = 8f;
            choiceLayout.childControlWidth = true;
            choiceLayout.childControlHeight = true;
            choiceLayout.childForceExpandWidth = true;
            choiceLayout.childForceExpandHeight = false;
            choices.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            SerializedObject serializedView = new SerializedObject(root.GetComponent<EditorSectionView>());
            serializedView.FindProperty("sectionTitle").objectReferenceValue = titleObject.GetComponent<TextMeshProUGUI>();
            serializedView.FindProperty("choiceContainer").objectReferenceValue = choices.GetComponent<RectTransform>();
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, EditorSectionPath);
            Object.DestroyImmediate(root);
        }

        private static void CreateOrUpdateBrowserWindow()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(BrowserWindowPath);
            try
            {
                Transform contentRoot = root.transform.Find("ContentRoot");
                if (contentRoot == null)
                {
                    Debug.LogError("[ProjectTruth] BrowserWindow is missing ContentRoot.");
                    return;
                }

                if (contentRoot.Find("BrowserContent") != null)
                {
                    return;
                }

                Transform placeholder = contentRoot.Find("ContentPlaceholder");
                if (placeholder != null)
                {
                    Object.DestroyImmediate(placeholder.gameObject);
                }

                Image background = contentRoot.GetComponent<Image>();
                if (background == null)
                {
                    background = contentRoot.gameObject.AddComponent<Image>();
                }

                background.color = Paper;
                background.raycastTarget = true;

                GameObject browserContent = CreateUiObject("BrowserContent");
                browserContent.transform.SetParent(contentRoot, false);
                Stretch(browserContent.GetComponent<RectTransform>());

                GameObject tabBar = CreateUiObject("TabBar", typeof(Image));
                tabBar.transform.SetParent(browserContent.transform, false);
                SetTopRect(tabBar.GetComponent<RectTransform>(), 0f, 0f, 0f, -58f);
                tabBar.GetComponent<Image>().color = new Color32(104, 114, 112, 255);

                CreateTabButton(tabBar.transform, "IncomingReportTabButton", "INCOMING REPORT", 0, true);
                CreateTabButton(tabBar.transform, "EditorTabButton", "EDITOR", 1, false);
                CreateTabButton(tabBar.transform, "PublicWebsiteTabButton", "PUBLIC WEBSITE", 2, false);

                GameObject tabContent = CreateUiObject("TabContent");
                tabContent.transform.SetParent(browserContent.transform, false);
                SetStretchInsets(tabContent.GetComponent<RectTransform>(), 0f, 58f, 0f, 0f);

                BuildIncomingRoot(tabContent.transform);
                BuildEditorRoot(tabContent.transform);
                BuildPublicWebsiteRoot(tabContent.transform);

                PrefabUtility.SaveAsPrefabAsset(root, BrowserWindowPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void CreateTabButton(
            Transform parent,
            string name,
            string label,
            int column,
            bool addNotification)
        {
            GameObject buttonObject = CreateUiObject(name, typeof(Image), typeof(Button), typeof(BrowserTabButton));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(column / 3f, 0f);
            rect.anchorMax = new Vector2((column + 1f) / 3f, 1f);
            rect.offsetMin = new Vector2(column == 0 ? 8f : 4f, 6f);
            rect.offsetMax = new Vector2(column == 2 ? -8f : -4f, -6f);
            Image clickSurface = buttonObject.GetComponent<Image>();
            clickSurface.color = Color.clear;

            GameObject inactive = CreateUiObject("InactiveVisual", typeof(Image));
            inactive.transform.SetParent(buttonObject.transform, false);
            Stretch(inactive.GetComponent<RectTransform>());
            inactive.GetComponent<Image>().color = TabInactive;
            inactive.GetComponent<Image>().raycastTarget = false;

            GameObject active = CreateUiObject("ActiveVisual", typeof(Image));
            active.transform.SetParent(buttonObject.transform, false);
            Stretch(active.GetComponent<RectTransform>());
            active.GetComponent<Image>().color = TabActive;
            active.GetComponent<Image>().raycastTarget = false;

            GameObject labelObject = CreateText(
                "Label",
                label,
                18f,
                TextAlignmentOptions.Center,
                Ink);
            labelObject.transform.SetParent(buttonObject.transform, false);
            Stretch(labelObject.GetComponent<RectTransform>());
            labelObject.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

            if (addNotification)
            {
                GameObject anchor = CreateUiObject("NotificationAnchor");
                anchor.transform.SetParent(buttonObject.transform, false);
                RectTransform anchorRect = anchor.GetComponent<RectTransform>();
                anchorRect.anchorMin = new Vector2(1f, 0.5f);
                anchorRect.anchorMax = new Vector2(1f, 0.5f);
                anchorRect.pivot = new Vector2(0.5f, 0.5f);
                anchorRect.anchoredPosition = new Vector2(-18f, 0f);
                anchorRect.sizeDelta = new Vector2(28f, 28f);

                GameObject badgePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NotificationBadgePath);
                GameObject badge = (GameObject)PrefabUtility.InstantiatePrefab(badgePrefab, anchor.transform);
                badge.name = "NotificationBadge";
                RectTransform badgeRect = badge.GetComponent<RectTransform>();
                badgeRect.anchorMin = new Vector2(0.5f, 0.5f);
                badgeRect.anchorMax = new Vector2(0.5f, 0.5f);
                badgeRect.anchoredPosition = Vector2.zero;
                badgeRect.localScale = new Vector3(0.8f, 0.8f, 1f);
            }

            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = clickSurface;
            SerializedObject serializedTab = new SerializedObject(buttonObject.GetComponent<BrowserTabButton>());
            serializedTab.FindProperty("button").objectReferenceValue = button;
            serializedTab.FindProperty("activeVisual").objectReferenceValue = active;
            serializedTab.FindProperty("inactiveVisual").objectReferenceValue = inactive;
            serializedTab.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildIncomingRoot(Transform parent)
        {
            GameObject root = CreateUiObject("IncomingReportRoot", typeof(CanvasGroup));
            root.transform.SetParent(parent, false);
            Stretch(root.GetComponent<RectTransform>());

            GameObject reportContent = CreateUiObject("ReportContent");
            reportContent.transform.SetParent(root.transform, false);
            Stretch(reportContent.GetComponent<RectTransform>());

            GameObject progress = CreateText("ProgressText", "REPORT 1 / 1", 18f, TextAlignmentOptions.Left, MutedInk);
            progress.transform.SetParent(reportContent.transform, false);
            SetTopRect(progress.GetComponent<RectTransform>(), 26f, -18f, -26f, -48f);

            GameObject internalLabel = CreateText("InternalLabel", "INTERNAL REPORT", 18f, TextAlignmentOptions.Left, MutedInk);
            internalLabel.transform.SetParent(reportContent.transform, false);
            SetTopRect(internalLabel.GetComponent<RectTransform>(), 26f, -54f, -26f, -82f);
            internalLabel.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

            GameObject title = CreateText("TitleText", "Report title", 34f, TextAlignmentOptions.Left, Ink);
            title.transform.SetParent(reportContent.transform, false);
            SetTopRect(title.GetComponent<RectTransform>(), 26f, -88f, -26f, -138f);
            title.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

            GameObject bodyScroll = CreateUiObject("BodyScroll", typeof(Image), typeof(ScrollRect));
            bodyScroll.transform.SetParent(reportContent.transform, false);
            SetStretchInsets(bodyScroll.GetComponent<RectTransform>(), 24f, 150f, 24f, 20f);
            bodyScroll.GetComponent<Image>().color = new Color32(238, 236, 218, 255);
            BuildScrollingText(bodyScroll, "BodyText", "Report body", 20f, out TextMeshProUGUI bodyText);

            GameObject empty = CreateText(
                "EmptyState",
                "ALL ASSIGNED REPORTS PROCESSED",
                30f,
                TextAlignmentOptions.Center,
                MutedInk);
            empty.transform.SetParent(root.transform, false);
            Stretch(empty.GetComponent<RectTransform>());
        }

        private static void BuildEditorRoot(Transform parent)
        {
            GameObject root = CreateUiObject("EditorRoot", typeof(CanvasGroup));
            root.transform.SetParent(parent, false);
            Stretch(root.GetComponent<RectTransform>());

            GameObject scrollObject = CreateUiObject("EditorScroll", typeof(Image), typeof(ScrollRect));
            scrollObject.transform.SetParent(root.transform, false);
            SetStretchInsets(scrollObject.GetComponent<RectTransform>(), 14f, 14f, 14f, 14f);
            scrollObject.GetComponent<Image>().color = new Color32(235, 233, 216, 255);

            GameObject viewport = CreateUiObject("Viewport", typeof(Image), typeof(Mask));
            viewport.transform.SetParent(scrollObject.transform, false);
            Stretch(viewport.GetComponent<RectTransform>());
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;

            GameObject content = CreateUiObject("Content", typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;
            VerticalLayoutGroup contentLayout = content.GetComponent<VerticalLayoutGroup>();
            contentLayout.padding = new RectOffset(18, 18, 18, 18);
            contentLayout.spacing = 14f;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject progress = CreateText("ProgressText", "REPORT 1 / 1", 18f, TextAlignmentOptions.Left, MutedInk);
            progress.transform.SetParent(content.transform, false);
            progress.AddComponent<LayoutElement>().preferredHeight = 32f;

            GameObject sections = CreateUiObject("SectionContainer", typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            sections.transform.SetParent(content.transform, false);
            VerticalLayoutGroup sectionsLayout = sections.GetComponent<VerticalLayoutGroup>();
            sectionsLayout.spacing = 14f;
            sectionsLayout.childControlWidth = true;
            sectionsLayout.childControlHeight = true;
            sectionsLayout.childForceExpandWidth = true;
            sectionsLayout.childForceExpandHeight = false;
            sections.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject empty = CreateText(
                "NoReportState",
                "NO REPORT AVAILABLE",
                28f,
                TextAlignmentOptions.Center,
                MutedInk);
            empty.transform.SetParent(content.transform, false);
            empty.AddComponent<LayoutElement>().preferredHeight = 360f;

            BuildPublishButton(content.transform);

            ScrollRect scroll = scrollObject.GetComponent<ScrollRect>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = contentRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
        }

        private static void BuildPublishButton(Transform parent)
        {
            GameObject root = CreateUiObject(
                "PublishButton",
                typeof(Image),
                typeof(Button),
                typeof(LayoutElement),
                typeof(PublishButtonView));
            root.transform.SetParent(parent, false);
            RectTransform rootRect = root.GetComponent<RectTransform>();
            root.GetComponent<LayoutElement>().preferredHeight = 64f;
            Image clickSurface = root.GetComponent<Image>();
            clickSurface.color = Color.clear;

            GameObject disabled = CreateLayoutIgnoredVisual(
                "DisabledVisual",
                root.transform,
                new Color32(132, 137, 132, 255));
            GameObject enabled = CreateLayoutIgnoredVisual(
                "EnabledVisual",
                root.transform,
                new Color32(80, 128, 95, 255));

            GameObject label = CreateText("Label", "PUBLISH", 23f, TextAlignmentOptions.Center, Color.white);
            label.transform.SetParent(root.transform, false);
            Stretch(label.GetComponent<RectTransform>());
            label.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

            Button button = root.GetComponent<Button>();
            button.targetGraphic = clickSurface;
            SerializedObject serializedView = new SerializedObject(root.GetComponent<PublishButtonView>());
            serializedView.FindProperty("button").objectReferenceValue = button;
            serializedView.FindProperty("enabledVisual").objectReferenceValue = enabled;
            serializedView.FindProperty("disabledVisual").objectReferenceValue = disabled;
            serializedView.FindProperty("incompleteVisualImage").objectReferenceValue =
                disabled.GetComponent<Image>();
            serializedView.FindProperty("animatedRoot").objectReferenceValue = rootRect;
            serializedView.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildPublicWebsiteRoot(Transform parent)
        {
            GameObject root = CreateUiObject("PublicWebsiteRoot", typeof(CanvasGroup));
            root.transform.SetParent(parent, false);
            Stretch(root.GetComponent<RectTransform>());
            GameObject placeholder = CreateText(
                "Placeholder",
                "PUBLIC WEBSITE\n\nPlaceholder",
                30f,
                TextAlignmentOptions.Center,
                MutedInk);
            placeholder.transform.SetParent(root.transform, false);
            Stretch(placeholder.GetComponent<RectTransform>());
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
                    "[ProjectTruth] MainGame has unsaved changes, so Phase 7 scene wiring was skipped. " +
                    "Save it and run Tools/Project Truth/Build Missing Phase 7 Browser Gameplay.");
                return;
            }

            Transform mainGame = FindRoot(scene, "MainGame");
            Transform systems = mainGame == null ? null : mainGame.Find("Systems");
            Transform canvas = mainGame == null ? null : mainGame.Find("UI/Canvas");
            Transform desktopRoot = canvas == null ? null : canvas.Find("DesktopRoot");
            Transform windowRoot = canvas == null ? null : canvas.Find("WindowRoot");
            GameSession session = systems == null ? null : systems.GetComponentInChildren<GameSession>(true);
            DesktopAppIcon browserIcon = desktopRoot == null
                ? null
                : desktopRoot.Find("BrowserIcon")?.GetComponent<DesktopAppIcon>();
            Transform browserWindowTransform = windowRoot == null ? null : windowRoot.Find("BrowserWindow");
            AppWindow browserWindow = browserWindowTransform == null
                ? null
                : browserWindowTransform.GetComponent<AppWindow>();

            if (session == null || browserIcon == null || browserWindow == null)
            {
                Debug.LogError("[ProjectTruth] MainGame is missing its session or Phase 5 Browser shell.");
                CloseIfNeeded(scene, openedForSetup);
                return;
            }

            Transform browserContent = browserWindowTransform.Find("ContentRoot/BrowserContent");
            Transform tabBar = browserContent?.Find("TabBar");
            Transform tabContent = browserContent?.Find("TabContent");
            Transform incomingRoot = tabContent?.Find("IncomingReportRoot");
            Transform editorRoot = tabContent?.Find("EditorRoot");
            Transform websiteRoot = tabContent?.Find("PublicWebsiteRoot");
            Transform editorContent = editorRoot?.Find("EditorScroll/Viewport/Content");
            GameObject sectionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EditorSectionPath);
            GameObject choicePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChoiceOptionPath);

            if (
                tabBar == null || incomingRoot == null || editorRoot == null || websiteRoot == null ||
                editorContent == null || sectionPrefab == null || choicePrefab == null)
            {
                Debug.LogError("[ProjectTruth] BrowserWindow did not expose its expected authored Phase 7 hierarchy.");
                CloseIfNeeded(scene, openedForSetup);
                return;
            }

            IncomingReportView incomingView = GetOrAdd<IncomingReportView>(browserIcon.gameObject);
            SerializedObject serializedIncoming = new SerializedObject(incomingView);
            Transform reportContent = incomingRoot.Find("ReportContent");
            Transform reportScroll = reportContent.Find("ReportScroll") ?? reportContent.Find("BodyScroll");
            Transform reportPaper = reportScroll?.Find("Viewport/ScrollContent/ReportPaper");
            Transform reportMain = reportPaper?.Find("MainContentRoot");
            Transform reportHeader = reportPaper?.Find("HeaderRoot");
            Transform reportFooter = reportPaper?.Find("FooterMetadataRoot");
            serializedIncoming.FindProperty("reportContent").objectReferenceValue = reportContent.gameObject;
            serializedIncoming.FindProperty("emptyState").objectReferenceValue = incomingRoot.Find("EmptyState").gameObject;
            serializedIncoming.FindProperty("progressText").objectReferenceValue = reportContent.Find("ProgressText").GetComponent<TextMeshProUGUI>();
            serializedIncoming.FindProperty("titleText").objectReferenceValue =
                (reportMain?.Find("TitleText") ?? reportContent.Find("TitleText"))?.GetComponent<TextMeshProUGUI>();
            serializedIncoming.FindProperty("bodyText").objectReferenceValue =
                (reportMain?.Find("BodyText") ?? reportContent.Find("BodyScroll/Viewport/BodyText"))?.GetComponent<TextMeshProUGUI>();
            serializedIncoming.FindProperty("bodyScroll").objectReferenceValue = reportScroll?.GetComponent<ScrollRect>();
            SetOptionalReference(serializedIncoming, "emblemImage", reportHeader?.Find("EmblemImage")?.GetComponent<Image>());
            SetOptionalReference(serializedIncoming, "ministryNameText", reportHeader?.Find("MinistryNameText")?.GetComponent<TextMeshProUGUI>());
            SetOptionalReference(serializedIncoming, "countryNameText", reportHeader?.Find("CountryNameText")?.GetComponent<TextMeshProUGUI>());
            SetOptionalReference(serializedIncoming, "internalReportLabelText", reportHeader?.Find("InternalReportLabelText")?.GetComponent<TextMeshProUGUI>());
            SetOptionalReference(serializedIncoming, "classificationStampText", reportHeader?.Find("ClassificationStamp/ClassificationStampText")?.GetComponent<TextMeshProUGUI>());
            SetOptionalReference(serializedIncoming, "dateText", reportFooter?.Find("DateText")?.GetComponent<TextMeshProUGUI>());
            SetOptionalReference(serializedIncoming, "reportNumberText", reportFooter?.Find("ReportNumberText")?.GetComponent<TextMeshProUGUI>());
            SetOptionalReference(serializedIncoming, "classificationText", reportFooter?.Find("ClassificationText")?.GetComponent<TextMeshProUGUI>());
            if (reportPaper != null)
            {
                SetOptionalReference(serializedIncoming, "metadataRoot", null);
                SetOptionalReference(serializedIncoming, "metadataText", null);
            }
            serializedIncoming.ApplyModifiedPropertiesWithoutUndo();

            BrowserEditorView editorView = GetOrAdd<BrowserEditorView>(browserIcon.gameObject);
            SerializedObject serializedEditor = new SerializedObject(editorView);
            serializedEditor.FindProperty("progressText").objectReferenceValue = editorContent.Find("ProgressText").GetComponent<TextMeshProUGUI>();
            serializedEditor.FindProperty("noReportState").objectReferenceValue = editorContent.Find("NoReportState").gameObject;
            serializedEditor.FindProperty("sectionContainer").objectReferenceValue = editorContent.Find("SectionContainer");
            serializedEditor.FindProperty("sectionPrefab").objectReferenceValue = sectionPrefab.GetComponent<EditorSectionView>();
            serializedEditor.FindProperty("choicePrefab").objectReferenceValue = choicePrefab.GetComponent<ChoiceOptionView>();
            serializedEditor.FindProperty("publishButton").objectReferenceValue = editorContent.Find("PublishButton").GetComponent<PublishButtonView>();
            serializedEditor.ApplyModifiedPropertiesWithoutUndo();

            BrowserController controller = GetOrAdd<BrowserController>(browserIcon.gameObject);
            SerializedObject serializedController = new SerializedObject(controller);
            Transform incomingTab = tabBar.Find("IncomingReportTabButton");
            Transform editorTab = tabBar.Find("EditorTabButton");
            Transform websiteTab = tabBar.Find("PublicWebsiteTabButton");
            serializedController.FindProperty("gameSession").objectReferenceValue = session;
            serializedController.FindProperty("browserWindow").objectReferenceValue = browserWindow;
            serializedController.FindProperty("incomingTabButton").objectReferenceValue = incomingTab.GetComponent<BrowserTabButton>();
            serializedController.FindProperty("editorTabButton").objectReferenceValue = editorTab.GetComponent<BrowserTabButton>();
            serializedController.FindProperty("publicWebsiteTabButton").objectReferenceValue = websiteTab.GetComponent<BrowserTabButton>();
            serializedController.FindProperty("incomingRoot").objectReferenceValue = incomingRoot.gameObject;
            serializedController.FindProperty("incomingCanvasGroup").objectReferenceValue = incomingRoot.GetComponent<CanvasGroup>();
            serializedController.FindProperty("editorRoot").objectReferenceValue = editorRoot.gameObject;
            serializedController.FindProperty("editorCanvasGroup").objectReferenceValue = editorRoot.GetComponent<CanvasGroup>();
            serializedController.FindProperty("publicWebsiteRoot").objectReferenceValue = websiteRoot.gameObject;
            serializedController.FindProperty("publicWebsiteCanvasGroup").objectReferenceValue = websiteRoot.GetComponent<CanvasGroup>();
            serializedController.FindProperty("incomingReportView").objectReferenceValue = incomingView;
            serializedController.FindProperty("editorView").objectReferenceValue = editorView;
            serializedController.FindProperty("desktopBadge").objectReferenceValue = browserIcon.NotificationBadge;
            serializedController.FindProperty("incomingTabBadge").objectReferenceValue =
                incomingTab.Find("NotificationAnchor/NotificationBadge").GetComponent<NotificationBadge>();
            serializedController.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            CloseIfNeeded(scene, openedForSetup);
        }

        private static void BuildScrollingText(
            GameObject scrollObject,
            string textName,
            string initialText,
            float fontSize,
            out TextMeshProUGUI bodyText)
        {
            GameObject viewport = CreateUiObject("Viewport", typeof(Image), typeof(Mask));
            viewport.transform.SetParent(scrollObject.transform, false);
            Stretch(viewport.GetComponent<RectTransform>());
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;

            GameObject body = CreateText(textName, initialText, fontSize, TextAlignmentOptions.TopLeft, Ink);
            body.transform.SetParent(viewport.transform, false);
            RectTransform bodyRect = body.GetComponent<RectTransform>();
            bodyRect.anchorMin = new Vector2(0f, 1f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.pivot = new Vector2(0.5f, 1f);
            bodyRect.anchoredPosition = new Vector2(0f, -14f);
            bodyRect.sizeDelta = new Vector2(-34f, 0f);
            bodyText = body.GetComponent<TextMeshProUGUI>();
            bodyText.textWrappingMode = TextWrappingModes.Normal;
            bodyText.margin = new Vector4(4f, 0f, 4f, 16f);
            body.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect scroll = scrollObject.GetComponent<ScrollRect>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = bodyRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
        }

        private static GameObject CreateLayoutIgnoredVisual(string name, Transform parent, Color color)
        {
            GameObject visual = CreateUiObject(name, typeof(Image), typeof(LayoutElement));
            visual.transform.SetParent(parent, false);
            Stretch(visual.GetComponent<RectTransform>());
            visual.GetComponent<Image>().color = color;
            visual.GetComponent<Image>().raycastTarget = false;
            visual.GetComponent<LayoutElement>().ignoreLayout = true;
            return visual;
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            return component == null ? target.AddComponent<T>() : component;
        }

        private static void SetOptionalReference(
            SerializedObject serializedObject,
            string propertyName,
            UnityEngine.Object value)
        {
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property != null)
                property.objectReferenceValue = value;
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

        private static GameObject CreateUiObject(string name, params System.Type[] additionalComponents)
        {
            System.Type[] components = new System.Type[additionalComponents.Length + 1];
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
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return textObject;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetTopRect(RectTransform rect, float left, float top, float right, float bottom)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, top);
        }

        private static void SetStretchInsets(
            RectTransform rect,
            float left,
            float top,
            float right,
            float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }
    }
}
#endif
