using AimTrainer.Core;
using AimTrainer.Data;
using UnityEngine;

namespace Editor.AimTrainer.Content {
    public class BonusFactory : ScriptableObjectCollectionFactory {
        public override void Generate() {
            Entities = SaveAll(MakeAll(), $"{ConfigRoot}/Bonuses");
        }

        private static BonusDefinition[] MakeAll() {
            BonusDefinition[] objects = {
                CreateBonus("double_score", Localization.Bonus.DoubleScore, BonusType.DoubleScore,
                    8f, 2f, 0.25f, 1, "#FFC44D"),
                CreateBonus("slow_motion", Localization.Bonus.SlowMotion, BonusType.SlowMotion,
                    8f, 2f, 0.35f, 1, "#5AC8FA"),
                CreateBonus("precision", Localization.Bonus.Precision, BonusType.PrecisionBonus,
                    6f, 0.25f, 0.5f, 1, "#B98CFF"),
                CreateBonus("extra_time", Localization.Bonus.ExtraTime, BonusType.ExtraTime,
                    0f, 5f, 0.65f, 1, "#4FD08A")
            };
            
            // Сохранением занимается Generate, см. UpgradeFactory: повторный
            // SaveAll удалил бы только что созданные ассеты вместе с объектами.
            return objects;
        }

        private static BonusDefinition CreateBonus(string id, string name, BonusType type,
            float duration, float magnitude, float unlockAfter, int activations, string color) {
            BonusDefinition bonus = ScriptableObject.CreateInstance<BonusDefinition>();
            bonus.name = $"Bonus_{id}";
            bonus.id = id;
            bonus.displayName = name;
            bonus.type = type;
            bonus.duration = duration;
            bonus.magnitude = magnitude;
            bonus.unlockAfterFraction = unlockAfter;
            bonus.maxActivationsPerLevel = activations;
            bonus.color = Theme.Hex(color);

            return bonus;
        }
    }
}