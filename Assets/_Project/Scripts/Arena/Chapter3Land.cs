using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;
using UnityEngine.Rendering;
using G3 = Gladiator.Arena.Chapter3Gen;

namespace Gladiator.Arena
{
    /// <summary>
    /// Chapter III's land in the game: the ground of <see cref="Chapter3Gen"/> in tiles of 128 m, whole and solid round
    /// the players, coarse far away (chapter I's trees and rocks); the wheat of the plain, near only; the river and its
    /// streams; the mountains past the edges and the sea far to the south, seen from the pass.
    /// </summary>
    public class Chapter3Land : MonoBehaviour
    {
        const int TileCells = 32;
        const int TX = (G3.W - 1) / TileCells, TY = (G3.H - 1) / TileCells;
        const float TileSize = TileCells * G3.Cell, NearGround = 270f, NearTrees = 430f, NearWheat = 190f;

        public static Chapter3Land Instance { get; private set; }
        static G3.Land land; static Texture2D map;
        public static G3.Land Land => land ?? (land = G3.Make());
        public static float HeightAt(float x, float z) => Land.AtWorld(x, z);
        /// <summary>A point of the drawing, on the ground.</summary>
        public static Vector3 At(float px, float py, float up = 0f) { float x = G3.WorldX(px), z = G3.WorldZ(py); return new Vector3(x, HeightAt(x, z) + up, z); }

        class Tile
        {
            public int I, J; public Vector3 Centre;
            public GameObject Far, Full, FarTrees, Trees, Rocks; public MeshCollider RockCol;
            public readonly List<Chapter1Gen.Tree> Plants = new List<Chapter1Gen.Tree>();
            public readonly List<Chapter1Gen.Rock> Stones = new List<Chapter1Gen.Rock>();
        }
        readonly Tile[] tiles = new Tile[TX * TY];
        readonly List<(GameObject go, Vector3 at)> wheat = new List<(GameObject, Vector3)>();
        Material groundMat, leafMat, rockMat;
        /// <summary>Where the land is watched from (the player); others round whom it must be solid too.</summary>
        public Transform Viewer;
        public readonly List<Transform> Others = new List<Transform>();
        public int FullTiles { get; private set; }

        public static void Build(Transform parent, Vector3 start)
        {
            var go = new GameObject("Chapter3Land"); go.transform.SetParent(parent, false);
            go.AddComponent<Chapter3Land>().Make(start);
        }
        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Make(Vector3 start)
        {
            float t0 = Time.realtimeSinceStartup; var L = Land; float tGen = Time.realtimeSinceStartup - t0;
            if (map == null)
            {
                map = new Texture2D(L.TW, L.TH, TextureFormat.RGB24, true) { name = "Chapter3Map", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.DontUnloadUnusedAsset };
                var flip = new byte[L.Rgb.Length]; int line = L.TW * 3;
                for (int j = 0; j < L.TH; j++) System.Buffer.BlockCopy(L.Rgb, j * line, flip, (L.TH - 1 - j) * line, line);
                map.LoadRawTextureData0(flip); map.Apply(true, true);
            }
            groundMat = PS2Materials.Get("ch3_ground", map, Color.white); groundMat.SetTexture("_BaseMap", map);
            leafMat = Chapter1Land.Painted("ch1_leaf", PS2Textures.White);
            rockMat = Chapter1Land.Painted("ch1_rock", Chapter1Land.Grey(PS2Textures.Sand));
            for (int j = 0; j < TY; j++) for (int i = 0; i < TX; i++)
                tiles[j * TX + i] = new Tile { I = i, J = j, Centre = new Vector3(G3.WorldX((i + 0.5f) * TileCells), 0f, G3.WorldZ((j + 0.5f) * TileCells)) };
            foreach (var p in L.Trees) TileAt(p.X, p.Z)?.Plants.Add(p);
            foreach (var p in L.Rocks) TileAt(p.X, p.Z)?.Stones.Add(p);
            foreach (var t in tiles)
            {
                t.Far = GroundMesh(t, 4, false);
                if (t.Plants.Count > 0) t.FarTrees = Chapter1Land.PlantsAt(transform, t.Plants, t.Centre, false, leafMat);
                if (t.Stones.Count > 0) t.Rocks = Chapter1Land.StonesAt(transform, t.Stones, t.Centre, rockMat);
            }
            Wheat(); Water(L); Beyond(L);
            Refresh(start, 10000);
            Physics.SyncTransforms();
            Debug.Log($"[CH3] land {TX}x{TY} tiles, {L.Trees.Count} trees, {L.Rocks.Count} rocks, {wheat.Count} pieces of wheat, made in {(Time.realtimeSinceStartup - t0) * 1000f:0} ms (heights {tGen * 1000f:0}); {FullTiles} full tiles at the start");
        }

