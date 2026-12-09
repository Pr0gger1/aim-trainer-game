using System;
using AimTrainer.Data;
using AimTrainer.Foundation;
using AimTrainer.Gameplay.Audio;
using AimTrainer.Gameplay.Scoring;
using AimTrainer.Progress;
using AimTrainer.Scoring;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AimTrainer.Core {
    /// <summary>
    ///     Управление основным состоянием игры.
    ///     Имеет глобальный жизненный цикл, хранит базу данных, выбранные уровень и оружие
    ///     и последний результат попытки.
    ///
    ///     О слое интерфейса не знает: затемнение и загрузку сцены выполняет
    ///     <see cref="SceneFlow" />, в который <c>UiManager</c> регистрируется сам.
    ///     Иначе ядро ссылалось бы на интерфейс, и игровую логику нельзя было
    ///     проверить без экранов.
    /// </summary>
    public sealed class GameManager : MonoBehaviour {
        private const string DatabaseResourcePath = "Config/GameDatabase";

        public static GameManager Instance { get; private set; }

        public GameDatabase Database { get; private set; }

        public LevelEntity SelectedLevel { get; private set; }
        public WeaponEntity SelectedWeapon { get; private set; }
        public LevelResult LastResult { get; private set; }

        public int Credits => ProgressManager.Credits;

        private void Awake() {
            if (Instance != null && Instance != this) {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            Database = LoadDatabase();
            RestoreSelectionFromProgress();

            if (!AudioManager.Exists) {
                GameObject audioHost = new GameObject(nameof(AudioManager));
                audioHost.AddComponent<AudioManager>();
            }

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy() {
            SceneManager.sceneLoaded -= OnSceneLoaded;

            if (Instance == this)
                Instance = null;
        }

        /// <summary>Создаёт менеджер, если его ещё нет. Вызывается экранами при старте.</summary>
        public static GameManager Ensure() {
            if (Instance != null)
                return Instance;

            GameObject host = new GameObject(nameof(GameManager));
            return host.AddComponent<GameManager>();
        }

        /// <summary>Событие завершения уровня: результат уже записан в прогресс.</summary>
        public event Action<LevelResult> LevelCompleted;

        private static GameDatabase LoadDatabase() {
            GameDatabase database = Resources.Load<GameDatabase>(DatabaseResourcePath);

            if (database == null) {
                Debug.LogError(
                    $"[GameManager] База данных не найдена по пути '{DatabaseResourcePath}'. " +
                    "Сгенерируйте контент через Tools > Aim Trainer > Rebuild Content.");
            }

            return database;
        }

        /// <summary>
        ///     Восстанавливает оружие и уровень из сохранения.
        /// </summary>
        public void RestoreSelectionFromProgress() {
            if (Database == null)
                return;

            SelectedWeapon = Database.FindWeapon(ProgressManager.SelectedWeaponId);
            if (SelectedWeapon == null)
                SelectedWeapon = FirstWeapon();

            int levelNumber = Mathf.Max(1, ProgressQuery.FirstLockedLevelNumber(Database) - 1);
            SelectedLevel = Database.FindLevel(levelNumber) ?? Database.FindLevel(1);
        }

        private WeaponEntity FirstWeapon() {
            if (Database.weapons == null || Database.weapons.Length == 0)
                return null;

            return Array.Find(Database.weapons, weapon => weapon != null);
        }

        public void SelectWeapon(WeaponEntity weapon) {
            if (weapon == null || weapon == SelectedWeapon)
                return;

            SelectedWeapon = weapon;
            ProgressManager.SelectWeapon(weapon.id);
        }

        public void SelectLevel(LevelEntity level) {
            if (level == null)
                return;

            SelectedLevel = level;

            // Итог прошлой попытки к новому уровню отношения не имеет.
            ClearResult();
        }

        /// <summary>
        ///     Проверяет, доступно ли оружие: первое открыто всегда,
        ///     остальные — при накопленной сумме очков.
        /// </summary>
        public bool IsWeaponUnlocked(WeaponEntity weapon) {
            if (weapon == null || Database == null)
                return false;

            WeaponEntity first = FirstWeapon();
            if (weapon == first || weapon.order <= 0)
                return true;

            return ProgressQuery.TotalScore(Database) >= weapon.unlockScore;
        }

        /// <summary>
        ///     Записывает результат попытки и начисляет награду.
        ///     Политика наград задаётся базой данных, поэтому не дублируется здесь.
        /// </summary>
        public LevelResult SubmitResult(LevelResult result) {
            if (result == null)
                return null;

            LastResult = result;
            result.creditsAwarded = CalculateReward(result);

            if (Database) {
                LevelOutcome outcome = ProgressManager.RecordResult(
                    result.levelNumber,
                    result.score,
                    result.stars,
                    result.accuracy,
                    result.elapsedSeconds,
                    result.bestCombo);

                ProgressManager.AddCredits(
                    result.creditsAwarded + outcome.StarsGained * Database.creditsPerStar
                );
            }
            else {
                ProgressManager.RecordResult(result.levelNumber, result.score, result.stars,
                    result.accuracy, result.elapsedSeconds, result.bestCombo);
            }

            LevelCompleted?.Invoke(result);
            return result;
        }

        private int CalculateReward(LevelResult result) {
            if (Database == null || !result.passed)
                return 0;

            return Mathf.RoundToInt(result.score * 0.02f) + Database.creditsForRecord;
        }

        /// <summary>
        ///     Затирает итог прошлой попытки. Экран результатов не должен
        ///     показывать устаревший итог, если новая попытка ещё не завершилась.
        /// </summary>
        public void ClearResult() {
            LastResult = null;
        }

        public void LoadScene(string sceneName) {
            SceneFlow.Load(sceneName);
        }

        /// <summary>Проявляет интерфейс загруженной сцены и сбрасывает прогресс на диск.</summary>
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
            // Переход между сценами — безопасная точка: попытка завершена,
            // настройки изменены, а игра может быть закрыта в любой момент.
            ProgressManager.FlushIfDirty();
            SceneFlow.NotifySceneLoaded();
        }

        public void GoToMainMenu() {
            LoadScene(GameScene.MainMenu);
        }

        public void GoToLevelMap() {
            LoadScene(GameScene.LevelMap);
        }

        public void GoToArsenal() {
            LoadScene(GameScene.Arsenal);
        }

        public void GoToUpgrades() {
            LoadScene(GameScene.Upgrades);
        }

        public void GoToSettings() {
            LoadScene(GameScene.Settings);
        }

        public void StartSelectedLevel() {
            LoadScene(GameScene.Game);
        }

        public void GoToNextLevel() {
            LevelEntity next = SelectedLevel && Database 
                ? Database.FindLevel(SelectedLevel.number + 1) 
                : null;

            if (!(next && ProgressManager.IsUnlocked(next.number))) {
                return;
            }
            
            SelectLevel(next);
            LoadScene(GameScene.Game);
        }

        /// <summary>Показывает экран итогов последней попытки.</summary>
        public void ShowResults() {
            LoadScene(GameScene.Results);
        }

        /// <summary>Перезапускает текущий уровень с начала попытки.</summary>
        public void ReloadLevel() {
            LoadScene(GameScene.Game);
        }

        public void QuitApplication() {
            ProgressManager.Save();
            Application.Quit();
        }
    }
}