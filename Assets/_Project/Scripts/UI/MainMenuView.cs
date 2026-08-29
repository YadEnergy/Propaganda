using System;
using DG.Tweening;
using ProjectTruth.Localization;
using TMPro;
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

        [Header("Prompt Pulse")]
        [SerializeField, Min(0f)] private float promptPulseDuration = 1.15f;
        [SerializeField] private CanvasGroup promptCanvasGroup;
        [SerializeField] private RectTransform promptRectTransform;
        [SerializeField] private TMP_Text promptText;
        [SerializeField, Range(0f, 1f)] private float promptMinimumAlpha = 0.7f;
        [SerializeField, Min(1f)] private float promptPulseScale = 1.08f;
        [SerializeField, Min(0f)] private float promptGlowMinimum = 0.7f;
        [SerializeField, Min(0f)] private float promptGlowMaximum = 1.25f;
        [SerializeField, Min(0f)] private float promptGlowWidth = 0.14f;

        [Header("Screen Fade")]
        [SerializeField] private CanvasGroup screenFadeCanvasGroup;

        private Tween fadeTween;
        private Tween promptTween;
        private Material promptMaterial;
        private bool inputLocked;

        private static readonly int GlowIntensityId = Shader.PropertyToID("_GlowIntensity");
        private static readonly int GlowWidthId = Shader.PropertyToID("_GlowWidth");

        public event Action StartRequested;
        public event Action SettingsRequested;
        public bool IsVisible => gameObject.activeSelf;

        private void Awake()
        {
            startSurfaceButton.onClick.AddListener(RequestStart);
            settingsButton.onClick.AddListener(RequestSettings);
            InitializePromptMaterial();
            ResetScreenFade();
            RefreshLocalizedPrompt();
        }

        private void OnEnable()
        {
            LocalizedContent.LocaleChanged += RefreshLocalizedPrompt;
            RefreshLocalizedPrompt();
        }

        private void OnDisable()
        {
            LocalizedContent.LocaleChanged -= RefreshLocalizedPrompt;
        }

        private void OnDestroy()
        {
            fadeTween?.Kill();
            promptTween?.Kill();
            startSurfaceButton?.onClick.RemoveListener(RequestStart);
            settingsButton?.onClick.RemoveListener(RequestSettings);
            if (promptMaterial != null)
            {
                Destroy(promptMaterial);
            }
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
            ResetScreenFade();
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
            CanvasGroup fadeTarget = screenFadeCanvasGroup != null
                ? screenFadeCanvasGroup
                : contentCanvasGroup;
            if (screenFadeCanvasGroup != null)
            {
                screenFadeCanvasGroup.alpha = 0f;
                screenFadeCanvasGroup.blocksRaycasts = true;
                screenFadeCanvasGroup.interactable = true;
            }
            fadeTween = fadeTarget.DOFade(
                    screenFadeCanvasGroup != null ? 1f : 0f,
                    fadeOutDuration)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .OnComplete(() => { fadeTween = null; atBlack?.Invoke(); });
        }

        public void HideImmediate()
        {
            fadeTween?.Kill();
            promptTween?.Kill();
            ResetPromptPresentation();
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
            ResetPromptPresentation();

            Sequence pulse = DOTween.Sequence().SetUpdate(true);
            pulse.Append(promptCanvasGroup.DOFade(promptMinimumAlpha, promptPulseDuration)
                .SetEase(Ease.InOutSine));
            if (promptRectTransform != null)
            {
                pulse.Join(promptRectTransform.DOScale(promptPulseScale, promptPulseDuration)
                    .SetEase(Ease.InOutSine));
            }
            if (promptMaterial != null && promptMaterial.HasProperty(GlowIntensityId))
            {
                pulse.Join(DOTween.To(
                        () => promptMaterial.GetFloat(GlowIntensityId),
                        value => promptMaterial.SetFloat(GlowIntensityId, value),
                        promptGlowMinimum,
                        promptPulseDuration)
                    .SetEase(Ease.InOutSine));
            }
            promptTween = pulse.SetLoops(-1, LoopType.Yoyo);
        }

        private void InitializePromptMaterial()
        {
            if (promptText == null || promptText.fontSharedMaterial == null)
            {
                return;
            }

            promptMaterial = new Material(promptText.fontSharedMaterial)
            {
                name = $"{promptText.fontSharedMaterial.name} (Main Menu Prompt)"
            };
            if (promptMaterial.HasProperty(GlowWidthId))
            {
                promptMaterial.SetFloat(GlowWidthId, promptGlowWidth);
            }
            if (promptMaterial.HasProperty(GlowIntensityId))
            {
                promptMaterial.SetFloat(GlowIntensityId, promptGlowMaximum);
            }
            promptText.fontSharedMaterial = promptMaterial;
        }

        private void ResetPromptPresentation()
        {
            if (promptCanvasGroup != null)
            {
                promptCanvasGroup.alpha = 1f;
            }
            if (promptRectTransform != null)
            {
                promptRectTransform.localScale = Vector3.one;
            }
            if (promptMaterial != null && promptMaterial.HasProperty(GlowIntensityId))
            {
                promptMaterial.SetFloat(GlowIntensityId, promptGlowMaximum);
            }
        }

        private void RefreshLocalizedPrompt()
        {
            if (promptText != null)
            {
                promptText.text = LocalizedContent.Get(
                    "UI",
                    "ui.serialized.prefabs.ui.mainmenu..002",
                    "PRESS ANY KEY TO BEGIN");
            }
        }

        private void ResetScreenFade()
        {
            if (screenFadeCanvasGroup == null)
            {
                return;
            }

            screenFadeCanvasGroup.alpha = 0f;
            screenFadeCanvasGroup.blocksRaycasts = false;
            screenFadeCanvasGroup.interactable = false;
        }
    }
}
