using System;
using AimTrainer.Data;
using AimTrainer.Foundation;
using AimTrainer.Gameplay.Audio;
using AimTrainer.Gameplay.Bonuses;
using AimTrainer.Gameplay.Effects;
using AimTrainer.Gameplay.Player;
using AimTrainer.Gameplay.Scoring;
using AimTrainer.Gameplay.Targets;
using AimTrainer.Gameplay.Upgrades;
using AimTrainer.Gameplay.Weapons;
using AimTrainer.Scoring;
using UnityEngine;
using UnityEngine.Serialization;

namespace AimTrainer.Core {
    public enum LevelState { Idle, Running, Finished }

    /// <summary>
    ///     Загрузка, запуск и завершение уровня.
    ///     Связывает между собой оружие, мишени, бонусы и подсчёт очков,
    ///     но не содержит их внутренней логики.
    /// </summary>
    public sealed class LevelManager : MonoBehaviour {
        /// <summary>
        ///     Как часто HUD получает снимок состояния. Каждый кадр — это
        ///     несколько строковых форматирований и обращений к переводам;
        ///     для чисел и полосок достаточно двадцати раз в секунду.
        /// </summary>
        private const float SnapshotInterval = 0.05f;

        [Header("Подсистемы")] [SerializeField]
        private TargetManager targets;

        [SerializeField] private WeaponController weapon;
        [SerializeField] private BonusManager bonuses;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private EffectsDirector effects;

        [FormerlySerializedAs("viewmodel")] [SerializeField]
        private WeaponViewModel viewModel;

        private GameManager _game;

        private readonly ScopeZoom _scopeZoom = new ScopeZoom();
        private float _snapshotTimer;
        private UpgradeModifiers _upgrades;

        /// <summary>
        ///     Экземпляр в сцене. Раньше свойство искало объект через
        ///     <c>FindAnyObjectByType</c> на каждом обращении, а к нему
        ///     обращаются из HUD и прицела по несколько раз за кадр.
        /// </summary>
        public static LevelManager Instance { get; private set; }

        public LevelState State { get; private set; } = LevelState.Idle;
        public LevelEntity Level { get; private set; }

        public ScoreManager Score { get; private set; }

        public WeaponController Weapon => weapon;
        public BonusManager Bonuses => bonuses;
        public TargetManager Targets => targets;
        public float TimeRemaining { get; private set; }

        public float Elapsed { get; private set; }

        /// <summary>Итог текущей попытки. Не null после завершения уровня.</summary>
        public LevelResult Result { get; private set; }

        public event Action<LevelResult> Finished;
        public event Action<HudSnapshot> Updated;

        private void Awake() {
            Instance = this;
        }

        private void Start() {
            _game = GameManager.Ensure();
            BeginAttempt();
        }

        private void Update() {
            if (State != LevelState.Running)
                return;

            float deltaTime = Time.deltaTime;
            TimeRemaining -= deltaTime;
            Elapsed += deltaTime;

            bonuses.Tick(Elapsed, deltaTime);
            SyncBonuses();

            // Перезарядка приостанавливает появление мишеней. Раньше это
            // проверял менеджер мишеней через LevelManager.Instance, из-за чего
            // мишени зависели от оружия и менеджера уровня. Теперь состояние
            // передаёт владелец обоих.
            targets.SpawningPaused = weapon.IsReloading;
            _scopeZoom.Tick(playerCamera, weapon.IsAiming && weapon.HasScope, deltaTime);

            if (
                AttemptRules.IsFinished(TimeRemaining, targets.IsComplete, weapon.IsOutOfAmmo, targets.AliveCount)
            )
                FinishAttempt();

            PushSnapshotThrottled(deltaTime);
        }

        private void OnDisable() {
            Unsubscribe();
            InputService.SetMode(InputMode.Menu);
        }

        private void OnDestroy() {
            if (Instance == this)
                Instance = null;
        }

        // Запуск
        private void BeginAttempt() {
            Level = _game.SelectedLevel;

            if (Level == null) {
                Debug.LogError("[LevelManager] Не выбран уровень. Возврат в главное меню.");
                _game.GoToMainMenu();
                return;
            }

            _upgrades = UpgradeManager.ComputeModifiers(_game.Database);
            Score = new ScoreManager(Level, _game.SelectedWeapon, _upgrades);

            ConfigureWeapon();
            ConfigureBonuses();
            StartTargets();

            TimeRemaining = Level.duration + _upgrades.LevelTimeBonus;
            Elapsed = 0f;
            State = LevelState.Running;
            _snapshotTimer = 0f;

            viewModel?.Show(_game.SelectedWeapon);
            LockCursor();
            InputService.SetMode(InputMode.Gameplay);
            AudioManager.Instance?.PlayMusic("GameTheme", 0.6f);

            PushSnapshot();
        }

        private void ConfigureWeapon() {
            weapon.SetCamera(playerCamera);
            weapon.Configure(_game.SelectedWeapon, _upgrades, Level.shotLimit);

            weapon.ShotFired -= OnShotFired;
            weapon.ShotFired += OnShotFired;

            weapon.TargetHit -= OnTargetHit;
            weapon.TargetHit += OnTargetHit;

            weapon.Missed -= OnMissed;
            weapon.Missed += OnMissed;

            weapon.RecoilRequested -= OnRecoilRequested;
            weapon.RecoilRequested += OnRecoilRequested;

            weapon.ReloadStarted -= OnReloadStarted;
            weapon.ReloadStarted += OnReloadStarted;

            weapon.ReloadFinished -= OnReloadFinished;
            weapon.ReloadFinished += OnReloadFinished;
        }

