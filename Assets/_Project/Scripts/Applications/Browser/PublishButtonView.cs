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
        [SerializeField] private RectTransform animatedRoot;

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
            bool becameAvailable = !available && isAvailable;
            available = isAvailable;
            button.interactable = available;
            enabledVisual.SetActive(available);
            disabledVisual.SetActive(!available);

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
            if (available)
            {
                publishCallback?.Invoke();
            }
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
