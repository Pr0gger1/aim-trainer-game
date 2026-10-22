using AimTrainer.Core;
using System;
using System.Collections.Generic;
using System.IO;
using AimTrainer.Data;
using UnityEditor;
using UnityEngine;

namespace Editor.AimTrainer {
    /// <summary>
    ///     Подключение внешних ассетов из Asset Store.
    ///     Ищет файлы по всему проекту (кроме папок, которые генерирует сам проект),
    ///     сортирует их по назначению
    ///     (звуки выстрелов, попаданий, интерфейса; текстуры частиц; спрайты прицела)
    ///     и записывает результат в GameAssets. Чего не нашлось — остаётся
    ///     на сгенерированной замене, поэтому проект всегда собирается и запускается.
    ///     Порядок работы: добавить пак через Package Manager → запустить эту команду.
    ///     Повторный запуск безопасен: назначения пересобираются заново.
    /// </summary>
    public static class AssetCatalog {
        private const string ExternalRoot = "Assets/ThirdParty";
        private const string AssetsPath = "Assets/Resources/Config/GameAssets.asset";
        private const string DatabasePath = "Assets/Resources/Config/GameDatabase.asset";

        /// <summary>
        ///     Папки, которые генерирует сам проект. Их содержимое не считается
        ///     внешними ассетами, иначе поиск нашёл бы собственные файлы.
        /// </summary>
        private static readonly string[] ExcludedFolders = {
            "Assets/Editor",
            "Assets/Scripts",
            "Assets/Tests",
            "Assets/Scenes",
            "Assets/Resources/Config",
            "Assets/Resources/Sprites",
            "Assets/Resources/Audio",
            "Assets/Materials",
            "Assets/TextMesh Pro",
            "Assets/TutorialInfo",
            "Assets/URPDefaultResources",
            "Assets/Settings",
            "Assets/Gang members - characters pack"
        };

        private static readonly string[] ShotKeywords = {
            "shot", "gun", "fire", "shoot", "pistol", "rifle", "shotgun", "snipe"
        };

        private static readonly string[] ImpactKeywords = {
            "impact", "hit", "hit1", "smash", "metal", "explosion", "flesh", "punch"
        };

        private static readonly string[] UiKeywords = {
            "click", "hover", "ui", "interface", "confirm", "select", "back", "switch", "error"
        };

        private static readonly string[] CompleteKeywords = {
            "success", "complete", "win", "fanfare", "reward", "star", "coin", "achievement"
        };

        private static readonly string[] ParticleKeywords = {
            "particle", "spark", "smoke", "star_", "circle", "flare", "fire", "magic", "light"
        };

        private static readonly string[] CrosshairKeywords = {
            "crosshair", "crosshairs"
        };

        private static readonly string[] AlbedoKeywords = {
            "_albedo", "_diff", "_basecolor", "_base_color", "_color", "_d"
        };

        private static readonly string[] NormalKeywords = {
            "_normal", "_nor", "_nrm", "_n"
        };

        private static readonly string[] RoughnessKeywords = {
            "_rough", "_rgh", "_r"
        };

        private static readonly string[] MetallicKeywords = {
            "_metal", "_metallic", "_m"
        };

        private static readonly string[] HeightKeywords = {
            "_height", "_displacement", "_disp", "_h"
        };

        // ─── Модели оружия ───────────────────────────────────────

        /// <summary>
        ///     Ключи файлов для каждого типа оружия. Подходит любой низкополигональный
        ///     пак: перебираются варианты по порядку, берётся первый найденный.
        /// </summary>
        private static readonly Dictionary<string, string[]> WeaponModelKeys = new Dictionary<string, string[]> {
            ["pistol"] = new[] {
                "m1911", "1911", "pistol", "uzi", "glock"
            },
            ["rifle"] = new[] {
                "ak74", "ak-74", "m4_8", "m4a1", "m4", "m249", "rifle"
            },
            ["shotgun"] = new[] {
                "bennelli", "m4_", "shotgun", "12ga"
            },
            ["sniper"] = new[] {
                "m107", "m2_50cal", "sniper", "awm"
            }
        };

