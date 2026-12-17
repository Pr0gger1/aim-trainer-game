using AimTrainer.Data;
using AimTrainer.Foundation;
using UnityEngine;

namespace AimTrainer.Gameplay.Scoring {
    /// <summary>
    ///     Расчёт оценки уровня звёздами:
    ///     одна звезда — уровень пройден, две — повышенный результат, три — максимальный.
    /// </summary>
    public static class StarEvaluator {
        /// <summary>
        ///     Возвращает количество звёзд от 0 до 3.
        ///     Ноль означает, что уровень не зачтён: не достигнут минимальный счёт
        ///     или точность ниже требуемой.
        /// </summary>
        public static int Evaluate(LevelEntity level, int score, float accuracy) {
            if (level == null)
                return 0;

            if (score < level.scoreOneStar)
                return 0;

            if (accuracy < level.minAccuracy)
                return 0;

            if (score >= level.scoreThreeStars)
                return 3;

            if (score >= level.scoreTwoStars)
                return 2;

            return 1;
        }

        /// <summary>
        ///     Ключ подписи оценки. Русский текст раньше был зашит прямо здесь
        ///     и не переводился; тест искал строки только в папке UI и не видел его.
        /// </summary>
        public static string KeyFor(int stars) {
            switch (Mathf.Clamp(stars, 0, 3)) {
                case 3: return Localization.Results.VerdictPerfect;
                case 2: return Localization.Results.VerdictGreat;
                case 1: return Localization.Results.VerdictPassed;
                default: return Localization.Results.VerdictFailed;
            }
        }
    }
}