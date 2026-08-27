using ProjectTruth.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.UI
{
    public sealed class NewspaperTopNewsView : MonoBehaviour
    {
        [SerializeField] private TMP_Text headlineText;
        [SerializeField] private TMP_Text subheadlineText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private Image storyImage;

        public void Bind(TopNewsDefinition definition, Sprite placeholder)
        {
            if (definition == null) return;
            headlineText.text = definition.Headline;
            subheadlineText.text = definition.Subheadline;
            subheadlineText.gameObject.SetActive(!string.IsNullOrWhiteSpace(definition.Subheadline));
            bodyText.text = definition.Body;
            storyImage.sprite = definition.ImageSprite == null ? placeholder : definition.ImageSprite;
            storyImage.preserveAspect = true;
        }
    }
}
