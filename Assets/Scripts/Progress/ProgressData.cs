using System;
using System.Collections.Generic;
using UnityEngine;

namespace AimTrainer.Progress {
    /// <summary>
    ///     Прогресс по одному уровню.
    ///     Хранит только лучшие показатели: ухудшить результат невозможно.
    /// </summary>
    [Serializable]
    public sealed class LevelRecord {
        public int levelNumber;
        public bool completed;
        public int stars;
        public int bestScore;
        public int bestCombo;
        public float bestAccuracy;
        public float bestTime;
        public int attempts;

        public LevelRecord(int levelNumber)
            => this.levelNumber = levelNumber;
    }

    /// <summary>Купленный уровень улучшения.</summary>
    [Serializable]
    public sealed class UpgradeRecord {
        public string id;
        public int level;

        public UpgradeRecord(string id, int level) {
            this.id = id;
            this.level = level;
        }
    }

    /// <summary>
    ///     Полное сериализуемое состояние игрока.
    ///     Поля — простые типы, поэтому совместимы с JsonUtility.
    /// </summary>
    [Serializable]
    public sealed class ProgressData {
        /// <summary>
        ///     Версия формата. Поднимается при изменении состава полей, чтобы
        ///     сохранение можно было перевести, а не молча потерять.
        /// </summary>
        public const int CurrentVersion = 2;

        public int version = CurrentVersion;
        public int credits;
        public string selectedWeaponId = "pistol";

        public List<LevelRecord> levels = new List<LevelRecord>();
        public List<UpgradeRecord> upgrades = new List<UpgradeRecord>();

        public float masterVolume = 1f;
        public float sfxVolume = 1f;
        public float musicVolume = 0.6f;
        public float mouseSensitivity = 2f;
        public bool invertPitch;
        public bool showFps;
        public float crosshairScale = 1f;

        /// <summary>Убирает повреждённые записи, оставшиеся после неудачной загрузки файла.</summary>
        public void Sanitize() {
            Migrate();
            levels ??= new List<LevelRecord>();
            upgrades ??= new List<UpgradeRecord>();

            levels.RemoveAll(level => level == null || level.levelNumber < 1);
            upgrades.RemoveAll(upgrade => upgrade == null || string.IsNullOrEmpty(upgrade.id));

            if (string.IsNullOrEmpty(selectedWeaponId))
                selectedWeaponId = "pistol";

            masterVolume = Mathf.Clamp01(masterVolume);
            sfxVolume = Mathf.Clamp01(sfxVolume);
            musicVolume = Mathf.Clamp01(musicVolume);
            mouseSensitivity = Mathf.Clamp(mouseSensitivity, 0.2f, 8f);
            crosshairScale = Mathf.Clamp(crosshairScale, 0.5f, 2f);
        }

        /// <summary>
        ///     Приводит сохранение прошлой версии к текущей. Пока миграций нет,
        ///     но версия запоминается: без этого отличить старый файл от нового
        ///     при следующем изменении формата будет нечем.
        /// </summary>
        private void Migrate() {
            if (version <= 0)
                version = 1;

            // Файл из более новой сборки не переписываем задним числом:
            // неизвестные поля всё равно потеряются, но версию не подменяем.
            if (version > CurrentVersion)
                return;

            if (version < CurrentVersion)
                version = CurrentVersion;
        }
    }
}