        Tile TileAt(float x, float z)
        {
            int i = Mathf.FloorToInt(G3.PixelX(x) / TileCells), j = Mathf.FloorToInt(G3.PixelY(z) / TileCells);
            return i < 0 || j < 0 || i >= TX || j >= TY ? null : tiles[j * TX + i];
        }

        /// <summary>No trees within a radius (a house is built there).</summary>
        public int ClearTrees(Vector3 at, float radius)
        {
            int n = 0; var seen = new HashSet<Tile>();
            for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
            {
                var t = TileAt(at.x + dx * radius, at.z + dz * radius); if (t == null || !seen.Add(t)) continue;
                int k = t.Plants.RemoveAll(p => (p.X - at.x) * (p.X - at.x) + (p.Z - at.z) * (p.Z - at.z) < radius * radius); if (k == 0) continue;
                n += k; bool full = t.Trees != null;
                Chapter1Land.Kill(ref t.Trees); Chapter1Land.Kill(ref t.FarTrees);
                if (t.Full != null) { Chapter1Land.Kill(ref t.Full); FullTiles--; Fill(t); } // (their trunks too)
                if (t.Plants.Count == 0) continue;
                t.FarTrees = Chapter1Land.PlantsAt(transform, t.Plants, t.Centre, false, leafMat);
                if (full) { t.Trees = Chapter1Land.PlantsAt(transform, t.Plants, t.Centre, true, leafMat); t.FarTrees.SetActive(false); }
            }
            return n;
        }

        // ------------------------------------------------------------------ near and far
        float tick; readonly List<Tile> wait = new List<Tile>();
        void Update()
        {
            if (Viewer == null) return;
            Vector3 p = Viewer.position; var under = TileAt(p.x, p.z);
            bool hole = under != null && under.Full == null;
            if (!hole && (tick -= Time.unscaledDeltaTime) > 0f && wait.Count == 0) return;
            if (tick <= 0f) tick = 0.4f;
            Refresh(p, hole ? 30 : 1);
        }
        float GroundEdge(Tile t, Vector3 p) { float d = Edge(t, p); foreach (var o in Others) if (o != null) d = Mathf.Min(d, Edge(t, o.position)); return d; }
        void Refresh(Vector3 p, int budget)
        {
            wait.Clear(); Vector3 v = Viewer != null ? Viewer.position : p; // (somebody else is being put somewhere: what he sees stays as it is)
            foreach (var t in tiles)
            {
                float d = Mathf.Min(Edge(t, p), Edge(t, v)), dg = Mathf.Min(GroundEdge(t, p), Edge(t, v));
                if (t.Full == null ? dg < NearGround : false) wait.Add(t);
                else if (t.Trees == null && t.Plants.Count > 0 && d < NearTrees) wait.Add(t);
                if (t.Full != null && dg > NearGround + 130f) { Chapter1Land.Kill(ref t.Full); t.Far.SetActive(true); FullTiles--; if (t.RockCol != null) t.RockCol.enabled = false; }
                if (t.Trees != null && d > NearTrees + 130f) { Chapter1Land.Kill(ref t.Trees); if (t.FarTrees != null) t.FarTrees.SetActive(true); }
            }
            wait.Sort((a, b) => Edge(a, p).CompareTo(Edge(b, p)));
            for (int n = 0; wait.Count > 0 && n < budget; n++)
            {
                var t = wait[0]; wait.RemoveAt(0);
                if (t.Full == null && GroundEdge(t, p) < NearGround) Fill(t);
                else if (t.Trees == null && t.Plants.Count > 0) { t.Trees = Chapter1Land.PlantsAt(transform, t.Plants, t.Centre, true, leafMat); if (t.FarTrees != null) t.FarTrees.SetActive(false); }
            }
            foreach (var (go, at) in wheat) { float dx = at.x - v.x, dz = at.z - v.z; bool on = dx * dx + dz * dz < NearWheat * NearWheat; if (go.activeSelf != on) go.SetActive(on); }
        }
        static float Edge(Tile t, Vector3 p)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(p.x - t.Centre.x) - TileSize * 0.5f), dz = Mathf.Max(0f, Mathf.Abs(p.z - t.Centre.z) - TileSize * 0.5f);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
        void Fill(Tile t)
        {
            t.Full = GroundMesh(t, 1, true); t.Far.SetActive(false); FullTiles++;
            if (t.Rocks != null && t.RockCol == null) { t.RockCol = t.Rocks.AddComponent<MeshCollider>(); t.RockCol.sharedMesh = t.Rocks.GetComponent<MeshFilter>().sharedMesh; }
            else if (t.RockCol != null) t.RockCol.enabled = true;
            foreach (var p in t.Plants)
            {
                if (p.Kind == 3) continue;
                var c = t.Full.AddComponent<CapsuleCollider>();
                c.center = new Vector3(p.X, p.Y + 1.2f, p.Z) - t.Full.transform.position; c.radius = p.Size * (p.Kind == 0 ? 0.03f : 0.05f) + 0.08f; c.height = 3.6f;
            }
        }
        /// <summary>Builds the ground round a place at once (somebody is put there).</summary>
        public void Prepare(Vector3 p) { Refresh(p, 60); Physics.SyncTransforms(); }

