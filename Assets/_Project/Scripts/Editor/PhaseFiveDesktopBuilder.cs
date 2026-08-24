#if UNITY_EDITOR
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
    internal static class PhaseFiveDesktopBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string AppWindowPath = "Assets/_Project/Prefabs/UI/AppWindow.prefab";
        private const string DesktopIconPath = "Assets/_Project/Prefabs/UI/DesktopAppIcon.prefab";
        private const string NotificationBadgePath = "Assets/_Project/Prefabs/UI/NotificationBadge.prefab";
        private const string MailWindowPath = "Assets/_Project/Prefabs/Applications/MailWindow.prefab";
        private const string BrowserWindowPath = "Assets/_Project/Prefabs/Applications/BrowserWindow.prefab";
        private const string NotebookWindowPath = "Assets/_Project/Prefabs/Applications/NotebookWindow.prefab";

        static PhaseFiveDesktopBuilder()
        {
            EditorApplication.delayCall += BuildMissingDesktopShell;
        }

        [MenuItem("Tools/Project Truth/Build Missing Phase 5 Desktop Shell")]
        public static void BuildMissingDesktopShell()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (
                AssetDatabase.LoadAssetAtPath<GameObject>(AppWindowPath) == null ||
                AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath) == null)
            {
                Debug.LogWarning("[ProjectTruth] Phase 5 is waiting for the Phase 1 AppWindow and MainGame assets.");
                return;
            }

            UpdateBaseWindowPrefab();
            CreateNotificationBadgePrefabIfMissing();
            CreateDesktopIconPrefabIfMissing();
            CreateApplicationPrefabIfMissing(
                MailWindowPath,
                "MailWindow",
                "MAIL",
                "Mail application placeholder",
                new Vector2(760f, 620f));
            CreateApplicationPrefabIfMissing(
                BrowserWindowPath,
                "BrowserWindow",
                "BROWSER",
                "Browser application placeholder",
                new Vector2(1160f, 720f));
            CreateApplicationPrefabIfMissing(
                NotebookWindowPath,
                "NotebookWindow",
                "NOTEBOOK",
                "Notebook application placeholder",
                new Vector2(680f, 720f));
            BuildSceneShell();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectTruth] Phase 5 Desktop shell assets and wiring are present.");
        }

        private static void UpdateBaseWindowPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(AppWindowPath);
            try
            {
                AppWindow appWindow = root.GetComponent<AppWindow>();
                RectTransform windowRect = root.GetComponent<RectTransform>();
                RectTransform titleBar = root.transform.Find("TitleBar") as RectTransform;
                if (appWindow == null || titleBar == null)
                {
                    Debug.LogError("[ProjectTruth] AppWindow prefab is missing its expected behavior or TitleBar.");
                    return;
                }

                Transform existingDragRegion = titleBar.Find("DragRegion");
                if (existingDragRegion == null)
                {
                    GameObject dragRegion = CreateUiObject(
                        "DragRegion",
                        typeof(Image),
                        typeof(AppWindowDragHandle));
                    dragRegion.transform.SetParent(titleBar, false);
                    dragRegion.transform.SetAsFirstSibling();
                    RectTransform dragRect = dragRegion.GetComponent<RectTransform>();
                    Stretch(dragRect);
                    dragRect.offsetMax = new Vector2(-56f, 0f);
                    Image dragImage = dragRegion.GetComponent<Image>();
                    dragImage.color = Color.clear;
                    dragImage.raycastTarget = true;

                    SerializedObject serializedDrag = new SerializedObject(
                        dragRegion.GetComponent<AppWindowDragHandle>());
                    serializedDrag.FindProperty("window").objectReferenceValue = appWindow;
                    serializedDrag.FindProperty("windowTransform").objectReferenceValue = windowRect;
                    serializedDrag.FindProperty("titleBar").objectReferenceValue = titleBar;
                    serializedDrag.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root, AppWindowPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void CreateNotificationBadgePrefabIfMissing()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(NotificationBadgePath) != null)
            {
                return;
            }

            GameObject root = CreateUiObject(
                "NotificationBadge",
                typeof(CanvasGroup),
                typeof(Image),
                typeof(NotificationBadge));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(32f, 32f);
            root.GetComponent<Image>().color = new Color32(189, 49, 48, 255);

            GameObject countObject = CreateText(
                "Count",
                "1",
                20f,
                TextAlignmentOptions.Center,
                Color.white);
            countObject.transform.SetParent(root.transform, false);
            Stretch(countObject.GetComponent<RectTransform>());
            countObject.GetComponent<TextMeshProUGUI>().raycastTarget = false;

            SerializedObject serializedBadge = new SerializedObject(root.GetComponent<NotificationBadge>());
            serializedBadge.FindProperty("badgeTransform").objectReferenceValue = rootRect;
            serializedBadge.FindProperty("canvasGroup").objectReferenceValue = root.GetComponent<CanvasGroup>();
            serializedBadge.FindProperty("countText").objectReferenceValue = countObject.GetComponent<TextMeshProUGUI>();
            serializedBadge.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, NotificationBadgePath);
            Object.DestroyImmediate(root);
        }

        private static void CreateDesktopIconPrefabIfMissing()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(DesktopIconPath) != null)
            {
                return;
            }

            GameObject root = CreateUiObject(
                "DesktopAppIcon",
                typeof(Image),
                typeof(Button),
                typeof(DesktopAppIcon));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(128f, 136f);
            Image rootImage = root.GetComponent<Image>();
            rootImage.color = new Color32(255, 255, 255, 0);

            Button button = root.GetComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color32(220, 235, 236, 255);
            colors.pressedColor = new Color32(180, 205, 208, 255);
            button.colors = colors;

            GameObject iconObject = CreateUiObject("IconImage", typeof(Image));
            iconObject.transform.SetParent(root.transform, false);
            RectTransform iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 1f);
            iconRect.anchorMax = new Vector2(0.5f, 1f);
            iconRect.pivot = new Vector2(0.5f, 1f);
            iconRect.anchoredPosition = new Vector2(0f, -8f);
            iconRect.sizeDelta = new Vector2(84f, 84f);
            Image iconImage = iconObject.GetComponent<Image>();
            iconImage.color = new Color32(206, 218, 214, 255);
            iconImage.raycastTarget = false;

            GameObject labelObject = CreateText(
                "Label",
                "APPLICATION",
                20f,
                TextAlignmentOptions.Center,
                Color.white);
            labelObject.transform.SetParent(root.transform, false);
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(1f, 0f);
            labelRect.pivot = new Vector2(0.5f, 0f);
            labelRect.anchoredPosition = new Vector2(0f, 6f);
            labelRect.sizeDelta = new Vector2(0f, 38f);
            TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
            label.raycastTarget = false;

            GameObject notificationAnchorObject = CreateUiObject("NotificationAnchor");
            notificationAnchorObject.transform.SetParent(root.transform, false);
            RectTransform notificationAnchor = notificationAnchorObject.GetComponent<RectTransform>();
            notificationAnchor.anchorMin = new Vector2(0.5f, 1f);
            notificationAnchor.anchorMax = new Vector2(0.5f, 1f);
            notificationAnchor.pivot = new Vector2(0.5f, 0.5f);
            notificationAnchor.anchoredPosition = new Vector2(38f, -10f);
            notificationAnchor.sizeDelta = new Vector2(32f, 32f);

            GameObject badgePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NotificationBadgePath);
            GameObject badgeInstance = (GameObject)PrefabUtility.InstantiatePrefab(
                badgePrefab,
                notificationAnchor);
            RectTransform badgeRect = badgeInstance.GetComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0.5f, 0.5f);
            badgeRect.anchorMax = new Vector2(0.5f, 0.5f);
            badgeRect.anchoredPosition = Vector2.zero;

            SerializedObject serializedIcon = new SerializedObject(root.GetComponent<DesktopAppIcon>());
            serializedIcon.FindProperty("button").objectReferenceValue = button;
            serializedIcon.FindProperty("iconImage").objectReferenceValue = iconImage;
            serializedIcon.FindProperty("label").objectReferenceValue = label;
            serializedIcon.FindProperty("notificationAnchor").objectReferenceValue = notificationAnchor;
            serializedIcon.FindProperty("notificationBadge").objectReferenceValue = badgeInstance.GetComponent<NotificationBadge>();
            serializedIcon.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, DesktopIconPath);
            Object.DestroyImmediate(root);
        }

        private static void CreateApplicationPrefabIfMissing(
            string path,
            string objectName,
            string title,
            string placeholder,
            Vector2 size)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                return;
            }

            GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AppWindowPath);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            instance.name = objectName;
            instance.GetComponent<RectTransform>().sizeDelta = size;
            instance.transform.Find("TitleBar/Title").GetComponent<TextMeshProUGUI>().text = title;
            instance.transform.Find("ContentRoot/ContentPlaceholder").GetComponent<TextMeshProUGUI>().text = placeholder;

            SerializedObject serializedWindow = new SerializedObject(instance.GetComponent<AppWindow>());
            serializedWindow.FindProperty("openOnStart").boolValue = false;
            serializedWindow.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
        }

        private static void BuildSceneShell()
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
                    "[ProjectTruth] MainGame has unsaved changes, so Phase 5 scene wiring was skipped. " +
                    "Save the scene and run Tools/Project Truth/Build Missing Phase 5 Desktop Shell.");
                return;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                if (openedForSetup)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }

                return;
            }

            Transform mainGame = FindRoot(scene, "MainGame");
            Transform systems = mainGame == null ? null : mainGame.Find("Systems");
            Transform canvas = mainGame == null ? null : mainGame.Find("UI/Canvas");
            RectTransform desktopRoot = canvas == null ? null : canvas.Find("DesktopRoot") as RectTransform;
            RectTransform windowRoot = canvas == null ? null : canvas.Find("WindowRoot") as RectTransform;
            RectTransform transitionRoot = canvas == null ? null : canvas.Find("TransitionRoot") as RectTransform;
            GameSession session = systems == null ? null : systems.GetComponentInChildren<GameSession>(true);

            if (
                mainGame == null ||
                desktopRoot == null ||
                windowRoot == null ||
                transitionRoot == null ||
                session == null)
            {
                Debug.LogError("[ProjectTruth] MainGame is missing a required Phase 1/3 root or GameSession.");
                if (openedForSetup)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }

                return;
            }

            RemoveDirectChild(desktopRoot, "OpenWindowAButton");
            RemoveDirectChild(desktopRoot, "OpenWindowBButton");
            RemoveDirectChild(windowRoot, "FoundationWindowA");
            RemoveDirectChild(windowRoot, "FoundationWindowB");

            CanvasGroup desktopCanvasGroup = desktopRoot.GetComponent<CanvasGroup>();
            if (desktopCanvasGroup == null)
            {
                desktopCanvasGroup = desktopRoot.gameObject.AddComponent<CanvasGroup>();
            }

            AppWindow mailWindow = EnsureWindow(
                windowRoot,
                MailWindowPath,
                "MailWindow",
                new Vector2(-300f, 80f));
            AppWindow browserWindow = EnsureWindow(
                windowRoot,
                BrowserWindowPath,
                "BrowserWindow",
                new Vector2(40f, 0f));
            AppWindow notebookWindow = EnsureWindow(
                windowRoot,
                NotebookWindowPath,
                "NotebookWindow",
                new Vector2(360f, -70f));

            EnsureIcon(
                desktopRoot,
                "MailIcon",
                "MAIL",
                new Color32(215, 221, 207, 255),
                new Vector2(30f, -30f),
                mailWindow);
            EnsureIcon(
                desktopRoot,
                "BrowserIcon",
                "BROWSER",
                new Color32(112, 170, 180, 255),
                new Vector2(30f, -184f),
                browserWindow);
            EnsureIcon(
                desktopRoot,
                "NotebookIcon",
                "NOTEBOOK",
                new Color32(190, 158, 96, 255),
                new Vector2(30f, -338f),
                notebookWindow);

            ConfigureTransition(transitionRoot, session, desktopCanvasGroup);
            transitionRoot.SetAsLastSibling();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            if (openedForSetup)
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static AppWindow EnsureWindow(
            RectTransform parent,
            string prefabPath,
            string objectName,
            Vector2 initialPosition)
        {
            Transform existing = parent.Find(objectName);
            GameObject instance;
            if (existing != null)
            {
                instance = existing.gameObject;
            }
            else
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                instance.name = objectName;
                instance.GetComponent<RectTransform>().anchoredPosition = initialPosition;
            }

            instance.SetActive(true);
            SerializedObject serializedWindow = new SerializedObject(instance.GetComponent<AppWindow>());
            serializedWindow.FindProperty("openOnStart").boolValue = false;
            serializedWindow.ApplyModifiedPropertiesWithoutUndo();
            return instance.GetComponent<AppWindow>();
        }

        private static void EnsureIcon(
            RectTransform parent,
            string objectName,
            string label,
            Color iconColor,
            Vector2 anchoredPosition,
            AppWindow targetWindow)
        {
            Transform existing = parent.Find(objectName);
            GameObject instance;
            if (existing != null)
            {
                instance = existing.gameObject;
            }
            else
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DesktopIconPath);
                instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                instance.name = objectName;
                RectTransform rect = instance.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = anchoredPosition;
            }

            DesktopAppIcon icon = instance.GetComponent<DesktopAppIcon>();
            icon.Label.text = label;
            icon.IconImage.color = iconColor;
            SerializedObject serializedIcon = new SerializedObject(icon);
            serializedIcon.FindProperty("targetWindow").objectReferenceValue = targetWindow;
            serializedIcon.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureTransition(
            RectTransform transitionRoot,
            GameSession session,
            CanvasGroup desktopCanvasGroup)
        {
            Transform fadeTransform = transitionRoot.Find("FadeOverlay");
            GameObject fadeObject;
            if (fadeTransform == null)
            {
                fadeObject = CreateUiObject("FadeOverlay", typeof(CanvasGroup), typeof(Image));
                fadeObject.transform.SetParent(transitionRoot, false);
                Stretch(fadeObject.GetComponent<RectTransform>());
                fadeObject.GetComponent<Image>().color = Color.black;
            }
            else
            {
                fadeObject = fadeTransform.gameObject;
            }

            Transform labelTransform = transitionRoot.Find("DayLabel");
            GameObject labelObject;
            if (labelTransform == null)
            {
                labelObject = CreateText(
                    "DayLabel",
                    "DAY 1",
                    72f,
                    TextAlignmentOptions.Center,
                    Color.white);
                labelObject.AddComponent<CanvasGroup>();
                labelObject.transform.SetParent(transitionRoot, false);
                RectTransform labelRect = labelObject.GetComponent<RectTransform>();
                labelRect.anchorMin = new Vector2(0.5f, 0.5f);
                labelRect.anchorMax = new Vector2(0.5f, 0.5f);
                labelRect.sizeDelta = new Vector2(760f, 140f);
                labelObject.GetComponent<TextMeshProUGUI>().raycastTarget = false;
            }
            else
            {
                labelObject = labelTransform.gameObject;
            }

            DayTransitionView transition = transitionRoot.GetComponent<DayTransitionView>();
            if (transition == null)
            {
                transition = transitionRoot.gameObject.AddComponent<DayTransitionView>();
            }

            SerializedObject serializedTransition = new SerializedObject(transition);
            serializedTransition.FindProperty("gameSession").objectReferenceValue = session;
            serializedTransition.FindProperty("desktopCanvasGroup").objectReferenceValue = desktopCanvasGroup;
            serializedTransition.FindProperty("fadeOverlayObject").objectReferenceValue = fadeObject;
            serializedTransition.FindProperty("fadeOverlayCanvasGroup").objectReferenceValue = fadeObject.GetComponent<CanvasGroup>();
            serializedTransition.FindProperty("dayLabel").objectReferenceValue = labelObject.GetComponent<TextMeshProUGUI>();
            serializedTransition.FindProperty("dayLabelCanvasGroup").objectReferenceValue = labelObject.GetComponent<CanvasGroup>();
            serializedTransition.ApplyModifiedPropertiesWithoutUndo();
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

        private static void RemoveDirectChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null)
            {
                Object.DestroyImmediate(child.gameObject);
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
