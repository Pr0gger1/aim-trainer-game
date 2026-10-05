using System;
using UnityEngine;
using UnityEngine.UI;

namespace AimTrainer.UI.Components {
    /// <summary>Переключатель с перемещающимся бегунком.</summary>
    public sealed class UiToggle : UiNode<UiToggle> {
        private readonly RectTransform _knob;

        private readonly Toggle _toggle;

        internal UiToggle(RectTransform rect, Toggle toggle, RectTransform knob) : base(rect) {
            _toggle = toggle;
            _knob = knob;
        }

        /// <summary>Строка-владелец виджета.</summary>
        public UiPanel Row { get; set; }

        public bool Value {
            get => _toggle.isOn;
            set => _toggle.SetIsOnWithoutNotify(value);
        }

        public UiToggle OnValueChanged(Action<bool> onChanged) {
            _toggle.onValueChanged.AddListener(isOn => {
                MoveKnob(isOn);
                onChanged?.Invoke(isOn);
            });

            return this;
        }

        private void MoveKnob(bool isOn) {
            _knob.anchoredPosition = new Vector2(isOn ? 16f : -16f, 0f);
        }
    }
}