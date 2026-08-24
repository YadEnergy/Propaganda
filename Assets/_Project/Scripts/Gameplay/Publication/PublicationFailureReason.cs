namespace ProjectTruth.Gameplay
{
    public enum PublicationFailureReason
    {
        None,
        MissingSession,
        MissingReport,
        MissingSelections,
        InvalidReportStructure,
        MissingSectionSelection,
        MultipleSelectionsForSection,
        ForeignSection,
        ForeignChoice,
        MissingHeadline,
        MissingNarrativeDefinition,
        MissingNarrativeRuntimeState,
        NumericOverflow
    }
}
