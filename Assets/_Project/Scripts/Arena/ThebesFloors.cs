using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gladiator.Arena
{
    /// <summary>
    /// The floors painted by hand in the map editor (flagstones, cobbles, beaten earth): brush strokes kept in the map,
    /// laid on the ground when Thebes is built, in small cells that follow it (a ragged edge, as a floor laid by hand).
    /// </summary>
    public static partial class ThebesCity
    {
        public const float FloorCell = 0.25f;

        /// <summary>Which floor each cell has (after every stroke in order; the eraser takes them away).</summary>
        public static Dictionary<long, byte> RasterFloors(IList<ThebesMapFile.Stroke> strokes)
        {
            var cells = new Dictionary<long, byte>();
            if (strokes == null) return cells;
            foreach (var s in strokes) RasterStroke(cells, s, false);
            return cells;
        }

        /// <summary>One stroke into the cells; <paramref name="onlyEmpty"/>: only where nothing is painted yet (the ground
        /// the city lays by itself, under what the map's painter laid).</summary>
        static void RasterStroke(Dictionary<long, byte> cells, ThebesMapFile.Stroke s, bool onlyEmpty)
        {
            if (s == null || s.pts == null || s.pts.Count == 0) return;
            int kind = System.Array.IndexOf(ThebesMapFile.FloorKinds, s.kind) + 1; // 0: the eraser
            float r = Mathf.Clamp(s.r, 0.25f, 12f);
            for (int i = 0; i < s.pts.Count; i++)
            {
                Vector2 a = s.pts[i], b = i + 1 < s.pts.Count ? s.pts[i + 1] : a;
                if (i + 1 >= s.pts.Count && i > 0) break; // (the last point is the end of the last segment)
                float pad = r + 0.3f;
                int x0 = Mathf.FloorToInt((Mathf.Min(a.x, b.x) - pad) / FloorCell), x1 = Mathf.CeilToInt((Mathf.Max(a.x, b.x) + pad) / FloorCell);
                int y0 = Mathf.FloorToInt((Mathf.Min(a.y, b.y) - pad) / FloorCell), y1 = Mathf.CeilToInt((Mathf.Max(a.y, b.y) + pad) / FloorCell);
                Vector2 ab = b - a; float ll = ab.sqrMagnitude;
                for (int ix = x0; ix <= x1; ix++)
                    for (int iy = y0; iy <= y1; iy++)
                    {
                        var c = new Vector2((ix + 0.5f) * FloorCell, (iy + 0.5f) * FloorCell);
                        float t = ll > 1e-6f ? Mathf.Clamp01(Vector2.Dot(c - a, ab) / ll) : 0f;
                        float d = (c - (a + ab * t)).magnitude;
                        // the edge uneven, as laid by hand: a slow wave and a quick one (the same for every stroke:
                        // strokes side by side meet clean)
                        float wob = (Noise(c.x * 0.55f, c.y * 0.55f) - 0.5f) * 1.1f + (Noise(c.x * 2.3f + 17f, c.y * 2.3f - 5f) - 0.5f) * 0.6f;
                        float rr = r + wob * Mathf.Min(0.9f, r * 0.5f);
                        if (d > rr) continue;
                        long key = ((long)ix << 32) | (uint)iy;
                        if (kind == 0) cells.Remove(key); else if (!onlyEmpty || !cells.ContainsKey(key)) cells[key] = (byte)kind;
                    }
            }
        }

        static float Hash01(int x, int y) { unchecked { uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (h & 0xffffff) / (float)0xffffff; } }
        static float Noise(float x, float y)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y); float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(Hash01(ix, iy), Hash01(ix + 1, iy), fx), Mathf.Lerp(Hash01(ix, iy + 1), Hash01(ix + 1, iy + 1), fx), fy);
        }

        /// <summary>The painted floors of the standing city's map, on the ground.</summary>
        static void PaintedFloors()
        {
            var strokes = ThebesMapFile.Strokes ?? new List<ThebesMapFile.Stroke>();
            if (strokes.Count == 0 && TrodRaster.Count == 0) return;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var painted = mapCells ?? RasterFloors(strokes); mapCells = null;
            // the trodden earth, only where the map has nothing (darker than the map's earth)
            foreach (var kv in TrodRaster) if (!painted.ContainsKey(kv.Key)) { painted[kv.Key] = kv.Value; TrodCells.Add(kv.Key); }
            long tRaster = clock.ElapsedMilliseconds;
            // the painted cells in a flat grid (a margin round them for the looks about)
            int gx0 = int.MaxValue, gy0 = int.MaxValue, gx1 = int.MinValue, gy1 = int.MinValue;
            foreach (var key in painted.Keys)
            {
                int x = (int)(key >> 32), y = (int)(uint)(key & 0xffffffff);
                if (x < gx0) gx0 = x; if (x > gx1) gx1 = x; if (y < gy0) gy0 = y; if (y > gy1) gy1 = y;
            }
            if (painted.Count == 0) return;
            gx0 -= 8; gy0 -= 8; gx1 += 8; gy1 += 8;
            int gw = gx1 - gx0 + 1, gh = gy1 - gy0 + 1;
            var grid = new byte[gw * gh];
            foreach (var kv in painted) grid[((int)(uint)(kv.Key & 0xffffffff) - gy0) * gw + (int)(kv.Key >> 32) - gx0] = kv.Value;
            byte At(Dictionary<long, byte> m, int x, int y)
            {
                x -= gx0; y -= gy0;
                return x < 0 || y < 0 || x >= gw || y >= gh ? (byte)0 : grid[y * gw + x];
            }
            // the ground's colour, once a metre (it changes slowly)
            var groundCols = new Dictionary<long, Color>();
            Color GroundCol(float X, float Y, float h)
            {
                int mx = Mathf.FloorToInt(X), my = Mathf.FloorToInt(Y);
                long gk = ((long)mx << 32) | (uint)my;
                if (!groundCols.TryGetValue(gk, out var c)) groundCols[gk] = c = ThebesGen.GroundColor(mx + 0.5f, my + 0.5f, h);
                return c;
            }
            // how far (in cells, up to 4) each cell lies from the bare ground, and from another floor
            int Reach(int ix, int iy, byte kind, bool bare)
            {
                for (int d = 1; d <= 4; d++)
                    for (int j = -d; j <= d; j++)
                        for (int i = -d; i <= d; i++)
                        {
                            if (Mathf.Max(Mathf.Abs(i), Mathf.Abs(j)) != d) continue;
                            byte o = At(painted, ix + i, iy + j);
                            if (bare ? o == 0 : o != 0 && o != kind) return d;
                        }
                return 5;
            }
            // the edges loosened: toward the bare ground some cells fall away (stones gone, the ground showing through);
            // where two floors meet, a few cells take the other's (the stones mixed, not a ruled line)
            var cells = new Dictionary<long, byte>();
            foreach (var kv in painted)
            {
                int ix = (int)(kv.Key >> 32), iy = (int)(uint)(kv.Key & 0xffffffff);
                float h = Hash01(ix * 3 + 11, iy * 7 - 5);
                int toBare = Reach(ix, iy, kv.Value, true);
                if (toBare <= 3 && h < (toBare == 1 ? 0.38f : toBare == 2 ? 0.15f : 0.05f)) continue;
                byte kind = kv.Value;
                int toOther = Reach(ix, iy, kv.Value, false);
                if (toOther <= 2 && Hash01(iy * 5 + 3, ix * 9 + 1) < (toOther == 1 ? 0.4f : 0.16f))
                {
                    // the nearest other floor's
                    for (int j = -toOther; j <= toOther && kind == kv.Value; j++)
                        for (int i = -toOther; i <= toOther; i++) { byte o = At(painted, ix + i, iy + j); if (o != 0 && o != kv.Value) { kind = o; break; } }
                }
                cells[kv.Key] = kind;
            }
            // a corner's share of bare ground round it (0 inside the floor, toward 1 at its edge): its colour goes toward
            // the ground's, so the floor fades into it
            float Bare(int cx, int cy)
            {
                int n = 0, bare = 0;
                for (int j = -3; j < 3; j++) for (int i = -3; i < 3; i++) { n++; if (At(painted, cx + i, cy + j) == 0) bare++; }
                return bare / (float)n;
            }
            // a mesh per floor and per 32 m square (corners shared, each at the ground's height)
            var groups = new Dictionary<long, (MeshBuilder b, Dictionary<long, int> corners)>();
            var heights = new Dictionary<long, float>();
            int tufts = 0;
            foreach (var kv in cells)
            {
                int ix = (int)(kv.Key >> 32), iy = (int)(uint)(kv.Key & 0xffffffff);
                int kind = kv.Value;
                long gk = ((long)kind << 40) | ((long)(ix >> 7) + 1000) << 20 | (long)((iy >> 7) + 1000);
                if (!groups.TryGetValue(gk, out var g)) groups[gk] = g = (new MeshBuilder(), new Dictionary<long, int>());
                int V(int cx, int cy)
                {
                    long ck = ((long)cx << 32) | (uint)cy;
                    if (g.corners.TryGetValue(ck, out int vi)) return vi;
                    float X = cx * FloorCell, Y = cy * FloorCell;
                    if (!heights.TryGetValue(ck, out float h)) heights[ck] = h = G(X, Y);
                    var tint = FloorTint(kind - 1) * (0.88f + 0.24f * Noise(X * 0.45f, Y * 0.45f)) * (0.95f + 0.1f * Noise(X * 2.1f, Y * 2.1f));
                    // toward the ground's own colour (as the ground is drawn: its tint over a sand texture)
                    float bare = Bare(cx, cy);
                    if (bare > 0f)
                    {
                        Color ground = GroundCol(X, Y, h) * (0.64f / FloorShade(kind - 1));
                        tint = Color.Lerp(tint, ground, Mathf.SmoothStep(0f, 1f, bare) * 0.9f);
                    }
                    if (TrodCells.Contains(ck)) tint *= 0.8f; // (trodden: darker than the ground about, even at its edge)
                    tint.a = 1f;
                    float tile = FloorTile(kind - 1);
                    vi = g.b.Add(W(X, h + 0.05f, Y), Vector3.up, new Vector2(X / tile, -Y / tile), tint);
                    g.corners[ck] = vi;
                    return vi;
                }
                int a = V(ix, iy), b = V(ix + 1, iy), c = V(ix + 1, iy + 1), d = V(ix, iy + 1);
                g.b.Quad(a, b, c, d);
                // on the grass, now and then a tuft standing up out of it
                if (kind == 4 && tufts < 1500 && Hash01(ix * 13 + 7, iy * 17 + 3) < 0.035f && ModelProps.Has("grass_tuft"))
                {
                    float X = (ix + 0.5f) * FloorCell, Y = (iy + 0.5f) * FloorCell;
                    var tint = new Color(0.55f, 0.72f, 0.36f) * (0.85f + 0.3f * Hash01(ix, iy * 3)); tint.a = 1f;
                    if (ModelProps.Spawn(models, "grass_tuft", W(X, G(X, Y), Y), 0.35f + 0.3f * Hash01(iy, ix * 5), Hash01(ix * 7, iy) * 360f, tint, false, 0.03f) != null) tufts++;
                }
            }
            long tCells = clock.ElapsedMilliseconds;
            var go = new GameObject("PaintedFloors"); go.transform.SetParent(Root, false);
            foreach (var kv in groups)
            {
                int kind = (int)(kv.Key >> 40);
                var mat = Chapter1Land.Painted("teb_floor_" + ThebesMapFile.FloorKinds[kind - 1], FloorTexture(kind - 1));
                var m = PS2Spawn.Mesh(go.transform, "floor_" + kv.Key, kv.Value.b.Build("floor_" + kv.Key), Vector3.zero, mat);
                var r = m.GetComponent<MeshRenderer>(); r.receiveShadows = true; r.shadowCastingMode = ShadowCastingMode.Off;
            }
            Debug.Log($"[TEB] painted floors: {strokes.Count} strokes, {cells.Count} cells ({cells.Count * FloorCell * FloorCell:0} m2) in {groups.Count} meshes, {tufts} tufts of grass; {tRaster} ms the strokes, {tCells - tRaster} ms the cells, {clock.ElapsedMilliseconds - tCells} ms the meshes");
        }

        public static Color FloorTint(int i) => i == 0 ? new Color(0.86f, 0.82f, 0.74f) : i == 1 ? new Color(0.72f, 0.68f, 0.62f) : i == 2 ? new Color(0.74f, 0.62f, 0.47f) : new Color(0.5f, 0.64f, 0.3f);
        static float FloorTile(int i) => i == 0 ? 3f : i == 1 ? 1.6f : i == 2 ? 4f : 3f;
        /// <summary>The mean of a floor's texture (to match the ground's colour at its edges).</summary>
        static float FloorShade(int i) { FloorTexture(i); return Mathf.Max(0.2f, floorMean[i]); }

        // ------------------------------------------------------------------ the floors' textures (grey: the vertices tint them)
        static readonly Texture2D[] floorTex = new Texture2D[4];
        static readonly float[] floorMean = new float[4];
        internal static Texture2D FloorTexture(int i)
        {
            if (floorTex[i] != null) return floorTex[i];
            const int S = 256;
            var px = new Color32[S * S];
            double sum = 0;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float v = i == 0 ? Flagstone(x, y, S) : i == 1 ? Cobble(x, y, S) : i == 2 ? Earth(x, y, S) : Turf(x, y, S);
                    byte b = (byte)Mathf.Clamp(v * 230f, 0f, 255f);
                    px[y * S + x] = new Color32(b, b, b, 255);
                    sum += b / 255.0;
                }
            floorMean[i] = (float)(sum / (S * S));
            var t = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "floor_" + i, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat, anisoLevel = 2 };
            t.SetPixels32(px); t.Apply(true);
            return floorTex[i] = t;
        }

        /// <summary>Grass: soft patches, short blades light and dark, a few bare specks.</summary>
        static float Turf(int x, int y, int S)
        {
            float v = 0.82f + 0.26f * Fbm(x, y, S);
            float blade = Hash01(x, y / 3 + x * 7);           // short upright strokes
            if (blade > 0.9f) v *= 1.16f; else if (blade < 0.1f) v *= 0.8f;
            if (Hash01(x * 5 + 3, y * 11) > 0.995f) v *= 1.3f; // a bare speck
            return v;
        }

        /// <summary>Tiling value noise (period <paramref name="p"/> cells over the texture).</summary>
        static float TNoise(float x, float y, int p)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y); float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int x0 = ((ix % p) + p) % p, y0 = ((iy % p) + p) % p, x1 = (x0 + 1) % p, y1 = (y0 + 1) % p;
            return Mathf.Lerp(Mathf.Lerp(Hash01(x0, y0), Hash01(x1, y0), fx), Mathf.Lerp(Hash01(x0, y1), Hash01(x1, y1), fx), fy);
        }
        static float Fbm(int x, int y, int S) => TNoise(x * 8f / S, y * 8f / S, 8) * 0.5f + TNoise(x * 16f / S, y * 16f / S, 16) * 0.3f + TNoise(x * 32f / S, y * 32f / S, 32) * 0.2f;

        /// <summary>Flagstones: four rows of slabs of uneven length, a dark joint between them.</summary>
        static float Flagstone(int x, int y, int S)
        {
            const int rows = 4; int rh = S / rows;
            int row = y / rh, ly = y % rh;
            // where the slabs of this row break (3 or 4 a row, shifted)
            float shift = Hash01(row, 7) * S;
            float u = (x + shift) % S;
            int n = 3 + (int)(Hash01(row, 3) * 2f);
            float[] cuts = new float[n];
            for (int i = 0; i < n; i++) cuts[i] = (i + 0.2f + Hash01(row, 11 + i) * 0.6f) * S / n;
            int slab = 0; float lx = u, edge = float.MaxValue;
            for (int i = 0; i < n; i++) { float d = Mathf.Abs(u - cuts[i]); edge = Mathf.Min(edge, Mathf.Min(d, S - d)); if (u >= cuts[i]) slab = i + 1; }
            edge = Mathf.Min(edge, Mathf.Min(ly, rh - 1 - ly));
            float noise = Fbm(x, y, S);
            if (edge < 2.2f + noise * 1.5f) return 0.42f + noise * 0.1f;
            float tint = 0.86f + Hash01(row * 13 + slab % n, 5) * 0.22f;
            float v = tint * (0.82f + 0.3f * noise);
            if (edge < 4f) v *= 0.9f; // the worn edge
            return v;
        }

        /// <summary>Cobbles: round stones packed (a cell each, light in the middle), dark sand between.</summary>
        static float Cobble(int x, int y, int S)
        {
            const int N = 9; float cs = S / (float)N;
            float gx = x / cs, gy = y / cs; int cx = Mathf.FloorToInt(gx), cy = Mathf.FloorToInt(gy);
            float d1 = 9f, d2 = 9f; int best = 0;
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    int px = cx + i, py = cy + j, wx = ((px % N) + N) % N, wy = ((py % N) + N) % N;
                    float ox = px + 0.2f + Hash01(wx, wy) * 0.6f, oy = py + 0.2f + Hash01(wy + 31, wx) * 0.6f;
                    float d = Mathf.Sqrt((gx - ox) * (gx - ox) + (gy - oy) * (gy - oy));
                    if (d < d1) { d2 = d1; d1 = d; best = wx * 31 + wy; } else if (d < d2) d2 = d;
                }
            float gap = d2 - d1; // 0 on the line between two stones
            float noise = Fbm(x, y, S);
            if (gap < 0.09f) return 0.38f + noise * 0.12f;
            float dome = Mathf.Clamp01(1.15f - d1 * 1.1f); // rounder: lighter in the middle
            float tint = 0.8f + Hash01(best, 9) * 0.28f;
            return tint * (0.7f + 0.3f * dome) * (0.88f + 0.2f * noise) * (gap < 0.16f ? 0.85f : 1f);
        }

        /// <summary>Beaten earth: soft patches, small pebbles and dark specks.</summary>
        static float Earth(int x, int y, int S)
        {
            float n = Fbm(x, y, S);
            float v = 0.78f + 0.3f * n;
            float h = Hash01(x, y);
            if (h > 0.985f) v *= 1.25f; else if (h < 0.02f) v *= 0.7f;
            // pebbles
            float p = TNoise(x * 40f / S, y * 40f / S, 40);
            if (p > 0.82f) v = Mathf.Lerp(v, 1.05f, (p - 0.82f) * 4f);
            return v;
        }

        // ------------------------------------------------------------------ the streets' textures
        static Texture2D brickTex;
        /// <summary>A street's stones by its rank: the high streets flagstones, the streets cobbles, the alleys bricks.</summary>
        internal static Texture2D StreetTexture(int rank) => rank == 0 ? FloorTexture(0) : rank == 1 ? FloorTexture(1) : BrickTexture();
        /// <summary>How many metres a street's texture covers (as its floor's).</summary>
        internal static float StreetTile(int rank) => rank == 0 ? 3f : rank == 1 ? 1.6f : 1.2f;

        static Texture2D BrickTexture()
        {
            if (brickTex != null) return brickTex;
            const int S = 256;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float v = Brick(x, y, S);
                    byte b = (byte)Mathf.Clamp(v * 230f, 0f, 255f);
                    px[y * S + x] = new Color32(b, b, b, 255);
                }
            var t = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "street_bricks", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat, anisoLevel = 2 };
            t.SetPixels32(px); t.Apply(true);
            return brickTex = t;
        }

        /// <summary>Fired bricks laid in courses, each course shifted half a brick; each brick its own shade, the edges worn,
        /// the mortar dark and sandy between.</summary>
        static float Brick(int x, int y, int S)
        {
            const int rows = 8, per = 4; int rh = S / rows, bw = S / per;
            int row = y / rh, ly = y % rh;
            int sx = (x + (row % 2) * bw / 2) % S;
            int col = sx / bw, lx = sx % bw;
            float noise = Fbm(x, y, S);
            float edge = Mathf.Min(Mathf.Min(lx, bw - 1 - lx), Mathf.Min(ly, rh - 1 - ly));
            if (edge < 1.6f + noise * 1.2f) return 0.36f + noise * 0.12f;
            float tint = 0.78f + Hash01(row * 17 + col, 23) * 0.3f;
            float v = tint * (0.84f + 0.24f * noise);
            if (edge < 3.5f) v *= 0.9f;
            if (Hash01(x * 3 + 1, y * 7 + 2) > 0.992f) v *= 0.75f; // a chip
            return v;
        }
    }
}
