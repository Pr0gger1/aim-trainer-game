using System;
using Random = UnityEngine.Random;
using System.Collections.Generic;
using AimTrainer.Data;
using AimTrainer.Upgrades;
using UnityEngine;

namespace AimTrainer.Targets
{
    /// <summary>
    /// Создание, движение и удаление мишеней (разделы 16 и 18 ТЗ).
    /// Единый механизм появления: фиксированные позиции для статичных испытаний,
    /// случайные — для остальных, с ограничением области и минимальной дистанции.
    /// </summary>
    public sealed class TargetManager : MonoBehaviour
    {
        private const int PositionSearchAttempts = 16;

        private readonly List<Target> _alive = new();

        private LevelDefinition _level;
        private UpgradeModifiers _upgrades;
        private Bounds _area;
        private Vector3[] _staticSlots = Array.Empty<Vector3>();
        private int _staticSlotCursor;

        private float _spawnTimer;
        private float _motionTimeScale = 1f;
        private Transform _chaser;

        /// <summary>Порядковый номер следующей мишени, доступной для поражения.</summary>
        private int _expectedSequence;
        private bool _sequenceOrder;

        public event Action<Target> TargetSpawned;
        public event Action<Target> TargetHit;
        public event Action<Target> TargetExpired;
        public event Action AllTargetsResolved;

        public int AliveCount => _alive.Count;
        public int SpawnedCount { get; private set; }
        public int ResolvedCount { get; private set; }
        public int TotalCount => _level != null ? _level.targetCount : 0;
        public int RemainingToSpawn => Mathf.Max(0, TotalCount - SpawnedCount);
        public bool IsComplete => _level != null && ResolvedCount >= _level.targetCount;

        /// <summary>Коэффициент скорости движения мишеней (бонус Slow Motion).</summary>
        public float MotionTimeScale
        {
            get => _motionTimeScale;
            set
            {
                _motionTimeScale = Mathf.Max(0f, value);
                ApplyMotionScale();
            }
        }

/// <summary>Готовит менеджер к попытке и создаёт первую пачку мишеней.</summary>
        public void Begin(LevelDefinition level, UpgradeModifiers upgrades, Transform chaser)
        {
            Clear();

            _level = level;
            _upgrades = upgrades;
            _chaser = chaser;
            _sequenceOrder = level != null && level.requireSequenceOrder;
            _expectedSequence = 0;

            if (_level == null)
                return;

            _area = new Bounds(_level.spawnCenter, _level.spawnExtents * 2f);
            _staticSlots = _level.motion == TargetMotionKind.None ? BuildStaticSlots() : Array.Empty<Vector3>();
            _staticSlotCursor = 0;

            SpawnInitialBatch();
        }

        private void Update()
        {
            if (_level == null)
                return;

            if (_spawnTimer > 0f)
                _spawnTimer -= Time.deltaTime;

            if (RemainingToSpawn <= 0 || _alive.Count >= _level.maxConcurrent || _spawnTimer > 0f)
                return;

            Spawn();
            _spawnTimer = _level.spawnInterval;
        }

        /// <summary>Убирает все мишени с поля, не вызывая событие завершения.</summary>
        public void Clear()
        {
            for (int i = _alive.Count - 1; i >= 0; i--)
            {
                if (_alive[i] != null)
                    Destroy(_alive[i].gameObject);
            }

            _alive.Clear();
            _level = null;
            SpawnedCount = 0;
            ResolvedCount = 0;
            _expectedSequence = 0;
        }

        /// <summary>Вызывается мишенью, когда она поражена или исчезла.</summary>
        public void NotifyResolved(Target target, bool wasHit)
        {
            _alive.Remove(target);

            if (wasHit)
            {
                TargetHit?.Invoke(target);
                AdvanceExpectedSequence();
            }
            else
            {
                TargetExpired?.Invoke(target);
            }

            ResolvedCount++;

            if (IsComplete)
                AllTargetsResolved?.Invoke();
        }

        // ─── Создание ───────────────────────────────────────────

        private void SpawnInitialBatch()
        {
            int batch = Mathf.Min(_level.maxConcurrent, _level.targetCount);

            for (int i = 0; i < batch; i++)
                Spawn();

            _spawnTimer = _level.spawnInterval;
        }

