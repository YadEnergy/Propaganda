using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class AppWindow : MonoBehaviour, IPointerDownHandler
    {
        [Header("Authored References")]
        [SerializeField] private RectTransform windowTransform;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Button closeButton;
        [SerializeField] private RectTransform contentRoot;
        [SerializeField] private AppWindowDragHandle dragHandle;

        [Header("Initial State")]
        [SerializeField] private bool openOnStart;

        [Header("Open Presentation")]
        [SerializeField, Min(0f)] private float openDuration = 0.2f;
        [SerializeField] private Ease openEase = Ease.OutCubic;

        [Header("Close Presentation")]
        [SerializeField, Min(0f)] private float closeDuration = 0.15f;
        [SerializeField] private Ease closeEase = Ease.InCubic;

        [Header("Shared Presentation")]
        [SerializeField] private Vector3 closedScale = new Vector3(0.96f, 0.96f, 1f);
        [SerializeField] private Vector2 closedOffset = new Vector2(0f, -12f);

        private Sequence presentationTween;
        private Vector2 openAnchoredPosition;
        private Vector2 defaultAnchoredPosition;
        private bool initialized;

        public event Action Opened;
        public event Action Closed;
        public event Action BroughtToFront;

        public RectTransform ContentRoot => contentRoot;
        public RectTransform WindowTransform => windowTransform;
        public RectTransform CloseButtonTransform => closeButton == null
            ? null
            : closeButton.transform as RectTransform;
        public bool IsOpen => gameObject.activeSelf && canvasGroup != null && canvasGroup.alpha > 0f;
        public bool IsFrontMost =>
            IsOpen &&
            transform.parent != null &&
            transform.GetSiblingIndex() == transform.parent.childCount - 1;

        private void Awake()
        {
            InitializeIfNeeded();
            closeButton.onClick.AddListener(Close);

            if (!openOnStart)
            {
                ApplyClosedVisuals();
                gameObject.SetActive(false);
            }
        }

        private void Start()
        {
            if (openOnStart)
            {
                ApplyClosedVisuals();
                Open();
            }
        }

        private void OnDisable()
        {
            KillPresentationTween();
        }

        private void OnDestroy()
        {
            KillPresentationTween();

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
            }
        }

        private void OnValidate()
        {
            openDuration = Mathf.Max(0f, openDuration);
            closeDuration = Mathf.Max(0f, closeDuration);
            closedScale.x = Mathf.Max(0.01f, closedScale.x);
            closedScale.y = Mathf.Max(0.01f, closedScale.y);
            closedScale.z = Mathf.Max(0.01f, closedScale.z);
        }

        public void Open()
        {
            InitializeIfNeeded();

            if (IsOpen && presentationTween == null)
            {
                BringToFront();
                return;
            }

            KillPresentationTween();

            bool wasActive = gameObject.activeSelf;
            gameObject.SetActive(true);
            BringToFront();

            if (!wasActive)
            {
                ApplyClosedVisuals();
                GameAudioManager.Instance?.PlayApplicationOpen();
                Opened?.Invoke();
            }

            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = true;

            presentationTween = DOTween.Sequence()
                .SetUpdate(true)
                .Join(canvasGroup.DOFade(1f, openDuration).SetEase(openEase))
                .Join(windowTransform.DOScale(Vector3.one, openDuration).SetEase(openEase))
                .Join(windowTransform.DOAnchorPos(openAnchoredPosition, openDuration).SetEase(openEase))
                .OnComplete(() =>
                {
                    canvasGroup.interactable = true;
                    presentationTween = null;
                });
        }

        public void Close()
        {
            if (!gameObject.activeSelf)
            {
                return;
            }

            InitializeIfNeeded();
            KillPresentationTween();
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;

            presentationTween = DOTween.Sequence()
                .SetUpdate(true)
                .Join(canvasGroup.DOFade(0f, closeDuration).SetEase(closeEase))
                .Join(windowTransform.DOScale(closedScale, closeDuration).SetEase(closeEase))
                .Join(windowTransform.DOAnchorPos(openAnchoredPosition + closedOffset, closeDuration).SetEase(closeEase))
                .OnComplete(() =>
                {
                    presentationTween = null;
                    ApplyOpenVisuals();
                    gameObject.SetActive(false);
                    Closed?.Invoke();
                });
        }

        public void BringToFront()
        {
            transform.SetAsLastSibling();
            BroughtToFront?.Invoke();
        }

        public void SetRestingPosition(Vector2 anchoredPosition)
        {
            InitializeIfNeeded();
            openAnchoredPosition = anchoredPosition;
            windowTransform.anchoredPosition = anchoredPosition;
        }

        public void ResetToDefaultPosition()
        {
            InitializeIfNeeded();
            KillPresentationTween();
            openAnchoredPosition = defaultAnchoredPosition;
            windowTransform.anchoredPosition = defaultAnchoredPosition;
        }

        public void SetTutorialPresentation(bool active, RectTransform safeArea)
        {
            InitializeIfNeeded();
            if (dragHandle == null)
            {
                dragHandle = GetComponentInChildren<AppWindowDragHandle>(true);
            }

            if (dragHandle != null)
            {
                dragHandle.enabled = !active;
            }

            if (!active)
            {
                ResetToDefaultPosition();
                return;
            }

            RectTransform parentRect = windowTransform.parent as RectTransform;
            if (safeArea == null || parentRect == null)
            {
                SetRestingPosition(Vector2.zero);
                return;
            }

            Vector3 safeWorldCenter = safeArea.TransformPoint(safeArea.rect.center);
            Vector3 parentLocalCenter = parentRect.InverseTransformPoint(safeWorldCenter);
            SetRestingPosition(parentLocalCenter);
        }

        public void ForceCloseAndReset()
        {
            InitializeIfNeeded();
            bool wasOpen = gameObject.activeSelf;
            KillPresentationTween();
            openAnchoredPosition = defaultAnchoredPosition;
            ApplyOpenVisuals();
            gameObject.SetActive(false);

            if (wasOpen)
            {
                Closed?.Invoke();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            BringToFront();
        }

        private void InitializeIfNeeded()
        {
            if (initialized)
            {
                return;
            }

            if (windowTransform == null)
            {
                windowTransform = (RectTransform)transform;
            }

            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
            }

            openAnchoredPosition = windowTransform.anchoredPosition;
            defaultAnchoredPosition = openAnchoredPosition;
            initialized = true;
        }

        private void ApplyClosedVisuals()
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            windowTransform.localScale = closedScale;
            windowTransform.anchoredPosition = openAnchoredPosition + closedOffset;
        }

        private void ApplyOpenVisuals()
        {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
            windowTransform.localScale = Vector3.one;
            windowTransform.anchoredPosition = openAnchoredPosition;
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
    }
}
