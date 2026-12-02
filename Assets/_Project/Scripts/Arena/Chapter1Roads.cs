using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// What is built on chapter I's roads once the land is made:
    /// a bridge wherever a road crosses a stream (a gentle arch from bank to bank, high enough over the water: stone with
    /// low parapets on the main roads, timber with rails on the paths), and the paved road from the fishing port down the
    /// coast to Thebes (stone slabs laid over the dirt road). Both come from the same drawing of roads and streams, so
    /// every game online has them in the same places. The bridges are solid (men, horses and carts go over them).
    /// </summary>
    public class Chapter1Roads : MonoBehaviour
    {
        public static Chapter1Roads Instance { get; private set; }

        public class Bridge
        {
            public string Road;
            public bool Stone;
            public Vector3 Centre, From, To;
            public float Water, Deck, Span;
            public Transform Root;
        }
        public readonly List<Bridge> Bridges = new List<Bridge>();

        /// <summary>The paved road, in pieces (each drawn only near the players: far off, the land is coarser than it).</summary>
        class Piece { public GameObject Go; public Vector3 Centre; }
        readonly List<Piece> paved = new List<Piece>();
        public int PavedPieces => paved.Count;
        public float PavedLength { get; private set; }
        Fighter player;

        const float Clearance = 1.4f, PavedHalf = 2.3f, PavedShow = 250f;

        public static Chapter1Roads Attach(GameObject host, Fighter p)
        {
            var r = host.AddComponent<Chapter1Roads>();
            r.player = p;
            Instance = r;
            float t0 = Time.realtimeSinceStartup;
            r.MakeBridges();
            r.MakePaved();
            Debug.Log($"[CH1] roads: {r.Bridges.Count} bridges ({r.Bridges.FindAll(b => b.Stone).Count} of stone), the paved road {r.PavedLength:0} m in {r.paved.Count} pieces, made in {(Time.realtimeSinceStartup - t0) * 1000f:0} ms");
            return r;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var b in Bridges) if (b.Root != null) Destroy(b.Root.gameObject);
            foreach (var p in paved) if (p.Go != null) Destroy(p.Go);
        }

        static Vector3 World(float px, float py) => new Vector3(Chapter1Gen.WorldX(px), 0f, Chapter1Gen.WorldZ(py));
        static float H(Vector3 w) => Chapter1Land.HeightAt(w.x, w.z);

        // ------------------------------------------------------------------ bridges
        void MakeBridges()
        {
            Chapter1Land.Land.ToString(); // the land (and the streams' beds) made first
            foreach (var r in Chapter1Gen.Roads)
            {
                if (r.Hidden || r.Pts.Length < 4) continue;
                var line = Chapter1Gen.Line(r.Pts);
                foreach (var s in Chapter1Gen.Streams)
                {
                    if (s.Line == null || s.Level == null) continue;
                    // where along the road it is near the stream, and how near
                    int n = line.Count;
                    var near = new float[n]; var lvl = new float[n];
                    for (int i = 0; i < n; i++)
                    {
                        float best = 1e9f; int bq = 0;
                        for (int q = 0; q < s.Line.Count; q++)
                        {
                            float dx = s.Line[q][0] - line[i][0], dy = s.Line[q][1] - line[i][1];
                            if (dx > 6f || dx < -6f || dy > 6f || dy < -6f) continue;
                            float d = dx * dx + dy * dy;
                            if (d < best) { best = d; bq = q; }
                        }
                        near[i] = Mathf.Sqrt(best); lvl[i] = s.Level[bq];
                    }
                    for (int i = 0; i < n; i++)
                    {
                        if (near[i] > 2.6f) continue;
                        // one crossing: the run of points near the water; its middle is the nearest
                        int j = i; int c = i;
                        while (j + 1 < n && near[j + 1] <= 2.6f) { j++; if (near[j] < near[c]) c = j; }
                        Build(r, line, c, lvl[c]);
                        i = j + 4;
                    }
                }
            }
        }

        void Build(Chapter1Gen.Road r, List<float[]> line, int c, float water)
        {
            Vector3 centre = World(line[c][0], line[c][1]);
            centre.y = water;
            // two roads over the same ford (where they meet): one bridge
            foreach (var b in Bridges) if (new Vector2(b.Centre.x - centre.x, b.Centre.z - centre.z).magnitude < 36f) return;
            if (water < 0.3f) return; // the mouth, into the sea
            float top = water + Clearance;
            // out along the road to where the banks are as high as the deck would be (3 to 9 points, 12 to 36 m, each way)
            int a = c, z = c;
            for (int k = 1; k <= 9 && c - k >= 0; k++) { a = c - k; if (k >= 3 && H(World(line[a][0], line[a][1])) >= top - 0.2f) break; }
            for (int k = 1; k <= 9 && c + k < line.Count; k++) { z = c + k; if (k >= 3 && H(World(line[z][0], line[z][1])) >= top - 0.2f) break; }
            if (z - a < 4) return;
            // the deck: from the ground at one end to the ground at the other, arched up over the water
            var pts = new List<Vector3>();
            for (int k = a; k <= z; k++)
            {
                Vector3 p = World(line[k][0], line[k][1]);
                pts.Add(p);
                if (k < z) pts.Add(Vector3.Lerp(p, World(line[k + 1][0], line[k + 1][1]), 0.5f));
            }
            float hA = H(pts[0]), hB = H(pts[pts.Count - 1]);
            int mid = (c - a) * 2;
            float tc = mid / (float)(pts.Count - 1);
            float bump = Mathf.Max(0f, top - Mathf.Lerp(hA, hB, tc));
            for (int k = 0; k < pts.Count; k++)
            {
                float t = k / (float)(pts.Count - 1);
                // the arch peaks over the water, flat at the ends
                float u = t <= tc ? t / Mathf.Max(0.01f, tc) : (1f - t) / Mathf.Max(0.01f, 1f - tc);
                float y = Mathf.Lerp(hA, hB, t) + bump * Mathf.Sin(u * Mathf.PI * 0.5f);
                // never under the land it passes over (a bank, a bump)
                y = Mathf.Max(y, H(pts[k]) + 0.02f);
                var p = pts[k]; p.y = y; pts[k] = p;
            }
            // a ramp on the ground at each end, out along the road: the road runs straight onto the deck (no strip of grass)
            {
                Vector3 da = pts[0] - pts[1]; da.y = 0f; da.Normalize();
                Vector3 dz = pts[pts.Count - 1] - pts[pts.Count - 2]; dz.y = 0f; dz.Normalize();
                Vector3 ea = pts[0] + da * 4.5f, ez = pts[pts.Count - 1] + dz * 4.5f;
                ea.y = H(ea) + 0.03f; ez.y = H(ez) + 0.03f;
                pts.Insert(0, ea); pts.Add(ez);
                mid += 1;
            }
            var br = new Bridge { Road = r.Id, Stone = r.Main, Centre = new Vector3(centre.x, pts[mid].y, centre.z), From = pts[0], To = pts[pts.Count - 1], Water = water, Deck = pts[mid].y };
            br.Span = 0f; for (int k = 1; k < pts.Count; k++) br.Span += (pts[k] - pts[k - 1]).magnitude;
            br.Root = new GameObject("Bridge_" + r.Id + "_" + Bridges.Count).transform;
            if (br.Stone) StoneBridge(br, pts, mid); else WoodBridge(br, pts, mid);
            Bridges.Add(br);
        }

        static Quaternion Along(Vector3 a, Vector3 b) => Quaternion.LookRotation(b - a, Vector3.up);

        /// <summary>A plank of the deck between two points, its top on the line (solid to walk on).</summary>
        static GameObject Plank(Transform root, string name, Vector3 a, Vector3 b, float width, float thick, Material m)
        {
            float len = (b - a).magnitude + 0.06f;
            var q = Along(a, b);
            var go = PS2Spawn.Box(root, name, new Vector3(width, thick, len), (a + b) * 0.5f - q * Vector3.up * (thick * 0.5f), m, q);
            var col = go.AddComponent<BoxCollider>();
            col.center = Vector3.zero; col.size = new Vector3(width, thick, len);
            return go;
        }

        void StoneBridge(Bridge br, List<Vector3> pts, int mid)
        {
            var stone = PS2Materials.Get("bridge_stone", PS2Textures.Stone, new Color(0.74f, 0.7f, 0.64f));
            var dark = PS2Materials.Get("bridge_stone_dark", PS2Textures.Stone, new Color(0.55f, 0.52f, 0.48f));
            const float width = 6.4f; // a two-horse wagon and a man beside it
            for (int k = 1; k < pts.Count; k++)
            {
                Vector3 a = pts[k - 1], b = pts[k];
                Plank(br.Root, "Deck", a, b, width, 0.6f, stone);
                // the low parapets either side (the ends left open where the road comes onto it)
                if (k <= 2 || k >= pts.Count - 2) continue; // (the ramps on and off it stay open)
                Vector3 side = Vector3.Cross(Vector3.up, (b - a).normalized).normalized;
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 o = side * s * (width * 0.5f - 0.2f) + Vector3.up * 0.62f; // its top 0.6 m over the deck
                    Plank(br.Root, "Parapet", a + o, b + o, 0.4f, 0.64f, dark);
                }
            }
            // the piers down into the stream, either side of the water, and the arch's keystone face
            foreach (int k in new[] { Mathf.Max(1, mid - 2), Mathf.Min(pts.Count - 2, mid + 2) })
            {
                Vector3 p = pts[k];
                float low = br.Water - 1.4f, tall = p.y - 0.5f - low;
                if (tall < 0.5f) continue;
                Vector3 flat = pts[k + 1] - pts[k - 1]; flat.y = 0f;
                var q = Quaternion.LookRotation(flat.normalized, Vector3.up); // upright, not tilted with the deck
                var pier = PS2Spawn.Box(br.Root, "Pier", new Vector3(width - 0.4f, tall, 1.3f), new Vector3(p.x, low + tall * 0.5f, p.z), dark, q);
                pier.AddComponent<BoxCollider>();
            }
        }

        void WoodBridge(Bridge br, List<Vector3> pts, int mid)
        {
            var plank = PS2Materials.Get("bridge_plank", PS2Textures.Wood, new Color(0.6f, 0.46f, 0.32f));
            var beam = PS2Materials.Get("bridge_beam", PS2Textures.Wood, new Color(0.4f, 0.3f, 0.2f));
            const float width = 4.4f;
            for (int k = 1; k < pts.Count; k++)
            {
                Vector3 a = pts[k - 1], b = pts[k];
                Plank(br.Root, "Deck", a, b, width, 0.22f, plank);
                Vector3 side = Vector3.Cross(Vector3.up, (b - a).normalized).normalized;
                // the beams under the planks
                foreach (float s in new[] { -1f, 1f }) Plank(br.Root, "Beam", a + side * s * 1.7f - Vector3.up * 0.22f, b + side * s * 1.7f - Vector3.up * 0.22f, 0.25f, 0.25f, beam).GetComponent<Collider>().enabled = false;
                if (k <= 2 || k >= pts.Count - 2) continue; // (the ramps on and off it stay open)
                // the rails, on posts
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 o = side * s * (width * 0.5f - 0.08f);
                    PS2Spawn.Box(br.Root, "Post", new Vector3(0.12f, 1f, 0.12f), a + o + Vector3.up * 0.5f, beam, Along(a, b));
                    Plank(br.Root, "Rail", a + o + Vector3.up * 0.95f, b + o + Vector3.up * 0.95f, 0.1f, 0.1f, beam);
                }
            }
            // the trestles into the water
            for (int k = 2; k < pts.Count - 2; k += 2)
            {
                Vector3 p = pts[k];
                float low = br.Water - 1.2f, tall = p.y - 0.2f - low;
                if (tall < 0.4f) continue;
                Vector3 side = Vector3.Cross(Vector3.up, (pts[k + 1] - pts[k - 1]).normalized).normalized;
                foreach (float s in new[] { -1f, 1f })
                    PS2Spawn.Box(br.Root, "Trestle", new Vector3(0.22f, tall, 0.22f), p + side * s * 1.75f + Vector3.up * (low + tall * 0.5f - p.y), beam);
            }
        }

        // ------------------------------------------------------------------ the paved road, the port to Thebes
        /// <summary>The way it runs: the coast road from the port, the last of the middle road, the road into Thebes.</summary>
        /// <summary>Over a bridge (short of its ramps' far ends: the paving runs onto them).</summary>
        bool OnBridge(Vector3 p)
        {
            foreach (var b in Bridges)
            {
                float reach = Mathf.Max(Flat(b.From - b.Centre), Flat(b.To - b.Centre)) - 2.5f;
                if (Flat(p - b.Centre) < reach) return true;
            }
            return false;
        }
        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        List<Vector3> PavedWay()
        {
            var way = new List<Vector3>();
            void Add(string id, System.Func<float[], bool> keep)
            {
                foreach (var r in Chapter1Gen.Roads)
                {
                    if (r.Id != id) continue;
                    foreach (var p in Chapter1Gen.Line(r.Pts))
                    {
                        if (!keep(p)) continue;
                        var w = World(p[0], p[1]);
                        if (way.Count > 0 && (w - way[way.Count - 1]).sqrMagnitude < 0.25f) continue;
                        way.Add(w);
                    }
                }
            }
            Add("east", p => true);
            Add("center", p => p[1] >= 600f);
            Add("thebes", p => true);
            return way;
        }

        void MakePaved()
        {
            var way = PavedWay();
            if (way.Count < 2) return;
            // halve each step (2 m), so the slabs follow the ground closely
            var pts = new List<Vector3>();
            for (int i = 0; i < way.Count; i++) { pts.Add(way[i]); if (i + 1 < way.Count) pts.Add(Vector3.Lerp(way[i], way[i + 1], 0.5f)); }
            var mat = PS2Materials.Get("paved_road", PS2Textures.Stone, new Color(0.82f, 0.78f, 0.7f));
            var L = Chapter1Land.Land;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            float along = 0f;
            Vector3 chunkMid = Vector3.zero; int chunkN = 0;
            void Flush()
            {
                if (tris.Count == 0) { verts.Clear(); uvs.Clear(); chunkMid = Vector3.zero; chunkN = 0; return; }
                var m = new Mesh { name = "Paved" };
                m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0); m.RecalculateNormals(); m.RecalculateBounds();
                var go = new GameObject("PavedRoad");
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                paved.Add(new Piece { Go = go, Centre = chunkMid / Mathf.Max(1, chunkN) });
                verts.Clear(); uvs.Clear(); tris.Clear(); chunkMid = Vector3.zero; chunkN = 0;
            }
            bool open = false;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 p = pts[i];
                Vector3 fw = (pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)]); fw.y = 0f; fw.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, fw);
                // at a stream the bridge carries the road: the paving stops at its ends
                bool wet = OnBridge(p);
                if (i > 0) along += (p - pts[i - 1]).magnitude;
                if (wet) { if (open) Flush(); open = false; continue; }
                Vector3 l = p - side * PavedHalf, r = p + side * PavedHalf, m = p;
                l.y = H(l) + 0.07f; r.y = H(r) + 0.07f; m.y = H(m) + 0.09f;
                int v = verts.Count;
                verts.Add(l); verts.Add(m); verts.Add(r);
                float vv = along / 2.3f;
                uvs.Add(new Vector2(0f, vv)); uvs.Add(new Vector2(1f, vv)); uvs.Add(new Vector2(2f, vv));
                if (open)
                {
                    int u = v - 3;
                    tris.AddRange(new[] { u, v, u + 1, u + 1, v, v + 1, u + 1, v + 1, u + 2, u + 2, v + 1, v + 2 });
                    PavedLength += (p - pts[i - 1]).magnitude;
                }
                chunkMid += p; chunkN++;
                open = true;
                // a piece every 60 slabs (about 120 m), the last row shared with the next piece
                if (chunkN >= 60) { Flush(); verts.Add(l); verts.Add(m); verts.Add(r); uvs.Add(new Vector2(0f, vv)); uvs.Add(new Vector2(1f, vv)); uvs.Add(new Vector2(2f, vv)); chunkMid += p; chunkN = 1; }
            }
            Flush();
            Show(true);
        }

        float showT;
        void Update()
        {
            if ((showT -= Time.deltaTime) > 0f) return;
            showT = 0.5f;
            Show(false);
        }

        void Show(bool all)
        {
            if (player == null) return;
            Vector3 me = player.transform.position;
            foreach (var p in paved)
            {
                if (p.Go == null) continue;
                Vector3 d = p.Centre - me; d.y = 0f;
                bool on = Chapter1Foes.Inside == null && d.magnitude < PavedShow;
                if (p.Go.activeSelf != on) p.Go.SetActive(on);
            }
        }
    }
}
