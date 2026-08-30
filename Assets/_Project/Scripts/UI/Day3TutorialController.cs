using System;
using ProjectTruth.Applications.Documents;
using ProjectTruth.Applications.Mail;
using ProjectTruth.Applications.Notebook;
using ProjectTruth.Core;
using UnityEngine;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class Day3TutorialController : MonoBehaviour
    {
        private const int TutorialDayIndex = 2;

        [Header("Runtime")]
        [SerializeField] private GameSession gameSession;
        [SerializeField] private DayTransitionView dayTransition;
        [SerializeField] private TutorialOverlayView overlay;
        [SerializeField] private RectTransform monitorSafeArea;

        [Header("Desktop Targets")]
        [SerializeField] private DesktopAppIcon mailIcon;
        [SerializeField] private DesktopAppIcon notebookIcon;
        [SerializeField] private DesktopAppIcon documentsIcon;

        [Header("Applications")]
        [SerializeField] private AppWindow mailWindow;
        [SerializeField] private MailController mailController;
        [SerializeField] private AppWindow notebookWindow;
        [SerializeField] private NotebookController notebookController;
        [SerializeField] private AppWindow documentsWindow;
        [SerializeField] private DocumentsController documentsController;

        [Header("English Tutorial Copy")]
        [SerializeField, TextArea(5, 10)] private string introText =
            "NEW RESPONSIBILITIES\n\nDue to recent administrative changes, your position now includes additional responsibilities.\n\n" +
            "Beginning today, the Ministry will provide documents that must be prepared for official publication.\n\n" +
            "We recommend a brief orientation before you continue your work.";
        [SerializeField, TextArea(5, 10)] private string mailText =
            "UPDATED DIRECTIVES\n\nYour responsibilities have changed.\n\n" +
            "Beginning today, Ministry directives may also contain instructions governing the documents assigned to your office.\n\n" +
            "Open your mailbox to review today's orders.";
        [SerializeField, TextArea(5, 10)] private string directiveText =
            "DOCUMENT DIRECTIVES\n\nFrom now on, Ministry directives may include special instructions for documents prepared for publication.\n\n" +
            "These instructions may require certain words or phrases to be replaced, censored, or avoided.\n\n" +
            "Read each directive carefully before editing today's documents.";
        [SerializeField, TextArea(4, 8)] private string notebookText =
            "NOTEBOOK\n\nThe Ministry has provided a convenient place to review the language restrictions currently in force.\n\n" +
            "Open your Notebook.";
        [SerializeField, TextArea(6, 12)] private string restrictedWordsText =
            "RESTRICTED WORDS\n\nThis section records the words and phrases currently restricted by Ministry directives.\n\n" +
            "Before preparing documents for publication, review this list carefully.\n\n" +
            "These instructions may tell you what wording must be replaced, censored, or otherwise avoided during today's work.";
        [SerializeField, TextArea(4, 8)] private string documentsText =
            "DOCUMENTS\n\nBeginning today, documents requiring Ministry approval will arrive here.\n\n" +
            "These documents must be reviewed and prepared for printing before the working day can be completed.";
        [SerializeField, TextArea(5, 10)] private string documentsOverviewText =
            "ASSIGNED DOCUMENTS\n\nThese are the documents assigned to you for today's publication cycle.\n\n" +
            "Each document must be reviewed according to the Ministry's current language rules.\n\n" +
            "Open the first document to see how the editing process works.";
        [SerializeField, TextArea(6, 12)] private string documentReviewText =
            "DOCUMENT REVIEW\n\nRead the document and compare its wording with today's Ministry instructions.\n\n" +
            "Your task is to identify restricted words or phrases and apply the required correction before the document is printed.\n\n" +
            "The document itself remains unchanged until you actively edit it.";
        [SerializeField, TextArea(6, 12)] private string pencilText =
            "PENCIL\n\nUse the Pencil when a Ministry directive requires a word or phrase to be replaced.\n\n" +
            "After selecting the Pencil, you can normally click the appropriate text and apply the required replacement.\n\n" +
            "During this orientation, no document changes will be made.";
        [SerializeField, TextArea(5, 10)] private string redactionText =
            "REDACTION\n\nUse Redaction when the Ministry requires a word or phrase to be completely censored.\n\n" +
            "A correctly redacted section will be blacked out in the final printed document.\n\n" +
            "Use censorship only where the current directive requires it.";
        [SerializeField, TextArea(6, 12)] private string revertText =
            "REVERT\n\nUse Revert to undo a modification and restore the original wording.\n\n" +
            "This is useful if you selected the wrong phrase, used the wrong tool, or changed your mind before printing.\n\n" +
            "The final state of the document is what matters.";
        [SerializeField, TextArea(6, 12)] private string printedResultsText =
            "PRINTED RESULTS\n\nThe consequences of document editing are not applied immediately.\n\n" +
            "At the end of the working day, your printed documents will appear in the daily newspaper.\n\n" +
            "There you will see how your document decisions affected Public Trust, Ministry Loyalty, and compliance with the current directive.";

        private AppWindow closeAwaitedWindow;
        private Action closeCompletedAction;
        private bool running;
        private bool resolving;
        private bool resolvedForCampaign;

        public bool IsRunning => running;

        private void OnEnable()
        {
            if (dayTransition != null)
                dayTransition.DayPresentationCompleted += HandleDayPresentationCompleted;
            if (gameSession != null)
                gameSession.SessionReset += HandleSessionReset;
        }

        private void OnDisable()
        {
            if (dayTransition != null)
                dayTransition.DayPresentationCompleted -= HandleDayPresentationCompleted;
            if (gameSession != null)
                gameSession.SessionReset -= HandleSessionReset;
            CancelImmediate();
        }

        public void CancelImmediate()
        {
            running = false;
            resolving = false;
            StopWaitingForClose();
            overlay?.HideImmediate();
            ResetTutorialPresentation();
        }

        private void HandleSessionReset()
        {
            resolvedForCampaign = false;
            if (running || resolving)
                CancelImmediate();
        }

        private void HandleDayPresentationCompleted()
        {
            if (resolvedForCampaign || running || resolving ||
                gameSession == null || gameSession.CurrentDayIndex != TutorialDayIndex ||
                gameSession.CurrentDay == null || gameSession.CurrentDirective == null ||
                gameSession.CurrentDayDocuments.Count == 0 || overlay == null)
            {
                return;
            }

            running = true;
            ResetTutorialPresentation();
            overlay.SetMonitorSafeArea(monitorSafeArea);
            overlay.ShowIntro(
                introText,
                SkipTutorial,
                BeginOrientation,
                ActivateIntroInput,
                "tutorial.day3.intro.body");
        }

        private void ActivateIntroInput()
        {
            if (running && !resolving)
                overlay.SetInputEnabled(true);
        }

        private void BeginOrientation()
        {
            if (!running || resolving)
                return;
            RectTransform target = mailIcon == null ? null : mailIcon.RectTransform;
            ShowTarget(target, target, mailText, OpenMail, true);
        }

        private void OpenMail()
        {
            mailWindow.SetTutorialPresentation(true, monitorSafeArea);
            if (!mailController.OpenCurrentDirectiveForTutorial())
            {
                FailSafely("The real Day 3 Directive could not be opened.");
                return;
            }

            ShowTarget(
                mailWindow.WindowTransform,
                mailWindow.CloseButtonTransform,
                directiveText,
                () => CloseAndThen(mailWindow, ShowNotebookTarget));
        }

        private void ShowNotebookTarget()
        {
            mailWindow.SetTutorialPresentation(false, monitorSafeArea);
            RectTransform target = notebookIcon == null ? null : notebookIcon.RectTransform;
            ShowTarget(target, target, notebookText, OpenNotebook, true);
        }

        private void OpenNotebook()
        {
            notebookWindow.SetTutorialPresentation(true, monitorSafeArea);
            notebookIcon.OpenApplication();
            notebookController.ShowRestrictedWordsForTutorial();
            ShowTarget(
                notebookWindow.WindowTransform,
                notebookWindow.CloseButtonTransform,
                restrictedWordsText,
                () => CloseAndThen(notebookWindow, ShowDocumentsTarget));
        }

        private void ShowDocumentsTarget()
        {
            notebookWindow.SetTutorialPresentation(false, monitorSafeArea);
            RectTransform target = documentsIcon == null ? null : documentsIcon.RectTransform;
            ShowTarget(target, target, documentsText, OpenDocuments, true);
        }

        private void OpenDocuments()
        {
            documentsWindow.SetTutorialPresentation(true, monitorSafeArea);
            documentsIcon.OpenApplication();
            Canvas.ForceUpdateCanvases();
            ShowTarget(
                documentsWindow.WindowTransform,
                documentsController.FirstAssignedDocumentTransform,
                documentsOverviewText,
                OpenFirstDocument);
        }

        private void OpenFirstDocument()
        {
            if (!documentsController.OpenFirstAssignedDocumentForTutorial())
            {
                FailSafely("The first real Day 3 Document could not be opened.");
                return;
            }

            Canvas.ForceUpdateCanvases();
            ShowTarget(
                documentsWindow.WindowTransform,
                documentsController.PencilButtonTransform,
                documentReviewText,
                SelectPencil);
        }

        private void SelectPencil()
        {
            documentsController.SelectPencilForTutorial();
            ShowTarget(
                documentsWindow.WindowTransform,
                documentsController.RedactionButtonTransform,
                pencilText,
                SelectRedaction);
        }

        private void SelectRedaction()
        {
            documentsController.SelectRedactionForTutorial();
            ShowTarget(
                documentsWindow.WindowTransform,
                documentsController.RevertButtonTransform,
                redactionText,
                SelectRevert);
        }

        private void SelectRevert()
        {
            documentsController.SelectRevertForTutorial();
            ShowTarget(
                documentsWindow.WindowTransform,
                documentsController.BackButtonTransform,
                revertText,
                ReturnToDocumentsList,
                false,
                true);
        }

        private void ReturnToDocumentsList()
        {
            documentsController.ShowListForTutorial();
            Canvas.ForceUpdateCanvases();
            ShowTarget(
                documentsWindow.WindowTransform,
                documentsWindow.CloseButtonTransform,
                printedResultsText,
                () => CloseAndThen(documentsWindow, ResolveTutorial));
        }

        private void SkipTutorial()
        {
            ResolveTutorial();
        }

        private void ResolveTutorial()
        {
            if (!running || resolving)
                return;
            resolving = true;
            overlay.SetInputEnabled(false);
            if (!dayTransition.PlaySystemFade(CleanupAtBlack, FinishResolution, true))
            {
                resolving = false;
                overlay.SetInputEnabled(true);
                Debug.LogError("The same-Day Tutorial fade could not start.", this);
            }
        }

        private void CleanupAtBlack()
        {
            resolvedForCampaign = true;
            StopWaitingForClose();
            ResetTutorialPresentation();
            overlay.HideImmediate();
        }

        private void FinishResolution()
        {
            resolving = false;
            running = false;
        }

        private void CloseAndThen(AppWindow window, Action next)
        {
            StopWaitingForClose();
            closeAwaitedWindow = window;
            closeCompletedAction = next;
            closeAwaitedWindow.Closed += HandleAwaitedWindowClosed;
            closeAwaitedWindow.Close();
        }

        private void HandleAwaitedWindowClosed()
        {
            Action next = closeCompletedAction;
            StopWaitingForClose();
            next?.Invoke();
        }

        private void StopWaitingForClose()
        {
            if (closeAwaitedWindow != null)
                closeAwaitedWindow.Closed -= HandleAwaitedWindowClosed;
            closeAwaitedWindow = null;
            closeCompletedAction = null;
        }

        private void ShowTarget(
            RectTransform visualClearTarget,
            RectTransform interactiveTarget,
            string text,
            Action action,
            bool usesDedicatedAudio = false,
            bool placeTextAtTop = false)
        {
            if (visualClearTarget == null || interactiveTarget == null)
            {
                FailSafely("A serialized or runtime Day 3 Tutorial target is missing.");
                return;
            }

            overlay.ShowTarget(
                visualClearTarget,
                interactiveTarget,
                text,
                action,
                usesDedicatedAudio,
                placeTextAtTop,
                GetTutorialKey(text));
        }

        private string GetTutorialKey(string text)
        {
            if (text == mailText) return "tutorial.day3.mail.body";
            if (text == directiveText) return "tutorial.day3.directive.body";
            if (text == notebookText) return "tutorial.day3.notebook.body";
            if (text == restrictedWordsText) return "tutorial.day3.restrictedwords.body";
            if (text == documentsText) return "tutorial.day3.documents.body";
            if (text == documentsOverviewText) return "tutorial.day3.documentsoverview.body";
            if (text == documentReviewText) return "tutorial.day3.documentreview.body";
            if (text == pencilText) return "tutorial.day3.pencil.body";
            if (text == redactionText) return "tutorial.day3.redaction.body";
            if (text == revertText) return "tutorial.day3.revert.body";
            if (text == printedResultsText) return "tutorial.day3.printedresults.body";
            return null;
        }

        private void ResetTutorialPresentation()
        {
            mailWindow?.ForceCloseAndReset();
            notebookWindow?.ForceCloseAndReset();
            documentsWindow?.ForceCloseAndReset();
            mailWindow?.SetTutorialPresentation(false, monitorSafeArea);
            notebookWindow?.SetTutorialPresentation(false, monitorSafeArea);
            documentsWindow?.SetTutorialPresentation(false, monitorSafeArea);
            mailController?.ResetPresentationForNewDay();
            notebookController?.ShowNarrativeStateForTutorial();
            documentsController?.ResetTutorialPresentation();
        }

        private void FailSafely(string reason)
        {
            Debug.LogError(reason, this);
            ResolveTutorial();
        }
    }
}
