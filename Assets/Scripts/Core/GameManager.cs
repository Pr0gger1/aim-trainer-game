using System;
using AimTrainer.Audio;
using AimTrainer.Data;
using AimTrainer.Progress;
using AimTrainer.Scoring;
using AimTrainer.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AimTrainer.Core {
    /// <summary>
    ///     Управление основным состоянием игры.
    ///     Живёт между сценами, хранит базу данных, выбранные уровень и оружие
    ///     и последний результат попытки.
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

            if (!UiManager.Exists) {
                GameObject uiHost = new GameObject(nameof(UiManager));
                uiHost.AddComponent<UiManager>();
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

            int levelNumber = Mathf.Max(1, Database.FirstLockedLevelNumber() - 1);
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

            return Database.TotalScore >= weapon.unlockScore;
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
                    Database.FindLevel(result.levelNumber),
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
                ProgressManager.RecordResult(null, result.score, result.stars,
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
        ///     Забывает итог прошлой попытки. Экран результатов не должен
        ///     показывать устаревший итог, если новая попытка ещё не завершилась.
        /// </summary>
        public void ClearResult() {
            LastResult = null;
        }

        public void LoadScene(string sceneName) {
            if (string.IsNullOrEmpty(sceneName))
                return;

            if (!Application.CanStreamedLevelBeLoaded(sceneName)) {
                Debug.LogError($"[GameManager] Сцена '{sceneName}' отсутствует в настройках сборки.");
                return;
            }

            if (!UiManager.Exists) {
                SceneManager.LoadScene(sceneName);
                return;
            }

            UiManager.Instance.TransitionTo(() => SceneManager.LoadScene(sceneName));
        }

        /// <summary>Проявляет интерфейс загруженной сцены.</summary>
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
            if (UiManager.Exists)
                UiManager.Instance.StartFadeIn();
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

            if (!(next && ProgressManager.IsUnlocked(next))) {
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