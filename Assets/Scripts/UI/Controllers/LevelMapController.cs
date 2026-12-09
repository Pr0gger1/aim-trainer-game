using System.Collections;
using System.Collections.Generic;
using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.Foundation;
using AimTrainer.Progress;
using AimTrainer.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

namespace AimTrainer.UI.Controllers {
    /// <summary>
    ///     Карта уровней.
    ///     Показывает последовательность из 25 испытаний, разбитых на зоны,
    ///     с номером, доступностью, лучшим счётом, звёздами и типом испытания.
    ///
    ///     Строки не строятся кодом: они клонируются из шаблона LevelRow.uxml,
    ///     поэтому оформление строки правится в UXML, а контроллер заполняет
    ///     только данные.
    /// </summary>
    public sealed class LevelMapController : ToolkitScreen {
        [SerializeField] private VisualTreeAsset rowTemplate;
        [SerializeField] private VisualTreeAsset zoneTemplate;

        private GameManager _game;

        private IEnumerator Start() {
            yield return Localization.WaitForReady();

            _game = GameManager.Ensure();

            if (!HasRoot) {
                Debug.LogError("[LevelMap] UIDocument не построил дерево: " +
                               "проверьте panelSettings и visualTreeAsset на объекте сцены.");
                yield break;
            }

            BindHeader(Localization.LevelMapScreen.Title, Localization.LevelMapScreen.Subtitle);
            BindFooter("back", Localization.Common.Back, MenuDestination.MainMenu);
            Build();
        }

        private void Build() {
            VisualElement content = Get("content");

            if (content == null) {
                LogMissing("content");
                return;
            }

            content.Clear();

            if (_game?.Database == null)
                return;

            if (rowTemplate == null || zoneTemplate == null) {
                Debug.LogError("[LevelMap] Не назначены шаблоны строки и зоны (rowTemplate, zoneTemplate).");
                return;
            }

            foreach (KeyValuePair<LevelZone, List<LevelEntity>> zone in GroupByZone()) {
                TemplateContainer section = zoneTemplate.Instantiate();
                SetText(section, "zoneTitle", zone.Value[0].ZoneLabel.ToUpperInvariant());

                VisualElement rows = section.Q("rows");

                foreach (LevelEntity level in zone.Value)
                    rows.Add(BuildRow(level));

                content.Add(section);
            }

            RefreshSummary();
        }

        /// <summary>Группирует уровни по зонам, сохраняя порядок зон.</summary>
        private Dictionary<LevelZone, List<LevelEntity>> GroupByZone() {
            Dictionary<LevelZone, List<LevelEntity>> zones = new Dictionary<LevelZone, List<LevelEntity>>();

            foreach (LevelEntity level in _game.Database.SortedLevels) {
                if (level == null)
                    continue;

                if (!zones.TryGetValue(level.zone, out List<LevelEntity> group)) {
                    group = new List<LevelEntity>();
                    zones[level.zone] = group;
                }

                group.Add(level);
            }

            return zones;
        }

        private VisualElement BuildRow(LevelEntity level) {
            TemplateContainer row = rowTemplate.Instantiate();

            bool unlocked = ProgressManager.IsUnlocked(level.number);
            bool completed = ProgressManager.IsCompleted(level.number);
            int stars = ProgressManager.StarsFor(level.number);

            ApplyClass(row, "level-row--locked", !unlocked);
            ApplyClass(row, "level-row--completed", unlocked && completed);

            VisualElement stripe = row.Q("stripe");

            if (stripe != null)
                stripe.style.backgroundColor = level.accentColor;

            SetText(row, "number", level.number.ToString("00"));

            SetText(row, "title", unlocked
                ? Localization.T(level.title).ToUpperInvariant()
                : Localization.T(Localization.Common.Locked));

            SetText(row, "type", level.TypeLabel.ToUpperInvariant());

            SetText(row, "best", completed
                ? Localization.F(Localization.Common.Record, $"{ProgressManager.BestScoreFor(level.number):N0}")
                : Localization.T(Localization.Common.NoResult));

            for (int i = 0; i < 3; i++) {
                Image star = row.Q<Image>($"star{i}");

                if (star == null)
                    continue;

                star.sprite = ToolkitImages.Star;
                star.tintColor = unlocked && i < stars ? Theme.Star : Theme.StarEmpty;
            }

            if (unlocked) {
                HookFeedback(row);
                OnClick(row, () => OnLevelSelected(level));
            }

            return row;
        }

        private void OnLevelSelected(LevelEntity level) {
            _game.SelectLevel(level);
            _game.GoToArsenal();
        }

        private void RefreshSummary() {
            if (_game?.Database == null)
                return;

            SetText("summary",
                Localization.F(Localization.Common.Stars,
                    ProgressQuery.EarnedStars(_game.Database), _game.Database.TotalStars));

            SetText("credits", Localization.F(Localization.Common.Credits, $"{ProgressManager.Credits:N0}"));
        }
    }
}
