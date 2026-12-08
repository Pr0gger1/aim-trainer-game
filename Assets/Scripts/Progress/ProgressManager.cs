using System;
using System.Collections.Generic;
using UnityEngine;

namespace AimTrainer.Progress {
    /// <summary>Итог применения результата уровня к прогрессу игрока.</summary>
    public readonly struct LevelOutcome {
        public LevelOutcome(LevelRecord record, int starsGained, bool newBestScore) {
            Record = record;
            StarsGained = starsGained;
            NewBestScore = newBestScore;
        }

        public LevelRecord Record { get; }
        public int StarsGained { get; }
        public bool NewBestScore { get; }
    }

    /// <summary>
    ///     Единая точка доступа к прогрессу игрока.
    ///     Загружает данные лениво, чтобы работать до появления любой сцены,
    ///     и уведомляет подписчиков о каждом изменении.
    ///
    ///     Запись на диск отложена: сеттеры только помечают данные изменёнными.
    ///     Раньше каждый сеттер писал файл целиком, и перетаскивание ползунка
    ///     громкости означало десятки синхронных записей подряд — на WebGL это
    ///     самый дорогой вид ввода-вывода. Сброс идёт на безопасных точках:
    ///     смена сцены, выход, потеря фокуса и явный Save.
    /// </summary>
    public static class ProgressManager {
        private static ProgressData _data;
        private static Dictionary<int, LevelRecord> _records;
        private static bool _dirty;

        public static ProgressData Data => _data ??= ProgressStore.Load() ?? new ProgressData();

        public static string SavePath => ProgressStore.SavePath;

        /// <summary>Есть ли несохранённые изменения.</summary>
        public static bool IsDirty => _dirty;

        public static int Credits => Data.credits;

        public static string SelectedWeaponId => Data.selectedWeaponId;

        public static float MasterVolume {
            get => Data.masterVolume;
            set {
                Data.masterVolume = Mathf.Clamp01(value);
                NotifyChanged();
            }
        }

        public static float SfxVolume {
            get => Data.sfxVolume;
            set {
                Data.sfxVolume = Mathf.Clamp01(value);
                NotifyChanged();
            }
        }

        public static float MusicVolume {
            get => Data.musicVolume;
            set {
                Data.musicVolume = Mathf.Clamp01(value);
                NotifyChanged();
            }
        }

        public static float MouseSensitivity {
            get => Data.mouseSensitivity;
            set {
                Data.mouseSensitivity = Mathf.Clamp(value, 0.2f, 8f);
                NotifyChanged();
            }
        }

        public static bool InvertPitch {
            get => Data.invertPitch;
            set {
                Data.invertPitch = value;
                NotifyChanged();
            }
        }

        public static bool ShowFps {
            get => Data.showFps;
            set {
                Data.showFps = value;
                NotifyChanged();
            }
        }

        public static float CrosshairScale {
            get => Data.crosshairScale;
            set {
                Data.crosshairScale = Mathf.Clamp(value, 0.5f, 2f);
                NotifyChanged();
            }
        }

        /// <summary>Событие изменения прогресса: валюта, рекорды, улучшения, настройки.</summary>
        public static event Action Changed;

        /// <summary>Принудительно записывает прогресс на диск.</summary>
        public static void Save() {
            ProgressStore.Save(Data);
            _dirty = false;
        }

        /// <summary>Пишет на диск только при наличии изменений.</summary>
        public static void FlushIfDirty() {
            if (!_dirty)
                return;

            Save();
        }

        /// <summary>
        ///     Перечитывает прогресс с диска и забывает данные в памяти.
        ///     Нужен, когда файл сохранения заменён извне: иначе кэш продолжает
        ///     отдавать старые значения, и правка файла выглядит «не применилась».
        /// </summary>
        public static void Reload() {
            _data = null;
            _records = null;
            _dirty = false;
        }

        public static void ResetAll() {
            _data = new ProgressData();
            _records = null;
            ProgressStore.Delete();
            _dirty = true;
            Changed?.Invoke();
            Save();
        }

        /// <summary>
        ///     Сбрасывает статическое состояние перед новым запуском Play Mode.
        ///     При выключенной перезагрузке домена статика переживает выход
        ///     из игры: прогресс прошлой сессии и чужие подписки на Changed.
        /// </summary>
        public static void ResetStatics() {
            _data = null;
            _records = null;
            _dirty = false;
            Changed = null;
        }

