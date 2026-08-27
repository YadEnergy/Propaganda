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
        [SerializeField] private NewspaperView newspaperView;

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
            bool hasDocuments = gameSession.CurrentDayDocuments.Count > 0;
            bool started = hasDocuments
                ? dayTransition.PlayEndDayToNewspaper(
                    ShowNewspaperUnderBlack,
                    () => newspaperView?.EnableContinue())
                : dayTransition.PlayEndDayTransition(AdvanceDayUnderBlack, RestoreInteraction);
            if (!started)
            {
                RestoreInteraction();
            }
        }

        private void ShowNewspaperUnderBlack()
        {
            ResetWindowsForTerminalState();
            bottomSystemBar.gameObject.SetActive(false);
            if (!gameSession.ApplyPendingDocumentResultsForNewspaper())
            {
                Debug.LogError("Pending Document results could not be applied for the newspaper.", this);
                RestoreInteraction();
                return;
            }

            if (newspaperView == null || !newspaperView.Show(ContinueFromNewspaper))
            {
                Debug.LogError("NewspaperView could not present the completed Day.", this);
                RestoreInteraction();
            }
        }

        private void ContinueFromNewspaper()
        {
            newspaperView.HideImmediate();
            if (gameSession.PendingNewspaperFailureReason != GameFailureReason.None)
            {
                if (!gameSession.CommitPendingNewspaperFailure())
                    Debug.LogError("The deferred newspaper failure could not be committed.", this);
                return;
            }

            mailController.ResetPresentationForNewDay();
            if (!gameSession.EndDay())
            {
                Debug.LogError("The newspaper Continue action could not progress the Day.", this);
                RestoreInteraction();
                return;
            }

            if (!gameSession.IsCampaignComplete)
            {
                browserController.ResetPresentationForNewDay();
                documentsController?.ResetPresentationForNewDay();
            }

            if (!dayTransition.PlayPostNewspaperProgression(RestoreInteraction))
                RestoreInteraction();
        }

        private void HandleGameOver(GameFailureReason reason)
        {
            endDayRequested = true;
            bottomSystemBar.gameObject.SetActive(false);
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
            bottomSystemBar.gameObject.SetActive(true);
            bottomSystemBar.SetTransitioning(false);
        }
    }
}
