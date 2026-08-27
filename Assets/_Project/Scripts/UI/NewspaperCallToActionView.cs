using TMPro;
using UnityEngine;

namespace ProjectTruth.UI
{
    public sealed class NewspaperCallToActionView : MonoBehaviour
    {
        [SerializeField] private TMP_Text messageText;

        public void Bind(string message)
        {
            messageText.text = message ?? string.Empty;
        }
    }
}
