using System.Collections.Generic;
using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.UI.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AimTrainer.UI.Controllers {
    /// <summary>
    ///     Арсенал (раздел 6 ТЗ).
    ///     Показывает характеристики каждого типа оружия и позволяет выбрать,
    ///     с каким оружием пройти выбранный уровень.
    /// </summary>
    public sealed class ArsenalController : MonoBehaviour {
        private const float CardWidth = 1400f;
        private const float CardHeight = 220f;

        /// <summary>Характеристики оружия раскладываются в две колонки по три строки.</summary>
        private static readonly UiGrid StatGrid = UiGrid.Even(
            2, 620, 50, 390, 32, 400, 44);

        [SerializeField] private Transform content;
        [SerializeField] private TextMeshProUGUI levelLabel;
        [SerializeField] private TextMeshProUGUI totalScoreLabel;
        [SerializeField] private Button startButton;
        [SerializeField] private GameObject startHint;
        private readonly List<CardWidgets> _cards = new List<CardWidgets>();

        private GameManager _game;

        private void Start() {
            _game = GameManager.Ensure();
            Build();
        }

        private void Build() {
            if (_game?.Database == null)
                return;

            foreach (WeaponDefinition weapon in OrderedWeapons())
                _cards.Add(BuildCard(weapon));

            RefreshSelection();
        }

        private IEnumerable<WeaponDefinition> OrderedWeapons() {
            List<WeaponDefinition> weapons = new List<WeaponDefinition>();

            if (_game.Database.weapons == null)
                return weapons;

            foreach (WeaponDefinition weapon in _game.Database.weapons) {
                if (weapon != null)
                    weapons.Add(weapon);
            }

            weapons.Sort((a, b) => a.order.CompareTo(b.order));
            return weapons;
        }

        private CardWidgets BuildCard(WeaponDefinition weapon) {
            bool unlocked = _game.IsWeaponUnlocked(weapon);
            bool selected = _game.SelectedWeapon == weapon;

            UiPanel card = UiKit.Row(content, weapon.id, BackgroundFor(selected, unlocked), CardWidth, CardHeight);

            card.Stripe(weapon.tint).At(UiEdge.MiddleLeft, 24).Size(6, 130);

            // Название и описание переносятся: без переноса длинный текст
            // выходит за карточку и наезжает на колонку характеристик.
            card.Text("Title", TitleFor(weapon, unlocked))
                .Font(34, unlocked ? UiTheme.TextMain : UiTheme.TextDim).Bold().Wrap()
                .At(UiEdge.MiddleLeft, 48, 60).Size(520, 96);

            card.Text("Description", DescriptionFor(weapon, unlocked))
                .Font(UiTheme.FontCaption, UiTheme.TextDim).Wrap()
                .At(UiEdge.MiddleLeft, 48, -50).Size(520, 60);

            string[] stats = StatsFor(weapon);
            for (int i = 0; i < stats.Length; i++) {
                card.Text($"Stat{i}", stats[i])
                    .Font(UiTheme.FontCaption, unlocked ? UiTheme.TextDim : UiTheme.WithAlpha(UiTheme.TextDim, 0.45f))
                    .Wrap()
                    .AtCell(StatGrid, i);
            }

            Outline outline = card.GameObject.AddComponent<Outline>();
            outline.effectColor = UiTheme.Accent;
            outline.effectDistance = new Vector2(2f, -2f);
            outline.enabled = selected;

            card.GameObject.AddComponent<Button>();
            card.GameObject.AddComponent<UiFeedback>();

            Button button = card.GameObject.GetComponent<Button>();
            button.targetGraphic = card.Image;
            UiKit.ApplyButtonColors(button);
            button.interactable = unlocked;

            if (unlocked)
                button.onClick.AddListener(() => Select(weapon));

            return new CardWidgets {
                Weapon = weapon,
                Outline = outline,
                Button = button
            };
        }

        private static Color BackgroundFor(bool selected, bool unlocked) {
            return selected ? UiTheme.SurfaceRaised
                : unlocked ? UiTheme.Surface
                : UiTheme.Hex("#0E1320");
        }

        private static string TitleFor(WeaponDefinition weapon, bool unlocked) {
            return unlocked
                ? weapon.displayName.ToUpperInvariant()
                : "ЗАКРЫТО  " + weapon.displayName.ToUpperInvariant();
        }

        private static string DescriptionFor(WeaponDefinition weapon, bool unlocked) {
            return unlocked
                ? weapon.description
                : $"Накопите {weapon.unlockScore:N0} очков, чтобы открыть";
        }

        private static string[] StatsFor(WeaponDefinition weapon) {
            return new[] {
                $"СКОРОСТРЕЛЬНОСТЬ  {weapon.FireRateLabel}",
                $"МАГАЗИН  {weapon.magazineSize}",
                $"ПЕРЕЗАРЯДКА  {weapon.reloadTime:0.00} с",
                $"РАЗБРОС  {weapon.SpreadLabel}",
                $"ЭЛЕМЕНТЫ  {weapon.pellets}",
                $"ОЧКИ  ×{weapon.scoreMultiplier:0.00}"
            };
        }

        private void Select(WeaponDefinition weapon) {
            _game.SelectWeapon(weapon);
            RefreshSelection();
        }

        private void RefreshSelection() {
            foreach (CardWidgets card in _cards)
                card.Outline.enabled = card.Weapon == _game.SelectedWeapon;

            if (levelLabel != null && _game.SelectedLevel != null) {
                levelLabel.text =
                    $"УРОВЕНЬ {_game.SelectedLevel.number}  ·  {_game.SelectedLevel.TypeLabel.ToUpperInvariant()}";
            }

            if (totalScoreLabel != null && _game.Database != null)
                totalScoreLabel.text = $"ВСЕГО ОЧКОВ  {_game.Database.TotalScore:N0}";

            if (startButton != null)
                startButton.interactable = _game.SelectedLevel != null;

            if (startHint != null)
                startHint.SetActive(_game.SelectedLevel == null);
        }

        private sealed class CardWidgets {
            public Button Button;
            public Outline Outline;
            public WeaponDefinition Weapon;
        }
    }
}