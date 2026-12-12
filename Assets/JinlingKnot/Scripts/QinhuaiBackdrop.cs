using UnityEngine;
using UnityEngine.UI;

namespace JinlingKnot
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class QinhuaiBackdrop : MaskableGraphic
    {
        [SerializeField] bool summary;
        public bool Summary
        {
            get => summary;
            set
            {
                if (summary == value) return;
                summary = value;
                SetVerticesDirty();
            }
        }

        // Quadratic paths in the lower 1600 x 520 part of the artboard.
        static readonly Vector2[] Ridge =
        {
            new Vector2(0,100), new Vector2(84,124), new Vector2(141,204),
            new Vector2(432,352), new Vector2(1024,370), new Vector2(1328,220), new Vector2(1600,120)
        };
        static readonly Vector2[] Bank =
        {
            new Vector2(0,240), new Vector2(164,221), new Vector2(272,350),
            new Vector2(821,463), new Vector2(1322,371), new Vector2(1600,267)
        };

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            if (r.width <= 0 || r.height <= 0) return;
            if (!summary)
            {
                Veil(vh, r);
                return;
            }

            // Keep the wash flush with the canvas edges when CanvasScaler expands.
            const int cols = 32, rows = 18;
            for (int j = 0; j <= rows; j++)
            for (int i = 0; i <= cols; i++)
            {
                float u = (float)i / cols, v = (float)j / rows;
                Vertex(vh, r, u, v, Sky(u, v));
                if (i == 0 || j == 0) continue;
                int k = vh.currentVertCount - 1;
                Quad(vh, k - cols - 2, k - cols - 1, k, k - 1);
            }
            Shore(vh, r, Ridge, true);
            Shore(vh, r, Bank, false);
            Ripple(vh, r, 182, 408, 79);
            Ripple(vh, r, 246, 396, 30);
            Ripple(vh, r, 1315, 440, 72);
            Ripple(vh, r, 1408, 423, 32);
        }

        void Vertex(VertexHelper vh, Rect r, float u, float v, Color ink)
        {
            vh.AddVert(new Vector2(r.xMin + u * r.width, r.yMax - v * r.height), ink * color, Vector2.zero);
        }

        static void Quad(VertexHelper vh, int a, int b, int c, int d)
        {
            vh.AddTriangle(a, b, c);
            vh.AddTriangle(a, c, d);
        }

        void Veil(VertexHelper vh, Rect r)
        {
            // 105 degree wash. Split both edges at the 60% stop, so the tint
            // stays strongest behind the score while the river shows on the right.
            Color left = new Color32(12,55,83,242), middle = new Color32(16,56,87,189);
            Color right = new Color32(15,56,84,131);
            float slope = .2679492f * r.height / r.width;
            for (int row = 0; row < 2; row++)
            {
                float split = .6f * (1 + slope) - row * slope;
                for (int i = 0; i < 3; i++)
                {
                    float u = i == 1 ? Mathf.Lerp(0, 1, split) : i * .5f;
                    float t = (u + row * slope) / (1 + slope);
                    Color tint = t <= .6f ? Color.Lerp(left, middle, t / .6f)
                                          : Color.Lerp(middle, right, (t - .6f) / .4f);
                    Vertex(vh, r, u, row, tint);
                }
            }
            Quad(vh, 0, 1, 4, 3);
            Quad(vh, 1, 2, 5, 4);
        }

        static Color Sky(float u, float v)
        {
            Color high = new Color32(35,109,131,255), mid = new Color32(28,88,128,255);
            Color deep = new Color32(20,55,98,255), glow = new Color32(86,180,182,255);
            Color water = v < .57f ? Color.Lerp(high, mid, v / .57f)
                                   : Color.Lerp(mid, deep, (v - .57f) / .43f);
            float x = (u - .59f) / .59f, y = (v + .12f) / 1.12f;
            float fade = (float)System.Math.Sqrt((x*x + y*y) / (2 * .63f * .63f));
            return Color.Lerp(glow, water, fade);
        }

        static Color ShoreInk(bool far, float y)
        {
            if (!far) return new Color32(5, 41, 70, 41);
            return Color.Lerp(new Color32(5,48,94,64), new Color32(38,86,117,8), (y - 100) / 420);
        }

        void Shore(VertexHelper vh, Rect r, Vector2[] path, bool far)
        {
            Vector2 a = path[0], b = path[1];
            int edge = vh.currentVertCount, floor = edge + 1;
            Vertex(vh, r, 0, (380 + a.y) / 900, ShoreInk(far, a.y));
            Vertex(vh, r, 0, 1, ShoreInk(far, 520));

            for (int k = 2; k < path.Length; k++)
            {
                // The last two ridge curves double back in X. A fan to the lower
                // right corner keeps translucent triangles from overlapping there.
                bool fan = far && k >= 5;
                if (fan && k == 5)
                {
                    Vertex(vh, r, 1, 1, ShoreInk(far, 520));
                    vh.AddTriangle(edge, vh.currentVertCount - 1, floor);
                    floor = vh.currentVertCount - 1;
                }
                Vector2 c = path[k];
                const int segments = 24;
                for (int i = 1; i <= segments; i++)
                {
                    float t = (float)i / segments, s = 1 - t;
                    Vector2 p = a * (s*s) + b * (2*s*t) + c * (t*t);
                    int next = vh.currentVertCount;
                    Vertex(vh, r, p.x / 1600, (380 + p.y) / 900, ShoreInk(far, p.y));
                    if (fan) vh.AddTriangle(edge, next, floor);
                    else
                    {
                        Vertex(vh, r, p.x / 1600, 1, ShoreInk(far, 520));
                        Quad(vh, edge, next, next + 1, floor);
                        floor = next + 1;
                    }
                    edge = next;
                }
                b = c * 2 - b;
                a = c;
            }
        }

        void Ripple(VertexHelper vh, Rect r, float x, float y, float radius)
        {
            Color light = new Color32(207,239,236,64);
            for (int i = 0; i <= 16; i++)
            {
                float angle = Mathf.PI * i / 16;
                float u = (x - radius * Mathf.Cos(angle)) / 1600;
                float h = Mathf.Sin(angle);
                Color ink = light;
                ink.a *= h;
                int k = vh.currentVertCount;
                Vertex(vh, r, u, (380 + y - 1.5f) / 900, new Color(ink.r, ink.g, ink.b, 0));
                Vertex(vh, r, u, (380 + y) / 900, ink);
                Vertex(vh, r, u, (380 + y + 1.5f) / 900, new Color(ink.r, ink.g, ink.b, 0));
                if (i == 0) continue;
                Quad(vh, k - 3, k, k + 1, k - 2);
                Quad(vh, k - 2, k + 1, k + 2, k - 1);
            }
        }
    }
}
