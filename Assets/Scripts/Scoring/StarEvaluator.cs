using AimTrainer.Data;
using UnityEngine;

namespace AimTrainer.Scoring
{
    /// <summary>
    /// Расчёт оценки уровня звёздами (раздел 5.2 ТЗ):
    /// одна звезда — уровень пройден, две — повышенный результат, три — максимальный.
    /// </summary>
    public static class StarEvaluator
    {
        /// <summary>
        /// Возвращает количество звёзд от 0 до 3.
        /// Ноль означает, что уровень не зачтён: не достигнут минимальный счёт
        /// или точность ниже требуемой.
        /// </summary>
        public static int Evaluate(LevelDefinition level, int score, float accuracy)
        {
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

        public static string Label(int stars)
        {
            switch (Mathf.Clamp(stars, 0, 3))
            {
                case 3: return "Идеально";
                case 2: return "Отлично";
                case 1: return "Пройдено";
                default: return "Не зачтено";
            }
        }
    }
}