using System.Collections;
using System.Collections.Generic;
using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.Foundation;
using AimTrainer.Gameplay.Audio;
using AimTrainer.Gameplay.Upgrades;
using AimTrainer.Progress;
using AimTrainer.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

namespace AimTrainer.UI.Controllers {
    /// <summary>
    ///     Экран улучшений.
    ///     Каждое улучшение имеет несколько уровней и растущую стоимость;
    ///     покупка списывает игровую валюту и сразу влияет на следующий уровень.
    ///
    ///     ListView переиспользует строки при прокрутке, поэтому подписки на
    ///     кнопку навешиваются в makeItem (один раз на элемент), а данные —
    ///     в bindItem. Подписка в bindItem накапливалась бы с каждым
    ///     переиспользованием: одно нажатие покупало бы несколько уровней.
    /// </summary>
    public sealed class UpgradesController : ToolkitScreen {
        /// <summary>Высота строки вместе с отступом снизу — её требует фиксированная виртуализация.</summary>
        private const float RowHeight = 190f;

        [SerializeField] private VisualTreeAsset rowTemplate;

        private readonly List<UpgradeEntity> _upgrades = new List<UpgradeEntity>();

        private GameManager _game;
        private ListView _list;

        private IEnumerator Start() {
            yield return Localization.WaitForReady();

            _game = GameManager.Ensure();

            if (!HasRoot) {
                Debug.LogError("[Upgrades] UIDocument не построил дерево: " +
                               "проверьте panelSettings и visualTreeAsset на объекте сцены.");
                yield break;
            }

            BindHeader(Localization.UpgradesScreen.Title, Localization.UpgradesScreen.Subtitle);
            BindFooter("back", Localization.Common.Back, MenuDestination.MainMenu);
            FillUpgrades();
            BindList();

            ProgressManager.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() {
            ProgressManager.Changed -= Refresh;
        }

        private void FillUpgrades() {
            _upgrades.Clear();

            if (_game?.Database?.upgrades == null)
                return;

            foreach (UpgradeEntity upgrade in _game.Database.upgrades) {
                if (upgrade != null)
                    _upgrades.Add(upgrade);
            }
        }

        private void BindList() {
            _list = Get<ListView>("list");

            if (_list == null) {
                LogMissing("list");
                return;
            }

            if (rowTemplate == null) {
                Debug.LogError("[Upgrades] Не назначен шаблон строки rowTemplate.");
                return;
            }

            _list.fixedItemHeight = RowHeight;
            _list.selectionType = SelectionType.None;
            _list.itemsSource = _upgrades;

            _list.makeItem = () => {
                TemplateContainer item = rowTemplate.Instantiate();
                Button buy = item.Q<Button>("buy");

                // Элемент переиспользуется для разных улучшений, поэтому обработчик
                // один и берёт данные из userData, а не из замыкания на index.
                buy.RegisterCallback<ClickEvent>(_ => Purchase(item.userData as UpgradeEntity));
                HookFeedback(buy);

                return item;
            };

            _list.bindItem = (element, index) => {
                UpgradeEntity upgrade = _upgrades[index];
                element.userData = upgrade;
                BindRow(element, upgrade);
            };
        }

        private void BindRow(VisualElement row, UpgradeEntity upgrade) {
            int level = UpgradeManager.LevelOf(upgrade);
            bool maxed = UpgradeManager.IsMaxed(upgrade);
            int cost = maxed ? 0 : UpgradeManager.NextCost(upgrade);
            bool affordable = ProgressManager.Credits >= cost;

            SetText(row, "title", Localization.T(upgrade.displayName).ToUpperInvariant());
            SetText(row, "description", Localization.T(upgrade.description));
            SetText(row, "effect", DescribeEffect(upgrade, level));

            VisualElement stripe = row.Q("stripe");

            if (stripe != null)
                stripe.style.backgroundColor = upgrade.iconColor;

            BuildPips(row.Q("pips"), upgrade.EffectiveMaxLevel, level);

            Button buy = row.Q<Button>("buy");
            buy.text = maxed
                ? Localization.T(Localization.Common.Maximized)
                : Localization.F(Localization.Common.BuyLevel, level + 1);
            buy.SetEnabled(!maxed && affordable);

            Label costLabel = row.Q<Label>("cost");
            costLabel.text = maxed
                ? string.Empty
                : Localization.F(Localization.Common.CreditsCost, $"{cost:N0}");
            costLabel.style.color = affordable ? Theme.TextDim : Theme.Negative;
        }

        /// <summary>
        ///     Покупка уровня. Метод публичный, чтобы PlayMode-тест проверял её
        ///     напрямую: эмуляция настоящего клика в UI Toolkit требует событий панели.
        /// </summary>
        public void Purchase(UpgradeEntity upgrade) {
            bool purchased = UpgradeManager.TryPurchase(upgrade);

            if (AudioManager.Exists) {
                AudioManager.Instance.PlaySfx(purchased ? Sfx.StarEarned : Sfx.UiDenied,
                    purchased ? 0.6f : 1f);
            }

            Refresh();
        }

        private void Refresh() {
            if (_list == null)
                return;

            // Перерисовываются только видимые строки: остальные получат данные
            // при прокрутке.
            _list.RefreshItems();

            SetText("credits", Localization.F(Localization.Common.Credits, $"{ProgressManager.Credits:N0}"));
        }

        private static void BuildPips(VisualElement host, int maximum, int level) {
            if (host == null)
                return;

            host.Clear();

            for (int i = 0; i < maximum; i++) {
                var pip = new VisualElement();
                pip.AddToClassList("pip");

                if (i < level)
                    pip.AddToClassList("pip--on");

                host.Add(pip);
            }
        }

        /// <summary>
        ///     Человекочитаемое описание текущего эффекта улучшения.
        ///     Публичный, чтобы тест проверял ту же формулировку, что видит игрок.
        /// </summary>
        public static string DescribeEffect(UpgradeEntity upgrade, int level) {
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
    }
}
