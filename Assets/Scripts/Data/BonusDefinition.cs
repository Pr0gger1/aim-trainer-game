using AimTrainer.Core;
using UnityEngine;

namespace AimTrainer.Data {
    /// <summary>
    ///     Описание временного бонуса.
    ///     Бонус имеет ограниченное время действия либо ограниченное число применений.
    /// </summary>
    [CreateAssetMenu(menuName = "Aim Trainer/Bonus Definition", fileName = "Bonus_New")]
    public class BonusDefinition : ScriptableObject {
        public string id = "bonus";
        public string displayName = Localization.Hud.GenericBonus;
        public BonusType type = BonusType.DoubleScore;

        [Tooltip("Длительность действия в секундах. 0 — бонус действует до конца уровня.")] [Min(0f)]
        public float duration = 8f;

        [Tooltip("Величина эффекта: множитель очков или коэффициент замедления.")] [Min(0.01f)]
        public float magnitude = 2f;

        [Tooltip("Сколько раз бонус может сработать за один уровень.")] [Min(1)]
        public int maxActivationsPerLevel = 1;

        [Tooltip("Доля от длительности уровня, через которую бонус доступен.")] [Range(0f, 1f)]
        public float unlockAfterFraction = 0.25f;

        public Color color = Theme.Bonus;
    }
}