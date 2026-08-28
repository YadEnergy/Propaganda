#if UNITY_EDITOR
using System.IO;
using ProjectTruth.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProjectTruth.Editor
{
    [InitializeOnLoad]
    internal static class PhaseOneFoundationBuilder
    {
        private const string ProjectRoot = "Assets/_Project";
        private const string AppWindowPrefabPath = ProjectRoot + "/Prefabs/UI/AppWindow.prefab";
        private const string MainScenePath = ProjectRoot + "/Scenes/MainGame.unity";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";

        private static readonly string[] RequiredFolders =
        {
            ProjectRoot + "/Art/Placeholder",
            ProjectRoot + "/Audio",
            ProjectRoot + "/Data",
            ProjectRoot + "/Materials",
            ProjectRoot + "/Prefabs/UI",
            ProjectRoot + "/Prefabs/Applications",
            ProjectRoot + "/Scenes",
            ProjectRoot + "/Scripts/Core",
            ProjectRoot + "/Scripts/UI",
            ProjectRoot + "/Scripts/Gameplay",
            ProjectRoot + "/Scripts/Data",
            ProjectRoot + "/Scripts/Applications",
            ProjectRoot + "/Settings"
        };

        static PhaseOneFoundationBuilder()
        {
            EditorApplication.delayCall += CreateMissingFoundation;
        }

        [MenuItem("Tools/Project Truth/Create Missing Phase 1 Foundation")]
        public static void CreateMissingFoundation()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            EnsureFoldersExist();

            if (AssetDatabase.LoadAssetAtPath<GameObject>(AppWindowPrefabPath) == null)
            {
                CreateAppWindowPrefab();
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath) == null)
            {
                CreateMainGameScene();
            }

            EnsureMainSceneInBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectTruth] Phase 1 foundation is present and ready.");
        }

        private static void EnsureFoldersExist()
        {
            foreach (string folder in RequiredFolders)
            {
                Directory.CreateDirectory(folder);
            }

            AssetDatabase.Refresh();
        }

        private static void CreateAppWindowPrefab()
        {
            GameObject root = CreateUiObject("AppWindow", typeof(CanvasGroup), typeof(AppWindow));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(900f, 600f);

            GameObject background = CreateUiObject("WindowBackground", typeof(Image));
            background.transform.SetParent(root.transform, false);
            Stretch(background.GetComponent<RectTransform>());
            Image backgroundImage = background.GetComponent<Image>();
            backgroundImage.color = new Color32(220, 224, 226, 255);

            GameObject content = CreateUiObject("ContentRoot");
            content.transform.SetParent(root.transform, false);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = Vector2.zero;
            contentRect.anchorMax = Vector2.one;
            contentRect.offsetMin = new Vector2(16f, 16f);
            contentRect.offsetMax = new Vector2(-16f, -72f);

            GameObject contentPlaceholder = CreateText(
                "ContentPlaceholder",
                "Application content will be authored here in later phases.",
                28f,
                TextAlignmentOptions.Center,
                new Color32(55, 61, 65, 255));
            contentPlaceholder.transform.SetParent(content.transform, false);
            Stretch(contentPlaceholder.GetComponent<RectTransform>());
            contentPlaceholder.GetComponent<TextMeshProUGUI>().raycastTarget = false;

            GameObject titleBar = CreateUiObject("TitleBar", typeof(Image));
            titleBar.transform.SetParent(root.transform, false);
            RectTransform titleBarRect = titleBar.GetComponent<RectTransform>();
            titleBarRect.anchorMin = new Vector2(0f, 1f);
            titleBarRect.anchorMax = Vector2.one;
            titleBarRect.pivot = new Vector2(0.5f, 1f);
            titleBarRect.sizeDelta = new Vector2(0f, 56f);
            titleBarRect.anchoredPosition = Vector2.zero;
            titleBar.GetComponent<Image>().color = new Color32(42, 71, 91, 255);

            GameObject title = CreateText(
                "Title",
                "Application Window",
                28f,
                TextAlignmentOptions.MidlineLeft,
                Color.white);
            title.transform.SetParent(titleBar.transform, false);
            RectTransform titleRect = title.GetComponent<RectTransform>();
            titleRect.anchorMin = Vector2.zero;
            titleRect.anchorMax = Vector2.one;
            titleRect.offsetMin = new Vector2(18f, 0f);
            titleRect.offsetMax = new Vector2(-72f, 0f);
            title.GetComponent<TextMeshProUGUI>().raycastTarget = false;

            GameObject closeButtonObject = CreateUiObject("CloseButton", typeof(Image), typeof(Button));
            closeButtonObject.transform.SetParent(titleBar.transform, false);
            RectTransform closeRect = closeButtonObject.GetComponent<RectTransform>();
            closeRect.anchorMin = Vector2.one;
            closeRect.anchorMax = Vector2.one;
            closeRect.pivot = Vector2.one;
            closeRect.sizeDelta = new Vector2(56f, 56f);
            closeRect.anchoredPosition = Vector2.zero;
            Image closeImage = closeButtonObject.GetComponent<Image>();
            closeImage.color = new Color32(150, 54, 53, 255);
            Button closeButton = closeButtonObject.GetComponent<Button>();
            ColorBlock closeColors = closeButton.colors;
            closeColors.highlightedColor = new Color32(187, 69, 67, 255);
            closeColors.pressedColor = new Color32(112, 40, 39, 255);
            closeButton.colors = closeColors;

            GameObject closeLabel = CreateText("Label", "X", 26f, TextAlignmentOptions.Center, Color.white);
            closeLabel.transform.SetParent(closeButtonObject.transform, false);
            Stretch(closeLabel.GetComponent<RectTransform>());
            closeLabel.GetComponent<TextMeshProUGUI>().raycastTarget = false;

            AppWindow appWindow = root.GetComponent<AppWindow>();
            SerializedObject serializedWindow = new SerializedObject(appWindow);
            serializedWindow.FindProperty("windowTransform").objectReferenceValue = rootRect;
            serializedWindow.FindProperty("canvasGroup").objectReferenceValue = root.GetComponent<CanvasGroup>();
            serializedWindow.FindProperty("titleText").objectReferenceValue = title.GetComponent<TextMeshProUGUI>();
            serializedWindow.FindProperty("closeButton").objectReferenceValue = closeButton;
            serializedWindow.FindProperty("contentRoot").objectReferenceValue = contentRect;
            serializedWindow.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, AppWindowPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void CreateMainGameScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject mainGame = new GameObject("MainGame");
            new GameObject("Systems").transform.SetParent(mainGame.transform);

            GameObject ui = new GameObject("UI");
            ui.transform.SetParent(mainGame.transform);

            GameObject canvasObject = CreateUiObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(ui.transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            // Keep the authored UI on a 16:9 reference while giving fixed-size
            // windows and desktop controls a small amount of breathing room.
            scaler.referenceResolution = new Vector2(2048f, 1152f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform desktopRoot = CreateLayerRoot("DesktopRoot", canvasObject.transform);
            RectTransform windowRoot = CreateLayerRoot("WindowRoot", canvasObject.transform);
            CreateLayerRoot("NotificationRoot", canvasObject.transform);
            CreateLayerRoot("OverlayRoot", canvasObject.transform);
            CreateLayerRoot("TransitionRoot", canvasObject.transform);

            CreateDesktopPlaceholder(desktopRoot);
            CreateWindowTestSetup(windowRoot, desktopRoot);
            CreateEventSystem(ui.transform);

            EditorSceneManager.SaveScene(scene, MainScenePath);
        }

        private static void CreateDesktopPlaceholder(RectTransform desktopRoot)
        {
            GameObject background = CreateUiObject("DesktopBackground", typeof(Image));
            background.transform.SetParent(desktopRoot, false);
            Stretch(background.GetComponent<RectTransform>());
            background.GetComponent<Image>().color = new Color32(44, 74, 78, 255);
        }

        private static void CreateWindowTestSetup(RectTransform windowRoot, RectTransform desktopRoot)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AppWindowPrefabPath);
            AppWindow first = CreateWindowInstance(prefab, windowRoot, "FoundationWindowA", "Foundation Window A", new Vector2(-180f, 70f));
            AppWindow second = CreateWindowInstance(prefab, windowRoot, "FoundationWindowB", "Foundation Window B", new Vector2(180f, -70f));

            SetOpenOnStart(first, true);
            SetOpenOnStart(second, true);

            CreateOpenButton(desktopRoot, "OpenWindowAButton", "Open Window A", new Vector2(32f, -32f), first);
            CreateOpenButton(desktopRoot, "OpenWindowBButton", "Open Window B", new Vector2(32f, -112f), second);
        }

        private static AppWindow CreateWindowInstance(
            GameObject prefab,
            RectTransform parent,
            string objectName,
            string title,
            Vector2 anchoredPosition)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = objectName;
            RectTransform rect = instance.GetComponent<RectTransform>();
            rect.anchoredPosition = anchoredPosition;

            Transform titleTransform = instance.transform.Find("TitleBar/Title");
            titleTransform.GetComponent<TextMeshProUGUI>().text = title;
            return instance.GetComponent<AppWindow>();
        }

        private static void SetOpenOnStart(AppWindow window, bool value)
        {
            SerializedObject serializedWindow = new SerializedObject(window);
            serializedWindow.FindProperty("openOnStart").boolValue = value;
            serializedWindow.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateOpenButton(
            RectTransform parent,
            string objectName,
            string label,
            Vector2 anchoredPosition,
            AppWindow target)
        {
            GameObject buttonObject = CreateUiObject(objectName, typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = new Vector2(230f, 60f);
            buttonObject.GetComponent<Image>().color = new Color32(214, 219, 210, 255);

            Button button = buttonObject.GetComponent<Button>();
            UnityEventTools.AddPersistentListener(button.onClick, target.Open);

            GameObject labelObject = CreateText("Label", label, 22f, TextAlignmentOptions.Center, new Color32(35, 40, 42, 255));
            labelObject.transform.SetParent(buttonObject.transform, false);
            Stretch(labelObject.GetComponent<RectTransform>());
            labelObject.GetComponent<TextMeshProUGUI>().raycastTarget = false;
        }

        private static void CreateEventSystem(Transform parent)
        {
            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystemObject.transform.SetParent(parent);
            InputSystemUIInputModule inputModule = eventSystemObject.GetComponent<InputSystemUIInputModule>();
            inputModule.actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
        }

        private static RectTransform CreateLayerRoot(string name, Transform parent)
        {
            GameObject root = CreateUiObject(name);
            root.transform.SetParent(parent, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            Stretch(rect);
            return rect;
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
            return textObject;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void EnsureMainSceneInBuildSettings()
        {
            SceneAsset mainScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath);
            if (mainScene == null)
            {
                return;
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };
        }
    }
}
#endif
