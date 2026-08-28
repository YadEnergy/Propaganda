using System;
using System.Collections.Generic;
using ProjectTruth.Core;
using ProjectTruth.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class NewspaperView : MonoBehaviour
    {
        private static readonly Vector2 MonitorSafeInsets = new Vector2(124f, 126f);
        private static readonly Vector2 ContinueSafePadding = new Vector2(48f, 36f);
        private const float PageSafePadding = 16f;

        [Header("State and Content")]
        [SerializeField] private GameSession gameSession;
        [SerializeField] private NewspaperContentDefinition contentDefinition;
        [SerializeField] private Sprite placeholderSprite;

        [Header("Presentation")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private ScrollRect newspaperScroll;
        [SerializeField] private Image ministryEmblem;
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

        private readonly List<TopNewsDefinition> unusedTopNews = new List<TopNewsDefinition>();
        private readonly List<GameObject> spawnedRows = new List<GameObject>();
        private readonly List<GameObject> spawnedArticles = new List<GameObject>();
        private readonly List<float> resolvedCurrencyRates = new List<float>();
        private System.Random random;
        private Action continueAction;
        private int preparedDayIndex = -1;
        private int resolvedCurrencyDayIndex = -1;
        private bool continueConsumed;

        public bool IsVisible => canvasGroup != null && canvasGroup.alpha > 0.5f;

        private void Awake()
        {
            random = new System.Random(Guid.NewGuid().GetHashCode());
            continueButton.onClick.AddListener(HandleContinue);
            ConfigureExpandedSidebar();
            ApplyResponsiveLayout();
            HideImmediate();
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

            if (gameSession.CurrentDayIndex <= preparedDayIndex)
                unusedTopNews.Clear();
            preparedDayIndex = gameSession.CurrentDayIndex;
            continueAction = onContinue;
            continueConsumed = false;
            BindHeader();
            BindTopNews();
            BindCurrency();
            BindWeather();
            BindPlayerArticles();
            bottomSloganText.text = contentDefinition.BottomSlogan;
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
            int dayNumber = gameSession.CurrentDayIndex + 1;
            issueText.text = $"No. {60 + dayNumber}  ({2448 + dayNumber})";
            DateTime date = gameSession.Campaign.GetStartDateOrFallback().AddDays(gameSession.CurrentDayIndex);
            dateText.text = date.ToString("dddd, d MMMM yyyy").ToUpperInvariant();
            circulationText.text = $"CIRCULATION {72000 + dayNumber * 1100:N0} COPIES";
            publicTrustText.text = $"{gameSession.PublicTrust}%";
            ministryLoyaltyText.text = $"{gameSession.MinistryLoyalty}%";
            ministryEmblem.preserveAspect = true;
        }

        private void BindTopNews()
        {
            if (unusedTopNews.Count == 0)
            {
                foreach (TopNewsDefinition story in contentDefinition.TopNews)
                    if (story != null) unusedTopNews.Add(story);
            }
            if (unusedTopNews.Count == 0) return;
            int selectedIndex = random.Next(unusedTopNews.Count);
            TopNewsDefinition selected = unusedTopNews[selectedIndex];
            unusedTopNews.RemoveAt(selectedIndex);
            topNewsView.Bind(selected, placeholderSprite);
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

            float safeWidth = root.rect.width - MonitorSafeInsets.x * 2f;
            float safeHeight = root.rect.height - MonitorSafeInsets.y * 2f;
            if (safeWidth <= 0f || safeHeight <= 0f)
                return;

            scrollRect.anchorMin = Vector2.one * 0.5f;
            scrollRect.anchorMax = Vector2.one * 0.5f;
            scrollRect.pivot = Vector2.one * 0.5f;
            scrollRect.anchoredPosition = Vector2.zero;
            scrollRect.sizeDelta = new Vector2(safeWidth, safeHeight);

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
                float safeLeft = Mathf.Max(0f, (root.rect.width - safeWidth) * 0.5f);
                float safeBottom = Mathf.Max(0f, (root.rect.height - safeHeight) * 0.5f);
                continueRect.anchorMin = Vector2.zero;
                continueRect.anchorMax = Vector2.zero;
                continueRect.pivot = Vector2.zero;
                continueRect.anchoredPosition = new Vector2(
                    safeLeft + ContinueSafePadding.x,
                    safeBottom + ContinueSafePadding.y);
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
