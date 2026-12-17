using System.Collections;
using AimTrainer.Core;
using AimTrainer.Foundation;
using AimTrainer.Gameplay.Bonuses;
using AimTrainer.Gameplay.Scoring;
using AimTrainer.Scoring;
using AimTrainer.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

namespace AimTrainer.UI.Controllers {
    /// <summary>
    ///     Игровой интерфейс во время тренировки.
    ///     Показывает очки, таймер, попадания, промахи, точность, серию,
    ///     оружие, состояние магазина и активные бонусы.
    ///
    ///     HUD не перехватывает мышь: игрок стреляет в мир, а не по панелям,
    ///     поэтому все элементы внутри корня объявлены неинтерактивными.
    /// </summary>
    public sealed class HudController : ToolkitScreen {
        private const int MaxVisibleBonuses = 4;
        private const string ScopeSpritePath = "Sprites/SniperScope";

        private LevelManager _level;
        private VisualElement _hud;
        private VisualElement _hudContent;
        private VisualElement _scope;
        private VisualElement _scopeLens;
        private VisualElement _scopeBarLeft;
        private VisualElement _scopeBarRight;
        private VisualElement _scopeBarTop;
        private VisualElement _scopeBarBottom;
        private VisualElement _comboTrack;
        private VisualElement _comboFill;
        private VisualElement _reloadTrack;
        private VisualElement _reloadFill;
        private Label _score;
        private Label _timer;
        private Label _levelLabel;
        private Label _hits;
        private Label _misses;
        private Label _accuracy;
        private Label _combo;
        private Label _weapon;
        private Label _ammo;
        private Label _reserve;
        private Label[] _bonusLabels;

        private IEnumerator Start() {
            yield return Localization.WaitForReady();

            _level = LevelManager.Instance;

            if (!HasRoot) {
                Debug.LogError("[Hud] UIDocument не построил дерево: " +
                               "проверьте panelSettings и visualTreeAsset на объекте сцены.");
                yield break;
            }

            CacheElements();

            if (_level != null)
                _level.Updated += OnSnapshot;
        }

        private void OnDisable() {
            if (_level != null)
                _level.Updated -= OnSnapshot;
        }

        private void CacheElements() {
            _hud = Get("hud");
            _hudContent = Get("hudContent");
            _scope = Get("scope");
            _scopeLens = Get("scopeLens");
            _scopeBarLeft = Get("scopeBarLeft");
            _scopeBarRight = Get("scopeBarRight");
            _scopeBarTop = Get("scopeBarTop");
            _scopeBarBottom = Get("scopeBarBottom");
            _score = GetLabel("score");
            _timer = GetLabel("timer");
            _levelLabel = GetLabel("level");
            _hits = GetLabel("hits");
            _misses = GetLabel("misses");
            _accuracy = GetLabel("accuracy");
            _combo = GetLabel("combo");
            _weapon = GetLabel("weapon");
            _ammo = GetLabel("ammo");
            _reserve = GetLabel("reserve");
            _comboTrack = Get("comboTrack");
            _comboFill = Get("comboFill");
            _reloadTrack = Get("reloadTrack");
            _reloadFill = Get("reloadFill");

            _bonusLabels = new[] {
                GetLabel("bonus0"), GetLabel("bonus1"), GetLabel("bonus2"), GetLabel("bonus3")
            };

            IgnorePicking(_hud);
            ApplyScopeSprite();

            if (_scope != null)
                _scope.RegisterCallback<GeometryChangedEvent>(OnScopeGeometryChanged);
        }

        private void OnScopeGeometryChanged(GeometryChangedEvent _) {
            UpdateScopeLayout();
        }

        private void UpdateScopeLayout() {
            if (_scope == null || _scopeLens == null)
                return;

            float width = _scope.layout.width;
            float height = _scope.layout.height;

            if (width <= 0f || height <= 0f)
                return;

            float side = Mathf.Min(width, height);
            float horizontal = Mathf.Max(0f, (width - side) * 0.5f);
            float vertical = Mathf.Max(0f, (height - side) * 0.5f);

            _scopeLens.style.width = side;
            _scopeLens.style.height = side;

            if (_scopeBarLeft != null)
                _scopeBarLeft.style.width = horizontal;

            if (_scopeBarRight != null)
                _scopeBarRight.style.width = horizontal;

            if (_scopeBarTop != null)
                _scopeBarTop.style.height = vertical;

            if (_scopeBarBottom != null)
                _scopeBarBottom.style.height = vertical;
        }

        /// <summary>
        ///     Спрайт оптики берётся из Resources, а не из USS: панель UI Toolkit
        ///     не знает о ресурсах игры, а путь к картинке остаётся в одном месте.
        /// </summary>
        private void ApplyScopeSprite() {
            if (_scopeLens == null)
                return;

            Sprite sprite = Resources.Load<Sprite>(ScopeSpritePath);

            if (sprite == null) {
                Debug.LogError($"[Hud] Нет спрайта оптики '{ScopeSpritePath}': " +
                               "при взгляде в прицел экран останется чёрным.");
                return;
            }

            _scopeLens.style.backgroundImage = new StyleBackground(sprite);
        }

