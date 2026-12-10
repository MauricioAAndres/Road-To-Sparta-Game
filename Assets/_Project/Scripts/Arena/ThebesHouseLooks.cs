using Gladiator.PS2Style;
using System.Collections.Generic;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// What makes a house of the city unlike its neighbours, each from its own dice (where it stands: the city's dice are
    /// untouched): the tiles (new, faded, dark, mossy) and patches of others mended in; a footing of stone or a painted band
    /// along the foot of the walls; damp climbing the walls, the grime under the eaves; a stair up the side to a flat roof
    /// (a little gate shut at its foot); a vine on a pergola before the door. And, once the whole city stands, lines of
    /// washing hung across the narrow gaps between two houses.
    /// </summary>
    public static partial class ThebesCity
    {
        /// <summary>The side walls that could hold a washing line: the house's centre (world), the way the side looks, its
        /// half length, the line's height.</summary>
        static readonly List<(Vector3 c, float yaw, float half, float y)> SideWalls = new List<(Vector3, float, float, float)>();
        public static int Stairs { get; private set; }
        /// <summary>For the tests: the first stairs' foot, landing and roof (world).</summary>
        public static readonly List<(Vector3 foot, Vector3 landing, Vector3 roof)> StairSpots = new List<(Vector3, Vector3, Vector3)>();
        public static int Vines { get; private set; }
        public static int WashLines { get; private set; }

        static System.Random HouseDice(float X, float Y) => new System.Random(unchecked(Mathf.RoundToInt(X * 7.3f) * 92821 ^ Mathf.RoundToInt(Y * 5.1f) * 68917 + 7));

        /// <summary>A roof's tiles: most as they come, some faded, darker, paler (new) or gone green with moss.</summary>
        static Color Weathered(Color tile, float h)
        {
            if (h < 0.42f) return tile;
            if (h < 0.62f) return Color.Lerp(tile, new Color(0.52f, 0.44f, 0.38f), 0.38f);
            if (h < 0.77f) return tile * 0.8f;
            if (h < 0.9f) return Color.Lerp(tile, new Color(0.88f, 0.56f, 0.36f), 0.35f);
            return Color.Lerp(tile, new Color(0.4f, 0.44f, 0.3f), 0.3f);
        }

        /// <summary>The looks of a plain (not courtyard) house, once its walls and roof stand. Returns the side the stair went up
        /// (1 the house's right, -1 its left, 0 none): no windows there.</summary>
        static int HouseLooks(Kit kit, System.Random hr, float X, float Y, float yaw, float w, float d, float h, float foot, float dx, Color wall, Color tile, bool flat)
        {
            float H() => (float)hr.NextDouble();
            float Rr(float a, float b) => a + H() * (b - a);
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = W(X, 0f, Y);
            Vector3 L(float x, float y, float z) { var v = c + q * new Vector3(x, 0f, z); v.y = y; return v; }
            float GL(float x, float z) { var v = c + q * new Vector3(x, 0f, z); return ThebesGen.HeightAt(v.x, v.z); }
            Vector2 PL(float x, float z) { var v = c + q * new Vector3(x, 0f, z); return new Vector2(ThebesGen.PX(v.x), ThebesGen.PY(v.z)); }

            // the foot of the walls: a course of stone, a band painted darker, or the plaster down to the footing
            float band = 0f, sv = H();
            if (sv < 0.55f)
            {
                bool stone = sv < 0.33f;
                band = stone ? Rr(0.55f, 0.8f) : Rr(0.8f, 1.05f);
                var mb = stone ? kit.Stone : kit.Plaster;
                Color bc = stone ? J(WallStone * 0.78f, 0.05f) : J(H() < 0.5f ? wall * 0.72f : Color.Lerp(wall, new Color(0.55f, 0.3f, 0.22f), 0.45f), 0.03f);
                float y = foot + band * 0.5f - 0.03f, t = 0.06f;
                Box(mb, L(0f, y, -d * 0.5f - t * 0.5f), new Vector3(w + 2f * t, band + 0.06f, t), yaw, bc);
                foreach (float s in new[] { -1f, 1f }) Box(mb, L(s * (w * 0.5f + t * 0.5f), y, 0f), new Vector3(t, band + 0.06f, d), yaw, bc);
                float a = dx - 0.72f, b = dx + 0.72f; // (not over the door)
                if (a > -w * 0.5f) Box(mb, L((-w * 0.5f - t + a) * 0.5f, y, d * 0.5f + t * 0.5f), new Vector3(a + w * 0.5f + t, band + 0.06f, t), yaw, bc);
                if (b < w * 0.5f) Box(mb, L((b + w * 0.5f + t) * 0.5f, y, d * 0.5f + t * 0.5f), new Vector3(w * 0.5f + t - b, band + 0.06f, t), yaw, bc);
            }
            // damp climbing the walls from the foot, below the windows; the grime under the eaves
            if (H() < 0.75f)
            {
                int n = 1 + (int)(H() * 3.99f);
                for (int i = 0; i < n; i++)
                {
                    int face = (int)(H() * 3.99f); // 0 front, 1 back, 2 right, 3 left
                    float half = face < 2 ? w * 0.5f : d * 0.5f, sw = Rr(0.6f, Mathf.Min(2.2f, half)), sh = Rr(0.3f, 0.95f);
                    float t = Rr(-half + sw * 0.5f + 0.2f, half - sw * 0.5f - 0.2f);
                    if (face == 0 && Mathf.Abs(t - dx) < 0.75f + sw * 0.5f) continue;
                    float y = foot + band + sh * 0.5f - 0.02f, o = 0.075f;
                    Color dc = J(wall * Rr(0.8f, 0.88f), 0.02f);
                    switch (face)
                    {
                        case 0: Box(kit.Plaster, L(t, y, d * 0.5f + o), new Vector3(sw, sh, 0.02f), yaw, dc); break;
                        case 1: Box(kit.Plaster, L(t, y, -d * 0.5f - o), new Vector3(sw, sh, 0.02f), yaw, dc); break;
                        case 2: Box(kit.Plaster, L(w * 0.5f + o, y, t), new Vector3(0.02f, sh, sw), yaw, dc); break;
                        default: Box(kit.Plaster, L(-w * 0.5f - o, y, t), new Vector3(0.02f, sh, sw), yaw, dc); break;
                    }
                }
            }
            if (!flat && H() < 0.5f)
                foreach (float s in new[] { -1f, 1f }) Box(kit.Plaster, L(0f, foot + h - 0.22f, s * (d * 0.5f + 0.012f)), new Vector3(w, 0.44f, 0.02f), yaw, wall * 0.86f);
            // patches of other tiles mended into the roof
            if (!flat && H() < 0.55f)
            {
                float rise = d * 0.22f, D2 = d * 0.5f + 0.5f, a = Mathf.Atan2(rise, D2) * Mathf.Rad2Deg;
                int n = 1 + (int)(H() * 3.99f);
                for (int i = 0; i < n; i++)
                {
                    float s = H() < 0.5f ? 1f : -1f, pw = Rr(0.8f, 2.2f), pd = Rr(0.6f, 1.4f);
                    float z = s * Rr(0.3f + pd * 0.5f, D2 - pd * 0.5f - 0.2f), x = Rr(-w * 0.5f + pw * 0.5f, w * 0.5f - pw * 0.5f);
                    float y = foot + h + rise * (1f - Mathf.Abs(z) / D2) + 0.03f;
                    Color pc = H() < 0.5f ? tile * Rr(0.74f, 0.88f) : Color.Lerp(tile, H() < 0.5f ? new Color(0.88f, 0.56f, 0.36f) : new Color(0.42f, 0.44f, 0.32f), 0.4f);
                    BoxP(kit.Roof, L(x, y, z), new Vector3(pw, 0.04f, pd), q * Quaternion.Euler(s * a, 0f, 0f), pc);
                }
            }

            // a stair of masonry up one side to the flat roof, a gate at its foot
            int stairSide = 0;
            if (flat && H() < 0.55f)
            {
                float s = H() < 0.5f ? 1f : -1f;
                bool clear = true;
                for (float z = -d * 0.5f; z <= d * 0.5f + 0.01f && clear; z += 1f)
                    foreach (float o in new[] { 0.6f, 1.4f })
                    {
                        var p = PL(s * (w * 0.5f + o), z);
                        if (ThebesGen.RoadDist(p.x, p.y, out _) < 0.6f || OtherHouse(p.x, p.y, X, Y) || ThebesGen.CityDepth(p.x, p.y) < 3f) { clear = false; break; }
                    }
                float z0 = d * 0.5f - 0.3f, z1 = -d * 0.5f + 0.7f, xs = s * (w * 0.5f + 0.55f);
                float g0 = GL(xs, z0 + 0.3f), topY = foot + h + 0.51f; // (up to the roof's boards, where one walks)
                if (clear && topY - 0.51f - g0 > 1.5f && topY - 0.51f - g0 < 6f)
                {
                    int n = Mathf.CeilToInt((topY - g0) / 0.25f);
                    float run = (z0 - z1) / n;
                    Color stc = J(WallStone * 0.82f, 0.04f);
                    for (int i = 0; i < n; i++)
                    {
                        float z = z0 - (i + 0.5f) * run, top = g0 + (i + 1) * (topY - g0) / n, g = GL(xs, z) - 0.3f;
                        Solid(kit.Stone, L(xs, (top + g) * 0.5f, z), new Vector3(1f, top - g, run + 0.02f), yaw, stc);
                    }
                    // the landing at the top: a pier of masonry from the ground, level with the roof, at the back corner
                    {
                        float za = -d * 0.5f - 0.1f, g = Mathf.Min(GL(xs, za), GL(xs, z1)) - 0.3f;
                        Solid(kit.Stone, L(xs, (topY + g) * 0.5f, (za + z1) * 0.5f), new Vector3(1f, topY - g, z1 - za + 0.02f), yaw, stc);
                        Box(kit.Stone, L(xs, topY + 0.03f, (za + z1) * 0.5f), new Vector3(1.08f, 0.06f, z1 - za + 0.1f), yaw, stc * 1.08f);
                    }
                    // the gate at its foot, standing open (one goes up to the roof): its leaf turned out on the outer post
                    Color leafC = J(Door, 0.1f); // (drawn as before, the leaf first: the city's dice go on the same)
                    foreach (float e in new[] { -0.5f, 0.5f }) Box(kit.Wood, L(xs + e, g0 + 0.8f, z0 + 0.12f), new Vector3(0.08f, 1.6f, 0.1f), yaw, J(Timber));
                    {
                        float lx = xs + s * 0.53f, lz = z0 + 0.12f + 0.5f;
                        var lp = PL(lx, lz + 0.5f);
                        if (ThebesGen.RoadDist(lp.x, lp.y, out _) > 0.8f && !OtherHouse(lp.x, lp.y, X, Y))
                            Box(kit.Wood, L(lx, GL(lx, lz) + 0.75f, lz), new Vector3(0.06f, 1.5f, 0.96f), yaw, leafC);
                    }
                    stairSide = (int)s;
                    if (Stairs < 3) Debug.Log($"[TEB] a stair at {X:0} {Y:0}");
                    if (StairSpots.Count < 4) StairSpots.Add((L(xs, g0, z0 + 1.2f), L(xs, topY, (-d * 0.5f - 0.1f + z1) * 0.5f), L(0f, topY, 0f)));
                    Stairs++;
                }
            }

            // a vine on a pergola before the door
            if (H() < 0.24f)
            {
                float pz = d * 0.5f + 1.25f, top = foot + 2.75f;
                var a = PL(dx - 1.15f, pz); var b = PL(dx + 1.15f, pz);
                float ga = GL(dx - 1.15f, pz), gb = GL(dx + 1.15f, pz);
                bool ok = foot - Mathf.Min(ga, gb) < 1.2f;
                foreach (var p in new[] { a, b }) if (ThebesGen.RoadDist(p.x, p.y, out _) < 0.15f || OtherHouse(p.x, p.y, X, Y)) ok = false;
                if (ok)
                {
                    foreach (var (x, g) in new[] { (dx - 1.15f, ga), (dx + 1.15f, gb) })
                    {
                        Solid(kit.Wood, L(x, (g + top) * 0.5f, pz), new Vector3(0.14f, top - g, 0.14f), yaw, J(Timber * 0.9f));
                        Box(kit.Wood, L(x, top + 0.06f, d * 0.5f + 0.65f), new Vector3(0.12f, 0.12f, 1.4f), yaw, J(Timber * 0.85f));
                    }
                    for (int i = 0; i < 4; i++) Box(kit.Wood, L(dx, top + 0.16f, d * 0.5f + 0.2f + i * 0.34f), new Vector3(2.8f, 0.08f, 0.08f), yaw, J(Timber * 0.85f));
                    // the stem twisting up a post, the leaves over the beams and hanging, the bunches
                    BoxP(kit.Wood, L(dx - 1.02f, (ga + top) * 0.5f, pz - 0.08f), new Vector3(0.08f, top - ga, 0.08f), q * Quaternion.Euler(0f, 0f, 4f), J(new Color(0.3f, 0.22f, 0.15f)));
                    Color leaf = new Color(0.3f, 0.45f, 0.2f);
                    for (int i = 0; i < 30; i++)
                    {
                        bool hang = i >= 24; // (a few clumps hanging over the edges)
                        float lx = dx + Rr(-1.35f, 1.35f), lz = d * 0.5f + (hang ? (H() < 0.5f ? Rr(1.1f, 1.35f) : Rr(0.2f, 1.3f)) : Rr(0.15f, 1.4f));
                        float s0 = hang ? Rr(0.18f, 0.32f) : Rr(0.26f, 0.5f);
                        Color lc = J(Color.Lerp(leaf, i % 3 == 0 ? new Color(0.42f, 0.55f, 0.24f) : new Color(0.22f, 0.36f, 0.16f), H()), 0.08f);
                        BoxP(kit.Cloth, L(lx, hang ? top - Rr(0.1f, 0.45f) : top + Rr(0.16f, 0.36f), lz), new Vector3(s0, hang ? s0 * 1.4f : s0 * Rr(0.45f, 0.7f), s0),
                            q * Quaternion.Euler(Rr(-20f, 20f), Rr(0f, 90f), Rr(-20f, 20f)), lc);
                    }
                    for (int i = 0; i < 4; i++) Box(kit.Dark, L(dx + Rr(-1f, 1f), top - 0.08f, d * 0.5f + Rr(0.3f, 1.2f)), new Vector3(0.13f, 0.22f, 0.13f), yaw, J(new Color(0.3f, 0.12f, 0.3f), 0.1f));
                    if (Vines < 3) Debug.Log($"[TEB] a vine at {X:0} {Y:0}");
                    Vines++;
                }
            }
            // beside the door (one side or the other): a jar, a stone bench, pots with plants, firewood stacked; only where it
            // leaves the street and the neighbour clear (its own dice; no colliders but the bench)
            {
                float side = H() < 0.5f ? -1f : 1f, roll = H(), jx = Rr(-0.15f, 0.15f);
                float x = dx + side * Rr(1.25f, 1.7f);
                if (Mathf.Abs(x) < w * 0.5f - 0.5f && roll < 0.78f)
                {
                    float z = d * 0.5f + 0.42f, g = GL(x, z);
                    var p = PL(x, z);
                    bool ok = foot - g < 0.6f && ThebesGen.RoadDist(p.x, p.y, out _) > 0.25f && !OtherHouse(p.x, p.y, X, Y);
                    Color Hj(Color cc, float v = 0.06f) { float m = 1f + (H() * 2f - 1f) * v; return new Color(cc.r * m, cc.g * m, cc.b * m, 1f); }
                    if (ok && roll < 0.22f)
                    {
                        // a big jar or two
                        ModelProps.Spawn(models, "greek_amphora", L(x + jx, g, z), Rr(0.9f, 1.25f), Rr(0f, 360f), null, true, 0.02f);
                        if (H() < 0.5f) ModelProps.Spawn(models, "greek_amphora", L(x + side * 0.55f, g, z + 0.05f), Rr(0.7f, 0.95f), Rr(0f, 360f), null, true, 0.02f);
                    }
                    else if (ok && roll < 0.42f)
                    {
                        // a stone bench against the wall
                        float bx = dx + side * 1.75f;
                        if (Mathf.Abs(bx) < w * 0.5f - 0.9f)
                        {
                            var bp = PL(bx, d * 0.5f + 0.32f);
                            if (ThebesGen.RoadDist(bp.x, bp.y, out _) > 1f) Solid(kit.Stone, L(bx, g + 0.22f, d * 0.5f + 0.32f), new Vector3(1.5f, 0.44f, 0.45f), yaw, Hj(WallStone * 0.9f));
                            else Box(kit.Stone, L(bx, g + 0.22f, d * 0.5f + 0.32f), new Vector3(1.5f, 0.44f, 0.45f), yaw, Hj(WallStone * 0.9f)); // (by a street: nothing for the carts to catch on)
                            Box(kit.Stone, L(bx, g + 0.46f, d * 0.5f + 0.33f), new Vector3(1.6f, 0.06f, 0.5f), yaw, Hj(WallStone));
                        }
                    }
                    else if (ok && roll < 0.62f)
                    {
                        // pots with plants (two or three)
                        int n = 2 + (H() < 0.4f ? 1 : 0);
                        for (int i = 0; i < n; i++)
                        {
                            float px = x + side * i * 0.5f, ph = Rr(0.3f, 0.45f);
                            if (Mathf.Abs(px) > w * 0.5f - 0.25f) break;
                            Color clay = Hj(new Color(0.66f, 0.38f, 0.24f), 0.08f);
                            Box(kit.Plaster, L(px, g + ph * 0.5f, z - 0.1f), new Vector3(ph * 0.85f, ph, ph * 0.85f), yaw + Rr(0f, 45f), clay);
                            Box(kit.Plaster, L(px, g + ph - 0.02f, z - 0.1f), new Vector3(ph * 0.95f, 0.06f, ph * 0.95f), yaw, clay * 0.9f);
                            Color leaf = H() < 0.7f ? new Color(0.28f, 0.44f, 0.2f) : new Color(0.4f, 0.5f, 0.24f);
                            for (int j = 0; j < 3; j++)
                            {
                                float s0 = Rr(0.18f, 0.3f);
                                BoxP(kit.Cloth, L(px + Rr(-0.1f, 0.1f), g + ph + s0 * 0.5f + j * 0.08f, z - 0.1f + Rr(-0.1f, 0.1f)), new Vector3(s0, s0, s0), q * Quaternion.Euler(Rr(-20f, 20f), Rr(0f, 90f), Rr(-20f, 20f)), Hj(leaf, 0.1f));
                            }
                            if (H() < 0.35f) Box(kit.Cloth, L(px, g + ph + 0.3f, z - 0.1f), new Vector3(0.08f, 0.08f, 0.08f), yaw, H() < 0.5f ? new Color(0.8f, 0.2f, 0.18f) : new Color(0.9f, 0.86f, 0.7f)); // a flower
                        }
                    }
                    else if (ok)
                    {
                        // firewood stacked against the wall
                        int rows = 2 + (H() < 0.5f ? 1 : 0);
                        for (int r = 0; r < rows; r++)
                            for (int i = 0; i < 4 - (r == rows - 1 ? 1 : 0); i++)
                                BoxP(kit.Wood, L(x - 0.38f + i * 0.25f + (r % 2) * 0.12f, g + 0.11f + r * 0.2f, d * 0.5f + 0.32f), new Vector3(0.2f, 0.19f, 0.5f), q * Quaternion.Euler(0f, Rr(-6f, 6f), Rr(0f, 90f)), Hj(new Color(0.44f, 0.33f, 0.22f), 0.12f));
                    }
                }
            }
            // the sides, for the washing lines (not the stair's)
            float ly = foot + Mathf.Min(h - 0.45f, 3.05f);
            foreach (float s in new[] { 1f, -1f })
                if ((int)s != stairSide) SideWalls.Add((c + q * new Vector3(s * w * 0.5f, 0f, 0f), yaw + s * 90f, d * 0.5f, ly));
            return stairSide;
        }

        /// <summary>Inside (or right by) one of the map's houses other than the one at (X0, Y0).</summary>
        static bool OtherHouse(float X, float Y, float X0, float Y0)
        {
            var hs = ThebesMapFile.FixedHouses;
            if (hs == null) return false;
            foreach (var h in hs)
            {
                if (Mathf.Abs(h.x - X0) < 0.05f && Mathf.Abs(h.y - Y0) < 0.05f) continue;
                var v = new Vector2(X - h.x, -(Y - h.y));
                if (v.sqrMagnitude > (h.w + h.d + 2f) * (h.w + h.d + 2f)) continue;
                if (Mathf.Abs(Vector2.Dot(v, Ax(h.yaw))) < h.w * 0.5f + 0.4f && Mathf.Abs(Vector2.Dot(v, Fw(h.yaw))) < h.d * 0.5f + 0.4f) return true;
            }
            return false;
        }

        /// <summary>Washing hung on lines across the narrow gaps between two houses' sides that face each other (2.5-7 m apart,
        /// nothing between): a sagging rope, shirts and sheets on it. Once the whole city stands.</summary>
        static void WashingLines()
        {
            Physics.SyncTransforms();
            var used = new HashSet<int>();
            var dice = new System.Random(1717);
            float Rr(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            Color[] cloth = { new Color(0.92f, 0.9f, 0.84f), new Color(0.86f, 0.82f, 0.7f), new Color(0.75f, 0.3f, 0.22f), new Color(0.3f, 0.38f, 0.58f), new Color(0.82f, 0.66f, 0.3f), new Color(0.5f, 0.56f, 0.4f) };
            int n = 0;
            for (int i = 0; i < SideWalls.Count; i++)
            {
                if (used.Contains(i)) continue;
                var A = SideWalls[i];
                Vector3 na = Quaternion.Euler(0f, A.yaw, 0f) * Vector3.forward;
                for (int j = i + 1; j < SideWalls.Count; j++)
                {
                    if (used.Contains(j)) continue;
                    var B = SideWalls[j];
                    Vector3 ab = B.c - A.c; ab.y = 0f;
                    if (ab.sqrMagnitude > 64f) continue;
                    Vector3 nb = Quaternion.Euler(0f, B.yaw, 0f) * Vector3.forward;
                    if (Vector3.Dot(na, nb) > -0.95f) continue;
                    float gap = Vector3.Dot(ab, na);
                    if (gap < 2.5f || gap > 7f) continue;
                    // where the two walls overlap along their length, the line across the middle of it
                    Vector3 along = Vector3.Cross(Vector3.up, na);
                    float tb = Vector3.Dot(ab, along), lo = Mathf.Max(-A.half, tb - B.half) + 1f, hi = Mathf.Min(A.half, tb + B.half) - 1f;
                    if (hi < lo) continue;
                    if (dice.NextDouble() > 0.4) { used.Add(i); break; }
                    float t = Rr(lo, hi);
                    Vector3 pa = A.c + along * t, pb = pa + na * gap;
                    pa.y = A.y; pb.y = B.y;
                    Vector3 sa = pa + na * 0.3f, sb = pb - na * 0.3f;
                    if (Physics.Linecast(sa, sb, ~0, QueryTriggerInteraction.Ignore) || Physics.Linecast(sa + Vector3.down * 0.8f, sb + Vector3.down * 0.8f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    used.Add(i); used.Add(j);
                    var kit = Chunk(ThebesGen.PX((pa.x + pb.x) * 0.5f), ThebesGen.PY((pa.z + pb.z) * 0.5f));
                    float sag = 0.12f + gap * 0.04f;
                    Vector3 P(float u) => Vector3.Lerp(pa, pb, u) + Vector3.down * (sag * 4f * u * (1f - u));
                    // the hooks, the rope in four lengths
                    foreach (var e in new[] { pa, pb }) Box(kit.Iron, e, new Vector3(0.05f, 0.05f, 0.05f), 0f, Iron);
                    for (int s = 0; s < 4; s++)
                    {
                        Vector3 u0 = P(s / 4f), u1 = P((s + 1) / 4f), m = (u0 + u1) * 0.5f, dd = u1 - u0;
                        BoxP(kit.Dark, m, new Vector3(0.025f, 0.025f, dd.magnitude + 0.02f), Quaternion.LookRotation(dd), new Color(0.55f, 0.48f, 0.38f));
                    }
                    // the washing
                    float yawL = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
                    float u = Rr(0.12f, 0.22f);
                    while (u < 0.88f)
                    {
                        float cw = Rr(0.35f, 0.9f) / gap, ch = Rr(0.45f, 0.95f);
                        if (u + cw > 0.92f) break;
                        Vector3 top = P(u + cw * 0.5f);
                        Box(kit.Cloth, top + Vector3.down * ch * 0.5f, new Vector3(0.02f, ch, cw * gap), yawL + 90f + Rr(-4f, 4f), J(cloth[dice.Next(cloth.Length)], 0.06f));
                        u += cw + Rr(0.04f, 0.14f);
                    }
                    if (n < 3) Debug.Log($"[TEB] a washing line at {ThebesGen.PX(pa.x):0} {ThebesGen.PY(pa.z):0} - {ThebesGen.PX(pb.x):0} {ThebesGen.PY(pb.z):0}");
                    n++;
                    break;
                }
            }
            WashLines = n;
            Debug.Log($"[TEB] the houses: {Stairs} stairs up to a flat roof, {Vines} vines before a door, {n} washing lines between {SideWalls.Count} side walls");
            SideWalls.Clear();
        }
    }
}
