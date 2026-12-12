using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JinlingKnot
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class QinhuaiSymbol : MaskableGraphic
    {
        public enum Symbol
        {
            Sound, Mute, Fullscreen, Windowed, Settings, Exit, Back, Next, Pause,
            MouseLeft, MouseRight, SwitchOff, SwitchOn, Diamond, Dot, Ring
        }

        [SerializeField] Symbol kind;
        public Symbol Kind
        {
            get => kind;
            set
            {
                if (kind == value) return;
                kind = value;
                SetVerticesDirty();
            }
        }

        readonly QinhuaiPen pen = new QinhuaiPen();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            if (rect.width <= 0 || rect.height <= 0) return;
            float scale = canvas ? canvas.scaleFactor : 1;
            switch (kind)
            {
                case Symbol.MouseLeft:
                case Symbol.MouseRight:
                    pen.Begin(vh, rect, 26, 37, scale, color);
                    Mouse(kind == Symbol.MouseRight);
                    return;
                case Symbol.SwitchOff:
                case Symbol.SwitchOn:
                    pen.Begin(vh, rect, 41, 23, scale, color);
                    pen.Arc(29.5f, 11.5f, 10.7f, -90, 90, 14);
                    pen.Arc(11.5f, 11.5f, 10.7f, 90, 270, 14);
                    pen.Stroke(1.6f, true);
                    bool on = kind == Symbol.SwitchOn;
                    pen.Disc(on ? 29 : 12, 11.5f, 6.5f, 20, on ? 1 : .68f);
                    return;
                case Symbol.Ring:
                    pen.Begin(vh, rect, 66, 66, scale, color);
                    pen.Circle(33, 33, 32, 48);
                    pen.Stroke(2, true);
                    pen.Circle(33, 33, 24.5f, 40);
                    pen.Stroke(1, true, .6f);
                    return;
            }

            pen.Begin(vh, rect, 36, 36, scale, color);
            switch (kind)
            {
                case Symbol.Sound:
                case Symbol.Mute:
                    pen.To(4, 13); pen.To(10, 13); pen.To(18, 6);
                    pen.To(18, 30); pen.To(10, 23); pen.To(4, 23);
                    pen.Stroke(1.85f, true);
                    if (kind == Symbol.Mute)
                    {
                        Line(23, 13, 33, 23); Line(33, 13, 23, 23);
                    }
                    else
                    {
                        pen.To(23, 12); pen.Quadratic(29, 18, 23, 24, 8); pen.Stroke();
                        pen.To(27, 7); pen.Quadratic(38, 18, 27, 29, 12); pen.Stroke();
                    }
                    break;
                case Symbol.Fullscreen:
                    Corner(5, 14, 5, 6, 14, 6); Corner(22, 6, 31, 6, 31, 14);
                    Corner(31, 22, 31, 30, 22, 30); Corner(14, 30, 5, 30, 5, 22);
                    break;
                case Symbol.Windowed:
                    Corner(14, 6, 14, 14, 5, 14); Corner(31, 14, 22, 14, 22, 6);
                    Corner(22, 30, 22, 22, 31, 22); Corner(5, 22, 14, 22, 14, 30);
                    break;
                case Symbol.Settings:
                    Slider(14, 9); Slider(26, 18); Slider(12, 27);
                    break;
                case Symbol.Exit:
                    pen.To(18, 6); pen.To(6, 6); pen.To(6, 30); pen.To(18, 30); pen.Stroke();
                    Line(16, 18, 32, 18); Corner(25, 11, 32, 18, 25, 25);
                    break;
                case Symbol.Back:
                    Line(4, 18, 32, 18); Corner(13, 9, 4, 18, 13, 27);
                    break;
                case Symbol.Next:
                    Line(2, 18, 34, 18); Corner(24, 9, 34, 18, 24, 27);
                    break;
                case Symbol.Pause:
                    Line(12, 8, 12, 28, 3); Line(24, 8, 24, 28, 3);
                    break;
                case Symbol.Diamond:
                    pen.To(18, 0); pen.To(36, 18); pen.To(18, 36); pen.To(0, 18);
                    pen.Fill(18, 18);
                    break;
                case Symbol.Dot:
                    pen.Disc(18, 18, 18, 24);
                    break;
            }
        }

        void Line(float x, float y, float u, float v, float width = 1.85f)
        {
            pen.To(x, y); pen.To(u, v); pen.Stroke(width);
        }

        void Corner(float x, float y, float u, float v, float a, float b)
        {
            pen.To(x, y); pen.To(u, v); pen.To(a, b); pen.Stroke();
        }

        void Slider(float x, float y)
        {
            Line(4, y, x - 3, y); Line(x + 3, y, 32, y);
            pen.Circle(x, y, 3, 16); pen.Stroke(1.85f, true);
        }

        void Mouse(bool right)
        {
            pen.Arc(13, 13, 12, 180, 360, 16);
            pen.Arc(13, 24, 12, 0, 180, 16);
            pen.Stroke(1.7f, true);
            Line(1, 16, 25, 16, 1.7f); Line(13, 1, 13, 16, 1.7f);

            // Inner button, mirrored across the central divider.
            float x = right ? 22.8f : 3.2f, u = right ? 14.8f : 11.2f;
            pen.To(x, 14); pen.To(x, 12);
            pen.Quadratic(right ? 22 : 4, 5, u, 3.3f, 8);
            pen.To(u, 14);
            pen.Fill(right ? 18 : 8, 10);
        }
    }

    // Input is in top-left design coordinates. Reuse the centreline buffer between
    // rebuilds, with a one-screen-pixel alpha edge instead of extra UI materials.
    internal sealed class QinhuaiPen
    {
        readonly List<Vector2> path = new List<Vector2>(64);
        readonly List<Color> inks = new List<Color>(64);
        VertexHelper mesh;
        Vector2 origin, scale;
        float halfPixel;
        Color tint;

        public void Begin(VertexHelper vh, Rect rect, float width, float height, float canvasScale, Color colour)
        {
            mesh = vh;
            origin = new Vector2(rect.xMin, rect.yMax);
            scale = new Vector2(rect.width / width, -rect.height / height);
            halfPixel = .5f / Mathf.Max(.001f, canvasScale * Mathf.Min(scale.x, -scale.y));
            tint = colour;
            Clear();
        }

        void Clear() { path.Clear(); inks.Clear(); }
        public void To(float x, float y) => To(new Vector2(x, y), Color.white);
        public void To(Vector2 point, Color ink)
        {
            path.Add(point);
            inks.Add(ink * tint);
        }

        public void Quadratic(float x, float y, float endX, float endY, int steps)
        {
            Vector2 start = path[path.Count - 1], control = new Vector2(x, y), end = new Vector2(endX, endY);
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps, s = 1 - t;
                To(start * (s * s) + control * (2 * s * t) + end * (t * t), Color.white);
            }
        }

        public void Arc(float x, float y, float radius, float from, float to, int steps)
        {
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(from, to, (float)i / steps) * Mathf.Deg2Rad;
                To(x + radius * Mathf.Cos(a), y + radius * Mathf.Sin(a));
            }
        }

        public void Circle(float x, float y, float r, int steps) => Arc(x, y, r, 0, 360f - 360f / steps, steps - 1);
        public void Disc(float x, float y, float r, int steps, float opacity = 1)
        {
            Circle(x, y, r, steps);
            Fill(x, y, opacity);
        }

        static Vector2 Normal(Vector2 v) => new Vector2(-v.y, v.x).normalized;
        Vector2 Join(int i, bool closed)
        {
            int last = path.Count - 1;
            if (!closed && i == 0) return Normal(path[1] - path[0]);
            if (!closed && i == last) return Normal(path[last] - path[last - 1]);
            Vector2 incoming = Normal(path[i] - path[i == 0 ? last : i - 1]);
            Vector2 outgoing = Normal(path[i == last ? 0 : i + 1] - path[i]);
            return (incoming + outgoing) / Mathf.Max(.65f, 1 + Vector2.Dot(incoming, outgoing));
        }

        void Vertex(Vector2 p, Color ink, float alpha)
        {
            ink.a *= alpha;
            mesh.AddVert(origin + Vector2.Scale(p, scale), ink, Vector2.zero);
        }

        void Quad(int a, int b)
        {
            mesh.AddTriangle(a, b, b + 1);
            mesh.AddTriangle(a, b + 1, a + 1);
        }

        public void Stroke(float width = 1.85f, bool closed = false, float opacity = 1)
        {
            float r = width * .5f, aa = Mathf.Min(halfPixel, r * .98f);
            int first = mesh.currentVertCount;
            for (int i = 0; i < path.Count; i++)
            {
                Vector2 p = path[i], n = Join(i, closed);
                Color ink = inks[i];
                Vertex(p - n * (r + aa), ink, 0);
                Vertex(p - n * (r - aa), ink, opacity);
                Vertex(p + n * (r - aa), ink, opacity);
                Vertex(p + n * (r + aa), ink, 0);
                if (i == 0 && !closed) continue;
                int a = first + 4 * i, b = i == 0 ? first + 4 * (path.Count - 1) : a - 4;
                for (int row = 0; row < 3; row++) Quad(b + row, a + row);
            }
            if (!closed)
            {
                Cap(0, 1, r, aa);
                Cap(path.Count - 1, path.Count - 2, r, aa);
            }
            Clear();
        }

        void Cap(int i, int adjacent, float radius, float aa)
        {
            var direction = (path[i] - path[adjacent]).normalized;
            var side = Normal(direction);
            int first = mesh.currentVertCount;
            Vertex(path[i], inks[i], 1);
            for (int k = 0; k <= 6; k++)
            {
                float angle = (k - 3) * (Mathf.PI / 6);
                Vector2 n = direction * Mathf.Cos(angle) + side * Mathf.Sin(angle);
                Vertex(path[i] + n * (radius - aa), inks[i], 1);
                Vertex(path[i] + n * (radius + aa), inks[i], 0);
                if (k == 0) continue;
                int j = first + k * 2 - 1;
                mesh.AddTriangle(first, j, j + 2);
                Quad(j, j + 2);
            }
        }

        public void Fill(float x, float y, float opacity = 1)
        {
            Vector2 centre = new Vector2(x, y);
            int first = mesh.currentVertCount;
            Vertex(centre, inks[0], opacity);
            for (int i = 0; i < path.Count; i++)
            {
                Vector2 p = path[i], n = Join(i, true);
                if (Vector2.Dot(n, p - centre) < 0) n = -n;
                Vertex(p - n * halfPixel, inks[i], opacity);
                Vertex(p + n * halfPixel, inks[i], 0);
                int a = first + 1 + 2 * i, b = i == 0 ? first + 2 * path.Count - 1 : a - 2;
                mesh.AddTriangle(first, b, a);
                Quad(b, a);
            }
            Clear();
        }
    }
}
