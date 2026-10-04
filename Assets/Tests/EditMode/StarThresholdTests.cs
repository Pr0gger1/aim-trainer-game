using System.Collections.Generic;
using AimTrainer.Data;
using AimTrainer.Scoring;
using AimTrainer.Upgrades;
using NUnit.Framework;
using UnityEngine;

namespace AimTrainer.Tests.EditMode
{
    /// <summary>
    /// Проверка проходимости: идеальная игра должна приносить звёзды на каждом уровне.
    /// Пороги звёзд задаёт генератор, поэтому расхождение с начислением очков
    /// делает уровень незачтённым — это и ловит тест.
    /// </summary>
    public sealed class StarThresholdTests
    {
        private GameDatabase _database;

        [SetUp]
        public void Load() =>
            _database = Resources.Load<GameDatabase>("Config/GameDatabase");

        private WeaponDefinition Pistol()
        {
            var weapon = ScriptableObject.CreateInstance<WeaponDefinition>();
            weapon.id = "pistol";
            weapon.displayName = "Пистолет";
            weapon.magazineSize = 12;
            weapon.reloadTime = 1.1f;
            weapon.spreadDegrees = 0f;
            weapon.pellets = 1;
            weapon.scoreMultiplier = 1f;
            return weapon;
        }

        /// <summary>Идеальная попытка: все мишени поражены, промахов нет.</summary>
        private static LevelResult PlayPerfectly(LevelDefinition level, WeaponDefinition weapon)
        {
            var score = new ScoreManager(level, weapon, UpgradeModifiers.None);

            for (int i = 0; i < level.targetCount; i++)
            {
                score.RegisterShot();
                score.RegisterHit();
            }

            // Оставшееся время считается бонусом: берём половину длительности.
            score.ApplyCompletionBonuses(level.duration * 0.5f);
            return score.BuildResult(level.duration * 0.5f, level.duration * 0.5f);
        }

        [Test]
        public void PerfectRun_EarnsThreeStarsOnEveryLevel()
        {
            foreach (LevelDefinition level in _database.SortedLevels)
            {
                LevelResult result = PlayPerfectly(level, Pistol());

                Assert.GreaterOrEqual(result.stars, 3,
                    $"{level.name}: идеальная попытка дала {result.stars} звёзд " +
                    $"(счёт {result.score}, пороги {level.scoreOneStar}/{level.scoreTwoStars}/{level.scoreThreeStars}).");
            }
        }

        [Test]
        public void PerfectRun_EarnsAtLeastOneStarWithEveryWeapon()
        {
            foreach (WeaponDefinition weapon in _database.weapons)
            {
                if (weapon == null)
                    continue;

                foreach (LevelDefinition level in _database.SortedLevels)
                {
                    LevelResult result = PlayPerfectly(level, weapon);

                    Assert.GreaterOrEqual(result.stars, 1,
                        $"{level.name} + {weapon.displayName}: счёт {result.score} " +
                        $"не дотянул до одной звезды ({level.scoreOneStar}).");
                }
            }
        }

        [Test]
        public void LevelOne_PerfectRunDetails()
        {
            LevelDefinition level = _database.FindLevel(1);
            LevelResult result = PlayPerfectly(level, Pistol());

            Assert.AreEqual(level.targetCount, result.hits);
            Assert.AreEqual(100f, result.accuracy, 0.01f);
            Assert.Greater(result.score, level.scoreOneStar);
            Assert.GreaterOrEqual(level.minAccuracy, 0f);
        }

        /// <summary>
        /// Порог зачёта не должен превышать счёт за половину мишеней:
        /// иначе уровень требует почти идеальной игры.
        /// </summary>
        [Test]
        public void FirstStar_IsReachableWithAboutHalfTheTargets()
        {
            foreach (LevelDefinition level in _database.SortedLevels)
            {
                int half = Mathf.Max(1, level.targetCount / 2);

                var score = new ScoreManager(level, Pistol(), UpgradeModifiers.None);
                for (int i = 0; i < half; i++)
                {
                    score.RegisterShot();
                    score.RegisterHit();
                }

                score.ApplyCompletionBonuses(level.duration * 0.5f);
                LevelResult result = score.BuildResult(level.duration * 0.5f, level.duration * 0.5f);

                Assert.GreaterOrEqual(result.stars, 1,
                    $"{level.name}: половины мишеней ({half} из {level.targetCount}) не хватает " +
                    $"на одну звезду — счёт {result.score} при пороге {level.scoreOneStar}.");
            }
        }
    }
}