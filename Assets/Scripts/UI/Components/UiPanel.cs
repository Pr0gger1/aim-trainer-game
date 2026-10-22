using AimTrainer.Core;
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AimTrainer.UI.Components {
   /// <summary>Панель: фон, прозрачность, предпочтительный размер для списков.</summary>
    public sealed class UiPanel : UiNode<UiPanel> {
        /// <summary>Ширина строки настройки: общая для ползунков и переключателей.</summary>
        public const float SettingsRowWidth = 1200f;

        /// <summary>Высота строки настройки.</summary>
        public const float SettingsRowHeight = 72f;

        internal UiPanel(RectTransform rect, Image image) : base(rect) => Image = image;

        public Image Image { get; }

        public UiPanel Background(Color color) {
            Image.color = color;
            return this;
        }

        public UiPanel Alpha(float alpha) {
            Color color = Image.color;
            color.a = alpha;
            Image.color = color;
            return this;
        }

        /// <summary>Размер, который список возьмёт у LayoutGroup.</summary>
        public UiPanel PreferredSize(float width, float height) {
            LayoutElement element = GameObject.GetComponent<LayoutElement>() ?? GameObject.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = height;
            return this;
        }

        /// <summary>Дочерняя панель.</summary>
        public UiPanel Panel(string name, Color color) {
            return UiKit.CreatePanel(Rect, name, color);
        }

        /// <summary>Дочерняя строка списка с предпочтительным размером.</summary>
        public UiPanel Row(string name, Color color, float width, float height) {
            return UiKit.Row(Rect, name, color, width, height);
        }

        /// <summary>Короткая цветная полоса-акцент у края карточки.</summary>
        public UiPanel Stripe(Color color) {
            return Panel("Stripe", color);
        }

        /// <summary>Дочерняя надпись.</summary>
        public UiText Text(string name, string caption) {
            return new UiText(UiKit.CreateLabel(Rect, name, caption));
        }

        /// <summary>Дочерняя звезда оценки.</summary>
        public UiStar Star(string name, Color color) {
            return UiKit.Star(Rect, name, color);
        }

        /// <summary>Дочерняя кнопка.</summary>
        public UiButton Button(string name, string caption, Color background, UnityAction onClick = null) {
            return UiKit.CreateButton(Rect, name, caption, background, onClick);
        }


        /// <summary>
        ///     Строка настройки с ползунком. Возвращает виджет, чтобы позже
        ///     прочитать или выставить значение.
        /// </summary>
        public UiSlider SliderRow(string caption, float value, float minimum, float maximum,
            Action<float> onChanged, Action onApplied = null) {
            UiPanel row = Row(caption, Theme.Surface, SettingsRowWidth, SettingsRowHeight);

            row.Text("Caption", caption)
                .Font(Theme.FontBody, Theme.TextMain)
                .At(UiEdge.MiddleLeft, 28).Size(600, 32);

            UiPanel track = row.Panel("Track", Theme.WithAlpha(Theme.Accent, 0.25f));
            track.Rect.GetComponent<Image>().type = Image.Type.Sliced;
            track.At(UiEdge.MiddleRight, -260).Size(520, 10);

            UiPanel fill = track.Panel("Fill", Theme.Accent);
            fill.Rect.GetComponent<Image>().type = Image.Type.Filled;
            fill.Rect.GetComponent<Image>().fillMethod = Image.FillMethod.Horizontal;
            fill.At(UiEdge.StretchAll).Size(0f, 0f);

            UiPanel handle = track.Panel("Handle", Theme.TextMain);
            handle.Size(14, 30);

            Slider slider = row.GameObject.AddComponent<Slider>();
            slider.fillRect = fill.Rect;
            slider.handleRect = handle.Rect;
            slider.targetGraphic = handle.Image;
            slider.direction = Slider.Direction.LeftToRight;
            slider.transition = Selectable.Transition.None;

            UiSlider widget = new UiSlider(track.Rect, slider, handle.Rect);
            widget.Range(minimum, maximum).InitialValue(value);
            widget.OnValueChanged(onChanged, onApplied);
            widget.Row = row;

            return widget;
        }

        /// <summary>Строка настройки с переключателем.</summary>
        public UiToggle ToggleRow(string caption, bool value, Action<bool> onChanged) {
            UiPanel row = Row(caption, Theme.Surface, SettingsRowWidth, SettingsRowHeight);

            row.Text("Caption", caption)
                .Font(Theme.FontBody, Theme.TextMain)
                .At(UiEdge.MiddleLeft, 28).Size(600, 32);

            UiPanel box = row.Panel("Box", Theme.ButtonDisabled);
            box.Size(58, 30);
            box.At(UiEdge.MiddleRight, -20);

            UiPanel knob = box.Panel("Knob", Theme.Accent);
            knob.Size(24, 24);
            knob.At(UiEdge.Center);

            Toggle toggle = row.GameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box.Image;
            toggle.graphic = knob.Image;
            toggle.transition = Selectable.Transition.None;

            UiToggle widget = new UiToggle(row.Rect, toggle, knob.Rect);
            widget.Value = value;
            widget.OnValueChanged(onChanged);
            widget.Row = row;

            return widget;
        }

        /// <summary>Кнопка в отдельной строке: сброс прогресса и подобные действия.</summary>
        public UiButton ActionRow(string name, string caption, Color color, UnityAction onClick) {
            UiPanel row = Row(name, Theme.Surface, SettingsRowWidth, SettingsRowHeight);

            row.Text("Caption", name)
                .Font(Theme.FontBody, Theme.TextMain)
                .At(UiEdge.MiddleLeft, 28).Size(600, 32);

            return row.Button("Action", caption, color, onClick)
                .At(UiEdge.MiddleRight, -20).Size(240, 48);
        }

        /// <summary>
        ///     Ряд делений — индикатор уровня улучшения.
        ///     Возвращает сами панели, чтобы перекрашивать их при покупке.
        /// </summary>
        public UiPanel[] Pips(int count, Color color, UiEdge edge, float x, float y,
            float width, float height, float spacing) {
            UiPanel[] pips = new UiPanel[Mathf.Max(0, count)];

            for (int i = 0; i < pips.Length; i++)
                pips[i] = Panel($"Pip{i}", color).At(edge, x + i * spacing, y).Size(width, height);

            return pips;
        }
    }
}