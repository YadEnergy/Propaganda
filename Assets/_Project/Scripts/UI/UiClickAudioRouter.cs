using ProjectTruth.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class UiClickAudioRouter : MonoBehaviour
    {
        [SerializeField] private CursorController cursorController;

        private void LateUpdate()
        {
            if (Mouse.current == null || !Mouse.current.leftButton.wasReleasedThisFrame) return;
            if (GameAudioManager.SpecificInteractionFrame == Time.frameCount) return;
            if (cursorController != null && cursorController.CurrentType != ContextCursorType.Default) return;
            GameAudioManager.Instance?.PlayGenericClick();
        }
    }
}
