using AimTrainer.Data;
using AimTrainer.Upgrades;
using UnityEngine;

namespace AimTrainer.Scoring
{
    /// <summary>
    /// Расчёт очков в ходе уровня и итоговой оценки попытки (раздел 8 ТЗ).
    /// Не зависит от сцены: экземпляр создаётся уровнем и живёт одну попытку.
    /// </summary>
    public sealed class ScoreManager
    {
        private const float PointsPerRemainingSecond = 8f;
        private const float PointsPerAccuracyPercent = 3f;

        private readonly LevelDefinition _level;
        private readonly WeaponDefinition _weapon;
        private readonly UpgradeModifiers _upgrades;
        private readonly ComboTracker _combo = new();

        public ScoreManager(LevelDefinition level, WeaponDefinition weapon, UpgradeModifiers upgrades)
        {
            _level = level;
            _weapon = weapon;
            _upgrades = upgrades;
            _combo.ComboBonusPerStep = upgrades.ComboBonusPerStep;
        }

        public ComboTracker Combo => _combo;

        public int Score { get; private set; }
        public int TimeBonus { get; private set; }
        public int AccuracyBonus { get; private set; }

        public int Hits { get; private set; }
        public int Misses { get; private set; }
        public int Shots { get; private set; }

        /// <summary>Внешний множитель очков от активных бонусов (Double Score).</summary>
        public float BonusScoreMultiplier { get; set; } = 1f;

        /// <summary>Добавка к множителю серии от бонуса Precision Bonus.</summary>
        public float ComboBonus { get; set; }

        /// <summary>Точность в процентах: попадания делённые на выстрелы.</summary>
        public float Accuracy => Shots > 0 ? Hits / (float)Shots * 100f : 0f;

        public int LastHitPoints { get; private set; }

        /// <summary>Регистрирует выстрел независимо от результата.</summary>
        public void RegisterShot()
        {
            Shots++;
        }

        /// <summary>
        /// Начисляет очки за попадание с учётом типа мишени, её размера,
        /// оружия, улучшений, серии и активных бонусов.
        /// </summary>
        public int RegisterHit()
        {
            Hits++;
            _combo.RegisterHit();

            int points = Mathf.RoundToInt(
                _level.baseTargetScore *
                WeaponScoreFactor() *
                TypeFactor() *
                SizeFactor() *
                _upgrades.ScoreMultiplier *
                (_combo.Multiplier + ComboBonus) *
                Mathf.Max(1f, BonusScoreMultiplier));

            Score += points;
            LastHitPoints = points;
            return points;
        }

        /// <summary>Промах обнуляет серию попаданий.</summary>
        public void RegisterMiss()
        {
            Misses++;
            _combo.RegisterMiss();
        }

        /// <summary>
        /// Добавляет бонусы за оставшееся время и точность.
        /// Вызывается один раз перед формированием результата.
        /// </summary>
        public void ApplyCompletionBonuses(float remainingSeconds)
        {
            float accuracy = Accuracy;

            TimeBonus = Mathf.RoundToInt(
                Mathf.Max(0f, remainingSeconds) * PointsPerRemainingSecond * accuracy / 100f * WeaponScoreFactor());

            AccuracyBonus = Mathf.RoundToInt(accuracy * PointsPerAccuracyPercent);
            Score += TimeBonus + AccuracyBonus;
        }

        /// <summary>Формирует неизменяемый результат попытки.</summary>
        public LevelResult BuildResult(float elapsedSeconds, float remainingSeconds)
        {
            float accuracy = Accuracy;
            int stars = StarEvaluator.Evaluate(_level, Score, accuracy);

            return new LevelResult
            {
                levelNumber = _level != null ? _level.number : 0,
                score = Score,
                hits = Hits,
                misses = Misses,
                shots = Shots,
                accuracy = accuracy,
                elapsedSeconds = elapsedSeconds,
                RemainingSeconds = Mathf.Max(0f, remainingSeconds),
                bestCombo = _combo.Best,
                stars = stars,
                passed = stars > 0
            };
        }

        // ─── Факторы ─────────────────────────────────────────────

        private float WeaponScoreFactor() => _weapon != null ? _weapon.scoreMultiplier : 1f;

        // ─── Общие факторы начисления ─────────────────────────────
        // Объявлены статическими, чтобы генератор уровней рассчитывал пороги звёзд
        // по тем же правилам, что и сама игра.

        /// <summary>Более сложные типы испытаний дают больше очков за мишень.</summary>
        public static float TypeFactorFor(LevelType type)
        {
            switch (type)
            {
                case LevelType.Moving: return 1.15f;
                case LevelType.Vanishing: return 1.30f;
                case LevelType.Combined: return 1.50f;
                default: return 1f;
            }
        }

        /// <summary>Чем меньше мишень, тем дороже попадание.</summary>
        public static float SizeFactorFor(float targetSize)
        {
            if (targetSize <= 0.01f)
                return 1f;

            const float referenceSize = 0.8f;
            return Mathf.Clamp(referenceSize / targetSize, 0.6f, 2.5f);
        }

        private float TypeFactor() => _level == null ? 1f : TypeFactorFor(_level.type);

        private float SizeFactor() => SizeFactorFor(_level != null ? _level.targetSize : 0f);
    }
}