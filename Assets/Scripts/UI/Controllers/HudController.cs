using AimTrainer.Bonuses;
using AimTrainer.Core;
using AimTrainer.Scoring;
using AimTrainer.UI.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AimTrainer.UI.Controllers {
    /// <summary>
    ///     Игровой интерфейс во время тренировки.
    ///     Показывает очки, таймер, попадания, промахи, точность, серию,
    ///     оружие, состояние магазина и активные бонусы.
    /// </summary>
    public sealed class HudController : MonoBehaviour {
        private const int MaxVisibleBonuses = 4;

        [SerializeField] private LevelManager level;
        [SerializeField] private CrosshairController crosshair;

        [Header("Очки и таймер")] [SerializeField]
        private TextMeshProUGUI scoreLabel;

        [SerializeField] private TextMeshProUGUI timerLabel;
        [SerializeField] private TextMeshProUGUI levelLabel;

        [Header("Статистика")] [SerializeField]
        private TextMeshProUGUI hitsLabel;

        [SerializeField] private TextMeshProUGUI missesLabel;
        [SerializeField] private TextMeshProUGUI accuracyLabel;
        [SerializeField] private TextMeshProUGUI comboLabel;
        [SerializeField] private Image comboFill;

        [Header("Оружие")] [SerializeField] private TextMeshProUGUI weaponLabel;

        [SerializeField] private TextMeshProUGUI ammoLabel;
        [SerializeField] private TextMeshProUGUI reserveLabel;
        [SerializeField] private Image reloadFill;

        [Header("Бонусы")] [SerializeField] private Transform bonusContainer;

        private UiText[] _bonusLabels;
        private CanvasGroup[] _groups;

        private void Awake() {
            _groups = GetComponentsInChildren<CanvasGroup>(true);
            CreateBonusLabels();
        }

        private void OnEnable() {
            if (level != null)
                level.Updated += OnSnapshot;
        }

        private void OnDisable() {
            if (level != null)
                level.Updated -= OnSnapshot;
        }

        private void OnSnapshot(HudSnapshot snapshot) {
            scoreLabel.text = snapshot.Score.ToString("N0");

            timerLabel.text = LevelResult.FormatSeconds(snapshot.TimeRemaining);
            timerLabel.color = snapshot.TimeRemaining <= 10f ? Theme.Negative : Theme.TextMain;

            if (levelLabel != null)
                levelLabel.text = $"{snapshot.LevelTitle}  ·  {snapshot.LevelSubtitle}";

            hitsLabel.text = Localization.F(Localization.Hud.Hits, snapshot.Hits);
            missesLabel.text = Localization.F(Localization.Hud.Misses, snapshot.Misses);
            accuracyLabel.text = Localization.F(Localization.Hud.Accuracy, $"{snapshot.Accuracy:0.#}");

            UpdateCombo(snapshot);
            UpdateAmmo(snapshot);
            UpdateBonuses(snapshot);
        }

        private void UpdateCombo(HudSnapshot snapshot) {
            bool active = snapshot.ComboMultiplier > 1f;
            comboLabel.text = active
                ? Localization.F(Localization.Common.Combo, $"{snapshot.ComboMultiplier:0.00}", snapshot.Combo)
                : Localization.T(Localization.Common.ComboEmpty);

            comboLabel.color = active ? Theme.Accent : Theme.TextDim;

            if (comboFill != null) {
                comboFill.enabled = active;
                comboFill.fillAmount = Mathf.Clamp01(snapshot.Combo / NextComboGoal(snapshot.Combo));
            }
        }

        /// <summary>Сколько попаданий осталось до следующего множителя серии.</summary>
        private static float NextComboGoal(int streak) {
            int threshold = ComboRules.NextThreshold(streak);
            return threshold > 0 ? threshold : Mathf.Max(streak, 1);
        }

        private void UpdateAmmo(HudSnapshot snapshot) {
            weaponLabel.text = snapshot.Weapon != null
                ? Localization.T(snapshot.Weapon.displayName).ToUpperInvariant()
                : "—";

            ammoLabel.text = $"{snapshot.AmmoInMagazine} / {snapshot.MagazineSize}";
            ammoLabel.color = snapshot.AmmoInMagazine == 0 ? Theme.Negative : Theme.TextMain;

            if (reserveLabel != null) {
                bool showReserve = !snapshot.UnlimitedShots && snapshot.ShotsRemaining <= snapshot.MagazineSize * 3;
                reserveLabel.gameObject.SetActive(showReserve);
                reserveLabel.text = Localization.F(Localization.Hud.Reserve, snapshot.ShotsRemaining);
                reserveLabel.color = snapshot.ShotsRemaining <= 5 ? Theme.Negative : Theme.TextDim;
            }

            if (reloadFill == null)
                return;

            reloadFill.enabled = snapshot.IsReloading;
            reloadFill.fillAmount = snapshot.ReloadProgress;
        }

        private void UpdateBonuses(HudSnapshot snapshot) {
            int count = Mathf.Min(MaxVisibleBonuses, snapshot.Bonuses?.Count ?? 0);

            for (int i = 0; i < _bonusLabels.Length; i++) {
                bool visible = i < count;
                _bonusLabels[i].GameObject.SetActive(visible);

                if (!visible)
                    continue;

                ActiveBonusInfo bonus = snapshot.Bonuses[i];
                _bonusLabels[i].Caption(Localization.F(Localization.Hud.BonusTimer, Localization.T(bonus.Label), $"{bonus.Remaining:0.0}"))
                    .Font(Theme.FontCaption, bonus.Color);
            }
        }

        /// <summary>Бонусы создаются один раз: их количество ограничено и не меняется по ходу боя.</summary>
        private void CreateBonusLabels() {
            _bonusLabels = new UiText[MaxVisibleBonuses];

            for (int i = 0; i < MaxVisibleBonuses; i++) {
                // Позицию раскладывает VerticalLayoutGroup контейнера.
                _bonusLabels[i] = UiKit.Label(bonusContainer, $"Bonus{i}", string.Empty)
                    .Font(Theme.FontCaption, Theme.Star).Bold().Align(TextAlignmentOptions.Center);
            }
        }

        /// <summary>Скрывает интерфейс, например при открытом экране паузы.</summary>
        public void SetVisible(bool visible) {
            foreach (CanvasGroup group in _groups)
                group.alpha = visible ? 1f : 0f;

            crosshair?.SetVisible(visible);
        }
    }
}