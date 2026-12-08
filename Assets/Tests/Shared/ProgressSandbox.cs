using System.IO;
using AimTrainer.Progress;

namespace AimTrainer.Tests {
    /// <summary>
    ///     Изоляция файла прогресса в тестах.
    ///
    ///     Раньше каждый тестовый класс читал настоящий файл игрока, подменял
    ///     его на время прогона и возвращал обратно. Падение теста посреди
    ///     попытки уносило прогресс безвозвратно, а параллельные наборы
    ///     перетирали сохранение друг друга. Подмена пути решает это на уровне
    ///     хранилища: реальный файл просто не открывается.
    /// </summary>
    public static class ProgressSandbox {
        private static string _sandboxPath;

        /// <summary>Переключает прогресс на временный файл и начинает с чистого листа.</summary>
        public static void Begin() {
            _sandboxPath = Path.Combine(Path.GetTempPath(), "aimtrainer_tests_progress.json");

            ProgressStore.PathOverride = _sandboxPath;
            ProgressStore.Delete();
            ProgressManager.Reload();
        }

        /// <summary>
        ///     Убирает временный файл и возвращает обычный путь. Данные в памяти
        ///     сбрасываются, иначе следующий тест увидит правки предыдущего.
        /// </summary>
        public static void End() {
            ProgressStore.Delete();
            ProgressStore.PathOverride = null;
            ProgressManager.ResetStatics();
        }
    }
}
