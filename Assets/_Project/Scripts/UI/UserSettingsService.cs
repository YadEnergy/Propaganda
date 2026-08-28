using System;
using UnityEngine;

namespace ProjectTruth.UI
{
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
            language = (UserLanguage)Mathf.Clamp(
                PlayerPrefs.GetInt(LanguageKey, (int)UserLanguage.English),
                (int)UserLanguage.English,
                (int)UserLanguage.Ukrainian);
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
            PersistAndNotify();
        }

        private void PersistAndNotify()
        {
            PlayerPrefs.SetInt(SoundVolumeKey, soundVolumeStep);
            PlayerPrefs.SetInt(MusicVolumeKey, musicVolumeStep);
            PlayerPrefs.SetInt(LanguageKey, (int)language);
            PlayerPrefs.Save();
            SettingsChanged?.Invoke();
        }
    }
}
