using System;
using System.IO;
using System.Linq;
using AimTrainer.Targets;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AimTrainer.Tests.EditMode {
    /// <summary>
    ///     Проверка сгенерированной графики мишени.
    ///     Кольца рисуются в текстуре, а цвет подставляется материалом. Если кольца
    ///     пропадают, мишень сливается в однотонный круг — визуально это сразу бросается
    ///     в глаза, поэтому контраст проверяется числом.
    /// </summary>
    public sealed class TargetArtTests {
        private const string SpritePath = "Assets/Resources/Sprites/TargetDisc.png";

        /// <summary>Путь префаба. Продублирован здесь намеренно: тесты не видят
        /// редакторскую сборку, а путь обязан совпадать с генератором контента.</summary>
        private const string PrefabPath = "Assets/Resources/Prefabs/Target.prefab";

        [Test]
        public void TargetSprite_FileExists() {
            Assert.IsTrue(File.Exists(SpritePath),
                $"Спрайт мишени не найден: {SpritePath}. Запустите Tools > Aim Trainer > Generate Content.");
        }

        [Test]
        public void TargetSprite_HasConcentricRings() {
            Texture2D texture = LoadTexture();
            try {
                int center = texture.width / 2;

                // Собираем яркость по радиусу от центра к краю.
                float[] shades = Enumerable.Range(2, center - 4)
                    .Select(radius => SampleBrightness(texture, center, radius))
                    .ToArray();

                float brightest = shades.Max();
                float darkest = shades.Min();

                Assert.Greater(brightest - darkest, 0.5f,
                    "У мишени нет контраста: светлые и тёмные кольца сливаются в однотонный круг.");

                // Контрастных переходов должно быть несколько, а не один.
                int transitions = CountTransitions(shades);
                Assert.GreaterOrEqual(transitions, 4,
                    "Ожидалось несколько колец, а найдено слишком мало границ.");
            }
            finally {
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void TargetSprite_IsTransparentOutsideCircle() {
            Texture2D texture = LoadTexture();
            try {
                Assert.AreEqual(0f, texture.GetPixel(texture.width - 2, texture.height - 2).a, 0.01f,
                    "Углы спрайта должны быть прозрачными, иначе мишень будет квадратом.");
            }
            finally {
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void TargetPrefab_FileExists() {
            Assert.IsTrue(File.Exists(PrefabPath),
                $"Префаб мишени не найден: {PrefabPath}. " +
                "Запустите Tools > Aim Trainer > Generate Content.");
        }

        [Test]
        public void TargetPrefab_ContainsEverythingSpawnNeeds() {
            // Раньше объект собирался в коде спавна, и его состав был размазан
            // между тремя файлами. Теперь он проверяется здесь.
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, $"Не удалось загрузить префаб {PrefabPath}.");

            foreach (Type component in new[] {
                         typeof(Target), typeof(TargetMotion), typeof(TargetVisual),
                         typeof(SphereCollider), typeof(SpriteRenderer)
                     })
                Assert.IsNotNull(prefab.GetComponent(component),
                    $"В префабе мишени нет компонента {component.Name}.");
        }

        [Test]
        public void TargetPrefab_ColliderIsTrigger() {
            // Сплошной коллайдер мишени выталкивал CharacterController игрока,
            // и после исчезновения мишени позиция игрока смещалась. Луч
            // Physics.Raycast попадает и в триггер, поэтому препятствием
            // мишени быть не должна.
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, $"Не удалось загрузить префаб {PrefabPath}.");

            SphereCollider collider = prefab.GetComponent<SphereCollider>();
            Assert.IsNotNull(collider, "В префабе мишени нет SphereCollider.");
            Assert.IsTrue(collider.isTrigger,
                "Коллайдер мишени должен быть триггером, иначе он толкает игрока.");
        }

        [Test]
        public void TargetPrefab_PathMatchesRuntimeLookup() {
            // Путь в Resources и в редакторе должны совпадать, иначе спавн
            // не найдёт префаб и уровень останется без мишеней.
            Assert.AreEqual("Assets/Resources/" + TargetManager.PrefabResourcePath + ".prefab", PrefabPath,
                "Файл префаба должен лежать по тому же пути, что и ресурсная ссылка в TargetManager.");
        }

        [Test]
        public void GeneratedSprite_IsRegisteredAsSpriteAsset() {
            // Путь в Resources должен совпадать с тем, что генерирует контент:
            // иначе Resources.Load вернёт пусто и подставится запасной спрайт.
            Assert.AreEqual("Sprites/TargetDisc", TargetVisual.SpriteResourcePath,
                "Путь загрузки спрайта в TargetVisual должен совпадать с папкой Resources.");

            Assert.AreEqual("Assets/Resources/" + TargetVisual.SpriteResourcePath + ".png", SpritePath,
                "Файл спрайта должен лежать по тому же пути, что и ресурсная ссылка.");
        }

        private static Texture2D LoadTexture() {
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(SpritePath));
            return texture;
        }

        private static float SampleBrightness(Texture2D texture, int center, int radius) {
            // Усредняем по четырём направлениям, чтобы сгладить сглаживание краёв.
            Color right = texture.GetPixel(center + radius, center);
            Color left = texture.GetPixel(center - radius, center);
            Color up = texture.GetPixel(center, center + radius);
            Color down = texture.GetPixel(center, center - radius);

            float average = (right.r + left.r + up.r + down.r) * 0.25f;
            return average;
        }

        private static int CountTransitions(float[] shades) {
            int transitions = 0;

            for (int i = 1; i < shades.Length; i++) {
                if (Mathf.Abs(shades[i] - shades[i - 1]) > 0.15f)
                    transitions++;
            }

            return transitions;
        }
    }
}