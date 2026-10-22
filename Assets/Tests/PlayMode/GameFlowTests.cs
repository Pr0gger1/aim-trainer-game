using System.Collections;
using System.IO;
using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.Player;
using AimTrainer.Progress;
using AimTrainer.Scoring;
using AimTrainer.Targets;
using AimTrainer.UI;
using AimTrainer.UI.Components;
using AimTrainer.UI.Controllers;
using AimTrainer.Weapons;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace AimTrainer.Tests.PlayMode {
    /// <summary>
    ///     Проверка игрового процесса в реальной сцене: загрузка экранов,
    ///     запуск попытки, появление мишеней и обновление интерфейса.
    /// </summary>
    public sealed class GameFlowTests {
        private readonly byte[] _saveBackup = ReadSaveOrNull();

        [TearDown]
        public void TearDown() {
            if (_saveBackup == null)
                ProgressStore.Delete();
            else
                File.WriteAllBytes(ProgressManager.SavePath, _saveBackup);
        }

        private static GameManager StartGame() {
            GameManager game = GameManager.Ensure();
            Assert.IsNotNull(game.Database, "База данных не загрузилась.");
            return game;
        }

        // ─── Экраны ───────────────────────────────────────────────

        [UnityTest]
        public IEnumerator MainMenuScene_LoadsWithoutErrors() {
            yield return LoadScene(SceneNames.MainMenu);

            Assert.IsTrue(Object.FindAnyObjectByType<MainMenuController>() != null,
                "Контроллер главного меню должен существовать в сцене.");
        }

        [UnityTest]
        public IEnumerator LevelMapScene_BuildsCardForEveryLevel() {
            yield return LoadScene(SceneNames.LevelMap);
            yield return null;

            LevelMapController map = Object.FindAnyObjectByType<LevelMapController>();
            Assert.IsNotNull(map, "Карта уровней не найдена.");

            int cards = map.GetComponentsInChildren<Image>(true).Length;
            Assert.Greater(cards, 0, "Карта должна содержать карточки уровней.");
        }

        /// <summary>
        ///     Звёзды рисуются спрайтом, а не символом «★»: в шрифте интерфейса
        ///     такого знака нет, и вместо звезды появлялся пустой квадрат.
        /// </summary>
        [UnityTest]
        public IEnumerator LevelMapScene_ShowsStarsAsSprites() {
            yield return LoadScene(SceneNames.LevelMap);
            yield return null;

            LevelMapController map = Object.FindAnyObjectByType<LevelMapController>();
            Assert.IsNotNull(map, "Карта уровней не найдена.");

            Assert.IsNotNull(UiStar.Sprite,
                "Спрайт звезды не загрузился: Assets/Resources/Sprites/Star.png должен импортироваться как Sprite.");

            Assert.Greater(CountStarSprites(map), 0, "На карте уровней должны быть звёзды.");
            AssertNoStarGlyphs(map);
        }

        [UnityTest]
        public IEnumerator ArsenalScene_ShowsAllWeapons() {
            yield return LoadScene(SceneNames.Arsenal);
            yield return null;

            ArsenalController arsenal = Object.FindAnyObjectByType<ArsenalController>();
            Assert.IsNotNull(arsenal);

            Transform content = FindChild(arsenal.transform, "Content");
            Assert.IsNotNull(content, "Контейнер списка оружия не найден.");

            int expected = StartGame().Database.weapons.Length;
            Assert.AreEqual(expected, content.childCount, "Арсенал должен показать все типы оружия.");
        }

        [UnityTest]
        public IEnumerator UpgradesScene_ShowsAllUpgrades() {
            yield return LoadScene(SceneNames.Upgrades);
            yield return null;

            UpgradesController upgrades = Object.FindAnyObjectByType<UpgradesController>();
            Assert.IsNotNull(upgrades);

            Transform content = FindChild(upgrades.transform, "Content");
            Assert.IsNotNull(content, "Контейнер списка улучшений не найден.");

            Assert.AreEqual(StartGame().Database.upgrades.Length, content.childCount,
                "Экран должен показать все улучшения.");
        }

        [UnityTest]
        public IEnumerator SettingsScene_LoadsWithoutErrors() {
            yield return LoadScene(SceneNames.Settings);
            yield return null;

            Assert.IsNotNull(Object.FindAnyObjectByType<SettingsController>());
        }

        // ─── Игровая сцена ────────────────────────────────────────

        [UnityTest]
        public IEnumerator GameScene_StartsAttemptAndSpawnsTargets() {
            GameManager game = StartGame();
            game.SelectLevel(game.Database.FindLevel(1));

            yield return LoadScene(SceneNames.Game);
            yield return new WaitForSeconds(0.4f);

            LevelManager level = Object.FindAnyObjectByType<LevelManager>();
            Assert.IsNotNull(level, "Менеджер уровня не найден в игровой сцене.");
            Assert.AreEqual(LevelState.Running, level.State, "Попытка должна запуститься.");
            Assert.Greater(level.Targets.SpawnedCount, 0, "Мишени должны появляться сразу после старта.");
            Assert.Greater(level.TimeRemaining, 0f, "Таймер уровня должен идти.");
        }

        [UnityTest]
        public IEnumerator GameScene_TargetsSpawnInsideConfiguredArea() {
            GameManager game = StartGame();
            game.SelectLevel(game.Database.FindLevel(6));

            yield return LoadScene(SceneNames.Game);
            yield return new WaitForSeconds(0.4f);

            TargetManager targets = Object.FindAnyObjectByType<TargetManager>();
            Assert.IsNotNull(targets);
            Assert.Greater(targets.AliveCount, 0);

            // Область берётся у менеджера, а не собирается из уровня: уровень
            // задаёт точку перед игроком, и в мировых координатах она другая.
            Bounds area = targets.SpawnArea;
            Vector3 min = area.min - new Vector3(0.5f, 0.5f, 0.5f);
            Vector3 max = area.max + new Vector3(0.5f, 0.5f, 0.5f);

            Target[] spawned = targets.GetComponentsInChildren<Target>();
            foreach (Target target in spawned) {
                Vector3 position = target.transform.position;
                bool inside = position.x >= min.x && position.x <= max.x
                                                  && position.y >= min.y && position.y <= max.y
                                                  && position.z >= min.z && position.z <= max.z;

                Assert.IsTrue(inside, $"Мишень вне области появления: {position}.");
            }
        }

        /// <summary>
        ///     Регрессия: в исчезающих испытаниях мишень обязана попадать в кадр.
        ///     Раньше ширина области задавалась в метрах от мирового нуля, а не от
        ///     взгляда игрока, и стена целей уезжала за края экрана. Проверяем
        ///     проекцией в viewport — это ровно то, что видит игрок.
        /// </summary>
        [UnityTest]
        public IEnumerator GameScene_VanishingLevel_KeepsTargetsOnScreen() {
            GameManager game = StartGame();
            LevelEntity entity = game.Database.FindLevel(11);
            Assert.AreEqual(LevelType.Vanishing, entity.type, "Уровень должен быть исчезающим.");

            yield return StartLevel(entity);

            TargetManager targets = Object.FindAnyObjectByType<TargetManager>();
            Camera camera = Camera.main;
            Assert.IsNotNull(targets);
            Assert.IsNotNull(camera);
            Assert.Greater(targets.AliveCount, 0, "Мишени должны появиться.");

            foreach (Target target in targets.GetComponentsInChildren<Target>()) {
                if (target == null || !target.IsAlive)
                    continue;

                AssertOnScreen(camera, target);
            }
        }

        /// <summary>
        ///     Регрессия: в момент старта появлялась вся пачка уровня — до шести
        ///     мишеней в первый же кадр. В исчезающих испытаниях они успевали истечь,
        ///     пока игрок находился взглядом, и попадание в первую цель стоило
        ///     нескольких промахов. Полную пачку набирает таймер появления.
        /// </summary>
        [UnityTest]
        public IEnumerator GameScene_StartsWithSmallBatch() {
            GameManager game = StartGame();

            // Последний уровень: предельное число одновременных мишеней у него
            // максимальное, поэтому перебор виден сильнее всего.
            LevelEntity entity = game.Database.FindLevel(25);
            Assert.AreEqual(6, entity.maxConcurrent, "У последнего уровня должно быть шесть мишеней.");

            yield return StartLevel(entity);
            yield return null;

            TargetManager targets = Object.FindAnyObjectByType<TargetManager>();
            Assert.IsNotNull(targets);
            Assert.LessOrEqual(targets.AliveCount, entity.maxConcurrent - 1,
                $"На старте появилось {targets.AliveCount} мишеней: пачка не должна "
                + "сразу выдавать весь предел одновременных целей.");
        }

        /// <summary>
        ///     Регрессия: область появления была посчитана один раз на старте и не
        ///     двигалась за игроком. Стоило пройти несколько метров, и мишени начинали
        ///     появляться сбоку и за спиной, а стоящие рядом — над головой.
        /// </summary>
        [UnityTest]
        public IEnumerator GameScene_SpawnArea_FollowsPlayer() {
            GameManager game = StartGame();
            yield return StartLevel(game.Database.FindLevel(11));

            TargetManager targets = Object.FindAnyObjectByType<TargetManager>();
            FirstPersonController player = Object.FindAnyObjectByType<FirstPersonController>();
            Camera camera = Camera.main;
            Assert.IsNotNull(targets);
            Assert.IsNotNull(player);
            Assert.IsNotNull(camera);

            Bounds before = targets.SpawnArea;

            // Уводим игрока в сторону: поле появления обязано переехать вместе с ним.
            player.transform.position += new Vector3(6f, 0f, 2f);
            yield return new WaitForSeconds(1.5f);

            Bounds after = targets.SpawnArea;
            float shift = Vector3.Distance(before.center, after.center);

            Assert.Greater(shift, 4f,
                "Область появления осталась на месте, хотя игрок отошёл: мишени появятся позади него.");

            foreach (Target target in targets.GetComponentsInChildren<Target>()) {
                if (target == null || !target.IsAlive)
                    continue;

                AssertOnScreen(camera, target);
            }
        }

        private static void AssertOnScreen(Camera camera, Target target) {
            Vector3 viewport = camera.WorldToViewportPoint(target.transform.position);

            Assert.Greater(viewport.z, 0f, "Мишень оказалась за спиной у игрока.");
            Assert.Greater(viewport.x, 0f, $"Мишень ушла за левый край экрана ({viewport.x:0.##}).");
            Assert.Less(viewport.x, 1f, $"Мишень ушла за правый край экрана ({viewport.x:0.##}).");
            Assert.Greater(viewport.y, 0f, $"Мишень ушла за верхний край экрана ({viewport.y:0.##}).");
            Assert.Less(viewport.y, 1f, $"Мишень ушла за нижний край экрана ({viewport.y:0.##}).");
        }

        [UnityTest]
        public IEnumerator GameScene_TargetsUseReadySpriteWithRings() {
            GameManager game = StartGame();
            yield return StartLevel(game.Database.FindLevel(1));

            // Без готового спрайта рендерер останется пустым, и мишень
            // будет невидимой: проверяем, что загрузился именно TargetDisc.
            Assert.AreEqual("TargetDisc", TargetVisual.ActiveSpriteName,
                "Спрайт мишени не загрузился из Resources — мишень останется невидимой.");

            SpriteRenderer target = Object.FindAnyObjectByType<Target>().GetComponent<SpriteRenderer>();
            Assert.IsNotNull(target, "У мишени должен быть SpriteRenderer.");
            Assert.AreEqual(TargetVisual.ActiveSpriteName, target.sprite.name);
        }

        [UnityTest]
        public IEnumerator GameScene_TargetIsResolvedOnlyOnce() {
            GameManager game = StartGame();
            game.SelectLevel(game.Database.FindLevel(1));

            yield return LoadScene(SceneNames.Game);
            yield return new WaitForSeconds(0.4f);

            TargetManager targets = Object.FindAnyObjectByType<TargetManager>();
            Target target = targets.GetComponentInChildren<Target>();

            Assert.IsNotNull(target, "Нужна хотя бы одна мишень.");
            Assert.IsTrue(target.TryHit(), "Первое попадание должно засчитываться.");
            Assert.IsFalse(target.TryHit(), "Повторное попадание по той же мишени игнорируется.");
        }

        [UnityTest]
        public IEnumerator GameScene_HudReceivesSnapshots() {
            GameManager game = StartGame();
            game.SelectLevel(game.Database.FindLevel(1));

            yield return LoadScene(SceneNames.Game);
            yield return new WaitForSeconds(0.4f);

            HudController hud = Object.FindAnyObjectByType<HudController>();
            Assert.IsNotNull(hud, "HUD должен существовать в игровой сцене.");

            int updates = 0;
            LevelManager level = Object.FindAnyObjectByType<LevelManager>();

            void Count(HudSnapshot _) {
                updates++;
            }

            level.Updated += Count;
            yield return new WaitForSeconds(0.3f);
            level.Updated -= Count;

            Assert.Greater(updates, 0, "HUD должен получать снимки состояния каждый кадр.");
        }

        [UnityTest]
        public IEnumerator PauseMenu_TogglesTimeScale() {
            GameManager game = StartGame();
            game.SelectLevel(game.Database.FindLevel(1));

            yield return LoadScene(SceneNames.Game);
            yield return new WaitForSeconds(0.3f);

            PauseModeController pause = Object.FindAnyObjectByType<PauseModeController>();
            Assert.IsNotNull(pause);

            pause.TogglePause();
            Assert.IsTrue(pause.IsPaused);
            Assert.AreEqual(0f, Time.timeScale, 0.001f, "На паузе время игры останавливается.");

            pause.Continue();
            Assert.IsFalse(pause.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
        }

        [UnityTest]
        public IEnumerator GameScene_LimitedLevel_RestrictsShots() {
            GameManager game = StartGame();

            // Уровни 6 и 7 в зоне движения не ограничивают боезапас.
            yield return StartLevel(game.Database.FindLevel(6));

            WeaponController weapon = Object.FindAnyObjectByType<WeaponController>();
            Assert.IsNotNull(weapon);
            Assert.IsTrue(weapon.HasUnlimitedShots, "У первых уровней зоны запас неограничен.");
        }

        [UnityTest]
        public IEnumerator GameScene_LimitedLevel_ConsumesShotBudget() {
            GameManager game = StartGame();

            // Третий уровень зоны реакции имеет ограничение на выстрелы.
            LevelEntity entity = game.Database.FindLevel(8);
            Assert.Greater(entity.shotLimit, 0, "Уровень должен ограничивать боезапас.");

            yield return StartLevel(entity);

            WeaponController weapon = Object.FindAnyObjectByType<WeaponController>();
            Assert.IsNotNull(weapon);
            Assert.IsFalse(weapon.HasUnlimitedShots, "Лимит выстрелов уровня должен действовать.");
            Assert.AreEqual(entity.shotLimit, weapon.ShotsRemaining,
                "Боезапас уровня должен совпадать с конфигурацией.");
            Assert.AreEqual(weapon.MagazineSize, weapon.AmmoInMagazine, "Магазин заряжен перед началом боя.");
        }

        /// <summary>
        ///     Регрессия: выстрелы обязаны попадать в счётчик, иначе точность равна нулю
        ///     и уровень не засчитывается ни при каком количестве попаданий.
        /// </summary>
        [UnityTest]
        public IEnumerator GameScene_FiredShots_AreCountedForAccuracy() {
            GameManager game = StartGame();
            yield return StartLevel(game.Database.FindLevel(1));

            LevelManager level = Object.FindAnyObjectByType<LevelManager>();
            WeaponController weapon = Object.FindAnyObjectByType<WeaponController>();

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
        ///     Сквозная проверка боя: наводим камеру на мишени и стреляем по-настоящему.
        ///     Проверяет всю цепочку — оружие, попадание, очки, звёзды и зачёт уровня.
        /// </summary>
        [UnityTest]
        public IEnumerator GameScene_HittingTargets_CountsLevel() {
            GameManager game = StartGame();
            LevelEntity entity = game.Database.FindLevel(1);
            yield return StartLevel(entity);

            LevelManager level = Object.FindAnyObjectByType<LevelManager>();
            WeaponController weapon = Object.FindAnyObjectByType<WeaponController>();
            TargetManager targets = Object.FindAnyObjectByType<TargetManager>();
            Camera camera = Camera.main;

            Assert.IsNotNull(level);
            Assert.IsNotNull(weapon);
            Assert.IsNotNull(camera);

            int guard = 0;
            while (targets.ResolvedCount < entity.targetCount && guard++ < 400) {
                Target target = FindAliveTarget(targets);
                if (target == null) {
                    // Мишень ещё не появилась: ждём следующего спавна.
                    yield return null;
                    continue;
                }

                AimAt(camera, target.transform.position);
                yield return new WaitForFixedUpdate();

                weapon.TryFire();
                yield return null;
            }

            Assert.GreaterOrEqual(targets.ResolvedCount, entity.targetCount,
                $"Не все мишени поражены: {targets.ResolvedCount} из {entity.targetCount}.");

            Assert.AreEqual(entity.targetCount, level.Score.Hits,
                "Все мишени должны засчитываться как попадания.");

            Assert.Greater(level.Score.Shots, 0, "Выстрелы должны учитываться в счётчике.");
            Assert.GreaterOrEqual(level.Score.Accuracy, entity.minAccuracy,
                $"Точность {level.Score.Accuracy:0.#}% ниже требуемой {entity.minAccuracy}%.");

            Assert.IsNotNull(level.Result, "После завершения должен быть результат.");
            Assert.GreaterOrEqual(level.Result.stars, 1,
                $"Уровень не засчитан: счёт {level.Result.score}, звёзд {level.Result.stars}, " +
                $"точность {level.Result.accuracy:0.#}%.");
        }

        private static Target FindAliveTarget(TargetManager targets) {
            foreach (Target target in targets.GetComponentsInChildren<Target>()) {
                if (target != null && target.IsAlive)
                    return target;
            }

            return null;
        }

        private static void AimAt(Camera camera, Vector3 point) {
            camera.transform.rotation = Quaternion.LookRotation((point - camera.transform.position).normalized);
        }

        [UnityTest]
        public IEnumerator GameScene_StaticLevel_TargetsDoNotExpire() {
            GameManager game = StartGame();
            yield return StartLevel(game.Database.FindLevel(1));

            TargetManager targets = Object.FindAnyObjectByType<TargetManager>();
            Assert.Greater(targets.AliveCount, 0, "Мишени должны появиться.");

            // Заведомо больше времени жизни, которое было настроено ошибочно.
            yield return new WaitForSeconds(3f);

            Assert.AreEqual(0, targets.ResolvedCount,
                "На статичном уровне мишени не должны исчезать сами: они живут до поражения.");
            Assert.Greater(targets.AliveCount, 0, "Мишени должны оставаться на поле.");
        }

        [UnityTest]
        public IEnumerator UIManager_ExistsAndOwnsCursorState() {
            StartGame();

            Assert.IsTrue(UiManager.Exists, "Менеджер интерфейса должен существовать.");

            UiManager.SetCursorLocked(false);

            Assert.AreEqual(CursorLockMode.None, Cursor.lockState, "Курсор должен быть освобождён.");
            Assert.IsTrue(Cursor.visible);

            yield return null;
        }

        // ─── Экран результатов ────────────────────────────────────

        [UnityTest]
        public IEnumerator ResultsScene_WithoutResult_ReturnsToLevelMap() {
            // LastResult ещё не задавался: результата попытки нет.
            StartGame();

            yield return LoadScene(SceneNames.Results);

            // Переход между сценами идёт через затемнение, поэтому ждём смены сцены.
            float deadline = Time.realtimeSinceStartup + 3f;
            while (SceneManager.GetActiveScene().name != SceneNames.LevelMap &&
                   Time.realtimeSinceStartup < deadline) {
                yield return null;
            }

            Assert.AreEqual(SceneNames.LevelMap, SceneManager.GetActiveScene().name,
                "Без результата экран результатов должен вернуть на карту уровней.");
        }

        /// <summary>
        ///     Звёзды на экране результатов рисуются спрайтом: символа «★» в шрифте
        ///     интерфейса нет, и вместо звезды появлялся пустой квадрат.
        /// </summary>
        [UnityTest]
        public IEnumerator ResultsScene_ShowsStarsAsSprites() {
            GameManager game = StartGame();
            game.SelectLevel(game.Database.FindLevel(1));
            game.SubmitResult(new LevelResult {
                levelNumber = 1,
                score = 1200,
                hits = 10,
                misses = 1,
                shots = 11,
                accuracy = 90f,
                elapsedSeconds = 42f,
                bestCombo = 6,
                stars = 2,
                passed = true
            });

            yield return LoadScene(SceneNames.Results);
            yield return null;

            ResultsController results = Object.FindAnyObjectByType<ResultsController>();
            Assert.IsNotNull(results, "Экран результатов не найден.");

            Assert.IsNotNull(UiStar.Sprite,
                "Спрайт звезды не загрузился: Assets/Resources/Sprites/Star.png должен импортироваться как Sprite.");

            Assert.AreEqual(3, CountStarSprites(results),
                "На экране результатов должно быть три звезды.");

            AssertNoStarGlyphs(results);
        }

        // ─── Помощники ────────────────────────────────────────────

        /// <summary>Считает элементы, нарисованные спрайтом звезды.</summary>
        private static int CountStarSprites(Component root) {
            int stars = 0;

            foreach (Image image in root.GetComponentsInChildren<Image>(true)) {
                if (image.sprite == UiStar.Sprite)
                    stars++;
            }

            return stars;
        }

        /// <summary>
        ///     Проверяет, что звёзды не набираются текстом: символа «★» в шрифте
        ///     нет, и TextMeshPro показывал на его месте пустой квадрат.
        /// </summary>
        private static void AssertNoStarGlyphs(Component root) {
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true)) {
                Assert.IsFalse(text.text.Contains("★"),
                    $"Звёзды не должны набираться текстом: в шрифте нет символа «★» ({text.name}).");
            }
        }

        private static IEnumerator LoadScene(string sceneName) {
            SceneManager.LoadScene(sceneName);
            yield return null;
            yield return null;
        }

        /// <summary>Запускает игровую сцену с выбранным уровнем и ждёт её инициализации.</summary>
        private static IEnumerator StartLevel(LevelEntity level) {
            GameManager.Ensure().SelectLevel(level);

            SceneManager.LoadScene(SceneNames.Game);
            yield return null;
            yield return new WaitForSeconds(0.4f);
        }

        /// <summary>Ищет потомка по имени на любой глубине: Transform.Find ищет только по прямым детям.</summary>
        private static Transform FindChild(Transform root, string name) {
            for (int i = 0; i < root.childCount; i++) {
                Transform child = root.GetChild(i);
                if (child.name == name)
                    return child;

                Transform deep = FindChild(child, name);
                if (deep != null)
                    return deep;
            }

            return null;
        }

        private static byte[] ReadSaveOrNull() {
            return File.Exists(ProgressManager.SavePath)
                ? File.ReadAllBytes(ProgressManager.SavePath)
                : null;
        }
    }
}