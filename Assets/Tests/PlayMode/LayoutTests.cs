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
