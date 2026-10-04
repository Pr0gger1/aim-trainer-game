using TMPro;
using UnityEngine;

namespace AimTrainer.UI
{
    /// <summary>
    /// Единая визуальная тема приложения (раздел 13 ТЗ).
    /// Экраны и списки обращаются только сюда, поэтому стиль
    /// не расходится между сценами.
    /// </summary>
    public static class UiTheme
    {
        public const string FontResourcePath = "Fonts & Materials/LiberationSans SDF";

        public static readonly Color Background = Hex("#0A0E16");
        public static readonly Color Surface = Hex("#121826");
        public static readonly Color SurfaceRaised = Hex("#1A2233");
        public static readonly Color Accent = Hex("#FF8A2A");
        public static readonly Color AccentDim = Hex("#B05A14");
        public static readonly Color TextMain = Hex("#F5F7FB");
        public static readonly Color TextDim = Hex("#8A93A6");
        public static readonly Color Positive = Hex("#4FD08A");
        public static readonly Color Negative = Hex("#FF5A5A");
        public static readonly Color Star = Hex("#FFC44D");

        public static readonly Color ButtonNormal = Hex("#1D2637");
        public static readonly Color ButtonHighlighted = Hex("#2A364C");
        public static readonly Color ButtonDisabled = Hex("#151B27");

        public const float FontTitle = 64f;
        public const float FontHeading = 34f;
        public const float FontBody = 24f;
        public const float FontCaption = 18f;

        private static TMP_FontAsset _font;

        /// <summary>Общий шрифт интерфейса, загружаемый один раз.</summary>
        public static TMP_FontAsset Font
        {
            get
            {
                if (_font == null)
                    _font = Resources.Load<TMP_FontAsset>(FontResourcePath);
                return _font;
            }
        }

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color color) ? color : Color.magenta;
        }

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}