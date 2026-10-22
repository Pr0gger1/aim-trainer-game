using UnityEngine;
using UnityEngine.UI;

namespace AimTrainer.UI.Components {
    /// <summary>
    ///     Звезда оценки уровня.
    /// </summary>
    public sealed class UiStar : UiNode<UiStar> {
        /// <summary>Путь к спрайту звезды в папке Resources.</summary>
        public const string SpriteResourcePath = "Sprites/Star";

        private static Sprite _sprite;

        internal UiStar(RectTransform rect, Image image) : base(rect) => Image = image;

        public Image Image { get; }

        public static Sprite Sprite {
            get {
                if (_sprite == null)
                    _sprite = Load();
                return _sprite;
            }
        }
        
        private static Sprite Load() {
            Sprite sprite = Resources.Load<Sprite>(SpriteResourcePath);

            if (sprite != null)
                return sprite;

            Texture2D texture = Resources.Load<Texture2D>(SpriteResourcePath);

            return texture == null
                ? null
                : Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
