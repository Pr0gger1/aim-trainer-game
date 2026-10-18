using System;
using System.Collections.Generic;
using AimTrainer.Data;
using AimTrainer.Upgrades;
using UnityEngine;
using Random = UnityEngine.Random;

namespace AimTrainer.Targets {
    /// <summary>
    ///     Создание, движение и удаление мишеней.
    ///     Единый механизм появления: фиксированные позиции для статичных испытаний,
    ///     случайные — для остальных, с ограничением области и минимальной дистанции.
    /// </summary>
    public sealed class TargetManager : MonoBehaviour {
        private const int PositionSearchAttempts = 16;

        /// <summary>
        ///     Насколько мишени могут разойтись, если соседняя уже стоит:
        ///     во столько раз больше минимальной дистанции.
        ///     Раньше ограничения сверху не было вовсе, и равномерный выбор
        ///     раскидывал четыре мишени по всему экрану. Игрок не успевал найти
        ///     крайнюю: время жизни истекало, а мишень уходила в промахи.
        /// </summary>
        private const float SpacingBand = 1.6f;

        /// <summary>Насколько близко к нужной дистанции считать попадание в цель.</summary>
        private const float SpacingTolerance = 0.5f;

        /// <summary>Путь префаба мишени в Resources. Создаётся генератором контента.</summary>
        public const string PrefabResourcePath = "Prefabs/Target";

        private readonly List<Target> _alive = new List<Target>();
        private Bounds _area;
        private Transform _playerPosition;

        /// <summary>Порядковый номер следующей мишени, доступной для поражения.</summary>
        private int _expectedSequence;

        private GameObject _targetPrefab;
        private LevelDefinition _level;
        private float _motionTimeScale = 1f;
        private bool _sequenceOrder;

        private float _spawnTimer;
        private int _staticSlotCursor;
        private Vector3[] _staticSlots = Array.Empty<Vector3>();
        private UpgradeModifiers _upgrades;

        public int AliveCount => _alive.Count;
        public int SpawnedCount { get; private set; }
        public int ResolvedCount { get; private set; }
        public int TotalCount => _level != null ? _level.targetCount : 0;
        public int RemainingToSpawn => Mathf.Max(0, TotalCount - SpawnedCount);
        public bool IsComplete => _level != null && ResolvedCount >= _level.targetCount;

        /// <summary>Коэффициент скорости движения мишеней (бонус Slow Motion).</summary>
        public float MotionTimeScale {
            get => _motionTimeScale;
            set {
                _motionTimeScale = Mathf.Max(0f, value);
                ApplyMotionScale();
            }
        }

        private void Update() {
            if (_level == null)
                return;

            if (_spawnTimer > 0f)
                _spawnTimer -= Time.deltaTime;

            if (RemainingToSpawn <= 0 || _alive.Count >= _level.maxConcurrent || _spawnTimer > 0f)
                return;

            Spawn();
            _spawnTimer = _level.spawnInterval;
        }

        public event Action<Target> TargetSpawned;
        public event Action<Target> TargetHit;
        public event Action<Target> TargetExpired;
        public event Action AllTargetsResolved;

        /// <summary>Готовит менеджер к попытке и создаёт первую пачку мишеней.</summary>
        public void Begin(LevelDefinition level, UpgradeModifiers upgrades, Transform chaser) {
            Clear();

            _level = level;
            _upgrades = upgrades;
            _playerPosition = chaser;
            _sequenceOrder = level != null && level.requireSequenceOrder;
            _expectedSequence = 0;

            if (_level == null)
                return;

            _targetPrefab = Resources.Load<GameObject>(PrefabResourcePath);

            if (_targetPrefab == null) {
                Debug.LogError($"[TargetManager] Не найден префаб мишени по пути '{PrefabResourcePath}'. " +
                               "Запустите Tools > Aim Trainer > Generate Content.");
                return;
            }

            _area = new Bounds(_level.spawnCenter, _level.spawnExtents * 2f);
            _staticSlots = _level.motion == TargetMotionKind.None ? BuildStaticSlots() : Array.Empty<Vector3>();
            _staticSlotCursor = 0;

            SpawnInitialBatch();
        }

