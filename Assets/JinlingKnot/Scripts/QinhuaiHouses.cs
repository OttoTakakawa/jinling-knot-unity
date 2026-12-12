using System.Collections.Generic;
using UnityEngine;

namespace JinlingKnot
{
    // One static strip behind the two moored boats. Local +Z faces the river.
    internal sealed class QinhuaiHouses
    {
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Color32> inks = new List<Color32>();
        readonly List<int> triangles = new List<int>();

        const int Timber = 0x404578, Tile = 0x335695, Brick = 0x8DA2C8, Plaster = 0xFFF1D5;
        float originX, originZ;
        bool endOn;

        public Mesh Build()
        {
            // Leave the centre landing, both boat berths and the delayed side facades clear.
            House(21.25f, -17.55f, 5.7f, 4.86f, true);
            House(15.28f, -16.85f, 6.95f, 4.15f, false, true);
            House(10.24f, -21.7f, 4.9f, 4.05f, true);
            House(5.10f, -19.65f, 4.65f, 2.91f, false);
            House(-17.4f, -20.3f, 5.6f, 2.68f, false);
            House(-23.1f, -21.5f, 4.25f, 3.32f, true);

            Skyline();

            var mesh = new Mesh { name = "Qinhuai river houses" };
            mesh.SetVertices(points);
            mesh.SetColors(inks);
            mesh.SetTriangles(triangles, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }

        // Atmospheric perspective at the far end of the channel. The two
        // cut-paper ridges and the tower are part of the same static mesh.
        void Skyline()
        {
            Ridge(-45, 2.24f, 0xA7D6D1, 1.7f);
            Ridge(-36, 1.68f, 0x6EB7BC, .3f);
            const int wall = 0x5096A8, roof = 0x468DA5;
            for (int i = 0; i < 5; i++)
            {
                float y = .82f + i * .67f;
                float r = .75f - .085f * i;
                Tier(y - .18f, r, y + .41f, r * .94f, wall, wall);
                Tier(y + .41f, r, y + .53f, r * 1.76f, roof, roof);
                Tier(y + .53f, r * 1.76f, y + .77f, i == 4 ? .045f : r * .79f, roof, wall);
            }
            Tier(4.2f, .075f, 4.77f, .009f, roof, wall);
        }

        void Tier(float y0, float r0, float y1, float r1, int low, int high)
        {
            Vector3 Ring(int i, float y, float r)
            {
                float angle = i * Mathf.PI / 4;
                return new Vector3(-10.25f + r * Mathf.Cos(angle), y, -33 + r * Mathf.Sin(angle));
            }
            for (int i = 0; i < 8; i++)
                Face(Ring(i, y0, r0), Ring(i + 1, y0, r0), Ring(i + 1, y1, r1), Ring(i, y1, r1), low, high);
        }

        void Ridge(float z, float peak, int colour, float phase)
        {
            const int steps = 144;
            Vector3 lower = default, upper = default;
            for (int i = 0; i <= steps; i++)
            {
                float x = (i - steps / 2) * .62f;
                float depth = z + 1.2f * Mathf.Cos(.28f * x + phase);
                float height = peak + .62f * Mathf.Sin(.23f * x + phase)
                    + .31f * Mathf.Cos(.61f * x - phase) + .09f * Mathf.Sin(1.55f * x);
                float taper = Mathf.Clamp01((43 - Mathf.Abs(x)) * .085f);
                Vector3 bottom = new Vector3(x, -.56f, depth);
                Vector3 top = new Vector3(x, -.49f + height * taper, depth);
                if (i != 0) Face(lower, bottom, top, upper, 0x80C7CB, colour);
                lower = bottom;
                upper = top;
            }
        }

        // For the end-on houses the gable faces the water, eaves run into the lane.
        Vector3 P(float x, float y, float z) => endOn
            ? new Vector3(originX - z, y, originZ + x)
            : new Vector3(originX + x, y, originZ + z);

        static Color32 Ink(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int low, int high)
        {
            int i = points.Count;
            points.Add(a); points.Add(b); points.Add(c); points.Add(d);
            inks.Add(Ink(low)); inks.Add(Ink(low)); inks.Add(Ink(high)); inks.Add(Ink(high));
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
            triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
        }

        void Block(float x, float y, float z, float w, float h, float depth, int color)
        {
            float l = x - w / 2, r = x + w / 2, f = z + depth / 2, b = z - depth / 2, t = y + h;
            Face(P(l,y,f), P(r,y,f), P(r,t,f), P(l,t,f), color, color);
            Face(P(r,y,b), P(l,y,b), P(l,t,b), P(r,t,b), color, color);
            Face(P(l,y,b), P(l,y,f), P(l,t,f), P(l,t,b), color, color);
            Face(P(r,y,f), P(r,y,b), P(r,t,b), P(r,t,f), color, color);
            Face(P(l,t,f), P(r,t,f), P(r,t,b), P(l,t,b), color, color);
            Face(P(l,y,b), P(r,y,b), P(r,y,f), P(l,y,f), color, color);
        }

        const float Depth = 4.2f;
        void House(float x, float z, float width, float eaves, bool gable, bool onPiles = false)
        {
            endOn = gable;
            originX = gable ? x - Depth / 2 : x;
            originZ = gable ? z - width / 2 : z;
            float r = width / 2;
            float floor = onPiles ? 2.08f : .42f;
            if (onPiles)
            {
                for (int i = 0; i <= 3; i++)
                {
                    float post = (i / 3f - .5f) * (width - .38f);
                    Block(post, -.55f, -.22f, .19f, floor + .55f, .19f, Timber);
                    Block(post, -.55f, .22f - Depth, .19f, floor + .55f, .19f, Timber);
                }
                Block(0, floor - .25f, -Depth / 2, width + .18f, .25f, Depth + .18f, Timber);
            }
            else Block(0, -.56f, -Depth / 2, width + .16f, floor + .56f, Depth + .16f, 0x6679AA);

            Face(P(-r,floor,0), P(r,floor,0), P(r,eaves,0), P(-r,eaves,0), Brick, Plaster);
            Face(P(r,floor,-Depth), P(-r,floor,-Depth), P(-r,eaves,-Depth), P(r,eaves,-Depth), Brick, 0xCDDAE7);
            Gable(-r, floor, eaves, false);
            Gable(r, floor, eaves, gable);
            Roof(r, eaves);
            if (!gable) Windows(r, eaves, onPiles);
            if (onPiles)
            {
                // A pair of amber lanterns suspended just below the projecting eave.
                for (int s = -1; s <= 1; s += 2)
                {
                    float tip = s * (r - .12f);
                    Block(tip, eaves - 1.34f, .39f, .048f, 1.26f, .048f, 0xF29D46);
                    Block(tip, eaves - 1.02f, .39f, .30f, .56f, .30f, 0xFFC250);
                    Block(tip, eaves - .51f, .39f, .23f, .11f, .23f, Timber);
                }
            }
        }

        // Stepped fire walls with capped returns. Draw the broad faces in continuous ink.
        static readonly float[] StreetProfile = { .53f, 1.09f, 1.36f, 1.09f, .53f };
        static readonly float[] RiverProfile = { .74f, 1.31f, 1.86f, 1.31f, .74f };

        void Gable(float x, float floor, float eaves, bool light)
        {
            int top = light ? (eaves > 4.5f ? Plaster : 0xD9E1EA) : 0xABBEE1;
            Face(P(x,floor,0), P(x,floor,-Depth), P(x,eaves,-Depth), P(x,eaves,0), Brick, top);
            var profile = light ? RiverProfile : StreetProfile;
            float bay = Depth / profile.Length;
            for (int i = 0; i < profile.Length; i++)
            {
                float front = -i * bay, back = -(i + 1) * bay;
                float cap = eaves + profile[i];
                Face(P(x,eaves,front), P(x,eaves,back), P(x,cap,back), P(x,cap,front), top, top);
                Block(x, cap, (front + back) / 2, .21f, .12f, bay + .14f, Tile);
                if (i > 0)
                {
                    float bottom = eaves + Mathf.Min(profile[i-1], profile[i]) + .12f;
                    float step = Mathf.Abs(profile[i-1] - profile[i]) - .12f;
                    Block(x, bottom, front, .115f, step, .10f, top);
                }
            }
            if (light)
            {
                // Recessed transom and two courses of stone above the waterline.
                Block(x + .03f, floor, -Depth / 2, .07f, .39f, Depth, 0x748CBB);
                Block(x + .03f, floor + .39f, -Depth / 2, .11f, .07f, Depth, 0xAFC7E0);
                Block(x + .03f, eaves - .72f, -Depth / 2, .08f, .54f, 1.21f, Tile);
                Block(x + .05f, eaves - .20f, -Depth / 2, .22f, .09f, 1.45f, Timber);
                for (int i = -2; i <= 2; i++)
                    Block(x + .08f, eaves - .69f, -Depth / 2 + i * .218f, .025f, .47f, .049f, Brick);
            }
        }

        void Roof(float r, float eaves)
        {
            float ridge = eaves + 1.26f;
            for (int s = -1; s <= 1; s += 2)
            {
                float edge = -Depth / 2 + s * (Depth / 2 + .43f);
                float mid = edge - s * .94f;
                float w = r;
                Face(P(-w,eaves,edge), P(w,eaves,edge), P(w,eaves+.22f,mid), P(-w,eaves+.22f,mid), 0x499BC0, 0x4084B7);
                Face(P(-w,eaves+.22f,mid), P(w,eaves+.22f,mid), P(w,ridge,-Depth/2), P(-w,ridge,-Depth/2), 0x4084B7, Tile);
                Block(0, eaves - .12f, edge, 2*w, .125f, .105f, Tile);
            }
            Block(0, ridge - .04f, -Depth/2, 2*r, .14f, .15f, Timber);
        }

        // Three bays. Keep the fretwork legible from the moving camera.
        void Windows(float r, float eaves, bool lit)
        {
            float sill = eaves - 1.8f, span = (2*r - .6f) / 3;
            Block(0, sill - .13f, .04f, 2*r - .42f, 1.76f, .12f, Timber);
            for (int i = -1; i <= 1; i++)
            {
                float x = i * span, half = span / 2 - .077f;
                Face(P(x-half,sill,.11f), P(x+half,sill,.11f), P(x+half,sill+1.47f,.11f),
                    P(x-half,sill+1.47f,.11f), lit ? 0xFFBF58 : 0x566093, lit ? 0xFFF2B2 : 0x93BDDB);
                Block(x, sill, .13f, .056f, 1.47f, .04f, Timber);
                Block(x, sill + .18f, .14f, 2*half, .043f, .04f, Timber);
                Block(x, sill + 1.12f, .14f, 2*half, .055f, .04f, Timber);
                for (int side = -1; side <= 1; side += 2)
                    Block(x + side*half/2, sill + 1.17f, .13f, .05f, .30f, .04f, Timber);
            }
            Block(0, sill - .18f, .08f, 2*r, .12f, .29f, Tile);
        }
    }
}
