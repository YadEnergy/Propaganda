using System;
using System.Collections.Generic;
using ProjectTruth.Data;
using UnityEngine;

namespace ProjectTruth.Core
{
    public enum DocumentStatus
    {
        Unreviewed,
        Editing,
        Printed
    }

    public enum DocumentSegmentEditState
    {
        Original,
        Replaced,
        Redacted
    }

    [Serializable]
    public sealed class DocumentRuntimeState
    {
        [SerializeField] private DocumentDefinition definition;
        [SerializeField] private bool opened;
        [SerializeField] private bool printed;
        [SerializeField] private List<DocumentSegmentEditState> segmentStates =
            new List<DocumentSegmentEditState>();

        public DocumentDefinition Definition => definition;
        public bool Printed => printed;
        public DocumentStatus Status => printed
            ? DocumentStatus.Printed
            : opened ? DocumentStatus.Editing : DocumentStatus.Unreviewed;
        public IReadOnlyList<DocumentSegmentEditState> SegmentStates => segmentStates;

        public DocumentRuntimeState(DocumentDefinition definition)
        {
            this.definition = definition;
            int count = definition == null ? 0 : definition.ContentSegments.Count;
            for (int index = 0; index < count; index++)
                segmentStates.Add(DocumentSegmentEditState.Original);
        }

        public DocumentSegmentEditState GetSegmentState(int index)
        {
            return index >= 0 && index < segmentStates.Count
                ? segmentStates[index]
                : DocumentSegmentEditState.Original;
        }

        public bool MarkOpened()
        {
            if (printed || opened)
                return false;
            opened = true;
            return true;
        }

        public bool TryEdit(int segmentIndex, DocumentSegmentEditState state)
        {
            if (
                printed ||
                state == DocumentSegmentEditState.Original ||
                definition == null ||
                segmentIndex < 0 ||
                segmentIndex >= definition.ContentSegments.Count ||
                segmentIndex >= segmentStates.Count ||
                segmentStates[segmentIndex] != DocumentSegmentEditState.Original)
            {
                return false;
            }

            DocumentTextSegmentData segment = definition.ContentSegments[segmentIndex];
            if (segment == null || !segment.Interactive)
                return false;

            opened = true;
            segmentStates[segmentIndex] = state;
            return true;
        }

        public bool TryRevert(int segmentIndex)
        {
            if (
                printed ||
                definition == null ||
                segmentIndex < 0 ||
                segmentIndex >= definition.ContentSegments.Count ||
                segmentIndex >= segmentStates.Count ||
                segmentStates[segmentIndex] == DocumentSegmentEditState.Original)
            {
                return false;
            }

            DocumentTextSegmentData segment = definition.ContentSegments[segmentIndex];
            if (segment == null || !segment.Interactive)
                return false;

            opened = true;
            segmentStates[segmentIndex] = DocumentSegmentEditState.Original;
            return true;
        }

        internal bool MarkPrinted()
        {
            if (printed)
                return false;
            opened = true;
            printed = true;
            return true;
        }
    }
}
