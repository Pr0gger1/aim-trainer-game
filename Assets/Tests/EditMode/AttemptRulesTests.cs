using AimTrainer.Core;
using NUnit.Framework;

namespace AimTrainer.Tests.EditMode {
    /// <summary>
    ///     Правила завершения попытки. Проверяются отдельно от сцены:
    ///     раньше решение жило в <c>LevelManager.Update</c>, и каждое условие
    ///     требовало запуска игры с оружием и мишенями.
    /// </summary>
    public sealed class AttemptRulesTests {
        [Test]
        public void IsFinished_WhenTimeRanOut() {
            Assert.IsTrue(AttemptRules.IsFinished(0f, false, false, 3),
                "Время вышло — попытка закончена, даже если мишени остались.");

            Assert.IsTrue(AttemptRules.IsFinished(-1f, false, false, 0));
        }

        [Test]
        public void IsFinished_WhenAllTargetsResolved() {
            Assert.IsTrue(AttemptRules.IsFinished(10f, true, false, 0),
                "Все мишени поражены — ждать таймера незачем.");
        }

        [Test]
        public void IsFinished_WhenOutOfAmmoAndNoTargetsLeft() {
            Assert.IsTrue(AttemptRules.IsFinished(10f, false, true, 0),
                "Патроны кончились и цели не осталось — попытка закончена.");
        }

        [Test]
        public void NotFinished_WhileTargetsRemain() {
            Assert.IsFalse(AttemptRules.IsFinished(10f, false, true, 1),
                "Патроны кончились, но мишень ещё висит — её можно дождаться.");
        }

        [Test]
        public void NotFinished_WhileTimeAndTargetsRemain() {
            Assert.IsFalse(AttemptRules.IsFinished(10f, false, false, 2));
        }
    }
}
