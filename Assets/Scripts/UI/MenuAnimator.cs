using UnityEngine;
using UnityEngine.UIElements;

namespace AimTrainer.UI {
    /// <summary>
    ///     Лёгкое «дыхание» главного меню: прицел медленно вращается,
    ///     заголовок и подзаголовок плавают, акцентная черта мерцает.
    ///
    ///     Раньше аниматор правил RectTransform-ы, и любая перестановка
    ///     элементов ломала ссылки в инспекторе. Теперь он ищет элементы
    ///     по имени в дереве документа, а значения задаёт стилями: раскладка
    ///     остаётся за USS.
    /// </summary>
    public class MenuAnimator : MonoBehaviour {
        [SerializeField] private float crosshairSpeed = 12f;
        [SerializeField] private float titleAmplitude = 6f;

        private VisualElement _decor;
        private VisualElement _title;
        private VisualElement _subtitle;
        private VisualElement _rule;
        private float _elapsed;

        private void Start() {
            UIDocument document = GetComponent<UIDocument>();
            VisualElement root = document != null ? document.rootVisualElement : null;

            if (root == null)
                return;

            _decor = root.Q("decor");
            _title = root.Q("title");
            _subtitle = root.Q("subtitle");
            _rule = root.Q("rule");
        }

        private void Update() {
            _elapsed += Time.unscaledDeltaTime;

            if (_decor != null)
                _decor.style.rotate = new Rotate(new Angle(_elapsed * crosshairSpeed));

            if (_title != null) {
                float offset = Mathf.Sin(_elapsed * 1.4f) * titleAmplitude;
                _title.style.translate = new Translate(0f, new Length(offset, LengthUnit.Pixel));
            }

            if (_subtitle != null) {
                float offset = Mathf.Cos(_elapsed * 1.1f) * 4f;
                _subtitle.style.translate = new Translate(0f, new Length(offset, LengthUnit.Pixel));
            }

            if (_rule != null)
                _rule.style.opacity = 0.7f + Mathf.Sin(_elapsed * 1.8f) * 0.3f;
        }
    }
}
