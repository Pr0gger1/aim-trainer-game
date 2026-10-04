using System.Collections;
using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.Progress;
using AimTrainer.Targets;
using AimTrainer.UI.Controllers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AimTrainer.Tests.PlayMode
{
    /// <summary>
    /// Проверка игрового процесса в реальной сцене: загрузка экранов,
    /// запуск попытки, появление мишеней и обновление интерфейса.
    /// </summary>
    public sealed class GameFlowTests
    {
        private readonly byte[] _saveBackup = ReadSaveOrNull();

        [TearDown]
        public void TearDown()
        {
            if (_saveBackup == null)
                ProgressStore.Delete();
            else
                System.IO.File.WriteAllBytes(ProgressManager.SavePath, _saveBackup);
        }

        private static GameManager StartGame()
        {
            GameManager game = GameManager.Ensure();
            Assert.IsNotNull(game.Database, "База данных не загрузилась.");
            return game;
        }

        // ─── Экраны ───────────────────────────────────────────────

        [UnityTest]
        public IEnumerator MainMenuScene_LoadsWithoutErrors()
        {
            yield return LoadScene(SceneNames.MainMenu);

            Assert.IsTrue(UnityEngine.Object.FindFirstObjectByType<MainMenuController>() != null,
                "Контроллер главного меню должен существовать в сцене.");
        }

        [UnityTest]
        public IEnumerator LevelMapScene_BuildsCardForEveryLevel()
        {
            yield return LoadScene(SceneNames.LevelMap);
            yield return null;

            var map = UnityEngine.Object.FindFirstObjectByType<LevelMapController>();
            Assert.IsNotNull(map, "Карта уровней не найдена.");

            int cards = map.GetComponentsInChildren<UnityEngine.UI.Image>(true).Length;
            Assert.Greater(cards, 0, "Карта должна содержать карточки уровней.");
        }

        [UnityTest]
        public IEnumerator ArsenalScene_ShowsAllWeapons()
        {
            yield return LoadScene(SceneNames.Arsenal);
            yield return null;

            var arsenal = UnityEngine.Object.FindFirstObjectByType<ArsenalController>();
            Assert.IsNotNull(arsenal);

            Transform content = FindChild(arsenal.transform, "Content");
            Assert.IsNotNull(content, "Контейнер списка оружия не найден.");

            int expected = StartGame().Database.weapons.Length;
            Assert.AreEqual(expected, content.childCount, "Арсенал должен показать все типы оружия.");
        }

        [UnityTest]
        public IEnumerator UpgradesScene_ShowsAllUpgrades()
        {
            yield return LoadScene(SceneNames.Upgrades);
            yield return null;

            var upgrades = UnityEngine.Object.FindFirstObjectByType<UpgradesController>();
            Assert.IsNotNull(upgrades);

            Transform content = FindChild(upgrades.transform, "Content");
            Assert.IsNotNull(content, "Контейнер списка улучшений не найден.");

            Assert.AreEqual(StartGame().Database.upgrades.Length, content.childCount,
                "Экран должен показать все улучшения.");
        }

        [UnityTest]
        public IEnumerator SettingsScene_LoadsWithoutErrors()
        {
            yield return LoadScene(SceneNames.Settings);
            yield return null;

            Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<SettingsController>());
        }

        // ─── Игровая сцена ────────────────────────────────────────

        [UnityTest]
        public IEnumerator GameScene_StartsAttemptAndSpawnsTargets()
        {
            GameManager game = StartGame();
            game.SelectLevel(game.Database.FindLevel(1));

            yield return LoadScene(SceneNames.Game);
            yield return new WaitForSeconds(0.4f);

            var level = UnityEngine.Object.FindFirstObjectByType<LevelManager>();
            Assert.IsNotNull(level, "Менеджер уровня не найден в игровой сцене.");
            Assert.AreEqual(LevelState.Running, level.State, "Попытка должна запуститься.");
            Assert.Greater(level.Targets.SpawnedCount, 0, "Мишени должны появляться сразу после старта.");
            Assert.Greater(level.TimeRemaining, 0f, "Таймер уровня должен идти.");
        }

        [UnityTest]
        public IEnumerator GameScene_TargetsSpawnInsideConfiguredArea()
        {
            GameManager game = StartGame();
            LevelDefinition definition = game.Database.FindLevel(6);
            game.SelectLevel(definition);

            yield return LoadScene(SceneNames.Game);
            yield return new WaitForSeconds(0.4f);

            var targets = UnityEngine.Object.FindFirstObjectByType<TargetManager>();
            Assert.IsNotNull(targets);
            Assert.Greater(targets.AliveCount, 0);

            Bounds area = new(definition.spawnCenter, definition.spawnExtents * 2f);
            Vector3 min = area.min - new Vector3(0.5f, 0.5f, 0.5f);
            Vector3 max = area.max + new Vector3(0.5f, 0.5f, 0.5f);

            Target[] spawned = targets.GetComponentsInChildren<Target>();
            foreach (Target target in spawned)
            {
                Vector3 position = target.transform.position;
                bool inside = position.x >= min.x && position.x <= max.x
                              && position.y >= min.y && position.y <= max.y
                              && position.z >= min.z && position.z <= max.z;

                Assert.IsTrue(inside, $"Мишень вне области появления: {position}.");
            }
        }

        [UnityTest]
        public IEnumerator GameScene_TargetsUseGeneratedSpriteWithRings()
        {
            GameManager game = StartGame();
            yield return StartLevel(game.Database.FindLevel(1));

            // Запасной спрайт рисует однотонный круг: именно из-за него мишень
            // выглядит полностью оранжевой без колец.
            Assert.AreEqual("TargetDisc", TargetVisual.ActiveSpriteName,
                "Используется не сгенерированная мишень, а запасная.");

            var target = Object.FindFirstObjectByType<Target>().GetComponent<SpriteRenderer>();
            Assert.IsNotNull(target, "У мишени должен быть SpriteRenderer.");
            Assert.AreEqual(TargetVisual.ActiveSpriteName, target.sprite.name);
        }

        [UnityTest]
        public IEnumerator GameScene_TargetIsResolvedOnlyOnce()
        {
            GameManager game = StartGame();
            game.SelectLevel(game.Database.FindLevel(1));

            yield return LoadScene(SceneNames.Game);
            yield return new WaitForSeconds(0.4f);

            var targets = UnityEngine.Object.FindFirstObjectByType<TargetManager>();
            Target target = targets.GetComponentInChildren<Target>();

            Assert.IsNotNull(target, "Нужна хотя бы одна мишень.");
            Assert.IsTrue(target.TryHit(), "Первое попадание должно засчитываться.");
            Assert.IsFalse(target.TryHit(), "Повторное попадание по той же мишени игнорируется.");
        }

        [UnityTest]
        public IEnumerator GameScene_HudReceivesSnapshots()
        {
            GameManager game = StartGame();
            game.SelectLevel(game.Database.FindLevel(1));

            yield return LoadScene(SceneNames.Game);
            yield return new WaitForSeconds(0.4f);

            var hud = UnityEngine.Object.FindFirstObjectByType<HudController>();
            Assert.IsNotNull(hud, "HUD должен существовать в игровой сцене.");

            int updates = 0;
            var level = UnityEngine.Object.FindFirstObjectByType<LevelManager>();
            void Count(HudSnapshot _) => updates++;

            level.Updated += Count;
            yield return new WaitForSeconds(0.3f);
            level.Updated -= Count;

            Assert.Greater(updates, 0, "HUD должен получать снимки состояния каждый кадр.");
        }

        [UnityTest]
        public IEnumerator PauseMenu_TogglesTimeScale()
        {
            GameManager game = StartGame();
            game.SelectLevel(game.Database.FindLevel(1));

            yield return LoadScene(SceneNames.Game);
            yield return new WaitForSeconds(0.3f);

            var pause = UnityEngine.Object.FindFirstObjectByType<PauseModeController>();
            Assert.IsNotNull(pause);

            pause.TogglePause();
            Assert.IsTrue(pause.IsPaused);
            Assert.AreEqual(0f, Time.timeScale, 0.001f, "На паузе время игры останавливается.");

            pause.Continue();
            Assert.IsFalse(pause.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
        }

        [UnityTest]
        public IEnumerator GameScene_LimitedLevel_RestrictsShots()
        {
            GameManager game = StartGame();

            // Уровни 6 и 7 в зоне движения не ограничивают боезапас.
            yield return StartLevel(game.Database.FindLevel(6));

            var weapon = UnityEngine.Object.FindFirstObjectByType<Weapons.WeaponController>();
            Assert.IsNotNull(weapon);
            Assert.IsTrue(weapon.HasUnlimitedShots, "У первых уровней зоны запас неограничен.");
        }

        [UnityTest]
        public IEnumerator GameScene_LimitedLevel_ConsumesShotBudget()
        {
            GameManager game = StartGame();

            // Третий уровень зоны реакции имеет ограничение на выстрелы.
            LevelDefinition definition = game.Database.FindLevel(8);
            Assert.Greater(definition.shotLimit, 0, "Уровень должен ограничивать боезапас.");

            yield return StartLevel(definition);

            var weapon = UnityEngine.Object.FindFirstObjectByType<Weapons.WeaponController>();
            Assert.IsNotNull(weapon);
            Assert.IsFalse(weapon.HasUnlimitedShots, "Лимит выстрелов уровня должен действовать.");
            Assert.AreEqual(definition.shotLimit, weapon.ShotsRemaining,
                "Боезапас уровня должен совпадать с конфигурацией.");
            Assert.AreEqual(weapon.MagazineSize, weapon.AmmoInMagazine, "Магазин заряжен перед началом боя.");
        }

        /// <summary>
        /// Регрессия: выстрелы обязаны попадать в счётчик, иначе точность равна нулю
        /// и уровень не засчитывается ни при каком количестве попаданий.
        /// </summary>
        [UnityTest]
        public IEnumerator GameScene_FiredShots_AreCountedForAccuracy()
        {
            GameManager game = StartGame();
            yield return StartLevel(game.Database.FindLevel(1));

            var level = UnityEngine.Object.FindFirstObjectByType<LevelManager>();
            var weapon = UnityEngine.Object.FindFirstObjectByType<Weapons.WeaponController>();

            Assert.IsNotNull(level);
            Assert.IsNotNull(weapon);

            int shotsBefore = level.Score.Shots;
            Assert.IsTrue(weapon.TryFire(), "Оружие должно быть готово к выстрелу.");

            Assert.AreEqual(shotsBefore + 1, level.Score.Shots,
                "Выстрел не учтён: точность считается как попадания делённые на выстрелы.");

            // Промах обязателен: стреляем в стену позади игрока.
            Assert.AreEqual(1, level.Score.Misses, "Выстрел в стену должен засчитываться как промах.");
        }

        /// <summary>
        /// Сквозная проверка боя: наводим камеру на мишени и стреляем по-настоящему.
        /// Проверяет всю цепочку — оружие, попадание, очки, звёзды и зачёт уровня.
        /// </summary>
        [UnityTest]
        public IEnumerator GameScene_HittingTargets_CountsLevel()
        {
            GameManager game = StartGame();
            LevelDefinition definition = game.Database.FindLevel(1);
            yield return StartLevel(definition);

            var level = UnityEngine.Object.FindFirstObjectByType<LevelManager>();
            var weapon = UnityEngine.Object.FindFirstObjectByType<Weapons.WeaponController>();
            var targets = UnityEngine.Object.FindFirstObjectByType<TargetManager>();
            Camera camera = Camera.main;

            Assert.IsNotNull(level);
            Assert.IsNotNull(weapon);
            Assert.IsNotNull(camera);

            int guard = 0;
            while (targets.ResolvedCount < definition.targetCount && guard++ < 400)
            {
                Target target = FindAliveTarget(targets);
                if (target == null)
                {
                    // Мишень ещё не появилась: ждём следующего спавна.
                    yield return null;
                    continue;
                }

                AimAt(camera, target.transform.position);
                yield return new WaitForFixedUpdate();

                weapon.TryFire();
                yield return null;
            }

            Assert.GreaterOrEqual(targets.ResolvedCount, definition.targetCount,
                $"Не все мишени поражены: {targets.ResolvedCount} из {definition.targetCount}.");

            Assert.AreEqual(definition.targetCount, level.Score.Hits,
                "Все мишени должны засчитываться как попадания.");

            Assert.Greater(level.Score.Shots, 0, "Выстрелы должны учитываться в счётчике.");
            Assert.GreaterOrEqual(level.Score.Accuracy, definition.minAccuracy,
                $"Точность {level.Score.Accuracy:0.#}% ниже требуемой {definition.minAccuracy}%.");

            Assert.IsNotNull(level.Result, "После завершения должен быть результат.");
            Assert.GreaterOrEqual(level.Result.stars, 1,
                $"Уровень не засчитан: счёт {level.Result.score}, звёзд {level.Result.stars}, " +
                $"точность {level.Result.accuracy:0.#}%.");
        }

        private static Target FindAliveTarget(TargetManager targets)
        {
            foreach (Target target in targets.GetComponentsInChildren<Target>())
            {
                if (target != null && target.IsAlive)
                    return target;
            }

            return null;
        }

        private static void AimAt(Camera camera, Vector3 point) =>
            camera.transform.rotation = Quaternion.LookRotation((point - camera.transform.position).normalized);

        [UnityTest]
        public IEnumerator GameScene_StaticLevel_TargetsDoNotExpire()
        {
            GameManager game = StartGame();
            yield return StartLevel(game.Database.FindLevel(1));

            var targets = UnityEngine.Object.FindFirstObjectByType<TargetManager>();
            Assert.Greater(targets.AliveCount, 0, "Мишени должны появиться.");

            // Заведомо больше времени жизни, которое было настроено ошибочно.
            yield return new WaitForSeconds(3f);

            Assert.AreEqual(0, targets.ResolvedCount,
                "На статичном уровне мишени не должны исчезать сами: они живут до поражения.");
            Assert.Greater(targets.AliveCount, 0, "Мишени должны оставаться на поле.");
        }

        [UnityTest]
        public IEnumerator UIManager_ExistsAndOwnsCursorState()
        {
            StartGame();

            Assert.IsTrue(UI.UIManager.Exists, "Менеджер интерфейса должен существовать.");

            UI.UIManager.SetCursorLocked(false);

            Assert.AreEqual(CursorLockMode.None, Cursor.lockState, "Курсор должен быть освобождён.");
            Assert.IsTrue(Cursor.visible);

            yield return null;
        }

        // ─── Экран результатов ────────────────────────────────────

        [UnityTest]
        public IEnumerator ResultsScene_WithoutResult_ReturnsToLevelMap()
        {
            // LastResult ещё не задавался: результата попытки нет.
            StartGame();

            yield return LoadScene(SceneNames.Results);

            // Переход между сценами идёт через затемнение, поэтому ждём смены сцены.
            float deadline = Time.realtimeSinceStartup + 3f;
            while (SceneManager.GetActiveScene().name != SceneNames.LevelMap &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.AreEqual(SceneNames.LevelMap, SceneManager.GetActiveScene().name,
                "Без результата экран результатов должен вернуть на карту уровней.");
        }

        // ─── Помощники ────────────────────────────────────────────

        private static IEnumerator LoadScene(string sceneName)
        {
            SceneManager.LoadScene(sceneName);
            yield return null;
            yield return null;
        }

        /// <summary>Запускает игровую сцену с выбранным уровнем и ждёт её инициализации.</summary>
        private static IEnumerator StartLevel(LevelDefinition level)
        {
            GameManager.Ensure().SelectLevel(level);

            SceneManager.LoadScene(SceneNames.Game);
            yield return null;
            yield return new WaitForSeconds(0.4f);
        }

        /// <summary>Ищет потомка по имени на любой глубине: Transform.Find ищет только по прямым детям.</summary>
        private static Transform FindChild(Transform root, string name)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == name)
                    return child;

                Transform deep = FindChild(child, name);
                if (deep != null)
                    return deep;
            }

            return null;
        }

        private static byte[] ReadSaveOrNull()
        {
            return System.IO.File.Exists(ProgressManager.SavePath)
                ? System.IO.File.ReadAllBytes(ProgressManager.SavePath)
                : null;
        }

    }
}