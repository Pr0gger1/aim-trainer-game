using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace AimTrainer.UI {
    /// <summary>
    ///     Вид через оптику на весь экран: картинка прицела остаётся квадратной
    ///     и стоит по центру, а лишнее место по бокам закрашено чёрным.
    /// </summary>
    /// <remarks>
    ///     <see cref="Image" />, растянутый на экран, делает круг линзы овалом, а с
    ///     Preserve Aspect оставляет по бокам прозрачные поля, через которые видна
    ///     сцена. Боковые полосы входят в тот же меш, что и прицел, и берут цвет
    ///     с края спрайта: края непрозрачно-чёрные. Поэтому полосы подстраиваются
    ///     под любое соотношение сторон без отдельных объектов, а всё рисуется
    ///     одним вызовом.
    /// </remarks>
    [RequireComponent(typeof(CanvasRenderer))]
    public class ScopeOverlay : MaskableGraphic {
        [SerializeField] private Sprite sprite;

        public override Texture mainTexture => sprite ? sprite.texture : base.mainTexture;

        protected override void OnPopulateMesh(VertexHelper vh) {
            vh.Clear();

            if (!sprite) {
                return;
            }

            Rect area = GetPixelAdjustedRect();
            float side = Mathf.Min(area.width, area.height);
            Rect lens = new Rect(area.center - Vector2.one * (side / 2f), Vector2.one * side);

            Vector4 uv = DataUtility.GetOuterUV(sprite);
            AddQuad(vh, lens, uv);

            // Берём центр углового текселя, а не сам угол: на границе текселя
            // билинейная фильтрация подмешала бы соседей из атласа, если спрайт в него попадёт.
            Vector2 texel = new Vector2(0.5f / sprite.texture.width, 0.5f / sprite.texture.height);
            Vector4 edge = new Vector4(uv.x + texel.x, uv.y + texel.y, uv.x + texel.x, uv.y + texel.y);

            if (area.width > area.height) {
                AddQuad(vh, Rect.MinMaxRect(area.xMin, area.yMin, lens.xMin, area.yMax), edge);
                AddQuad(vh, Rect.MinMaxRect(lens.xMax, area.yMin, area.xMax, area.yMax), edge);
            } else if (area.height > area.width) {
                AddQuad(vh, Rect.MinMaxRect(area.xMin, area.yMin, area.xMax, lens.yMin), edge);
                AddQuad(vh, Rect.MinMaxRect(area.xMin, lens.yMax, area.xMax, area.yMax), edge);
            }
        }

        private void AddQuad(VertexHelper vh, Rect rect, Vector4 uv) {
            int first = vh.currentVertCount;

            vh.AddVert(new Vector3(rect.xMin, rect.yMin), color, new Vector4(uv.x, uv.y));
            vh.AddVert(new Vector3(rect.xMin, rect.yMax), color, new Vector4(uv.x, uv.w));
            vh.AddVert(new Vector3(rect.xMax, rect.yMax), color, new Vector4(uv.z, uv.w));
            vh.AddVert(new Vector3(rect.xMax, rect.yMin), color, new Vector4(uv.z, uv.y));

            vh.AddTriangle(first, first + 1, first + 2);
            vh.AddTriangle(first + 2, first + 3, first);
        }
    }
}
