using System;
using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using ProjectTruth.Core;
using ProjectTruth.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectTruth.Applications.Documents
{
    [DisallowMultipleComponent]
    public sealed class InteractiveDocumentTextView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private TMP_Text documentText;
        [SerializeField] private Color editedBackgroundTint = new Color32(176, 62, 57, 82);
        [SerializeField] private Color editedRedactionAccent = new Color32(176, 62, 57, 220);
        [SerializeField, Min(0f)] private float editedTransitionDuration = 0.12f;

        private DocumentRuntimeState runtimeState;
        private Action<int> segmentClicked;
        private Tween editedTransitionTween;

        public TMP_Text DocumentText => documentText;

        public void Display(DocumentRuntimeState state, Action<int> clickHandler)
        {
            runtimeState = state;
            segmentClicked = clickHandler;
            if (documentText == null)
                return;
            documentText.richText = true;
            documentText.text = BuildDisplayText(state);
            editedTransitionTween?.Kill();
            if (editedTransitionDuration > 0f && gameObject.activeInHierarchy)
            {
                Color color = documentText.color;
                const float targetAlpha = 1f;
                color.a = targetAlpha * 0.86f;
                documentText.color = color;
                editedTransitionTween = documentText
                    .DOFade(targetAlpha, editedTransitionDuration)
                    .SetUpdate(true)
                    .OnComplete(() => editedTransitionTween = null);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (runtimeState == null || runtimeState.Printed || documentText == null)
                return;
            int linkIndex = TMP_TextUtilities.FindIntersectingLink(
                documentText,
                eventData.position,
                eventData.pressEventCamera);
            if (linkIndex < 0 || linkIndex >= documentText.textInfo.linkCount)
                return;

            string id = documentText.textInfo.linkInfo[linkIndex].GetLinkID();
            const string prefix = "segment:";
            if (
                id.StartsWith(prefix, StringComparison.Ordinal) &&
                int.TryParse(id.Substring(prefix.Length), out int segmentIndex))
            {
                segmentClicked?.Invoke(segmentIndex);
            }
        }

        private string BuildDisplayText(DocumentRuntimeState state)
        {
            if (state?.Definition == null)
                return string.Empty;

            StringBuilder builder = new StringBuilder();
            IReadOnlyList<DocumentTextSegmentData> segments = state.Definition.ContentSegments;
            for (int index = 0; index < segments.Count; index++)
            {
                DocumentTextSegmentData segment = segments[index];
                if (segment == null)
                    continue;

                string escapedOriginal = Escape(segment.Text);
                if (!segment.Interactive)
                {
                    builder.Append(escapedOriginal);
                    continue;
                }

                builder.Append("<link=\"segment:");
                builder.Append(index);
                builder.Append("\">");
                switch (state.GetSegmentState(index))
                {
                    case DocumentSegmentEditState.Replaced:
                        string replacement = segment.PencilAlternativeText;
                        if (
                            string.IsNullOrWhiteSpace(replacement) &&
                            segment.RequiredLanguageRule != null)
                        {
                            replacement = segment.RequiredLanguageRule.ReplacementText;
                        }
                        builder.Append("<mark=#");
                        builder.Append(ColorUtility.ToHtmlStringRGBA(editedBackgroundTint));
                        builder.Append(">");
                        builder.Append(Escape(string.IsNullOrWhiteSpace(replacement)
                            ? segment.Text
                            : replacement));
                        builder.Append("</mark>");
                        break;
                    case DocumentSegmentEditState.Redacted:
                        builder.Append("<u color=#");
                        builder.Append(ColorUtility.ToHtmlStringRGBA(editedRedactionAccent));
                        builder.Append("><mark=#000000FF><color=#00000000>");
                        builder.Append(escapedOriginal);
                        builder.Append("</color></mark></u>");
                        break;
                    default:
                        builder.Append(escapedOriginal);
                        break;
                }
                builder.Append("</link>");
            }
            return builder.ToString();
        }

        private void OnValidate()
        {
            editedTransitionDuration = Mathf.Max(0f, editedTransitionDuration);
        }

        private void OnDisable()
        {
            editedTransitionTween?.Kill();
            editedTransitionTween = null;
        }

        private static string Escape(string value)
        {
            return string.IsNullOrEmpty(value)
                ? string.Empty
                : value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        }
    }
}
