using UnityEngine;
using UnityEngine.InputSystem;

namespace AimTrainer.Foundation {
    /// <summary>
    ///     Единственное место чтения клавиатуры и мыши.
    ///
    ///     Раньше <c>Mouse.current</c> и <c>Keyboard.current</c> опрашивались
    ///     в оружии, игроке и паузе по отдельности, и в каждом месте приходилось
    ///     помнить про отсутствие устройства в headless-прогоне. Здесь проверка
    ///     на null собрана один раз.
    /// </summary>
    public static class InputReader {
        private static Mouse Mouse => Mouse.current;
        private static Keyboard Keyboard => Keyboard.current;

        public static bool HasPointer => Mouse != null;

        public static bool FireStarted => Mouse != null && Mouse.leftButton.wasPressedThisFrame;

        public static bool FireHeld => Mouse != null && Mouse.leftButton.isPressed;

        public static bool AimPressed => Mouse != null && Mouse.rightButton.wasPressedThisFrame;

        public static bool ReloadPressed => Keyboard != null && Keyboard.rKey.wasPressedThisFrame;

        /// <summary>Escape обрабатывает меню паузы, а не игровые подсистемы.</summary>
        public static bool PausePressed => Keyboard != null && Keyboard.escapeKey.wasPressedThisFrame;

        public static bool JumpPressed => Keyboard != null && Keyboard.spaceKey.wasPressedThisFrame;

        public static bool SprintHeld => Keyboard != null && Keyboard.shiftKey.isPressed;

        public static Vector2 LookDelta => Mouse != null ? Mouse.delta.ReadValue() : Vector2.zero;

        public static Vector2 PointerPosition => Mouse != null ? Mouse.position.ReadValue() : Vector2.zero;

        /// <summary>Направление движения в локальных осях: вправо и вперёд.</summary>
        public static Vector2 Move {
            get {
                if (Keyboard == null)
                    return Vector2.zero;

                float right = Axis(Keyboard.dKey.isPressed, Keyboard.aKey.isPressed);
                float forward = Axis(Keyboard.wKey.isPressed, Keyboard.sKey.isPressed);

                Vector2 move = new Vector2(right, forward);
                return move.sqrMagnitude > 1f ? move.normalized : move;
            }
        }

        private static float Axis(bool positive, bool negative) {
            return (positive ? 1f : 0f) - (negative ? 1f : 0f);
        }
    }
}
