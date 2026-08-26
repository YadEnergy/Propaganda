using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.Applications.Browser
{
    [DisallowMultipleComponent]
    public sealed class PublishButtonView : MonoBehaviour
    {
        [Header("Authored References")]
        [SerializeField] private Button button;
        [SerializeField] private GameObject enabledVisual;
        [SerializeField] private GameObject disabledVisual;
        [SerializeField] private Image incompleteVisualImage;
        [SerializeField] private RectTransform animatedRoot;

        [Header("Selection Progress Presentation")]
        [SerializeField] private Color noSelectionColor = new Color32(132, 137, 132, 255);
        [SerializeField] private Color partialSelectionColor = new Color32(210, 169, 67, 255);

        [Header("Availability Presentation")]
        [SerializeField, Min(0f)] private float emphasisDuration = 0.16f;
        [SerializeField] private float emphasisScale = 1.025f;
        [SerializeField] private Ease emphasisEase = Ease.OutQuad;

        private Action publishCallback;
        private Tween emphasisTween;
        private bool available;
        private bool initialized;

        public void Initialize(Action callback)
        {
            publishCallback = callback;
            if (!initialized)
            {
                button.onClick.AddListener(Publish);
                initialized = true;
            }
        }

        public void SetAvailable(bool isAvailable)
        {
            SetSelectionState(isAvailable, isAvailable);
        }

        public void SetSelectionState(bool hasAnySelection, bool isComplete)
        {
            bool becameAvailable = !available && isComplete;
            available = isComplete;
            button.interactable = true;
            enabledVisual.SetActive(available);
            disabledVisual.SetActive(!available);
            if (incompleteVisualImage == null && disabledVisual != null)
            {
                incompleteVisualImage = disabledVisual.GetComponent<Image>();
            }
            if (incompleteVisualImage != null)
                incompleteVisualImage.color = hasAnySelection
                    ? partialSelectionColor
                    : noSelectionColor;

            emphasisTween?.Kill();
            animatedRoot.localScale = Vector3.one;
            if (!becameAvailable || emphasisDuration <= 0f)
            {
                return;
            }

            emphasisTween = DOTween.Sequence()
                .Append(animatedRoot.DOScale(emphasisScale, emphasisDuration * 0.5f).SetEase(emphasisEase))
                .Append(animatedRoot.DOScale(1f, emphasisDuration * 0.5f).SetEase(emphasisEase))
                .OnComplete(() => emphasisTween = null);
        }

        private void Publish()
        {
            publishCallback?.Invoke();
        }

        private void OnDisable()
        {
            emphasisTween?.Kill();
            emphasisTween = null;
            if (animatedRoot != null)
            {
                animatedRoot.localScale = Vector3.one;
            }
        }

        private void OnDestroy()
        {
            if (initialized && button != null)
            {
                button.onClick.RemoveListener(Publish);
            }

            emphasisTween?.Kill();
        }

        private void OnValidate()
        {
            emphasisDuration = Mathf.Max(0f, emphasisDuration);
            emphasisScale = Mathf.Max(1f, emphasisScale);
        }
    }
}
