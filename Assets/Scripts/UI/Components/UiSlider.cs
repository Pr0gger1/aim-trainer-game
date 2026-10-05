using System;
using UnityEngine;
using UnityEngine.UI;

namespace AimTrainer.UI.Components {
 
    /// <summary>
    ///     Ползунок: дорожка, заполнение и бегунок. Значение живёт в виджете,
    ///     наружу отдаётся только событие изменения.
    /// </summary>
    public sealed class UiSlider : UiNode<UiSlider> {
        private readonly RectTransform _handle;

        private readonly Slider _slider;

        internal UiSlider(RectTransform rect, Slider slider, RectTransform handle) : base(rect) {
            _slider = slider;
            _handle = handle;
        }

        /// <summary>Строка-владелец виджета: её можно скрыть вместе с ним.</summary>
        public UiPanel Row { get; set; }

        public float Value {
            get => _slider.value;
            set => _slider.SetValueWithoutNotify(value);
        }

        public UiSlider Range(float minimum, float maximum) {
            _slider.minValue = minimum;
            _slider.maxValue = maximum;
            return this;
        }

        /// <summary>Задаёт начальное значение: без уведомления подписчиков.</summary>
        public UiSlider InitialValue(float value) {
            _slider.SetValueWithoutNotify(value);
            MoveHandle(value);
            return this;
        }

        /// <summary>Подписка на изменение значения и на «применение» (звук, пересчёт).</summary>
        public UiSlider OnValueChanged(Action<float> onChanged, Action onApplied = null) {
            _slider.onValueChanged.AddListener(value => {
                MoveHandle(value);
                onChanged?.Invoke(value);
                onApplied?.Invoke();
            });

            return this;
        }

        private void MoveHandle(float value) {
            float range = Mathf.Max(0.0001f, _slider.maxValue - _slider.minValue);
            float progress = Mathf.Clamp01((value - _slider.minValue) / range);

            _handle.anchorMin = new Vector2(progress, 0.5f);
            _handle.anchorMax = new Vector2(progress, 0.5f);
        }
    }
}