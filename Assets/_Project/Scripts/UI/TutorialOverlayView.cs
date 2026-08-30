using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ProjectTruth.Localization;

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
        [SerializeField] private Image clearAreaInputBlocker;
        [SerializeField] private RectTransform interactionProxy;
        [SerializeField] private Button interactionProxyButton;
        [SerializeField] private RectTransform pulseFrame;
        [SerializeField] private CanvasGroup pulseCanvasGroup;
        [SerializeField] private Image pulseImage;
        [SerializeField] private RectTransform tutorialTextRoot;
        [SerializeField] private TMP_Text tutorialText;
        [SerializeField] private GameObject introButtonsRoot;
        [SerializeField] private Button skipTutorialButton;
        [SerializeField] private Button beginTutorialButton;

        [Header("Presentation")]
        [SerializeField, Range(0f, 1f)] private float dimOpacity = 0.68f;
        [SerializeField] private Color highlightColor = new Color(0.82f, 0.94f, 0.78f, 1f);
        [SerializeField, Range(0f, 1f)] private float framePulseMaxAlpha = 30f / 255f;
        [SerializeField, Min(0f)] private float visualClearPadding = 3f;
        [SerializeField, Min(0f)] private float interactiveHighlightPadding = 10f;
        [SerializeField, Min(0.1f)] private float pulseDuration = 0.8f;
        [SerializeField, Range(1f, 1.1f)] private float pulseScale = 1.025f;
        [SerializeField, Min(0f)] private float introFadeDuration = 0.45f;
        [SerializeField, Min(0f)] private float tutorialTextEdgeMargin = 42f;

        private RectTransform visualClearTarget;
        private RectTransform interactiveTarget;
        private RectTransform monitorSafeArea;
        private Action targetAction;
        private Tween pulseTween;
        private Tween introFadeTween;
        private bool targetUsesDedicatedAudio;
        private string localizedTable;
        private string localizedKey;
        private string localizedFallback;

        public bool IsVisible => gameObject.activeSelf;
        public bool TargetUsesDedicatedAudio => targetUsesDedicatedAudio;

        private void Awake()
        {
            interactionProxyButton.onClick.AddListener(InvokeTargetAction);
            skipTutorialButton.onClick.AddListener(InvokeSkip);
            beginTutorialButton.onClick.AddListener(InvokeBegin);
            ApplyDimOpacity();
            ConfigureInputBlocker();
            HideImmediate();
        }

        private void OnEnable()
        {
            LocalizedContent.LocaleChanged += RefreshLocalizedText;
        }

        private void OnDisable()
        {
            LocalizedContent.LocaleChanged -= RefreshLocalizedText;
        }

        private Action skipAction;
        private Action beginAction;

        private void LateUpdate()
        {
            SyncToMonitorSafeArea();
            if (visualClearTarget != null && interactiveTarget != null)
            {
                RefreshTargetGeometry();
            }
            else
            {
                CoverWholeOverlay();
            }
        }

        private void OnDestroy()
        {
            pulseTween?.Kill();
            introFadeTween?.Kill();
            interactionProxyButton?.onClick.RemoveListener(InvokeTargetAction);
            skipTutorialButton?.onClick.RemoveListener(InvokeSkip);
            beginTutorialButton?.onClick.RemoveListener(InvokeBegin);
        }

        public void ShowIntro(
            string text,
            Action skip,
            Action begin,
            Action appeared = null,
            string localizationKey = null)
        {
            introFadeTween?.Kill();
            gameObject.SetActive(true);
            overlayCanvasGroup.alpha = 0f;
            overlayCanvasGroup.interactable = false;
            overlayCanvasGroup.blocksRaycasts = true;
            BindLocalizedText(text, "Tutorial", localizationKey);
            SetTutorialTextPlacement(false);
            visualClearTarget = null;
            interactiveTarget = null;
            targetAction = null;
            skipAction = skip;
            beginAction = begin;
            introButtonsRoot.SetActive(true);
            interactionProxy.gameObject.SetActive(false);
            pulseFrame.gameObject.SetActive(false);
            CoverWholeOverlay();
            SetInputEnabled(false);
            ClearSelection();
            introFadeTween = overlayCanvasGroup
                .DOFade(1f, introFadeDuration)
                .SetEase(Ease.OutSine)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    introFadeTween = null;
                    appeared?.Invoke();
                });
        }

        public void SetMonitorSafeArea(RectTransform safeArea)
        {
            monitorSafeArea = safeArea;
            SyncToMonitorSafeArea();
            if (visualClearTarget != null && interactiveTarget != null)
                RefreshTargetGeometry();
            else
                CoverWholeOverlay();
        }

        public void ShowTarget(
            RectTransform newVisualClearTarget,
            RectTransform newInteractiveTarget,
            string text,
            Action action,
            bool usesDedicatedAudio = false,
            bool placeTextAtTop = false,
            string localizationKey = null)
        {
            if (newVisualClearTarget == null || newInteractiveTarget == null)
            {
                Debug.LogError("Tutorial visual-clear or interactive target is missing.", this);
                return;
            }

            introFadeTween?.Kill();
            introFadeTween = null;
            gameObject.SetActive(true);
            overlayCanvasGroup.alpha = 1f;
            overlayCanvasGroup.interactable = true;
            overlayCanvasGroup.blocksRaycasts = true;
            BindLocalizedText(text, "Tutorial", localizationKey);
            SetTutorialTextPlacement(placeTextAtTop);
            visualClearTarget = newVisualClearTarget;
            interactiveTarget = newInteractiveTarget;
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
            introFadeTween?.Kill();
            introFadeTween = null;
            visualClearTarget = null;
            interactiveTarget = null;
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
            Rect root = overlayRect.rect;
            Rect visualClearRect = CalculatePaddedRect(visualClearTarget, visualClearPadding, root);
            Rect interactiveRect = CalculatePaddedRect(
                interactiveTarget,
                interactiveHighlightPadding,
                root);

            SetRect(dimLeft, Rect.MinMaxRect(root.xMin, root.yMin, visualClearRect.xMin, root.yMax));
            SetRect(dimRight, Rect.MinMaxRect(visualClearRect.xMax, root.yMin, root.xMax, root.yMax));
            SetRect(dimTop, Rect.MinMaxRect(
                visualClearRect.xMin,
                visualClearRect.yMax,
                visualClearRect.xMax,
                root.yMax));
            SetRect(dimBottom, Rect.MinMaxRect(
                visualClearRect.xMin,
                root.yMin,
                visualClearRect.xMax,
                visualClearRect.yMin));
            SetRect(interactionProxy, interactiveRect);
            SetRect(pulseFrame, interactiveRect);
        }

        private void SyncToMonitorSafeArea()
        {
            if (
                monitorSafeArea == null ||
                overlayRect == null ||
                overlayRect == monitorSafeArea)
            {
                return;
            }

            if (overlayRect.parent == monitorSafeArea.parent)
            {
                overlayRect.anchorMin = monitorSafeArea.anchorMin;
                overlayRect.anchorMax = monitorSafeArea.anchorMax;
                overlayRect.pivot = monitorSafeArea.pivot;
                overlayRect.anchoredPosition = monitorSafeArea.anchoredPosition;
                overlayRect.sizeDelta = monitorSafeArea.sizeDelta;
                return;
            }

            if (overlayRect.parent is not RectTransform overlayParent)
                return;

            Bounds safeBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(
                overlayParent,
                monitorSafeArea);
            overlayRect.anchorMin = overlayRect.anchorMax = Vector2.one * 0.5f;
            overlayRect.pivot = Vector2.one * 0.5f;
            overlayRect.anchoredPosition =
                (Vector2)safeBounds.center - overlayParent.rect.center;
            overlayRect.sizeDelta = safeBounds.size;
        }

        private Rect CalculatePaddedRect(RectTransform rectTransform, float padding, Rect root)
        {
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(
                overlayRect,
                rectTransform);
            return Rect.MinMaxRect(
                Mathf.Clamp(bounds.min.x - padding, root.xMin, root.xMax),
                Mathf.Clamp(bounds.min.y - padding, root.yMin, root.yMax),
                Mathf.Clamp(bounds.max.x + padding, root.xMin, root.xMax),
                Mathf.Clamp(bounds.max.y + padding, root.yMin, root.yMax));
        }

        private void CoverWholeOverlay()
        {
            Rect root = overlayRect.rect;
            SetRect(dimLeft, root);
            SetRect(dimRight, Rect.zero);
            SetRect(dimTop, Rect.zero);
            SetRect(dimBottom, Rect.zero);
        }

        private void SetTutorialTextPlacement(bool placeAtTop)
        {
            if (tutorialTextRoot == null)
                return;

            float anchorY = placeAtTop ? 1f : 0f;
            tutorialTextRoot.anchorMin = new Vector2(0.5f, anchorY);
            tutorialTextRoot.anchorMax = new Vector2(0.5f, anchorY);
            tutorialTextRoot.pivot = new Vector2(0.5f, anchorY);
            tutorialTextRoot.anchoredPosition = new Vector2(
                0f,
                placeAtTop ? -tutorialTextEdgeMargin : tutorialTextEdgeMargin);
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
            visualClearTarget = null;
            interactiveTarget = null;
            targetUsesDedicatedAudio = false;
            interactionProxy.gameObject.SetActive(false);
            pulseFrame.gameObject.SetActive(false);
            CoverWholeOverlay();
        }

        private void BindLocalizedText(string fallback, string table = null, string key = null)
        {
            localizedFallback = fallback ?? string.Empty;
            localizedTable = table;
            localizedKey = key;
            if (string.IsNullOrEmpty(localizedKey) && !LocalizedContent.TryResolveEnglishValue(
                    localizedFallback, out localizedTable, out localizedKey))
            {
                localizedTable = null;
                localizedKey = null;
            }
            RefreshLocalizedText();
        }

        private void RefreshLocalizedText()
        {
            if (tutorialText == null)
                return;
            tutorialText.text = string.IsNullOrEmpty(localizedKey)
                ? localizedFallback ?? string.Empty
                : LocalizedContent.Get(localizedTable, localizedKey, localizedFallback);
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

        private void ConfigureInputBlocker()
        {
            if (clearAreaInputBlocker == null)
            {
                return;
            }

            clearAreaInputBlocker.color = Color.clear;
            clearAreaInputBlocker.raycastTarget = true;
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
            visualClearPadding = Mathf.Max(0f, visualClearPadding);
            interactiveHighlightPadding = Mathf.Max(0f, interactiveHighlightPadding);
            pulseDuration = Mathf.Max(0.1f, pulseDuration);
            pulseScale = Mathf.Clamp(pulseScale, 1f, 1.1f);
            introFadeDuration = Mathf.Max(0f, introFadeDuration);
            tutorialTextEdgeMargin = Mathf.Max(0f, tutorialTextEdgeMargin);
            ApplyDimOpacity();
            ConfigureInputBlocker();
        }
    }
}
