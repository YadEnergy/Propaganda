using System;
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
        [SerializeField] private string campaignCompleteText = "CAMPAIGN COMPLETE";

        [Header("Intro Timing")]
        [SerializeField, Min(0f)] private float initialBlackHold = 0.35f;
        [SerializeField, Min(0f)] private float labelFadeInDuration = 0.25f;
        [SerializeField, Min(0f)] private float labelHoldDuration = 0.8f;
        [SerializeField, Min(0f)] private float labelFadeOutDuration = 0.25f;
        [SerializeField, Min(0f)] private float desktopRevealDuration = 0.45f;
        [SerializeField] private Ease revealEase = Ease.OutCubic;

        [Header("End Day Timing")]
        [SerializeField, Min(0f)] private float fadeToBlackDuration = 0.45f;
        [SerializeField] private Ease fadeToBlackEase = Ease.InCubic;
        [SerializeField, Min(0f)] private float completionFadeInDuration = 0.4f;
        [SerializeField] private Ease completionFadeEase = Ease.OutCubic;

        private Sequence transitionSequence;
        private bool terminal;

        public bool IsTransitioning => transitionSequence != null || terminal;

        private void Start()
        {
            PlayInitialIntro();
        }

        private void OnDestroy()
        {
            KillTransition();
        }

        public void PlayInitialIntro()
        {
            terminal = false;
            PrepareBlackScreen();

            transitionSequence = DOTween.Sequence()
                .SetUpdate(true)
                .AppendInterval(initialBlackHold)
                .AppendCallback(UpdateDayLabel)
                .Append(dayLabelCanvasGroup.DOFade(1f, labelFadeInDuration))
                .AppendInterval(labelHoldDuration)
                .Append(dayLabelCanvasGroup.DOFade(0f, labelFadeOutDuration))
                .Append(fadeOverlayCanvasGroup.DOFade(0f, desktopRevealDuration).SetEase(revealEase))
                .Join(desktopCanvasGroup.DOFade(1f, desktopRevealDuration).SetEase(revealEase))
                .OnComplete(RestoreDesktopInteraction);
        }

        public bool PlayEndDayTransition(Action advanceAtBlack, Action desktopRestored)
        {
            if (IsTransitioning || advanceAtBlack == null)
            {
                return false;
            }

            fadeOverlayObject.SetActive(true);
            fadeOverlayCanvasGroup.blocksRaycasts = true;
            fadeOverlayCanvasGroup.interactable = true;
            dayLabelCanvasGroup.alpha = 0f;

            transitionSequence = DOTween.Sequence()
                .SetUpdate(true)
                .Append(fadeOverlayCanvasGroup.DOFade(1f, fadeToBlackDuration).SetEase(fadeToBlackEase))
                .Join(desktopCanvasGroup.DOFade(0f, fadeToBlackDuration).SetEase(fadeToBlackEase))
                .OnComplete(() =>
                {
                    advanceAtBlack();
                    PlayReveal(desktopRestored);
                });
            return true;
        }

        private void PlayReveal(Action desktopRestored)
        {
            terminal = gameSession != null && gameSession.IsCampaignComplete;
            if (terminal)
            {
                dayLabel.text = campaignCompleteText;
                transitionSequence = DOTween.Sequence()
                    .SetUpdate(true)
                    .Append(dayLabelCanvasGroup.DOFade(1f, completionFadeInDuration)
                        .SetEase(completionFadeEase))
                    .OnComplete(() => transitionSequence = null);
                return;
            }

            UpdateDayLabel();
            transitionSequence = DOTween.Sequence()
                .SetUpdate(true)
                .Append(dayLabelCanvasGroup.DOFade(1f, labelFadeInDuration))
                .AppendInterval(labelHoldDuration)
                .Append(dayLabelCanvasGroup.DOFade(0f, labelFadeOutDuration))
                .Append(fadeOverlayCanvasGroup.DOFade(0f, desktopRevealDuration).SetEase(revealEase))
                .Join(desktopCanvasGroup.DOFade(1f, desktopRevealDuration).SetEase(revealEase))
                .OnComplete(() =>
                {
                    RestoreDesktopInteraction();
                    desktopRestored?.Invoke();
                });
        }

        private void PrepareBlackScreen()
        {
            KillTransition();
            fadeOverlayObject.SetActive(true);
            fadeOverlayCanvasGroup.alpha = 1f;
            fadeOverlayCanvasGroup.blocksRaycasts = true;
            fadeOverlayCanvasGroup.interactable = true;
            dayLabelCanvasGroup.alpha = 0f;
            desktopCanvasGroup.alpha = 0f;
            desktopCanvasGroup.blocksRaycasts = false;
            desktopCanvasGroup.interactable = false;
        }

        private void RestoreDesktopInteraction()
        {
            desktopCanvasGroup.alpha = 1f;
            desktopCanvasGroup.blocksRaycasts = true;
            desktopCanvasGroup.interactable = true;
            fadeOverlayCanvasGroup.blocksRaycasts = false;
            fadeOverlayCanvasGroup.interactable = false;
            fadeOverlayObject.SetActive(false);
            transitionSequence = null;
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

        private void KillTransition()
        {
            transitionSequence?.Kill();
            transitionSequence = null;
        }

        private void OnValidate()
        {
            initialBlackHold = Mathf.Max(0f, initialBlackHold);
            labelFadeInDuration = Mathf.Max(0f, labelFadeInDuration);
            labelHoldDuration = Mathf.Max(0f, labelHoldDuration);
            labelFadeOutDuration = Mathf.Max(0f, labelFadeOutDuration);
            desktopRevealDuration = Mathf.Max(0f, desktopRevealDuration);
            fadeToBlackDuration = Mathf.Max(0f, fadeToBlackDuration);
            completionFadeInDuration = Mathf.Max(0f, completionFadeInDuration);
        }
    }
}