        // ------------------------------------------------------------------ meshes
        GameObject GroundMesh(Tile t, int step, bool solid)
        {
            var L = Land; int i0 = t.I * TileCells, j0 = t.J * TileCells, n = TileCells / step; var r = new Chapter1Land.Raw(); Vector3 org = t.Centre;
            Vector3 P(int i, int j) => new Vector3(G3.WorldX(i), L.Height[j * G3.W + i], G3.WorldZ(j)) - org;
            Vector2 UV(int i, int j) => new Vector2(i / (G3.W - 1f), 1f - j / (G3.H - 1f));
            void Tri(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc, int seed)
            {
                Vector3 nn = Vector3.Cross(b - a, c - a).normalized;
                unchecked { seed = seed * 73856093 ^ 19349663; seed ^= seed >> 13; }
                float k = 0.955f + (seed & 255) / 255f * 0.09f; var col = Chapter1Land.Lit(new Color(k, k, k), nn); int v = r.V.Count;
                r.V.Add(a); r.V.Add(b); r.V.Add(c); r.N.Add(nn); r.N.Add(nn); r.N.Add(nn); r.C.Add(col); r.C.Add(col); r.C.Add(col); r.U.Add(ua); r.U.Add(ub); r.U.Add(uc);
                r.T.Add(v); r.T.Add(v + 1); r.T.Add(v + 2);
            }
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                int i = i0 + x * step, j = j0 + y * step; Vector3 a = P(i, j), b = P(i + step, j), c = P(i, j + step), d = P(i + step, j + step);
                Tri(a, b, d, UV(i, j), UV(i + step, j), UV(i + step, j + step), i * 7919 + j * 104729);
                Tri(a, d, c, UV(i, j), UV(i + step, j + step), UV(i, j + step), i * 7919 + j * 104729 + 1);
            }
            Vector3 down = Vector3.down * (solid ? 3f : 16f);
            void Skirt(int ia, int ja, int ib, int jb)
            {
                Vector3 a = P(ia, ja), b = P(ib, jb); Vector2 ua = UV(ia, ja), ub = UV(ib, jb);
                Tri(a, a + down, b + down, ua, ua, ub, 5); Tri(a, b + down, b, ua, ub, ub, 5); Tri(b, b + down, a + down, ub, ub, ua, 5); Tri(b, a + down, a, ub, ua, ua, 5);
            }
            for (int k = 0; k < n; k++)
            {
                Skirt(i0 + k * step, j0, i0 + (k + 1) * step, j0); Skirt(i0 + k * step, j0 + TileCells, i0 + (k + 1) * step, j0 + TileCells);
                Skirt(i0, j0 + k * step, i0, j0 + (k + 1) * step); Skirt(i0 + TileCells, j0 + k * step, i0 + TileCells, j0 + (k + 1) * step);
            }
            var go = PS2Spawn.Mesh(transform, solid ? "Ground" : "GroundFar", r.Build("ch3_ground"), org, groundMat);
            var mr = go.GetComponent<MeshRenderer>(); mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = solid;
            if (!solid) return go;
            int m = TileCells + 1; var vs = new Vector3[m * m]; var tr = new int[TileCells * TileCells * 6]; int q = 0;
            for (int y = 0; y < m; y++) for (int x = 0; x < m; x++) vs[y * m + x] = P(i0 + x, j0 + y);
            for (int y = 0; y < TileCells; y++) for (int x = 0; x < TileCells; x++)
            { int a = y * m + x, b = a + 1, c = a + m, d = c + 1; tr[q++] = a; tr[q++] = b; tr[q++] = d; tr[q++] = a; tr[q++] = d; tr[q++] = c; }
            var mesh = new Mesh { name = "ch3_solid", vertices = vs, triangles = tr };
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        /// <summary>The fields of wheat, as high as a man's chest: tufts of blades in rows, in pieces of some 24 m.</summary>
        void Wheat()
        {
            var rng = new System.Random(77); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var W0 = G3.Wheat; const float Gap = 1.05f, Piece = 24f;
            for (int f = 0; f < W0.Length; f += 5)
            {
                float hx = W0[f + 2] * G3.Cell, hz = W0[f + 3] * G3.Cell; var q = Quaternion.Euler(0f, W0[f + 4], 0f); Vector3 c = At(W0[f], W0[f + 1]);
                for (float x0 = -hx; x0 < hx; x0 += Piece) for (float z0 = -hz; z0 < hz; z0 += Piece)
                {
                    Vector3 mid = c + q * new Vector3(x0 + Piece * 0.5f, 0f, z0 + Piece * 0.5f); mid.y = 0f; var r = new Chapter1Land.Raw();
                    for (float x = x0; x < Mathf.Min(hx, x0 + Piece); x += Gap) for (float z = z0; z < Mathf.Min(hz, z0 + Piece); z += Gap)
                    {
                        Vector3 p = c + q * new Vector3(x + R(-0.3f, 0.3f), 0f, z + R(-0.3f, 0.3f)); if (Land.Sample(Land.RoadDist, G3.PixelX(p.x), G3.PixelY(p.z)) < 4.5f) continue;
                        p.y = HeightAt(p.x, p.z) - 0.05f; p -= mid;
                        // a tuft: ten thin stalks that lean a little, darker at the foot, the ear of gold on top
                        for (int k = 0; k < 10; k++)
                        {
                            float a = R(0f, 6.283f), tall = R(1.0f, 1.4f), w = R(0.022f, 0.042f); Vector3 s = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * w, at = p + new Vector3(R(-0.55f, 0.55f), 0f, R(-0.55f, 0.55f)), top = at + new Vector3(R(-0.2f, 0.2f), tall, R(-0.2f, 0.2f));
                            Color ear = Color.Lerp(new Color(0.86f, 0.68f, 0.3f), new Color(1f, 0.86f, 0.5f), R(0f, 1f)); Color32 lo = Chapter1Land.Lit(ear * 0.72f, Vector3.up), hi = Chapter1Land.Lit(ear * 1.08f, Vector3.up);
                            for (int f2 = -1; f2 <= 1; f2 += 2)
                            {
                                int v = r.V.Count; r.V.Add(at - s * f2 * 0.6f); r.V.Add(top - s * f2); r.V.Add(top + s * f2 + Vector3.up * 0.12f); r.V.Add(at + s * f2 * 0.6f);
                                for (int q2 = 0; q2 < 4; q2++) { r.N.Add(Vector3.up); r.U.Add(Vector2.zero); r.C.Add(q2 == 1 || q2 == 2 ? hi : lo); }
                                r.T.Add(v); r.T.Add(v + 1); r.T.Add(v + 2); r.T.Add(v); r.T.Add(v + 2); r.T.Add(v + 3);
                            }
                        }
                    }
                    if (r.V.Count == 0) continue;
                    var go = PS2Spawn.Mesh(transform, "Wheat", r.Build("ch3_wheat"), mid, leafMat);
                    go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; go.SetActive(false);
                    wheat.Add((go, mid));
                }
            }
        }

