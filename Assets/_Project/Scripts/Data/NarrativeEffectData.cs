using System;
using UnityEngine;

namespace ProjectTruth.Data
{
    [Serializable]
    public sealed class NarrativeEffectData
    {
        [SerializeField] private NarrativeDefinition narrative;
        [SerializeField, Tooltip("Signed strength change to apply in a later gameplay phase.")]
        private int strengthChange;

        public NarrativeDefinition Narrative => narrative;
        public int StrengthChange => strengthChange;

        public NarrativeEffectData()
        {
        }

        public NarrativeEffectData(NarrativeDefinition narrative, int strengthChange)
        {
            this.narrative = narrative;
            this.strengthChange = strengthChange;
        }
    }
}
