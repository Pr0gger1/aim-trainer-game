using UnityEngine;

namespace AimTrainer.Foundation {
    /// <summary>
    ///     Единственное место, где меняется состояние курсора.
    ///
    ///     Раньше его трогали <c>UiManager</c>, игрок, менеджер уровня и пауза,
    ///     и «захвачен ли курсор» становилось третьей неявной переменной
    ///     состояния рядом с режимом ввода и <c>Time.timeScale</c>. Сервис
    ///     лежит в нижнем слое, поэтому им могут пользоваться и игровая логика,
    ///     и интерфейс, не ссылаясь друг на друга.
    /// </summary>
    public static class CursorService {
        public static void SetLocked(bool locked) {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        /// <summary>
        ///     Курсор свободен. Проверяются оба признака сразу: в batchmode
        ///     захват невозможен, lockState остаётся None, и по одному ему
        ///     игра считала бы, что можно целиться по указателю в точке (0,0).
        /// </summary>
        public static bool IsFree => Cursor.visible && Cursor.lockState != CursorLockMode.Locked;
    }
}
