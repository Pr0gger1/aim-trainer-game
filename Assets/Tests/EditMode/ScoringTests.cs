using AimTrainer.Data;
using AimTrainer.Gameplay.Scoring;
using AimTrainer.Gameplay.Targets;
using AimTrainer.Gameplay.Upgrades;
using AimTrainer.Scoring;
using NUnit.Framework;
using UnityEngine;

namespace AimTrainer.Tests.EditMode {
    /// <summary>Проверка игровых правил без запуска сцен.</summary>
    public sealed class ScoringTests {
        private static LevelEntity CreateLevel(LevelType type = LevelType.Static, int targetCount = 10,
            float targetSize = 0.8f) {
            LevelEntity level = ScriptableObject.CreateInstance<LevelEntity>();
            level.number = 1;
            level.type = type;
            level.targetCount = targetCount;
            level.targetSize = targetSize;
            level.baseTargetScore = 100;
            level.minAccuracy = 40f;
            level.scoreOneStar = 500;
            level.scoreTwoStars = 900;
            level.scoreThreeStars = 1400;
            return level;
        }

        private static WeaponEntity CreateWeapon(float scoreMultiplier = 1f) {
            WeaponEntity weapon = ScriptableObject.CreateInstance<WeaponEntity>();
            weapon.id = "test";
            weapon.scoreMultiplier = scoreMultiplier;
            weapon.magazineSize = 12;
            weapon.reloadTime = 1f;
            weapon.spreadDegrees = 0f;
            return weapon;
        }

        [Test]
        public void ComboMultiplier_GrowsWithStreak() {
            float atZero = ComboRules.MultiplierFor(0);
            float atThree = ComboRules.MultiplierFor(3);
            float atTen = ComboRules.MultiplierFor(10);

            Assert.AreEqual(1f, atZero, 0.001f, "Без серии множитель должен быть единицей.");
            Assert.Greater(atThree, atZero);
            Assert.Greater(atTen, atThree);
        }

        [Test]
        public void ComboMultiplier_BonusShiftsEveryStep() {
            float withoutBonus = ComboRules.MultiplierFor(10);
            float withBonus = ComboRules.MultiplierFor(10, 0.2f);

            Assert.AreEqual(withoutBonus + 0.2f, withBonus, 0.001f);
        }

        [Test]
        public void Accuracy_IsHitsOverShots() {
            ScoreManager score = new ScoreManager(CreateLevel(), CreateWeapon(), UpgradeModifiers.None);

            for (int i = 0; i < 3; i++)
                score.RegisterShot();

            for (int i = 0; i < 6; i++) {
                score.RegisterShot();
                score.RegisterHit();
            }

            // 6 попаданий из 9 выстрелов.
            Assert.AreEqual(6, score.Hits);
            Assert.AreEqual(9, score.Shots);
            Assert.AreEqual(6f / 9f * 100f, score.Accuracy, 0.01f);
        }

        [Test]
        public void Miss_BreaksCombo() {
            ScoreManager score = new ScoreManager(CreateLevel(), CreateWeapon(), UpgradeModifiers.None);

            for (int i = 0; i < 5; i++)
                score.RegisterHit();

            Assert.AreEqual(5, score.Combo.Current);

            score.RegisterMiss();
            Assert.AreEqual(0, score.Combo.Current, "Промах должен сбрасывать серию.");
            Assert.AreEqual(5, score.Combo.Best, "Лучшая серия сохраняется.");
        }

        [Test]
        public void Score_RisesWithComboAndBonuses() {
            ScoreManager score = new ScoreManager(CreateLevel(), CreateWeapon(), UpgradeModifiers.None);

            int firstHit = score.RegisterHit();
            for (int i = 0; i < 9; i++) score.RegisterHit();
            int tenthHit = score.LastHitPoints;

            Assert.Greater(tenthHit, firstHit, "Попадание в серии должно стоить дороже.");

            score.BonusScoreMultiplier = 2f;
            score.ComboBonus = 1f;
            int boosted = score.RegisterHit();

            Assert.Greater(boosted, tenthHit, "Бонусы должны увеличивать награду.");
        }

        [Test]
        public void StarEvaluator_RequiresScoreAndAccuracy() {
            LevelEntity level = CreateLevel();

            Assert.AreEqual(0, StarEvaluator.Evaluate(level, 400, 90f), "Мало очков — ноль звёзд.");
            Assert.AreEqual(0, StarEvaluator.Evaluate(level, 1000, 10f), "Малая точность — ноль звёзд.");
            Assert.AreEqual(1, StarEvaluator.Evaluate(level, 600, 90f));
            Assert.AreEqual(2, StarEvaluator.Evaluate(level, 1000, 90f));
            Assert.AreEqual(3, StarEvaluator.Evaluate(level, 1500, 90f));
        }

