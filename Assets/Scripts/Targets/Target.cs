using UnityEngine;

namespace AimTrainer.Targets
{
    public enum TargetState
    {
        Appearing,
        Alive,
        Resolved
    }

    /// <summary>
    /// Поведение отдельной мишени (раздел 16 ТЗ).
    /// Отвечает за состояние, время жизни и обратную связь при поражении,
    /// но ничего не решает: очки и уровень считают другие подсистемы.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    [RequireComponent(typeof(TargetMotion))]
    [RequireComponent(typeof(TargetVisual))]
    public sealed class Target : MonoBehaviour
    {
        private const float AppearDuration = 0.14f;

        [SerializeField] private float radius = 0.4f;

        private TargetManager _manager;
        private TargetVisual _visual;
        private TargetMotion _motion;
        private float _lifetime;
        private float _remaining;
        private float _spawnAge;
        private float _motionTimeScale = 1f;
        private bool _hittable = true;
        private bool _reported;

        public TargetState State { get; private set; } = TargetState.Appearing;

        /// <summary>Порядковый номер появления. Используется для режима «поражать по порядку».</summary>
        public int SequenceIndex { get; private set; }

        public float Radius => radius;

        public bool IsAlive => State != TargetState.Resolved;

        /// <summary>
        /// Коэффициент скорости движения. Позволяет замедлять мишени бонусом,
        /// не трогая таймер уровня и управление игрока.
        /// </summary>
        public float MotionTimeScale
        {
            get => _motionTimeScale;
            set => _motionTimeScale = Mathf.Max(0f, value);
        }

        /// <summary>Можно ли поразить мишень прямо сейчас (режим «по порядку»).</summary>
        public void SetHittable(bool value)
        {
            _hittable = value;

            if (_visual != null)
                _visual.SetLocked(!value);
        }

        /// <summary>Выдаётся при появлении мишени, чтобы менеджер знал её номер в очереди.</summary>
        public void Initialize(TargetManager manager, TargetSpawnSettings settings)
        {
            _manager = manager;
            _motion = GetComponent<TargetMotion>();
            _visual = GetComponent<TargetVisual>();

            SequenceIndex = settings.SequenceIndex;
            _lifetime = settings.Lifetime;
            _remaining = settings.Lifetime;
            _spawnAge = 0f;
            _reported = false;
            _hittable = true;
            State = TargetState.Appearing;

            radius = settings.Size * 0.5f;

            var collider = GetComponent<SphereCollider>();
            collider.radius = radius;

            transform.localScale = Vector3.zero;

            _motion.Configure(settings.Motion, settings.MotionSpeed, settings.MotionAmplitude,
                settings.OrbitRadius, settings.OrbitSpeed, settings.SpawnArea, settings.Anchor);

            _visual.Apply(settings.Color);
            _visual.PlayAppear();
        }

        private void Update()
        {
            if (State == TargetState.Resolved)
                return;

            float deltaTime = Time.deltaTime;

            if (State == TargetState.Appearing)
            {
                _spawnAge += deltaTime;
                float progress = Mathf.Clamp01(_spawnAge / AppearDuration);

                transform.localScale = Vector3.one * EaseOutBack(progress);

                if (progress >= 1f)
                {
                    State = TargetState.Alive;
                    transform.localScale = Vector3.one;
                }
            }

            _motion.Tick(deltaTime * _motionTimeScale);

            // Мишени без времени жизни живут до поражения — это режим
            // статичных и движущихся испытаний.
            if (_lifetime <= 0f)
                return;

            _remaining -= deltaTime;
            if (_remaining <= 0f)
            {
                Expire();
                return;
            }

            // Мишень мигает перед исчезновением, чтобы игрок успевал среагировать.
            _visual.SetFade(1f - Mathf.Clamp01(_remaining / Mathf.Min(0.6f, _lifetime)));
        }

        /// <summary>
        /// Пытается поразить мишень. Возвращает false, если она уже обработана:
        /// это защищает от двойного начисления очков при многодробинном оружии.
        /// </summary>
        public bool TryHit()
        {
            if (State == TargetState.Resolved || !_hittable)
                return false;

            _visual.PlayHit();
            _motion.enabled = false;

            var collider = GetComponent<SphereCollider>();
            if (collider != null)
                collider.enabled = false;

            State = TargetState.Resolved;

            if (!_reported)
            {
                _reported = true;
                _manager?.NotifyResolved(this, true);
            }

            return true;
        }

        /// <summary>Мишень исчезла сама: время жизни истекло.</summary>
        public void Expire()
        {
            if (State == TargetState.Resolved)
                return;

            _visual.PlayExpire();
            _motion.enabled = false;

            var collider = GetComponent<SphereCollider>();
            if (collider != null)
                collider.enabled = false;

            State = TargetState.Resolved;

            if (!_reported)
            {
                _reported = true;
                _manager?.NotifyResolved(this, false);
            }
        }

        private static float EaseOutBack(float t)
        {
            const float overshoot = 1.7f;
            t = Mathf.Clamp01(t);
            float shifted = t - 1f;
            return 1f + (overshoot + 1f) * shifted * shifted * shifted + overshoot * shifted * shifted;
        }
    }
}