using System;
using AimTrainer.Audio;
using AimTrainer.Bonuses;
using AimTrainer.Data;
using AimTrainer.Effects;
using AimTrainer.Player;
using AimTrainer.Scoring;
using AimTrainer.Targets;
using AimTrainer.UI;
using AimTrainer.Upgrades;
using AimTrainer.Weapons;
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
        private UpgradeModifiers _upgrades;

        public LevelState State { get; private set; } = LevelState.Idle;
        public LevelEntity Level { get; private set; }

        public ScoreManager Score { get; private set; }

        public WeaponController Weapon => weapon;
        public BonusManager Bonuses => bonuses;
        public TargetManager Targets => targets;
        public float TimeRemaining { get; private set; }

        public static LevelManager Instance => FindAnyObjectByType<LevelManager>();
        
        public float Elapsed { get; private set; }

        /// <summary>Итог текущей попытки. Не null после завершения уровня.</summary>
        public LevelResult Result { get; private set; }

        public event Action<LevelResult> Finished;
        public event Action<HudSnapshot> Updated;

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

            _scopeZoom.Tick(playerCamera, weapon.IsAiming && weapon.HasScope, deltaTime);

            if (ShouldFinishAttempt())
                FinishAttempt();

            PushSnapshot();
        }

        private void OnDisable() {
            Unsubscribe();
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

            viewModel?.Show(_game.SelectedWeapon);
            LockCursor();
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

        private bool ShouldFinishAttempt() {
            if (TimeRemaining <= 0f)
                return true;

            if (targets.IsComplete)
                return true;

            // Патроны кончились и на поле не осталось активных мишеней.
            return weapon.IsOutOfAmmo && targets.AliveCount == 0;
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

        /// <summary>Прерывает попытку по команде игрока и показывает результат.</summary>
        public void AbandonAttempt() {
            if (State == LevelState.Running)
                FinishAttempt();
        }

        private void LockCursor() {
            if (player)
                player.LockCursor();
            else
                UiManager.SetCursorLocked(true);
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