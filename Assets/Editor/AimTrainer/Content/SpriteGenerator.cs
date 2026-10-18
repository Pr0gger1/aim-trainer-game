using System;
using System.IO;
using AimTrainer.Core;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Editor.AimTrainer.Content {
 public static class SpriteGenerator {
        /// <summary>Папка со сгенерированными спрайтами. Путь используется и в тестах.</summary>
        private const string GeneratedSpriteFolder = "Assets/Resources/Sprites";
        
        /// <summary>
        ///     Мишень и вспышка рисуются кодом: это гарантирует одинаковый вид
        ///     на всех платформах и отсутствие внешних зависимостей.
        /// </summary>
        internal static void GenerateSprites() {
            CreateSprite($"{GeneratedSpriteFolder}/TargetDisc.png", 256, DrawTargetDisc);
            CreateSprite($"{GeneratedSpriteFolder}/Spark.png", 128, DrawSpark);
            CreateSprite($"{GeneratedSpriteFolder}/White.png", 8, DrawSolid);
        }

        private static Color[] DrawTargetDisc(int size) {
            Color[] pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++) {
                for (int x = 0; x < size; x++) {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);

                    if (distance > 1f) {
                        pixels[y * size + x] = Theme.Transparent;
                        continue;
                    }

                    // Концентрические зоны: ярко-тускло, как на классической мишени.
                    float shade = RingShade(distance);

                    // Смягчение края, чтобы круг не выглядел ступенчатым.
                    float edge = Mathf.Clamp01((1f - distance) * size * 0.12f);

                    pixels[y * size + x] = new Color(shade, shade, shade, edge);
                }
            }

            return pixels;
        }

        private static float RingShade(float distance) {
            float[] edges = {
                0.16f, 0.30f, 0.44f, 0.58f, 0.72f, 0.86f, 1f
            };

            for (int i = 0; i < edges.Length; i++) {
                // Тёмные кольца заметно темнее светлых: иначе после подкраски
                // цветом уровня мишень сливается в однотонный круг.
                if (distance < edges[i])
                    return i % 2 == 0 ? 1f : 0.12f;
            }

            return 1f;
        }

        /// <summary>Белый прямоугольник: нужен элементам Image типа Filled.</summary>
        private static Color[] DrawSolid(int size) {
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = Theme.White;
            return pixels;
        }

        private static Color[] DrawSpark(int size) {
            Color[] pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++) {
                for (int x = 0; x < size; x++) {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float distance = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));

                    float falloff = Mathf.Pow(1f - distance, 2.2f);
                    pixels[y * size + x] = Theme.WithAlpha(Theme.White, falloff);
                }
            }

            return pixels;
        }

        private static void CreateSprite(string assetPath, int size, Func<int, Color[]> painter) {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels(painter(size));
            texture.Apply();

            byte[] png = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);

            Directory.CreateDirectory(Path.GetDirectoryName(assetPath) ?? "");
            File.WriteAllBytes(assetPath, png);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer) {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
        }

    }
}