        /// <summary>Убирает все мишени с поля, не вызывая событие завершения.</summary>
        public void Clear() {
            for (int i = _alive.Count - 1; i >= 0; i--) {
                if (_alive[i])
                    Destroy(_alive[i].gameObject);
            }

            _alive.Clear();
            _level = null;
            SpawnedCount = 0;
            ResolvedCount = 0;
            _expectedSequence = 0;
        }

        /// <summary>Вызывается мишенью, когда она поражена или исчезла.</summary>
        public void NotifyResolved(Target target, bool wasHit) {
            _alive.Remove(target);

            if (wasHit) {
                TargetHit?.Invoke(target);
                AdvanceExpectedSequence();
            }
            else {
                TargetExpired?.Invoke(target);
            }

            ResolvedCount++;

            if (IsComplete)
                AllTargetsResolved?.Invoke();
        }

        private void SpawnInitialBatch() {
            int batch = Mathf.Min(_level.maxConcurrent, _level.targetCount);

            for (int i = 0; i < batch; i++)
                Spawn();

            _spawnTimer = _level.spawnInterval;
        }

        // ─── Создание ───────────────────────────────────────────

        private void Spawn() {
            // Без префаба спавнить нечего: Instantiate(null) бросил бы исключение
            // на каждом кадре, поэтому уровень просто останется пустым и честно
            // уйдёт по таймеру, а причина будет видна в консоли.
            if (!_level || !_targetPrefab || SpawnedCount >= _level.targetCount)
                return;

            GameObject target = Instantiate(_targetPrefab, transform);
            target.name = $"Target_{SpawnedCount:00}";
            target.transform.position = PickPosition();

            Target instance = target.GetComponent<Target>();
            TargetMotion motion = instance.GetComponent<TargetMotion>();

            if (_playerPosition)
                motion.SetChaser(_playerPosition);

            motion.SetSpeedScale(_upgrades.TargetSpeedMultiplier);

            instance.Initialize(this, BuildSettings(SpawnedCount));
            instance.MotionTimeScale = _motionTimeScale;

            SpawnedCount++;

            _alive.Add(instance);

            if (_sequenceOrder)
                instance.SetHittable(instance.SequenceIndex == _expectedSequence);

            TargetSpawned?.Invoke(instance);
        }

        private TargetSpawnSettings BuildSettings(int sequenceIndex) {
            TargetMotionKind motion = _level.motion;
            float lifetime = _level.targetLifetime;

            // Комбинированное испытание может совмещать неподвижные и исчезающие мишени.
            if (_level.type == LevelType.Combined) {
                bool vanishing = sequenceIndex % 3 == 2;

                if (vanishing && lifetime <= 0f)
                    lifetime = 2.5f;
                else if (!vanishing)
                    motion = TargetMotionKind.None;
            }

            return new TargetSpawnSettings(
                motion,
                _level.moveSpeed,
                _level.moveAmplitude,
                _level.orbitRadius,
                _level.orbitSpeed,
                _level.targetSize,
                lifetime,
                sequenceIndex,
                _level.targetColor,
                _level.accentColor,
                _area,
                _area.center);
        }

