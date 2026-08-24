using System;
using System.Collections.Generic;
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
        [SerializeField] private int likesCount;
        [SerializeField] private int commentsCount;
        [SerializeField] private int sharesCount;
        [SerializeField] private List<string> consequences = new List<string>();

        public string Headline => headline;
        public string Body => body;
        public int DayIndex => dayIndex;
        public int PublicationOrder => publicationOrder;
        public DayDefinition Day => day;
        public ReportData SourceReport => sourceReport;
        public int LikesCount => likesCount;
        public int CommentsCount => commentsCount;
        public int SharesCount => sharesCount;
        public IReadOnlyList<string> Consequences => consequences;

        public PublishedPost(
            string headline,
            string body,
            int dayIndex,
            int publicationOrder,
            DayDefinition day,
            ReportData sourceReport,
            int publicTrustDelta,
            int ministryLoyaltyDelta,
            IEnumerable<TriggeredConditionConsequence> triggeredConsequences)
        {
            this.headline = headline;
            this.body = body;
            this.dayIndex = dayIndex;
            this.publicationOrder = publicationOrder;
            this.day = day;
            this.sourceReport = sourceReport;
            if (triggeredConsequences != null)
            {
                foreach (TriggeredConditionConsequence consequence in triggeredConsequences)
                {
                    if (consequence != null && !string.IsNullOrWhiteSpace(consequence.ConsequenceText))
                    {
                        consequences.Add(consequence.ConsequenceText);
                    }
                }
            }

            GenerateReactionCounts(publicTrustDelta, ministryLoyaltyDelta);
        }

        private void GenerateReactionCounts(int publicTrustDelta, int ministryLoyaltyDelta)
        {
            int seed = 17;
            unchecked
            {
                seed = seed * 31 + dayIndex;
                seed = seed * 31 + publicationOrder;
                seed = seed * 31 + publicTrustDelta;
                seed = seed * 31 + ministryLoyaltyDelta;
                foreach (char character in headline ?? string.Empty)
                {
                    seed = seed * 31 + character;
                }
            }

            System.Random random = new System.Random(seed);
            int positiveTrust = (int)Math.Min(20L, Math.Max(0L, (long)publicTrustDelta));
            int negativeTrust = (int)Math.Min(20L, Math.Max(0L, -(long)publicTrustDelta));
            int totalReaction = (int)Math.Min(
                30L,
                Math.Abs((long)publicTrustDelta) + Math.Abs((long)ministryLoyaltyDelta));

            likesCount = Math.Max(0, 180 + random.Next(40, 181) + positiveTrust * 24);
            commentsCount = Math.Max(0, 24 + random.Next(10, 91) + negativeTrust * 18);
            sharesCount = Math.Max(0, 35 + random.Next(15, 121) + totalReaction * 11);
        }
    }
}
