#if UNITY_EDITOR
using ProjectTruth.Core;
using ProjectTruth.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectTruth.Editor
{
    [InitializeOnLoad]
    internal static class PhaseThreeFoundationBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string TestDataRoot = "Assets/_Project/Data/Tests";
        private const string TestDayPath = TestDataRoot + "/Test_Day.asset";
        private const string TestDayTwoPath = TestDataRoot + "/Test_Day2.asset";
        private const string TestDirectivePath = TestDataRoot + "/Test_Directive.asset";
        private const string TestReportPath = TestDataRoot + "/Test_Report.asset";
        private const string ArmyNarrativePath = TestDataRoot + "/Test_ArmyStrength.asset";
        private const string StabilityNarrativePath = TestDataRoot + "/Test_GovernmentStability.asset";
        private const string TestCampaignPath = TestDataRoot + "/Test_Campaign.asset";

        static PhaseThreeFoundationBuilder()
        {
            EditorApplication.delayCall += CreateMissingPhaseThreeFoundation;
        }

        [MenuItem("Tools/Project Truth/Create Missing Phase 3 Foundation")]
        public static void CreateMissingPhaseThreeFoundation()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            DayDefinition firstDay = AssetDatabase.LoadAssetAtPath<DayDefinition>(TestDayPath);
            MailMessageData directive = AssetDatabase.LoadAssetAtPath<MailMessageData>(TestDirectivePath);
            ReportData report = AssetDatabase.LoadAssetAtPath<ReportData>(TestReportPath);
            NarrativeDefinition army = AssetDatabase.LoadAssetAtPath<NarrativeDefinition>(ArmyNarrativePath);
            NarrativeDefinition stability = AssetDatabase.LoadAssetAtPath<NarrativeDefinition>(StabilityNarrativePath);

            if (firstDay == null || directive == null || report == null || army == null || stability == null)
            {
                Debug.LogWarning(
                    "[ProjectTruth] Phase 3 test setup is waiting for the Phase 2 test assets.");
                return;
            }

            DayDefinition secondDay = LoadOrCreateSecondDay(directive, report);
            CampaignDefinition campaign = LoadOrCreateCampaign(firstDay, secondDay, army, stability);
            WireGameSession(campaign);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectTruth] Phase 3 campaign and MainGame session wiring are present.");
        }

        private static DayDefinition LoadOrCreateSecondDay(MailMessageData directive, ReportData report)
        {
            DayDefinition existing = AssetDatabase.LoadAssetAtPath<DayDefinition>(TestDayTwoPath);
            if (existing != null)
            {
                return existing;
            }

            DayDefinition day = ScriptableObject.CreateInstance<DayDefinition>();
            SerializedObject serializedDay = new SerializedObject(day);
            serializedDay.FindProperty("displayName").stringValue = "Test Day 2";
            serializedDay.FindProperty("directive").objectReferenceValue = directive;
            SerializedProperty reports = serializedDay.FindProperty("reports");
            reports.arraySize = 1;
            reports.GetArrayElementAtIndex(0).objectReferenceValue = report;
            serializedDay.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(day, TestDayTwoPath);
            return day;
        }

        private static CampaignDefinition LoadOrCreateCampaign(
            DayDefinition firstDay,
            DayDefinition secondDay,
            NarrativeDefinition army,
            NarrativeDefinition stability)
        {
            CampaignDefinition existing = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(TestCampaignPath);
            if (existing != null)
            {
                return existing;
            }

            CampaignDefinition campaign = ScriptableObject.CreateInstance<CampaignDefinition>();
            SerializedObject serializedCampaign = new SerializedObject(campaign);
            serializedCampaign.FindProperty("startingPublicTrust").intValue = 50;
            serializedCampaign.FindProperty("startingMinistryLoyalty").intValue = 50;

            SerializedProperty days = serializedCampaign.FindProperty("days");
            days.arraySize = 2;
            days.GetArrayElementAtIndex(0).objectReferenceValue = firstDay;
            days.GetArrayElementAtIndex(1).objectReferenceValue = secondDay;

            SerializedProperty narratives = serializedCampaign.FindProperty("narratives");
            narratives.arraySize = 2;
            narratives.GetArrayElementAtIndex(0).objectReferenceValue = army;
            narratives.GetArrayElementAtIndex(1).objectReferenceValue = stability;

            serializedCampaign.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(campaign, TestCampaignPath);
            return campaign;
        }

        private static void WireGameSession(CampaignDefinition campaign)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            Scene scene = SceneManager.GetSceneByPath(MainScenePath);
            bool openedForSetup = !scene.IsValid() || !scene.isLoaded;

            if (openedForSetup)
            {
                scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Additive);
            }
            else if (scene.isDirty)
            {
                Debug.LogWarning(
                    "[ProjectTruth] MainGame has unsaved changes, so automatic GameSession wiring was skipped. " +
                    "Save the scene and run Tools/Project Truth/Create Missing Phase 3 Foundation.");
                return;
            }

            Transform systems = FindSystemsRoot(scene);
            if (systems == null)
            {
                Debug.LogError("[ProjectTruth] MainGame does not contain the expected MainGame/Systems root.");
                if (openedForSetup)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }

                return;
            }

            GameSession session = systems.GetComponentInChildren<GameSession>(true);
            bool sceneChanged = false;
            if (session == null)
            {
                GameObject sessionObject = new GameObject("GameSession", typeof(GameSession));
                sessionObject.transform.SetParent(systems, false);
                session = sessionObject.GetComponent<GameSession>();
                sceneChanged = true;
            }

            SerializedObject serializedSession = new SerializedObject(session);
            SerializedProperty campaignProperty = serializedSession.FindProperty("campaign");
            if (campaignProperty.objectReferenceValue != campaign)
            {
                campaignProperty.objectReferenceValue = campaign;
                serializedSession.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(session);
                sceneChanged = true;
            }

            if (sceneChanged)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            if (openedForSetup)
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static Transform FindSystemsRoot(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name != "MainGame")
                {
                    continue;
                }

                Transform systems = root.transform.Find("Systems");
                if (systems != null)
                {
                    return systems;
                }
            }

            return null;
        }
    }
}
#endif