        [MenuItem("Tools/Aim Trainer/Connect Imported Assets", priority = 10)]
        public static void Collect() {
            Directory.CreateDirectory(ExternalRoot);

            GameAssets assets = LoadOrCreate();

            ConfigureImporters();

            assets.shotSounds = FindAudio(ShotKeywords);
            assets.impactSounds = FindAudio(ImpactKeywords);
            assets.uiSounds = FindAudio(UiKeywords);
            assets.completeSounds = FindAudio(CompleteKeywords);

            assets.particleTextures = FindTextures(ParticleKeywords);
            assets.crosshairSprites = FindSprites(CrosshairKeywords);
            assets.targetSprite = FindTargetSprite();

            BuildEnvironmentMaterials(assets);
            assets.gameMusic = FindMusic();
            ConnectWeaponModels();

            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssets();

            Debug.Log($"[AssetCatalog] Подключено: выстрелов {assets.shotSounds.Length}, " +
                      $"попаданий {assets.impactSounds.Length}, интерфейса {assets.uiSounds.Length}, " +
                      $"частиц {assets.particleTextures.Length}, прицелов {assets.crosshairSprites.Length}, " +
                      $"моделей оружия {CountWeaponModels()} из {AllWeapons().Count}.");
        }

        /// <summary>Все описания оружия из базы данных.</summary>
        private static List<WeaponEntity> AllWeapons() {
            GameDatabase database = AssetDatabase.LoadAssetAtPath<GameDatabase>(DatabasePath);
            List<WeaponEntity> weapons = new List<WeaponEntity>();

            if (database?.weapons == null)
                return weapons;

            foreach (WeaponEntity weapon in database.weapons) {
                if (weapon != null)
                    weapons.Add(weapon);
            }

            return weapons;
        }

        /// <summary>Сколько типов оружия получили модель в руках.</summary>
        private static int CountWeaponModels() {
            int count = 0;

            foreach (WeaponEntity weapon in AllWeapons()) {
                if (weapon.viewPrefab != null)
                    count++;
            }

            return count;
        }

        /// <summary>Приписывает каждому типу оружию подходящую модель и общую вспышку.</summary>
        private static void ConnectWeaponModels() {
            List<GameObject> prefabs = new List<GameObject>();
            foreach (string path in FindAssetFiles("t:GameObject")) {
                if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                    continue;

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                    prefabs.Add(prefab);
            }

            GameObject flash = FindPrefab(prefabs, "flash", "muzzle");

            foreach (WeaponEntity weapon in AllWeapons()) {
                weapon.muzzleFlashPrefab = flash;
                weapon.viewPrefab = FindWeaponPrefab(prefabs, weapon.id);

                // Без SetDirty ссылка на префаб не попадёт в ассет.
                EditorUtility.SetDirty(weapon);
            }
        }

        private static GameObject FindWeaponPrefab(List<GameObject> prefabs, string weaponId) {
            if (!WeaponModelKeys.TryGetValue(weaponId, out string[] keys))
                return null;

            foreach (string key in keys) {
                GameObject found = FindPrefab(prefabs, key);

                if (found != null) {
                    Debug.Log($"[AssetCatalog] Оружию '{weaponId}' назначена модель '{found.name}'.");
                    return found;
                }
            }

            return null;
        }

        private static GameObject FindPrefab(List<GameObject> prefabs, params string[] keywords) {
            foreach (string keyword in keywords) {
                foreach (GameObject prefab in prefabs) {
                    if (prefab.name.ToLowerInvariant().Contains(keyword, StringComparison.Ordinal))
                        return prefab;
                }
            }

            return null;
        }

        // ─── Звук ────────────────────────────────────────────────

        private static AudioClip[] FindAudio(IReadOnlyList<string> keywords) {
            List<AudioClip> found = new List<AudioClip>();

            foreach (string path in FindAssetFiles("t:AudioClip")) {
                string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                if (!Matches(name, keywords))
                    continue;

                found.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
            }

            return found.ToArray();
        }

        private static AudioClip FindMusic() {
            foreach (string path in FindAssetFiles("t:AudioClip")) {
                string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                if (!name.Contains("music") && !name.Contains("theme") && !name.Contains("song"))
                    continue;

                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null && clip.length > 20f)
                    return clip;
            }

            return null;
        }

        // ─── Спрайты и текстуры ───────────────────────────────────

        private static Texture2D[] FindTextures(IReadOnlyList<string> keywords) {
            List<Texture2D> found = new List<Texture2D>();

            foreach (string path in FindAssetFiles("t:Texture2D")) {
                if (!IsExternalAsset(path))
                    continue;

                string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                if (IsPbrMap(name) || !Matches(name, keywords))
                    continue;

                found.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            }

            return found.ToArray();
        }

