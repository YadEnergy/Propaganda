using ProjectTruth.Data;

namespace ProjectTruth.Gameplay
{
    public readonly struct NarrativeStateResolution
    {
        public NarrativeStateData State { get; }
        public int StateIndex { get; }
        public int MatchingStateCount { get; }
        public bool IsUnique => MatchingStateCount == 1;

        public NarrativeStateResolution(
            NarrativeStateData state,
            int stateIndex,
            int matchingStateCount)
        {
            State = state;
            StateIndex = stateIndex;
            MatchingStateCount = matchingStateCount;
        }
    }

    public static class NarrativeStateResolver
    {
        public const int NeutralDisplayStateIdentity = -1;

        public static NarrativeStateResolution Resolve(
            NarrativeDefinition narrative,
            int strength)
        {
            if (narrative == null)
            {
                return new NarrativeStateResolution(null, -1, 0);
            }

            NarrativeStateData resolvedState = null;
            int resolvedIndex = -1;
            int matchingStates = 0;
            for (int index = 0; index < narrative.States.Count; index++)
            {
                NarrativeStateData state = narrative.States[index];
                if (
                    state != null &&
                    strength >= state.MinStrength &&
                    strength <= state.MaxStrength)
                {
                    resolvedState = state;
                    resolvedIndex = index;
                    matchingStates++;
                }
            }

            return new NarrativeStateResolution(resolvedState, resolvedIndex, matchingStates);
        }

        public static int GetNotebookDisplayStateIdentity(NarrativeStateResolution resolution)
        {
            return resolution.IsUnique &&
                resolution.State != null &&
                resolution.State.VisibleInNotebook
                    ? resolution.StateIndex
                    : NeutralDisplayStateIdentity;
        }
    }
}
