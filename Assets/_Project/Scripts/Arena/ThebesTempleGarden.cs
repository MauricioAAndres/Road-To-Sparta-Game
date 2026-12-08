using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gladiator.Arena
{
    /// <summary>
    /// The garden of Artemis's temple: its whole lot behind an iron railing on a stone footing (as Atagino's), gates where
    /// the streets come in and two more (south, before the temple's steps; west, toward the square with the well), lawn all
    /// over, paths of flagstones, a cypress avenue to the steps, a great fountain west and another east with benches and
    /// bronze lamps, hedges along the south walk, flower beds along the railing, an olive grove, oaks in their planters,
    /// pines and bushes. The streets through it (the ring round the temple, the two that reach it) stay as they are: the
    /// railing opens where any of the map's streets crosses it, wherever they are drawn.
    /// </summary>
    public static partial class ThebesCity
    {
        static void ArtemisGarden()
        {
            var lot = ThebesGen.LotOf("artemis");
            float X0 = lot.C.x - lot.Half.x, X1 = lot.C.x + lot.Half.x, Y0 = lot.C.y - lot.Half.y, Y1 = lot.C.y + lot.Half.y;
            float TX = lot.C.x, TY = lot.C.y;                       // the temple (14 x 24, its front south)
            var templeBase = Rect.MinMaxRect(TX - 10.5f, TY - 15.5f, TX + 10.5f, TY + 19f); // its steps and the ramp before them
            var statue = new Vector2(TX + 14f, TY + 18f);
            float SouthGate = TX, WestGate = TY;
            int props = 0, trees = 0;

            float Yaw(float X, float Y) => Hash01(Mathf.RoundToInt(X * 5f), Mathf.RoundToInt(Y * 5f)) * 360f;
            float Jit(float X, float Y, int s) => Hash01(Mathf.RoundToInt(X * 3f) + s * 977, Mathf.RoundToInt(Y * 3f) - s * 331) - 0.5f;
            float Look(float X, float Y, float tX, float tY) => Mathf.Atan2(tX - X, -(tY - Y)) * Mathf.Rad2Deg;
            float Road(float X, float Y) => ThebesGen.RoadDist(X, Y, out _);
            var taken = new List<Vector3>();                         // things put (x, y, radius)
            void Prop(string kind, float X, float Y, float yaw, float tall = 0f, float r = 0.5f)
            {
                if (tall <= 0f) tall = ThebesProps.Tall(kind);
                var pos = W(X, G(X, Y) - 0.03f, Y);
                ThebesProps.Build(models, kind, pos, tall, yaw); props++; taken.Add(new Vector3(X, Y, r));
                if (ThebesProps.Lit(kind, out var fl, out float fs, out float fr, out float fi)) { float sc = tall / ThebesProps.Tall(kind); Flame(pos + Quaternion.Euler(0f, yaw, 0f) * (fl * sc), fs * sc, fr, fi); }
            }
            void Plant(string kind, float X, float Y, float tall, float r)
            {
                if (ModelProps.Spawn(models, kind, ThebesGen.At(X, Y, -0.15f), tall, Yaw(X, Y), null, true, 0.006f) != null) trees++;
                if (kind == "oak_tree") ThebesProps.Planter(models, W(X, G(X, Y) - 0.03f, Y), tall * OakPlanter);
                taken.Add(new Vector3(X, Y, r));
            }
            var paved = new List<Rect>();
            void Path(float a0, float b0, float a1, float b1) { Pave(a0, b0, a1, b1, PathStone, 0.08f); paved.Add(Rect.MinMaxRect(a0, b0, a1, b1)); }
            bool Room(float X, float Y, float r)
            {
                if (X < X0 + r + 0.7f || X > X1 - r - 0.7f || Y < Y0 + r + 0.7f || Y > Y1 - r - 0.7f) return false;
                if (Road(X, Y) < r + 0.5f) return false;
                var me = new Rect(X - r, Y - r, r * 2f, r * 2f);
                if (me.Overlaps(templeBase)) return false;
                foreach (var p in paved) if (me.Overlaps(new Rect(p.x - 0.5f, p.y - 0.5f, p.width + 1f, p.height + 1f))) return false;
                if ((new Vector2(X, Y) - statue).magnitude < r + 1.5f) return false;
                foreach (var t in taken) if ((new Vector2(X - t.x, Y - t.y)).magnitude < r + t.z) return false;
                return true;
            }

            // ---- the railing round the lot: open where a street crosses it (and at the two gates), pillars either side
            const float half = 1.7f; // half a gate
            var corners = new[] { new Vector2(X0, Y0), new Vector2(X1, Y0), new Vector2(X1, Y1), new Vector2(X0, Y1) };
            int gates = 0;
            for (int e = 0; e < 4; e++)
            {
                Vector2 a = corners[e], b = corners[(e + 1) % 4], ab = b - a; float len = ab.magnitude; Vector2 dir = ab / len;
                // the open stretches along this side (distances from a)
                var open = new List<Vector2>();
                if (e == 2) open.Add(new Vector2((X1 - SouthGate) - half, (X1 - SouthGate) + half)); // south (from the east corner)
                if (e == 3) open.Add(new Vector2((Y1 - WestGate) - half, (Y1 - WestGate) + half));   // west (from the south corner)
                float st = -1f;
                for (float s = 0f; s <= len + 0.01f; s += 0.25f)
                {
                    var p = a + dir * s;
                    bool on = Road(p.x, p.y) < 0.4f;
                    if (on && st < 0f) st = s;
                    if ((!on || s + 0.25f > len) && st >= 0f) { open.Add(new Vector2(st - 0.3f, s + 0.3f)); st = -1f; }
                }
                open.Sort((u, v) => u.x.CompareTo(v.x));
                // merge those that touch
                for (int i = 0; i + 1 < open.Count; i++)
                    if (open[i + 1].x < open[i].y + 2f) { open[i] = new Vector2(open[i].x, Mathf.Max(open[i].y, open[i + 1].y)); open.RemoveAt(i + 1); i--; }
                float from = 0f;
                foreach (var o in open)
                {
                    if (o.x - 0.7f > from + 0.4f) Railing(a + dir * from, a + dir * (o.x - 0.7f));
                    foreach (float s in new[] { o.x - 0.35f, o.y + 0.35f })
                        if (s > 0.3f && s < len - 0.3f) { GatePillar(a + dir * s); }
                    from = o.y + 0.7f; gates++;
                }
                if (len > from + 0.4f) Railing(a + dir * from, b);
            }
            // torches outside the two gates
            Prop("torch_ground", SouthGate - 2.7f, Y1 + 1.2f, 0f); Prop("torch_ground", SouthGate + 2.7f, Y1 + 1.2f, 0f);
            Prop("torch_ground", X0 - 1.2f, WestGate - 2.7f, 90f); Prop("torch_ground", X0 - 1.2f, WestGate + 2.7f, 90f);

            // ---- the paths
            float ringS = templeBase.yMax;                                   // the foot of the ramp
            Path(SouthGate - 1.7f, ringS, SouthGate + 1.7f, Y1 + 11f);        // the avenue: from the street south, in by the gate, to the steps
            Path(X0, WestGate - 1.7f, TX - 13f, WestGate + 1.7f);              // the west gate to the ring round the temple
            float fwX = X0 + 17f;                                            // the great fountain, on the west way
            Path(fwX - 6.5f, WestGate - 6.5f, fwX + 6.5f, WestGate + 6.5f);
            float sw = Y1 - 6.4f;                                            // the south walk, east to west
            Path(X0 + 1.5f, sw - 1.1f, X1 - 1.5f, sw + 1.1f);
            float feX = X1 - 16f, feY = Y0 + 14f;                             // the east fountain, its square, the way to the ring
            Path(feX - 5.5f, feY - 5.5f, feX + 5.5f, feY + 5.5f);
            Path(TX + 12.5f, feY - 1.2f, feX - 5.5f, feY + 1.2f);

            // ---- the fountains, benches round them, lamps
            Prop("fountain_big", fwX, WestGate, 0f, 0f, 3.5f);
            foreach (var (bx, by) in new[] { (-4.6f, -4.6f), (4.6f, -4.6f), (-4.6f, 4.6f), (4.6f, 4.6f) }) Prop("bench_stone", fwX + bx, WestGate + by, Look(fwX + bx, WestGate + by, fwX, WestGate));
            foreach (var (lx, ly) in new[] { (-6.9f, -6.9f), (6.9f, -6.9f), (-6.9f, 6.9f), (6.9f, 6.9f) }) Prop("lamp_bronze", fwX + lx, WestGate + ly, 0f);
            Prop("fountain_mid", feX, feY, 0f, 0f, 2.5f);
            foreach (var (bx, by) in new[] { (-3.8f, -3.6f), (3.8f, 3.6f), (3.8f, -3.6f), (-3.8f, 3.6f) }) Prop("bench_mix", feX + bx, feY + by, Look(feX + bx, feY + by, feX, feY));
            foreach (var (lx, ly) in new[] { (-5.9f, -5.9f), (5.9f, 5.9f) }) Prop("lamp_bronze", feX + lx, feY + ly, 0f);

            // ---- the cypress avenue to the steps, pots at its gate and at the foot of the ramp
            for (float y = ringS + 2.2f; y < Y1 - 1f; y += 3.6f)
                foreach (float s in new[] { -1f, 1f })
                {
                    float x = SouthGate + s * 3.2f;
                    if (Mathf.Abs(y - sw) < 2.2f) continue;
                    if (Room(x, y, 0.6f)) Plant("cypress_tree", x, y, 6.8f + Jit(x, y, 1) * 1.2f, 0.9f);
                }
            foreach (float s in new[] { -1f, 1f }) { Prop("pot_big", SouthGate + s * 2.6f, ringS + 0.8f, 0f, 0f, 0.6f); Prop("pot_big", SouthGate + s * 2.6f, Y1 - 1.6f, 0f, 0f, 0.6f); }
            // and at the west gate
            foreach (float s in new[] { -1f, 1f }) { Prop("pot_flowers", X0 + 1.6f, WestGate + s * 2.6f, 0f, 0f, 0.5f); }

            // ---- hedges along the south walk (gaps at the avenue and the ends), benches in some gaps
            float[] benches = { X0 + 20f, X0 + 34f, X1 - 30f, X1 - 14f };
            bool NearBench(float x) { foreach (float b in benches) if (Mathf.Abs(x - b) < 1.6f) return true; return false; }
            for (float x = X0 + 3f; x < X1 - 3f; x += 2.05f)
            {
                if (Mathf.Abs(x - SouthGate) < 4.2f) continue;
                if (Room(x, sw - 2.1f, 0.4f) && !NearBench(x)) Prop("hedge", x, sw - 2.1f, 0f, 0f, 0.9f);
                if (Room(x, sw + 2.1f, 0.4f)) Prop("hedge", x, sw + 2.1f, 0f, 0f, 0.9f);
            }
            foreach (float x in benches) if (Room(x, sw - 1.9f, 0.3f)) Prop("bench_wood", x, sw - 1.9f, 180f, 0f, 0.8f);

            // ---- flower beds along the railing inside: south (beyond the hedge) and north
            for (float x = X0 + 2.5f; x < X1 - 2f; x += 3.2f)
            {
                if (Mathf.Abs(x - SouthGate) > 4.5f && Room(x, Y1 - 1.5f, 0.3f)) Prop("flowerbed", x, Y1 - 1.5f, 0f, 0f, 0.8f);
                if (Room(x, Y0 + 1.5f, 0.3f)) Prop("flowerbed", x, Y0 + 1.5f, 0f, 0f, 0.8f);
            }
            // round planters and loose flowers in the strip north of the temple
            for (float x = X0 + 30f; x < X1 - 4f; x += 11f)
                if (Room(x, Y0 + 6.5f, 1.4f)) Prop("planter_round", x, Y0 + 6.5f, Yaw(x, Y0), 0f, 1.6f);
            for (float x = X0 + 2f; x < X1 - 2f; x += 2.6f)
                for (float y = Y0 + 3f; y < Y0 + 12f; y += 2.2f)
                {
                    float fx = x + Jit(x, y, 2) * 1.6f, fy = y + Jit(x, y, 3) * 1.2f;
                    if (Jit(x, y, 4) > 0.05f || !Room(fx, fy, 0.4f)) continue;
                    Prop("flowers", fx, fy, Yaw(fx, fy), 0f, 0.4f);
                }

            // ---- the olive grove, north-west (rows, a little uneven; the street to the temple runs through it)
            for (float x = X0 + 3.5f; x < TX - 14f; x += 6.5f)
                for (float y = Y0 + 4f; y < WestGate - 8f; y += 6.8f)
                {
                    float tx = x + Jit(x, y, 5) * 1.4f, ty = y + Jit(x, y, 6) * 1.6f;
                    if (Room(tx, ty, 1.5f)) Plant("olive_tree", tx, ty, 4.6f + Jit(x, y, 7) * 1.4f, 2f);
                }
            // ---- south-west, between the fountain and the walk: oaks in their planters, square planters, flowers
            foreach (var (ox, oy) in new[] { (X0 + 6f, WestGate + 12f), (X0 + 27f, WestGate + 11f), (TX - 22f, WestGate + 4f) })
                if (Room(ox, oy, 1.8f)) Plant("oak_tree", ox, oy, 8f + Jit(ox, oy, 8) * 1.5f, 2.4f);
            foreach (var (sx, sy) in new[] { (X0 + 16f, sw - 6f), (TX - 16f, sw - 5f) })
                if (Room(sx, sy, 0.9f)) Prop("planter_square", sx, sy, 0f, 0f, 1.1f);
            // ---- east: oaks and pines round the east fountain, square planters south of the street
            foreach (var (ox, oy) in new[] { (feX - 9f, feY + 11f), (X1 - 4f, feY + 10f), (TX + 15f, Y0 + 5f) })
                if (Room(ox, oy, 1.8f)) Plant("oak_tree", ox, oy, 8f + Jit(ox, oy, 8) * 1.5f, 2.4f);
            foreach (var (px, py) in new[] { (X1 - 4f, sw - 9f), (X1 - 14f, sw - 6f), (TX + 18f, sw - 5f) })
                if (Room(px, py, 1.2f)) Plant("pine_tree", px, py, 7.5f + Jit(px, py, 9) * 1.5f, 1.6f);
            foreach (var (sx, sy) in new[] { (X1 - 9f, sw - 4f), (TX + 24f, sw - 9f) })
                if (Room(sx, sy, 0.9f)) Prop("planter_square", sx, sy, 0f, 0f, 1.1f);
            // flowers here and there on the lawn (south half)
            for (float x = X0 + 2f; x < X1 - 2f; x += 2.4f)
                for (float y = WestGate - 6f; y < sw - 2.5f; y += 2.4f)
                {
                    float fx = x + Jit(x, y, 14) * 1.6f, fy = y + Jit(x, y, 15) * 1.6f;
                    if (Jit(x, y, 16) > -0.25f || !Room(fx, fy, 0.5f)) continue;
                    Prop("flowers", fx, fy, Yaw(fx, fy), 0f, 0.4f);
                }
            // bushes along the railing, east and west
            for (float y = Y0 + 4f; y < sw - 3f; y += 5f)
            {
                if (Room(X0 + 1.6f, y, 0.6f)) Plant("greek_bush", X0 + 1.6f, y + Jit(X0, y, 9), 1.6f + Jit(y, X0, 10) * 0.5f, 0.9f);
                if (Room(X1 - 1.6f, y, 0.6f)) Plant("greek_bush", X1 - 1.6f, y + Jit(X1, y, 9), 1.6f + Jit(y, X1, 10) * 0.5f, 0.9f);
            }

            // ---- the lawn: the whole lot, but not the streets, the temple, the paths
            LawnWhere("artemis_lawn", Mathf.FloorToInt(X0), Mathf.CeilToInt(X1), Mathf.FloorToInt(Y0), Mathf.CeilToInt(Y1), (X, Y) =>
            {
                if (X < X0 + 0.3f || X > X1 - 0.3f || Y < Y0 + 0.3f || Y > Y1 - 0.3f) return false;
                if (Road(X, Y) < 0.3f) return false;
                if (templeBase.Contains(new Vector2(X, Y))) return false;
                foreach (var p in paved) if (p.Contains(new Vector2(X, Y))) return false;
                return true;
            });
            Debug.Log($"[TEB] Artemis's garden: {props} things, {trees} trees, {gates} gates in the railing");
        }

        /// <summary>A gate's stone pillar in a railing.</summary>
        static void GatePillar(Vector2 p)
        {
            float g = G(p.x, p.y);
            Solid(k.Stone, W(p.x, g + 1.05f, p.y), new Vector3(0.7f, 2.5f, 0.7f), 0f, J2(WallStone, p.x, p.y));
            Box(k.Stone, W(p.x, g + 2.36f, p.y), new Vector3(0.9f, 0.16f, 0.9f), 0f, Marble);
            Box(k.Stone, W(p.x, g + 2.55f, p.y), new Vector3(0.42f, 0.24f, 0.42f), 45f, Marble * 0.95f);
        }

        /// <summary>Grass on the 1 m squares from (x0, y0) to (x1, y1) whose middle <paramref name="grass"/> says yes to.</summary>
        static void LawnWhere(string name, int x0, int x1, int y0, int y1, System.Func<float, float, bool> grass)
        {
            var b = new MeshBuilder();
            var corners = new Dictionary<long, int>();
            Color green = new Color(0.46f, 0.6f, 0.28f);
            int V(int cx, int cy)
            {
                long key = ((long)cx << 32) | (uint)cy;
                if (corners.TryGetValue(key, out int vi)) return vi;
                var tint = green * (0.88f + 0.2f * Noise(cx * 0.15f, cy * 0.15f)); tint.a = 1f;
                vi = b.Add(W(cx, G(cx, cy) + 0.035f, cy), Vector3.up, new Vector2(cx / 3f, -cy / 3f), tint);
                corners[key] = vi; return vi;
            }
            int n = 0;
            for (int ix = x0; ix < x1; ix++)
                for (int iy = y0; iy < y1; iy++)
                {
                    if (!grass(ix + 0.5f, iy + 0.5f)) continue;
                    b.Quad(V(ix, iy), V(ix + 1, iy), V(ix + 1, iy + 1), V(ix, iy + 1));
                    n++;
                }
            if (n == 0) return;
            var mat = Chapter1Land.Painted("teb_lawn", GrassTexture());
            var go = PS2Spawn.Mesh(Root, name, b.Build(name), Vector3.zero, mat);
            var mr = go.GetComponent<MeshRenderer>(); mr.receiveShadows = true; mr.shadowCastingMode = ShadowCastingMode.Off;
            Debug.Log($"[TEB] {name}: {n} m2");
        }
    }
}
