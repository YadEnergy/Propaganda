using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectTruth.Data
{
    [Serializable]
    public sealed class CurrencyRateDefinition
    {
        [SerializeField] private string currencyName;
        [SerializeField] private Sprite iconSprite;
        [SerializeField] private List<float> dailyBaselines = new List<float>();

        public string CurrencyName => currencyName;
        public Sprite IconSprite => iconSprite;
        public IReadOnlyList<float> DailyBaselines => dailyBaselines;
        public float GetBaseline(int dayIndex)
        {
            if (dailyBaselines.Count == 0) return 0f;
            return dailyBaselines[Mathf.Clamp(dayIndex, 0, dailyBaselines.Count - 1)];
        }
    }

    [Serializable]
    public sealed class NewspaperWeatherDefinition
    {
        [SerializeField] private string conditionLabel;
        [SerializeField] private string temperature;
        [SerializeField, TextArea(1, 3)] private string detailText;
        [SerializeField] private Sprite iconSprite;

        public string ConditionLabel => conditionLabel;
        public string Temperature => temperature;
        public string DetailText => detailText;
        public Sprite IconSprite => iconSprite;
    }

    [Serializable]
    public sealed class NewspaperDayFlavorDefinition
    {
        [SerializeField] private NewspaperWeatherDefinition tomorrowWeather =
            new NewspaperWeatherDefinition();
        [SerializeField, TextArea(2, 5)] private string callToAction;

        public NewspaperWeatherDefinition TomorrowWeather => tomorrowWeather;
        public string CallToAction => callToAction;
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
        public IReadOnlyList<CurrencyRateDefinition> Currencies => currencies;
        public IReadOnlyList<NewspaperDayFlavorDefinition> DayFlavor => dayFlavor;
        public string BottomSlogan => bottomSlogan;
        public NewspaperDayFlavorDefinition GetDayFlavor(int dayIndex)
        {
            return dayFlavor.Count == 0
                ? null
                : dayFlavor[Mathf.Clamp(dayIndex, 0, dayFlavor.Count - 1)];
        }
    }
}