        private static void NotifyChanged() {
            _dirty = true;
            Changed?.Invoke();
        }

        public static bool IsUnlocked(int levelNumber) {
            if (levelNumber <= 1)
                return true;

            // Уровень открыт, если предыдущий заработал хотя бы одну звезду.
            return StarsFor(levelNumber - 1) > 0;
        }

        public static LevelRecord GetRecord(int levelNumber) {
            if (_records == null) {
                _records = new Dictionary<int, LevelRecord>(Data.levels.Count);

                foreach (LevelRecord existing in Data.levels)
                    _records[existing.levelNumber] = existing;
            }

            if (_records.TryGetValue(levelNumber, out LevelRecord record))
                return record;

            // Пустая запись появляется при первом чтении и на диск не попадает:
            // заполненная нулями, она ничего не хранит.
            record = new LevelRecord(levelNumber);
            Data.levels.Add(record);
            _records[levelNumber] = record;
            return record;
        }

        public static bool IsCompleted(int levelNumber) {
            return GetRecord(levelNumber).completed;
        }

        public static int StarsFor(int levelNumber) {
            return Mathf.Clamp(GetRecord(levelNumber).stars, 0, 3);
        }

        public static int BestScoreFor(int levelNumber) {
            return Mathf.Max(0, GetRecord(levelNumber).bestScore);
        }

        public static float AccuracyFor(int levelNumber) {
            return Mathf.Max(0f, GetRecord(levelNumber).bestAccuracy);
        }

        public static float BestTimeFor(int levelNumber) {
            return Mathf.Max(0f, GetRecord(levelNumber).bestTime);
        }

        /// <summary>
        ///     Записывает результат попытки. Ухудшение лучших показателей игнорируется.
        ///     Оценку звёзд и пороги берёт <see cref="Scoring.ScoreManager" />.
        ///
        ///     Принимает номер уровня, а не ассет: прогресс не должен зависеть
        ///     от слоя данных — иначе их сборки ссылаются друг на друга.
        /// </summary>
        public static LevelOutcome RecordResult(int levelNumber, int score, int stars,
            float accuracy, float time, int combo) {
            if (levelNumber < 1)
                return default;

            LevelRecord record = GetRecord(levelNumber);
            int previousStars = record.stars;
            bool newBestScore = score > record.bestScore;

            record.attempts++;
            record.completed |= stars > 0;
            record.stars = Mathf.Clamp(Mathf.Max(record.stars, stars), 0, 3);
            record.bestScore = Mathf.Max(record.bestScore, score);
            record.bestCombo = Mathf.Max(record.bestCombo, combo);
            record.bestAccuracy = Mathf.Max(record.bestAccuracy, accuracy);
            record.bestTime = Mathf.Max(record.bestTime, time);

            NotifyChanged();
            return new LevelOutcome(record, record.stars - previousStars, newBestScore);
        }

        public static void AddCredits(int amount) {
            if (amount == 0)
                return;

            Data.credits = Mathf.Max(0, Data.credits + amount);
            NotifyChanged();
        }

        public static bool TrySpendCredits(int amount) {
            if (amount <= 0)
                return true;

            if (Data.credits < amount)
                return false;

            Data.credits -= amount;
            NotifyChanged();
            return true;
        }

        public static int UpgradeLevel(string upgradeId) {
            if (string.IsNullOrEmpty(upgradeId))
                return 0;

            List<UpgradeRecord> records = Data.upgrades;
            for (int i = 0; i < records.Count; i++) {
                if (records[i].id == upgradeId)
                    return records[i].level;
            }

            return 0;
        }

        public static void SetUpgradeLevel(string upgradeId, int level) {
            if (string.IsNullOrEmpty(upgradeId))
                return;

            List<UpgradeRecord> records = Data.upgrades;
            for (int i = 0; i < records.Count; i++) {
                if (records[i].id == upgradeId) {
                    records[i].level = Mathf.Max(0, level);
                    NotifyChanged();
                    return;
                }
            }

            records.Add(new UpgradeRecord(upgradeId, Mathf.Max(0, level)));
            NotifyChanged();
        }

        public static void SelectWeapon(string weaponId) {
            if (string.IsNullOrEmpty(weaponId))
                return;

            Data.selectedWeaponId = weaponId;
            NotifyChanged();
        }
    }
}
