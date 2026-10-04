using System.Collections.Generic;
using AimTrainer.Audio;
using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.Progress;
using AimTrainer.UI.Components;
using AimTrainer.Upgrades;
using TMPro;
using UnityEngine;

namespace AimTrainer.UI.Controllers
{
    /// <summary>
    /// Экран улучшений (раздел 9 ТЗ).
    /// Каждое улучшение имеет несколько уровней и растущую стоимость;
    /// покупка списывает игровую валюту и сразу влияет на следующий уровень.
    ///
    /// Разметка строки задана декларативно через <see cref="UiKit"/>:
    /// координаты заданы один раз и не требуют ручной правки якорей и пивотов.
    /// </summary>
    public sealed class UpgradesController : MonoBehaviour
    {
        private const float RowWidth = 1400f;
        private const float RowHeight = 190f;

        [SerializeField] private Transform content;
        [SerializeField] private TextMeshProUGUI creditsLabel;

        private GameManager _game;
        private readonly List<RowWidgets> _rows = new();

        private void Start()
        {
            _game = GameManager.Ensure();
            Build();
        }

        private void OnEnable() => ProgressManager.Changed += Refresh;

        private void OnDisable() => ProgressManager.Changed -= Refresh;

        private void Build()
        {
            if (_game?.Database?.upgrades == null)
                return;

            foreach (UpgradeDefinition upgrade in _game.Database.upgrades)
            {
                if (upgrade != null)
                    _rows.Add(BuildRow(upgrade));
            }

            Refresh();
        }

        private RowWidgets BuildRow(UpgradeDefinition upgrade)
        {
            UiPanel row = UiKit.Row(content, upgrade.id, UiTheme.Surface, RowWidth, RowHeight);

            row.Stripe(upgrade.iconColor).At(UiEdge.MiddleLeft, 24).Size(6, 96);

            row.Text("Title", upgrade.displayName.ToUpperInvariant())
                .Font(28, UiTheme.TextMain).Bold().Wrap()
                .At(UiEdge.MiddleLeft, 48, 66).Size(540, 46);

            // Описание переносится на две строки: длинные формулировки
            // иначе выходят за строку и наезжают на соседние элементы.
            row.Text("Description", upgrade.description)
                .Font(UiTheme.FontCaption, UiTheme.TextDim).Wrap()
                .At(UiEdge.MiddleLeft, 48, 8).Size(540, 58);

            UiPanel[] pips = row.Pips(upgrade.EffectiveMaxLevel, UiTheme.ButtonDisabled,
                UiEdge.MiddleLeft, 48, -64, 28, 8, 36);

            UiText effect = row.Text("Effect", string.Empty)
                .Font(UiTheme.FontBody, UiTheme.Accent)
                .At(UiEdge.MiddleLeft, 640, 40).Size(340, 40);

            UiButton buy = row.Button("Buy", "УЛУЧШИТЬ", UiTheme.Accent, () => Purchase(upgrade))
                .At(UiEdge.MiddleLeft, 1100, 40).Size(260, 70);

            UiText cost = row.Text("Cost", string.Empty)
                .Font(UiTheme.FontCaption, UiTheme.TextDim)
                .At(UiEdge.MiddleLeft, 1100, -40).Size(260, 28);

            return new RowWidgets
            {
                Upgrade = upgrade,
                Pips = pips,
                Effect = effect,
                Buy = buy,
                Cost = cost
            };
        }

        private void Purchase(UpgradeDefinition upgrade)
        {
            bool purchased = UpgradeManager.TryPurchase(upgrade);

            if (purchased)
                AudioManager.Instance?.PlaySfx(Sfx.StarEarned, 0.6f);
            else
                AudioManager.Instance?.PlaySfx(Sfx.UiDenied);
        }

        /// <summary>Обновляет состояние всех строк после покупки.</summary>
        private void Refresh()
        {
            if (_game?.Database == null)
                return;

            foreach (RowWidgets row in _rows)
                RefreshRow(row);

            if (creditsLabel != null)
                creditsLabel.text = $"КРЕДИТЫ  {ProgressManager.Credits:N0}";
        }

        private static void RefreshRow(RowWidgets row)
        {
            int level = UpgradeManager.LevelOf(row.Upgrade);
            bool maxed = UpgradeManager.IsMaxed(row.Upgrade);
            int cost = maxed ? 0 : UpgradeManager.NextCost(row.Upgrade);
            bool affordable = ProgressManager.Credits >= cost;

            for (int i = 0; i < row.Pips.Length; i++)
                row.Pips[i].Background(i < level ? UiTheme.Accent : UiTheme.ButtonDisabled);

            row.Effect.Caption(DescribeEffect(row.Upgrade, level));

            row.Buy.Caption(maxed ? "МАКСИМУМ" : $"КУПИТЬ УР. {level + 1}")
                .Interactable(!maxed && affordable);

            row.Cost.Caption(maxed ? string.Empty : $"{cost:N0} кредитов")
                .Font(UiTheme.FontCaption, affordable ? UiTheme.TextDim : UiTheme.Negative);
        }

        /// <summary>Человекочитаемое описание текущего эффекта улучшения.</summary>
        private static string DescribeEffect(UpgradeDefinition upgrade, int level)
        {
            if (level <= 0)
                return "не куплено";

            float value = upgrade.ValueForLevel(level);

            switch (upgrade.effect)
            {
                case UpgradeEffectType.WeaponSpread:
                    return $"разброс −{Percent(value)}";
                case UpgradeEffectType.MagazineSize:
                    return $"магазин +{Mathf.RoundToInt(value * 10f)}";
                case UpgradeEffectType.ReloadSpeed:
                    return $"перезарядка −{Percent(value)}";
                case UpgradeEffectType.ComboMultiplier:
                    return $"комбо +{value:0.00}";
                case UpgradeEffectType.ScoreGain:
                    return $"очки +{Percent(value)}";
                case UpgradeEffectType.TargetSpeed:
                    return $"мишени −{Percent(value)} скорости";
                case UpgradeEffectType.LevelTime:
                    return $"время +{Mathf.RoundToInt(value * 10f)} с";
                default:
                    return string.Empty;
            }
        }

        private static string Percent(float value) => $"{value * 100f:0}%";

        private sealed class RowWidgets
        {
            public UpgradeDefinition Upgrade;
            public UiPanel[] Pips;
            public UiText Effect;
            public UiButton Buy;
            public UiText Cost;
        }
    }
}