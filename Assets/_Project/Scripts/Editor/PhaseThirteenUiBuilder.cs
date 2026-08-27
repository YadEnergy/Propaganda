#if UNITY_EDITOR
using System;
using ProjectTruth.Applications.Browser;
using ProjectTruth.Applications.Documents;
using ProjectTruth.Applications.Mail;
using ProjectTruth.Applications.Notebook;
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
    internal static class PhaseThirteenUiBuilder
    {
        internal const string DocumentsWindowPath =
            "Assets/_Project/Prefabs/Applications/DocumentsWindow.prefab";
        internal const string DocumentCardPath =
            "Assets/_Project/Prefabs/Applications/DocumentSheetCard.prefab";
        private const string AppWindowPath = "Assets/_Project/Prefabs/UI/AppWindow.prefab";
        private const string DesktopIconPath = "Assets/_Project/Prefabs/UI/DesktopAppIcon.prefab";
        private const string NotebookWindowPath =
            "Assets/_Project/Prefabs/Applications/NotebookWindow.prefab";
        private const string MailWindowPath =
            "Assets/_Project/Prefabs/Applications/MailWindow.prefab";
        private const string BrowserWindowPath =
            "Assets/_Project/Prefabs/Applications/BrowserWindow.prefab";
        private const string EditorSectionPath =
            "Assets/_Project/Prefabs/Applications/EditorSection.prefab";
        private const string ChoiceOptionPath =
            "Assets/_Project/Prefabs/Applications/ChoiceOption.prefab";
        private const string NotificationBadgePath =
            "Assets/_Project/Prefabs/UI/NotificationBadge.prefab";
        private const string MinistryEmblemPath =
            "Assets/_Project/Art/Міністерство.png";
        private const string MinistrySealPath =
            "Assets/_Project/Art/Міністерство Печать.png";
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";

        private static readonly Color Paper = new Color32(225, 224, 207, 255);
        private static readonly Color PaperLight = new Color32(238, 236, 218, 255);
        private static readonly Color Panel = new Color32(198, 200, 187, 255);
        private static readonly Color Ink = new Color32(31, 38, 39, 255);
        private static readonly Color MutedInk = new Color32(77, 84, 82, 255);
        private static readonly Color Active = new Color32(96, 133, 117, 255);
        private static readonly Color Inactive = new Color32(151, 158, 151, 255);
        private static readonly Color Stamp = new Color32(156, 55, 50, 255);

        internal static void Build()
        {
            BuildDocumentCardPrefab();
            BuildDocumentsWindowPrefab();
            BuildChoiceOptionPrefab();
            BuildEditorSectionPrefab();
            UpgradeBrowserPrefab();
            UpgradeMailPrefab();
            UpgradeNotebookPrefab();
            AssetDatabase.SaveAssets();
            WireScene();
            AssetDatabase.SaveAssets();
        }

        private static void BuildDocumentCardPrefab()
        {
            GameObject root = CreateUiObject(
                "DocumentSheetCard",
                typeof(Image),
                typeof(Button),
                typeof(LayoutElement),
                typeof(DocumentSheetCardView));
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(0f, 150f);
            Image background = root.GetComponent<Image>();
            background.color = PaperLight;
            Button button = root.GetComponent<Button>();
            button.targetGraphic = background;
            LayoutElement layout = root.GetComponent<LayoutElement>();
            layout.minHeight = 150f;
            layout.preferredHeight = 150f;

            GameObject accent = CreateUiObject("BindingAccent", typeof(Image));
            accent.transform.SetParent(root.transform, false);
            SetLeftStretch(accent.GetComponent<RectTransform>(), 0f, 8f);
            accent.GetComponent<Image>().color = Active;
            accent.GetComponent<Image>().raycastTarget = false;

            TMP_Text publication = CreateText(
                root.transform,
                "PublicationText",
                "REGIONAL DAILY",
                17f,
                TextAlignmentOptions.TopLeft,
                MutedInk,
                FontStyles.Bold);
            SetTopStretch(publication.rectTransform, 24f, 15f, 160f, 25f);

            TMP_Text title = CreateText(
                root.transform,
                "TitleText",
                "Document title",
                24f,
                TextAlignmentOptions.TopLeft,
                Ink,
                FontStyles.Bold);
            SetTopStretch(title.rectTransform, 24f, 45f, 170f, 55f);
            title.enableAutoSizing = true;
            title.fontSizeMin = 17f;
            title.fontSizeMax = 24f;

            TMP_Text metadata = CreateText(
                root.transform,
                "MetadataText",
                "DESK / EDITION",
                13f,
                TextAlignmentOptions.BottomLeft,
                MutedInk);
            SetBottomStretch(metadata.rectTransform, 24f, 13f, 170f, 23f);

            TMP_Text status = CreateText(
                root.transform,
                "StatusText",
                "UNREVIEWED",
                14f,
                TextAlignmentOptions.Center,
                Color.white,
                FontStyles.Bold);
            GameObject statusRoot = CreateUiObject("StatusRoot", typeof(Image));
            statusRoot.transform.SetParent(root.transform, false);
            SetRightCenter(statusRoot.GetComponent<RectTransform>(), 20f, 136f, 42f);
            statusRoot.GetComponent<Image>().color = Inactive;
            status.transform.SetParent(statusRoot.transform, false);
            Stretch(status.rectTransform);

            GameObject stampRoot = CreateUiObject("PrintedStamp", typeof(CanvasGroup), typeof(Image));
            stampRoot.transform.SetParent(root.transform, false);
            SetRightCenter(stampRoot.GetComponent<RectTransform>(), 22f, 132f, 56f);
            stampRoot.GetComponent<Image>().color = new Color32(245, 226, 218, 245);
            stampRoot.GetComponent<Image>().raycastTarget = false;
            stampRoot.transform.localRotation = Quaternion.Euler(0f, 0f, -7f);
            TMP_Text stampText = CreateText(
                stampRoot.transform,
                "Label",
                "PRINTED",
                20f,
                TextAlignmentOptions.Center,
                Stamp,
                FontStyles.Bold);
            Stretch(stampText.rectTransform);
            stampRoot.GetComponent<CanvasGroup>().alpha = 0f;
            stampRoot.SetActive(false);

            SerializedObject so = new SerializedObject(root.GetComponent<DocumentSheetCardView>());
            SetObject(so, "button", button);
            SetObject(so, "publicationText", publication);
            SetObject(so, "titleText", title);
            SetObject(so, "metadataText", metadata);
            SetObject(so, "statusText", status);
            SetObject(so, "printedStamp", stampRoot.GetComponent<CanvasGroup>());
            SetObject(so, "printedStampTransform", stampRoot.GetComponent<RectTransform>());
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, DocumentCardPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void BuildDocumentsWindowPrefab()
        {
            GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AppWindowPath);
            if (basePrefab == null)
            {
                Debug.LogError("Phase 13 requires the existing AppWindow prefab.");
                return;
            }
            GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            root.name = "DocumentsWindow";
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(1180f, 780f);
            Transform title = root.transform.Find("TitleBar/Title");
            if (title != null) title.GetComponent<TMP_Text>().text = "DOCUMENTS";
            Transform contentRoot = root.transform.Find("ContentRoot");
            Transform placeholder = contentRoot?.Find("ContentPlaceholder");
            if (placeholder != null) UnityEngine.Object.DestroyImmediate(placeholder.gameObject);

            BuildListView(contentRoot);
            BuildEditorView(contentRoot);
            SerializedObject windowSo = new SerializedObject(root.GetComponent<AppWindow>());
            windowSo.FindProperty("openOnStart").boolValue = false;
            windowSo.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, DocumentsWindowPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void BuildListView(Transform parent)
        {
            GameObject list = CreateUiObject("DocumentListRoot", typeof(Image));
            list.transform.SetParent(parent, false);
            Stretch(list.GetComponent<RectTransform>());
            list.GetComponent<Image>().color = Panel;
            list.GetComponent<Image>().raycastTarget = false;

            TMP_Text heading = CreateText(
                list.transform,
                "SectionTitle",
                "TODAY'S MATERIAL",
                25f,
                TextAlignmentOptions.MidlineLeft,
                Ink,
                FontStyles.Bold);
            SetTopStretch(heading.rectTransform, 24f, 18f, 24f, 40f);

            GameObject scrollRoot = CreateUiObject("CardsScroll", typeof(Image), typeof(ScrollRect));
            scrollRoot.transform.SetParent(list.transform, false);
            SetStretchInsets(scrollRoot.GetComponent<RectTransform>(), 22f, 72f, 22f, 20f);
            scrollRoot.GetComponent<Image>().color = Paper;
            GameObject viewport = CreateUiObject("Viewport", typeof(Image), typeof(Mask));
            viewport.transform.SetParent(scrollRoot.transform, false);
            Stretch(viewport.GetComponent<RectTransform>());
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;
            GameObject content = CreateUiObject(
                "CardsContent",
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            ConfigureTopContent(content.GetComponent<RectTransform>());
            VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 16, 16);
            layout.spacing = 14f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ScrollRect scroll = scrollRoot.GetComponent<ScrollRect>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = content.GetComponent<RectTransform>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            TMP_Text empty = CreateText(
                list.transform,
                "EmptyText",
                "DOCUMENT REVIEW IS NOT ACTIVE TODAY.",
                21f,
                TextAlignmentOptions.Center,
                MutedInk,
                FontStyles.Italic);
            SetStretchInsets(empty.rectTransform, 80f, 120f, 80f, 80f);
        }

        private static void BuildEditorView(Transform parent)
        {
            GameObject editor = CreateUiObject("DocumentEditorRoot", typeof(Image));
            editor.transform.SetParent(parent, false);
            Stretch(editor.GetComponent<RectTransform>());
            editor.GetComponent<Image>().color = Panel;
            editor.SetActive(false);

            GameObject toolbar = CreateUiObject("ToolsPanel", typeof(Image));
            toolbar.transform.SetParent(editor.transform, false);
            SetStretchInsets(toolbar.GetComponent<RectTransform>(), 16f, 18f, 990f, 76f);
            toolbar.GetComponent<Image>().color = new Color32(180, 184, 172, 255);
            TMP_Text tools = CreateText(
                toolbar.transform,
                "ToolsTitle",
                "TOOLS",
                19f,
                TextAlignmentOptions.Center,
                Ink,
                FontStyles.Bold);
            SetTopStretch(tools.rectTransform, 12f, 13f, 12f, 28f);
            CreateToolButton(toolbar.transform, "PencilButton", "PENCIL", 58f);
            CreateToolButton(toolbar.transform, "RedactionButton", "REDACT", 150f);
            CreateToolButton(toolbar.transform, "RevertButton", "REVERT", 242f);

            TMP_Text editorTitle = CreateText(
                editor.transform,
                "EditorLabel",
                "NEWSPAPER DRAFT",
                19f,
                TextAlignmentOptions.MidlineLeft,
                Ink,
                FontStyles.Bold);
            SetTopStretch(editorTitle.rectTransform, 190f, 20f, 190f, 38f);
            Button print = CreateButton(editor.transform, "PrintButton", "PRINT", Active, Color.white);
            SetTopRight(print.GetComponent<RectTransform>(), 20f, 14f, 142f, 48f);
            Button back = CreateButton(editor.transform, "BackButton", "BACK TO DOCUMENTS", Inactive, Color.white);
            SetBottomLeft(back.GetComponent<RectTransform>(), 18f, 14f, 160f, 48f);

            GameObject paperScroll = CreateUiObject("PaperScroll", typeof(Image), typeof(ScrollRect));
            paperScroll.transform.SetParent(editor.transform, false);
            SetStretchInsets(paperScroll.GetComponent<RectTransform>(), 190f, 72f, 20f, 74f);
            paperScroll.GetComponent<Image>().color = PaperLight;
            GameObject viewport = CreateUiObject("Viewport", typeof(Image), typeof(Mask));
            viewport.transform.SetParent(paperScroll.transform, false);
            Stretch(viewport.GetComponent<RectTransform>());
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;
            viewport.AddComponent<DocumentCursorRegion>();
            GameObject content = CreateUiObject(
                "PaperContent",
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            ConfigureTopContent(content.GetComponent<RectTransform>());
            VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(46, 46, 36, 46);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_Text publication = CreateFlowingText(
                content.transform,
                "PublicationText",
                "PUBLICATION",
                16f,
                TextAlignmentOptions.Center,
                MutedInk,
                FontStyles.Bold);
            TMP_Text title = CreateFlowingText(
                content.transform,
                "TitleText",
                "Document Title",
                30f,
                TextAlignmentOptions.Center,
                Ink,
                FontStyles.Bold);
            title.enableAutoSizing = true;
            title.fontSizeMin = 21f;
            title.fontSizeMax = 30f;
            TMP_Text metadata = CreateFlowingText(
                content.transform,
                "MetadataText",
                "DESK / EDITION",
                13f,
                TextAlignmentOptions.Center,
                MutedInk);
            GameObject divider = CreateUiObject("Divider", typeof(Image), typeof(LayoutElement));
            divider.transform.SetParent(content.transform, false);
            divider.GetComponent<Image>().color = MutedInk;
            LayoutElement dividerLayout = divider.GetComponent<LayoutElement>();
            dividerLayout.minHeight = 1f;
            dividerLayout.preferredHeight = 1f;
            TMP_Text body = CreateFlowingText(
                content.transform,
                "DocumentBodyText",
                "Document body",
                23f,
                TextAlignmentOptions.TopLeft,
                Ink);
            body.lineSpacing = 11f;
            body.raycastTarget = true;
            InteractiveDocumentTextView textView = body.gameObject.AddComponent<InteractiveDocumentTextView>();
            SerializedObject textSo = new SerializedObject(textView);
            SetObject(textSo, "documentText", body);
            textSo.ApplyModifiedPropertiesWithoutUndo();

            ScrollRect scroll = paperScroll.GetComponent<ScrollRect>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = content.GetComponent<RectTransform>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
        }

        private static void CreateToolButton(Transform parent, string name, string label, float top)
        {
            Button button = CreateButton(parent, name, label, Inactive, Color.white);
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(12f, -top - 72f);
            rect.offsetMax = new Vector2(-12f, -top);
        }

        private static void UpgradeNotebookPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(NotebookWindowPath);
            try
            {
                Transform tabs = root.transform.Find("ContentRoot/NotebookTabBar");
                Transform pages = root.transform.Find("ContentRoot/NotebookPages");
                if (tabs == null || pages == null)
                {
                    Debug.LogError("Phase 13 requires the Phase 12.5 Notebook hierarchy.");
                    return;
                }
                RemoveChild(tabs, "ShoppingListButton");
                RemoveChild(pages, "ShoppingListPage");
                Transform restricted = tabs.Find("RestrictedWordsButton");
                if (restricted == null)
                    restricted = CreateNotebookTab(tabs, "RestrictedWordsButton", "RESTRICTED WORDS").transform;
                EnsureNotificationBadge(
                    tabs.Find("DirectivesButton"),
                    "DirectivesNotificationBadge");
                EnsureNotificationBadge(restricted, "RestrictedWordsNotificationBadge");
                EnsureNotificationBadge(
                    tabs.Find("StateButton"),
                    "NarrativeNotificationBadge");
                Transform restrictedPage = pages.Find("RestrictedWordsPage");
                if (restrictedPage == null)
                    restrictedPage = CreateTextPage(
                        pages,
                        "RestrictedWordsPage",
                        "RestrictedWordsText",
                        "TODAY'S LANGUAGE POLICY HAS NOT BEEN RECORDED.\n\nRead the current Ministry directive.").transform;

                SetLabel(tabs.Find("DirectivesButton"), "DIRECTIVES");
                SetLabel(restricted, "RESTRICTED WORDS");
                SetLabel(tabs.Find("StateButton"), "STATE");
                SetLabel(tabs.Find("PersonalButton"), "PERSONAL");
                SetSibling(tabs.Find("DirectivesButton"), 0);
                SetSibling(restricted, 1);
                SetSibling(tabs.Find("StateButton"), 2);
                SetSibling(tabs.Find("PersonalButton"), 3);
                SetSibling(pages.Find("DirectivesPage"), 0);
                SetSibling(restrictedPage, 1);
                SetSibling(pages.Find("StatePage"), 2);
                SetSibling(pages.Find("PersonalPage"), 3);
                PrefabUtility.SaveAsPrefabAsset(root, NotebookWindowPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpgradeMailPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(MailWindowPath);
            try
            {
                Transform categoryBar = root.transform.Find(
                    "ContentRoot/MailLayout/InboxPanel/CategoryBar");
                if (categoryBar == null)
                {
                    Debug.LogError("Phase 13.1 requires the existing Mail category bar.");
                    return;
                }

                EnsureNotificationBadge(
                    categoryBar.Find("GeneralButton"),
                    "GeneralNotificationBadge");
                EnsureNotificationBadge(
                    categoryBar.Find("ImportantButton"),
                    "ImportantNotificationBadge");
                PrefabUtility.SaveAsPrefabAsset(root, MailWindowPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpgradeBrowserPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(BrowserWindowPath);
            try
            {
                RebuildIncomingReport(root.transform);
                RestyleBrowserEditor(root.transform);
                Transform publish = root.transform.Find(
                    "ContentRoot/BrowserContent/TabContent/EditorRoot/" +
                    "EditorScroll/Viewport/Content/PublishButton");
                PublishButtonView view = publish?.GetComponent<PublishButtonView>();
                if (publish == null || view == null)
                {
                    Debug.LogError("Phase 13.1 requires the existing Browser Publish button.");
                    return;
                }

                SerializedObject so = new SerializedObject(view);
                SetObject(
                    so,
                    "incompleteVisualImage",
                    publish.Find("DisabledVisual")?.GetComponent<Image>());
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, BrowserWindowPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void RestyleBrowserEditor(Transform browserWindow)
        {
            Transform editorScroll = browserWindow.Find(
                "ContentRoot/BrowserContent/TabContent/EditorRoot/EditorScroll");
            Transform content = editorScroll?.Find("Viewport/Content");
            Transform sectionContainer = content?.Find("SectionContainer");
            Transform publish = content?.Find("PublishButton");
            if (editorScroll == null || content == null || sectionContainer == null || publish == null)
            {
                Debug.LogError("Editor visual redesign requires the existing authored Editor hierarchy.");
                return;
            }

            Image scrollBackground = editorScroll.GetComponent<Image>();
            if (scrollBackground != null)
                scrollBackground.color = new Color32(235, 232, 214, 255);
            ScrollRect scrollRect = editorScroll.GetComponent<ScrollRect>();
            if (scrollRect != null)
                scrollRect.scrollSensitivity = 32f;

            VerticalLayoutGroup contentLayout = content.GetComponent<VerticalLayoutGroup>();
            if (contentLayout != null)
            {
                contentLayout.padding = new RectOffset(18, 18, 14, 18);
                contentLayout.spacing = 12f;
            }
            VerticalLayoutGroup sectionsLayout = sectionContainer.GetComponent<VerticalLayoutGroup>();
            if (sectionsLayout != null)
                sectionsLayout.spacing = 12f;

            TMP_Text progress = content.Find("ProgressText")?.GetComponent<TMP_Text>();
            if (progress != null)
            {
                progress.fontSize = 16f;
                progress.fontStyle = FontStyles.Bold;
                progress.color = new Color32(70, 77, 75, 255);
                LayoutElement progressLayout = progress.GetComponent<LayoutElement>();
                if (progressLayout != null) progressLayout.preferredHeight = 27f;
            }

            LayoutElement publishLayout = publish.GetComponent<LayoutElement>();
            if (publishLayout != null) publishLayout.preferredHeight = 60f;
            Image disabled = publish.Find("DisabledVisual")?.GetComponent<Image>();
            Image enabled = publish.Find("EnabledVisual")?.GetComponent<Image>();
            TMP_Text label = publish.Find("Label")?.GetComponent<TMP_Text>();
            if (disabled != null) disabled.color = new Color32(126, 132, 130, 255);
            if (enabled != null) enabled.color = new Color32(76, 124, 91, 255);
            if (label != null)
            {
                label.fontSize = 22f;
                label.fontStyle = FontStyles.Bold;
            }
        }

        private static void BuildChoiceOptionPrefab()
        {
            GameObject root = CreateUiObject(
                "ChoiceOption",
                typeof(Image),
                typeof(Button),
                typeof(LayoutElement),
                typeof(ChoiceOptionView));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(300f, 128f);
            Image clickSurface = root.GetComponent<Image>();
            clickSurface.color = Color.clear;

            LayoutElement rootLayout = root.GetComponent<LayoutElement>();
            rootLayout.minWidth = 0f;
            rootLayout.preferredWidth = 0f;
            rootLayout.flexibleWidth = 1f;
            rootLayout.minHeight = 128f;
            rootLayout.preferredHeight = 128f;
            rootLayout.flexibleHeight = 0f;

            GameObject unselected = CreateChoiceCardVisual(
                root.transform,
                "UnselectedVisual",
                new Color32(239, 236, 225, 255),
                new Color32(169, 169, 156, 255),
                new Color32(116, 120, 114, 255),
                false);
            GameObject selected = CreateChoiceCardVisual(
                root.transform,
                "SelectedVisual",
                new Color32(225, 234, 216, 255),
                new Color32(111, 145, 105, 255),
                new Color32(42, 77, 91, 255),
                true);
            selected.SetActive(false);

            GameObject textRoot = CreateUiObject("TextRoot");
            textRoot.transform.SetParent(root.transform, false);
            SetStretchInsets(textRoot.GetComponent<RectTransform>(), 52f, 13f, 15f, 13f);

            TMP_Text display = CreateText(
                textRoot.transform,
                "DisplayText",
                "Choice display text",
                17f,
                TextAlignmentOptions.TopLeft,
                new Color32(37, 45, 48, 255),
                FontStyles.Bold);
            SetTopStretch(display.rectTransform, 0f, 0f, 0f, 64f);
            TMP_Text hint = CreateText(
                textRoot.transform,
                "PlayerHintText",
                "Authored player hint remains visible.",
                14f,
                TextAlignmentOptions.TopLeft,
                new Color32(75, 79, 76, 255));
            SetTopStretch(hint.rectTransform, 0f, 67f, 0f, 35f);
            display.textWrappingMode = TextWrappingModes.Normal;
            hint.textWrappingMode = TextWrappingModes.Normal;
            display.enableAutoSizing = true;
            display.fontSizeMin = 9f;
            display.fontSizeMax = 17f;
            display.overflowMode = TextOverflowModes.Ellipsis;
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 9f;
            hint.fontSizeMax = 14f;
            hint.overflowMode = TextOverflowModes.Ellipsis;

            Button button = root.GetComponent<Button>();
            button.targetGraphic = clickSurface;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color32(235, 240, 229, 255);
            colors.pressedColor = new Color32(215, 223, 210, 255);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            SerializedObject so = new SerializedObject(root.GetComponent<ChoiceOptionView>());
            SetObject(so, "button", button);
            SetObject(so, "displayText", display);
            SetObject(so, "playerHintText", hint);
            SetObject(so, "selectedVisual", selected);
            SetObject(so, "unselectedVisual", unselected);
            SetObject(so, "animatedRoot", rootRect);
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, ChoiceOptionPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static GameObject CreateChoiceCardVisual(
            Transform parent,
            string name,
            Color background,
            Color border,
            Color indicator,
            bool selected)
        {
            GameObject visual = CreateUiObject(name, typeof(Image), typeof(LayoutElement));
            visual.transform.SetParent(parent, false);
            Stretch(visual.GetComponent<RectTransform>());
            Image frameImage = visual.GetComponent<Image>();
            frameImage.color = Color.clear;
            frameImage.raycastTarget = false;
            visual.GetComponent<LayoutElement>().ignoreLayout = true;

            GameObject fill = CreateUiObject("CardFill", typeof(Image));
            fill.transform.SetParent(visual.transform, false);
            SetStretchInsets(fill.GetComponent<RectTransform>(), 1.5f, 1.5f, 1.5f, 1.5f);
            Image fillImage = fill.GetComponent<Image>();
            fillImage.color = background;
            fillImage.raycastTarget = false;

            CreateChoiceCardBorder(visual.transform, "BorderTop", border,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -1.5f), new Vector2(0f, 0f));
            CreateChoiceCardBorder(visual.transform, "BorderBottom", border,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 1.5f));
            CreateChoiceCardBorder(visual.transform, "BorderLeft", border,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(1.5f, 0f));
            CreateChoiceCardBorder(visual.transform, "BorderRight", border,
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-1.5f, 0f), new Vector2(0f, 0f));

            Sprite circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            GameObject outer = CreateUiObject("OuterCircle", typeof(Image));
            outer.transform.SetParent(visual.transform, false);
            SetLeftCenter(outer.GetComponent<RectTransform>(), 25f, 22f, 22f);
            Image outerImage = outer.GetComponent<Image>();
            outerImage.sprite = circle;
            outerImage.color = selected ? new Color32(66, 91, 99, 255) : indicator;
            outerImage.raycastTarget = false;

            GameObject center = CreateUiObject("CircleCutout", typeof(Image));
            center.transform.SetParent(visual.transform, false);
            SetLeftCenter(center.GetComponent<RectTransform>(), 25f, 16f, 16f);
            Image centerImage = center.GetComponent<Image>();
            centerImage.sprite = circle;
            centerImage.color = background;
            centerImage.raycastTarget = false;
            if (selected)
            {
                GameObject dot = CreateUiObject("InnerDot", typeof(Image));
                dot.transform.SetParent(visual.transform, false);
                SetLeftCenter(dot.GetComponent<RectTransform>(), 25f, 9f, 9f);
                Image dotImage = dot.GetComponent<Image>();
                dotImage.sprite = circle;
                dotImage.color = indicator;
                dotImage.raycastTarget = false;
            }
            return visual;
        }

        private static void CreateChoiceCardBorder(
            Transform parent,
            string name,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            GameObject border = CreateUiObject(name, typeof(Image));
            border.transform.SetParent(parent, false);
            RectTransform rect = border.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            Image image = border.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static void BuildEditorSectionPrefab()
        {
            GameObject root = CreateUiObject(
                "EditorSection",
                typeof(Image),
                typeof(Shadow),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter),
                typeof(LayoutElement),
                typeof(EditorSectionView));
            Image panel = root.GetComponent<Image>();
            panel.color = new Color32(242, 239, 225, 255);
            Shadow shadow = root.GetComponent<Shadow>();
            shadow.effectColor = new Color32(73, 75, 69, 35);
            shadow.effectDistance = new Vector2(2f, -2f);
            LayoutElement rootElement = root.GetComponent<LayoutElement>();
            rootElement.minHeight = 164f;
            VerticalLayoutGroup group = root.GetComponent<VerticalLayoutGroup>();
            group.padding = new RectOffset(18, 18, 14, 16);
            group.spacing = 10f;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = true;
            group.childForceExpandHeight = false;
            root.GetComponent<ContentSizeFitter>().verticalFit =
                ContentSizeFitter.FitMode.PreferredSize;

            GameObject highlight = CreateUiObject(
                "GuidanceHighlight",
                typeof(Image),
                typeof(CanvasGroup),
                typeof(LayoutElement));
            highlight.transform.SetParent(root.transform, false);
            Stretch(highlight.GetComponent<RectTransform>());
            highlight.GetComponent<Image>().color = new Color32(225, 170, 55, 125);
            highlight.GetComponent<Image>().raycastTarget = false;
            highlight.GetComponent<CanvasGroup>().alpha = 0f;
            highlight.GetComponent<LayoutElement>().ignoreLayout = true;

            GameObject header = CreateUiObject("SectionHeader", typeof(LayoutElement));
            header.transform.SetParent(root.transform, false);
            header.GetComponent<LayoutElement>().preferredHeight = 31f;
            TMP_Text title = CreateText(
                header.transform,
                "SectionTitleText",
                "SECTION",
                20f,
                TextAlignmentOptions.MidlineLeft,
                new Color32(42, 65, 78, 255),
                FontStyles.Bold);
            Stretch(title.rectTransform);

            GameObject choices = CreateUiObject(
                "ChoiceContainer",
                typeof(HorizontalLayoutGroup),
                typeof(LayoutElement));
            choices.transform.SetParent(root.transform, false);
            HorizontalLayoutGroup choiceLayout = choices.GetComponent<HorizontalLayoutGroup>();
            choiceLayout.spacing = 14f;
            choiceLayout.childControlWidth = true;
            choiceLayout.childControlHeight = true;
            choiceLayout.childForceExpandWidth = true;
            choiceLayout.childForceExpandHeight = false;
            LayoutElement choicesElement = choices.GetComponent<LayoutElement>();
            choicesElement.minHeight = 128f;
            choicesElement.preferredHeight = 128f;
            choicesElement.flexibleHeight = 0f;

            SerializedObject so = new SerializedObject(root.GetComponent<EditorSectionView>());
            SetObject(so, "sectionTitle", title);
            SetObject(so, "choiceContainer", choices.GetComponent<RectTransform>());
            SetObject(so, "guidanceHighlight", highlight.GetComponent<CanvasGroup>());
            SetObject(so, "animatedRoot", root.GetComponent<RectTransform>());
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, EditorSectionPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void RebuildIncomingReport(Transform browserWindow)
        {
            Transform tabContent = browserWindow.Find("ContentRoot/BrowserContent/TabContent");
            if (tabContent == null)
            {
                Debug.LogError("Incoming Report A4 redesign requires Browser TabContent.");
                return;
            }

            Transform oldRoot = tabContent.Find("IncomingReportRoot");
            int siblingIndex = oldRoot == null ? 0 : oldRoot.GetSiblingIndex();
            if (oldRoot != null)
                UnityEngine.Object.DestroyImmediate(oldRoot.gameObject);

            GameObject incoming = CreateUiObject("IncomingReportRoot", typeof(CanvasGroup));
            incoming.transform.SetParent(tabContent, false);
            incoming.transform.SetSiblingIndex(siblingIndex);
            Stretch(incoming.GetComponent<RectTransform>());

            GameObject reportContent = CreateUiObject("ReportContent");
            reportContent.transform.SetParent(incoming.transform, false);
            Stretch(reportContent.GetComponent<RectTransform>());

            TMP_Text progress = CreateText(
                reportContent.transform,
                "ProgressText",
                "REPORT 1 / 1",
                14f,
                TextAlignmentOptions.MidlineLeft,
                MutedInk,
                FontStyles.Bold);
            SetTopStretch(progress.rectTransform, 22f, 10f, 22f, 26f);

            GameObject scrollRoot = CreateUiObject("ReportScroll", typeof(Image), typeof(ScrollRect));
            scrollRoot.transform.SetParent(reportContent.transform, false);
            SetStretchInsets(scrollRoot.GetComponent<RectTransform>(), 12f, 42f, 12f, 12f);
            Image scrollBackground = scrollRoot.GetComponent<Image>();
            scrollBackground.color = new Color32(205, 202, 183, 255);

            GameObject viewport = CreateUiObject("Viewport", typeof(Image), typeof(Mask));
            viewport.transform.SetParent(scrollRoot.transform, false);
            Stretch(viewport.GetComponent<RectTransform>());
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;

            GameObject scrollContent = CreateUiObject(
                "ScrollContent",
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            scrollContent.transform.SetParent(viewport.transform, false);
            ConfigureTopContent(scrollContent.GetComponent<RectTransform>());
            VerticalLayoutGroup scrollLayout = scrollContent.GetComponent<VerticalLayoutGroup>();
            scrollLayout.padding = new RectOffset(24, 24, 24, 30);
            scrollLayout.childAlignment = TextAnchor.UpperCenter;
            scrollLayout.childControlWidth = false;
            scrollLayout.childControlHeight = true;
            scrollLayout.childForceExpandWidth = false;
            scrollLayout.childForceExpandHeight = false;
            scrollContent.GetComponent<ContentSizeFitter>().verticalFit =
                ContentSizeFitter.FitMode.PreferredSize;

            GameObject paper = CreateUiObject(
                "ReportPaper",
                typeof(Image),
                typeof(Shadow),
                typeof(VerticalLayoutGroup),
                typeof(LayoutElement),
                typeof(ContentSizeFitter));
            paper.transform.SetParent(scrollContent.transform, false);
            RectTransform paperRect = paper.GetComponent<RectTransform>();
            paperRect.anchorMin = new Vector2(0.5f, 1f);
            paperRect.anchorMax = new Vector2(0.5f, 1f);
            paperRect.pivot = new Vector2(0.5f, 1f);
            paperRect.sizeDelta = new Vector2(700f, 990f);
            Image paperImage = paper.GetComponent<Image>();
            paperImage.color = new Color32(242, 238, 226, 255);
            paperImage.raycastTarget = false;
            Shadow shadow = paper.GetComponent<Shadow>();
            shadow.effectColor = new Color32(35, 39, 37, 58);
            shadow.effectDistance = new Vector2(6f, -7f);
            shadow.useGraphicAlpha = true;
            LayoutElement paperElement = paper.GetComponent<LayoutElement>();
            paperElement.minWidth = 700f;
            paperElement.preferredWidth = 700f;
            paperElement.minHeight = 990f;
            VerticalLayoutGroup paperLayout = paper.GetComponent<VerticalLayoutGroup>();
            paperLayout.padding = new RectOffset(0, 0, 36, 36);
            paperLayout.spacing = 12f;
            paperLayout.childControlWidth = true;
            paperLayout.childControlHeight = true;
            paperLayout.childForceExpandWidth = true;
            paperLayout.childForceExpandHeight = false;
            paper.GetComponent<ContentSizeFitter>().verticalFit =
                ContentSizeFitter.FitMode.PreferredSize;

            BuildReportHeader(paper.transform, LoadPrimarySprite(MinistryEmblemPath));
            BuildReportMainContent(paper.transform);

            BuildSignatoryArea(paper.transform, LoadPrimarySprite(MinistrySealPath));

            BuildReportFooter(paper.transform);

            ScrollRect scroll = scrollRoot.GetComponent<ScrollRect>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = scrollContent.GetComponent<RectTransform>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32f;

            TMP_Text empty = CreateText(
                incoming.transform,
                "EmptyState",
                "ALL ASSIGNED REPORTS PROCESSED",
                26f,
                TextAlignmentOptions.Center,
                MutedInk,
                FontStyles.Bold);
            SetStretchInsets(empty.rectTransform, 80f, 80f, 80f, 80f);
        }

        private static void BuildReportHeader(Transform paper, Sprite emblemSprite)
        {
            GameObject header = CreateUiObject("HeaderRoot", typeof(LayoutElement));
            header.transform.SetParent(paper, false);
            header.GetComponent<LayoutElement>().preferredHeight = 376f;

            GameObject emblem = CreateUiObject("EmblemImage", typeof(Image));
            emblem.transform.SetParent(header.transform, false);
            SetTopCenter(emblem.GetComponent<RectTransform>(), 8f, 192f, 192f);
            Image emblemImage = emblem.GetComponent<Image>();
            emblemImage.sprite = emblemSprite;
            emblemImage.color = emblemSprite == null
                ? new Color32(88, 92, 87, 120)
                : Color.white;
            emblemImage.preserveAspect = true;
            emblemImage.raycastTarget = false;

            TMP_Text ministry = CreateText(
                header.transform,
                "MinistryNameText",
                "MINISTRY OF TRUTH",
                21f,
                TextAlignmentOptions.Center,
                new Color32(35, 35, 32, 255),
                FontStyles.Bold);
            SetTopStretch(ministry.rectTransform, 120f, 214f, 120f, 28f);

            TMP_Text country = CreateText(
                header.transform,
                "CountryNameText",
                "DEMOCRATIC REPUBLIC OF KURVASTAN",
                16f,
                TextAlignmentOptions.Center,
                new Color32(45, 45, 42, 255));
            SetTopStretch(country.rectTransform, 100f, 246f, 100f, 24f);

            TMP_Text internalLabel = CreateText(
                header.transform,
                "InternalReportLabelText",
                "INTERNAL REPORT",
                23f,
                TextAlignmentOptions.Center,
                new Color32(30, 30, 28, 255),
                FontStyles.Bold);
            SetTopStretch(internalLabel.rectTransform, 140f, 302f, 140f, 34f);

            BuildClassificationStamp(header.transform);
        }

        private static void BuildClassificationStamp(Transform header)
        {
            GameObject stamp = CreateUiObject("ClassificationStamp");
            stamp.transform.SetParent(header, false);
            RectTransform rect = stamp.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.one;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-42f, -30f);
            rect.sizeDelta = new Vector2(142f, 58f);
            rect.localRotation = Quaternion.Euler(0f, 0f, -6f);

            Color stampColor = new Color32(47, 49, 47, 178);
            CreateStampBorder(stamp.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 0f), stampColor);
            CreateStampBorder(stamp.transform, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 2f), stampColor);
            CreateStampBorder(stamp.transform, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(2f, 0f), stampColor);
            CreateStampBorder(stamp.transform, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-2f, 0f), new Vector2(0f, 0f), stampColor);

            TMP_Text stampText = CreateText(
                stamp.transform,
                "ClassificationStampText",
                "RESTRICTED\nCLASSIFIED",
                15f,
                TextAlignmentOptions.Center,
                stampColor,
                FontStyles.Bold);
            SetStretchInsets(stampText.rectTransform, 6f, 5f, 6f, 5f);
            stampText.lineSpacing = -5f;
            stampText.enableAutoSizing = true;
            stampText.fontSizeMin = 8f;
            stampText.fontSizeMax = 15f;
        }

        private static void BuildReportMainContent(Transform paper)
        {
            GameObject main = CreateUiObject(
                "MainContentRoot",
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter),
                typeof(LayoutElement));
            main.transform.SetParent(paper, false);
            VerticalLayoutGroup layout = main.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(78, 78, 0, 0);
            layout.spacing = 18f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            main.GetComponent<ContentSizeFitter>().verticalFit =
                ContentSizeFitter.FitMode.PreferredSize;
            main.GetComponent<LayoutElement>().minHeight = 160f;

            TMP_Text title = CreateFlowingText(
                main.transform,
                "TitleText",
                "Report title",
                22f,
                TextAlignmentOptions.TopLeft,
                new Color32(34, 34, 31, 255),
                FontStyles.Bold);
            title.lineSpacing = 2f;

            TMP_Text body = CreateFlowingText(
                main.transform,
                "BodyText",
                "Report body",
                17f,
                TextAlignmentOptions.TopLeft,
                new Color32(42, 42, 38, 255));
            body.lineSpacing = 8f;
        }

        private static void BuildSignatoryArea(Transform paper, Sprite sealSprite)
        {
            GameObject area = CreateUiObject("SignatoryArea", typeof(LayoutElement));
            area.transform.SetParent(paper, false);
            LayoutElement areaLayout = area.GetComponent<LayoutElement>();
            // Preserves the approved whitespace and keeps this block after any
            // dynamically expanding report body and before the metadata footer.
            areaLayout.minHeight = 306f;
            areaLayout.flexibleHeight = 1f;

            GameObject root = CreateUiObject("SignatoryRoot");
            root.transform.SetParent(area.transform, false);
            SetTopRight(root.GetComponent<RectTransform>(), 58f, 56f, 320f, 190f);

            TMP_Text role = CreateText(
                root.transform,
                "SignatoryRoleText",
                "Head of the Unit for Combating Disinformation",
                15f,
                TextAlignmentOptions.TopLeft,
                new Color32(44, 44, 40, 255));
            SetTopStretch(role.rectTransform, 0f, 0f, 36f, 64f);
            role.lineSpacing = 3f;

            TMP_Text signatoryName = CreateText(
                root.transform,
                "SignatoryNameText",
                "A. Palyanytsya",
                16f,
                TextAlignmentOptions.TopLeft,
                new Color32(34, 34, 31, 255),
                FontStyles.Bold);
            SetTopStretch(signatoryName.rectTransform, 0f, 68f, 36f, 28f);

            GameObject seal = CreateUiObject("MinistrySealImage", typeof(Image));
            seal.transform.SetParent(root.transform, false);
            RectTransform sealRect = seal.GetComponent<RectTransform>();
            SetTopRight(sealRect, 0f, 10f, 174f, 174f);
            sealRect.localRotation = Quaternion.Euler(0f, 0f, -14f);
            Image sealImage = seal.GetComponent<Image>();
            sealImage.sprite = sealSprite;
            sealImage.color = new Color32(255, 255, 255, 220);
            sealImage.preserveAspect = true;
            sealImage.raycastTarget = false;
        }

        private static void BuildReportFooter(Transform paper)
        {
            GameObject footer = CreateUiObject(
                "FooterMetadataRoot",
                typeof(VerticalLayoutGroup),
                typeof(LayoutElement));
            footer.transform.SetParent(paper, false);
            VerticalLayoutGroup layout = footer.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(17, 78, 4, 4);
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            footer.GetComponent<LayoutElement>().preferredHeight = 96f;

            CreateFooterText(footer.transform, "DateText", "<b>DATE:</b>    1 August 2008");
            CreateFooterText(footer.transform, "ReportNumberText", "<b>REPORT NO:</b>    IR-08-0742");
            CreateFooterText(footer.transform, "ClassificationText", "<b>CLASSIFICATION:</b>    RESTRICTED");
        }

        private static void CreateFooterText(Transform parent, string name, string value)
        {
            TMP_Text text = CreateFlowingText(
                parent,
                name,
                value,
                14f,
                TextAlignmentOptions.MidlineLeft,
                new Color32(43, 43, 39, 255));
            text.richText = true;
        }

        private static void CreateStampBorder(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color color)
        {
            GameObject border = CreateUiObject(name, typeof(Image));
            border.transform.SetParent(parent, false);
            RectTransform rect = border.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            Image image = border.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static void WireScene()
        {
            Scene scene = SceneManager.GetSceneByPath(MainScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Additive);
            else if (scene.isDirty)
            {
                Debug.LogWarning("[ProjectTruth] Phase 13 scene wiring skipped because MainGame has unsaved changes.");
                return;
            }

            Transform main = FindRoot(scene, "MainGame");
            Transform systems = main?.Find("Systems");
            Transform canvas = main?.Find("UI/Canvas");
            RectTransform desktop = canvas?.Find("DesktopRoot") as RectTransform;
            RectTransform windows = canvas?.Find("WindowRoot") as RectTransform;
            GameSession session = systems?.GetComponentInChildren<GameSession>(true);
            if (desktop == null || windows == null || session == null)
            {
                Debug.LogError("Phase 13 could not find the MainGame Desktop foundation.");
                CloseIfNeeded(scene, opened);
                return;
            }

            AppWindow documentWindow = EnsureWindow(windows);
            DesktopAppIcon icon = EnsureDocumentsIcon(desktop, documentWindow);
            ConfigureIconPosition(desktop.Find("MailIcon") as RectTransform, new Vector2(30f, -30f));
            ConfigureIconPosition(desktop.Find("BrowserIcon") as RectTransform, new Vector2(30f, -184f));
            ConfigureIconPosition(desktop.Find("DocumentsIcon") as RectTransform, new Vector2(30f, -338f));
            ConfigureIconPosition(desktop.Find("NotebookIcon") as RectTransform, new Vector2(30f, -492f));
            WireIncomingReport(desktop, windows);
            WireBrowserEditor(desktop, windows);
            WireDocumentsController(icon, documentWindow, session);
            WireMailController(desktop, windows);
            WireNotebookController(desktop, windows, session);
            WireDayFlow(systems, windows, icon);
            WireWorkArea(windows);

            Transform bottomBar = canvas.Find("BottomSystemBar");
            Transform transition = canvas.Find("TransitionRoot");
            bottomBar?.SetAsLastSibling();
            transition?.SetAsLastSibling();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            CloseIfNeeded(scene, opened);
        }

        private static void WireIncomingReport(RectTransform desktop, RectTransform windows)
        {
            IncomingReportView view = desktop.Find("BrowserIcon")?.GetComponent<IncomingReportView>();
            Transform root = windows.Find(
                "BrowserWindow/ContentRoot/BrowserContent/TabContent/IncomingReportRoot");
            Transform reportContent = root?.Find("ReportContent");
            Transform scroll = reportContent?.Find("ReportScroll");
            Transform paper = scroll?.Find("Viewport/ScrollContent/ReportPaper");
            Transform header = paper?.Find("HeaderRoot");
            Transform main = paper?.Find("MainContentRoot");
            Transform signatory = paper?.Find("SignatoryArea/SignatoryRoot");
            Transform footer = paper?.Find("FooterMetadataRoot");
            if (view == null || reportContent == null || paper == null)
            {
                Debug.LogError("Incoming Report A4 redesign could not wire its authored scene references.");
                return;
            }

            SerializedObject so = new SerializedObject(view);
            SetObject(so, "reportContent", reportContent.gameObject);
            SetObject(so, "emptyState", root.Find("EmptyState")?.gameObject);
            SetObject(so, "progressText", reportContent.Find("ProgressText")?.GetComponent<TMP_Text>());
            SetObject(so, "emblemImage", header?.Find("EmblemImage")?.GetComponent<Image>());
            SetObject(so, "emblemSprite", LoadPrimarySprite(MinistryEmblemPath));
            SetObject(so, "ministryNameText", header?.Find("MinistryNameText")?.GetComponent<TMP_Text>());
            SetObject(so, "countryNameText", header?.Find("CountryNameText")?.GetComponent<TMP_Text>());
            SetObject(so, "internalReportLabelText", header?.Find("InternalReportLabelText")?.GetComponent<TMP_Text>());
            SetObject(so, "classificationStampText", header?.Find("ClassificationStamp/ClassificationStampText")?.GetComponent<TMP_Text>());
            SetObject(so, "metadataRoot", null);
            SetObject(so, "metadataText", null);
            SetObject(so, "titleText", main?.Find("TitleText")?.GetComponent<TMP_Text>());
            SetObject(so, "bodyText", main?.Find("BodyText")?.GetComponent<TMP_Text>());
            SetObject(so, "signatoryRoleText", signatory?.Find("SignatoryRoleText")?.GetComponent<TMP_Text>());
            SetObject(so, "signatoryNameText", signatory?.Find("SignatoryNameText")?.GetComponent<TMP_Text>());
            SetObject(so, "ministrySealImage", signatory?.Find("MinistrySealImage")?.GetComponent<Image>());
            SetObject(so, "ministrySealSprite", LoadPrimarySprite(MinistrySealPath));
            SetObject(so, "dateText", footer?.Find("DateText")?.GetComponent<TMP_Text>());
            SetObject(so, "reportNumberText", footer?.Find("ReportNumberText")?.GetComponent<TMP_Text>());
            SetObject(so, "classificationText", footer?.Find("ClassificationText")?.GetComponent<TMP_Text>());
            SetObject(so, "bodyScroll", scroll?.GetComponent<ScrollRect>());
            so.ApplyModifiedPropertiesWithoutUndo();

            BrowserController controller = desktop.Find("BrowserIcon")?.GetComponent<BrowserController>();
            if (controller == null)
            {
                Debug.LogError("Incoming Report A4 redesign could not find BrowserController.");
                return;
            }

            SerializedObject controllerSo = new SerializedObject(controller);
            SetObject(controllerSo, "incomingRoot", root.gameObject);
            SetObject(controllerSo, "incomingCanvasGroup", root.GetComponent<CanvasGroup>());
            SetObject(controllerSo, "incomingReportView", view);
            controllerSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireBrowserEditor(RectTransform desktop, RectTransform windows)
        {
            BrowserEditorView view = desktop.Find("BrowserIcon")?.GetComponent<BrowserEditorView>();
            Transform editorRoot = windows.Find(
                "BrowserWindow/ContentRoot/BrowserContent/TabContent/EditorRoot");
            Transform editorScroll = editorRoot?.Find("EditorScroll");
            Transform content = editorScroll?.Find("Viewport/Content");
            GameObject sectionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EditorSectionPath);
            GameObject choicePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChoiceOptionPath);
            if (view == null || content == null || sectionPrefab == null || choicePrefab == null)
            {
                Debug.LogError("Editor visual redesign could not wire its authored references.");
                return;
            }

            SerializedObject so = new SerializedObject(view);
            SetObject(so, "progressText", content.Find("ProgressText")?.GetComponent<TMP_Text>());
            SetObject(so, "noReportState", content.Find("NoReportState")?.gameObject);
            SetObject(so, "sectionContainer", content.Find("SectionContainer")?.GetComponent<RectTransform>());
            SetObject(so, "sectionPrefab", sectionPrefab.GetComponent<EditorSectionView>());
            SetObject(so, "choicePrefab", choicePrefab.GetComponent<ChoiceOptionView>());
            SetObject(so, "publishButton", content.Find("PublishButton")?.GetComponent<PublishButtonView>());
            SetObject(so, "editorScroll", editorScroll.GetComponent<ScrollRect>());
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static AppWindow EnsureWindow(RectTransform parent)
        {
            Transform existing = parent.Find("DocumentsWindow");
            GameObject instance = existing == null
                ? (GameObject)PrefabUtility.InstantiatePrefab(
                    AssetDatabase.LoadAssetAtPath<GameObject>(DocumentsWindowPath), parent)
                : existing.gameObject;
            instance.name = "DocumentsWindow";
            RectTransform rect = instance.GetComponent<RectTransform>();
            if (existing == null) rect.anchoredPosition = new Vector2(180f, -20f);
            SerializedObject so = new SerializedObject(instance.GetComponent<AppWindow>());
            so.FindProperty("openOnStart").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            return instance.GetComponent<AppWindow>();
        }

        private static DesktopAppIcon EnsureDocumentsIcon(RectTransform parent, AppWindow target)
        {
            Transform existing = parent.Find("DocumentsIcon");
            GameObject instance = existing == null
                ? (GameObject)PrefabUtility.InstantiatePrefab(
                    AssetDatabase.LoadAssetAtPath<GameObject>(DesktopIconPath), parent)
                : existing.gameObject;
            instance.name = "DocumentsIcon";
            DesktopAppIcon icon = instance.GetComponent<DesktopAppIcon>();
            icon.Label.text = "DOCUMENTS";
            icon.IconImage.color = new Color32(200, 195, 170, 255);
            SerializedObject so = new SerializedObject(icon);
            SetObject(so, "targetWindow", target);
            so.ApplyModifiedPropertiesWithoutUndo();
            return icon;
        }

        private static void WireDocumentsController(
            DesktopAppIcon icon,
            AppWindow window,
            GameSession session)
        {
            DocumentsController controller = icon.GetComponent<DocumentsController>();
            if (controller == null) controller = icon.gameObject.AddComponent<DocumentsController>();
            Transform content = window.transform.Find("ContentRoot");
            Transform list = content.Find("DocumentListRoot");
            Transform editor = content.Find("DocumentEditorRoot");
            Transform paper = editor.Find("PaperScroll");
            SerializedObject so = new SerializedObject(controller);
            SetObject(so, "gameSession", session);
            SetObject(so, "documentsWindow", window);
            SetObject(so, "listRoot", list.gameObject);
            SetObject(so, "cardsContent", list.Find("CardsScroll/Viewport/CardsContent").GetComponent<RectTransform>());
            GameObject cardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DocumentCardPath);
            SetObject(so, "cardPrefab", cardPrefab == null
                ? null
                : cardPrefab.GetComponent<DocumentSheetCardView>());
            SetObject(so, "listEmptyText", list.Find("EmptyText").GetComponent<TMP_Text>());
            SetObject(so, "editorRoot", editor.gameObject);
            SetObject(so, "publicationText", paper.Find("Viewport/PaperContent/PublicationText").GetComponent<TMP_Text>());
            SetObject(so, "titleText", paper.Find("Viewport/PaperContent/TitleText").GetComponent<TMP_Text>());
            SetObject(so, "metadataText", paper.Find("Viewport/PaperContent/MetadataText").GetComponent<TMP_Text>());
            SetObject(so, "documentTextView", paper.Find("Viewport/PaperContent/DocumentBodyText").GetComponent<InteractiveDocumentTextView>());
            SetObject(so, "cursorRegion", paper.Find("Viewport").GetComponent<DocumentCursorRegion>());
            SetObject(so, "documentScroll", paper.GetComponent<ScrollRect>());
            SetObject(so, "pencilButton", editor.Find("ToolsPanel/PencilButton").GetComponent<Button>());
            SetObject(so, "redactionButton", editor.Find("ToolsPanel/RedactionButton").GetComponent<Button>());
            SetObject(so, "revertButton", editor.Find("ToolsPanel/RevertButton").GetComponent<Button>());
            SetObject(so, "pencilSelectedVisual", editor.Find("ToolsPanel/PencilButton").GetComponent<Image>());
            SetObject(so, "redactionSelectedVisual", editor.Find("ToolsPanel/RedactionButton").GetComponent<Image>());
            SetObject(so, "revertSelectedVisual", editor.Find("ToolsPanel/RevertButton").GetComponent<Image>());
            SetObject(so, "printButton", editor.Find("PrintButton").GetComponent<Button>());
            SetObject(so, "backButton", editor.Find("BackButton").GetComponent<Button>());
            SetObject(so, "desktopBadge", icon.NotificationBadge);
            CursorController cursor = icon.GetComponent<CursorController>();
            if (cursor == null) cursor = icon.gameObject.AddComponent<CursorController>();
            SetObject(so, "cursorController", cursor);
            so.ApplyModifiedPropertiesWithoutUndo();

            CanvasGroup group = icon.GetComponent<CanvasGroup>();
            if (group == null) group = icon.gameObject.AddComponent<CanvasGroup>();
            DesktopAppUnlockView unlock = icon.GetComponent<DesktopAppUnlockView>();
            if (unlock == null) unlock = icon.gameObject.AddComponent<DesktopAppUnlockView>();
            SerializedObject unlockSo = new SerializedObject(unlock);
            SetObject(unlockSo, "gameSession", session);
            SetObject(unlockSo, "iconCanvasGroup", group);
            SetObject(unlockSo, "desktopIcon", icon);
            unlockSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireMailController(RectTransform desktop, RectTransform windows)
        {
            MailController controller = desktop.Find("MailIcon")?.GetComponent<MailController>();
            Transform categories = windows.Find(
                "MailWindow/ContentRoot/MailLayout/InboxPanel/CategoryBar");
            if (controller == null || categories == null) return;
            SerializedObject so = new SerializedObject(controller);
            SetObject(
                so,
                "generalCategoryBadge",
                categories.Find("GeneralButton/GeneralNotificationBadge")
                    ?.GetComponent<NotificationBadge>());
            SetObject(
                so,
                "importantCategoryBadge",
                categories.Find("ImportantButton/ImportantNotificationBadge")
                    ?.GetComponent<NotificationBadge>());
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireNotebookController(
            RectTransform desktop,
            RectTransform windows,
            GameSession session)
        {
            NotebookController controller = desktop.Find("NotebookIcon")?.GetComponent<NotebookController>();
            Transform notebook = windows.Find("NotebookWindow");
            Transform tabs = notebook?.Find("ContentRoot/NotebookTabBar");
            Transform pages = notebook?.Find("ContentRoot/NotebookPages");
            if (controller == null || tabs == null || pages == null) return;
            SerializedObject so = new SerializedObject(controller);
            SetObject(so, "gameSession", session);
            SetObject(so, "directivesButton", tabs.Find("DirectivesButton")?.GetComponent<NotebookPageButton>());
            SetObject(so, "restrictedWordsButton", tabs.Find("RestrictedWordsButton")?.GetComponent<NotebookPageButton>());
            SetObject(so, "stateButton", tabs.Find("StateButton")?.GetComponent<NotebookPageButton>());
            SetObject(so, "personalButton", tabs.Find("PersonalButton")?.GetComponent<NotebookPageButton>());
            SetObject(so, "directivesPage", pages.Find("DirectivesPage")?.gameObject);
            SetObject(so, "restrictedWordsPage", pages.Find("RestrictedWordsPage")?.gameObject);
            SetObject(so, "statePage", pages.Find("StatePage")?.gameObject);
            SetObject(so, "personalPage", pages.Find("PersonalPage")?.gameObject);
            SetObject(so, "directivesText", pages.Find("DirectivesPage/Scroll/Viewport/Content/DirectivesText")?.GetComponent<TMP_Text>());
            SetObject(so, "restrictedWordsText", pages.Find("RestrictedWordsPage/Scroll/Viewport/Content/RestrictedWordsText")?.GetComponent<TMP_Text>());
            SetObject(so, "personalText", pages.Find("PersonalPage/Scroll/Viewport/Content/PersonalText")?.GetComponent<TMP_Text>());
            SetObject(so, "directivesTabBadge", tabs.Find("DirectivesButton/DirectivesNotificationBadge")?.GetComponent<NotificationBadge>());
            SetObject(so, "restrictedWordsTabBadge", tabs.Find("RestrictedWordsButton/RestrictedWordsNotificationBadge")?.GetComponent<NotificationBadge>());
            SetObject(so, "narrativeTabBadge", tabs.Find("StateButton/NarrativeNotificationBadge")?.GetComponent<NotificationBadge>());
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireDayFlow(Transform systems, RectTransform windows, DesktopAppIcon icon)
        {
            DayFlowController flow = systems?.Find("DayFlow")?.GetComponent<DayFlowController>();
            if (flow == null) return;
            SerializedObject so = new SerializedObject(flow);
            SetObject(so, "documentsController", icon.GetComponent<DocumentsController>());
            AppWindow[] appWindows = windows.GetComponentsInChildren<AppWindow>(true);
            SerializedProperty array = so.FindProperty("applicationWindows");
            array.arraySize = appWindows.Length;
            for (int index = 0; index < appWindows.Length; index++)
                array.GetArrayElementAtIndex(index).objectReferenceValue = appWindows[index];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireWorkArea(RectTransform windows)
        {
            DesktopWorkArea area = windows.GetComponent<DesktopWorkArea>();
            if (area == null) area = windows.gameObject.AddComponent<DesktopWorkArea>();
            AppWindowDragHandle[] handles = windows.GetComponentsInChildren<AppWindowDragHandle>(true);
            SerializedObject so = new SerializedObject(area);
            SetObject(so, "workArea", windows);
            SerializedProperty array = so.FindProperty("windowDragHandles");
            array.arraySize = handles.Length;
            for (int index = 0; index < handles.Length; index++)
            {
                array.GetArrayElementAtIndex(index).objectReferenceValue = handles[index];
                SerializedObject handleSo = new SerializedObject(handles[index]);
                SetObject(handleSo, "dragBoundary", windows);
                handleSo.ApplyModifiedPropertiesWithoutUndo();
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateNotebookTab(Transform parent, string name, string label)
        {
            GameObject root = CreateUiObject(
                name,
                typeof(Image),
                typeof(Button),
                typeof(LayoutElement),
                typeof(NotebookPageButton));
            root.transform.SetParent(parent, false);
            root.GetComponent<Image>().color = Color.clear;
            GameObject unselected = CreateUiObject("UnselectedVisual", typeof(Image));
            unselected.transform.SetParent(root.transform, false);
            Stretch(unselected.GetComponent<RectTransform>());
            unselected.GetComponent<Image>().color = Inactive;
            GameObject selected = CreateUiObject("SelectedVisual", typeof(Image));
            selected.transform.SetParent(root.transform, false);
            Stretch(selected.GetComponent<RectTransform>());
            selected.GetComponent<Image>().color = Active;
            TMP_Text text = CreateText(root.transform, "Label", label, 12f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            Stretch(text.rectTransform);
            SerializedObject so = new SerializedObject(root.GetComponent<NotebookPageButton>());
            SetObject(so, "button", root.GetComponent<Button>());
            SetObject(so, "selectedVisual", selected);
            SetObject(so, "unselectedVisual", unselected);
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private static void EnsureNotificationBadge(Transform parent, string badgeName)
        {
            if (parent == null || parent.Find(badgeName) != null)
                return;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(NotificationBadgePath);
            if (prefab == null)
            {
                Debug.LogError("Phase 13.1 requires the NotificationBadge prefab.");
                return;
            }

            GameObject badge = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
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

        private static GameObject CreateTextPage(
            Transform parent,
            string pageName,
            string textName,
            string placeholder)
        {
            GameObject page = CreateUiObject(pageName);
            page.transform.SetParent(parent, false);
            Stretch(page.GetComponent<RectTransform>());
            GameObject scrollRoot = CreateUiObject("Scroll", typeof(Image), typeof(ScrollRect));
            scrollRoot.transform.SetParent(page.transform, false);
            Stretch(scrollRoot.GetComponent<RectTransform>());
            scrollRoot.GetComponent<Image>().color = new Color32(219, 214, 190, 255);
            GameObject viewport = CreateUiObject("Viewport", typeof(Image), typeof(Mask));
            viewport.transform.SetParent(scrollRoot.transform, false);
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
            CreateFlowingText(content.transform, textName, placeholder, 19f, TextAlignmentOptions.TopLeft, Ink);
            ScrollRect scroll = scrollRoot.GetComponent<ScrollRect>();
            scroll.content = content.GetComponent<RectTransform>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.horizontal = false;
            scroll.vertical = true;
            return page;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Color background,
            Color foreground)
        {
            GameObject root = CreateUiObject(name, typeof(Image), typeof(Button));
            root.transform.SetParent(parent, false);
            Image image = root.GetComponent<Image>();
            image.color = background;
            Button button = root.GetComponent<Button>();
            button.targetGraphic = image;
            TMP_Text text = CreateText(root.transform, "Label", label, 15f, TextAlignmentOptions.Center, foreground, FontStyles.Bold);
            Stretch(text.rectTransform);
            return button;
        }

        private static TMP_Text CreateFlowingText(
            Transform parent,
            string name,
            string value,
            float size,
            TextAlignmentOptions alignment,
            Color color,
            FontStyles style = FontStyles.Normal)
        {
            TMP_Text text = CreateText(parent, name, value, size, alignment, color, style);
            ContentSizeFitter fitter = text.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ConfigureTopContent(text.rectTransform);
            return text;
        }

        private static TMP_Text CreateText(
            Transform parent,
            string name,
            string value,
            float size,
            TextAlignmentOptions alignment,
            Color color,
            FontStyles style = FontStyles.Normal)
        {
            GameObject root = CreateUiObject(name, typeof(TextMeshProUGUI));
            root.transform.SetParent(parent, false);
            TextMeshProUGUI text = root.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.fontStyle = style;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static GameObject CreateUiObject(string name, params Type[] components)
        {
            Type[] all = new Type[components.Length + 1];
            all[0] = typeof(RectTransform);
            components.CopyTo(all, 1);
            return new GameObject(name, all);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void ConfigureTopContent(RectTransform rect)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }

        private static void SetStretchInsets(RectTransform rect, float left, float top, float right, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void SetTopStretch(RectTransform rect, float left, float top, float right, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void SetTopCenter(RectTransform rect, float top, float width, float height)
        {
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void SetBottomStretch(RectTransform rect, float left, float bottom, float right, float height)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, bottom + height);
        }

        private static void SetLeftStretch(RectTransform rect, float left, float width)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.offsetMin = new Vector2(left, 0f);
            rect.offsetMax = new Vector2(left + width, 0f);
        }

        private static void SetRightCenter(RectTransform rect, float right, float width, float height)
        {
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-right, 0f);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void SetLeftCenter(RectTransform rect, float left, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(left, 0f);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void SetTopRight(RectTransform rect, float right, float top, float width, float height)
        {
            rect.anchorMin = Vector2.one;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-right, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void SetBottomLeft(RectTransform rect, float left, float bottom, float width, float height)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(left, bottom);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void ConfigureIconPosition(RectTransform rect, Vector2 position)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(130f, 138f);
        }

        private static void RemoveChild(Transform parent, string name)
        {
            Transform child = parent?.Find(name);
            if (child != null) UnityEngine.Object.DestroyImmediate(child.gameObject);
        }

        private static void SetLabel(Transform button, string value)
        {
            TMP_Text label = button?.Find("Label")?.GetComponent<TMP_Text>();
            if (label != null) label.text = value;
        }

        private static void SetSibling(Transform target, int index)
        {
            target?.SetSiblingIndex(index);
        }

        private static void SetObject(SerializedObject so, string propertyName, UnityEngine.Object value)
        {
            SerializedProperty property = so.FindProperty(propertyName);
            if (property != null) property.objectReferenceValue = value;
        }

        private static Sprite LoadPrimarySprite(string path)
        {
            Sprite largest = null;
            float largestArea = -1f;
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!(asset is Sprite sprite))
                    continue;
                float area = sprite.rect.width * sprite.rect.height;
                if (area <= largestArea)
                    continue;
                largest = sprite;
                largestArea = area;
            }
            return largest;
        }

        private static Transform FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == name) return root.transform;
            return null;
        }

        private static void CloseIfNeeded(Scene scene, bool opened)
        {
            if (opened && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }
    }
}
#endif
