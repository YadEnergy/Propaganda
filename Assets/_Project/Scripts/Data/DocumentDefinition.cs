using System.Collections.Generic;
using ProjectTruth.Localization;
using UnityEngine;

namespace ProjectTruth.Data
{
    [CreateAssetMenu(fileName = "Document", menuName = "Project Truth/Content/Document")]
    public sealed class DocumentDefinition : StableIdentifiedScriptableObject
    {
        [SerializeField] private string designerName;
        [SerializeField] private string publicationName;
        [SerializeField] private string title;
        [SerializeField] private string metadata;
        [SerializeField] private List<DocumentTextSegmentData> contentSegments =
            new List<DocumentTextSegmentData>();

        public string DesignerName => designerName;
        public string PublicationName => Localized("publication_name", publicationName);
        public string Title => Localized("title", title);
        public string Metadata => Localized("metadata", metadata);
        public IReadOnlyList<DocumentTextSegmentData> ContentSegments
        {
            get
            {
                for (int index = 0; index < contentSegments.Count; index++)
                    contentSegments[index]?.BindLocalizationContext(StableId, index);
                return contentSegments;
            }
        }

        private string Localized(string slot, string fallback) => LocalizedContent.Get(
            "Documents", $"document.{StableId}.{slot}", fallback);

        public bool ContainsRule(LanguageRuleDefinition rule)
        {
            if (rule == null)
                return false;

            foreach (DocumentTextSegmentData segment in contentSegments)
            {
                if (segment != null && segment.Interactive && segment.RequiredLanguageRule == rule)
                    return true;
            }

            return false;
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            if (string.IsNullOrWhiteSpace(StableId))
                Debug.LogWarning($"Document '{name}' is missing a stable ID.", this);
            if (string.IsNullOrWhiteSpace(title))
                Debug.LogWarning($"Document '{name}' is missing its Title.", this);
            if (string.IsNullOrWhiteSpace(publicationName))
                Debug.LogWarning($"Document '{name}' is missing its Publication Name.", this);

            bool hasInteractive = false;
            for (int index = 0; index < contentSegments.Count; index++)
            {
                DocumentTextSegmentData segment = contentSegments[index];
                if (segment == null)
                {
                    Debug.LogWarning($"Document '{name}' has a null segment at index {index}.", this);
                    continue;
                }

                if (string.IsNullOrEmpty(segment.Text))
                    Debug.LogWarning($"Document '{name}' has an empty segment at index {index}.", this);
                if (segment.Interactive)
                {
                    hasInteractive = true;
                    if (
                        segment.RequiredLanguageRule == null &&
                        string.IsNullOrWhiteSpace(segment.PencilAlternativeText))
                    {
                        Debug.LogWarning(
                            $"Document '{name}' decoy segment {index} needs a Pencil Alternative.",
                            this);
                    }
                }
                else if (segment.RequiredLanguageRule != null)
                {
                    Debug.LogWarning(
                        $"Document '{name}' segment {index} references a Language Rule but is not interactive.",
                        this);
                }
            }

            if (!hasInteractive)
                Debug.LogWarning($"Document '{name}' has no interactive spans.", this);
        }
    }
}
