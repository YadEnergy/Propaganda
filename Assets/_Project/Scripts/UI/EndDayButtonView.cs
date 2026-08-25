using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class EndDayButtonView : MonoBehaviour
    {
        [Header("Authored References")]
        [SerializeField] private Button button;
        [SerializeField] private CanvasGroup disabledVisual;
        [SerializeField] private CanvasGroup activeVisual;
        [SerializeField] private CanvasGroup glowVisual;
        [SerializeField] private RectTransform animatedRoot;

        [Header("State Transition")]
        [SerializeField, Min(0f)] private float stateFadeDuration = 0.16f;
        [SerializeField] private Ease stateFadeEase = Ease.OutQuad;

        [Header("Availability Emphasis")]
        [SerializeField, Min(0f)] private float glowFadeInDuration = 0.16f;
        [SerializeField, Min(0f)] private float glowHoldDuration = 1.25f;
        [SerializeField, Min(0f)] private float glowFadeOutDuration = 0.5f;
        [SerializeField, Min(1f)] private float emphasizedScale = 1.06f;
        [SerializeField, Min(0f)] private float scaleDuration = 0.22f;
        [SerializeField] private Ease emphasisEase = Ease.OutBack;

        private Action clicked;
        private Sequence presentationSequence;
        private bool available;

        private void Awake()
        {
            button.onClick.AddListener(HandleClicked);
        }

        private void OnDestroy()
        {
            presentationSequence?.Kill();
            if (button != null)
            {
                button.onClick.RemoveListener(HandleClicked);
            }
        }

        private void OnDisable()
        {
            presentationSequence?.Kill();
            presentationSequence = null;
            if (animatedRoot != null)
            {
                animatedRoot.localScale = Vector3.one;
            }

            if (glowVisual != null)
            {
                glowVisual.alpha = 0f;
            }
        }

        public void Bind(Action clickHandler)
        {
            clicked = clickHandler;
        }

        public void SetAvailable(bool isAvailable, bool emphasize)
        {
            available = isAvailable;
            presentationSequence?.Kill();
            presentationSequence = null;
            animatedRoot.localScale = Vector3.one;
            button.interactable = available;

            if (!emphasize)
            {
                disabledVisual.alpha = available ? 0f : 1f;
                activeVisual.alpha = available ? 1f : 0f;
                glowVisual.alpha = 0f;
                return;
            }

            glowVisual.alpha = 0f;
            presentationSequence = DOTween.Sequence()
                .SetUpdate(true)
                .Join(disabledVisual.DOFade(0f, stateFadeDuration).SetEase(stateFadeEase))
                .Join(activeVisual.DOFade(1f, stateFadeDuration).SetEase(stateFadeEase))
                .Join(glowVisual.DOFade(1f, glowFadeInDuration).SetEase(stateFadeEase))
                .Join(animatedRoot.DOScale(emphasizedScale, scaleDuration).SetEase(emphasisEase))
                .Append(animatedRoot.DOScale(1f, scaleDuration).SetEase(Ease.OutCubic))
                .AppendInterval(glowHoldDuration)
                .Append(glowVisual.DOFade(0f, glowFadeOutDuration).SetEase(Ease.OutQuad))
                .OnComplete(() => presentationSequence = null);
        }

        public void SetInteractionBlocked(bool blocked)
        {
            button.interactable = available && !blocked;
        }

        private void HandleClicked()
        {
            if (available)
            {
                clicked?.Invoke();
            }
        }

        private void OnValidate()
        {
            stateFadeDuration = Mathf.Max(0f, stateFadeDuration);
            glowFadeInDuration = Mathf.Max(0f, glowFadeInDuration);
            glowHoldDuration = Mathf.Max(0f, glowHoldDuration);
            glowFadeOutDuration = Mathf.Max(0f, glowFadeOutDuration);
            emphasizedScale = Mathf.Max(1f, emphasizedScale);
            scaleDuration = Mathf.Max(0f, scaleDuration);
        }
    }
}
