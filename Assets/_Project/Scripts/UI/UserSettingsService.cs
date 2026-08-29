using System;
using ProjectTruth.Localization;
using UnityEngine;

namespace ProjectTruth.UI
{
    [DefaultExecutionOrder(-10000)]
    [DisallowMultipleComponent]
    public sealed class UserSettingsService : MonoBehaviour
    {
        public const string SoundVolumeKey = "InsideJob.SoundVolumeStep";
        public const string MusicVolumeKey = "InsideJob.MusicVolumeStep";
        public const string LanguageKey = "InsideJob.Language";
        public const int MaximumVolumeStep = 5;

        [SerializeField, Range(0, MaximumVolumeStep)] private int soundVolumeStep = 5;
        [SerializeField, Range(0, MaximumVolumeStep)] private int musicVolumeStep = 5;
        [SerializeField] private UserLanguage language = UserLanguage.English;
        [SerializeField] private LocalizationCatalog localizationCatalog;

        public event Action SettingsChanged;
        public int SoundVolumeStep => soundVolumeStep;
        public int MusicVolumeStep => musicVolumeStep;
        public float SoundVolume => soundVolumeStep / (float)MaximumVolumeStep;
        public float MusicVolume => musicVolumeStep / (float)MaximumVolumeStep;
        public UserLanguage Language => language;

        private void Awake()
        {
            soundVolumeStep = Mathf.Clamp(
                PlayerPrefs.GetInt(SoundVolumeKey, 5), 0, MaximumVolumeStep);
            musicVolumeStep = Mathf.Clamp(
                PlayerPrefs.GetInt(MusicVolumeKey, 5), 0, MaximumVolumeStep);
            string savedLocale = PlayerPrefs.GetString(LanguageKey, LocalizedContent.EnglishCode);
            language = FromLocaleCode(LocalizedContent.NormalizeCode(savedLocale));
            LocalizedContent.Initialize(localizationCatalog, ToLocaleCode(language));
            if (GetComponent<LocalizedStaticTextBinder>() == null)
                gameObject.AddComponent<LocalizedStaticTextBinder>();
        }

        public void SetSoundVolumeStep(int step)
        {
            step = Mathf.Clamp(step, 0, MaximumVolumeStep);
            if (soundVolumeStep == step) return;
            soundVolumeStep = step;
            PersistAndNotify();
        }

        public void SetMusicVolumeStep(int step)
        {
            step = Mathf.Clamp(step, 0, MaximumVolumeStep);
            if (musicVolumeStep == step) return;
            musicVolumeStep = step;
            PersistAndNotify();
        }

        public void SetLanguage(UserLanguage value)
        {
            if (language == value) return;
            language = value;
            LocalizedContent.SelectLocale(ToLocaleCode(language));
            PersistAndNotify();
        }

        private void PersistAndNotify()
        {
            PlayerPrefs.SetInt(SoundVolumeKey, soundVolumeStep);
            PlayerPrefs.SetInt(MusicVolumeKey, musicVolumeStep);
            PlayerPrefs.SetString(LanguageKey, ToLocaleCode(language));
            PlayerPrefs.Save();
            SettingsChanged?.Invoke();
        }

        private static string ToLocaleCode(UserLanguage value)
        {
            return value switch
            {
                UserLanguage.Russian => LocalizedContent.RussianCode,
                UserLanguage.Ukrainian => LocalizedContent.UkrainianCode,
                _ => LocalizedContent.EnglishCode
            };
        }

        private static UserLanguage FromLocaleCode(string code)
        {
            return code switch
            {
                LocalizedContent.RussianCode => UserLanguage.Russian,
                LocalizedContent.UkrainianCode => UserLanguage.Ukrainian,
                _ => UserLanguage.English
            };
        }
    }
}
