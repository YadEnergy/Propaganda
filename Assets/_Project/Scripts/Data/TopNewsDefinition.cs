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
        public string Headline => headline;
        public string Subheadline => subheadline;
        public string Body => body;
        public Sprite ImageSprite => imageSprite;
    }
}
