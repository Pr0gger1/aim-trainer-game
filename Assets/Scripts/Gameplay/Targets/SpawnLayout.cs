using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace AimTrainer.Gameplay.Targets {
    /// <summary>
    ///     Геометрия расстановки мишеней: чистая математика без сцены.
    ///
    ///     Раньше двести строк раскладки жили внутри <c>TargetManager</c>
    ///     и проверялись только запуском сцены с ожиданием в реальном времени.
    ///     Здесь те же правила вызываются из EditMode-тестов, а менеджер
    ///     занимается только созданием и движением мишеней.
    /// </summary>
    public static class SpawnLayout {
        /// <summary>Сколько раз пробуем найти точку, не липнущую к соседям.</summary>
        public const int PositionSearchAttempts = 16;

        /// <summary>
        ///     Насколько мишени могут разойтись, если соседняя уже стоит, —
        ///     во столько раз больше минимальной дистанции.
        /// </summary>
        public const float SpacingBand = 1.6f;

        /// <summary>Насколько близко к центру группы считать попадание в цель.</summary>
        public const float ClusterTolerance = 0.5f;

        /// <summary>
        ///     Насколько далеко слот может сдвинуться при перемешивании сетки.
        ///     Небольшое окно держит порядок появления локальным: подряд идущие
        ///     мишени остаются рядом и не требуют доворота через всё поле.
        /// </summary>
        public const int ShuffleWindow = 2;

        /// <summary>
        ///     Насколько широко относительно центра поля раскидывается первая
        ///     мишень. Полную ширину использовать нельзя: в испытаниях на время
        ///     игрок не успевает довернуть от края и мишень исчезает, не дождавшись
        ///     выстрела.
        /// </summary>
        public const float FirstTargetSpread = 0.5f;

        /// <summary>
        ///     Минимальный зазор между мишенями. Диаметр учитывается, иначе
        ///     на мелких уровнях две цели встают друг на друга и одна не видна
        ///     за другой.
        /// </summary>
        public static float MinimumSpacing(float minTargetDistance, float targetSize) {
            return Mathf.Max(minTargetDistance, targetSize);
        }

        /// <summary>
        ///     Шаг сетки: комфортный, но не шире половины области — иначе блок
        ///     мишеней не поместится и крайние цели окажутся за краем арены.
        /// </summary>
        public static float SlotStep(int slotsOnAxis, float extent, float spacing) {
            if (slotsOnAxis <= 1)
                return 0f;

            return Mathf.Min(spacing, extent * 2f / (slotsOnAxis - 1));
        }

        /// <summary>Сколько позиций помещается вдоль оси при заданном шаге.</summary>
        public static int AxisSlots(float extent, float spacing) {
            if (spacing <= 0f)
                return 1;

            return Mathf.Max(1, Mathf.FloorToInt(extent * 2f / spacing) + 1);
        }

        /// <summary>
        ///     Шаг сетки, при котором в поле влезает нужное число позиций.
        ///     Ужимается от комфортного к минимальному зазору; если и этого мало,
        ///     позиции начинают повторяться по второму кругу — но на уровне
        ///     с одновременными мишенями это единственный выход.
        /// </summary>
        public static float FitSpacing(Vector3 extents, int count, float minimumSpacing) {
            float comfortable = minimumSpacing * SpacingBand;
            float floorStep = Mathf.Max(0.01f, minimumSpacing);
            float spacing = comfortable;

            while (spacing > floorStep) {
                int capacity = AxisSlots(extents.x, spacing) * AxisSlots(extents.y, spacing);

                if (capacity >= count)
                    return spacing;

                spacing = Mathf.Max(floorStep, spacing * 0.9f);
            }

            return spacing;
        }

        /// <summary>
        ///     Фиксированные позиции для статичных испытаний: сетка, перемешанная
        ///     в пределах окна, чтобы порядок появления менялся от попытки к попытке.
        /// </summary>
        public static Vector3[] BuildStaticSlots(Bounds area, int count, float minimumSpacing, Random random) {
            if (count <= 0)
                return Array.Empty<Vector3>();

            Vector3 extents = area.extents;
            float spacing = FitSpacing(extents, count, minimumSpacing);

            int columns = AxisSlots(extents.x, spacing);
            int rows = AxisSlots(extents.y, spacing);

            List<Vector3> slots = new List<Vector3>(Mathf.Min(count, columns * rows));
            float stepX = SlotStep(columns, extents.x, spacing);
            float stepY = SlotStep(rows, extents.y, spacing);

            for (int row = 0; row < rows; row++) {
                // Соседние слоты оказываются рядом, поэтому первые мишени
                // уровня не приходят из противоположных углов сетки. Порядок по
                // строкам давал на разрыве между рядами прыжок через всё поле.
                bool backwards = row % 2 == 1;

                for (int step = 0; step < columns; step++) {
                    if (slots.Count >= count)
                        break;

                    int column = backwards ? columns - 1 - step : step;

                    // Смещение от середины блока: сам блок центрируется в области,
                    // поэтому рядом с ним остаются поля и блок не уезжает в угол.
                    Vector3 offset = new Vector3(
                        -stepX * (column - (columns - 1) * 0.5f),
                        -stepY * (row - (rows - 1) * 0.5f),
                        0f);

                    slots.Add(area.center + offset);
                }
            }

            ShuffleWithinWindow(slots, random ?? new Random());

            return slots.ToArray();
        }

        /// <summary>
        ///     Перемешивание в пределах окна: порядок между попытками меняется,
        ///     но далеко разлетевшиеся слоты соседними не становятся — иначе
        ///     группа на экране снова рассыпалась бы по всему полю.
        /// </summary>
        private static void ShuffleWithinWindow(List<Vector3> slots, Random random) {
            for (int i = slots.Count - 1; i > 0; i--) {
                int from = Mathf.Max(0, i - ShuffleWindow);
                int j = random.Next(from, i + 1);
                (slots[i], slots[j]) = (slots[j], slots[i]);
            }
        }

        /// <summary>
        ///     Выбирает точку для новой мишени: подальше от живых, но поближе
        ///     к центру группы, чтобы появлялись рядом и не требовали доворота
        ///     через всё поле.
        /// </summary>
        /// <param name="alive">Позиции живых мишеней.</param>
        /// <param name="cluster">Середина группы.</param>
        /// <param name="minimumSpacing">Минимальный зазор между мишенями.</param>
        /// <param name="randomPosition">Генератор точки области; аргумент — сужение к центру.</param>
        public static Vector3 ChoosePosition(IReadOnlyList<Vector3> alive, Vector3 cluster,
            float minimumSpacing, Func<float, Vector3> randomPosition) {
            if (alive == null || alive.Count == 0)
                return randomPosition(FirstTargetSpread);

            Vector3 best = randomPosition(1f);
            float bestScore = float.MaxValue;

            Vector3 fallback = best;
            float fallbackDistance = -1f;

            for (int attempt = 0; attempt < PositionSearchAttempts; attempt++) {
                Vector3 candidate = attempt == 0 ? best : randomPosition(1f);
                float distance = NearestDistance(alive, candidate);

                // Слипшиеся варианты отбрасываем: сначала нужно разойтись.
                if (distance < minimumSpacing) {
                    if (distance > fallbackDistance) {
                        fallbackDistance = distance;
                        fallback = candidate;
                    }

                    continue;
                }

                // Из оставшихся берём самую близкую к уже стоящим.
                float score = Vector3.Distance(candidate, cluster);

                if (score < bestScore) {
                    bestScore = score;
                    best = candidate;
                }

                if (bestScore <= ClusterTolerance)
                    break;
            }

            return bestScore < float.MaxValue ? best : fallback;
        }

        private static float NearestDistance(IReadOnlyList<Vector3> positions, Vector3 point) {
            float nearest = float.MaxValue;

            for (int i = 0; i < positions.Count; i++)
                nearest = Mathf.Min(nearest, Vector3.Distance(point, positions[i]));

            return nearest;
        }
    }
}
