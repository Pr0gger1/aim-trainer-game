using UnityEngine;

namespace AimTrainer.UI.Toolkit {
    public static class ToolkitImages {
        public const string StarResourcePath = "Sprites/Star";

        private static Sprite _star;

        public static Sprite Star {
            get {
                if (_star == null)
                    _star = Resources.Load<Sprite>(StarResourcePath);

                return _star;
            }
        }
    }
}
