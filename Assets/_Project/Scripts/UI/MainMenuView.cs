using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class MainMenuView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup contentCanvasGroup;
        [SerializeField] private Button startSurfaceButton;
        [SerializeField] private Button settingsButton;
        [SerializeField, Min(0f)] private float fadeInDuration = 0.8f;
        [SerializeField, Min(0f)] private float fadeOutDuration = 0.65f;
        [SerializeField, Min(0f)] private float promptPulseDuration = 1.15f;
        [SerializeField] private CanvasGroup promptCanvasGroup;

        private Tween fadeTween;
        private Tween promptTween;
        private bool inputLocked;
        public event Action StartRequested;
        public event Action SettingsRequested;
        public bool IsVisible => gameObject.activeSelf;

        private void Awake()
        {
            startSurfaceButton.onClick.AddListener(RequestStart);
            settingsButton.onClick.AddListener(RequestSettings);
        }

        private void OnDestroy()
        {
            fadeTween?.Kill();
            promptTween?.Kill();
            startSurfaceButton?.onClick.RemoveListener(RequestStart);
            settingsButton?.onClick.RemoveListener(RequestSettings);
        }

        public void Show(bool animate)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            inputLocked = false;
            contentCanvasGroup.blocksRaycasts = true;
            contentCanvasGroup.interactable = true;
            contentCanvasGroup.alpha = animate ? 0f : 1f;
            fadeTween?.Kill();
            if (animate)
                fadeTween = contentCanvasGroup.DOFade(1f, fadeInDuration).SetUpdate(true)
                    .OnComplete(() => fadeTween = null);
            StartPromptPulse();
        }

        public void LockInput() => inputLocked = true;

        public void FadeToBlack(Action atBlack)
        {
            LockInput();
            promptTween?.Kill();
            contentCanvasGroup.blocksRaycasts = false;
            contentCanvasGroup.interactable = false;
            fadeTween?.Kill();
            fadeTween = contentCanvasGroup.DOFade(0f, fadeOutDuration).SetUpdate(true)
                .OnComplete(() => { fadeTween = null; atBlack?.Invoke(); });
        }

        public void HideImmediate()
        {
            fadeTween?.Kill();
            promptTween?.Kill();
            gameObject.SetActive(false);
        }

        private void RequestStart()
        {
            if (!inputLocked) StartRequested?.Invoke();
        }

        private void RequestSettings()
        {
            SettingsRequested?.Invoke();
        }

        private void StartPromptPulse()
        {
            promptTween?.Kill();
            if (promptCanvasGroup == null) return;
            promptCanvasGroup.alpha = 1f;
            promptTween = promptCanvasGroup.DOFade(0.45f, promptPulseDuration)
                .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true);
        }
    }
}
