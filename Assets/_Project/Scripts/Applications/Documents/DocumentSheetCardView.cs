using System;
using DG.Tweening;
using ProjectTruth.Core;
using ProjectTruth.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.Applications.Documents
{
    [DisallowMultipleComponent]
    public sealed class DocumentSheetCardView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text publicationText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text metadataText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private CanvasGroup printedStamp;
        [SerializeField] private RectTransform printedStampTransform;
        [SerializeField, Min(0f)] private float stampDuration = 0.18f;
        [SerializeField] private Ease stampEase = Ease.OutBack;

        private DocumentRuntimeState state;
        private Action<DocumentRuntimeState> selected;
        private bool displayedPrinted;
        private Tween stampTween;

        public RectTransform RectTransform => transform as RectTransform;

        public void Bind(
            DocumentRuntimeState runtimeState,
            Action<DocumentRuntimeState> selectedHandler)
        {
            state = runtimeState;
            selected = selectedHandler;
            button.onClick.RemoveListener(HandleSelected);
            button.onClick.AddListener(HandleSelected);
            Refresh(false);
        }

        public void Refresh(bool animatePrintedStamp = true)
        {
            if (state?.Definition == null)
                return;
            publicationText.text = state.Definition.PublicationName;
            titleText.text = state.Definition.Title;
            bool hasMetadata = !string.IsNullOrWhiteSpace(state.Definition.Metadata);
            metadataText.gameObject.SetActive(hasMetadata);
            metadataText.text = hasMetadata ? state.Definition.Metadata : string.Empty;
            statusText.text = state.Status == DocumentStatus.Printed
                ? LocalizedContent.Get("UI", "ui.documents.status.printed", "PRINTED")
                : state.Status == DocumentStatus.Editing
                    ? LocalizedContent.Get("UI", "ui.documents.status.editing", "EDITING")
                    : LocalizedContent.Get("UI", "ui.documents.status.unreviewed", "UNREVIEWED");
            button.interactable = !state.Printed;

            bool newlyPrinted = state.Printed && !displayedPrinted;
            displayedPrinted = state.Printed;
            stampTween?.Kill();
            if (printedStamp == null || printedStampTransform == null)
                return;
            printedStamp.gameObject.SetActive(state.Printed);
            printedStamp.alpha = state.Printed ? 1f : 0f;
            printedStampTransform.localScale = Vector3.one;
            if (newlyPrinted && animatePrintedStamp && stampDuration > 0f)
            {
                printedStamp.alpha = 0f;
                printedStampTransform.localScale = Vector3.one * 1.35f;
                stampTween = DOTween.Sequence()
                    .SetUpdate(true)
                    .Join(printedStamp.DOFade(1f, stampDuration * 0.65f))
                    .Join(printedStampTransform.DOScale(1f, stampDuration).SetEase(stampEase))
                    .OnComplete(() => stampTween = null);
            }
        }

        private void HandleSelected()
        {
            if (state != null && !state.Printed)
                selected?.Invoke(state);
        }

        private void OnDestroy()
        {
            stampTween?.Kill();
            if (button != null)
                button.onClick.RemoveListener(HandleSelected);
        }

        private void OnValidate()
        {
            stampDuration = Mathf.Max(0f, stampDuration);
        }
    }
}
