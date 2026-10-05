using AimTrainer.Core;
using AimTrainer.UI;
using AimTrainer.UI.Components;
using AimTrainer.UI.Controllers;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Editor.AimTrainer {
    /// <summary>
    ///     Сборка экранов вне игрового процесса: главное меню, карта уровней,
    ///     арсенал, улучшения и настройки.
    /// </summary>
    public static class MenuSceneComposer {
        /// <summary>Пункты главного меню: подпись, раздел, акцент.</summary>
        private static readonly (string Caption, MenuDestination Destination, bool Accent)[] MainMenuItems = {
            (LocalizationSetup.T(Localization.MainMenu.Start), MenuDestination.StartLevel, true),
            (LocalizationSetup.T(Localization.MainMenu.LevelMap), MenuDestination.LevelMap, false),
            (LocalizationSetup.T(Localization.MainMenu.Arsenal), MenuDestination.Arsenal, false),
            (LocalizationSetup.T(Localization.MainMenu.Upgrades), MenuDestination.Upgrades, false),
            (LocalizationSetup.T(Localization.MainMenu.Settings), MenuDestination.Settings, false),
            (LocalizationSetup.T(Localization.MainMenu.Quit), MenuDestination.Quit, false)
        };

        [MenuItem("Tools/Aim Trainer/Rebuild Menu Scenes", priority = 20)]
        public static void RebuildAll() {
            BuildMainMenu();
            BuildLevelMap();
            BuildArsenal();
            BuildUpgrades();
            BuildSettings();

            AssetDatabase.SaveAssets();
            Debug.Log("[MenuSceneComposer] Все меню пересобраны.");
        }

        [MenuItem("Tools/Aim Trainer/Rebuild MainMenu Scene", priority = 21)]
        public static void BuildMainMenu() {
            SceneComposer.NewScene();

            SceneComposer.CreateCamera();
            SceneComposer.CreateEventSystem();
            SceneComposer.CreateGameManager();
            Canvas canvas = SceneComposer.CreateCanvas("MainMenuCanvas");

            SceneComposer.CreateHeader(
                canvas.transform, 
                LocalizationSetup.T(Localization.MainMenu.Title), 
                LocalizationSetup.T(Localization.MainMenu.Subtitle), 
                30f
            );

            ComposeDecor(canvas.transform);
            ComposeMenu(canvas.transform);
            SummaryInfo summary = ComposeSummary(canvas.transform);

            MainMenuController controller = canvas.gameObject.AddComponent<MainMenuController>();
            SceneComposer.SetObjectReferences(controller,
                ("creditsLabel", summary.Credits),
                ("starsLabel", summary.Stars),
                ("weaponLabel", summary.Weapon));

            SceneComposer.Save(SceneNames.MainMenu);
        }

        /// <summary>Декоративные элементы, которые анимирует MenuAnimator.</summary>
        private static void ComposeDecor(Transform parent) {
            UiPanel crosshair = UiKit.Panel(parent, "DecorCrosshair", Theme.WithAlpha(Theme.Accent, 0.5f));
            crosshair.At(UiEdge.Center, 0f, 250).Size(26, 26);

            crosshair.Panel("Dot", Theme.TextMain).At(UiEdge.Center).Size(6, 6);

            RectTransform header = (RectTransform)parent.Find("Header");

            MenuAnimator animator = parent.gameObject.AddComponent<MenuAnimator>();
            SceneComposer.SetObjectReferences(animator,
                ("crosshair", crosshair.Rect),
                ("title", header.Find("Title")),
                ("subtitle", header.Find("Subtitle"))
            );
        }

        private static void ComposeMenu(Transform parent) {
            UiPanel panel = UiKit.Panel(parent, "MenuPanel", Theme.WithAlpha(Theme.Surface, 0.55f));
            panel.At(UiEdge.Center, 0f, -40).Size(520, 680);

            for (int i = 0; i < MainMenuItems.Length; i++) {
                (string caption, MenuDestination destination, bool accent) = MainMenuItems[i];

                UiButton button = panel.Button($"Menu{i}", caption,
                        accent ? Theme.Accent : Theme.ButtonNormal)
                    .At(UiEdge.Center, 0f, 180f - i * 88f).Size(420, 74);

                SceneComposer.MakeNavigationButton(button.Button, destination);
            }
        }

        /// <summary>
        ///     Сводка внизу меню. Подписи делят ширину канваса на три доли:
        ///     фиксированные координаты налезали бы друг на друга на узком окне.
        /// </summary>
        private static SummaryInfo ComposeSummary(Transform parent) {
            TextMeshProUGUI credits = SceneComposer.Third(parent, "Credits", 0, -470, Theme.FontBody,
                Theme.Accent);

            TextMeshProUGUI stars = SceneComposer.Third(parent, "Stars", 1, -470, Theme.FontBody,
                Theme.TextMain);

            TextMeshProUGUI weapon = SceneComposer.Third(parent, "Weapon", 2, -470, Theme.FontBody,
                Theme.TextDim);

            SceneComposer.Third(parent, "Version", 1, -522, Theme.FontCaption, Theme.TextDim)
                .text = LocalizationSetup.T(Localization.MainMenu.Version);

            return new SummaryInfo {
                Credits = credits,
                Stars = stars,
                Weapon = weapon
            };
        }

        // ─── Карта уровней ─────────────────────────────────────────

        [MenuItem("Tools/Aim Trainer/Rebuild LevelMap Scene", priority = 22)]
        public static void BuildLevelMap() {
            SceneComposer.NewScene();

            SceneComposer.CreateCamera();
            SceneComposer.CreateEventSystem();
            SceneComposer.CreateGameManager();
            Canvas canvas = SceneComposer.CreateCanvas("LevelMapCanvas");

            SceneComposer.CreateHeader(canvas.transform, LocalizationSetup.T(Localization.LevelMapScreen.Title), LocalizationSetup.T(Localization.LevelMapScreen.Subtitle));

            TextMeshProUGUI summary = SceneComposer.TopLabel(canvas.transform, "Summary", string.Empty,
                205, 900, Theme.FontBody, Theme.TextMain);

            TextMeshProUGUI credits = SceneComposer.TopLabel(canvas.transform, "Credits", string.Empty,
                258, 900, Theme.FontCaption, Theme.Accent);

            RectTransform content = SceneComposer.CreateScrollArea(canvas.transform, "Scroll", 120, 130, 300);

            RectTransform footer = SceneComposer.CreateFooter(canvas.transform);
            Button back = SceneComposer.FooterButton(footer, "Back", LocalizationSetup.T(Localization.Common.Back), 0);
            SceneComposer.MakeNavigationButton(back, MenuDestination.MainMenu);

            LevelMapController controller = canvas.gameObject.AddComponent<LevelMapController>();
            SceneComposer.SetObjectReferences(controller,
                ("content", content),
                ("summaryLabel", summary),
                ("creditsLabel", credits));

            SceneComposer.Save(SceneNames.LevelMap);
        }

        [MenuItem("Tools/Aim Trainer/Rebuild Arsenal Scene", priority = 23)]
        public static void BuildArsenal() {
            SceneComposer.NewScene();

            SceneComposer.CreateCamera();
            SceneComposer.CreateEventSystem();
            SceneComposer.CreateGameManager();
            Canvas canvas = SceneComposer.CreateCanvas("ArsenalCanvas");

            SceneComposer.CreateHeader(canvas.transform, LocalizationSetup.T(Localization.ArsenalScreen.Title), LocalizationSetup.T(Localization.ArsenalScreen.Subtitle));

            TextMeshProUGUI level = SceneComposer.TopLabel(canvas.transform, "Level", string.Empty,
                205, 1400, Theme.FontBody, Theme.TextMain);

            TextMeshProUGUI totalScore = SceneComposer.TopLabel(canvas.transform, "TotalScore", string.Empty,
                258, 900, Theme.FontCaption, Theme.Accent);

            RectTransform content = SceneComposer.CreateScrollArea(canvas.transform, "Scroll", 120, 130, 300);

            RectTransform footer = SceneComposer.CreateFooter(canvas.transform);
            Button start = SceneComposer.FooterButton(footer, "Start", LocalizationSetup.T(Localization.MainMenu.Start), 560, true);
            Button back = SceneComposer.FooterButton(footer, "Back", LocalizationSetup.T(Localization.MainMenu.LevelMap), -560);
            SceneComposer.MakeNavigationButton(start, MenuDestination.StartLevel);
            SceneComposer.MakeNavigationButton(back, MenuDestination.LevelMap);

            ArsenalController controller = canvas.gameObject.AddComponent<ArsenalController>();
            SceneComposer.SetObjectReferences(controller,
                ("content", content),
                ("levelLabel", level),
                ("totalScoreLabel", totalScore),
                ("startButton", start));

            SceneComposer.Save(SceneNames.Arsenal);
        }

        [MenuItem("Tools/Aim Trainer/Rebuild Upgrades Scene", priority = 24)]
        public static void BuildUpgrades() {
            SceneComposer.NewScene();

            SceneComposer.CreateCamera();
            SceneComposer.CreateEventSystem();
            SceneComposer.CreateGameManager();
            Canvas canvas = SceneComposer.CreateCanvas("UpgradesCanvas");

            SceneComposer.CreateHeader(canvas.transform, LocalizationSetup.T(Localization.UpgradesScreen.Title), LocalizationSetup.T(Localization.UpgradesScreen.Subtitle));

            TextMeshProUGUI credits = SceneComposer.TopLabel(canvas.transform, "Credits", string.Empty,
                205, 900, Theme.FontBody, Theme.Accent);

            RectTransform content = SceneComposer.CreateScrollArea(canvas.transform, "Scroll", 120, 130, 275);

            RectTransform footer = SceneComposer.CreateFooter(canvas.transform);
            Button back = SceneComposer.FooterButton(footer, "Back", LocalizationSetup.T(Localization.Common.Back), 0);
            SceneComposer.MakeNavigationButton(back, MenuDestination.MainMenu);

            UpgradesController controller = canvas.gameObject.AddComponent<UpgradesController>();
            SceneComposer.SetObjectReferences(controller,
                ("content", content),
                ("creditsLabel", credits));

            SceneComposer.Save(SceneNames.Upgrades);
        }

        // ─── Настройки ─────────────────────────────────────────────

        [MenuItem("Tools/Aim Trainer/Rebuild Settings Scene", priority = 25)]
        public static void BuildSettings() {
            SceneComposer.NewScene();

            SceneComposer.CreateCamera();
            SceneComposer.CreateEventSystem();
            SceneComposer.CreateGameManager();
            Canvas canvas = SceneComposer.CreateCanvas("SettingsCanvas");

            SceneComposer.CreateHeader(canvas.transform, LocalizationSetup.T(Localization.SettingsScreen.Title), LocalizationSetup.T(Localization.SettingsScreen.Subtitle));

            TextMeshProUGUI credits = SceneComposer.TopLabel(canvas.transform, "Credits", string.Empty,
                205, 900, Theme.FontBody, Theme.Accent);

            RectTransform content = SceneComposer.CreateScrollArea(canvas.transform, "Scroll", 240, 130, 275);

            RectTransform footer = SceneComposer.CreateFooter(canvas.transform);

            // Путь к файлу сохранения живёт в подвале слева: над списком он
            // перекрывал бы его, а по центру налезал бы на кнопку.
            UiText savePath = UiKit.Label(footer, "SavePath", string.Empty)
                .Font(Theme.FontCaption, Theme.TextDim)
                .At(UiEdge.MiddleLeft, 40).Size(1000, 30);

            savePath.Label.textWrappingMode = TextWrappingModes.NoWrap;

            Button back = UiKit.Button(footer, "Back", LocalizationSetup.T(Localization.Common.Back), Theme.ButtonNormal)
                .At(UiEdge.MiddleRight, -40).Size(300, 66).Button;
            SceneComposer.MakeNavigationButton(back, MenuDestination.MainMenu);

            SettingsController controller = canvas.gameObject.AddComponent<SettingsController>();
            SceneComposer.SetObjectReferences(controller,
                ("content", content),
                ("creditsLabel", credits),
                ("savePathLabel", savePath.Label));

            SceneComposer.Save(SceneNames.Settings);
        }

        private sealed class SummaryInfo {
            public TextMeshProUGUI Credits;
            public TextMeshProUGUI Stars;
            public TextMeshProUGUI Weapon;
        }
    }
}