using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.Foundation;
using UnityEngine;

namespace Editor.AimTrainer.Content {
    public class UpgradeFactory : ScriptableObjectCollectionFactory {
        public override void Generate() {
            Entities = SaveAll(MakeAll(), $"{ConfigRoot}/Upgrades");
        }

        private static UpgradeEntity[] MakeAll() {
            UpgradeEntity[] objects = {
                CreateUpgrade("spread", Localization.Upgrade.SpreadName, UpgradeEffectType.WeaponSpread, 0,
                    Localization.Upgrade.SpreadDesc,
                    new[] {
                        150, 300, 520, 820, 1200
                    }, new[] {
                        0.12f, 0.14f, 0.16f, 0.18f, 0.20f
                    }, "#7AA2FF"),
                CreateUpgrade("magazine", Localization.Upgrade.MagazineName, UpgradeEffectType.MagazineSize, 1,
                    Localization.Upgrade.MagazineDesc,
                    new[] {
                        130, 260, 430, 660, 980
                    }, new[] {
                        0.1f, 0.1f, 0.1f, 0.1f, 0.1f
                    }, "#4FD08A"),
                CreateUpgrade("reload", Localization.Upgrade.ReloadName, UpgradeEffectType.ReloadSpeed, 2,
                    Localization.Upgrade.ReloadDesc,
                    new[] {
                        140, 280, 460, 700, 1050
                    }, new[] {
                        0.1f, 0.1f, 0.1f, 0.1f, 0.1f
                    }, "#FFC44D"),
                CreateUpgrade("combo", Localization.Upgrade.ComboName, UpgradeEffectType.ComboMultiplier, 3,
                    Localization.Upgrade.ComboDesc,
                    new[] {
                        300, 620, 1050, 1650
                    }, new[] {
                        0.05f, 0.05f, 0.05f, 0.05f
                    }, "#FF8A2A"),
                CreateUpgrade("score", Localization.Upgrade.ScoreName, UpgradeEffectType.ScoreGain, 4,
                    Localization.Upgrade.ScoreDesc,
                    new[] {
                        200, 420, 700, 1050, 1500
                    }, new[] {
                        0.08f, 0.10f, 0.12f, 0.14f, 0.16f
                    }, "#FFD166"),
                CreateUpgrade("slowmo", Localization.Upgrade.SlowmoName, UpgradeEffectType.TargetSpeed, 5,
                    Localization.Upgrade.SlowmoDesc,
                    new[] {
                        260, 640, 1300
                    }, new[] {
                        0.1f, 0.1f, 0.1f
                    }, "#5AC8FA"),
                CreateUpgrade("extra_time", Localization.Upgrade.ExtraTimeName, UpgradeEffectType.LevelTime, 6,
                    Localization.Upgrade.ExtraTimeDesc,
                    new[] {
                        220, 560, 1200
                    }, new[] {
                        0.5f, 0.5f, 0.5f
                    }, "#FF9F6B")
            };
            
            // Сохранением занимается Generate: второй вызов SaveAll удалил бы уже
            // созданные ассеты, а вместе с ними и сами объекты, и следующий проход
            // по ним падал бы с MissingReferenceException на asset.name.
            return objects;
        }

        private static UpgradeEntity CreateUpgrade(string id, string name, UpgradeEffectType effect, int order,
            string description, int[] costs, float[] values, string color) {
            UpgradeEntity upgrade = ScriptableObject.CreateInstance<UpgradeEntity>();
            upgrade.name = $"Upgrade_{id}";
            upgrade.id = id;
            upgrade.displayName = name;
            upgrade.effect = effect;
            upgrade.order = order;
            upgrade.description = description;
            upgrade.costs = costs;
            upgrade.values = values;
            upgrade.maxLevel = costs.Length;
            upgrade.iconColor = Theme.Hex(color);

            return upgrade;
        }
    }
}