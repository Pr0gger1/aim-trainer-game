using System;
using System.Collections.Generic;
using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.Upgrades;
using AimTrainer.Weapons;
using UnityEngine;
using Random = UnityEngine.Random;

namespace AimTrainer.Targets {
    /// <summary>
    ///     Создание, движение и удаление мишеней.
    ///     Механизм появления заключается в следующем: фиксированные позиции для статичных испытаний,
    ///     случайные для остальных, с ограничением области и минимальной дистанции.
    /// </summary>
    public sealed class TargetManager : MonoBehaviour {
        private const int PositionSearchAttempts = 16;

        /// <summary>
        ///     Насколько мишени могут разойтись, если соседняя уже стоит -
        ///     во столько раз больше минимальной дистанции.
        /// </summary>
        private const float SpacingBand = 1.6f;

        /// <summary>Насколько близко к центру группы считать попадание в цель.</summary>
        private const float ClusterTolerance = 0.5f;

        /// <summary>
        ///     Насколько далеко слот может сдвинуться при перемешивании сетки.
        ///     Небольшое окно держит порядок появления локальным: подряд идущие
        ///     мишени остаются рядом и не требуют доворота через всё поле.
        /// </summary>
        private const int ShuffleWindow = 2;

        /// <summary>
        ///     Насколько игрок должен отойти, чтобы область появления переехала за ним.
        ///     Меньше — и стена целей стоит на месте, больше — и мишени начинают
        ///     появляться сбоку и за спиной.
        /// </summary>
        private const float AreaFollowThreshold = 0.25f;

        /// <summary>
        ///     Насколько широко относительно центра поля раскидывается первая
        ///     мишень. Полную ширину использовать нельзя: в испытаниях на время
        ///     игрок не успевает довернуть от края и мишень исчезает, не дождавшись
        ///     выстрела.
        /// </summary>
        private const float FirstTargetSpread = 0.5f;

        /// <summary>Путь готового префаба мишени в Resources.</summary>
        public const string PrefabResourcePath = "Prefabs/Target";

        private readonly List<Target> _alive = new List<Target>();
        private Bounds _area;
        private Vector3 _areaAnchor;
        private Transform _playerPosition;

        /// <summary>
        ///     Куда уходит стрельбище — горизонтальный взгляд игрока на старте попытки.
        /// </summary>
        private Vector3 _rangeForward = Vector3.forward;

        /// <summary>Координата, откуда игрок ведет стрельбу</summary>
        private Vector3 _firingLine;

        private GameObject _targetPrefab;
        private LevelEntity _level;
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

        /// <summary>
        ///     Область, в которой стоят мишени. Не совпадает с spawnCenter уровня:
        ///     уровень задаёт точку перед игроком, а не мировую координату.
        /// </summary>
        public Bounds SpawnArea => _area;

        /// <summary>Коэффициент скорости движения мишеней (бонус Slow Motion).</summary>
        public float MotionTimeScale {
            get => _motionTimeScale;
            set {
                _motionTimeScale = Mathf.Max(0f, value);
                ApplyMotionScale();
            }
        }

        private void Update() {
            if (!_level)
                return;

            if (_spawnTimer > 0f)
                _spawnTimer -= Time.deltaTime;

            bool noMoreTargets = RemainingToSpawn <= 0;
            bool hasMaxVisibleTargets = _alive.Count >= _level.maxConcurrent;
            bool stillSpawning = _spawnTimer > 0f;
            bool isReloading = IsReloading();

            if (noMoreTargets || hasMaxVisibleTargets || stillSpawning || isReloading) {
                return;
            }

            Spawn();
            _spawnTimer = _level.spawnInterval;
        }

        private bool IsReloading() {
            LevelManager level = LevelManager.Instance;
            WeaponController weapon = level.Weapon;

            return weapon.IsReloading;
        }

        public event Action<Target> TargetSpawned;
        public event Action<Target> TargetHit;
        public event Action<Target> TargetExpired;
        public event Action AllTargetsResolved;

