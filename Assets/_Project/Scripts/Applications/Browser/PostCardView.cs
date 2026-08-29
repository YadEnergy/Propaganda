using DG.Tweening;
using ProjectTruth.Gameplay;
using TMPro;
using UnityEngine;

namespace ProjectTruth.Applications.Browser
{
    [DisallowMultipleComponent]
    public sealed class PostCardView : MonoBehaviour
    {
        [Header("Authored References")]
        [SerializeField] private TMP_Text headlineText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private GameObject consequencesRoot;
        [SerializeField] private TMP_Text consequencesText;
        [SerializeField] private TMP_Text likesCountText;
        [SerializeField] private TMP_Text commentsCountText;
        [SerializeField] private TMP_Text sharesCountText;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Appearance Presentation")]
        [SerializeField, Min(0f)] private float appearDuration = 0.16f;
        [SerializeField] private Ease appearEase = Ease.OutQuad;

        private Tween appearTween;
        private bool hasAppeared;

        public PublishedPost Post { get; private set; }

        public void Bind(PublishedPost post)
        {
            Post = post;
            RefreshLocalizedText();
            canvasGroup.alpha = 0f;
            hasAppeared = false;
        }

        public void RefreshLocalizedText()
        {
            PublishedPost post = Post;
            headlineText.text = post == null ? string.Empty : post.Headline;
            bodyText.text = post == null ? string.Empty : post.Body;
            bool hasConsequences = post != null && post.Consequences.Count > 0;
            consequencesRoot.SetActive(hasConsequences);
            consequencesText.text = hasConsequences
                ? string.Join("\n\n", post.Consequences)
                : string.Empty;
            likesCountText.text = post == null ? "0" : post.LikesCount.ToString();
            commentsCountText.text = post == null ? "0" : post.CommentsCount.ToString();
            sharesCountText.text = post == null ? "0" : post.SharesCount.ToString();
        }

        public void Show()
        {
            if (hasAppeared)
            {
                canvasGroup.alpha = 1f;
                return;
            }

            hasAppeared = true;
            appearTween?.Kill();
            canvasGroup.alpha = 0f;
            appearTween = canvasGroup
                .DOFade(1f, appearDuration)
                .SetEase(appearEase)
                .OnComplete(() => appearTween = null);
        }

        private void OnDisable()
        {
            appearTween?.Kill();
            appearTween = null;
            if (hasAppeared && canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
            }
        }

        private void OnDestroy()
        {
            appearTween?.Kill();
        }

        private void OnValidate()
        {
            appearDuration = Mathf.Max(0f, appearDuration);
        }
    }
}
