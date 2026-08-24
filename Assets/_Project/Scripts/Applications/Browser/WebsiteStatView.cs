using TMPro;
using UnityEngine;

namespace ProjectTruth.Applications.Browser
{
    [DisallowMultipleComponent]
    public sealed class WebsiteStatView : MonoBehaviour
    {
        [SerializeField] private TMP_Text valueText;
        [SerializeField] private GameObject upVisual;
        [SerializeField] private GameObject downVisual;
        [SerializeField] private GameObject neutralVisual;

        public void Display(int currentValue, int previousValue)
        {
            valueText.text = $"{Mathf.Clamp(currentValue, 0, 100)}%";
            upVisual.SetActive(currentValue > previousValue);
            downVisual.SetActive(currentValue < previousValue);
            neutralVisual.SetActive(currentValue == previousValue);
        }
    }
}
