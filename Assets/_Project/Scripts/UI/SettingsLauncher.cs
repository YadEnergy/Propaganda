using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class SettingsLauncher : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private SettingsController settings;
        [SerializeField] private bool mainMenuContext;
        private void Awake() => button.onClick.AddListener(Open);
        private void OnDestroy() => button?.onClick.RemoveListener(Open);
        private void Open() => settings.Open(mainMenuContext);
    }
}
