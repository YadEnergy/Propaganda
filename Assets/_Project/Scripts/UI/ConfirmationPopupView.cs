using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class ConfirmationPopupView : MonoBehaviour
    {
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;
        private Action confirmed;
        public event Action Cancelled;

        private void Awake()
        {
            confirmButton.onClick.AddListener(Confirm);
            cancelButton.onClick.AddListener(Cancel);
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            confirmButton?.onClick.RemoveListener(Confirm);
            cancelButton?.onClick.RemoveListener(Cancel);
        }

        public void Show(string message, Action onConfirmed)
        {
            messageText.text = message;
            confirmed = onConfirmed;
            confirmButton.interactable = true;
            cancelButton.interactable = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Cancel()
        {
            if (!gameObject.activeSelf) return;
            confirmed = null;
            gameObject.SetActive(false);
            Cancelled?.Invoke();
        }

        private void Confirm()
        {
            if (!gameObject.activeSelf) return;
            Action action = confirmed;
            confirmed = null;
            confirmButton.interactable = false;
            cancelButton.interactable = false;
            action?.Invoke();
        }
    }
}
