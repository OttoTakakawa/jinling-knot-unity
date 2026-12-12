using System;
using UnityEngine;
using UnityEngine.UI;

namespace JinlingKnot
{
    // Project the fully tightened rope. Draw lower segments first at every intersection.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class KnotSilhouette : MaskableGraphic
    {
        static readonly Color Blue = new Color32(87, 174, 250, 255);
        static readonly Color Mint = new Color32(192, 255, 222, 255);
        static readonly Color Shadow = new Color32(30, 64, 119, 255);
        static readonly Color Gold = new Color32(255, 225, 158, 255);
        Vector2[] points;
        int[] order;
        Color32[] ink;

        public void SetRoute(KnotRoute route)
        {
            var distances = route.data.pullDistances;
            if (distances == null || distances.Length < 2) distances = route.data.distances;
            int count = distances.Length;
            points = new Vector2[count];
            order = new int[count - 1];
            ink = new Color32[count];
            var heights = new float[count];
            var depth = new float[order.Length];
            var min = Vector3.positiveInfinity;
            var max = Vector3.negativeInfinity;
            for (int i = 0; i < count; i++)
            {
                var p = route.Pull(distances[i], 1);
                points[i] = new Vector2(p.z, -p.x);
                heights[i] = p.y;
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
                if (i == 0) continue;
                order[i - 1] = i - 1;
                depth[i - 1] = (heights[i - 1] + heights[i]) * .5f;
            }
            Array.Sort(depth, order);
            float span = Mathf.Max(.001f, max.x - min.x, max.z - min.z);
            Vector2 centre = new Vector2(min.z + max.z, -min.x - max.x) * .5f;
            for (int i = 0; i < count; i++)
            {
                points[i] = (points[i] - centre) / span;
                var tint = Color.Lerp(Blue, Mint, .5f + points[i].y + points[i].x * .32f);
                float shade = Mathf.InverseLerp((min.y + max.y) * .5f, min.y, heights[i]);
                ink[i] = Color.Lerp(tint, Shadow, .84f * shade);
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (points == null || points.Length < 2) return;
            var rect = rectTransform.rect;
            float scale = Mathf.Min(rect.width, rect.height) * .88f;
            float radius = scale * .018f;
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 p = rect.center + points[i] * scale;
                Vector2 tangent = (points[Mathf.Min(i + 1, points.Length - 1)] - points[Mathf.Max(i - 1, 0)]).normalized;
                Vector2 normal = new Vector2(-tangent.y, tangent.x) * radius;
                Color32 tint = color * (Color)ink[i];
                vh.AddVert(p + normal, tint, Vector2.zero);
                vh.AddVert(p - normal, tint, Vector2.zero);
            }
            foreach (int segment in order)
            {
                int k = segment * 2;
                vh.AddTriangle(k, k + 2, k + 3);
                vh.AddTriangle(k, k + 3, k + 1);
            }
            Cap(vh, rect.center + points[0] * scale, radius, color * (Color)ink[0]);
            Cap(vh, rect.center + points[points.Length - 1] * scale, radius * 1.15f, color * Gold);
        }

        static void Cap(VertexHelper vh, Vector2 centre, float radius, Color32 tint)
        {
            const int sides = 12;
            int start = vh.currentVertCount;
            vh.AddVert(centre, tint, Vector2.zero);
            for (int i = 0; i < sides; i++)
            {
                float angle = 2 * Mathf.PI * i / sides;
                vh.AddVert(centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, tint, Vector2.zero);
                vh.AddTriangle(start, start + 1 + (i + 1) % sides, start + 1 + i);
            }
        }
    }
}
