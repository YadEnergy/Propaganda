using DG.Tweening;
using ProjectTruth.Core;
using TMPro;
using UnityEngine;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class DayTransitionView : MonoBehaviour
    {
        [Header("Authored References")]
        [SerializeField] private GameSession gameSession;
        [SerializeField] private CanvasGroup desktopCanvasGroup;
        [SerializeField] private GameObject fadeOverlayObject;
        [SerializeField] private CanvasGroup fadeOverlayCanvasGroup;
        [SerializeField] private TMP_Text dayLabel;
        [SerializeField] private CanvasGroup dayLabelCanvasGroup;

        [Header("Day Label")]
        [SerializeField] private bool useDayDisplayName;
        [SerializeField] private string numericDayFormat = "DAY {0}";

        [Header("Intro Timing")]
        [SerializeField, Min(0f)] private float initialBlackHold = 0.35f;
        [SerializeField, Min(0f)] private float labelFadeInDuration = 0.25f;
        [SerializeField, Min(0f)] private float labelHoldDuration = 0.8f;
        [SerializeField, Min(0f)] private float labelFadeOutDuration = 0.25f;
        [SerializeField, Min(0f)] private float desktopRevealDuration = 0.45f;
        [SerializeField] private Ease revealEase = Ease.OutCubic;

        private Sequence introSequence;

        private void Start()
        {
            PlayInitialIntro();
        }

        private void OnDestroy()
        {
            KillIntro();
        }

        public void PlayInitialIntro()
        {
            KillIntro();
            fadeOverlayObject.SetActive(true);
            fadeOverlayCanvasGroup.alpha = 1f;
            fadeOverlayCanvasGroup.blocksRaycasts = true;
            fadeOverlayCanvasGroup.interactable = true;
            dayLabelCanvasGroup.alpha = 0f;
            desktopCanvasGroup.alpha = 0f;
            desktopCanvasGroup.blocksRaycasts = false;
            desktopCanvasGroup.interactable = false;

            introSequence = DOTween.Sequence()
                .SetUpdate(true)
                .AppendInterval(initialBlackHold)
                .AppendCallback(UpdateDayLabel)
                .Append(dayLabelCanvasGroup.DOFade(1f, labelFadeInDuration))
                .AppendInterval(labelHoldDuration)
                .Append(dayLabelCanvasGroup.DOFade(0f, labelFadeOutDuration))
                .Append(fadeOverlayCanvasGroup.DOFade(0f, desktopRevealDuration).SetEase(revealEase))
                .Join(desktopCanvasGroup.DOFade(1f, desktopRevealDuration).SetEase(revealEase))
                .OnComplete(() =>
                {
                    desktopCanvasGroup.alpha = 1f;
                    desktopCanvasGroup.blocksRaycasts = true;
                    desktopCanvasGroup.interactable = true;
                    fadeOverlayCanvasGroup.blocksRaycasts = false;
                    fadeOverlayCanvasGroup.interactable = false;
                    fadeOverlayObject.SetActive(false);
                    introSequence = null;
                });
        }

        private void UpdateDayLabel()
        {
            if (
                useDayDisplayName &&
                gameSession != null &&
                gameSession.CurrentDay != null &&
                !string.IsNullOrWhiteSpace(gameSession.CurrentDay.DisplayName))
            {
                dayLabel.text = gameSession.CurrentDay.DisplayName;
                return;
            }

            int dayNumber = gameSession == null || gameSession.CurrentDayIndex < 0
                ? 1
                : gameSession.CurrentDayIndex + 1;
            dayLabel.text = string.Format(numericDayFormat, dayNumber);
        }

        private void KillIntro()
        {
            if (introSequence == null)
            {
                return;
            }

            introSequence.Kill();
            introSequence = null;
        }

        private void OnValidate()
        {
            initialBlackHold = Mathf.Max(0f, initialBlackHold);
            labelFadeInDuration = Mathf.Max(0f, labelFadeInDuration);
            labelHoldDuration = Mathf.Max(0f, labelHoldDuration);
            labelFadeOutDuration = Mathf.Max(0f, labelFadeOutDuration);
            desktopRevealDuration = Mathf.Max(0f, desktopRevealDuration);
        }
    }
}
