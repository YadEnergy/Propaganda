using System;
using ProjectTruth.Localization;
using UnityEngine;

namespace ProjectTruth.Data
{
    [Serializable]
    public sealed class DocumentTextSegmentData
    {
        [SerializeField, TextArea(1, 5)] private string text;
        [SerializeField] private bool interactive;
        [SerializeField] private LanguageRuleDefinition requiredLanguageRule;
        [SerializeField, TextArea(1, 3)] private string pencilAlternativeText;

        [NonSerialized] private string localizationPrefix;

        public string Text => Localized("text", text);
        public string RawText => text;
        public bool Interactive => interactive;
        public LanguageRuleDefinition RequiredLanguageRule => requiredLanguageRule;
        public string PencilAlternativeText => Localized("pencil_alternative", pencilAlternativeText);
        public string RawPencilAlternativeText => pencilAlternativeText;

        internal void BindLocalizationContext(string documentId, int segmentIndex)
        {
            localizationPrefix = $"document.{documentId}.segment.{segmentIndex + 1:00}";
        }

        private string Localized(string slot, string fallback) => string.IsNullOrEmpty(localizationPrefix)
            ? fallback
            : LocalizedContent.Get("Documents", $"{localizationPrefix}.{slot}", fallback);
    }
}
