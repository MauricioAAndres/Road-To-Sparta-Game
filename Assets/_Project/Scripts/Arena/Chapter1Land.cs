using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.PS2Style;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gladiator.Arena
{
    /// <summary>
    /// Chapter I's land in the game: the ground of <see cref="Chapter1Gen"/> in tiles of 128 m. Far tiles are drawn with
    /// a few big triangles and the woods as bare cones; the tiles round the player are built in full (a triangle every
    /// four metres, the trees with their trunks, solid ground and rocks) as he comes near and let go behind him.
    /// </summary>
    public class Chapter1Land : MonoBehaviour
    {
        public const int TileCells = 32;
        public const int TX = (Chapter1Gen.W - 1) / TileCells, TY = (Chapter1Gen.H - 1) / TileCells;
        public const float TileSize = TileCells * Chapter1Gen.Cell;
        /// <summary>The full ground is built this near, the full trees this near (metres).</summary>
        public const float NearGround = 270f, NearTrees = 430f;

        public static Chapter1Land Instance { get; private set; }
        static Chapter1Gen.Land land;
        static Texture2D map;
        /// <summary>The land's heights (made once, kept between visits).</summary>
        public static Chapter1Gen.Land Land => land ?? (land = Chapter1Gen.Make());
        /// <summary>The ground of the open land one walks now (chapter III's places are built with chapter I's pieces).</summary>
        public static float HeightAt(float x, float z) => Chapter3.Active ? Chapter3Land.HeightAt(x, z) : Land.AtWorld(x, z);

        static readonly Color Sky = new Color(0.52f, 0.52f, 0.58f), Ground = new Color(0.34f, 0.3f, 0.22f);

        class Tile
        {
            public int I, J;
            public Vector3 Centre;
            public GameObject Far, Full, FarTrees, Trees, Rocks;
            public List<Chapter1Gen.Tree> Plants = new List<Chapter1Gen.Tree>();
            public List<Chapter1Gen.Rock> Stones = new List<Chapter1Gen.Rock>();
            public MeshCollider RockCol;
        }

        readonly Tile[] tiles = new Tile[TX * TY];
        Transform root;
        Material groundMat, leafMat, rockMat;
        Transform viewer;
        /// <summary>Where the land is watched from (the player).</summary>
        public Transform Viewer { get => viewer; set => viewer = value; }
        public int FullTiles { get; private set; }

        public static Chapter1Land Build(Transform parent, Vector3 start)
        {
            var go = new GameObject("Chapter1Land");
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<Chapter1Land>();
            l.Make(start);
            return l;
        }

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        internal static Color32 C(float r, float g, float b) => new Color32((byte)Mathf.Clamp(r * 255f, 0, 255), (byte)Mathf.Clamp(g * 255f, 0, 255), (byte)Mathf.Clamp(b * 255f, 0, 255), 255);
        internal static Color32 Lit(Color c, Vector3 n) { float t = n.y * 0.5f + 0.5f; return C(c.r * Mathf.Lerp(Ground.r, Sky.r, t), c.g * Mathf.Lerp(Ground.g, Sky.g, t), c.b * Mathf.Lerp(Ground.b, Sky.b, t)); }

        static readonly Dictionary<Texture2D, Texture2D> greys = new Dictionary<Texture2D, Texture2D>();
        /// <summary>A texture without its colour, light all over (so the vertex colours give it).</summary>
        public static Texture2D Grey(Texture2D t)
        {
            if (t == null) return PS2Textures.White;
            if (greys.TryGetValue(t, out var g) && g != null) return g;
            // the game's textures are not kept in memory: read back through a picture
            var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(t, rt);
            var was = RenderTexture.active; RenderTexture.active = rt;
            var copy = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
            RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt);
            var px = copy.GetPixels32();
            Destroy(copy);
            float mean = 0f;
            foreach (var p in px) mean += p.r * 0.3f + p.g * 0.59f + p.b * 0.11f;
            mean = Mathf.Max(1f, mean / px.Length);
            for (int i = 0; i < px.Length; i++)
            {
                float l = (px[i].r * 0.3f + px[i].g * 0.59f + px[i].b * 0.11f) / mean;
                byte v = (byte)Mathf.Clamp(Mathf.Lerp(1f, l, 0.75f) * 225f, 0f, 255f);
                px[i] = new Color32(v, v, v, 255);
            }
            g = new Texture2D(t.width, t.height, TextureFormat.RGBA32, true) { name = t.name + "_grey", filterMode = t.filterMode, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontUnloadUnusedAsset };
            g.SetPixels32(px); g.Apply(true);
            greys[t] = g;
            return g;
        }

        /// <summary>A material whose vertex colours are the thing's own colour.</summary>
        public static Material Painted(string key, Texture2D tex, float lighting = 1f)
        {
            var m = PS2Materials.Get(key, tex, Color.white, lighting);
            m.SetTexture("_BaseMap", tex);
            m.SetFloat("_VertexAlbedo", 1f);
            return m;
        }

        void Make(Vector3 start)
        {
            float t0 = Time.realtimeSinceStartup;
            root = transform;
            var L = Land;
            float tGen = Time.realtimeSinceStartup - t0;
            if (map == null)
            {
                map = new Texture2D(L.TW, L.TH, TextureFormat.RGB24, true) { name = "Chapter1Map", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.DontUnloadUnusedAsset };
                // the picture's first line is the north: the texture's last
                var flip = new byte[L.Rgb.Length];
                int line = L.TW * 3;
                for (int j = 0; j < L.TH; j++) System.Buffer.BlockCopy(L.Rgb, j * line, flip, (L.TH - 1 - j) * line, line);
                map.LoadRawTextureData0(flip);
                map.Apply(true, true);
            }
            groundMat = PS2Materials.Get("ch1_ground", map, Color.white);
            groundMat.SetTexture("_BaseMap", map);
            leafMat = Painted("ch1_leaf", PS2Textures.White);
            rockMat = Painted("ch1_rock", Grey(PS2Textures.Sand));

            for (int j = 0; j < TY; j++)
                for (int i = 0; i < TX; i++)
                {
                    var t = tiles[j * TX + i] = new Tile { I = i, J = j };
                    float cx = Chapter1Gen.WorldX(Chapter1Gen.PX0 + (i + 0.5f) * TileCells), cz = Chapter1Gen.WorldZ(Chapter1Gen.PY0 + (j + 0.5f) * TileCells);
                    t.Centre = new Vector3(cx, 0f, cz);
                }
            foreach (var p in L.Trees) { var t = TileAt(p.X, p.Z); if (t != null) t.Plants.Add(p); }
            foreach (var p in L.Rocks) { var t = TileAt(p.X, p.Z); if (t != null) t.Stones.Add(p); }
            foreach (var t in tiles)
            {
                t.Far = GroundMesh(t, 4, false);
                if (t.Plants.Count > 0) t.FarTrees = Plants(t, false);
                if (t.Stones.Count > 0) t.Rocks = Stones(t);
            }
            Water(L);
            Apron(L);
            // what is round the start, at once
            Refresh(start, 10000);
            Physics.SyncTransforms();
            Debug.Log($"[CH1] land {TX}x{TY} tiles, {L.Trees.Count} trees, {L.Rocks.Count} rocks, made in {(Time.realtimeSinceStartup - t0) * 1000f:0} ms (heights {tGen * 1000f:0}), {FullTiles} full tiles at the start");
        }

        /// <summary>No trees within <paramref name="radius"/> of <paramref name="at"/> (a door in the slope, its way out):
        /// the tiles there lose them and are planted again. How many went.</summary>
        public int ClearTrees(Vector3 at, float radius)
        {
            int n = 0;
            var touched = new HashSet<Tile>();
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    var t = TileAt(at.x + dx * radius, at.z + dz * radius);
                    if (t == null || touched.Contains(t)) continue;
                    int k = t.Plants.RemoveAll(p => (p.X - at.x) * (p.X - at.x) + (p.Z - at.z) * (p.Z - at.z) < radius * radius);
                    if (k == 0) continue;
                    n += k; touched.Add(t);
                }
            foreach (var t in touched)
            {
                bool full = t.Trees != null;
                Kill(ref t.Trees); Kill(ref t.FarTrees);
                if (t.Plants.Count > 0) { t.FarTrees = Plants(t, false); if (full) { t.Trees = Plants(t, true); t.FarTrees.SetActive(false); } }
            }
            return n;
        }

        Tile TileAt(float x, float z)
        {
            int i = Mathf.FloorToInt((Chapter1Gen.PixelX(x) - Chapter1Gen.PX0) / TileCells), j = Mathf.FloorToInt((Chapter1Gen.PixelY(z) - Chapter1Gen.PY0) / TileCells);
            return i < 0 || j < 0 || i >= TX || j >= TY ? null : tiles[j * TX + i];
        }

        // ------------------------------------------------------------------ near and far
        float tick;
        readonly List<Tile> wait = new List<Tile>();
        /// <summary>Other places the ground must be solid round (online, in the host's game: the other players, whose
        /// enemies the host's game runs).</summary>
        public readonly List<Transform> Others = new List<Transform>();

        void Update()
        {
            if (viewer == null) return;
            Vector3 p = viewer.position;
            var under = TileAt(p.x, p.z);
            bool hole = under != null && under.Full == null; // put somewhere else at once: the ground must be there now
            if (!hole && (tick -= Time.unscaledDeltaTime) > 0f && wait.Count == 0) return;
            if (tick <= 0f) tick = 0.4f;
            Refresh(p, hole ? 30 : 1);
        }

        void Refresh(Vector3 p, int budget)
        {
            wait.Clear();
            foreach (var t in tiles)
            {
                float d = Edge(t, p), dg = d;
                foreach (var o in Others) if (o != null) dg = Mathf.Min(dg, Edge(t, o.position));
                if (t.Full == null) { if (dg < NearGround || (t.Trees == null && t.Plants.Count > 0 && d < NearTrees)) wait.Add(t); }
                else if (dg > NearGround + 130f) Drop(t);
                if (t.Full != null && t.Trees == null && t.Plants.Count > 0 && d < NearTrees && !wait.Contains(t)) wait.Add(t);
                if (t.Trees != null && d > NearTrees + 130f) { Kill(ref t.Trees); if (t.FarTrees != null) t.FarTrees.SetActive(true); }
            }
            wait.Sort((a, b) => Edge(a, p).CompareTo(Edge(b, p)));
            int n = 0;
            while (wait.Count > 0 && n < budget)
            {
                var t = wait[0]; wait.RemoveAt(0); n++;
                float d = Edge(t, p), dg = d;
                foreach (var o in Others) if (o != null) dg = Mathf.Min(dg, Edge(t, o.position));
                if (t.Full == null && dg < NearGround) Fill(t);
                else if (t.Trees == null && t.Plants.Count > 0) { t.Trees = Plants(t, true); if (t.FarTrees != null) t.FarTrees.SetActive(false); }
                // the tile underfoot and its neighbours never wait
                if (n == budget && budget < 100 && d < 70f && t.Full != null) budget++;
            }
        }

        static float Edge(Tile t, Vector3 p)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(p.x - t.Centre.x) - TileSize * 0.5f), dz = Mathf.Max(0f, Mathf.Abs(p.z - t.Centre.z) - TileSize * 0.5f);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        void Fill(Tile t)
        {
            t.Full = GroundMesh(t, 1, true);
            t.Far.SetActive(false);
            FullTiles++;
            if (t.Rocks != null && t.RockCol == null) { t.RockCol = t.Rocks.AddComponent<MeshCollider>(); t.RockCol.sharedMesh = t.Rocks.GetComponent<MeshFilter>().sharedMesh; }
            else if (t.RockCol != null) t.RockCol.enabled = true;
            // the trunks
            foreach (var p in t.Plants)
            {
                if (p.Kind == 3) continue;
                var c = t.Full.AddComponent<CapsuleCollider>();
                c.center = new Vector3(p.X, p.Y + 1.2f, p.Z) - t.Full.transform.position;
                c.radius = p.Size * (p.Kind == 0 ? 0.03f : 0.05f) + 0.08f; c.height = 3.6f;
            }
        }

        void Drop(Tile t)
        {
            Kill(ref t.Full);
            t.Far.SetActive(true);
            FullTiles--;
            if (t.RockCol != null) t.RockCol.enabled = false;
        }

        internal static void Kill(ref GameObject go)
        {
            if (go == null) return;
            var mf = go.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) Destroy(mf.sharedMesh);
            var mc = go.GetComponent<MeshCollider>();
            if (mc != null && mc.sharedMesh != null) Destroy(mc.sharedMesh);
            Destroy(go);
            go = null;
        }

        /// <summary>The ground under <paramref name="p"/> is solid (built in full).</summary>
        public bool SolidAt(Vector3 p) { var t = TileAt(p.x, p.z); return t != null && t.Full != null; }

        /// <summary>Builds the ground round a place at once (the player is put there).</summary>
        public void Prepare(Vector3 p) { Refresh(p, 60); Physics.SyncTransforms(); }

        // ------------------------------------------------------------------ meshes
        internal class Raw
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<Vector2> U = new List<Vector2>();
            public readonly List<Color32> C = new List<Color32>();
            public readonly List<int> T = new List<int>();
            public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col, float uv = 0.25f)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                int k = V.Count;
                V.Add(a); V.Add(b); V.Add(c); N.Add(n); N.Add(n); N.Add(n);
                Color32 l = Chapter1Land.C(col.r, col.g, col.b); C.Add(l); C.Add(l); C.Add(l);
                U.Add(new Vector2(a.x + a.y, a.z + a.y) * uv); U.Add(new Vector2(b.x + b.y, b.z + b.y) * uv); U.Add(new Vector2(c.x + c.y, c.z + c.y) * uv);
                T.Add(k); T.Add(k + 1); T.Add(k + 2);
            }
            public Mesh Build(string name)
            {
                var m = new Mesh { name = name };
                if (V.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetColors(C); m.SetTriangles(T, 0); m.RecalculateBounds();
                return m;
            }
        }

        static Vector2 MapUV(float px, float py) => new Vector2((px - Chapter1Gen.PX0) / (Chapter1Gen.W - 1), 1f - (py - Chapter1Gen.PY0) / (Chapter1Gen.H - 1));

        GameObject GroundMesh(Tile t, int step, bool solid)
        {
            var L = Land;
            int i0 = t.I * TileCells, j0 = t.J * TileCells, n = TileCells / step;
            var r = new Raw();
            Vector3 org = t.Centre;
            Vector3 At(int i, int j)
            {
                i = Mathf.Clamp(i, 0, Chapter1Gen.W - 1); j = Mathf.Clamp(j, 0, Chapter1Gen.H - 1);
                return new Vector3(Chapter1Gen.WorldX(Chapter1Gen.PX0 + i), L.Height[j * Chapter1Gen.W + i], Chapter1Gen.WorldZ(Chapter1Gen.PY0 + j)) - org;
            }
            void Tri(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc, int seed)
            {
                Vector3 nn = Vector3.Cross(b - a, c - a).normalized;
                unchecked { seed = seed * 73856093 ^ 19349663; seed ^= seed >> 13; }
                float k = 0.955f + (seed & 255) / 255f * 0.09f;
                var col = Lit(new Color(k, k, k), nn);
                int v = r.V.Count;
                r.V.Add(a); r.V.Add(b); r.V.Add(c); r.N.Add(nn); r.N.Add(nn); r.N.Add(nn); r.C.Add(col); r.C.Add(col); r.C.Add(col); r.U.Add(ua); r.U.Add(ub); r.U.Add(uc);
                r.T.Add(v); r.T.Add(v + 1); r.T.Add(v + 2);
            }
            Vector2 UV(int i, int j) => MapUV(Chapter1Gen.PX0 + i, Chapter1Gen.PY0 + j);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int i = i0 + x * step, j = j0 + y * step;
                    Vector3 a = At(i, j), b = At(i + step, j), c = At(i, j + step), d = At(i + step, j + step);
                    Tri(a, b, d, UV(i, j), UV(i + step, j), UV(i + step, j + step), i * 7919 + j * 104729);
                    Tri(a, d, c, UV(i, j), UV(i + step, j + step), UV(i, j + step), i * 7919 + j * 104729 + 1);
                }
            // skirts hide the seams between near and far tiles
            Vector3 down = Vector3.down * (solid ? 3f : 14f);
            void Skirt(int ia, int ja, int ib, int jb) { Vector3 a = At(ia, ja), b = At(ib, jb); Vector2 ua = UV(ia, ja), ub = UV(ib, jb); Tri(a, a + down, b + down, ua, ua, ub, 5); Tri(a, b + down, b, ua, ub, ub, 5); Tri(b, b + down, a + down, ub, ub, ua, 5); Tri(b, a + down, a, ub, ua, ua, 5); }
            for (int k = 0; k < n; k++)
            {
                Skirt(i0 + k * step, j0, i0 + (k + 1) * step, j0); Skirt(i0 + k * step, j0 + TileCells, i0 + (k + 1) * step, j0 + TileCells);
                Skirt(i0, j0 + k * step, i0, j0 + (k + 1) * step); Skirt(i0 + TileCells, j0 + k * step, i0 + TileCells, j0 + (k + 1) * step);
            }
            var go = PS2Spawn.Mesh(root, solid ? "Ground" : "GroundFar", r.Build("ch1_ground"), org, groundMat);
            var mr = go.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = solid;
            if (solid)
            {
                // the solid ground: the same triangles, shared corners
                int m = TileCells + 1;
                var v = new Vector3[m * m]; var tr = new int[TileCells * TileCells * 6];
                for (int y = 0; y < m; y++) for (int x = 0; x < m; x++) v[y * m + x] = At(i0 + x, j0 + y);
                int q = 0;
                for (int y = 0; y < TileCells; y++)
                    for (int x = 0; x < TileCells; x++)
                    {
                        int a = y * m + x, b = a + 1, c = a + m, d = c + 1;
                        tr[q++] = a; tr[q++] = b; tr[q++] = d; tr[q++] = a; tr[q++] = d; tr[q++] = c;
                    }
                var mesh = new Mesh { name = "ch1_solid" };
                mesh.vertices = v; mesh.triangles = tr;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
            return go;
        }

        // ------------------------------------------------------------------ trees
        static readonly Vector3[] Ico;
        static readonly int[] IcoT = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
        static Chapter1Land()
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Ico = new[] { new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0), new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t), new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1) };
            for (int i = 0; i < Ico.Length; i++) Ico[i] = Ico[i].normalized;
        }

        static readonly Color Bark = new Color(0.42f, 0.3f, 0.2f);

        static Color Leaf(byte kind, float k)
        {
            Color c = kind == 0 ? new Color(0.24f, 0.37f, 0.24f) : kind == 1 ? new Color(0.33f, 0.46f, 0.22f) : kind == 2 ? new Color(0.5f, 0.56f, 0.38f) : kind == 3 ? new Color(0.4f, 0.5f, 0.26f) : new Color(0.22f, 0.36f, 0.22f);
            return c * Mathf.Lerp(0.8f, 1.18f, k);
        }

        static void Cone(Raw r, Vector3 foot, float rad, float tall, int sides, float turn, Color c, System.Random rng, float jag)
        {
            Vector3 top = foot + Vector3.up * tall;
            var ring = new Vector3[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = turn + s * Mathf.PI * 2f / sides, q = rad * (1f + ((float)rng.NextDouble() - 0.5f) * jag);
                ring[s] = foot + new Vector3(Mathf.Cos(a) * q, ((float)rng.NextDouble() - 0.5f) * jag * rad * 0.35f, Mathf.Sin(a) * q);
            }
            for (int s = 0; s < sides; s++)
            {
                Vector3 a = ring[s], b = ring[(s + 1) % sides];
                r.Tri(top, b, a, c * Mathf.Lerp(0.92f, 1.06f, (float)rng.NextDouble()));
            }
            for (int s = 1; s + 1 < sides; s++) r.Tri(ring[0], ring[s], ring[s + 1], c * 0.7f);
        }

        static void Trunk(Raw r, Vector3 foot, float rad, float tall, float turn)
        {
            for (int s = 0; s < 4; s++)
            {
                float a0 = turn + s * Mathf.PI * 0.5f, a1 = a0 + Mathf.PI * 0.5f;
                Vector3 a = foot + new Vector3(Mathf.Cos(a0), -0.4f / Mathf.Max(0.01f, rad), Mathf.Sin(a0)) * rad, b = foot + new Vector3(Mathf.Cos(a1), -0.4f / Mathf.Max(0.01f, rad), Mathf.Sin(a1)) * rad;
                Vector3 c = foot + new Vector3(Mathf.Cos(a0) * rad * 0.7f, tall, Mathf.Sin(a0) * rad * 0.7f), d = foot + new Vector3(Mathf.Cos(a1) * rad * 0.7f, tall, Mathf.Sin(a1) * rad * 0.7f);
                r.Tri(a, c, b, Bark); r.Tri(b, c, d, Bark);
            }
        }

        static void Blob(Raw r, Vector3 mid, Vector3 size, float turn, Color c, System.Random rng)
        {
            var q = Quaternion.Euler(0f, turn * Mathf.Rad2Deg, 0f);
            var v = new Vector3[12];
            for (int i = 0; i < 12; i++) v[i] = mid + q * Vector3.Scale(Ico[i] * (1f + ((float)rng.NextDouble() - 0.5f) * 0.34f), size);
            for (int i = 0; i < IcoT.Length; i += 3)
                r.Tri(v[IcoT[i]], v[IcoT[i + 1]], v[IcoT[i + 2]], c * Mathf.Lerp(0.88f, 1.08f, (float)rng.NextDouble()));
        }

        GameObject Plants(Tile t, bool full) => PlantsAt(root, t.Plants, t.Centre, full, leafMat);
        /// <summary>The trees of a tile in one mesh: whole, or as bare cones from afar.</summary>
        internal static GameObject PlantsAt(Transform root, List<Chapter1Gen.Tree> plants, Vector3 org, bool full, Material leafMat)
        {
            var r = new Raw();
            foreach (var p in plants)
            {
                var rng = new System.Random((int)(p.X * 131f) ^ (int)(p.Z * 757f));
                float k = (float)rng.NextDouble(), turn = p.Yaw * Mathf.Deg2Rad, s = p.Size;
                Vector3 f = new Vector3(p.X, p.Y, p.Z) - org;
                Color c = Leaf(p.Kind, k);
                if (!full)
                {
                    // from afar: a cone, a block of leaves
                    if (p.Kind == 3) continue;
                    if (p.Kind == 0 || p.Kind == 4) Cone4(r, f + Vector3.up * s * 0.12f, s * (p.Kind == 0 ? 0.27f : 0.13f), s * 0.88f, turn, c);
                    else { Cone4(r, f + Vector3.up * s * 0.42f, s * 0.42f, s * 0.5f, turn, c); }
                    continue;
                }
                switch (p.Kind)
                {
                    case 0:
                        Trunk(r, f, s * 0.035f, s * 0.35f, turn);
                        Cone(r, f + Vector3.up * s * 0.16f, s * 0.28f, s * 0.42f, 6, turn, c * 0.92f, rng, 0.3f);
                        Cone(r, f + Vector3.up * s * 0.39f, s * 0.225f, s * 0.36f, 6, turn + 0.5f, c, rng, 0.3f);
                        Cone(r, f + Vector3.up * s * 0.61f, s * 0.16f, s * 0.39f, 5, turn + 1f, c * 1.08f, rng, 0.3f);
                        break;
                    case 4:
                        Trunk(r, f, s * 0.03f, s * 0.25f, turn);
                        Blob(r, f + Vector3.up * s * 0.55f, new Vector3(s * 0.13f, s * 0.48f, s * 0.13f), turn, c, rng);
                        break;
                    case 3:
                        Blob(r, f + Vector3.up * s * 0.22f, new Vector3(s * 0.55f, s * 0.42f, s * 0.5f), turn, c, rng);
                        break;
                    default:
                        Trunk(r, f, s * (p.Kind == 2 ? 0.06f : 0.05f), s * 0.55f, turn);
                        float w = p.Kind == 2 ? 0.3f : 0.34f;
                        Blob(r, f + new Vector3(0f, s * 0.68f, 0f), new Vector3(s * w, s * 0.27f, s * w), turn, c, rng);
                        Blob(r, f + new Vector3(Mathf.Cos(turn) * s * 0.22f, s * 0.54f, Mathf.Sin(turn) * s * 0.22f), new Vector3(s * 0.22f, s * 0.19f, s * 0.22f), turn + 1f, c * 0.93f, rng);
                        Blob(r, f + new Vector3(-Mathf.Cos(turn + 0.8f) * s * 0.23f, s * 0.58f, -Mathf.Sin(turn + 0.8f) * s * 0.23f), new Vector3(s * 0.2f, s * 0.18f, s * 0.2f), turn + 2f, c * 1.05f, rng);
                        break;
                }
            }
            var go = PS2Spawn.Mesh(root, full ? "Trees" : "TreesFar", r.Build("ch1_trees"), org, leafMat);
            var mr = go.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = full ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        static void Cone4(Raw r, Vector3 foot, float rad, float tall, float turn, Color c)
        {
            Vector3 top = foot + Vector3.up * tall;
            for (int s = 0; s < 4; s++)
            {
                float a0 = turn + s * Mathf.PI * 0.5f, a1 = a0 + Mathf.PI * 0.5f;
                r.Tri(top, foot + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * rad, foot + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * rad, c);
            }
        }

        // ------------------------------------------------------------------ rocks
        GameObject Stones(Tile t) => StonesAt(root, t.Stones, t.Centre, rockMat);
        internal static GameObject StonesAt(Transform root, List<Chapter1Gen.Rock> stones, Vector3 org, Material rockMat)
        {
            var r = new Raw();
            foreach (var p in stones) Rock(r, new Vector3(p.X, p.Y, p.Z) - org, p.R, p.Tall, p.Yaw, p.Seed);
            return PS2Spawn.Mesh(root, "Rocks", r.Build("ch1_rocks"), org, rockMat);
        }

        /// <summary>A crag in a mesh of somebody else's (the rock over the caves).</summary>
        public static void RockInto(MeshBuilder b, Vector3 foot, float rad, float tall, float yaw, int seed, float shade = 1f)
        {
            var r = new Raw();
            Rock(r, foot, rad, tall, yaw, seed);
            for (int i = 0; i < r.V.Count; i += 3)
            {
                Color c = r.C[i]; c *= shade; c.a = 1f;
                int a = b.Add(r.V[i], r.N[i], r.U[i], c); b.Add(r.V[i + 1], r.N[i], r.U[i + 1], c); b.Add(r.V[i + 2], r.N[i], r.U[i + 2], c);
                b.Tri(a, a + 1, a + 2);
            }
        }

        static void Rock(Raw r, Vector3 foot, float rad, float tall, float yaw, int seed)
        {
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            int sides = rad > 5f ? 7 : 6;
            float g = R(0.5f, 0.64f);
            Color c = new Color(g, g * 0.985f, g * 0.95f);
            // a ring in the ground, a ring at the shoulder, a smaller broken top
            var a = new Vector3[sides]; var b = new Vector3[sides]; var d = new Vector3[sides];
            Vector3 lean = new Vector3(R(-0.18f, 0.18f), 0f, R(-0.18f, 0.18f)) * tall;
            for (int s = 0; s < sides; s++)
            {
                float ang = yaw * Mathf.Deg2Rad + (s + R(-0.25f, 0.25f)) * Mathf.PI * 2f / sides;
                Vector3 o = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                a[s] = foot + o * rad * R(0.95f, 1.2f) + Vector3.down * (rad * 0.9f + 1f);
                b[s] = foot + o * rad * R(0.75f, 1.02f) + lean * 0.5f + Vector3.up * tall * R(0.42f, 0.62f);
                d[s] = foot + o * rad * R(0.3f, 0.55f) + lean + Vector3.up * tall * R(0.82f, 1.02f);
            }
            Vector3 top = foot + lean + Vector3.up * tall * R(0.94f, 1.04f);
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                float k = R(0.86f, 1.1f);
                r.Tri(a[s], b[s], b[n], c * k); r.Tri(a[s], b[n], a[n], c * k * R(0.95f, 1.03f));
                r.Tri(b[s], d[s], d[n], c * k * R(0.98f, 1.1f)); r.Tri(b[s], d[n], b[n], c * k);
                r.Tri(d[s], top, d[n], c * R(1.02f, 1.14f));
            }
        }

        // ------------------------------------------------------------------ water and the land beyond
        internal static Material WaterMat()
        {
            var sh = Shader.Find("Gladiator/PS2_Water") ?? Shader.Find("Gladiator/PS2_Glass");
            if (sh == null) return PS2Materials.Get("ch1_water", PS2Textures.White, new Color(0.18f, 0.42f, 0.6f));
            var m = new Material(sh) { name = "PS2_ch1_water" };
            m.SetColor("_BaseColor", new Color(0.13f, 0.36f, 0.56f, 0.86f));
            return m;
        }

        /// <summary>How far from <paramref name="p"/> (on the water) along <paramref name="dir"/> the water's edge must reach to
        /// end under the ground: out to where the land rises over the surface, and some way into the bank.</summary>
        static float Shore(Chapter1Gen.Land L, Vector3 p, Vector3 dir, float from = 1.5f, float most = 16f, float none = -1f)
        {
            for (float d = from; d <= most; d += 0.5f)
            {
                Vector3 q = p + dir * d;
                if (L.AtWorld(q.x, q.z) > p.y + 0.12f) return Mathf.Min(most, d + 1f);
            }
            return none > 0f ? none : most;
        }

        /// <summary>The pool's water: down in the basin the fall has dug (its rim stands over it all round but where the stream runs out).</summary>
        static float PoolY => Chapter1Gen.FallsLevel - 1.25f;
        /// <summary>The lip of the fall (flat, world x and z).</summary>
        static Vector2 LipFlat => new Vector2(Chapter1Gen.WorldX(Chapter1Gen.FallsX + Chapter1Gen.FallsUX * 2.875f), Chapter1Gen.WorldZ(Chapter1Gen.FallsY + Chapter1Gen.FallsUY * 2.875f));

        /// <summary>The waterfall's parts (the tests).</summary>
        public static Vector3 FallsTop, FallsFoot;

        void Water(Chapter1Gen.Land L)
        {
            var mat = WaterMat();
            // the sea: fine near the shore (its foam follows the depth), coarse far out
            var xs = new List<float>(); var zs = new List<float>();
            for (float x = 1200f; x < 2700f; x += 12f) xs.Add(x);
            for (float x = 2700f; x <= 7200f; x += 100f) xs.Add(x);
            for (float z = -4400f; z < -1500f; z += 100f) zs.Add(z);
            for (float z = -1500f; z < 1500f; z += 12f) zs.Add(z);
            for (float z = 1500f; z <= 4400f; z += 100f) zs.Add(z);
            var b = new MeshBuilder();
            float zTop = Chapter1Gen.WorldZ(Chapter1Gen.PY0), zBot = Chapter1Gen.WorldZ(Chapter1Gen.PY0 + Chapter1Gen.H - 1);
            for (int j = 0; j < zs.Count; j++)
                for (int i = 0; i < xs.Count; i++)
                {
                    float x = xs[i], z = zs[j];
                    float ground = z > zTop || z < zBot ? -8f : L.AtWorld(x, z);
                    float depth = -ground;
                    float foam = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 6.5f, depth));
                    if (ground > 0.4f) foam = 1f;
                    b.Add(new Vector3(x, 0f, z), Vector3.up, new Vector2(x, z), new Color(foam, 0f, 0f, 1f));
                }
            int nx = xs.Count;
            for (int j = 0; j + 1 < zs.Count; j++)
                for (int i = 0; i + 1 < nx; i++)
                {
                    int a = j * nx + i;
                    b.Quad(a, a + nx, a + nx + 1, a + 1);
                }
            var sea = PS2Spawn.Mesh(root, "Sea", b.Build("ch1_sea"), Vector3.zero, mat);
            sea.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            // the streams: they flow along uv.x (metres), white at the banks and under the fall
            int si = 0;
            foreach (var s in Chapter1Gen.Streams)
            {
                var m = new MeshBuilder();
                int pl = -1, pr = -1;
                var line = s.Line;
                float run = 0f;
                Vector3 prev = Vector3.zero;
                for (int i = 0; i < line.Count; i++)
                {
                    var q = line[i]; var n = line[Mathf.Min(i + 1, line.Count - 1)]; var o = line[Mathf.Max(0, i - 1)];
                    Vector3 p = new Vector3(Chapter1Gen.WorldX(q[0]), Mathf.Max(0.04f, s.Level[i] - 0.22f), Chapter1Gen.WorldZ(q[1]));
                    if (si == 0) p.y = Mathf.Min(p.y, PoolY); // out of the pool: never above it
                    if (i > 0) run += Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(prev.x, 0f, prev.z));
                    prev = p;
                    if (si == 0 && run < 2.5f) continue; // the pool is its own
                    Vector3 dir = new Vector3(n[0] - o[0], 0f, -(n[1] - o[1])).normalized, sideU = Vector3.Cross(Vector3.up, dir);
                    // each edge just under the bank: out to where the ground stands above the water, and a little into it
                    float wl = Shore(L, p, -sideU), wr = Shore(L, p, sideU);
                    // the river above, over the grotto by the lip: a plain run of its own width (the rock over the cave carries it)
                    bool overCave = s.Upper && Vector2.Distance(new Vector2(p.x, p.z), LipFlat) < 26f;
                    if (overCave) { wl = wr = 3.4f; }
                    float foam = si == 0 ? (1f - Mathf.InverseLerp(7f, 50f, run)) * 0.8f : 0f;
                    // where it meets the sea it fades into it
                    float alpha = Mathf.InverseLerp(0.05f, 0.5f, s.Level[i]) * 0.7f + 0.3f;
                    var col = new Color(foam, 1f, 0f, alpha);
                    Vector3 el = p - sideU * wl, er = p + sideU * wr;
                    // where the land never rises over it (a low bank), the edge dips into the ground instead of hanging in the air
                    if (!overCave) { el.y = Mathf.Min(el.y, L.AtWorld(el.x, el.z) - 0.1f); er.y = Mathf.Min(er.y, L.AtWorld(er.x, er.z) - 0.1f); }
                    int l = m.Add(el, Vector3.up, new Vector2(run, 0f), col), r = m.Add(er, Vector3.up, new Vector2(run, 1f), col);
                    if (pl >= 0) m.Quad(pl, l, r, pr);
                    pl = l; pr = r;
                }
                var go = PS2Spawn.Mesh(root, "Stream", m.Build("ch1_stream"), Vector3.zero, mat);
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                si++;
            }
            Falls(L, mat);
        }

        /// <summary>The waterfall: a sheet of water over the lip of the cliff, bowed out a little, into the pool; a ring of
        /// foam where it lands and a short run of water on the lip above.</summary>
        void Falls(Chapter1Gen.Land L, Material mat)
        {
            float ux = Chapter1Gen.FallsUX, uy = Chapter1Gen.FallsUY;
            Vector3 back = new Vector3(ux, 0f, -uy).normalized;            // up the stream, into the cliff (world)
            Vector3 across = Vector3.Cross(Vector3.up, back).normalized;
            Vector3 pool = new Vector3(Chapter1Gen.WorldX(Chapter1Gen.FallsX), PoolY, Chapter1Gen.WorldZ(Chapter1Gen.FallsY));
            // the lip: where the notch's ground stands, just behind the pool
            Vector3 lipXZ = pool + back * 11.5f;
            // the river above comes to the lip at its own level (the grotto under it: the ground there is the cave's floor)
            float lipY = L.AtWorld(lipXZ.x, lipXZ.z) + 0.25f;
            foreach (var us in Chapter1Gen.Streams) if (us.Upper && us.Level != null) lipY = us.Level[us.Level.Length - 1] - 0.22f;
            FallsTop = new Vector3(lipXZ.x, lipY, lipXZ.z); FallsFoot = pool;
            var m = new MeshBuilder();
            const int Rows = 14; const float Wd = 6.2f; // a broad, full sheet: the rock behind it hidden
            int pl = -1, pr = -1; float run = 0f; Vector3 last = FallsTop;
            for (int r = 0; r <= Rows; r++)
            {
                float t = r / (float)Rows;
                // it leaves the lip moving out and drops ever faster: a parabola, out from the face
                float out1 = 0.3f + 3.2f * Mathf.Sqrt(t) + 4f * t; // well out from the face: the cliff never in front of it
                Vector3 c = new Vector3(lipXZ.x, Mathf.Lerp(lipY, pool.y, t * t * 0.4f + t * 0.6f), lipXZ.z) - back * out1;
                if (r > 0) run += Vector3.Distance(c, last);
                last = c;
                float w = Wd * (1f + 0.35f * t);
                var col = new Color(Mathf.Lerp(0.2f, 0.8f, t), 0f, 1f, 1f);
                int a = m.Add(c - across * w, -back, new Vector2(run, 0f), col), bb = m.Add(c + across * w, -back, new Vector2(run, 1f), col);
                if (pl >= 0) m.Quad(pl, a, bb, pr);
                pl = a; pr = bb;
            }
            // a second, thinner sheet a little in front: the fall has some body
            pl = pr = -1; run = 0f; last = FallsTop;
            for (int r = 0; r <= Rows; r++)
            {
                float t = r / (float)Rows;
                float out1 = 0.7f + 3.4f * Mathf.Sqrt(t) + 4.2f * t;
                Vector3 c = new Vector3(lipXZ.x, Mathf.Lerp(lipY, pool.y, t * t * 0.4f + t * 0.6f), lipXZ.z) - back * out1;
                if (r > 0) run += Vector3.Distance(c, last);
                last = c;
                float w = Wd * 0.7f * (1f + 0.5f * t);
                var col = new Color(Mathf.Lerp(0.4f, 1f, t), 0f, 1f, 0.7f);
                int a = m.Add(c - across * w + Vector3.up * 0f, -back, new Vector2(run + 7f, 0f), col), bb = m.Add(c + across * w, -back, new Vector2(run + 7f, 1f), col);
                if (pl >= 0) m.Quad(pl, a, bb, pr);
                pl = a; pr = bb;
            }
            var fall = PS2Spawn.Mesh(root, "Waterfall", m.Build("ch1_falls"), Vector3.zero, mat);
            fall.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            // the pool: round, all foam where the fall lands, calmer to its rim (a stream's surface, flowing outwards)
            var p = new MeshBuilder();
            Vector3 land = pool + back * 6.8f;
            int ctr = p.Add(land + Vector3.up * 0.04f, Vector3.up, new Vector2(0f, 0.5f), new Color(1f, 1f, 0f, 1f));
            const int Seg = 24; const float Rad = 8.6f;
            int first = -1, prevV = -1;
            for (int sgi = 0; sgi <= Seg; sgi++)
            {
                float an = sgi / (float)Seg * Mathf.PI * 2f;
                Vector3 ed = new Vector3(Mathf.Cos(an), 0f, Mathf.Sin(an));
                Vector3 e = pool + ed * Shore(L, pool + Vector3.up * 0.04f, ed, 3f, Rad, 3f) + Vector3.up * 0.04f; // its rim under the bank all round (where the stream runs out of it, short: the stream takes it on at its level)
                e.y = Mathf.Min(e.y, L.AtWorld(e.x, e.z) - 0.1f); // where the ground falls away (the outlet), the rim runs down into it
                int v = p.Add(e, Vector3.up, new Vector2(Rad, sgi / (float)Seg), new Color(0.3f, 1f, 0f, 0.8f));
                if (prevV >= 0) p.Tri(ctr, prevV, v);
                if (first < 0) first = v;
                prevV = v;
            }
            var pg = PS2Spawn.Mesh(root, "FallsPool", p.Build("ch1_falls_pool"), Vector3.zero, mat);
            pg.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            // (the water on the lip is the river above, come down its valley from the mountains)
            Debug.Log($"[CH1] the waterfall: from {FallsTop.y:0.0} m to {pool.y:0.0} m ({FallsTop.y - pool.y:0.0} m), at {pool}");
        }
        /// <summary>The mountains and plains past the edge of the map, so the land never ends in the air.</summary>
        void Apron(Chapter1Gen.Land L)
        {
            float x0 = Chapter1Gen.WorldX(Chapter1Gen.PX0), x1 = Chapter1Gen.WorldX(Chapter1Gen.PX0 + Chapter1Gen.W - 1), z0 = Chapter1Gen.WorldZ(Chapter1Gen.PY0 + Chapter1Gen.H - 1), z1 = Chapter1Gen.WorldZ(Chapter1Gen.PY0);
            const float G = 128f; const int N = 14;
            var r = new Raw();
            float Y(float x, float z)
            {
                float cx = Mathf.Clamp(x, x0, x1), cz = Mathf.Clamp(z, z0, z1);
                float y = L.AtWorld(cx, cz), d = Mathf.Max(Mathf.Abs(x - cx), Mathf.Abs(z - cz));
                if (d <= 0f) return y;
                float coast = Chapter1Gen.WorldX(Chapter1Gen.CoastX(Chapter1Gen.PixelY(cz)));
                if (x > coast - 60f) return -8f;
                float west = Mathf.InverseLerp(400f, -1200f, x), north = z > z1 ? 1f : 0f;
                float big = Mathf.Max(west, north * 0.8f, 0.6f);
                float up = big * 190f * Mathf.SmoothStep(0f, 1f, d / 900f) * (0.45f + Chapter1Gen.Noise(x / 420f, z / 420f, 811)) + (Chapter1Gen.Noise(x / 170f, z / 170f, 821) - 0.5f) * 60f * big * Mathf.Min(1f, d / 250f);
                return Mathf.Max(6f, y + up);
            }
            int I0 = -N, I1 = Mathf.RoundToInt((x1 - x0) / G) + N, J0 = -N, J1 = Mathf.RoundToInt((z1 - z0) / G) + N;
            int IW = Mathf.RoundToInt((x1 - x0) / G), JW = Mathf.RoundToInt((z1 - z0) / G);
            for (int j = J0; j < J1; j++)
                for (int i = I0; i < I1; i++)
                {
                    if (i >= 0 && i < IW && j >= 0 && j < JW) continue;
                    float xa = x0 + i * G, xb = xa + G, za = z0 + j * G, zb = za + G;
                    Vector3 a = new Vector3(xa, Y(xa, zb), zb), b = new Vector3(xb, Y(xb, zb), zb), c = new Vector3(xa, Y(xa, za), za), d = new Vector3(xb, Y(xb, za), za);
                    if (a.y < -4f && b.y < -4f && c.y < -4f && d.y < -4f) continue;
                    float my = (a.y + d.y) * 0.5f, k = 0.92f + 0.16f * Chapter1Gen.Noise(xa / 90f, za / 90f, 831);
                    Color col = Color.Lerp(new Color(0.5f, 0.56f, 0.32f), new Color(0.3f, 0.38f, 0.25f), Mathf.InverseLerp(20f, 110f, my));
                    col = Color.Lerp(col, new Color(0.5f, 0.5f, 0.49f), Mathf.InverseLerp(190f, 290f, my)) * k;
                    r.Tri(a, b, d, col); r.Tri(a, d, c, col);
                }
            // forests of pines on the near side of those mountains (cones: they are only seen from afar)
            var rnd = new System.Random(919);
            float Rn(float a, float b2) => a + (float)rnd.NextDouble() * (b2 - a);
            for (int n = 0; n < 9000; n++)
            {
                float x = Rn(x0 - 900f, x1 + 900f), z = Rn(z0 - 900f, z1 + 900f);
                float cx = Mathf.Clamp(x, x0, x1), cz = Mathf.Clamp(z, z0, z1), dd = Mathf.Max(Mathf.Abs(x - cx), Mathf.Abs(z - cz));
                if (dd < 8f || Chapter1Gen.Noise(x / 260f, z / 260f, 841) < 0.35f) continue;
                float y = Y(x, z);
                if (y < 8f || y > 260f) continue;
                float tall = Rn(11f, 19f), rad = tall * Rn(0.24f, 0.32f), yaw = Rn(0f, 6.28f);
                Color c = new Color(0.2f, 0.32f, 0.2f) * Rn(0.8f, 1.1f); c.a = 1f;
                Vector3 top = new Vector3(x, y + tall, z);
                for (int q = 0; q < 4; q++)
                {
                    float a1 = yaw + q * 1.5708f, a2 = a1 + 1.5708f;
                    Vector3 p1 = new Vector3(x + Mathf.Cos(a1) * rad, y + tall * 0.18f, z + Mathf.Sin(a1) * rad), p2 = new Vector3(x + Mathf.Cos(a2) * rad, y + tall * 0.18f, z + Mathf.Sin(a2) * rad);
                    r.Tri(p1, top, p2, c * (0.85f + 0.1f * q));
                    r.Tri(p2, top, p1, c * (0.85f + 0.1f * q));
                }
            }
            var go = PS2Spawn.Mesh(root, "Beyond", r.Build("ch1_beyond"), Vector3.zero, leafMat);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    static class TextureRaw
    {
        /// <summary>Fills the first mip of a texture that has mips (the rest is worked out by Apply).</summary>
        public static void LoadRawTextureData0(this Texture2D t, byte[] rgb) => t.SetPixelData(rgb, 0);
    }
}
