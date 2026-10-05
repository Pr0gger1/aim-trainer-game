using System;
using System.IO;
using AimTrainer.Data;
using AimTrainer.Scoring;
using AimTrainer.Targets;
using AimTrainer.UI;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Editor.AimTrainer {
    /// <summary>
    ///     Генерация игрового контента: спрайты, оружие, улучшения, бонусы и 25 уровней.
    ///     Всё это — данные, а не код, поэтому баланс меняется без пересборки сцен.
    /// </summary>
    public static class ContentGenerator {
        private const string ConfigRoot = "Assets/Resources/Config";

        /// <summary>Папка со сгенерированными спрайтами. Путь используется и в тестах.</summary>
        public const string GeneratedSpriteFolder = "Assets/Resources/Sprites";

        /// <summary>Папка со сгенерированными префабами.</summary>
        public const string GeneratedPrefabFolder = "Assets/Resources/Prefabs";

        /// <summary>Путь префаба мишени. Читается из кода, поэтому проверяется тестом.</summary>
        public const string TargetPrefabPath = GeneratedPrefabFolder + "/Target.prefab";

        /// <summary>Путь того же префаба для Resources.Load.</summary>
        public const string TargetPrefabResourcePath = "Prefabs/Target";

        private const int LevelCount = 25;
        private const int ReferenceCombo = 10;

        private static readonly string[] LevelTitles = {
            "Первый выстрел",
            "Разминка",
            "Точность",
            "Горячая",
            "Стена мишеней",
            "Первые движения",
            "Маятник",
            "Орбита",
            "Скорость",
            "Метеор",
            "Вспышка",
            "Исчезающий",
            "Быстрая реакция",
            "Мгновение",
            "Испытание реакции",
            "Двойной",
            "Смешанный",
            "Поток",
            "Каскад",
            "Перекрёсток",
            "Предел",
            "Буря",
            "Эксперт",
            "Синтез",
            "Совершенство"
        };

        [MenuItem("Tools/Aim Trainer/Generate Content", priority = 0)]
        public static void GenerateAll() {
            EnsureFolders();

            GenerateSprites();
            GenerateTargetPrefab();
            WeaponDefinition[] weapons = GenerateWeapons();
            UpgradeDefinition[] upgrades = GenerateUpgrades();
            BonusDefinition[] bonuses = GenerateBonuses();
            LevelDefinition[] levels = GenerateLevels();

            GenerateDatabase(weapons, upgrades, bonuses, levels);
            EnsureGameAssets();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[ContentGenerator] Контент готов: {weapons.Length} оружия, " +
                      $"{levels.Length} уровней, {upgrades.Length} улучшений, {bonuses.Length} бонуса.");
        }

        // ─── Спрайты ──────────────────────────────────────────────

        /// <summary>
        ///     Мишень и вспышка рисуются кодом: это гарантирует одинаковый вид
        ///     на всех платформах и отсутствие внешних зависимостей.
        /// </summary>
        private static void GenerateSprites() {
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
                        pixels[y * size + x] = new Color(0f, 0f, 0f, 0f);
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
                pixels[i] = Color.white;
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
                    pixels[y * size + x] = new Color(1f, 1f, 1f, falloff);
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

            Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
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

        // ─── Префаб мишени ────────────────────────────────────────

        /// <summary>
        ///     Мишень собирается как префаб, а не в коде спавна. Состав объекта
        ///     (коллайдер, движение, отрисовка) задаётся RequireComponent на самом
        ///     Target, поэтому префаб достаточно дополнить спрайтом и сортировкой.
        /// </summary>
        private static void GenerateTargetPrefab() {
            Directory.CreateDirectory(GeneratedPrefabFolder);

            var host = new GameObject("Target");

            try {
                // Порядок важен: Target тянет за собой остальные компоненты через
                // RequireComponent, а спрайт нужен всем, кто на него смотрит.
                host.AddComponent<SpriteRenderer>();
                host.AddComponent<Target>();

                SpriteRenderer renderer = host.GetComponent<SpriteRenderer>();
                renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                    $"{GeneratedSpriteFolder}/TargetDisc.png");
                renderer.sortingOrder = 1;

                PrefabUtility.SaveAsPrefabAsset(host, TargetPrefabPath);
            }
            finally {
                Object.DestroyImmediate(host);
            }
        }

        // ─── Оружие ───────────────────────────────────────────────

        private static WeaponDefinition[] GenerateWeapons() {
            WeaponDefinition[] weapons = {
                CreateWeapon("pistol", "Пистолет",
                    "Сбалансированное оружие: небольшая отдача и средняя скорострельность.",
                    0, 0, 0.28f, false, 12, 1.1f, 0.6f, 1, 1.2f, 1.0f, "#FF8A2A"),
                CreateWeapon("rifle", "Автомат",
                    "Высокая скорострельность и большой магазин ценой заметного разброса.",
                    1, 1500, 0.085f, true, 30, 1.8f, 2.6f, 1, 0.9f, 0.85f, "#4FD08A"),
                CreateWeapon("shotgun", "Дробовик",
                    "Несколько поражающих элементов за выстрел и большой разброс. Бьёт по площади.",
                    2, 4500, 0.75f, false, 6, 2.2f, 7f, 8, 3.2f, 0.7f, "#FF5A5A"),
                CreateWeapon("sniper", "Снайперская винтовка",
                    "Высокая точность и усиленный множитель очков при ограниченном боезапасе.",
                    3, 9000, 1.05f, false, 5, 2.6f, 0.05f, 1, 4.5f, 1.7f, "#7AA2FF")
            };

            return SaveAll(weapons, $"{ConfigRoot}/Weapons");
        }

        private static WeaponDefinition CreateWeapon(string id, string name, string description, int order,
            int unlockScore, float fireInterval, bool automatic, int magazine, float reload, float spread,
            int pellets, float recoil, float scoreMultiplier, string tint) {
          
            WeaponDefinition weapon = ScriptableObject.CreateInstance<WeaponDefinition>();
            weapon.name = $"Weapon_{id}";
            weapon.id = id;
            weapon.displayName = name;
            weapon.description = description;
            weapon.order = order;
            weapon.unlockScore = unlockScore;
            weapon.fireInterval = fireInterval;
            weapon.automatic = automatic;
            weapon.magazineSize = magazine;
            weapon.reloadTime = reload;
            weapon.spreadDegrees = spread;
            weapon.pellets = pellets;
            weapon.recoilDegrees = recoil;
            weapon.scoreMultiplier = scoreMultiplier;
            weapon.crosshairSpread = Mathf.Clamp(spread / 20f, 0.02f, 0.35f);
            weapon.tint = UiTheme.Hex(tint);
            
            return weapon;
        }

        // ─── Улучшения ────────────────────────────────────────────

        private static UpgradeDefinition[] GenerateUpgrades() {
            UpgradeDefinition[] upgrades = {
                CreateUpgrade("spread", "Стабильность", UpgradeEffectType.WeaponSpread, 0,
                    "Уменьшает разброс оружия: точнее попадания на большой дистанции.",
                    new[] {
                        150, 300, 520, 820, 1200
                    }, new[] {
                        0.12f, 0.14f, 0.16f, 0.18f, 0.20f
                    }, "#7AA2FF"),
                CreateUpgrade("magazine", "Увеличенный магазин", UpgradeEffectType.MagazineSize, 1,
                    "Добавляет патроны в магазин. Меньше перезарядок — больше выстрелов в бою.",
                    new[] {
                        130, 260, 430, 660, 980
                    }, new[] {
                        0.1f, 0.1f, 0.1f, 0.1f, 0.1f
                    }, "#4FD08A"),
                CreateUpgrade("reload", "Быстрая перезарядка", UpgradeEffectType.ReloadSpeed, 2,
                    "Сокращает время перезарядки оружия.",
                    new[] {
                        140, 280, 460, 700, 1050
                    }, new[] {
                        0.1f, 0.1f, 0.1f, 0.1f, 0.1f
                    }, "#FFC44D"),
                CreateUpgrade("combo", "Комбо-множитель", UpgradeEffectType.ComboMultiplier, 3,
                    "Повышает множитель очков за серию успешных попаданий.",
                    new[] {
                        300, 620, 1050, 1650
                    }, new[] {
                        0.05f, 0.05f, 0.05f, 0.05f
                    }, "#FF8A2A"),
                CreateUpgrade("score", "Опытный стрелок", UpgradeEffectType.ScoreGain, 4,
                    "Увеличивает базовое количество очков за каждое попадание.",
                    new[] {
                        200, 420, 700, 1050, 1500
                    }, new[] {
                        0.08f, 0.10f, 0.12f, 0.14f, 0.16f
                    }, "#FFD166"),
                CreateUpgrade("slowmo", "Замедление мишеней", UpgradeEffectType.TargetSpeed, 5,
                    "Мишени движутся медленнее на всём уровне, включая бонус Slow Motion.",
                    new[] {
                        260, 640, 1300
                    }, new[] {
                        0.1f, 0.1f, 0.1f
                    }, "#5AC8FA"),
                CreateUpgrade("extra_time", "Запас времени", UpgradeEffectType.LevelTime, 6,
                    "Добавляет секунды к длительности каждого уровня.",
                    new[] {
                        220, 560, 1200
                    }, new[] {
                        0.5f, 0.5f, 0.5f
                    }, "#FF9F6B")
            };

            return SaveAll(upgrades, $"{ConfigRoot}/Upgrades");
        }

        private static UpgradeDefinition CreateUpgrade(string id, string name, UpgradeEffectType effect, int order,
            string description, int[] costs, float[] values, string color) {
            UpgradeDefinition upgrade = ScriptableObject.CreateInstance<UpgradeDefinition>();
            upgrade.name = $"Upgrade_{id}";
            upgrade.id = id;
            upgrade.displayName = name;
            upgrade.effect = effect;
            upgrade.order = order;
            upgrade.description = description;
            upgrade.costs = costs;
            upgrade.values = values;
            upgrade.maxLevel = costs.Length;
            upgrade.iconColor = UiTheme.Hex(color);
            return upgrade;
        }

        // ─── Бонусы ───────────────────────────────────────────────

        private static BonusDefinition[] GenerateBonuses() {
            BonusDefinition[] bonuses = {
                CreateBonus("double_score", "Double Score", BonusType.DoubleScore,
                    8f, 2f, 0.25f, 1, "#FFC44D"),
                CreateBonus("slow_motion", "Slow Motion", BonusType.SlowMotion,
                    8f, 2f, 0.35f, 1, "#5AC8FA"),
                CreateBonus("precision", "Precision Bonus", BonusType.PrecisionBonus,
                    6f, 0.25f, 0.5f, 1, "#B98CFF"),
                CreateBonus("extra_time", "Extra Time", BonusType.ExtraTime,
                    0f, 5f, 0.65f, 1, "#4FD08A")
            };

            return SaveAll(bonuses, $"{ConfigRoot}/Bonuses");
        }

        private static BonusDefinition CreateBonus(string id, string name, BonusType type,
            float duration, float magnitude, float unlockAfter, int activations, string color) {
            BonusDefinition bonus = ScriptableObject.CreateInstance<BonusDefinition>();
            bonus.name = $"Bonus_{id}";
            bonus.id = id;
            bonus.displayName = name;
            bonus.type = type;
            bonus.duration = duration;
            bonus.magnitude = magnitude;
            bonus.unlockAfterFraction = unlockAfter;
            bonus.maxActivationsPerLevel = activations;
            bonus.color = UiTheme.Hex(color);
            return bonus;
        }

        // ─── Уровни ───────────────────────────────────────────────

        /// <summary>
        ///     Уровни строятся по общей формуле сложности: параметры плавно
        ///     ухудшаются от первого к двадцать пятому (раздел 11 ТЗ).
        /// </summary>
        private static LevelDefinition[] GenerateLevels() {
            LevelDefinition[] levels = new LevelDefinition[LevelCount];

            for (int i = 0; i < LevelCount; i++) {
                int number = i + 1;
                float difficulty = LevelCount > 1 ? i / (float)(LevelCount - 1) : 0f;

                LevelDefinition level = ScriptableObject.CreateInstance<LevelDefinition>();
                level.name = $"Level_{number:00}";
                level.number = number;
                level.title = LevelTitles[i];
                level.zone = ZoneFor(i);
                level.type = TypeFor(level.zone);

                level.targetCount = Mathf.RoundToInt(Mathf.Lerp(8f, 20f, difficulty));
                level.targetSize = Mathf.Round(Mathf.Lerp(0.95f, 0.38f, difficulty) * 100f) / 100f;
                level.duration = Mathf.Round(Mathf.Lerp(60f, 50f, difficulty));
                level.moveSpeed = Mathf.Round(Mathf.Lerp(1.4f, 6.6f, difficulty) * 10f) / 10f;
                level.moveAmplitude = Mathf.Round(Mathf.Lerp(1.5f, 3.5f, difficulty) * 10f) / 10f;
                level.orbitRadius = Mathf.Round(Mathf.Lerp(1.2f, 2.6f, difficulty) * 10f) / 10f;
                level.orbitSpeed = Mathf.Round(Mathf.Lerp(1.4f, 3.2f, difficulty) * 10f) / 10f;
                // Время жизни есть только там, где мишень обязана исчезать сама.
                // У статичных и движущихся испытаний мишень живёт до поражения.
                level.targetLifetime = HasLifetime(level.type)
                    ? Mathf.Round(Mathf.Lerp(2.4f, 1.3f, difficulty) * 10f) / 10f
                    : 0f;
                level.spawnInterval = Mathf.Round(Mathf.Lerp(1.1f, 0.55f, difficulty) * 100f) / 100f;
                level.maxConcurrent = Mathf.Clamp(2 + Mathf.RoundToInt(difficulty * 4f), 2, 6);
                level.minAccuracy = Mathf.Round(Mathf.Lerp(25f, 55f, difficulty));
                level.shotLimit = ShotLimitFor(i);
                level.requireSequenceOrder = number >= 21;

                level.motion = MotionFor(level.zone, i);
                if (level.motion == TargetMotionKind.None)
                    level.moveSpeed = 0f;

                ApplyStageColors(level);

                level.spawnCenter = new Vector3(0f, 1.8f, 7f);
                level.spawnExtents = new Vector3(7f, 1.7f, 1.2f);
                level.minTargetDistance = Mathf.Round(Mathf.Lerp(1.4f, 2.2f, difficulty) * 10f) / 10f;
                level.baseTargetScore = 100;

                ApplyStarThresholds(level);

                levels[i] = level;
            }

            return SaveAll(levels, $"{ConfigRoot}/Levels");
        }

        private static LevelZone ZoneFor(int index) {
            return (LevelZone)Mathf.Clamp(index / 5, 0, 4);
        }

        /// <summary>Самостоятельное исчезновение нужно только исчезающим и комбинированным мишеням.</summary>
        private static bool HasLifetime(LevelType type) {
            return type is LevelType.Vanishing or LevelType.Combined;
        }

        private static LevelType TypeFor(LevelZone zone) {
            switch (zone) {
                case LevelZone.Training: return LevelType.Static;
                case LevelZone.Motion: return LevelType.Moving;
                case LevelZone.Reaction: return LevelType.Vanishing;
                default: return LevelType.Combined;
            }
        }

        /// <summary>Траектории усложняются от уровня к уровню внутри зоны.</summary>
        private static TargetMotionKind MotionFor(LevelZone zone, int index) {
            switch (zone) {
                case LevelZone.Training:
                    return TargetMotionKind.None;

                case LevelZone.Motion: {
                    TargetMotionKind[] motions = {
                        TargetMotionKind.Linear, TargetMotionKind.Sine, TargetMotionKind.Orbit, TargetMotionKind.Bounce, TargetMotionKind.Chase
                    };
                    return motions[Mathf.Clamp(index - 5, 0, motions.Length - 1)];
                }

                case LevelZone.Reaction:
                    return index % 2 == 0 ? TargetMotionKind.None : TargetMotionKind.Linear;

                default:
                    return index % 2 == 0 ? TargetMotionKind.Linear : TargetMotionKind.Orbit;
            }
        }

        /// <summary>Первые уровни зоны дают неограниченный боезапас, дальше он ограничен.</summary>
        private static int ShotLimitFor(int index) {
            if (index % 5 < 2)
                return 0;

            int[] limits = {
                32, 30, 26, 24, 20, 18, 16
            };
            int step = Mathf.Min(limits.Length - 1, index / 5);
            return limits[step];
        }

        private static void ApplyStageColors(LevelDefinition level) {
            switch (level.zone) {
                case LevelZone.Training:
                    // Спрайт мишени сам по себе белый с тёмными кольцами, поэтому
                    // зона тренировки красится в белый: иначе оранжевый перекрашивал
                    // мишень целиком и кольца теряли контраст.
                    level.targetColor = UiTheme.Hex("#FFFFFF");
                    level.accentColor = UiTheme.Hex("#D9D9D9");
                    break;
                case LevelZone.Motion:
                    level.targetColor = UiTheme.Hex("#4FD08A");
                    level.accentColor = UiTheme.Hex("#8AF0BB");
                    break;
                case LevelZone.Reaction:
                    level.targetColor = UiTheme.Hex("#FF5A5A");
                    level.accentColor = UiTheme.Hex("#FF9C9C");
                    break;
                case LevelZone.Combined:
                    level.targetColor = UiTheme.Hex("#7AA2FF");
                    level.accentColor = UiTheme.Hex("#B4CBFF");
                    break;
                default:
                    level.targetColor = UiTheme.Hex("#B98CFF");
                    level.accentColor = UiTheme.Hex("#D9C2FF");
                    break;
            }
        }

        /// <summary>
        ///     Пороги звёзд считаются по той же формуле, что и начисление очков,
        ///     поэтому звёзды достижимы честной игрой с любым оружием.
        /// </summary>
        private static void ApplyStarThresholds(LevelDefinition level) {
            float hitValue = level.baseTargetScore
                             * ScoreManager.TypeFactorFor(level.type)
                             * ScoreManager.SizeFactorFor(level.targetSize)
                             * ComboRules.MultiplierFor(ReferenceCombo);

            level.scoreOneStar = Mathf.RoundToInt(level.targetCount * 0.40f * hitValue);
            level.scoreTwoStars = Mathf.RoundToInt(level.targetCount * 0.68f * hitValue);
            level.scoreThreeStars = Mathf.RoundToInt(level.targetCount * 0.95f * hitValue);
            level.SanitizeThresholds();
        }

        // ─── База данных ──────────────────────────────────────────

        private static void GenerateDatabase(WeaponDefinition[] weapons, UpgradeDefinition[] upgrades,
            BonusDefinition[] bonuses, LevelDefinition[] levels) {
            AssetDatabase.DeleteAsset($"{ConfigRoot}/GameDatabase.asset");

            GameDatabase database = ScriptableObject.CreateInstance<GameDatabase>();
            database.weapons = weapons;
            database.upgrades = upgrades;
            database.bonuses = bonuses;
            database.levels = levels;
            database.starsPerLevel = 3;
            database.creditsPerStar = 60;
            database.creditsForRecord = 40;

            AssetDatabase.CreateAsset(database, $"{ConfigRoot}/GameDatabase.asset");
        }

        /// <summary>
        ///     Создаёт пустой объект подключённых ассетов, если его ещё нет.
        ///     Пока ассеты не добавлены, все поля остаются пустыми и игра
        ///     использует сгенерированные замены.
        /// </summary>
        private static void EnsureGameAssets() {
            const string path = "Assets/Resources/Config/GameAssets.asset";

            if (AssetDatabase.LoadAssetAtPath<GameAssets>(path) != null)
                return;

            GameAssets assets = ScriptableObject.CreateInstance<GameAssets>();
            AssetDatabase.CreateAsset(assets, path);
        }

        // ─── Общие помощники ──────────────────────────────────────

        private static T[] SaveAll<T>(T[] assets, string folder) where T : ScriptableObject {
            Directory.CreateDirectory(folder);

            foreach (string guid in AssetDatabase.FindAssets("t:Object", new[] {
                    folder
                }))
                AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));

            for (int i = 0; i < assets.Length; i++)
                AssetDatabase.CreateAsset(assets[i], $"{folder}/{assets[i].name}.asset");

            return assets;
        }

        private static void EnsureFolders() {
            Directory.CreateDirectory(GeneratedSpriteFolder);
            Directory.CreateDirectory(GeneratedPrefabFolder);
            AssetDatabase.Refresh();
        }
    }
}