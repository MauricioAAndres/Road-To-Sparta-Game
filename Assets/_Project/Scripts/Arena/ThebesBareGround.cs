using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The bare ground between the houses, lived on: the earth trodden darker from each door to the street (and a patch
    /// before the door), and scattered about what is left bare, stones, tufts of grass and dry grass against the walls,
    /// now and then a bush or a rock. Its own dice: the rest of the city does not change. What the map's painter laid
    /// is never touched (the trodden earth goes only where nothing is painted).
    /// </summary>
    public static partial class ThebesCity
    {
        /// <summary>Each house's door: where it is (plan) and which way it looks (plan).</summary>
        static readonly List<(Vector2 at, Vector2 dir)> HouseDoors = new List<(Vector2, Vector2)>();
        /// <summary>The trodden earth's strokes (laid under the painted floors, as the map's "tierra").</summary>
        static readonly List<ThebesMapFile.Stroke> TrodStrokes = new List<ThebesMapFile.Stroke>();
        /// <summary>The cells of trodden earth (drawn darker than the map's earth).</summary>
        static readonly HashSet<long> TrodCells = new HashSet<long>();
        /// <summary>The trodden earth's cells, off the streets and the houses (laid by the floors where the map has none).</summary>
        static readonly Dictionary<long, byte> TrodRaster = new Dictionary<long, byte>();
        /// <summary>The map's painted cells, worked out once for the bare ground and the floors.</summary>
        static Dictionary<long, byte> mapCells;

        static void NoteDoor(float X, float Y, float yaw, float d, float dx)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 w = W(X, 0f, Y) + q * new Vector3(dx, 0f, d * 0.5f), f = q * Vector3.forward;
            HouseDoors.Add((new Vector2(ThebesGen.PX(w.x), ThebesGen.PY(w.z)), new Vector2(f.x, -f.z).normalized));
        }

        static void BareGround()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            TrodStrokes.Clear(); TrodCells.Clear(); TrodRaster.Clear();
            var dice = new System.Random(4127);
            float D() => (float)dice.NextDouble();
            float Rn(float a, float b) => a + (b - a) * D();
            mapCells = RasterFloors(ThebesMapFile.Strokes);
            foreach (var g in CityGreen) RasterStroke(mapCells, g, true); // (the grass the city lays by itself, under the map's)
            bool Painted(float X, float Y) => mapCells.ContainsKey(((long)Mathf.FloorToInt(X / FloorCell) << 32) | (uint)Mathf.FloorToInt(Y / FloorCell));

            // the houses and the map's things in 16 m buckets (to ask only those about)
            const float B = 16f;
            long Key(float X, float Y) => ((long)Mathf.FloorToInt(X / B) << 32) | (uint)Mathf.FloorToInt(Y / B);
            var houseB = new Dictionary<long, List<(Vector2 c, Vector2 ax, Vector2 fw, float hw, float hd)>>();
            if (ThebesMapFile.FixedHouses != null)
                foreach (var h in ThebesMapFile.FixedHouses)
                {
                    float rr = (h.w + h.d) * 0.5f + 4f;
                    var hh = (new Vector2(h.x, h.y), Ax(h.yaw), Fw(h.yaw), h.w * 0.5f + 0.15f, h.d * 0.5f + 0.15f); // (its axes worked out once)
                    for (int kx = Mathf.FloorToInt((h.x - rr) / B); kx <= Mathf.FloorToInt((h.x + rr) / B); kx++)
                        for (int ky = Mathf.FloorToInt((h.y - rr) / B); ky <= Mathf.FloorToInt((h.y + rr) / B); ky++)
                        {
                            long k = ((long)kx << 32) | (uint)ky;
                            if (!houseB.TryGetValue(k, out var l)) houseB[k] = l = new List<(Vector2, Vector2, Vector2, float, float)>();
                            l.Add(hh);
                        }
                }
            var propB = new Dictionary<long, List<ThebesMapFile.Prop>>();
            if (ThebesMapFile.Props != null)
                foreach (var p in ThebesMapFile.Props)
                {
                    long k = Key(p.x, p.y);
                    if (!propB.TryGetValue(k, out var l)) propB[k] = l = new List<ThebesMapFile.Prop>();
                    l.Add(p);
                }
            // how far the nearest house's wall is (negative inside)
            float HouseGap(float X, float Y)
            {
                float best = 99f;
                if (!houseB.TryGetValue(Key(X, Y), out var l)) return best;
                foreach (var h in l)
                {
                    var v = new Vector2(X - h.c.x, -(Y - h.c.y));
                    float ax = Mathf.Abs(Vector2.Dot(v, h.ax)) - h.hw, az = Mathf.Abs(Vector2.Dot(v, h.fw)) - h.hd;
                    float g = ax > 0f || az > 0f ? new Vector2(Mathf.Max(ax, 0f), Mathf.Max(az, 0f)).magnitude : Mathf.Max(ax, az);
                    if (g < best) best = g;
                }
                return best;
            }
            bool PropNear(float X, float Y, float r)
            {
                for (int i = -1; i <= 1; i++)
                    for (int j = -1; j <= 1; j++)
                        if (propB.TryGetValue(Key(X + i * B, Y + j * B), out var l))
                            foreach (var p in l)
                                if ((new Vector2(p.x - X, p.y - Y)).magnitude < r + ThebesMapFile.PropRadius(p)) return true;
                return false;
            }
            bool InLot(float X, float Y, float pad)
            {
                foreach (var l in ThebesGen.Lots)
                {
                    float ux = (X - l.C.x) / (l.Half.x + pad), uy = (Y - l.C.y) / (l.Half.y + pad);
                    if (l.Round ? ux * ux + uy * uy < 1f : Mathf.Abs(ux) < 1f && Mathf.Abs(uy) < 1f) return true; // (the Cadmea is round)
                }
                return false;
            }
            // the streets' stretches in the same buckets (the distance to the nearest edge, up to a bucket away)
            var roadB = new Dictionary<long, List<(Vector2 a, Vector2 b, float half)>>();
            foreach (var r in ThebesGen.Roads)
                for (int i = 0; i + 1 < r.Pts.Length; i++)
                {
                    Vector2 a = r.Pts[i], b = r.Pts[i + 1]; float half = r.Width * 0.5f, pad = half + 1f;
                    for (int kx = Mathf.FloorToInt((Mathf.Min(a.x, b.x) - pad) / B); kx <= Mathf.FloorToInt((Mathf.Max(a.x, b.x) + pad) / B); kx++)
                        for (int ky = Mathf.FloorToInt((Mathf.Min(a.y, b.y) - pad) / B); ky <= Mathf.FloorToInt((Mathf.Max(a.y, b.y) + pad) / B); ky++)
                        {
                            long k = ((long)kx << 32) | (uint)ky;
                            if (!roadB.TryGetValue(k, out var l)) roadB[k] = l = new List<(Vector2, Vector2, float)>();
                            l.Add((a, b, half));
                        }
                }
            float RoadGap(float X, float Y)
            {
                float best = B; var p = new Vector2(X, Y);
                for (int i = -1; i <= 1; i++)
                    for (int j = -1; j <= 1; j++)
                        if (roadB.TryGetValue(Key(X + i * B, Y + j * B), out var l))
                            foreach (var sg in l)
                            {
                                Vector2 ab = sg.b - sg.a; float ll = ab.sqrMagnitude;
                                float t = ll > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - sg.a, ab) / ll) : 0f;
                                float d = (p - (sg.a + ab * t)).magnitude - sg.half;
                                if (d < best) best = d;
                            }
                return best;
            }
            Physics.SyncTransforms();
            bool Blocked(float X, float Y, float r) { float g = G(X, Y); return Physics.CheckSphere(W(X, g + r + 0.3f, Y), r, ~0, QueryTriggerInteraction.Ignore); }

            // ---- the trodden earth: from each door out and on to the nearest street
            int paths = 0, lost = 0;
            var dirs = new Vector2[16];
            for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f; dirs[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
            foreach (var door in HouseDoors)
            {
                if (ThebesGen.CityDepth(door.at.x, door.at.y) < 4f || InLot(door.at.x, door.at.y, 0f)) continue;
                var pts = new List<Vector2>();
                Vector2 p = door.at + door.dir * 0.5f;
                bool reached = RoadGap(p.x, p.y) < 0.3f;
                if (!reached)
                {
                    pts.Add(p);
                    // first straight out, then always toward the street (as people walk), round what stands in the way
                    Vector2 heading = door.dir;
                    for (int s = 0; s < 44 && !reached; s++)
                    {
                        Vector2 best = Vector2.zero; float bestD = 1e9f;
                        foreach (var dv in dirs)
                        {
                            if (Vector2.Dot(dv, heading) < -0.2f) continue; // (no turning back)
                            if (s < 2 && Vector2.Dot(dv, door.dir) < 0.9f) continue;
                            Vector2 n = p + dv * 0.6f;
                            if (HouseGap(n.x, n.y) < 0.35f) continue;
                            float rd = RoadGap(n.x, n.y) + (1f - Vector2.Dot(dv, heading)) * 0.12f;
                            if (rd < bestD) { bestD = rd; best = dv; }
                        }
                        if (bestD > 1e8f) break;
                        heading = best; p += best * 0.6f;
                        if (s % 2 == 1) pts.Add(p);
                        if (RoadGap(p.x, p.y) < 0.25f || Painted(p.x, p.y)) { reached = true; pts.Add(p); }
                    }
                }
                if (!reached) { lost++; continue; }
                // a patch before the door, then the path (it narrows going out)
                TrodStrokes.Add(new ThebesMapFile.Stroke { kind = "tierra", r = Rn(1.3f, 1.7f), pts = new List<Vector2> { door.at + door.dir * 0.9f } });
                if (pts.Count >= 2) TrodStrokes.Add(new ThebesMapFile.Stroke { kind = "tierra", r = Rn(0.75f, 0.95f), pts = pts });
                paths++;
            }

            // ---- the street's edges trodden: where the bare ground meets a street, a ragged band of darker earth
            int shoulders = 0;
            foreach (var r in ThebesGen.Roads)
                for (int side = -1; side <= 1; side += 2)
                {
                    var run = new List<Vector2>(); float runR = Rn(0.45f, 0.85f);
                    void End() { if (run.Count >= 2) { TrodStrokes.Add(new ThebesMapFile.Stroke { kind = "tierra", r = runR, pts = run }); shoulders++; } run = new List<Vector2>(); runR = Rn(0.45f, 0.85f); }
                    for (int i = 0; i + 1 < r.Pts.Length; i++)
                    {
                        Vector2 a = r.Pts[i], b = r.Pts[i + 1], dir = (b - a).normalized, nrm = new Vector2(-dir.y, dir.x) * side;
                        float len = (b - a).magnitude;
                        for (float t = 0f; t < len; t += 1.2f)
                        {
                            Vector2 q = a + dir * t + nrm * (r.Width * 0.5f + 0.35f + Rn(0f, 0.4f));
                            bool ok = ThebesGen.CityDepth(q.x, q.y) > 3f && !Painted(q.x, q.y) && HouseGap(q.x, q.y) > 0.6f && !InLot(q.x, q.y, 0.5f) && RoadGap(q.x, q.y) > 0.1f;
                            if (!ok || D() < 0.1f) { End(); continue; }
                            if (run.Count == 0 && D() > 0.15f) continue; // (in stretches: worn here, not there)
                            run.Add(q);
                        }
                    }
                    End();
                }

            // ---- what lies about the bare ground
            float X0 = 1e9f, Y0 = 1e9f, X1 = -1e9f, Y1 = -1e9f;
            foreach (var c in ThebesGen.CityWall) { X0 = Mathf.Min(X0, c.x); Y0 = Mathf.Min(Y0, c.y); X1 = Mathf.Max(X1, c.x); Y1 = Mathf.Max(Y1, c.y); }
            int stones = 0, tufts = 0, dry = 0, bushes = 0, rocks = 0, worn = 0;
            const int MaxTufts = 6000, MaxDry = 1800, MaxBush = 320, MaxRock = 200;
            Color Dusty(Color c, float v) { float f = 1f + (dice.Next(4) / 3f * 2f - 1f) * v; return new Color(c.r * f, c.g * f, c.b * f, 1f); } // (four shades: a material each)
            // the things are listed first and put down after, picked evenly over the whole city (not the north first)
            var want = new List<(string kind, Vector3 at, float tall, float yaw, Color tint, bool shadow, float cull)>();
            void Want(string kind, float X, float Y, float sink, float tall, Color tint, bool shadow, float cull) => want.Add((kind, W(X, G(X, Y) - sink, Y), tall, Rn(0f, 360f), tint, shadow, cull));
            long tPaths = clock.ElapsedMilliseconds;
            for (float y = Y0; y < Y1; y += 2f)
                for (float x = X0; x < X1; x += 2f)
                {
                    float X = x + Rn(0f, 2f), Y = y + Rn(0f, 2f), roll = D(), pick = D();
                    // (the cheap questions first)
                    if (Painted(X, Y)) continue;
                    float gap = HouseGap(X, Y);
                    if (gap < 0.2f || InLot(X, Y, 1f)) continue;
                    float road = RoadGap(X, Y);
                    if (road < 0.7f) continue;
                    if (ThebesGen.CityDepth(X, Y) < 4f) continue;
                    bool wall = gap < 1.3f;
                    var kit = Chunk(X, Y);
                    // worn hollows here and there in the open (a little darker earth)
                    if (!wall && gap > 2.5f && road > 2f && roll < 0.035f && !PropNear(X, Y, 2f))
                    {
                        TrodStrokes.Add(new ThebesMapFile.Stroke { kind = "tierra", r = Rn(0.9f, 2f), pts = new List<Vector2> { new Vector2(X, Y), new Vector2(X + Rn(-1.5f, 1.5f), Y + Rn(-1.5f, 1.5f)) } });
                        worn++;
                        continue;
                    }
                    if (PropNear(X, Y, 0.5f)) continue;
                    if (wall)
                    {
                        // against the walls: weeds where nobody walks, a few stones
                        if (roll < 0.4f && !Blocked(X, Y, 0.15f))
                        {
                            int n = 1 + dice.Next(3);
                            for (int i = 0; i < n; i++)
                            {
                                float tx = X + Rn(-0.5f, 0.5f), ty = Y + Rn(-0.5f, 0.5f);
                                if (HouseGap(tx, ty) < 0.15f) continue;
                                var tint = pick < 0.5f ? Dusty(new Color(0.66f, 0.62f, 0.4f), 0.1f) : Dusty(new Color(0.52f, 0.62f, 0.34f), 0.1f);
                                { Want("grass_tuft", tx, ty, 0f, Rn(0.3f, 0.6f), tint, false, 0.03f); tufts++; }
                            }
                        }
                        else if (roll < 0.52f && !Blocked(X, Y, 0.3f))
                        {
                            { Want("dry_grass_patch", X, Y, 0f, Rn(0.25f, 0.45f), Dusty(new Color(0.72f, 0.64f, 0.44f), 0.08f), false, 0.03f); dry++; }
                        }
                        else if (roll < 0.6f && !Blocked(X, Y, 0.2f)) { Stones(kit, X, Y, 1 + dice.Next(3)); stones++; }
                        continue;
                    }
                    // in the open
                    if (roll < 0.1f && !Blocked(X, Y, 0.2f)) { Stones(kit, X, Y, 2 + dice.Next(4)); stones++; }
                    else if (roll < 0.23f && !Blocked(X, Y, 0.15f))
                    {
                        var tint = Dusty(new Color(0.64f, 0.62f, 0.4f), 0.12f);
                        { Want("grass_tuft", X, Y, 0f, Rn(0.3f, 0.55f), tint, false, 0.03f); tufts++; }
                    }
                    else if (roll < 0.29f && !Blocked(X, Y, 0.35f))
                    {
                        { Want("dry_grass_patch", X, Y, 0f, Rn(0.25f, 0.4f), Dusty(new Color(0.72f, 0.64f, 0.44f), 0.08f), false, 0.03f); dry++; }
                    }
                    else if (roll < 0.305f && road > 1.8f && gap > 1.8f && !PropNear(X, Y, 1.2f) && !Blocked(X, Y, 0.7f))
                    {
                        { Want("greek_bush", X, Y, 0.1f, Rn(0.8f, 1.3f), Dusty(new Color(0.85f, 0.88f, 0.75f), 0.08f), true, 0.012f); bushes++; }
                    }
                    else if (roll < 0.313f && road > 1.5f && !Blocked(X, Y, 0.5f))
                    {
                        { Want("boulder_rock", X, Y, 0.15f, Rn(0.35f, 0.7f), Dusty(new Color(0.8f, 0.76f, 0.68f), 0.08f), true, 0.012f); rocks++; }
                    }
                }

            long tScan = clock.ElapsedMilliseconds;
            var trod = new Dictionary<long, byte>();
            foreach (var st in TrodStrokes) RasterStroke(trod, st, false);
            long tTrod = clock.ElapsedMilliseconds;
            var fine = new Dictionary<long, bool>(); // (asked once per half metre)
            foreach (var kv in trod)
            {
                if (mapCells.ContainsKey(kv.Key)) continue;
                int ix = (int)(kv.Key >> 32), iy = (int)(uint)(kv.Key & 0xffffffff);
                long hk = ((long)(ix >> 1) << 32) | (uint)(iy >> 1);
                if (!fine.TryGetValue(hk, out bool ok))
                {
                    float cx = ((ix >> 1) + 0.5f) * FloorCell * 2f, cy = ((iy >> 1) + 0.5f) * FloorCell * 2f;
                    fine[hk] = ok = RoadGap(cx, cy) > 0.05f && HouseGap(cx, cy) > 0.05f && !InLot(cx, cy, 0f);
                }
                if (ok) TrodRaster[kv.Key] = kv.Value;
            }
            for (int i = want.Count - 1; i > 0; i--) { int j = dice.Next(i + 1); var t = want[i]; want[i] = want[j]; want[j] = t; }
            var cap = new Dictionary<string, int> { { "grass_tuft", MaxTufts }, { "dry_grass_patch", MaxDry }, { "greek_bush", MaxBush }, { "boulder_rock", MaxRock } };
            var put = new Dictionary<string, int>();
            foreach (var w in want)
            {
                put.TryGetValue(w.kind, out int n);
                if (n >= cap[w.kind]) continue;
                if (ModelProps.Spawn(models, w.kind, w.at, w.tall, w.yaw, w.tint, w.shadow, w.cull) != null) put[w.kind] = n + 1;
            }
            int Put(string k) => put.TryGetValue(k, out int n) ? n : 0;

            void Stones(Kit kit, float X, float Y, int n)
            {
                for (int i = 0; i < n; i++)
                {
                    float sx = X + Rn(-0.45f, 0.45f), sy = Y + Rn(-0.45f, 0.45f), s = Rn(0.1f, 0.3f);
                    var size = new Vector3(s * Rn(0.8f, 1.3f), s * Rn(0.6f, 0.95f), s * Rn(0.8f, 1.2f));
                    Box(kit.Stone, W(sx, G(sx, sy) + size.y * 0.25f, sy), size, Rn(0f, 360f), Dusty(Color.Lerp(WallStone, new Color(0.8f, 0.74f, 0.64f), 0.35f) * 0.96f, 0.1f));
                }
            }
            // the small things of the city's life round the doors, the squares and the wells (with their own dice)
            { var keep = rng; rng = new System.Random(619); CityDetails(HouseGap, RoadGap, PropNear, InLot, Blocked, Painted); rng = keep; }
            Debug.Log($"[TEB] the bare ground: {paths} trodden paths from the doors ({lost} found no street), {shoulders} trodden street edges, {worn} worn patches, {TrodRaster.Count * FloorCell * FloorCell:0} m2 trodden, {stones} heaps of stones, {Put("grass_tuft")}/{tufts} tufts, {Put("dry_grass_patch")}/{dry} dry grass, {Put("greek_bush")}/{bushes} bushes, {Put("boulder_rock")}/{rocks} rocks; ms: {tPaths} paths, {tScan - tPaths} looking, {tTrod - tScan} the trodden cells, {clock.ElapsedMilliseconds - tTrod} putting down");
        }
    }
}
