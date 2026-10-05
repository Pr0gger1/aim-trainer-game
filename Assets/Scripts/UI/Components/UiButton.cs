using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AimTrainer.UI.Components {
    /// <summary>Кнопка с подписью и действием.</summary>
    public sealed class UiButton : UiNode<UiButton> {
        internal UiButton(RectTransform rect, Button button, TextMeshProUGUI caption) : base(rect) {
            Button = button;
            CaptionText = caption;
        }

        public Button Button { get; }

        public TextMeshProUGUI CaptionText { get; }

        public UiButton Interactable(bool value) {
            Button.interactable = value;
            return this;
        }

        /// <summary>Меняет текст кнопки: нужно, когда состояние изменилось, а кнопка та же.</summary>
        public UiButton Caption(string value) {
            CaptionText.text = value;
            return this;
        }

        /// <summary>Позволяет повесить действие снаружи, после создания узла.</summary>
        public UiButton OnClick(UnityAction action) {
            if (action != null)
                Button.onClick.AddListener(action);

            return this;
        }
    }
}