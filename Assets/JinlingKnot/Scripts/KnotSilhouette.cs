using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JinlingKnot
{
    // Project the final pose of the real rope into the selection tile or result sheet.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class KnotSilhouette : MaskableGraphic
    {
        static readonly Color Blue = new Color32(89, 159, 247, 255);
        static readonly Color Sky = new Color32(107, 217, 239, 255);
        static readonly Color Jade = new Color32(149, 246, 225, 255);
        static readonly Color Mint = new Color32(195, 255, 220, 255);
        static readonly Color Shadow = new Color32(35, 56, 125, 255);
        static readonly Color Gold = new Color32(255, 228, 165, 255);
        static readonly Color Indigo = new Color32(24, 53, 92, 255);
        static readonly Color Lake = new Color32(22, 124, 151, 255);
        static readonly Color DeepInk = new Color32(4, 25, 52, 255);
        const float Width = .0397f;
        Vector2[] points;
        int[] order;
        Color32[] ink;
        float[] widths;
        float strandWidth, fit;
        internal int ProjectedCrossings { get; private set; }

        public void SetRoute(KnotRoute route, bool onPaper = false)
        {
            var distances = route.data.pullDistances;
            if (distances == null || distances.Length < 2) distances = route.data.distances;
            int count = distances.Length;
            points = new Vector2[count];
            order = new int[count - 1];
            ink = new Color32[count];
            widths = new float[count];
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
            }
            float span = Mathf.Max(.001f, max.x - min.x, max.z - min.z);
            // Landscape knots can occupy more of the spread without touching the
            // chapter name above or the score below. Keep result sheets unchanged.
            fit = onPaper ? Mathf.Min(.98f, .856f * span / Mathf.Max(.001f, max.x - min.x)) : .856f;
            Vector2 centre = new Vector2(min.z + max.z, -min.x - max.x) * .5f;
            var arc = new float[count];
            for (int i = 0; i < count; i++)
            {
                points[i] = (points[i] - centre) / span;
                if (i > 0) arc[i] = arc[i - 1] + (points[i] - points[i - 1]).magnitude;
            }
            var passes = FindPasses(arc, heights);
            ProjectedCrossings = passes.Count / 2;
            // A close lattice needs an even, finer thread throughout. Ignore
            // isolated narrow ties when measuring the typical crossing pitch.
            strandWidth = Width;
            if (passes.Count >= 4)
            {
                var gaps = new float[passes.Count - 1];
                for (int i = 0; i < gaps.Length; i++) gaps[i] = passes[i + 1].arc - passes[i].arc;
                Array.Sort(gaps);
                strandWidth = Mathf.Clamp(gaps[gaps.Length / 2] * .54f, Width * .55f, Width);
            }
            for (int i = 0; i < count; i++)
            {
                float t = .506f + .46f * points[i].x + .76f * points[i].y;
                Color tint = onPaper ? Color.Lerp(Lake, Indigo, Mathf.SmoothStep(0, 1, t)) :
                    t < .46f ? Color.Lerp(Blue, Sky, t / .46f) :
                    t < .78f ? Color.Lerp(Sky, Jade, (t - .46f) / .32f) :
                               Color.Lerp(Jade, Mint, (t - .78f) / .22f);
                widths[i] = strandWidth;
                float shadow = 0;
                foreach (var pass in passes)
                {
                    float d = Mathf.Abs(arc[i] - pass.arc);
                    if (d > 3 * Width) continue;
                    // Protect the tiny binding turns and leave light between
                    // successive crossings in the six- and eight-petal centres.
                    float w = Mathf.Clamp(pass.gap * .4f * Width / strandWidth, strandWidth * .21f, strandWidth);
                    if (w < strandWidth)
                    {
                        float hold = Mathf.Max(.019f, pass.gap * .5f);
                        widths[i] = Mathf.Min(widths[i], Mathf.SmoothStep(w, strandWidth, (d - hold) / .071f));
                    }
                    if (!pass.under) continue;
                    float reach = Mathf.Min(w * 1.52f / pass.sine, pass.gap * .9f);
                    shadow = Mathf.Max(shadow, Mathf.SmoothStep(.96f, 0, d / reach));
                }
                ink[i] = Color.Lerp(tint, onPaper ? DeepInk : Shadow, shadow);
                if (i == 0) continue;
                order[i - 1] = i - 1;
                depth[i - 1] = (heights[i - 1] + heights[i]) * .5f;
            }
            Array.Sort(depth, order);
            SetVerticesDirty();
        }

        struct Pass
        {
            public float arc, sine, gap;
            public bool under;
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        // The original two knots slide through their crossings during tightening.
        // Sweep along projected X once on binding, using interpolated height to
        // locate the actual underpass instead of shading all low-lying segments.
        List<Pass> FindPasses(float[] arc, float[] heights)
        {
            var left = new float[order.Length];
            for (int i = 0; i < order.Length; i++)
            {
                order[i] = i;
                left[i] = Mathf.Min(points[i].x, points[i + 1].x);
            }
            Array.Sort(left, order);
            var passes = new List<Pass>();
            for (int a = 0; a < order.Length; a++)
            {
                int i = order[a];
                float right = Mathf.Max(points[i].x, points[i + 1].x);
                Vector2 u = points[i + 1] - points[i];
                for (int b = a + 1; b < order.Length && left[b] <= right; b++)
                {
                    int j = order[b];
                    if (Math.Abs(i - j) <= 1) continue;
                    Vector2 v = points[j + 1] - points[j];
                    float det = Cross(u, v);
                    if (Mathf.Abs(det) < 1e-10f) continue;
                    Vector2 delta = points[j] - points[i];
                    float s = Cross(delta, v) / det, t = Cross(delta, u) / det;
                    if (s < 0 || s >= 1 || t < 0 || t >= 1) continue;
                    float sine = Mathf.Abs(det) / (u.magnitude * v.magnitude);
                    bool lower = Mathf.Lerp(heights[i], heights[i + 1], s) < Mathf.Lerp(heights[j], heights[j + 1], t);
                    passes.Add(new Pass { arc = Mathf.Lerp(arc[i], arc[i + 1], s), under = lower, sine = sine });
                    passes.Add(new Pass { arc = Mathf.Lerp(arc[j], arc[j + 1], t), under = !lower, sine = sine });
                }
            }
            passes.Sort((a, b) => a.arc.CompareTo(b.arc));
            for (int i = 0; i < passes.Count; i++)
            {
                var pass = passes[i];
                float before = i == 0 ? float.MaxValue : pass.arc - passes[i - 1].arc;
                float after = i + 1 == passes.Count ? float.MaxValue : passes[i + 1].arc - pass.arc;
                pass.gap = Mathf.Max(.0001f, Mathf.Min(before, after));
                passes[i] = pass;
            }
            return passes;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (points == null || points.Length < 2) return;
            var rect = rectTransform.rect;
            float scale = Mathf.Min(rect.width, rect.height) * fit;
            float feather = .55f / Mathf.Max(.001f, canvas ? canvas.scaleFactor : 1);
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 p = rect.center + points[i] * scale;
                Vector2 tangent = (points[Mathf.Min(i + 1, points.Length - 1)] - points[Mathf.Max(i - 1, 0)]).normalized;
                Vector2 normal = new Vector2(-tangent.y, tangent.x);
                float radius = Mathf.Max(feather, scale * widths[i] * .5f);
                Color tint = color * (Color)ink[i], edge = tint;
                edge.a = 0;
                vh.AddVert(p + normal * (radius + feather), edge, Vector2.zero);
                vh.AddVert(p + normal * (radius - feather), tint, Vector2.zero);
                vh.AddVert(p - normal * (radius - feather), tint, Vector2.zero);
                vh.AddVert(p - normal * (radius + feather), edge, Vector2.zero);
            }
            foreach (int segment in order)
            for (int row = 0; row < 3; row++)
            {
                int k = segment * 4 + row;
                vh.AddTriangle(k, k + 4, k + 5);
                vh.AddTriangle(k, k + 5, k + 1);
            }
            Cap(vh, rect.center + points[0] * scale, scale * strandWidth * .5f, feather, color * (Color)ink[0]);
            Cap(vh, rect.center + points[points.Length - 1] * scale, scale * strandWidth * .55f, feather, color * Gold);
        }

        static void Cap(VertexHelper vh, Vector2 centre, float radius, float feather, Color tint)
        {
            const int sides = 24;
            int start = vh.currentVertCount;
            vh.AddVert(centre, tint, Vector2.zero);
            Color edge = tint;
            edge.a = 0;
            for (int i = 0; i < sides; i++)
            {
                float angle = 2 * Mathf.PI * i / sides;
                Vector2 n = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                vh.AddVert(centre + n * Mathf.Max(0, radius - feather), tint, Vector2.zero);
                vh.AddVert(centre + n * (radius + feather), edge, Vector2.zero);
                int a = start + 1 + 2 * i, b = start + 1 + 2 * ((i + 1) % sides);
                vh.AddTriangle(start, b, a);
                vh.AddTriangle(a, b, b + 1);
                vh.AddTriangle(a, b + 1, a + 1);
            }
        }
    }
}
