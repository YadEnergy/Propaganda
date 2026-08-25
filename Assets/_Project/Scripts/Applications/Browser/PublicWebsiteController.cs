using ProjectTruth.Core;
using ProjectTruth.Data;
using ProjectTruth.Gameplay;
using ProjectTruth.UI;
using UnityEngine;

namespace ProjectTruth.Applications.Browser
{
    [DisallowMultipleComponent]
    public sealed class PublicWebsiteController : MonoBehaviour
    {
        [SerializeField] private GameSession gameSession;
        [SerializeField] private PublicWebsiteView websiteView;
        [SerializeField] private NotificationBadge websiteTabBadge;

        private int unreadWebsitePosts;
        private int knownCurrentDayPostCount;
        private bool visible;
        private bool initialized;

        public int UnreadWebsitePosts => unreadWebsitePosts;

        private void OnEnable()
        {
            if (gameSession == null)
            {
                return;
            }

            gameSession.PublishedPostAdded += HandlePublishedPostAdded;
            gameSession.PublicTrustChanged += HandleStatChanged;
            gameSession.MinistryLoyaltyChanged += HandleStatChanged;
            gameSession.DayChanged += HandleDayChanged;
        }

        private void Start()
        {
            InitializeIfNeeded();
        }

        private void OnDisable()
        {
            if (gameSession == null)
            {
                return;
            }

            gameSession.PublishedPostAdded -= HandlePublishedPostAdded;
            gameSession.PublicTrustChanged -= HandleStatChanged;
            gameSession.MinistryLoyaltyChanged -= HandleStatChanged;
            gameSession.DayChanged -= HandleDayChanged;
        }

        public void SetVisible(bool isVisible)
        {
            InitializeIfNeeded();
            visible = isVisible;
            websiteView.SetVisible(visible);
            if (visible)
            {
                unreadWebsitePosts = 0;
                RefreshBadge();
            }
        }

        private void InitializeIfNeeded()
        {
            if (initialized || gameSession == null || websiteView == null)
            {
                return;
            }

            initialized = true;
            websiteView.Initialize(gameSession);
            knownCurrentDayPostCount = CountCurrentDayPosts();
            unreadWebsitePosts = knownCurrentDayPostCount;
            RefreshBadge();
        }

        private void HandlePublishedPostAdded(PublishedPost post)
        {
            if (!initialized)
            {
                InitializeIfNeeded();
                if (visible)
                {
                    unreadWebsitePosts = 0;
                    RefreshBadge();
                }

                return;
            }

            websiteView.RefreshAll();
            ReconcileCurrentDayPosts();
        }

        public void RefreshAfterPublication()
        {
            InitializeIfNeeded();
            if (!initialized)
            {
                return;
            }

            websiteView.RefreshAll();
            ReconcileCurrentDayPosts();
        }

        private void HandleStatChanged(int previousValue, int currentValue)
        {
            if (initialized)
            {
                websiteView.RefreshStats();
            }
        }

        private void HandleDayChanged(DayDefinition day, int dayIndex)
        {
            InitializeIfNeeded();
            if (!initialized)
            {
                return;
            }

            unreadWebsitePosts = 0;
            knownCurrentDayPostCount = CountCurrentDayPosts();
            websiteView.RefreshAll();
            RefreshBadge();
        }

        private void ReconcileCurrentDayPosts()
        {
            int currentCount = CountCurrentDayPosts();
            int addedCount = Mathf.Max(0, currentCount - knownCurrentDayPostCount);
            knownCurrentDayPostCount = currentCount;

            if (visible)
            {
                unreadWebsitePosts = 0;
            }
            else
            {
                unreadWebsitePosts += addedCount;
            }

            RefreshBadge();
        }

        private int CountCurrentDayPosts()
        {
            int count = 0;
            foreach (PublishedPost post in gameSession.AllPublishedPosts)
            {
                if (post != null && post.DayIndex == gameSession.CurrentDayIndex)
                {
                    count++;
                }
            }

            return count;
        }

        private void RefreshBadge()
        {
            if (websiteTabBadge == null)
            {
                return;
            }

            websiteTabBadge.SetCount(unreadWebsitePosts);
            if (unreadWebsitePosts > 0)
            {
                websiteTabBadge.Show();
            }
            else
            {
                websiteTabBadge.Hide();
            }
        }
    }
}
