using System;
using System.Collections.Generic;
using ProjectTruth.Localization;
using UnityEngine;

namespace ProjectTruth.Data
{
    [Serializable]
    public sealed class EditorSectionData
    {
        [SerializeField] private string sectionTitle;
        [SerializeField, Tooltip("Controls whether the selected choice contributes headline text, body text, or no publication text.")]
        private PublicationOutputRole outputRole;
        [SerializeField] private List<ChoiceData> choices = new List<ChoiceData>();

        [System.NonSerialized] private string localizationPrefix;

        public string SectionTitle => string.IsNullOrEmpty(localizationPrefix)
            ? sectionTitle
            : LocalizedContent.Get("Reports", $"{localizationPrefix}.title", sectionTitle);
        public PublicationOutputRole OutputRole => outputRole;
        public IReadOnlyList<ChoiceData> Choices => choices;

        internal void BindLocalizationContext(string reportId, int sectionIndex)
        {
            localizationPrefix = $"report.{reportId}.section.{sectionIndex + 1:00}";
            for (int index = 0; index < choices.Count; index++)
                choices[index]?.BindLocalizationContext(localizationPrefix, index);
        }

        public EditorSectionData()
        {
        }

        public EditorSectionData(
            string sectionTitle,
            PublicationOutputRole outputRole,
            params ChoiceData[] choices)
        {
            this.sectionTitle = sectionTitle;
            this.outputRole = outputRole;
            this.choices = new List<ChoiceData>(choices);
        }
    }
}
