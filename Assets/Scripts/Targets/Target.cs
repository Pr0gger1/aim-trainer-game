using UnityEngine;

namespace AimTrainer.Targets {
    public enum TargetState { Appearing, Alive, Resolved }

    /// <summary>
    ///     Поведение отдельной мишени.
    ///     Отвечает за состояние, время жизни и обратную связь при поражении,
    ///     но ничего не решает: очки и уровень считают другие подсистемы.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    [RequireComponent(typeof(TargetMotion))]
    [RequireComponent(typeof(TargetVisual))]
    public sealed class Target : MonoBehaviour {
        private const float AppearDuration = 0.14f;

        [SerializeField] private float radius = 0.4f;
        private bool _hittable = true;
        private float _lifetime;

        private TargetManager _manager;
        private TargetMotion _motion;
        private float _motionTimeScale = 1f;
        private float _remaining;
        private bool _reported;
        private float _spawnAge;
        private TargetVisual _visual;

        /// <summary>
        ///     Масштаб, при котором спрайт мишени становится размером из уровня.
        ///     Хранится отдельно, потому что анимация появления меняет масштаб
        ///     и не должна сбрасывать его в единицу.
        /// </summary>
        private float _sizeScale = 1f;

        private TargetState State { get; set; } = TargetState.Appearing;

        /// <summary>Порядковый номер появления. Используется для режима «поражать по порядку».</summary>
        public int SequenceIndex { get; private set; }

        public float Radius => radius;

        /// <summary>
        ///     Насколько далеко от центра прошёл выстрел, в долях радиуса: 0 — в центр,
        ///     1 — по краю. Точка попадания для этого не годится: коллайдер — сфера,
        ///     и любая точка на ней лежит ровно в радиусе от центра. Поэтому луч
        ///     пересекается с плоскостью рисунка — там, где игрок видит кольца.
        /// </summary>
        public float CenterOffset(Ray ray) {
            if (radius <= 0f)
                return 0f;

            Vector3 center = transform.position;
            Plane face = new Plane(transform.forward, center);

            // Почти параллельно рисунку плоскость не пересечь, и остаётся
            // удаление луча от центра.
            float distance = face.Raycast(ray, out float enter)
                ? Vector3.Distance(ray.GetPoint(enter), center)
                : Vector3.Cross(ray.direction.normalized, center - ray.origin).magnitude;

            return Mathf.Clamp01(distance / radius);
        }

        public bool IsAlive => State != TargetState.Resolved;

        /// <summary>
        ///     Коэффициент скорости движения. Позволяет замедлять мишени бонусом,
        ///     не трогая таймер уровня и управление игрока.
        /// </summary>
        public float MotionTimeScale {
            get => _motionTimeScale;
            set => _motionTimeScale = Mathf.Max(0f, value);
        }

        private void Update() {
            if (State == TargetState.Resolved)
                return;

            float deltaTime = Time.deltaTime;

            if (State == TargetState.Appearing) {
                _spawnAge += deltaTime;
                float progress = Mathf.Clamp01(_spawnAge / AppearDuration);

                // Масштаб размера из уровня нельзя терять: появление должно
                // дорасти до размера мишени, а не до единицы.
                transform.localScale = Vector3.one * (_sizeScale * EaseOutBack(progress));

                if (progress >= 1f) {
                    State = TargetState.Alive;
                    transform.localScale = Vector3.one * _sizeScale;
                }
            }

            _motion.Tick(deltaTime * _motionTimeScale);

            // Мишени без времени жизни живут до поражения — это режим
            // статичных и движущихся испытаний.
            if (_lifetime <= 0f)
                return;

            // В режиме «по порядку» время идёт только у мишени, чья очередь пришла.
            // Ожидающая всё равно не поражается, и при шести целях на поле она
            // истекала раньше, чем игрок добирался до неё через предыдущие.
            if (!_hittable)
                return;

            _remaining -= deltaTime;
            if (_remaining <= 0f) {
                Expire();
                return;
            }

            // Мишень мигает перед исчезновением, чтобы игрок успевал среагировать.
            _visual.SetFade(Mathf.Clamp01(_remaining / Mathf.Min(0.6f, _lifetime)));
        }

        /// <summary>Можно ли поразить мишень прямо сейчас: в режиме «по порядку» — только в свою очередь.</summary>
        public bool IsHittable => IsAlive && _hittable;

        /// <summary>
        ///     Место в очереди режима «по порядку»: 0 — мишень можно поражать,
        ///     дальше — сколько мишеней стоит перед ней.
        /// </summary>
        public void SetQueuePosition(int position) {
            _hittable = position <= 0;

            if (_visual)
                _visual.SetQueuePosition(position);
        }

        /// <summary>Выдаётся при появлении мишени, чтобы менеджер знал её номер в очереди.</summary>
        public void Initialize(TargetManager manager, TargetSpawnSettings settings) {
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

            // Размер из уровня должен задавать и рисунок, и хитбокс. Раньше он уходил
            // только в радиус сферы, и мишень оставалась размером спрайта на всех
            // уровнях: мелкие цели выглядели крупными, а попадать по ним было легко.
            // Радиус коллайдера задан в локальных единицах, поэтому мировой будет
            // BaseRadius * _sizeScale — ровно половина размера из уровня.
            _sizeScale = settings.Size / (_visual.BaseRadius * 2f);

            SphereCollider collider = GetComponent<SphereCollider>();
            collider.radius = _visual.BaseRadius;

            // Мишень — цель для луча, а не препятствие. Сплошной коллайдер толкал
            // CharacterController игрока, и после исчезновения мишени оставалось
            // смещение. Контроллер успевал накопить выталкивание и depenetration,
            // а пропавший коллайдер оставлял его в состоянии вклинивания.
            collider.isTrigger = true;

            transform.localScale = Vector3.zero;

            _motion.Configure(settings.Motion, settings.MotionSpeed, settings.MotionAmplitude,
                settings.OrbitRadius, settings.OrbitSpeed, settings.SpawnArea, settings.Anchor);

            _visual.Apply(settings.Color);
            _visual.PlayAppear();
        }

        /// <summary>
        ///     Пытается поразить мишень. Возвращает false, если она уже обработана:
        ///     это защищает от двойного начисления очков при многодробинном оружии.
        /// </summary>
        public bool TryHit() {
            if (State == TargetState.Resolved || !_hittable)
                return false;

            _visual.PlayHit();
            _motion.enabled = false;

            SphereCollider collider = GetComponent<SphereCollider>();
            if (collider != null)
                collider.enabled = false;

            State = TargetState.Resolved;

            if (!_reported) {
                _reported = true;
                _manager?.NotifyResolved(this, true);
            }

            return true;
        }

        /// <summary>Мишень исчезла сама: время жизни истекло.</summary>
        public void Expire() {
            if (State == TargetState.Resolved)
                return;

            _visual.PlayExpire();
            _motion.enabled = false;

            SphereCollider collider = GetComponent<SphereCollider>();
            if (collider != null)
                collider.enabled = false;

            State = TargetState.Resolved;

            if (!_reported) {
                _reported = true;
                _manager?.NotifyResolved(this, false);
            }
        }

        private static float EaseOutBack(float t) {
            const float overshoot = 1.7f;
            t = Mathf.Clamp01(t);
            float shifted = t - 1f;
            return 1f + (overshoot + 1f) * shifted * shifted * shifted + overshoot * shifted * shifted;
        }
    }
}