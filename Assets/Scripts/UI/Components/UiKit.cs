using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AimTrainer.UI.Components {
    /// <summary>
    ///     Точка привязки элемента. Позволяет описывать расположение словами,
    ///     а не координатами: «прижать к левому краю» вместо расчёта
    ///     якорей, пивотов и позиции вручную.
    /// </summary>
    public enum UiEdge {
        TopLeft, TopCenter, TopRight,
        MiddleLeft, Center, MiddleRight,
        BottomLeft, BottomCenter, BottomRight,

        /// <summary>Растягивается по ширине родителя, прижат к верхнему краю.</summary>
        StretchTop,

        /// <summary>Растягивается под размер родителя.</summary>
        StretchAll
    }
    
    /// <summary>Фабрики декларативных узлов.</summary>
    public static class UiKit {
        /// <summary>
        ///     Строка списка: фон, ширина и высота, которые подхватит LayoutGroup.
        /// </summary>
        public static UiPanel Row(Transform parent, string name, Color color, float width, float height) {
            UiPanel row = CreatePanel(parent, name, color);
            row.Size(width, height);
            row.PreferredSize(width, height);
            return row;
        }

        public static UiPanel Panel(Transform parent, string name, Color color) {
            return CreatePanel(parent, name, color);
        }

        public static UiText Label(Transform parent, string name, string caption) {
            return new UiText(CreateLabel(parent, name, caption));
        }

        public static UiButton Button(Transform parent, string name, string caption,
            Color background, UnityAction onClick = null) {
            return CreateButton(parent, name, caption, background, onClick);
        }

        internal static UiPanel CreatePanel(Transform parent, string name, Color color) {
            RectTransform rect = NewRect(parent, name);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return new UiPanel(rect, image);
        }

        internal static TextMeshProUGUI CreateLabel(Transform parent, string name, string caption) {
            RectTransform rect = NewRect(parent, name);

            TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = UiTheme.Font;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.Left;
            label.text = caption;

            return label;
        }

        internal static UiButton CreateButton(Transform parent, string name, string caption,
            Color background, UnityAction onClick) {
            UiPanel panel = CreatePanel(parent, name, background);

            Button button = panel.GameObject.AddComponent<Button>();
            button.targetGraphic = panel.Image;
            ApplyButtonColors(button);
            panel.GameObject.AddComponent<UiFeedback>();

            TextMeshProUGUI captionLabel = CreateLabel(panel.Rect, "Caption", caption);
            Stretch(captionLabel.rectTransform);

            if (onClick != null)
                button.onClick.AddListener(onClick);

            return new UiButton(panel.Rect, button, captionLabel);
        }

        private static RectTransform NewRect(Transform parent, string name) {
            GameObject host = new GameObject(name, typeof(RectTransform));
            RectTransform rect = (RectTransform)host.transform;
           
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
          
            return rect;
        }

        private static void Stretch(RectTransform rect) {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>Единая палитра состояний кнопок.</summary>
        public static void ApplyButtonColors(Button button) {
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