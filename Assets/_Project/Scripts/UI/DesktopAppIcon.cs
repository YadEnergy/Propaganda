using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class DesktopAppIcon : MonoBehaviour
    {
        [Header("Authored Visual References")]
        [SerializeField] private Button button;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text label;
        [SerializeField] private RectTransform notificationAnchor;
        [SerializeField] private NotificationBadge notificationBadge;

        [Header("Application Binding")]
        [SerializeField] private AppWindow targetWindow;

        public Image IconImage => iconImage;
        public TMP_Text Label => label;
        public RectTransform NotificationAnchor => notificationAnchor;
        public NotificationBadge NotificationBadge => notificationBadge;
        public AppWindow TargetWindow => targetWindow;
        public RectTransform RectTransform => transform as RectTransform;

        private void Awake()
        {
            button.onClick.AddListener(OpenApplication);
        }

        private void OnDestroy()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(OpenApplication);
            }
        }

        public void OpenApplication()
        {
            if (targetWindow == null)
            {
                Debug.LogWarning($"Desktop icon '{name}' has no application window assigned.", this);
                return;
            }

            targetWindow.Open();
        }
    }
}
