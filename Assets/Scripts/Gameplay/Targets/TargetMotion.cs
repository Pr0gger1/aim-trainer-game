using AimTrainer.Data;
using UnityEngine;

namespace AimTrainer.Gameplay.Targets {
    /// <summary>
    ///     Перемещение мишени. Реализует набор траекторий,
    ///     поэтому добавление новой разновидности не трогает остальной код.
    /// </summary>
    [RequireComponent(typeof(Target))]
    public sealed class TargetMotion : MonoBehaviour {
        [SerializeField] private float speedScale = 1f;
        private float _amplitude;
        private Vector3 _anchor;
        private Bounds _area;
        private Transform _chaser;
        private Vector3 _direction;

        private TargetMotionKind _kind;
        private float _orbitRadius;
        private float _orbitSpeed;
        private Vector3 _origin;
        private float _phase;
        private float _speed;

        public void SetSpeedScale(float scale) {
            speedScale = Mathf.Max(0.05f, scale);
        }

        public void SetChaser(Transform target) {
            _chaser = target;
        }

        public void Configure(TargetMotionKind kind, float speed, float amplitude,
            float orbitRadius, float orbitSpeed, Bounds area, Vector3 anchor) {
            _kind = kind;
            _speed = speed;
            _amplitude = amplitude;
            _orbitRadius = orbitRadius;
            _orbitSpeed = orbitSpeed;
            _area = area;
            _anchor = anchor;
            _origin = transform.position;
            _phase = Random.value * Mathf.PI * 2f;

            // Стартовое направление выбирается случайно, чтобы траектории не были одинаковыми.
            float angle = Random.value * Mathf.PI * 2f;
            _direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)).normalized;
        }

        public void Tick(float deltaTime) {
            if (_kind == TargetMotionKind.None || deltaTime <= 0f)
                return;

            float speed = _speed * speedScale;
            if (speed <= 0f)
                return;

            Vector3 position = transform.position;

            switch (_kind) {
                case TargetMotionKind.Linear:
                    position += _direction * (speed * deltaTime);
                    ClampInsideArea(ref position, false);
                    break;

                case TargetMotionKind.Bounce:
                    position += _direction * (speed * deltaTime);
                    ClampInsideArea(ref position, true);
                    break;

                case TargetMotionKind.Orbit:
                    _phase += _orbitSpeed * speedScale * deltaTime;
                    position = _anchor + new Vector3(
                        Mathf.Cos(_phase) * _orbitRadius,
                        Mathf.Sin(_phase * 0.6f) * _amplitude * 0.35f,
                        Mathf.Sin(_phase) * _orbitRadius);
                    // Без зажима орбита уходила под пол: её вертикальный размах
                    // больше высоты области, и крайние точки оказывались ниже уровня земли.
                    ClampInsideArea(ref position, false);
                    break;

                case TargetMotionKind.Sine:
                    _phase += speed * deltaTime / Mathf.Max(0.1f, _amplitude);
                    position = _origin + new Vector3(Mathf.Sin(_phase) * _amplitude, 0f, 0f);
                    ClampInsideArea(ref position, false);
                    break;

                case TargetMotionKind.Chase:
                    position = ChasePoint(position, speed, deltaTime);
                    break;
            }

            transform.position = position;
        }

        /// <summary>Мишень плавно тянется к линии взгляда игрока, оставаясь в своей зоне.</summary>
        private Vector3 ChasePoint(Vector3 position, float speed, float deltaTime) {
            if (_chaser == null)
                return position;

            Vector3 desired = _chaser.position + _chaser.forward * Mathf.Max(1f, _area.extents.z + 2f);
            desired.y = _chaser.position.y;

            Vector3 offset = desired - position;
            offset.y *= 0.6f;
            offset.z = 0f;

            Vector3 next = position + offset.normalized * (speed * deltaTime);
            ClampInsideArea(ref next, true);
            return next;
        }

        /// <summary>
        ///     Удерживает мишень внутри разрешённой области.
        ///     При <paramref name="reflect" /> направление меняется на противоположное.
        /// </summary>
        private void ClampInsideArea(ref Vector3 position, bool reflect) {
            Vector3 min = _area.min;
            Vector3 max = _area.max;

            bool bounced = false;

            if (position.x < min.x || position.x > max.x) {
                position.x = Mathf.Clamp(position.x, min.x, max.x);
                bounced = true;
            }

            if (position.y < min.y || position.y > max.y) {
                position.y = Mathf.Clamp(position.y, min.y, max.y);
                bounced = true;
            }

            if (position.z < min.z || position.z > max.z) {
                position.z = Mathf.Clamp(position.z, min.z, max.z);
                bounced = true;
            }

            if (bounced && reflect)
                _direction = Vector3.Reflect(_direction, Vector3.up).normalized;
        }
    }
}