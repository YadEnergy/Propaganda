using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectTruth.Applications.Documents
{
    [DisallowMultipleComponent]
    public sealed class DocumentCursorRegion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private Action<bool> pointerPresenceChanged;

        public void Bind(Action<bool> callback)
        {
            pointerPresenceChanged = callback;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            pointerPresenceChanged?.Invoke(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerPresenceChanged?.Invoke(false);
        }

        private void OnDisable()
        {
            pointerPresenceChanged?.Invoke(false);
        }

        private void OnDestroy()
        {
            pointerPresenceChanged = null;
        }
    }
}
