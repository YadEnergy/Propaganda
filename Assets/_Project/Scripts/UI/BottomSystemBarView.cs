using System;
using System.Globalization;
using ProjectTruth.Core;
using ProjectTruth.Data;
using ProjectTruth.Localization;
using TMPro;
using UnityEngine;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class BottomSystemBarView : MonoBehaviour
    {
        [SerializeField] private GameSession gameSession;
        [SerializeField] private EndDayButtonView endDayButton;
        [SerializeField] private TMP_Text dateText;
        [SerializeField] private string dateFormat = "dd/MM/yyyy";
        [SerializeField] private string unavailableDateText = "--/--/----";

        private bool hasAvailabilityState;
        private bool lastAvailability;

        private void OnEnable()
        {
            if (gameSession == null)
            {
                return;
            }

            gameSession.CanEndDayChanged += HandleCanEndDayChanged;
            gameSession.DayChanged += HandleDayChanged;
            gameSession.SessionReset += Synchronize;
            LocalizedContent.LocaleChanged += RefreshDate;
            Synchronize();
        }

        private void Start()
        {
            Synchronize();
        }

        private void OnDisable()
        {
            if (gameSession == null)
            {
                return;
            }

            gameSession.CanEndDayChanged -= HandleCanEndDayChanged;
            gameSession.DayChanged -= HandleDayChanged;
            gameSession.SessionReset -= Synchronize;
            LocalizedContent.LocaleChanged -= RefreshDate;
        }

        public void BindEndDayRequest(Action request)
        {
            endDayButton.Bind(request);
        }

        public void SetTransitioning(bool transitioning)
        {
            endDayButton.SetInteractionBlocked(transitioning);
        }

        private void HandleCanEndDayChanged(bool canEndDay)
        {
            bool emphasize = hasAvailabilityState && !lastAvailability && canEndDay;
            lastAvailability = canEndDay;
            hasAvailabilityState = true;
            endDayButton.SetAvailable(canEndDay, emphasize);
        }

        private void HandleDayChanged(DayDefinition day, int dayIndex)
        {
            RefreshDate();
        }

        private void Synchronize()
        {
            bool canEndDay = gameSession != null && gameSession.CanEndDay;
            lastAvailability = canEndDay;
            hasAvailabilityState = true;
            endDayButton.SetAvailable(canEndDay, false);
            RefreshDate();
        }

        private void RefreshDate()
        {
            if (
                gameSession == null ||
                gameSession.Campaign == null ||
                gameSession.CurrentDayIndex < 0)
            {
                dateText.text = unavailableDateText;
                return;
            }

            DateTime currentDate = gameSession.Campaign
                .GetStartDateOrFallback()
                .AddDays(gameSession.CurrentDayIndex);
            dateText.text = LocalizedContent.Get(
                "UI",
                "ui.date.desktop",
                $"{{0:{dateFormat}}}",
                currentDate);
        }
    }
}
