using System.Collections.Generic;
using ProjectTruth.Localization;
using UnityEngine;

namespace ProjectTruth.Data
{
    [CreateAssetMenu(fileName = "Narrative", menuName = "Project Truth/Content/Narrative")]
    public sealed class NarrativeDefinition : StableIdentifiedScriptableObject
    {
        [Header("Designer Identity")]
        [SerializeField, Tooltip("Human-readable name used by designers. Player-facing text belongs in each state.")]
        private string designerName;
        [SerializeField, Tooltip("Player-facing category label used by the Notebook application.")]
        private string notebookLabel;

        [Header("Configurable Strength Bounds")]
        [SerializeField] private int minimumStrength = -10;
        [SerializeField] private int initialStrength;
        [SerializeField] private int maximumStrength = 10;

        [Header("Ordered Narrative States")]
        [SerializeField] private List<NarrativeStateData> states = new List<NarrativeStateData>();

        public string DesignerName => designerName;
        public string NotebookLabel => LocalizedContent.Get(
            "Notebook",
            $"narrative.{StableId}.label",
            string.IsNullOrWhiteSpace(notebookLabel) ? designerName : notebookLabel);
        public int MinimumStrength => minimumStrength;
        public int InitialStrength => initialStrength;
        public int MaximumStrength => maximumStrength;
        public IReadOnlyList<NarrativeStateData> States
        {
            get
            {
                for (int index = 0; index < states.Count; index++)
                    states[index]?.BindLocalizationContext(StableId, index);
                return states;
            }
        }

        protected override void OnValidate()
        {
            base.OnValidate();

            if (minimumStrength > maximumStrength)
            {
                Debug.LogWarning(
                    $"Narrative '{name}' has Minimum Strength greater than Maximum Strength.",
                    this);
                return;
            }

            if (initialStrength < minimumStrength || initialStrength > maximumStrength)
            {
                Debug.LogWarning(
                    $"Narrative '{name}' has Initial Strength {initialStrength} outside its configured bounds " +
                    $"[{minimumStrength}, {maximumStrength}].",
                    this);
            }

            ValidateStateRanges();
        }

        private void ValidateStateRanges()
        {
            List<NarrativeStateData> orderedStates = new List<NarrativeStateData>();
            foreach (NarrativeStateData state in states)
            {
                if (state == null)
                {
                    continue;
                }

                if (state.MinStrength > state.MaxStrength)
                {
                    Debug.LogWarning(
                        $"Narrative '{name}' has a state whose Min Strength is greater than its Max Strength.",
                        this);
                    continue;
                }

                if (state.MinStrength < minimumStrength || state.MaxStrength > maximumStrength)
                {
                    Debug.LogWarning(
                        $"Narrative '{name}' has state range [{state.MinStrength}, {state.MaxStrength}] outside " +
                        $"its configured bounds [{minimumStrength}, {maximumStrength}].",
                        this);
                }

                orderedStates.Add(state);
            }

            orderedStates.Sort((left, right) => left.MinStrength.CompareTo(right.MinStrength));
            long nextUncoveredStrength = minimumStrength;

            foreach (NarrativeStateData state in orderedStates)
            {
                if (state.MinStrength < nextUncoveredStrength)
                {
                    Debug.LogWarning(
                        $"Narrative '{name}' has overlapping state ranges near strength {state.MinStrength}.",
                        this);
                }
                else if (state.MinStrength > nextUncoveredStrength)
                {
                    Debug.LogWarning(
                        $"Narrative '{name}' has an uncovered strength range from {nextUncoveredStrength} " +
                        $"to {state.MinStrength - 1}.",
                        this);
                }

                nextUncoveredStrength = System.Math.Max(nextUncoveredStrength, (long)state.MaxStrength + 1L);
            }

            if (nextUncoveredStrength <= maximumStrength)
            {
                Debug.LogWarning(
                    $"Narrative '{name}' has an uncovered strength range from {nextUncoveredStrength} " +
                    $"to {maximumStrength}.",
                    this);
            }
        }
    }
}
