using ProjectTruth.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.UI
{
    public sealed class NewspaperWeatherView : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text conditionText;
        [SerializeField] private TMP_Text temperatureText;
        [SerializeField] private TMP_Text detailText;

        public void Bind(NewspaperWeatherDefinition weather, Sprite placeholder)
        {
            if (weather == null) return;
            iconImage.sprite = weather.IconSprite == null ? placeholder : weather.IconSprite;
            iconImage.preserveAspect = true;
            conditionText.text = weather.ConditionLabel;
            temperatureText.text = weather.Temperature;
            detailText.text = weather.DetailText;
        }
    }
}
