using System;
using DG.Tweening;
using ProjectTruth.Core;
using ProjectTruth.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class DayTransitionView : MonoBehaviour
    {
        public event Action DayPresentationStarted;
        public event Action DayPresentationCompleted;
        public event Action TerminalReturnRequested;

        [Header("Authored References")]
        [SerializeField] private GameSession gameSession;
        [SerializeField] private CanvasGroup desktopCanvasGroup;
        [SerializeField] private GameObject fadeOverlayObject;
        [SerializeField] private CanvasGroup fadeOverlayCanvasGroup;
        [SerializeField] private TMP_Text dayLabel;
        [SerializeField] private CanvasGroup dayLabelCanvasGroup;
        [SerializeField] private GameObject warningLabelObject;
        [SerializeField] private TMP_Text warningLabel;
        [SerializeField] private CanvasGroup warningLabelCanvasGroup;
        [SerializeField] private GameObject failureLabelObject;
        [SerializeField] private TMP_Text failureLabel;
        [SerializeField] private CanvasGroup failureLabelCanvasGroup;
        [SerializeField] private GameObject returnPromptObject;
        [SerializeField] private TMP_Text returnPromptLabel;
        [SerializeField] private CanvasGroup returnPromptCanvasGroup;

        [Header("Day Label")]
        [SerializeField] private bool useDayDisplayName;
        [SerializeField] private string numericDayFormat = "DAY {0}";
        [SerializeField] private string campaignCompleteText = "CAMPAIGN COMPLETE";

        [Header("Low-Stat Day Warnings")]
        [SerializeField, TextArea(2, 4)] private string lowTrustWarningText =
            "PUBLIC TRUST IS BELOW 20!\n\nRaise Public Trust to avoid serious consequences.";
        [SerializeField, TextArea(2, 4)] private string lowLoyaltyWarningText =
            "MINISTRY LOYALTY IS BELOW 20!\n\nRaise Ministry Loyalty to avoid serious consequences.";

        [Header("Intro Timing")]
        [SerializeField, Min(0f)] private float initialBlackHold = 0.35f;
        [SerializeField, Min(0f)] private float labelFadeInDuration = 0.25f;
        [SerializeField, Min(0f)] private float labelHoldDuration = 0.8f;
        [SerializeField, Min(0f)] private float labelFadeOutDuration = 0.25f;
        [SerializeField, Min(0f)] private float desktopRevealDuration = 0.45f;
        [SerializeField] private Ease revealEase = Ease.OutCubic;

        [Header("End Day Timing")]
        [SerializeField, Min(0f)] private float fadeToBlackDuration = 1.5f;
        [SerializeField] private Ease fadeToBlackEase = Ease.InCubic;
        [SerializeField, Min(0f), Tooltip("Black-screen delay between advancing GameSession and beginning the next-Day presentation.")]
        private float interDayBlackDuration = 4f;
        [SerializeField, Min(0f), Tooltip("Total duration of the final DAY N presentation and Desktop reveal stage.")]
        private float newDayPresentationDuration = 1.5f;
        [SerializeField, Min(0f)] private float completionFadeInDuration = 0.4f;
        [SerializeField] private Ease completionFadeEase = Ease.OutCubic;

        [Header("Terminal Presentation")]
        [SerializeField, Min(0f)] private float terminalInputDelay = 3f;
        [SerializeField, Min(0f)] private float returnPromptFadeDuration = 0.35f;
        [SerializeField] private Color failureTextColor =
            new Color(0.72f, 0.18f, 0.16f, 1f);
        [SerializeField] private Color victoryTextColor =
            new Color(0.86f, 0.58f, 0.18f, 1f);

        [Header("Newspaper Entry Timing")]
        [SerializeField, Min(0f)] private float newspaperEntryFadeToBlackDuration = 1.1f;
        [SerializeField, Min(0f)] private float newspaperEntryBlackHoldDuration = 0.25f;
        [SerializeField, Min(0f)] private float newspaperRevealDuration = 1f;

        [Header("Newspaper Continue Timing")]
        [SerializeField, Min(0f)] private float newspaperExitFadeToBlackDuration = 1.1f;
        [SerializeField, Min(0f)] private float newspaperExitBlackHoldDuration = 0.25f;
        [SerializeField, Min(0f)] private float newspaperDayLabelFadeInDuration = 0.5f;
        [SerializeField, Min(0f)] private float newspaperDayLabelHoldDuration = 0.65f;
        [SerializeField, Min(0f)] private float newspaperDayLabelFadeOutDuration = 0.5f;
        [SerializeField, Min(0f)] private float newspaperDesktopRevealDuration = 1f;
        [SerializeField] private Ease newspaperTransitionEase = Ease.InOutSine;
        [SerializeField, Min(0f)] private float newspaperFailureFadeToBlackDuration = 0.9f;

        [Header("Failure Presentation")]
        [SerializeField, TextArea(2, 5)] private string publicTrustFailureText =
            "THE PEOPLE HAVE LOST FAITH IN YOU\n\nNo one believes you anymore.";
        [SerializeField, TextArea(2, 5)] private string ministryLoyaltyFailureText =
            "YOU BETRAYED YOUR GOVERNMENT'S TRUST\n\nYou have been dismissed in disgrace.";
        [SerializeField, TextArea(3, 7)] private string bothFailureText =
            "YOU FAILED EVERYONE\n\nYou were found dead in an alley.\n\nA note beside you read:\n\"TRAITOR\"";
        [SerializeField, TextArea(3, 7)] private string directiveFailureText =
            "YOU HAVE IGNORED MINISTRY DIRECTIVES FOR TOO LONG\n\n" +
            "The Ministry is disappointed in your performance.\n\nYou have been dismissed.";

        private Sequence transitionSequence;
        private Tween returnPromptTween;
        private bool terminal;
        private GameFailureReason visibleFailureReason;
        private float terminalInputUnlockTime;
        private bool terminalReturnTriggered;
        private bool returnPromptVisible;
        private bool terminalIsVictory;
        private Color authoredDayLabelColor;
        private Color authoredWarningLabelColor;

        public bool IsTransitioning => transitionSequence != null || terminal;
        public bool IsTerminal => terminal;

        private void Awake()
        {
            authoredDayLabelColor = dayLabel == null ? Color.white : dayLabel.color;
            authoredWarningLabelColor = warningLabel == null ? Color.white : warningLabel.color;
            ResetTerminalInputPresentation();
        }

        private void OnEnable()
        {
            LocalizedContent.LocaleChanged += RefreshVisibleLocalizedText;
        }

        private void OnDestroy()
        {
            KillTransition();
        }

        private void OnDisable()
        {
            LocalizedContent.LocaleChanged -= RefreshVisibleLocalizedText;
            KillTransition();
        }

        private void Update()
        {
            if (!terminal || terminalReturnTriggered || Time.unscaledTime < terminalInputUnlockTime)
                return;

            ShowReturnPrompt();
            if (Keyboard.current == null || !Keyboard.current.anyKey.wasPressedThisFrame)
                return;

            terminalReturnTriggered = true;
            TerminalReturnRequested?.Invoke();
        }

        public void PlayInitialIntro()
        {
            terminal = false;
            BringOverlayToFront();
            PrepareBlackScreen();

            transitionSequence = DOTween.Sequence()
                .SetUpdate(true)
                .AppendInterval(initialBlackHold)
                .AppendCallback(BeginDayPresentation)
                .Append(dayLabelCanvasGroup.DOFade(1f, labelFadeInDuration))
                .Join(warningLabelCanvasGroup.DOFade(1f, labelFadeInDuration))
                .AppendInterval(labelHoldDuration)
                .Append(dayLabelCanvasGroup.DOFade(0f, labelFadeOutDuration))
                .Join(warningLabelCanvasGroup.DOFade(0f, labelFadeOutDuration))
                .Append(fadeOverlayCanvasGroup.DOFade(0f, desktopRevealDuration).SetEase(revealEase))
                .Join(desktopCanvasGroup.DOFade(1f, desktopRevealDuration).SetEase(revealEase))
                .OnComplete(() => CompleteDayPresentation(null));
        }

        public bool RevealDesktopForTutorial(Action revealed)
        {
            if (IsTransitioning)
            {
                return false;
            }

            terminal = false;
            BringOverlayToFront();
            PrepareBlackScreen();
            transitionSequence = DOTween.Sequence()
                .SetUpdate(true)
                .Append(fadeOverlayCanvasGroup.DOFade(0f, desktopRevealDuration)
                    .SetEase(revealEase))
                .Join(desktopCanvasGroup.DOFade(1f, desktopRevealDuration)
                    .SetEase(revealEase))
                .OnComplete(() =>
                {
                    CompleteDayPresentation(revealed);
                });
            return true;
        }

        public bool PlayTutorialToInitialDay(Action cleanupAtBlack, Action desktopRestored)
        {
            if (IsTransitioning)
            {
                return false;
            }

            BringOverlayToFront();
            fadeOverlayObject.SetActive(true);
            fadeOverlayCanvasGroup.alpha = 0f;
            fadeOverlayCanvasGroup.blocksRaycasts = true;
            fadeOverlayCanvasGroup.interactable = true;
            dayLabelCanvasGroup.alpha = 0f;
            warningLabelCanvasGroup.alpha = 0f;

            transitionSequence = DOTween.Sequence()
                .SetUpdate(true)
                .Append(fadeOverlayCanvasGroup.DOFade(1f, fadeToBlackDuration)
                    .SetEase(fadeToBlackEase))
                .Join(desktopCanvasGroup.DOFade(0f, fadeToBlackDuration)
                    .SetEase(fadeToBlackEase))
                .AppendCallback(() =>
                {
                    cleanupAtBlack?.Invoke();
                    UpdateDayPresentation();
                })
                .AppendInterval(initialBlackHold);
            AppendNewDayPresentation(
                transitionSequence,
                labelFadeInDuration,
                labelHoldDuration,
                labelFadeOutDuration,
                desktopRevealDuration,
                revealEase);
            transitionSequence.OnComplete(() =>
            {
                CompleteDayPresentation(desktopRestored);
            });
            return true;
        }

        public bool PlayFailure(
            GameFailureReason reason,
            Action resetAtBlack)
        {
            if (IsTransitioning || reason == GameFailureReason.None)
            {
                return false;
            }

            BringOverlayToFront();
            fadeOverlayObject.SetActive(true);
            fadeOverlayCanvasGroup.blocksRaycasts = true;
            fadeOverlayCanvasGroup.interactable = true;
            dayLabelCanvasGroup.alpha = 0f;
            warningLabelCanvasGroup.alpha = 0f;
            failureLabelCanvasGroup.alpha = 0f;
            terminal = true;
            visibleFailureReason = reason;
            transitionSequence = DOTween.Sequence()
                .SetUpdate(true)
                .Append(fadeOverlayCanvasGroup.DOFade(1f, fadeToBlackDuration).SetEase(fadeToBlackEase))
                .Join(desktopCanvasGroup.DOFade(0f, fadeToBlackDuration).SetEase(fadeToBlackEase))
                .AppendCallback(() =>
                {
                    resetAtBlack?.Invoke();
                    warningLabelObject.SetActive(false);
                    dayLabel.gameObject.SetActive(false);
                    failureLabelObject.SetActive(true);
                    failureLabel.text = GetFailureText(reason);
                    failureLabel.color = failureTextColor;
                    BeginTerminalInput(false);
                })
                .Append(failureLabelCanvasGroup.DOFade(1f, completionFadeInDuration)
                    .SetEase(completionFadeEase))
                .OnComplete(() => transitionSequence = null);
            return true;
        }

        public bool PlayEndDayTransition(Action advanceAtBlack, Action desktopRestored)
        {
            if (IsTransitioning || advanceAtBlack == null)
            {
                return false;
            }

            BringOverlayToFront();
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

        public bool PlaySystemFade(Action atBlack, Action completed, bool revealAfterBlack)
        {
            if (transitionSequence != null) return false;
            bool leavingTerminal = terminal;
            terminal = false;
            BringOverlayToFront();
            fadeOverlayObject.SetActive(true);
            fadeOverlayCanvasGroup.blocksRaycasts = true;
            fadeOverlayCanvasGroup.interactable = true;
            transitionSequence = DOTween.Sequence().SetUpdate(true)
                .Append(fadeOverlayCanvasGroup.DOFade(1f, 0.65f).SetEase(Ease.InOutSine))
                .AppendCallback(() =>
                {
                    if (leavingTerminal)
                        ClearTerminalPresentation();
                    atBlack?.Invoke();
                    BringOverlayToFront();
                });
            if (revealAfterBlack)
                transitionSequence.Append(fadeOverlayCanvasGroup.DOFade(0f, 0.8f).SetEase(Ease.InOutSine));
            transitionSequence.OnComplete(() =>
            {
                if (revealAfterBlack)
                {
                    fadeOverlayCanvasGroup.blocksRaycasts = false;
                    fadeOverlayCanvasGroup.interactable = false;
                    fadeOverlayObject.SetActive(false);
                }
                transitionSequence = null;
                completed?.Invoke();
            });
            return true;
        }

        public bool PlayEndDayToNewspaper(
            Action showNewspaperAtBlack,
            Action newspaperReady)
        {
            if (IsTransitioning || showNewspaperAtBlack == null)
                return false;

            BringOverlayToFront();
            fadeOverlayObject.SetActive(true);
            fadeOverlayCanvasGroup.blocksRaycasts = true;
            fadeOverlayCanvasGroup.interactable = true;
            dayLabelCanvasGroup.alpha = 0f;
            warningLabelCanvasGroup.alpha = 0f;
            fadeOverlayCanvasGroup.alpha = 0f;
            transitionSequence = DOTween.Sequence()
                .SetUpdate(true)
                .Append(fadeOverlayCanvasGroup.DOFade(1f, newspaperEntryFadeToBlackDuration)
                    .SetEase(newspaperTransitionEase))
                .Join(desktopCanvasGroup.DOFade(0f, newspaperEntryFadeToBlackDuration)
                    .SetEase(newspaperTransitionEase))
                .AppendCallback(() => showNewspaperAtBlack())
                .AppendInterval(newspaperEntryBlackHoldDuration)
                .Append(fadeOverlayCanvasGroup.DOFade(0f, newspaperRevealDuration)
                    .SetEase(newspaperTransitionEase))
                .OnComplete(() =>
                {
                    fadeOverlayCanvasGroup.blocksRaycasts = false;
                    fadeOverlayCanvasGroup.interactable = false;
                    fadeOverlayObject.SetActive(false);
                    transitionSequence = null;
                    newspaperReady?.Invoke();
                });
            return true;
        }

        public bool PlayPostNewspaperProgression(
            Action advanceAtBlack,
            Action desktopRestored)
        {
            if (IsTransitioning || advanceAtBlack == null)
                return false;
            PrepareNewspaperExitOverlay();
            transitionSequence = DOTween.Sequence()
                .SetUpdate(true)
                .Append(fadeOverlayCanvasGroup.DOFade(1f, newspaperExitFadeToBlackDuration)
                    .SetEase(newspaperTransitionEase))
                // Advance while the screen is fully black, then leave a short buffer
                // for the new day's UI rebuild before beginning the visible reveal.
                .AppendCallback(() => advanceAtBlack())
                .AppendInterval(newspaperExitBlackHoldDuration)
                .OnComplete(() =>
                {
                    transitionSequence = null;
                    if (gameSession != null && gameSession.IsCampaignComplete)
                    {
                        PlayPostNewspaperReveal(desktopRestored);
                        return;
                    }

                    transitionSequence = DOTween.Sequence()
                        .SetUpdate(true)
                        .AppendInterval(interDayBlackDuration)
                        .OnComplete(() =>
                        {
                            transitionSequence = null;
                            PlayPostNewspaperReveal(desktopRestored);
                        });
                });
            return true;
        }

        public bool PlayPostNewspaperFailure(
            GameFailureReason reason,
            Action commitAtBlack)
        {
            if (IsTransitioning || reason == GameFailureReason.None || commitAtBlack == null)
                return false;
            PrepareNewspaperExitOverlay();
            visibleFailureReason = reason;
            transitionSequence = DOTween.Sequence()
                .SetUpdate(true)
                .Append(fadeOverlayCanvasGroup.DOFade(1f, newspaperFailureFadeToBlackDuration)
                    .SetEase(fadeToBlackEase))
                .OnComplete(() =>
                {
                    transitionSequence = null;
                    commitAtBlack();
                    warningLabelObject.SetActive(false);
                    dayLabel.gameObject.SetActive(false);
                    failureLabelObject.SetActive(true);
                    failureLabel.text = GetFailureText(reason);
                    failureLabel.color = failureTextColor;
                    failureLabelCanvasGroup.alpha = 1f;
                    terminal = true;
                    BeginTerminalInput(false);
                    transitionSequence = DOTween.Sequence()
                        .SetUpdate(true)
                        .Append(fadeOverlayCanvasGroup.DOFade(0f, completionFadeInDuration)
                            .SetEase(revealEase))
                        .OnComplete(() => transitionSequence = null);
                });
            return true;
        }

        private void PlayPostNewspaperReveal(Action desktopRestored)
        {
            terminal = gameSession != null && gameSession.IsCampaignComplete;
            dayLabel.gameObject.SetActive(true);
            if (terminal)
            {
                PrepareCampaignCompletePresentation(1f);
                dayLabelCanvasGroup.alpha = 1f;
                transitionSequence = DOTween.Sequence()
                    .SetUpdate(true)
                    .Append(fadeOverlayCanvasGroup.DOFade(0f, completionFadeInDuration)
                        .SetEase(revealEase))
                    .OnComplete(() => transitionSequence = null);
                return;
            }

            transitionSequence = DOTween.Sequence().SetUpdate(true);
            AppendNewDayPresentation(
                transitionSequence,
                newspaperDayLabelFadeInDuration,
                newspaperDayLabelHoldDuration,
                newspaperDayLabelFadeOutDuration,
                newspaperDesktopRevealDuration,
                newspaperTransitionEase);
            transitionSequence.OnComplete(() =>
            {
                CompleteDayPresentation(desktopRestored);
            });
        }

        private void PlayReveal(Action desktopRestored)
        {
            terminal = gameSession != null && gameSession.IsCampaignComplete;
            if (terminal)
            {
                PrepareCampaignCompletePresentation(0f);
                transitionSequence = DOTween.Sequence()
                    .SetUpdate(true)
                    .Append(dayLabelCanvasGroup.DOFade(1f, completionFadeInDuration)
                        .SetEase(completionFadeEase))
                    .Join(warningLabelCanvasGroup.DOFade(1f, completionFadeInDuration)
                        .SetEase(completionFadeEase))
                    .OnComplete(() => transitionSequence = null);
                return;
            }

            transitionSequence = DOTween.Sequence()
                .SetUpdate(true)
                .AppendInterval(interDayBlackDuration);
            AppendNewDayPresentation(
                transitionSequence,
                labelFadeInDuration,
                labelHoldDuration,
                labelFadeOutDuration,
                desktopRevealDuration,
                revealEase);
            transitionSequence.OnComplete(() =>
            {
                CompleteDayPresentation(desktopRestored);
            });
        }

        private void CompleteDayPresentation(Action desktopRestored)
        {
            RestoreDesktopInteraction();
            desktopRestored?.Invoke();
            DayPresentationCompleted?.Invoke();
        }

        private void AppendNewDayPresentation(
            Sequence sequence,
            float fadeInDuration,
            float holdDuration,
            float fadeOutDuration,
            float revealDuration,
            Ease ease)
        {
            float authoredTotal = fadeInDuration + holdDuration + fadeOutDuration + revealDuration;
            float scale = authoredTotal > 0f
                ? newDayPresentationDuration / authoredTotal
                : 0f;
            float finalFadeIn = fadeInDuration * scale;
            float finalHold = holdDuration * scale;
            float finalFadeOut = fadeOutDuration * scale;
            float finalReveal = revealDuration * scale;

            sequence
                .AppendCallback(BeginDayPresentation)
                .Append(dayLabelCanvasGroup.DOFade(1f, finalFadeIn).SetEase(ease))
                .Join(warningLabelCanvasGroup.DOFade(1f, finalFadeIn).SetEase(ease))
                .AppendInterval(finalHold)
                .Append(dayLabelCanvasGroup.DOFade(0f, finalFadeOut).SetEase(ease))
                .Join(warningLabelCanvasGroup.DOFade(0f, finalFadeOut).SetEase(ease))
                .Append(fadeOverlayCanvasGroup.DOFade(0f, finalReveal).SetEase(ease))
                .Join(desktopCanvasGroup.DOFade(1f, finalReveal).SetEase(ease));
        }

        private void PrepareBlackScreen()
        {
            KillTransition();
            fadeOverlayObject.SetActive(true);
            fadeOverlayCanvasGroup.alpha = 1f;
            fadeOverlayCanvasGroup.blocksRaycasts = true;
            fadeOverlayCanvasGroup.interactable = true;
            dayLabelCanvasGroup.alpha = 0f;
            warningLabelCanvasGroup.alpha = 0f;
            failureLabelObject.SetActive(false);
            failureLabelCanvasGroup.alpha = 0f;
            desktopCanvasGroup.alpha = 0f;
            desktopCanvasGroup.blocksRaycasts = false;
            desktopCanvasGroup.interactable = false;
        }

        private void PrepareNewspaperExitOverlay()
        {
            KillTransition();
            BringOverlayToFront();
            terminal = false;
            fadeOverlayObject.SetActive(true);
            fadeOverlayCanvasGroup.alpha = 0f;
            fadeOverlayCanvasGroup.blocksRaycasts = true;
            fadeOverlayCanvasGroup.interactable = true;
            dayLabelCanvasGroup.alpha = 0f;
            warningLabelCanvasGroup.alpha = 0f;
            failureLabelCanvasGroup.alpha = 0f;
        }

        private void BringOverlayToFront()
        {
            transform.SetAsLastSibling();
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
            dayLabel.text = LocalizedContent.Get(
                "UI", "ui.day.format", numericDayFormat, dayNumber);
        }

        private void UpdateDayPresentation()
        {
            RestoreNonTerminalColors();
            UpdateDayLabel();
            string warning = GetWarningText();

            warningLabel.text = warning;
            warningLabelObject.SetActive(!string.IsNullOrEmpty(warning));
            warningLabelCanvasGroup.alpha = 0f;
        }

        private void BeginDayPresentation()
        {
            UpdateDayPresentation();
            DayPresentationStarted?.Invoke();
        }

        private string GetFailureText(GameFailureReason reason)
        {
            string cause = GetFailureCauseText(reason);
            string existingText;
            switch (reason)
            {
                case GameFailureReason.PublicTrustZero:
                    existingText = LocalizedContent.Get(
                        "EndStates", "end.failure.trust_zero", publicTrustFailureText);
                    break;
                case GameFailureReason.MinistryLoyaltyZero:
                    existingText = LocalizedContent.Get(
                        "EndStates", "end.failure.loyalty_zero", ministryLoyaltyFailureText);
                    break;
                case GameFailureReason.BothZero:
                    existingText = LocalizedContent.Get(
                        "EndStates", "end.failure.both_zero", bothFailureText);
                    break;
                case GameFailureReason.DirectiveNoncompliance:
                    existingText = LocalizedContent.Get(
                        "EndStates", "end.failure.directive_non_compliance", directiveFailureText);
                    break;
                default:
                    return string.Empty;
            }

            string text = string.IsNullOrEmpty(cause)
                ? existingText
                : cause + "\n\n" + existingText;
            return text.ToUpperInvariant();
        }

        private static string GetFailureCauseText(GameFailureReason reason)
        {
            string key = reason switch
            {
                GameFailureReason.PublicTrustZero => "end.failure.cause.trust_zero",
                GameFailureReason.MinistryLoyaltyZero => "end.failure.cause.loyalty_zero",
                GameFailureReason.BothZero => "end.failure.cause.both_zero",
                GameFailureReason.DirectiveNoncompliance =>
                    "end.failure.cause.directive_non_compliance",
                _ => string.Empty
            };
            return string.IsNullOrEmpty(key)
                ? string.Empty
                : LocalizedContent.Get("EndStates", key, string.Empty);
        }

        private void PrepareCampaignCompletePresentation(float bodyAlpha)
        {
            dayLabel.gameObject.SetActive(true);
            dayLabel.text = LocalizedContent.Get(
                "EndStates", "end.victory.title", campaignCompleteText).ToUpperInvariant();
            dayLabel.color = victoryTextColor;
            warningLabelObject.SetActive(true);
            warningLabel.text = GetCampaignEndingText().ToUpperInvariant();
            warningLabel.color = victoryTextColor;
            warningLabelCanvasGroup.alpha = bodyAlpha;
            failureLabelObject.SetActive(false);
            visibleFailureReason = GameFailureReason.None;
            BeginTerminalInput(true);
        }

        private string GetCampaignEndingText()
        {
            string key = GetCampaignEndingKey(
                gameSession == null ? 0 : gameSession.PublicTrust,
                gameSession == null ? 0 : gameSession.MinistryLoyalty);
            return LocalizedContent.Get("EndStates", key, string.Empty);
        }

        internal static string GetCampaignEndingKey(int publicTrust, int ministryLoyalty)
        {
            if (publicTrust >= 80 && ministryLoyalty >= 80)
                return "end.victory.body.both_high";
            if (ministryLoyalty >= 80)
                return "end.victory.body.high_loyalty";
            if (publicTrust >= 80)
                return "end.victory.body.high_trust";
            return "end.victory.body.normal";
        }

        private void BeginTerminalInput(bool victory)
        {
            terminalIsVictory = victory;
            terminalReturnTriggered = false;
            terminalInputUnlockTime = Time.unscaledTime + terminalInputDelay;
            returnPromptVisible = false;
            returnPromptTween?.Kill();
            returnPromptTween = null;
            if (returnPromptObject != null)
                returnPromptObject.SetActive(false);
            if (returnPromptCanvasGroup != null)
                returnPromptCanvasGroup.alpha = 0f;
        }

        private void ShowReturnPrompt()
        {
            if (returnPromptVisible || returnPromptObject == null ||
                returnPromptLabel == null || returnPromptCanvasGroup == null)
                return;

            returnPromptVisible = true;
            returnPromptLabel.text = LocalizedContent.Get(
                "EndStates", "end.return_prompt", string.Empty).ToUpperInvariant();
            returnPromptLabel.color = terminalIsVictory ? victoryTextColor : failureTextColor;
            returnPromptObject.SetActive(true);
            returnPromptCanvasGroup.alpha = 0f;
            returnPromptTween = returnPromptCanvasGroup
                .DOFade(1f, returnPromptFadeDuration)
                .SetUpdate(true)
                .SetEase(Ease.OutSine)
                .OnComplete(() => returnPromptTween = null);
        }

        private void ClearTerminalPresentation()
        {
            ResetTerminalInputPresentation();
            visibleFailureReason = GameFailureReason.None;
            dayLabelCanvasGroup.alpha = 0f;
            warningLabelObject.SetActive(false);
            warningLabelCanvasGroup.alpha = 0f;
            failureLabelObject.SetActive(false);
            failureLabelCanvasGroup.alpha = 0f;
            RestoreNonTerminalColors();
        }

        private void ResetTerminalInputPresentation()
        {
            returnPromptTween?.Kill();
            returnPromptTween = null;
            terminalReturnTriggered = false;
            returnPromptVisible = false;
            terminalIsVictory = false;
            terminalInputUnlockTime = float.PositiveInfinity;
            if (returnPromptObject != null)
                returnPromptObject.SetActive(false);
            if (returnPromptCanvasGroup != null)
                returnPromptCanvasGroup.alpha = 0f;
        }

        private void RestoreNonTerminalColors()
        {
            if (dayLabel != null)
                dayLabel.color = authoredDayLabelColor;
            if (warningLabel != null)
                warningLabel.color = authoredWarningLabelColor;
        }

        private string GetWarningText()
        {
            string warning = string.Empty;
            if (gameSession != null && gameSession.PublicTrust < 20)
            {
                warning = LocalizedContent.Get(
                    "EndStates", "end.warning.low_trust", lowTrustWarningText);
            }

            if (gameSession != null && gameSession.MinistryLoyalty < 20)
            {
                string loyaltyWarning = LocalizedContent.Get(
                    "EndStates", "end.warning.low_loyalty", lowLoyaltyWarningText);
                warning = string.IsNullOrEmpty(warning)
                    ? loyaltyWarning
                    : warning + "\n\n" + loyaltyWarning;
            }
            return warning;
        }

        private void RefreshVisibleLocalizedText()
        {
            if (dayLabel != null)
            {
                if (terminal && gameSession != null && gameSession.IsCampaignComplete)
                {
                    dayLabel.text = LocalizedContent.Get(
                        "EndStates", "end.victory.title", campaignCompleteText)
                        .ToUpperInvariant();
                    warningLabel.text = GetCampaignEndingText().ToUpperInvariant();
                }
                else
                    UpdateDayLabel();
            }
            if (warningLabel != null &&
                !(terminal && gameSession != null && gameSession.IsCampaignComplete))
                warningLabel.text = GetWarningText();
            if (failureLabel != null && visibleFailureReason != GameFailureReason.None)
                failureLabel.text = GetFailureText(visibleFailureReason);
            if (returnPromptVisible && returnPromptLabel != null)
                returnPromptLabel.text = LocalizedContent.Get(
                    "EndStates", "end.return_prompt", string.Empty).ToUpperInvariant();
        }

        private void KillTransition()
        {
            transitionSequence?.Kill();
            transitionSequence = null;
            returnPromptTween?.Kill();
            returnPromptTween = null;
        }

        private void OnValidate()
        {
            initialBlackHold = Mathf.Max(0f, initialBlackHold);
            labelFadeInDuration = Mathf.Max(0f, labelFadeInDuration);
            labelHoldDuration = Mathf.Max(0f, labelHoldDuration);
            labelFadeOutDuration = Mathf.Max(0f, labelFadeOutDuration);
            desktopRevealDuration = Mathf.Max(0f, desktopRevealDuration);
            fadeToBlackDuration = Mathf.Max(0f, fadeToBlackDuration);
            interDayBlackDuration = Mathf.Max(0f, interDayBlackDuration);
            newDayPresentationDuration = Mathf.Max(0f, newDayPresentationDuration);
            completionFadeInDuration = Mathf.Max(0f, completionFadeInDuration);
            terminalInputDelay = Mathf.Max(0f, terminalInputDelay);
            returnPromptFadeDuration = Mathf.Max(0f, returnPromptFadeDuration);
            newspaperEntryFadeToBlackDuration = Mathf.Max(0f, newspaperEntryFadeToBlackDuration);
            newspaperEntryBlackHoldDuration = Mathf.Max(0f, newspaperEntryBlackHoldDuration);
            newspaperRevealDuration = Mathf.Max(0f, newspaperRevealDuration);
            newspaperExitFadeToBlackDuration = Mathf.Max(0f, newspaperExitFadeToBlackDuration);
            newspaperExitBlackHoldDuration = Mathf.Max(0f, newspaperExitBlackHoldDuration);
            newspaperDayLabelFadeInDuration = Mathf.Max(0f, newspaperDayLabelFadeInDuration);
            newspaperDayLabelHoldDuration = Mathf.Max(0f, newspaperDayLabelHoldDuration);
            newspaperDayLabelFadeOutDuration = Mathf.Max(0f, newspaperDayLabelFadeOutDuration);
            newspaperDesktopRevealDuration = Mathf.Max(0f, newspaperDesktopRevealDuration);
            newspaperFailureFadeToBlackDuration = Mathf.Max(0f, newspaperFailureFadeToBlackDuration);
        }
    }
}