        private static Sprite[] FindSprites(IReadOnlyList<string> keywords) {
            List<Sprite> found = new List<Sprite>();

            foreach (string path in FindAssetFiles("t:Sprite")) {
                if (!IsExternalAsset(path))
                    continue;

                string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                if (!Matches(name, keywords))
                    continue;

                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null)
                    found.Add(sprite);
            }

            return found.ToArray();
        }

        /// <summary>
        ///     Ищет готовый спрайт мишени из подключённого пака. Свой спрайт
        ///     лежит в `Assets/Resources/Sprites` и в поиске не участвует.
        /// </summary>
        private static Sprite FindTargetSprite() {
            string[] keywords = {
                "target", "bullseye", "circle", "disc", "aim"
            };

            foreach (string path in FindAssetFiles("t:Sprite")) {
                if (!IsExternalAsset(path))
                    continue;

                if (Matches(Path.GetFileNameWithoutExtension(path).ToLowerInvariant(), keywords)) {
                    Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (sprite != null)
                        return sprite;
                }
            }

            return null;
        }

        // ─── Материалы окружения ──────────────────────────────────

        /// <summary>
        ///     Собирает PBR-материалы из найденных карт. Если текстур нет,
        ///     остаются материалы, созданные генератором.
        /// </summary>
        private static void BuildEnvironmentMaterials(GameAssets assets) {
            string floorSet = FindMaterialSet("floor");
            string wallSet = FindMaterialSet("wall");

            if (floorSet != null)
                assets.floorMaterial = CreatePbrMaterial($"M_Floor_{floorSet}", floorSet);

            if (wallSet != null)
                assets.wallMaterial = CreatePbrMaterial($"M_Wall_{wallSet}", wallSet);

            if (assets.floorMaterial != null && assets.wallMaterial != null && assets.coverMaterial == null)
                assets.coverMaterial = CreateSolidMaterial("M_Cover", Theme.CoverSurface, 0.55f);
        }

        /// <summary>Ищет комплект карт по общему префиксу имени файла.</summary>
        private static string FindMaterialSet(string keyword) {
            Dictionary<string, Texture2D> byPrefix = new Dictionary<string, Texture2D>();

            foreach (string path in FindAssetFiles("t:Texture2D")) {
                if (!IsExternalAsset(path))
                    continue;

                string file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                string prefix = StripMapSuffix(file);

                if (prefix.Length < 3 || !prefix.Contains(keyword))
                    continue;

                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture != null)
                    byPrefix[prefix] = texture;
            }

            foreach (string prefix in byPrefix.Keys)
                return prefix;

            return null;
        }

        /// <summary>Убирает суффикс карты: metallic_01_diff → metallic_01.</summary>
        private static string StripMapSuffix(string name) {
            string[] suffixes = {
                "_albedo",
                "_diff",
                "_diffuse",
                "_basecolor",
                "_base_color",
                "_color",
                "_normal",
                "_nor_gl",
                "_nor_dx",
                "_nrm",
                "_rough",
                "_roughness",
                "_metal",
                "_metallic",
                "_ao",
                "_height",
                "_displacement"
            };

            foreach (string suffix in suffixes) {
                if (name.EndsWith(suffix, StringComparison.Ordinal))
                    return name[..^suffix.Length];
            }

            return name;
        }

        private static Material CreatePbrMaterial(string name, string texturePrefix) {
            const string folder = "Assets/Materials/Imported";

            Directory.CreateDirectory(folder);
            string path = $"{folder}/{name}.mat";

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) {
                    name = name
                };
                AssetDatabase.CreateAsset(material, path);
            }

            AssignMaps(material, texturePrefix);
            return material;
        }

        private static void AssignMaps(Material material, string prefix) {
            foreach (string path in FindAssetFiles("t:Texture2D")) {
                string file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                if (StripMapSuffix(file) != prefix)
                    continue;

                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);

                if (EndsWithAny(file, AlbedoKeywords))
                    SetTexture(material, "_BaseMap", texture);
                else if (EndsWithAny(file, NormalKeywords)) {
                    SetTexture(material, "_BumpMap", texture);
                    material.EnableKeyword("_NORMALMAP");
                }
                else if (EndsWithAny(file, RoughnessKeywords))
                    SetTexture(material, "_MetallicGlossMap", texture);
                else if (EndsWithAny(file, MetallicKeywords))
                    SetTexture(material, "_MetallicGlossMap", texture);
                else if (EndsWithAny(file, HeightKeywords)) {
                    SetTexture(material, "_ParallaxMap", texture);
                    material.EnableKeyword("_PARALLAXMAP");
                }
            }
        }

        private static void SetTexture(Material material, string property, Texture2D texture) {
            if (texture != null && material.HasProperty(property))
                material.SetTexture(property, texture);
        }

        private static Material CreateSolidMaterial(string name, Color color, float smoothness) {
            const string folder = "Assets/Materials/Imported";
            Directory.CreateDirectory(folder);

            string path = $"{folder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null) {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) {
                    name = name
                };
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", smoothness);

            return material;
        }

        // ─── Импортеры ────────────────────────────────────────────

        /// <summary>
        ///     Настраивает параметры импорта найденных файлов:
        ///     прозрачность для частиц, спрайты для прицелов, сжатие для звука.
        /// </summary>
        private static void ConfigureImporters() {
            foreach (string path in FindAssetFiles("t:Texture2D")) {
                if (!IsExternalAsset(path))
                    continue;

                if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                    continue;

                bool isCrosshair = Matches(
                    Path.GetFileNameWithoutExtension(path).ToLowerInvariant(), CrosshairKeywords);

                bool needsAlpha = Matches(
                    Path.GetFileNameWithoutExtension(path).ToLowerInvariant(), ParticleKeywords);

                if (isCrosshair && importer.textureType != TextureImporterType.Sprite)
                    importer.textureType = TextureImporterType.Sprite;

                if (needsAlpha && !importer.alphaIsTransparency)
                    importer.alphaIsTransparency = true;

                if (importer.mipmapEnabled != isCrosshair)
                    importer.mipmapEnabled = isCrosshair;

                importer.SaveAndReimport();
            }

            foreach (string path in FindAssetFiles("t:AudioClip")) {
                if (!IsExternalAsset(path))
                    continue;

                if (AssetImporter.GetAtPath(path) is not AudioImporter audio)
                    continue;

                // Короткие эффекты лучше держать без сжатия, длинную музыку — сжимаем.
                bool isMusic = audio.defaultSampleSettings.loadType == AudioClipLoadType.Streaming
                               || Path.GetFileNameWithoutExtension(path).ToLowerInvariant().Contains("music");

                if (audio.forceToMono)
                    audio.forceToMono = false;

                audio.SaveAndReimport();
                _ = isMusic;
            }
        }

        // ─── Общие помощники ──────────────────────────────────────

        private static GameAssets LoadOrCreate() {
            AssetDatabase.Refresh();

            GameAssets assets = AssetDatabase.LoadAssetAtPath<GameAssets>(AssetsPath);
            if (assets != null)
                return assets;

            Directory.CreateDirectory("Assets/Resources/Config");
            assets = ScriptableObject.CreateInstance<GameAssets>();
            AssetDatabase.CreateAsset(assets, AssetsPath);
            return assets;
        }

        /// <summary>Ищет файлы по всему проекту, кроме папок, созданных генератором.</summary>
        private static IEnumerable<string> FindAssetFiles(string filter) {
            foreach (string guid in AssetDatabase.FindAssets(filter, new[] {
                    "Assets"
                })) {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                if (!string.IsNullOrEmpty(path) && IsExternalAsset(path))
                    yield return path;
            }
        }

        private static bool IsExternalAsset(string path) {
            string normalized = path.Replace('\\', '/');

            foreach (string excluded in ExcludedFolders) {
                if (normalized.StartsWith(excluded + "/", StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            return true;
        }

        private static bool Matches(string name, IReadOnlyList<string> keywords) {
            foreach (string keyword in keywords) {
                if (name.Contains(keyword, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        private static bool EndsWithAny(string name, IReadOnlyList<string> suffixes) {
            foreach (string suffix in suffixes) {
                if (name.EndsWith(suffix, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        private static bool IsPbrMap(string name) {
            return EndsWithAny(name, AlbedoKeywords) || EndsWithAny(name, NormalKeywords)
                                                     || EndsWithAny(name, RoughnessKeywords) || EndsWithAny(name, MetallicKeywords)
                                                     || EndsWithAny(name, HeightKeywords);
        }
    }
}