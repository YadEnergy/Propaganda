using System.Collections.Generic;
using UnityEngine;

namespace ProjectTruth.Data
{
    [CreateAssetMenu(fileName = "Report", menuName = "Project Truth/Content/Report")]
    public sealed class ReportData : StableIdentifiedScriptableObject
    {
        [Header("Internal Report")]
        [SerializeField] private string internalTitle;
        [SerializeField, TextArea(8, 24)] private string internalBody;

        [Header("Ordered Mandatory Sections")]
        [SerializeField] private List<EditorSectionData> sections = new List<EditorSectionData>();

        public string InternalTitle => internalTitle;
        public string InternalBody => internalBody;
        public IReadOnlyList<EditorSectionData> Sections => sections;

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
        }
    }
}