        [Test]
        public void Result_ReportsStarsFromFinalScore() {
            LevelEntity level = CreateLevel();
            ScoreManager score = new ScoreManager(level, CreateWeapon(), UpgradeModifiers.None);

            for (int i = 0; i < 20; i++) {
                score.RegisterShot();
                score.RegisterHit();
            }

            score.ApplyCompletionBonuses(0f);
            LevelResult result = score.BuildResult(30f, 0f);

            Assert.AreEqual(3, result.stars);
            Assert.IsTrue(result.passed);
            Assert.Greater(result.score, level.scoreThreeStars);
        }

        [Test]
        public void HitZones_PayMoreCloserToCenter() {
            float previous = float.MaxValue;

            for (int step = 0; step <= 100; step++) {
                float factor = ScoreManager.PrecisionFactorFor(step / 100f);
                Assert.LessOrEqual(factor, previous, $"Дальше от центра очков не может стать больше ({step}% радиуса).");
                previous = factor;
            }

            Assert.Greater(ScoreManager.PrecisionFactorFor(0f), 1f, "Попадание в центр должно стоить дороже среднего.");
            Assert.Less(ScoreManager.PrecisionFactorFor(1f), 1f, "Попадание по краю должно стоить дешевле среднего.");

            int bullseye = new ScoreManager(CreateLevel(), CreateWeapon(), UpgradeModifiers.None).RegisterHit(0f);
            int edge = new ScoreManager(CreateLevel(), CreateWeapon(), UpgradeModifiers.None).RegisterHit(1f);
            Assert.Greater(bullseye, edge, "Место попадания не дошло до начисления очков.");
        }

        /// <summary>
        ///     Пороги звёзд считаются без места попадания. Они честны, только пока
        ///     множитель зон в среднем по площади мишени равен единице: иначе правка
        ///     зон молча сделала бы звёзды недостижимыми или дармовыми.
        /// </summary>
        [Test]
        public void HitZones_AverageToOneOverTargetArea() {
            const int samples = 10000;
            float sum = 0f;

            for (int i = 0; i < samples; i++) {
                // Доля площади круга внутри радиуса r равна r², поэтому
                // равномерные по площади точки лежат на корне из равномерной доли.
                float offset = Mathf.Sqrt((i + 0.5f) / samples);
                sum += ScoreManager.PrecisionFactorFor(offset);
            }

            Assert.AreEqual(1f, sum / samples, 0.05f, "Средний множитель зон по площади мишени ушёл от единицы.");
        }

        /// <summary>
        ///     Удаление от центра меряется в плоскости рисунка. Точка на сферическом
        ///     коллайдере всегда лежит в радиусе от центра, а удаление луча от центра
        ///     при косом выстреле не совпадает с кольцами, которые видит игрок.
        /// </summary>
        [Test]
        public void Target_CenterOffset_MeasuresOnTargetFace() {
            GameObject instance = Object.Instantiate(Resources.Load<GameObject>(TargetManager.PrefabResourcePath));

            try {
                Target target = instance.GetComponent<Target>();
                Transform face = instance.transform;
                face.position = Vector3.zero;

                float half = target.Radius * 0.5f;
                Vector3 shooter = -face.forward * 5f;

                Assert.AreEqual(0f, target.CenterOffset(new Ray(shooter, face.forward)), 0.001f,
                    "Выстрел точно в центр.");
                Assert.AreEqual(0.5f, target.CenterOffset(new Ray(shooter + face.right * half, face.forward)), 0.001f,
                    "Выстрел на половине радиуса.");

                Vector3 aside = shooter + face.right * 3f;
                Vector3 point = face.right * half;
                Assert.AreEqual(0.5f, target.CenterOffset(new Ray(aside, point - aside)), 0.001f,
                    "Косой выстрел должен мериться по рисунку, а не по удалению луча.");

                Assert.AreEqual(1f, target.CenterOffset(new Ray(shooter + face.right * target.Radius * 3f, face.forward)),
                    0.001f, "За краем удаление не превышает радиуса.");
            }
            finally {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void TypeFactor_MakesHarderTestsWorthMore() {
            Assert.Greater(ScoreManager.TypeFactorFor(LevelType.Combined), ScoreManager.TypeFactorFor(LevelType.Static));
            Assert.Greater(ScoreManager.SizeFactorFor(0.3f), ScoreManager.SizeFactorFor(1f),
                "Маленькая мишень должна стоить дороже.");
        }
    }
}