using System.IO;
using System.Linq;
using AimTrainer.Data;
using AimTrainer.Progress;
using NUnit.Framework;
using UnityEngine;

namespace AimTrainer.Tests.EditMode {
    /// <summary>
    ///     Проверка сгенерированного контента: его достаточно и он непротиворечив.
    /// </summary>
    public sealed class ContentTests {
        private GameDatabase _database;

        [SetUp]
        public void Load() {
            _database = Resources.Load<GameDatabase>("Config/GameDatabase");
            Assert.IsNotNull(_database, "База данных не найдена. Запустите Tools > Aim Trainer > Generate Content.");
        }

        [Test]
        public void Database_HasRequiredContentAmount() {
            Assert.AreEqual(25, _database.LevelCount, "ТЗ требует 25 уровней.");
            Assert.AreEqual(4, _database.weapons.Length, "ТЗ требует минимум 4 типа оружия.");
            Assert.GreaterOrEqual(_database.upgrades.Length, 5, "ТЗ требует не менее 5 улучшений.");
            Assert.GreaterOrEqual(_database.bonuses.Length, 3, "ТЗ требует не менее 3 временных бонусов.");
        }

        [Test]
        public void Levels_CoverAllFourTestTypes() {
            LevelType[] used = _database.levels.Select(level => level.type).Distinct().ToArray();

            foreach (LevelType type in new[] {
                    LevelType.Static, LevelType.Moving, LevelType.Vanishing, LevelType.Combined
                }) {
                CollectionAssert.Contains(used, type, $"Отсутствует тип испытания {type}.");
            }
        }

        [Test]
        public void Levels_AreNumberedConsecutively() {
            int[] numbers = _database.SortedLevels.Select(level => level.number).ToArray();

            for (int i = 0; i < numbers.Length; i++) {
                Assert.AreEqual(i + 1, numbers[i], "Номера уровней должны идти подряд с единицы.");
            }
        }

        [Test]
        public void Levels_BecomeHarderWithNumber() {
            LevelEntity first = _database.SortedLevels[0];
            LevelEntity last = _database.SortedLevels[^1];

            Assert.Less(last.targetSize, first.targetSize, "Мишени должны уменьшаться.");
            Assert.GreaterOrEqual(last.targetCount, first.targetCount, "Мишеней должно становиться больше.");
            Assert.GreaterOrEqual(last.minAccuracy, first.minAccuracy, "Требования к точности должны расти.");
            Assert.GreaterOrEqual(last.maxConcurrent, first.maxConcurrent, "Активных мишеней должно быть больше.");
        }

        [Test]
        public void Levels_HaveOrderedStarThresholds() {
            foreach (LevelEntity level in _database.levels) {
                Assert.Greater(level.scoreTwoStars, level.scoreOneStar, $"{level.name}: пороги должны возрастать.");
                Assert.Greater(level.scoreThreeStars, level.scoreTwoStars, $"{level.name}: пороги должны возрастать.");
                Assert.GreaterOrEqual(level.targetCount, 1);
                Assert.Greater(level.duration, 0f);
            }
        }

        [Test]
        public void MovingLevels_ActuallyMove() {
            foreach (LevelEntity level in _database.levels) {
                if (level.type == LevelType.Moving)
                    Assert.AreNotEqual(TargetMotionKind.None, level.motion, $"{level.name}: мишень должна двигаться.");
            }
        }

        [Test]
        public void OnlyVanishingLevels_HaveLifetime() {
            foreach (LevelEntity level in _database.levels) {
                bool mustVanish = level.type is LevelType.Vanishing or LevelType.Combined;

                if (mustVanish)
                    Assert.Greater(level.targetLifetime, 0f, $"{level.name}: нужна конечная жизнь мишени.");
                else
                    Assert.AreEqual(0f, level.targetLifetime, 0.001f,
                        $"{level.name}: в статичном и движущемся испытании мишень живёт до поражения.");
            }
        }

        [Test]
        public void VanishingLevels_HaveLifetime() {
            foreach (LevelEntity level in _database.levels) {
                if (level.type == LevelType.Vanishing)
                    Assert.Greater(level.targetLifetime, 0f, $"{level.name}: нужна конечная жизнь мишени.");
            }
        }

