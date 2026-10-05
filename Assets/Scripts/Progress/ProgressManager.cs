using System;
using System.Collections.Generic;
using AimTrainer.Data;
using AimTrainer.Scoring;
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
    ///     Загружает данные лениво, чтобы работоть до появления любой сцены,
    ///     и уведомляет подписчиков о каждом изменении.
    /// </summary>
    public static class ProgressManager {
        private static ProgressData _data;

        public static ProgressData Data => _data ??= ProgressStore.Load() ?? new ProgressData();

        public static string SavePath => ProgressStore.SavePath;

        public static int Credits => Data.credits;

        // ─── Выбор оружия ────────────────────────────────────────

        public static string SelectedWeaponId => Data.selectedWeaponId;

        // ─── Настройки ───────────────────────────────────────────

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
        }

        public static void ResetAll() {
            _data = new ProgressData();
            ProgressStore.Delete();
            NotifyChanged();
        }

        private static void NotifyChanged() {
            ProgressStore.Save(_data ??= new ProgressData());
            Changed?.Invoke();
        }

        // ─── Доступность уровней ──────────────────────────────────

        public static bool IsUnlocked(LevelDefinition level) {
            if (level == null)
                return false;

            if (level.number <= 1)
                return true;

            // Уровень открыт, если предыдущий заработал хотя бы одну звезду.
            return StarsFor(level.number - 1) > 0;
        }

        // ─── Рекорды уровней ──────────────────────────────────────

        public static LevelRecord GetRecord(int levelNumber) {
            List<LevelRecord> records = Data.levels;
            for (int i = 0; i < records.Count; i++) {
                if (records[i].levelNumber == levelNumber)
                    return records[i];
            }

            LevelRecord created = new LevelRecord(levelNumber);
            records.Add(created);
            return created;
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
        ///     Оценку звёзд и пороги берёт <see cref="ScoreManager" />.
        /// </summary>
        public static LevelOutcome RecordResult(LevelDefinition level, int score, int stars,
            float accuracy, float time, int combo) {
            if (level == null)
                return default;

            LevelRecord record = GetRecord(level.number);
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

        // ─── Валюта ──────────────────────────────────────────────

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

        // ─── Улучшения ───────────────────────────────────────────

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