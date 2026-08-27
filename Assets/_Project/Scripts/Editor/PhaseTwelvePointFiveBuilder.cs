#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using ProjectTruth.Applications.Browser;
using ProjectTruth.Applications.Mail;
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
    internal static class PhaseTwelvePointFiveBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string BrowserWindowPath = "Assets/_Project/Prefabs/Applications/BrowserWindow.prefab";
        private const string MailWindowPath = "Assets/_Project/Prefabs/Applications/MailWindow.prefab";
        private const string NotebookWindowPath = "Assets/_Project/Prefabs/Applications/NotebookWindow.prefab";
        private const string EditorSectionPath = "Assets/_Project/Prefabs/Applications/EditorSection.prefab";
        private const string NarrativeItemPath = "Assets/_Project/Prefabs/Applications/NarrativeItem.prefab";
        private const string NotificationBadgePath = "Assets/_Project/Prefabs/UI/NotificationBadge.prefab";

        private static readonly Color Paper = new Color32(225, 224, 207, 255);
        private static readonly Color Panel = new Color32(198, 200, 187, 255);
        private static readonly Color Ink = new Color32(31, 38, 39, 255);
        private static readonly Color MutedInk = new Color32(77, 84, 82, 255);
        private static readonly Color Active = new Color32(96, 133, 117, 255);
        private static readonly Color Inactive = new Color32(151, 158, 151, 255);

        static PhaseTwelvePointFiveBuilder()
        {
            EditorApplication.delayCall += Build;
        }

        [MenuItem("Tools/Project Truth/Build Phase 12.5 Document Detail Pass")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            PopulateReports();
            PopulateDirectives();
            PopulateDays();
            PopulateMail();
            UpgradeEditorSection();
            UpgradeBrowserWindow();
            UpgradeMailWindow();
            UpgradeNotebookWindow();
            AssetDatabase.SaveAssets();
            WireScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectTruth] Phase 12.5 document detail, guidance, and Notebook pass is present.");
        }

        private static void PopulateReports()
        {
            string[] sources =
            {
                "District Field Office", "Civil Monitoring Bureau", "Economic Analysis Desk",
                "Defense Liaison Unit", "Provincial Correspondence Office", "Public Order Directorate",
                "Foreign Signals Section"
            };
            string[] departments =
            {
                "Internal Affairs", "Public Information", "Economic Planning", "National Defense",
                "Civic Administration", "State Security", "External Relations"
            };
            string[] locations =
            {
                "Central District", "Northern Province", "Capital Administrative Zone", "Eastern Frontier",
                "Riverside Ward", "Southern Industrial Belt", "Western Border Region"
            };
            string[] classifications = { "RESTRICTED", "INTERNAL", "CONFIDENTIAL", "MINISTRY EYES ONLY" };
            string[] signatoryRoles =
            {
                "Head of the Unit for Combating Disinformation",
                "Deputy Director of Internal Information Control",
                "Senior Officer for Media Compliance"
            };
            string[] signatoryNames = { "A. Palyanytsya", "Y. Energy", "V. Jupetty" };

            string[] guids = AssetDatabase.FindAssets("t:ReportData", new[] { "Assets/_Project/Data/Campaign/Reports" });
            Array.Sort(guids, CompareAssetPaths);
            for (int index = 0; index < guids.Length; index++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[index]);
                ReportData report = AssetDatabase.LoadAssetAtPath<ReportData>(path);
                SerializedObject serialized = new SerializedObject(report);
                string key = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                int category = ResolveReportCategory(key, index);
                serialized.FindProperty("source").stringValue = sources[category % sources.Length];
                serialized.FindProperty("department").stringValue = departments[category % departments.Length];
                serialized.FindProperty("location").stringValue = locations[(category + index) % locations.Length];
                serialized.FindProperty("classification").stringValue = classifications[index % classifications.Length];
                serialized.FindProperty("referenceCode").stringValue = $"M-{category + 1:00}-{index + 1:000}/PT";
                int signatoryIndex = index % signatoryRoles.Length;
                serialized.FindProperty("signatoryRole").stringValue = signatoryRoles[signatoryIndex];
                serialized.FindProperty("signatoryName").stringValue = signatoryNames[signatoryIndex];
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(report);
            }
        }

        private static int ResolveReportCategory(string key, int fallback)
        {
            if (key.Contains("army") || key.Contains("military") || key.Contains("border")) return 3;
            if (key.Contains("econom") || key.Contains("factory") || key.Contains("food")) return 2;
            if (key.Contains("enemy") || key.Contains("foreign") || key.Contains("threat")) return 6;
            if (key.Contains("corrupt") || key.Contains("official")) return 5;
            if (key.Contains("public") || key.Contains("protest") || key.Contains("mood")) return 1;
            return fallback % 7;
        }

        private static void PopulateDirectives()
        {
            Dictionary<string, string> summaries = new Dictionary<string, string>
            {
                ["Directive_DownplayWeakness"] = "Minimize signs of state weakness. Reframe setbacks as temporary administrative difficulties.",
                ["Directive_EconomicConfidence"] = "Emphasize economic stability, productive capacity, and confidence in the national recovery.",
                ["Directive_EnemyVulnerable"] = "Present the enemy as disorganized, vulnerable, and unable to sustain prolonged resistance.",
                ["Directive_ExternalThreat"] = "Stress the seriousness of external threats and the need for national vigilance.",
                ["Directive_InstitutionalLegitimacy"] = "Reinforce the legitimacy, continuity, and public purpose of state institutions.",
                ["Directive_MilitaryStrength"] = "Portray the armed forces as capable, disciplined, and prepared to defend the country.",
                ["Directive_MinimizeCorruption"] = "Limit attention on corruption and isolate wrongdoing as exceptional individual misconduct.",
                ["Directive_PrepareEscalation"] = "Condition the public for possible escalation while presenting preparations as necessary and controlled.",
                ["Directive_PublicConfidence"] = "Encourage confidence in public administration and discourage language suggesting panic or disorder.",
                ["Directive_RallyCountry"] = "Use unifying language that calls citizens toward shared sacrifice and national solidarity."
            };

            foreach (KeyValuePair<string, string> pair in summaries)
            {
                DirectiveDefinition directive = AssetDatabase.LoadAssetAtPath<DirectiveDefinition>(
                    $"Assets/_Project/Data/Campaign/Directives/{pair.Key}.asset");
                if (directive == null) continue;
                SerializedObject serialized = new SerializedObject(directive);
                serialized.FindProperty("notebookSummary").stringValue = pair.Value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(directive);
            }
        }

        private static void PopulateDays()
        {
            string[] personal =
            {
                "First day at the desk. The building is quieter than I expected. Everyone lowers their voice near the records room.",
                "I am beginning to recognize the rhythm of the ministry: sealed envelopes in the morning, corrections by noon, silence by evening.",
                "The reports contradict one another more often now. I wonder which version survives after it leaves this office.",
                "Someone had moved the papers on my desk before I arrived. Nothing was missing, but the order felt deliberate.",
                "The city looked tired on the way home. The official notices say confidence is improving. The queues say otherwise.",
                "I reread the week’s directives tonight. Their words are different, yet they all ask for the same kind of certainty.",
                "The last folder is waiting. I keep thinking about every sentence I chose and every sentence I left behind."
            };
            string[] shopping =
            {
                "Bread\nTea\nPencils", "Soap\nLamp oil\nEnvelopes", "Potatoes\nCoffee substitute\nInk",
                "Thread\nCandles\nMilk", "Rice\nBatteries\nBoot polish", "Bread\nMedicine\nMatches",
                "Tea\nPaper\nSomething for supper"
            };

            for (int day = 1; day <= 7; day++)
            {
                string name = day == 1 ? "Test_Day" : $"Test_Day{day}";
                DayDefinition definition = AssetDatabase.LoadAssetAtPath<DayDefinition>(
                    $"Assets/_Project/Data/Tests/{name}.asset");
                if (definition == null) continue;
                SerializedObject serialized = new SerializedObject(definition);
                serialized.FindProperty("personalNotebookEntry").stringValue = personal[day - 1];
                serialized.FindProperty("shoppingList").stringValue = shopping[day - 1];
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(definition);
            }
        }

        private static void PopulateMail()
        {
            string[] guids = AssetDatabase.FindAssets("t:MailMessageData", new[] { "Assets/_Project/Data" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                MailMessageData mail = AssetDatabase.LoadAssetAtPath<MailMessageData>(path);
                string name = Path.GetFileNameWithoutExtension(path);
                string opening = string.Empty;
                string closing = string.Empty;
                string footer = string.Empty;

                if (name.StartsWith("Directive_", StringComparison.Ordinal))
                {
                    opening = "To the Editorial Officer,";
                    closing = "Compliance with the current editorial directive is mandatory. Apply it to all material cleared today.";
                    footer = "OFFICE OF EDITORIAL COORDINATION\nMinistry internal communication — unauthorized disclosure prohibited";
                }
                else if (name == "Story_Welcome")
                {
                    opening = "To the newly appointed Editorial Officer,";
                    closing = "Report to your assigned desk and await the day’s editorial instructions.";
                    footer = "PERSONNEL AND ASSIGNMENTS OFFICE\nMinistry internal communication";
                }
                else if (name == "Story_FinalDay")
                {
                    opening = "Editorial Officer,";
                    closing = "Complete the final assignment and remain available for further instruction.";
                    footer = "OFFICE OF THE DIRECTOR\nClassification: Ministry Eyes Only";
                }
                else if (
                    name.StartsWith("Warning_", StringComparison.Ordinal) ||
                    (name.Contains("Low") && name.Contains("Warning")))
                {
                    opening = "Editorial Officer,";
                    closing = "Immediate correction is expected. Further noncompliance will be entered into your personnel record.";
                    footer = "COMPLIANCE REVIEW BOARD\nOfficial warning — retained in archive";
                }
                else if (name == "Feedback_HighLoyalty")
                {
                    opening = "Editorial Officer,";
                    closing = "Your continued discipline has been noted by the Ministry.";
                    footer = "OFFICE OF INTERNAL REVIEW\nPersonnel commendation";
                }

                SerializedObject serialized = new SerializedObject(mail);
                serialized.FindProperty("openingText").stringValue = opening;
                serialized.FindProperty("closingText").stringValue = closing;
                serialized.FindProperty("footerText").stringValue = footer;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(mail);
            }
        }

        private static void UpgradeEditorSection()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(EditorSectionPath);
            try
            {
                Transform highlight = root.transform.Find("GuidanceHighlight");
                if (highlight == null)
                {
                    GameObject visual = CreateUiObject("GuidanceHighlight", typeof(Image), typeof(CanvasGroup), typeof(LayoutElement));
                    visual.transform.SetParent(root.transform, false);
                    Stretch(visual.GetComponent<RectTransform>());
                    visual.GetComponent<Image>().color = new Color32(225, 170, 55, 150);
                    visual.GetComponent<Image>().raycastTarget = false;
                    visual.GetComponent<CanvasGroup>().alpha = 0f;
                    visual.GetComponent<LayoutElement>().ignoreLayout = true;
                    visual.transform.SetAsFirstSibling();
                    highlight = visual.transform;
                }

                EditorSectionView view = root.GetComponent<EditorSectionView>();
                SerializedObject serialized = new SerializedObject(view);
                serialized.FindProperty("guidanceHighlight").objectReferenceValue = highlight.GetComponent<CanvasGroup>();
                serialized.FindProperty("animatedRoot").objectReferenceValue = root.GetComponent<RectTransform>();
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, EditorSectionPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void UpgradeBrowserWindow()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(BrowserWindowPath);
            try
            {
                Transform reportContent = root.transform.Find(
                    "ContentRoot/BrowserContent/TabContent/IncomingReportRoot/ReportContent");
                bool hasA4Document = reportContent != null &&
                    reportContent.Find("ReportScroll/Viewport/ScrollContent/ReportPaper") != null;
                if (reportContent != null && !hasA4Document && reportContent.Find("MetadataRoot") == null)
                {
                    GameObject metadataRoot = CreateUiObject("MetadataRoot", typeof(Image), typeof(LayoutElement));
                    metadataRoot.transform.SetParent(reportContent, false);
                    metadataRoot.GetComponent<Image>().color = new Color32(211, 212, 198, 255);
                    metadataRoot.GetComponent<Image>().raycastTarget = false;
                    metadataRoot.GetComponent<LayoutElement>().minHeight = 126f;
                    GameObject text = CreateText("MetadataText", "SOURCE: —", 15f, TextAlignmentOptions.TopLeft, MutedInk);
                    text.transform.SetParent(metadataRoot.transform, false);
                    SetStretchInsets(text.GetComponent<RectTransform>(), 12f, 9f, 12f, 9f);
                    int titleIndex = reportContent.Find("TitleText")?.GetSiblingIndex() ?? 2;
                    metadataRoot.transform.SetSiblingIndex(titleIndex);
                }

                PrefabUtility.SaveAsPrefabAsset(root, BrowserWindowPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void UpgradeMailWindow()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(MailWindowPath);
            try
            {
                Transform detail = root.transform.Find("ContentRoot/MailContent/DetailPanel/DetailContent");
                if (detail == null)
                {
                    detail = FindDescendant(root.transform, "DetailContent");
                }
                if (detail == null) return;

                Transform bodyScroll = detail.Find("BodyScroll");
                Transform viewport = bodyScroll?.Find("Viewport");
                Transform oldBody = viewport?.Find("BodyText");
                if (viewport != null && viewport.Find("MessageContent") == null)
                {
                    GameObject content = CreateUiObject("MessageContent", typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
                    content.transform.SetParent(viewport, false);
                    ConfigureTopContent(content.GetComponent<RectTransform>());
                    VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
                    layout.padding = new RectOffset(12, 12, 12, 16);
                    layout.spacing = 13f;
                    layout.childControlWidth = true;
                    layout.childControlHeight = true;
                    layout.childForceExpandWidth = true;
                    layout.childForceExpandHeight = false;
                    content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                    GameObject opening = CreateFlowingText("OpeningText", "To the Editorial Officer,", 18f, Ink);
                    opening.transform.SetParent(content.transform, false);
                    if (oldBody != null)
                    {
                        oldBody.SetParent(content.transform, false);
                        oldBody.SetSiblingIndex(1);
                        EnsureFlowingText(oldBody.gameObject);
                    }
                    GameObject closing = CreateFlowingText("ClosingText", "Closing text", 18f, Ink);
                    closing.transform.SetParent(content.transform, false);
                    GameObject footer = CreateUiObject("FooterRoot", typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
                    footer.transform.SetParent(content.transform, false);
                    footer.GetComponent<Image>().color = new Color32(211, 212, 198, 255);
                    VerticalLayoutGroup footerLayout = footer.GetComponent<VerticalLayoutGroup>();
                    footerLayout.padding = new RectOffset(10, 10, 9, 10);
                    footerLayout.childControlWidth = true;
                    footerLayout.childControlHeight = true;
                    footerLayout.childForceExpandWidth = true;
                    footerLayout.childForceExpandHeight = false;
                    footer.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                    GameObject footerText = CreateFlowingText("FooterText", "OFFICIAL FOOTER", 13f, MutedInk);
                    footerText.transform.SetParent(footer.transform, false);
                    footerText.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

                    ScrollRect scroll = bodyScroll.GetComponent<ScrollRect>();
                    scroll.content = content.GetComponent<RectTransform>();
                    scroll.viewport = viewport.GetComponent<RectTransform>();
                }

                PrefabUtility.SaveAsPrefabAsset(root, MailWindowPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void UpgradeNotebookWindow()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(NotebookWindowPath);
            try
            {
                Transform contentRoot = root.transform.Find("ContentRoot");
                if (contentRoot == null) return;

                Transform existingPages = contentRoot.Find("NotebookPages");
                if (existingPages != null)
                {
                    Transform legacyScroll = contentRoot.Find("NarrativeScroll");
                    if (legacyScroll != null)
                    {
                        // PhaseNineNotebookBuilder expects this direct child to exist. Keep it as
                        // an inactive sentinel so that builder cannot recreate a full-window copy
                        // over the Phase 12.5 tabs and authored page roots.
                        legacyScroll.gameObject.SetActive(false);
                    }

                    Transform existingTabs = contentRoot.Find("NotebookTabBar");
                    if (existingTabs != null)
                    {
                        Transform narrativeLabel = existingTabs.Find("StateButton/Label");
                        TMP_Text narrativeLabelText = narrativeLabel == null
                            ? null
                            : narrativeLabel.GetComponent<TMP_Text>();
                        if (narrativeLabelText != null)
                        {
                            narrativeLabelText.text = "STATE";
                        }

                        EnsureNotebookTabBadge(
                            existingTabs.Find("DirectivesButton"),
                            "DirectivesNotificationBadge");
                        EnsureNotebookTabBadge(
                            existingTabs.Find("StateButton"),
                            "NarrativeNotificationBadge");

                        SetTopRect(existingTabs.GetComponent<RectTransform>(), 12f, -10f, -12f, -56f);
                        existingTabs.SetAsLastSibling();
                    }

                    SetStretchInsets(
                        existingPages.GetComponent<RectTransform>(),
                        12f,
                        64f,
                        12f,
                        12f);
                    PrefabUtility.SaveAsPrefabAsset(root, NotebookWindowPath);
                    return;
                }

                Transform narrativeScroll = contentRoot.Find("NarrativeScroll");
                GameObject tabBar = CreateUiObject("NotebookTabBar", typeof(HorizontalLayoutGroup));
                tabBar.transform.SetParent(contentRoot, false);
                SetTopRect(tabBar.GetComponent<RectTransform>(), 12f, -10f, -12f, -56f);
                HorizontalLayoutGroup tabs = tabBar.GetComponent<HorizontalLayoutGroup>();
                tabs.spacing = 5f;
                tabs.childControlWidth = true;
                tabs.childControlHeight = true;
                tabs.childForceExpandWidth = true;
                tabs.childForceExpandHeight = true;
                CreateNotebookTab(tabBar.transform, "DirectivesButton", "DIRECTIVES");
                CreateNotebookTab(tabBar.transform, "RestrictedWordsButton", "RESTRICTED WORDS");
                CreateNotebookTab(tabBar.transform, "StateButton", "STATE");
                CreateNotebookTab(tabBar.transform, "PersonalButton", "PERSONAL");
                EnsureNotebookTabBadge(
                    tabBar.transform.Find("DirectivesButton"),
                    "DirectivesNotificationBadge");
                EnsureNotebookTabBadge(
                    tabBar.transform.Find("StateButton"),
                    "NarrativeNotificationBadge");

                GameObject pages = CreateUiObject("NotebookPages");
                pages.transform.SetParent(contentRoot, false);
                SetStretchInsets(pages.GetComponent<RectTransform>(), 12f, 64f, 12f, 12f);

                CreateTextPage(pages.transform, "DirectivesPage", "DirectivesText", "No directives recorded.");
                GameObject state = CreateUiObject("StatePage");
                state.transform.SetParent(pages.transform, false);
                Stretch(state.GetComponent<RectTransform>());
                if (narrativeScroll != null)
                {
                    narrativeScroll.SetParent(state.transform, false);
                    Stretch(narrativeScroll.GetComponent<RectTransform>());
                }
                CreateTextPage(pages.transform, "PersonalPage", "PersonalText", "—");
                CreateTextPage(
                    pages.transform,
                    "RestrictedWordsPage",
                    "RestrictedWordsText",
                    "TODAY'S LANGUAGE POLICY HAS NOT BEEN RECORDED.\n\nRead the current Ministry directive.");
                PrefabUtility.SaveAsPrefabAsset(root, NotebookWindowPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void WireScene()
        {
            Scene scene = SceneManager.GetSceneByPath(MainScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Additive);
            else if (scene.isDirty)
            {
                Debug.LogWarning("[ProjectTruth] Phase 12.5 scene wiring skipped because MainGame has unsaved changes.");
                return;
            }

            Transform main = FindRoot(scene, "MainGame");
            Transform icons = main?.Find("UI/Canvas/DesktopRoot");
            Transform windows = main?.Find("UI/Canvas/WindowRoot");
            DesktopAppIcon browserIcon = icons?.Find("BrowserIcon")?.GetComponent<DesktopAppIcon>();
            DesktopAppIcon mailIcon = icons?.Find("MailIcon")?.GetComponent<DesktopAppIcon>();
            DesktopAppIcon notebookIcon = icons?.Find("NotebookIcon")?.GetComponent<DesktopAppIcon>();
            Transform browser = windows?.Find("BrowserWindow");
            Transform mail = windows?.Find("MailWindow");
            Transform notebook = windows?.Find("NotebookWindow");

            if (browserIcon != null && browser != null)
            {
                IncomingReportView incoming = browserIcon.GetComponent<IncomingReportView>();
                Transform metadata = browser.Find("ContentRoot/BrowserContent/TabContent/IncomingReportRoot/ReportContent/MetadataRoot");
                if (incoming != null && metadata != null)
                {
                    SerializedObject so = new SerializedObject(incoming);
                    so.FindProperty("metadataRoot").objectReferenceValue = metadata.gameObject;
                    so.FindProperty("metadataText").objectReferenceValue = metadata.Find("MetadataText").GetComponent<TMP_Text>();
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                BrowserEditorView editor = browserIcon.GetComponent<BrowserEditorView>();
                Transform editorScroll = browser.Find("ContentRoot/BrowserContent/TabContent/EditorRoot/EditorScroll");
                if (editor != null && editorScroll != null)
                {
                    SerializedObject so = new SerializedObject(editor);
                    so.FindProperty("editorScroll").objectReferenceValue = editorScroll.GetComponent<ScrollRect>();
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            if (mailIcon != null && mail != null)
            {
                MailController controller = mailIcon.GetComponent<MailController>();
                Transform detail = FindDescendant(mail, "DetailContent");
                Transform scroll = detail?.Find("BodyScroll");
                Transform content = scroll?.Find("Viewport/MessageContent");
                if (controller != null && content != null)
                {
                    SerializedObject so = new SerializedObject(controller);
                    so.FindProperty("openingText").objectReferenceValue = content.Find("OpeningText").GetComponent<TMP_Text>();
                    so.FindProperty("bodyText").objectReferenceValue = content.Find("BodyText").GetComponent<TMP_Text>();
                    so.FindProperty("closingText").objectReferenceValue = content.Find("ClosingText").GetComponent<TMP_Text>();
                    so.FindProperty("footerRoot").objectReferenceValue = content.Find("FooterRoot").gameObject;
                    so.FindProperty("footerText").objectReferenceValue = content.Find("FooterRoot/FooterText").GetComponent<TMP_Text>();
                    so.FindProperty("detailScroll").objectReferenceValue = scroll.GetComponent<ScrollRect>();
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            if (notebookIcon != null && notebook != null)
            {
                NotebookController controller = notebookIcon.GetComponent<NotebookController>();
                Transform tabs = notebook.Find("ContentRoot/NotebookTabBar");
                Transform pages = notebook.Find("ContentRoot/NotebookPages");
                if (controller != null && tabs != null && pages != null)
                {
                    SerializedObject so = new SerializedObject(controller);
                    SetObject(so, "directivesButton", tabs.Find("DirectivesButton")?.GetComponent<NotebookPageButton>());
                    SetObject(so, "stateButton", tabs.Find("StateButton")?.GetComponent<NotebookPageButton>());
                    SetObject(so, "personalButton", tabs.Find("PersonalButton")?.GetComponent<NotebookPageButton>());
                    SetObject(so, "shoppingListButton", tabs.Find("ShoppingListButton")?.GetComponent<NotebookPageButton>());
                    SetObject(so, "directivesPage", pages.Find("DirectivesPage")?.gameObject);
                    SetObject(so, "statePage", pages.Find("StatePage")?.gameObject);
                    SetObject(so, "personalPage", pages.Find("PersonalPage")?.gameObject);
                    SetObject(so, "shoppingListPage", pages.Find("ShoppingListPage")?.gameObject);
                    SetObject(so, "directivesText", pages.Find("DirectivesPage/Scroll/Viewport/Content/DirectivesText")?.GetComponent<TMP_Text>());
                    SetObject(so, "personalText", pages.Find("PersonalPage/Scroll/Viewport/Content/PersonalText")?.GetComponent<TMP_Text>());
                    SetObject(so, "shoppingListText", pages.Find("ShoppingListPage/Scroll/Viewport/Content/ShoppingListText")?.GetComponent<TMP_Text>());
                    SetObject(so, "narrativeContent", pages.Find("StatePage/NarrativeScroll/Viewport/NarrativeContent")?.GetComponent<RectTransform>());
                    SetObject(so, "directivesTabBadge", tabs.Find("DirectivesButton/DirectivesNotificationBadge")?.GetComponent<NotificationBadge>());
                    SetObject(so, "narrativeTabBadge", tabs.Find("StateButton/NarrativeNotificationBadge")?.GetComponent<NotificationBadge>());
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }

        private static void CreateNotebookTab(Transform parent, string name, string label)
        {
            GameObject root = CreateUiObject(name, typeof(Image), typeof(Button), typeof(LayoutElement), typeof(NotebookPageButton));
            root.transform.SetParent(parent, false);
            root.GetComponent<Image>().color = Color.clear;
            GameObject unselected = CreateUiObject("UnselectedVisual", typeof(Image));
            unselected.transform.SetParent(root.transform, false);
            Stretch(unselected.GetComponent<RectTransform>());
            unselected.GetComponent<Image>().color = Inactive;
            unselected.GetComponent<Image>().raycastTarget = false;
            GameObject selected = CreateUiObject("SelectedVisual", typeof(Image));
            selected.transform.SetParent(root.transform, false);
            Stretch(selected.GetComponent<RectTransform>());
            selected.GetComponent<Image>().color = Active;
            selected.GetComponent<Image>().raycastTarget = false;
            GameObject text = CreateText("Label", label, 13f, TextAlignmentOptions.Center, Color.white);
            text.transform.SetParent(root.transform, false);
            Stretch(text.GetComponent<RectTransform>());
            text.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
            SerializedObject so = new SerializedObject(root.GetComponent<NotebookPageButton>());
            so.FindProperty("button").objectReferenceValue = root.GetComponent<Button>();
            so.FindProperty("selectedVisual").objectReferenceValue = selected;
            so.FindProperty("unselectedVisual").objectReferenceValue = unselected;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureNotebookTabBadge(Transform button, string badgeName)
        {
            if (button == null || button.Find(badgeName) != null)
            {
                return;
            }

            GameObject badgePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NotificationBadgePath);
            if (badgePrefab == null)
            {
                Debug.LogError("[ProjectTruth] Notebook tab notification badge prefab is missing.");
                return;
            }

            GameObject badge = (GameObject)PrefabUtility.InstantiatePrefab(badgePrefab, button);
            badge.name = badgeName;
            RectTransform rect = badge.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.one;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(-8f, -7f);
            rect.sizeDelta = new Vector2(24f, 24f);
            rect.localScale = Vector3.one;
            badge.transform.SetAsLastSibling();
        }

        private static void CreateTextPage(Transform parent, string pageName, string textName, string placeholder)
        {
            GameObject page = CreateUiObject(pageName);
            page.transform.SetParent(parent, false);
            Stretch(page.GetComponent<RectTransform>());
            GameObject scrollObject = CreateUiObject("Scroll", typeof(Image), typeof(ScrollRect));
            scrollObject.transform.SetParent(page.transform, false);
            Stretch(scrollObject.GetComponent<RectTransform>());
            scrollObject.GetComponent<Image>().color = new Color32(219, 214, 190, 255);
            GameObject viewport = CreateUiObject("Viewport", typeof(Image), typeof(Mask));
            viewport.transform.SetParent(scrollObject.transform, false);
            Stretch(viewport.GetComponent<RectTransform>());
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;
            GameObject content = CreateUiObject("Content", typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            ConfigureTopContent(content.GetComponent<RectTransform>());
            VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 18, 20);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            GameObject text = CreateFlowingText(textName, placeholder, 19f, Ink);
            text.transform.SetParent(content.transform, false);
            ScrollRect scroll = scrollObject.GetComponent<ScrollRect>();
            scroll.content = content.GetComponent<RectTransform>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
        }

        private static GameObject CreateFlowingText(string name, string value, float size, Color color)
        {
            GameObject text = CreateText(name, value, size, TextAlignmentOptions.TopLeft, color);
            EnsureFlowingText(text);
            return text;
        }

        private static void EnsureFlowingText(GameObject text)
        {
            ContentSizeFitter fitter = text.GetComponent<ContentSizeFitter>();
            if (fitter == null) fitter = text.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            RectTransform rect = text.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = Vector2.zero;
        }

        private static GameObject CreateText(string name, string value, float size, TextAlignmentOptions alignment, Color color)
        {
            GameObject root = CreateUiObject(name, typeof(TextMeshProUGUI));
            TextMeshProUGUI text = root.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return root;
        }

        private static GameObject CreateUiObject(string name, params Type[] components)
        {
            Type[] all = new Type[components.Length + 1];
            all[0] = typeof(RectTransform);
            components.CopyTo(all, 1);
            return new GameObject(name, all);
        }

        private static void ConfigureTopContent(RectTransform rect)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetStretchInsets(RectTransform rect, float left, float top, float right, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void SetTopRect(RectTransform rect, float left, float top, float right, float bottom)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, top);
        }

        private static Transform FindDescendant(Transform root, string name)
        {
            foreach (Transform child in root)
            {
                if (child.name == name) return child;
                Transform found = FindDescendant(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private static Transform FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == name) return root.transform;
            return null;
        }

        private static int CompareAssetPaths(string leftGuid, string rightGuid)
        {
            return string.Compare(
                AssetDatabase.GUIDToAssetPath(leftGuid),
                AssetDatabase.GUIDToAssetPath(rightGuid),
                StringComparison.Ordinal);
        }

        private static void SetObject(SerializedObject serialized, string property, UnityEngine.Object value)
        {
            SerializedProperty target = serialized.FindProperty(property);
            if (target != null) target.objectReferenceValue = value;
        }
    }
}
#endif
