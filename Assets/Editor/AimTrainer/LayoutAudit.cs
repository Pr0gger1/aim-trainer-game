using System.Collections.Generic;
using System.Text;
using AimTrainer.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AimTrainer.EditorTools
{
    /// <summary>
    /// Проверка вёрстки экранов прямо в редакторе: открывает сцену,
    /// включает скрытые канвасы и выводит отчёт <see cref="UiLayoutProbe"/>.
    ///
    /// Этого достаточно для статичной разметки. Подписи, которые строятся
    /// контроллерами во время выполнения, проверяются тестом в play mode.
    /// </summary>
    public static class LayoutAudit
    {
        [MenuItem("Tools/Aim Trainer/Audit UI Layout", priority = 95)]
        public static void Audit()
        {
            var report = new StringBuilder();
            int total = 0;

            foreach (string sceneName in AimTrainerBuild.SceneOrder)
                total += AuditScene(sceneName, report);

            Debug.Log($"[LayoutAudit] Всего проблем: {total}\n{report}");
        }

        private static int AuditScene(string sceneName, StringBuilder report)
        {
            string path = $"{SceneComposer.ScenesFolder}/{sceneName}.unity";
            if (!System.IO.File.Exists(path))
                return 0;

            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            // Скрытые канвасы (меню паузы) не обновляют разметку, пока выключены.
            var reactivated = new List<GameObject>();

            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (canvas.gameObject.activeSelf)
                    continue;

                canvas.gameObject.SetActive(true);
                reactivated.Add(canvas.gameObject);
            }

            Canvas.ForceUpdateCanvases();

            int problems = 0;

            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!canvas.gameObject.activeInHierarchy)
                    continue;

                System.Collections.Generic.List<UiLayoutIssue> issues =
                    UiLayoutProbe.FindIssues(canvas.transform);

                problems += issues.Count;
                report.Append(UiLayoutProbe.BuildReport(sceneName, issues));
            }

            foreach (GameObject host in reactivated)
                host.SetActive(false);

            return problems;
        }
    }
}