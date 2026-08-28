using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class AppWindowDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("Authored References")]
        [SerializeField] private AppWindow window;
        [SerializeField] private RectTransform windowTransform;
        [SerializeField] private RectTransform titleBar;
        [SerializeField, Tooltip("Optional explicit drag boundary. Defaults to the window's immediate RectTransform parent.")]
        private RectTransform dragBoundary;

        [Header("Recovery Boundary")]
        [SerializeField, Min(1f)] private float minimumVisibleTitleWidth = 120f;

        private Vector2 dragStartPointerPosition;
        private Vector2 dragStartWindowPosition;
        private bool isDragging;

        public bool WindowIsOpen => window != null && window.IsOpen;

        private void OnEnable()
        {
            if (window == null)
            {
                return;
            }

            window.BroughtToFront += RevalidateWindowPosition;
        }

        private void OnDisable()
        {
            isDragging = false;
            if (window == null)
            {
                return;
            }

            window.BroughtToFront -= RevalidateWindowPosition;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!InitializeReferences())
            {
                return;
            }

            window.BringToFront();
            if (!TryGetPointerPosition(eventData, out dragStartPointerPosition))
            {
                return;
            }

            dragStartWindowPosition = windowTransform.anchoredPosition;
            isDragging = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!isDragging || !TryGetPointerPosition(eventData, out Vector2 pointerPosition))
            {
                return;
            }

            windowTransform.anchoredPosition =
                dragStartWindowPosition + pointerPosition - dragStartPointerPosition;
            ClampToRecoverableArea();
            window.SetRestingPosition(windowTransform.anchoredPosition);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!isDragging)
            {
                return;
            }

            ClampToRecoverableArea();
            window.SetRestingPosition(windowTransform.anchoredPosition);
            isDragging = false;
        }

        public void RevalidateWindowPosition()
        {
            if (!InitializeReferences())
            {
                return;
            }

            ClampToRecoverableArea();
            window.SetRestingPosition(windowTransform.anchoredPosition);
        }

        private bool InitializeReferences()
        {
            if (window == null)
            {
                return false;
            }

            if (windowTransform == null)
            {
                windowTransform = window.WindowTransform;
            }

            if (titleBar == null)
            {
                titleBar = (RectTransform)transform;
            }

            if (dragBoundary == null)
            {
                dragBoundary = windowTransform.parent as RectTransform;
            }

            return windowTransform != null && titleBar != null && dragBoundary != null;
        }

        private bool TryGetPointerPosition(PointerEventData eventData, out Vector2 localPosition)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dragBoundary,
                eventData.position,
                eventData.pressEventCamera,
                out localPosition);
        }

        private void ClampToRecoverableArea()
        {
            Vector3[] titleCorners = new Vector3[4];
            titleBar.GetWorldCorners(titleCorners);

            Vector3[] windowCorners = new Vector3[4];
            windowTransform.GetWorldCorners(windowCorners);

            float titleLeft = dragBoundary.InverseTransformPoint(titleCorners[0]).x;
            float titleBottom = dragBoundary.InverseTransformPoint(titleCorners[0]).y;
            float titleRight = dragBoundary.InverseTransformPoint(titleCorners[2]).x;
            float titleTop = dragBoundary.InverseTransformPoint(titleCorners[2]).y;
            float windowLeft = dragBoundary.InverseTransformPoint(windowCorners[0]).x;
            float windowBottom = dragBoundary.InverseTransformPoint(windowCorners[0]).y;
            float windowRight = dragBoundary.InverseTransformPoint(windowCorners[2]).x;
            float windowTop = dragBoundary.InverseTransformPoint(windowCorners[2]).y;
            Rect boundary = dragBoundary.rect;
            float visibleWidth = Mathf.Min(minimumVisibleTitleWidth, titleRight - titleLeft);
            Vector2 correction = Vector2.zero;

            if (windowRight - windowLeft <= boundary.width)
            {
                if (windowRight > boundary.xMax)
                {
                    correction.x = boundary.xMax - windowRight;
                }
                else if (windowLeft < boundary.xMin)
                {
                    correction.x = boundary.xMin - windowLeft;
                }
            }
            else if (titleRight < boundary.xMin + visibleWidth)
            {
                correction.x = boundary.xMin + visibleWidth - titleRight;
            }
            else if (titleLeft > boundary.xMax - visibleWidth)
            {
                correction.x = boundary.xMax - visibleWidth - titleLeft;
            }

            if (windowTop - windowBottom <= boundary.height)
            {
                if (windowTop > boundary.yMax)
                {
                    correction.y = boundary.yMax - windowTop;
                }
                else if (windowBottom < boundary.yMin)
                {
                    correction.y = boundary.yMin - windowBottom;
                }
            }
            else if (titleTop > boundary.yMax)
            {
                correction.y = boundary.yMax - titleTop;
            }
            else if (titleBottom < boundary.yMin)
            {
                correction.y = boundary.yMin - titleBottom;
            }

            windowTransform.anchoredPosition += correction;
        }

        private void OnValidate()
        {
            minimumVisibleTitleWidth = Mathf.Max(1f, minimumVisibleTitleWidth);
        }
    }
}
