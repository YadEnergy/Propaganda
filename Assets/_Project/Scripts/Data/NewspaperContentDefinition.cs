using System;
using System.Collections.Generic;
using ProjectTruth.Localization;
using UnityEngine;

namespace ProjectTruth.Data
{
    [Serializable]
    public sealed class CurrencyRateDefinition
    {
        [SerializeField] private string currencyName;
        [SerializeField] private Sprite iconSprite;
        [SerializeField] private List<float> dailyBaselines = new List<float>();

        [NonSerialized] private string localizationKey;
        public string CurrencyName => string.IsNullOrEmpty(localizationKey)
            ? currencyName
            : LocalizedContent.Get("Newspaper", localizationKey, currencyName);
        public Sprite IconSprite => iconSprite;
        public IReadOnlyList<float> DailyBaselines => dailyBaselines;
        public float GetBaseline(int dayIndex)
        {
            if (dailyBaselines.Count == 0) return 0f;
            return dailyBaselines[Mathf.Clamp(dayIndex, 0, dailyBaselines.Count - 1)];
        }

        internal void BindLocalizationContext(int index)
        {
            localizationKey = $"newspaper.currency.{index + 1:00}.name";
        }
    }

    [Serializable]
    public sealed class NewspaperWeatherDefinition
    {
        [SerializeField] private string conditionLabel;
        [SerializeField] private string temperature;
        [SerializeField, TextArea(1, 3)] private string detailText;
        [SerializeField] private Sprite iconSprite;

        [NonSerialized] private string localizationPrefix;
        public string ConditionLabel => Localized("condition", conditionLabel);
        public string Temperature => temperature;
        public string DetailText => Localized("detail", detailText);
        public Sprite IconSprite => iconSprite;

        internal void BindLocalizationContext(int dayIndex)
        {
            localizationPrefix = $"newspaper.day.{dayIndex + 1:00}.weather";
        }

        private string Localized(string slot, string fallback) => string.IsNullOrEmpty(localizationPrefix)
            ? fallback
            : LocalizedContent.Get("Newspaper", $"{localizationPrefix}.{slot}", fallback);
    }

    [Serializable]
    public sealed class NewspaperDayFlavorDefinition
    {
        [SerializeField] private NewspaperWeatherDefinition tomorrowWeather =
            new NewspaperWeatherDefinition();
        [SerializeField, TextArea(2, 5)] private string callToAction;

        public NewspaperWeatherDefinition TomorrowWeather => tomorrowWeather;
        [NonSerialized] private int localizationDayIndex = -1;
        public string CallToAction => localizationDayIndex < 0
            ? callToAction
            : LocalizedContent.Get(
                "Newspaper",
                $"newspaper.day.{localizationDayIndex + 1:00}.call_to_action",
                callToAction);

        internal void BindLocalizationContext(int dayIndex)
        {
            localizationDayIndex = dayIndex;
            tomorrowWeather?.BindLocalizationContext(dayIndex);
        }
    }

    [CreateAssetMenu(fileName = "NewspaperContent", menuName = "Project Truth/Newspaper/Content")]
    public sealed class NewspaperContentDefinition : ScriptableObject
    {
        [SerializeField] private List<TopNewsDefinition> topNews = new List<TopNewsDefinition>();
        [Header("Top News Campaign Stage Pools")]
        [SerializeField] private List<TopNewsDefinition> earlyTopNews = new List<TopNewsDefinition>();
        [SerializeField] private List<TopNewsDefinition> middleTopNews = new List<TopNewsDefinition>();
        [SerializeField] private List<TopNewsDefinition> lateTopNews = new List<TopNewsDefinition>();
        [SerializeField] private List<CurrencyRateDefinition> currencies =
            new List<CurrencyRateDefinition>();
        [SerializeField] private List<NewspaperDayFlavorDefinition> dayFlavor =
            new List<NewspaperDayFlavorDefinition>();
        [SerializeField, TextArea(2, 4)] private string bottomSlogan =
            "TRUTH IS OUR WEAPON!  |  UNITY IS OUR STRENGTH!  |  THE FUTURE IS OURS!  |  OUR CAUSE IS JUST!";
#if UNITY_EDITOR
        [NonSerialized] private bool validationQueued;
#endif

