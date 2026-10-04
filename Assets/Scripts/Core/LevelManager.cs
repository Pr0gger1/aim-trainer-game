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

namespace AimTrainer.Core
{
    public enum LevelState
    {
        Idle,
        Running,
        Finished
    }

    /// <summary>
    /// Загрузка, запуск и завершение уровня (раздел 16 ТЗ).
    /// Связывает между собой оружие, мишени, бонусы и подсчёт очков,
    /// но не содержит их внутренней логики.
    /// </summary>
    public sealed class LevelManager : MonoBehaviour
    {
        [Header("Подсистемы")]
        [SerializeField] private TargetManager targets;
        [SerializeField] private WeaponController weapon;
        [SerializeField] private BonusManager bonuses;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private EffectsDirector effects;
        [FormerlySerializedAs("viewmodel")] [SerializeField] private WeaponViewModel viewModel;

        private GameManager _game;
        private ScoreManager _score;
        private LevelDefinition _level;
        private UpgradeModifiers _upgrades;

        private float _timeRemaining;
        private float _elapsed;
        private LevelResult _result;

        public event Action<LevelResult> Finished;
        public event Action<HudSnapshot> Updated;

        public LevelState State { get; private set; } = LevelState.Idle;
        public LevelDefinition Level => _level;
        public ScoreManager Score => _score;
        public WeaponController Weapon => weapon;
        public BonusManager Bonuses => bonuses;
        public TargetManager Targets => targets;
        public float TimeRemaining => _timeRemaining;
        public float Elapsed => _elapsed;

        /// <summary>Итог текущей попытки. Не null после завершения уровня.</summary>
        public LevelResult Result => _result;

        private void Start()
        {
            _game = GameManager.Ensure();
            BeginAttempt();
        }

        private void OnDisable() => Unsubscribe();

        // ─── Запуск ─────────────────────────────────────────────

        private void BeginAttempt()
        {
            _level = _game.SelectedLevel;

            if (_level == null)
            {
                Debug.LogError("[LevelManager] Не выбран уровень. Возврат в главное меню.");
                _game.GoToMainMenu();
                return;
            }

            _upgrades = UpgradeManager.ComputeModifiers(_game.Database);
            _score = new ScoreManager(_level, _game.SelectedWeapon, _upgrades);

            ConfigureWeapon();
            ConfigureBonuses();
            StartTargets();

            _timeRemaining = _level.duration + _upgrades.LevelTimeBonus;
            _elapsed = 0f;
            State = LevelState.Running;

            viewModel?.Show(_game.SelectedWeapon);
            LockCursor();
            AudioManager.Instance?.PlayMusic("GameTheme", 0.6f);

            PushSnapshot();
        }

