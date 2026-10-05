using System.Collections.Generic;
using AimTrainer.Audio;
using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.Progress;
using AimTrainer.UI.Components;
using AimTrainer.Upgrades;
using TMPro;
using UnityEngine;

namespace AimTrainer.UI.Controllers {
    /// <summary>
    ///     Экран улучшений.
    ///     Каждое улучшение имеет несколько уровней и растущую стоимость;
    ///     покупка списывает игровую валюту и сразу влияет на следующий уровень.
    ///     Разметка строки задана декларативно через <see cref="UiKit" />:
    ///     координаты заданы один раз и не требуют ручной правки якорей и пивотов.
    /// </summary>
    public sealed class UpgradesController : MonoBehaviour {
        private const float RowWidth = 1400f;
        private const float RowHeight = 190f;

        [SerializeField] private Transform content;
        [SerializeField] private TextMeshProUGUI creditsLabel;
        private readonly List<RowWidgets> _rows = new List<RowWidgets>();

        private GameManager _game;

        private void Start() {
            _game = GameManager.Ensure();
            Build();
        }

        private void OnEnable() {
            ProgressManager.Changed += Refresh;
        }

        private void OnDisable() {
            ProgressManager.Changed -= Refresh;
        }

        private void Build() {
            if (_game?.Database?.upgrades == null)
                return;

            foreach (UpgradeDefinition upgrade in _game.Database.upgrades) {
                if (upgrade != null)
                    _rows.Add(BuildRow(upgrade));
            }

            Refresh();
        }

        private RowWidgets BuildRow(UpgradeDefinition upgrade) {
            UiPanel row = UiKit.Row(content, upgrade.id, Theme.Surface, RowWidth, RowHeight);

            row.Stripe(upgrade.iconColor).At(UiEdge.MiddleLeft, 24).Size(6, 96);

            row.Text("Title", Localization.T(upgrade.displayName).ToUpperInvariant())
                .Font(28, Theme.TextMain).Bold().Wrap()
                .At(UiEdge.MiddleLeft, 48, 66).Size(540, 46);

            // Описание переносится на две строки: длинные формулировки
            // иначе выходят за строку и наезжают на соседние элементы.
            row.Text("Description", Localization.T(upgrade.description))
                .Font(Theme.FontCaption, Theme.TextDim).Wrap()
                .At(UiEdge.MiddleLeft, 48, 8).Size(540, 58);

            UiPanel[] pips = row.Pips(upgrade.EffectiveMaxLevel, Theme.ButtonDisabled,
                UiEdge.MiddleLeft, 48, -64, 28, 8, 36);

            UiText effect = row.Text("Effect", string.Empty)
                .Font(Theme.FontBody, Theme.Accent)
                .At(UiEdge.MiddleLeft, 640, 40).Size(340, 40);

            UiButton buy = row.Button("Buy", Localization.T(Localization.UpgradesScreen.Buy), Theme.Accent, () => Purchase(upgrade))
                .At(UiEdge.MiddleLeft, 1100, 40).Size(260, 70);

            UiText cost = row.Text("Cost", string.Empty)
                .Font(Theme.FontCaption, Theme.TextDim)
                .At(UiEdge.MiddleLeft, 1100, -40).Size(260, 28);

            return new RowWidgets {
                Upgrade = upgrade,
                Pips = pips,
                Effect = effect,
                Buy = buy,
                Cost = cost
            };
        }

        private void Purchase(UpgradeDefinition upgrade) {
            bool purchased = UpgradeManager.TryPurchase(upgrade);

            if (purchased)
                AudioManager.Instance?.PlaySfx(Sfx.StarEarned, 0.6f);
            else
                AudioManager.Instance?.PlaySfx(Sfx.UiDenied);
        }

        /// <summary>Обновляет состояние всех строк после покупки.</summary>
        private void Refresh() {
            if (_game?.Database == null)
                return;

            foreach (RowWidgets row in _rows)
                RefreshRow(row);

            if (creditsLabel != null)
                creditsLabel.text = Localization.F(Localization.Common.Credits, $"{ProgressManager.Credits:N0}");
        }

        private static void RefreshRow(RowWidgets row) {
            int level = UpgradeManager.LevelOf(row.Upgrade);
            bool maxed = UpgradeManager.IsMaxed(row.Upgrade);
            int cost = maxed ? 0 : UpgradeManager.NextCost(row.Upgrade);
            bool affordable = ProgressManager.Credits >= cost;

            for (int i = 0; i < row.Pips.Length; i++)
                row.Pips[i].Background(i < level ? Theme.Accent : Theme.ButtonDisabled);

            row.Effect.Caption(DescribeEffect(row.Upgrade, level));

            row.Buy.Caption(maxed ? Localization.T(Localization.Common.Maximized) : Localization.F(Localization.Common.BuyLevel, level + 1))
                .Interactable(!maxed && affordable);

            row.Cost.Caption(maxed ? string.Empty : Localization.F(Localization.Common.CreditsCost, $"{cost:N0}"))
                .Font(Theme.FontCaption, affordable ? Theme.TextDim : Theme.Negative);
        }

        /// <summary>Человекочитаемое описание текущего эффекта улучшения.</summary>
        private static string DescribeEffect(UpgradeDefinition upgrade, int level) {
            if (level <= 0)
                return Localization.T(Localization.Common.NotBought);

            float value = upgrade.ValueForLevel(level);

            switch (upgrade.effect) {
                case UpgradeEffectType.WeaponSpread:
                    return Localization.F(Localization.UpgradeEffect.SpreadDown, Percent(value));
                case UpgradeEffectType.MagazineSize:
                    return Localization.F(Localization.UpgradeEffect.MagazineUp, Mathf.RoundToInt(value * 10f));
                case UpgradeEffectType.ReloadSpeed:
                    return Localization.F(Localization.UpgradeEffect.ReloadDown, Percent(value));
                case UpgradeEffectType.ComboMultiplier:
                    return Localization.F(Localization.UpgradeEffect.ComboUp, $"{value:0.00}");
                case UpgradeEffectType.ScoreGain:
                    return Localization.F(Localization.UpgradeEffect.ScoreUp, Percent(value));
                case UpgradeEffectType.TargetSpeed:
                    return Localization.F(Localization.UpgradeEffect.TargetSpeedDown, Percent(value));
                case UpgradeEffectType.LevelTime:
                    return Localization.F(Localization.UpgradeEffect.ExtraTime, Mathf.RoundToInt(value * 10f));
                default:
                    return string.Empty;
            }
        }

        private static string Percent(float value) {
            return $"{value * 100f:0}%";
        }

        private sealed class RowWidgets {
            public UiButton Buy;
            public UiText Cost;
            public UiText Effect;
            public UiPanel[] Pips;
            public UpgradeDefinition Upgrade;
        }
    }
}