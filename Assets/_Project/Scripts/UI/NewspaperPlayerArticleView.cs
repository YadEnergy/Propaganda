using System.Text;
using ProjectTruth.Core;
using ProjectTruth.Data;
using ProjectTruth.Localization;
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
        [SerializeField] private Color violatedColor = new Color32(108, 45, 35, 255);

        private PrintedDocumentResult boundResult;
        private int boundDisplayIndex;

        private void OnEnable()
        {
            LocalizedContent.LocaleChanged += Refresh;
        }

        private void OnDisable()
        {
            LocalizedContent.LocaleChanged -= Refresh;
        }

        public void Bind(PrintedDocumentResult result, int displayIndex)
        {
            boundResult = result;
            boundDisplayIndex = displayIndex;
            Refresh();
        }

        private void Refresh()
        {
            PrintedDocumentResult result = boundResult;
            articleLabelText.text = LocalizedContent.Get(
                "UI", "ui.newspaper.article_label", "PLAYER ARTICLE {0}", boundDisplayIndex + 1);
            titleText.text = result == null || string.IsNullOrWhiteSpace(result.FrozenTitle)
                ? LocalizedContent.Get("UI", "ui.newspaper.untitled", "UNTITLED")
                : result.FrozenTitle;
            bodyText.text = BuildFrozenBody(result);
            trustResultText.text = LocalizedContent.Get(
                "UI", "ui.newspaper.public_trust_result", "PUBLIC TRUST: {0}",
                LocalizedContent.Get(
                    "UI", "ui.value.signed_percent", "{0:+0;-0;0}%",
                    result?.TrustDelta ?? 0));
            loyaltyResultText.text = LocalizedContent.Get(
                "UI", "ui.newspaper.ministry_loyalty_result", "MINISTRY LOYALTY: {0}",
                LocalizedContent.Get(
                    "UI", "ui.value.signed_percent", "{0:+0;-0;0}%",
                    result?.LoyaltyDelta ?? 0));
            bool violated = result != null && result.ViolatedDirective;
            if (directiveResultText != null)
            {
                directiveResultText.gameObject.SetActive(violated);
                directiveResultText.text = violated
                    ? LocalizedContent.Get(
                        "UI", "ui.newspaper.directive_violated", "DIRECTIVE: VIOLATED")
                    : string.Empty;
                directiveResultText.color = violatedColor;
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
                            body.Append("<color=#E00000>").Append(frozenText).Append("</color>");
                        else
                            body.Append(frozenText);
                        break;
                    case DocumentSegmentEditState.Redacted:
                        body.Append("<mark=#000000FF><color=#000000FF>")
                            .Append(frozenText)
                            .Append("</color></mark>");
                        break;
                    default:
                        if (result.IsMissedRequiredSegment(index))
                            body.Append("<color=#E00000>").Append(frozenText).Append("</color>");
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

    }
}
