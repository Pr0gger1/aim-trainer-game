using UnityEngine;

namespace AimTrainer.Gameplay.Weapons {
    /// <summary>
    ///     Плавный переход поля зрения при взгляде в оптику.
    ///
    ///     Раньше зум жил в <c>ScopeController</c> на Canvas: последний остров
    ///     UGUI тянул в сборку <c>UnityEngine.UI</c> и требовал отдельного
    ///     объекта в сцене. Сам зум — это пара чисел камеры, поэтому он
    ///     не обязан быть компонентом сцены.
    /// </summary>
    public sealed class ScopeZoom {
        private const float ZoomedFieldOfView = 24f;
        private const float SmoothSpeed = 12f;

        private float _defaultFieldOfView = 60f;
        private float _fieldOfView = 60f;
        private bool _initialized;

        /// <summary>Текущее поле зрения — для тестов и диагностики.</summary>
        public float FieldOfView => _fieldOfView;

        public void Tick(Camera camera, bool aiming, float deltaTime) {
            if (camera == null)
                return;

            if (!_initialized) {
                // Исходное поле зрения берётся у камеры, а не из константы:
                // сцена может быть настроена иначе, и возврат «к 60» давал бы рывок.
                _defaultFieldOfView = camera.fieldOfView;
                _fieldOfView = _defaultFieldOfView;
                _initialized = true;
            }

            float target = aiming ? ZoomedFieldOfView : _defaultFieldOfView;

            // Экспоненциальное сглаживание не зависит от частоты кадров:
            // Lerp с постоянным коэффициентом на 30 и 144 fps даёт разную скорость.
            float weight = 1f - Mathf.Exp(-SmoothSpeed * Mathf.Max(0f, deltaTime));

            _fieldOfView = Mathf.Lerp(_fieldOfView, target, weight);
            camera.fieldOfView = _fieldOfView;
        }
    }
}