        private Vector3 PickPosition() {
            if (_staticSlots.Length > 0)
                return _staticSlots[_staticSlotCursor++ % _staticSlots.Length];

            float minimum = Mathf.Max(0.01f, _level.minTargetDistance);
            float comfortable = minimum * SpacingBand;

            // Первой мишени на поле сравниваться не с чем, поэтому она встаёт
            // куда попала: ограничение сверху имеет смысл только рядом с соседями.
            if (_alive.Count == 0)
                return RandomPosition();

            Vector3 best = RandomPosition();
            float bestScore = float.MaxValue;

            // Если разойтись так и не удалось, ставим мишень подальше от соседей:
            // слипшаяся пара не читается игроком как две разные цели.
            Vector3 fallback = best;
            float fallbackDistance = -1f;

            for (int attempt = 0; attempt < PositionSearchAttempts; attempt++) {
                Vector3 candidate = attempt == 0 ? best : RandomPosition();
                float distance = DistanceToNearestAlive(candidate);

                // Слипшиеся варианты отбрасываем: сначала нужно разойтись.
                if (distance < minimum) {
                    if (distance > fallbackDistance) {
                        fallbackDistance = distance;
                        fallback = candidate;
                    }

                    continue;
                }

                // Из оставшихся берём ту, что ближе всех к нужному расстоянию:
                // и слишком близко, и слишком далеко одинаково плохо.
                float score = Mathf.Abs(distance - comfortable);

                if (score < bestScore) {
                    bestScore = score;
                    best = candidate;
                }

                if (bestScore <= SpacingTolerance)
                    break;
            }

            return bestScore < float.MaxValue ? best : fallback;
        }

        private Vector3 RandomPosition() {
            // Центр берётся из уровня, а не из transform менеджера: тот стоит в сцене
            // в одной точке, а дистанция до мишеней своя у каждого уровня.
            // Иначе первое появление шло от объекта, а ClampInsideArea тут же
            // затягивал мишень обратно в область уровня, и они дёргались на границе.
            Vector3 extents = _area.extents;
            return _area.center + new Vector3(
                Random.Range(-extents.x, extents.x),
                Random.Range(-extents.y, extents.y),
                Random.Range(-extents.z, extents.z));
        }

        /// <summary>
        ///     Расстояние до ближайшей живой мишени. Именно расстояние, а не ответ
        ///     «достаточно далеко»: по нему PickPosition выбирает место, и обрезать
        ///     его сверху нельзя — тогда все кандидаты получат одну и ту же оценку.
        /// </summary>
        private float DistanceToNearestAlive(Vector3 position) {
            float nearest = float.MaxValue;

            foreach (Target target in _alive) {
                if (!target)
                    continue;

                nearest = Mathf.Min(nearest, Vector3.Distance(position, target.transform.position));
            }

            return nearest;
        }

        /// <summary>
        ///     Фиксированные позиции для статичных испытаний: равномерная сетка,
        ///     перемешанная случайным образом, чтобы порядок появления менялся от попытки к попытке.
        /// </summary>
        private Vector3[] BuildStaticSlots() {
            int count = Mathf.Max(1, _level.targetCount);

            List<Vector3> slots = new List<Vector3>(count);
            int columns = Mathf.CeilToInt(Mathf.Sqrt(count));
            int rows = Mathf.CeilToInt(count / (float)columns);

            Vector3 extents = _area.extents;
            float stepX = columns > 1 ? extents.x * 2f / (columns - 1) : 0f;
            float stepY = rows > 1 ? extents.y * 2f / (rows - 1) : 0f;

            for (int row = 0; row < rows; row++) {
                for (int column = 0; column < columns; column++) {
                    if (slots.Count >= count)
                        break;

                    Vector3 offset = new Vector3(
                        -extents.x + stepX * column,
                        -extents.y + stepY * row,
                        0f);

                    slots.Add(_area.center + offset);
                }
            }

            // Перемешивание Fisher-Yates.
            System.Random random = new System.Random();

            for (int i = slots.Count - 1; i > 0; i--) {
                int j = random.Next(i + 1);
                (slots[i], slots[j]) = (slots[j], slots[i]);
            }

            return slots.ToArray();
        }

        // ─── Режим «по порядку» ──────────────────────────────────

        private void AdvanceExpectedSequence() {
            if (!_sequenceOrder)
                return;

            _expectedSequence++;

            for (int i = 0; i < _alive.Count; i++) {
                if (_alive[i])
                    _alive[i].SetHittable(_alive[i].SequenceIndex == _expectedSequence);
            }
        }

        private void ApplyMotionScale() {
            for (int i = 0; i < _alive.Count; i++) {
                if (_alive[i])
                    _alive[i].MotionTimeScale = _motionTimeScale;
            }
        }
    }
}