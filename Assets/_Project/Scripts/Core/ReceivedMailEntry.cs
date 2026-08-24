using System;
using ProjectTruth.Data;
using UnityEngine;

namespace ProjectTruth.Core
{
    [Serializable]
    public sealed class ReceivedMailEntry
    {
        [SerializeField] private MailMessageData message;
        [SerializeField] private bool isRead;
        [SerializeField] private int receivedDayIndex;

        public MailMessageData Message => message;
        public bool IsRead => isRead;
        public int ReceivedDayIndex => receivedDayIndex;

        public ReceivedMailEntry(MailMessageData message, int receivedDayIndex)
        {
            this.message = message;
            this.receivedDayIndex = receivedDayIndex;
            isRead = false;
        }

        internal bool MarkAsRead()
        {
            if (isRead)
            {
                return false;
            }

            isRead = true;
            return true;
        }
    }
}