        private void ApplyScope(bool aiming) {
            // скрываем интерфейс в игре в момент прицеливания
            Show(_hudContent, !aiming);
            Show(_scope, aiming);
        }

        private void OnSnapshot(HudSnapshot snapshot) {
            SetText(_score, snapshot.Score.ToString("N0"));

            SetText(_timer, LevelResult.FormatSeconds(snapshot.TimeRemaining));

            if (_timer != null)
                _timer.style.color = snapshot.TimeRemaining <= 10f ? Theme.Negative : Theme.TextMain;

            if (_levelLabel != null)
                _levelLabel.text = $"{snapshot.LevelTitle}  ·  {snapshot.LevelSubtitle}";

            SetText(_hits, Localization.F(Localization.Hud.Hits, snapshot.Hits));
            SetText(_misses, Localization.F(Localization.Hud.Misses, snapshot.Misses));
            SetText(_accuracy, Localization.F(Localization.Hud.Accuracy, $"{snapshot.Accuracy:0.#}"));

            UpdateCombo(snapshot);
            UpdateAmmo(snapshot);
            UpdateBonuses(snapshot);
            ApplyScope(snapshot.IsAiming);
        }

        private void UpdateCombo(HudSnapshot snapshot) {
            bool active = snapshot.ComboMultiplier > 1f;

            SetText(_combo, active
                ? Localization.F(Localization.Common.Combo, $"{snapshot.ComboMultiplier:0.00}", snapshot.Combo)
                : Localization.T(Localization.Common.ComboEmpty));

            if (_combo != null)
                _combo.style.color = active ? Theme.Accent : Theme.TextDim;

            Show(_comboTrack, active);

            if (active)
                SetFill(_comboFill, Mathf.Clamp01(snapshot.Combo / NextComboGoal(snapshot.Combo)));
        }

        /// <summary>Сколько попаданий осталось до следующего множителя серии.</summary>
        private static float NextComboGoal(int streak) {
            int threshold = ComboRules.NextThreshold(streak);
            return threshold > 0 ? threshold : Mathf.Max(streak, 1);
        }

        private void UpdateAmmo(HudSnapshot snapshot) {
            SetText(_weapon, snapshot.Weapon != null
                ? Localization.T(snapshot.Weapon.displayName).ToUpperInvariant()
                : "—");

            SetText(_ammo, $"{snapshot.AmmoInMagazine} / {snapshot.MagazineSize}");

            if (_ammo != null)
                _ammo.style.color = snapshot.AmmoInMagazine == 0 ? Theme.Negative : Theme.TextMain;

            if (_reserve != null) {
                bool showReserve = !snapshot.UnlimitedShots && snapshot.ShotsRemaining <= snapshot.MagazineSize * 3;

                Show(_reserve, showReserve);
                _reserve.text = Localization.F(Localization.Hud.Reserve, snapshot.ShotsRemaining);
                _reserve.style.color = snapshot.ShotsRemaining <= 5 ? Theme.Negative : Theme.TextDim;
            }

            Show(_reloadTrack, snapshot.IsReloading);
            SetFill(_reloadFill, snapshot.ReloadProgress);
        }

        private void UpdateBonuses(HudSnapshot snapshot) {
            int count = Mathf.Min(MaxVisibleBonuses, snapshot.Bonuses?.Count ?? 0);

            for (int i = 0; i < _bonusLabels.Length; i++) {
                bool visible = i < count;

                Show(_bonusLabels[i], visible);

                if (!visible)
                    continue;

                ActiveBonusInfo bonus = snapshot.Bonuses[i];
                _bonusLabels[i].text = Localization.F(Localization.Hud.BonusTimer,
                    Localization.T(bonus.Label), $"{bonus.Remaining:0.0}");
                _bonusLabels[i].style.color = bonus.Color;
            }
        }

        /// <summary>Скрывает интерфейс, например при открытом экране паузы.</summary>
        public void SetVisible(bool visible) {
            // Оптика лежит внутри hud, поэтому скрывается вместе с ним;
            // отдельная установка её display сбрасывала бы состояние на паузе.
            Show(_hud, visible);
        }

        private static void SetText(Label label, string value) {
            if (label != null)
                label.text = value ?? string.Empty;
        }

        /// <summary>
        ///     HUD не должен перехватывать клики: выстрел идёт в мир. Кликабельны
        ///     только кнопки паузы, а она лежит вне корня hud.
        /// </summary>
        private static void IgnorePicking(VisualElement scope) {
            if (scope == null)
                return;

            scope.pickingMode = PickingMode.Ignore;
            scope.Query<VisualElement>().ForEach(element => element.pickingMode = PickingMode.Ignore);
        }
    }
}
