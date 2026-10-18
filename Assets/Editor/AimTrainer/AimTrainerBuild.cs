using System.Collections.Generic;
using System.IO;
using AimTrainer.Core;
using AimTrainer.EditorTools;
using Editor.AimTrainer.Content;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Editor.AimTrainer {
    /// <summary>
    ///     Единая точка пересборки проекта: контент, сцены и настройки сборки.
    ///     Позволяет воспроизвести все игровые ресурсы одной командой меню.
    /// </summary>
    public static class AimTrainerBuild {
        /// <summary>Порядок сцен в приложении и в настройках сборки.</summary>
        public static readonly string[] SceneOrder = {
            SceneNames.MainMenu, SceneNames.LevelMap, SceneNames.Arsenal, SceneNames.Upgrades, SceneNames.Settings, SceneNames.Game, SceneNames.Results
        };

        /// <summary>
        ///     Сцены, которые собираются из кода. Игровая сцена в списке отсутствует
        ///     намеренно: она статична, не зависит от описаний уровней и правится
        ///     руками в редакторе, поэтому её сборка только мешала бы.
        /// </summary>
        [MenuItem("Tools/Aim Trainer/Rebuild Everything", priority = -10)]
        public static void RebuildEverything() {
            ContentGenerator.GenerateAll();

            // Подключение внешних паков идёт после генерации: GenerateAll пересоздаёт
            // описания оружия и без этого стирает ссылки на модели и вспышки.
            AssetCatalog.Collect();

            MenuSceneComposer.RebuildAll();
            ResultsSceneComposer.Build();
            RegisterScenes();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[AimTrainerBuild] Проект полностью пересобран.");
        }

        /// <summary>Регистрирует сцены в настройках сборки в правильном порядке.</summary>
        [MenuItem("Tools/Aim Trainer/Register Scenes In Build", priority = 90)]
        public static void RegisterScenes() {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(SceneOrder.Length);

            foreach (string sceneName in SceneOrder) {
                string path = $"{SceneComposer.ScenesFolder}/{sceneName}.unity";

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