using System.Collections.Generic;
using UnityEngine;

namespace JinlingKnot
{
    // Four quay trees in one opaque, double-sided City pass. The canopy colours are
    // baked into the mesh so the reflected camera sees the same hanging silhouette.
    internal sealed class QinhuaiWillows
    {
        readonly List<Vector3> vertices = new List<Vector3>(4700);
        readonly List<Color32> colours = new List<Color32>(4700);
        readonly List<int> indices = new List<int>(17000);

        static readonly Color32 Bark = new Color32(65, 78, 132, 255);
        static readonly Color32 Bud = new Color32(184, 243, 190, 255);
        static readonly Color32 Jade = new Color32(60, 192, 169, 255);
        static readonly Color32 Lake = new Color32(32, 121, 156, 255);
        static readonly Color32 Shade = new Color32(49, 87, 143, 255);

        public Mesh Build()
        {
            // Roots sit on the quay top. Lean away from the facades and leave
            // the sight line from the second level's starting camera open.
            Tree(new Vector3(22.22f, .25f, -14.14f), 1.03f, -1.17f, 1.11f);
            Tree(new Vector3(-13.63f, .30f, -20.44f), .79f, 1, 2.27f);
            Tree(new Vector3(22.19f, .25f, 13.94f), .89f, -1, 4.19f);
            Tree(new Vector3(-22.16f, .25f, 13.95f), .87f, 1, 5.32f);

            var mesh = new Mesh { name = "Qinhuai weeping willows" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colours);
            mesh.SetTriangles(indices, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }

        void Tree(Vector3 root, float scale, float lean, float phase)
        {
            Vector3 across = Vector3.right * (lean * scale);
            Vector3 up = Vector3.up * scale;
            Vector3 bend = root + across * .14f + up * 1.55f;
            Vector3 fork = root + across * 1.16f + up * 2.46f;
            Vector3 crown = root + across * 1.26f + up * 5.38f;
            Limb(root, bend, fork, scale * .22f, scale * .11f);
            Limb(fork, fork + up * .72f, crown - up * .32f, scale * .12f, scale * .045f);

            // Stagger the secondary crowns so the outline changes as the camera turns.
            for (int i = 0; i < 4; i++)
            {
                float angle = phase + i * (Mathf.PI * .5f);
                Vector3 offset = Radial(angle) * (scale * (i == 0 ? 1.53f : 1.26f));
                // Shorten the landward limbs, keeping their tips clear of the eaves.
                if (offset.x * lean < 0) offset.x *= .56f;
                Vector3 top = crown + offset - up * (.58f + .195f * i);
                Limb(fork, fork + offset * .64f + up * .26f, top - up * .36f, scale * .09f, scale * .04f);
                Spray(top, scale * (1.0f - .064f * i), scale * (3.18f - .24f * i), angle, 20);
            }
            Spray(crown, 1.40f * scale, 3.27f * scale, phase + .71f, 29);
        }

        static Vector3 Radial(float a) => new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));

        void Vertex(Vector3 p, Color32 c)
        {
            vertices.Add(p);
            colours.Add(c);
        }

        void Quad(int a, int b, int c, int d)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
            indices.Add(a); indices.Add(c); indices.Add(d);
        }

        void Limb(Vector3 from, Vector3 via, Vector3 to, float start, float end)
        {
            const int sides = 6;
            for (int j = 0; j <= 4; j++)
            {
                float t = j * .25f;
                Vector3 p = Vector3.Lerp(Vector3.Lerp(from, via, t), Vector3.Lerp(via, to, t), t);
                int row = vertices.Count;
                for (int i = 0; i < sides; i++)
                {
                    Vector3 dir = Radial(i * 2 * Mathf.PI / sides);
                    Vertex(p + dir * Mathf.Lerp(start, end, t), Color32.Lerp(Bark, Lake, .25f + .22f * dir.x));
                    if (j == 0) continue;
                    int a = row + i, b = row + (i + 1) % sides;
                    Quad(a - sides, b - sides, b, a);
                }
            }
        }

        // A continuous cap prevents gaps and overlapping strips in overhead views.
        // Below the shoulder, split the canopy into separate drooping sprays.
        void Spray(Vector3 top, float radius, float fall, float phase, int count)
        {
            float step = 2 * Mathf.PI / count;
            int peak = vertices.Count;
            Vertex(top, Color32.Lerp(Jade, Bud, .76f));
            for (int i = 0; i < count; i++)
            {
                float a = phase + step * (i - .5f);
                Vector3 dir = Radial(a);
                float wave = Mathf.Sin(3 * a + phase);
                Vector3 edge = top + dir * (radius * (.78f + .06f * wave))
                    - Vector3.up * (radius * (.41f + .09f * wave));
                float light = .51f + .24f * dir.x + .09f * wave + .095f * Mathf.Cos(8 * a + phase);
                Color32 rim = Color32.Lerp(Lake, Bud, light);
                Vertex(Vector3.Lerp(top, edge, .55f) + Vector3.up * (radius * .12f), Color32.Lerp(rim, Bud, .23f));
                Vertex(edge, rim);
            }

            for (int i = 0; i < count; i++)
            {
                int a0 = peak + 1 + i * 2, a1 = peak + 1 + (i + 1) % count * 2;
                indices.Add(peak); indices.Add(a0); indices.Add(a1);
                Quad(a0, a1, a1 + 1, a0 + 1);
                float a = phase + step * i;
                Vector3 dir = Radial(a);
                Vector3 side = new Vector3(-dir.z, 0, dir.x);
                float wave = Mathf.Sin(3 * a + phase);
                // Advance by the golden angle to vary adjacent lengths without random state.
                float variation = Mathf.Sin(13.7f * phase + i * 2.399963f);
                float width = radius * step * (.51f + .095f * variation);
                float length = fall * (.84f + .12f * wave + .14f * variation);
                Vector3 bow = dir * (radius * (1 + .08f * wave + .05f * variation));
                Vector3 drift = new Vector3(.33f, 0, .11f) + side * (variation * .24f);

                float light = .43f + .21f * dir.x + .25f * variation + .10f * wave;
                Color32 middle = Color32.Lerp(Lake, Jade, light);
                Color32 tip = Color32.Lerp(Shade, Jade, .13f + .68f * light);
                int first = vertices.Count;
                Strip(top + bow - Vector3.up * (radius * .82f), side * width, middle);
                Strip(top + bow * 1.04f + drift * .12f - Vector3.up * (length * .59f),
                    side * (width * .65f), Color32.Lerp(middle, tip, .48f));
                Strip(top + bow * 1.025f + drift * .42f - Vector3.up * (length * .81f),
                    side * (width * .29f), tip);
                Vertex(top + bow * .97f + drift - Vector3.up * length, Color32.Lerp(tip, Bud, .47f));

                Quad(a0 + 1, a1 + 1, first + 1, first);
                Quad(first, first + 1, first + 3, first + 2);
                Quad(first + 2, first + 3, first + 5, first + 4);
                indices.Add(first + 4); indices.Add(first + 5); indices.Add(first + 6);
            }
        }

        void Strip(Vector3 p, Vector3 side, Color32 c)
        {
            Vertex(p - side, c);
            Vertex(p + side, c);
        }
    }
}
