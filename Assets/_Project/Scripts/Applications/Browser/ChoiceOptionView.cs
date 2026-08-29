using System;
using DG.Tweening;
using ProjectTruth.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.Applications.Browser
{
    [DisallowMultipleComponent]
    public sealed class ChoiceOptionView : MonoBehaviour
    {
        [Header("Authored References")]
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text displayText;
        [SerializeField] private TMP_Text playerHintText;
        [SerializeField] private GameObject selectedVisual;
        [SerializeField] private GameObject unselectedVisual;
        [SerializeField] private RectTransform animatedRoot;

        [Header("Selection Presentation")]
        [SerializeField, Min(0f)] private float selectionDuration = 0.12f;
        [SerializeField] private float selectedScale = 1.015f;
        [SerializeField] private Ease selectionEase = Ease.OutQuad;

        private ChoiceData choice;
        private Action<ChoiceOptionView> selectedCallback;
        private Tween selectionTween;
        private bool initialized;

        public ChoiceData Choice => choice;

        public void Initialize(ChoiceData choiceData, Action<ChoiceOptionView> callback)
        {
            choice = choiceData;
            selectedCallback = callback;
            RefreshLocalizedText();
            button.interactable = choice != null;

            if (!initialized)
            {
                button.onClick.AddListener(Select);
                initialized = true;
            }

            SetSelected(false, false);
        }

        public void RefreshLocalizedText()
        {
            displayText.text = choice == null ? string.Empty : choice.DisplayText;
            playerHintText.text = choice == null ? string.Empty : choice.PlayerHint;
        }

        public void SetSelected(bool selected, bool animate)
        {
            selectedVisual.SetActive(selected);
            unselectedVisual.SetActive(!selected);

            selectionTween?.Kill();
            animatedRoot.localScale = Vector3.one;
            if (!selected || !animate || selectionDuration <= 0f)
            {
                return;
            }

            selectionTween = DOTween.Sequence()
                .Append(animatedRoot.DOScale(selectedScale, selectionDuration * 0.5f).SetEase(selectionEase))
                .Append(animatedRoot.DOScale(1f, selectionDuration * 0.5f).SetEase(selectionEase))
                .OnComplete(() => selectionTween = null);
        }

        private void Select()
        {
            if (choice != null)
            {
                selectedCallback?.Invoke(this);
            }
        }

        private void OnDisable()
        {
            selectionTween?.Kill();
            selectionTween = null;
            if (animatedRoot != null)
            {
                animatedRoot.localScale = Vector3.one;
            }
        }

        private void OnDestroy()
        {
            if (initialized && button != null)
            {
                button.onClick.RemoveListener(Select);
            }

            selectionTween?.Kill();
        }

        private void OnValidate()
        {
            selectionDuration = Mathf.Max(0f, selectionDuration);
            selectedScale = Mathf.Max(1f, selectedScale);
        }
    }
}
