using System.IO;
using AimTrainer.UI.Toolkit;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AimTrainer.Tests.EditMode {
    /// <summary>
    ///     Проверка спрайта звезды.
    ///
    ///     Звезда раньше была символом «★», которого нет в Liberation Sans:
    ///     TextMeshPro рисовал на его месте пустой квадрат. Теперь звезда —
    ///     спрайт, и проверять надо не только сам файл, но и то, что он
    ///     импортирован как Sprite: текстура «по умолчанию» молча даёт
    ///     <c>null</c> из <c>Resources.Load&lt;Sprite&gt;</c>, и звёзды
    ///     пропадают из интерфейса целиком.
    /// </summary>
    public sealed class StarArtTests {
        private const string SpritePath = "Assets/Resources/Sprites/Star.png";

        [Test]
        public void StarSprite_FileExists() {
            Assert.IsTrue(File.Exists(SpritePath),
                $"Спрайт звезды не найден: {SpritePath}. Он лежит в проекте готовым файлом.");
        }

        [Test]
        public void StarSprite_IsImportedAsSprite() {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            Assert.IsNotNull(sprite,
                $"{SpritePath} импортирован не как Sprite, поэтому Resources.Load<Sprite> вернёт null " +
                "и звезда не появится. В инспекторе текстуры выставьте Texture Type = Sprite.");
        }

        [Test]
        public void StarSprite_PathMatchesRuntimeLookup() {
            // Путь в Resources дублируется литералом: тесты не видят редакторскую
            // сборку, а расхождение путей оставило бы звезду без картинки.
            Assert.AreEqual("Sprites/Star", ToolkitImages.StarResourcePath,
                "Путь загрузки спрайта в ToolkitImages должен совпадать с папкой Resources.");

            Assert.AreEqual("Assets/Resources/" + ToolkitImages.StarResourcePath + ".png", SpritePath,
                "Файл спрайта должен лежать по тому же пути, что и ресурсная ссылка.");
        }

        [Test]
        public void StarSprite_HasPointsInsteadOfCircle() {
            Texture2D texture = LoadTexture();
            try {
                int center = texture.width / 2;

                // Внешний радиус звезды в файле — 0.98 полуширины текстуры.
                float outer = (texture.width - 1) * 0.5f * 0.98f;
                float probe = outer * 0.9f;

                Assert.Greater(AlphaAt(texture, center, 90f, probe), 0.9f,
                    "Верхний луч звезды должен быть закрашен.");

                // Между лучами лежит вогнутая вершина: там картинка обязана быть
                // прозрачной, иначе вместо звезды получается круг.
                Assert.Less(AlphaAt(texture, center, 54f, probe), 0.1f,
                    "Впадина между лучами закрашена: звезда выглядит кругом.");
            }
            finally {
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void StarSprite_IsTransparentOutside() {
            Texture2D texture = LoadTexture();
            try {
                Assert.AreEqual(0f, texture.GetPixel(1, 1).a, 0.01f,
                    "Углы спрайта должны быть прозрачными, иначе звезда рисуется квадратом.");

                Assert.Greater(texture.GetPixel(texture.width / 2, texture.height / 2).a, 0.99f,
                    "Центр звезды должен быть непрозрачным.");
            }
            finally {
                Object.DestroyImmediate(texture);
            }
        }

        /// <summary>Прозрачность в точке, заданной углом и расстоянием от центра.</summary>
        private static float AlphaAt(Texture2D texture, int center, float angleDegrees, float radius) {
            float radians = angleDegrees * Mathf.Deg2Rad;
            int x = Mathf.RoundToInt(center + Mathf.Cos(radians) * radius);
            int y = Mathf.RoundToInt(center + Mathf.Sin(radians) * radius);
            return texture.GetPixel(x, y).a;
        }

        private static Texture2D LoadTexture() {
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(SpritePath));
            return texture;
        }
    }
}
