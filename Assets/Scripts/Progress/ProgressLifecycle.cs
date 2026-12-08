using UnityEngine;

namespace AimTrainer.Progress {
    /// <summary>
    ///     Жизненный цикл статического прогресса.
    ///
    ///     Запись на диск отложена, поэтому её нужно сбрасывать в точках, где
    ///     игра может завершиться или потерять фокус: иначе последние минуты
    ///     попытки останутся только в памяти. Здесь же сбрасывается статика
    ///     перед новым запуском: при выключенной перезагрузке домена прогресс
    ///     прошлой сессии и чужие подписки на <see cref="ProgressManager.Changed" />
    ///     переживали выход из Play Mode.
    /// </summary>
    public static class ProgressLifecycle {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            ProgressManager.ResetStatics();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Subscribe() {
            Application.quitting -= Flush;
            Application.quitting += Flush;

            Application.focusChanged -= OnFocusChanged;
            Application.focusChanged += OnFocusChanged;
        }

        private static void OnFocusChanged(bool focused) {
            if (!focused)
                Flush();
        }

        private static void Flush() {
            ProgressManager.FlushIfDirty();
        }
    }
}
