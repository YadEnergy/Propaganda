#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using DG.Tweening;
using ProjectTruth.Applications.Documents;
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
    public static class PhaseFourteenBuilder
    {
        private const string DataRoot = "Assets/_Project/Data/Campaign/Newspaper";
        private const string TopNewsRoot = DataRoot + "/TopNews";
        private const string ContentPath = DataRoot + "/NewspaperContent.asset";
        private const string PrefabRoot = "Assets/_Project/Prefabs/Newspaper";
        private const string ViewPath = PrefabRoot + "/NewspaperView.prefab";
        private const string TopNewsPath = PrefabRoot + "/TopNewsBlock.prefab";
        private const string ArticlePath = PrefabRoot + "/PlayerArticleBlock.prefab";
        private const string CurrencyPath = PrefabRoot + "/CurrencyRow.prefab";
        private const string WeatherPath = PrefabRoot + "/WeatherBlock.prefab";
        private const string CtaPath = PrefabRoot + "/CallToActionBlock.prefab";
        private const string ChoiceOptionPath = "Assets/_Project/Prefabs/Applications/ChoiceOption.prefab";
        private const string ScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string EmblemPath = "Assets/_Project/Art/Міністерство.png";

        private static readonly Color Paper = new Color32(226, 215, 185, 255);
        private static readonly Color PaperLight = new Color32(238, 230, 207, 255);
        private static readonly Color Ink = new Color32(42, 36, 29, 255);
        private static readonly Color MutedInk = new Color32(88, 76, 62, 255);
        private static readonly Color Burgundy = new Color32(108, 45, 35, 255);
        private static readonly Color DarkBackdrop = new Color32(13, 18, 18, 245);
        private const float NewspaperRuleThickness = 1.5f;

        private sealed class StorySeed
        {
            public string Id;
            public string AssetName;
            public string Title;
            public string Subheadline;
            public string Body;
        }

        private static readonly StorySeed[] Stories =
        {
            Story("industrial_plan", "Industrial Plan Advances Across the Republic",
                "Ministry figures point to renewed strength in strategic production.",
                "The Council of Ministers announced a renewed stage of the national industrial plan. Priority rail deliveries and coordinated maintenance are expected to increase output in key districts. Citizens were reminded that discipline, patience, and confidence remain essential to Kurvastan's continued progress."),
            Story("harvest_mobilization", "National Harvest Mobilization Exceeds Schedule",
                "Collective farms report steady deliveries to regional storehouses.",
                "Agricultural brigades across the central provinces have completed the first stage of the seasonal harvest ahead of schedule. Transport authorities are assigning additional freight capacity to preserve supplies and ensure orderly distribution throughout the Democratic Republic of Kurvastan."),
            Story("border_vigilance", "Border Forces Maintain Unbroken Vigilance",
                "Security units confirm that every frontier district remains under firm control.",
                "The Ministry of Defence praised border personnel for their calm response to recent provocations. Reinforced observation posts and improved communications have strengthened national readiness while local communities continue their work without interruption."),
            Story("housing_program", "Workers' Housing Program Enters New Stage",
                "New residential blocks will serve families in expanding industrial centers.",
                "Construction ministries have approved the next phase of the national housing program. The plan prioritizes factory workers, teachers, and medical staff, with public services to be completed alongside each residential district."),
            Story("railway_unity", "Railway Workers Answer the Nation's Call",
                "Repair brigades restore vital routes through coordinated labor.",
                "Rail crews working around the clock have reopened several strategic lines after difficult conditions disrupted service. Officials credited collective resolve and careful central planning for the rapid restoration of transport links."),
            Story("public_health", "Republic Expands National Public Health Campaign",
                "Clinics receive new instructions for preventive care and supply coordination.",
                "A nationwide health initiative will extend mobile clinics and vaccination teams to remote districts. The Ministry of Health stated that orderly reporting and responsible use of supplies will protect every community."),
            Story("science_congress", "Kurvastani Science Congress Opens in the Capital",
                "Engineers and researchers present practical advances for national development.",
                "Delegates from universities, factories, and military institutes gathered to share new work in energy, communications, and medicine. The congress emphasized scientific service to the people and the independence of the Republic."),
            Story("youth_service", "Youth Brigades Begin Summer Service Campaign",
                "Students volunteer for reconstruction, harvest, and civil defense work.",
                "Thousands of young citizens have joined organized service brigades across Kurvastan. Their work will support municipal repairs, food distribution, and emergency preparation under experienced local coordinators."),
            Story("energy_security", "Energy Program Secures Winter Reserves",
                "State planners announce stronger coordination of fuel and power resources.",
                "Power stations and distribution offices have adopted a unified schedule intended to protect essential services. Authorities called on workplaces to conserve energy and reject irresponsible rumors about national reserves."),
            Story("national_unity", "Mass Assembly Affirms National Unity",
                "Citizens gather peacefully in support of Kurvastan's future.",
                "Representatives of labor unions, veterans, educators, and neighborhood councils assembled in the capital. Speakers called for vigilance, mutual responsibility, and unwavering confidence in the institutions of the Republic.")
        };

        static PhaseFourteenBuilder()
        {
            EditorApplication.delayCall += Build;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                EditorApplication.delayCall += Build;
        }

        [MenuItem("Tools/Project Truth/Build Phase 14 Newspaper")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            try
            {
                EnsureFolders();
                NewspaperContentDefinition content = BuildContent();
                BuildTopNewsPrefab();
                BuildCurrencyRowPrefab();
                BuildWeatherPrefab();
                BuildCallToActionPrefab();
                BuildPlayerArticlePrefab();
                BuildNewspaperViewPrefab(content);
                RepairChoiceOptionPrefabBorders();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                WireScene(content);
                Validate();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private static NewspaperContentDefinition BuildContent()
        {
            Sprite placeholder = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            List<TopNewsDefinition> definitions = new List<TopNewsDefinition>();
            foreach (StorySeed seed in Stories)
            {
                string path = $"{TopNewsRoot}/TopNews_{seed.AssetName}.asset";
                TopNewsDefinition story = LoadOrCreate<TopNewsDefinition>(path);
                SerializedObject so = new SerializedObject(story);
                so.FindProperty("stableId").stringValue = $"top_news_{seed.Id}";
                so.FindProperty("designerName").stringValue = seed.Title;
                so.FindProperty("headline").stringValue = seed.Title.ToUpperInvariant();
                so.FindProperty("subheadline").stringValue = seed.Subheadline;
                so.FindProperty("body").stringValue = seed.Body;
                so.FindProperty("imageSprite").objectReferenceValue = placeholder;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(story);
                definitions.Add(story);
            }

            NewspaperContentDefinition content = LoadOrCreate<NewspaperContentDefinition>(ContentPath);
            SerializedObject contentSo = new SerializedObject(content);
            SetObjectArray(contentSo.FindProperty("topNews"), definitions);
            ConfigureCurrencies(contentSo.FindProperty("currencies"), placeholder);
            ConfigureDayFlavor(contentSo.FindProperty("dayFlavor"), placeholder);
            contentSo.FindProperty("bottomSlogan").stringValue =
                "TRUTH IS OUR WEAPON!  |  UNITY IS OUR STRENGTH!  |  THE FUTURE IS OURS!  |  OUR CAUSE IS JUST!";
            contentSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(content);
            return content;
        }

        private static void ConfigureCurrencies(SerializedProperty currencies, Sprite placeholder)
        {
            string[] names = { "US DOLLAR", "EURO", "CHINESE YUAN", "BRITISH POUND" };
            float[][] values =
            {
                new[] { 50f, 55f, 60f, 66f, 73f, 81f, 90f },
                new[] { 55f, 61f, 68f, 76f, 85f, 95f, 106f },
                new[] { 6.5f, 7.1f, 7.8f, 8.6f, 9.5f, 10.5f, 11.6f },
                new[] { 63f, 70f, 78f, 87f, 97f, 108f, 120f }
            };
            currencies.arraySize = names.Length;
            for (int index = 0; index < names.Length; index++)
            {
                SerializedProperty row = currencies.GetArrayElementAtIndex(index);
                row.FindPropertyRelative("currencyName").stringValue = names[index];
                row.FindPropertyRelative("iconSprite").objectReferenceValue = placeholder;
                SerializedProperty baselines = row.FindPropertyRelative("dailyBaselines");
                baselines.arraySize = values[index].Length;
                for (int day = 0; day < values[index].Length; day++)
                    baselines.GetArrayElementAtIndex(day).floatValue = values[index][day];
            }
        }

        private static void ConfigureDayFlavor(SerializedProperty days, Sprite placeholder)
        {
            string[] conditions = { "CLEAR", "CLEAR", "SUNNY / MOSTLY CLEAR", "CLOUDY", "RAIN", "THUNDERSTORM", "STORM" };
            string[] temperatures = { "+22°C", "+21°C", "+20°C", "+17°C", "+13°C", "+9°C", "+6°C" };
            string[] details =
            {
                "Calm conditions across the capital district.",
                "Light winds expected through tomorrow.",
                "A bright morning followed by light cloud.",
                "Heavy cloud gathering from the east.",
                "Persistent rain expected by afternoon.",
                "Severe electrical activity is probable.",
                "Dangerous winds and heavy rain expected."
            };
            string[] calls =
            {
                "DISCIPLINE BUILDS THE FUTURE!\nServe the Republic in every task.",
                "TRUTH REQUIRES VIGILANCE.\nReject rumor and disorder.",
                "THE ENEMY NEVER SLEEPS!\nVigilance and unity are our shield.",
                "VIGILANCE IS PATRIOTISM.\nReport sabotage and defeatism.",
                "WORK HARDER FOR KURVASTAN.\nEvery shift strengthens the nation.",
                "STAND FIRM IN THE STORM.\nOrder is the foundation of victory.",
                "OUR FUTURE WILL BE DEFENDED.\nBe diligent. Be worthy of the people."
            };
            days.arraySize = 7;
            for (int index = 0; index < 7; index++)
            {
                SerializedProperty day = days.GetArrayElementAtIndex(index);
                SerializedProperty weather = day.FindPropertyRelative("tomorrowWeather");
                weather.FindPropertyRelative("conditionLabel").stringValue = conditions[index];
                weather.FindPropertyRelative("temperature").stringValue = temperatures[index];
                weather.FindPropertyRelative("detailText").stringValue = details[index];
                weather.FindPropertyRelative("iconSprite").objectReferenceValue = placeholder;
                day.FindPropertyRelative("callToAction").stringValue = calls[index];
            }
        }

        private static void BuildTopNewsPrefab()
        {
            GameObject root = PanelRoot("TopNewsBlock", 500f, 285f, typeof(NewspaperTopNewsView));
            AddBand(root.transform, "CategoryBand", "TOP NEWS", 11f, 0f, 92f, 24f);
            TMP_Text headline = Text(root.transform, "Headline", "TOP NEWS HEADLINE", 27f, FontStyles.Bold, Ink, TextAlignmentOptions.TopLeft);
            SetRect(headline.rectTransform, 14f, 34f, 472f, 54f);
            headline.enableAutoSizing = true; headline.fontSizeMin = 19f; headline.fontSizeMax = 27f;
            TMP_Text sub = Text(root.transform, "Subheadline", "Subheadline", 12f, FontStyles.Italic, MutedInk, TextAlignmentOptions.TopLeft);
            SetRect(sub.rectTransform, 14f, 91f, 472f, 26f);
            GameObject imageObject = Ui("StoryImage", typeof(Image));
            imageObject.transform.SetParent(root.transform, false);
            SetRect(imageObject.GetComponent<RectTransform>(), 14f, 125f, 260f, 144f);
            Image image = imageObject.GetComponent<Image>(); image.color = new Color32(150, 143, 124, 255); image.preserveAspect = true;
            TMP_Text body = Text(root.transform, "Body", "Story body", 12f, FontStyles.Normal, Ink, TextAlignmentOptions.TopLeft);
            SetRect(body.rectTransform, 286f, 125f, 200f, 144f);
            body.enableAutoSizing = true; body.fontSizeMin = 11f; body.fontSizeMax = 13f; body.lineSpacing = -2f;
            SerializedObject so = new SerializedObject(root.GetComponent<NewspaperTopNewsView>());
            Set(so, "headlineText", headline); Set(so, "subheadlineText", sub); Set(so, "bodyText", body); Set(so, "storyImage", image);
            so.ApplyModifiedPropertiesWithoutUndo(); AddInsideFrame(root.transform); Save(root, TopNewsPath);
        }

        private static void BuildCurrencyRowPrefab()
        {
            GameObject root = PanelRoot("CurrencyRow", 210f, 22f, typeof(NewspaperCurrencyRowView));
            root.GetComponent<Image>().color = Color.clear;
            GameObject iconObject = Ui("CurrencyIconImage", typeof(Image)); iconObject.transform.SetParent(root.transform, false);
            SetRect(iconObject.GetComponent<RectTransform>(), 3f, 2f, 18f, 18f);
            TMP_Text name = Text(root.transform, "CurrencyName", "CURRENCY", 9f, FontStyles.Bold, Ink, TextAlignmentOptions.MidlineLeft);
            SetRect(name.rectTransform, 27f, 1f, 83f, 20f);
            TMP_Text rate = Text(root.transform, "Rate", "00.0", 11f, FontStyles.Bold, Ink, TextAlignmentOptions.MidlineLeft);
            SetRect(rate.rectTransform, 112f, 1f, 45f, 20f);
            TMP_Text trend = Text(root.transform, "Trend", "▲ 0.0", 8.5f, FontStyles.Bold, Burgundy, TextAlignmentOptions.MidlineRight);
            SetRect(trend.rectTransform, 158f, 1f, 48f, 20f);
            SerializedObject so = new SerializedObject(root.GetComponent<NewspaperCurrencyRowView>());
            Set(so, "iconImage", iconObject.GetComponent<Image>()); Set(so, "currencyNameText", name); Set(so, "rateText", rate); Set(so, "trendText", trend);
            so.ApplyModifiedPropertiesWithoutUndo(); Save(root, CurrencyPath);
        }

        private static void BuildWeatherPrefab()
        {
            GameObject root = PanelRoot("WeatherBlock", 230f, 68f, typeof(NewspaperWeatherView));
            AddBand(root.transform, "Header", "WEATHER FOR TOMORROW", 9.5f, 0f, 230f, 19f);
            GameObject iconObject = Ui("WeatherIconImage", typeof(Image)); iconObject.transform.SetParent(root.transform, false);
            SetRect(iconObject.GetComponent<RectTransform>(), 8f, 24f, 38f, 38f);
            TMP_Text condition = Text(root.transform, "Condition", "CONDITION", 9f, FontStyles.Bold, Ink, TextAlignmentOptions.Center);
            SetRect(condition.rectTransform, 51f, 24f, 94f, 18f);
            TMP_Text temperature = Text(root.transform, "Temperature", "+19°C", 14f, FontStyles.Bold, Ink, TextAlignmentOptions.Center);
            SetRect(temperature.rectTransform, 151f, 24f, 70f, 20f);
            TMP_Text detail = Text(root.transform, "Detail", "Forecast detail.", 8.5f, FontStyles.Italic, Ink, TextAlignmentOptions.Center);
            SetRect(detail.rectTransform, 51f, 45f, 170f, 17f);
            SerializedObject so = new SerializedObject(root.GetComponent<NewspaperWeatherView>());
            Set(so, "iconImage", iconObject.GetComponent<Image>()); Set(so, "conditionText", condition); Set(so, "temperatureText", temperature); Set(so, "detailText", detail);
            so.ApplyModifiedPropertiesWithoutUndo(); AddInsideFrame(root.transform); Save(root, WeatherPath);
        }

        private static void BuildCallToActionPrefab()
        {
            GameObject root = PanelRoot("CallToActionBlock", 230f, 68f, typeof(NewspaperCallToActionView));
            AddBand(root.transform, "Header", "CALL TO ACTION OF THE DAY", 9f, 0f, 230f, 19f);
            TMP_Text message = Text(root.transform, "Message", "THE ENEMY NEVER SLEEPS!", 12f, FontStyles.Bold, Ink, TextAlignmentOptions.TopLeft);
            SetRect(message.rectTransform, 8f, 25f, 214f, 36f);
            message.enableAutoSizing = true; message.fontSizeMin = 9.5f; message.fontSizeMax = 12.5f; message.lineSpacing = -2f;
            SerializedObject so = new SerializedObject(root.GetComponent<NewspaperCallToActionView>());
            Set(so, "messageText", message); so.ApplyModifiedPropertiesWithoutUndo(); AddInsideFrame(root.transform); Save(root, CtaPath);
        }

        private static void BuildPlayerArticlePrefab()
        {
            GameObject root = PanelRoot("PlayerArticleBlock", 740f, 165f, typeof(NewspaperPlayerArticleView));
            AddBand(root.transform, "ArticleBand", "PLAYER ARTICLE", 8.5f, 8f, 100f, 19f);
            TMP_Text label = root.transform.Find("ArticleBand/Label").GetComponent<TMP_Text>();
            TMP_Text title = Text(root.transform, "Title", "PLAYER ARTICLE HEADLINE", 16f, FontStyles.Bold, Ink, TextAlignmentOptions.TopLeft);
            SetRect(title.rectTransform, 12f, 27f, 716f, 26f);
            title.enableAutoSizing = true; title.fontSizeMin = 12f; title.fontSizeMax = 16f;
            TMP_Text body = Text(root.transform, "FinalEditedText", "Final edited article text", 12f, FontStyles.Normal, Ink, TextAlignmentOptions.TopLeft);
            SetRect(body.rectTransform, 12f, 56f, 535f, 96f);
            body.richText = true; body.enableAutoSizing = true; body.fontSizeMin = 11f; body.fontSizeMax = 13.5f; body.lineSpacing = -2f;
            GameObject divider = Ui("ResultDivider", typeof(Image)); divider.transform.SetParent(root.transform, false);
            SetRect(divider.GetComponent<RectTransform>(), 558f, 58f, 1f, 90f); divider.GetComponent<Image>().color = new Color32(90, 76, 60, 150);
            TMP_Text resultHeading = Text(root.transform, "ResultHeading", "CONSEQUENCES OF PUBLICATION", 9f, FontStyles.Bold, Ink, TextAlignmentOptions.TopLeft);
            SetRect(resultHeading.rectTransform, 570f, 59f, 156f, 22f);
            TMP_Text trust = Text(root.transform, "TrustResult", "PUBLIC TRUST: +0%", 10.5f, FontStyles.Bold, Ink, TextAlignmentOptions.TopLeft);
            SetRect(trust.rectTransform, 570f, 87f, 156f, 19f);
            TMP_Text loyalty = Text(root.transform, "LoyaltyResult", "MINISTRY LOYALTY: +0%", 10.5f, FontStyles.Bold, Ink, TextAlignmentOptions.TopLeft);
            SetRect(loyalty.rectTransform, 570f, 109f, 156f, 19f);
            TMP_Text directive = Text(root.transform, "DirectiveResult", "DIRECTIVE: VIOLATED", 9.5f, FontStyles.Bold, new Color32(108, 45, 35, 255), TextAlignmentOptions.TopLeft);
            SetRect(directive.rectTransform, 570f, 137f, 156f, 18f);
            SerializedObject so = new SerializedObject(root.GetComponent<NewspaperPlayerArticleView>());
            Set(so, "articleLabelText", label); Set(so, "titleText", title); Set(so, "bodyText", body); Set(so, "trustResultText", trust); Set(so, "loyaltyResultText", loyalty); Set(so, "directiveResultText", directive);
            so.ApplyModifiedPropertiesWithoutUndo(); AddInsideFrame(root.transform); Save(root, ArticlePath);
        }

        private static void BuildNewspaperViewPrefab(NewspaperContentDefinition content)
        {
            GameObject root = Ui("NewspaperView", typeof(Image), typeof(CanvasGroup), typeof(NewspaperView));
            Stretch(root.GetComponent<RectTransform>()); root.GetComponent<Image>().color = DarkBackdrop;
            GameObject scrollObject = Ui("NewspaperScroll", typeof(ScrollRect)); scrollObject.transform.SetParent(root.transform, false);
            RectTransform scrollRect = scrollObject.GetComponent<RectTransform>();
            scrollRect.anchorMin = new Vector2(124f / 2048f, 126f / 1152f);
            scrollRect.anchorMax = Vector2.one - scrollRect.anchorMin;
            scrollRect.pivot = Vector2.one * 0.5f;
            scrollRect.anchoredPosition = Vector2.zero;
            scrollRect.sizeDelta = Vector2.zero;
            GameObject viewport = Ui("Viewport", typeof(RectMask2D)); viewport.transform.SetParent(scrollObject.transform, false); Stretch(viewport.GetComponent<RectTransform>());
            GameObject page = Ui("NewspaperPage", typeof(Image)); page.transform.SetParent(viewport.transform, false);
            RectTransform pageRect = page.GetComponent<RectTransform>(); pageRect.anchorMin = pageRect.anchorMax = pageRect.pivot = Vector2.one * 0.5f; pageRect.sizeDelta = new Vector2(780f, 1000f); pageRect.localScale = Vector3.one * 0.868f;
            page.GetComponent<Image>().color = Paper;
            ScrollRect scroll = scrollObject.GetComponent<ScrollRect>(); scroll.viewport = viewport.GetComponent<RectTransform>(); scroll.content = pageRect; scroll.horizontal = true; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 55f;

            BuildMasthead(page.transform, out Image emblem, out TMP_Text issue, out TMP_Text date, out TMP_Text circulation, out TMP_Text trust, out TMP_Text loyalty);
            NewspaperTopNewsView top = InstantiatePrefab<NewspaperTopNewsView>(TopNewsPath, page.transform, "TopNews", 20f, 150f, 500f, 285f);
            GameObject currencyPanel = Panel(page.transform, "WorldCurrencyRates", 530f, 150f, 230f, 175f);
            AddBand(currencyPanel.transform, "Header", "WORLD CURRENCY RATES", 9.5f, 0f, 230f, 20f);
            TMP_Text currencyIntro = Text(currencyPanel.transform, "Intro", "EXCHANGE RATE OF THE BUBL TO FOREIGN CURRENCIES", 8.5f, FontStyles.Bold, Ink, TextAlignmentOptions.Center);
            SetRect(currencyIntro.rectTransform, 8f, 23f, 214f, 17f);
            GameObject rows = Ui("CurrencyRows", typeof(VerticalLayoutGroup)); rows.transform.SetParent(currencyPanel.transform, false); SetRect(rows.GetComponent<RectTransform>(), 8f, 42f, 214f, 125f);
            VerticalLayoutGroup rowsLayout = rows.GetComponent<VerticalLayoutGroup>(); rowsLayout.spacing = 7f; rowsLayout.childControlHeight = false; rowsLayout.childControlWidth = true; rowsLayout.childForceExpandWidth = true;
            AddInsideFrame(currencyPanel.transform);
            NewspaperWeatherView weather = InstantiatePrefab<NewspaperWeatherView>(WeatherPath, page.transform, "WeatherForTomorrow", 530f, 332f, 230f, 103f);
            GameObject articlesRoot = Ui("PlayerArticles", typeof(VerticalLayoutGroup)); articlesRoot.transform.SetParent(page.transform, false); SetRect(articlesRoot.GetComponent<RectTransform>(), 20f, 450f, 740f, 505f);
            VerticalLayoutGroup articleLayout = articlesRoot.GetComponent<VerticalLayoutGroup>(); articleLayout.spacing = 4f; articleLayout.childControlWidth = true; articleLayout.childControlHeight = false; articleLayout.childForceExpandWidth = true; articleLayout.childForceExpandHeight = false;
            TMP_Text slogan = Text(page.transform, "BottomSlogan", "TRUTH IS OUR WEAPON!", 12f, FontStyles.Bold, Burgundy, TextAlignmentOptions.Center);
            SetRect(slogan.rectTransform, 20f, 963f, 740f, 25f);
            AddHorizontalRule(page.transform, "MetadataTopRule", 20f, 122f, 740f);
            AddHorizontalRule(page.transform, "FooterRule", 20f, 958f, 740f);

            GameObject continueObject = Ui("ContinueButton", typeof(Image), typeof(Button), typeof(NewspaperContinueButtonView)); continueObject.transform.SetParent(root.transform, false);
            RectTransform continueRect = continueObject.GetComponent<RectTransform>(); continueRect.anchorMin = continueRect.anchorMax = new Vector2(124f / 2048f, 126f / 1152f); continueRect.pivot = Vector2.zero; continueRect.anchoredPosition = new Vector2(48f, 36f); continueRect.sizeDelta = new Vector2(190f, 52f);
            Image continueImage = continueObject.GetComponent<Image>(); continueImage.color = new Color32(108, 45, 35, 190); continueObject.GetComponent<Button>().targetGraphic = continueImage; continueObject.GetComponent<Button>().transition = Selectable.Transition.None;
            TMP_Text continueText = Text(continueObject.transform, "Label", "CONTINUE", 18f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center); Stretch(continueText.rectTransform);
            NewspaperContinueButtonView continueFeedback = continueObject.GetComponent<NewspaperContinueButtonView>();
            SerializedObject feedbackSo = new SerializedObject(continueFeedback); Set(feedbackSo, "button", continueObject.GetComponent<Button>()); Set(feedbackSo, "background", continueImage); Set(feedbackSo, "animatedRoot", continueRect); feedbackSo.ApplyModifiedPropertiesWithoutUndo();

            NewspaperPlayerArticleView articlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArticlePath).GetComponent<NewspaperPlayerArticleView>();
            NewspaperCurrencyRowView currencyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CurrencyPath).GetComponent<NewspaperCurrencyRowView>();
            SerializedObject so = new SerializedObject(root.GetComponent<NewspaperView>());
            Set(so, "contentDefinition", content); Set(so, "placeholderSprite", AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd")); Set(so, "canvasGroup", root.GetComponent<CanvasGroup>()); Set(so, "newspaperScroll", scroll); Set(so, "ministryEmblem", emblem);
            Set(so, "issueText", issue); Set(so, "dateText", date); Set(so, "circulationText", circulation); Set(so, "publicTrustText", trust); Set(so, "ministryLoyaltyText", loyalty); Set(so, "topNewsView", top); Set(so, "currencyRowsRoot", rows.GetComponent<RectTransform>()); Set(so, "currencyRowPrefab", currencyPrefab); Set(so, "weatherView", weather); Set(so, "playerArticlesRoot", articlesRoot.GetComponent<RectTransform>()); Set(so, "playerArticlePrefab", articlePrefab); Set(so, "bottomSloganText", slogan); Set(so, "continueButton", continueObject.GetComponent<Button>()); Set(so, "continueButtonFeedback", continueFeedback);
            so.ApplyModifiedPropertiesWithoutUndo(); Save(root, ViewPath);
        }

        private static void RepairChoiceOptionPrefabBorders()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ChoiceOptionPath) == null) return;
            GameObject root = PrefabUtility.LoadPrefabContents(ChoiceOptionPath);
            RepairChoiceCardVisual(root.transform.Find("UnselectedVisual"), new Color32(169, 169, 156, 255));
            RepairChoiceCardVisual(root.transform.Find("SelectedVisual"), new Color32(111, 145, 105, 255));
            PrefabUtility.SaveAsPrefabAsset(root, ChoiceOptionPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void RepairChoiceCardVisual(Transform visual, Color borderColor)
        {
            if (visual == null) return;
            Image frame = visual.GetComponent<Image>();
            if (frame != null) frame.color = Color.clear;
            string[] borderNames = { "BorderTop", "BorderBottom", "BorderLeft", "BorderRight" };
            foreach (string borderName in borderNames)
            {
                Transform existing = visual.Find(borderName);
                if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }
            AddChoiceBorder(visual, "BorderTop", borderColor,
                new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -NewspaperRuleThickness), Vector2.zero);
            AddChoiceBorder(visual, "BorderBottom", borderColor,
                Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, NewspaperRuleThickness));
            AddChoiceBorder(visual, "BorderLeft", borderColor,
                Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(NewspaperRuleThickness, 0f));
            AddChoiceBorder(visual, "BorderRight", borderColor,
                new Vector2(1f, 0f), Vector2.one, new Vector2(-NewspaperRuleThickness, 0f), Vector2.zero);
        }

        private static void AddChoiceBorder(
            Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject border = Ui(name, typeof(Image));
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

        private static void BuildMasthead(Transform page, out Image emblem, out TMP_Text issue, out TMP_Text date, out TMP_Text circulation, out TMP_Text trust, out TMP_Text loyalty)
        {
            GameObject emblemObject = Ui("MinistryEmblem", typeof(Image)); emblemObject.transform.SetParent(page, false); SetRect(emblemObject.GetComponent<RectTransform>(), 20f, 12f, 105f, 105f);
            emblem = emblemObject.GetComponent<Image>(); emblem.sprite = LoadPrimarySprite(EmblemPath); emblem.preserveAspect = true;
            TMP_Text title = Text(page, "MastheadTitle", "VOICE OF TRUTH", 43f, FontStyles.Bold, Burgundy, TextAlignmentOptions.TopLeft); SetRect(title.rectTransform, 138f, 17f, 425f, 52f); title.enableAutoSizing = true; title.fontSizeMin = 31f; title.fontSizeMax = 43f;
            TMP_Text organ = Text(page, "OfficialOrgan", "OFFICIAL ORGAN OF THE MINISTRY OF TRUTH\nOF THE DEMOCRATIC REPUBLIC OF KURVASTAN", 14f, FontStyles.Bold, Ink, TextAlignmentOptions.TopLeft); SetRect(organ.rectTransform, 142f, 72f, 410f, 44f); organ.lineSpacing = -3f;
            GameObject status = Panel(page, "StateOfConsciousness", 575f, 12f, 185f, 110f); AddBand(status.transform, "Header", "STATE OF CONSCIOUSNESS", 8.5f, 0f, 185f, 19f);
            TMP_Text trustLabel = Text(status.transform, "TrustLabel", "PUBLIC TRUST", 8.5f, FontStyles.Bold, Ink, TextAlignmentOptions.Center); SetRect(trustLabel.rectTransform, 8f, 25f, 169f, 14f);
            trust = Text(status.transform, "PublicTrust", "50%", 24f, FontStyles.Bold, Ink, TextAlignmentOptions.Center); SetRect(trust.rectTransform, 8f, 39f, 169f, 28f);
            TMP_Text loyaltyLabel = Text(status.transform, "LoyaltyLabel", "MINISTRY LOYALTY", 8.5f, FontStyles.Bold, Ink, TextAlignmentOptions.Center); SetRect(loyaltyLabel.rectTransform, 8f, 70f, 169f, 14f);
            loyalty = Text(status.transform, "MinistryLoyalty", "50%", 24f, FontStyles.Bold, Ink, TextAlignmentOptions.Center); SetRect(loyalty.rectTransform, 8f, 83f, 169f, 25f);
            AddInsideFrame(status.transform);
            GameObject metadata = Panel(page, "HeaderMetadata", 20f, 125f, 740f, 22f); metadata.GetComponent<Image>().color = Color.clear;
            issue = Text(metadata.transform, "Issue", "No. 67", 9.5f, FontStyles.Normal, Ink, TextAlignmentOptions.MidlineLeft); SetRect(issue.rectTransform, 4f, 0f, 142f, 22f);
            date = Text(metadata.transform, "Date", "MONDAY, 6 AUGUST 2007", 9.5f, FontStyles.Normal, Ink, TextAlignmentOptions.Center); SetRect(date.rectTransform, 148f, 0f, 260f, 22f);
            TMP_Text publishedSince = Text(metadata.transform, "PublishedSince", "PUBLISHED SINCE 1984", 9.5f, FontStyles.Normal, Ink, TextAlignmentOptions.Center); SetRect(publishedSince.rectTransform, 410f, 0f, 160f, 22f);
            circulation = Text(metadata.transform, "Circulation", "CIRCULATION 78,600 COPIES", 9.5f, FontStyles.Normal, Ink, TextAlignmentOptions.MidlineRight); SetRect(circulation.rectTransform, 572f, 0f, 164f, 22f);
        }

        private static void WireScene(NewspaperContentDefinition content)
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            else if (scene.isDirty)
            {
                Debug.LogWarning("[ProjectTruth] MainGame has unsaved changes; Phase 14 scene wiring was skipped.");
                return;
            }
            Transform main = FindRoot(scene, "MainGame"); Transform systems = main?.Find("Systems"); Transform canvas = main?.Find("UI/Canvas");
            GameSession session = systems?.GetComponentInChildren<GameSession>(true); DayFlowController flow = systems?.Find("DayFlow")?.GetComponent<DayFlowController>();
            if (canvas == null || session == null || flow == null) { Debug.LogError("[ProjectTruth] Phase 14 scene foundation is missing."); Close(scene, opened); return; }
            Transform existing = canvas.Find("NewspaperView"); GameObject instance = existing == null ? (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ViewPath), canvas) : existing.gameObject;
            instance.name = "NewspaperView"; instance.transform.SetAsLastSibling(); instance.SetActive(true);
            NewspaperView view = instance.GetComponent<NewspaperView>(); SerializedObject viewSo = new SerializedObject(view); Set(viewSo, "gameSession", session); Set(viewSo, "contentDefinition", content); viewSo.ApplyModifiedPropertiesWithoutUndo();
            SerializedObject flowSo = new SerializedObject(flow); Set(flowSo, "newspaperView", view); flowSo.ApplyModifiedPropertiesWithoutUndo();
            SerializedObject sessionSo = new SerializedObject(session);
            SerializedProperty scoring = sessionSo.FindProperty("documentScoring");
            scoring.FindPropertyRelative("correctRequiredTrustDelta").intValue = -1;
            scoring.FindPropertyRelative("correctRequiredLoyaltyDelta").intValue = 1;
            scoring.FindPropertyRelative("nonCompliantRequiredTrustDelta").intValue = 1;
            scoring.FindPropertyRelative("nonCompliantRequiredLoyaltyDelta").intValue = -1;
            scoring.FindPropertyRelative("minimumLoyaltyModifier").intValue = -12;
            scoring.FindPropertyRelative("maximumLoyaltyModifier").intValue = 12;
            scoring.FindPropertyRelative("minimumTrustModifier").intValue = -12;
            scoring.FindPropertyRelative("maximumTrustModifier").intValue = 12;
            sessionSo.ApplyModifiedPropertiesWithoutUndo();
            DocumentsController documents = main.GetComponentInChildren<DocumentsController>(true);
            Transform documentViewport = canvas.Find(
                "WindowRoot/DocumentsWindow/ContentRoot/DocumentEditorRoot/PaperScroll/Viewport");
            if (documents != null && documentViewport != null)
            {
                SerializedObject documentsSo = new SerializedObject(documents);
                Set(documentsSo, "cursorRegion", documentViewport.GetComponent<DocumentCursorRegion>());
                documentsSo.ApplyModifiedPropertiesWithoutUndo();
            }
            DayTransitionView transition = canvas.Find("TransitionRoot")?.GetComponent<DayTransitionView>(); if (transition != null) { transition.transform.SetAsLastSibling(); SerializedObject transitionSo = new SerializedObject(transition); transitionSo.FindProperty("fadeToBlackDuration").floatValue = 1.5f; transitionSo.FindProperty("interDayBlackDuration").floatValue = 4f; transitionSo.FindProperty("newDayPresentationDuration").floatValue = 1.5f; transitionSo.FindProperty("completionFadeInDuration").floatValue = 1f; transitionSo.FindProperty("newspaperEntryFadeToBlackDuration").floatValue = 1.1f; transitionSo.FindProperty("newspaperEntryBlackHoldDuration").floatValue = 0.25f; transitionSo.FindProperty("newspaperRevealDuration").floatValue = 1f; transitionSo.FindProperty("newspaperExitFadeToBlackDuration").floatValue = 1.1f; transitionSo.FindProperty("newspaperExitBlackHoldDuration").floatValue = 0.25f; transitionSo.FindProperty("newspaperDayLabelFadeInDuration").floatValue = 0.5f; transitionSo.FindProperty("newspaperDayLabelHoldDuration").floatValue = 0.65f; transitionSo.FindProperty("newspaperDayLabelFadeOutDuration").floatValue = 0.5f; transitionSo.FindProperty("newspaperDesktopRevealDuration").floatValue = 1f; transitionSo.FindProperty("newspaperTransitionEase").enumValueIndex = (int)Ease.InOutSine; transitionSo.FindProperty("newspaperFailureFadeToBlackDuration").floatValue = 0.9f; transitionSo.ApplyModifiedPropertiesWithoutUndo(); }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); Close(scene, opened);
        }

        private static void Validate()
        {
            int stories = AssetDatabase.FindAssets("t:TopNewsDefinition", new[] { TopNewsRoot }).Length;
            int errors = 0;
            if (stories != 10)
            {
                errors++;
                Debug.LogError($"[ProjectTruth] Phase 14.2 requires exactly 10 Top News assets; found {stories}.");
            }
            GameObject article = AssetDatabase.LoadAssetAtPath<GameObject>(ArticlePath);
            if (article == null || article.transform.Find("DirectiveResult") == null || !HasInsideFrame(article.transform))
            {
                errors++;
                Debug.LogError("[ProjectTruth] Phase 14.2 Player Article feedback or border is missing.");
            }
            GameObject view = AssetDatabase.LoadAssetAtPath<GameObject>(ViewPath);
            Transform page = view?.transform.Find("NewspaperScroll/Viewport/NewspaperPage");
            if (
                page == null ||
                page.Find("HeaderMetadata/PublishedSince") == null ||
                page.Find("MetadataTopRule") == null ||
                page.Find("MetadataBottomRule") != null ||
                page.Find("FooterRule") == null ||
                view.transform.Find("ContinueButton")?.GetComponent<NewspaperContinueButtonView>() == null ||
                !HasInsideFrame(page.Find("TopNews")) ||
                !HasInsideFrame(page.Find("WorldCurrencyRates")) ||
                !HasInsideFrame(page.Find("WeatherForTomorrow")) ||
                page.Find("CallToAction") != null ||
                !HasInsideFrame(page.Find("StateOfConsciousness")))
            {
                errors++;
                Debug.LogError("[ProjectTruth] Phase 14.3 metadata, separators, Continue feedback, or module borders are incomplete.");
            }
            if (errors == 0)
                Debug.Log("[ProjectTruth] Phase 14.3 newspaper rules, float currency rates, uniform borders, transitions, and cursor preservation are present.");
        }

        private static bool HasInsideFrame(Transform root) =>
            root != null &&
            root.Find("BorderTop") != null &&
            root.Find("BorderBottom") != null &&
            root.Find("BorderLeft") != null &&
            root.Find("BorderRight") != null;

        private static StorySeed Story(string id, string title, string subheadline, string body) => new StorySeed { Id = id, AssetName = ToAssetName(id), Title = title, Subheadline = subheadline, Body = body };
        private static string ToAssetName(string id) { string[] parts = id.Split('_'); for (int i = 0; i < parts.Length; i++) if (parts[i].Length > 0) parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1); return string.Join(string.Empty, parts); }
        private static T LoadOrCreate<T>(string path) where T : ScriptableObject { T asset = AssetDatabase.LoadAssetAtPath<T>(path); if (asset != null) return asset; asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); return asset; }
        private static void EnsureFolders() { EnsureFolder("Assets/_Project/Data/Campaign", "Newspaper"); EnsureFolder(DataRoot, "TopNews"); EnsureFolder("Assets/_Project/Prefabs", "Newspaper"); }
        private static void EnsureFolder(string parent, string child) { string path = parent + "/" + child; if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child); }
        private static void SetObjectArray<T>(SerializedProperty property, IReadOnlyList<T> values) where T : UnityEngine.Object { property.arraySize = values.Count; for (int i = 0; i < values.Count; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i]; }
        private static GameObject PanelRoot(string name, float width, float height, params Type[] extras) { Type[] types = new Type[extras.Length + 1]; types[0] = typeof(Image); extras.CopyTo(types, 1); GameObject root = Ui(name, types); root.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height); root.GetComponent<Image>().color = PaperLight; return root; }
        private static GameObject Panel(Transform parent, string name, float x, float y, float w, float h) { GameObject root = PanelRoot(name, w, h); root.transform.SetParent(parent, false); SetRect(root.GetComponent<RectTransform>(), x, y, w, h); return root; }
        private static void AddInsideFrame(Transform parent)
        {
            RectTransform parentRect = parent.GetComponent<RectTransform>();
            float width = parentRect.sizeDelta.x;
            float height = parentRect.sizeDelta.y;
            AddRule(parent, "BorderTop", 0f, 0f, width, NewspaperRuleThickness, Ink);
            AddRule(parent, "BorderBottom", 0f, height - NewspaperRuleThickness, width, NewspaperRuleThickness, Ink);
            AddRule(parent, "BorderLeft", 0f, 0f, NewspaperRuleThickness, height, Ink);
            AddRule(parent, "BorderRight", width - NewspaperRuleThickness, 0f, NewspaperRuleThickness, height, Ink);
        }
        private static void AddHorizontalRule(Transform parent, string name, float x, float y, float width) { AddRule(parent, name, x, y, width, NewspaperRuleThickness, Burgundy); }
        private static void AddRule(Transform parent, string name, float x, float y, float width, float height, Color color) { GameObject rule = Ui(name, typeof(Image)); rule.transform.SetParent(parent, false); SetRect(rule.GetComponent<RectTransform>(), x, y, width, height); Image image = rule.GetComponent<Image>(); image.color = color; image.raycastTarget = false; }
        private static void AddBand(Transform parent, string name, string value, float fontSize, float x, float width, float height) { GameObject band = Ui(name, typeof(Image)); band.transform.SetParent(parent, false); SetRect(band.GetComponent<RectTransform>(), x, 0f, width, height); band.GetComponent<Image>().color = Burgundy; TMP_Text label = Text(band.transform, "Label", value, fontSize, FontStyles.Bold, PaperLight, TextAlignmentOptions.Center); Stretch(label.rectTransform); }
        private static TMP_Text Text(Transform parent, string name, string value, float size, FontStyles style, Color color, TextAlignmentOptions alignment) { GameObject root = Ui(name, typeof(TextMeshProUGUI)); root.transform.SetParent(parent, false); TextMeshProUGUI text = root.GetComponent<TextMeshProUGUI>(); text.text = value; text.fontSize = size; text.fontStyle = style; text.color = color; text.alignment = alignment; text.textWrappingMode = TextWrappingModes.Normal; text.overflowMode = TextOverflowModes.Overflow; text.raycastTarget = false; return text; }
        private static GameObject Ui(string name, params Type[] components) { Type[] all = new Type[components.Length + 1]; all[0] = typeof(RectTransform); components.CopyTo(all, 1); return new GameObject(name, all); }
        private static void Save(GameObject root, string path) { PrefabUtility.SaveAsPrefabAsset(root, path); UnityEngine.Object.DestroyImmediate(root); }
        private static T InstantiatePrefab<T>(string path, Transform parent, string name, float x, float y, float w, float h) where T : Component { GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent); instance.name = name; SetRect(instance.GetComponent<RectTransform>(), x, y, w, h); return instance.GetComponent<T>(); }
        private static void Set(SerializedObject so, string name, UnityEngine.Object value) { SerializedProperty property = so.FindProperty(name); if (property != null) property.objectReferenceValue = value; }
        private static void SetRect(RectTransform rect, float x, float y, float width, float height) { rect.anchorMin = new Vector2(0f, 1f); rect.anchorMax = new Vector2(0f, 1f); rect.pivot = new Vector2(0f, 1f); rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height); }
        private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero; }
        private static void SetInsets(RectTransform rect, float left, float top, float right, float bottom) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = new Vector2(left, bottom); rect.offsetMax = new Vector2(-right, -top); }
        private static Sprite LoadPrimarySprite(string path) { Sprite largest = null; float area = -1f; foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path)) if (asset is Sprite sprite && sprite.rect.width * sprite.rect.height > area) { largest = sprite; area = sprite.rect.width * sprite.rect.height; } return largest; }
        private static Transform FindRoot(Scene scene, string name) { foreach (GameObject root in scene.GetRootGameObjects()) if (root.name == name) return root.transform; return null; }
        private static void Close(Scene scene, bool opened) { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }
}
#endif
