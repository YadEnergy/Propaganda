using DG.Tweening;
using TMPro;
using UnityEngine;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class NotificationBadge : MonoBehaviour
    {
        [Header("Authored References")]
        [SerializeField] private RectTransform badgeTransform;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text countText;

        [Header("Initial State")]
        [SerializeField] private bool visibleOnStart;
        [SerializeField] private bool showNumericCount = true;
        [SerializeField, Min(0)] private int initialCount = 1;

        [Header("Presentation")]
        [SerializeField, Min(0f)] private float showDuration = 0.18f;
        [SerializeField, Min(0f)] private float hideDuration = 0.12f;
        [SerializeField] private Ease showEase = Ease.OutBack;
        [SerializeField] private Ease hideEase = Ease.InBack;
        [SerializeField] private Vector3 hiddenScale = Vector3.zero;

        private Sequence presentationTween;
        private bool initialized;
        private bool hasVisibilityRequest;
        private bool requestedVisible;
        private bool countAssigned;
        private int count;

        public bool IsVisible => gameObject.activeSelf && canvasGroup != null && canvasGroup.alpha > 0f;
        public int Count => count;

        private void Awake()
        {
            InitializeIfNeeded();
            if (!countAssigned)
            {
                SetCount(initialCount);
            }

            if (!hasVisibilityRequest)
            {
                requestedVisible = visibleOnStart;
            }

            if (requestedVisible)
            {
                ApplyVisibleVisuals();
            }
            else
            {
                ApplyHiddenVisuals();
                gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            KillPresentationTween();
        }

        private void OnDestroy()
        {
            KillPresentationTween();
        }

        public void Show()
        {
            InitializeIfNeeded();
            hasVisibilityRequest = true;
            requestedVisible = true;
            if (IsVisible && presentationTween == null)
            {
                return;
            }

            KillPresentationTween();
            bool wasActive = gameObject.activeSelf;
            gameObject.SetActive(true);
            if (!wasActive)
            {
                ApplyHiddenVisuals();
            }

            if (!gameObject.activeInHierarchy)
            {
                ApplyVisibleVisuals();
                return;
            }

            presentationTween = DOTween.Sequence()
                .SetUpdate(true)
                .Join(canvasGroup.DOFade(1f, showDuration).SetEase(showEase))
                .Join(badgeTransform.DOScale(Vector3.one, showDuration).SetEase(showEase))
                .OnComplete(() => presentationTween = null);
        }

        public void Hide()
        {
            InitializeIfNeeded();
            hasVisibilityRequest = true;
            requestedVisible = false;
            if (!gameObject.activeSelf)
            {
                ApplyHiddenVisuals();
                return;
            }

            KillPresentationTween();
            if (!gameObject.activeInHierarchy)
            {
                ApplyHiddenVisuals();
                gameObject.SetActive(false);
                return;
            }
            presentationTween = DOTween.Sequence()
                .SetUpdate(true)
                .Join(canvasGroup.DOFade(0f, hideDuration).SetEase(hideEase))
                .Join(badgeTransform.DOScale(hiddenScale, hideDuration).SetEase(hideEase))
                .OnComplete(() =>
                {
                    presentationTween = null;
                    ApplyVisibleVisuals();
                    gameObject.SetActive(false);
                });
        }

        public void SetCount(int value)
        {
            InitializeIfNeeded();
            countAssigned = true;
            count = Mathf.Max(0, value);
            countText.text = showNumericCount ? count.ToString() : string.Empty;
        }

        private void InitializeIfNeeded()
        {
            if (initialized)
            {
                return;
            }

            if (badgeTransform == null)
            {
                badgeTransform = (RectTransform)transform;
            }

            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
            }

            initialized = true;
        }

        private void ApplyHiddenVisuals()
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            badgeTransform.localScale = hiddenScale;
        }

        private void ApplyVisibleVisuals()
        {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            badgeTransform.localScale = Vector3.one;
        }

        private void KillPresentationTween()
        {
            if (presentationTween == null)
            {
                return;
            }

            presentationTween.Kill();
            presentationTween = null;
        }

        private void OnValidate()
        {
            initialCount = Mathf.Max(0, initialCount);
            showDuration = Mathf.Max(0f, showDuration);
            hideDuration = Mathf.Max(0f, hideDuration);
        }

        [ContextMenu("Debug/Show Badge")]
        private void DebugShow()
        {
            Show();
        }

        [ContextMenu("Debug/Hide Badge")]
        private void DebugHide()
        {
            Hide();
        }

        [ContextMenu("Debug/Increment Badge Count")]
        private void DebugIncrementCount()
        {
            SetCount(count + 1);
            Show();
        }
    }
}
