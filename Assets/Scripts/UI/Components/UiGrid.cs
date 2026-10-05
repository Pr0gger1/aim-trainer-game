using UnityEngine;

namespace AimTrainer.UI.Components {
    /// <summary>Описание ячейки табличной сетки: позиция вычисляется по номеру.</summary>
    public readonly struct UiGrid {
        private UiGrid(int columns, float originX, float originY,
            float cellWidth, float cellHeight, float stepX, float stepY) {
            Columns = Mathf.Max(1, columns);
            OriginX = originX;
            OriginY = originY;
            CellWidth = cellWidth;
            CellHeight = cellHeight;
            StepX = stepX;
            StepY = stepY;
        }

        public int Columns { get; }
        public float OriginX { get; }
        public float OriginY { get; }
        public float CellWidth { get; }
        public float CellHeight { get; }
        public float StepX { get; }
        public float StepY { get; }

        /// <summary>Равномерная сетка: ячейки одинакового размера с заданным шагом.</summary>
        public static UiGrid Even(int columns, float originX, float originY,
            float cellWidth, float cellHeight, float stepX, float stepY) {
            return new UiGrid(columns, originX, originY, cellWidth, cellHeight, stepX, stepY);
        }
    }

}