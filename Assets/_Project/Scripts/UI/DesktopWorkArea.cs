using UnityEngine;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class DesktopWorkArea : MonoBehaviour
    {
        [Header("Authored References")]
        [SerializeField] private RectTransform workArea;
        [SerializeField] private AppWindowDragHandle[] windowDragHandles;

        private bool started;

        private void Awake()
        {
            if (workArea == null)
            {
                workArea = transform as RectTransform;
            }

            if (windowDragHandles == null || windowDragHandles.Length == 0)
            {
                windowDragHandles = GetComponentsInChildren<AppWindowDragHandle>(true);
            }
        }

        private void Start()
        {
            started = true;
            RevalidateOpenWindows();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (Application.isPlaying && started)
            {
                RevalidateOpenWindows();
            }
        }

        public void RevalidateOpenWindows()
        {
            if (windowDragHandles == null)
            {
                return;
            }

            foreach (AppWindowDragHandle dragHandle in windowDragHandles)
            {
                if (dragHandle != null && dragHandle.WindowIsOpen)
                {
                    dragHandle.RevalidateWindowPosition();
                }
            }
        }
    }
}
