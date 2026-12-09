using AimTrainer.Foundation;
using UnityEngine;

namespace AimTrainer.Data {
    /// <summary>
    ///     Полная конфигурация одного уровня.
    ///     Все параметры испытания вынесены из кода в отдельный объект.
    /// </summary>
    [CreateAssetMenu(menuName = "Aim Trainer/Level Definition", fileName = "Level_New")]
    public class LevelEntity : ScriptableObject {
        [Header("Идентификация")] [Min(1)] public int number = 1;

        public string title = Localization.Hud.GenericLevel;
        public LevelType type = LevelType.Static;
        public LevelZone zone = LevelZone.Training;

        [Header("Мишени")] [Min(1)] public int targetCount = 10;

        [Tooltip("Диаметр мишени в метрах.")] [Min(0.05f)]
        public float targetSize = 0.8f;

        [Tooltip("Время жизни мишени в секундах. 0 — мишень не исчезает сама.")] [Min(0f)]
        public float targetLifetime;

        [Tooltip("Интервал между появлениями новых мишеней.")] [Min(0.05f)]
        public float spawnInterval = 0.6f;

        [Tooltip("Сколько мишеней может одновременно находиться на поле.")] [Min(1)]
        public int maxConcurrent = 3;

        [Tooltip("Поражать мишени строго в порядке их появления.")]
        public bool requireSequenceOrder;

        [Header("Движение")] public TargetMotionKind motion = TargetMotionKind.None;

        [Min(0f)] public float moveSpeed = 2f;

        [Tooltip("Амплитуда колебаний и радиус орбиты в метрах.")] [Min(0f)]
        public float moveAmplitude = 2f;

        [Min(0f)] public float orbitRadius = 1.5f;
        [Range(0.1f, 8f)] public float orbitSpeed = 2f;

        [Header("Условия прохождения")] [Tooltip("Длительность испытания в секундах.")] [Min(5f)]
        public float duration = 60f;

        [Tooltip("Ограничение по количеству выстрелов. 0 — без ограничения.")] [Min(0)]
        public int shotLimit;

        [Tooltip("Минимальная точность для зачёта уровня, %.")] [Range(0f, 100f)]
        public float minAccuracy = 40f;

        [Header("Очки")] [Min(1)] public int baseTargetScore = 100;

        [Min(1)] public int scoreOneStar = 500;
        [Min(1)] public int scoreTwoStars = 900;
        [Min(1)] public int scoreThreeStars = 1400;

        /// <summary>
        ///     Точка перед игроком, а не мировая координата: z — расстояние по
        ///     направлению взгляда, y — высота над полом. Мировая позиция
        ///     получается в TargetManager, иначе мишени стояли бы там, где оказался
        ///     мировой ноль, а не перед игроком.
        /// </summary>
        [Header("Область появления")]
        public Vector3 spawnCenter = new Vector3(0f, 2f, 6f);

        [Tooltip("Полуразмеры области появления, м.")] public Vector3 spawnExtents = new Vector3(2.75f, 1.4f, 1.2f);

        [Tooltip("Минимальная дистанция между двумя мишенями, м.")] [Min(0f)]
        public float minTargetDistance = 1.2f;

        [Header("Оформление")] public Color targetColor = Theme.TargetDefault;

        public Color accentColor = Theme.Accent;

        /// <summary>Русское название типа испытания для карты и HUD.</summary>
        public string TypeLabel {
            get {
                switch (type) {
                    case LevelType.Static: return Localization.T(Localization.LevelType.Static);
                    case LevelType.Moving: return Localization.T(Localization.LevelType.Moving);
                    case LevelType.Vanishing: return Localization.T(Localization.LevelType.Vanishing);
                    default: return Localization.T(Localization.LevelType.Combined);
                }
            }
        }

        public string ZoneLabel {
            get {
                switch (zone) {
                    case LevelZone.Training: return Localization.T(Localization.Common.Zone1);
                    case LevelZone.Motion: return Localization.T(Localization.Common.Zone2);
                    case LevelZone.Reaction: return Localization.T(Localization.Common.Zone3);
                    case LevelZone.Combined: return Localization.T(Localization.Common.Zone4);
                    default: return Localization.T(Localization.Common.Zone5);
                }
            }
        }

        /// <summary>
        ///     Пороги звёзд должны возрастать. Значения выше не проверяются:
        ///     фактическую достижимость задаёт генератор уровней.
        /// </summary>
        public void SanitizeThresholds() {
            scoreOneStar = Mathf.Max(1, Mathf.Min(scoreOneStar, scoreTwoStars));
            scoreTwoStars = Mathf.Max(scoreOneStar, Mathf.Min(scoreTwoStars, scoreThreeStars));
            scoreThreeStars = Mathf.Max(scoreTwoStars, scoreThreeStars);
        }
    }
}