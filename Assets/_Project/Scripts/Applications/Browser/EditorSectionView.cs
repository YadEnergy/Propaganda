using System;
using System.Collections.Generic;
using ProjectTruth.Data;
using TMPro;
using UnityEngine;

namespace ProjectTruth.Applications.Browser
{
    [DisallowMultipleComponent]
    public sealed class EditorSectionView : MonoBehaviour
    {
        [SerializeField] private TMP_Text sectionTitle;
        [SerializeField] private RectTransform choiceContainer;

        private readonly List<ChoiceOptionView> choiceViews = new List<ChoiceOptionView>();
        private EditorSectionData section;
        private Action<EditorSectionData, ChoiceData> selectionChanged;

        public void Initialize(
            EditorSectionData sectionData,
            ChoiceOptionView choicePrefab,
            Action<EditorSectionData, ChoiceData> callback)
        {
            section = sectionData;
            selectionChanged = callback;
            sectionTitle.text = section == null ? "INVALID SECTION" : section.SectionTitle;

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

        private void SelectChoice(ChoiceOptionView selectedView)
        {
            foreach (ChoiceOptionView view in choiceViews)
            {
                view.SetSelected(view == selectedView, view == selectedView);
            }

            selectionChanged?.Invoke(section, selectedView.Choice);
        }
    }
}
