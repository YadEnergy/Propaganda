using System.Collections.Generic;
using ProjectTruth.Data;

namespace ProjectTruth.Gameplay
{
    public sealed class SectionChoiceSelection
    {
        private readonly List<ChoiceData> selectedChoices;

        public EditorSectionData Section { get; }
        public IReadOnlyList<ChoiceData> SelectedChoices => selectedChoices;

        public SectionChoiceSelection(EditorSectionData section, params ChoiceData[] selectedChoices)
        {
            Section = section;
            this.selectedChoices = selectedChoices == null
                ? new List<ChoiceData>()
                : new List<ChoiceData>(selectedChoices);
        }
    }

    public sealed class PublicationSelection
    {
        private readonly List<SectionChoiceSelection> sections;

        public IReadOnlyList<SectionChoiceSelection> Sections => sections;

        public PublicationSelection(IEnumerable<SectionChoiceSelection> sections)
        {
            this.sections = sections == null
                ? new List<SectionChoiceSelection>()
                : new List<SectionChoiceSelection>(sections);
        }
    }
}