        public IReadOnlyList<TopNewsDefinition> TopNews => topNews;
        public IReadOnlyList<TopNewsDefinition> EarlyTopNews => earlyTopNews;
        public IReadOnlyList<TopNewsDefinition> MiddleTopNews => middleTopNews;
        public IReadOnlyList<TopNewsDefinition> LateTopNews => lateTopNews;
        public IReadOnlyList<CurrencyRateDefinition> Currencies
        {
            get
            {
                for (int index = 0; index < currencies.Count; index++)
                    currencies[index]?.BindLocalizationContext(index);
                return currencies;
            }
        }
        public IReadOnlyList<NewspaperDayFlavorDefinition> DayFlavor
        {
            get
            {
                for (int index = 0; index < dayFlavor.Count; index++)
                    dayFlavor[index]?.BindLocalizationContext(index);
                return dayFlavor;
            }
        }
        public string BottomSlogan => LocalizedContent.Get(
            "Newspaper", "newspaper.bottom_slogan", bottomSlogan);
        public NewspaperDayFlavorDefinition GetDayFlavor(int dayIndex)
        {
            if (dayFlavor.Count == 0)
                return null;
            int index = Mathf.Clamp(dayIndex, 0, dayFlavor.Count - 1);
            dayFlavor[index]?.BindLocalizationContext(index);
            return dayFlavor[index];
        }

        public IReadOnlyList<TopNewsDefinition> GetTopNewsPool(CampaignContentStage stage)
        {
            switch (stage)
            {
                case CampaignContentStage.Early:
                    return earlyTopNews;
                case CampaignContentStage.Middle:
                    return middleTopNews;
                default:
                    return lateTopNews;
            }
        }

        private void OnValidate()
        {
#if UNITY_EDITOR
            if (validationQueued)
                return;

            validationQueued = true;
            UnityEditor.EditorApplication.delayCall += ValidateAfterAssetImport;
#else
            ValidateSerializedContent();
#endif
        }

#if UNITY_EDITOR
        private void ValidateAfterAssetImport()
        {
            validationQueued = false;
            if (this != null)
                ValidateSerializedContent();
        }
#endif

        private void ValidateSerializedContent()
        {
            if (topNews.Count != 13)
            {
                Debug.LogWarning(
                    $"Newspaper Content '{name}' should contain exactly 13 Top News assets; " +
                    $"found {topNews.Count}.",
                    this);
            }

            ValidateTopNewsPool("Early", earlyTopNews, 5);
            ValidateTopNewsPool("Middle", middleTopNews, 4);
            ValidateTopNewsPool("Late", lateTopNews, 4);

            HashSet<TopNewsDefinition> library = new HashSet<TopNewsDefinition>();
            foreach (TopNewsDefinition story in topNews)
            {
                if (story == null)
                {
                    Debug.LogWarning(
                        $"Newspaper Content '{name}' complete Top News library contains a null reference.",
                        this);
                }
                else if (!library.Add(story))
                {
                    Debug.LogWarning(
                        $"Newspaper Content '{name}' repeats Top News '{story.name}' in its library.",
                        this);
                }
            }

            HashSet<TopNewsDefinition> pooled = new HashSet<TopNewsDefinition>();
            AddTopNewsPoolToSet("Early", earlyTopNews, library, pooled);
            AddTopNewsPoolToSet("Middle", middleTopNews, library, pooled);
            AddTopNewsPoolToSet("Late", lateTopNews, library, pooled);
            if (pooled.Count != library.Count)
            {
                Debug.LogWarning(
                    $"Newspaper Content '{name}' pools reference {pooled.Count}/{library.Count} Top News assets.",
                    this);
            }
        }

        private void ValidateTopNewsPool(
            string poolName,
            IReadOnlyList<TopNewsDefinition> pool,
            int expectedCount)
        {
            if (pool.Count != expectedCount)
            {
                Debug.LogWarning(
                    $"Newspaper Content '{name}' {poolName} Top News pool should contain " +
                    $"{expectedCount} entries; found {pool.Count}.",
                    this);
            }
        }

        private void AddTopNewsPoolToSet(
            string poolName,
            IReadOnlyList<TopNewsDefinition> pool,
            HashSet<TopNewsDefinition> library,
            HashSet<TopNewsDefinition> pooled)
        {
            foreach (TopNewsDefinition story in pool)
            {
                if (story == null)
                {
                    Debug.LogWarning(
                        $"Newspaper Content '{name}' {poolName} Top News pool contains a null reference.",
                        this);
                    continue;
                }
                if (!library.Contains(story))
                {
                    Debug.LogWarning(
                        $"Newspaper Content '{name}' {poolName} pool contains '{story.name}', " +
                        "which is missing from the complete Top News library.",
                        this);
                }
                if (!pooled.Add(story))
                {
                    Debug.LogWarning(
                        $"Newspaper Content '{name}' assigns Top News '{story.name}' to more than one stage.",
                        this);
                }
            }
        }
    }
}
