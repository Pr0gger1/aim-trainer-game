using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AimTrainer.Core;
using AimTrainer.Foundation;
using AimTrainer.UI;
using AimTrainer.UI.Controllers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace AimTrainer.Tests.PlayMode {
    /// <summary>
    ///     Проверка вёрстки на экранах, которые полностью собираются во время
    ///     выполнения: списки уровней, оружия и улучшений строятся из данных,
    ///     и их размеры видны только после первого расчёта раскладки.
    ///
    ///     Экран на UI Toolkit раскладывается флексбоксом, поэтому соседние
    ///     элементы не могут перекрываться по построению — такое возможно
    ///     только при ошибке в USS (например, абсолютное позиционирование
    ///     там, где нужен поток). Тест как раз ловит такие ошибки.
    /// </summary>
    public sealed class LayoutTests {
        private static readonly string[] Screens = {
            GameScene.MainMenu, GameScene.LevelMap, GameScene.Arsenal, GameScene.Upgrades, GameScene.Settings, GameScene.Game, GameScene.Results
        };

        /// <summary>
        ///     Контейнеры, чьи дети обязаны помещаться внутрь: у них нет прокрутки,
        ///     и выход за границы означает обрезанный или наложенный текст.
        /// </summary>
        private static readonly string[] FittedClasses = {
            "screen", "menu__panel", "screen__footer", "results__panel", "results", "zone",
            "weapon-card", "upgrade-row", "setting-row", "pause__panel", "hud__topbar"
        };

        [UnityTest]
        public IEnumerator EveryScreen_HasNoLayoutIssues() {
            List<string> problems = new List<string>();

            foreach (string screen in Screens) {
                yield return WaitForTransitions();
                yield return Localization.WaitForReady();

                SceneManager.LoadScene(screen);
                yield return null;
                yield return null;

                problems.AddRange(CollectIssues(screen));
            }

            if (problems.Count > 0)
                Assert.Fail("Ошибки раскладки:\n" + string.Join("\n", problems));
        }

        /// <summary>
        ///     Отдельно проверяет игровой интерфейс с открытым меню паузы:
        ///     в нём есть подписи, которые иначе не отрисованы.
        /// </summary>
        [UnityTest]
        public IEnumerator PauseMenu_HasNoLayoutIssues() {
            yield return WaitForTransitions();
            yield return Localization.WaitForReady();

            GameManager game = GameManager.Ensure();
            game.SelectLevel(game.Database.FindLevel(1));

            SceneManager.LoadScene(GameScene.Game);
            yield return null;
            yield return new WaitForSeconds(0.3f);

            PauseModeController pause = Object.FindAnyObjectByType<PauseModeController>();
            Assert.IsNotNull(pause, "Меню паузы не найдено.");

            pause.TogglePause();
            yield return null;
            yield return null;

            UIDocument document = pause.GetComponent<UIDocument>();
            Assert.IsNotNull(document, "У меню паузы нет UIDocument.");

            List<string> issues = CollectIssues("Game/Pause", document.rootVisualElement);

            pause.Continue();

            if (issues.Count > 0)
                Assert.Fail(string.Join("\n", issues));
        }

        /// <summary>
        ///     Регрессия: оптика не должна закрашивать экран за линзой. Спрайт
        ///     прицела прозрачен в центре, и общий чёрный фон оверлея под ним
        ///     превращал вид в оптику в сплошной чёрный экран.
        /// </summary>
        [UnityTest]
        public IEnumerator SniperScope_ShowsSceneThroughLens() {
            yield return WaitForTransitions();
            yield return Localization.WaitForReady();

            GameManager game = GameManager.Ensure();
            game.SelectLevel(game.Database.FindLevel(1));

            SceneManager.LoadScene(GameScene.Game);
            yield return null;
            yield return new WaitForSeconds(0.3f);

            HudController hud = Object.FindAnyObjectByType<HudController>();
            Assert.IsNotNull(hud, "HUD должен существовать в игровой сцене.");

            UIDocument document = hud.GetComponent<UIDocument>();
            Assert.IsNotNull(document, "У HUD нет UIDocument.");

            VisualElement root = document.rootVisualElement;
            VisualElement scope = root.Q("scope");
            VisualElement lens = root.Q("scopeLens");

            Assert.IsNotNull(scope, "В разметке HUD нет оверлея оптики.");
            Assert.IsNotNull(lens, "В разметке HUD нет линзы оптики.");

            // Контроллер назначает спрайт после асинхронной загрузки локализации.
            float deadline = Time.realtimeSinceStartup + 3f;

            while (lens.resolvedStyle.backgroundImage.sprite == null &&
                   Time.realtimeSinceStartup < deadline)
                yield return null;

            Sprite sprite = Resources.Load<Sprite>("Sprites/SniperScope");
            Assert.IsNotNull(sprite, "Спрайт оптики не загрузился из Resources.");
            Assert.AreEqual(sprite, lens.resolvedStyle.backgroundImage.sprite,
                "Линзе не назначен спрайт оптики.");

            // Снимки HUD прячут оптику, пока игрок не целится. Для проверки
            // раскладки контроллер не нужен: он вернул бы display обратно в None.
            hud.enabled = false;

            scope.style.display = DisplayStyle.Flex;
            yield return null;
            yield return null;

            Assert.Less(scope.resolvedStyle.backgroundColor.a, 0.01f,
                "У оверлея оптики непрозрачный фон: он закрывает сцену за прозрачной линзой.");

            Rect area = scope.layout;
            float side = Mathf.Min(area.width, area.height);
            float horizontal = Mathf.Max(0f, (area.width - side) * 0.5f);
            float vertical = Mathf.Max(0f, (area.height - side) * 0.5f);

            Assert.Greater(side, 1f, "У оверлея оптики нулевой размер.");
            Assert.AreEqual(side, lens.layout.width, 1f,
                "Линза должна быть квадратной по меньшей стороне экрана.");
            Assert.AreEqual(side, lens.layout.height, 1f,
                "Линза должна быть квадратной по меньшей стороне экрана.");

            Rect scopeBounds = scope.worldBound;
            Rect lensBounds = lens.worldBound;
            Assert.AreEqual(scopeBounds.center.x, lensBounds.center.x, 1f,
                "Линза должна стоять по центру экрана.");
            Assert.AreEqual(scopeBounds.center.y, lensBounds.center.y, 1f,
                "Линза должна стоять по центру экрана.");

            VisualElement left = root.Q("scopeBarLeft");
            VisualElement right = root.Q("scopeBarRight");
            VisualElement top = root.Q("scopeBarTop");
            VisualElement bottom = root.Q("scopeBarBottom");

            Assert.IsNotNull(left, "Нет левого чёрного поля оптики.");
            Assert.IsNotNull(right, "Нет правого чёрного поля оптики.");
            Assert.IsNotNull(top, "Нет верхнего чёрного поля оптики.");
            Assert.IsNotNull(bottom, "Нет нижнего чёрного поля оптики.");

            Assert.AreEqual(horizontal, left.layout.width, 1f, "Левое поле не доходит до линзы.");
            Assert.AreEqual(horizontal, right.layout.width, 1f, "Правое поле не доходит до линзы.");
            Assert.AreEqual(vertical, top.layout.height, 1f, "Верхнее поле не доходит до линзы.");
            Assert.AreEqual(vertical, bottom.layout.height, 1f, "Нижнее поле не доходит до линзы.");

            foreach (VisualElement bar in new[] { left, right, top, bottom }) {
                Assert.AreEqual(1f, bar.resolvedStyle.backgroundColor.a, 0.01f,
                    "Поля вокруг линзы должны быть непрозрачными.");
            }
        }

        /// <summary>
        ///     Ждёт окончания затемнения: пока переход не завершён, он может
        ///     загрузить сцену поверх только что загруженной.
        /// </summary>
        private static IEnumerator WaitForTransitions() {
            float deadline = Time.realtimeSinceStartup + 3f;

            while (UiManager.IsTransitioning && Time.realtimeSinceStartup < deadline)
                yield return null;
        }

        private static IEnumerable<string> CollectIssues(string screen) {
            var problems = new List<string>();

            foreach (UIDocument document in Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Include)) {
                VisualElement root = document.rootVisualElement;

                if (root == null) {
                    problems.Add($"{screen}: UIDocument без дерева.");
                    continue;
                }

                problems.AddRange(CollectIssues($"{screen}/{document.gameObject.name}", root));
            }

            return problems;
        }

        private static List<string> CollectIssues(string label, VisualElement root) {
            var problems = new List<string>();

            if (root.layout.width < 1f || root.layout.height < 1f) {
                problems.Add($"{label}: корень документа нулевого размера " +
                             $"({root.layout.width:0}×{root.layout.height:0}).");
                return problems;
            }

            Walk(root, label, problems);
            return problems;
        }

        private static void Walk(VisualElement parent, string path, List<string> problems) {
            List<VisualElement> flow = parent.Children()
                .Where(child => child.resolvedStyle.display == DisplayStyle.Flex)
                .Where(child => child.resolvedStyle.position == Position.Relative)
                .Where(child => child.layout.width > 0.5f && child.layout.height > 0.5f)
                .ToList();

            for (int i = 0; i < flow.Count; i++) {
                for (int j = i + 1; j < flow.Count; j++) {
                    Rect overlap = Intersect(flow[i].worldBound, flow[j].worldBound);

                    if (overlap.width > 1f && overlap.height > 1f) {
                        problems.Add($"{path}: {Describe(flow[i])} перекрывает {Describe(flow[j])} " +
                                     $"на {overlap.width:0}×{overlap.height:0} px.");
                    }
                }
            }

            if (IsFitted(parent)) {
                foreach (VisualElement child in flow) {
                    Rect bounds = parent.worldBound;

                    if (child.worldBound.xMin < bounds.xMin - 1f || child.worldBound.xMax > bounds.xMax + 1f ||
                        child.worldBound.yMin < bounds.yMin - 1f || child.worldBound.yMax > bounds.yMax + 1f) {
                        problems.Add($"{path}: {Describe(child)} выходит за границы родителя " +
                                     $"({child.worldBound.xMin:0},{child.worldBound.yMin:0}.." +
                                     $"{child.worldBound.xMax:0},{child.worldBound.yMax:0} " +
                                     $"при {bounds.xMin:0},{bounds.yMin:0}..{bounds.xMax:0},{bounds.yMax:0}).");
                    }
                }
            }

            foreach (VisualElement child in flow)
                Walk(child, $"{path}/{Describe(child)}", problems);
        }

        private static bool IsFitted(VisualElement element) {
            return FittedClasses.Any(element.ClassListContains);
        }

        private static Rect Intersect(Rect a, Rect b) {
            return Rect.MinMaxRect(
                Mathf.Max(a.xMin, b.xMin),
                Mathf.Max(a.yMin, b.yMin),
                Mathf.Min(a.xMax, b.xMax),
                Mathf.Min(a.yMax, b.yMax));
        }

        private static string Describe(VisualElement element) {
            if (!string.IsNullOrEmpty(element.name))
                return element.name;

            return element.GetClasses().FirstOrDefault() ?? element.GetType().Name;
        }
    }
}
