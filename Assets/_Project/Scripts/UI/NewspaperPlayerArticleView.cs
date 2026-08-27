using System.Text;
using ProjectTruth.Core;
using ProjectTruth.Data;
using TMPro;
using UnityEngine;

namespace ProjectTruth.UI
{
    public sealed class NewspaperPlayerArticleView : MonoBehaviour
    {
        [SerializeField] private TMP_Text articleLabelText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text trustResultText;
        [SerializeField] private TMP_Text loyaltyResultText;
        [SerializeField] private TMP_Text directiveResultText;
        [SerializeField] private Color compliedColor = new Color32(62, 93, 67, 255);
        [SerializeField] private Color violatedColor = new Color32(108, 45, 35, 255);

        public void Bind(PrintedDocumentResult result, int displayIndex)
        {
            articleLabelText.text = $"PLAYER ARTICLE {displayIndex + 1}";
            titleText.text = result == null || string.IsNullOrWhiteSpace(result.FrozenTitle)
                ? "UNTITLED"
                : result.FrozenTitle;
            bodyText.text = BuildFrozenBody(result);
            trustResultText.text = $"PUBLIC TRUST: {FormatDelta(result?.TrustDelta ?? 0)}";
            loyaltyResultText.text = $"MINISTRY LOYALTY: {FormatDelta(result?.LoyaltyDelta ?? 0)}";
            bool violated = result != null && result.ViolatedDirective;
            if (directiveResultText != null)
            {
                directiveResultText.text = violated
                    ? "DIRECTIVE: VIOLATED"
                    : "DIRECTIVE: COMPLIED";
                directiveResultText.color = violated ? violatedColor : compliedColor;
            }
        }

        private static string BuildFrozenBody(PrintedDocumentResult result)
        {
            if (result == null) return string.Empty;
            StringBuilder body = new StringBuilder();
            for (int index = 0; index < result.SegmentCount; index++)
            {
                string frozenText = Escape(result.GetRenderedSegmentText(index));
                switch (result.GetSegmentState(index))
                {
                    case DocumentSegmentEditState.Replaced:
                        if (result.IsMissedRequiredSegment(index))
                            body.Append("<color=#9A3028>").Append(frozenText).Append("</color>");
                        else
                            body.Append(frozenText);
                        break;
                    case DocumentSegmentEditState.Redacted:
                        body.Append("<mark=#17120FFF><color=#17120FFF>")
                            .Append(frozenText)
                            .Append("</color></mark>");
                        break;
                    default:
                        if (result.IsMissedRequiredSegment(index))
                            body.Append("<color=#9A3028>").Append(frozenText).Append("</color>");
                        else
                            body.Append(frozenText);
                        break;
                }
            }
            return body.ToString();
        }

        private static string Escape(string value)
        {
            return (value ?? string.Empty)
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;");
        }

        private static string FormatDelta(int value)
        {
            return value > 0 ? $"+{value}%" : $"{value}%";
        }
    }
}
