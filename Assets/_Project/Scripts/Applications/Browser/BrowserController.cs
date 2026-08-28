using DG.Tweening;
using ProjectTruth.Core;
using ProjectTruth.Data;
using ProjectTruth.UI;
using UnityEngine;

namespace ProjectTruth.Applications.Browser
{
    [DisallowMultipleComponent]
    public sealed class BrowserController : MonoBehaviour
    {
        [Header("Runtime State")]
        [SerializeField] private GameSession gameSession;
        [SerializeField] private AppWindow browserWindow;

        [Header("Tabs")]
        [SerializeField] private BrowserTabButton incomingTabButton;
        [SerializeField] private BrowserTabButton editorTabButton;
        [SerializeField] private BrowserTabButton publicWebsiteTabButton;
        [SerializeField] private GameObject incomingRoot;
        [SerializeField] private CanvasGroup incomingCanvasGroup;
        [SerializeField] private GameObject editorRoot;
        [SerializeField] private CanvasGroup editorCanvasGroup;
        [SerializeField] private GameObject publicWebsiteRoot;
        [SerializeField] private CanvasGroup publicWebsiteCanvasGroup;

        [Header("Focused Views")]
        [SerializeField] private IncomingReportView incomingReportView;
        [SerializeField] private BrowserEditorView editorView;
        [SerializeField] private PublicWebsiteController publicWebsiteController;

        [Header("Notifications")]
        [SerializeField] private NotificationBadge desktopBadge;
        [SerializeField] private NotificationBadge incomingTabBadge;

        [Header("Presentation")]
        [SerializeField, Min(0f)] private float tabFadeDuration = 0.12f;
        [SerializeField] private Ease tabFadeEase = Ease.OutQuad;

        private BrowserTab activeTab = BrowserTab.IncomingReport;
        private Tween tabTween;
        private bool initialized;

        private void OnEnable()
        {
            ResolveAuthoredReferences();

            if (gameSession != null)
            {
                gameSession.ReportChanged += HandleReportChanged;
                RefreshNotifications();
            }

            if (browserWindow != null)
            {
                browserWindow.Opened += HandleBrowserOpened;
                browserWindow.Closed += HandleBrowserClosed;
            }

            if (initialized && editorView != null)
            {
                editorView.PublicationSucceeded += HandlePublicationSucceeded;
            }
        }

        private void Start()
        {
            ResolveAuthoredReferences();
            incomingTabButton.Initialize(BrowserTab.IncomingReport, SelectTab);
            editorTabButton.Initialize(BrowserTab.Editor, SelectTab);
            publicWebsiteTabButton.Initialize(BrowserTab.PublicWebsite, SelectTab);
            editorView.Initialize(gameSession);
            editorView.PublicationSucceeded += HandlePublicationSucceeded;
            initialized = true;

            incomingReportView.Refresh(gameSession);
            ApplyTab(activeTab, false);
            RefreshNotifications();
        }

        private void ResolveAuthoredReferences()
        {
            if (browserWindow == null)
                browserWindow = transform.root.Find(
                    "UI/Canvas/WindowRoot/BrowserWindow")?.GetComponent<AppWindow>();

            Transform tabContent = browserWindow == null || browserWindow.ContentRoot == null
                ? null
                : browserWindow.ContentRoot.Find("BrowserContent/TabContent");
            Transform authoredIncomingRoot = tabContent?.Find("IncomingReportRoot");
            if (authoredIncomingRoot == null)
            {
                return;
            }

            incomingRoot = authoredIncomingRoot.gameObject;
            incomingCanvasGroup = authoredIncomingRoot.GetComponent<CanvasGroup>();
            if (incomingReportView == null)
                incomingReportView = GetComponent<IncomingReportView>();
            incomingReportView?.ResolveAuthoredReferences(authoredIncomingRoot);
        }

        private void OnDisable()
        {
            if (gameSession != null)
            {
                gameSession.ReportChanged -= HandleReportChanged;
            }

            if (browserWindow != null)
            {
                browserWindow.Opened -= HandleBrowserOpened;
                browserWindow.Closed -= HandleBrowserClosed;
            }

            if (editorView != null)
            {
                editorView.PublicationSucceeded -= HandlePublicationSucceeded;
            }

            KillTabTween();
        }

        private void OnDestroy()
        {
            KillTabTween();
        }

        private void SelectTab(BrowserTab tab)
        {
            ApplyTab(tab, true);
        }

