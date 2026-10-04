using AimTrainer.Core;
using AimTrainer.UI;
using AimTrainer.UI.Components;
using AimTrainer.UI.Controllers;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AimTrainer.EditorTools
{
    /// <summary>Сборка экрана итогов уровня (раздел 13 ТЗ).</summary>
    public static class ResultsSceneComposer
    {
        private const float PanelWidth = 900f;
        private const float PanelHeight = 700f;
        private const float InnerWidth = 700f;
        private const float InnerLeft = 100f;

        /// <summary>Показатели результата: три колонки, две строки.</summary>
        private static readonly UiGrid ResultsGrid = UiGrid.Even(
            columns: 3, originX: 90, originY: 282, cellWidth: 220, cellHeight: 56, stepX: 240, stepY: 100);

        [MenuItem("Tools/Aim Trainer/Rebuild Results Scene", priority = 41)]
        public static void Build()
        {
            SceneComposer.NewScene();

            SceneComposer.CreateCamera();
            SceneComposer.CreateEventSystem();
            SceneComposer.CreateGameManager();
            Canvas canvas = SceneComposer.CreateCanvas("ResultsCanvas");

            SceneComposer.CreateHeader(canvas.transform, "РЕЗУЛЬТАТ", string.Empty);

            UiPanel panel = UiKit.Panel(canvas.transform, "ResultPanel", UiTheme.WithAlpha(UiTheme.Surface, 0.82f));
            panel.At(UiEdge.Center, 0f, 40).Size(PanelWidth, PanelHeight);

            TextMeshProUGUI headline = Band(panel, "Headline", "ИСПЫТАНИЕ ПРОЙДЕНО", 24,
                UiTheme.FontHeading, UiTheme.Positive);

            TextMeshProUGUI level = Band(panel, "LevelLabel", string.Empty, 76,
                UiTheme.FontBody, UiTheme.TextDim);

            UiPanel stars = panel.Panel("Stars", Color.clear);
            stars.At(UiEdge.MiddleLeft, 240, 168).Size(420, 100);

            TextMeshProUGUI verdict = Band(panel, "Verdict", string.Empty, 226,
                UiTheme.FontBody, UiTheme.Accent);

            TextMeshProUGUI[] cells = ComposeStats(panel);

            TextMeshProUGUI record = Band(panel, "RecordNote", string.Empty, 500,
                UiTheme.FontCaption, UiTheme.TextDim);

            TextMeshProUGUI reward = Band(panel, "Reward", string.Empty, 542,
                UiTheme.FontBody, UiTheme.Positive);

            UiPanel footer = UiKit.Panel(canvas.transform, "Footer", UiTheme.WithAlpha(UiTheme.Surface, 0.9f));
            footer.At(UiEdge.BottomCenter).Size(1600, 120);

            Button next = Footer(footer, "Next", "СЛЕДУЮЩИЙ УРОВЕНЬ", 580, accent: true);
            Button again = Footer(footer, "Again", "ПОВТОРИТЬ", 0);
            Button menu = Footer(footer, "Menu", "В МЕНЮ", -580);

            SceneComposer.MakeNavigationButton(next, MenuDestination.StartLevel);
            SceneComposer.MakeNavigationButton(again, MenuDestination.ReloadLevel);
            SceneComposer.MakeNavigationButton(menu, MenuDestination.MainMenu);

            var controller = canvas.gameObject.AddComponent<ResultsController>();
            SceneComposer.SetObjectReferences(controller,
                ("titleLabel", headline),
                ("levelLabel", level),
                ("verdictLabel", verdict),
                ("starsContainer", stars.Rect),
                ("nextLevelButton", next),
                ("nextLevelCaption", next.GetComponentInChildren<TextMeshProUGUI>()),
                ("scoreLabel", cells[0]),
                ("accuracyLabel", cells[1]),
                ("timeLabel", cells[2]),
                ("hitsLabel", cells[3]),
                ("missesLabel", cells[4]),
                ("comboLabel", cells[5]),
                ("rewardLabel", reward),
                ("recordLabel", record));

            AssetDatabase.SaveAssets();
            SceneComposer.Save(SceneNames.Results);
            Debug.Log("[ResultsSceneComposer] Сцена результатов собрана.");
        }

        private static TextMeshProUGUI[] ComposeStats(UiPanel panel)
        {
            (string Name, string Caption)[] stats =
            {
                ("Score", "СЧЁТ"),
                ("Accuracy", "ТОЧНОСТЬ"),
                ("Time", "ВРЕМЯ"),
                ("Hits", "ПОПАДАНИЯ"),
                ("Misses", "ПРОМАХИ"),
                ("Combo", "ЛУЧШАЯ СЕРИЯ")
            };

            var values = new TextMeshProUGUI[stats.Length];

            for (int i = 0; i < stats.Length; i++)
            {
                bool firstRow = i < 3;

                UiText value = panel.Text(stats[i].Name, "—")
                    .Font(firstRow ? UiTheme.FontHeading : UiTheme.FontBody,
                        firstRow ? UiTheme.TextMain : UiTheme.TextDim)
                    .Bold().Align(TextAlignmentOptions.Center)
                    .AtCell(ResultsGrid, i);

                panel.Text(stats[i].Name + "Caption", stats[i].Caption)
                    .Font(UiTheme.FontCaption, UiTheme.TextDim).Align(TextAlignmentOptions.Center)
                    .At(UiEdge.MiddleLeft,
                        ResultsGrid.OriginX + (i % ResultsGrid.Columns) * ResultsGrid.StepX,
                        ResultsGrid.OriginY - (i / ResultsGrid.Columns) * ResultsGrid.StepY - 58)
                    .Size(ResultsGrid.CellWidth, 26);

                values[i] = value.Label;
            }

            return values;
        }

        private static TextMeshProUGUI Band(UiPanel parent, string name, string caption, float top,
            float fontSize, Color color) =>
            parent.Text(name, caption)
                .Font(fontSize, color).Bold().Align(TextAlignmentOptions.Center)
                .At(UiEdge.MiddleLeft, InnerLeft, top).Size(InnerWidth, 46)
                .Label;

        private static Button Footer(UiPanel footer, string name, string caption, float x, bool accent = false) =>
            UiKit.Button(footer.Rect, name, caption, accent ? UiTheme.Accent : UiTheme.ButtonNormal)
                .At(UiEdge.Center, x).Size(SceneComposer.FooterButtonWidth, 66)
                .Button;
    }
}