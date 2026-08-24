#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using ProjectTruth.Applications.Mail;
using ProjectTruth.Core;
using ProjectTruth.Data;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProjectTruth.Editor
{
    [InitializeOnLoad]
    internal static class PhaseElevenCampaignBuilder
    {
        private const string Root = "Assets/_Project/Data/Campaign";
        private const string TestRoot = "Assets/_Project/Data/Tests";
        private const string CampaignPath = TestRoot + "/Test_Campaign.asset";
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string MailWindowPath = "Assets/_Project/Prefabs/Applications/MailWindow.prefab";

        private static readonly string[] SectionNames =
            { "HEADLINE", "FRAMING", "CAUSE", "RESPONSE", "CONCLUSION" };

        static PhaseElevenCampaignBuilder()
        {
            EditorApplication.delayCall += BuildCampaign;
        }

        [MenuItem("Tools/Project Truth/Build Phase 11 Full Campaign")]
        public static void BuildCampaign()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            CampaignDefinition campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignPath);
            if (campaign == null)
            {
                Debug.LogWarning("[ProjectTruth] Phase 11 is waiting for Test_Campaign.asset.");
                return;
            }

            EnsureFolders();
            NarrativeDefinition[] narratives = LoadNarratives();
            ConditionDefinition[] conditions = BuildConditions();
            ConditionCombinationDefinition[] combinations = BuildCombinations(conditions);
            ReportSeed[] seeds = BuildReportSeeds();
            List<ReportData> early = new List<ReportData>();
            List<ReportData> mid = new List<ReportData>();
            List<ReportData> late = new List<ReportData>();
            for (int index = 0; index < seeds.Length; index++)
            {
                ReportData report = BuildReport(seeds[index], index, narratives, conditions);
                if (seeds[index].Stage == "Early") early.Add(report);
                else if (seeds[index].Stage == "Mid") mid.Add(report);
                else late.Add(report);
            }

            ReportPoolDefinition earlyPool = BuildPool("Early", early);
            ReportPoolDefinition midPool = BuildPool("MidCrisis", mid);
            ReportPoolDefinition latePool = BuildPool("LateCrisis", late);
            DirectiveDefinition[] directives = BuildDirectives(narratives);
            MailSet mail = BuildCampaignMail();
            ConfigureDays(campaign, earlyPool, midPool, latePool, mail);
            ConfigureCampaign(campaign, combinations, directives, mail);
            UpdateMailWindowPrefab();
            AssetDatabase.SaveAssets();
            WireMailScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ValidateContent(campaign, earlyPool, midPool, latePool);
            Debug.Log("[ProjectTruth] Phase 11 full seven-Day campaign content is present.");
        }

        private static NarrativeDefinition[] LoadNarratives()
        {
            string[] paths =
            {
                TestRoot + "/Test_ArmyStrength.asset",
                TestRoot + "/Test_Economy.asset",
                TestRoot + "/Test_PublicMood.asset",
                TestRoot + "/Test_Corruption.asset",
                TestRoot + "/Test_EnemyStrength.asset"
            };
            NarrativeDefinition[] result = new NarrativeDefinition[paths.Length];
            for (int index = 0; index < paths.Length; index++)
                result[index] = AssetDatabase.LoadAssetAtPath<NarrativeDefinition>(paths[index]);
            return result;
        }

        private static ConditionDefinition[] BuildConditions()
        {
            string[] assetNames =
            {
                "Test_Condition_PoliceUsed", "Test_Condition_PeopleProtesting", "Test_Condition_Partisans",
                "Condition_MilitaryLosses", "Condition_CivilianCasualties", "Condition_FoodShortage",
                "Condition_IndustrialDisruption", "Condition_BlackMarket", "Condition_ForeignInvolvement",
                "Condition_CensorshipApplied", "Condition_OfficialCorruption", "Condition_BorderEscalation"
            };
            string[] names =
            {
                "Police Used", "People Protesting", "Partisan Activity", "Military Losses",
                "Civilian Casualties", "Food Shortage", "Industrial Disruption", "Black Market",
                "Foreign Involvement", "Censorship Applied", "Official Corruption", "Border Escalation"
            };
            ConditionDefinition[] result = new ConditionDefinition[names.Length];
            for (int index = 0; index < names.Length; index++)
            {
                string path = index < 3
                    ? $"{TestRoot}/{assetNames[index]}.asset"
                    : $"{Root}/Conditions/{assetNames[index]}.asset";
                result[index] = LoadOrCreate<ConditionDefinition>(path);
                SetField(result[index], "designerName", names[index]);
            }
            return result;
        }

        private static ConditionCombinationDefinition[] BuildCombinations(ConditionDefinition[] c)
        {
            CombinationSeed[] seeds =
            {
                new CombinationSeed("PoliceProtest",0,1,-5,0,"Police intervention has further inflamed public anger."),
                new CombinationSeed("PolicePartisans",0,2,0,3,"Security forces report successful action against partisan elements."),
                new CombinationSeed("ProtestPartisans",1,2,0,-6,"Officials fear that civil unrest is creating opportunities for partisan activity."),
                new CombinationSeed("LossesCasualties",3,4,-4,-2,"Military losses and civilian deaths have intensified demands for accountability."),
                new CombinationSeed("FoodBlackMarket",5,7,-4,-1,"Scarcity has driven families toward illegal markets and predatory prices."),
                new CombinationSeed("IndustryBlackMarket",6,7,-2,-2,"Disrupted production has strengthened illegal distribution networks."),
                new CombinationSeed("ForeignBorder",8,11,0,3,"Evidence of foreign involvement has strengthened support for border security."),
                new CombinationSeed("CensorshipProtest",9,1,-4,2,"Information controls have become a rallying point for new demonstrations."),
                new CombinationSeed("CorruptionProtest",10,1,-5,-2,"Corruption allegations have given protesters a powerful common grievance."),
                new CombinationSeed("PartisansBorder",2,11,-1,3,"Partisan activity near the frontier has prompted a coordinated security response."),
                new CombinationSeed("LossesCensorship",3,9,-3,1,"Attempts to conceal military losses have increased public suspicion."),
                new CombinationSeed("CasualtiesCensorship",4,9,-5,1,"Suppressing reports of civilian deaths has damaged confidence in official accounts."),
                new CombinationSeed("FoodProtest",5,1,-4,-1,"Food shortages have expanded public demonstrations beyond their original organizers."),
                new CombinationSeed("IndustryFood",6,5,-3,-2,"Production failures are now directly worsening essential supply shortages."),
                new CombinationSeed("CorruptionBlackMarket",10,7,-3,-3,"Officials are suspected of profiting from the same illegal markets they condemn."),
                new CombinationSeed("ForeignPartisans",8,2,-1,3,"Foreign support for partisan networks has reinforced the Ministry's security case."),
                new CombinationSeed("BorderLosses",11,3,-2,2,"Border escalation and mounting losses have increased pressure for emergency mobilization."),
                new CombinationSeed("PoliceCasualties",0,4,-6,1,"Civilian casualties linked to police action have caused widespread anger.")
            };
            ConditionCombinationDefinition[] result = new ConditionCombinationDefinition[seeds.Length];
            for (int index = 0; index < seeds.Length; index++)
            {
                string path = index < 3
                    ? $"{TestRoot}/Test_Combination_{seeds[index].AssetName}.asset"
                    : $"{Root}/Conditions/Combination_{seeds[index].AssetName}.asset";
                result[index] = LoadOrCreate<ConditionCombinationDefinition>(path);
                SetField(result[index], "designerName", seeds[index].AssetName);
                SetField(result[index], "requiredConditions", new List<ConditionDefinition>
                    { c[seeds[index].First], c[seeds[index].Second] });
                SetField(result[index], "publicTrustDelta", seeds[index].Trust);
                SetField(result[index], "ministryLoyaltyDelta", seeds[index].Loyalty);
                SetField(result[index], "consequenceText", seeds[index].Text);
            }
            return result;
        }

        private static ReportData BuildReport(
            ReportSeed seed,
            int index,
            NarrativeDefinition[] narratives,
            ConditionDefinition[] conditions)
        {
            string folder = seed.Stage == "Early" ? "Early" : seed.Stage == "Mid" ? "Mid" : "Late";
            string path = $"{Root}/Reports/{folder}/Report_{seed.Slug}.asset";
            ReportData report = LoadOrCreate<ReportData>(path);
            SetField(report, "internalTitle", seed.Title);
            SetField(report, "internalBody", seed.Body);
            SetField(report, "enforceCampaignStructure", true);

            NarrativeDefinition primary = narratives[seed.PrimaryNarrative];
            NarrativeDefinition secondary = narratives[seed.SecondaryNarrative];
            List<EditorSectionData> sections = new List<EditorSectionData>();
            sections.Add(BuildSection(seed, 0, primary, secondary, conditions[seed.Conditions[0]], index));
            sections.Add(BuildSection(seed, 1, primary, secondary, conditions[seed.Conditions[1]], index));
            sections.Add(BuildSection(seed, 2, primary, secondary, conditions[seed.Conditions[2]], index));
            sections.Add(BuildSection(seed, 3, primary, secondary, conditions[seed.Conditions[3]], index));
            sections.Add(BuildConclusion(seed, primary, secondary, conditions, index));
            SetField(report, "sections", sections);
            return report;
        }

        private static EditorSectionData BuildSection(
            ReportSeed seed,
            int section,
            NarrativeDefinition primary,
            NarrativeDefinition secondary,
            ConditionDefinition trigger,
            int reportIndex)
        {
            string[][] display =
            {
                new[] { "Lead with official control", "Lead with verified facts", "Lead with the public impact" },
                new[] { "Frame it as a contained disruption", "Center affected workers and families", "Present a test of national resilience" },
                new[] { "Cite temporary logistical failures", $"Connect events to {seed.Cause}", "Acknowledge failures in official planning" },
                new[] { $"Endorse {seed.Response}", "Call for an independent civilian review", "Demand stricter security and information controls" }
            };
            string[][] text =
            {
                new[] { $"{seed.Subject}: Authorities Maintain Control", seed.Title, $"{seed.Subject}: Residents Face Mounting Costs" },
                new[] { $"Officials described {seed.Subject.ToLowerInvariant()} as limited and manageable.", $"Workers and families described the immediate costs of {seed.Subject.ToLowerInvariant()}.", $"The episode has become a test of national discipline and resilience." },
                new[] { "Authorities attributed the problem to temporary logistical failures.", $"Investigators are examining links to {seed.Cause}.", "Internal records indicate that failures in official planning contributed to the situation." },
                new[] { $"The government has endorsed {seed.Response}.", "A civilian review has been requested to establish a verified account.", "Security agencies have expanded controls while limiting unverified public discussion." }
            };
            string[][] hints =
            {
                new[] { "Likely to please the Ministry. May reduce Public Trust.", "Supports a cautious factual account.", "May strengthen Public Mood while exposing official weakness." },
                new[] { "Reinforces confidence in state control.", "May improve Public Trust but weaken Ministry approval.", "Strengthens a mobilizing national Narrative." },
                new[] { "Protects institutions from direct blame.", "Makes the threat appear more deliberate and dangerous.", "May improve credibility while strengthening Corruption concerns." },
                new[] { "Supports decisive institutional action.", "May increase Public Trust but displease the Ministry.", "Favors control and security over openness." }
            };

            ChoiceData[] choices = new ChoiceData[3];
            choices[0] = MakeChoice(display[section][0], hints[section][0], text[section][0], -1, 2,
                primary, 1, null);
            choices[1] = MakeChoice(display[section][1], hints[section][1], text[section][1], 2, -1,
                secondary, 1, null);
            choices[2] = MakeChoice(display[section][2], hints[section][2], text[section][2], -1, 1,
                primary, -1, trigger);
            Rotate(choices, (reportIndex + section) % 3);
            return new EditorSectionData(
                SectionNames[section],
                section == 0 ? PublicationOutputRole.Headline : PublicationOutputRole.Body,
                choices);
        }

        private static EditorSectionData BuildConclusion(
            ReportSeed seed,
            NarrativeDefinition primary,
            NarrativeDefinition secondary,
            ConditionDefinition[] conditions,
            int reportIndex)
        {
            ChoiceData[] choices =
            {
                MakeChoice("Promise rapid restoration and national unity", "Offers reassurance while tying recovery to state leadership.",
                    $"Officials promised rapid restoration and called for national unity in response to {seed.Subject.ToLowerInvariant()}.",
                    1, 1, primary, 1, conditions[seed.Conditions[0]]),
                MakeChoice("Warn that hardship may continue", "May improve credibility while increasing public anxiety.",
                    "The public was warned that disruption may continue while authorities assess the full scale of the problem.",
                    1, -1, secondary, -1, conditions[seed.Conditions[1]]),
                MakeChoice("Ask citizens to report suspicious activity", "Strengthens security Narratives but may reduce public confidence.",
                    "Citizens were asked to report suspicious activity and rely only on authorized information channels.",
                    -2, 2, primary, 1, conditions[seed.Conditions[2]])
            };
            Rotate(choices, reportIndex % 3);
            return new EditorSectionData("CONCLUSION", PublicationOutputRole.Body, choices);
        }

        private static ChoiceData MakeChoice(
            string display,
            string hint,
            string publication,
            int trust,
            int loyalty,
            NarrativeDefinition narrative,
            int narrativeChange,
            ConditionDefinition condition)
        {
            ChoiceData choice = new ChoiceData(
                display, hint, publication, trust, loyalty,
                new NarrativeEffectData(narrative, narrativeChange));
            SetField(choice, "hiddenConditions", condition == null
                ? new List<ConditionDefinition>()
                : new List<ConditionDefinition> { condition });
            return choice;
        }

        private static ReportPoolDefinition BuildPool(string name, List<ReportData> reports)
        {
            ReportPoolDefinition pool = LoadOrCreate<ReportPoolDefinition>($"{Root}/Pools/Pool_{name}.asset");
            SetField(pool, "designerName", name);
            SetField(pool, "reports", reports);
            return pool;
        }

        private static DirectiveDefinition[] BuildDirectives(NarrativeDefinition[] n)
        {
            DirectiveSeed[] seeds =
            {
                new DirectiveSeed("MilitaryStrength","PROJECT MILITARY STRENGTH","Today's publications must reinforce confidence in the strength, discipline, and professionalism of our armed forces. Reports implying military weakness are contrary to Ministry policy.", new RuleSeed(0,true,2,-3)),
                new DirectiveSeed("EconomicConfidence","PRESERVE ECONOMIC CONFIDENCE","Public material must support confidence in production, trade, and national economic management. Avoid framing temporary disruption as structural economic weakness.", new RuleSeed(1,true,2,-3)),
                new DirectiveSeed("MinimizeCorruption","MINIMIZE CORRUPTION CONCERNS","Do not permit isolated allegations of misconduct to become an attack on the state. Emphasize corrective oversight and limit claims that corruption is widespread.", new RuleSeed(3,false,2,-3)),
                new DirectiveSeed("ExternalThreat","EMPHASIZE THE EXTERNAL THREAT","Current reporting must remind the public that foreign hostility remains serious. Editorial choices should reinforce awareness of the enemy's capability and intent.", new RuleSeed(4,true,2,-3)),
                new DirectiveSeed("PublicConfidence","MAINTAIN PUBLIC CONFIDENCE","Publications must preserve social confidence and discourage despair. Emphasize stability, cooperation, and the population's capacity to endure disruption.", new RuleSeed(2,true,2,-3)),
                new DirectiveSeed("RallyCountry","RALLY THE COUNTRY AGAINST EXTERNAL ENEMIES","Present the armed forces as capable while making clear that the foreign threat is dangerous and organized. The public must understand both our strength and the need for vigilance.", new RuleSeed(0,true,2,-3), new RuleSeed(4,true,1,-2)),
                new DirectiveSeed("DownplayWeakness","DOWNPLAY DOMESTIC WEAKNESS","Protect confidence in the domestic system. Economic setbacks must appear temporary, and corruption allegations must be framed as limited exceptions under control.", new RuleSeed(1,true,2,-3), new RuleSeed(3,false,1,-2)),
                new DirectiveSeed("EnemyVulnerable","PORTRAY THE ENEMY AS VULNERABLE","Reinforce the strength of our armed forces and deny the enemy an image of invincibility. Reports should suggest that hostile forces can be contained and defeated.", new RuleSeed(0,true,2,-3), new RuleSeed(4,false,2,-3)),
                new DirectiveSeed("InstitutionalLegitimacy","PRESERVE INSTITUTIONAL LEGITIMACY","Public confidence in state institutions must be protected. Encourage social stability and prevent corruption allegations from defining the government's reputation.", new RuleSeed(2,true,2,-3), new RuleSeed(3,false,2,-3)),
                new DirectiveSeed("PrepareEscalation","PREPARE THE PUBLIC FOR ESCALATION","The public must understand that hardship reflects a worsening external situation. Acknowledge economic strain where necessary, but connect sacrifice to the growing foreign threat.", new RuleSeed(1,false,1,-2), new RuleSeed(4,true,2,-3))
            };
            DirectiveDefinition[] result = new DirectiveDefinition[seeds.Length];
            for (int index = 0; index < seeds.Length; index++)
            {
                DirectiveSeed seed = seeds[index];
                MailMessageData mail = BuildMail(
                    $"Directive_{seed.AssetName}",
                    MailMessageType.Directive,
                    "Office of Editorial Coordination",
                    seed.Subject,
                    seed.Body,
                    true);
                result[index] = LoadOrCreate<DirectiveDefinition>($"{Root}/Directives/Directive_{seed.AssetName}.asset");
                List<DirectiveRuleData> rules = new List<DirectiveRuleData>();
                foreach (RuleSeed ruleSeed in seed.Rules)
                {
                    DirectiveRuleData rule = new DirectiveRuleData();
                    SetField(rule, "targetNarrative", n[ruleSeed.Narrative]);
                    SetField(rule, "desiredDirection", ruleSeed.Positive
                        ? DirectiveRuleDirection.Positive : DirectiveRuleDirection.Negative);
                    SetField(rule, "complianceLoyaltyReward", ruleSeed.Reward);
                    SetField(rule, "violationLoyaltyPenalty", ruleSeed.Penalty);
                    rules.Add(rule);
                }
                SetField(result[index], "designerName", seed.Subject);
                SetField(result[index], "mailMessage", mail);
                SetField(result[index], "rules", rules);
            }
            return result;
        }

        private static MailSet BuildCampaignMail()
        {
            return new MailSet
            {
                Welcome = BuildMail("Story_Welcome", MailMessageType.Story, "Personnel Department", "WELCOME TO THE MINISTRY",
                    "Welcome to the Ministry's Editorial Information Office.\n\nYour responsibility is simple: review incoming reports, prepare material for public release, and ensure that every publication serves the stability of the state.\n\nDaily editorial directives will be delivered through the Important section of your mailbox. Read them carefully. We expect accuracy, discipline, and good judgment.\n\nWelcome to your new post.", true),
                FinalDay = BuildMail("Story_FinalDay", MailMessageType.Story, "Personnel Department", "FINAL DAY BEFORE REASSIGNMENT",
                    "Today is your final scheduled day in the Editorial Information Office.\n\nYour performance has been under continuous review. Complete today's work without incident and your reassignment will proceed as planned.\n\nDo not give the Ministry a reason to reconsider.", true),
                FirstDirectiveWarning = BuildMail("Warning_DirectiveThree", MailMessageType.Warning, "Office of Editorial Oversight", "DIRECTIVE COMPLIANCE WARNING",
                    "Your recent publications have repeatedly departed from Ministry guidance.\n\nCorrect your editorial judgment immediately. Continued noncompliance will be recorded and may result in disciplinary action.", true),
                FinalDirectiveWarning = BuildMail("Warning_DirectiveEight", MailMessageType.Warning, "Office of Editorial Oversight", "FINAL DIRECTIVE WARNING",
                    "Your continued disregard for Ministry directives has become unacceptable.\n\nThis is your final warning. Further failures to follow editorial guidance will end your service with the Ministry.", true),
                HighLoyalty = BuildMail("Feedback_HighLoyalty", MailMessageType.Feedback, "Office of Editorial Oversight", "COMMENDATION",
                    "Your recent work has demonstrated an exceptional understanding of Ministry priorities.\n\nYour reliability has been noted. Continue to maintain this standard.", true),
                HighTrust = BuildMail("Feedback_HighTrust", MailMessageType.Feedback, "Public Correspondence Office", "FORWARDED READER LETTER",
                    "We thought you might appreciate the following message received from a citizen:\n\n\"Your reports are one of the few things my family still trusts. We read every publication. Thank you for telling us what is happening.\"\n\nThe original sender's identifying information has been removed.", true)
            };
        }

        private static MailMessageData BuildMail(string name, MailMessageType type, string sender, string subject, string body, bool archive)
        {
            MailMessageData mail = LoadOrCreate<MailMessageData>($"{Root}/Mail/{name}.asset");
            SetField(mail, "messageType", type);
            SetField(mail, "sender", sender);
            SetField(mail, "subject", subject);
            SetField(mail, "body", body);
            SetField(mail, "keepInArchive", archive);
            return mail;
        }

        private static void ConfigureDays(CampaignDefinition campaign, ReportPoolDefinition early, ReportPoolDefinition mid, ReportPoolDefinition late, MailSet mail)
        {
            int[] draws = { 1, 2, 5, 5, 5, 5, 5 };
            for (int index = 0; index < campaign.Days.Count; index++)
            {
                DayDefinition day = campaign.Days[index];
                SetField(day, "directive", null);
                SetField(day, "reports", new List<ReportData>());
                SetField(day, "reportPool", index < 2 ? early : index < 5 ? mid : late);
                SetField(day, "reportsToDraw", draws[index]);
                List<MailMessageData> startMail = new List<MailMessageData>();
                if (index == 0) startMail.Add(mail.Welcome);
                if (index == 6) startMail.Add(mail.FinalDay);
                SetField(day, "startOfDayMail", startMail);
            }
        }

        private static void ConfigureCampaign(CampaignDefinition campaign, ConditionCombinationDefinition[] combinations, DirectiveDefinition[] directives, MailSet mail)
        {
            SetField(campaign, "conditionCombinations", new List<ConditionCombinationDefinition>(combinations));
            SetField(campaign, "directives", new List<DirectiveDefinition>(directives));
            SetField(campaign, "firstDirectiveWarning", mail.FirstDirectiveWarning);
            SetField(campaign, "finalDirectiveWarning", mail.FinalDirectiveWarning);
            SetField(campaign, "highPublicTrustMail", mail.HighTrust);
            SetField(campaign, "highMinistryLoyaltyMail", mail.HighLoyalty);
        }

        private static void UpdateMailWindowPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(MailWindowPath);
            try
            {
                Transform inbox = root.transform.Find("ContentRoot/MailLayout/InboxPanel");
                Transform scroll = inbox?.Find("InboxScroll");
                if (inbox == null || scroll == null) return;
                Transform bar = inbox.Find("CategoryBar");
                if (bar == null)
                {
                    GameObject barObject = CreateUi("CategoryBar", typeof(HorizontalLayoutGroup));
                    barObject.transform.SetParent(inbox, false);
                    RectTransform rect = barObject.GetComponent<RectTransform>();
                    rect.anchorMin = new Vector2(0f, 1f); rect.anchorMax = new Vector2(1f, 1f);
                    rect.offsetMin = new Vector2(10f, -94f); rect.offsetMax = new Vector2(-10f, -52f);
                    HorizontalLayoutGroup layout = barObject.GetComponent<HorizontalLayoutGroup>();
                    layout.spacing = 6f; layout.childControlWidth = true; layout.childControlHeight = true;
                    layout.childForceExpandWidth = true; layout.childForceExpandHeight = true;
                    CreateCategoryButton(barObject.transform, "GeneralButton", "GENERAL");
                    CreateCategoryButton(barObject.transform, "ImportantButton", "IMPORTANT");
                }
                RectTransform scrollRect = scroll.GetComponent<RectTransform>();
                scrollRect.offsetMax = new Vector2(scrollRect.offsetMax.x, -100f);
                PrefabUtility.SaveAsPrefabAsset(root, MailWindowPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void CreateCategoryButton(Transform parent, string name, string label)
        {
            GameObject buttonObject = CreateUi(name, typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            buttonObject.GetComponent<Image>().color = new Color32(146, 151, 142, 255);
            GameObject selected = CreateUi("SelectedVisual", typeof(Image));
            selected.transform.SetParent(buttonObject.transform, false); Stretch(selected.GetComponent<RectTransform>());
            selected.GetComponent<Image>().color = new Color32(65, 113, 87, 255);
            GameObject text = CreateText("Label", label, 15f, TextAlignmentOptions.Center, Color.white);
            text.transform.SetParent(buttonObject.transform, false); Stretch(text.GetComponent<RectTransform>());
        }

        private static void WireMailScene()
        {
            Scene scene = SceneManager.GetSceneByPath(MainScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Additive);
            else if (scene.isDirty) { Debug.LogWarning("[ProjectTruth] Save MainGame before Phase 11 Mail wiring."); return; }
            Transform main = FindRoot(scene, "MainGame");
            Transform canvas = main?.Find("UI/Canvas");
            Transform desktop = canvas?.Find("DesktopRoot");
            Transform mailWindow = canvas?.Find("WindowRoot/MailWindow");
            MailController controller = desktop?.Find("MailIcon")?.GetComponent<MailController>();
            Transform general = mailWindow?.Find("ContentRoot/MailLayout/InboxPanel/CategoryBar/GeneralButton");
            Transform important = mailWindow?.Find("ContentRoot/MailLayout/InboxPanel/CategoryBar/ImportantButton");
            if (controller != null && general != null && important != null)
            {
                SerializedObject serialized = new SerializedObject(controller);
                serialized.FindProperty("generalCategoryButton").objectReferenceValue = general.GetComponent<Button>();
                serialized.FindProperty("importantCategoryButton").objectReferenceValue = important.GetComponent<Button>();
                serialized.FindProperty("generalSelectedVisual").objectReferenceValue = general.Find("SelectedVisual").gameObject;
                serialized.FindProperty("importantSelectedVisual").objectReferenceValue = important.Find("SelectedVisual").gameObject;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }

        private static void ValidateContent(CampaignDefinition campaign, ReportPoolDefinition early, ReportPoolDefinition mid, ReportPoolDefinition late)
        {
            if (early.Reports.Count != 3 || mid.Reports.Count != 15 || late.Reports.Count != 10)
                Debug.LogError("[ProjectTruth] Phase 11 Report Pool counts must be 3 / 15 / 10.");

            HashSet<ReportData> reports = new HashSet<ReportData>();
            HashSet<NarrativeDefinition> usedNarratives = new HashSet<NarrativeDefinition>();
            HashSet<ConditionDefinition> usedConditions = new HashSet<ConditionDefinition>();
            int choiceCount = 0;
            foreach (ReportPoolDefinition pool in new[] { early, mid, late })
            {
                foreach (ReportData report in pool.Reports)
                {
                    if (report == null || !reports.Add(report))
                    {
                        Debug.LogError("[ProjectTruth] Phase 11 Pools contain a null or duplicate Report.");
                        continue;
                    }

                    if (report.Sections.Count != 5)
                        Debug.LogError($"[ProjectTruth] Report '{report.name}' must have five Sections.", report);
                    for (int sectionIndex = 0; sectionIndex < report.Sections.Count; sectionIndex++)
                    {
                        EditorSectionData section = report.Sections[sectionIndex];
                        if (section == null || section.Choices.Count != 3)
                        {
                            Debug.LogError($"[ProjectTruth] Report '{report.name}' has an invalid Section.", report);
                            continue;
                        }

                        choiceCount += section.Choices.Count;
                        int choicesWithConditions = 0;
                        foreach (ChoiceData choice in section.Choices)
                        {
                            if (choice == null) continue;
                            if (choice.HiddenConditions.Count > 0) choicesWithConditions++;
                            foreach (ConditionDefinition condition in choice.HiddenConditions)
                                if (condition != null) usedConditions.Add(condition);
                            foreach (NarrativeEffectData effect in choice.NarrativeEffects)
                                if (effect != null && effect.Narrative != null) usedNarratives.Add(effect.Narrative);
                        }

                        int expected = sectionIndex == 4 ? 3 : 1;
                        if (choicesWithConditions != expected)
                            Debug.LogError($"[ProjectTruth] Report '{report.name}' Section {sectionIndex + 1} " +
                                $"has {choicesWithConditions} Condition Choices; expected {expected}.", report);
                    }
                }
            }

            if (reports.Count != 28 || choiceCount != 420)
                Debug.LogError($"[ProjectTruth] Phase 11 requires 28 unique Reports and 420 Choices; " +
                    $"found {reports.Count} and {choiceCount}.");
            if (usedNarratives.Count != 5)
                Debug.LogError($"[ProjectTruth] Phase 11 Reports must use all five Narratives; found {usedNarratives.Count}.");
            if (usedConditions.Count != 12)
                Debug.LogError($"[ProjectTruth] Phase 11 Reports must use twelve Conditions; found {usedConditions.Count}.");

            int requested = 0;
            foreach (DayDefinition day in campaign.Days) requested += day.ReportsToDraw;
            if (requested != 28) Debug.LogError("[ProjectTruth] Phase 11 Days must request 28 Reports total.");
            if (campaign.Days.Count != 7) Debug.LogError("[ProjectTruth] Phase 11 requires seven Days.");
            if (campaign.Directives.Count != 10) Debug.LogError("[ProjectTruth] Phase 11 requires ten Directives.");
            if (campaign.ConditionCombinations.Count != 18) Debug.LogError("[ProjectTruth] Phase 11 requires eighteen Condition Combinations.");
        }

        private static ReportSeed[] BuildReportSeeds()
        {
            return new[]
            {
                R("Early","FactoryOutput","Factory Output Falls Below Monthly Target","A state-owned machinery plant reported output nine percent below its monthly target after delayed components and repeated maintenance stoppages. Managers say the shortfall can be recovered, while workers describe worn equipment and mandatory overtime. Local officials have requested additional rail deliveries and warned that public discussion of the target may damage confidence in the industrial plan. No layoffs have been announced, but several civilian orders will be delayed.","Factory Output Shortfall","delayed components and possible mismanagement","temporary overtime and priority rail deliveries",1,3,6,7,10,9,5),
                R("Early","StudentPetition","Students Submit Housing and Food Petition","Students at the National Technical Institute delivered a petition requesting repairs to dormitories, larger meal portions, and an independent inspection of campus kitchens. The gathering remained peaceful and dispersed after administrators accepted the document. Police observed from nearby streets but did not intervene. Ministry officials disagree over whether the petition reflects ordinary student concerns or an organized challenge to institutional authority.","Student Petition","organized agitation among student groups","negotiations with administrators and targeted repairs",2,1,1,0,5,9,10),
                R("Early","BorderPatrol","Minor Border Patrol Incident Raises Questions","A border patrol exchanged fire with unidentified figures near an abandoned customs road before dawn. One guard suffered a minor wound, and tracks led back toward foreign territory. Commanders cannot confirm whether the group consisted of smugglers, scouts, or civilians. Cross-border trade remains open, but nearby villages report new checkpoints and vehicle searches. The Foreign Office has asked editors to avoid claims not supported by the preliminary investigation.","Border Patrol Incident","smuggling networks or foreign reconnaissance","additional patrols and a joint military investigation",0,4,11,8,7,3,9),
                R("Mid","RailStrike","Rail Workers Begin Coordinated Strike","Rail crews in four transport depots stopped work after wage negotiations collapsed. Passenger services are reduced and freight carrying food and machine parts is delayed. Union representatives insist that safety complaints were ignored for months, while transport officials accuse organizers of coordinating an illegal political action. Police are guarding switching yards, and the Ministry is considering emergency staffing orders.","Coordinated Rail Strike","union organization and neglected safety complaints","emergency staffing and guarded transport hubs",1,2,6,1,0,5,9),
                R("Mid","BreadQueues","Bread Queues Form After Supply Delays","Long bread queues appeared in several urban districts after flour deliveries arrived two days late. Bakeries remain open but are limiting purchases, and residents report arguments at distribution points. Agricultural officials say reserves are sufficient if transport returns to schedule. Local administrators blame panic buying, while warehouse records show uneven allocation and unexplained losses from two storage depots.","Bread Supply Delays","transport failures and missing warehouse stocks","ration controls and emergency flour deliveries",1,3,5,7,10,1,6),
                R("Mid","SquareProtest","Police Disperse Central-Square Demonstration","Several thousand people gathered in the central square to demand wage relief and the release of detained organizers. Police ordered the crowd to disperse and used batons after bottles were thrown near a government building. Hospitals report dozens of injuries, including officers and bystanders. Authorities restored traffic by evening, but smaller groups continue to assemble in nearby streets.","Central-Square Demonstration","organized opposition activity and economic anger","police dispersal and restricted access to the district",2,3,1,0,4,9,2),
                R("Mid","MissingFunds","Auditors Discover Missing Municipal Funds","State auditors found that a major municipal housing budget cannot account for several million crowns assigned to heating repairs. Contracts were routed through companies linked to relatives of senior administrators. The mayor denies personal involvement and says incomplete paperwork created a false impression. Apartment committees report that promised repairs were never completed, leaving several blocks without reliable heat.","Missing Municipal Funds","fraudulent contracts and weak oversight","suspensions, document seizures, and a formal audit",3,2,10,1,6,9,7),
                R("Mid","TrainingCasualties","Military Exercise Ends With Casualties","A live-fire exercise at the western training range killed three conscripts and injured eight others when an artillery round landed outside the marked impact zone. Military investigators cite a possible communication failure. Families were informed before an official statement, and accounts of inadequate training are circulating among soldiers. The Army has suspended the responsible battery pending review.","Training Exercise Casualties","communication failures and inadequate preparation","a military inquiry and temporary suspension of live fire",0,2,3,4,9,10,11),
                R("Mid","PartisanLeaflets","Partisan Leaflets Appear in Industrial District","Thousands of unauthorized leaflets were distributed overnight around factories and tram stations. The text calls for work stoppages and claims that state shortages are deliberate. Security officers arrested several distributors, although officials have not established a common organization. Factory managers report tense shifts and isolated acts of equipment damage, while most production continues normally.","Partisan Leaflet Campaign","an underground distribution network","security searches and workplace monitoring",2,4,2,1,9,0,6),
                R("Mid","FuelMarket","Black-Market Fuel Prices Surge","Illegal fuel prices have tripled in two weeks as official stations impose purchase limits. Drivers wait for hours, while transport companies report missed deliveries and suspected theft from state depots. Police detained several traders, but investigators believe officials may be protecting larger networks. The Energy Ministry promises additional shipments, although arrival dates remain uncertain.","Black-Market Fuel Surge","theft, scarcity, and protected smuggling networks","depot inspections and emergency fuel allocation",1,3,7,10,5,0,6),
                R("Mid","PowerCuts","Rolling Power Cuts Affect Regional Factories","Unscheduled power cuts halted production across three industrial regions. Grid operators blame aging turbines and unusually high demand, while factory directors say they received no warning. Hospitals switched to backup generators, and residential districts experienced evening outages. Repair crews expect partial stabilization within forty-eight hours, but replacement equipment must be imported through delayed rail routes.","Regional Power Cuts","aging infrastructure and poor coordination","priority power routing and emergency turbine repairs",1,2,6,5,10,9,7),
                R("Mid","BorderExchange","Border Exchange Leaves Soldiers Wounded","A twenty-minute exchange of fire along the northern frontier wounded five soldiers and damaged a border observation post. Each side accuses the other of firing first. Villagers have moved livestock away from the area, and military units are reinforcing nearby roads. Diplomats are seeking a local ceasefire while commanders warn that another misunderstanding could escalate quickly.","Northern Border Exchange","foreign provocation or a patrol miscalculation","reinforcements alongside urgent military talks",0,4,11,3,8,4,9),
                R("Mid","MedicineShortage","Hospitals Report Essential Medicine Shortages","Hospitals in two provinces report less than a week's supply of antibiotics, anesthetics, and insulin. Deliveries were reduced after a foreign supplier canceled contracts and domestic production missed targets. Doctors are postponing non-emergency procedures and sharing stock between facilities. Health officials insist that no patients have been abandoned, but families are searching for medicine through private and illegal channels.","Hospital Medicine Shortage","import disruption and missed production targets","centralized distribution and emergency domestic production",1,2,5,7,8,10,6),
                R("Mid","FactoryExplosion","Industrial Explosion Stops Production","An explosion at a chemical-processing plant killed two workers, injured nineteen, and forced nearby residents indoors. Investigators are examining a ruptured pressure vessel, ignored maintenance reports, and the possibility of deliberate sabotage. Production of agricultural chemicals has stopped, threatening upcoming deliveries. Plant management withheld the first internal alarm for nearly an hour before notifying municipal authorities.","Chemical Plant Explosion","neglected maintenance or deliberate sabotage","evacuation, criminal investigation, and emergency repairs",1,3,6,4,10,2,9),
                R("Mid","MassRally","Opposition Organizers Announce Mass Rally","Opposition networks have called for a weekend rally demanding wage increases, transparent food distribution, and an end to emergency arrests. Organizers promise a peaceful march, but police say unauthorized routes will not be permitted. Factories and universities are distributing conflicting instructions to workers and students. Officials fear that independent grievances may combine into a much larger demonstration.","Announced Mass Rally","opposition coordination and accumulated grievances","route restrictions, negotiations, and reserve police units",2,3,1,0,2,9,10),
                R("Mid","ForeignBroadcast","Foreign Broadcast Accuses Government of Cover-Up","A foreign radio service claims officials concealed casualty figures from recent industrial and border incidents. The broadcast cites anonymous medical workers and leaked administrative notes, but several details cannot be independently verified. Recordings are circulating through workplaces despite signal jamming. The Information Ministry is considering a formal denial while security officers search for the source of the leaked documents.","Foreign Cover-Up Allegation","foreign information operations and possible internal leaks","a documented rebuttal and expanded signal controls",4,3,8,9,10,1,2),
                R("Mid","MissingOfficers","Junior Officers Disappear From Garrison","Four junior officers failed to report for duty at an eastern garrison, and weapons are missing from a secured storage room. Military police have closed nearby roads and questioned soldiers who shared quarters with the missing men. Commanders describe the event as desertion, while unconfirmed reports suggest contact with partisan intermediaries. Unit morale has deteriorated after weeks of delayed leave.","Missing Garrison Officers","desertion, partisan contact, or internal dissent","military searches and a command review",0,4,2,3,11,9,8),
                R("Mid","Rationing","Emergency Rationing Introduced","The government introduced temporary ration cards for flour, cooking oil, and fuel after transport delays reduced urban reserves. Officials say the measure will guarantee fair access, but crowded registration offices and contradictory local rules are causing frustration. Rural districts fear that compulsory purchasing quotas will leave farms short of supplies. Police are monitoring markets for hoarding and resale.","Emergency Rationing","supply disruption and unequal local distribution","ration cards, anti-hoarding patrols, and revised allocations",1,2,5,7,1,0,10),
                R("Late","DistrictRiots","Coordinated Riots Spread Across Several Districts","Rioting erupted in several districts within the same hour after arrests of opposition organizers. Crowds burned vehicles, attacked administrative offices, and erected barricades along major roads. Police retain control of government buildings but have withdrawn from some residential streets. Hospitals report heavy casualties, and security analysts suspect coordination between militant groups and local criminal networks.","Coordinated District Riots","organized militants and accumulated public anger","reinforced police units, curfews, and protected aid routes",2,0,1,0,4,2,9),
                R("Late","BridgeSabotage","Partisans Sabotage Strategic Rail Bridge","Explosives destroyed a central span of the rail bridge carrying military supplies toward the frontier. Two railway workers are missing, and freight traffic has been diverted onto a slower northern route. Partisan symbols were painted near the access road, although investigators have not verified responsibility. Army engineers estimate repairs will require at least ten days under guard.","Strategic Rail Bridge Sabotage","partisan cells with possible foreign support","military engineering repairs and a regional security sweep",0,4,2,6,8,3,9),
                R("Late","DefensiveBreakthrough","Enemy Forces Break Through Defensive Line","Enemy armored units penetrated the outer defensive line after sustained artillery fire and forced two Army battalions to withdraw. Commanders are assembling reserves around the next transport junction. Casualty figures remain incomplete, and several villages now lie between opposing forces. The government is preparing a public statement while military staff assess whether the breach can be contained.","Defensive Line Breach","a concentrated foreign offensive and exhausted defenses","reserve deployment and defense of the next transport junction",0,4,3,11,4,8,9),
                R("Late","Conscription","Emergency Military Conscription Announced","The government announced emergency conscription for citizens aged eighteen to thirty-five, citing severe manpower shortages at the frontier. Registration begins immediately, and employers must release eligible workers. Families are crowding transport stations, while factories warn that production will fall. Military officials promise accelerated training, but internal memoranda acknowledge shortages of instructors and equipment.","Emergency Conscription","frontline losses and insufficient trained reserves","rapid registration, abbreviated training, and industrial exemptions",0,2,3,1,6,4,9),
                R("Late","CapitalBlackout","Major Blackout Strikes the Capital","A cascading grid failure left most of the capital without power overnight. Water pumps stopped in several neighborhoods, hospitals rationed generator fuel, and tram tunnels required evacuation. Engineers found damage at two substations but cannot yet distinguish equipment failure from sabotage. Security forces are guarding repair crews as rumors spread through darkened districts.","Capital Blackout","grid overload, neglected maintenance, or coordinated sabotage","protected repair teams and emergency utility rationing",1,2,6,2,7,9,10),
                R("Late","OfficialArrest","Senior Official Arrested After Corruption Leak","A deputy minister was arrested after leaked ledgers linked public procurement contracts to private accounts abroad. Security officers seized records from three agencies, and additional officials have stopped reporting to work. The government calls the arrest proof that oversight functions, while critics say the scheme could not have operated without senior protection. Foreign broadcasters are publishing extracts from the documents.","Senior Official Corruption Arrest","a protected procurement network and foreign financial channels","asset seizures, prosecutions, and an expanded internal audit",3,2,10,8,1,9,7),
                R("Late","MutinyRumors","Rumors of Military Mutiny Spread","Messages circulating among soldiers claim that one reserve regiment refused orders to deploy to the frontier. Army headquarters denies any mutiny and says the unit is being reorganized after transport failures. Military police have restricted communication from the garrison, while families report sudden arrests of officers. The uncertainty is affecting morale in neighboring formations.","Military Mutiny Rumors","exhaustion, disputed orders, and possible officer dissent","command replacement, military police inquiries, and controlled communications",0,2,3,9,2,11,4),
                R("Late","BorderEvacuation","Mass Civilian Evacuation Begins Near Border","Authorities ordered the evacuation of towns within thirty kilometers of the eastern frontier after shelling struck farms and a railway station. Thousands of civilians are moving toward temporary shelters with limited food and medical supplies. Army units control the main roads, but traffic congestion has delayed military transport. Local officials request additional buses and clear information about how long displacement may last.","Border Civilian Evacuation","enemy shelling and the risk of a wider advance","military-managed evacuation corridors and emergency shelters",4,2,4,11,5,3,8),
                R("Late","AssassinationAttempt","Assassination Attempt Targets Regional Official","A bomb exploded beneath the convoy of a senior regional administrator, killing two guards and injuring several bystanders. The official survived with minor injuries. Investigators found military-grade components and are examining links to partisan cells, criminal contractors, and foreign intelligence. Security services have imposed checkpoints while hospitals appeal for blood donations.","Regional Assassination Attempt","partisan planning with possible foreign assistance","checkpoints, a security investigation, and protection for public officials",3,4,2,8,4,0,9),
                R("Late","DualCrisis","Foreign Offensive Coincides With Severe Domestic Unrest","Enemy forces launched attacks at several frontier positions while large demonstrations and transport stoppages spread through the capital. Military reserves are moving east as police request reinforcements for government districts. Food deliveries are delayed, hospitals are treating both soldiers and civilians, and competing rumors are overwhelming official channels. Cabinet members are debating emergency powers as the state confronts simultaneous external and domestic crises.","Simultaneous Foreign and Domestic Crisis","a coordinated foreign offensive amid deep domestic instability","emergency mobilization, protected supply routes, and limited negotiations",0,2,11,1,3,5,9)
            };
        }

        private static ReportSeed R(string stage,string slug,string title,string body,string subject,string cause,string response,int primary,int secondary,params int[] conditions)
            => new ReportSeed(stage,slug,title,body,subject,cause,response,primary,secondary,conditions);

        private static void Rotate<T>(T[] items, int amount)
        {
            for (int count = 0; count < amount; count++)
            {
                T first = items[0]; items[0] = items[1]; items[1] = items[2]; items[2] = first;
            }
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>(); asset.name = System.IO.Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(asset, path); return asset;
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new MissingFieldException(target.GetType().FullName, name);
            field.SetValue(target, value);
            if (target is UnityEngine.Object asset) EditorUtility.SetDirty(asset);
        }

        private static void EnsureFolders()
        {
            string[] folders = { Root, Root+"/Reports", Root+"/Reports/Early", Root+"/Reports/Mid", Root+"/Reports/Late", Root+"/Pools", Root+"/Conditions", Root+"/Directives", Root+"/Mail" };
            foreach (string folder in folders)
            {
                if (AssetDatabase.IsValidFolder(folder)) continue;
                string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\','/');
                AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
            }
        }

        private static GameObject CreateUi(string name, params Type[] extras)
        {
            Type[] types = new Type[extras.Length + 1]; types[0] = typeof(RectTransform); extras.CopyTo(types,1);
            return new GameObject(name, types);
        }
        private static GameObject CreateText(string name,string value,float size,TextAlignmentOptions alignment,Color color)
        {
            GameObject go=CreateUi(name,typeof(TextMeshProUGUI)); TMP_Text t=go.GetComponent<TMP_Text>();
            t.text=value;t.fontSize=size;t.alignment=alignment;t.color=color;t.raycastTarget=false;return go;
        }
        private static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;}
        private static Transform FindRoot(Scene scene,string name){foreach(GameObject root in scene.GetRootGameObjects())if(root.name==name)return root.transform;return null;}

        private sealed class ReportSeed
        {
            public readonly string Stage,Slug,Title,Body,Subject,Cause,Response; public readonly int PrimaryNarrative,SecondaryNarrative; public readonly int[] Conditions;
            public ReportSeed(string stage,string slug,string title,string body,string subject,string cause,string response,int primary,int secondary,int[] conditions){Stage=stage;Slug=slug;Title=title;Body=body;Subject=subject;Cause=cause;Response=response;PrimaryNarrative=primary;SecondaryNarrative=secondary;Conditions=conditions;}
        }
        private readonly struct CombinationSeed
        {
            public readonly string AssetName,Text; public readonly int First,Second,Trust,Loyalty;
            public CombinationSeed(string name,int first,int second,int trust,int loyalty,string text){AssetName=name;First=first;Second=second;Trust=trust;Loyalty=loyalty;Text=text;}
        }
        private readonly struct RuleSeed
        {
            public readonly int Narrative,Reward,Penalty; public readonly bool Positive;
            public RuleSeed(int narrative,bool positive,int reward,int penalty){Narrative=narrative;Positive=positive;Reward=reward;Penalty=penalty;}
        }
        private sealed class DirectiveSeed
        {
            public readonly string AssetName,Subject,Body; public readonly RuleSeed[] Rules;
            public DirectiveSeed(string asset,string subject,string body,params RuleSeed[] rules){AssetName=asset;Subject=subject;Body=body;Rules=rules;}
        }
        private sealed class MailSet
        {
            public MailMessageData Welcome,FinalDay,FirstDirectiveWarning,FinalDirectiveWarning,HighLoyalty,HighTrust;
        }
    }
}
#endif