        public void ResetPresentationForNewDay()
        {
            if (!initialized)
            {
                activeTab = BrowserTab.IncomingReport;
                return;
            }

            editorView.SetReport(gameSession == null ? null : gameSession.CurrentReport);
            incomingReportView.Refresh(gameSession);
            ApplyTab(BrowserTab.IncomingReport, false);
            RefreshNotifications();
        }

        public void ShowIncomingReportForTutorial()
        {
            ApplyTab(BrowserTab.IncomingReport, false);
        }

        public void ShowEditorForTutorial()
        {
            ApplyTab(BrowserTab.Editor, true);
        }

        public void ShowPublicWebsiteForTutorial()
        {
            ApplyTab(BrowserTab.PublicWebsite, true);
        }

        public RectTransform EditorTabTransform => editorTabButton == null
            ? null
            : editorTabButton.transform as RectTransform;

        public RectTransform PublicWebsiteTabTransform => publicWebsiteTabButton == null
            ? null
            : publicWebsiteTabButton.transform as RectTransform;

        private void ApplyTab(BrowserTab tab, bool animate)
        {
            activeTab = tab;
            KillTabTween();

            incomingRoot.SetActive(activeTab == BrowserTab.IncomingReport);
            editorRoot.SetActive(activeTab == BrowserTab.Editor);
            publicWebsiteRoot.SetActive(activeTab == BrowserTab.PublicWebsite);
            incomingTabButton.SetSelected(activeTab == BrowserTab.IncomingReport);
            editorTabButton.SetSelected(activeTab == BrowserTab.Editor);
            publicWebsiteTabButton.SetSelected(activeTab == BrowserTab.PublicWebsite);
            publicWebsiteController.SetVisible(
                activeTab == BrowserTab.PublicWebsite && browserWindow.IsOpen);

            CanvasGroup selectedCanvasGroup = GetCanvasGroup(activeTab);
            selectedCanvasGroup.alpha = animate ? 0f : 1f;
            if (animate && tabFadeDuration > 0f)
            {
                tabTween = selectedCanvasGroup
                    .DOFade(1f, tabFadeDuration)
                    .SetEase(tabFadeEase)
                    .OnComplete(() => tabTween = null);
            }

            MarkVisibleReportSeen();
        }

        private void HandleBrowserOpened()
        {
            if (
                gameSession != null &&
                activeTab == BrowserTab.IncomingReport &&
                gameSession.CurrentReport != null)
            {
                gameSession.MarkCurrentReportSeen();
            }

            if (activeTab == BrowserTab.PublicWebsite)
            {
                publicWebsiteController.SetVisible(true);
            }
        }

        private void HandleBrowserClosed()
        {
            publicWebsiteController.SetVisible(false);
        }

        private void HandleReportChanged(ReportData report, int reportIndex)
        {
            if (!initialized)
            {
                return;
            }

            incomingReportView.Refresh(gameSession);
            editorView.SetReport(report);
            RefreshNotifications();
            MarkVisibleReportSeen();
        }

        private void HandlePublicationSucceeded()
        {
            publicWebsiteController.RefreshAfterPublication();
            ApplyTab(BrowserTab.IncomingReport, true);
        }

        private void MarkVisibleReportSeen()
        {
            if (
                gameSession != null &&
                browserWindow != null &&
                browserWindow.IsOpen &&
                activeTab == BrowserTab.IncomingReport &&
                gameSession.CurrentReport != null)
            {
                gameSession.MarkCurrentReportSeen();
            }
        }

        private void RefreshNotifications()
        {
            int remainingReports = gameSession == null
                ? 0
                : gameSession.RemainingReportsToday;
            SetBadge(incomingTabBadge, remainingReports);
            SetBadge(desktopBadge, remainingReports);
        }

        private CanvasGroup GetCanvasGroup(BrowserTab tab)
        {
            switch (tab)
            {
                case BrowserTab.Editor:
                    return editorCanvasGroup;
                case BrowserTab.PublicWebsite:
                    return publicWebsiteCanvasGroup;
                default:
                    return incomingCanvasGroup;
            }
        }

        private static void SetBadge(NotificationBadge badge, int count)
        {
            if (badge == null)
            {
                return;
            }

            badge.SetCount(count);
            if (count > 0)
            {
                badge.Show();
            }
            else
            {
                badge.Hide();
            }
        }

        private void KillTabTween()
        {
            tabTween?.Kill();
            tabTween = null;
        }

        private void OnValidate()
        {
            tabFadeDuration = Mathf.Max(0f, tabFadeDuration);
        }
    }
}
