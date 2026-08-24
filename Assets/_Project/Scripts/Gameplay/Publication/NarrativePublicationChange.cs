using ProjectTruth.Data;

namespace ProjectTruth.Gameplay
{
    public sealed class NarrativePublicationChange
    {
        public NarrativeDefinition Narrative { get; }
        public int StrengthChange { get; }

        public NarrativePublicationChange(NarrativeDefinition narrative, int strengthChange)
        {
            Narrative = narrative;
            StrengthChange = strengthChange;
        }
    }
}
