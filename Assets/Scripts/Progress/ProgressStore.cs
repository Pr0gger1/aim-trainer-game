using System;
using System.IO;
using UnityEngine;

namespace AimTrainer.Progress
{
    /// <summary>
    /// Файловое хранение прогресса. Отделён от игровой логики,
    /// чтобы формат сохранения можно было менять независимо.
    /// </summary>
    public static class ProgressStore
    {
        private const string FileName = "aimtrainer_progress.json";

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        public static bool Exists => File.Exists(SavePath);

        /// <summary>Читает сохранение. Возвращает null, если файла нет или он повреждён.</summary>
        public static ProgressData Load()
        {
            if (!Exists)
                return null;

            try
            {
                string json = File.ReadAllText(SavePath);
                if (string.IsNullOrWhiteSpace(json))
                    return null;

                ProgressData data = JsonUtility.FromJson<ProgressData>(json);
                data?.Sanitize();
                return data;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[ProgressStore] Повреждённое сохранение игнорировано: {exception.Message}");
                return null;
            }
        }

        /// <summary>
        /// Сохраняет данные через временный файл, чтобы обрыв записи
        /// не уничтожил предыдущий результат.
        /// </summary>
        public static void Save(ProgressData data)
        {
            if (data == null)
                return;

            try
            {
                data.Sanitize();

                string path = SavePath;
                string temporaryPath = path + ".tmp";

                File.WriteAllText(temporaryPath, JsonUtility.ToJson(data, true));

                if (File.Exists(path))
                    File.Delete(path);

                File.Move(temporaryPath, path);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[ProgressStore] Не удалось сохранить прогресс: {exception.Message}");
            }
        }

        public static void Delete()
        {
            try
            {
                if (Exists)
                    File.Delete(SavePath);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[ProgressStore] Не удалось удалить сохранение: {exception.Message}");
            }
        }
    }
}