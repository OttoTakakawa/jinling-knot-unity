using UnityEngine;
using UnityEngine.UI;

namespace JinlingKnot
{
    // Static foreground ornament for the 1600 x 900 cover. Geometry follows the
    // reference Bézier curves, so only the thread and glints consume fill rate.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class QinhuaiThread : MaskableGraphic
    {
        static readonly Color Blue = new Color32(114, 168, 252, 255);
        static readonly Color Aqua = new Color32(125, 228, 218, 255);
        static readonly Color Under = new Color32(54, 88, 138, 255);
        static readonly Color Jade = new Color32(147, 237, 214, 255);
        static readonly Color Mint = new Color32(162, 241, 219, 255);
        static readonly Color Light = new Color32(255, 247, 186, 255);
        static readonly Color Gold = new Color32(255, 223, 128, 255);
        static readonly Color Star = new Color32(255, 249, 206, 255);
        readonly QinhuaiPen pen = new QinhuaiPen();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            if (rect.width <= 0 || rect.height <= 0) return;
            float scale = canvas ? canvas.scaleFactor : 1;
            pen.Begin(vh, rect, 1600, 900, scale, color);
            var start = new Vector2(300, 930);
            var crossing = new Vector2(708, 758);
            var turn = new Vector2(751, 694);
            var end = new Vector2(949, 651);
            pen.To(start, Blue);
            Curve(start, new Vector2(415, 808), new Vector2(614, 799), crossing, 44, false);
            Curve(crossing, new Vector2(803, 717), new Vector2(831, 690), turn, 36, false);
            // The second visit to the crossing is the upper strand. Its triangles
            // follow the shaded lower strand in the same UGUI draw.
            Curve(turn, new Vector2(667, 698), new Vector2(623, 733), crossing, 32, true);
            Curve(crossing, new Vector2(785, 781), new Vector2(991, 700), end, 44, true);
            pen.Stroke(8);
            pen.Begin(vh, rect, 1600, 900, scale, color * Gold);
            pen.Disc(end.x, end.y, 5, 20);
            pen.Begin(vh, rect, 1600, 900, scale, color * Star);
            Glint(end, 18);
            Glint(new Vector2(513, 815), 7);
        }

        static Color Ink(Vector2 p, bool upper)
        {
            if (upper)
            {
                Vector2 axis = new Vector2(204, -64);
                float distance = Vector2.Dot(p - new Vector2(748, 721), axis) / axis.sqrMagnitude;
                return Color.Lerp(Mint, Light, distance);
            }
            float t = (p.x - 300) / 510;
            if (t < .72f) return Color.Lerp(Blue, Aqua, t / .72f);
            if (t < .80f) return Color.Lerp(Aqua, Under, (t - .72f) / .08f);
            if (t < .86f) return Color.Lerp(Under, Jade, (t - .80f) / .06f);
            return Color.Lerp(Jade, Mint, (t - .86f) / .14f);
        }

        void Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d, int steps, bool upper)
        {
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps, u = 1 - t;
                Vector2 p = a * (u * u * u) + b * (3 * u * u * t) + c * (3 * u * t * t) + d * (t * t * t);
                pen.To(p, Ink(p, upper));
            }
        }

        void Glint(Vector2 centre, float radius)
        {
            var tip = new Vector2(0, -radius);
            for (int quadrant = 0; quadrant < 4; quadrant++)
            {
                var next = new Vector2(-tip.y, tip.x);
                for (int i = 0; i < 8; i++)
                {
                    float t = i / 8f, u = 1 - t;
                    Vector2 p = centre + tip * (u * u) + next * (t * t);
                    pen.To(p.x, p.y);
                }
                tip = next;
            }
            pen.Fill(centre.x, centre.y);
        }
    }
}