        /// <summary>Готовит менеджер к попытке и создаёт первую пачку мишеней.</summary>
        public void Begin(LevelEntity level, UpgradeModifiers upgrades, Transform chaser) {
            Clear();

            _level = level;
            _upgrades = upgrades;
            _playerPosition = chaser;
            _sequenceOrder = level != null && level.requireSequenceOrder;

            if (_level == null)
                return;

            _targetPrefab = Resources.Load<GameObject>(PrefabResourcePath);

            if (_targetPrefab == null) {
                Debug.LogError($"[TargetManager] Не найден префаб мишени по пути '{PrefabResourcePath}'. " +
                               "Префаб лежит в проекте готовым файлом: Assets/Resources/Prefabs/Target.prefab.");
                return;
            }

            CaptureRange(chaser);
            _area = new Bounds(ResolveSpawnCenter(chaser), _level.spawnExtents * 2f);
            _staticSlots = _level.motion == TargetMotionKind.None ? BuildStaticSlots() : Array.Empty<Vector3>();
            _staticSlotCursor = 0;
            _areaAnchor = chaser != null ? chaser.position : _area.center;

            SpawnInitialBatch();
        }

        /// <summary>
        ///     Держит область появления перед игроком, пока он ходит. Область, посчитанная
        ///     один раз на старте, через пару шагов оказывалась позади: мишени появлялись
        ///     сбоку и за спиной, а совсем близкие — прямо над головой, и прицел приходилось
        ///     задирать вверх. Пересобирается сетка только при заметном сдвиге, чтобы
        ///     стоящий на месте игрок не получал прыгающую стену целей.
        /// </summary>
        private void FollowPlayer() {
            if (!_playerPosition || !_level)
                return;

            if ((_areaAnchor - _playerPosition.position).sqrMagnitude < AreaFollowThreshold * AreaFollowThreshold)
                return;

            _areaAnchor = _playerPosition.position;
            _area = new Bounds(ResolveSpawnCenter(_playerPosition), _level.spawnExtents * 2f);

            if (_level.motion == TargetMotionKind.None)
                _staticSlots = BuildStaticSlots();
        }

        /// <summary>
        ///     Запоминает рубеж и направление стрельбища. Игрок появляется в сцене
        ///     лицом к мишеням, а попытка стартует сразу после загрузки сцены,
        ///     поэтому его поза на старте и задаёт стрельбище.
        /// </summary>
        private void CaptureRange(Transform chaser) {
            if (!chaser)
                return;

            Vector3 forward = Vector3.ProjectOnPlane(chaser.forward, Vector3.up);

            _rangeForward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
            _firingLine = chaser.position;
        }

        /// <summary>
        ///     Центр области появления. Уровень задаёт его как точку перед игроком,
        ///     а не как мировую координату: глубина в нём — это расстояние вдоль
        ///     стрельбища, высота — от пола. Применённое буквально, поле уезжало на всю
        ///     длину арены назад от старта, мишени выходили мелкими и требовали доворота,
        ///     а в исчезающих испытаниях не успевали дождаться выстрела.
        /// </summary>
        private Vector3 ResolveSpawnCenter(Transform chaser) {
            Vector3 center = _level.spawnCenter;

            if (!chaser)
                return center;

            // Вбок область идёт за игроком, а вдоль стрельбища — только вперёд:
            // отступив от рубежа, игрок утянул бы её к ограждению и за него.
            Vector3 offset = chaser.position - _firingLine;
            float along = Vector3.Dot(offset, _rangeForward);
            Vector3 origin = chaser.position + _rangeForward * (Mathf.Max(0f, along) - along);

            return origin
                   + _rangeForward * center.z
                   + Vector3.up * (center.y - origin.y);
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
        }

        /// <summary>Вызывается мишенью, когда она поражена или исчезла.</summary>
        public void NotifyResolved(Target target, bool wasHit) {
            _alive.Remove(target);

            if (wasHit)
                TargetHit?.Invoke(target);
            else
                TargetExpired?.Invoke(target);

            RefreshSequenceQueue();

            ResolvedCount++;

            if (IsComplete)
                AllTargetsResolved?.Invoke();
        }

