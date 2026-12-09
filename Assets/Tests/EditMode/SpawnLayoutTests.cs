using System;
using System.Collections.Generic;
using AimTrainer.Gameplay.Targets;
using NUnit.Framework;
using UnityEngine;

namespace AimTrainer.Tests.EditMode {
    /// <summary>
    ///     Геометрия расстановки мишеней. Раньше она жила внутри
    ///     <c>TargetManager</c> и проверялась только запуском сцены: границы
    ///     области, минимальный зазор и порядок слотов приходилось ждать
    ///     в реальном времени.
    /// </summary>
    public sealed class SpawnLayoutTests {
        private const float Tolerance = 0.001f;

        [Test]
        public void AxisSlots_FitsWholeStepsInsideExtent() {
            // От -5 до 5 шагом 2: позиции -5, -3, -1, 1, 3, 5.
            Assert.AreEqual(6, SpawnLayout.AxisSlots(5f, 2f));
        }

        [Test]
        public void AxisSlots_ReturnsSingleSlotForZeroSpacing() {
            Assert.AreEqual(1, SpawnLayout.AxisSlots(5f, 0f),
                "Без шага вдоль оси помещается одна позиция.");
        }

        [Test]
        public void SlotStep_DoesNotPushSlotsOutsideArea() {
            // Три позиции на области от -4 до 4: шаг 4 дал бы крайние на ±4,
            // а шаг больше четырёх вынес бы их за границу.
            Assert.AreEqual(4f, SpawnLayout.SlotStep(3, 4f, 6f), Tolerance);
        }

        [Test]
        public void SlotStep_KeepsComfortableSpacingWhenItFits() {
            Assert.AreEqual(2f, SpawnLayout.SlotStep(3, 10f, 2f), Tolerance);
        }

        [Test]
        public void MinimumSpacing_AccountsForTargetDiameter() {
            Assert.AreEqual(1.5f, SpawnLayout.MinimumSpacing(0.5f, 1.5f), Tolerance,
                "Мишень не должна стоять ближе собственного диаметра.");
            Assert.AreEqual(2f, SpawnLayout.MinimumSpacing(2f, 1.5f), Tolerance);
        }

        [Test]
        public void FitSpacing_ShrinksUntilAllTargetsFit() {
            // Широкий комфортный шаг не вмещает сотню целей на маленьком поле,
            // поэтому раскладка обязана ужаться до минимального зазора.
            Vector3 extents = new Vector3(2f, 2f, 0.5f);
            float spacing = SpawnLayout.FitSpacing(extents, 100, 1f);

            Assert.GreaterOrEqual(spacing, 1f, "Шаг не должен стать меньше минимального зазора.");
            Assert.Less(spacing, SpawnLayout.SpacingBand,
                "На тесном поле комфортный шаг обязан ужаться.");
        }

        [Test]
        public void BuildStaticSlots_ReturnsRequestedCountInsideArea() {
            Bounds area = new Bounds(Vector3.zero, new Vector3(10f, 6f, 1f));
            Vector3[] slots = SpawnLayout.BuildStaticSlots(area, 6, 1f, new System.Random(7));

            Assert.AreEqual(6, slots.Length);

            foreach (Vector3 slot in slots) {
                Assert.IsTrue(area.Contains(slot), $"Слот {slot} вышел за пределы области появления.");
            }
        }

        [Test]
        public void BuildStaticSlots_KeepsMinimumDistanceBetweenTargets() {
            Bounds area = new Bounds(Vector3.zero, new Vector3(12f, 8f, 1f));
            Vector3[] slots = SpawnLayout.BuildStaticSlots(area, 8, 1f, new System.Random(3));

            for (int i = 0; i < slots.Length; i++) {
                for (int j = i + 1; j < slots.Length; j++) {
                    Assert.GreaterOrEqual(Vector3.Distance(slots[i], slots[j]), 1f,
                        "Мишени не должны накладываться друг на друга.");
                }
            }
        }

        [Test]
        public void BuildStaticSlots_IsDeterministicForSameSeed() {
            Bounds area = new Bounds(Vector3.zero, new Vector3(8f, 6f, 1f));

            Vector3[] first = SpawnLayout.BuildStaticSlots(area, 5, 1f, new System.Random(11));
            Vector3[] second = SpawnLayout.BuildStaticSlots(area, 5, 1f, new System.Random(11));

            CollectionAssert.AreEqual(first, second, "Одинаковое зерно должно давать одинаковый порядок.");
        }

        [Test]
        public void ChoosePosition_FirstTargetStaysNearCenter() {
            List<Vector3> alive = new List<Vector3>();
            float requestedSpread = -1f;

            Vector3 chosen = SpawnLayout.ChoosePosition(alive, Vector3.zero, 1f, spread => {
                requestedSpread = spread;
                return new Vector3(spread, 0f, 0f);
            });

            Assert.AreEqual(SpawnLayout.FirstTargetSpread, requestedSpread, Tolerance,
                "Первая мишень не должна появляться у самого края поля.");
            Assert.AreEqual(SpawnLayout.FirstTargetSpread, chosen.x, Tolerance);
        }

        [Test]
        public void ChoosePosition_PrefersPointNearClusterButNotTooClose() {
            List<Vector3> alive = new List<Vector3> { new Vector3(-3f, 0f, 0f) };
            int call = 0;

            // Первый вариант липнет к живой мишени, второй — на комфортном
            // расстоянии, третий ещё ближе к центру группы. Выбрать надо третий.
            Vector3 chosen = SpawnLayout.ChoosePosition(alive, Vector3.zero, 1f, _ => {
                call++;

                return call switch {
                    1 => new Vector3(-2.8f, 0f, 0f),
                    2 => new Vector3(2f, 0f, 0f),
                    _ => new Vector3(1.2f, 0f, 0f)
                };
            });

            Assert.AreEqual(new Vector3(1.2f, 0f, 0f), chosen,
                "Из безопасных точек выбирается ближайшая к группе.");
        }

        [Test]
        public void ChoosePosition_FallsBackToFarthestWhenEverythingIsTooClose() {
            List<Vector3> alive = new List<Vector3> { Vector3.zero };
            int call = 0;

            Vector3 chosen = SpawnLayout.ChoosePosition(alive, Vector3.zero, 5f, _ => {
                call++;
                return new Vector3(call * 0.1f, 0f, 0f);
            });

            // Все варианты ближе пяти единиц: остаётся самый далёкий из них.
            Assert.AreEqual(0.1f * SpawnLayout.PositionSearchAttempts, chosen.x, Tolerance);
        }
    }
}
