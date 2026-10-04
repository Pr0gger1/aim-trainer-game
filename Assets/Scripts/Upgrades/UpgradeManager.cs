using AimTrainer.Data;
using AimTrainer.Progress;
using UnityEngine;

namespace AimTrainer.Upgrades
{
    /// <summary>
    /// Управление покупкой и применением улучшений (раздел 9 ТЗ).
    /// Только чтение прогресса и вычисление модификаторов;
    /// изменение прогресса делает <see cref="ProgressManager"/>.
    /// </summary>
    public static class UpgradeManager
    {
        /// <summary>Считает модификаторы всех улучшений из базы данных.</summary>
        public static UpgradeModifiers ComputeModifiers(GameDatabase database)
        {
            if (database == null || database.upgrades == null)
                return UpgradeModifiers.None;

            float spread = 1f;
            int magazine = 0;
            float reload = 1f;
            float comboBonus = 0f;
            float score = 1f;
            float targetSpeed = 1f;
            float levelTime = 0f;

            for (int i = 0; i < database.upgrades.Length; i++)
            {
                UpgradeDefinition upgrade = database.upgrades[i];
                if (upgrade == null)
                    continue;

                int level = ProgressManager.UpgradeLevel(upgrade.id);
                if (level <= 0)
                    continue;

                float value = upgrade.ValueForLevel(level);
                if (value <= 0f)
                    continue;

                switch (upgrade.effect)
                {
                    case UpgradeEffectType.WeaponSpread:
                        // Уменьшаем разброс на долю от базового значения.
                        spread -= value;
                        break;
                    case UpgradeEffectType.MagazineSize:
                        magazine += Mathf.RoundToInt(value * 10f);
                        break;
                    case UpgradeEffectType.ReloadSpeed:
                        reload -= value;
                        break;
                    case UpgradeEffectType.ComboMultiplier:
                        comboBonus += value;
                        break;
                    case UpgradeEffectType.ScoreGain:
                        score += value;
                        break;
                    case UpgradeEffectType.TargetSpeed:
                        targetSpeed -= value;
                        break;
                    case UpgradeEffectType.LevelTime:
                        levelTime += value * 10f;
                        break;
                }
            }

            return new UpgradeModifiers(
                Mathf.Clamp(spread, 0.35f, 1f),
                magazine,
                Mathf.Clamp(reload, 0.3f, 1f),
                comboBonus,
                Mathf.Max(0.1f, score),
                Mathf.Clamp(targetSpeed, 0.4f, 1f),
                Mathf.Max(0f, levelTime));
        }

        public static int LevelOf(UpgradeDefinition upgrade)
        {
            return upgrade == null ? 0 : ProgressManager.UpgradeLevel(upgrade.id);
        }

        public static bool IsMaxed(UpgradeDefinition upgrade)
        {
            return upgrade != null && LevelOf(upgrade) >= upgrade.EffectiveMaxLevel;
        }

        /// <summary>Стоимость следующего уровня с учётом уже купленных улучшений этого вида.</summary>
        public static int NextCost(UpgradeDefinition upgrade)
        {
            if (upgrade == null)
                return int.MaxValue;

            int level = LevelOf(upgrade);
            return upgrade.NextCost(level, level);
        }

        /// <summary>
        /// Покупает следующий уровень улучшения за игровую валюту.
        /// Возвращает false, если улучшение уже максимального уровня
        /// либо не хватает средств.
        /// </summary>
        public static bool TryPurchase(UpgradeDefinition upgrade)
        {
            if (IsMaxed(upgrade))
                return false;

            int cost = NextCost(upgrade);
            if (!ProgressManager.TrySpendCredits(cost))
                return false;

            ProgressManager.SetUpgradeLevel(upgrade.id, LevelOf(upgrade) + 1);
            return true;
        }
    }
}