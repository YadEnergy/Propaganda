using DG.Tweening;
using TMPro;
using UnityEngine;

namespace ProjectTruth.Applications.Notebook
{
    [DisallowMultipleComponent]
    public sealed class NarrativeItemView : MonoBehaviour
    {
        [Header("Authored References")]
        [SerializeField] private TMP_Text categoryLabel;
        [SerializeField] private TMP_Text stateText;
        [SerializeField] private RectTransform animatedRoot;
        [SerializeField] private CanvasGroup highlightCanvasGroup;

        [Header("Changed-State Presentation")]
        [SerializeField, Min(0f)] private float highlightDuration = 0.42f;
        [SerializeField] private float highlightScale = 1.012f;
        [SerializeField] private Ease highlightEase = Ease.OutQuad;

        private Sequence highlightTween;

        public void Display(string label, string displayedState)
        {
            categoryLabel.text = label ?? string.Empty;
            stateText.text = displayedState ?? string.Empty;
        }

        public void PlayChangedHighlight()
        {
            KillHighlight();
            animatedRoot.localScale = Vector3.one;
            highlightCanvasGroup.alpha = 0f;
            if (highlightDuration <= 0f)
            {
                return;
            }

            highlightTween = DOTween.Sequence()
                .Join(highlightCanvasGroup.DOFade(1f, highlightDuration * 0.35f).SetEase(highlightEase))
                .Join(animatedRoot.DOScale(highlightScale, highlightDuration * 0.5f).SetEase(highlightEase))
                .Append(highlightCanvasGroup.DOFade(0f, highlightDuration * 0.65f).SetEase(highlightEase))
                .Join(animatedRoot.DOScale(1f, highlightDuration * 0.5f).SetEase(highlightEase))
                .OnComplete(() => highlightTween = null);
        }

        private void OnDisable()
        {
            KillHighlight();
            if (animatedRoot != null)
            {
                animatedRoot.localScale = Vector3.one;
            }

            if (highlightCanvasGroup != null)
            {
                highlightCanvasGroup.alpha = 0f;
            }
        }

        private void OnDestroy()
        {
            KillHighlight();
        }

        private void KillHighlight()
        {
            highlightTween?.Kill();
            highlightTween = null;
        }

        private void OnValidate()
        {
            highlightDuration = Mathf.Max(0f, highlightDuration);
            highlightScale = Mathf.Max(1f, highlightScale);
        }
    }
}
