using System;
using UnityEngine;

namespace ProjectTruth.Data
{
    [Serializable]
    public sealed class DocumentTextSegmentData
    {
        [SerializeField, TextArea(1, 5)] private string text;
        [SerializeField] private bool interactive;
        [SerializeField] private LanguageRuleDefinition requiredLanguageRule;
        [SerializeField, TextArea(1, 3)] private string pencilAlternativeText;

        public string Text => text;
        public bool Interactive => interactive;
        public LanguageRuleDefinition RequiredLanguageRule => requiredLanguageRule;
        public string PencilAlternativeText => pencilAlternativeText;
    }
}
