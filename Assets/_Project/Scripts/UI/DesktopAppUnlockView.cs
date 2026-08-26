using ProjectTruth.Core;
using ProjectTruth.Data;
using UnityEngine;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class DesktopAppUnlockView : MonoBehaviour
    {
        [SerializeField] private GameSession gameSession;
        [SerializeField] private CanvasGroup iconCanvasGroup;
        [SerializeField] private DesktopAppIcon desktopIcon;

        private void OnEnable()
        {
            if (gameSession != null)
            {
                gameSession.DayChanged += HandleDayChanged;
                gameSession.CurrentDocumentsChanged += Refresh;
            }
        }

        private void Start()
        {
            Refresh();
        }

        private void OnDisable()
        {
            if (gameSession != null)
            {
                gameSession.DayChanged -= HandleDayChanged;
                gameSession.CurrentDocumentsChanged -= Refresh;
            }
        }

        private void HandleDayChanged(DayDefinition day, int dayIndex)
        {
            Refresh();
        }

        private void Refresh()
        {
            bool available = gameSession != null && gameSession.DocumentsWorkUnlocked;
            if (iconCanvasGroup != null)
            {
                iconCanvasGroup.alpha = available ? 1f : 0f;
                iconCanvasGroup.interactable = available;
                iconCanvasGroup.blocksRaycasts = available;
            }
            if (!available && desktopIcon?.TargetWindow != null && desktopIcon.TargetWindow.IsOpen)
                desktopIcon.TargetWindow.ForceCloseAndReset();
        }
    }
}
