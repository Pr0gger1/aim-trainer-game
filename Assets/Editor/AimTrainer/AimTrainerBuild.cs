using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace AimTrainer.EditorTools
{
    /// <summary>
    /// Единая точка пересборки проекта: контент, сцены и настройки сборки.
    /// Позволяет воспроизвести все игровые ресурсы одной командой меню.
    /// </summary>
    public static class AimTrainerBuild
    {
        /// <summary>Порядок сцен в приложении и в настройках сборки.</summary>
        public static readonly string[] SceneOrder =
        {
            Core.SceneNames.MainMenu,
            Core.SceneNames.LevelMap,
            Core.SceneNames.Arsenal,
            Core.SceneNames.Upgrades,
            Core.SceneNames.Settings,
            Core.SceneNames.Game,
            Core.SceneNames.Results
        };

        [MenuItem("Tools/Aim Trainer/Rebuild Everything", priority = -10)]
        public static void RebuildEverything()
        {
            ContentGenerator.GenerateAll();

            // Подключение внешних паков идёт после генерации: GenerateAll пересоздаёт
            // описания оружия и без этого стирает ссылки на модели и вспышки.
            AssetCatalog.Collect();

            MenuSceneComposer.RebuildAll();
            GameSceneComposer.Build();
            ResultsSceneComposer.Build();
            RegisterScenes();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[AimTrainerBuild] Проект полностью пересобран.");
        }

        /// <summary>Регистрирует сцены в настройках сборки в правильном порядке.</summary>
        [MenuItem("Tools/Aim Trainer/Register Scenes In Build", priority = 90)]
        public static void RegisterScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>(SceneOrder.Length);

            foreach (string sceneName in SceneOrder)
            {
                string path = $"{SceneComposer.ScenesFolder}/{sceneName}.unity";

                if (System.IO.File.Exists(path))
                    scenes.Add(new EditorBuildSettingsScene(path, true));
                else
                    Debug.LogWarning($"[AimTrainerBuild] Сцена не найдена: {path}");
            }

            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"[AimTrainerBuild] Зарегистрировано сцен: {scenes.Count}.");
        }

        [MenuItem("Tools/Aim Trainer/Build Windows Player", priority = 91)]
        public static void BuildWindows()
        {
            RegisterScenes();

            var options = new BuildPlayerOptions
            {
                scenes = GetEnabledScenes(),
                locationPathName = "Builds/Windows/AimTrainer.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[AimTrainerBuild] Сборка Windows: {report.summary.result}, " +
                      $"ошибок: {report.summary.totalErrors}.");
        }

        private static string[] GetEnabledScenes()
        {
            var paths = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                    paths.Add(scene.path);
            }
            return paths.ToArray();
        }
    }
}