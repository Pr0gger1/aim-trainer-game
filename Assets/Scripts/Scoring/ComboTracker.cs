using UnityEngine;

namespace AimTrainer.Scoring {
    /// <summary>
    ///     Пороговая шкала множителя за серию попаданий (раздел 8 ТЗ).
    ///     Улучшение «Комбо-множитель» добавляет свой вклад к каждой ступени шкалы.
    /// </summary>
    public static class ComboRules {
        private static readonly int[] StreakThresholds = {
            3, 5, 10, 15, 20, 30
        };

        private static readonly float[] BaseMultipliers = {
            1.10f, 1.25f, 1.50f, 1.75f, 2.00f, 2.50f
        };

        public static int MaxStreak => StreakThresholds[StreakThresholds.Length - 1];

        /// <summary>Множитель для указанной серии попаданий.</summary>
        public static float MultiplierFor(int streak, float bonusPerStep = 0f) {
            float bonus = Mathf.Max(0f, bonusPerStep);

            float multiplier = 1f;
            for (int i = 0; i < StreakThresholds.Length; i++) {
                if (streak >= StreakThresholds[i])
                    multiplier = BaseMultipliers[i];
            }

            return multiplier + bonus;
        }

        /// <summary>Ближайший порог следующей ступени или -1, если максимум достигнут.</summary>
        public static int NextThreshold(int streak) {
            for (int i = 0; i < StreakThresholds.Length; i++) {
                if (streak < StreakThresholds[i])
                    return StreakThresholds[i];
            }
            return -1;
        }
    }

    /// <summary>Счётчик серии успешных попаданий.</summary>
    public sealed class ComboTracker {
        public int Current { get; private set; }
        public int Best { get; private set; }

        /// <summary>Вклад улучшения комбо-множителя в каждую ступень шкалы.</summary>
        public float ComboBonusPerStep { get; set; }

        /// <summary>Активный множитель серии, влияющий на начисление очков.</summary>
        public float Multiplier => ComboRules.MultiplierFor(Current, ComboBonusPerStep);

        public void RegisterHit() {
            Current++;
            if (Current > Best)
                Best = Current;
        }

        /// <summary>Промах прерывает серию.</summary>
        public void RegisterMiss() {
            Current = 0;
        }

        public void Reset() {
            Current = 0;
            Best = 0;
        }
    }
}