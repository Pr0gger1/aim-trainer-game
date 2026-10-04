using UnityEngine;

namespace AimTrainer.Upgrades {
    /// <summary>
    ///     Итоговый набор модификаторов от всех купленных улучшений (раздел 9 ТЗ).
    ///     Значения — множители: 1 означает «без изменений».
    /// </summary>
    public readonly struct UpgradeModifiers {
        public UpgradeModifiers(float spreadMultiplier, int bonusMagazine, float reloadMultiplier,
            float comboBonusPerStep, float scoreMultiplier, float targetSpeedMultiplier, float levelTimeBonus) {
            SpreadMultiplier = spreadMultiplier;
            BonusMagazine = bonusMagazine;
            ReloadMultiplier = reloadMultiplier;
            ComboBonusPerStep = comboBonusPerStep;
            ScoreMultiplier = scoreMultiplier;
            TargetSpeedMultiplier = targetSpeedMultiplier;
            LevelTimeBonus = levelTimeBonus;
        }

        public static UpgradeModifiers None => new UpgradeModifiers(1f, 0, 1f, 0f, 1f, 1f, 0f);

        /// <summary>Множитель разброса оружия: меньше единицы — точнее стрельба.</summary>
        public float SpreadMultiplier { get; }

        /// <summary>Дополнительные патроны в магазине.</summary>
        public int BonusMagazine { get; }

        /// <summary>Множитель времени перезарядки.</summary>
        public float ReloadMultiplier { get; }

        /// <summary>Вклад улучшения комбо-множителя в каждую ступень шкалы серии.</summary>
        public float ComboBonusPerStep { get; }

        /// <summary>Множитель базового количества очков.</summary>
        public float ScoreMultiplier { get; }

        /// <summary>Множитель скорости движения мишеней.</summary>
        public float TargetSpeedMultiplier { get; }

        /// <summary>Добавленные секунды к длительности уровня.</summary>
        public float LevelTimeBonus { get; }

        /// <summary>Размер магазина с учётом улучшения.</summary>
        public int MagazineFor(int baseSize) {
            return Mathf.Max(1, baseSize + BonusMagazine);
        }

        /// <summary>Время перезарядки с учётом улучшения.</summary>
        public float ReloadFor(float baseTime) {
            return baseTime * ReloadMultiplier;
        }
    }
}