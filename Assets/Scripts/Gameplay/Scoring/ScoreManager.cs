using AimTrainer.Data;
using AimTrainer.Gameplay.Scoring;
using AimTrainer.Gameplay.Upgrades;
using UnityEngine;

namespace AimTrainer.Scoring {
    /// <summary>
    ///     Расчёт очков в ходе уровня и итоговой оценки попытки.
    ///     Не зависит от сцены: экземпляр создаётся уровнем и живёт одну попытку.
    /// </summary>
    public sealed class ScoreManager {
        private const float PointsPerRemainingSecond = 8f;
        private const float PointsPerAccuracyPercent = 3f;

        private readonly LevelEntity _level;
        private readonly UpgradeModifiers _upgrades;
        private readonly WeaponEntity _weapon;

        public ScoreManager(LevelEntity level, WeaponEntity weapon, UpgradeModifiers upgrades) {
            _level = level;
            _weapon = weapon;
            _upgrades = upgrades;
            Combo.ComboBonusPerStep = upgrades.ComboBonusPerStep;
        }

        public ComboTracker Combo { get; } = new ComboTracker();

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
        public void RegisterShot() {
            Shots++;
        }

        /// <summary>
        ///     Попадание без известного места: множитель зоны берётся средний по площади
        ///     мишени, то есть единица. Так же считаются пороги звёзд.
        /// </summary>
        public int RegisterHit() {
            return AddHit(1f);
        }

        /// <summary>
        ///     Начисляет очки за попадание с учётом места на мишени, её типа, размера,
        ///     оружия, улучшений, серии и активных бонусов.
        /// </summary>
        /// <param name="centerOffset">Удаление от центра в долях радиуса: 0 — в центр, 1 — по краю.</param>
        public int RegisterHit(float centerOffset) {
            return AddHit(PrecisionFactorFor(centerOffset));
        }

        private int AddHit(float precisionFactor) {
            Hits++;
            Combo.RegisterHit();

            int points = Mathf.RoundToInt(
                _level.baseTargetScore *
                precisionFactor *
                WeaponScoreFactor() *
                TypeFactor() *
                SizeFactor() *
                _upgrades.ScoreMultiplier *
                (Combo.Multiplier + ComboBonus) *
                Mathf.Max(1f, BonusScoreMultiplier));

            Score += points;
            LastHitPoints = points;
            return points;
        }

        /// <summary>Промах обнуляет серию попаданий.</summary>
        public void RegisterMiss() {
            Misses++;
            Combo.RegisterMiss();
        }

        /// <summary>
        ///     Добавляет бонусы за оставшееся время и точность.
        ///     Вызывается один раз перед формированием результата.
        /// </summary>
        public void ApplyCompletionBonuses(float remainingSeconds) {
            float accuracy = Accuracy;

            TimeBonus = Mathf.RoundToInt(
                Mathf.Max(0f, remainingSeconds) * PointsPerRemainingSecond * accuracy / 100f * WeaponScoreFactor());

            AccuracyBonus = Mathf.RoundToInt(accuracy * PointsPerAccuracyPercent);
            Score += TimeBonus + AccuracyBonus;
        }

        /// <summary>Формирует неизменяемый результат попытки.</summary>
        public LevelResult BuildResult(float elapsedSeconds, float remainingSeconds) {
            float accuracy = Accuracy;
            int stars = StarEvaluator.Evaluate(_level, Score, accuracy);

            return new LevelResult {
                levelNumber = _level != null ? _level.number : 0,
                score = Score,
                hits = Hits,
                misses = Misses,
                shots = Shots,
                accuracy = accuracy,
                elapsedSeconds = elapsedSeconds,
                RemainingSeconds = Mathf.Max(0f, remainingSeconds),
                bestCombo = Combo.Best,
                stars = stars,
                passed = stars > 0
            };
        }

        private float WeaponScoreFactor() {
            return _weapon ? _weapon.scoreMultiplier : 1f;
        }

        // Объявлены статическими, чтобы генератор уровней рассчитывал пороги звёзд
        // по тем же правилам, что и сама игра.

        /// <summary>Более сложные типы испытаний дают больше очков за мишень.</summary>
        public static float TypeFactorFor(LevelType type) {
            switch (type) {
                case LevelType.Moving: return 1.15f;
                case LevelType.Vanishing: return 1.30f;
                case LevelType.Combined: return 1.50f;
                default: return 1f;
            }
        }

        /// <summary>Чем меньше мишень, тем дороже попадание.</summary>
        public static float SizeFactorFor(float targetSize) {
            if (targetSize <= 0.01f)
                return 1f;

            const float referenceSize = 0.8f;
            return Mathf.Clamp(referenceSize / targetSize, 0.6f, 2.5f);
        }

        /// <summary>
        ///     Внешние края тёмных колец спрайта TargetDisc в долях радиуса: при радиусе
        ///     128 px кольца кончаются на 38, 74 и 110 px. Зоны повторяют рисунок, иначе
        ///     игрок видел бы попадание в центр, а получал очки за край.
        /// </summary>
        private static readonly float[] HitZoneEdges = { 0.30f, 0.58f, 0.86f };

        /// <summary>
        ///     Множители зон от центра к краю. Среднее по площади мишени — около единицы,
        ///     поэтому пороги звёзд, посчитанные без места попадания, остаются честными:
        ///     случайное попадание стоит как раньше, точное — дороже, по краю — дешевле.
        /// </summary>
        private static readonly float[] HitZoneFactors = { 1.5f, 1.2f, 1f, 0.7f };

        /// <summary>Множитель очков за место попадания на мишени.</summary>
        /// <param name="centerOffset">Удаление от центра в долях радиуса: 0 — в центр, 1 — по краю.</param>
        public static float PrecisionFactorFor(float centerOffset) {
            for (int zone = 0; zone < HitZoneEdges.Length; zone++) {
                if (centerOffset <= HitZoneEdges[zone])
                    return HitZoneFactors[zone];
            }

            return HitZoneFactors[^1];
        }

        private float TypeFactor() {
            return _level == null ? 1f : TypeFactorFor(_level.type);
        }

        private float SizeFactor() {
            return SizeFactorFor(_level != null ? _level.targetSize : 0f);
        }
    }
}