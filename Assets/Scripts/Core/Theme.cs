using TMPro;
using UnityEngine;

namespace AimTrainer.Core {
    /// <summary>
    ///     Единая палитра и типографика приложения.
    ///
    ///     Любой цвет в проекте берётся отсюда. Если одинаковый оттенок
    ///     записан в двух местах, правка в одном из них видна только в нём:
    ///     интерфейс тихо разъезжается между сценами, и найти расхождение
    ///     можно лишь глазами. Поэтому литералов цветов вне этого класса нет.
    /// </summary>
    public static class Theme {
        // ─── Фоны и поверхности ───────────────────────────────────

        public static readonly Color Background = Hex("#0A0E16");
        public static readonly Color Surface = Hex("#121826");
        public static readonly Color SurfaceRaised = Hex("#1A2233");

        /// <summary>Заглушка вместо содержимого: закрытая карточка, пустая звезда.</summary>
        public static readonly Color SurfaceDim = Hex("#0E1320");

        /// <summary>Подложка опасных действий, например сброса прогресса.</summary>
        public static readonly Color SurfaceDanger = Hex("#3A2028");

        /// <summary>Прозрачный: панели-контейнеры не должны ничего перекрывать.</summary>
        public static readonly Color Transparent = new Color(0f, 0f, 0f, 0f);

        public static readonly Color White = new Color(1f, 1f, 1f, 1f);

        // ─── Акцент ───────────────────────────────────────────────

        public static readonly Color Accent = Hex("#FF8A2A");
        public static readonly Color AccentDim = Hex("#B05A14");

        /// <summary>Текст поверх акцентной заливки: оранжевый фон требует тёмных букв.</summary>
        public static readonly Color OnAccent = Hex("#1A1408");

        // ─── Текст ────────────────────────────────────────────────

        public static readonly Color TextMain = Hex("#F5F7FB");
        public static readonly Color TextDim = Hex("#8A93A6");

        /// <summary>Пустая звезда и рамка неактивной карточки.</summary>
        public static readonly Color StarEmpty = Hex("#2A3345");

        // ─── Состояния ────────────────────────────────────────────

        public static readonly Color Positive = Hex("#4FD08A");
        public static readonly Color Negative = Hex("#FF5A5A");
        public static readonly Color Star = Hex("#FFC44D");

        // ─── Кнопки ───────────────────────────────────────────────

        public static readonly Color ButtonNormal = Hex("#1D2637");
        public static readonly Color ButtonHighlighted = Hex("#2A364C");
        public static readonly Color ButtonDisabled = Hex("#151B27");

        // Множители яркости для состояний нажатия. Значение больше единицы
        // нужно, чтобы подсветка была ярче основного цвета, а hex здесь невозможен.
        public static readonly Color ButtonTintHighlighted = new Color(1.25f, 1.25f, 1.25f, 1f);
        public static readonly Color ButtonTintPressed = new Color(0.8f, 0.8f, 0.8f, 1f);
        public static readonly Color ButtonTintDisabled = new Color(0.55f, 0.55f, 0.55f, 1f);

        // ─── Цвета мишеней по зонам ───────────────────────────────

        // Зона держит свой цвет, даже когда он совпадает с семантическим:
        // перекраска Positive не должна вдруг менять цвет мишеней зоны.
        public static readonly Color ZoneTrainingTarget = Hex("#FFFFFF");
        public static readonly Color ZoneTrainingAccent = Hex("#D9D9D9");
        public static readonly Color ZoneMotionTarget = Hex("#4FD08A");
        public static readonly Color ZoneMotionAccent = Hex("#8AF0BB");
        public static readonly Color ZoneReactionTarget = Hex("#FF5A5A");
        public static readonly Color ZoneReactionAccent = Hex("#FF9C9C");
        public static readonly Color ZoneCombinedTarget = Hex("#7AA2FF");
        public static readonly Color ZoneCombinedAccent = Hex("#B4CBFF");
        public static readonly Color ZoneFinalTarget = Hex("#B98CFF");
        public static readonly Color ZoneFinalAccent = Hex("#D9C2FF");

        /// <summary>Цвет мишени по умолчанию для описаний, созданных вручную.</summary>
        public static readonly Color TargetDefault = Hex("#F25933");

        // ─── Эффекты попадания ────────────────────────────────────

        public static readonly Color Hit = Hex("#FF8C2EF2");
        public static readonly Color CriticalHit = Hex("#FFD959");
        public static readonly Color Miss = Hex("#8C99B3B3");
        public static readonly Color Score = Hex("#F5F7FF");

        // ─── Предметы ─────────────────────────────────────────────

        public static readonly Color UpgradeIcon = Accent;
        public static readonly Color Bonus = Hex("#FFCC33");

        /// <summary>Материал укрытий на арене: заметен на фоне, но не спорит с мишенями.</summary>
        public static readonly Color CoverSurface = Hex("#292E38");

        // ─── Типографика ──────────────────────────────────────────

        public const string FontResourcePath = "Fonts & Materials/LiberationSans SDF";

        public const float FontTitle = 64f;
        public const float FontHeading = 34f;
        public const float FontBody = 24f;
        public const float FontCaption = 18f;

        private static TMP_FontAsset _font;

        /// <summary>Общий шрифт интерфейса, загружаемый один раз.</summary>
        public static TMP_FontAsset Font {
            get {
                if (_font == null)
                    _font = Resources.Load<TMP_FontAsset>(FontResourcePath);
                return _font;
            }
        }

        // ─── Инструменты ──────────────────────────────────────────

        public static Color Hex(string hex) {
            return ColorUtility.TryParseHtmlString(hex, out Color color) ? color : Color.magenta;
        }

        public static Color WithAlpha(Color color, float alpha) {
            color.a = alpha;
            return color;
        }
    }
}