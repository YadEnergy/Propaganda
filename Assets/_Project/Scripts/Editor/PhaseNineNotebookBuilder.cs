#if UNITY_EDITOR
using System;
using ProjectTruth.Applications.Notebook;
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
    [InitializeOnLoad]
    internal static class PhaseNineNotebookBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string NotebookWindowPath = "Assets/_Project/Prefabs/Applications/NotebookWindow.prefab";
        private const string NarrativeItemPath = "Assets/_Project/Prefabs/Applications/NarrativeItem.prefab";
        private const string CampaignPath = "Assets/_Project/Data/Tests/Test_Campaign.asset";
        private const string ArmyPath = "Assets/_Project/Data/Tests/Test_ArmyStrength.asset";
        private const string LegacyPublicMoodPath = "Assets/_Project/Data/Tests/Test_GovernmentStability.asset";
        private const string PublicMoodPath = "Assets/_Project/Data/Tests/Test_PublicMood.asset";
        private const string EconomyPath = "Assets/_Project/Data/Tests/Test_Economy.asset";
        private const string CorruptionPath = "Assets/_Project/Data/Tests/Test_Corruption.asset";
        private const string EnemyStrengthPath = "Assets/_Project/Data/Tests/Test_EnemyStrength.asset";

        private static readonly Color Paper = new Color32(226, 221, 197, 255);
        private static readonly Color ItemPaper = new Color32(207, 202, 179, 255);
        private static readonly Color Ink = new Color32(37, 40, 37, 255);
        private static readonly Color MutedInk = new Color32(74, 77, 70, 255);

        static PhaseNineNotebookBuilder()
        {
            EditorApplication.delayCall += BuildMissingNotebook;
        }

        [MenuItem("Tools/Project Truth/Build Missing Phase 9 Notebook")]
        public static void BuildMissingNotebook()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (
                AssetDatabase.LoadAssetAtPath<GameObject>(NotebookWindowPath) == null ||
                AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignPath) == null ||
                AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath) == null)
            {
                Debug.LogWarning("[ProjectTruth] Phase 9 is waiting for the existing Notebook, Campaign, and MainGame assets.");
                return;
            }

            ConfigureTestNarratives();
            CreateNarrativeItemPrefab();
            UpdateNotebookWindowPrefab();
            AssetDatabase.SaveAssets();
            WireMainGameScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectTruth] Phase 9 Notebook assets, Narrative content, and wiring are present.");
        }

        private static void ConfigureTestNarratives()
        {
            NarrativeDefinition army = AssetDatabase.LoadAssetAtPath<NarrativeDefinition>(ArmyPath);
            NarrativeDefinition publicMood = AssetDatabase.LoadAssetAtPath<NarrativeDefinition>(PublicMoodPath);
            if (publicMood == null)
            {
                publicMood = AssetDatabase.LoadAssetAtPath<NarrativeDefinition>(LegacyPublicMoodPath);
                if (publicMood != null)
                {
                    string renameError = AssetDatabase.RenameAsset(LegacyPublicMoodPath, "Test_PublicMood");
                    if (!string.IsNullOrEmpty(renameError))
                    {
                        Debug.LogError($"[ProjectTruth] Could not rename the Public Mood test Narrative: {renameError}");
                    }
                }
            }

            NarrativeDefinition economy = EnsureNarrative(EconomyPath);
            NarrativeDefinition corruption = EnsureNarrative(CorruptionPath);
            NarrativeDefinition enemyStrength = EnsureNarrative(EnemyStrengthPath);

            ConfigureNarrative(
                army,
                "Army",
                "ARMY",
                "The army is broken.",
                "The army is weakened.",
                "The army is gaining strength.",
                "The army is strong.");
            ConfigureNarrative(
                economy,
                "Economy",
                "ECONOMY",
                "The economy is collapsing.",
                "The economy is weak.",
                "The economy is growing.",
                "The economy is thriving.");
            ConfigureNarrative(
                publicMood,
                "Public Mood",
                "PUBLIC MOOD",
                "The population is furious.",
                "People are dissatisfied.",
                "People are satisfied.",
                "The population is inspired.");
            ConfigureNarrative(
                corruption,
                "Corruption",
                "CORRUPTION",
                "Corruption is barely perceived.",
                "Corruption is considered limited.",
                "Corruption is noticeable.",
                "Corruption is considered widespread.");
            ConfigureNarrative(
                enemyStrength,
                "Enemy Strength",
                "ENEMY STRENGTH",
                "The enemy is broken.",
                "The enemy is weakened.",
                "The enemy is strong.",
                "The enemy is considered a major threat.");

            CampaignDefinition campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignPath);
            SerializedObject serializedCampaign = new SerializedObject(campaign);
            SerializedProperty narratives = serializedCampaign.FindProperty("narratives");
            narratives.arraySize = 5;
            narratives.GetArrayElementAtIndex(0).objectReferenceValue = army;
            narratives.GetArrayElementAtIndex(1).objectReferenceValue = economy;
            narratives.GetArrayElementAtIndex(2).objectReferenceValue = publicMood;
            narratives.GetArrayElementAtIndex(3).objectReferenceValue = corruption;
            narratives.GetArrayElementAtIndex(4).objectReferenceValue = enemyStrength;
            serializedCampaign.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(campaign);
        }

        private static NarrativeDefinition EnsureNarrative(string path)
        {
            NarrativeDefinition narrative = AssetDatabase.LoadAssetAtPath<NarrativeDefinition>(path);
            if (narrative != null)
            {
                return narrative;
            }

            narrative = ScriptableObject.CreateInstance<NarrativeDefinition>();
            narrative.name = System.IO.Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(narrative, path);
            SerializedObject serializedNarrative = new SerializedObject(narrative);
            serializedNarrative.FindProperty("stableId").stringValue = Guid.NewGuid().ToString("N");
            serializedNarrative.ApplyModifiedPropertiesWithoutUndo();
            return narrative;
        }

        private static void ConfigureNarrative(
            NarrativeDefinition narrative,
            string designerName,
            string notebookLabel,
            string stronglyNegative,
            string negative,
            string positive,
            string stronglyPositive)
        {
            if (narrative == null)
            {
                Debug.LogError($"[ProjectTruth] Missing test Narrative for Notebook label '{notebookLabel}'.");
                return;
            }

            SerializedObject serializedNarrative = new SerializedObject(narrative);
            serializedNarrative.FindProperty("designerName").stringValue = designerName;
            serializedNarrative.FindProperty("notebookLabel").stringValue = notebookLabel;
            serializedNarrative.FindProperty("minimumStrength").intValue = -10;
            serializedNarrative.FindProperty("initialStrength").intValue = 0;
            serializedNarrative.FindProperty("maximumStrength").intValue = 10;
            SerializedProperty states = serializedNarrative.FindProperty("states");
            states.arraySize = 5;
            ConfigureState(states.GetArrayElementAtIndex(0), -10, -7, stronglyNegative, true, 2, -3, 1, -2);
            ConfigureState(states.GetArrayElementAtIndex(1), -6, -3, negative, true, 1, -2, 1, -1);
            ConfigureState(states.GetArrayElementAtIndex(2), -2, 2, string.Empty, false, 0, 0, 0, 0);
            ConfigureState(states.GetArrayElementAtIndex(3), 3, 6, positive, true, 1, -2, 1, -1);
            ConfigureState(states.GetArrayElementAtIndex(4), 7, 10, stronglyPositive, true, 2, -3, 1, -2);
            serializedNarrative.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(narrative);
        }

        private static void ConfigureState(
            SerializedProperty state,
            int minimum,
            int maximum,
            string displayText,
            bool visible,
            int supportingTrust,
            int contradictingTrust,
            int supportingLoyalty,
            int contradictingLoyalty)
        {
            state.FindPropertyRelative("minStrength").intValue = minimum;
            state.FindPropertyRelative("maxStrength").intValue = maximum;
            state.FindPropertyRelative("displayText").stringValue = displayText;
            state.FindPropertyRelative("visibleInNotebook").boolValue = visible;
            state.FindPropertyRelative("supportingTrustModifier").intValue = supportingTrust;
            state.FindPropertyRelative("contradictingTrustModifier").intValue = contradictingTrust;
            state.FindPropertyRelative("supportingLoyaltyModifier").intValue = supportingLoyalty;
            state.FindPropertyRelative("contradictingLoyaltyModifier").intValue = contradictingLoyalty;
        }

        private static void CreateNarrativeItemPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(NarrativeItemPath) != null)
            {
                return;
            }

            GameObject root = CreateUiObject(
                "NarrativeItem",
                typeof(Image),
                typeof(LayoutElement),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter),
                typeof(NarrativeItemView));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            root.GetComponent<Image>().color = ItemPaper;
            root.GetComponent<LayoutElement>().minHeight = 98f;
            VerticalLayoutGroup vertical = root.GetComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset(18, 18, 14, 16);
            vertical.spacing = 7f;
            vertical.childControlWidth = true;
            vertical.childControlHeight = true;
            vertical.childForceExpandWidth = true;
            vertical.childForceExpandHeight = false;
            root.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject highlight = CreateUiObject(
                "ChangedHighlight",
                typeof(CanvasGroup),
                typeof(Image),
                typeof(LayoutElement));
            highlight.transform.SetParent(root.transform, false);
            Stretch(highlight.GetComponent<RectTransform>());
            highlight.GetComponent<Image>().color = new Color32(222, 179, 76, 150);
            highlight.GetComponent<Image>().raycastTarget = false;
            highlight.GetComponent<CanvasGroup>().alpha = 0f;
            highlight.GetComponent<LayoutElement>().ignoreLayout = true;

            GameObject label = CreateText(
                "CategoryLabel",
                "CATEGORY",
                20f,
                TextAlignmentOptions.Left,
                MutedInk);
            label.transform.SetParent(root.transform, false);
            label.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

            GameObject state = CreateText(
                "StateText",
                "—",
                22f,
                TextAlignmentOptions.Left,
                Ink);
            state.transform.SetParent(root.transform, false);

            SerializedObject serializedView = new SerializedObject(root.GetComponent<NarrativeItemView>());
            serializedView.FindProperty("categoryLabel").objectReferenceValue = label.GetComponent<TextMeshProUGUI>();
            serializedView.FindProperty("stateText").objectReferenceValue = state.GetComponent<TextMeshProUGUI>();
            serializedView.FindProperty("animatedRoot").objectReferenceValue = rootRect;
            serializedView.FindProperty("highlightCanvasGroup").objectReferenceValue = highlight.GetComponent<CanvasGroup>();
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, NarrativeItemPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void UpdateNotebookWindowPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(NotebookWindowPath);
            try
            {
                Transform contentRoot = root.transform.Find("ContentRoot");
                if (contentRoot == null)
                {
                    Debug.LogError("[ProjectTruth] NotebookWindow is missing ContentRoot.");
                    return;
                }

                // Phase 12.5 owns the expanded Notebook hierarchy. Do not recreate the
                // original full-window scroll once its Narrative page is present.
                if (contentRoot.Find("NotebookPages") != null)
                {
                    return;
                }

                if (contentRoot.Find("NarrativeScroll") != null)
                {
                    return;
                }

                Transform placeholder = contentRoot.Find("ContentPlaceholder");
                if (placeholder != null)
                {
                    UnityEngine.Object.DestroyImmediate(placeholder.gameObject);
                }

                Image background = contentRoot.GetComponent<Image>();
                if (background == null)
                {
                    background = contentRoot.gameObject.AddComponent<Image>();
                }

                background.color = Paper;
                background.raycastTarget = true;

                GameObject scrollObject = CreateUiObject("NarrativeScroll", typeof(Image), typeof(ScrollRect));
                scrollObject.transform.SetParent(contentRoot, false);
                SetStretchInsets(scrollObject.GetComponent<RectTransform>(), 14f, 14f, 14f, 14f);
                scrollObject.GetComponent<Image>().color = new Color32(219, 214, 190, 255);

                GameObject viewport = CreateUiObject("Viewport", typeof(Image), typeof(Mask));
                viewport.transform.SetParent(scrollObject.transform, false);
                Stretch(viewport.GetComponent<RectTransform>());
                viewport.GetComponent<Image>().color = Color.white;
                viewport.GetComponent<Mask>().showMaskGraphic = false;

                GameObject content = CreateUiObject(
                    "NarrativeContent",
                    typeof(VerticalLayoutGroup),
                    typeof(ContentSizeFitter));
                content.transform.SetParent(viewport.transform, false);
                RectTransform contentRect = content.GetComponent<RectTransform>();
                contentRect.anchorMin = new Vector2(0f, 1f);
                contentRect.anchorMax = new Vector2(1f, 1f);
                contentRect.pivot = new Vector2(0.5f, 1f);
                contentRect.anchoredPosition = Vector2.zero;
                contentRect.sizeDelta = Vector2.zero;
                VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
                layout.padding = new RectOffset(10, 10, 10, 10);
                layout.spacing = 10f;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;
                content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                ScrollRect scroll = scrollObject.GetComponent<ScrollRect>();
                scroll.viewport = viewport.GetComponent<RectTransform>();
                scroll.content = contentRect;
                scroll.horizontal = false;
                scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 28f;

                PrefabUtility.SaveAsPrefabAsset(root, NotebookWindowPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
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
                    "[ProjectTruth] MainGame has unsaved changes, so Phase 9 scene wiring was skipped. " +
                    "Save it and run Tools/Project Truth/Build Missing Phase 9 Notebook.");
                return;
            }

            Transform mainGame = FindRoot(scene, "MainGame");
            Transform systems = mainGame == null ? null : mainGame.Find("Systems");
            Transform canvas = mainGame == null ? null : mainGame.Find("UI/Canvas");
            Transform desktopRoot = canvas == null ? null : canvas.Find("DesktopRoot");
            Transform windowRoot = canvas == null ? null : canvas.Find("WindowRoot");
            GameSession session = systems == null ? null : systems.GetComponentInChildren<GameSession>(true);
            DesktopAppIcon notebookIcon = desktopRoot == null
                ? null
                : desktopRoot.Find("NotebookIcon")?.GetComponent<DesktopAppIcon>();
            Transform notebookWindowTransform = windowRoot == null ? null : windowRoot.Find("NotebookWindow");
            AppWindow notebookWindow = notebookWindowTransform == null
                ? null
                : notebookWindowTransform.GetComponent<AppWindow>();
            Transform narrativeContent = notebookWindowTransform?.Find(
                "ContentRoot/NotebookPages/StatePage/NarrativeScroll/Viewport/NarrativeContent");
            if (narrativeContent == null)
            {
                narrativeContent = notebookWindowTransform?.Find(
                    "ContentRoot/NarrativeScroll/Viewport/NarrativeContent");
            }
            GameObject narrativeItemPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NarrativeItemPath);

            if (
                session == null ||
                notebookIcon == null ||
                notebookWindow == null ||
                narrativeContent == null ||
                narrativeItemPrefab == null)
            {
                Debug.LogError("[ProjectTruth] MainGame or NotebookWindow is missing a required Phase 9 reference.");
                CloseIfNeeded(scene, openedForSetup);
                return;
            }

            NotebookController controller = notebookIcon.GetComponent<NotebookController>();
            if (controller == null)
            {
                controller = notebookIcon.gameObject.AddComponent<NotebookController>();
            }

            SerializedObject serializedController = new SerializedObject(controller);
            serializedController.FindProperty("gameSession").objectReferenceValue = session;
            serializedController.FindProperty("notebookWindow").objectReferenceValue = notebookWindow;
            serializedController.FindProperty("narrativeContent").objectReferenceValue = narrativeContent;
            serializedController.FindProperty("narrativeItemPrefab").objectReferenceValue =
                narrativeItemPrefab.GetComponent<NarrativeItemView>();
            serializedController.FindProperty("neutralPlaceholder").stringValue = "—";
            serializedController.FindProperty("notificationBadge").objectReferenceValue = notebookIcon.NotificationBadge;
            serializedController.ApplyModifiedPropertiesWithoutUndo();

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