        private void ConfigureBonuses() {
            bonuses.ExtraTimeRequested -= AddBonusTime;
            bonuses.ExtraTimeRequested += AddBonusTime;

            bonuses.Begin(Level, _game.Database, _upgrades);
        }

        private void StartTargets() {
            targets.TargetSpawned -= OnTargetSpawned;
            targets.TargetSpawned += OnTargetSpawned;

            targets.TargetExpired -= OnTargetExpired;
            targets.TargetExpired += OnTargetExpired;

            targets.Begin(Level, _upgrades, player != null ? player.transform : null);
        }

        /// <summary>Передаёт модификаторы бонусов подсистемам, которые их используют.</summary>
        private void SyncBonuses() {
            Score.BonusScoreMultiplier = bonuses.ScoreMultiplier;
            Score.ComboBonus = bonuses.ComboBonus;
            targets.MotionTimeScale = bonuses.TargetSpeedMultiplier;
        }

        private void AddBonusTime(float seconds) {
            TimeRemaining += seconds;
        }

        // Завершение
        private void FinishAttempt() {
            if (State == LevelState.Finished)
                return;

            State = LevelState.Finished;
            InputService.SetMode(InputMode.Menu);

            Score.ApplyCompletionBonuses(TimeRemaining);
            LevelResult result = Score.BuildResult(Elapsed, TimeRemaining);
            Result = result;
            _game.SubmitResult(result);

            targets.Clear();

            LockCursor();
            AudioManager.Instance?.PlaySfx(result.passed ? Sfx.LevelComplete : Sfx.LevelFailed);

            Finished?.Invoke(result);
            _game.ShowResults();
        }

        private void LockCursor() {
            CursorService.SetLocked(true);
        }

        /// <summary>
        ///     Отправляет снимок не чаще <see cref="SnapshotInterval" />.
        ///     Полоски и числа не нужно обновлять каждый кадр, а именно HUD
        ///     делал больше всего строковых аллокаций за секунду.
        /// </summary>
        private void PushSnapshotThrottled(float deltaTime) {
            _snapshotTimer -= deltaTime;

            if (_snapshotTimer > 0f)
                return;

            _snapshotTimer = SnapshotInterval;
            PushSnapshot();
        }

        private void PushSnapshot() {
            Updated?.Invoke(new HudSnapshot(
                Level,
                Score.Score,
                TimeRemaining,
                Score.Hits,
                Score.Misses,
                Score.Shots,
                Score.Accuracy,
                Score.Combo.Current,
                Score.Combo.Multiplier,
                _game?.SelectedWeapon,
                weapon.MagazineSize,
                weapon.AmmoInMagazine,
                weapon.ShotsRemaining,
                weapon.HasUnlimitedShots,
                weapon.IsReloading,
                weapon.ReloadProgress,
                weapon.IsAiming && weapon.HasScope,
                bonuses.GetActiveBonuses()));
        }

        // Реакции на события оружия
        private void OnShotFired() {
            viewModel?.PlayShot();

            // Каждый выстрел считается: точность — это попадания делённые на выстрелы,
            // и без этого счётчика любой уровень завершался бы нулём звёзд.
            Score.RegisterShot();

            AudioManager.Instance?.PlayShot(_game.SelectedWeapon);
        }

        private void OnTargetHit(Target target, Vector3 point, float centerOffset) {
            int previousMultiplier = Mathf.RoundToInt(Score.Combo.Multiplier * 100f);
            Score.RegisterHit(centerOffset);

            int currentMultiplier = Mathf.RoundToInt(Score.Combo.Multiplier * 100f);
            bool newComboStep = currentMultiplier > previousMultiplier;

            AudioManager.Instance?.PlaySfx(newComboStep ? Sfx.Combo : Sfx.Hit, 1f, 0.08f);

            effects?.ShowHit(point, newComboStep);
            effects?.ShowScore(point, Score.LastHitPoints, newComboStep);
        }

        private void OnMissed(Vector3 point) {
            Score.RegisterMiss();
            AudioManager.Instance?.PlaySfx(Sfx.Miss, 0.7f, 0.1f);
            effects?.ShowMiss(point);
        }

        private void OnRecoilRequested(float degrees) {
            player?.AddRecoil(degrees);
        }

        private void OnReloadStarted() {
            viewModel?.PlayReload();
            AudioManager.Instance?.PlaySfx(Sfx.Reload, 0.8f);
        }

        private void OnReloadFinished() {
            viewModel?.StopReload();
        }

        // Реакции на события мишеней
        private void OnTargetSpawned(Target target) {
            AudioManager.Instance?.PlaySfx(Sfx.TargetSpawn, 0.45f);
        }

        private void OnTargetExpired(Target target) {
            Score.RegisterMiss();
        }

        private void Unsubscribe() {
            if (weapon != null) {
                weapon.ShotFired -= OnShotFired;
                weapon.TargetHit -= OnTargetHit;
                weapon.Missed -= OnMissed;
                weapon.RecoilRequested -= OnRecoilRequested;
                weapon.ReloadStarted -= OnReloadStarted;
                weapon.ReloadFinished -= OnReloadFinished;
            }

            if (targets != null) {
                targets.TargetSpawned -= OnTargetSpawned;
                targets.TargetExpired -= OnTargetExpired;
            }

            if (bonuses != null)
                bonuses.ExtraTimeRequested -= AddBonusTime;
        }
    }
}