        /// <summary>
        ///     Сколько мишеней появляется в момент старта уровня. Раньше пачка была
        ///     равна предельному числу одновременных мишеней, и на подвижных уровнях
        ///     игрок получал шесть целей в первый же кадр — в исчезающих они ещё и
        ///     истекали, пока он находился взглядом. Полную пачку набирает таймер
        ///     появления за первые секунды попытки.
        /// </summary>
        private const int InitialBatch = 2;

        private void SpawnInitialBatch() {
            int batch = Mathf.Min(Mathf.Min(_level.maxConcurrent, _level.targetCount), InitialBatch);

            for (int i = 0; i < batch; i++)
                Spawn();

            _spawnTimer = _level.spawnInterval;
        }

        private void Spawn() {
            // Область догоняет игрока перед каждым появлением: за интервал между
            // спавнами игрок успевает отойти на несколько метров.
            FollowPlayer();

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
            RefreshSequenceQueue();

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

            float minimum = MinimumSpacing();
            Vector3 cluster = ClusterCenter();

            if (_alive.Count == 0)
                return RandomPosition(FirstTargetSpread);

            Vector3 best = RandomPosition();
            float bestScore = float.MaxValue;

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

                // Из оставшихся берём самую близкую к уже стоящим
                float score = Vector3.Distance(candidate, cluster);

                if (score < bestScore) {
                    bestScore = score;
                    best = candidate;
                }

                if (bestScore <= ClusterTolerance)
                    break;
            }

            return bestScore < float.MaxValue ? best : fallback;
        }

        /// <summary>
        ///     Минимальный зазор между мишенями. Диаметр учитывается, иначе на
        ///     мелких уровнях две цели встают друг на друга и одна не видна за другой.
        /// </summary>
        private float MinimumSpacing() {
            return Mathf.Max(_level.minTargetDistance, _level.targetSize);
        }

        /// <summary>Середина группы живых мишеней: к ней и стягиваются новые.</summary>
        private Vector3 ClusterCenter() {
            Vector3 sum = Vector3.zero;
            int counted = 0;

            foreach (Target target in _alive) {
                if (!target)
                    continue;

                sum += target.transform.position;
                counted++;
            }

            return counted > 0 ? sum / counted : _area.center;
        }

        /// <summary>
        ///     Случайная точка области. <paramref name="spread" /> сужает выборку
        ///     к центру, саму область не меняя.
        /// </summary>
        private Vector3 RandomPosition(float spread = 1f) {
            // Центр берётся из уровня, а не из transform менеджера: тот стоит в сцене
            // в одной точке, а дистанция до мишеней своя у каждого уровня.
            // Иначе первое появление шло от объекта, а ClampInsideArea тут же
            // затягивал мишень обратно в область уровня, и они дёргались на границе.
            Vector3 extents = _area.extents * spread;
            return _area.center + new Vector3(
                Random.Range(-extents.x, extents.x),
                Random.Range(-extents.y, extents.y),
                Random.Range(-extents.z, extents.z));
        }

