using System;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.Applications.Browser
{
    [DisallowMultipleComponent]
    public sealed class BrowserTabButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private GameObject activeVisual;
        [SerializeField] private GameObject inactiveVisual;

        private BrowserTab tab;
        private Action<BrowserTab> selectedCallback;
        private bool initialized;

        public void Initialize(BrowserTab browserTab, Action<BrowserTab> callback)
        {
            tab = browserTab;
            selectedCallback = callback;
            if (!initialized)
            {
                button.onClick.AddListener(Select);
                initialized = true;
            }
        }

        public void SetSelected(bool selected)
        {
            activeVisual.SetActive(selected);
            inactiveVisual.SetActive(!selected);
        }

        private void Select()
        {
            selectedCallback?.Invoke(tab);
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
