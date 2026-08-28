using DG.Tweening;
using ProjectTruth.Core;
using ProjectTruth.Data;
using UnityEngine;

namespace ProjectTruth.UI
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class GameAudioManager : MonoBehaviour
    {
        private enum MusicMode { None, MainMenu, Workday, Failure, Victory }

        public static GameAudioManager Instance { get; private set; }
        public static int SpecificInteractionFrame { get; private set; } = -1;

        [Header("Services")]
        [SerializeField] private GameSession gameSession;
        [SerializeField] private UserSettingsService settings;
        [SerializeField] private DayTransitionView dayTransition;

        [Header("Authored Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource ambientSource;

        [Header("Music")]
        [SerializeField] private AudioClip mainMenuMusic;
        [SerializeField] private AudioClip workdayTrackA;
        [SerializeField] private AudioClip workdayTrackB;
        [SerializeField] private AudioClip failureMusic;
        [SerializeField] private AudioClip victoryMusic;

        [Header("Ambient")]
        [SerializeField] private AudioClip gameplayAmbientLoop;

        [Header("SFX")]
        [SerializeField] private AudioClip genericClickSfx;
        [SerializeField] private AudioClip mailNotificationSfx;
        [SerializeField] private AudioClip notebookNotificationSfx;
        [SerializeField] private AudioClip browserSubmitSfx;
        [SerializeField] private AudioClip documentPrintSfx;
        [SerializeField] private AudioClip pencilUseSfx;
        [SerializeField] private AudioClip redactionUseSfx;
        [SerializeField] private AudioClip revertUseSfx;
        [SerializeField] private AudioClip browserIncompleteErrorSfx;
        [SerializeField] private AudioClip applicationOpenSfx;
        [SerializeField] private AudioClip computerShutdownSfx;
        [SerializeField] private AudioClip newDaySfx;
        [SerializeField] private AudioClip newspaperAppearSfx;

        [Header("Fades")]
        [SerializeField, Min(0f)] private float musicFadeInDuration = 0.8f;
        [SerializeField, Min(0f)] private float musicFadeOutDuration = 0.65f;
        [SerializeField, Min(0f)] private float ambientFadeDuration = 0.5f;
        [SerializeField, Min(0f)] private float settingsVolumeFadeDuration = 0.12f;

        private Tween musicTween;
        private Tween ambientTween;
        private MusicMode musicMode;
        private bool campaignAudioActive;
        private int nextWorkdayTrack;
        private int lastNotebookNotificationFrame = -1;
        private int pendingDayIndex = -1;
        private int lastPresentedDayIndex = -1;
        private bool suppressDayStartNotifications;

        private float MusicVolume => settings == null ? 1f : settings.MusicVolume;
        private float SoundVolume => settings == null ? 1f : settings.SoundVolume;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("Only one GameAudioManager may exist.", this);
                enabled = false;
                return;
            }
            Instance = this;
            ConfigureSource(musicSource, true);
            ConfigureSource(ambientSource, true);
            ConfigureSource(sfxSource, false);
            ApplyVolumes(false);
        }

        private void OnEnable()
        {
            if (settings != null) settings.SettingsChanged += HandleSettingsChanged;
            if (dayTransition != null) dayTransition.DayPresentationStarted += HandleDayPresentationStarted;
            if (gameSession != null)
            {
                gameSession.MailReceived += HandleMailReceived;
                gameSession.DayChanged += HandleDayChanged;
                gameSession.GameOver += HandleGameOver;
                gameSession.CampaignCompleted += HandleCampaignCompleted;
            }
        }

        private void OnDisable()
        {
            if (settings != null) settings.SettingsChanged -= HandleSettingsChanged;
            if (dayTransition != null) dayTransition.DayPresentationStarted -= HandleDayPresentationStarted;
            if (gameSession != null)
            {
                gameSession.MailReceived -= HandleMailReceived;
                gameSession.DayChanged -= HandleDayChanged;
                gameSession.GameOver -= HandleGameOver;
                gameSession.CampaignCompleted -= HandleCampaignCompleted;
            }
            musicTween?.Kill();
            ambientTween?.Kill();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (musicMode == MusicMode.Workday && campaignAudioActive &&
                musicSource != null && !musicSource.isPlaying && musicTween == null)
                PlayNextWorkdayTrack();
        }

        public void PlayMainMenuMusic()
        {
            campaignAudioActive = false;
            StopAmbient(true);
            PlayMusic(mainMenuMusic, MusicMode.MainMenu, true, musicFadeInDuration);
        }

        public void BeginCampaign()
        {
            campaignAudioActive = true;
            pendingDayIndex = -1;
            lastPresentedDayIndex = -1;
            suppressDayStartNotifications = true;
            StartAmbient();
        }

        public void PrepareCampaignStart()
        {
            FadeOutMusic();
        }

        public void EndWorkday()
        {
            PlaySpecific(computerShutdownSfx);
            FadeOutMusic();
        }

        public void ReturnToMainMenuAudio()
        {
            campaignAudioActive = false;
            suppressDayStartNotifications = false;
            StopAmbient(true);
            FadeOutMusic();
        }

        public void StopAllForQuit()
        {
            campaignAudioActive = false;
            suppressDayStartNotifications = false;
            StopAmbient(true);
            FadeOutMusic();
        }

        public void PlayGenericClick() => PlayOneShot(genericClickSfx);
        public void PlayNotebookNotification()
        {
            if (suppressDayStartNotifications) return;
            if (lastNotebookNotificationFrame == Time.frameCount) return;
            lastNotebookNotificationFrame = Time.frameCount;
            PlayOneShot(notebookNotificationSfx);
        }
        public void PlayBrowserSubmit() => PlaySpecific(browserSubmitSfx);
        public void PlayBrowserIncompleteError() => PlaySpecific(browserIncompleteErrorSfx);
        public void PlayDocumentPrint() => PlaySpecific(documentPrintSfx);
        public void PlayPencilUse() => PlaySpecific(pencilUseSfx);
        public void PlayRedactionUse() => PlaySpecific(redactionUseSfx);
        public void PlayRevertUse() => PlaySpecific(revertUseSfx);
        public void PlayApplicationOpen() => PlaySpecific(applicationOpenSfx);
        public void PlayNewspaperAppear() => PlaySpecific(newspaperAppearSfx);

        public static void MarkSpecificInteraction()
        {
            SpecificInteractionFrame = Time.frameCount;
        }

        private void HandleDayChanged(DayDefinition day, int dayIndex)
        {
            if (!campaignAudioActive) return;
            pendingDayIndex = dayIndex;
            suppressDayStartNotifications = true;
        }

        private void HandleDayPresentationStarted()
        {
            suppressDayStartNotifications = false;
            if (!campaignAudioActive || gameSession == null || gameSession.IsCampaignComplete)
                return;

            int dayIndex = pendingDayIndex >= 0 ? pendingDayIndex : gameSession.CurrentDayIndex;
            if (dayIndex < 0 || dayIndex == lastPresentedDayIndex) return;
            lastPresentedDayIndex = dayIndex;
            pendingDayIndex = -1;

            // The day title is the hand-off point between shutdown and startup audio.
            // Stop any remaining one-shot so those two authored cues can never overlap.
            if (sfxSource != null) sfxSource.Stop();
            PlayOneShot(newDaySfx);
            nextWorkdayTrack = Random.Range(0, 2);
            musicMode = MusicMode.Workday;
            PlayNextWorkdayTrack();
        }

        private void HandleMailReceived(ReceivedMailEntry entry)
        {
            if (campaignAudioActive && !suppressDayStartNotifications && entry != null)
                PlayOneShot(mailNotificationSfx);
        }

        private void HandleGameOver(GameFailureReason reason)
        {
            campaignAudioActive = false;
            suppressDayStartNotifications = false;
            StopAmbient(true);
            PlayMusic(failureMusic, MusicMode.Failure, true, musicFadeInDuration);
        }

        private void HandleCampaignCompleted()
        {
            campaignAudioActive = false;
            suppressDayStartNotifications = false;
            StopAmbient(true);
            PlayMusic(victoryMusic, MusicMode.Victory, true, musicFadeInDuration);
        }

        private void PlayNextWorkdayTrack()
        {
            AudioClip clip = nextWorkdayTrack == 0 ? workdayTrackA : workdayTrackB;
            nextWorkdayTrack = 1 - nextWorkdayTrack;
            if (clip == null)
            {
                clip = nextWorkdayTrack == 0 ? workdayTrackA : workdayTrackB;
                nextWorkdayTrack = 1 - nextWorkdayTrack;
            }
            PlayMusic(clip, MusicMode.Workday, false, musicFadeInDuration);
        }

        private void PlayMusic(AudioClip clip, MusicMode mode, bool loop, float fadeDuration)
        {
            musicTween?.Kill();
            musicTween = null;
            musicMode = mode;
            if (musicSource == null || clip == null)
            {
                if (musicSource != null) musicSource.Stop();
                return;
            }
            musicSource.Stop();
            musicSource.clip = clip;
            musicSource.loop = loop;
            musicSource.volume = 0f;
            musicSource.Play();
            musicTween = musicSource.DOFade(MusicVolume, fadeDuration).SetUpdate(true)
                .OnComplete(() => musicTween = null);
        }

        private void FadeOutMusic()
        {
            musicMode = MusicMode.None;
            musicTween?.Kill();
            musicTween = null;
            if (musicSource == null || !musicSource.isPlaying) return;
            musicTween = musicSource.DOFade(0f, musicFadeOutDuration).SetUpdate(true)
                .OnComplete(() => { musicSource.Stop(); musicSource.clip = null; musicTween = null; });
        }

        private void StartAmbient()
        {
            ambientTween?.Kill();
            ambientTween = null;
            if (ambientSource == null || gameplayAmbientLoop == null) return;
            ambientSource.clip = gameplayAmbientLoop;
            ambientSource.loop = true;
            ambientSource.volume = 0f;
            ambientSource.Play();
            ambientTween = ambientSource.DOFade(SoundVolume, ambientFadeDuration).SetUpdate(true)
                .OnComplete(() => ambientTween = null);
        }

        private void StopAmbient(bool fade)
        {
            ambientTween?.Kill();
            ambientTween = null;
            if (ambientSource == null || !ambientSource.isPlaying) return;
            if (!fade || ambientFadeDuration <= 0f)
            {
                ambientSource.Stop();
                ambientSource.clip = null;
                return;
            }
            ambientTween = ambientSource.DOFade(0f, ambientFadeDuration).SetUpdate(true)
                .OnComplete(() => { ambientSource.Stop(); ambientSource.clip = null; ambientTween = null; });
        }

        private void PlaySpecific(AudioClip clip)
        {
            MarkSpecificInteraction();
            PlayOneShot(clip);
        }

        private void PlayOneShot(AudioClip clip)
        {
            if (sfxSource != null && clip != null) sfxSource.PlayOneShot(clip, SoundVolume);
        }

        private void HandleSettingsChanged() => ApplyVolumes(true);

        private void ApplyVolumes(bool smooth)
        {
            if (musicSource != null && musicSource.isPlaying)
            {
                musicTween?.Kill();
                musicTween = smooth
                    ? musicSource.DOFade(MusicVolume, settingsVolumeFadeDuration).SetUpdate(true)
                        .OnComplete(() => musicTween = null)
                    : null;
                if (!smooth) musicSource.volume = MusicVolume;
            }
            if (ambientSource != null && ambientSource.isPlaying)
            {
                ambientTween?.Kill();
                ambientTween = smooth
                    ? ambientSource.DOFade(SoundVolume, settingsVolumeFadeDuration).SetUpdate(true)
                        .OnComplete(() => ambientTween = null)
                    : null;
                if (!smooth) ambientSource.volume = SoundVolume;
            }
        }

        private static void ConfigureSource(AudioSource source, bool loop)
        {
            if (source == null) return;
            source.playOnAwake = false;
            source.loop = loop;
        }
    }
}