        /// <summary>
        ///     Расстояние до ближайшей живой мишени. Именно расстояние, а не ответ
        ///     «достаточно далеко»: оно решает, можно ли ставить мишень вовсе,
        ///     а место выбирается уже по близости к группе.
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
        ///     Фиксированные позиции для статичных испытаний: сетка, перемешанная
        ///     в пределах окна, чтобы порядок появления менялся от попытки к попытке.
        /// </summary>
        private Vector3[] BuildStaticSlots() {
            int count = Mathf.Max(1, _level.targetCount);
            Vector3 extents = _area.extents;

            // Шаг берётся максимально возможным: чем он больше, тем меньше позиций
            // помещается, а каждой мишени нужна своя. Поле, суженное до угла обзора,
            // уже не вмещает сетку уровня на комфортном шаге, поэтому ужиматься
            // приходится здесь, а не растягивать стену целей за края экрана.
            float spacing = FitSpacing(extents, count);

            int columns = AxisSlots(extents.x, spacing);
            int rows = AxisSlots(extents.y, spacing);

            List<Vector3> slots = new List<Vector3>(Mathf.Min(count, columns * rows));
            float stepX = SlotStep(columns, extents.x, spacing);
            float stepY = SlotStep(rows, extents.y, spacing);

            for (int row = 0; row < rows; row++) {
                // Соседние слоты оказываются рядом, поэтому первые мишени
                // уровня не приходят из противоположных углов сетки. Порядок по
                // строкам давал на разрыве между рядами прыжок через всё поле.
                bool backwards = row % 2 == 1;

                for (int step = 0; step < columns; step++) {
                    if (slots.Count >= count)
                        break;

                    int column = backwards ? columns - 1 - step : step;

                    // Смещение от середины блока: сам блок центрируется в области,
                    // поэтому рядом с ним остаются поля и блок не уезжает в угол.
                    Vector3 offset = new Vector3(
                        -stepX * (column - (columns - 1) * 0.5f),
                        -stepY * (row - (rows - 1) * 0.5f),
                        0f);

                    slots.Add(_area.center + offset);
                }
            }

            // Перемешивание в пределах окна: порядок между попытками меняется,
            // но далеко разлетевшиеся слоты соседними не становятся — иначе
            // группа на экране снова рассыпалась бы по всему полю.
            System.Random random = new System.Random();

            for (int i = slots.Count - 1; i > 0; i--) {
                int from = Mathf.Max(0, i - ShuffleWindow);
                int j = random.Next(from, i + 1);
                (slots[i], slots[j]) = (slots[j], slots[i]);
            }

            return slots.ToArray();
        }

        /// <summary>
        ///     Шаг сетки: комфортный, но не шире половины области — иначе блок
        ///     мишеней не поместится и крайние цели окажутся за краем арены.
        ///     Сетка центрируется, поэтому поля по краям остаются свободными.
        /// </summary>
        private static float SlotStep(int slotsOnAxis, float extent, float spacing) {
            if (slotsOnAxis <= 1)
                return 0f;

            return Mathf.Min(spacing, extent * 2f / (slotsOnAxis - 1));
        }

        /// <summary>Сколько позиций помещается вдоль оси при заданном шаге.</summary>
        private static int AxisSlots(float extent, float spacing) {
            return Mathf.Max(1, Mathf.FloorToInt(extent * 2f / spacing) + 1);
        }

        /// <summary>
        ///     Шаг сетки, при котором в поле влезает нужное число позиций.
        ///     Ужимается от комфортного к минимальному зазору; если и этого мало,
        ///     позиции начинают повторяться по второму кругу — но на уровне с
        ///     одновременными мишенями это единственный выход, терять цели хуже.
        /// </summary>
        private float FitSpacing(Vector3 extents, int count) {
            float comfortable = MinimumSpacing() * SpacingBand;
            float floorStep = Mathf.Max(0.01f, MinimumSpacing());
            float spacing = comfortable;

            while (spacing > floorStep) {
                int capacity = AxisSlots(extents.x, spacing) * AxisSlots(extents.y, spacing);

                if (capacity >= count)
                    return spacing;

                spacing = Mathf.Max(floorStep, spacing * 0.9f);
            }

            return spacing;
        }

        // Режим «по порядку»

        /// <summary>
        ///     Раздаёт живым мишеням места в очереди. Список живых и так идёт в порядке
        ///     появления, поэтому стрелять нужно по первой в нём. Очередь пересчитывается
        ///     и после исчезновения: раньше она сдвигалась только при попадании, и истёкшая
        ///     текущая мишень запирала все остальные до конца уровня.
        /// </summary>
        private void RefreshSequenceQueue() {
            if (!_sequenceOrder)
                return;

            int position = 0;

            foreach (Target target in _alive) {
                if (target)
                    target.SetQueuePosition(position++);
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