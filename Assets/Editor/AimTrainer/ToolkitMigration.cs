using System.Collections.Generic;
using System.IO;
using AimTrainer.Core;
using AimTrainer.UI;
using AimTrainer.UI.Controllers;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Editor.AimTrainer {
    /// <summary>
    ///     Разовая миграция готовых сцен с uGUI на UI Toolkit.
    ///
    ///     Сцены собраны руками, поэтому инструмент не пересоздаёт их целиком:
    ///     он удаляет только слой интерфейса (Canvas, EventSystem и осиротевшие
    ///     контроллеры), а камеру, игрока, свет и игровые системы оставляет
    ///     на месте. Перед правкой каждый файл копируется в /tmp/opencode:
    ///     откат — это возврат файла, а не повторная сборка сцены.
    ///
    ///     Повторный запуск безопасен: уже добавленный объект UI пересобирается.
    /// </summary>
    public static class ToolkitMigration {
        private const string ScenesFolder = AimTrainerBuild.ScenesFolder;
        private const string BackupsFolder = "/tmp/opencode/scene_backup";
        private const string PanelPath = "Assets/UI/PanelSettings.asset";
        private const string ScreensFolder = "Assets/UI/Screens";
        private const string ComponentsFolder = "Assets/UI/Components";

        [MenuItem("Tools/Aim Trainer/Migrate Scenes To UI Toolkit", priority = 92)]
        public static void Migrate() {
            Directory.CreateDirectory(BackupsFolder);

            MigrateMainMenu();
            MigrateLevelMap();
            MigrateArsenal();
            MigrateUpgrades();
            MigrateSettings();
            MigrateResults();
            MigrateGame();

            AssetDatabase.SaveAssets();

            Debug.Log("[ToolkitMigration] Готово. Резервные копии сцен: " + BackupsFolder);
        }

        private static void MigrateMainMenu() {
            Scene scene = Prepare(SceneNames.MainMenu, "MainMenuScreen", out GameObject host);

            if (scene.IsValid()) {
                host.AddComponent<MainMenuController>();
                host.AddComponent<MenuAnimator>();
                Save(scene, SceneNames.MainMenu);
            }
        }

        private static void MigrateLevelMap() {
            Scene scene = Prepare(SceneNames.LevelMap, "LevelMapScreen", out GameObject host);

            if (!scene.IsValid())
                return;

            LevelMapController controller = host.AddComponent<LevelMapController>();
            SetTemplate(controller, "rowTemplate", $"{ComponentsFolder}/LevelRow.uxml");
            SetTemplate(controller, "zoneTemplate", $"{ComponentsFolder}/ZoneSection.uxml");
            Save(scene, SceneNames.LevelMap);
        }

        private static void MigrateArsenal() {
            Scene scene = Prepare(SceneNames.Arsenal, "ArsenalScreen", out GameObject host);

            if (!scene.IsValid())
                return;

            ArsenalController controller = host.AddComponent<ArsenalController>();
            SetTemplate(controller, "cardTemplate", $"{ComponentsFolder}/WeaponCard.uxml");
            Save(scene, SceneNames.Arsenal);
        }

        private static void MigrateUpgrades() {
            Scene scene = Prepare(SceneNames.Upgrades, "UpgradesScreen", out GameObject host);

            if (!scene.IsValid())
                return;

            UpgradesController controller = host.AddComponent<UpgradesController>();
            SetTemplate(controller, "rowTemplate", $"{ComponentsFolder}/UpgradeRow.uxml");
            Save(scene, SceneNames.Upgrades);
        }

        private static void MigrateSettings() {
            Scene scene = Prepare(SceneNames.Settings, "SettingsScreen", out GameObject host);

            if (!scene.IsValid())
                return;

            host.AddComponent<SettingsController>();
            Save(scene, SceneNames.Settings);
        }

        private static void MigrateResults() {
            Scene scene = Prepare(SceneNames.Results, "ResultsScreen", out GameObject host);

            if (!scene.IsValid())
                return;

            host.AddComponent<ResultsController>();
            Save(scene, SceneNames.Results);
        }

        private static void MigrateGame() {
            Scene scene = Prepare(SceneNames.Game, "HudScreen", out GameObject host);

            if (!scene.IsValid())
                return;

            // HUD, прицел и пауза живут в одном документе: так порядок отрисовки
            // задан деревом, а не настройками сортировки двух панелей.
            host.AddComponent<HudController>();
            host.AddComponent<CrosshairController>();
            host.AddComponent<PauseModeController>();
            Save(scene, SceneNames.Game);
        }

        /// <summary>
        ///     Экраны лежат в отдельных папках: Screens/MainMenu/MainMenuScreen.uxml.
        ///     Папка называется по экрану без суффикса Screen.
        /// </summary>
        private static string ScreenAssetPath(string treeName) {
            string folder = treeName.EndsWith("Screen")
                ? treeName.Substring(0, treeName.Length - "Screen".Length)
                : treeName;

            return $"{ScreensFolder}/{folder}/{treeName}.uxml";
        }

        /// <summary>
        ///     Открывает сцену, сохраняет копию, убирает слой uGUI и создаёт
        ///     объект UI с документом и назначенным деревом.
        /// </summary>
        private static Scene Prepare(string sceneName, string treeName, out GameObject host) {
            host = null;

            string path = $"{ScenesFolder}/{sceneName}.unity";

            if (!File.Exists(path)) {
                Debug.LogError($"[ToolkitMigration] Нет сцены {path}.");
                return default;
            }

            string backup = $"{BackupsFolder}/{sceneName}.unity";

            if (!File.Exists(backup))
                File.Copy(path, backup);

            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            List<string> removed = RemoveLegacyUi(scene);

            // Ассеты грузятся после открытия сцены: при загрузке сцены Unity
            // выгружает объекты, на которые никто не ссылается, и загруженный
            // заранее PanelSettings превратился бы в «null» к моменту назначения.
            PanelSettings panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);

            if (panel == null) {
                Debug.LogError($"[ToolkitMigration] Нет {PanelPath}.");
                return default;
            }

            VisualTreeAsset tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                ScreenAssetPath(treeName));

            if (tree == null) {
                Debug.LogError($"[ToolkitMigration] Нет разметки {treeName}.uxml.");
                return default;
            }

            host = new GameObject("UI");
            host.SetActive(false);

            UIDocument document = host.AddComponent<UIDocument>();
            document.visualTreeAsset = tree;

            host.SetActive(true);

            // Панель назначается после включения объекта: у неактивного документа
            // свойство не сохраняется в сцене, а документ без PanelSettings строит
            // дерево, но не раскладывает его — ширины остаются NaN,
            // а стили не разрешаются.
            document.panelSettings = panel;

            Debug.Log($"[ToolkitMigration] {sceneName}: удалено ({string.Join(", ", removed)}), " +
                      $"добавлен UI ({treeName}.uxml).");

            return scene;
        }

        /// <summary>
        ///     Удаляет только интерфейсные корни: Canvas, EventSystem и старый
        ///     объект UI, если миграция запускается повторно. Игровые объекты
        ///     сцены не затрагиваются.
        /// </summary>
        private static List<string> RemoveLegacyUi(Scene scene) {
            var removed = new List<string>();

            foreach (GameObject root in scene.GetRootGameObjects()) {
                bool legacy = root.GetComponent<Canvas>() != null ||
                              root.GetComponent<EventSystem>() != null ||
                              root.name.Contains("NewUXMLTemplate") ||
                              (root.name == "UI" && root.GetComponent<UIDocument>() != null);

                if (!legacy)
                    continue;

                removed.Add(root.name);
                Object.DestroyImmediate(root);
            }

            // Контроллеры могли висеть на игровых объектах, а не на Canvas:
            // например, пауза жила на Systems. Иначе рядом с новым остался бы
            // старый обработчик и Esc срабатывал бы дважды.
            foreach (GameObject root in scene.GetRootGameObjects()) {
                foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true)) {
                    if (behaviour is PauseModeController || behaviour is HudController ||
                        behaviour is CrosshairController || behaviour is MenuAnimator ||
                        behaviour is MainMenuController || behaviour is LevelMapController ||
                        behaviour is ArsenalController || behaviour is UpgradesController ||
                        behaviour is SettingsController || behaviour is ResultsController) {
                        Object.DestroyImmediate(behaviour);
                    }
                }
            }

            // Документ вне корня UI — след прежней привязки. Он строит пустое
            // дерево и предупреждает об отсутствии PanelSettings при загрузке.
            foreach (GameObject root in scene.GetRootGameObjects()) {
                foreach (UIDocument document in root.GetComponentsInChildren<UIDocument>(true))
                    Object.DestroyImmediate(document);
            }

            return removed;
        }

        private static void SetTemplate(Component component, string field, string assetPath) {
            VisualTreeAsset template = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(assetPath);

            if (template == null) {
                Debug.LogError($"[ToolkitMigration] Нет шаблона {assetPath}.");
                return;
            }

            SerializedObject serialized = new SerializedObject(component);
            SerializedProperty property = serialized.FindProperty(field);

            if (property == null) {
                Debug.LogError($"[ToolkitMigration] У {component.GetType().Name} нет поля {field}.");
                return;
            }

            property.objectReferenceValue = template;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Save(Scene scene, string sceneName) {
            EditorSceneManager.MarkSceneDirty(scene);

            if (!EditorSceneManager.SaveScene(scene, $"{ScenesFolder}/{sceneName}.unity"))
                Debug.LogError($"[ToolkitMigration] Не удалось сохранить {sceneName}.unity.");
        }
    }
}
