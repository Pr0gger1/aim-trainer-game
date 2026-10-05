using TMPro;
using UnityEngine;

namespace AimTrainer.UI.Components {
   
    /// <summary>Надпись: шрифт, цвет, начертание, выравнивание и перенос строк.</summary>
    public sealed class UiText : UiNode<UiText> {
        internal UiText(TextMeshProUGUI label) : base((RectTransform)label.transform) => Label = label;

        public TextMeshProUGUI Label { get; }

        public UiText Caption(string value) {
            Label.text = value;
            return this;
        }

        public UiText Font(float size, Color color) {
            Label.fontSize = size;
            Label.color = color;
            return this;
        }

        public UiText Bold() {
            Label.fontStyle = FontStyles.Bold;
            return this;
        }

        public UiText Align(TextAlignmentOptions alignment) {
            Label.alignment = alignment;
            return this;
        }

        /// <summary>Разрешает перенос строк: длинный текст не выходит за рамку.</summary>
        public UiText Wrap() {
            Label.textWrappingMode = TextWrappingModes.Normal;
            return this;
        }
    }
}