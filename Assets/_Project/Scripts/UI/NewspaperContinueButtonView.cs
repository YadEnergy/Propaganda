using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class NewspaperContinueButtonView : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private RectTransform animatedRoot;

        [Header("Color")]
        [SerializeField] private Color normalColor = new Color32(108, 45, 35, 190);
        [SerializeField] private Color hoverColor = new Color32(128, 55, 43, 225);
        [SerializeField] private Color pressedColor = new Color32(82, 34, 29, 235);
        [SerializeField] private Color disabledColor = new Color32(82, 60, 54, 130);

        [Header("Motion")]
        [SerializeField, Min(0f)] private float hoverDuration = 0.14f;
        [SerializeField, Min(0f)] private float pressDuration = 0.10f;
        [SerializeField] private float hoverScale = 1.02f;
        [SerializeField] private float pressedScale = 0.98f;
        [SerializeField] private Ease hoverEase = Ease.OutCubic;
        [SerializeField] private Ease pressEase = Ease.OutCubic;

        private Tween colorTween;
        private Tween scaleTween;
        private bool pointerInside;
        private bool pointerDown;

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (background == null) background = GetComponent<Image>();
            if (animatedRoot == null) animatedRoot = transform as RectTransform;
            ResetVisualImmediate();
        }

        private void OnDisable()
        {
            KillTweens();
            pointerInside = false;
            pointerDown = false;
            ResetVisualImmediate();
        }

        private void OnDestroy()
        {
            KillTweens();
        }

        public void SetInteractable(bool interactable)
        {
            if (button != null) button.interactable = interactable;
            pointerDown = false;
            AnimateTo(
                interactable && pointerInside ? hoverColor : interactable ? normalColor : disabledColor,
                interactable && pointerInside ? hoverScale : 1f,
                hoverDuration,
                hoverEase);
        }

        public void ResetVisualImmediate()
        {
            KillTweens();
            bool interactable = button != null && button.IsInteractable();
            if (background != null)
                background.color = interactable ? normalColor : disabledColor;
            if (animatedRoot != null)
                animatedRoot.localScale = Vector3.one;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            pointerInside = true;
            if (CanAnimate()) AnimateTo(hoverColor, hoverScale, hoverDuration, hoverEase);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerInside = false;
            pointerDown = false;
            if (CanAnimate()) AnimateTo(normalColor, 1f, hoverDuration, hoverEase);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!CanAnimate()) return;
            pointerDown = true;
            AnimateTo(pressedColor, pressedScale, pressDuration, pressEase);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!pointerDown) return;
            pointerDown = false;
            if (!CanAnimate()) return;
            AnimateTo(
                pointerInside ? hoverColor : normalColor,
                pointerInside ? hoverScale : 1f,
                hoverDuration,
                hoverEase);
        }

        private bool CanAnimate() => button != null && button.IsInteractable();

        private void AnimateTo(Color color, float scale, float duration, Ease ease)
        {
            KillTweens();
            if (background != null)
                colorTween = background.DOColor(color, duration).SetEase(ease).SetUpdate(true);
            if (animatedRoot != null)
                scaleTween = animatedRoot.DOScale(scale, duration).SetEase(ease).SetUpdate(true);
        }

        private void KillTweens()
        {
            colorTween?.Kill();
            scaleTween?.Kill();
            colorTween = null;
            scaleTween = null;
        }

        private void OnValidate()
        {
            hoverDuration = Mathf.Max(0f, hoverDuration);
            pressDuration = Mathf.Max(0f, pressDuration);
            hoverScale = Mathf.Max(1f, hoverScale);
            pressedScale = Mathf.Clamp(pressedScale, 0.8f, 1f);
        }
    }
}
