#if UNITY_EDITOR
using ProjectTruth.Applications.Mail;
using ProjectTruth.Core;
using ProjectTruth.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProjectTruth.Editor
{
    [InitializeOnLoad]
    internal static class PhaseSixMailBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string MailWindowPath = "Assets/_Project/Prefabs/Applications/MailWindow.prefab";
        private const string MailListItemPath = "Assets/_Project/Prefabs/Applications/MailMessageListItem.prefab";

        private static readonly Color WindowPaper = new Color32(225, 224, 207, 255);
        private static readonly Color PanelPaper = new Color32(207, 207, 190, 255);
        private static readonly Color Ink = new Color32(31, 38, 39, 255);
        private static readonly Color MutedInk = new Color32(75, 83, 81, 255);
        private static readonly Color Selection = new Color32(100, 145, 151, 150);
        private static readonly Color Unread = new Color32(178, 52, 48, 255);

        static PhaseSixMailBuilder()
        {
            EditorApplication.delayCall += BuildMissingMailApplication;
        }

        [MenuItem("Tools/Project Truth/Build Missing Phase 6 Mail Application")]
        public static void BuildMissingMailApplication()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (
                AssetDatabase.LoadAssetAtPath<GameObject>(MailWindowPath) == null ||
                AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath) == null)
            {
                Debug.LogWarning("[ProjectTruth] Phase 6 is waiting for the Phase 5 MailWindow and MainGame assets.");
                return;
            }

            CreateOrUpdateMailListItemPrefab();
            CreateOrUpdateMailWindowPrefab();
            AssetDatabase.SaveAssets();
            bool sceneWired = WireMainGameScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (sceneWired)
                Debug.Log("[ProjectTruth] Phase 6 Mail application assets and wiring are present.");
        }

        private static void CreateOrUpdateMailListItemPrefab()
        {
            GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(MailListItemPath);
            if (root != null)
            {
                return;
            }

            root = CreateUiObject(
                "MailMessageListItem",
                typeof(CanvasGroup),
                typeof(Image),
                typeof(Button),
                typeof(LayoutElement),
                typeof(MailMessageListItemView));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(250f, 72f);

            Image background = root.GetComponent<Image>();
            background.color = new Color32(190, 193, 179, 255);
            Button button = root.GetComponent<Button>();
            button.targetGraphic = background;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color32(225, 231, 219, 255);
            colors.pressedColor = new Color32(165, 181, 174, 255);
            button.colors = colors;

            LayoutElement layout = root.GetComponent<LayoutElement>();
            layout.preferredHeight = 72f;
            layout.minHeight = 72f;

            GameObject selected = CreateUiObject("SelectedVisual", typeof(Image));
            selected.transform.SetParent(root.transform, false);
            Stretch(selected.GetComponent<RectTransform>());
            selected.GetComponent<Image>().color = Selection;
            selected.GetComponent<Image>().raycastTarget = false;

            GameObject unread = CreateUiObject("UnreadVisual", typeof(Image));
            unread.transform.SetParent(root.transform, false);
            RectTransform unreadRect = unread.GetComponent<RectTransform>();
            unreadRect.anchorMin = new Vector2(0f, 0.5f);
            unreadRect.anchorMax = new Vector2(0f, 0.5f);
            unreadRect.pivot = new Vector2(0.5f, 0.5f);
            unreadRect.anchoredPosition = new Vector2(13f, 0f);
            unreadRect.sizeDelta = new Vector2(10f, 38f);
            unread.GetComponent<Image>().color = Unread;
            unread.GetComponent<Image>().raycastTarget = false;

            GameObject senderObject = CreateText(
                "SenderText",
                "SENDER",
                18f,
                TextAlignmentOptions.Left,
                Ink);
            senderObject.transform.SetParent(root.transform, false);
            SetAnchoredRect(senderObject.GetComponent<RectTransform>(), 28f, -7f, -10f, -35f);

            GameObject subjectObject = CreateText(
                "SubjectText",
                "Message subject",
                16f,
                TextAlignmentOptions.Left,
                MutedInk);
            subjectObject.transform.SetParent(root.transform, false);
            SetAnchoredRect(subjectObject.GetComponent<RectTransform>(), 28f, -35f, -10f, -65f);

            SerializedObject serializedView = new SerializedObject(root.GetComponent<MailMessageListItemView>());
            serializedView.FindProperty("button").objectReferenceValue = button;
            serializedView.FindProperty("senderText").objectReferenceValue = senderObject.GetComponent<TextMeshProUGUI>();
            serializedView.FindProperty("subjectText").objectReferenceValue = subjectObject.GetComponent<TextMeshProUGUI>();
            serializedView.FindProperty("unreadVisual").objectReferenceValue = unread;
            serializedView.FindProperty("selectedVisual").objectReferenceValue = selected;
            serializedView.FindProperty("canvasGroup").objectReferenceValue = root.GetComponent<CanvasGroup>();
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, MailListItemPath);
            Object.DestroyImmediate(root);
        }

        private static void CreateOrUpdateMailWindowPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(MailWindowPath);
            try
            {
                Transform contentRoot = root.transform.Find("ContentRoot");
                if (contentRoot == null)
                {
                    Debug.LogError("[ProjectTruth] MailWindow is missing ContentRoot.");
                    return;
                }

                if (contentRoot.Find("MailLayout") != null)
                {
                    return;
                }

                Transform placeholder = contentRoot.Find("ContentPlaceholder");
                if (placeholder != null)
                {
                    Object.DestroyImmediate(placeholder.gameObject);
                }

                Image contentBackground = contentRoot.GetComponent<Image>();
                if (contentBackground == null)
                {
                    contentBackground = contentRoot.gameObject.AddComponent<Image>();
                }

                contentBackground.color = WindowPaper;
                contentBackground.raycastTarget = true;

                GameObject layoutObject = CreateUiObject("MailLayout", typeof(HorizontalLayoutGroup));
                layoutObject.transform.SetParent(contentRoot, false);
                Stretch(layoutObject.GetComponent<RectTransform>());
                HorizontalLayoutGroup layout = layoutObject.GetComponent<HorizontalLayoutGroup>();
                layout.padding = new RectOffset(14, 14, 14, 14);
                layout.spacing = 12f;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = true;

                GameObject inboxPanel = CreatePanel("InboxPanel", PanelPaper);
                inboxPanel.transform.SetParent(layoutObject.transform, false);
                LayoutElement inboxLayout = inboxPanel.AddComponent<LayoutElement>();
                inboxLayout.preferredWidth = 276f;
                inboxLayout.minWidth = 240f;
                BuildInbox(inboxPanel.transform);

                GameObject detailPanel = CreatePanel("DetailPanel", WindowPaper);
                detailPanel.transform.SetParent(layoutObject.transform, false);
                LayoutElement detailLayout = detailPanel.AddComponent<LayoutElement>();
                detailLayout.flexibleWidth = 1f;
                detailLayout.minWidth = 360f;
                BuildDetail(detailPanel.transform);

                PrefabUtility.SaveAsPrefabAsset(root, MailWindowPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void BuildInbox(Transform parent)
        {
            GameObject header = CreateText(
                "InboxHeader",
                "INBOX",
                24f,
                TextAlignmentOptions.Left,
                Ink);
            header.transform.SetParent(parent, false);
            SetAnchoredRect(header.GetComponent<RectTransform>(), 14f, -10f, -14f, -48f);
            header.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

            GameObject scrollObject = CreateUiObject("InboxScroll", typeof(Image), typeof(ScrollRect));
            scrollObject.transform.SetParent(parent, false);
            SetStretchRect(scrollObject.GetComponent<RectTransform>(), 10f, 54f, 10f, 10f);
            scrollObject.GetComponent<Image>().color = new Color32(181, 184, 171, 255);

            GameObject viewport = CreateUiObject("Viewport", typeof(Image), typeof(Mask));
            viewport.transform.SetParent(scrollObject.transform, false);
            Stretch(viewport.GetComponent<RectTransform>());
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;

            GameObject content = CreateUiObject(
                "Content",
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;

            VerticalLayoutGroup vertical = content.GetComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset(6, 6, 6, 6);
            vertical.spacing = 6f;
            vertical.childAlignment = TextAnchor.UpperCenter;
            vertical.childControlWidth = true;
            vertical.childControlHeight = false;
            vertical.childForceExpandWidth = true;
            vertical.childForceExpandHeight = false;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect scroll = scrollObject.GetComponent<ScrollRect>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = contentRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28f;
        }

        private static void BuildDetail(Transform parent)
        {
            GameObject emptyState = CreateText(
                "EmptyState",
                "Select a message to read it.",
                22f,
                TextAlignmentOptions.Center,
                MutedInk);
            emptyState.transform.SetParent(parent, false);
            Stretch(emptyState.GetComponent<RectTransform>());

            GameObject detail = CreateUiObject("DetailContent", typeof(CanvasGroup));
            detail.transform.SetParent(parent, false);
            Stretch(detail.GetComponent<RectTransform>());

            GameObject sender = CreateText(
                "SenderText",
                "SENDER",
                18f,
                TextAlignmentOptions.Left,
                MutedInk);
            sender.transform.SetParent(detail.transform, false);
            SetAnchoredRect(sender.GetComponent<RectTransform>(), 20f, -16f, -20f, -46f);

            GameObject subject = CreateText(
                "SubjectText",
                "MESSAGE SUBJECT",
                30f,
                TextAlignmentOptions.Left,
                Ink);
            subject.transform.SetParent(detail.transform, false);
            SetAnchoredRect(subject.GetComponent<RectTransform>(), 20f, -51f, -20f, -104f);
            subject.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

            GameObject separator = CreateUiObject("Separator", typeof(Image));
            separator.transform.SetParent(detail.transform, false);
            SetAnchoredRect(separator.GetComponent<RectTransform>(), 20f, -112f, -20f, -114f);
            separator.GetComponent<Image>().color = new Color32(117, 124, 118, 255);

            GameObject bodyScroll = CreateUiObject("BodyScroll", typeof(Image), typeof(ScrollRect));
            bodyScroll.transform.SetParent(detail.transform, false);
            SetStretchRect(bodyScroll.GetComponent<RectTransform>(), 18f, 126f, 18f, 18f);
            bodyScroll.GetComponent<Image>().color = new Color32(237, 235, 216, 255);

            GameObject viewport = CreateUiObject("Viewport", typeof(Image), typeof(Mask));
            viewport.transform.SetParent(bodyScroll.transform, false);
            Stretch(viewport.GetComponent<RectTransform>());
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;

            GameObject body = CreateText(
                "BodyText",
                "Message body",
                20f,
                TextAlignmentOptions.TopLeft,
                Ink);
            body.transform.SetParent(viewport.transform, false);
            RectTransform bodyRect = body.GetComponent<RectTransform>();
            bodyRect.anchorMin = new Vector2(0f, 1f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.pivot = new Vector2(0.5f, 1f);
            bodyRect.anchoredPosition = new Vector2(0f, -12f);
            bodyRect.sizeDelta = new Vector2(-28f, 0f);
            TextMeshProUGUI bodyText = body.GetComponent<TextMeshProUGUI>();
            bodyText.textWrappingMode = TextWrappingModes.Normal;
            bodyText.margin = new Vector4(4f, 0f, 4f, 14f);
            ContentSizeFitter bodyFitter = body.AddComponent<ContentSizeFitter>();
            bodyFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect scroll = bodyScroll.GetComponent<ScrollRect>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = bodyRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28f;
        }

        private static bool WireMainGameScene()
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
                    "[ProjectTruth] MainGame has unsaved changes, so Phase 6 scene wiring was skipped. " +
                    "Save the scene and run Tools/Project Truth/Build Missing Phase 6 Mail Application.");
                return false;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                if (openedForSetup)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }

                return false;
            }

            Transform mainGame = FindRoot(scene, "MainGame");
            Transform systems = mainGame == null ? null : mainGame.Find("Systems");
            Transform canvas = mainGame == null ? null : mainGame.Find("UI/Canvas");
            Transform desktopRoot = canvas == null ? null : canvas.Find("DesktopRoot");
            Transform windowRoot = canvas == null ? null : canvas.Find("WindowRoot");
            GameSession session = systems == null ? null : systems.GetComponentInChildren<GameSession>(true);
            DesktopAppIcon mailIcon = desktopRoot == null
                ? null
                : desktopRoot.Find("MailIcon")?.GetComponent<DesktopAppIcon>();
            Transform mailWindow = windowRoot == null ? null : windowRoot.Find("MailWindow");

            if (session == null || mailIcon == null || mailWindow == null)
            {
                Debug.LogError("[ProjectTruth] MainGame is missing its Phase 3 session or Phase 5 Mail shell.");
                if (openedForSetup)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }

                return false;
            }

            EnsureMainCamera(scene);

            Transform mailLayout = mailWindow.Find("ContentRoot/MailLayout");
            Transform listContent = mailLayout?.Find("InboxPanel/InboxScroll/Viewport/Content");
            Transform detailPanel = mailLayout?.Find("DetailPanel");
            Transform emptyState = detailPanel?.Find("EmptyState");
            Transform detailContent = detailPanel?.Find("DetailContent");
            Transform sender = detailContent?.Find("SenderText");
            Transform subject = detailContent?.Find("SubjectText");
            Transform bodyScroll = detailContent?.Find("BodyScroll");
            Transform messageContent = bodyScroll?.Find("Viewport/MessageContent");
            Transform body = messageContent?.Find("BodyText") ??
                bodyScroll?.Find("Viewport/BodyText");
            GameObject rowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MailListItemPath);

            if (
                listContent == null ||
                emptyState == null ||
                detailContent == null ||
                sender == null ||
                subject == null ||
                body == null ||
                rowPrefab == null)
            {
                Debug.LogError("[ProjectTruth] MailWindow did not expose its expected authored Phase 6 hierarchy.");
                if (openedForSetup)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }

                return false;
            }

            MailController controller = mailIcon.GetComponent<MailController>();
            if (controller == null)
            {
                controller = mailIcon.gameObject.AddComponent<MailController>();
            }

            SerializedObject serializedController = new SerializedObject(controller);
            serializedController.FindProperty("gameSession").objectReferenceValue = session;
            serializedController.FindProperty("listContent").objectReferenceValue = listContent;
            serializedController.FindProperty("listItemPrefab").objectReferenceValue = rowPrefab.GetComponent<MailMessageListItemView>();
            serializedController.FindProperty("emptyState").objectReferenceValue = emptyState.gameObject;
            serializedController.FindProperty("detailContent").objectReferenceValue = detailContent.gameObject;
            serializedController.FindProperty("senderText").objectReferenceValue = sender.GetComponent<TextMeshProUGUI>();
            serializedController.FindProperty("subjectText").objectReferenceValue = subject.GetComponent<TextMeshProUGUI>();
            serializedController.FindProperty("bodyText").objectReferenceValue = body.GetComponent<TextMeshProUGUI>();
            serializedController.FindProperty("detailCanvasGroup").objectReferenceValue = detailContent.GetComponent<CanvasGroup>();
            serializedController.FindProperty("notificationBadge").objectReferenceValue = mailIcon.NotificationBadge;
            if (messageContent != null)
            {
                serializedController.FindProperty("openingText").objectReferenceValue =
                    messageContent.Find("OpeningText")?.GetComponent<TextMeshProUGUI>();
                serializedController.FindProperty("closingText").objectReferenceValue =
                    messageContent.Find("ClosingText")?.GetComponent<TextMeshProUGUI>();
                serializedController.FindProperty("footerRoot").objectReferenceValue =
                    messageContent.Find("FooterRoot")?.gameObject;
                serializedController.FindProperty("footerText").objectReferenceValue =
                    messageContent.Find("FooterRoot/FooterText")?.GetComponent<TextMeshProUGUI>();
                serializedController.FindProperty("detailScroll").objectReferenceValue =
                    bodyScroll.GetComponent<ScrollRect>();
            }
            serializedController.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            if (openedForSetup)
            {
                EditorSceneManager.CloseScene(scene, true);
            }

            return true;
        }

        private static void EnsureMainCamera(Scene scene)
        {
            Camera camera = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Camera[] cameras = root.GetComponentsInChildren<Camera>(true);
                if (cameras.Length > 0)
                {
                    camera = cameras[0];
                    break;
                }
            }

            if (camera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                SceneManager.MoveGameObjectToScene(cameraObject, scene);
                camera = cameraObject.GetComponent<Camera>();
            }

            camera.gameObject.name = "Main Camera";
            camera.gameObject.tag = "MainCamera";
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.transform.rotation = Quaternion.identity;
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(18, 24, 25, 255);

            if (camera.GetComponent<UniversalAdditionalCameraData>() == null)
            {
                camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            }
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

        private static GameObject CreatePanel(string name, Color color)
        {
            GameObject panel = CreateUiObject(name, typeof(Image));
            panel.GetComponent<Image>().color = color;
            return panel;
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

        private static void SetAnchoredRect(
            RectTransform rect,
            float left,
            float top,
            float right,
            float bottom)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, top);
        }

        private static void SetStretchRect(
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
