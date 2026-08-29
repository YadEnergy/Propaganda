using System;
using System.Collections.Generic;
using ProjectTruth.Core;
using ProjectTruth.Data;
using ProjectTruth.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class NewspaperView : MonoBehaviour
    {
        private static readonly Vector2 MonitorSafeAnchorMin = new Vector2(
            124f / 2048f,
            126f / 1152f);
        private static readonly Vector2 MonitorSafeAnchorMax = Vector2.one - MonitorSafeAnchorMin;
        private static readonly Vector2 ContinueSafePadding = new Vector2(48f, 36f);
        private const float PageSafePadding = 16f;
        private const string EnglishTitleFontResourcePath =
            "Fonts & Materials/BernardMTCondensed SDF";
        private const string CyrillicTitleFontResourcePath =
            "Fonts & Materials/LibreCaslonTextCyrillic-Bold SDF";

        [Header("State and Content")]
        [SerializeField] private GameSession gameSession;
        [SerializeField] private NewspaperContentDefinition contentDefinition;
        [SerializeField] private Sprite placeholderSprite;

        [Header("Presentation")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private ScrollRect newspaperScroll;
        [SerializeField] private Image ministryEmblem;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private TMP_Text issueText;
        [SerializeField] private TMP_Text dateText;
        [SerializeField] private TMP_Text circulationText;
        [SerializeField] private TMP_Text publicTrustText;
        [SerializeField] private TMP_Text ministryLoyaltyText;
        [SerializeField] private NewspaperTopNewsView topNewsView;
        [SerializeField] private RectTransform currencyRowsRoot;
        [SerializeField] private NewspaperCurrencyRowView currencyRowPrefab;
        [SerializeField] private NewspaperWeatherView weatherView;
        [SerializeField] private NewspaperCallToActionView callToActionView;
        [SerializeField] private RectTransform playerArticlesRoot;
        [SerializeField] private NewspaperPlayerArticleView playerArticlePrefab;
        [SerializeField] private TMP_Text bottomSloganText;
        [SerializeField] private Button continueButton;
        [SerializeField] private NewspaperContinueButtonView continueButtonFeedback;

        private readonly List<GameObject> spawnedRows = new List<GameObject>();
        private readonly List<GameObject> spawnedArticles = new List<GameObject>();
        private readonly List<float> resolvedCurrencyRates = new List<float>();
        private System.Random random;
        private Action continueAction;
        private int resolvedCurrencyDayIndex = -1;
        private bool continueConsumed;
        private TopNewsDefinition selectedTopNews;
        private readonly HashSet<TMP_Text> boundedTexts = new HashSet<TMP_Text>();
        private TMP_FontAsset englishTitleFont;
        private TMP_FontAsset cyrillicTitleFont;

        public bool IsVisible => canvasGroup != null && canvasGroup.alpha > 0.5f;

        private void Awake()
        {
            random = new System.Random(Guid.NewGuid().GetHashCode());
            continueButton.onClick.AddListener(HandleContinue);
            ConfigureExpandedSidebar();
            ConfigureBoundedNewspaperText();
            ApplyResponsiveLayout();
            HideImmediate();
        }

        private void OnEnable()
        {
            LocalizedContent.LocaleChanged += RefreshLocalizedPresentation;
        }

        private void OnDisable()
        {
            LocalizedContent.LocaleChanged -= RefreshLocalizedPresentation;
        }

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled)
                ApplyResponsiveLayout();
        }

        private void OnDestroy()
        {
            continueButton?.onClick.RemoveListener(HandleContinue);
        }

        public bool Show(Action onContinue)
        {
            if (
                gameSession == null ||
                contentDefinition == null ||
                gameSession.CurrentDayDocuments.Count == 0 ||
                gameSession.PendingPrintedDocumentResults.Count != gameSession.CurrentDayDocuments.Count)
            {
                return false;
            }

            continueAction = onContinue;
            continueConsumed = false;
            BindHeader();
            BindTopNews();
            BindCurrency();
            BindWeather();
            BindPlayerArticles();
            bottomSloganText.text = contentDefinition.BottomSlogan;
            ConfigureBoundedNewspaperText();
            gameObject.SetActive(true);
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
            ResetPaperPosition();
            SetContinueInteractable(false);
            return true;
        }

        public void EnableContinue()
        {
            if (IsVisible && !continueConsumed)
                SetContinueInteractable(true);
        }

        public void HideImmediate()
        {
            if (canvasGroup == null) return;
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            continueAction = null;
            continueButtonFeedback?.ResetVisualImmediate();
        }

        private void BindHeader()
        {
            if (subtitleText != null)
            {
                subtitleText.text = LocalizedContent.Get(
                    "UI",
                    "ui.serialized.prefabs.newspaper.newspaperview..013",
                    "'OFFICIAL ORGAN OF THE MINISTRY OF TRUTH\n" +
                    "OF THE DEMOCRATIC REPUBLIC\nOF KURVASTAN");
            }
            int dayNumber = gameSession.CurrentDayIndex + 1;
            issueText.text = LocalizedContent.Get(
                "UI", "ui.newspaper.issue", "No. {0}  ({1})", 60 + dayNumber, 2448 + dayNumber);
            DateTime date = gameSession.Campaign.GetStartDateOrFallback().AddDays(gameSession.CurrentDayIndex);
            dateText.text = LocalizedContent.Get(
                "UI", "ui.date.newspaper", "{0:dddd, d MMMM yyyy}", date).ToUpperInvariant();
            circulationText.text = LocalizedContent.Get(
                "UI", "ui.newspaper.circulation", "CIRCULATION {0:N0} COPIES",
                72000 + dayNumber * 1100);
            publicTrustText.text = LocalizedContent.Get(
                "UI", "ui.value.percent", "{0}%", gameSession.PublicTrust);
            ministryLoyaltyText.text = LocalizedContent.Get(
                "UI", "ui.value.percent", "{0}%", gameSession.MinistryLoyalty);
            ministryEmblem.preserveAspect = true;
        }

        private void BindTopNews()
        {
            selectedTopNews = gameSession.CurrentTopNews;
            if (selectedTopNews != null)
                topNewsView.Bind(selectedTopNews, placeholderSprite);
        }

        private void RefreshLocalizedPresentation()
        {
            if (!IsVisible || gameSession == null || contentDefinition == null)
                return;

            BindHeader();
            if (selectedTopNews != null)
                topNewsView.Bind(selectedTopNews, placeholderSprite);
            RefreshCurrencyText();
            BindWeather();
            bottomSloganText.text = contentDefinition.BottomSlogan;
            ConfigureBoundedNewspaperText();
        }

        private void RefreshCurrencyText()
        {
            ResolveCurrencyRatesForCurrentDay();
            int rowIndex = 0;
            for (int index = 0; index < contentDefinition.Currencies.Count; index++)
            {
                CurrencyRateDefinition currency = contentDefinition.Currencies[index];
                if (currency == null)
                    continue;
                if (rowIndex >= spawnedRows.Count ||
                    spawnedRows[rowIndex] == null ||
                    !spawnedRows[rowIndex].TryGetComponent(out NewspaperCurrencyRowView row))
                {
                    return;
                }
                row.Bind(
                    currency.CurrencyName,
                    currency.IconSprite == null ? placeholderSprite : currency.IconSprite,
                    resolvedCurrencyRates[index],
                    currency.GetBaseline(gameSession.CurrentDayIndex));
                rowIndex++;
            }
        }

        private void BindCurrency()
        {
            ClearSpawned(spawnedRows);
            ResolveCurrencyRatesForCurrentDay();
            for (int index = 0; index < contentDefinition.Currencies.Count; index++)
            {
                CurrencyRateDefinition currency = contentDefinition.Currencies[index];
                if (currency == null) continue;
                float baseline = currency.GetBaseline(gameSession.CurrentDayIndex);
                NewspaperCurrencyRowView row = Instantiate(currencyRowPrefab, currencyRowsRoot);
                row.Bind(
                    currency.CurrencyName,
                    currency.IconSprite == null ? placeholderSprite : currency.IconSprite,
                    resolvedCurrencyRates[index],
                    baseline);
                spawnedRows.Add(row.gameObject);
            }
        }

        private void ResolveCurrencyRatesForCurrentDay()
        {
            int dayIndex = gameSession.CurrentDayIndex;
            if (
                resolvedCurrencyDayIndex == dayIndex &&
                resolvedCurrencyRates.Count == contentDefinition.Currencies.Count)
            {
                return;
            }

            resolvedCurrencyDayIndex = dayIndex;
            resolvedCurrencyRates.Clear();
            foreach (CurrencyRateDefinition currency in contentDefinition.Currencies)
            {
                if (currency == null)
                {
                    resolvedCurrencyRates.Add(0f);
                    continue;
                }

                float baseline = currency.GetBaseline(dayIndex);
                float offset = (float)(random.NextDouble() * 10d - 5d);
                resolvedCurrencyRates.Add(Mathf.Round((baseline + offset) * 10f) / 10f);
            }
        }

        private void BindWeather()
        {
            NewspaperDayFlavorDefinition flavor =
                contentDefinition.GetDayFlavor(gameSession.CurrentDayIndex);
            if (flavor == null) return;
            weatherView.Bind(flavor.TomorrowWeather, placeholderSprite);
        }

        private void ConfigureExpandedSidebar()
        {
            if (callToActionView != null)
                callToActionView.gameObject.SetActive(false);

            RectTransform currencyPanel = currencyRowsRoot == null
                ? null
                : currencyRowsRoot.parent as RectTransform;
            if (currencyPanel != null)
            {
                currencyPanel.anchoredPosition = new Vector2(530f, -150f);
                currencyPanel.sizeDelta = new Vector2(230f, 175f);
                ResizeFrame(currencyPanel, 230f, 175f);
                currencyRowsRoot.anchoredPosition = new Vector2(8f, -42f);
                currencyRowsRoot.sizeDelta = new Vector2(214f, 125f);
                if (currencyRowsRoot.TryGetComponent(out VerticalLayoutGroup layout))
                    layout.spacing = 7f;
            }

            if (weatherView == null)
                return;
            RectTransform weatherRect = weatherView.transform as RectTransform;
            weatherRect.anchoredPosition = new Vector2(530f, -332f);
            weatherRect.sizeDelta = new Vector2(230f, 103f);
            ResizeFrame(weatherRect, 230f, 103f);
            SetChildRect(weatherView.transform, "WeatherIconImage", 10f, 28f, 58f, 58f);
            SetChildRect(weatherView.transform, "Condition", 78f, 29f, 92f, 24f);
            SetChildRect(weatherView.transform, "Temperature", 172f, 29f, 50f, 24f);
            SetChildRect(weatherView.transform, "Detail", 78f, 57f, 144f, 34f);
        }

        private static void ResizeFrame(RectTransform root, float width, float height)
        {
            const float thickness = 1.5f;
            SetChildRect(root, "BorderTop", 0f, 0f, width, thickness);
            SetChildRect(root, "BorderBottom", 0f, height - thickness, width, thickness);
            SetChildRect(root, "BorderLeft", 0f, 0f, thickness, height);
            SetChildRect(root, "BorderRight", width - thickness, 0f, thickness, height);
        }

        private static void SetChildRect(
            Transform parent,
            string childName,
            float x,
            float y,
            float width,
            float height)
        {
            if (parent.Find(childName) is RectTransform child)
            {
                child.anchoredPosition = new Vector2(x, -y);
                child.sizeDelta = new Vector2(width, height);
            }
        }

        private void BindPlayerArticles()
        {
            ClearSpawned(spawnedArticles);
            List<PrintedDocumentResult> results =
                new List<PrintedDocumentResult>(gameSession.PendingPrintedDocumentResults);
            results.Sort((left, right) => left.PrintedOrder.CompareTo(right.PrintedOrder));
            for (int index = 0; index < results.Count; index++)
            {
                NewspaperPlayerArticleView article = Instantiate(playerArticlePrefab, playerArticlesRoot);
                article.Bind(results[index], index);
                spawnedArticles.Add(article.gameObject);
            }
            ConfigureBoundedNewspaperText();
        }

        private void ConfigureBoundedNewspaperText()
        {
            if (newspaperScroll == null || newspaperScroll.content == null)
                return;

            foreach (TMP_Text text in newspaperScroll.content.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text == null)
                    continue;

                ApplyLocalizedTitleFont(text);
                if (!boundedTexts.Add(text))
                    continue;

                float authoredSize = Mathf.Max(1f, text.fontSize);
                text.enableAutoSizing = true;
                text.fontSizeMax = authoredSize;
                text.fontSizeMin = Mathf.Max(5f, authoredSize * 0.55f);
                text.textWrappingMode = TextWrappingModes.Normal;
                text.overflowMode = TextOverflowModes.Truncate;
            }
        }

        private void ApplyLocalizedTitleFont(TMP_Text text)
        {
            if (englishTitleFont == null)
            {
                englishTitleFont =
                    Resources.Load<TMP_FontAsset>(EnglishTitleFontResourcePath);
            }
            if (cyrillicTitleFont == null)
            {
                cyrillicTitleFont =
                    Resources.Load<TMP_FontAsset>(CyrillicTitleFontResourcePath);
            }

            if (
                text.font != englishTitleFont &&
                text.font != cyrillicTitleFont)
            {
                return;
            }

            bool useCyrillic =
                LocalizedContent.LocaleCode == LocalizedContent.RussianCode ||
                LocalizedContent.LocaleCode == LocalizedContent.UkrainianCode;
            TMP_FontAsset selectedFont =
                useCyrillic ? cyrillicTitleFont : englishTitleFont;
            if (selectedFont == null)
                return;
            if (
                text.font == selectedFont &&
                text.fontSharedMaterial == selectedFont.material)
            {
                return;
            }

            text.font = selectedFont;
            text.fontSharedMaterial = selectedFont.material;
            text.SetAllDirty();
        }

        private void HandleContinue()
        {
            if (continueConsumed) return;
            continueConsumed = true;
            SetContinueInteractable(false);
            Action action = continueAction;
            continueAction = null;
            action?.Invoke();
        }

        private void ResetPaperPosition()
        {
            if (newspaperScroll == null || newspaperScroll.content == null)
                return;
            newspaperScroll.StopMovement();
            Canvas.ForceUpdateCanvases();
            ApplyResponsiveLayout();
            Canvas.ForceUpdateCanvases();
        }

        private void ApplyResponsiveLayout()
        {
            if (
                transform is not RectTransform root ||
                newspaperScroll == null ||
                newspaperScroll.transform is not RectTransform scrollRect ||
                newspaperScroll.content == null)
            {
                return;
            }

            float safeWidth = root.rect.width * (MonitorSafeAnchorMax.x - MonitorSafeAnchorMin.x);
            float safeHeight = root.rect.height * (MonitorSafeAnchorMax.y - MonitorSafeAnchorMin.y);
            if (safeWidth <= 0f || safeHeight <= 0f)
                return;

            scrollRect.anchorMin = MonitorSafeAnchorMin;
            scrollRect.anchorMax = MonitorSafeAnchorMax;
            scrollRect.pivot = Vector2.one * 0.5f;
            scrollRect.anchoredPosition = Vector2.zero;
            scrollRect.sizeDelta = Vector2.zero;

            RectTransform paper = newspaperScroll.content;
            Vector2 paperSize = paper.sizeDelta;
            float availableWidth = Mathf.Max(1f, safeWidth - PageSafePadding * 2f);
            float availableHeight = Mathf.Max(1f, safeHeight - PageSafePadding * 2f);
            float fitScale = Mathf.Min(
                availableWidth / Mathf.Max(1f, paperSize.x),
                availableHeight / Mathf.Max(1f, paperSize.y));

            paper.anchorMin = Vector2.one * 0.5f;
            paper.anchorMax = Vector2.one * 0.5f;
            paper.pivot = Vector2.one * 0.5f;
            paper.anchoredPosition = Vector2.zero;
            paper.localScale = Vector3.one * fitScale;

            if (continueButton != null && continueButton.transform is RectTransform continueRect)
            {
                continueRect.anchorMin = MonitorSafeAnchorMin;
                continueRect.anchorMax = MonitorSafeAnchorMin;
                continueRect.pivot = Vector2.zero;
                continueRect.anchoredPosition = ContinueSafePadding;
            }
        }

        private void SetContinueInteractable(bool interactable)
        {
            if (continueButtonFeedback != null)
                continueButtonFeedback.SetInteractable(interactable);
            else if (continueButton != null)
                continueButton.interactable = interactable;
        }

        private static void ClearSpawned(List<GameObject> objects)
        {
            foreach (GameObject item in objects)
                if (item != null) Destroy(item);
            objects.Clear();
        }
    }
}
