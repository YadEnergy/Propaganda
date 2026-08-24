using System;
using ProjectTruth.Data;
using UnityEngine;

namespace ProjectTruth.Core
{
    [Serializable]
    public sealed class NarrativeRuntimeState
    {
        [SerializeField] private NarrativeDefinition definition;
        [SerializeField] private int currentStrength;

        public NarrativeDefinition Definition => definition;
        public int CurrentStrength => currentStrength;

        public NarrativeRuntimeState(NarrativeDefinition definition)
        {
            this.definition = definition;
            currentStrength = definition == null
                ? 0
                : Mathf.Clamp(
                    definition.InitialStrength,
                    definition.MinimumStrength,
                    definition.MaximumStrength);
        }

        internal bool ApplyChange(int amount, out int previousStrength)
        {
            previousStrength = currentStrength;
            if (definition == null)
            {
                return false;
            }

            long changedStrength = (long)currentStrength + amount;
            int nextStrength = (int)System.Math.Max(
                definition.MinimumStrength,
                System.Math.Min(definition.MaximumStrength, changedStrength));

            if (nextStrength == currentStrength)
            {
                return false;
            }

            currentStrength = nextStrength;
            return true;
        }
    }
}
