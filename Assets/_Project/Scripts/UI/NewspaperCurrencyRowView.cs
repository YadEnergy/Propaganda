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
            rateText.text = rate.ToString("0.0");
            float difference = rate - baseline;
            trendText.text = difference > 0.05f
                ? $"▲ {difference:0.0}"
                : difference < -0.05f ? $"▼ {Mathf.Abs(difference):0.0}" : "— 0.0";
        }
    }
}
