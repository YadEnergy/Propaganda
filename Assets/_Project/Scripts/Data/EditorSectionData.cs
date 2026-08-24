using System;
using System.Collections.Generic;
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

        public string SectionTitle => sectionTitle;
        public PublicationOutputRole OutputRole => outputRole;
        public IReadOnlyList<ChoiceData> Choices => choices;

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
