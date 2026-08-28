using System.Collections.Generic;
using ProjectTruth.Applications.Browser;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class UiClickAudioRouter : MonoBehaviour
    {
        [SerializeField] private CursorController cursorController;
        private readonly List<RaycastResult> raycastResults = new List<RaycastResult>(8);
        private PointerEventData pointerEventData;
        private EventSystem pointerEventSystem;

        private void Update()
        {
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
            if (GameAudioManager.SpecificInteractionFrame == Time.frameCount) return;
            if (cursorController != null && cursorController.CurrentType != ContextCursorType.Default) return;
            if (HasDedicatedInteractionSound()) return;
            GameAudioManager.Instance?.PlayGenericClick();
        }

        private bool HasDedicatedInteractionSound()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return false;

            if (pointerEventData == null || pointerEventSystem != eventSystem)
            {
                pointerEventData = new PointerEventData(eventSystem);
                pointerEventSystem = eventSystem;
            }
            pointerEventData.Reset();
            pointerEventData.position = Mouse.current.position.ReadValue();
            raycastResults.Clear();
            eventSystem.RaycastAll(pointerEventData, raycastResults);
            if (raycastResults.Count == 0) return false;

            GameObject target = raycastResults[0].gameObject;
            TutorialOverlayView tutorial = target.GetComponentInParent<TutorialOverlayView>();
            if (tutorial != null && tutorial.TargetUsesDedicatedAudio)
                return true;
            if (target.GetComponentInParent<EndDayButtonView>() != null ||
                target.GetComponentInParent<DesktopAppIcon>() != null ||
                target.GetComponentInParent<PublishButtonView>() != null)
                return true;

            // The Documents print action owns a dedicated authored sound but its
            // Button is a private child of DocumentsController.
            Transform current = target.transform;
            while (current != null)
            {
                if (current.name == "PrintButton") return true;
                current = current.parent;
            }
            return false;
        }
    }
}
