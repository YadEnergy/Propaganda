using System;
using System.Collections.Generic;
using DG.Tweening;
using ProjectTruth.Data;
using ProjectTruth.Localization;
using TMPro;
using UnityEngine;

namespace ProjectTruth.Applications.Browser
{
    [DisallowMultipleComponent]
    public sealed class EditorSectionView : MonoBehaviour
    {
        [SerializeField] private TMP_Text sectionTitle;
        [SerializeField] private RectTransform choiceContainer;
        [SerializeField] private CanvasGroup guidanceHighlight;
        [SerializeField] private RectTransform animatedRoot;
        [SerializeField, Min(0f)] private float highlightDuration = 0.55f;
        [SerializeField] private float highlightScale = 1.012f;
        [SerializeField] private Ease highlightEase = Ease.OutQuad;

        private Tween guidanceTween;

        private readonly List<ChoiceOptionView> choiceViews = new List<ChoiceOptionView>();
        private EditorSectionData section;
        private Action<EditorSectionData, ChoiceData> selectionChanged;

        public RectTransform RectTransform => transform as RectTransform;

        public void Initialize(
            EditorSectionData sectionData,
            ChoiceOptionView choicePrefab,
            Action<EditorSectionData, ChoiceData> callback)
        {
            section = sectionData;
            selectionChanged = callback;
            RefreshLocalizedText();

            if (section == null || choicePrefab == null)
            {
                return;
            }

            foreach (ChoiceData choice in section.Choices)
            {
                ChoiceOptionView view = Instantiate(choicePrefab, choiceContainer);
                view.name = "ChoiceOption";
                view.Initialize(choice, SelectChoice);
                choiceViews.Add(view);
            }
        }

        public void RefreshLocalizedText()
        {
            sectionTitle.text = section == null
                ? LocalizedContent.Get("UI", "ui.browser.invalid_section", "INVALID SECTION")
                : section.SectionTitle;
            foreach (ChoiceOptionView view in choiceViews)
                view?.RefreshLocalizedText();
        }

        private void SelectChoice(ChoiceOptionView selectedView)
        {
            foreach (ChoiceOptionView view in choiceViews)
            {
                view.SetSelected(view == selectedView, view == selectedView);
            }

            selectionChanged?.Invoke(section, selectedView.Choice);
        }

        public void PlayGuidanceHighlight()
        {
            guidanceTween?.Kill();
            if (guidanceHighlight == null || animatedRoot == null)
            {
                return;
            }

            guidanceHighlight.alpha = 0f;
            animatedRoot.localScale = Vector3.one;
            guidanceTween = DOTween.Sequence()
                .Append(guidanceHighlight.DOFade(1f, highlightDuration * 0.25f))
                .Join(animatedRoot.DOScale(highlightScale, highlightDuration * 0.25f))
                .AppendInterval(highlightDuration * 0.25f)
                .Append(guidanceHighlight.DOFade(0f, highlightDuration * 0.5f))
                .Join(animatedRoot.DOScale(1f, highlightDuration * 0.5f))
                .SetEase(highlightEase)
                .OnComplete(() => guidanceTween = null);
        }

        private void OnDisable()
        {
            guidanceTween?.Kill();
            guidanceTween = null;
            if (guidanceHighlight != null)
            {
                guidanceHighlight.alpha = 0f;
            }
            if (animatedRoot != null)
            {
                animatedRoot.localScale = Vector3.one;
            }
        }
    }
}
