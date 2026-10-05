using UnityEngine;

namespace AimTrainer.UI.Components {
     /// <summary>
    ///     Декларативный узел интерфейса. Каждый метод возвращает тот же тип узла,
    ///     поэтому описание элемента читается как одна спецификация:
    ///     <c>row.Text("Title", text).Font(28, color).Bold().At(UiEdge.MiddleLeft, 48, 66).Size(540, 46)</c>
    /// </summary>
    public abstract class UiNode<TSelf> where TSelf : UiNode<TSelf> {
        protected UiNode(RectTransform rect) => Rect = rect;

        public RectTransform Rect { get; }

        public GameObject GameObject => Rect.gameObject;

        protected TSelf Self => (TSelf)this;

        /// <summary>Привязывает элемент к краю или центру родителя.</summary>
        public TSelf At(UiEdge edge, float x = 0f, float y = 0f) {
            switch (edge) {
                case UiEdge.StretchTop:
                    Rect.anchorMin = new Vector2(0f, 1f);
                    Rect.anchorMax = new Vector2(1f, 1f);
                    Rect.pivot = new Vector2(0.5f, 1f);
                    Rect.offsetMin = new Vector2(x, Rect.offsetMin.y);
                    Rect.offsetMax = new Vector2(-x, Rect.offsetMax.y);
                    Rect.anchoredPosition = new Vector2(0f, y);
                    break;

                case UiEdge.StretchAll:
                    Rect.anchorMin = Vector2.zero;
                    Rect.anchorMax = Vector2.one;
                    Rect.offsetMin = new Vector2(x, y);
                    Rect.offsetMax = new Vector2(-x, -y);
                    break;

                default:
                    Vector2 point = AnchorPoint(edge);
                    Rect.anchorMin = point;
                    Rect.anchorMax = point;
                    Rect.pivot = point;
                    Rect.anchoredPosition = new Vector2(x, y);
                    break;
            }

            return Self;
        }

        /// <summary>Задаёт размер. У растянутых по оси элементов размер этой оси не влияет.</summary>
        public TSelf Size(float width, float height) {
            bool widthStretched = !Mathf.Approximately(Rect.anchorMin.x, Rect.anchorMax.x);
            bool heightStretched = !Mathf.Approximately(Rect.anchorMin.y, Rect.anchorMax.y);

            Rect.sizeDelta = new Vector2(
                widthStretched ? Rect.sizeDelta.x : width,
                heightStretched ? Rect.sizeDelta.y : height);

            return Self;
        }

        /// <summary>
        ///     Привязывает элемент к одной из N равных долей родителя по ширине.
        ///     Доли не пересекаются при любой ширине окна.
        /// </summary>
        public TSelf InColumn(int column, int columns = 3, float inset = 24f) {
            float left = column / (float)Mathf.Max(1, columns);
            float right = (column + 1) / (float)Mathf.Max(1, columns);

            Rect.anchorMin = new Vector2(left, Rect.anchorMin.y);
            Rect.anchorMax = new Vector2(right, Rect.anchorMax.y);
            Rect.pivot = new Vector2(0.5f, Rect.pivot.y);
            Rect.offsetMin = new Vector2(inset, Rect.offsetMin.y);
            Rect.offsetMax = new Vector2(-inset, Rect.offsetMax.y);

            return Self;
        }

        /// <summary>
        ///     Задаёт только вертикальную привязку, сохраняя горизонтальную.
        ///     Позволяет комбинировать <see cref="InColumn" /> с высотой и отступом.
        /// </summary>
        public TSelf VAlign(UiEdge edge, float y = 0f) {
            float v = VerticalAnchor(edge);

            Rect.anchorMin = new Vector2(Rect.anchorMin.x, v);
            Rect.anchorMax = new Vector2(Rect.anchorMax.x, v);
            Rect.pivot = new Vector2(Rect.pivot.x, v);
            Rect.anchoredPosition = new Vector2(Rect.anchoredPosition.x, y);

            return Self;
        }

        private static float VerticalAnchor(UiEdge edge) {
            switch (edge) {
                case UiEdge.TopLeft:
                case UiEdge.TopCenter:
                case UiEdge.TopRight:
                case UiEdge.StretchTop:
                    return 1f;

                case UiEdge.BottomLeft:
                case UiEdge.BottomCenter:
                case UiEdge.BottomRight:
                    return 0f;

                default:
                    return 0.5f;
            }
        }

        /// <summary>Помещает элемент в ячейку табличной сетки по её номеру.</summary>
        public TSelf AtCell(UiGrid grid, int index) {
            int column = index % grid.Columns;
            int row = index / grid.Columns;

            return At(UiEdge.MiddleLeft, grid.OriginX + column * grid.StepX, grid.OriginY - row * grid.StepY)
                .Size(grid.CellWidth, grid.CellHeight);
        }

        private static Vector2 AnchorPoint(UiEdge edge) {
            switch (edge) {
                case UiEdge.TopLeft: return new Vector2(0f, 1f);
                case UiEdge.TopCenter: return new Vector2(0.5f, 1f);
                case UiEdge.TopRight: return new Vector2(1f, 1f);

                case UiEdge.MiddleLeft: return new Vector2(0f, 0.5f);
                case UiEdge.Center: return new Vector2(0.5f, 0.5f);
                case UiEdge.MiddleRight: return new Vector2(1f, 0.5f);

                case UiEdge.BottomLeft: return Vector2.zero;
                case UiEdge.BottomCenter: return new Vector2(0.5f, 0f);
                case UiEdge.BottomRight: return new Vector2(1f, 0f);

                default: return Vector2.zero;
            }
        }
    }
}