using ProjectTruth.Applications.Browser;
using ProjectTruth.Applications.Documents;
using ProjectTruth.Applications.Mail;
using ProjectTruth.Core;
using UnityEngine;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class DayFlowController : MonoBehaviour
    {
        [Header("Authoritative State")]
        [SerializeField] private GameSession gameSession;

        [Header("System Presentation")]
        [SerializeField] private BottomSystemBarView bottomSystemBar;
        [SerializeField] private DayTransitionView dayTransition;

        [Header("Cross-Day Reset")]
        [SerializeField] private AppWindow[] applicationWindows;
        [SerializeField] private BrowserController browserController;
        [SerializeField] private MailController mailController;
        [SerializeField] private DocumentsController documentsController;

        private bool endDayRequested;

        private void Awake()
        {
            bottomSystemBar.BindEndDayRequest(RequestEndDay);
        }

        private void OnEnable()
        {
            if (gameSession != null)
            {
                gameSession.GameOver += HandleGameOver;
            }
        }

        private void OnDisable()
        {
            if (gameSession != null)
            {
                gameSession.GameOver -= HandleGameOver;
            }
        }

        private void RequestEndDay()
        {
            if (
                endDayRequested ||
                gameSession == null ||
                !gameSession.CanEndDay ||
                gameSession.IsCampaignComplete ||
                gameSession.IsGameOver ||
                dayTransition.IsTransitioning)
            {
                return;
            }

            endDayRequested = true;
            bottomSystemBar.SetTransitioning(true);
            if (!dayTransition.PlayEndDayTransition(AdvanceDayUnderBlack, RestoreInteraction))
            {
                RestoreInteraction();
            }
        }

        private void HandleGameOver(GameFailureReason reason)
        {
            endDayRequested = true;
            bottomSystemBar.SetTransitioning(true);
            if (!dayTransition.PlayFailure(reason, ResetWindowsForTerminalState))
            {
                Debug.LogError("The failure transition could not start.", this);
            }
        }

        private void ResetWindowsForTerminalState()
        {
            foreach (AppWindow applicationWindow in applicationWindows)
            {
                if (applicationWindow != null)
                {
                    applicationWindow.ForceCloseAndReset();
                }
            }
        }

        private void AdvanceDayUnderBlack()
        {
            foreach (AppWindow applicationWindow in applicationWindows)
            {
                if (applicationWindow != null)
                {
                    applicationWindow.ForceCloseAndReset();
                }
            }

            mailController.ResetPresentationForNewDay();

            if (!gameSession.EndDay())
            {
                Debug.LogWarning("The End Day transition reached black, but GameSession rejected EndDay().", this);
                return;
            }

            if (!gameSession.IsCampaignComplete)
            {
                browserController.ResetPresentationForNewDay();
                documentsController?.ResetPresentationForNewDay();
            }
        }

        private void RestoreInteraction()
        {
            endDayRequested = false;
            bottomSystemBar.SetTransitioning(false);
        }
    }
}