        /// <summary>
        ///     Ширина задаётся углом от взгляда, а не в метрах: одна и та же ширина
        ///     на 5 м и на 10 м занимает вдвое разный кусок экрана. Уровень, ушедший
        ///     дальше 30° в сторону, уже не попадает в кадр — до мишени у края
        ///     приходится доворачивать, и в исчезающих испытаниях она не доживает.
        /// </summary>
        [Test]
        public void SpawnArea_FitsInsideViewArc() {
            foreach (LevelEntity level in _database.levels) {
                float depth = Mathf.Max(0.1f, level.spawnCenter.z);
                float angle = Mathf.Atan2(level.spawnExtents.x, depth) * Mathf.Rad2Deg;

                Assert.Less(angle, 30f,
                    $"{level.name}: стена целей уходит на {angle:0.#}° в сторону от взгляда.");
            }
        }

        /// <summary>
        ///     Полоса целей держится в верхней четверти кадра. Высота игровых камер
        ///     в проекте — 78° по вертикали, половина этого 39°, и мишень,
        ///     ушедшая к этой границе, заставляет задирать камеру вверх.
        /// </summary>
        [Test]
        public void SpawnArea_StaysNearEyeLevel() {
            // Высота камеры продублирована числом: сцена Game.unity собирается руками.
            const float cameraEyeHeight = 1.666f;
            const float verticalHalfFov = 39f;

            foreach (LevelEntity level in _database.levels) {
                float depth = Mathf.Max(0.1f, level.spawnCenter.z);
                float top = level.spawnCenter.y + level.spawnExtents.y;
                float angle = Mathf.Atan2(top - cameraEyeHeight, depth) * Mathf.Rad2Deg;

                Assert.Less(angle, verticalHalfFov * 0.3f,
                    $"{level.name}: верхняя мишень на {angle:0.#}° выше линии взгляда, " +
                    "прицел приходится задирать вверх.");
            }
        }

        /// <summary>
        ///     Нижняя граница области не должна уходить в пол. Высота пола арены
        ///     продублирована числом: сцена Game.unity собирается руками, и редакторной
        ///     сборки в тестах нет.
        /// </summary>
        [Test]
        public void SpawnArea_StaysAboveFloor() {
            const float arenaFloorTop = 0.05f;

            foreach (LevelEntity level in _database.levels) {
                float bottom = level.spawnCenter.y - level.spawnExtents.y;

                Assert.Greater(bottom, arenaFloorTop,
                    $"{level.name}: нижняя граница области появления ушла в пол (y = {bottom:0.##}).");

                Assert.Greater(bottom - level.targetSize * 0.5f, arenaFloorTop,
                    $"{level.name}: мишень в нижней точке области режется о пол.");
            }
        }

        [Test]
        public void TrainingLevels_HaveWhiteTargets() {
            // Спрайт мишени белый, и окрашивание тренировочной зоны тоже белое:
            // иначе цвет просто заливал кольца и мишень читалась как оранжевый круг.
            foreach (LevelEntity level in _database.levels.Where(l => l.zone == LevelZone.Training)) {
                Assert.AreEqual(1f, level.targetColor.r, 0.02f,
                    $"Уровень «{level.title}»: мишень должна оставаться белой по каналу R.");
                Assert.AreEqual(1f, level.targetColor.g, 0.02f,
                    $"Уровень «{level.title}»: мишень должна оставаться белой по каналу G.");
                Assert.AreEqual(1f, level.targetColor.b, 0.02f,
                    $"Уровень «{level.title}»: мишень должна оставаться белой по каналу B.");
            }
        }

        [Test]
        public void OtherZones_KeepColoredTargets() {
            // Остальные зоны различаются цветом, иначе игрок не видит тип испытания.
            foreach (LevelEntity level in _database.levels.Where(l => l.zone != LevelZone.Training)) {
                Assert.Less(level.targetColor.grayscale, 0.9f,
                    $"Уровень «{level.title}»: мишень должна оставаться цветной, а не белой.");
            }
        }

        [Test]
        public void Weapons_AreBalanced() {
            foreach (WeaponEntity weapon in _database.weapons) {
                Assert.Greater(weapon.magazineSize, 0);
                Assert.Greater(weapon.reloadTime, 0f);
                Assert.Greater(weapon.scoreMultiplier, 0f);
                Assert.Greater(weapon.pellets, 0);
            }
        }

