using UnityEngine;

namespace AimTrainer.Core {
    /// <summary>
    ///     Что сейчас делает игрок. Режим заменяет проверки <c>Time.timeScale</c>,
    ///     <c>Cursor.visible</c> и «а не открыт ли поверх игры экран»: раньше
    ///     «можно стрелять» зависело от глобального параметра движка и от того,
    ///     захвачен ли курсор, и это ломалось в batchmode.
    /// </summary>
    public enum InputMode {
        Menu,
        Gameplay,
        Paused
    }

    /// <summary>
    ///     Текущий режим ввода приложения. Меняется в точках перехода:
    ///     старт попытки, пауза, меню.
    /// </summary>
    public static class InputService {
        public static InputMode Mode { get; private set; } = InputMode.Menu;

        public static bool UseGameplayInput => Mode == InputMode.Gameplay;

        public static void SetMode(InputMode mode) {
            Mode = mode;
        }
    }
}
