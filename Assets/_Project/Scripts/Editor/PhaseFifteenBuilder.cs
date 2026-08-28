#if UNITY_EDITOR
using System;
using ProjectTruth.Applications.Documents;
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
    public static class PhaseFifteenBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string PrefabRoot = "Assets/_Project/Prefabs/UI";
        private const string MainMenuPath = PrefabRoot + "/MainMenu.prefab";
        private const string PopupPath = PrefabRoot + "/ConfirmationPopup.prefab";
        private const string SettingsPath = PrefabRoot + "/SettingsOverlay.prefab";
        private const string SettingsIconPath = PrefabRoot + "/SettingsDesktopIcon.prefab";
        private const string OverlayArtPath = "Assets/_Project/Art/Overlay.png";
        private const string DesktopMainBackgroundPath = "Assets/_Project/Art/MainMuneImage.png";
        private const string DesktopPanelBackgroundPath = "Assets/_Project/Art/Курвастан.png";
        private const string RoundedDesktopMaterialPath = "Assets/_Project/Art/Shaders/RoundedDesktopPanel.mat";
        private const string CrtShaderPath = "Assets/_Project/Art/Shaders/SubtleCRT.shader";
        private const string CrtMaterialPath = "Assets/_Project/Art/Shaders/SubtleCRT.mat";
        private static readonly Vector2 MonitorSafeAnchorMin = new Vector2(124f / 2048f, 126f / 1152f);
        private static readonly Vector2 MonitorSafeAnchorMax = Vector2.one - MonitorSafeAnchorMin;

        private static readonly Color Dark = new Color32(18, 32, 35, 255);
        private static readonly Color Navy = new Color32(42, 73, 91, 255);
        private static readonly Color Paper = new Color32(226, 225, 207, 255);
        private static readonly Color Muted = new Color32(154, 159, 151, 255);
        private static readonly Color Selected = new Color32(105, 143, 124, 255);
        private static readonly Color Danger = new Color32(151, 52, 49, 255);
        private static readonly Color Ink = new Color32(39, 47, 48, 255);

        static PhaseFifteenBuilder()
        {
            EditorApplication.delayCall += Build;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                EditorApplication.delayCall += Build;
        }

        [MenuItem("Tools/Project Truth/Build Phase 15 Menu, Settings & Audio")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            try
            {
                BuildCrtEffectMaterial();
                BuildMainMenuPrefab();
                BuildConfirmationPopupPrefab();
                BuildSettingsOverlayPrefab();
                BuildSettingsDesktopIconPrefab();
                AssetDatabase.SaveAssets();
                ApplySafeAreaToLoadedScene();
                WireScene();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[ProjectTruth] Phase 15 Main Menu, Settings, Audio and date wiring are present.");
            }
            catch (Exception exception) { Debug.LogException(exception); }
        }

        private static void BuildMainMenuPrefab()
        {
            GameObject root = Ui("MainMenu", typeof(Image), typeof(MainMenuView));
            Stretch(root.GetComponent<RectTransform>());
            root.GetComponent<Image>().color = Color.black;

            GameObject start = Ui("StartSurface", typeof(Image), typeof(Button));
            start.transform.SetParent(root.transform, false); Stretch(start.GetComponent<RectTransform>());
            start.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
            start.GetComponent<Button>().transition = Selectable.Transition.None;

            GameObject content = Ui("MenuContent", typeof(CanvasGroup));
            content.transform.SetParent(root.transform, false);
            AnchorRect(content.GetComponent<RectTransform>(), MonitorSafeAnchorMin, MonitorSafeAnchorMax, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            TMP_Text title = Text(content.transform, "Title", "INSIDE JOB", 72f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            AnchorRect(title.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 130f));
            GameObject promptObject = Ui("Prompt", typeof(CanvasGroup)); promptObject.transform.SetParent(content.transform, false);
            AnchorRect(promptObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.18f), new Vector2(0.5f, 0.18f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 60f));
            TMP_Text prompt = Text(promptObject.transform, "Label", "PRESS ANY KEY TO BEGIN", 24f, FontStyles.Normal, Color.white, TextAlignmentOptions.Center); Stretch(prompt.rectTransform);

            GameObject settings = Button(content.transform, "SettingsButton", "SETTINGS", Muted, Color.white);
            RectTransform settingsRect = settings.GetComponent<RectTransform>();
            settingsRect.anchorMin = settingsRect.anchorMax = settingsRect.pivot = Vector2.one;
            settingsRect.anchoredPosition = new Vector2(-56f, -48f); settingsRect.sizeDelta = new Vector2(150f, 52f);

            SerializedObject so = new SerializedObject(root.GetComponent<MainMenuView>());
            Set(so, "contentCanvasGroup", content.GetComponent<CanvasGroup>());
            Set(so, "startSurfaceButton", start.GetComponent<Button>());
            Set(so, "settingsButton", settings.GetComponent<Button>());
            Set(so, "promptCanvasGroup", promptObject.GetComponent<CanvasGroup>());
            so.ApplyModifiedPropertiesWithoutUndo();
            Save(root, MainMenuPath);
        }

        private static void BuildConfirmationPopupPrefab()
        {
            GameObject root = Ui("ConfirmationPopup", typeof(Image), typeof(ConfirmationPopupView));
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(560f, 330f);
            root.GetComponent<Image>().color = Paper;
            AddBorder(root.transform);
            GameObject header = Panel(root.transform, "Header", Navy); SetRect(header.GetComponent<RectTransform>(), 0f, 0f, 560f, 54f);
            TMP_Text title = Text(header.transform, "Title", "WARNING", 24f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center); Stretch(title.rectTransform);
            TMP_Text message = Text(root.transform, "Message", "Your current progress will be lost.\n\nAre you sure?", 20f, FontStyles.Normal, Ink, TextAlignmentOptions.Center);
            SetRect(message.rectTransform, 35f, 78f, 490f, 145f);
            GameObject confirm = Button(root.transform, "ConfirmButton", "EXIT", Danger, Color.white); SetRect(confirm.GetComponent<RectTransform>(), 75f, 252f, 180f, 52f);
            GameObject cancel = Button(root.transform, "CancelButton", "NO", Muted, Color.white); SetRect(cancel.GetComponent<RectTransform>(), 305f, 252f, 180f, 52f);
            SerializedObject so = new SerializedObject(root.GetComponent<ConfirmationPopupView>());
            Set(so, "messageText", message); Set(so, "confirmButton", confirm.GetComponent<Button>()); Set(so, "cancelButton", cancel.GetComponent<Button>());
            so.ApplyModifiedPropertiesWithoutUndo(); Save(root, PopupPath);
        }

        private static void BuildSettingsOverlayPrefab()
        {
            GameObject root = Ui("SettingsOverlay", typeof(SettingsController)); Stretch(root.GetComponent<RectTransform>());
            GameObject blocker = Ui("ModalBlocker", typeof(Image)); blocker.transform.SetParent(root.transform, false); Stretch(blocker.GetComponent<RectTransform>());
            blocker.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

            GameObject window = Ui("SettingsWindow", typeof(Image), typeof(CanvasGroup), typeof(AppWindow)); window.transform.SetParent(root.transform, false);
            AnchorRect(window.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 650f));
            window.GetComponent<Image>().color = Paper; AddBorder(window.transform);
            GameObject titleBar = Panel(window.transform, "TitleBar", Navy); SetRect(titleBar.GetComponent<RectTransform>(), 0f, 0f, 720f, 58f);
            TMP_Text title = Text(titleBar.transform, "Title", "SETTINGS", 25f, FontStyles.Normal, Color.white, TextAlignmentOptions.MidlineLeft); SetRect(title.rectTransform, 18f, 0f, 580f, 58f);
            GameObject close = Button(titleBar.transform, "CloseButton", "X", Danger, Color.white); SetRect(close.GetComponent<RectTransform>(), 662f, 0f, 58f, 58f);
            GameObject content = Ui("ContentRoot"); content.transform.SetParent(window.transform, false); SetRect(content.GetComponent<RectTransform>(), 30f, 78f, 660f, 542f);

            TMP_Text soundLabel = Text(content.transform, "SoundLabel", "SOUND", 21f, FontStyles.Bold, Ink, TextAlignmentOptions.MidlineLeft); SetRect(soundLabel.rectTransform, 0f, 0f, 250f, 36f);
            TMP_Text soundPercent = Text(content.transform, "SoundPercent", "100%", 20f, FontStyles.Bold, Ink, TextAlignmentOptions.MidlineRight); SetRect(soundPercent.rectTransform, 550f, 0f, 100f, 36f);
            Slider sound = Slider(content.transform, "SoundSlider"); SetRect(sound.GetComponent<RectTransform>(), 0f, 48f, 650f, 42f);
            TMP_Text musicLabel = Text(content.transform, "MusicLabel", "MUSIC", 21f, FontStyles.Bold, Ink, TextAlignmentOptions.MidlineLeft); SetRect(musicLabel.rectTransform, 0f, 115f, 250f, 36f);
            TMP_Text musicPercent = Text(content.transform, "MusicPercent", "100%", 20f, FontStyles.Bold, Ink, TextAlignmentOptions.MidlineRight); SetRect(musicPercent.rectTransform, 550f, 115f, 100f, 36f);
            Slider music = Slider(content.transform, "MusicSlider"); SetRect(music.GetComponent<RectTransform>(), 0f, 163f, 650f, 42f);
            TMP_Text languageLabel = Text(content.transform, "LanguageLabel", "LANGUAGE", 21f, FontStyles.Bold, Ink, TextAlignmentOptions.MidlineLeft); SetRect(languageLabel.rectTransform, 0f, 230f, 250f, 36f);
            GameObject eng = Button(content.transform, "EnglishButton", "ENG", Selected, Color.white); SetRect(eng.GetComponent<RectTransform>(), 0f, 275f, 190f, 50f);
            GameObject ru = Button(content.transform, "RussianButton", "RU", Muted, Color.white); SetRect(ru.GetComponent<RectTransform>(), 230f, 275f, 190f, 50f);
            GameObject ua = Button(content.transform, "UkrainianButton", "UA", Muted, Color.white); SetRect(ua.GetComponent<RectTransform>(), 460f, 275f, 190f, 50f);
            GameObject returnButton = Button(content.transform, "ReturnToMainMenuButton", "RETURN TO MAIN MENU", Muted, Color.white); SetRect(returnButton.GetComponent<RectTransform>(), 0f, 382f, 650f, 58f);
            GameObject exitButton = Button(content.transform, "ExitGameButton", "EXIT GAME", Danger, Color.white); SetRect(exitButton.GetComponent<RectTransform>(), 0f, 460f, 650f, 58f);

            SerializedObject windowSo = new SerializedObject(window.GetComponent<AppWindow>());
            Set(windowSo, "windowTransform", window.GetComponent<RectTransform>()); Set(windowSo, "canvasGroup", window.GetComponent<CanvasGroup>());
            Set(windowSo, "titleText", title); Set(windowSo, "closeButton", close.GetComponent<Button>()); Set(windowSo, "contentRoot", content.GetComponent<RectTransform>());
            windowSo.FindProperty("openOnStart").boolValue = false; windowSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject popupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PopupPath);
            GameObject popup = (GameObject)PrefabUtility.InstantiatePrefab(popupPrefab, root.transform); popup.name = "ConfirmationPopup";
            AnchorRect(popup.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 330f));

            SerializedObject so = new SerializedObject(root.GetComponent<SettingsController>());
            Set(so, "modalBlocker", blocker); Set(so, "settingsWindow", window.GetComponent<AppWindow>());
            Set(so, "soundSlider", sound); Set(so, "soundPercentText", soundPercent); Set(so, "musicSlider", music); Set(so, "musicPercentText", musicPercent);
            Set(so, "englishButton", eng.GetComponent<Button>()); Set(so, "russianButton", ru.GetComponent<Button>()); Set(so, "ukrainianButton", ua.GetComponent<Button>());
            Set(so, "englishVisual", eng.GetComponent<Image>()); Set(so, "russianVisual", ru.GetComponent<Image>()); Set(so, "ukrainianVisual", ua.GetComponent<Image>());
            Set(so, "returnToMenuButton", returnButton.GetComponent<Button>()); Set(so, "exitGameButton", exitButton.GetComponent<Button>());
            Set(so, "confirmationPopup", popup.GetComponent<ConfirmationPopupView>());
            so.ApplyModifiedPropertiesWithoutUndo(); Save(root, SettingsPath);
        }

        private static void BuildSettingsDesktopIconPrefab()
        {
            GameObject root = Ui("SettingsDesktopIcon", typeof(SettingsLauncher)); root.GetComponent<RectTransform>().sizeDelta = new Vector2(128f, 136f);
            GameObject button = Ui("Button", typeof(Image), typeof(Button)); button.transform.SetParent(root.transform, false); Stretch(button.GetComponent<RectTransform>());
            button.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
            GameObject icon = Ui("IconImage", typeof(Image)); icon.transform.SetParent(button.transform, false);
            AnchorRect(icon.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(84f, 84f));
            icon.GetComponent<Image>().color = Navy; icon.GetComponent<Image>().raycastTarget = false;
            TMP_Text glyph = Text(icon.transform, "Glyph", "S", 36f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center); Stretch(glyph.rectTransform);
            TMP_Text label = Text(button.transform, "Label", "SETTINGS", 20f, FontStyles.Normal, Color.white, TextAlignmentOptions.Center);
            AnchorRect(label.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(0f, 38f));
            SerializedObject so = new SerializedObject(root.GetComponent<SettingsLauncher>()); Set(so, "button", button.GetComponent<Button>()); so.ApplyModifiedPropertiesWithoutUndo();
            Save(root, SettingsIconPath);
        }

        private static void WireScene()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            else if (scene.isDirty) { Debug.LogWarning("[ProjectTruth] Save MainGame before Phase 15 wiring."); return; }
            Transform main = FindRoot(scene, "MainGame"); Transform systems = main?.Find("Systems"); Transform canvas = main?.Find("UI/Canvas");
            Transform desktop = canvas?.Find("DesktopRoot"); Transform transitionRoot = canvas?.Find("TransitionRoot");
            GameSession session = systems?.GetComponentInChildren<GameSession>(true); DayTransitionView transition = transitionRoot?.GetComponent<DayTransitionView>();
            if (systems == null || canvas == null || desktop == null || session == null || transition == null) throw new InvalidOperationException("Phase 15 scene foundation is missing.");

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) throw new InvalidOperationException("MainGame CanvasScaler is missing.");
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2048f, 1152f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.matchWidthOrHeight = 0.5f;

            GameObject services = ResolveAudioServicesRoot(systems);
            UserSettingsService preferences = EnsureComponent<UserSettingsService>(services);
            GameAudioManager audio = EnsureComponent<GameAudioManager>(services);
            UiClickAudioRouter clickRouter = EnsureComponent<UiClickAudioRouter>(services);
            GameShellController shell = EnsureComponent<GameShellController>(services);
            AudioSource music = EnsureAudioSource(services.transform, "MusicSource");
            AudioSource sfx = EnsureAudioSource(services.transform, "SfxSource");
            AudioSource ambient = EnsureAudioSource(services.transform, "AmbientSource");

            GameObject menuObject = EnsurePrefab(canvas, MainMenuPath, "MainMenu");
            GameObject settingsObject = EnsurePrefab(canvas, SettingsPath, "SettingsOverlay");
            MainMenuView menu = menuObject.GetComponent<MainMenuView>(); SettingsController settings = settingsObject.GetComponent<SettingsController>();
            SerializedObject settingsSo = new SerializedObject(settings); Set(settingsSo, "settings", preferences); settingsSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject settingsIcon = EnsurePrefab(desktop, SettingsIconPath, "SettingsIcon");
            RectTransform iconRect = settingsIcon.GetComponent<RectTransform>(); iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = Vector2.one;
            iconRect.anchoredPosition = new Vector2(-56f, -52f); iconRect.sizeDelta = new Vector2(128f, 136f);
            SerializedObject launcherSo = new SerializedObject(settingsIcon.GetComponent<SettingsLauncher>()); Set(launcherSo, "settings", settings); launcherSo.FindProperty("mainMenuContext").boolValue = false; launcherSo.ApplyModifiedPropertiesWithoutUndo();

            CursorController cursor = main.GetComponentInChildren<CursorController>(true);
            SerializedObject audioSo = new SerializedObject(audio); Set(audioSo, "gameSession", session); Set(audioSo, "settings", preferences); Set(audioSo, "dayTransition", transition); Set(audioSo, "musicSource", music); Set(audioSo, "sfxSource", sfx); Set(audioSo, "ambientSource", ambient); audioSo.ApplyModifiedPropertiesWithoutUndo();
            SerializedObject routerSo = new SerializedObject(clickRouter); Set(routerSo, "cursorController", cursor); routerSo.ApplyModifiedPropertiesWithoutUndo();
            AppWindow[] windows = canvas.Find("WindowRoot")?.GetComponentsInChildren<AppWindow>(true) ?? Array.Empty<AppWindow>();
            SerializedObject shellSo = new SerializedObject(shell); Set(shellSo, "gameSession", session); Set(shellSo, "mainMenu", menu); Set(shellSo, "settings", settings); Set(shellSo, "dayTransition", transition); Set(shellSo, "audioManager", audio); Set(shellSo, "cursorController", cursor); SetArray(shellSo.FindProperty("applicationWindows"), windows); shellSo.ApplyModifiedPropertiesWithoutUndo();
            DayFlowController flow = systems.GetComponentInChildren<DayFlowController>(true); if (flow != null) { SerializedObject flowSo = new SerializedObject(flow); Set(flowSo, "audioManager", audio); flowSo.ApplyModifiedPropertiesWithoutUndo(); }

            ConfigureDesktopIcon(desktop.Find("MailIcon") as RectTransform, new Vector2(56f, -52f));
            ConfigureDesktopIcon(desktop.Find("BrowserIcon") as RectTransform, new Vector2(56f, -200f));
            ConfigureDesktopIcon(desktop.Find("DocumentsIcon") as RectTransform, new Vector2(56f, -348f));
            ConfigureDesktopIcon(desktop.Find("NotebookIcon") as RectTransform, new Vector2(56f, -496f));

            ConfigureSafeArea(desktop as RectTransform);
            ConfigureDesktopVisuals(canvas, desktop);
            ConfigureSafeArea(canvas.Find("NotificationRoot") as RectTransform);
            ConfigureWindowArea(canvas.Find("WindowRoot") as RectTransform);
            ConfigureBottomBar(canvas.Find("BottomSystemBar") as RectTransform);

            settingsObject.transform.SetAsLastSibling(); menuObject.transform.SetAsLastSibling(); transitionRoot.SetAsLastSibling();
            EnsureCrtScreenEffect(canvas).transform.SetAsLastSibling();
            EnsureGlobalOverlay(canvas).transform.SetAsLastSibling();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); if (opened) EditorSceneManager.CloseScene(scene, true);
        }

        private static void ApplySafeAreaToLoadedScene()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded) return;

            Transform canvas = FindRoot(scene, "MainGame")?.Find("UI/Canvas");
            Transform desktop = canvas?.Find("DesktopRoot");
            if (canvas == null || desktop == null) return;

            ConfigureDesktopIcon(desktop.Find("MailIcon") as RectTransform, new Vector2(56f, -52f));
            ConfigureDesktopIcon(desktop.Find("BrowserIcon") as RectTransform, new Vector2(56f, -200f));
            ConfigureDesktopIcon(desktop.Find("DocumentsIcon") as RectTransform, new Vector2(56f, -348f));
            ConfigureDesktopIcon(desktop.Find("NotebookIcon") as RectTransform, new Vector2(56f, -496f));

            RectTransform settingsIcon = desktop.Find("SettingsIcon") as RectTransform;
            if (settingsIcon != null)
            {
                settingsIcon.anchorMin = settingsIcon.anchorMax = settingsIcon.pivot = Vector2.one;
                settingsIcon.anchoredPosition = new Vector2(-56f, -52f);
                settingsIcon.sizeDelta = new Vector2(128f, 136f);
            }

            ConfigureSafeArea(desktop as RectTransform);
            ConfigureDesktopVisuals(canvas, desktop);
            ConfigureSafeArea(canvas.Find("NotificationRoot") as RectTransform);
            ConfigureWindowArea(canvas.Find("WindowRoot") as RectTransform);
            ConfigureBottomBar(canvas.Find("BottomSystemBar") as RectTransform);
            EnsureCrtScreenEffect(canvas).transform.SetAsLastSibling();
            Transform overlay = canvas.Find("MonitorOverlayRoot");
            if (overlay != null) overlay.SetAsLastSibling();
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static void BuildCrtEffectMaterial()
        {
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(CrtShaderPath);
            if (shader == null) throw new InvalidOperationException($"CRT shader is missing at '{CrtShaderPath}'.");

            Material material = AssetDatabase.LoadAssetAtPath<Material>(CrtMaterialPath);
            if (material == null)
            {
                material = new Material(shader) { name = "SubtleCRT" };
                AssetDatabase.CreateAsset(material, CrtMaterialPath);
            }
            else
            {
                material.shader = shader;
            }

            material.SetColor("_TintColor", new Color(0.18f, 0.28f, 0.22f, 1f));
            material.SetFloat("_BaseOpacity", 0.025f);
            material.SetFloat("_ScanlineStrength", 0.075f);
            material.SetFloat("_ScanlineSpacing", 3f);
            material.SetFloat("_NoiseStrength", 0.025f);
            material.SetFloat("_NoiseScale", 2f);
            material.SetFloat("_NoiseSpeed", 12f);
            material.SetFloat("_VignetteStrength", 0.16f);
            material.SetFloat("_VignetteStart", 0.42f);
            material.SetFloat("_VignetteEnd", 0.8f);
            material.SetFloat("_FlickerStrength", 0.015f);
            material.SetFloat("_FlickerSpeed", 6.5f);
            EditorUtility.SetDirty(material);
        }

        private static GameObject EnsureCrtScreenEffect(Transform canvas)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(CrtMaterialPath);
            if (material == null) throw new InvalidOperationException($"CRT material is missing at '{CrtMaterialPath}'.");

            GameObject root = EnsureUiChild(canvas, "CrtScreenEffectRoot");
            Stretch(root.GetComponent<RectTransform>());

            Canvas effectCanvas = EnsureComponent<Canvas>(root);
            effectCanvas.overrideSorting = true;
            effectCanvas.sortingOrder = short.MaxValue - 1;

            CanvasGroup group = EnsureComponent<CanvasGroup>(root);
            group.alpha = 1f;
            group.interactable = false;
            group.blocksRaycasts = false;

            GameObject imageObject = EnsureUiChild(root.transform, "CrtScreenEffectImage");
            Stretch(imageObject.GetComponent<RectTransform>());
            Image image = EnsureComponent<Image>(imageObject);
            image.sprite = null;
            image.material = material;
            image.color = Color.white;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.raycastTarget = false;
            return root;
        }

        private static GameObject EnsureGlobalOverlay(Transform canvas)
        {
            GameObject root = EnsureUiChild(canvas, "MonitorOverlayRoot");
            RectTransform rootRect = root.GetComponent<RectTransform>();
            Stretch(rootRect);

            Canvas overlayCanvas = EnsureComponent<Canvas>(root);
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = short.MaxValue;

            CanvasGroup group = EnsureComponent<CanvasGroup>(root);
            group.alpha = 1f;
            group.interactable = false;
            group.blocksRaycasts = false;

            GameObject imageObject = EnsureUiChild(root.transform, "MonitorOverlayImage");
            RectTransform imageRect = imageObject.GetComponent<RectTransform>();
            Stretch(imageRect);
            Image overlayImage = EnsureComponent<Image>(imageObject);
            overlayImage.sprite = LoadFirstSprite(OverlayArtPath);
            overlayImage.type = Image.Type.Simple;
            overlayImage.preserveAspect = false;
            overlayImage.color = Color.white;
            overlayImage.raycastTarget = false;
            return root;
        }

        private static Sprite LoadFirstSprite(string path)
        {
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Sprite sprite)
                    return sprite;
            throw new InvalidOperationException($"No Sprite sub-asset was found at '{path}'.");
        }

        private static void ConfigureDesktopIcon(RectTransform rect, Vector2 position)
        {
            if (rect == null) return;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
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

        private static void ConfigureDesktopVisuals(Transform canvas, Transform desktop)
        {
            if (canvas == null || desktop == null) return;

            Sprite mainBackground = AssetDatabase.LoadAssetAtPath<Sprite>(DesktopMainBackgroundPath);
            Sprite panelBackground = AssetDatabase.LoadAssetAtPath<Sprite>(DesktopPanelBackgroundPath);
            Material roundedMaterial = AssetDatabase.LoadAssetAtPath<Material>(RoundedDesktopMaterialPath);

            Transform existingMain = canvas.Find("DesktopMainBackground");
            GameObject mainObject = existingMain == null
                ? Ui("DesktopMainBackground", typeof(Image))
                : existingMain.gameObject;
            if (existingMain == null) mainObject.transform.SetParent(canvas, false);
            Stretch(mainObject.GetComponent<RectTransform>());
            Image mainImage = mainObject.GetComponent<Image>();
            mainImage.sprite = mainBackground;
            mainImage.color = Color.white;
            mainImage.preserveAspect = true;
            mainImage.raycastTarget = false;
            mainObject.transform.SetAsFirstSibling();

            if (desktop.Find("DesktopBackground") is not RectTransform panelRect) return;
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.one * 8f;
            panelRect.offsetMax = Vector2.one * -8f;
            panelRect.SetAsFirstSibling();
            Image panelImage = panelRect.GetComponent<Image>();
            if (panelImage == null) return;
            panelImage.sprite = panelBackground;
            panelImage.material = roundedMaterial;
            panelImage.color = Color.white;
            panelImage.preserveAspect = false;
            panelImage.raycastTarget = false;
        }

        private static void ConfigureBottomBar(RectTransform rect)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(MonitorSafeAnchorMin.x, MonitorSafeAnchorMin.y);
            rect.anchorMax = new Vector2(MonitorSafeAnchorMax.x, MonitorSafeAnchorMin.y);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, 72f);
        }

        private static void ConfigureWindowArea(RectTransform rect)
        {
            if (rect == null) return;
            rect.anchorMin = MonitorSafeAnchorMin;
            rect.anchorMax = MonitorSafeAnchorMax;
            rect.pivot = Vector2.one * 0.5f;
            rect.anchoredPosition = new Vector2(0f, 36f);
            rect.sizeDelta = new Vector2(0f, -72f);
        }

        private static GameObject ResolveAudioServicesRoot(Transform systems)
        {
            GameAudioManager[] managers = systems.GetComponentsInChildren<GameAudioManager>(true);
            GameAudioManager canonical = null;
            foreach (GameAudioManager manager in managers)
            {
                if (manager != null && manager.gameObject.name == "Audio")
                {
                    canonical = manager;
                    break;
                }
            }
            if (canonical == null && managers.Length > 0) canonical = managers[0];

            GameObject services = canonical == null
                ? EnsureChild(systems, "Audio")
                : canonical.gameObject;

            foreach (GameAudioManager manager in managers)
            {
                if (manager == null || manager.gameObject == services) continue;
                Debug.LogWarning($"[ProjectTruth] Removing duplicate audio service root '{manager.gameObject.name}'.");
                UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
            return services;
        }

        private static AudioSource EnsureAudioSource(Transform parent, string name)
        {
            GameObject child = EnsureChild(parent, name); AudioSource source = EnsureComponent<AudioSource>(child); source.playOnAwake = false; return source;
        }
        private static GameObject EnsureChild(Transform parent, string name) { Transform child = parent.Find(name); if (child != null) return child.gameObject; GameObject result = new GameObject(name); result.transform.SetParent(parent, false); return result; }
        private static GameObject EnsureUiChild(Transform parent, string name) { Transform child = parent.Find(name); if (child != null) return child.gameObject; GameObject result = new GameObject(name, typeof(RectTransform)); result.transform.SetParent(parent, false); return result; }
        private static T EnsureComponent<T>(GameObject root) where T : Component { T value = root.GetComponent<T>(); return value == null ? root.AddComponent<T>() : value; }
        private static GameObject EnsurePrefab(Transform parent, string path, string name) { Transform existing = parent.Find(name); if (existing != null) return existing.gameObject; GameObject value = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent); value.name = name; return value; }
        private static Slider Slider(Transform parent, string name)
        {
            GameObject root = Ui(name, typeof(Slider)); root.transform.SetParent(parent, false); Slider slider = root.GetComponent<Slider>(); slider.minValue = 0f; slider.maxValue = 5f; slider.wholeNumbers = true;
            GameObject background = Ui("Background", typeof(Image)); background.transform.SetParent(root.transform, false); StretchHorizontal(background.GetComponent<RectTransform>(), 0f, 0f, 8f); background.GetComponent<Image>().color = Muted;
            GameObject fillArea = Ui("Fill Area"); fillArea.transform.SetParent(root.transform, false); StretchHorizontal(fillArea.GetComponent<RectTransform>(), 10f, -10f, 8f);
            GameObject fill = Ui("Fill", typeof(Image)); fill.transform.SetParent(fillArea.transform, false); Stretch(fill.GetComponent<RectTransform>()); fill.GetComponent<Image>().color = Selected;
            GameObject handleArea = Ui("Handle Slide Area"); handleArea.transform.SetParent(root.transform, false); StretchHorizontal(handleArea.GetComponent<RectTransform>(), 12f, -12f, 28f);
            GameObject handle = Ui("Handle", typeof(Image)); handle.transform.SetParent(handleArea.transform, false); handle.GetComponent<RectTransform>().sizeDelta = new Vector2(28f, 34f); handle.GetComponent<Image>().color = Navy;
            slider.fillRect = fill.GetComponent<RectTransform>(); slider.handleRect = handle.GetComponent<RectTransform>(); slider.targetGraphic = handle.GetComponent<Image>(); slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight; return slider;
        }
        private static GameObject Button(Transform parent, string name, string label, Color color, Color textColor) { GameObject root = Ui(name, typeof(Image), typeof(Button)); root.transform.SetParent(parent, false); root.GetComponent<Image>().color = color; root.GetComponent<Button>().targetGraphic = root.GetComponent<Image>(); TMP_Text text = Text(root.transform, "Label", label, 18f, FontStyles.Bold, textColor, TextAlignmentOptions.Center); Stretch(text.rectTransform); return root; }
        private static GameObject Panel(Transform parent, string name, Color color) { GameObject root = Ui(name, typeof(Image)); root.transform.SetParent(parent, false); root.GetComponent<Image>().color = color; return root; }
        private static TMP_Text Text(Transform parent, string name, string value, float size, FontStyles style, Color color, TextAlignmentOptions alignment) { GameObject root = Ui(name, typeof(TextMeshProUGUI)); root.transform.SetParent(parent, false); TextMeshProUGUI text = root.GetComponent<TextMeshProUGUI>(); text.text = value; text.fontSize = size; text.fontStyle = style; text.color = color; text.alignment = alignment; text.textWrappingMode = TextWrappingModes.Normal; text.raycastTarget = false; return text; }
        private static GameObject Ui(string name, params Type[] components) { Type[] all = new Type[components.Length + 1]; all[0] = typeof(RectTransform); components.CopyTo(all, 1); return new GameObject(name, all); }
        private static void AddBorder(Transform root) { RectTransform rect = root.GetComponent<RectTransform>(); float w = rect.sizeDelta.x, h = rect.sizeDelta.y; GameObject top = Panel(root, "BorderTop", Navy); SetRect(top.GetComponent<RectTransform>(), 0f, 0f, w, 2f); GameObject bottom = Panel(root, "BorderBottom", Navy); SetRect(bottom.GetComponent<RectTransform>(), 0f, h - 2f, w, 2f); GameObject left = Panel(root, "BorderLeft", Navy); SetRect(left.GetComponent<RectTransform>(), 0f, 0f, 2f, h); GameObject right = Panel(root, "BorderRight", Navy); SetRect(right.GetComponent<RectTransform>(), w - 2f, 0f, 2f, h); }
        private static void SetRect(RectTransform rect, float x, float y, float w, float h) { rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f); rect.pivot = new Vector2(0f, 1f); rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(w, h); }
        private static void AnchorRect(RectTransform rect, Vector2 min, Vector2 max, Vector2 pivot, Vector2 position, Vector2 size) { rect.anchorMin = min; rect.anchorMax = max; rect.pivot = pivot; rect.anchoredPosition = position; rect.sizeDelta = size; }
        private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero; }
        private static void StretchHorizontal(RectTransform rect, float left, float right, float height) { rect.anchorMin = new Vector2(0f, 0.5f); rect.anchorMax = new Vector2(1f, 0.5f); rect.offsetMin = new Vector2(left, -height * 0.5f); rect.offsetMax = new Vector2(right, height * 0.5f); }
        private static void Set(SerializedObject so, string name, UnityEngine.Object value) { SerializedProperty property = so.FindProperty(name); if (property != null) property.objectReferenceValue = value; }
        private static void SetArray<T>(SerializedProperty property, T[] values) where T : UnityEngine.Object { property.arraySize = values.Length; for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i]; }
        private static void Save(GameObject root, string path) { PrefabUtility.SaveAsPrefabAsset(root, path); UnityEngine.Object.DestroyImmediate(root); }
        private static Transform FindRoot(Scene scene, string name) { foreach (GameObject root in scene.GetRootGameObjects()) if (root.name == name) return root.transform; return null; }
    }
}
#endif
