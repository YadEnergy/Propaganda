using UnityEngine;

namespace ProjectTruth.UI
{
    public enum ContextCursorType
    {
        Default,
        Pencil,
        Redaction,
        Revert
    }

    [DisallowMultipleComponent]
    public sealed class CursorController : MonoBehaviour
    {
        [Header("Default Cursor")]
        [SerializeField] private Texture2D defaultCursor;
        [SerializeField] private Vector2 defaultHotspot;

        [Header("Document Tool Cursors")]
        [SerializeField] private Texture2D pencilCursor;
        [SerializeField] private Vector2 pencilHotspot;
        [SerializeField] private Texture2D redactionCursor;
        [SerializeField] private Vector2 redactionHotspot;
        [SerializeField] private Texture2D revertCursor;
        [SerializeField] private Vector2 revertHotspot;

        [SerializeField] private CursorMode cursorMode = CursorMode.Auto;
        private ContextCursorType currentType;

        public ContextCursorType CurrentType => currentType;

        public void Apply(ContextCursorType cursorType)
        {
            currentType = cursorType;
            switch (cursorType)
            {
                case ContextCursorType.Pencil:
                    ApplyOrDefault(pencilCursor, pencilHotspot);
                    break;
                case ContextCursorType.Redaction:
                    ApplyOrDefault(redactionCursor, redactionHotspot);
                    break;
                case ContextCursorType.Revert:
                    ApplyOrDefault(revertCursor, revertHotspot);
                    break;
                default:
                    RestoreDefault();
                    break;
            }
        }

        public void RestoreDefault()
        {
            currentType = ContextCursorType.Default;
            Cursor.SetCursor(defaultCursor, defaultCursor == null ? Vector2.zero : defaultHotspot, cursorMode);
        }

        private void ApplyOrDefault(Texture2D texture, Vector2 hotspot)
        {
            if (texture == null)
            {
                RestoreDefault();
                return;
            }

            Cursor.SetCursor(texture, hotspot, cursorMode);
        }

        private void OnDisable()
        {
            RestoreDefault();
        }
    }
}