        [Test]
        public void Weapons_KeepTheirOwnClass() {
            // Ассет, у которого потерялась ссылка на скрипт наследника (переименование,
            // перенос класса в редакторную сборку), молча откатился бы к WeaponEntity.
            foreach (WeaponEntity weapon in _database.weapons) {
                Assert.AreNotEqual(typeof(WeaponEntity), weapon.GetType(),
                    $"{weapon.id}: ассет должен быть экземпляром класса этого оружия.");

                WeaponEntity fresh = (WeaponEntity)ScriptableObject.CreateInstance(weapon.GetType());

                try {
                    Assert.AreEqual(weapon.id, fresh.id,
                        $"{weapon.GetType().Name} создаёт оружие с другим id, чем у его ассета.");
                }
                finally {
                    Object.DestroyImmediate(fresh);
                }
            }
        }

        [Test]
        public void Upgrades_HaveGrowingCost() {
            foreach (UpgradeEntity upgrade in _database.upgrades) {
                Assert.Greater(upgrade.EffectiveMaxLevel, 0, $"{upgrade.id}: нужен хотя бы один уровень.");

                for (int level = 1; level < upgrade.costs.Length; level++) {
                    Assert.Greater(upgrade.costs[level], upgrade.costs[level - 1],
                        $"{upgrade.id}: стоимость должна расти.");
                }
            }
        }

        [Test]
        public void Progress_RoundTripsThroughDisk() {
            byte[] backup = ReadSaveOrNull();

            try {
                ProgressManager.ResetAll();
                ProgressManager.AddCredits(750);
                ProgressManager.SetUpgradeLevel("spread", 3);
                ProgressManager.SelectWeapon("rifle");
                ProgressManager.Save();

                Assert.AreEqual(750, ProgressManager.Credits);
                Assert.AreEqual(3, ProgressManager.UpgradeLevel("spread"));

                ProgressManager.ResetAll();

                Assert.AreEqual(0, ProgressManager.Credits, "Сброс должен очищать прогресс.");
                Assert.IsNotNull(ProgressManager.Data, "После сброса данные должны остаться валидными.");
            }
            finally {
                Restore(backup);
            }
        }

        [Test]
        public void LevelUnlock_FollowsPreviousResult() {
            byte[] backup = ReadSaveOrNull();

            try {
                ProgressManager.ResetAll();

                LevelEntity first = _database.FindLevel(1);
                LevelEntity second = _database.FindLevel(2);
                LevelEntity third = _database.FindLevel(3);

                Assert.IsTrue(ProgressManager.IsUnlocked(first), "Первый уровень открыт всегда.");
                Assert.IsFalse(ProgressManager.IsUnlocked(second), "Второй уровень закрыт до прохождения первого.");

                ProgressManager.RecordResult(first, 900, 2, 80f, 30f, 9);

                Assert.IsTrue(ProgressManager.IsUnlocked(second));
                Assert.IsFalse(ProgressManager.IsUnlocked(third));
            }
            finally {
                Restore(backup);
            }
        }

        [Test]
        public void BestResults_NeverDegrade() {
            byte[] backup = ReadSaveOrNull();

            try {
                ProgressManager.ResetAll();
                LevelEntity level = _database.FindLevel(1);

                ProgressManager.RecordResult(level, 1200, 3, 90f, 25f, 15);
                ProgressManager.RecordResult(level, 300, 1, 20f, 60f, 2);

                Assert.AreEqual(1200, ProgressManager.BestScoreFor(1));
                Assert.AreEqual(3, ProgressManager.StarsFor(1));
                Assert.AreEqual(90f, ProgressManager.AccuracyFor(1), 0.01f);
            }
            finally {
                Restore(backup);
            }
        }

        private static byte[] ReadSaveOrNull() {
            return File.Exists(ProgressManager.SavePath) ? File.ReadAllBytes(ProgressManager.SavePath) : null;
        }

        private static void Restore(byte[] backup) {
            if (backup == null) {
                ProgressStore.Delete();
            }
            else {
                File.WriteAllBytes(ProgressManager.SavePath, backup);
            }
        }
    }
}