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
        [SerializeField, TextArea(8, 24)] private string body;
        [SerializeField, Tooltip("Whether future Mail archive systems should retain this message.")]
        private bool keepInArchive = true;

        public MailMessageType MessageType => messageType;
        public string Sender => sender;
        public string Subject => subject;
        public string Body => body;
        public bool KeepInArchive => keepInArchive;
    }
}
