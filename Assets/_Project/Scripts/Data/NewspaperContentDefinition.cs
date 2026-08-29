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
        [SerializeField] private List<CurrencyRateDefinition> currencies =
            new List<CurrencyRateDefinition>();
        [SerializeField] private List<NewspaperDayFlavorDefinition> dayFlavor =
            new List<NewspaperDayFlavorDefinition>();
        [SerializeField, TextArea(2, 4)] private string bottomSlogan =
            "TRUTH IS OUR WEAPON!  |  UNITY IS OUR STRENGTH!  |  THE FUTURE IS OURS!  |  OUR CAUSE IS JUST!";

        public IReadOnlyList<TopNewsDefinition> TopNews => topNews;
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
    }
}
