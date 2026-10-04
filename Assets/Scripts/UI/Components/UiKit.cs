using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AimTrainer.UI.Components
{
    /// <summary>
    /// Точка привязки элемента. Позволяет описывать расположение словами,
    /// а не координатами: «прижать к левому краю» вместо расчёта
    /// якорей, пивотов и позиции вручную.
    /// </summary>
    public enum UiEdge
    {
        TopLeft,
        TopCenter,
        TopRight,
        MiddleLeft,
        Center,
        MiddleRight,
        BottomLeft,
        BottomCenter,
        BottomRight,

        /// <summary>Растягивается по ширине родителя, прижат к верхнему краю.</summary>
        StretchTop,

        /// <summary>Растягивается под размер родителя.</summary>
        StretchAll
    }

    /// <summary>Описание ячейки табличной сетки: позиция вычисляется по номеру.</summary>
    public readonly struct UiGrid
    {
        private UiGrid(int columns, float originX, float originY,
            float cellWidth, float cellHeight, float stepX, float stepY)
        {
            Columns = Mathf.Max(1, columns);
            OriginX = originX;
            OriginY = originY;
            CellWidth = cellWidth;
            CellHeight = cellHeight;
            StepX = stepX;
            StepY = stepY;
        }

        public int Columns { get; }
        public float OriginX { get; }
        public float OriginY { get; }
        public float CellWidth { get; }
        public float CellHeight { get; }
        public float StepX { get; }
        public float StepY { get; }

        /// <summary>Равномерная сетка: ячейки одинакового размера с заданным шагом.</summary>
        public static UiGrid Even(int columns, float originX, float originY,
            float cellWidth, float cellHeight, float stepX, float stepY) =>
            new(columns, originX, originY, cellWidth, cellHeight, stepX, stepY);
    }

    /// <summary>
    /// Декларативный узел интерфейса. Каждый метод возвращает тот же тип узла,
    /// поэтому описание элемента читается как одна спецификация:
    /// <c>row.Text("Title", text).Font(28, color).Bold().At(UiEdge.MiddleLeft, 48, 66).Size(540, 46)</c>
    /// </summary>
    public abstract class UiNode<TSelf> where TSelf : UiNode<TSelf>
    {
        protected UiNode(RectTransform rect) => Rect = rect;

        public RectTransform Rect { get; }

        public GameObject GameObject => Rect.gameObject;

        protected TSelf Self => (TSelf)this;

        /// <summary>Привязывает элемент к краю или центру родителя.</summary>
        public TSelf At(UiEdge edge, float x = 0f, float y = 0f)
        {
            switch (edge)
            {
                case UiEdge.StretchTop:
                    Rect.anchorMin = new Vector2(0f, 1f);
                    Rect.anchorMax = new Vector2(1f, 1f);
                    Rect.pivot = new Vector2(0.5f, 1f);
                    Rect.offsetMin = new Vector2(x, Rect.offsetMin.y);
                    Rect.offsetMax = new Vector2(-x, Rect.offsetMax.y);
                    Rect.anchoredPosition = new Vector2(0f, y);
                    break;

                case UiEdge.StretchAll:
                    Rect.anchorMin = Vector2.zero;
                    Rect.anchorMax = Vector2.one;
                    Rect.offsetMin = new Vector2(x, y);
                    Rect.offsetMax = new Vector2(-x, -y);
                    break;

                default:
                    Vector2 point = AnchorPoint(edge);
                    Rect.anchorMin = point;
                    Rect.anchorMax = point;
                    Rect.pivot = point;
                    Rect.anchoredPosition = new Vector2(x, y);
                    break;
            }

            return Self;
        }

        /// <summary>Задаёт размер. У растянутых по оси элементов размер этой оси не влияет.</summary>
        public TSelf Size(float width, float height)
        {
            bool widthStretched = Rect.anchorMin.x != Rect.anchorMax.x;
            bool heightStretched = Rect.anchorMin.y != Rect.anchorMax.y;

            Rect.sizeDelta = new Vector2(
                widthStretched ? Rect.sizeDelta.x : width,
                heightStretched ? Rect.sizeDelta.y : height);

            return Self;
        }

        /// <summary>
        /// Привязывает элемент к одной из N равных долей родителя по ширине.
        /// Доли не пересекаются при любой ширине окна.
        /// </summary>
        public TSelf InColumn(int column, int columns = 3, float inset = 24f)
        {
            float left = column / (float)Mathf.Max(1, columns);
            float right = (column + 1) / (float)Mathf.Max(1, columns);

            Rect.anchorMin = new Vector2(left, Rect.anchorMin.y);
            Rect.anchorMax = new Vector2(right, Rect.anchorMax.y);
            Rect.pivot = new Vector2(0.5f, Rect.pivot.y);
            Rect.offsetMin = new Vector2(inset, Rect.offsetMin.y);
            Rect.offsetMax = new Vector2(-inset, Rect.offsetMax.y);

            return Self;
        }

        /// <summary>
        /// Задаёт только вертикальную привязку, сохраняя горизонтальную.
        /// Позволяет комбинировать <see cref="InColumn"/> с высотой и отступом.
        /// </summary>
        public TSelf VAlign(UiEdge edge, float y = 0f)
        {
            float v = VerticalAnchor(edge);

            Rect.anchorMin = new Vector2(Rect.anchorMin.x, v);
            Rect.anchorMax = new Vector2(Rect.anchorMax.x, v);
            Rect.pivot = new Vector2(Rect.pivot.x, v);
            Rect.anchoredPosition = new Vector2(Rect.anchoredPosition.x, y);

            return Self;
        }

        private static float VerticalAnchor(UiEdge edge)
        {
            switch (edge)
            {
                case UiEdge.TopLeft:
                case UiEdge.TopCenter:
                case UiEdge.TopRight:
                case UiEdge.StretchTop:
                    return 1f;

                case UiEdge.BottomLeft:
                case UiEdge.BottomCenter:
                case UiEdge.BottomRight:
                    return 0f;

                default:
                    return 0.5f;
            }
        }

        /// <summary>Помещает элемент в ячейку табличной сетки по её номеру.</summary>
        public TSelf AtCell(UiGrid grid, int index)
        {
            int column = index % grid.Columns;
            int row = index / grid.Columns;

            return At(UiEdge.MiddleLeft, grid.OriginX + column * grid.StepX, grid.OriginY - row * grid.StepY)
                .Size(grid.CellWidth, grid.CellHeight);
        }

        private static Vector2 AnchorPoint(UiEdge edge)
        {
            switch (edge)
            {
                case UiEdge.TopLeft: return new Vector2(0f, 1f);
                case UiEdge.TopCenter: return new Vector2(0.5f, 1f);
                case UiEdge.TopRight: return new Vector2(1f, 1f);

                case UiEdge.MiddleLeft: return new Vector2(0f, 0.5f);
                case UiEdge.Center: return new Vector2(0.5f, 0.5f);
                case UiEdge.MiddleRight: return new Vector2(1f, 0.5f);

                case UiEdge.BottomLeft: return Vector2.zero;
                case UiEdge.BottomCenter: return new Vector2(0.5f, 0f);
                case UiEdge.BottomRight: return new Vector2(1f, 0f);

                default: return Vector2.zero;
            }
        }
    }

    /// <summary>Панель: фон, прозрачность, предпочтительный размер для списков.</summary>
    public sealed class UiPanel : UiNode<UiPanel>
    {
        /// <summary>Ширина строки настройки: общая для ползунков и переключателей.</summary>
        public const float SettingsRowWidth = 1200f;

        /// <summary>Высота строки настройки.</summary>
        public const float SettingsRowHeight = 72f;

        private readonly Image _image;

        internal UiPanel(RectTransform rect, Image image) : base(rect) => _image = image;

        public Image Image => _image;

        public UiPanel Background(Color color)
        {
            _image.color = color;
            return this;
        }

        public UiPanel Alpha(float alpha)
        {
            Color color = _image.color;
            color.a = alpha;
            _image.color = color;
            return this;
        }

        /// <summary>Размер, который список возьмёт у LayoutGroup.</summary>
        public UiPanel PreferredSize(float width, float height)
        {
            var element = GameObject.GetComponent<LayoutElement>() ?? GameObject.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = height;
            return this;
        }

        /// <summary>Дочерняя панель.</summary>
        public UiPanel Panel(string name, Color color) =>
            UiKit.CreatePanel(Rect, name, color);

        /// <summary>Дочерняя строка списка с предпочтительным размером.</summary>
        public UiPanel Row(string name, Color color, float width, float height) =>
            UiKit.Row(Rect, name, color, width, height);

        /// <summary>Короткая цветная полоса-акцент у края карточки.</summary>
        public UiPanel Stripe(Color color) => Panel("Stripe", color);

        /// <summary>Дочерняя надпись.</summary>
        public UiText Text(string name, string caption) =>
            new(UiKit.CreateLabel(Rect, name, caption));

        /// <summary>Дочерняя кнопка.</summary>
        public UiButton Button(string name, string caption, Color background, UnityAction onClick = null) =>
            UiKit.CreateButton(Rect, name, caption, background, onClick);


        /// <summary>
        /// Строка настройки с ползунком. Возвращает виджет, чтобы позже
        /// прочитать или выставить значение.
        /// </summary>
        public UiSlider SliderRow(string caption, float value, float minimum, float maximum,
            Action<float> onChanged, Action onApplied = null)
        {
            UiPanel row = Row(caption, UiTheme.Surface, SettingsRowWidth, SettingsRowHeight);

            row.Text("Caption", caption)
                .Font(UiTheme.FontBody, UiTheme.TextMain)
                .At(UiEdge.MiddleLeft, 28).Size(600, 32);

            UiPanel track = row.Panel("Track", UiTheme.WithAlpha(UiTheme.Accent, 0.25f));
            track.Rect.GetComponent<Image>().type = Image.Type.Sliced;
            track.At(UiEdge.MiddleRight, -260).Size(520, 10);

            UiPanel fill = track.Panel("Fill", UiTheme.Accent);
            fill.Rect.GetComponent<Image>().type = Image.Type.Filled;
            fill.Rect.GetComponent<Image>().fillMethod = Image.FillMethod.Horizontal;
            fill.At(UiEdge.StretchAll).Size(0f, 0f);

            UiPanel handle = track.Panel("Handle", UiTheme.TextMain);
            handle.Size(14, 30);

            var slider = row.GameObject.AddComponent<Slider>();
            slider.fillRect = fill.Rect;
            slider.handleRect = handle.Rect;
            slider.targetGraphic = handle.Image;
            slider.direction = Slider.Direction.LeftToRight;
            slider.transition = Selectable.Transition.None;

            var widget = new UiSlider(track.Rect, slider, handle.Rect);
            widget.Range(minimum, maximum).InitialValue(value);
            widget.OnValueChanged(onChanged, onApplied);
            widget.Row = row;

            return widget;
        }

        /// <summary>Строка настройки с переключателем.</summary>
        public UiToggle ToggleRow(string caption, bool value, Action<bool> onChanged)
        {
            UiPanel row = Row(caption, UiTheme.Surface, SettingsRowWidth, SettingsRowHeight);

            row.Text("Caption", caption)
                .Font(UiTheme.FontBody, UiTheme.TextMain)
                .At(UiEdge.MiddleLeft, 28).Size(600, 32);

            UiPanel box = row.Panel("Box", UiTheme.ButtonDisabled);
            box.Size(58, 30);
            box.At(UiEdge.MiddleRight, -20);

            UiPanel knob = box.Panel("Knob", UiTheme.Accent);
            knob.Size(24, 24);
            knob.At(UiEdge.Center, 0f, 0f);

            var toggle = row.GameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box.Image;
            toggle.graphic = knob.Image;
            toggle.transition = Selectable.Transition.None;

            var widget = new UiToggle(row.Rect, toggle, knob.Rect);
            widget.Value = value;
            widget.OnValueChanged(onChanged);
            widget.Row = row;

            return widget;
        }

        /// <summary>Кнопка в отдельной строке: сброс прогресса и подобные действия.</summary>
        public UiButton ActionRow(string name, string caption, Color color, UnityAction onClick)
        {
            UiPanel row = Row(name, UiTheme.Surface, SettingsRowWidth, SettingsRowHeight);

            row.Text("Caption", name)
                .Font(UiTheme.FontBody, UiTheme.TextMain)
                .At(UiEdge.MiddleLeft, 28).Size(600, 32);

            return row.Button("Action", caption, color, onClick)
                .At(UiEdge.MiddleRight, -20).Size(240, 48);
        }

        /// <summary>
        /// Ряд делений — индикатор уровня улучшения.
        /// Возвращает сами панели, чтобы перекрашивать их при покупке.
        /// </summary>
        public UiPanel[] Pips(int count, Color color, UiEdge edge, float x, float y,
            float width, float height, float spacing)
        {
            var pips = new UiPanel[Mathf.Max(0, count)];

            for (int i = 0; i < pips.Length; i++)
                pips[i] = Panel($"Pip{i}", color).At(edge, x + i * spacing, y).Size(width, height);

            return pips;
        }
    }

    /// <summary>Надпись: шрифт, цвет, начертание, выравнивание и перенос строк.</summary>
    public sealed class UiText : UiNode<UiText>
    {
        private readonly TextMeshProUGUI _label;

        internal UiText(TextMeshProUGUI label) : base((RectTransform)label.transform) => _label = label;

        public TextMeshProUGUI Label => _label;

        public UiText Caption(string value)
        {
            _label.text = value;
            return this;
        }

        public UiText Font(float size, Color color)
        {
            _label.fontSize = size;
            _label.color = color;
            return this;
        }

        public UiText Bold()
        {
            _label.fontStyle = FontStyles.Bold;
            return this;
        }

        public UiText Align(TextAlignmentOptions alignment)
        {
            _label.alignment = alignment;
            return this;
        }

        /// <summary>Разрешает перенос строк: длинный текст не выходит за рамку.</summary>
        public UiText Wrap()
        {
            _label.textWrappingMode = TextWrappingModes.Normal;
            return this;
        }
    }

    /// <summary>Кнопка с подписью и действием.</summary>
    public sealed class UiButton : UiNode<UiButton>
    {
        private readonly Button _button;
        private readonly TextMeshProUGUI _caption;

        internal UiButton(RectTransform rect, Button button, TextMeshProUGUI caption) : base(rect)
        {
            _button = button;
            _caption = caption;
        }

        public Button Button => _button;

        public TextMeshProUGUI CaptionText => _caption;

        public UiButton Interactable(bool value)
        {
            _button.interactable = value;
            return this;
        }

        /// <summary>Меняет текст кнопки: нужно, когда состояние изменилось, а кнопка та же.</summary>
        public UiButton Caption(string value)
        {
            _caption.text = value;
            return this;
        }

        /// <summary>Позволяет повесить действие снаружи, после создания узла.</summary>
        public UiButton OnClick(UnityAction action)
        {
            if (action != null)
                _button.onClick.AddListener(action);

            return this;
        }
    }


    /// <summary>
    /// Ползунок: дорожка, заполнение и бегунок. Значение живёт в виджете,
    /// наружу отдаётся только событие изменения.
    /// </summary>
    public sealed class UiSlider : UiNode<UiSlider>
    {
        /// <summary>Строка-владелец виджета: её можно скрыть вместе с ним.</summary>
        public UiPanel Row { get; set; }

        private readonly Slider _slider;
        private readonly RectTransform _handle;

        internal UiSlider(RectTransform rect, Slider slider, RectTransform handle) : base(rect)
        {
            _slider = slider;
            _handle = handle;
        }

        public float Value
        {
            get => _slider.value;
            set => _slider.SetValueWithoutNotify(value);
        }

        public UiSlider Range(float minimum, float maximum)
        {
            _slider.minValue = minimum;
            _slider.maxValue = maximum;
            return this;
        }

        /// <summary>Задаёт начальное значение: без уведомления подписчиков.</summary>
        public UiSlider InitialValue(float value)
        {
            _slider.SetValueWithoutNotify(value);
            MoveHandle(value);
            return this;
        }

        /// <summary>Подписка на изменение значения и на «применение» (звук, пересчёт).</summary>
        public UiSlider OnValueChanged(Action<float> onChanged, Action onApplied = null)
        {
            _slider.onValueChanged.AddListener(value =>
            {
                MoveHandle(value);
                onChanged?.Invoke(value);
                onApplied?.Invoke();
            });

            return this;
        }

        private void MoveHandle(float value)
        {
            float range = Mathf.Max(0.0001f, _slider.maxValue - _slider.minValue);
            float progress = Mathf.Clamp01((value - _slider.minValue) / range);

            _handle.anchorMin = new Vector2(progress, 0.5f);
            _handle.anchorMax = new Vector2(progress, 0.5f);
        }
    }

    /// <summary>Переключатель с перемещающимся бегунком.</summary>
    public sealed class UiToggle : UiNode<UiToggle>
    {
        /// <summary>Строка-владелец виджета.</summary>
        public UiPanel Row { get; set; }

        private readonly Toggle _toggle;
        private readonly RectTransform _knob;

        internal UiToggle(RectTransform rect, Toggle toggle, RectTransform knob) : base(rect)
        {
            _toggle = toggle;
            _knob = knob;
        }

        public bool Value
        {
            get => _toggle.isOn;
            set => _toggle.SetIsOnWithoutNotify(value);
        }

        public UiToggle OnValueChanged(Action<bool> onChanged)
        {
            _toggle.onValueChanged.AddListener(isOn =>
            {
                MoveKnob(isOn);
                onChanged?.Invoke(isOn);
            });

            return this;
        }

        private void MoveKnob(bool isOn)
        {
            _knob.anchoredPosition = new Vector2(isOn ? 16f : -16f, 0f);
        }
    }

    /// <summary>Фабрики декларативных узлов.</summary>
    public static class UiKit
    {
        /// <summary>
        /// Строка списка: фон, ширина и высота, которые подхватит LayoutGroup.
        /// </summary>
        public static UiPanel Row(Transform parent, string name, Color color, float width, float height)
        {
            UiPanel row = CreatePanel(parent, name, color);
            row.Size(width, height);
            row.PreferredSize(width, height);
            return row;
        }

        public static UiPanel Panel(Transform parent, string name, Color color) =>
            CreatePanel(parent, name, color);

        public static UiText Label(Transform parent, string name, string caption) =>
            new(CreateLabel(parent, name, caption));

        public static UiButton Button(Transform parent, string name, string caption,
            Color background, UnityAction onClick = null) =>
            CreateButton(parent, name, caption, background, onClick);

        internal static UiPanel CreatePanel(Transform parent, string name, Color color)
        {
            RectTransform rect = NewRect(parent, name);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return new UiPanel(rect, image);
        }

        internal static TextMeshProUGUI CreateLabel(Transform parent, string name, string caption)
        {
            RectTransform rect = NewRect(parent, name);

            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = UiTheme.Font;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.Left;
            label.text = caption;

            return label;
        }

        internal static UiButton CreateButton(Transform parent, string name, string caption,
            Color background, UnityAction onClick)
        {
            UiPanel panel = CreatePanel(parent, name, background);

            var button = panel.GameObject.AddComponent<Button>();
            button.targetGraphic = panel.Image;
            ApplyButtonColors(button);
            panel.GameObject.AddComponent<UiFeedback>();

            TextMeshProUGUI captionLabel = CreateLabel(panel.Rect, "Caption", caption);
            Stretch(captionLabel.rectTransform);

            if (onClick != null)
                button.onClick.AddListener(onClick);

            return new UiButton(panel.Rect, button, captionLabel);
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            var host = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)host.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>Единая палитра состояний кнопок.</summary>
        public static void ApplyButtonColors(Button button)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 1f);
            colors.fadeDuration = 0.1f;
            button.colors = colors;
        }
    }
}