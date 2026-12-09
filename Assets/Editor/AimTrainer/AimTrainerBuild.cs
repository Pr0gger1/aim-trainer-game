using System.Collections.Generic;
using System.IO;
using AimTrainer.Core;
using AimTrainer.Foundation;
using Editor.AimTrainer.Content;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Editor.AimTrainer {
    /// <summary>
    ///     Пересборка контента и настроек сборки. Сцены лежат готовыми ассетами
    ///     и правятся руками, поэтому инструмент их не трогает.
    /// </summary>
    public static class AimTrainerBuild {
        /// <summary>Папка готовых сцен.</summary>
        public const string ScenesFolder = "Assets/Scenes";

        /// <summary>Порядок сцен в приложении и в настройках сборки.</summary>
        public static readonly string[] SceneOrder = {
            GameScene.MainMenu, GameScene.LevelMap, GameScene.Arsenal, GameScene.Upgrades, GameScene.Settings, GameScene.Game, GameScene.Results
        };

        /// <summary>
        ///     Пересобирает контент, подключает внешние ассеты и обновляет список
        ///     сцен в настройках сборки. Сами сцены не пересобираются.
        /// </summary>
        [MenuItem("Tools/Aim Trainer/Rebuild Content", priority = -10)]
        public static void RebuildContent() {
            ContentGenerator.GenerateAll();

            // Подключение внешних паков идёт после генерации: GenerateAll пересоздаёт
            // описания оружия и без этого стирает ссылки на модели и вспышки.
            AssetCatalog.Collect();

            RegisterScenes();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[AimTrainerBuild] Контент и настройки сборки пересобраны; сцены не тронуты.");
        }

        /// <summary>Регистрирует сцены в настройках сборки в правильном порядке.</summary>
        [MenuItem("Tools/Aim Trainer/Register Scenes In Build", priority = 90)]
        public static void RegisterScenes() {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(SceneOrder.Length);

            foreach (string sceneName in SceneOrder) {
                string path = $"{ScenesFolder}/{sceneName}.unity";

                if (File.Exists(path))
                    scenes.Add(new EditorBuildSettingsScene(path, true));
                else
                    Debug.LogWarning($"[AimTrainerBuild] Сцена не найдена: {path}");
            }

            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"[AimTrainerBuild] Зарегистрировано сцен: {scenes.Count}.");
        }

        [MenuItem("Tools/Aim Trainer/Build Windows Player", priority = 91)]
        public static void BuildWindows() {
            RegisterScenes();

            BuildPlayerOptions options = new BuildPlayerOptions {
                scenes = GetEnabledScenes(),
                locationPathName = "Builds/Windows/AimTrainer.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[AimTrainerBuild] Сборка Windows: {report.summary.result}, " +
                      $"ошибок: {report.summary.totalErrors}.");
        }

        private static string[] GetEnabledScenes() {
            List<string> paths = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes) {
                if (scene.enabled)
                    paths.Add(scene.path);
            }
            return paths.ToArray();
        }
    }
}