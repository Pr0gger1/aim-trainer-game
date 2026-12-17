namespace AimTrainer.Core {
    /// <summary>
    ///     Правила завершения попытки
    /// </summary>
    public static class AttemptRules {
        /// <summary>
        ///     Попытка закончена, когда вышло время, поражены все мишени
        ///     или кончились патроны и на поле не осталось активных целей.
        /// </summary>
        public static bool IsFinished(
            float timeRemaining, 
            bool allTargetsResolved,
            bool outOfAmmo, 
            int aliveTargets
        ) {
            if (timeRemaining <= 0f)
                return true;

            if (allTargetsResolved)
                return true;

            return outOfAmmo && aliveTargets <= 0;
        }
    }
}
