using AimTrainer.Data;

namespace AimTrainer.Progress {
    /// <summary>
    ///     Запросы прогресса поверх базы данных.
    ///
    ///     Вынесены из <see cref="GameDatabase" />: данные не должны знать
    ///     о сохранении игрока, иначе слой данных и слой прогресса ссылаются
    ///     друг на друга и сборки нельзя разрезать без цикла.
    /// </summary>
    public static class ProgressQuery {
        /// <summary>Сколько звёзд игрок уже заработал на всех уровнях базы.</summary>
        public static int EarnedStars(GameDatabase database) {
            if (database == null)
                return 0;

            int total = 0;

            foreach (LevelEntity level in database.SortedLevels) {
                if (level != null)
                    total += ProgressManager.StarsFor(level.number);
            }

            return total;
        }

        /// <summary>Сумма лучших результатов по всем уровням: ею открывается оружие.</summary>
        public static int TotalScore(GameDatabase database) {
            if (database == null)
                return 0;

            int total = 0;

            foreach (LevelEntity level in database.SortedLevels) {
                if (level != null)
                    total += ProgressManager.BestScoreFor(level.number);
            }

            return total;
        }

        /// <summary>Номер первого ещё не открытого уровня.</summary>
        public static int FirstLockedLevelNumber(GameDatabase database) {
            if (database == null)
                return 1;

            foreach (LevelEntity level in database.SortedLevels) {
                if (level != null && !ProgressManager.IsUnlocked(level.number))
                    return level.number;
            }

            LevelEntity[] all = database.SortedLevels;
            return all.Length > 0 ? all[all.Length - 1].number + 1 : 1;
        }
    }
}
