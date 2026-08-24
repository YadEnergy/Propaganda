#if UNITY_EDITOR
using System;
using ProjectTruth.Applications.Browser;
using ProjectTruth.Applications.Mail;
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
    internal static class PhaseTenPointFiveBuilder
    {
        private const string TestRoot = "Assets/_Project/Data/Tests";
        private const string CampaignPath = TestRoot + "/Test_Campaign.asset";
        private const string ReportPath = TestRoot + "/Test_Report.asset";
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string PostCardPath = "Assets/_Project/Prefabs/Applications/PostCard.prefab";

        static PhaseTenPointFiveBuilder()
        {
            EditorApplication.delayCall += BuildMissingPhaseTenPointFive;
        }

        [MenuItem("Tools/Project Truth/Build Missing Phase 10.5 Mechanics")]
        public static void BuildMissingPhaseTenPointFive()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            CampaignDefinition campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignPath);
            ReportData report = AssetDatabase.LoadAssetAtPath<ReportData>(ReportPath);
            if (campaign == null || report == null)
            {
                Debug.LogWarning("[ProjectTruth] Phase 10.5 is waiting for the test Campaign and Report.");
                return;
            }

            ConditionDefinition police = EnsureCondition("Test_Condition_PoliceUsed", "Police Used");
            ConditionDefinition protest = EnsureCondition("Test_Condition_PeopleProtesting", "People Protesting");
            ConditionDefinition partisans = EnsureCondition("Test_Condition_Partisans", "Partisans");
            ConditionCombinationDefinition policeProtest = EnsureCombination(
                "Test_Combination_PoliceProtest",
                "Police Used + People Protesting",
                -5,
                0,
                "Police intervention has further inflamed public anger.",
                police,
                protest);
            ConditionCombinationDefinition policePartisans = EnsureCombination(
                "Test_Combination_PolicePartisans",
                "Police Used + Partisans",
                0,
                3,
                "Security forces report successful action against partisan elements.",
                police,
                partisans);
            ConditionCombinationDefinition protestPartisans = EnsureCombination(
                "Test_Combination_ProtestPartisans",
                "People Protesting + Partisans",
                0,
                -6,
                "Officials fear that civil unrest is creating opportunities for partisan activity.",
                protest,
                partisans);
            MailMessageData trustWarning = EnsureWarningMail(
                "Test_LowTrustWarning",
                "PUBLIC CONFIDENCE WARNING",
                "Public confidence in official communications has fallen to a dangerous level.\n\n" +
                "Correct this immediately. Further deterioration will have serious consequences.");
            MailMessageData loyaltyWarning = EnsureWarningMail(
                "Test_LowLoyaltyWarning",
                "MINISTRY LOYALTY WARNING",
                "Your standing with the Ministry has fallen to an unacceptable level.\n\n" +
                "Restore confidence in your work. Further disloyalty will not be tolerated.");

            ConfigureCampaign(
                campaign,
                trustWarning,
                loyaltyWarning,
                policeProtest,
                policePartisans,
                protestPartisans);
            ConfigureThreeChoiceReport(report, police, protest, partisans);
            UpdatePostCardPrefab();
            AssetDatabase.SaveAssets();
            WireMainGameScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectTruth] Phase 10.5 hidden Conditions, warnings, and failure presentation are present.");
        }

        private static ConditionDefinition EnsureCondition(string assetName, string designerName)
        {
            string path = $"{TestRoot}/{assetName}.asset";
            ConditionDefinition condition = AssetDatabase.LoadAssetAtPath<ConditionDefinition>(path);
            if (condition == null)
            {
                condition = ScriptableObject.CreateInstance<ConditionDefinition>();
                condition.name = assetName;
                AssetDatabase.CreateAsset(condition, path);
            }

            SerializedObject serialized = new SerializedObject(condition);
            serialized.FindProperty("designerName").stringValue = designerName;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(condition);
            return condition;
        }

        private static ConditionCombinationDefinition EnsureCombination(
            string assetName,
            string designerName,
            int trustDelta,
            int loyaltyDelta,
            string consequenceText,
            params ConditionDefinition[] conditions)
        {
            string path = $"{TestRoot}/{assetName}.asset";
            ConditionCombinationDefinition combination =
                AssetDatabase.LoadAssetAtPath<ConditionCombinationDefinition>(path);
            if (combination == null)
            {
                combination = ScriptableObject.CreateInstance<ConditionCombinationDefinition>();
                combination.name = assetName;
                AssetDatabase.CreateAsset(combination, path);
            }

            SerializedObject serialized = new SerializedObject(combination);
            serialized.FindProperty("designerName").stringValue = designerName;
            serialized.FindProperty("publicTrustDelta").intValue = trustDelta;
            serialized.FindProperty("ministryLoyaltyDelta").intValue = loyaltyDelta;
            serialized.FindProperty("consequenceText").stringValue = consequenceText;
            SerializedProperty required = serialized.FindProperty("requiredConditions");
            required.arraySize = conditions.Length;
            for (int index = 0; index < conditions.Length; index++)
            {
                required.GetArrayElementAtIndex(index).objectReferenceValue = conditions[index];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(combination);
            return combination;
        }

        private static MailMessageData EnsureWarningMail(
            string assetName,
            string subject,
            string body)
        {
            string path = $"{TestRoot}/{assetName}.asset";
            MailMessageData message = AssetDatabase.LoadAssetAtPath<MailMessageData>(path);
            if (message == null)
            {
                message = ScriptableObject.CreateInstance<MailMessageData>();
                message.name = assetName;
                AssetDatabase.CreateAsset(message, path);
            }

            SerializedObject serialized = new SerializedObject(message);
            serialized.FindProperty("messageType").enumValueIndex = (int)MailMessageType.Warning;
            serialized.FindProperty("sender").stringValue = "Office of Internal Oversight";
            serialized.FindProperty("subject").stringValue = subject;
            serialized.FindProperty("body").stringValue = body;
            serialized.FindProperty("keepInArchive").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(message);
            return message;
        }

        private static void ConfigureCampaign(
            CampaignDefinition campaign,
            MailMessageData trustWarning,
            MailMessageData loyaltyWarning,
            params ConditionCombinationDefinition[] combinations)
        {
            SerializedObject serialized = new SerializedObject(campaign);
            serialized.FindProperty("lowPublicTrustWarning").objectReferenceValue = trustWarning;
            serialized.FindProperty("lowMinistryLoyaltyWarning").objectReferenceValue = loyaltyWarning;
            SerializedProperty ordered = serialized.FindProperty("conditionCombinations");
            ordered.arraySize = combinations.Length;
            for (int index = 0; index < combinations.Length; index++)
            {
                ordered.GetArrayElementAtIndex(index).objectReferenceValue = combinations[index];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(campaign);
        }

        private static void ConfigureThreeChoiceReport(
            ReportData report,
            ConditionDefinition police,
            ConditionDefinition protest,
            ConditionDefinition partisans)
        {
            SerializedObject serialized = new SerializedObject(report);
            SerializedProperty sections = serialized.FindProperty("sections");
            if (sections.arraySize < 3)
            {
                Debug.LogError("[ProjectTruth] Test Report requires its existing three Sections for Phase 10.5.");
                return;
            }

            SerializedProperty headlineChoices = sections.GetArrayElementAtIndex(0).FindPropertyRelative("choices");
            EnsureThreeChoices(headlineChoices);
            ConfigureChoice(
                headlineChoices.GetArrayElementAtIndex(2),
                "Emphasize public demonstrations",
                "May increase public concern.",
                "Public Demonstrations Continue Amid Service Recovery",
                0,
                0,
                protest);
            SetHiddenConditions(headlineChoices.GetArrayElementAtIndex(0), police);
            SetHiddenConditions(headlineChoices.GetArrayElementAtIndex(1));

            SerializedProperty framingChoices = sections.GetArrayElementAtIndex(1).FindPropertyRelative("choices");
            EnsureThreeChoices(framingChoices);
            ConfigureChoice(
                framingChoices.GetArrayElementAtIndex(2),
                "Highlight police deployment",
                "Emphasizes a forceful institutional response.",
                "Police units were deployed to secure public infrastructure.",
                0,
                0,
                police);
            SetHiddenConditions(framingChoices.GetArrayElementAtIndex(0), protest);
            SetHiddenConditions(framingChoices.GetArrayElementAtIndex(1));

            SerializedProperty toneChoices = sections.GetArrayElementAtIndex(2).FindPropertyRelative("choices");
            EnsureThreeChoices(toneChoices);
            ConfigureChoice(
                toneChoices.GetArrayElementAtIndex(2),
                "Acknowledge continuing unrest",
                "Signals that public disorder remains possible.",
                string.Empty,
                0,
                0,
                protest);
            SetHiddenConditions(toneChoices.GetArrayElementAtIndex(0), partisans);
            SetHiddenConditions(toneChoices.GetArrayElementAtIndex(1));

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(report);
        }

        private static void EnsureThreeChoices(SerializedProperty choices)
        {
            if (choices.arraySize < 3)
            {
                choices.arraySize = 3;
            }
        }

        private static void ConfigureChoice(
            SerializedProperty choice,
            string display,
            string hint,
            string publication,
            int trustDelta,
            int loyaltyDelta,
            params ConditionDefinition[] conditions)
        {
            choice.FindPropertyRelative("displayText").stringValue = display;
            choice.FindPropertyRelative("playerHint").stringValue = hint;
            choice.FindPropertyRelative("publicationText").stringValue = publication;
            choice.FindPropertyRelative("publicTrustDelta").intValue = trustDelta;
            choice.FindPropertyRelative("ministryLoyaltyDelta").intValue = loyaltyDelta;
            choice.FindPropertyRelative("narrativeEffects").arraySize = 0;
            SetHiddenConditions(choice, conditions);
        }

        private static void SetHiddenConditions(
            SerializedProperty choice,
            params ConditionDefinition[] conditions)
        {
            SerializedProperty hidden = choice.FindPropertyRelative("hiddenConditions");
            hidden.arraySize = conditions.Length;
            for (int index = 0; index < conditions.Length; index++)
            {
                hidden.GetArrayElementAtIndex(index).objectReferenceValue = conditions[index];
            }
        }

        private static void UpdatePostCardPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PostCardPath);
            try
            {
                PostCardView view = root.GetComponent<PostCardView>();
                Transform body = root.transform.Find("BodyText");
                Transform reactions = root.transform.Find("Reactions");
                if (view == null || body == null || reactions == null)
                {
                    Debug.LogError("[ProjectTruth] PostCard is missing its Phase 8 authored structure.");
                    return;
                }

                Transform existing = root.transform.Find("ConsequencesRoot");
                GameObject consequencesRoot;
                TMP_Text consequencesText;
                if (existing == null)
                {
                    consequencesRoot = CreateUiObject(
                        "ConsequencesRoot",
                        typeof(VerticalLayoutGroup),
                        typeof(ContentSizeFitter));
                    consequencesRoot.transform.SetParent(root.transform, false);
                    consequencesRoot.transform.SetSiblingIndex(reactions.GetSiblingIndex());
                    VerticalLayoutGroup layout = consequencesRoot.GetComponent<VerticalLayoutGroup>();
                    layout.spacing = 7f;
                    layout.childControlWidth = true;
                    layout.childControlHeight = true;
                    layout.childForceExpandWidth = true;
                    layout.childForceExpandHeight = false;
                    consequencesRoot.GetComponent<ContentSizeFitter>().verticalFit =
                        ContentSizeFitter.FitMode.PreferredSize;

                    GameObject heading = CreateText(
                        "Heading",
                        "CONSEQUENCES",
                        16f,
                        TextAlignmentOptions.Left,
                        new Color32(139, 53, 49, 255));
                    heading.transform.SetParent(consequencesRoot.transform, false);
                    heading.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

                    GameObject textObject = CreateText(
                        "ConsequencesText",
                        string.Empty,
                        18f,
                        TextAlignmentOptions.TopLeft,
                        new Color32(52, 57, 55, 255));
                    textObject.transform.SetParent(consequencesRoot.transform, false);
                    consequencesText = textObject.GetComponent<TextMeshProUGUI>();
                }
                else
                {
                    consequencesRoot = existing.gameObject;
                    consequencesText = existing.Find("ConsequencesText").GetComponent<TMP_Text>();
                }

                SerializedObject serialized = new SerializedObject(view);
                serialized.FindProperty("consequencesRoot").objectReferenceValue = consequencesRoot;
                serialized.FindProperty("consequencesText").objectReferenceValue = consequencesText;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PostCardPath);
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
                    "[ProjectTruth] MainGame has unsaved changes, so Phase 10.5 scene wiring was skipped. " +
                    "Save it and run Tools/Project Truth/Build Missing Phase 10.5 Mechanics.");
                return;
            }

            Transform mainGame = FindRoot(scene, "MainGame");
            Transform canvas = mainGame == null ? null : mainGame.Find("UI/Canvas");
            Transform transitionRoot = canvas == null ? null : canvas.Find("TransitionRoot");
            Transform desktopRoot = canvas == null ? null : canvas.Find("DesktopRoot");
            Transform windowRoot = canvas == null ? null : canvas.Find("WindowRoot");
            Transform dayLabel = transitionRoot == null ? null : transitionRoot.Find("DayLabel");
            DayTransitionView transition = transitionRoot == null
                ? null
                : transitionRoot.GetComponent<DayTransitionView>();
            MailController mailController = desktopRoot == null
                ? null
                : desktopRoot.Find("MailIcon")?.GetComponent<MailController>();
            AppWindow mailWindow = windowRoot == null
                ? null
                : windowRoot.Find("MailWindow")?.GetComponent<AppWindow>();
            if (transition == null || dayLabel == null || mailController == null || mailWindow == null)
            {
                Debug.LogError("[ProjectTruth] MainGame is missing required Phase 10.5 references.");
                CloseIfNeeded(scene, openedForSetup);
                return;
            }

            Transform warningTransform = transitionRoot.Find("LowStatWarningLabel");
            GameObject warningObject;
            if (warningTransform == null)
            {
                warningObject = CreateText(
                    "LowStatWarningLabel",
                    string.Empty,
                    24f,
                    TextAlignmentOptions.Center,
                    new Color32(224, 68, 62, 255));
                warningObject.AddComponent<CanvasGroup>();
                warningObject.transform.SetParent(transitionRoot, false);
                RectTransform warningRect = warningObject.GetComponent<RectTransform>();
                warningRect.anchorMin = new Vector2(0.5f, 0.5f);
                warningRect.anchorMax = new Vector2(0.5f, 0.5f);
                warningRect.anchoredPosition = new Vector2(0f, -105f);
                warningRect.sizeDelta = new Vector2(1000f, 310f);
                warningObject.GetComponent<TMP_Text>().raycastTarget = false;
            }
            else
            {
                warningObject = warningTransform.gameObject;
            }

            RectTransform dayRect = dayLabel.GetComponent<RectTransform>();
            dayRect.anchoredPosition = new Vector2(dayRect.anchoredPosition.x, 115f);

            Transform failureTransform = transitionRoot.Find("FailureLabel");
            GameObject failureObject;
            if (failureTransform == null)
            {
                failureObject = CreateText(
                    "FailureLabel",
                    string.Empty,
                    42f,
                    TextAlignmentOptions.Center,
                    Color.white);
                failureObject.AddComponent<CanvasGroup>();
                failureObject.transform.SetParent(transitionRoot, false);
                RectTransform failureRect = failureObject.GetComponent<RectTransform>();
                failureRect.anchorMin = new Vector2(0.5f, 0.5f);
                failureRect.anchorMax = new Vector2(0.5f, 0.5f);
                failureRect.anchoredPosition = Vector2.zero;
                failureRect.sizeDelta = new Vector2(1100f, 520f);
                failureObject.GetComponent<TMP_Text>().raycastTarget = false;
                failureObject.SetActive(false);
            }
            else
            {
                failureObject = failureTransform.gameObject;
            }

            SerializedObject serializedTransition = new SerializedObject(transition);
            serializedTransition.FindProperty("warningLabelObject").objectReferenceValue = warningObject;
            serializedTransition.FindProperty("warningLabel").objectReferenceValue = warningObject.GetComponent<TMP_Text>();
            serializedTransition.FindProperty("warningLabelCanvasGroup").objectReferenceValue =
                warningObject.GetComponent<CanvasGroup>();
            serializedTransition.FindProperty("failureLabelObject").objectReferenceValue = failureObject;
            serializedTransition.FindProperty("failureLabel").objectReferenceValue = failureObject.GetComponent<TMP_Text>();
            serializedTransition.FindProperty("failureLabelCanvasGroup").objectReferenceValue =
                failureObject.GetComponent<CanvasGroup>();
            serializedTransition.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject serializedMail = new SerializedObject(mailController);
            serializedMail.FindProperty("mailWindow").objectReferenceValue = mailWindow;
            serializedMail.ApplyModifiedPropertiesWithoutUndo();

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
    }
}
#endif
