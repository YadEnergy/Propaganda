using System.Collections.Generic;
using DG.Tweening;
using ProjectTruth.Core;
using ProjectTruth.Data;
using ProjectTruth.UI;
using ProjectTruth.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.Applications.Mail
{
    [DisallowMultipleComponent]
    public sealed class MailController : MonoBehaviour
    {
        [Header("Runtime State")]
        [SerializeField] private GameSession gameSession;
        [SerializeField] private AppWindow mailWindow;

        [Header("Authored Inbox")]
        [SerializeField] private RectTransform listContent;
        [SerializeField] private MailMessageListItemView listItemPrefab;

        [Header("Authored Categories")]
        [SerializeField] private Button generalCategoryButton;
        [SerializeField] private Button importantCategoryButton;
        [SerializeField] private GameObject generalSelectedVisual;
        [SerializeField] private GameObject importantSelectedVisual;

        [Header("Authored Message Detail")]
        [SerializeField] private GameObject emptyState;
        [SerializeField] private GameObject detailContent;
        [SerializeField] private TMP_Text senderText;
        [SerializeField] private TMP_Text subjectText;
        [SerializeField] private TMP_Text openingText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text closingText;
        [SerializeField] private GameObject footerRoot;
        [SerializeField] private TMP_Text footerText;
        [SerializeField] private ScrollRect detailScroll;
        [SerializeField] private CanvasGroup detailCanvasGroup;

        [Header("Desktop Notification")]
        [SerializeField] private NotificationBadge notificationBadge;
        [SerializeField] private NotificationBadge generalCategoryBadge;
        [SerializeField] private NotificationBadge importantCategoryBadge;

        [Header("Presentation")]
        [SerializeField, Min(0f)] private float detailFadeDuration = 0.14f;
        [SerializeField] private Ease detailFadeEase = Ease.OutQuad;

        private readonly Dictionary<ReceivedMailEntry, MailMessageListItemView> rows =
            new Dictionary<ReceivedMailEntry, MailMessageListItemView>();
        private ReceivedMailEntry selectedEntry;
        private Tween detailTween;
        private MailInboxCategory activeCategory = MailInboxCategory.General;

        private void Awake()
        {
            if (generalCategoryButton != null)
            {
                generalCategoryButton.onClick.AddListener(SelectGeneralCategory);
            }

            if (importantCategoryButton != null)
            {
                importantCategoryButton.onClick.AddListener(SelectImportantCategory);
            }
        }

        private void OnEnable()
        {
            LocalizedContent.LocaleChanged += RefreshLocalizedPresentation;
            if (gameSession == null)
            {
                return;
            }

            gameSession.MailReceived += HandleMailReceived;
            gameSession.MailReadStateChanged += HandleReadStateChanged;
                gameSession.UnreadMailCountChanged += HandleUnreadCountChanged;
                gameSession.SessionReset += HandleSessionReset;
            SynchronizeInbox();
            RefreshCategoryPresentation();
            RefreshNotificationBadges();
        }

        private void Start()
        {
            SynchronizeInbox();
            ShowNoSelection();
            RefreshCategoryPresentation();
            RefreshNotificationBadges();
        }

        private void OnDisable()
        {
            LocalizedContent.LocaleChanged -= RefreshLocalizedPresentation;
            if (gameSession != null)
            {
                gameSession.MailReceived -= HandleMailReceived;
                gameSession.MailReadStateChanged -= HandleReadStateChanged;
                gameSession.UnreadMailCountChanged -= HandleUnreadCountChanged;
                gameSession.SessionReset -= HandleSessionReset;
            }

            KillDetailTween();
        }

        private void OnDestroy()
        {
            KillDetailTween();
            if (generalCategoryButton != null)
                generalCategoryButton.onClick.RemoveListener(SelectGeneralCategory);
            if (importantCategoryButton != null)
                importantCategoryButton.onClick.RemoveListener(SelectImportantCategory);
        }

        private void SynchronizeInbox()
        {
            if (gameSession == null || listContent == null || listItemPrefab == null)
            {
                Debug.LogError("MailController is missing an authored reference.", this);
                return;
            }

            IReadOnlyList<ReceivedMailEntry> receivedMail = gameSession.ReceivedMail;
            int siblingIndex = 0;
            for (int index = receivedMail.Count - 1; index >= 0; index--)
            {
                ReceivedMailEntry entry = receivedMail[index];
                EnsureRow(entry, false);
                if (entry != null && rows.TryGetValue(entry, out MailMessageListItemView row))
                    row.transform.SetSiblingIndex(siblingIndex++);
            }
        }

        private void HandleMailReceived(ReceivedMailEntry entry)
        {
            EnsureRow(entry, true);
            RefreshNotificationBadges();
        }

        private void HandleSessionReset()
        {
            foreach (MailMessageListItemView row in rows.Values)
                if (row != null) Destroy(row.gameObject);
            rows.Clear();
            ShowNoSelection();
            RefreshNotificationBadges();
        }

        private void HandleReadStateChanged(ReceivedMailEntry entry)
        {
            if (entry != null && rows.TryGetValue(entry, out MailMessageListItemView row))
            {
                row.RefreshReadState();
            }
        }

        private void HandleUnreadCountChanged(int count)
        {
            RefreshNotificationBadges();
        }

        private void EnsureRow(ReceivedMailEntry entry, bool placeFirst)
        {
            if (entry == null || entry.Message == null || rows.ContainsKey(entry))
            {
                return;
            }

            MailMessageListItemView row = Instantiate(listItemPrefab, listContent);
            row.name = $"Mail_{entry.Message.name}";
            row.Bind(entry, SelectEntry);
            if (placeFirst)
            {
                row.transform.SetAsFirstSibling();
            }

            rows.Add(entry, row);
            row.gameObject.SetActive(BelongsToCategory(entry, activeCategory));
        }

        private void SelectEntry(ReceivedMailEntry entry)
        {
            if (entry == null || entry.Message == null)
            {
                return;
            }

            selectedEntry = entry;
            foreach (KeyValuePair<ReceivedMailEntry, MailMessageListItemView> pair in rows)
            {
                pair.Value.SetSelected(pair.Key == selectedEntry);
            }

            senderText.text = entry.Message.Sender;
            subjectText.text = entry.Message.Subject;
            SetOptionalText(openingText, entry.Message.OpeningText);
            bodyText.text = BuildDisplayedBody(entry);
            SetOptionalText(closingText, entry.Message.ClosingText);
            SetOptionalText(footerText, entry.Message.FooterText);
            if (footerRoot != null)
            {
                footerRoot.SetActive(!string.IsNullOrWhiteSpace(entry.Message.FooterText));
            }
            emptyState.SetActive(false);
            detailContent.SetActive(true);
            Canvas.ForceUpdateCanvases();
            if (detailScroll != null)
            {
                detailScroll.verticalNormalizedPosition = 1f;
            }
            PlayDetailFade();
            gameSession.MarkMailAsViewed(entry);
            gameSession.MarkMailAsRead(entry);
        }

        public void ResetPresentationForNewDay()
        {
            KillDetailTween();
            foreach (MailMessageListItemView row in rows.Values)
            {
                row.SetSelected(false);
            }

            ShowNoSelection();
            activeCategory = MailInboxCategory.General;
            RefreshCategoryPresentation();
        }

        public bool OpenCurrentDirectiveForTutorial()
        {
            if (gameSession == null || gameSession.CurrentDirective == null || mailWindow == null)
            {
                return false;
            }

            SynchronizeInbox();
            SelectCategory(MailInboxCategory.Important);
            foreach (ReceivedMailEntry entry in gameSession.ReceivedMail)
            {
                if (entry != null && entry.SourceDirective == gameSession.CurrentDirective)
                {
                    mailWindow.Open();
                    SelectEntry(entry);
                    return true;
                }
            }

            Debug.LogError("The current Directive has no matching real Mail entry.", this);
            return false;
        }

        private void SelectGeneralCategory()
        {
            SelectCategory(MailInboxCategory.General);
        }

        private void SelectImportantCategory()
        {
            SelectCategory(MailInboxCategory.Important);
        }

        private void SelectCategory(MailInboxCategory category)
        {
            if (activeCategory == category)
            {
                return;
            }

            activeCategory = category;
            if (selectedEntry != null && !BelongsToCategory(selectedEntry, activeCategory))
            {
                ShowNoSelection();
            }

            RefreshCategoryPresentation();
        }

        private void RefreshCategoryPresentation()
        {
            if (generalSelectedVisual != null)
            {
                generalSelectedVisual.SetActive(activeCategory == MailInboxCategory.General);
            }

            if (importantSelectedVisual != null)
            {
                importantSelectedVisual.SetActive(activeCategory == MailInboxCategory.Important);
            }
            foreach (KeyValuePair<ReceivedMailEntry, MailMessageListItemView> pair in rows)
            {
                pair.Value.gameObject.SetActive(BelongsToCategory(pair.Key, activeCategory));
                pair.Value.SetSelected(pair.Key == selectedEntry);
            }
        }

        private static bool BelongsToCategory(
            ReceivedMailEntry entry,
            MailInboxCategory category)
        {
            bool directive = entry != null && entry.Message != null &&
                entry.Message.MessageType == ProjectTruth.Data.MailMessageType.Directive;
            return category == MailInboxCategory.Important ? directive : !directive;
        }

        private void ShowNoSelection()
        {
            KillDetailTween();
            selectedEntry = null;
            senderText.text = string.Empty;
            subjectText.text = string.Empty;
            SetOptionalText(openingText, string.Empty);
            bodyText.text = string.Empty;
            SetOptionalText(closingText, string.Empty);
            SetOptionalText(footerText, string.Empty);
            if (footerRoot != null)
            {
                footerRoot.SetActive(false);
            }
            emptyState.SetActive(true);
            detailContent.SetActive(false);
        }

        private void RefreshNotificationBadges()
        {
            int generalUnread = 0;
            int importantUnread = 0;
            if (gameSession != null)
            {
                foreach (ReceivedMailEntry entry in gameSession.ReceivedMail)
                {
                    if (entry == null || entry.Message == null || entry.IsRead)
                        continue;
                    if (BelongsToCategory(entry, MailInboxCategory.Important))
                        importantUnread++;
                    else
                        generalUnread++;
                }
            }

            SetBadge(generalCategoryBadge, generalUnread);
            SetBadge(importantCategoryBadge, importantUnread);
            SetBadge(notificationBadge, generalUnread + importantUnread);
        }

        private static void SetBadge(NotificationBadge badge, int count)
        {
            if (badge == null)
                return;
            badge.SetCount(count);
            if (count > 0) badge.Show(); else badge.Hide();
        }

        private void PlayDetailFade()
        {
            KillDetailTween();
            detailCanvasGroup.alpha = 0f;
            detailTween = detailCanvasGroup
                .DOFade(1f, detailFadeDuration)
                .SetEase(detailFadeEase)
                .OnComplete(() => detailTween = null);
        }

        private void KillDetailTween()
        {
            detailTween?.Kill();
            detailTween = null;
        }

        private void OnValidate()
        {
            detailFadeDuration = Mathf.Max(0f, detailFadeDuration);
        }

        private static void SetOptionalText(TMP_Text target, string value)
        {
            if (target == null)
            {
                return;
            }

            bool hasValue = !string.IsNullOrWhiteSpace(value);
            target.gameObject.SetActive(hasValue);
            target.text = hasValue ? value.Trim() : string.Empty;
        }

        private string BuildDisplayedBody(ReceivedMailEntry entry)
        {
            string authoredBody = entry?.Message == null ? string.Empty : entry.Message.Body;
            DirectiveDefinition directive = entry?.SourceDirective;
            if (
                directive == null ||
                gameSession == null ||
                !gameSession.IsDocumentWorkActiveForDay(entry.ReceivedDayIndex) ||
                directive.LanguageRules.Count == 0)
            {
                return authoredBody;
            }

            List<string> instructions = new List<string>();
            foreach (LanguageRuleDefinition rule in directive.LanguageRules)
            {
                if (rule != null && !string.IsNullOrWhiteSpace(rule.DirectiveInstructionText))
                    instructions.Add($"• {rule.DirectiveInstructionText.Trim()}");
            }
            if (instructions.Count == 0)
                return authoredBody;

            return
                authoredBody.TrimEnd() +
                "\n\n" + LocalizedContent.Get(
                    "UI", "ui.mail.language_restrictions", "LANGUAGE RESTRICTIONS") + "\n\n" +
                string.Join("\n", instructions) +
                "\n\n" + LocalizedContent.Get(
                    "UI", "ui.mail.compliance_required",
                    "Compliance with current Ministry editorial policy is mandatory.");
        }

        private void RefreshLocalizedPresentation()
        {
            foreach (MailMessageListItemView row in rows.Values)
                row?.RefreshLocalizedText();
            if (selectedEntry != null)
            {
                senderText.text = selectedEntry.Message.Sender;
                subjectText.text = selectedEntry.Message.Subject;
                SetOptionalText(openingText, selectedEntry.Message.OpeningText);
                bodyText.text = BuildDisplayedBody(selectedEntry);
                SetOptionalText(closingText, selectedEntry.Message.ClosingText);
                SetOptionalText(footerText, selectedEntry.Message.FooterText);
            }
        }
    }
}
