using ProjectTruth.Localization;
using UnityEngine;

namespace ProjectTruth.Data
{
    [CreateAssetMenu(fileName = "TopNews", menuName = "Project Truth/Newspaper/Top News")]
    public sealed class TopNewsDefinition : StableIdentifiedScriptableObject
    {
        [SerializeField] private string designerName;
        [SerializeField] private string headline;
        [SerializeField] private string subheadline;
        [SerializeField, TextArea(3, 8)] private string body;
        [SerializeField] private Sprite imageSprite;

        public string DesignerName => designerName;
        public string Headline => LocalizedContent.Get(
            "Newspaper", $"newspaper.top_news.{StableId}.headline", headline);
        public string Subheadline => LocalizedContent.Get(
            "Newspaper", $"newspaper.top_news.{StableId}.subheadline", subheadline);
        public string Body => LocalizedContent.Get(
            "Newspaper", $"newspaper.top_news.{StableId}.body", body);
        public Sprite ImageSprite => imageSprite;
    }
}
