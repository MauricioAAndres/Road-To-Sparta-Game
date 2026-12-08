using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gladiator.Arena
{
    /// <summary>
    /// Atagino's garden: the block round his house (lawn all over it) behind an iron railing on a stone footing that closes
    /// behind the house too, gates north and south with torches, paths of flagstones, two fountains, hedges, flower beds and
    /// planters, pots by the door, an olive grove, cypresses along the way in, oaks and bushes. The house at the corner of the
    /// north street and the ring street is part of the property: the railing meets its walls. Built with the city (not the
    /// map's things: the editor does not move them).
    /// </summary>
    public static partial class ThebesCity
    {
        // the block: the street north (Y 1035), the houses west (to X 986), the street south (Y 1130), the ring street along
        // the wall cutting the south-east corner; the railing 1.1 m in from the ring's paving, in line with the back of the
        // corner house (centre 1106.45, 1050.55, 11.93 x 9.93). Atagino's house: X 1029-1061, Y 1067-1093, its door north.
        const float AtaginoFront = 1067f, AtaginoBack = 1093f;
        static readonly Vector2 CornerHouse = new Vector2(1106.45f, 1050.55f);
        const float CornerYaw = 137.29f, CornerHw = 5.97f, CornerHd = 4.97f;
        static readonly Vector2 DiagA = new Vector2(1105.43f, 1058.25f), DiagB = new Vector2(1031.9f, 1126f); // the railing along the ring street
        static readonly Vector2[] GardenEdge = { new Vector2(989f, 1039f), new Vector2(1115f, 1039f), new Vector2(1114.4f, 1050.3f), DiagA, DiagB, new Vector2(989f, 1126f) };
        static readonly Rect AtaginoHouse = new Rect(1027.5f, AtaginoFront - 1.5f, 35f, AtaginoBack - AtaginoFront + 3f);
        const float NorthGate = 1045f, SouthGate = 1006f;

        /// <summary>Is the plan point (with a margin) on the corner house?</summary>
        static bool OnCornerHouse(float X, float Y, float r)
        {
            float a = CornerYaw * Mathf.Deg2Rad;
            Vector2 u = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), f = new Vector2(Mathf.Sin(a), -Mathf.Cos(a)), d = new Vector2(X, Y) - CornerHouse;
            return Mathf.Abs(Vector2.Dot(d, u)) < CornerHw + r && Mathf.Abs(Vector2.Dot(d, f)) < CornerHd + r;
        }

        static void AtaginoGarden()
        {
            int props = 0, trees = 0;
            float Yaw(float X, float Y) => Hash01(Mathf.RoundToInt(X * 5f), Mathf.RoundToInt(Y * 5f)) * 360f;
            float Jit(float X, float Y, int s) => Hash01(Mathf.RoundToInt(X * 3f) + s * 977, Mathf.RoundToInt(Y * 3f) - s * 331) - 0.5f;
            void Prop(string kind, float X, float Y, float yaw, float tall = 0f)
            {
                if (tall <= 0f) tall = ThebesProps.Tall(kind);
                var pos = W(X, G(X, Y) - 0.03f, Y);
                ThebesProps.Build(models, kind, pos, tall, yaw); props++;
                if (ThebesProps.Lit(kind, out var fl, out float fs, out float fr, out float fi)) { float sc = tall / ThebesProps.Tall(kind); Flame(pos + Quaternion.Euler(0f, yaw, 0f) * (fl * sc), fs * sc, fr, fi); }
            }
            void Plant(string kind, float X, float Y, float tall)
            {
                if (ModelProps.Spawn(models, kind, ThebesGen.At(X, Y, -0.15f), tall, Yaw(X, Y), null, true, 0.006f) != null) trees++;
                if (kind == "oak_tree") ThebesProps.Planter(models, W(X, G(X, Y) - 0.03f, Y), tall * OakPlanter);
            }
            float Look(float X, float Y, float tX, float tY) => Mathf.Atan2(tX - X, -(tY - Y)) * Mathf.Rad2Deg; // the yaw that looks at the target
            var paths = new List<Rect>(); var paved = new List<Rect>();
            void Path(float X0, float Y0, float X1, float Y1) { Pave(X0, Y0, X1, Y1, PathStone, 0.08f); paved.Add(Rect.MinMaxRect(X0, Y0, X1, Y1)); paths.Add(Rect.MinMaxRect(X0 - 0.6f, Y0 - 0.6f, X1 + 0.6f, Y1 + 0.6f)); }
            bool Room(float X, float Y, float r)
            {
                if (!ThebesGen.Inside(GardenEdge, X, Y)) return false;
                for (int i = 0; i < GardenEdge.Length; i++)
                {
                    Vector2 a = GardenEdge[i], ab = GardenEdge[(i + 1) % GardenEdge.Length] - a; var p = new Vector2(X, Y);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    if ((p - (a + ab * t)).magnitude < r + 0.6f) return false;
                }
                if (OnCornerHouse(X, Y, r + 0.8f)) return false;
                var me = new Rect(X - r, Y - r, r * 2f, r * 2f);
                if (me.Overlaps(AtaginoHouse)) return false;
                foreach (var pr in paths) if (me.Overlaps(pr)) return false;
                return true;
            }

            // ---- the railing: north (the gate before the door), east to the corner house, along the ring street from the
            // back of that house (Atagino's house well inside), south (a gate), west behind the neighbours' houses
            const float gate = 3.4f;
            Railing(new Vector2(989f, 1039f), new Vector2(NorthGate - gate * 0.5f, 1039f));
            Railing(new Vector2(NorthGate + gate * 0.5f, 1039f), new Vector2(1115f, 1039f));
            Railing(new Vector2(1115f, 1039f), new Vector2(1114.4f, 1050.3f));
            Railing(DiagA + new Vector2(-0.15f, 0.15f), DiagB);
            Railing(DiagB, new Vector2(SouthGate + gate * 0.5f, 1126f));
            Railing(new Vector2(SouthGate - gate * 0.5f, 1126f), new Vector2(989f, 1126f));
            Railing(new Vector2(989f, 1126f), new Vector2(989f, 1039f));
            GatePillars(new Vector2(NorthGate, 1039f), true, props: ref props);
            GatePillars(new Vector2(SouthGate, 1126f), true, props: ref props);
            Prop("torch_ground", NorthGate - 2.6f, 1037.9f, 0f); Prop("torch_ground", NorthGate + 2.6f, 1037.9f, 0f);
            Prop("torch_ground", SouthGate - 2.6f, 1127.1f, 0f); Prop("torch_ground", SouthGate + 2.6f, 1127.1f, 0f);

            // ---- the paths of flagstones
            Path(NorthGate - 1.7f, 1039f, NorthGate + 1.7f, AtaginoFront - 4.5f);     // from the north gate to the door
            Path(1022f, AtaginoFront - 4.5f, 1068f, AtaginoFront - 1.5f);             // the terrace before the house
            Path(989f, 1050.8f, 1094.4f, 1053.2f);                                    // east-west
            Path(1092f, 1045.8f, 1094.4f, 1050.8f); Path(1094.4f, 1045.8f, 1100.2f, 1048.2f); // on to the corner house's door
            Path(SouthGate - 1.2f, 1053.2f, SouthGate + 1.2f, 1126f);                 // north-south, to the south gate
            Path(1023.4f, AtaginoFront - 1.5f, 1025.8f, AtaginoBack + 4.9f);          // down the house's west side
            Path(SouthGate + 1.2f, AtaginoBack + 2.5f, 1058f, AtaginoBack + 4.9f);    // behind the house
            Path(1064.2f, AtaginoFront - 1.5f, 1066.6f, 1084f);                       // down its east side
            Path(SouthGate - 6f, 1046f, SouthGate + 6f, 1058f);                       // the fountain's square
            Path(NorthGate - 5f, 1047f, NorthGate + 5f, 1057f);                       // the small fountain's square

            // ---- the fountains, benches round them, bronze lamps at the big one's corners
            Prop("fountain_big", SouthGate, 1052f, 0f);
            Prop("fountain_mid", NorthGate, 1052f, 0f);
            foreach (var (bx, by) in new[] { (-5f, -5f), (5f, -5f), (-5f, 5f), (5f, 5f) }) Prop("bench_stone", SouthGate + bx, 1052f + by, Look(SouthGate + bx, 1052f + by, SouthGate, 1052f));
            foreach (var (lx, ly) in new[] { (-6.6f, -6.6f), (6.6f, -6.6f), (-6.6f, 6.6f), (6.6f, 6.6f) }) Prop("lamp_bronze", SouthGate + lx, 1052f + ly, 0f);
            foreach (var (bx, by) in new[] { (-4f, -3.7f), (4f, 3.7f) }) Prop("bench_mix", NorthGate + bx, 1052f + by, Look(NorthGate + bx, 1052f + by, NorthGate, 1052f));

            // ---- cypresses along the way in, pots by the door and on the terrace
            foreach (float y in new[] { 1042.6f, AtaginoFront - 7.4f })
                foreach (float x in new[] { NorthGate - 3.8f, NorthGate + 3.8f }) Plant("cypress_tree", x, y, 6.5f + Jit(x, y, 1) * 1.2f);
            Prop("pot_big", NorthGate - 2.8f, AtaginoFront - 2.1f, 0f); Prop("pot_big", NorthGate + 2.8f, AtaginoFront - 2.1f, 0f);
            for (float x = 1024f; x <= 1066.5f; x += 3f) if (Mathf.Abs(x - NorthGate) > 3.5f) Prop(((int)x) % 2 == 0 ? "pot_flowers" : "pot_plant", x, AtaginoFront - 4.9f, Yaw(x, 1062f));
            foreach (float x in new[] { NorthGate - 2.9f, NorthGate + 2.9f }) { Prop("pot_plant", x, 1040.4f, 0f); Prop("pot_flowers", x, 1044.6f, 0f); }

            // ---- hedges along the east-west path (gaps at the crossings)
            for (float x = 991f; x < 1093f; x += 2.05f)
            {
                if (Mathf.Abs(x - SouthGate) < 7.5f || Mathf.Abs(x - NorthGate) < 6.5f) continue;
                Prop("hedge", x, 1049.6f, 0f);
                if (x < 1090f) Prop("hedge", x, 1054.4f, 0f);
            }
            // hedges along the north-south path, benches in their gaps
            float[] benchW = { 1068f, 1086f, 1112f }, benchE = { 1077f, 1104f };
            bool Near(float y, float[] ys) { foreach (float b in ys) if (Mathf.Abs(y - b) < 1.6f) return true; return false; }
            for (float y = 1060f; y < 1124f; y += 2.05f)
            {
                if (Mathf.Abs(y - (AtaginoBack + 3.7f)) < 3.5f) continue;
                if (!Near(y, benchW)) Prop("hedge", SouthGate - 2.4f, y, 90f);
                if (!Near(y, benchE)) Prop("hedge", SouthGate + 2.4f, y, 90f);
            }
            foreach (float y in benchW) Prop("bench_wood", SouthGate - 2.2f, y, 90f);
            foreach (float y in benchE) Prop("bench_wood", SouthGate + 2.2f, y, -90f);

            // ---- flower beds along the railing inside, north; round planters and loose flowers on the lawn below them
            for (float x = 992f; x < 1106f; x += 3.2f)
                if (Mathf.Abs(x - NorthGate) >= 5f && Room(x, 1041.3f, 0.3f)) Prop("flowerbed", x, 1041.3f, 0f);
            var planters = new List<float>();
            for (float x = 996f; x < 1100f; x += 12f)
                if (Room(x, 1045.6f, 1.4f)) { Prop("planter_round", x, 1045.6f, Yaw(x, 1045f)); planters.Add(x); }
            for (float x = 991f; x < 1104f; x += 2.6f)
                for (float y = 1043.2f; y < 1048.6f; y += 2.2f)
                {
                    float fx = x + Jit(x, y, 2) * 1.6f, fy = y + Jit(x, y, 3) * 1.2f;
                    if (Jit(x, y, 4) > 0.15f || !Room(fx, fy, 0.4f)) continue;
                    bool nearPlanter = false; foreach (float px in planters) if (Mathf.Abs(fx - px) < 2f) nearPlanter = true;
                    if (!nearPlanter) Prop("flowers", fx, fy, Yaw(fx, fy));
                }
            // before the corner house: pots by its door
            Prop("pot_flowers", 1093f, 1044.9f, 0f); Prop("pot_plant", 1101.2f, 1044.6f, 0f);

            // ---- the olive grove, south-west (rows, a little uneven)
            for (float x = 992.5f; x < 1022f; x += 6.5f)
                for (float y = 1059f; y < 1124f; y += 7f)
                {
                    float tx = x + Jit(x, y, 5) * 1.4f, ty = y + Jit(x, y, 6) * 1.6f;
                    if (Room(tx, ty, 1.5f)) Plant("olive_tree", tx, ty, 4.6f + Jit(x, y, 7) * 1.4f);
                }

            // ---- the east: oaks in their planters, square planters, flowers; a bench at the end of the east path
            foreach (var (ox, oy) in new[] { (1074f, 1060f), (1087f, 1059.5f), (1075f, 1074f), (1100f, 1056.5f) })
                if (Room(ox, oy, 1.8f)) Plant("oak_tree", ox, oy, 8f + Jit(ox, oy, 8) * 1.5f);
            foreach (var (sx, sy) in new[] { (1083f, 1067f), (1070f, 1088f), (1060f, 1100f) })
                if (Room(sx, sy, 0.9f)) Prop("planter_square", sx, sy, 0f);
            Prop("bench_wood", 1065.4f, 1085.4f, 180f);
            for (float x = 1068f; x < 1100f; x += 2.4f)
                for (float y = 1062f; y < 1100f; y += 2.4f)
                {
                    float fx = x + Jit(x, y, 14) * 1.6f, fy = y + Jit(x, y, 15) * 1.6f;
                    if (Jit(x, y, 16) > -0.2f || !Room(fx, fy, 0.5f)) continue;
                    Prop("flowers", fx, fy, Yaw(fx, fy));
                }
            // bushes along the railing: west, south, and along the ring street
            for (float y = 1058f; y < 1124f; y += 5f) if (Room(991.6f, y, 0.6f)) Plant("greek_bush", 991.6f + Jit(991f, y, 9), y, 1.6f + Jit(y, 991f, 10) * 0.5f);
            for (float x = 993f; x < 1030f; x += 5.5f) if (Mathf.Abs(x - SouthGate) > 4f && Room(x, 1123.4f, 0.6f)) Plant("greek_bush", x, 1123.4f + Jit(x, 1123f, 11) * 0.5f, 1.6f + Jit(1123f, x, 12) * 0.5f);
            for (float t = 0.05f; t < 0.97f; t += 0.085f)
            {
                var p = Vector2.Lerp(DiagA, DiagB, t) + new Vector2(-1.7f, -1.5f);
                if (Room(p.x, p.y, 0.6f)) Plant("greek_bush", p.x, p.y, 1.8f + Jit(p.x, p.y, 13) * 0.5f);
            }

            Lawn(paved);
            Debug.Log($"[TEB] Atagino's garden: {props} things, {trees} trees");
        }

        /// <summary>Grass over the whole garden (not under the houses nor the paths): 1 m squares that follow the ground.</summary>
        static void Lawn(List<Rect> paved)
        {
            const float cell = 1f;
            var b = new MeshBuilder();
            var corners = new Dictionary<long, int>();
            Color grass = new Color(0.46f, 0.6f, 0.28f);
            int V(int cx, int cy)
            {
                long key = ((long)cx << 32) | (uint)cy;
                if (corners.TryGetValue(key, out int vi)) return vi;
                float X = cx * cell, Y = cy * cell;
                var tint = grass * (0.88f + 0.2f * Noise(X * 0.15f, Y * 0.15f)); tint.a = 1f;
                vi = b.Add(W(X, G(X, Y) + 0.035f, Y), Vector3.up, new Vector2(X / 3f, -Y / 3f), tint);
                corners[key] = vi; return vi;
            }
            int n = 0;
            for (int ix = 989; ix < 1116; ix++)
                for (int iy = 1039; iy < 1126; iy++)
                {
                    float X = ix + 0.5f, Y = iy + 0.5f;
                    if (!ThebesGen.Inside(GardenEdge, X, Y) || AtaginoHouse.Contains(new Vector2(X, Y)) || OnCornerHouse(X, Y, 0.2f)) continue;
                    bool onPath = false; foreach (var r in paved) if (r.Contains(new Vector2(X, Y))) { onPath = true; break; }
                    if (onPath) continue;
                    b.Quad(V(ix, iy), V(ix + 1, iy), V(ix + 1, iy + 1), V(ix, iy + 1));
                    n++;
                }
            var mat = Chapter1Land.Painted("teb_lawn", GrassTexture());
            var go = PS2Spawn.Mesh(Root, "atagino_lawn", b.Build("atagino_lawn"), Vector3.zero, mat);
            var mr = go.GetComponent<MeshRenderer>(); mr.receiveShadows = true; mr.shadowCastingMode = ShadowCastingMode.Off;
            Debug.Log($"[TEB] Atagino's lawn: {n} m2");
        }

        static Texture2D grassTex;
        /// <summary>A lawn's texture, grey (the vertices tint it): soft patches, short dark and light blades.</summary>
        static Texture2D GrassTexture()
        {
            if (grassTex != null) return grassTex;
            const int S = 128;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float v = 0.8f + 0.25f * Fbm(x * 2, y * 2, S * 2);
                    float h = Hash01(x, y * 3 + 7);
                    if (h > 0.93f) v *= 1.18f; else if (h < 0.08f) v *= 0.78f;
                    if (Hash01(x * 7 + 1, y) > 0.97f) v *= 0.85f;
                    byte c = (byte)Mathf.Clamp(v * 225f, 0f, 255f);
                    px[y * S + x] = new Color32(c, c, c, 255);
                }
            grassTex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "lawn", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat, anisoLevel = 2 };
            grassTex.SetPixels32(px); grassTex.Apply(true);
            return grassTex;
        }

        /// <summary>An iron railing on a stone footing from <paramref name="a"/> to <paramref name="b"/> (plan), in 2 m bays.</summary>
        static void Railing(Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a; float len = ab.magnitude;
            if (len < 0.4f) return;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 2f));
            float bay = len / n, yaw = Mathf.Atan2(ab.y, ab.x) * Mathf.Rad2Deg; // (local x along the railing)
            var q = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i < n; i++)
            {
                Vector2 m = a + ab * ((i + 0.5f) / n);
                float g = G(m.x, m.y);
                Vector3 c = W(m.x, g, m.y);
                Box(k.Stone, c + Vector3.up * 0.06f, new Vector3(bay + 0.02f, 0.4f, 0.32f), yaw, J2(WallStone * 0.95f, m.x, m.y));
                foreach (float s in i == n - 1 ? new[] { -1f, 1f } : new[] { -1f })
                    Box(k.Stone, c + q * new Vector3(s * bay * 0.5f, 0.6f, 0f), new Vector3(0.24f, 1.2f, 0.34f), yaw, WallStone * 0.8f);
                int bars = Mathf.Max(3, Mathf.RoundToInt((bay - 0.3f) / 0.18f));
                for (int j = 0; j < bars; j++)
                {
                    float x = -bay * 0.5f + 0.2f + (bay - 0.4f) * j / (bars - 1);
                    Box(k.Iron, c + q * new Vector3(x, 0.66f, 0f), new Vector3(0.03f, 0.74f, 0.03f), yaw, Iron);
                    BoxP(k.Iron, c + q * new Vector3(x, 1.06f, 0f), new Vector3(0.06f, 0.06f, 0.06f), q * Quaternion.Euler(0f, 0f, 45f), Iron);
                }
                foreach (float y in new[] { 0.36f, 0.96f }) Box(k.Iron, c + q * new Vector3(0f, y, 0f), new Vector3(bay - 0.2f, 0.04f, 0.04f), yaw, Iron);
                Col(c + Vector3.up * 0.55f, new Vector3(bay, 1.5f, 0.34f), yaw);
            }
        }

        /// <summary>The two stone pillars of a gate in the railing (its middle <paramref name="at"/>; along x or along y).</summary>
        static void GatePillars(Vector2 at, bool alongX, ref int props)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                Vector2 p = at + (alongX ? new Vector2(s * 2.05f, 0f) : new Vector2(0f, s * 2.05f));
                float g = G(p.x, p.y);
                Solid(k.Stone, W(p.x, g + 1.05f, p.y), new Vector3(0.7f, 2.5f, 0.7f), 0f, J2(WallStone, p.x, p.y));
                Box(k.Stone, W(p.x, g + 2.36f, p.y), new Vector3(0.9f, 0.16f, 0.9f), 0f, Marble);
                Box(k.Stone, W(p.x, g + 2.55f, p.y), new Vector3(0.42f, 0.24f, 0.42f), 45f, Marble * 0.95f);
                props++;
            }
        }
    }
}
