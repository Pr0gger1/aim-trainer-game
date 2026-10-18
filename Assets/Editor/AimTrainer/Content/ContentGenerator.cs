using System.IO;
using AimTrainer.Data;
using UnityEditor;
using UnityEngine;

namespace Editor.AimTrainer.Content {
    /// <summary>
    ///     Точка входа генерации контента. Сами сущности создаются отдельными
    ///     классами, здесь только порядок вызовов и сборка сводной базы.
    /// </summary>
    public static class ContentGenerator {
        /// <summary>Папка со сгенерированными спрайтами. Путь используется и в тестах.</summary>
        private const string GeneratedSpriteFolder = "Assets/Resources/Sprites";

        private const string GeneratedPrefabFolder = "Assets/Resources/Prefabs";

        [MenuItem("Tools/Aim Trainer/Generate Content", priority = 0)]
        public static void GenerateAll() {
            EnsureFolders();

            SpriteGenerator.GenerateSprites();
            TargetPrefabFactory.Generate();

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
                (WeaponDefinition[]) weapons.Entities,
                (UpgradeDefinition[]) upgrades.Entities, 
                (BonusDefinition[]) bonuses.Entities,
                (LevelDefinition[]) levels.Entities
            );
        
            DatabaseFactory.EnsureGameAssets();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[ContentGenerator] Контент готов: {weapons.Entities.Count} оружия, " +
                      $"{levels.Entities.Count} уровней, {upgrades.Entities.Count} улучшений, " +
                      $"{bonuses.Entities.Count} бонуса.");
        }

        private static void EnsureFolders() {
            Directory.CreateDirectory(GeneratedSpriteFolder);
            Directory.CreateDirectory(GeneratedPrefabFolder);
            AssetDatabase.Refresh();
        }
    }
}