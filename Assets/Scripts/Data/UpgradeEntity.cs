using AimTrainer.Foundation;
using UnityEngine;

namespace AimTrainer.Data {
    /// <summary>
    ///     Описание улучшения с несколькими уровнями развития.
    ///     Стоимость последующих уровней растёт — прогрессия получается постепенной.
    /// </summary>
    [CreateAssetMenu(menuName = "Aim Trainer/Upgrade Definition", fileName = "Upgrade_New")]
    public class UpgradeEntity : ScriptableObject {
        [Header("Идентификация")] public string id = "upgrade";

        public string displayName = Localization.Hud.GenericUpgrade;
        [TextArea(2, 4)] public string description;
        public UpgradeEffectType effect = UpgradeEffectType.WeaponSpread;
        public int order;

        [Header("Прогрессия")] [Min(1)] public int maxLevel = 5;

        [Tooltip("Стоимость покупки уровня с номером index+1. Должна расти.")]
        public int[] costs = {
            150, 300, 500, 750, 1100
        };

        [Tooltip("Величина эффекта для каждого купленного уровня.")]
        public float[] values = {
            0.15f, 0.3f, 0.45f, 0.6f, 0.75f
        };

        [Header("Оформление")] public Color iconColor = Theme.UpgradeIcon;

        /// <summary>Количество значащих уровней ограничено длиной массивов.</summary>
        public int EffectiveMaxLevel => Mathf.Clamp(Mathf.Min(maxLevel, Mathf.Min(costs?.Length ?? 0, values?.Length ?? 0)), 0, 99);

        /// <summary>Стоимость перехода с уровня currentLevel на следующий.</summary>
        public int CostForLevel(int currentLevel) {
            if (costs == null || currentLevel < 0 || currentLevel >= costs.Length)
                return int.MaxValue;
            return costs[currentLevel];
        }

        /// <summary>Суммарная величина эффекта для указанного уровня улучшения.</summary>
        public float ValueForLevel(int level) {
            if (values == null || level <= 0 || values.Length == 0)
                return 0f;

            int last = Mathf.Min(level, values.Length) - 1;
            float sum = 0f;
            for (int i = 0; i <= last; i++)
                sum += values[i];
            return sum;
        }

        /// <summary>Стоимость следующего уровня с учётом накопленной скидки за серию покупок.</summary>
        public int NextCost(int currentLevel, int purchasedCount) {
            int baseCost = CostForLevel(currentLevel);
            if (baseCost == int.MaxValue)
                return int.MaxValue;

            float bonus = 1f - Mathf.Clamp01(purchasedCount * 0.03f);
            return Mathf.Max(1, Mathf.RoundToInt(baseCost * bonus));
        }
    }
}