        private void ConfigureWeapon()
        {
            weapon.SetCamera(playerCamera);
            weapon.Configure(_game.SelectedWeapon, _upgrades, _level.shotLimit);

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

        private void ConfigureBonuses()
        {
            bonuses.ExtraTimeRequested -= AddBonusTime;
            bonuses.ExtraTimeRequested += AddBonusTime;

            bonuses.Begin(_level, _game.Database, _upgrades);
        }

        private void StartTargets()
        {
            targets.TargetSpawned -= OnTargetSpawned;
            targets.TargetSpawned += OnTargetSpawned;

            targets.TargetExpired -= OnTargetExpired;
            targets.TargetExpired += OnTargetExpired;

            targets.Begin(_level, _upgrades, player != null ? player.transform : null);
        }

        // ─── Игровой цикл ───────────────────────────────────────

        private void Update()
        {
            if (State != LevelState.Running)
                return;

            float deltaTime = Time.deltaTime;
            _timeRemaining -= deltaTime;
            _elapsed += deltaTime;

            bonuses.Tick(_elapsed, deltaTime);
            SyncBonuses();

            if (ShouldFinishAttempt())
                FinishAttempt();

            PushSnapshot();
        }

        private bool ShouldFinishAttempt()
        {
            if (_timeRemaining <= 0f)
                return true;

            if (targets.IsComplete)
                return true;

            // Патроны кончились и на поле не осталось активных мишеней.
            return weapon.IsOutOfAmmo && targets.AliveCount == 0;
        }

        /// <summary>Передаёт модификаторы бонусов подсистемам, которые их используют.</summary>
        private void SyncBonuses()
        {
            _score.BonusScoreMultiplier = bonuses.ScoreMultiplier;
            _score.ComboBonus = bonuses.ComboBonus;
            targets.MotionTimeScale = bonuses.TargetSpeedMultiplier;
        }

        private void AddBonusTime(float seconds)
        {
            _timeRemaining += seconds;
        }

        // ─── Завершение ─────────────────────────────────────────

        private void FinishAttempt()
        {
            if (State == LevelState.Finished)
                return;

            State = LevelState.Finished;

            _score.ApplyCompletionBonuses(_timeRemaining);
            LevelResult result = _score.BuildResult(_elapsed, _timeRemaining);
            _result = result;
            _game.SubmitResult(result);

            targets.Clear();

            LockCursor();
            AudioManager.Instance?.PlaySfx(result.passed ? Sfx.LevelComplete : Sfx.LevelFailed);

            Finished?.Invoke(result);
            _game.ShowResults();
        }

        /// <summary>Прерывает попытку по команде игрока и показывает результат.</summary>
        public void AbandonAttempt()
        {
            if (State == LevelState.Running)
                FinishAttempt();
        }

        private void LockCursor()
        {
            if (player != null)
                player.LockCursor();
            else
                UIManager.SetCursorLocked(true);
        }

        private void PushSnapshot()
        {
            Updated?.Invoke(new HudSnapshot(
                _level,
                _score.Score,
                _timeRemaining,
                _score.Hits,
                _score.Misses,
                _score.Shots,
                _score.Accuracy,
                _score.Combo.Current,
                _score.Combo.Multiplier,
                _game?.SelectedWeapon,
                weapon.MagazineSize,
                weapon.AmmoInMagazine,
                weapon.ShotsRemaining,
                weapon.HasUnlimitedShots,
                weapon.IsReloading,
                weapon.ReloadProgress,
                bonuses.GetActiveBonuses()));
        }

        // ─── Реакции на события оружия ──────────────────────────

        private void OnShotFired()
        {
            viewModel?.PlayShot();

            // Каждый выстрел считается: точность — это попадания делённые на выстрелы,
            // и без этого счётчика любой уровень завершался бы нулём звёзд.
            _score.RegisterShot();

            AudioManager.Instance?.PlayShot(_game.SelectedWeapon);
        }

        private void OnTargetHit(Target target, Vector3 point)
        {
            int previousMultiplier = Mathf.RoundToInt(_score.Combo.Multiplier * 100f);
            _score.RegisterHit();

            int currentMultiplier = Mathf.RoundToInt(_score.Combo.Multiplier * 100f);
            bool newComboStep = currentMultiplier > previousMultiplier;

            AudioManager.Instance?.PlaySfx(newComboStep ? Sfx.Combo : Sfx.Hit, 1f, 0.08f);

            effects?.ShowHit(point, newComboStep);
            effects?.ShowScore(point, _score.LastHitPoints, newComboStep);
        }

        private void OnMissed(Vector3 point)
        {
            _score.RegisterMiss();
            AudioManager.Instance?.PlaySfx(Sfx.Miss, 0.7f, 0.1f);
            effects?.ShowMiss(point);
        }

        private void OnRecoilRequested(float degrees) => player?.AddRecoil(degrees);

        private void OnReloadStarted()
        {
            viewModel?.PlayReload();
            AudioManager.Instance?.PlaySfx(Sfx.Reload, 0.8f);
        }

        private void OnReloadFinished() => viewModel?.StopReload();

        // ─── Реакции на события мишеней ─────────────────────────

        private void OnTargetSpawned(Target target) => AudioManager.Instance?.PlaySfx(Sfx.TargetSpawn, 0.45f);

        private void OnTargetExpired(Target target)
        {
            _score.RegisterMiss();
        }

        private void Unsubscribe()
        {
            if (weapon != null)
            {
                weapon.ShotFired -= OnShotFired;
                weapon.TargetHit -= OnTargetHit;
                weapon.Missed -= OnMissed;
                weapon.RecoilRequested -= OnRecoilRequested;
                weapon.ReloadStarted -= OnReloadStarted;
                weapon.ReloadFinished -= OnReloadFinished;
            }

            if (targets != null)
            {
                targets.TargetSpawned -= OnTargetSpawned;
                targets.TargetExpired -= OnTargetExpired;
            }

            if (bonuses != null)
                bonuses.ExtraTimeRequested -= AddBonusTime;
        }
    }
}