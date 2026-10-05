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
            LevelDefinition first = _database.SortedLevels[0];
            LevelDefinition last = _database.SortedLevels[^1];

            Assert.Less(last.targetSize, first.targetSize, "Мишени должны уменьшаться.");
            Assert.GreaterOrEqual(last.targetCount, first.targetCount, "Мишеней должно становиться больше.");
            Assert.GreaterOrEqual(last.minAccuracy, first.minAccuracy, "Требования к точности должны расти.");
            Assert.GreaterOrEqual(last.maxConcurrent, first.maxConcurrent, "Активных мишеней должно быть больше.");
        }

        [Test]
        public void Levels_HaveOrderedStarThresholds() {
            foreach (LevelDefinition level in _database.levels) {
                Assert.Greater(level.scoreTwoStars, level.scoreOneStar, $"{level.name}: пороги должны возрастать.");
                Assert.Greater(level.scoreThreeStars, level.scoreTwoStars, $"{level.name}: пороги должны возрастать.");
                Assert.GreaterOrEqual(level.targetCount, 1);
                Assert.Greater(level.duration, 0f);
            }
        }

        [Test]
        public void MovingLevels_ActuallyMove() {
            foreach (LevelDefinition level in _database.levels) {
                if (level.type == LevelType.Moving)
                    Assert.AreNotEqual(TargetMotionKind.None, level.motion, $"{level.name}: мишень должна двигаться.");
            }
        }

        [Test]
        public void OnlyVanishingLevels_HaveLifetime() {
            foreach (LevelDefinition level in _database.levels) {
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
            foreach (LevelDefinition level in _database.levels) {
                if (level.type == LevelType.Vanishing)
                    Assert.Greater(level.targetLifetime, 0f, $"{level.name}: нужна конечная жизнь мишени.");
            }
        }

        [Test]
        public void TrainingLevels_HaveWhiteTargets() {
            // Спрайт мишени белый, и окрашивание тренировочной зоны тоже белое:
            // иначе цвет просто заливал кольца и мишень читалась как оранжевый круг.
            foreach (LevelDefinition level in _database.levels.Where(l => l.zone == LevelZone.Training)) {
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
            foreach (LevelDefinition level in _database.levels.Where(l => l.zone != LevelZone.Training)) {
                Assert.Less(level.targetColor.grayscale, 0.9f,
                    $"Уровень «{level.title}»: мишень должна оставаться цветной, а не белой.");
            }
        }

        [Test]
        public void Weapons_AreBalanced() {
            foreach (WeaponDefinition weapon in _database.weapons) {
                Assert.Greater(weapon.magazineSize, 0);
                Assert.Greater(weapon.reloadTime, 0f);
                Assert.Greater(weapon.scoreMultiplier, 0f);
                Assert.Greater(weapon.pellets, 0);
            }
        }

        [Test]
        public void Upgrades_HaveGrowingCost() {
            foreach (UpgradeDefinition upgrade in _database.upgrades) {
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

                LevelDefinition first = _database.FindLevel(1);
                LevelDefinition second = _database.FindLevel(2);
                LevelDefinition third = _database.FindLevel(3);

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
                LevelDefinition level = _database.FindLevel(1);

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

        // ─── Работа с файлом сохранения ───────────────────────────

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