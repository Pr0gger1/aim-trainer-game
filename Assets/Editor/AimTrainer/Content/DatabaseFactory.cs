using AimTrainer.Data;
using UnityEditor;
using UnityEngine;

namespace Editor.AimTrainer.Content {
    /// <summary>
    ///     Сводные ассеты: база, на которую ссылается игра, и пустая заглушка
    ///     для сторонних моделей и звуков.
    ///
    ///     Наследником ScriptableObjectFactory не является: фабрики из массива
    ///     создают собственные ассеты независимо друг от друга, а база появляется
    ///     только после того, как все они отработали, и собирает их результаты.
    /// </summary>
    public static class DatabaseFactory {
        private const string DatabasePath = ScriptableObjectCollectionFactory.ConfigRoot + "/GameDatabase.asset";
        private const string GameAssetsPath = ScriptableObjectCollectionFactory.ConfigRoot + "/GameAssets.asset";

        /// <summary>
        ///     База перезаписывается целиком. Здесь не годится SaveAll из фабрики:
        ///     он удаляет ассеты рекурсивно по всем вложенным папкам, а в ConfigRoot
        ///     лежат ещё и сами описания — вместе с ними исчез бы весь контент.
        /// </summary>
        public static GameDatabase Create(
            WeaponDefinition[] weapons, UpgradeDefinition[] upgrades,
            BonusDefinition[] bonuses, LevelDefinition[] levels
        ) {
            AssetDatabase.DeleteAsset(DatabasePath);

            GameDatabase database = ScriptableObject.CreateInstance<GameDatabase>();
            database.weapons = weapons;
            database.upgrades = upgrades;
            database.bonuses = bonuses;
            database.levels = levels;
            database.starsPerLevel = 3;
            database.creditsPerStar = 60;
            database.creditsForRecord = 40;

            AssetDatabase.CreateAsset(database, DatabasePath);

            return database;
        }

        /// <summary>
        ///     Создаёт пустой объект подключённых ассетов, если его ещё нет.
        ///     Пока ассеты не добавлены, все поля остаются пустыми и игра
        ///     использует сгенерированные замены.
        /// </summary>
        public static void EnsureGameAssets() {
            if (AssetDatabase.LoadAssetAtPath<GameAssets>(GameAssetsPath) != null)
                return;

            GameAssets assets = ScriptableObject.CreateInstance<GameAssets>();
            AssetDatabase.CreateAsset(assets, GameAssetsPath);
        }
    }
}