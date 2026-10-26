using AimTrainer.Core;
using AimTrainer.Progress;
using AimTrainer.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

namespace AimTrainer.UI.Controllers {
    /// <summary>
    ///     Прицел в центре экрана.
    ///     Тускнеет без патронов и скрывается, когда поверх игры открыт
    ///     интерфейс. Размер задаётся настройкой и от выстрела не меняется.
    /// </summary>
    public sealed class CrosshairController : ToolkitScreen {
        private LevelManager _level;
        private VisualElement _crosshair;
        private float _baseScale = 1f;

        private void Start() {
            _level = FindAnyObjectByType<LevelManager>();
            _baseScale = ProgressManager.CrosshairScale;

            if (!HasRoot) {
                Debug.LogError("[Crosshair] UIDocument не построил дерево: " +
                               "проверьте panelSettings и visualTreeAsset на объекте сцены.");
                return;
            }

            _crosshair = Get("crosshair");
            ApplyScale();
        }

        private void Update() {
            if (_crosshair == null)
                return;

            UpdateColor();
        }

        private void ApplyScale() {
            if (_crosshair == null)
                return;

            _crosshair.style.scale = new Scale(new Vector2(_baseScale, _baseScale));
        }

        /// <summary>Прицел краснеет, когда патроны закончились.</summary>
        private void UpdateColor() {
            if (_level?.Weapon == null)
                return;

            ApplyClass(_crosshair, "crosshair--empty", _level.Weapon.IsOutOfAmmo);
        }

        public void SetVisible(bool visible) {
            Show(_crosshair, visible);
        }
    }
}
