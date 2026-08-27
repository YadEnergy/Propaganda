using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.UI
{
    public sealed class NewspaperCurrencyRowView : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text currencyNameText;
        [SerializeField] private TMP_Text rateText;
        [SerializeField] private TMP_Text trendText;

        public void Bind(string currencyName, Sprite icon, float rate, float baseline)
        {
            iconImage.sprite = icon;
            iconImage.preserveAspect = true;
            currencyNameText.text = currencyName;
            rateText.text = rate.ToString("F1", CultureInfo.InvariantCulture);
            float difference = rate - baseline;
            trendText.text = difference > 0.05f
                ? "▲ " + difference.ToString("F1", CultureInfo.InvariantCulture)
                : difference < -0.05f
                    ? "▼ " + Mathf.Abs(difference).ToString("F1", CultureInfo.InvariantCulture)
                    : "— 0.0";
        }
    }
}
