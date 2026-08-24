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
    internal static class PhaseEightPublicWebsiteBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string BrowserWindowPath = "Assets/_Project/Prefabs/Applications/BrowserWindow.prefab";
        private const string PostCardPath = "Assets/_Project/Prefabs/Applications/PostCard.prefab";
        private const string NotificationBadgePath = "Assets/_Project/Prefabs/UI/NotificationBadge.prefab";

        private static readonly Color Paper = new Color32(229, 228, 212, 255);
        private static readonly Color CardPaper = new Color32(244, 241, 222, 255);
        private static readonly Color Ink = new Color32(30, 37, 38, 255);
        private static readonly Color MutedInk = new Color32(76, 84, 82, 255);

        static PhaseEightPublicWebsiteBuilder()
        {
            EditorApplication.delayCall += BuildMissingPublicWebsite;
        }

        [MenuItem("Tools/Project Truth/Build Missing Phase 8 Public Website")]
        public static void BuildMissingPublicWebsite()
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
                Debug.LogWarning("[ProjectTruth] Phase 8 is waiting for the Phase 7 Browser assets.");
                return;
            }

            CreatePostCardPrefab();
            UpdateBrowserWindowPrefab();
            AssetDatabase.SaveAssets();
            WireMainGameScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectTruth] Phase 8 Public Website assets and wiring are present.");
        }

        private static void CreatePostCardPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PostCardPath) != null)
            {
                return;
            }

            GameObject root = CreateUiObject(
                "PostCard",
                typeof(CanvasGroup),
                typeof(Image),
                typeof(LayoutElement),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter),
                typeof(PostCardView));
            root.GetComponent<Image>().color = CardPaper;
            root.GetComponent<LayoutElement>().minHeight = 190f;
            VerticalLayoutGroup vertical = root.GetComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset(22, 22, 18, 20);
            vertical.spacing = 10f;
            vertical.childControlWidth = true;
            vertical.childControlHeight = true;
            vertical.childForceExpandWidth = true;
            vertical.childForceExpandHeight = false;
            root.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject header = CreateUiObject("Header", typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            header.transform.SetParent(root.transform, false);
            header.GetComponent<LayoutElement>().preferredHeight = 28f;
            HorizontalLayoutGroup headerLayout = header.GetComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 12f;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            headerLayout.childForceExpandHeight = true;

            GameObject pageName = CreateText(
                "PageName",
                "MINISTRY NEWS",
                17f,
                TextAlignmentOptions.Left,
                MutedInk);
            pageName.transform.SetParent(header.transform, false);
            pageName.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
            pageName.AddComponent<LayoutElement>().flexibleWidth = 1f;

            GameObject dayLabel = CreateText("DayLabel", "Today", 16f, TextAlignmentOptions.Right, MutedInk);
            dayLabel.transform.SetParent(header.transform, false);
            dayLabel.AddComponent<LayoutElement>().preferredWidth = 100f;

            GameObject headline = CreateText(
                "HeadlineText",
                "PUBLICATION HEADLINE",
                28f,
                TextAlignmentOptions.Left,
                Ink);
            headline.transform.SetParent(root.transform, false);
            headline.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

            GameObject body = CreateText(
                "BodyText",
                "Published body text appears here.",
                19f,
                TextAlignmentOptions.TopLeft,
                Ink);
            body.transform.SetParent(root.transform, false);

            GameObject reactions = CreateUiObject("Reactions", typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            reactions.transform.SetParent(root.transform, false);
            reactions.GetComponent<LayoutElement>().preferredHeight = 30f;
            HorizontalLayoutGroup reactionLayout = reactions.GetComponent<HorizontalLayoutGroup>();
            reactionLayout.spacing = 18f;
            reactionLayout.childControlWidth = true;
            reactionLayout.childControlHeight = true;
            reactionLayout.childForceExpandWidth = true;
            reactionLayout.childForceExpandHeight = true;

            TextMeshProUGUI likes = CreateReactionGroup(reactions.transform, "Likes", "LIKES");
            TextMeshProUGUI comments = CreateReactionGroup(reactions.transform, "Comments", "COMMENTS");
            TextMeshProUGUI shares = CreateReactionGroup(reactions.transform, "Shares", "SHARES");

            SerializedObject serializedView = new SerializedObject(root.GetComponent<PostCardView>());
            serializedView.FindProperty("headlineText").objectReferenceValue = headline.GetComponent<TextMeshProUGUI>();
            serializedView.FindProperty("bodyText").objectReferenceValue = body.GetComponent<TextMeshProUGUI>();
            serializedView.FindProperty("likesCountText").objectReferenceValue = likes;
            serializedView.FindProperty("commentsCountText").objectReferenceValue = comments;
            serializedView.FindProperty("sharesCountText").objectReferenceValue = shares;
            serializedView.FindProperty("canvasGroup").objectReferenceValue = root.GetComponent<CanvasGroup>();
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PostCardPath);
            Object.DestroyImmediate(root);
        }

        private static TextMeshProUGUI CreateReactionGroup(Transform parent, string name, string label)
        {
            GameObject group = CreateUiObject(name, typeof(HorizontalLayoutGroup));
            group.transform.SetParent(parent, false);
            HorizontalLayoutGroup layout = group.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 7f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            GameObject labelObject = CreateText("Label", label, 14f, TextAlignmentOptions.Left, MutedInk);
            labelObject.transform.SetParent(group.transform, false);
            labelObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            GameObject countObject = CreateText("Count", "0", 17f, TextAlignmentOptions.Right, Ink);
            countObject.transform.SetParent(group.transform, false);
            countObject.AddComponent<LayoutElement>().preferredWidth = 62f;
            return countObject.GetComponent<TextMeshProUGUI>();
        }

        private static void UpdateBrowserWindowPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(BrowserWindowPath);
            try
            {
                Transform browserContent = root.transform.Find("ContentRoot/BrowserContent");
                Transform websiteTab = browserContent?.Find("TabBar/PublicWebsiteTabButton");
                Transform websiteRoot = browserContent?.Find("TabContent/PublicWebsiteRoot");
                if (websiteTab == null || websiteRoot == null)
                {
                    Debug.LogError("[ProjectTruth] BrowserWindow is missing the Phase 7 Public Website tab shell.");
                    return;
                }

                EnsureWebsiteTabBadge(websiteTab);

                if (websiteRoot.Find("WebsiteContent") == null)
                {
                    Transform placeholder = websiteRoot.Find("Placeholder");
                    if (placeholder != null)
                    {
                        Object.DestroyImmediate(placeholder.gameObject);
                    }

                    BuildWebsiteContent(websiteRoot);
                }

                PrefabUtility.SaveAsPrefabAsset(root, BrowserWindowPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void EnsureWebsiteTabBadge(Transform websiteTab)
        {
            if (websiteTab.Find("NotificationAnchor/NotificationBadge") != null)
            {
                return;
            }

            GameObject anchor = CreateUiObject("NotificationAnchor");
            anchor.transform.SetParent(websiteTab, false);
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
        }

        private static void BuildWebsiteContent(Transform parent)
        {
            GameObject content = CreateUiObject("WebsiteContent");
            content.transform.SetParent(parent, false);
            Stretch(content.GetComponent<RectTransform>());

            GameObject header = CreateUiObject("WebsiteHeader", typeof(Image));
            header.transform.SetParent(content.transform, false);
            SetTopRect(header.GetComponent<RectTransform>(), 14f, -14f, -14f, -112f);
            header.GetComponent<Image>().color = new Color32(197, 200, 187, 255);

            GameObject websiteName = CreateText(
                "WebsiteName",
                "MINISTRY NEWS",
                30f,
                TextAlignmentOptions.Left,
                Ink);
            websiteName.transform.SetParent(header.transform, false);
            RectTransform nameRect = websiteName.GetComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0f, 0f);
            nameRect.anchorMax = new Vector2(0.4f, 1f);
            nameRect.offsetMin = new Vector2(20f, 12f);
            nameRect.offsetMax = new Vector2(-10f, -12f);
            websiteName.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

            CreateStatWidget(
                header.transform,
                "MinistryLoyaltyStat",
                "MINISTRY LOYALTY",
                new Vector2(0.42f, 0f),
                new Vector2(0.7f, 1f));
            CreateStatWidget(
                header.transform,
                "PublicTrustStat",
                "PUBLIC TRUST",
                new Vector2(0.71f, 0f),
                new Vector2(1f, 1f));

            GameObject feedScroll = CreateUiObject("FeedScroll", typeof(Image), typeof(ScrollRect));
            feedScroll.transform.SetParent(content.transform, false);
            SetStretchInsets(feedScroll.GetComponent<RectTransform>(), 18f, 126f, 18f, 18f);
            feedScroll.GetComponent<Image>().color = Paper;

            GameObject viewport = CreateUiObject("Viewport", typeof(Image), typeof(Mask));
            viewport.transform.SetParent(feedScroll.transform, false);
            Stretch(viewport.GetComponent<RectTransform>());
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;

            GameObject feedContent = CreateUiObject(
                "FeedContent",
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            feedContent.transform.SetParent(viewport.transform, false);
            RectTransform feedRect = feedContent.GetComponent<RectTransform>();
            feedRect.anchorMin = new Vector2(0f, 1f);
            feedRect.anchorMax = new Vector2(1f, 1f);
            feedRect.pivot = new Vector2(0.5f, 1f);
            feedRect.anchoredPosition = Vector2.zero;
            feedRect.sizeDelta = Vector2.zero;
            VerticalLayoutGroup feedLayout = feedContent.GetComponent<VerticalLayoutGroup>();
            feedLayout.padding = new RectOffset(12, 12, 12, 12);
            feedLayout.spacing = 14f;
            feedLayout.childControlWidth = true;
            feedLayout.childControlHeight = true;
            feedLayout.childForceExpandWidth = true;
            feedLayout.childForceExpandHeight = false;
            feedContent.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect scroll = feedScroll.GetComponent<ScrollRect>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = feedRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            GameObject empty = CreateText(
                "EmptyState",
                "NO PUBLICATIONS TODAY",
                28f,
                TextAlignmentOptions.Center,
                MutedInk);
            empty.transform.SetParent(content.transform, false);
            SetStretchInsets(empty.GetComponent<RectTransform>(), 18f, 126f, 18f, 18f);
        }

        private static void CreateStatWidget(
            Transform parent,
            string name,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            GameObject root = CreateUiObject(name, typeof(WebsiteStatView));
            root.transform.SetParent(parent, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = new Vector2(8f, 8f);
            rect.offsetMax = new Vector2(-8f, -8f);

            GameObject labelObject = CreateText("Label", label, 14f, TextAlignmentOptions.Left, MutedInk);
            labelObject.transform.SetParent(root.transform, false);
            SetTopRect(labelObject.GetComponent<RectTransform>(), 8f, -10f, -8f, -34f);

            GameObject value = CreateText("Value", "50%", 27f, TextAlignmentOptions.Left, Ink);
            value.transform.SetParent(root.transform, false);
            SetTopRect(value.GetComponent<RectTransform>(), 8f, -38f, -52f, -78f);
            value.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

            GameObject up = CreateDirectionVisual(root.transform, "UpVisual", "↑", new Color32(55, 126, 76, 255));
            GameObject down = CreateDirectionVisual(root.transform, "DownVisual", "↓", new Color32(171, 60, 55, 255));
            GameObject neutral = CreateDirectionVisual(root.transform, "NeutralVisual", "—", new Color32(95, 102, 99, 255));

            SerializedObject serializedView = new SerializedObject(root.GetComponent<WebsiteStatView>());
            serializedView.FindProperty("valueText").objectReferenceValue = value.GetComponent<TextMeshProUGUI>();
            serializedView.FindProperty("upVisual").objectReferenceValue = up;
            serializedView.FindProperty("downVisual").objectReferenceValue = down;
            serializedView.FindProperty("neutralVisual").objectReferenceValue = neutral;
            serializedView.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateDirectionVisual(Transform parent, string name, string value, Color color)
        {
            GameObject visual = CreateText(name, value, 30f, TextAlignmentOptions.Center, color);
            visual.transform.SetParent(parent, false);
            RectTransform rect = visual.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-8f, 12f);
            rect.sizeDelta = new Vector2(46f, 42f);
            return visual;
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
                    "[ProjectTruth] MainGame has unsaved changes, so Phase 8 scene wiring was skipped. " +
                    "Save it and run Tools/Project Truth/Build Missing Phase 8 Public Website.");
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
            Transform browserWindow = windowRoot == null ? null : windowRoot.Find("BrowserWindow");

            if (session == null || browserIcon == null || browserWindow == null)
            {
                Debug.LogError("[ProjectTruth] MainGame is missing its GameSession or Phase 7 Browser shell.");
                CloseIfNeeded(scene, openedForSetup);
                return;
            }

            Transform websiteRoot = browserWindow.Find("ContentRoot/BrowserContent/TabContent/PublicWebsiteRoot");
            Transform websiteContent = websiteRoot?.Find("WebsiteContent");
            Transform websiteTab = browserWindow.Find("ContentRoot/BrowserContent/TabBar/PublicWebsiteTabButton");
            GameObject postCardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PostCardPath);
            BrowserController browserController = browserIcon.GetComponent<BrowserController>();
            if (websiteContent == null || websiteTab == null || postCardPrefab == null || browserController == null)
            {
                Debug.LogError("[ProjectTruth] Phase 8 Public Website hierarchy or Phase 7 BrowserController is missing.");
                CloseIfNeeded(scene, openedForSetup);
                return;
            }

            PublicWebsiteView websiteView = GetOrAdd<PublicWebsiteView>(browserIcon.gameObject);
            SerializedObject serializedView = new SerializedObject(websiteView);
            Transform header = websiteContent.Find("WebsiteHeader");
            serializedView.FindProperty("ministryLoyaltyView").objectReferenceValue =
                header.Find("MinistryLoyaltyStat").GetComponent<WebsiteStatView>();
            serializedView.FindProperty("publicTrustView").objectReferenceValue =
                header.Find("PublicTrustStat").GetComponent<WebsiteStatView>();
            serializedView.FindProperty("feedRoot").objectReferenceValue = websiteContent.Find("FeedScroll").gameObject;
            serializedView.FindProperty("feedContent").objectReferenceValue =
                websiteContent.Find("FeedScroll/Viewport/FeedContent");
            serializedView.FindProperty("emptyState").objectReferenceValue = websiteContent.Find("EmptyState").gameObject;
            serializedView.FindProperty("postCardPrefab").objectReferenceValue = postCardPrefab.GetComponent<PostCardView>();
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            PublicWebsiteController websiteController = GetOrAdd<PublicWebsiteController>(browserIcon.gameObject);
            SerializedObject serializedWebsiteController = new SerializedObject(websiteController);
            serializedWebsiteController.FindProperty("gameSession").objectReferenceValue = session;
            serializedWebsiteController.FindProperty("websiteView").objectReferenceValue = websiteView;
            serializedWebsiteController.FindProperty("websiteTabBadge").objectReferenceValue =
                websiteTab.Find("NotificationAnchor/NotificationBadge").GetComponent<NotificationBadge>();
            serializedWebsiteController.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject serializedBrowserController = new SerializedObject(browserController);
            serializedBrowserController.FindProperty("publicWebsiteController").objectReferenceValue = websiteController;
            serializedBrowserController.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            CloseIfNeeded(scene, openedForSetup);
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            return component == null ? target.AddComponent<T>() : component;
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
