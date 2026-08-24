using System;
using UnityEngine;

namespace ProjectTruth.Data
{
    public abstract class StableIdentifiedScriptableObject : ScriptableObject
    {
        [SerializeField, HideInInspector] private string stableId;

        public string StableId => stableId;

        protected virtual void OnEnable()
        {
            EnsureStableId();
        }

        protected virtual void OnValidate()
        {
            EnsureStableId();
        }

        private void EnsureStableId()
        {
            if (string.IsNullOrWhiteSpace(stableId))
            {
                stableId = Guid.NewGuid().ToString("N");
            }
        }
    }
}
