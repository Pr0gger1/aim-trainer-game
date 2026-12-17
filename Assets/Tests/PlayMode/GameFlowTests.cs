using System.Collections;
using System.Linq;
using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.Foundation;
using AimTrainer.Gameplay.Player;
using AimTrainer.Gameplay.Scoring;
using AimTrainer.Gameplay.Targets;
using AimTrainer.Gameplay.Weapons;
using AimTrainer.Progress;
using AimTrainer.Scoring;
using AimTrainer.UI;
using AimTrainer.UI.Controllers;
using AimTrainer.UI.Toolkit;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace AimTrainer.Tests.PlayMode {
    /// <summary>
    ///     Проверка игрового процесса в реальной сцене: загрузка экранов,
    ///     запуск попытки, появление мишеней и обновление интерфейса.
    ///
    ///     Экраны собраны на UI Toolkit, поэтому вместо обхода Transform-ов
    ///     тест смотрит в дерево документа: имена элементов заданы разметкой,
    ///     и проверка не зависит от того, как контроллер создал объекты.
    /// </summary>
    public sealed class GameFlowTests {
        [SetUp]
        public void SetUp() {
            // Настоящий файл игрока не трогаем: прогон идёт на временном.
            ProgressSandbox.Begin();
        }

        [TearDown]
        public void TearDown() {
            GameManager.Ensure().ClearResult();
            ProgressSandbox.End();
        }

        private static GameManager StartGame() {
            GameManager game = GameManager.Ensure();
            Assert.IsNotNull(game.Database, "База данных не загрузилась.");
            return game;
        }

        [UnityTest]
        public IEnumerator MainMenuScene_LoadsWithoutErrors() {
            yield return LoadScene(GameScene.MainMenu);

            Assert.IsTrue(Object.FindAnyObjectByType<MainMenuController>() != null,
                "Контроллер главного меню должен существовать в сцене.");
        }

        [UnityTest]
        public IEnumerator LevelMapScene_BuildsRowForEveryLevel() {
            yield return LoadScene(GameScene.LevelMap);
            yield return null;

            LevelMapController map = Object.FindAnyObjectByType<LevelMapController>();
            Assert.IsNotNull(map, "Карта уровней не найдена.");

            VisualElement tree = Tree(map);

            Assert.IsNotNull(tree.Q<Label>("title"), "У карты нет заголовка: разметка не собралась.");
            Assert.AreEqual(StartGame().Database.SortedLevels.Length, tree.Query("row").ToList().Count,
                "Карта должна показать строку для каждого уровня.");
        }

        /// <summary>
        ///     Звёзды рисуются спрайтом, а не символом «★»: в шрифте интерфейса
        ///     такого знака нет, и вместо звезды появлялся пустой квадрат.
        /// </summary>
        [UnityTest]
        public IEnumerator LevelMapScene_ShowsStarsAsSprites() {
            yield return LoadScene(GameScene.LevelMap);
            yield return null;

            LevelMapController map = Object.FindAnyObjectByType<LevelMapController>();
            Assert.IsNotNull(map, "Карта уровней не найдена.");

            Assert.IsNotNull(ToolkitImages.Star,
                "Спрайт звезды не загрузился: Assets/Resources/Sprites/Star.png должен импортироваться как Sprite.");

            Assert.Greater(CountStarSprites(Tree(map)), 0, "На карте уровней должны быть звёзды.");
            AssertNoStarGlyphs(Tree(map));
        }

        [UnityTest]
        public IEnumerator ArsenalScene_ShowsAllWeapons() {
            yield return LoadScene(GameScene.Arsenal);
            yield return null;

            ArsenalController arsenal = Object.FindAnyObjectByType<ArsenalController>();
            Assert.IsNotNull(arsenal);

            VisualElement content = Tree(arsenal).Q("content");
            Assert.IsNotNull(content, "Контейнер списка оружия не найден.");

            int expected = StartGame().Database.weapons.Length;
            Assert.AreEqual(expected, content.childCount, "Арсенал должен показать все типы оружия.");
        }

        [UnityTest]
        public IEnumerator UpgradesScene_ShowsAllUpgrades() {
            yield return LoadScene(GameScene.Upgrades);
            yield return null;

            UpgradesController upgrades = Object.FindAnyObjectByType<UpgradesController>();
            Assert.IsNotNull(upgrades);

            ListView list = Tree(upgrades).Q<ListView>("list");
            Assert.IsNotNull(list, "Контейнер списка улучшений не найден.");

            Assert.AreEqual(StartGame().Database.upgrades.Length, list.itemsSource.Count,
                "Экран должен показать все улучшения.");
        }

        [UnityTest]
        public IEnumerator SettingsScene_LoadsWithoutErrors() {
            yield return LoadScene(GameScene.Settings);
            yield return null;

            Assert.IsNotNull(Object.FindAnyObjectByType<SettingsController>());
        }

        [UnityTest]
        public IEnumerator GameScene_StartsAttemptAndSpawnsTargets() {
            GameManager game = StartGame();
            game.SelectLevel(game.Database.FindLevel(1));

            yield return LoadScene(GameScene.Game);
            yield return new WaitForSeconds(0.4f);

            LevelManager level = LevelManager.Instance;
            Assert.IsNotNull(level, "Менеджер уровня не найден в игровой сцене.");
            Assert.AreEqual(LevelState.Running, level.State, "Попытка должна запуститься.");
            Assert.Greater(level.Targets.SpawnedCount, 0, "Мишени должны появляться сразу после старта.");
            Assert.Greater(level.TimeRemaining, 0f, "Таймер уровня должен идти.");
        }

        [UnityTest]
        public IEnumerator GameScene_TargetsSpawnInsideConfiguredArea() {
            GameManager game = StartGame();
            game.SelectLevel(game.Database.FindLevel(6));

            yield return LoadScene(GameScene.Game);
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
            Teleport(player, new Vector3(6f, 0f, 2f));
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

        /// <summary>
        ///     Регрессия: область появления считалась от текущего взгляда игрока.
        ///     Стоило развернуться к ограждению и отойти от рубежа, и мишени
        ///     появлялись за ограждением, рядом с игроком.
        /// </summary>
        [UnityTest]
        public IEnumerator GameScene_SpawnArea_StaysOnRangeWhenPlayerTurnsAround() {
            GameManager game = StartGame();
            yield return StartLevel(game.Database.FindLevel(11));

            TargetManager targets = Object.FindAnyObjectByType<TargetManager>();
            FirstPersonController player = Object.FindAnyObjectByType<FirstPersonController>();
            Assert.IsNotNull(targets);
            Assert.IsNotNull(player);

            Vector3 range = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized;
            float depthBefore = Vector3.Dot(targets.SpawnArea.center, range);

            // Сдвиг больше порога следования, иначе область не пересчитается вовсе.
            player.transform.Rotate(Vector3.up, 180f, Space.World);
            player.transform.position -= range * 2f;
            yield return new WaitForSeconds(1.5f);

            float depthAfter = Vector3.Dot(targets.SpawnArea.center, range);

            Assert.AreEqual(depthBefore, depthAfter, 0.01f,
                "Область появления сдвинулась вдоль стрельбища вслед за взглядом или шагом назад.");

            foreach (Target target in targets.GetComponentsInChildren<Target>()) {
                if (target == null || !target.IsAlive)
                    continue;

                float depth = Vector3.Dot(target.transform.position - player.transform.position, range);
                Assert.Greater(depth, 0f, $"Мишень появилась позади игрока, со стороны ограждения: {target.transform.position}.");
            }
        }

        /// <summary>
        ///     Регрессия: в режиме «по порядку» затухание исчезающей мишени каждый кадр
        ///     стирало приглушение ожидающих. Все мишени выглядели одинаково, и очередь
        ///     приходилось запоминать по порядку появления.
        /// </summary>
        [UnityTest]
        public IEnumerator GameScene_SequenceOrder_HighlightsQueue() {
            GameManager game = StartGame();
            LevelEntity entity = game.Database.FindLevel(21);
            Assert.IsTrue(entity.requireSequenceOrder, "С 21 уровня мишени поражаются по порядку.");
            Assert.Greater(entity.targetLifetime, 0f, "Регрессия видна только у исчезающих мишеней.");

            yield return StartLevel(entity);
            yield return new WaitForSeconds(1.5f);

            Target[] queue = AliveInSpawnOrder();
            Assert.GreaterOrEqual(queue.Length, 3, "На поле должно накопиться несколько мишеней.");

            Assert.IsTrue(queue[0].IsHittable, "Поражать можно самую раннюю мишень.");
            for (int i = 1; i < queue.Length; i++)
                Assert.IsFalse(queue[i].IsHittable, $"Мишень №{i} в очереди не должна поражаться раньше времени.");

            float current = Alpha(queue[0]);
            float next = Alpha(queue[1]);
            float later = Alpha(queue[2]);

            Assert.Greater(current, next, "Текущая мишень должна быть ярче следующей.");
            Assert.Greater(next, later, "Следующая мишень должна выделяться среди остальных ожидающих.");
        }

        /// <summary>
        ///     Регрессия: очередь сдвигалась только при попадании. Стоило текущей мишени
        ///     исчезнуть, и остальные оставались запертыми до конца уровня. Вдобавок
        ///     время шло и у ожидающих: при шести целях они истекали раньше своей очереди.
        /// </summary>
        [UnityTest]
        public IEnumerator GameScene_SequenceOrder_ExpiredTargetPassesTurn() {
            GameManager game = StartGame();
            LevelEntity entity = game.Database.FindLevel(21);

            yield return StartLevel(entity);
            yield return null;

            Target[] queue = AliveInSpawnOrder();
            Assert.GreaterOrEqual(queue.Length, 2, "Уровень должен стартовать минимум с двух мишеней.");

            Target first = queue[0];
            Target second = queue[1];

            // Первая успевает истечь, а вторая — нет, если её время пошло только
            // с началом её очереди.
            yield return new WaitForSeconds(entity.targetLifetime);

            Assert.IsFalse(first != null && first.IsAlive, "Не поражённая мишень должна была исчезнуть.");
            Assert.IsTrue(second != null && second.IsAlive, "Ожидающая мишень истекла раньше своей очереди.");
            Assert.IsTrue(second.IsHittable, "После исчезновения текущей очередь не перешла к следующей.");
        }

        private static Target[] AliveInSpawnOrder() {
            TargetManager targets = Object.FindAnyObjectByType<TargetManager>();
            Assert.IsNotNull(targets);

            return targets.GetComponentsInChildren<Target>()
                .Where(target => target != null && target.IsAlive)
                .OrderBy(target => target.SequenceIndex)
                .ToArray();
        }

        private static float Alpha(Target target) {
            return target.GetComponent<SpriteRenderer>().color.a;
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

            yield return LoadScene(GameScene.Game);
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

            yield return LoadScene(GameScene.Game);
            yield return new WaitForSeconds(0.4f);

            HudController hud = Object.FindAnyObjectByType<HudController>();
            Assert.IsNotNull(hud, "HUD должен существовать в игровой сцене.");

            int updates = 0;
            LevelManager level = LevelManager.Instance;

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

            yield return LoadScene(GameScene.Game);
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
        public IEnumerator PauseMenu_ShowsPanel() {
            GameManager game = StartGame();
            game.SelectLevel(game.Database.FindLevel(1));

            yield return LoadScene(GameScene.Game);
            yield return new WaitForSeconds(0.3f);

            PauseModeController pause = Object.FindAnyObjectByType<PauseModeController>();
            Assert.IsNotNull(pause);

            pause.TogglePause();
            yield return null;

            VisualElement panel = Tree(pause).Q(className: "pause");

            Assert.IsNotNull(panel, "В документе HUD нет панели .pause.");
            Assert.AreEqual(DisplayStyle.Flex, panel.resolvedStyle.display,
                "Панель паузы должна стать видимой, а не оставаться внутри скрытой обёртки шаблона.");
            Assert.Greater(panel.layout.width, 0f, "У панели паузы нулевая ширина.");
            Assert.Greater(panel.layout.height, 0f, "У панели паузы нулевая высота.");

            pause.Continue();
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

            LevelManager level = LevelManager.Instance;
            WeaponController weapon = level.Weapon;

            Assert.IsNotNull(level);
            Assert.IsNotNull(weapon);

            int shotsBefore = level.Score.Shots;
            Camera camera = Camera.main;
            Assert.IsNotNull(camera);

            // Стреляем в стену позади игрока: иначе луч идёт по прицелу
            // и может задеть мишень, а проверяется именно промах.
            AimAt(camera, camera.transform.position - camera.transform.forward * 10f);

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

            LevelManager level = LevelManager.Instance;
            WeaponController weapon = level.Weapon;
            TargetManager targets = Object.FindAnyObjectByType<TargetManager>();
            Camera camera = Camera.main;

            Assert.IsNotNull(level);
            Assert.IsNotNull(weapon);
            Assert.IsNotNull(camera);

            // В batchmode кадры идут намного чаще, чем в редакторе, поэтому
            // ограничение по числу кадров давало всего пару выстрелов за попытку.
            // Считаем по игровому времени: появление и перезарядка живут в нём.
            float deadline = Time.time + 40f;
            float readyAt = 0f;
            Target current = null;
            int resolved = 0;

            while (Time.time < deadline) {
                Target target = FindAliveTarget(targets);

                if (target == null) {
                    // Мишень ещё не появилась: ждём следующего спавна.
                    current = null;
                    yield return null;
                    continue;
                }

                if (target != current) {
                    current = target;

                    // У мишени есть анимация появления: маленький коллайдер
                    // в этот момент ловит луч только случайно, поэтому даём
                    // ей дорасти — иначе точность падает ниже порога уровня.
                    readyAt = Time.time + 0.2f;
                }

                if (Time.time < readyAt) {
                    yield return null;
                    continue;
                }

                AimAt(camera, target.transform.position);

                // Целимся и стреляем в одном кадре: FirstPersonController
                // каждый Update возвращает камере своё направление взгляда,
                // поэтому поворот из прошлого кадра к выстрелу уже потерян.
                weapon.TryFire();
                resolved = targets.ResolvedCount;

                if (resolved >= entity.targetCount)
                    break;

                yield return null;
            }

            // Уровень завершается в Update следующим кадром. Результат читаем
            // сразу, как он появился: сцена итогов загружается следом и
            // LevelManager вместе с ней выгружается.
            LevelResult result = null;
            int hits = 0;
            int shots = 0;
            float accuracy = 0f;

            while (level != null && Time.time < deadline) {
                if (level.Result != null) {
                    result = level.Result;
                    hits = level.Score.Hits;
                    shots = level.Score.Shots;
                    accuracy = level.Score.Accuracy;
                    break;
                }

                yield return null;
            }

            // Завершённый уровень сам уходит на экран итогов. Ждём перехода
            // здесь: иначе корутина затемнения доиграет уже в следующем тесте
            // и подменит ему сцену.
            float transitionUntil = Time.realtimeSinceStartup + 5f;

            while (SceneManager.GetActiveScene().name == GameScene.Game &&
                   Time.realtimeSinceStartup < transitionUntil) {
                yield return null;
            }

            Assert.GreaterOrEqual(resolved, entity.targetCount,
                $"Не все мишени поражены: {resolved} из {entity.targetCount}.");

            Assert.AreEqual(entity.targetCount, hits,
                "Все мишени должны засчитываться как попадания.");

            Assert.Greater(shots, 0, "Выстрелы должны учитываться в счётчике.");
            Assert.GreaterOrEqual(accuracy, entity.minAccuracy,
                $"Точность {accuracy:0.#}% ниже требуемой {entity.minAccuracy}%.");

            Assert.IsNotNull(result, "После завершения должен быть результат.");
            Assert.GreaterOrEqual(result.stars, 1,
                $"Уровень не засчитан: счёт {result.score}, звёзд {result.stars}, " +
                $"точность {result.accuracy:0.#}%.");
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

        /// <summary>
        ///     Переносит игрока на смещение. Прямое присваивание <c>transform.position</c>
        ///     здесь не работает: при выключенном <c>autoSyncTransforms</c> CharacterController
        ///     держит собственную позицию и на следующем кадре возвращает объект на место,
        ///     так что тест «уводил» игрока, а на деле тот стоял где стоял. Выключение
        ///     контроллера на время переноса заставляет его принять новую позицию.
        /// </summary>
        private static void Teleport(FirstPersonController player, Vector3 offset) {
            CharacterController controller = player.controller;

            if (controller != null)
                controller.enabled = false;

            player.transform.position += offset;

            if (controller != null)
                controller.enabled = true;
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

            // Служебный слой лежит поверх экранов, поэтому не должен
            // перехватывать клики: иначе кнопки нижней панели не нажимаются.
            UIDocument overlay = null;

            foreach (UIDocument document in Object.FindObjectsByType<UIDocument>(
                         FindObjectsSortMode.None)) {
                if (document.rootVisualElement?.Q("fade") != null) {
                    overlay = document;
                    break;
                }
            }

            Assert.IsNotNull(overlay, "Служебный слой с затемнением должен быть построен.");
            Assert.AreEqual(PickingMode.Ignore, overlay.rootVisualElement.pickingMode,
                "Корень служебного слоя не должен перехватывать клики.");

            Assert.AreEqual(PickingMode.Ignore, overlay.rootVisualElement.Q("fade").pickingMode,
                "Затемнение не должно перехватывать клики.");

            CursorService.SetLocked(false);

            Assert.AreEqual(CursorLockMode.None, UnityEngine.Cursor.lockState, "Курсор должен быть освобождён.");
            Assert.IsTrue(UnityEngine.Cursor.visible);

            yield return null;
        }

        [UnityTest]
        public IEnumerator ResultsScene_WithoutResult_ReturnsToLevelMap() {
            // LastResult живёт в GameManager между тестами, поэтому «нет
            // результата» задаётся явно, а не порядком выполнения.
            GameManager.Ensure().ClearResult();

            yield return LoadScene(GameScene.Results);

            // Переход между сценами идёт через затемнение, поэтому ждём смены сцены.
            float deadline = Time.realtimeSinceStartup + 3f;
            while (SceneManager.GetActiveScene().name != GameScene.LevelMap &&
                   Time.realtimeSinceStartup < deadline) {
                yield return null;
            }

            Assert.AreEqual(GameScene.LevelMap, SceneManager.GetActiveScene().name,
                "Без результата экран результатов должен вернуть на карту уровней.");
        }

        [UnityTest]
        public IEnumerator ResultsScene_HidesNextLevelAfterFailedReplay() {
            GameManager game = StartGame();
            game.SelectLevel(game.Database.FindLevel(1));
            Assert.IsNotNull(game.Database.FindLevel(2));

            game.SubmitResult(new LevelResult {levelNumber = 1, score = 1200, stars = 1, passed = true});
            Assert.IsTrue(ProgressManager.IsUnlocked(2));

            yield return LoadScene(GameScene.Results);
            yield return null;

            Button next = Tree(Object.FindAnyObjectByType<ResultsController>()).Q<Button>("next");
            Assert.AreEqual(Localization.T(Localization.Common.Next), next.text);
            Assert.AreEqual(DisplayStyle.Flex, next.resolvedStyle.display);
            Assert.IsTrue(next.enabledInHierarchy);

            game.SubmitResult(new LevelResult {levelNumber = 1, passed = false});
            Assert.IsTrue(ProgressManager.IsUnlocked(2));

            yield return LoadScene(GameScene.Results);
            yield return null;

            VisualElement tree = Tree(Object.FindAnyObjectByType<ResultsController>());
            Assert.AreEqual(Localization.T(Localization.Results.Failed), tree.Q<Label>("headline").text);
            Assert.AreEqual(DisplayStyle.None, tree.Q<Button>("next").resolvedStyle.display);
            Assert.IsTrue(tree.Q<Button>("again").enabledInHierarchy);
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

            yield return LoadScene(GameScene.Results);
            yield return null;

            ResultsController results = Object.FindAnyObjectByType<ResultsController>();
            Assert.IsNotNull(results, "Экран результатов не найден.");

            Assert.IsNotNull(ToolkitImages.Star,
                "Спрайт звезды не загрузился: Assets/Resources/Sprites/Star.png должен импортироваться как Sprite.");

            Assert.AreEqual(3, CountStarSprites(Tree(results)),
                "На экране результатов должно быть три звезды.");

            AssertNoStarGlyphs(Tree(results));
        }

        /// <summary>Корень документа экрана: разметка — единственный источник имён элементов.</summary>
        private static VisualElement Tree(Component controller) {
            UIDocument document = controller.GetComponent<UIDocument>();

            Assert.IsNotNull(document, $"У {controller.GetType().Name} нет UIDocument.");
            Assert.IsNotNull(document.rootVisualElement, "UIDocument не построил дерево: проверьте PanelSettings.");

            return document.rootVisualElement;
        }

        /// <summary>Считает элементы, нарисованные спрайтом звезды.</summary>
        private static int CountStarSprites(VisualElement root) {
            int stars = 0;

            root.Query<Image>().ForEach(image => {
                if (image.sprite == ToolkitImages.Star)
                    stars++;
            });

            return stars;
        }

        /// <summary>
        ///     Проверяет, что звёзды не набираются текстом: символа «★» в шрифте
        ///     нет, и вместо него остаётся пустой квадрат.
        /// </summary>
        private static void AssertNoStarGlyphs(VisualElement root) {
            root.Query<Label>().ForEach(label => Assert.IsFalse(label.text.Contains("★"),
                $"Звёзды не должны набираться текстом: в шрифте нет символа «★» ({label.name})."));
        }

        private static IEnumerator LoadScene(string sceneName) {
            // Экраны заполняют подписи после асинхронной загрузки таблицы:
            // без ожидания тест увидел бы разметку до работы контроллера.
            yield return Localization.WaitForReady();

            SceneManager.LoadScene(sceneName);
            yield return null;
            yield return null;
        }

        /// <summary>Запускает игровую сцену с выбранным уровнем и ждёт её инициализации.</summary>
        private static IEnumerator StartLevel(LevelEntity level) {
            yield return Localization.WaitForReady();

            GameManager.Ensure().SelectLevel(level);

            SceneManager.LoadScene(GameScene.Game);
            yield return null;
            yield return new WaitForSeconds(0.4f);
        }
    }
}
