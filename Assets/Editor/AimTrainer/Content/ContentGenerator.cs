using AimTrainer.Data;
using UnityEditor;
using UnityEngine;

namespace Editor.AimTrainer.Content {
    /// <summary>
    ///     Точка входа генерации контента. Сами сущности создаются отдельными
    ///     классами, здесь только порядок вызовов и сборка сводной базы.
    ///
    ///     Префаб мишени и графика в генерации не участвуют: они лежат в проекте
    ///     готовыми файлами (`Assets/Resources/Prefabs/Target.prefab` и
    ///     `Assets/Resources/Sprites`). Сборка их кодом затирала ручные правки —
    ///     состав компонентов, спрайт и настройки — и требовала перегенерации
    ///     от любой правки алгоритма.
    /// </summary>
    public static class ContentGenerator {
        [MenuItem("Tools/Aim Trainer/Generate Content", priority = 0)]
        public static void GenerateAll() {
            var weapons = new WeaponFactory();
            var upgrades = new UpgradeFactory();
            var bonuses = new BonusFactory();
            var levels = new LevelFactory();

            ScriptableObjectCollectionFactory[] factories = {
                weapons, upgrades, bonuses, levels
            };

            foreach (ScriptableObjectCollectionFactory factory in factories)
                factory.Generate();

            DatabaseFactory.Create(
                (WeaponEntity[]) weapons.Entities,
                (UpgradeEntity[]) upgrades.Entities, 
                (BonusEntity[]) bonuses.Entities,
                (LevelEntity[]) levels.Entities
            );
        
            DatabaseFactory.EnsureGameAssets();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[ContentGenerator] Контент готов: {weapons.Entities.Count} оружия, " +
                      $"{levels.Entities.Count} уровней, {upgrades.Entities.Count} улучшений, " +
                      $"{bonuses.Entities.Count} бонуса.");
        }
    }
}