        private void Spawn()
        {
            if (_level == null || SpawnedCount >= _level.targetCount)
                return;

            var target = new GameObject($"Target_{SpawnedCount:00}");
            target.transform.SetParent(transform, false);

            // Позиция мировой: PickPosition считает от точки опоры менеджера.
            target.transform.position = PickPosition();

            var instance = target.AddComponent<Target>();

            var motion = instance.GetComponent<TargetMotion>();
            if (_chaser != null)
                motion.SetChaser(_chaser);

            motion.SetSpeedScale(_upgrades.TargetSpeedMultiplier);

            instance.Initialize(this, BuildSettings(SpawnedCount));
            instance.MotionTimeScale = _motionTimeScale;

            SpawnedCount++;

            _alive.Add(instance);

            if (_sequenceOrder)
                instance.SetHittable(instance.SequenceIndex == _expectedSequence);

            TargetSpawned?.Invoke(instance);
        }

        private TargetSpawnSettings BuildSettings(int sequenceIndex)
        {
            TargetMotionKind motion = _level.motion;
            float lifetime = _level.targetLifetime;

            // Комбинированное испытание может совмещать неподвижные и исчезающие мишени.
            if (_level.type == LevelType.Combined)
            {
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
                transform.position);
        }

        private Vector3 PickPosition()
        {
            if (_staticSlots.Length > 0)
                return _staticSlots[_staticSlotCursor++ % _staticSlots.Length];

            Vector3 best = RandomPosition();
            float bestDistance = DistanceToNearestAlive(best);

            if (bestDistance >= _level.minTargetDistance)
                return best;

            for (int attempt = 1; attempt < PositionSearchAttempts; attempt++)
            {
                Vector3 candidate = RandomPosition();
                float distance = DistanceToNearestAlive(candidate);

                if (distance > bestDistance)
                {
                    best = candidate;
                    bestDistance = distance;
                }

                if (bestDistance >= _level.minTargetDistance)
                    break;
            }

            return best;
        }

        private Vector3 RandomPosition()
        {
            Vector3 extents = _area.extents;
            return transform.position + new Vector3(
                Random.Range(-extents.x, extents.x),
                Random.Range(-extents.y, extents.y),
                Random.Range(-extents.z, extents.z));
        }

        private float DistanceToNearestAlive(Vector3 position)
        {
            float nearest = float.MaxValue;
            float minimum = Mathf.Max(0.01f, _level.minTargetDistance);

            for (int i = 0; i < _alive.Count; i++)
            {
                if (_alive[i] == null)
                    continue;

                nearest = Mathf.Min(nearest, Vector3.Distance(position, _alive[i].transform.position));
            }

            return nearest >= minimum ? minimum : nearest;
        }

        /// <summary>
        /// Фиксированные позиции для статичных испытаний: равномерная сетка,
        /// перемешанная случайным образом, чтобы порядок появления менялся от попытки к попытке.
        /// </summary>
        private Vector3[] BuildStaticSlots()
        {
            int count = Mathf.Max(1, _level.targetCount);

            var slots = new List<Vector3>(count);
            int columns = Mathf.CeilToInt(Mathf.Sqrt(count));
            int rows = Mathf.CeilToInt(count / (float)columns);

            Vector3 extents = _area.extents;
            float stepX = columns > 1 ? extents.x * 2f / (columns - 1) : 0f;
            float stepY = rows > 1 ? extents.y * 2f / (rows - 1) : 0f;

            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    if (slots.Count >= count)
                        break;

                    Vector3 offset = new Vector3(
                        -extents.x + stepX * column,
                        -extents.y + stepY * row,
                        0f);

                    slots.Add(transform.position + offset);
                }
            }

            // Перемешивание Fisher-Yates.
            var random = new System.Random();
            for (int i = slots.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (slots[i], slots[j]) = (slots[j], slots[i]);
            }

            return slots.ToArray();
        }

        // ─── Режим «по порядку» ──────────────────────────────────

        private void AdvanceExpectedSequence()
        {
            if (!_sequenceOrder)
                return;

            _expectedSequence++;

            for (int i = 0; i < _alive.Count; i++)
            {
                if (_alive[i] != null)
                    _alive[i].SetHittable(_alive[i].SequenceIndex == _expectedSequence);
            }
        }

        private void ApplyMotionScale()
        {
            for (int i = 0; i < _alive.Count; i++)
            {
                if (_alive[i] != null)
                    _alive[i].MotionTimeScale = _motionTimeScale;
            }
        }
    }
}