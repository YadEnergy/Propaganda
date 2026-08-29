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
        [SerializeField] private List<ChoiceData> publishedChoices = new List<ChoiceData>();
        [SerializeField] private List<ConditionCombinationDefinition> consequenceSources =
            new List<ConditionCombinationDefinition>();

        public string Headline => BuildLocalizedPublication(PublicationOutputRole.Headline, headline);
        public string Body => BuildLocalizedPublication(PublicationOutputRole.Body, body);
        public int DayIndex => dayIndex;
        public int PublicationOrder => publicationOrder;
        public DayDefinition Day => day;
        public ReportData SourceReport => sourceReport;
        public int LikesCount => likesCount;
        public int CommentsCount => commentsCount;
        public int SharesCount => sharesCount;
        public IReadOnlyList<string> Consequences
        {
            get
            {
                if (consequenceSources.Count == 0)
                    return consequences;
                List<string> localized = new List<string>(consequenceSources.Count);
                foreach (ConditionCombinationDefinition source in consequenceSources)
                    if (source != null && !string.IsNullOrWhiteSpace(source.ConsequenceText))
                        localized.Add(source.ConsequenceText);
                return localized;
            }
        }

        public PublishedPost(
            string headline,
            string body,
            IEnumerable<ChoiceData> publishedChoices,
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
            if (publishedChoices != null)
                this.publishedChoices.AddRange(publishedChoices);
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
                        if (consequence.Source != null)
                            consequenceSources.Add(consequence.Source);
                    }
                }
            }

            GenerateReactionCounts(publicTrustDelta, ministryLoyaltyDelta);
        }

        private string BuildLocalizedPublication(PublicationOutputRole role, string fallback)
        {
            if (sourceReport == null || publishedChoices.Count != sourceReport.Sections.Count)
                return fallback;

            List<string> fragments = new List<string>();
            for (int index = 0; index < sourceReport.Sections.Count; index++)
            {
                EditorSectionData section = sourceReport.Sections[index];
                ChoiceData choice = publishedChoices[index];
                if (section == null || choice == null || section.OutputRole != role ||
                    string.IsNullOrWhiteSpace(choice.PublicationText))
                    continue;
                fragments.Add(choice.PublicationText);
            }
            return fragments.Count == 0 ? fallback : string.Join(" ", fragments);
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
