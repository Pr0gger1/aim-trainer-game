using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Editor.AimTrainer.Content {
    /// <summary>
    ///     Общая часть всех фабрик ассетов.
    ///
    ///     Класс намеренно без параметров типа. Обобщённая база не годится для
    ///     коллекции: WeaponGenerator — это ScriptableObjectFactory&lt;WeaponDefinition&gt;,
    ///     а LevelGenerator — ScriptableObjectFactory&lt;LevelDefinition&gt;, и в C#
    ///     обобщения инвариантны, то есть один не является подтипом другого.
    ///     Чтобы фабрики складывались в один массив и вызывались в цикле,
    ///     у них должен быть общий нетипизированный предок.
    /// </summary>
    public abstract class ScriptableObjectCollectionFactory {
        /// <summary>Корень сгенерированных конфигураций. Читается и наследниками, и агрегатором.</summary>
        public const string ConfigRoot = "Assets/Resources/Config";
        
        public IReadOnlyList<ScriptableObject> Entities { get; protected set; }
       
        /// <summary>Создаёт и сохраняет ассеты этого вида. Результат лежит в поле наследника.</summary>
        public abstract void Generate();

        protected static T[] SaveAll<T>(T[] assets, string folder) where T : ScriptableObject {
            Directory.CreateDirectory(folder);

            foreach (string guid in AssetDatabase.FindAssets("t:Object", new[] {
                    folder
                }))
                AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));

            foreach (T asset in assets)
                AssetDatabase.CreateAsset(asset, $"{folder}/{asset.name}.asset");

            return assets;
        }
    }
}