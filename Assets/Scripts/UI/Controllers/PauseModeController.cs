using System.Collections;
using AimTrainer.Core;
using AimTrainer.Foundation;
using AimTrainer.Gameplay.Audio;
using AimTrainer.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

namespace AimTrainer.UI.Controllers {
    /// <summary>
    ///     Меню паузы во время тренировки.
    ///     Останавливает время игры, освобождает курсор и скрывает HUD,
    ///     но оставляет сцену видимой, чтобы игрок не терял контекст.
    /// </summary>
    public sealed class PauseModeController : ToolkitScreen {
        private GameManager _game;
        private HudController _hud;
        private VisualElement _pause;

        public bool IsPaused { get; private set; }

        private IEnumerator Start() {
            yield return Localization.WaitForReady();

            _game = GameManager.Ensure();
            _hud = FindAnyObjectByType<HudController>();

            if (!HasRoot) {
                Debug.LogError("[Pause] UIDocument не построил дерево: " +
                               "проверьте panelSettings и visualTreeAsset на объекте сцены.");
                yield break;
            }

            // Имя экземпляра шаблона достаётся обёртке TemplateContainer,
            // а display: none задан самому .pause внутри неё. Ищем по классу,
            // иначе включалась бы обёртка, а панель оставалась скрытой.
            _pause = Root.Q(className: "pause");
            Show(_pause, false);

            SetText("title", Localization.T(Localization.Pause.Title));
            SetText("subtitle", Localization.T(Localization.Pause.Subtitle));

            BindButton("resume", Localization.Pause.Resume, Continue);
            BindButton("restart", Localization.Pause.Restart, RestartLevel);
            BindButton("exit", Localization.Pause.Exit, ExitMenu);
        }

        private void BindButton(string elementName, string key, System.Action action) {
            Button button = GetButton(elementName);

            if (button == null) {
                LogMissing(elementName);
                return;
            }

            button.text = Localization.T(key);
            button.clicked += action;
        }

        private void Update() {
            if (InputReader.PausePressed)
                TogglePause();
        }

        public void TogglePause() {
            if (IsPaused)
                Continue();
            else
                Pause();
        }

        private void Pause() {
            // До окончания загрузки перевода панель ещё не найдена: иначе
            // Escape остановил бы время, не показав меню.
            if (_pause == null)
                return;

            IsPaused = true;

            Show(_pause, true);
            Time.timeScale = 0f;
            InputService.SetMode(InputMode.Paused);
            CursorService.SetLocked(false);
            _hud?.SetVisible(false);

            AudioManager.Instance?.PlaySfx(Sfx.UiClick);
        }

        public void Continue() {
            IsPaused = false;

            Show(_pause, false);
            Time.timeScale = 1f;
            InputService.SetMode(InputMode.Gameplay);
            CursorService.SetLocked(true);
            _hud?.SetVisible(true);

            AudioManager.Instance?.PlaySfx(Sfx.UiClick);
        }

        /// <summary>Перезапускает текущий уровень с начала.</summary>
        public void RestartLevel() {
            Time.timeScale = 1f;
            _game.ReloadLevel();
        }

        public void ExitMenu() {
            Time.timeScale = 1f;
            InputService.SetMode(InputMode.Menu);
            CursorService.SetLocked(false);

            _game.GoToMainMenu();
        }
    }
}
