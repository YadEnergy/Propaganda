using ProjectTruth.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectTruth.UI
{
    [DisallowMultipleComponent]
    public sealed class GameShellController : MonoBehaviour
    {
        [SerializeField] private GameSession gameSession;
        [SerializeField] private MainMenuView mainMenu;
        [SerializeField] private SettingsController settings;
        [SerializeField] private DayTransitionView dayTransition;
        [SerializeField] private GameAudioManager audioManager;
        [SerializeField] private CursorController cursorController;
        [SerializeField] private Day1TutorialController day1Tutorial;
        [SerializeField] private Day3TutorialController day3Tutorial;
        [SerializeField] private AppWindow[] applicationWindows;
        private bool startingCampaign;

        private void OnEnable()
        {
            mainMenu.StartRequested += StartCampaign;
            mainMenu.SettingsRequested += OpenMainMenuSettings;
            settings.ReturnToMainMenuConfirmed += ReturnToMainMenu;
            settings.ExitGameConfirmed += ExitGame;
            dayTransition.TerminalReturnRequested += ReturnToMainMenu;
        }

        private void Start()
        {
            gameSession.ResetToUnstarted();
            mainMenu.Show(true);
            audioManager.PlayMainMenuMusic();
        }

        private void OnDisable()
        {
            mainMenu.StartRequested -= StartCampaign;
            mainMenu.SettingsRequested -= OpenMainMenuSettings;
            settings.ReturnToMainMenuConfirmed -= ReturnToMainMenu;
            settings.ExitGameConfirmed -= ExitGame;
            dayTransition.TerminalReturnRequested -= ReturnToMainMenu;
        }

        private void OpenMainMenuSettings()
        {
            settings.Open(true);
        }

        private void Update()
        {
            if (dayTransition.IsTransitioning ||
                (day1Tutorial != null && day1Tutorial.IsRunning) ||
                (day3Tutorial != null && day3Tutorial.IsRunning) ||
                gameSession.IsGameOver || gameSession.IsCampaignComplete)
                return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (settings.IsOpen) settings.HandleEscape();
                else settings.Open(mainMenu.IsVisible);
                return;
            }
            if (!mainMenu.IsVisible || settings.IsOpen || startingCampaign) return;
            bool keyboard = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
            bool gamepad = Gamepad.current != null &&
                (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame);
            if (keyboard || gamepad) StartCampaign();
        }

        private void StartCampaign()
        {
            if (startingCampaign || settings.IsOpen || !mainMenu.IsVisible) return;
            startingCampaign = true;
            audioManager.PrepareCampaignStart();
            mainMenu.FadeToBlack(() =>
            {
                audioManager.BeginCampaign();
                if (!gameSession.StartNewGame())
                {
                    startingCampaign = false;
                    mainMenu.Show(true);
                    audioManager.PlayMainMenuMusic();
                    return;
                }
                mainMenu.HideImmediate();
                if (day1Tutorial != null && day1Tutorial.BeginIntro())
                {
                    if (!dayTransition.RevealDesktopForTutorial(day1Tutorial.ActivateIntroInput))
                    {
                        day1Tutorial.CancelImmediate();
                        dayTransition.PlayInitialIntro();
                    }
                }
                else
                {
                    dayTransition.PlayInitialIntro();
                }
                startingCampaign = false;
            });
        }

        private void ReturnToMainMenu()
        {
            settings.CloseImmediateForTransition();
            day1Tutorial?.CancelImmediate();
            day3Tutorial?.CancelImmediate();
            cursorController?.RestoreDefault();
            audioManager.ReturnToMainMenuAudio();
            dayTransition.PlaySystemFade(
                () =>
                {
                    foreach (AppWindow window in applicationWindows) window?.ForceCloseAndReset();
                    gameSession.ResetToUnstarted();
                    mainMenu.Show(false);
                    audioManager.PlayMainMenuMusic();
                },
                null,
                true);
        }

        private void ExitGame()
        {
            settings.CloseImmediateForTransition();
            audioManager.StopAllForQuit();
            dayTransition.PlaySystemFade(null, () =>
            {
#if UNITY_EDITOR
                Debug.Log("Application.Quit requested. The Editor keeps Play Mode active.");
#endif
                Application.Quit();
            }, false);
        }
    }
}
