using System.Collections.Generic;
using ProjectTruth.Core;
using ProjectTruth.Gameplay;
using ProjectTruth.Localization;
using UnityEngine;

namespace ProjectTruth.Applications.Browser
{
    [DisallowMultipleComponent]
    public sealed class PublicWebsiteView : MonoBehaviour
    {
        [Header("Authored Stats")]
        [SerializeField] private WebsiteStatView ministryLoyaltyView;
        [SerializeField] private WebsiteStatView publicTrustView;

        [Header("Authored Feed")]
        [SerializeField] private GameObject feedRoot;
        [SerializeField] private RectTransform feedContent;
        [SerializeField] private GameObject emptyState;
        [SerializeField] private PostCardView postCardPrefab;

        private readonly Dictionary<PublishedPost, PostCardView> cards =
            new Dictionary<PublishedPost, PostCardView>();
        private GameSession gameSession;
        private bool visible;

        private void OnEnable()
        {
            LocalizedContent.LocaleChanged += RefreshLocalizedPosts;
        }

        private void OnDisable()
        {
            LocalizedContent.LocaleChanged -= RefreshLocalizedPosts;
        }

        public void Initialize(GameSession session)
        {
            gameSession = session;
            RefreshAll();
        }

        public void SetVisible(bool isVisible)
        {
            visible = isVisible;
            if (!visible)
            {
                return;
            }

            RefreshAll();
            foreach (PostCardView card in cards.Values)
            {
                card.Show();
            }
        }

        public void RefreshAll()
        {
            RefreshStats();
            SynchronizeFeed();
        }

        public void RefreshStats()
        {
            if (gameSession == null)
            {
                return;
            }

            ministryLoyaltyView.Display(
                gameSession.MinistryLoyalty,
                gameSession.PreviousMinistryLoyalty);
            publicTrustView.Display(
                gameSession.PublicTrust,
                gameSession.PreviousPublicTrust);
        }

        public void SynchronizeFeed()
        {
            if (gameSession == null)
            {
                return;
            }

            List<PublishedPost> currentDayPosts = new List<PublishedPost>();
            IReadOnlyList<PublishedPost> history = gameSession.AllPublishedPosts;
            for (int index = history.Count - 1; index >= 0; index--)
            {
                PublishedPost post = history[index];
                if (post != null && post.DayIndex == gameSession.CurrentDayIndex)
                {
                    currentDayPosts.Add(post);
                }
            }

            HashSet<PublishedPost> currentPosts = new HashSet<PublishedPost>(currentDayPosts);
            List<PublishedPost> stalePosts = new List<PublishedPost>();
            foreach (PublishedPost post in cards.Keys)
            {
                if (!currentPosts.Contains(post))
                {
                    stalePosts.Add(post);
                }
            }

            foreach (PublishedPost stalePost in stalePosts)
            {
                PostCardView staleCard = cards[stalePost];
                cards.Remove(stalePost);
                if (staleCard != null)
                {
                    staleCard.gameObject.SetActive(false);
                    Destroy(staleCard.gameObject);
                }
            }

            for (int index = 0; index < currentDayPosts.Count; index++)
            {
                PublishedPost post = currentDayPosts[index];
                if (!cards.TryGetValue(post, out PostCardView card))
                {
                    card = Instantiate(postCardPrefab, feedContent);
                    card.name = $"Post_{post.PublicationOrder + 1}";
                    card.Bind(post);
                    cards.Add(post, card);
                }

                card.transform.SetSiblingIndex(index);
                if (visible)
                {
                    card.Show();
                }
            }

            bool hasPosts = currentDayPosts.Count > 0;
            feedRoot.SetActive(hasPosts);
            emptyState.SetActive(!hasPosts);
        }

        private void RefreshLocalizedPosts()
        {
            RefreshStats();
            foreach (KeyValuePair<PublishedPost, PostCardView> pair in cards)
            {
                if (pair.Value == null)
                    continue;
                pair.Value.RefreshLocalizedText();
            }
        }
    }
}
