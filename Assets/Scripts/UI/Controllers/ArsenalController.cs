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
    ///     Арсенал.
    ///     Показывает характеристики каждого типа оружия и позволяет выбрать,
    ///     с каким оружием пройти выбранный уровень.
    ///
    ///     Карточка оружия — шаблон WeaponCard.uxml. Выбранная карточка получает
    ///     класс состояния, а не отдельную рамку-компонент: подсветка задана
    ///     в USS рядом с остальными цветами.
    /// </summary>
    public sealed class ArsenalController : ToolkitScreen {
        [SerializeField] private VisualTreeAsset cardTemplate;

        private readonly List<CardBinding> _cards = new List<CardBinding>();
        private GameManager _game;
        private Button _start;

        private IEnumerator Start() {
            yield return Localization.WaitForReady();

            _game = GameManager.Ensure();

            if (!HasRoot) {
                Debug.LogError("[Arsenal] UIDocument не построил дерево: " +
                               "проверьте panelSettings и visualTreeAsset на объекте сцены.");
                yield break;
            }

            BindHeader(Localization.ArsenalScreen.Title, Localization.ArsenalScreen.Subtitle);
            BindFooter("back", Localization.Common.Back, MenuDestination.MainMenu);
            BindStart();
            Build();
        }

        private void BindStart() {
            _start = GetButton("start");

            if (_start == null) {
                LogMissing("start");
                return;
            }

            _start.text = Localization.T(Localization.MainMenu.Start);
            _start.clicked += () => ToolkitNavigation.Go(MenuDestination.StartLevel);
        }

        private void Build() {
            VisualElement content = Get("content");

            if (content == null) {
                LogMissing("content");
                return;
            }

            content.Clear();
            _cards.Clear();

            if (_game?.Database == null)
                return;

            if (cardTemplate == null) {
                Debug.LogError("[Arsenal] Не назначен шаблон карточки cardTemplate.");
                return;
            }

            foreach (WeaponEntity weapon in OrderedWeapons()) {
                TemplateContainer card = cardTemplate.Instantiate();
                BindCard(card, weapon);
                content.Add(card);
                _cards.Add(new CardBinding(weapon, card));
            }

            RefreshSelection();
        }

        private IEnumerable<WeaponEntity> OrderedWeapons() {
            List<WeaponEntity> weapons = new List<WeaponEntity>();

            if (_game.Database.weapons == null)
                return weapons;

            foreach (WeaponEntity weapon in _game.Database.weapons) {
                if (weapon != null)
                    weapons.Add(weapon);
            }

            weapons.Sort((a, b) => a.order.CompareTo(b.order));
            return weapons;
        }

        private void BindCard(VisualElement card, WeaponEntity weapon) {
            bool unlocked = _game.IsWeaponUnlocked(weapon);

            ApplyClass(card, "weapon-card--locked", !unlocked);

            VisualElement stripe = card.Q("stripe");

            if (stripe != null)
                stripe.style.backgroundColor = weapon.tint;

            SetText(card, "title", TitleFor(weapon, unlocked));
            SetText(card, "description", DescriptionFor(weapon, unlocked));

            string[] stats = StatsFor(weapon);

            for (int i = 0; i < stats.Length; i++)
                SetText(card, $"stat{i}", stats[i]);

            if (unlocked) {
                HookFeedback(card);
                OnClick(card, () => Select(weapon));
            }
        }

        private static string TitleFor(WeaponEntity weapon, bool unlocked) {
            return unlocked
                ? Localization.T(weapon.displayName).ToUpperInvariant()
                : Localization.F(Localization.ArsenalScreen.LockedTitle,
                    Localization.T(weapon.displayName).ToUpperInvariant());
        }

        private static string DescriptionFor(WeaponEntity weapon, bool unlocked) {
            return unlocked
                ? Localization.T(weapon.description)
                : Localization.F(Localization.ArsenalScreen.UnlockHint, $"{weapon.unlockScore:N0}");
        }

        private static string[] StatsFor(WeaponEntity weapon) {
            return new[] {
                Localization.F(Localization.ArsenalScreen.FireRate, weapon.FireRateLabel),
                Localization.F(Localization.ArsenalScreen.Magazine, weapon.magazineSize),
                Localization.F(Localization.ArsenalScreen.Reload, $"{weapon.reloadTime:0.00}"),
                Localization.F(Localization.ArsenalScreen.Spread, weapon.SpreadLabel),
                Localization.F(Localization.ArsenalScreen.Pellets, weapon.pellets),
                Localization.F(Localization.ArsenalScreen.ScoreMultiplier, $"{weapon.scoreMultiplier:0.00}")
            };
        }

        private void Select(WeaponEntity weapon) {
            _game.SelectWeapon(weapon);
            RefreshSelection();
        }

        private void RefreshSelection() {
            foreach (CardBinding card in _cards)
                ApplyClass(card.Card, "weapon-card--selected", card.Weapon == _game.SelectedWeapon);

            if (_game.SelectedLevel != null) {
                SetText("level",
                    Localization.F(Localization.ArsenalScreen.SelectedLevel,
                        _game.SelectedLevel.number,
                        _game.SelectedLevel.TypeLabel.ToUpperInvariant()));
            }

            if (_game.Database != null)
                SetText("totalScore", Localization.F(Localization.ArsenalScreen.TotalScore,
                    $"{ProgressQuery.TotalScore(_game.Database):N0}"));

            if (_start != null)
                _start.SetEnabled(_game.SelectedLevel != null);
        }

        private readonly struct CardBinding {
            public CardBinding(WeaponEntity weapon, VisualElement card) {
                Weapon = weapon;
                Card = card;
            }

            public WeaponEntity Weapon { get; }
            public VisualElement Card { get; }
        }
    }
}
