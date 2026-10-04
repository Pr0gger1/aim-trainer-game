using System.Collections;
using System.Collections.Generic;
using AimTrainer.Core;
using AimTrainer.UI;
using AimTrainer.UI.Controllers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AimTrainer.Tests.PlayMode
{
    /// <summary>
    /// Проверка вёрстки на экранах, которые полностью собираются во время выполнения.
    /// Здесь видны и списки, созданные контроллерами, поэтому проверка дополняет
    /// редакторный аудит статичной разметки.
    /// </summary>
    public sealed class LayoutTests
    {
        private static readonly string[] Screens =
        {
            SceneNames.MainMenu,
            SceneNames.LevelMap,
            SceneNames.Arsenal,
            SceneNames.Upgrades,
            SceneNames.Settings,
            SceneNames.Game,
            SceneNames.Results
        };

        [UnityTest]
        public IEnumerator EveryScreen_HasNoLayoutIssues()
        {
            var problems = new List<string>();

            foreach (string screen in Screens)
            {
                yield return WaitForTransitions();

                SceneManager.LoadScene(screen);
                yield return null;
                yield return null;

                problems.AddRange(CollectIssues(screen));
            }

            if (problems.Count > 0)
                Assert.Fail("Наложения и переполнения текста:\n" + string.Join("\n", problems));
        }

        /// <summary>
        /// Отдельно проверяет игровой интерфейс с открытым меню паузы:
        /// в нём есть подписи, которые иначе не отрисованы.
        /// </summary>
        [UnityTest]
        public IEnumerator PauseMenu_HasNoLayoutIssues()
        {
            yield return WaitForTransitions();

            GameManager game = GameManager.Ensure();
            game.SelectLevel(game.Database.FindLevel(1));

            SceneManager.LoadScene(SceneNames.Game);
            yield return null;
            yield return new WaitForSeconds(0.3f);

            var pause = Object.FindFirstObjectByType<PauseModeController>();
            Assert.IsNotNull(pause, "Меню паузы не найдено.");

            pause.TogglePause();
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();

            // Канвас паузы лежит отдельным объектом сцены, а не внутри контроллера.
            Canvas pauseCanvas = FindCanvas("PauseCanvas");
            Assert.IsNotNull(pauseCanvas, "Канвас меню паузы не найден.");

            List<UiLayoutIssue> issues = UiLayoutProbe.FindIssues(pauseCanvas.transform);

            pause.Continue();

            if (issues.Count > 0)
                Assert.Fail(UiLayoutProbe.BuildReport("Game/Pause", issues));
        }

        /// <summary>
        /// Ждёт окончания затемнения: пока переход не завершён, он может
        /// загрузить сцену поверх только что загруженной.
        /// </summary>
        private static IEnumerator WaitForTransitions()
        {
            float deadline = Time.realtimeSinceStartup + 3f;

            while (UIManager.IsTransitioning && Time.realtimeSinceStartup < deadline)
                yield return null;
        }

        /// <summary>Ищет канвас по имени: сцены собираются нашим же инструментом.</summary>
        private static Canvas FindCanvas(string objectName)
        {
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (canvas.gameObject.name == objectName)
                    return canvas;
            }

            return null;
        }

        private static IEnumerable<string> CollectIssues(string screen)
        {
            Canvas.ForceUpdateCanvases();

            var problems = new List<string>();

            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!canvas.isActiveAndEnabled)
                    continue;

                List<UiLayoutIssue> issues = UiLayoutProbe.FindIssues(canvas.transform);
                if (issues.Count == 0)
                    continue;

                problems.Add(UiLayoutProbe.BuildReport(screen, issues).TrimEnd());
            }

            return problems;
        }
    }
}