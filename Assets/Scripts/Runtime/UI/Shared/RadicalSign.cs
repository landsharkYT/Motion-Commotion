using System;
using MotionCommotion.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MotionCommotion
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RadicalSign : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            var points = new[] { new Vector2(r.xMin, r.yMin + 8), new Vector2(r.xMin + 4, r.yMin + 3),
                                 new Vector2(r.xMax - 2, r.yMax), new Vector2(r.xMax, r.yMax) };
            for (int i = 1; i < points.Length; i++)
            {
                var a = points[i - 1];
                var b = points[i];
                var normal = new Vector2(-(b - a).y, (b - a).x).normalized * .65f;
                int first = mesh.currentVertCount;
                mesh.AddVert(a - normal, color, Vector2.zero);
                mesh.AddVert(a + normal, color, Vector2.zero);
                mesh.AddVert(b + normal, color, Vector2.zero);
                mesh.AddVert(b - normal, color, Vector2.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first, first + 2, first + 3);
            }
        }
    }
}
