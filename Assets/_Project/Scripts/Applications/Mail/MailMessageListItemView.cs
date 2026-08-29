using System;
using DG.Tweening;
using ProjectTruth.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.Applications.Mail
{
    [DisallowMultipleComponent]
    public sealed class MailMessageListItemView : MonoBehaviour
    {
        [Header("Authored References")]
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text senderText;
        [SerializeField] private TMP_Text subjectText;
        [SerializeField] private GameObject unreadVisual;
        [SerializeField] private GameObject selectedVisual;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Presentation")]
        [SerializeField, Min(0f)] private float appearDuration = 0.16f;
        [SerializeField] private Ease appearEase = Ease.OutQuad;

        private ReceivedMailEntry entry;
        private Action<ReceivedMailEntry> selectedCallback;
        private Tween appearTween;

        public ReceivedMailEntry Entry => entry;

        private void Awake()
        {
            button.onClick.AddListener(Select);
        }

        private void OnDestroy()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(Select);
            }

            appearTween?.Kill();
        }

        private void OnDisable()
        {
            appearTween?.Kill();
            appearTween = null;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
            }
        }

        public void Bind(ReceivedMailEntry mailEntry, Action<ReceivedMailEntry> callback)
        {
            entry = mailEntry;
            selectedCallback = callback;

            if (entry == null || entry.Message == null)
            {
                senderText.text = string.Empty;
                subjectText.text = string.Empty;
                unreadVisual.SetActive(false);
                button.interactable = false;
                return;
            }

            senderText.text = entry.Message.Sender;
            subjectText.text = entry.Message.Subject;
            button.interactable = true;
            RefreshReadState();
            SetSelected(false);
            PlayAppear();
        }

        public void RefreshReadState()
        {
            unreadVisual.SetActive(entry != null && !entry.IsRead);
        }

        public void RefreshLocalizedText()
        {
            if (entry?.Message == null)
                return;
            senderText.text = entry.Message.Sender;
            subjectText.text = entry.Message.Subject;
        }

        public void SetSelected(bool selected)
        {
            selectedVisual.SetActive(selected);
        }

        private void Select()
        {
            if (entry != null)
            {
                selectedCallback?.Invoke(entry);
            }
        }

        private void PlayAppear()
        {
            appearTween?.Kill();
            canvasGroup.alpha = 0f;
            appearTween = canvasGroup
                .DOFade(1f, appearDuration)
                .SetEase(appearEase)
                .OnComplete(() => appearTween = null);
        }

        private void OnValidate()
        {
            appearDuration = Mathf.Max(0f, appearDuration);
        }
    }
}
