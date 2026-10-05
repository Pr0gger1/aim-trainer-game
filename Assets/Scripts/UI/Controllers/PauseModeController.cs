using AimTrainer.Audio;
using AimTrainer.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AimTrainer.UI.Controllers {
    /// <summary>
    ///     Меню паузы во время тренировки.
    ///     Останавливает время игры, скрывает курсор и HUD,
    ///     но оставляет сцену видимой, чтобы игрок не терял контекст.
    /// </summary>
    public sealed class PauseModeController : MonoBehaviour {
        [SerializeField] private GameObject pauseMenu;
        [SerializeField] private GameObject firstSelectedButton;
        [SerializeField] private HudController hud;

        private GameManager _game;

        public bool IsPaused { get; private set; }

        private void Awake() {
            _game = GameManager.Ensure();
        }

        private void Update() {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                TogglePause();
        }

        public void TogglePause() {
            if (IsPaused)
                Continue();
            else
                Pause();
        }

        private void Pause() {
            IsPaused = true;

            if (pauseMenu != null)
                pauseMenu.SetActive(true);

            Time.timeScale = 0f;
            UiManager.SetCursorLocked(false);
            hud?.SetVisible(false);

            if (firstSelectedButton != null)
                EventSystem.current?.SetSelectedGameObject(firstSelectedButton);

            AudioManager.Instance?.PlaySfx(Sfx.UiClick);
        }

        public void Continue() {
            IsPaused = false;

            if (pauseMenu != null)
                pauseMenu.SetActive(false);

            Time.timeScale = 1f;
            UiManager.SetCursorLocked(true);
            hud?.SetVisible(true);

            AudioManager.Instance?.PlaySfx(Sfx.UiClick);
        }

        /// <summary>Перезапускает текущий уровень с начала.</summary>
        public void RestartLevel() {
            Time.timeScale = 1f;
            _game.ReloadLevel();
        }

        public void ExitMenu() {
            Time.timeScale = 1f;
            UiManager.SetCursorLocked(false);

            _game.GoToMainMenu();
        }
    }
}