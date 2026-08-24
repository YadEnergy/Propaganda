using System;
using ProjectTruth.Data;
using UnityEngine;

namespace ProjectTruth.Gameplay
{
    [Serializable]
    public sealed class PublishedPost
    {
        [SerializeField] private string headline;
        [SerializeField, TextArea(3, 10)] private string body;
        [SerializeField] private int dayIndex;
        [SerializeField] private int publicationOrder;
        [SerializeField] private DayDefinition day;
        [SerializeField] private ReportData sourceReport;

        public string Headline => headline;
        public string Body => body;
        public int DayIndex => dayIndex;
        public int PublicationOrder => publicationOrder;
        public DayDefinition Day => day;
        public ReportData SourceReport => sourceReport;

        public PublishedPost(
            string headline,
            string body,
            int dayIndex,
            int publicationOrder,
            DayDefinition day,
            ReportData sourceReport)
        {
            this.headline = headline;
            this.body = body;
            this.dayIndex = dayIndex;
            this.publicationOrder = publicationOrder;
            this.day = day;
            this.sourceReport = sourceReport;
        }
    }
}
