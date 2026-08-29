using ProjectTruth.Localization;
using UnityEngine;

namespace ProjectTruth.Data
{
    [CreateAssetMenu(fileName = "MailMessage", menuName = "Project Truth/Content/Mail Message")]
    public sealed class MailMessageData : StableIdentifiedScriptableObject
    {
        [Header("Message Metadata")]
        [SerializeField] private MailMessageType messageType;
        [SerializeField] private string sender;
        [SerializeField] private string subject;

        [Header("Message Content")]
        [SerializeField, TextArea(2, 5)] private string openingText;
        [SerializeField, TextArea(8, 24)] private string body;
        [SerializeField, TextArea(2, 5)] private string closingText;
        [SerializeField, TextArea(2, 5)] private string footerText;
        [SerializeField, Tooltip("Whether future Mail archive systems should retain this message.")]
        private bool keepInArchive = true;

        public MailMessageType MessageType => messageType;
        public string Sender => Localized("sender", sender);
        public string Subject => Localized("subject", subject);
        public string OpeningText => Localized("opening", openingText);
        public string Body => Localized("body", body);
        public string ClosingText => Localized("closing", closingText);
        public string FooterText => Localized("footer", footerText);
        public bool KeepInArchive => keepInArchive;

        private string Localized(string slot, string fallback) => LocalizedContent.Get(
            "Mail", $"mail.{StableId}.{slot}", fallback);
    }
}
