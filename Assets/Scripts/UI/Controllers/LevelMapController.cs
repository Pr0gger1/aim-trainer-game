using System.Collections.Generic;
using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.Progress;
using AimTrainer.UI.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AimTrainer.UI.Controllers {
    /// <summary>
    ///     Карта уровней.
    ///     Показывает последовательность из 25 испытаний, разбитых на зоны,
    ///     с номером, доступностью, лучшим счётом, звёздами и типом испытания.
    /// </summary>
    public sealed class LevelMapController : MonoBehaviour {
        private const float ZoneWidth = 1444f;

        [SerializeField] private Transform content;
        [SerializeField] private TextMeshProUGUI summaryLabel;
        [SerializeField] private TextMeshProUGUI creditsLabel;

        private GameManager _game;

        private void Start() {
            _game = GameManager.Ensure();
            Build();
        }

        private void Build() {
            if (_game?.Database == null)
                return;

            foreach (KeyValuePair<LevelZone, List<LevelDefinition>> zone in GroupByZone())
                BuildZone(zone.Key, zone.Value);

            RefreshSummary();
        }

        /// <summary>Группирует уровни по зонам, сохраняя порядок зон.</summary>
        private Dictionary<LevelZone, List<LevelDefinition>> GroupByZone() {
            Dictionary<LevelZone, List<LevelDefinition>> zones = new Dictionary<LevelZone, List<LevelDefinition>>();

            foreach (LevelDefinition level in _game.Database.SortedLevels) {
                if (level == null)
                    continue;

                if (!zones.TryGetValue(level.zone, out List<LevelDefinition> group)) {
                    group = new List<LevelDefinition>();
                    zones[level.zone] = group;
                }

                group.Add(level);
            }

            return zones;
        }

        private void BuildZone(LevelZone zone, List<LevelDefinition> levels) {
            UiPanel section = UiKit.Panel(content, $"Zone_{zone}", Theme.WithAlpha(Theme.Surface, 0.6f));
            section.Rect.sizeDelta = new Vector2(ZoneWidth, 60f + levels.Count * 120f);
            MakeVerticalLayout(section, 28, 14);

            section.Text("ZoneTitle", levels[0].ZoneLabel.ToUpperInvariant())
                .Font(Theme.FontHeading, Theme.Accent).Bold()
                .At(UiEdge.StretchTop, 28, -20).Size(0f, 46);

            foreach (LevelDefinition level in levels)
                BuildCard(section, level);
        }

        private void BuildCard(UiPanel parent, LevelDefinition level) {
            bool unlocked = ProgressManager.IsUnlocked(level);
            bool completed = ProgressManager.IsCompleted(level.number);
            int stars = ProgressManager.StarsFor(level.number);

            UiPanel card = parent.Row($"Level{level.number}", CardColor(unlocked, completed), ZoneWidth, 104);
            card.Stripe(level.accentColor).At(UiEdge.MiddleLeft, 26).Size(6, 64);

            card.Text("Number", level.number.ToString("00"))
                .Font(46, unlocked ? Theme.TextMain : Theme.TextDim).Bold()
                .At(UiEdge.MiddleLeft, 48).Size(90, 60);

            card.Text("Title", unlocked
                ? Localization.T(level.title).ToUpperInvariant()
                : Localization.T(Localization.Common.Locked))
                .Font(26, unlocked ? Theme.TextMain : Theme.TextDim).Bold()
                .At(UiEdge.MiddleLeft, 140, 18).Size(430, 34);

            card.Text("Type", level.TypeLabel.ToUpperInvariant())
                .Font(Theme.FontCaption, unlocked ? Theme.TextDim : Theme.WithAlpha(Theme.TextDim, 0.5f))
                .At(UiEdge.MiddleLeft, 140, -18).Size(430, 26);

            card.Text("Best", completed
                ? Localization.F(Localization.Common.Record, $"{ProgressManager.BestScoreFor(level.number):N0}")
                : Localization.T(Localization.Common.NoResult))
                .Font(Theme.FontBody, unlocked ? Theme.Positive : Theme.TextDim)
                .At(UiEdge.MiddleLeft, 620).Size(300, 34);

            BuildStars(card, unlocked ? stars : 0, unlocked);

            Button button = card.GameObject.AddComponent<Button>();
            button.targetGraphic = card.Image;
            UiKit.ApplyButtonColors(button);
            card.GameObject.AddComponent<UiFeedback>();

            button.interactable = unlocked;
            if (unlocked)
                button.onClick.AddListener(() => OnLevelSelected(level));
        }

        private static void BuildStars(UiPanel card, int stars, bool unlocked) {
            const float spacing = 46f;

            for (int i = 0; i < 3; i++) {
                card.Text($"Star{i}", "★")
                    .Font(30, unlocked && i < stars ? Theme.Star : Theme.StarEmpty)
                    .Align(TextAlignmentOptions.Center).Bold()
                    .At(UiEdge.MiddleLeft, 1010f + i * spacing).Size(38, 38);
            }
        }

        private static Color CardColor(bool unlocked, bool completed) {
            return !unlocked ? Theme.SurfaceDim
                : completed ? Theme.SurfaceRaised
                : Theme.Surface;
        }

        private static void MakeVerticalLayout(UiPanel panel, float padding, float spacing) {
            VerticalLayoutGroup layout = panel.GameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset((int)padding, (int)padding, (int)padding, (int)padding);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;

            ContentSizeFitter fitter = panel.GameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private void OnLevelSelected(LevelDefinition level) {
            _game.SelectLevel(level);
            _game.GoToArsenal();
        }

        private void RefreshSummary() {
            if (summaryLabel != null)
                summaryLabel.text = Localization.F(Localization.Common.Stars, _game.Database.EarnedStars, _game.Database.TotalStars);

            if (creditsLabel != null)
                creditsLabel.text = Localization.F(Localization.Common.Credits, $"{ProgressManager.Credits:N0}");
        }
    }
}