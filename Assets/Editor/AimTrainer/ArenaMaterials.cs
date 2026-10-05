using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Editor.AimTrainer {
    /// <summary>
    ///     Арена собрана из тонких коробок. У материала по умолчанию включено
    ///     отсечение задних граней, поэтому при приближении камеры ближняя
    ///     грань срезается ближней плоскостью, задняя не рисуется, и стена
    ///     выглядит дырой. Двусторонний режим закрывает проблему и в редакторе,
    ///     и в игре.
    /// </summary>
    public static class ArenaMaterials {
        private const string MaterialsFolder = "Assets/Materials";

        private const int CullOff = 0;
        private const int CullBack = 2;

        [MenuItem("Tools/Aim Trainer/Make Arena Materials Two-Sided", priority = 70)]
        public static void MakeTwoSided() {
            var changed = new List<string>();

            foreach (string path in Directory.GetFiles(MaterialsFolder, "*.mat", SearchOption.AllDirectories)) {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

                if (material == null || !material.HasProperty("_Cull"))
                    continue;

                if (material.GetFloat("_Cull") == CullOff)
                    continue;

                material.SetFloat("_Cull", CullOff);
                EditorUtility.SetDirty(material);
                changed.Add(material.name);
            }

            AssetDatabase.SaveAssets();

            Debug.Log(changed.Count > 0
                ? $"[ArenaMaterials] Двусторонними стали: {string.Join(", ", changed)}."
                : "[ArenaMaterials] Все материалы арены уже двусторонние.");
        }

        [MenuItem("Tools/Aim Trainer/Restore Arena Materials Culling", priority = 71)]
        public static void RestoreCulling() {
            foreach (string path in Directory.GetFiles(MaterialsFolder, "*.mat", SearchOption.AllDirectories)) {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

                if (material == null || !material.HasProperty("_Cull"))
                    continue;

                material.SetFloat("_Cull", CullBack);
                EditorUtility.SetDirty(material);
            }

            AssetDatabase.SaveAssets();

            Debug.Log("[ArenaMaterials] Отсечение задних граней восстановлено.");
        }
    }
}