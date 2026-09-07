#nullable enable
using UnityEngine;
using UnityEngine.UI;

namespace SwitchControllerVisualizer.App.KeyDisplay
{
    /*
        キーディスプレイのグリフはスプライトを持たずコードで描く。
        外部アセットに依存せず、色やサイズを設定から自由に変えられるようにするため。
    */
    public sealed class CircleGraphic : MaskableGraphic
    {
        [Range(3, 96)] public int Segments = 48;
        /// 0 なら塗りつぶし、 0 より大きいと円環 ( 線幅の割合 0-1 )
        [Range(0f, 1f)] public float RingWidth;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            var rect = GetPixelAdjustedRect();
            var center = rect.center;
            var radius = Mathf.Min(rect.width, rect.height) * 0.5f;
            if (radius <= 0f) { return; }

            var segments = Mathf.Max(3, Segments);
            var step = Mathf.PI * 2f / segments;

            if (RingWidth <= 0f)
            {
                vh.AddVert(center, color, new Vector2(0.5f, 0.5f));
                for (var i = 0; i <= segments; i += 1)
                {
                    var angle = step * i;
                    var point = center + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
                    vh.AddVert(point, color, new Vector2(0.5f, 0.5f));
                }
                for (var i = 1; i <= segments; i += 1) { vh.AddTriangle(0, i, i + 1); }
                return;
            }

            var innerRadius = Mathf.Max(0f, radius * (1f - Mathf.Clamp01(RingWidth)));
            for (var i = 0; i <= segments; i += 1)
            {
                var angle = step * i;
                var direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                vh.AddVert(center + direction * innerRadius, color, new Vector2(0.5f, 0.5f));
                vh.AddVert(center + direction * radius, color, new Vector2(0.5f, 0.5f));
            }
            for (var i = 0; i < segments; i += 1)
            {
                var index = i * 2;
                vh.AddTriangle(index, index + 1, index + 3);
                vh.AddTriangle(index, index + 3, index + 2);
            }
        }
    }

    /*
        上向きの矢印。方向は RectTransform の回転で表す。
    */
    public sealed class ArrowGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            var rect = GetPixelAdjustedRect();
            var size = Mathf.Min(rect.width, rect.height);
            if (size <= 0f) { return; }
            var center = rect.center;
            var half = size * 0.5f;

            var uv = new Vector2(0.5f, 0.5f);

            // 矢の頭
            AddVert(vh, center, half, 0f, 1f, uv);
            AddVert(vh, center, half, -0.62f, 0.12f, uv);
            AddVert(vh, center, half, 0.62f, 0.12f, uv);
            vh.AddTriangle(0, 1, 2);

            // 軸
            AddVert(vh, center, half, -0.26f, 0.18f, uv);
            AddVert(vh, center, half, 0.26f, 0.18f, uv);
            AddVert(vh, center, half, 0.26f, -0.95f, uv);
            AddVert(vh, center, half, -0.26f, -0.95f, uv);
            vh.AddTriangle(3, 4, 5);
            vh.AddTriangle(3, 5, 6);
        }

        void AddVert(VertexHelper vh, Vector2 center, float half, float x, float y, Vector2 uv)
            => vh.AddVert(center + new Vector2(x * half, y * half), color, uv);
    }
}
