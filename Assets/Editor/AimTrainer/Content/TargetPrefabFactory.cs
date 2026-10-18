using System.IO;
using AimTrainer.Targets;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Editor.AimTrainer.Content {
    public static class TargetPrefabFactory {
        /// <summary>Папка со сгенерированными префабами.</summary>
        private const string GeneratedPrefabFolder = "Assets/Resources/Prefabs";

        /// <summary>Путь префаба мишени. Читается из кода, поэтому проверяется тестом.</summary>
        private const string TargetPrefabPath = GeneratedPrefabFolder + "/Target.prefab";

        private const string TargetSpriteFolder = "Assets/Resources/Sprites";

        /// <summary>
        ///     Мишень собирается как префаб, а не в коде спавна. Состав объекта
        ///     (коллайдер, движение, отрисовка) задаётся RequireComponent на самом
        ///     Target, поэтому префаб достаточно дополнить спрайтом и сортировкой.
        /// </summary>
        public static void Generate() {
            Directory.CreateDirectory(GeneratedPrefabFolder);

            GameObject host = new GameObject("Target");

            try {
                host.AddComponent<SpriteRenderer>();
                host.AddComponent<Target>();

                // RequireComponent добавил SphereCollider со значениями по умолчанию,
                // то есть сплошным: он выталкивал CharacterController игрока, и после
                // исчезновения мишени позиция игрока могла сместиться. Луч одинаково
                // попадает в триггер, поэтому мишени незачем быть препятствием.
                SphereCollider collider = host.GetComponent<SphereCollider>();
                collider.isTrigger = true;

                SpriteRenderer renderer = host.GetComponent<SpriteRenderer>();
                renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{TargetSpriteFolder}/TargetDisc.png");
                renderer.sortingOrder = 1;

                PrefabUtility.SaveAsPrefabAsset(host, TargetPrefabPath);
            }
            finally {
                Object.DestroyImmediate(host);
            }
        }
    }
}