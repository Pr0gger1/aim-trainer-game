using System;
using System.IO;
using UnityEngine;

namespace AimTrainer.Progress {
    /// <summary>
    ///     Файловое хранение прогресса. Отделён от игровой логики,
    ///     чтобы формат сохранения можно было менять независимо.
    /// </summary>
    public static class ProgressStore {
        private const string FileName = "aimtrainer_progress.json";

        /// <summary>
        ///     Подмена пути для тестов. Иначе прогон EditMode удалял бы и
        ///     восстанавливал настоящий файл игрока, а падение теста посреди
        ///     прогона уносило бы прогресс безвозвратно.
        /// </summary>
        public static string PathOverride { get; set; }

        public static string SavePath => string.IsNullOrEmpty(PathOverride)
            ? Path.Combine(Application.persistentDataPath, FileName)
            : PathOverride;

        private static string BackupPath => SavePath + ".bak";

        public static bool Exists => File.Exists(SavePath);

        /// <summary>Читает сохранение. Возвращает null, если файла нет или он повреждён.</summary>
        public static ProgressData Load() {
            if (!Exists)
                return null;

            try {
                string json = File.ReadAllText(SavePath);
                if (string.IsNullOrWhiteSpace(json))
                    return null;

                ProgressData data = JsonUtility.FromJson<ProgressData>(json);
                data?.Sanitize();
                return data;
            }
            catch (Exception exception) {
                Debug.LogWarning($"[ProgressStore] Повреждённое сохранение игнорировано: {exception.Message}");
                return null;
            }
        }

        /// <summary>
        ///     Сохраняет данные через временный файл, чтобы обрыв записи
        ///     не уничтожил предыдущий результат. Основной путь — атомарная
        ///     замена: между удалением старого файла и переименованием нового
        ///     игра успевала остаться без сохранения вовсе.
        /// </summary>
        public static void Save(ProgressData data) {
            if (data == null)
                return;

            try {
                data.Sanitize();

                string path = SavePath;
                string temporaryPath = path + ".tmp";

                string directory = Path.GetDirectoryName(path);

                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                File.WriteAllText(temporaryPath, JsonUtility.ToJson(data, true));

                Replace(temporaryPath, path);
            }
            catch (Exception exception) {
                Debug.LogWarning($"[ProgressStore] Не удалось сохранить прогресс: {exception.Message}");
            }
        }

        /// <summary>
        ///     Атомарная замена с резервной копией. File.Replace недоступен
        ///     на части платформ (WebGL), поэтому там остаётся переименование.
        /// </summary>
        private static void Replace(string temporaryPath, string path) {
            if (!File.Exists(path)) {
                File.Move(temporaryPath, path);
                return;
            }

            try {
                File.Replace(temporaryPath, path, BackupPath);
            }
            catch (Exception) {
                // WebGL и файловые системы без поддержки replace: старый файл
                // удаляется, но копия уже лежит в .bak, поэтому пережить сбой можно.
                File.Copy(path, BackupPath, true);
                File.Delete(path);
                File.Move(temporaryPath, path);
            }
        }

        public static void Delete() {
            try {
                if (Exists)
                    File.Delete(SavePath);

                if (File.Exists(BackupPath))
                    File.Delete(BackupPath);
            }
            catch (Exception exception) {
                Debug.LogWarning($"[ProgressStore] Не удалось удалить сохранение: {exception.Message}");
            }
        }
    }
}
