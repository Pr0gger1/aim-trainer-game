using System;
using UnityEngine;

namespace AimTrainer.Gameplay.Scoring {
    /// <summary>
    ///     Итог одной попытки прохождения уровня.
    ///     Передаётся между игровыми подсистемами, экран результатов и хранилищем прогресса.
    /// </summary>
    [Serializable]
    public sealed class LevelResult {
        public int levelNumber;
        public int score;
        public int hits;
        public int misses;
        public int shots;
        public float accuracy;
        public float elapsedSeconds;
        public int bestCombo;
        public int stars;
        public bool passed;
        public int creditsAwarded;

        /// <summary>Оставшееся время на момент завершения, сек.</summary>
        public float RemainingSeconds;

        public string FormatTime() {
            return FormatSeconds(elapsedSeconds);
        }

        public static string FormatSeconds(float seconds) {
            if (seconds < 0f) seconds = 0f;

            int total = Mathf.FloorToInt(seconds);
            return $"{total / 60:00}:{total % 60:00}";
        }
    }
}