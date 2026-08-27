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
            HideImmediate();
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
            BindWeatherAndCallToAction();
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

        private void BindWeatherAndCallToAction()
        {
            NewspaperDayFlavorDefinition flavor =
                contentDefinition.GetDayFlavor(gameSession.CurrentDayIndex);
            if (flavor == null) return;
            weatherView.Bind(flavor.TomorrowWeather, placeholderSprite);
            callToActionView.Bind(flavor.CallToAction);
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
            RectTransform paper = newspaperScroll.content;
            paper.anchorMin = new Vector2(0.5f, 1f);
            paper.anchorMax = new Vector2(0.5f, 1f);
            paper.pivot = new Vector2(0.5f, 1f);
            paper.localScale = Vector3.one;
            paper.anchoredPosition = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            newspaperScroll.horizontalNormalizedPosition = 0.5f;
            newspaperScroll.verticalNormalizedPosition = 1f;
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
