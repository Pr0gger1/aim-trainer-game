using AimTrainer.Audio;
using AimTrainer.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AimTrainer.UI.Controllers
{
    /// <summary>
    /// Меню паузы во время тренировки.
    /// Останавливает время игры, скрывает курсор и HUD,
    /// но оставляет сцену видимой, чтобы игрок не терял контекст.
    /// </summary>
    public sealed class PauseModeController : MonoBehaviour
    {
        [SerializeField] private GameObject pauseMenu;
        [SerializeField] private GameObject firstSelectedButton;
        [SerializeField] private HudController hud;

        private GameManager _game;
        private bool _isPaused;

        public bool IsPaused => _isPaused;

        private void Awake()
        {
            _game = GameManager.Ensure();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                TogglePause();
        }

        public void TogglePause()
        {
            if (_isPaused)
                Continue();
            else
                Pause();
        }

        private void Pause()
        {
            _isPaused = true;

            if (pauseMenu != null)
                pauseMenu.SetActive(true);

            Time.timeScale = 0f;
            UIManager.SetCursorLocked(false);
            hud?.SetVisible(false);

            if (firstSelectedButton != null)
                EventSystem.current?.SetSelectedGameObject(firstSelectedButton);

            AudioManager.Instance?.PlaySfx(Sfx.UiClick);
        }

        public void Continue()
        {
            _isPaused = false;

            if (pauseMenu != null)
                pauseMenu.SetActive(false);

            Time.timeScale = 1f;
            UIManager.SetCursorLocked(true);
            hud?.SetVisible(true);

            AudioManager.Instance?.PlaySfx(Sfx.UiClick);
        }

        /// <summary>Перезапускает текущий уровень с начала.</summary>
        public void RestartLevel()
        {
            Time.timeScale = 1f;
            _game.ReloadLevel();
        }

        public void ExitMenu()
        {
            Time.timeScale = 1f;
            UIManager.SetCursorLocked(false);

            _game.GoToMainMenu();
        }
    }
}