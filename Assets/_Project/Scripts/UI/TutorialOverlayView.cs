using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class TutorialOverlayView : MonoBehaviour
    {
        [Header("Authored Overlay")]
        [SerializeField] private RectTransform overlayRect;
        [SerializeField] private CanvasGroup overlayCanvasGroup;
        [SerializeField] private RectTransform dimTop;
        [SerializeField] private RectTransform dimBottom;
        [SerializeField] private RectTransform dimLeft;
        [SerializeField] private RectTransform dimRight;
        [SerializeField] private Image[] dimImages;
        [SerializeField] private RectTransform interactionProxy;
        [SerializeField] private Button interactionProxyButton;
        [SerializeField] private RectTransform pulseFrame;
        [SerializeField] private CanvasGroup pulseCanvasGroup;
        [SerializeField] private Image pulseImage;
        [SerializeField] private TMP_Text tutorialText;
        [SerializeField] private GameObject introButtonsRoot;
        [SerializeField] private Button skipTutorialButton;
        [SerializeField] private Button beginTutorialButton;

        [Header("Presentation")]
        [SerializeField, Range(0f, 1f)] private float dimOpacity = 0.68f;
        [SerializeField] private Color highlightColor = new Color(0.82f, 0.94f, 0.78f, 1f);
        [SerializeField, Range(0f, 1f)] private float framePulseMaxAlpha = 30f / 255f;
        [SerializeField, Min(0f)] private float targetPadding = 10f;
        [SerializeField, Min(0.1f)] private float pulseDuration = 0.8f;
        [SerializeField, Range(1f, 1.1f)] private float pulseScale = 1.025f;

        private RectTransform target;
        private Action targetAction;
        private Tween pulseTween;
        private bool targetUsesDedicatedAudio;

        public bool IsVisible => gameObject.activeSelf;
        public bool TargetUsesDedicatedAudio => targetUsesDedicatedAudio;

        private void Awake()
        {
            interactionProxyButton.onClick.AddListener(InvokeTargetAction);
            skipTutorialButton.onClick.AddListener(InvokeSkip);
            beginTutorialButton.onClick.AddListener(InvokeBegin);
            ApplyDimOpacity();
            HideImmediate();
        }

        private Action skipAction;
        private Action beginAction;

        private void LateUpdate()
        {
            if (target != null)
            {
                RefreshTargetGeometry();
            }
        }

        private void OnDestroy()
        {
            pulseTween?.Kill();
            interactionProxyButton?.onClick.RemoveListener(InvokeTargetAction);
            skipTutorialButton?.onClick.RemoveListener(InvokeSkip);
            beginTutorialButton?.onClick.RemoveListener(InvokeBegin);
        }

        public void ShowIntro(string text, Action skip, Action begin)
        {
            gameObject.SetActive(true);
            overlayCanvasGroup.alpha = 1f;
            overlayCanvasGroup.interactable = true;
            overlayCanvasGroup.blocksRaycasts = true;
            tutorialText.text = text;
            target = null;
            targetAction = null;
            skipAction = skip;
            beginAction = begin;
            introButtonsRoot.SetActive(true);
            interactionProxy.gameObject.SetActive(false);
            pulseFrame.gameObject.SetActive(false);
            CoverWholeOverlay();
            SetInputEnabled(true);
            ClearSelection();
        }

        public void ShowTarget(
            RectTransform newTarget,
            string text,
            Action action,
            bool usesDedicatedAudio = false)
        {
            if (newTarget == null)
            {
                Debug.LogError("Tutorial target is missing.", this);
                return;
            }

            gameObject.SetActive(true);
            overlayCanvasGroup.alpha = 1f;
            overlayCanvasGroup.interactable = true;
            overlayCanvasGroup.blocksRaycasts = true;
            tutorialText.text = text;
            target = newTarget;
            targetAction = action;
            targetUsesDedicatedAudio = usesDedicatedAudio;
            skipAction = null;
            beginAction = null;
            introButtonsRoot.SetActive(false);
            interactionProxy.gameObject.SetActive(true);
            pulseFrame.gameObject.SetActive(true);
            RefreshTargetGeometry();
            StartPulse();
            SetInputEnabled(true);
            ClearSelection();
        }

        public void SetInputEnabled(bool enabled)
        {
            overlayCanvasGroup.interactable = enabled;
            interactionProxyButton.interactable = enabled;
            skipTutorialButton.interactable = enabled;
            beginTutorialButton.interactable = enabled;
            ClearSelection();
        }

        public void HideImmediate()
        {
            pulseTween?.Kill();
            pulseTween = null;
            target = null;
            targetAction = null;
            targetUsesDedicatedAudio = false;
            skipAction = null;
            beginAction = null;
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        private void InvokeTargetAction()
        {
            Action action = targetAction;
            targetAction = null;
            SetInputEnabled(false);
            HideSpotlightImmediate();
            action?.Invoke();
        }

        private void InvokeSkip()
        {
            Action action = skipAction;
            skipAction = null;
            beginAction = null;
            SetInputEnabled(false);
            action?.Invoke();
        }

        private void InvokeBegin()
        {
            Action action = beginAction;
            skipAction = null;
            beginAction = null;
            action?.Invoke();
        }

        private void RefreshTargetGeometry()
        {
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(overlayRect, target);
            Rect root = overlayRect.rect;
            Rect hole = Rect.MinMaxRect(
                Mathf.Clamp(bounds.min.x - targetPadding, root.xMin, root.xMax),
                Mathf.Clamp(bounds.min.y - targetPadding, root.yMin, root.yMax),
                Mathf.Clamp(bounds.max.x + targetPadding, root.xMin, root.xMax),
                Mathf.Clamp(bounds.max.y + targetPadding, root.yMin, root.yMax));

            SetRect(dimLeft, Rect.MinMaxRect(root.xMin, root.yMin, hole.xMin, root.yMax));
            SetRect(dimRight, Rect.MinMaxRect(hole.xMax, root.yMin, root.xMax, root.yMax));
            SetRect(dimTop, Rect.MinMaxRect(hole.xMin, hole.yMax, hole.xMax, root.yMax));
            SetRect(dimBottom, Rect.MinMaxRect(hole.xMin, root.yMin, hole.xMax, hole.yMin));
            SetRect(interactionProxy, hole);
            SetRect(pulseFrame, hole);
        }

        private void CoverWholeOverlay()
        {
            Rect root = overlayRect.rect;
            SetRect(dimLeft, root);
            SetRect(dimRight, Rect.zero);
            SetRect(dimTop, Rect.zero);
            SetRect(dimBottom, Rect.zero);
        }

        private static void SetRect(RectTransform rectTransform, Rect rect)
        {
            rectTransform.anchorMin = rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = rect.center;
            rectTransform.sizeDelta = new Vector2(
                Mathf.Max(0f, rect.width),
                Mathf.Max(0f, rect.height));
        }

        private void StartPulse()
        {
            pulseTween?.Kill();
            pulseFrame.localScale = Vector3.one;
            pulseCanvasGroup.alpha = 1f;
            Color fillColor = highlightColor;
            fillColor.a = 0f;
            pulseImage.color = fillColor;
            pulseTween = DOTween.Sequence()
                .SetUpdate(true)
                .Append(pulseImage.DOFade(framePulseMaxAlpha, pulseDuration))
                .Join(pulseFrame.DOScale(pulseScale, pulseDuration))
                .Append(pulseImage.DOFade(0f, pulseDuration))
                .Join(pulseFrame.DOScale(1f, pulseDuration))
                .SetLoops(-1);
        }

        private void HideSpotlightImmediate()
        {
            pulseTween?.Kill();
            pulseTween = null;
            target = null;
            targetUsesDedicatedAudio = false;
            interactionProxy.gameObject.SetActive(false);
            pulseFrame.gameObject.SetActive(false);
            CoverWholeOverlay();
        }

        private void ApplyDimOpacity()
        {
            if (dimImages == null)
            {
                return;
            }

            foreach (Image image in dimImages)
            {
                if (image == null) continue;
                Color color = image.color;
                color.a = dimOpacity;
                image.color = color;
                image.raycastTarget = true;
            }
        }

        private static void ClearSelection()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private void OnValidate()
        {
            dimOpacity = Mathf.Clamp01(dimOpacity);
            framePulseMaxAlpha = Mathf.Clamp01(framePulseMaxAlpha);
            targetPadding = Mathf.Max(0f, targetPadding);
            pulseDuration = Mathf.Max(0.1f, pulseDuration);
            pulseScale = Mathf.Clamp(pulseScale, 1f, 1.1f);
            ApplyDimOpacity();
        }
    }
}