        void Water(G3.Land L)
        {
            var mat = Chapter1Land.WaterMat();
            foreach (var s in G3.Streams)
            {
                var m = new MeshBuilder(); int pl = -1, pr = -1; float run = 0f; Vector3 prev = Vector3.zero; var line = s.Line;
                for (int i = 0; i < line.Count; i++)
                {
                    var n = line[Mathf.Min(i + 1, line.Count - 1)]; var o = line[Mathf.Max(0, i - 1)];
                    Vector3 p = new Vector3(G3.WorldX(line[i][0]), s.Level[i] - 0.22f, G3.WorldZ(line[i][1]));
                    if (i > 0) run += Vector3.Distance(p, prev); prev = p;
                    Vector3 dir = new Vector3(n[0] - o[0], 0f, -(n[1] - o[1])).normalized, side = Vector3.Cross(Vector3.up, dir);
                    float Shore(Vector3 d) { for (float u = s.Half * 2.5f; u < (s.Half > 2f ? 22f : 7f); u += 0.5f) { Vector3 q = p + d * u; if (L.AtWorld(q.x, q.z) > p.y + 0.12f) return u + 0.8f; } return s.Half > 2f ? s.Half * G3.Cell + 3f : 7f; }
                    Vector3 l = p - side * Shore(-side), r = p + side * Shore(side);
                    l.y = Mathf.Min(l.y, L.AtWorld(l.x, l.z) - 0.1f); r.y = Mathf.Min(r.y, L.AtWorld(r.x, r.z) - 0.1f);
                    var col = new Color(0.12f, 1f, 0f, 0.95f);
                    int a = m.Add(l, Vector3.up, new Vector2(run, 0f), col), b = m.Add(r, Vector3.up, new Vector2(run, 1f), col);
                    if (pl >= 0) m.Quad(pl, a, b, pr); pl = a; pr = b;
                }
                PS2Spawn.Mesh(transform, "Stream", m.Build("ch3_stream"), Vector3.zero, mat).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            // the sea past Megara, far below
            var sea = new MeshBuilder(); var foam = new Color(0f, 0f, 0f, 1f); const float S = 400f;
            for (float x = -7200f; x < 7200f; x += S) for (float z = -7600f; z < -2400f; z += S)
            { int a = sea.Add(new Vector3(x, 1f, z), Vector3.up, new Vector2(x, z), foam), b = sea.Add(new Vector3(x, 1f, z + S), Vector3.up, new Vector2(x, z + S), foam), c = sea.Add(new Vector3(x + S, 1f, z + S), Vector3.up, new Vector2(x + S, z + S), foam), d = sea.Add(new Vector3(x + S, 1f, z), Vector3.up, new Vector2(x + S, z), foam); sea.Quad(a, b, c, d); }
            PS2Spawn.Mesh(transform, "Sea", sea.Build("ch3_sea"), Vector3.zero, mat).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>The land past the edges: Boeotia's plain to the north, the chain of Cithaeron going on to both sides, and to
        /// the south the plain of Megara down to the sea.</summary>
        void Beyond(G3.Land L)
        {
            float x0 = G3.WorldX(0), x1 = G3.WorldX(G3.W - 1), z0 = G3.WorldZ(G3.H - 1), z1 = G3.WorldZ(0); const float G = 128f; const int N = 15; var r = new Chapter1Land.Raw();
            float Y(float x, float z)
            {
                float cx = Mathf.Clamp(x, x0, x1), cz = Mathf.Clamp(z, z0, z1), y = L.AtWorld(cx, cz), d = Mathf.Max(Mathf.Abs(x - cx), Mathf.Abs(z - cz)); if (d <= 0f) return y;
                float n = Chapter1Gen.Noise(x / 420f + 9f, z / 420f + 9f, 1811), n2 = Chapter1Gen.Noise(x / 170f + 9f, z / 170f + 9f, 1821) - 0.5f, k = Mathf.SmoothStep(0f, 1f, d / 700f);
                float chain = Mathf.Exp(-Mathf.Pow((z - G3.WorldZ(590f)) / 520f, 2f));                              // the ridge runs on east and west
                float up = k * (chain * 120f * n + (z > z1 ? 90f * Mathf.InverseLerp(700f, 1900f, z - z1) * n : 0f)) + n2 * Mathf.Min(1f, d / 250f) * (18f + 60f * chain);
                float want = Mathf.Max(8f, y + up);
                if (z < z0) want = Mathf.Lerp(want, -12f, Mathf.InverseLerp(500f, 1050f, z0 - z + n * 200f));        // down to the sea
                else if (z < z0 + 500f && Mathf.Abs(x) > x1) want = Mathf.Lerp(want, want * 0.7f, k);
                return want;
            }
            int IW = Mathf.RoundToInt((x1 - x0) / G), JW = Mathf.RoundToInt((z1 - z0) / G);
            for (int j = -N; j < JW + N; j++) for (int i = -N; i < IW + N; i++)
            {
                if (i >= 0 && i < IW && j >= 0 && j < JW) continue;
                float xa = x0 + i * G, xb = xa + G, za = z0 + j * G, zb = za + G;
                Vector3 a = new Vector3(xa, Y(xa, zb), zb), b = new Vector3(xb, Y(xb, zb), zb), c = new Vector3(xa, Y(xa, za), za), d = new Vector3(xb, Y(xb, za), za);
                float my = (a.y + d.y) * 0.5f, k = 0.92f + 0.16f * Chapter1Gen.Noise(xa / 90f + 50f, za / 90f + 50f, 1831);
                Color col = Color.Lerp(new Color(0.6f, 0.59f, 0.34f), new Color(0.3f, 0.38f, 0.24f), Mathf.InverseLerp(45f, 150f, my));
                col = Color.Lerp(col, new Color(0.54f, 0.54f, 0.48f), Mathf.InverseLerp(270f, 360f, my)) * k; col.a = 1f;
                r.Tri(a, b, d, col); r.Tri(a, d, c, col);
            }
            var rnd = new System.Random(929); float Rn(float a, float b2) => a + (float)rnd.NextDouble() * (b2 - a);
            for (int n = 0; n < 9000; n++)
            {
                float x = Rn(x0 - 900f, x1 + 900f), z = Rn(z0 - 200f, z1 - 1000f), cx = Mathf.Clamp(x, x0, x1), dd = Mathf.Max(Mathf.Abs(x - cx), Mathf.Abs(z - Mathf.Clamp(z, z0, z1)));
                if (dd < 8f || Chapter1Gen.Noise(x / 260f + 20f, z / 260f + 20f, 1841) < 0.35f) continue;
                float y = Y(x, z); if (y < 60f || y > 320f) continue;
                float tall = Rn(11f, 19f), rad = tall * Rn(0.24f, 0.32f), yaw = Rn(0f, 6.28f); Color c = new Color(0.2f, 0.32f, 0.2f) * Rn(0.8f, 1.1f); c.a = 1f; Vector3 top = new Vector3(x, y + tall, z);
                for (int q = 0; q < 4; q++)
                {
                    float a1 = yaw + q * 1.5708f, a2 = a1 + 1.5708f; Vector3 p1 = new Vector3(x + Mathf.Cos(a1) * rad, y + tall * 0.18f, z + Mathf.Sin(a1) * rad), p2 = new Vector3(x + Mathf.Cos(a2) * rad, y + tall * 0.18f, z + Mathf.Sin(a2) * rad);
                    r.Tri(p2, top, p1, c * (0.85f + 0.1f * q)); r.Tri(p1, top, p2, c * (0.85f + 0.1f * q));
                }
            }
            PS2Spawn.Mesh(transform, "Beyond", r.Build("ch3_beyond"), Vector3.zero, leafMat).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
