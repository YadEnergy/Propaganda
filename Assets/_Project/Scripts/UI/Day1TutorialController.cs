using System;
using ProjectTruth.Applications.Browser;
using ProjectTruth.Applications.Mail;
using ProjectTruth.Applications.Notebook;
using ProjectTruth.Core;
using UnityEngine;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class Day1TutorialController : MonoBehaviour
    {
        [Header("Runtime")]
        [SerializeField] private GameSession gameSession;
        [SerializeField] private DayTransitionView dayTransition;
        [SerializeField] private TutorialOverlayView overlay;
        [SerializeField] private RectTransform monitorSafeArea;

        [Header("Desktop Targets")]
        [SerializeField] private DesktopAppIcon mailIcon;
        [SerializeField] private DesktopAppIcon notebookIcon;
        [SerializeField] private DesktopAppIcon browserIcon;

        [Header("Applications")]
        [SerializeField] private AppWindow mailWindow;
        [SerializeField] private MailController mailController;
        [SerializeField] private AppWindow notebookWindow;
        [SerializeField] private NotebookController notebookController;
        [SerializeField] private AppWindow browserWindow;
        [SerializeField] private BrowserController browserController;

        [Header("English Tutorial Copy")]
        [SerializeField, TextArea(4, 8)] private string introText =
            "WELCOME TO THE MINISTRY OF TRUTH\n\nCongratulations on your appointment.\n\n" +
            "We recommend completing a brief orientation course before beginning your first shift. " +
            "It will introduce the essential tools, procedures, and responsibilities of your new position.";
        [SerializeField, TextArea(3, 7)] private string mailText =
            "MAIL\n\nThis is your Ministry mailbox.\n\nImportant notices, warnings, and daily directives " +
            "will arrive here. Check it regularly before beginning your work.";
        [SerializeField, TextArea(4, 8)] private string directiveText =
            "MINISTRY DIRECTIVES\n\nThe IMPORTANT section contains official Ministry directives.\n\n" +
            "Directives define the editorial line you are expected to follow. Read them carefully. " +
            "Failure to comply with Ministry instructions may damage your standing with the government.";
        [SerializeField, TextArea(3, 7)] private string notebookText =
            "NOTEBOOK\n\nYour notebook keeps important information that may help you during the working day.\n\n" +
            "Use it to review the current state of important narratives and to consult directives you have already read.";
        [SerializeField, TextArea(5, 10)] private string narrativesText =
            "NARRATIVES\n\nThese entries describe the current public perception of the country.\n\n" +
            "The Army, Economy, Public Mood, Corruption, and Enemy Strength can all change as a result of your publications.\n\n" +
            "The current state of a narrative can influence how future editorial decisions affect Public Trust and Ministry Loyalty.";
        [SerializeField, TextArea(4, 8)] private string directiveNotesText =
            "DIRECTIVE NOTES\n\nEvery Ministry directive you actually read is recorded here in shortened form.\n\n" +
            "Use this page whenever you need to review previous instructions.\n\n" +
            "Ignorance of a Ministry directive does not excuse non-compliance.";
        [SerializeField, TextArea(3, 7)] private string browserText =
            "BROWSER\n\nThe Browser is your primary editorial workstation.\n\n" +
            "Here you receive source reports, prepare articles for publication, and review the material that reaches the public.";
        [SerializeField, TextArea(3, 7)] private string incomingReportsText =
            "INCOMING REPORTS\n\nReports contain the source material you are expected to process.\n\n" +
            "Read each report carefully before editing it. Every assigned report must be completed before you can finish the working day.";
        [SerializeField, TextArea(5, 10)] private string editorText =
            "EDITOR\n\nEach report is divided into five editorial sections.\n\n" +
            "Choose one of three options in every section to shape the final article.\n\n" +
            "The hints beneath each option describe possible consequences, but they do not reveal exact values.\n\n" +
            "All five sections must be completed before the article can be published.";
        [SerializeField, TextArea(4, 8)] private string publicWebsiteText =
            "PUBLIC WEBSITE\n\nArticles published through the Browser appear here.\n\n" +
            "This page lets you review what the public has received and shows the current levels of Public Trust and Ministry Loyalty.\n\n" +
            "Use it to understand how your editorial work is affecting the country.";

        private AppWindow closeAwaitedWindow;
        private Action closeCompletedAction;
        private bool running;
        private bool resolving;

        public bool IsRunning => running;

        public bool BeginIntro()
        {
            if (running || gameSession == null || gameSession.CurrentDayIndex != 0 ||
                gameSession.CurrentDay == null || gameSession.CurrentReport == null ||
                gameSession.CurrentDirective == null || overlay == null)
            {
                return false;
            }

            running = true;
            resolving = false;
            ResetTutorialPresentation();
            overlay.ShowIntro(introText, SkipTutorial, BeginOrientation);
            overlay.SetInputEnabled(false);
            return true;
        }

        public void ActivateIntroInput()
        {
            if (running && !resolving)
            {
                overlay.SetInputEnabled(true);
            }
        }

        public void CancelImmediate()
        {
            running = false;
            resolving = false;
            StopWaitingForClose();
            overlay?.HideImmediate();
            ResetTutorialPresentation();
        }

        private void BeginOrientation()
        {
            if (!running || resolving) return;
            ShowTarget(mailIcon == null ? null : mailIcon.RectTransform, mailText, OpenMail, true);
        }

        private void OpenMail()
        {
            mailWindow.SetTutorialPresentation(true, monitorSafeArea);
            if (!mailController.OpenCurrentDirectiveForTutorial())
            {
                FailSafely("The real Day 1 Directive could not be opened.");
                return;
            }

            ShowTarget(mailWindow.CloseButtonTransform, directiveText,
                () => CloseAndThen(mailWindow, ShowNotebookTarget));
        }

        private void ShowNotebookTarget()
        {
            mailWindow.SetTutorialPresentation(false, monitorSafeArea);
            ShowTarget(notebookIcon == null ? null : notebookIcon.RectTransform,
                notebookText, OpenNotebook, true);
        }

        private void OpenNotebook()
        {
            notebookWindow.SetTutorialPresentation(true, monitorSafeArea);
            notebookController.ShowNarrativeStateForTutorial();
            notebookIcon.OpenApplication();
            ShowTarget(notebookController.DirectivesTabTransform, narrativesText,
                ShowDirectiveNotes);
        }

        private void ShowDirectiveNotes()
        {
            notebookController.ShowRecordedDirectivesForTutorial();
            ShowTarget(notebookWindow.CloseButtonTransform, directiveNotesText,
                () => CloseAndThen(notebookWindow, ShowBrowserTarget));
        }

        private void ShowBrowserTarget()
        {
            notebookWindow.SetTutorialPresentation(false, monitorSafeArea);
            ShowTarget(browserIcon == null ? null : browserIcon.RectTransform,
                browserText, OpenBrowser, true);
        }

        private void OpenBrowser()
        {
            browserWindow.SetTutorialPresentation(true, monitorSafeArea);
            browserController.ShowIncomingReportForTutorial();
            browserIcon.OpenApplication();
            ShowTarget(browserController.EditorTabTransform, incomingReportsText, ShowEditor);
        }

        private void ShowEditor()
        {
            browserController.ShowEditorForTutorial();
            ShowTarget(browserController.PublicWebsiteTabTransform, editorText, ShowWebsite);
        }

        private void ShowWebsite()
        {
            browserController.ShowPublicWebsiteForTutorial();
            ShowTarget(browserWindow.CloseButtonTransform, publicWebsiteText,
                () => CloseAndThen(browserWindow, CompleteTutorial));
        }

        private void SkipTutorial()
        {
            ResolveTutorial();
        }

        private void CompleteTutorial()
        {
            browserWindow.SetTutorialPresentation(false, monitorSafeArea);
            ResolveTutorial();
        }

        private void ResolveTutorial()
        {
            if (!running || resolving) return;
            resolving = true;
            overlay.SetInputEnabled(false);
            if (!dayTransition.PlayTutorialToInitialDay(CleanupAtBlack, FinishResolution))
            {
                resolving = false;
                overlay.SetInputEnabled(true);
                Debug.LogError("The Tutorial-to-Day-1 transition could not start.", this);
            }
        }

        private void CleanupAtBlack()
        {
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
            {
                closeAwaitedWindow.Closed -= HandleAwaitedWindowClosed;
            }
            closeAwaitedWindow = null;
            closeCompletedAction = null;
        }

        private void ShowTarget(
            RectTransform target,
            string text,
            Action action,
            bool usesDedicatedAudio = false)
        {
            if (target == null)
            {
                FailSafely("A serialized Tutorial target is missing.");
                return;
            }
            overlay.ShowTarget(target, text, action, usesDedicatedAudio);
        }

        private void ResetTutorialPresentation()
        {
            mailWindow?.ForceCloseAndReset();
            notebookWindow?.ForceCloseAndReset();
            browserWindow?.ForceCloseAndReset();
            mailWindow?.SetTutorialPresentation(false, monitorSafeArea);
            notebookWindow?.SetTutorialPresentation(false, monitorSafeArea);
            browserWindow?.SetTutorialPresentation(false, monitorSafeArea);
            mailController?.ResetPresentationForNewDay();
            notebookController?.ShowNarrativeStateForTutorial();
            browserController?.ResetPresentationForNewDay();
        }

        private void FailSafely(string reason)
        {
            Debug.LogError(reason, this);
            ResolveTutorial();
        }
    }
}
