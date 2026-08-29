using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ProjectTruth.Localization;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class SettingsController : MonoBehaviour
    {
        [SerializeField] private UserSettingsService settings;
        [SerializeField] private GameObject modalBlocker;
        [SerializeField] private AppWindow settingsWindow;
        [SerializeField] private Slider soundSlider;
        [SerializeField] private TMP_Text soundPercentText;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private TMP_Text musicPercentText;
        [SerializeField] private Button englishButton;
        [SerializeField] private Button russianButton;
        [SerializeField] private Button ukrainianButton;
        [SerializeField] private Image englishVisual;
        [SerializeField] private Image russianVisual;
        [SerializeField] private Image ukrainianVisual;
        [SerializeField] private Color languageSelectedColor = new Color32(105, 143, 124, 255);
        [SerializeField] private Color languageNormalColor = new Color32(154, 159, 151, 255);
        [SerializeField] private Button returnToMenuButton;
        [SerializeField] private Button exitGameButton;
        [SerializeField] private ConfirmationPopupView confirmationPopup;
        [SerializeField, TextArea] private string progressWarning =
            "Your current progress will be lost.\nYou will have to start the campaign again.\n\nAre you sure?";
        [SerializeField, TextArea] private string quitWarning =
            "Your current progress will be lost.\n\nAre you sure you want to exit?";

        public event Action ReturnToMainMenuConfirmed;
        public event Action ExitGameConfirmed;
        public bool IsOpen => modalBlocker != null && modalBlocker.activeSelf;
        public bool IsConfirmationOpen => confirmationPopup != null && confirmationPopup.gameObject.activeSelf;

        private void Awake()
        {
            soundSlider.wholeNumbers = true; soundSlider.minValue = 0f; soundSlider.maxValue = 5f;
            musicSlider.wholeNumbers = true; musicSlider.minValue = 0f; musicSlider.maxValue = 5f;
            soundSlider.onValueChanged.AddListener(value => { settings.SetSoundVolumeStep(Mathf.RoundToInt(value)); Refresh(); });
            musicSlider.onValueChanged.AddListener(value => { settings.SetMusicVolumeStep(Mathf.RoundToInt(value)); Refresh(); });
            englishButton.onClick.AddListener(() => SelectLanguage(UserLanguage.English));
            russianButton.onClick.AddListener(() => SelectLanguage(UserLanguage.Russian));
            ukrainianButton.onClick.AddListener(() => SelectLanguage(UserLanguage.Ukrainian));
            returnToMenuButton.onClick.AddListener(RequestReturnToMenu);
            exitGameButton.onClick.AddListener(RequestExitGame);
            settingsWindow.Closed += HandleClosed;
            modalBlocker.SetActive(false);
            Refresh();
        }

        private void OnDestroy()
        {
            soundSlider?.onValueChanged.RemoveAllListeners();
            musicSlider?.onValueChanged.RemoveAllListeners();
            englishButton?.onClick.RemoveAllListeners();
            russianButton?.onClick.RemoveAllListeners();
            ukrainianButton?.onClick.RemoveAllListeners();
            returnToMenuButton?.onClick.RemoveListener(RequestReturnToMenu);
            exitGameButton?.onClick.RemoveListener(RequestExitGame);
            if (settingsWindow != null) settingsWindow.Closed -= HandleClosed;
        }

        public void Open(bool fromMainMenu)
        {
            transform.SetAsLastSibling();
            modalBlocker.SetActive(true);
            returnToMenuButton.gameObject.SetActive(!fromMainMenu);
            Refresh();
            settingsWindow.Open();
        }

        public void Close()
        {
            if (IsConfirmationOpen) { confirmationPopup.Cancel(); return; }
            settingsWindow.Close();
        }

        public void HandleEscape()
        {
            if (IsConfirmationOpen) confirmationPopup.Cancel();
            else if (IsOpen) Close();
        }

        public void CloseImmediateForTransition()
        {
            if (IsConfirmationOpen) confirmationPopup.Cancel();
            settingsWindow.ForceCloseAndReset();
            modalBlocker.SetActive(false);
        }

        private void RequestReturnToMenu() =>
            confirmationPopup.Show(
                LocalizedContent.GetByEnglish(progressWarning),
                () => ReturnToMainMenuConfirmed?.Invoke());
        private void RequestExitGame() =>
            confirmationPopup.Show(
                LocalizedContent.GetByEnglish(quitWarning),
                () => ExitGameConfirmed?.Invoke());
        private void SelectLanguage(UserLanguage value) { settings.SetLanguage(value); Refresh(); }
        private void HandleClosed() => modalBlocker.SetActive(false);

        private void Refresh()
        {
            soundSlider.SetValueWithoutNotify(settings.SoundVolumeStep);
            musicSlider.SetValueWithoutNotify(settings.MusicVolumeStep);
            soundPercentText.text = LocalizedContent.Get(
                "UI", "ui.value.percent", "{0}%", settings.SoundVolumeStep * 20);
            musicPercentText.text = LocalizedContent.Get(
                "UI", "ui.value.percent", "{0}%", settings.MusicVolumeStep * 20);
            englishVisual.color = settings.Language == UserLanguage.English ? languageSelectedColor : languageNormalColor;
            russianVisual.color = settings.Language == UserLanguage.Russian ? languageSelectedColor : languageNormalColor;
            ukrainianVisual.color = settings.Language == UserLanguage.Ukrainian ? languageSelectedColor : languageNormalColor;
        }
    }
}
