using System;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.Applications.Notebook
{
    public enum NotebookPage
    {
        Directives,
        RestrictedWords,
        State,
        Personal
    }

    [DisallowMultipleComponent]
    public sealed class NotebookPageButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private GameObject selectedVisual;
        [SerializeField] private GameObject unselectedVisual;

        private Action callback;
        private bool initialized;

        public void Initialize(Action onSelected)
        {
            callback = onSelected;
            if (!initialized)
            {
                button.onClick.AddListener(Select);
                initialized = true;
            }
        }

        public void SetSelected(bool selected)
        {
            selectedVisual.SetActive(selected);
            unselectedVisual.SetActive(!selected);
        }

        private void Select()
        {
            callback?.Invoke();
        }

        private void OnDestroy()
        {
            if (initialized && button != null)
            {
                button.onClick.RemoveListener(Select);
            }
        }
    }
}
