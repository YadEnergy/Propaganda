using System.Collections.Generic;
using ProjectTruth.Localization;
using UnityEngine;

namespace ProjectTruth.Data
{
    [CreateAssetMenu(fileName = "Report", menuName = "Project Truth/Content/Report")]
    public sealed class ReportData : StableIdentifiedScriptableObject
    {
        [Header("Internal Report")]
        [SerializeField] private string internalTitle;
        [SerializeField, TextArea(8, 24)] private string internalBody;

        [Header("Document Metadata")]
        [SerializeField] private string source;
        [SerializeField] private string department;
        [SerializeField] private string location;
        [SerializeField] private string classification;
        [SerializeField] private string referenceCode;

        [Header("Official Signatory")]
        [SerializeField] private string signatoryRole;
        [SerializeField] private string signatoryName;

        [Header("Ordered Mandatory Sections")]
        [SerializeField] private List<EditorSectionData> sections = new List<EditorSectionData>();
        [SerializeField] private bool enforceCampaignStructure;

        public string InternalTitle => Localized("title", internalTitle);
        public string InternalBody => Localized("body", internalBody);
        public string Source => Localized("source", source);
        public string Department => Localized("department", department);
        public string Location => Localized("location", location);
        public string Classification => Localized("classification", classification);
        public string ReferenceCode => referenceCode;
        public string SignatoryRole => Localized("signatory_role", signatoryRole);
        public string SignatoryName => Localized("signatory_name", signatoryName);
        public IReadOnlyList<EditorSectionData> Sections
        {
            get
            {
                for (int index = 0; index < sections.Count; index++)
                    sections[index]?.BindLocalizationContext(StableId, index);
                return sections;
            }
        }

        private string Localized(string slot, string fallback) => LocalizedContent.Get(
            "Reports", $"report.{StableId}.{slot}", fallback);

        protected override void OnValidate()
        {
            base.OnValidate();

            int headlineCount = 0;
            foreach (EditorSectionData section in sections)
            {
                if (section != null && section.OutputRole == PublicationOutputRole.Headline)
                {
                    headlineCount++;
                }
            }

            if (headlineCount > 1)
            {
                Debug.LogWarning(
                    $"Report '{name}' has {headlineCount} Headline sections. A report should contain at most one.",
                    this);
            }


            if (!enforceCampaignStructure)
            {
                return;
            }

            if (sections.Count != 5)
            {
                Debug.LogWarning($"Campaign Report '{name}' must contain exactly five Sections.", this);
                return;
            }

            for (int sectionIndex = 0; sectionIndex < sections.Count; sectionIndex++)
            {
                EditorSectionData section = sections[sectionIndex];
                if (section == null || section.Choices.Count != 3)
                {
                    Debug.LogWarning(
                        $"Campaign Report '{name}' Section {sectionIndex + 1} must contain exactly three Choices.",
                        this);
                    continue;
                }

                int conditionChoices = 0;
                foreach (ChoiceData choice in section.Choices)
                {
                    if (choice != null && choice.HiddenConditions.Count > 0)
                    {
                        conditionChoices++;
                    }
                }

                int expected = sectionIndex == sections.Count - 1 ? 3 : 1;
                if (conditionChoices != expected)
                {
                    Debug.LogWarning(
                        $"Campaign Report '{name}' Section '{section.SectionTitle}' has " +
                        $"{conditionChoices} Condition Choices; expected {expected}.",
                        this);
                }
            }
        }
    }
}
