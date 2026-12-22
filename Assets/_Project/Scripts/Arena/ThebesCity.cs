using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gladiator.Arena
{
    /// <summary>
    /// What men built in chapter II: the frontier wall of Boeotia seen from the south (its walk, the steps up at the tower,
    /// the gate, the grate over the river), the farm, Hermes' sanctuary, the burnt ruins, the Persians' posts and camp, and
    /// Thebes: its ring of walls with towers and four gates and a postern, its quarters of houses (packed for the people,
    /// with gardens for the nobles), the agora with its stoas, the market, the tavern of Ismenias (the group's hiding place),
    /// the armourer, the carpenter, the baths, the barracks, the jail, the temple of Artemis, the Cadmea on its hill and the
    /// temple of Apollo outside. All in boxes and gables (merged by kind and by part of the city, one collider each piece).
    /// </summary>
    public static partial class ThebesCity
    {
        public static Transform Root { get; private set; }
        /// <summary>A gate of the city's wall: its two leaves (on their hinges) and what bars the way while shut.</summary>
        public class GateRig
        {
            public string Id; public BoxCollider Col; public float Open;
            public readonly List<Transform> Hinges = new List<Transform>();
            public readonly List<Quaternion> Shut = new List<Quaternion>(), Opened = new List<Quaternion>();
        }
        public static readonly Dictionary<string, GateRig> Gates = new Dictionary<string, GateRig>();

        /// <summary>The gates swing open (or shut) a little more: <paramref name="secs"/> 0 at once.</summary>
        public static void SwingGates(bool open, float secs, float dt)
        {
            foreach (var r in Gates.Values)
            {
                float to = open ? 1f : 0f;
                r.Open = secs <= 0f ? to : Mathf.MoveTowards(r.Open, to, dt / secs);
                for (int i = 0; i < r.Hinges.Count; i++) if (r.Hinges[i] != null) r.Hinges[i].rotation = Quaternion.Slerp(r.Shut[i], r.Opened[i], Mathf.SmoothStep(0f, 1f, r.Open));
                if (r.Col != null) r.Col.enabled = r.Open < 0.5f;
            }
        }
        static Transform cols, models;
        public static readonly Dictionary<string, Vector3> Marks = new Dictionary<string, Vector3>();
        public static readonly Dictionary<string, Vector3> Faces = new Dictionary<string, Vector3>();
        /// <summary>Fires and braziers: who stands near one at night is seen from further off.</summary>
        public static readonly List<Vector3> Lights = new List<Vector3>();
        /// <summary>The camp fires on the ground (one can sit by them).</summary>
        public static readonly List<Vector3> Fires = new List<Vector3>();
        public static int Houses { get; private set; }
        /// <summary>The house door highest over its street (for the tests): how high, where, which way out.</summary>
        public static float SteepRise; public static Vector3 SteepDoor, SteepOut;
        /// <summary>The doors highest over their street (the door, the way out, the rise), the highest first.</summary>
        public static readonly List<(Vector3 door, Vector3 o, float rise)> SteepList = new List<(Vector3, Vector3, float)>();
        public static int Towers { get; private set; }
        static System.Random rng;

        class Kit { public MeshBuilder Stone = new MeshBuilder(), Plaster = new MeshBuilder(), Roof = new MeshBuilder(), Wood = new MeshBuilder(), Cloth = new MeshBuilder(), Dark = new MeshBuilder(), Iron = new MeshBuilder(), Pave = new MeshBuilder(), Fire = new MeshBuilder(); }
        static Kit k;
        static readonly Dictionary<int, Kit> chunks = new Dictionary<int, Kit>();

        static readonly Color WallStone = new Color(0.74f, 0.68f, 0.58f), Marble = new Color(0.9f, 0.88f, 0.82f), Timber = new Color(0.45f, 0.33f, 0.22f),
                              Tile = new Color(0.66f, 0.32f, 0.2f), Iron = new Color(0.22f, 0.2f, 0.19f), Door = new Color(0.32f, 0.22f, 0.14f), Hole = new Color(0.07f, 0.06f, 0.05f);
        static readonly Color[] Plasters = { new Color(0.9f, 0.87f, 0.8f), new Color(0.84f, 0.72f, 0.54f), new Color(0.86f, 0.75f, 0.66f), new Color(0.74f, 0.66f, 0.54f), new Color(0.92f, 0.9f, 0.86f) };

        public static void Build(Transform parent)
        {
            float t0 = Time.realtimeSinceStartup;
            Marks.Clear(); Faces.Clear(); Climbs.Clear(); Lights.Clear(); Fires.Clear(); chunks.Clear(); ClearTorches(); ThebesUses.Reset();
            Gates.Clear();
            Houses = 0; Towers = 0; SteepRise = 0f; SteepList.Clear();
            rng = new System.Random(1702);
            var go = new GameObject("ThebesCity"); go.transform.SetParent(parent, false); Root = go.transform;
            cols = new GameObject("Colliders").transform; cols.SetParent(Root, false);
            models = new GameObject("Models").transform; models.SetParent(Root, false);
            go.AddComponent<ThebesLamps>();
            k = new Kit();
            Boeotia(); Flush("boeotia");
            Messengers(); Flush("msgcamp");
            Farm(); Flush("farm");
            Hermes(); Flush("hermes");
            Ruins(); Flush("ruins");
            Post("post1", 1090f, 245f, 200f); Flush("post1");
            Post("post2", 1210f, 405f, 230f); Flush("post2");
            PersianCamp(); Flush("pcamp");
            Bridges(); Flush("bridges");
            Apollo(); Flush("apollo");
            CityWalls(); GateFloors(); Flush("citywalls");
            Agora(); Flush("agora");
            Market(); { var keep = rng; rng = new System.Random(622); CenterExtras(); rng = keep; } { var keep = rng; rng = new System.Random(624); MarketMore(); rng = keep; } Flush("market"); // (more in the agora and the market: their own dice)
            Tavern(); { var keep = rng; rng = new System.Random(612); Stable(); rng = new System.Random(613); TavernYard(); rng = keep; } Flush("tavern"); // (the stable its own dice: the rest as it was)
            Inns(); { var keep = rng; rng = new System.Random(614); InnsDress(); rng = keep; } Flush("inns"); // (dressed inside with their own dice)
            Workshops(); Flush("workshops");
            Baths(); Flush("baths");
            Artemis(); Flush("artemis");
            Barracks(); Flush("barracks");
            Jail(); Flush("jail");
            Cadmea(); { var keep = rng; rng = new System.Random(615); GreekTower(585f, 1010f, 0f, "g_ctower", new Color(0.62f, 0.16f, 0.12f)); rng = keep; } Flush("cadmea"); // (the tower with its own dice)
            Atagino(); Flush("atagino");
            Outskirts(); // (the outskirts: their own dice, the city's untouched)
            homeLots.Clear();
            float tp = t0; string times = "";
            void Lap(string what) { float n = Time.realtimeSinceStartup; times += $" {what} {(n - tp) * 1000f:0}"; tp = n; }
            Lap("public");
            { var keep = rng; PlanSites(); rng = keep; } // (where the two new works go: before the houses, which keep off them)
            Quarters(); Lap("quarters");
            BuildHomes(); Lap("homes");
            PlacedProps(); Lap("props");
            WorkshopGreens(); Lap("greens");
            PlazaSpots(); Lap("squares");
            BareGround(); Lap("bare");
            PaintedFloors(); Lap("floors");
            RoadTorches(); Lap("torches");
            BackWindowTorches(); WashingLines(); Lap("windows");
            foreach (var kv in chunks) { k = kv.Value; Flush("quarter" + kv.Key); }
            Lap("meshes"); Debug.Log("[TEB] the city's parts in ms:" + times);
            chunks.Clear();
            { var keep = rng; rng = new System.Random(660); NewSites(); rng = keep; Flush("sites"); } // (two more works, on ground left free: their own dice)
            { var keep = rng; rng = new System.Random(661); SlaveMarket(); rng = keep; Flush("slaves"); } // (the slave pen in the agora: its own dice)
            Debug.Log($"[TEB] the city built in {(Time.realtimeSinceStartup - t0):0.00} s: {Houses} houses, {Towers} towers, {cols.childCount} colliders, {Marks.Count} marks, {Lights.Count} fires");
        }

        static void Flush(string id)
        {
            void F(MeshBuilder b, string key, Texture2D tex, bool cullOff = false)
            {
                if (b.VertexCount == 0) return;
                var mat = Chapter1Land.Painted("teb_" + key + (cullOff ? "2" : ""), tex);
                if (cullOff) mat.SetFloat("_Cull", 0f);
                var go = PS2Spawn.Mesh(Root, id + "_" + key, b.Build(id + "_" + key), Vector3.zero, mat);
                go.GetComponent<MeshRenderer>().receiveShadows = true;
            }
            F(k.Stone, "stone", Chapter1Land.Grey(PS2Textures.Stone));
            F(k.Plaster, "plaster", Chapter1Land.Grey(PS2Textures.Sand));
            F(k.Roof, "roof", Chapter1Land.Grey(PS2Textures.Cloth), true);
            F(k.Wood, "wood", Chapter1Land.Grey(PS2Textures.Wood));
            F(k.Cloth, "cloth", Chapter1Land.Grey(PS2Textures.Cloth), true);
            F(k.Dark, "dark", Chapter1Land.Grey(PS2Textures.Sand));
            F(k.Iron, "iron", Chapter1Land.Grey(PS2Textures.Metal));
            if (k.Pave.VertexCount > 0)
            {
                var mat = Chapter1Land.Painted("teb_flags", Flagstones());
                var go = PS2Spawn.Mesh(Root, id + "_pave", k.Pave.Build(id + "_pave"), Vector3.zero, mat);
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            if (k.Fire.VertexCount > 0)
            {
                // the torches' flames: their own colour, unlit, no shadow
                var mat = Chapter1Land.Painted("teb_fire", PS2Textures.White, 0f);
                var go = PS2Spawn.Mesh(Root, id + "_fire", k.Fire.Build(id + "_fire"), Vector3.zero, mat);
                var r = go.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            }
            k = new Kit();
        }

        // ------------------------------------------------------------------ helpers
        static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        static Color J(Color c, float v = 0.06f) { float f = 1f + R(-v, v); return new Color(c.r * f, c.g * f, c.b * f, 1f); }
        static float G(float X, float Y) => ThebesGen.HeightAt(ThebesGen.WX(X), ThebesGen.WZ(Y));
        static Vector3 W(float X, float y, float Y) => new Vector3(ThebesGen.WX(X), y, ThebesGen.WZ(Y));
        /// <summary>The lowest and highest ground under a box on the plan (centre, half sizes, turned yaw degrees).</summary>
        static Vector2 Span(float X, float Y, float hw, float hd, float yaw = 0f)
        {
            float lo = 1e9f, hi = -1e9f;
            var q = Quaternion.Euler(0f, yaw, 0f);
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++)
                {
                    Vector3 o = q * new Vector3(a * hw, 0f, b * hd);
                    float g = G(X + o.x, Y - o.z);
                    lo = Mathf.Min(lo, g); hi = Mathf.Max(hi, g);
                }
            return new Vector2(lo, hi);
        }

        static void Box(MeshBuilder b, Vector3 c, Vector3 size, float yaw, Color col, float uv = 0.25f) => b.AddBox(c, size, Quaternion.Euler(0f, yaw, 0f), col, uv);
        static void BoxP(MeshBuilder b, Vector3 c, Vector3 size, Quaternion q, Color col, float uv = 0.25f) => b.AddBox(c, size, q, col, uv);
        static BoxCollider Col(Vector3 c, Vector3 size, float yaw = 0f) => PS2Spawn.BoxCollider(cols, c, size, Quaternion.Euler(0f, yaw, 0f));
        /// <summary>A solid box (drawn and bumped into).</summary>
        static void Solid(MeshBuilder b, Vector3 c, Vector3 size, float yaw, Color col, float uv = 0.25f) { Box(b, c, size, yaw, col, uv); Col(c, size, yaw); }

        /// <summary>A flat face (any number of points, a fan) facing <paramref name="outward"/>.</summary>
        static void Face(MeshBuilder b, Color c, Vector3 outward, params Vector3[] p)
        {
            Vector3 n = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized;
            if (Vector3.Dot(n, outward) < 0f) { System.Array.Reverse(p); n = -n; }
            int s = b.VertexCount;
            foreach (var v in p) b.Add(v, n, new Vector2((v.x + v.z) * 0.25f, v.y * 0.25f), c);
            for (int i = 1; i + 1 < p.Length; i++) b.Tri(s, s + i, s + i + 1);
        }

        /// <summary>A pitched roof: eaves at <paramref name="eave"/> (world, the centre), the ridge along local x.</summary>
        static void Gable(MeshBuilder b, Vector3 eave, float w, float d, float rise, float yaw, Color c, float over = 0.5f)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            float W2 = w * 0.5f + over, D2 = d * 0.5f + over;
            Vector3 P(float x, float y, float z) => eave + q * new Vector3(x, y, z);
            Vector3 fl = P(-W2, 0f, D2), fr = P(W2, 0f, D2), bl = P(-W2, 0f, -D2), br = P(W2, 0f, -D2), rl = P(-W2, rise, 0f), rr = P(W2, rise, 0f);
            Face(b, c, q * new Vector3(0f, 1f, 1f), fl, fr, rr, rl);
            Face(b, c * 0.92f, q * new Vector3(0f, 1f, -1f), bl, br, rr, rl);
            Face(b, c * 0.8f, q * Vector3.right, fr, br, rr);
            Face(b, c * 0.8f, q * Vector3.left, fl, bl, rl);
            Face(b, c * 0.6f, Vector3.down, fl, fr, br, bl);
            // its two slopes solid (one jumping onto a roof stands on its tiles): a thin slab under each
            if (w < 1.5f) return;
            float len = Mathf.Sqrt(D2 * D2 + rise * rise), a = Mathf.Atan2(rise, D2) * Mathf.Rad2Deg, t = 0.3f;
            foreach (float s in new[] { 1f, -1f })
            {
                var qs = q * Quaternion.Euler(s * a, 0f, 0f);
                Vector3 n = qs * Vector3.up, mid = P(0f, rise * 0.5f, s * D2 * 0.5f) - n * (t * 0.5f);
                PS2Spawn.BoxCollider(cols, mid, new Vector3(W2 * 2f, t, len), qs);
            }
        }

        /// <summary>A round column (eight sides) with its base and capital.</summary>
        static void Column(MeshBuilder b, Vector3 foot, float rad, float tall, Color c)
        {
            b.AddBox(foot + Vector3.up * 0.12f, new Vector3(rad * 2.6f, 0.24f, rad * 2.6f), Quaternion.identity, c);
            var rings = new List<MeshBuilder.Ring> { new MeshBuilder.Ring(rad, 0.2f, 1f, 0f), new MeshBuilder.Ring(rad * 0.86f, tall - 0.3f, 1f, 0f) };
            b.AddLathe(rings, 8, foot, c);
            b.AddBox(foot + Vector3.up * (tall - 0.15f), new Vector3(rad * 2.7f, 0.3f, rad * 2.7f), Quaternion.identity, c);
            Col(foot + Vector3.up * tall * 0.5f, new Vector3(rad * 1.9f, tall, rad * 1.9f));
        }

        static void Mark(string id, float X, float Y, float up = 0.1f, Vector3? face = null)
        {
            Marks[id] = W(X, G(X, Y) + up, Y);
            if (face.HasValue) Faces[id] = face.Value;
        }

        static GameObject Model(string name, float X, float Y, float tall, float yaw, Color? tint = null, float? y = null)
            => ModelProps.Spawn(models, name, W(X, y ?? G(X, Y) - 0.05f, Y), tall, yaw, tint);

        /// <summary>The map's trees and things put by hand (the editor's): each its model where it was put; the fires with their light.</summary>
        /// <summary>The oak's planter: its radius as a share of the tree's height.</summary>
        public const float OakPlanter = 0.3f;

        static void PlacedProps()
        {
            var ps = ThebesMapFile.Props;
            if (ps == null || ps.Count == 0) return;
            int n = 0;
            var keep = k; k = new Kit(); // the stalls put by hand go into a mesh of their own
            foreach (var p in ps)
            {
                if (InSite(p.x, p.y, 0.5f)) continue; // (a work going up there now)
                if (p.kind == "brasero" || p.kind == "fogata") { Brazier(p.x, p.y, p.kind == "fogata"); n++; continue; }
                if (ThebesMapFile.IsStall(p.kind)) { Stall(p.x, p.y, p.yaw, TradeOf(p.kind), "pstall" + n); n++; continue; }
                if (ThebesProps.Has(p.kind))
                {
                    var pos = W(p.x, G(p.x, p.y) - 0.03f, p.y);
                    ThebesProps.Build(models, p.kind, pos, p.tall, p.yaw); n++;
                    if (ThebesProps.Lit(p.kind, out var fl, out float fs, out float fr, out float fi)) { float sc = p.tall / ThebesProps.Tall(p.kind); Flame(pos + Quaternion.Euler(0f, p.yaw, 0f) * (fl * sc), fs * sc, fr, fi); }
                    continue;
                }
                bool tree = ThebesMapFile.IsTree(p.kind) || p.kind == "grass_tuft";
                var at = tree ? ThebesGen.At(p.x, p.y, -0.15f) : W(p.x, G(p.x, p.y) - 0.05f, p.y);
                if (ModelProps.Spawn(models, p.kind, at, p.tall, p.yaw, null, p.kind != "grass_tuft", tree ? 0.006f : 0.012f) != null) n++;
                // the oak stands in a round stone planter (its grassy foot set apart from the street's ground)
                if (p.kind == "oak_tree") ThebesProps.Planter(models, W(p.x, G(p.x, p.y) - 0.03f, p.y), p.tall * OakPlanter);
            }
            Flush("placedstalls"); k = keep;
            Debug.Log($"[TEB] props: {n} of {ps.Count} put by hand");
        }

        /// <summary>A small fire (a torch's, a lamp's): two crossed flames that flicker, its light.</summary>
        static void Flame(Vector3 at, float size, float range, float intensity)
        {
            var fl = PS2Materials.Flat(new Color(1f, 0.62f, 0.2f), 0.3f);
            var go = new GameObject("Flames"); go.transform.SetParent(models, false); go.transform.position = at;
            // a tongue of fire: crossed orange blades narrowing up, a yellow core through them
            var core = PS2Materials.Flat(new Color(1f, 0.9f, 0.45f), 0.3f); var tip = PS2Materials.Flat(new Color(0.95f, 0.42f, 0.12f), 0.3f);
            for (int i = 0; i < 3; i++)
            {
                var q = Quaternion.Euler(0f, i * 60f, 0f);
                PS2Spawn.Box(go.transform, "Flame", new Vector3(size * 0.55f, size * 0.8f, 0.02f), Vector3.up * size * 0.4f, fl, q);
                PS2Spawn.Box(go.transform, "Flame", new Vector3(size * 0.3f, size * 0.55f, 0.02f), Vector3.up * size * 1.0f, tip, q * Quaternion.Euler(0f, 0f, 8f));
                PS2Spawn.Box(go.transform, "Flame", new Vector3(size * 0.28f, size * 0.5f, size * 0.12f), Vector3.up * size * 0.32f, core, q);
            }
            // its light: lent at night by the lamps' pool (the nearest torches get one)
            var fk = go.AddComponent<TorchFlicker>(); fk.Flame = go.transform;
            ThebesLamps.Spots.Add(new ThebesLamps.Spot { At = at + Vector3.up * (size + 0.25f), Range = range, Intensity = intensity });
            Torches.Add(at); Lights.Add(at);
        }

        /// <summary>A fire in a bronze brazier (or a camp fire on the ground): its light, its flames.</summary>
        static void Brazier(float X, float Y, bool ground = false, float? y = null, float range = 11f)
        {
            float gy = y ?? G(X, Y);
            float top = ground ? gy + 0.2f : gy + 1.25f;
            if (ground) Model("campfire", X, Y, 0.8f, R(0f, 360f), null, gy);
            else Model("bronze_brazier", X, Y, 1.3f, 0f, null, gy);
            var fl = PS2Materials.Flat(new Color(1f, 0.6f, 0.18f), 0.3f);
            var go = new GameObject("Flames"); go.transform.SetParent(models, false); go.transform.position = W(X, top, Y);
            for (int i = 0; i < 2; i++) PS2Spawn.Box(go.transform, "Flame", new Vector3(0.55f, 0.75f, 0.06f), Vector3.up * 0.35f, fl, Quaternion.Euler(0f, 45f + i * 90f, 0f));
            var l = new GameObject("Fire").AddComponent<Light>();
            l.transform.SetParent(models, false); l.transform.position = W(X, top + 0.8f, Y);
            l.type = LightType.Point; l.range = range; l.intensity = 1.6f; l.color = new Color(1f, 0.62f, 0.3f); l.shadows = LightShadows.None;
            var fk = l.gameObject.AddComponent<TorchFlicker>(); fk.Light = l; fk.BaseIntensity = 1.6f; fk.Flame = go.transform;
            Lights.Add(W(X, gy, Y));
            if (ground) Fires.Add(W(X, gy, Y));
        }

        /// <summary>Ground paved with slabs over a rectangle of the plan (following the ground).</summary>
        static void Pave(float X0, float Y0, float X1, float Y1, Color c, float up = 0.1f, float step = 4f)
        {
            // (step: the grid that follows the ground)
            int nx = Mathf.Max(1, Mathf.CeilToInt((X1 - X0) / step)), ny = Mathf.Max(1, Mathf.CeilToInt((Y1 - Y0) / step));
            int s = k.Pave.VertexCount;
            for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float X = Mathf.Lerp(X0, X1, i / (float)nx), Y = Mathf.Lerp(Y0, Y1, j / (float)ny);
                    k.Pave.Add(W(X, G(X, Y) + up, Y), Vector3.up, new Vector2(X / 3f, Y / 3f), J(c, 0.04f));
                }
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = s + j * (nx + 1) + i;
                    k.Pave.Quad(a, a + 1, a + nx + 2, a + nx + 1);
                }
        }

        /// <summary>The slabs' picture (grey, the colour from the vertices): flagstones of uneven size and shape, each its own
        /// shade and a little worn, the joints dark between; it repeats without a seam (the stones are cells round points
        /// scattered on a torus).</summary>
        static Texture2D flagTex;
        static Texture2D Flagstones()
        {
            if (flagTex != null) return flagTex;
            const int S = 128, N = 11;
            var dice = new System.Random(4321);
            var pts = new Vector2[N]; var shade = new float[N];
            for (int i = 0; i < N; i++) { pts[i] = new Vector2((float)dice.NextDouble() * S, (float)dice.NextDouble() * S); shade[i] = 0.82f + 0.26f * (float)dice.NextDouble(); }
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    // a wobble on where one stands, so the joints are not straight
                    const float T = Mathf.PI * 2f / S; // (all of it periodic: no seam)
                    float wx = x + 2.2f * Mathf.Sin(T * 2f * y) + 1.4f * Mathf.Sin(T * 3f * (x + y)), wy = y + 2.2f * Mathf.Sin(T * 2f * x) + 1.4f * Mathf.Cos(T * 3f * (x - y));
                    float d1 = 1e9f, d2 = 1e9f; int near = 0;
                    for (int i = 0; i < N; i++)
                    {
                        float dx = Mathf.Abs(wx - pts[i].x); dx = Mathf.Min(dx, S - dx);
                        float dy = Mathf.Abs(wy - pts[i].y); dy = Mathf.Min(dy, S - dy);
                        float dd = Mathf.Sqrt(dx * dx + dy * dy);
                        if (dd < d1) { d2 = d1; d1 = dd; near = i; } else if (dd < d2) d2 = dd;
                    }
                    float edge = d2 - d1, v;
                    if (edge < 1.5f) v = 0.5f + 0.08f * edge;
                    else
                    {
                        float n = 0.5f + 0.25f * Mathf.Sin(T * 5f * x + near) * Mathf.Sin(T * 4f * y + near * 2f) + 0.2f * Mathf.Sin(T * 13f * (x + y) + near) * Mathf.Sin(T * 9f * (x - y));
                        v = shade[near] * (0.8f + 0.3f * n) * (edge < 3f ? 0.92f : 1f);
                    }
                    byte b = (byte)Mathf.Clamp(v * 215f, 0f, 255f);
                    px[y * S + x] = new Color32(b, b, b, 255);
                }
            flagTex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "teb_flagstones", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontUnloadUnusedAsset };
            flagTex.SetPixels32(px); flagTex.Apply(true);
            return flagTex;
        }

        /// <summary>The door's place along a house's front: on the side where the street is higher (fewer steps up to it).</summary>
        static float DoorX(float X, float Y, float yaw, float w, float d)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = W(X, 0f, Y), l = c + q * new Vector3(-w * 0.22f, 0f, d * 0.5f + 0.8f), r = c + q * new Vector3(w * 0.22f, 0f, d * 0.5f + 0.8f);
            return ThebesGen.HeightAt(l.x, l.z) > ThebesGen.HeightAt(r.x, r.z) ? -w * 0.22f : w * 0.22f;
        }

        /// <summary>A house's floor: at the street's height before its door (on a slope the back sinks into the ground),
        /// never buried past the windows. <paramref name="gF"/>: the street's ground before the door.</summary>
        static float Floor(float X, float Y, float yaw, float w, float d, float h, float dx, out float gF)
        {
            var sp = Span(X, Y, w * 0.5f, d * 0.5f, yaw);
            Vector3 fr = W(X, 0f, Y) + Quaternion.Euler(0f, yaw, 0f) * new Vector3(dx, 0f, d * 0.5f + 0.8f);
            gF = ThebesGen.HeightAt(fr.x, fr.z);
            return Mathf.Max(Mathf.Min(sp.y, gF + 0.2f), sp.y - (h - 2.2f)) + 0.35f;
        }

        const float StepRise = 0.25f, StepRun = 0.38f;
        static readonly Color PathStone = new Color(0.72f, 0.68f, 0.6f);
        /// <summary>For the next house: how far before its front the street's paving begins (a path of flagstones to it).</summary>
        static float WalkTo;

        /// <summary>How far before its front a house's steps reach (0: none), whichever door it gets.</summary>
        static float StairRun(float X, float Y, float yaw, float w, float d, float h)
        {
            float run = 0f;
            foreach (float dx in new[] { 0f, DoorX(X, Y, yaw, w, d) })
            {
                float rise = Floor(X, Y, yaw, w, d, h, dx, out float gF) - gF;
                run = Mathf.Max(run, Mathf.Min(8, Mathf.FloorToInt(rise / StepRise)) * StepRun);
            }
            return run > 0f ? run + 0.3f : 0f;
        }

        // ------------------------------------------------------------------ a house
        enum Kind { Common, Small, Noble }

        /// <summary>A house of the city: a stone footing, plastered walls, a tiled roof (or a flat one), a door to the street,
        /// small windows; the bigger ones round a courtyard. <paramref name="yaw"/>: where the door looks (0 north).</summary>
        /// <summary>The next house is left hollow (its walls and inside built after: the barracks' halls); the same throws of
        /// the city's dice as a full one. What it leaves for the inside: its floor, its door's place, its plaster.</summary>
        static bool hollow;
        static float hollowFoot, hollowDx; static Color hollowWall;

        static void House(Kit kit, float X, float Y, float yaw, float w, float d, float h, Kind kind)
        {
            if (capture) Placed.Add(Rec(X, Y, yaw, w, d, h, kind == Kind.Small ? "chica" : kind == Kind.Noble ? "noble" : "comun"));
            var sp = Span(X, Y, w * 0.5f, d * 0.5f, yaw);
            Color wall = J(Plasters[rng.Next(Plasters.Length)], 0.05f);
            if (kind == Kind.Small) wall = J(Color.Lerp(wall, new Color(0.66f, 0.56f, 0.44f), 0.5f), 0.06f);
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = W(X, 0f, Y);
            Vector3 L(float x, float y, float z) { var v = c + q * new Vector3(x, 0f, z); v.y = y; return v; }
            // the floor at the street's height before the door (on a slope the back sinks into the ground), never buried past the windows
            bool court = kind == Kind.Noble || (kind == Kind.Common && w > 12.2f && d > 10.2f && rng.NextDouble() < 0.5);
            float dx = court ? 0f : DoorX(X, Y, yaw, w, d); // the door: on the street's higher side
            NoteDoor(X, Y, yaw, d, dx);
            float foot = Floor(X, Y, yaw, w, d, h, dx, out float gF), lo = sp.x - 0.8f;
            Color tile = J(Tile, 0.08f);
            var hr = HouseDice(X, Y); // (its own dice, for its looks: the city's untouched)
            tile = Weathered(tile, (float)hr.NextDouble());
            int stairSide = 0;
            if (!court)
            {
                Box(kit.Stone, L(0f, (lo + foot) * 0.5f, 0f), new Vector3(w + 0.3f, foot - lo, d + 0.3f), yaw, J(WallStone * 0.85f));
                if (!hollow)
                {
                    Box(kit.Plaster, L(0f, foot + h * 0.5f, 0f), new Vector3(w, h, d), yaw, wall);
                    Col(L(0f, (lo + foot + h) * 0.5f, 0f), new Vector3(w + 0.3f, foot + h - lo, d + 0.3f), yaw);
                }
                else { Col(L(0f, (lo + foot) * 0.5f, 0f), new Vector3(w + 0.3f, foot - lo, d + 0.3f), yaw); hollowFoot = foot; hollowDx = dx; hollowWall = wall; }
                bool flat = kind == Kind.Small && rng.NextDouble() < 0.45 || rng.NextDouble() < 0.12;
                if (flat)
                {
                    // a flat roof, a low parapet, sometimes an awning
                    Box(kit.Plaster, L(0f, foot + h + 0.2f, 0f), new Vector3(w + 0.2f, 0.4f, d + 0.2f), yaw, wall * 0.95f);
                    Box(kit.Wood, L(0f, foot + h + 0.45f, 0f), new Vector3(w - 0.2f, 0.12f, d - 0.2f), yaw, J(Timber * 1.1f));
                    Col(L(0f, foot + h + 0.255f, 0f), new Vector3(w + 0.2f, 0.51f, d + 0.2f), yaw); // (one walks on it: the stairs go up)
                }
                else Gable(kit.Roof, L(0f, foot + h, 0f), w, d, d * 0.22f, yaw, tile);
                stairSide = HouseLooks(kit, hr, X, Y, yaw, w, d, h, foot, dx, wall, tile, flat);
                if (!flat) Chimney(kit, X, Y, yaw, w, d, h, foot, wall); // (a hash of its place: no draw from the city's dice)
            }
            else
            {
                // round a courtyard: the back wing, two side wings, the wall to the street with the door
                float back = Mathf.Min(6f, d * 0.4f), side = Mathf.Min(4.5f, w * 0.28f), inner = d - back;
                Box(kit.Stone, L(0f, (lo + foot) * 0.5f, 0f), new Vector3(w + 0.3f, foot - lo, d + 0.3f), yaw, J(WallStone * 0.85f));
                Box(kit.Plaster, L(0f, foot + h * 0.5f, -d * 0.5f + back * 0.5f), new Vector3(w, h, back), yaw, wall);
                Col(L(0f, (lo + foot + h) * 0.5f, -d * 0.5f + back * 0.5f), new Vector3(w, foot + h - lo, back), yaw);
                Gable(kit.Roof, L(0f, foot + h, -d * 0.5f + back * 0.5f), w, back, back * 0.3f, yaw, tile);
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 m = L(s * (w * 0.5f - side * 0.5f), foot + (h - 0.8f) * 0.5f, back * 0.5f);
                    Box(kit.Plaster, m, new Vector3(side, h - 0.8f, inner), yaw, wall * 0.97f);
                    Col(L(s * (w * 0.5f - side * 0.5f), (lo + foot + h - 0.8f) * 0.5f, back * 0.5f), new Vector3(side, foot + h - 0.8f - lo, inner), yaw);
                    Gable(kit.Roof, L(s * (w * 0.5f - side * 0.5f), foot + h - 0.8f, back * 0.5f), inner, side, side * 0.3f, yaw + 90f, tile * 0.95f);
                }
                float open = w - side * 2f;
                Box(kit.Plaster, L(0f, foot + 1.5f, d * 0.5f - 0.3f), new Vector3(open, 3f, 0.6f), yaw, wall);
                Col(L(0f, (lo + foot + 3f) * 0.5f, d * 0.5f - 0.3f), new Vector3(open, foot + 3f - lo, 0.6f), yaw);
                // the courtyard: a well, a tree, columns along the back for the nobles
                Box(kit.Stone, L(0f, foot + 0.02f, back * 0.5f), new Vector3(open, 0.1f, inner - 0.6f), yaw, J(new Color(0.7f, 0.66f, 0.58f)));
                if (kind == Kind.Noble)
                {
                    for (int i = 0; i < 4; i++) Column(kit.Stone, L(-open * 0.5f + open * (i + 0.5f) / 4f, foot, -d * 0.5f + back + 1.2f), 0.22f, h - 0.3f, Marble);
                    var tq = c + q * new Vector3(open * 0.25f, 0f, back * 0.5f + 1f);
                    ThebesLand.Tree(rng.NextDouble() < 0.5 ? "olive_tree" : "cypress_tree", ThebesGen.PX(tq.x), ThebesGen.PY(tq.z), R(4f, 7f));
                }
                else Box(kit.Stone, L(open * 0.2f, foot + 0.4f, back * 0.5f + 1f), new Vector3(1.2f, 0.8f, 1.2f), yaw, J(WallStone));
            }
            // the door to the street, windows
            if (!court) rng.NextDouble(); // (the draw the door's place once took: the rest of the city as it was)
            { var dc = J(Door, 0.1f); if (!hollow) Box(kit.Dark, L(dx, foot + 1.1f, d * 0.5f + 0.04f), new Vector3(1.3f, 2.2f, 0.1f), yaw, dc); }
            Box(kit.Wood, L(dx, foot + 2.3f, d * 0.5f + 0.08f), new Vector3(1.7f, 0.18f, 0.14f), yaw, J(Timber));
            DoorTorch(kit, c, yaw, w, d * 0.5f, dx, foot, kind == Kind.Noble, kind == Kind.Noble ? 1.4f : 1.15f); // a torch by the door (two at a noble's)
            // still above the street: steps down from the door
            {
                float rise = foot - gF;
                if (rise > SteepRise) { SteepRise = rise; SteepDoor = L(dx, gF, d * 0.5f); SteepOut = q * Vector3.forward; }
                if (rise > 0.4f) { SteepList.Add((L(dx, gF, d * 0.5f), q * Vector3.forward, rise)); SteepList.Sort((p, o) => o.rise.CompareTo(p.rise)); if (SteepList.Count > 8) SteepList.RemoveAt(8); }
                int nst = Mathf.Min(8, Mathf.FloorToInt(rise / StepRise));
                Color sc = J(WallStone * 0.95f);
                float zEnd = d * 0.5f + 0.15f;
                for (int s = 0; s < nst; s++)
                {
                    float z = d * 0.5f + 0.35f + s * StepRun, top = foot - (s + 1) * StepRise;
                    Vector3 at = L(dx, 0f, z);
                    float g = ThebesGen.HeightAt(at.x, at.z); // each step on the ground under it
                    if (top < g + 0.05f) break;
                    Solid(kit.Stone, L(dx, (top + g - 0.4f) * 0.5f, z), new Vector3(1.9f, top - g + 0.4f, StepRun + 0.02f), yaw, sc);
                    zEnd = z + StepRun * 0.5f;
                }
                // a path of flagstones from the steps (or the door) to the street, on the ground
                for (float z = zEnd; z < d * 0.5f + WalkTo - 0.2f; z += 0.8f)
                {
                    float len = Mathf.Min(0.8f, d * 0.5f + WalkTo - z);
                    Vector3 at = L(dx, 0f, z + len * 0.5f);
                    float g = ThebesGen.HeightAt(at.x, at.z);
                    Box(kit.Stone, L(dx, g - 0.14f, z + len * 0.5f), new Vector3(1.7f, 0.5f, len + 0.02f), yaw, J(PathStone, 0.04f));
                }
                WalkTo = 0f;
            }
            if (!court)
            {
                int nwin = w > 9f ? 2 : 1;
                bool backTorch = false;
                for (int i = 0; i < nwin; i++)
                {
                    float wx = nwin == 1 ? (dx > 0f ? -w * 0.28f : w * 0.28f) : (i == 0 ? -w * 0.33f : w * 0.33f);
                    if (Mathf.Abs(wx - dx) < 1.4f) continue;
                    float wy = foot + Mathf.Min(2.4f, h - 1f);
                    Window(kit, c, yaw, wx, wy, d * 0.5f);
                    Window(kit, c, yaw + 180f, wx, wy, d * 0.5f); // the back's (seen from behind: the same place along it)
                    if (!backTorch) { BackWindows.Add((c, yaw + 180f, wx, wy, d * 0.5f, w)); backTorch = true; }
                }
                if (h > 5.6f) Window(kit, c, yaw, 0f, foot + h - 1.2f, d * 0.5f);
                // the sides: one window (two on a long side), a torch beside one if the side looks onto open ground
                {
                    float wy = foot + Mathf.Min(2.4f, h - 1f);
                    int ns = d > 8.2f ? 2 : 1;
                    foreach (float sy in new[] { 90f, -90f })
                        if ((sy > 0f ? 1 : -1) != stairSide)
                        for (int i = 0; i < ns; i++)
                        {
                            float sx = ns == 1 ? 0f : (i == 0 ? -d * 0.25f : d * 0.25f);
                            float ss = sy > 0f ? 1f : -1f; var pv = c + q * new Vector3(ss * (w * 0.5f + 0.6f), 0f, -ss * sx);
                            if (OtherHouse(ThebesGen.PX(pv.x), ThebesGen.PY(pv.z), X, Y)) continue; // (against a neighbour: no window)
                            Window(kit, c, yaw + sy, sx, wy, w * 0.5f);
                            if (i == 0) BackWindows.Add((c, yaw + sy, sx, wy, w * 0.5f, d));
                        }
                }
            }
            Houses++;
        }

        /// <summary>A temple: three steps, columns all round, the cella, the entablature and a pitched roof with its pediments.</summary>
        static void Temple(float X, float Y, float yaw, float w, float d, int colsW, int colsD, float tall, Color stone)
        {
            var sp = Span(X, Y, w * 0.5f + 1.5f, d * 0.5f + 1.5f, yaw);
            float y0 = sp.y + 0.1f, lo = sp.x - 1f;
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = W(X, 0f, Y);
            Vector3 L(float x, float y, float z) { var v = c + q * new Vector3(x, 0f, z); v.y = y; return v; }
            for (int s = 0; s < 3; s++)
            {
                float grow = (2 - s) * 0.9f;
                float top = y0 + (s + 1) * 0.38f;
                Box(k.Stone, L(0f, (lo + top) * 0.5f, 0f), new Vector3(w + grow * 2f, top - lo, d + grow * 2f), yaw, J(stone * 0.95f));
            }
            float floor = y0 + 1.14f;
            // the steps: solid, and walked up in front as a slope
            Col(L(0f, (lo + floor) * 0.5f, 0f), new Vector3(w + 3.6f, floor - lo, d + 3.6f), yaw);
            { Vector3 f0 = L(0f, 0f, d * 0.5f + 4.6f); f0.y = ThebesGen.HeightAt(f0.x, f0.z); Ramp(f0, L(0f, floor, d * 0.5f + 0.2f), w * 0.6f); }
            for (int i = 0; i < colsW; i++)
                foreach (float s in new[] { -1f, 1f })
                    Column(k.Stone, L(-w * 0.5f + 0.9f + (w - 1.8f) * i / (colsW - 1), floor, s * (d * 0.5f - 0.9f)), 0.42f, tall, J(stone, 0.03f));
            for (int i = 1; i + 1 < colsD; i++)
                foreach (float s in new[] { -1f, 1f })
                    Column(k.Stone, L(s * (w * 0.5f - 0.9f), floor, -d * 0.5f + 0.9f + (d - 1.8f) * i / (colsD - 1)), 0.42f, tall, J(stone, 0.03f));
            // the cella: walls with its door to the front (+z)
            float cw = w - 5f, cd = d - 7f;
            Solid(k.Plaster, L(0f, floor + tall * 0.5f, -cd * 0.5f + 0.3f), new Vector3(cw, tall, 0.6f), yaw, J(stone * 0.97f));
            foreach (float s in new[] { -1f, 1f }) Solid(k.Plaster, L(s * cw * 0.5f, floor + tall * 0.5f, 0f), new Vector3(0.6f, tall, cd), yaw, J(stone * 0.97f));
            foreach (float s in new[] { -1f, 1f }) Solid(k.Plaster, L(s * (cw * 0.25f + 1f), floor + tall * 0.5f, cd * 0.5f), new Vector3(cw * 0.5f - 2f, tall, 0.6f), yaw, J(stone * 0.97f));
            Box(k.Dark, L(0f, floor + 0.05f, 0f), new Vector3(cw - 0.6f, 0.08f, cd - 0.6f), yaw, new Color(0.36f, 0.32f, 0.28f));
            // the entablature, the roof
            Box(k.Stone, L(0f, floor + tall + 0.5f, 0f), new Vector3(w - 0.4f, 1f, d - 0.4f), yaw, J(stone));
            Box(k.Plaster, L(0f, floor + tall + 1.15f, 0f), new Vector3(w - 0.2f, 0.3f, d - 0.2f), yaw, J(stone * 1.02f));
            Gable(k.Roof, L(0f, floor + tall + 1.3f, 0f), d - 0.2f, w - 0.2f, w * 0.16f, yaw + 90f, J(Tile * 0.95f), 0.4f);
            Marks["temple_" + Mathf.RoundToInt(X)] = L(0f, floor + 0.1f, cd * 0.5f + 2f);
        }

        /// <summary>A long hall open on one side on columns (the stoa); <paramref name="yaw"/>: where its columns look.</summary>
        static void Stoa(float X, float Y, float yaw, float len, float deep)
        {
            var sp = Span(X, Y, len * 0.5f, deep * 0.5f, yaw);
            float y0 = sp.y + 0.2f, lo = sp.x - 0.8f, tall = 5.2f;
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = W(X, 0f, Y);
            Vector3 L(float x, float y, float z) { var v = c + q * new Vector3(x, 0f, z); v.y = y; return v; }
            Box(k.Stone, L(0f, (lo + y0) * 0.5f, 0f), new Vector3(len + 1f, y0 - lo, deep + 1f), yaw, J(WallStone));
            Col(L(0f, (lo + y0) * 0.5f, 0f), new Vector3(len + 1f, y0 - lo, deep + 1f), yaw);
            { Vector3 f0 = L(0f, 0f, deep * 0.5f + 2.2f); f0.y = ThebesGen.HeightAt(f0.x, f0.z); Ramp(f0, L(0f, y0, deep * 0.5f + 0.4f), len - 2f, k.Stone, J(WallStone * 0.95f)); }
            Solid(k.Plaster, L(0f, y0 + tall * 0.5f, -deep * 0.5f + 0.3f), new Vector3(len, tall, 0.6f), yaw, J(Plasters[0]));
            foreach (float s in new[] { -1f, 1f }) Solid(k.Plaster, L(s * len * 0.5f, y0 + tall * 0.5f, 0f), new Vector3(0.6f, tall, deep), yaw, J(Plasters[0]));
            int n = Mathf.RoundToInt(len / 3.6f);
            for (int i = 0; i <= n; i++) Column(k.Stone, L(-len * 0.5f + len * i / n, y0, deep * 0.5f - 0.5f), 0.32f, tall, J(Marble, 0.03f));
            Box(k.Stone, L(0f, y0 + tall + 0.35f, 0f), new Vector3(len + 0.4f, 0.7f, deep + 0.4f), yaw, J(Marble));
            Gable(k.Roof, L(0f, y0 + tall + 0.7f, 0f), len, deep, deep * 0.25f, yaw, J(Tile));
        }

        // ------------------------------------------------------------------ walls
        /// <summary>A stretch of wall from a to b (plan): its body, its walk, merlons on both faces. Returns the top at its ends.</summary>
        static void WallRun(Vector2 a, Vector2 b, float thick, float tall, float piece = 12f, bool walkCols = false, bool stairGap = false)
        {
            float len = Vector2.Distance(a, b);
            int n = Mathf.Max(1, Mathf.CeilToInt(len / piece));
            for (int i = 0; i < n; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)n), r = Vector2.Lerp(a, b, (i + 1) / (float)n);
                WallPiece(p, r, thick, tall, walkCols, stairGap);
            }
        }

        static float SmoothTop(float X, float Y, float tall)
        {
            float s = 0f; int c = 0;
            for (int i = -3; i <= 3; i++) { s += G(X + i * 9f, Y); c++; }
            return Mathf.Max(s / c, G(X, Y)) + tall;
        }

        static void WallPiece(Vector2 a, Vector2 b, float thick, float tall, bool walkCols, bool stairGap)
        {
            Vector2 d = b - a; float len = d.magnitude; if (len < 0.1f) return;
            Vector3 wa = W(a.x, 0f, a.y), wb = W(b.x, 0f, b.y), dir = (wb - wa).normalized;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float ta = SmoothTop(a.x, a.y, tall), tb = SmoothTop(b.x, b.y, tall);
            float lo = Mathf.Min(G(a.x, a.y), Mathf.Min(G(b.x, b.y), G((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f))) - 2.2f;
            float tm = (ta + tb) * 0.5f;
            float pitch = -Mathf.Atan2(tb - ta, len) * Mathf.Rad2Deg;
            var q = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 mid = (wa + wb) * 0.5f; mid.y = (lo + tm) * 0.5f;
            BoxP(k.Stone, mid, new Vector3(thick, tm - lo, len + 0.3f), q, J(WallStone, 0.04f));
            var col = PS2Spawn.BoxCollider(cols, mid, new Vector3(thick, tm - lo, len + 0.3f), q);
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            foreach (float s in new[] { -1f, 1f })
            {
                // the parapet: a low wall of a metre along the walk, a merlon standing on it every other stretch
                for (float u0 = 0f; u0 < len - 0.05f; u0 += 2.2f)
                {
                    float u1 = Mathf.Min(len, u0 + 2.2f), uc = (u0 + u1) * 0.5f;
                    Vector3 p = wa + dir * uc + side * s * (thick * 0.5f - 0.25f);
                    if (stairGap && s > 0f && Mathf.Abs(ThebesGen.PX(p.x) - ThebesGen.StairTopX) < 3.2f) continue; // where the steps come up
                    float t = Mathf.Lerp(ta, tb, uc / len);
                    p.y = t + 0.5f;
                    BoxP(k.Stone, p, new Vector3(0.5f, 1f, u1 - u0 + 0.04f), q, J(WallStone * 1.01f, 0.03f));
                    if (u1 - u0 > 1.3f) { p.y = t + 1.4f; BoxP(k.Stone, p, new Vector3(0.52f, 0.8f, 1.1f), q, J(WallStone * 1.04f, 0.05f)); }
                }
                if (!walkCols) continue;
                // the parapets one cannot step over (the walk itself is open)
                Vector3 pc = (wa + wb) * 0.5f + side * s * (thick * 0.5f - 0.25f); pc.y = tm + 0.8f;
                walkParapets.Add((PS2Spawn.BoxCollider(cols, pc, new Vector3(0.5f, 1.6f, len + 0.3f), q), s));
            }
            if (!walkCols) { var cc = PS2Spawn.BoxCollider(cols, new Vector3(mid.x, tm + 0.8f, mid.z), new Vector3(thick, 1.6f, len + 0.3f), q); }
        }
        static readonly List<(BoxCollider c, float side)> walkParapets = new List<(BoxCollider, float)>();

        static void Tower(float X, float Y, float size, float tall, float yaw = 0f, bool fire = false)
        {
            var sp = Span(X, Y, size * 0.5f, size * 0.5f, yaw);
            float lo = sp.x - 2f, top = sp.y + tall;
            Solid(k.Stone, W(X, (lo + top) * 0.5f, Y), new Vector3(size, top - lo, size), yaw, J(WallStone * 1.04f, 0.03f));
            Box(k.Stone, W(X, top + 0.3f, Y), new Vector3(size + 1.1f, 0.6f, size + 1.1f), yaw, J(WallStone * 1.1f, 0.03f));
            var q = Quaternion.Euler(0f, yaw, 0f);
            for (int s = 0; s < 4; s++)
                for (int i = -1; i <= 1; i++)
                {
                    Vector3 o = q * (Quaternion.Euler(0f, s * 90f, 0f) * new Vector3(i * size * 0.36f, 0f, size * 0.5f + 0.25f));
                    Box(k.Stone, W(X, top + 2f, Y) + o, new Vector3(1.2f, 0.8f, 0.6f), yaw + s * 90f, J(WallStone, 0.05f));
                    if (i == 0) Box(k.Stone, W(X, top + 1.1f, Y) + q * (Quaternion.Euler(0f, s * 90f, 0f) * new Vector3(0f, 0f, size * 0.5f + 0.25f)), new Vector3(size + 1.1f, 1f, 0.6f), yaw + s * 90f, J(WallStone * 1.01f, 0.03f));
                    Vector3 slit = q * (Quaternion.Euler(0f, s * 90f, 0f) * new Vector3(0f, 0f, size * 0.5f + 0.03f));
                    Box(k.Dark, W(X, top - 4f - (i + 1) * 3.5f, Y) + slit, new Vector3(0.3f, 1.2f, 0.06f), yaw + s * 90f, Hole);
                }
            if (fire) Brazier(X, Y, false, top + 0.6f, 14f);
            Towers++;
        }

        // ------------------------------------------------------------------ the frontier wall
        static void Boeotia()
        {
            float Yw = ThebesGen.BoeotiaY, thick = 3.6f;
            walkParapets.Clear();
            var cuts = new List<Vector2> { new Vector2(ThebesGen.BoeotiaGateX - 4f, ThebesGen.BoeotiaGateX + 4f), new Vector2(ThebesGen.CulvertX - 10f, ThebesGen.CulvertX + 10f) };
            foreach (float tx in ThebesGen.BoeotiaTowers) cuts.Add(new Vector2(tx - 3.8f, tx + 3.8f));
            cuts.Sort((p, q) => p.x.CompareTo(q.x));
            float x = ThebesGen.BoeotiaX0;
            foreach (var cut in cuts)
            {
                if (cut.x > x) WallRun(new Vector2(x, Yw), new Vector2(cut.x, Yw), thick, ThebesGen.BoeotiaTop, 8f, true, true);
                x = Mathf.Max(x, cut.y);
            }
            WallRun(new Vector2(x, Yw), new Vector2(ThebesGen.BoeotiaX1, Yw), thick, ThebesGen.BoeotiaTop, 8f, true, true);
            // the inner parapet stays open where the steps come up
            foreach (var (c, s) in walkParapets)
            {
                if (s < 0f) continue; // (the north face: always closed)
                float px = ThebesGen.PX(c.transform.position.x);
                if (Mathf.Abs(px - ThebesGen.StairTopX) < 5f) Object.Destroy(c.gameObject);
            }
            foreach (float tx in ThebesGen.BoeotiaTowers) Tower(tx, Yw, 7.6f, ThebesGen.BoeotiaTop + 6f, 0f, tx == 676f || tx == 724f);
            // the gate: shut, its two leaves of oak and bronze, the lintel above
            float gx = ThebesGen.BoeotiaGateX, top = SmoothTop(gx, Yw, ThebesGen.BoeotiaTop), gy = G(gx, Yw);
            Solid(k.Stone, W(gx, (top + gy + 5.2f) * 0.5f, Yw), new Vector3(8.4f, top - gy - 5.2f, thick + 0.4f), 0f, J(WallStone));
            foreach (float s in new[] { -1f, 1f }) Box(k.Wood, W(gx + s * 2f, gy + 2.6f, Yw + 0.5f), new Vector3(3.9f, 5.2f, 0.4f), 0f, J(Door));
            Col(W(gx, gy + 2.6f, Yw + 0.5f), new Vector3(8f, 5.2f, 0.6f));
            for (int i = 0; i < 4; i++) Box(k.Iron, W(gx, gy + 0.8f + i * 1.25f, Yw + 0.75f), new Vector3(7.8f, 0.14f, 0.1f), 0f, Iron);
            // the culvert over the river: an arch, the grate below it
            float cx = ThebesGen.CulvertX, water = ThebesGen.WaterAt(cx, Yw), arch = water + 3.4f, ctop = SmoothTop(cx, Yw, ThebesGen.BoeotiaTop);
            Solid(k.Stone, W(cx, (arch + ctop) * 0.5f, Yw), new Vector3(20.4f, ctop - arch, thick), 0f, J(WallStone));
            Box(k.Stone, W(cx, arch + 0.3f, Yw - 0.2f), new Vector3(20.6f, 0.6f, thick + 0.4f), 0f, J(WallStone * 0.85f));
            float bed = G(cx, Yw) - 1f;
            for (float u = -9.6f; u <= 9.6f; u += 0.5f) Box(k.Iron, W(cx + u, (bed + arch) * 0.5f, Yw), new Vector3(0.12f, arch - bed, 0.12f), 0f, Iron);
            foreach (float hh in new[] { 0.35f, 0.7f }) Box(k.Iron, W(cx, bed + (arch - bed) * hh, Yw), new Vector3(19.6f, 0.14f, 0.14f), 0f, Iron);
            Col(W(cx, (bed + arch) * 0.5f, Yw), new Vector3(20.4f, arch - bed, 0.6f));
            // (burnt: the bars bent open at one side, black)
            for (float u = 5.6f; u <= 7.6f; u += 0.5f) Box(k.Dark, W(cx + u, water + 0.6f, Yw - 0.3f), new Vector3(0.14f, 1.6f, 0.14f), 25f, new Color(0.1f, 0.08f, 0.07f));
            // the steps up to the walk, against its south face by the tower
            Steps();
            // marks: the rope on the walk, its foot inside, the gate's guards
            float rt = SmoothTop(ThebesGen.RopeX, Yw, ThebesGen.BoeotiaTop);
            Marks["rope"] = W(ThebesGen.RopeX, rt + 0.1f, Yw);
            Faces["rope"] = Vector3.forward;
            Mark("rope_foot", ThebesGen.RopeX, Yw + 6f, 0.2f, Vector3.back);
            Mark("stair_foot", ThebesGen.StairFootX - 3f, Yw + 3.4f, 0.2f, Vector3.right);
            Mark("g_boeotia0", gx - 5f, Yw + 7f, 0.1f, Vector3.back);
            Mark("g_boeotia1", gx + 5f, Yw + 7f, 0.1f, Vector3.back);
            Brazier(gx - 7f, Yw + 4.5f); Brazier(gx + 7f, Yw + 4.5f);
            // the ways in
            Mark("arrive_cart", 652f, 196f, 0.2f, Vector3.forward);
            Model("supply_cart", 658f, 192f, 2.2f, 70f);
            Mark("arrive_grate", 1263f, 128f, 0.2f, Vector3.left);
            float by = ThebesGen.CoastX(226f);
            Mark("arrive_boat", by - 22f, 226f, 0.2f, Vector3.left);
            // Teon's boat, pulled up on the sand
            Vector3 bp = W(by - 8f, Mathf.Max(0.1f, G(by - 8f, 230f)) + 0.35f, 230f);
            Box(k.Wood, bp, new Vector3(1.7f, 0.7f, 5.6f), 20f, J(Timber * 0.9f));
            Box(k.Wood, bp + Vector3.up * 0.4f, new Vector3(1.9f, 0.15f, 5.8f), 20f, J(Timber * 1.1f));
            // the old mine's way out: a crack between boulders in the fields west of the gate
            const float mx = 330f, my = 112f;
            float mg = G(mx, my);
            foreach (var (dx, dy, s) in new[] { (-3.2f, 1.5f, 3.4f), (3f, 1.8f, 3f), (0f, 3.6f, 4.2f), (-1.5f, -1.2f, 1.6f) })
                Box(k.Stone, W(mx + dx, G(mx + dx, my + dy) + s * 0.35f, my + dy), new Vector3(s * 1.3f, s * 0.9f, s), dx * 13f, J(new Color(0.5f, 0.47f, 0.42f), 0.1f));
            Box(k.Dark, W(mx, mg + 0.5f, my + 1.6f), new Vector3(1.4f, 1.2f, 0.6f), 0f, new Color(0.03f, 0.03f, 0.03f));
            Mark("arrive_mine", mx + 1f, my - 4f, 0.2f, Vector3.right);
        }

        static void Steps()
        {
            float Yw = ThebesGen.BoeotiaY, x0 = ThebesGen.StairFootX, x1 = ThebesGen.StairTopX;
            float top = SmoothTop(x1, Yw, ThebesGen.BoeotiaTop), g0 = G(x0, Yw + 3.2f);
            float Yc = Yw + 1.8f + 1.45f; // against the south face, 2.9 m wide
            int n = Mathf.Max(6, Mathf.RoundToInt((top - g0) / 0.32f));
            for (int i = 0; i < n; i++)
            {
                float u0 = i / (float)n, u1 = (i + 1) / (float)n;
                float sx0 = Mathf.Lerp(x0, x1, u0), sx1 = Mathf.Lerp(x0, x1, u1), sy = Mathf.Lerp(g0, top, u1);
                float lo = Mathf.Min(G(sx0, Yc), G(sx1, Yc)) - 1f;
                Box(k.Stone, W((sx0 + sx1) * 0.5f, (lo + sy) * 0.5f, Yc), new Vector3(sx1 - sx0 + 0.02f, sy - lo, 2.9f), 0f, J(WallStone * 0.95f, 0.04f));
            }
            // the landing at the top, and one smooth slope to walk up
            Solid(k.Stone, W(x1 + 2f, top - 0.2f, Yc), new Vector3(4f, 0.4f, 2.9f), 0f, J(WallStone));
            Vector3 a = W(x0, g0, Yc), b = W(x1, top, Yc);
            float len = Vector3.Distance(a, b), pitch = -Mathf.Atan2(top - g0, x1 - x0) * Mathf.Rad2Deg;
            var q = Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(pitch, 0f, 0f);
            Vector3 m = (a + b) * 0.5f - q * Vector3.up * 0.2f;
            PS2Spawn.BoxCollider(cols, m, new Vector3(2.9f, 0.4f, len + 0.4f), q);
            // and a rail on its open side
            BoxP(k.Stone, (a + b) * 0.5f + Vector3.up * 0.5f + new Vector3(0f, 0f, -1.4f), new Vector3(0.3f, 0.6f, len), q, J(WallStone));
        }

        /// <summary>A slope to walk up (a tilted collider) from <paramref name="a"/> to <paramref name="b"/> (their surfaces), drawn if a kit is given.</summary>
        static void Ramp(Vector3 a, Vector3 b, float width, MeshBuilder draw = null, Color? col = null)
        {
            Vector3 d = b - a; Vector3 flat = new Vector3(d.x, 0f, d.z);
            float yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg, pitch = -Mathf.Atan2(d.y, flat.magnitude) * Mathf.Rad2Deg;
            var q = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(pitch, 0f, 0f);
            Vector3 m = (a + b) * 0.5f - q * Vector3.up * 0.2f;
            PS2Spawn.BoxCollider(cols, m, new Vector3(width, 0.4f, d.magnitude + 0.3f), q);
            if (draw != null) BoxP(draw, m, new Vector3(width, 0.4f, d.magnitude + 0.3f), q, col ?? J(WallStone));
        }

        /// <summary>North of the frontier wall: Pantites' camp, as he left it (its fire, two tents).</summary>
        static void Messengers()
        {
            float X = ThebesGen.RopeX, Y = 38f;
            Brazier(X + 6f, Y - 6f, true);
            Model("canvas_tent", X + 14f, Y - 14f, 2.6f, 30f, new Color(0.82f, 0.78f, 0.7f));
            Model("canvas_tent", X - 4f, Y - 18f, 2.6f, -10f, new Color(0.82f, 0.78f, 0.7f));
            for (int i = 0; i < 4; i++) Mark("msg" + i, X - 3f + i * 2f, Y + 8f + (i % 2) * 1.2f, 0.2f, Vector3.back);
        }

        // ------------------------------------------------------------------ out in the fields
        static void Farm()
        {
            var kit = k;
            House(kit, 345f, 238f, 180f, 20f, 16f, 4.6f, Kind.Common);
            House(kit, 372f, 230f, -90f, 9f, 7f, 3.6f, Kind.Small);
            Model("haystack", 360f, 258f, 3.2f, 20f); Model("haystack", 368f, 262f, 2.6f, 80f);
            Model("supply_cart", 330f, 258f, 2.2f, 120f);
            Model("crates_sacks", 356f, 223f, 1.1f, 0f);
            // a fence round the yard
            for (float X = 322f; X < 380f; X += 3f) { Box(k.Wood, W(X + 1.5f, G(X + 1.5f, 268f) + 0.9f, 268f), new Vector3(3f, 0.12f, 0.12f), 0f, J(Timber)); Box(k.Wood, W(X, G(X, 268f) + 0.6f, 268f), new Vector3(0.16f, 1.2f, 0.16f), 0f, J(Timber)); }
            Mark("farm", 345f, 255f);
        }

        static void Hermes()
        {
            Temple(490f, 336f, 180f, 8f, 11f, 3, 4, 4.2f, Marble);
            // a herm by the road: a square pillar, the god's head
            float X = 520f, Y = 330f, y = G(X, Y);
            Solid(k.Stone, W(X, y + 0.85f, Y), new Vector3(0.45f, 1.7f, 0.45f), 0f, J(Marble));
            Box(k.Stone, W(X, y + 1.95f, Y), new Vector3(0.38f, 0.5f, 0.42f), 0f, J(Marble));
            Model("greek_altar", 490f, 352f, 1.1f, 0f);
        }

        static void Ruins()
        {
            var black = new Color(0.16f, 0.14f, 0.13f);
            for (int i = 0; i < 9; i++)
            {
                float X = 175f + R(-50f, 50f), Y = 435f + R(-40f, 40f), w = R(6f, 11f), d = R(6f, 9f), yaw = R(-10f, 10f) + (i % 2) * 90f;
                var sp = Span(X, Y, w * 0.5f, d * 0.5f, yaw);
                var q = Quaternion.Euler(0f, yaw, 0f);
                // broken walls, black with soot, no roof; fallen beams
                for (int s = 0; s < 4; s++)
                {
                    if (rng.NextDouble() < 0.25) continue;
                    float len = s % 2 == 0 ? w : d, h = R(0.8f, 3.4f);
                    Vector3 o = q * (Quaternion.Euler(0f, s * 90f, 0f) * new Vector3(0f, 0f, (s % 2 == 0 ? d : w) * 0.5f));
                    Solid(k.Stone, W(X, sp.x + h * 0.5f - 0.3f, Y) + o, new Vector3(len * R(0.5f, 1f), h, 0.6f), yaw + s * 90f, J(Color.Lerp(WallStone, black, R(0.4f, 0.8f))));
                }
                for (int b = 0; b < 3; b++) BoxP(k.Wood, W(X + R(-3f, 3f), sp.x + 0.3f, Y + R(-3f, 3f)), new Vector3(0.3f, 0.3f, R(3f, 5f)), Quaternion.Euler(R(-15f, 15f), R(0f, 180f), 0f), black);
            }
            for (int i = 0; i < 4; i++) Model("broken_column", 175f + R(-40f, 40f), 435f + R(-30f, 30f), R(1.4f, 2.6f), R(0f, 360f), new Color(0.5f, 0.46f, 0.42f));
        }

        static void Post(string id, float X, float Y, float yaw)
        {
            var red = new Color(0.62f, 0.16f, 0.12f);
            for (int i = 0; i < 3; i++)
            {
                float a = (yaw + i * 120f) * Mathf.Deg2Rad;
                Model("persian_tent", X + Mathf.Sin(a) * 11f, Y - Mathf.Cos(a) * 11f, 3f, yaw + i * 120f + 180f, red);
            }
            Brazier(X, Y);
            Model("crates_sacks", X + 5f, Y + 4f, 1.1f, 30f);
            // the standard on its pole
            float y = G(X + 3f, Y - 3f);
            Solid(k.Wood, W(X + 3f, y + 2.5f, Y - 3f), new Vector3(0.14f, 5f, 0.14f), 0f, J(Timber));
            Box(k.Cloth, W(X + 3.6f, y + 4.3f, Y - 3f), new Vector3(1.1f, 1.3f, 0.05f), 0f, red);
            Mark(id, X, Y);
            Mark(id + "_0", X - 4f, Y + 6f, 0.1f, Vector3.back);
            Mark(id + "_1", X + 6f, Y - 2f, 0.1f, Vector3.right);
        }

        static void PersianCamp()
        {
            var red = new Color(0.62f, 0.16f, 0.12f);
            int n = 0;
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 5; i++)
                {
                    float X = 92f + i * 24f + (row % 2) * 10f, Y = 780f + row * 34f;
                    Model("persian_tent", X, Y, row == 1 && i == 2 ? 4.6f : 3.2f, 90f + R(-8f, 8f), row == 1 && i == 2 ? new Color(0.5f, 0.24f, 0.52f) : red);
                    n++;
                }
            Brazier(150f, 832f, true); Brazier(122f, 868f, true); Brazier(186f, 865f, true);
            Model("supply_cart", 205f, 800f, 2.2f, 10f); Model("crates_sacks", 210f, 812f, 1.2f, 0f); Model("crates_sacks", 212f, 818f, 1f, 40f);
            for (int i = 0; i < 3; i++) { float y = G(225f, 830f + i * 12f); Solid(k.Wood, W(225f, y + 2.8f, 830f + i * 12f), new Vector3(0.16f, 5.6f, 0.16f), 0f, J(Timber)); Box(k.Cloth, W(225.7f, y + 4.6f, 830f + i * 12f), new Vector3(1.3f, 1.6f, 0.05f), 0f, red); }
            for (int i = 0; i < 4; i++) Mark("g_pcamp" + i, 232f, 836f + i * 10f, 0.1f, Vector3.right);
        }

        static void Bridges()
        {
            // wherever a road (not a street of the city) crosses a river
            foreach (var road in ThebesGen.Roads)
            {
                if (road.Paved) continue;
                foreach (var rv in ThebesGen.Rivers)
                {
                    float near = 1e9f;
                    foreach (var p in ThebesLand.Sample(road.Pts, 2f)) near = Mathf.Min(near, ThebesGen.DistTo(rv.Pts, p.x, p.y, out _));
                    if (near < rv.Width * 0.5f) { Bridge(road, rv.Id); Debug.Log($"[TEB] a bridge: {road.Id} over {rv.Id}"); }
                }
            }
        }

        /// <summary>A stone bridge where a road crosses a river: its deck over the banks, low parapets.</summary>
        static void Bridge(ThebesGen.Line road, string river)
        {
            ThebesGen.Line r = null; foreach (var rv in ThebesGen.Rivers) if (rv.Id == river) r = rv;
            var pts = ThebesLand.Sample(road.Pts, 1f);
            Vector2 best = pts[0]; float bd = 1e9f;
            foreach (var p in pts) { float d = ThebesGen.DistTo(r.Pts, p.x, p.y, out _); if (d < bd) { bd = d; best = p; } }
            // along the road there
            int bi = pts.IndexOf(best);
            Vector2 dir = (pts[Mathf.Min(bi + 3, pts.Count - 1)] - pts[Mathf.Max(0, bi - 3)]).normalized;
            float span = r.Width * 0.5f + 11f;
            Vector2 a = best - dir * span, b = best + dir * span;
            float ya = G(a.x, a.y) + 0.15f, yb = G(b.x, b.y) + 0.15f, deck = Mathf.Max(ya, yb);
            Vector3 wa = W(a.x, ya, a.y), wb = W(b.x, yb, b.y);
            float yaw = Mathf.Atan2(wb.x - wa.x, wb.z - wa.z) * Mathf.Rad2Deg;
            float len = Vector2.Distance(a, b), wide = road.Width + 1.4f;
            Vector3 mid = W(best.x, (ya + yb) * 0.5f, best.y);
            Ramp(wa, wb, wide, k.Stone, J(WallStone));
            deck = mid.y;
            Box(k.Stone, mid - Vector3.up * 2.6f, new Vector3(wide - 0.6f, 3.6f, r.Width * 0.6f), yaw, J(WallStone * 0.9f));
            var q = Quaternion.Euler(0f, yaw, 0f);
            foreach (float s in new[] { -1f, 1f }) Solid(k.Stone, mid + q * new Vector3(s * (wide * 0.5f - 0.25f), 0.45f, 0f), new Vector3(0.5f, 0.9f, len - 4f), yaw, J(WallStone * 1.05f));
            Mark("bridge_" + river, best.x, best.y);
            Marks["bridge_" + river] = mid + Vector3.up * 0.1f;
        }

        static void Apollo()
        {
            Temple(1285f, 1135f, 0f, 14f, 26f, 6, 11, 6.5f, Marble);
            Model("greek_altar", 1285f, 1112f, 1.3f, 0f);
            Model("statue_apollo", 1270f, 1110f, 3.2f, 0f);
        }

        // ------------------------------------------------------------------ Thebes' walls
        static void CityWalls()
        {
            var poly = ThebesGen.CityWall;
            float thick = 4.2f, tall = 10f;
            int n = poly.Length;
            // the towers: at every corner, and along each side every hundred metres or so (not by a gate); one goes into
            // them and up to the wall's walk
            var towers = new List<(Vector2 at, float size, float yaw, float extra, List<Vector2> ways)>();
            for (int i = 0; i < n; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % n];
                towers.Add((a, 9f, 0f, 4f, new List<Vector2>()));
                int m = Mathf.FloorToInt(Vector2.Distance(a, b) / 100f);
                for (int s = 1; s <= m; s++)
                {
                    Vector2 p = Vector2.Lerp(a, b, s / (float)(m + 1));
                    bool nearGate = false; foreach (var g in ThebesGen.Gates) if (Vector2.Distance(g.At, p) < 22f) nearGate = true;
                    if (!nearGate) towers.Add((p, 8f, Mathf.Atan2(b.x - a.x, -(b.y - a.y)) * Mathf.Rad2Deg, 3.5f, new List<Vector2>()));
                }
            }
            for (int i = 0; i < n; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % n], dir = (b - a).normalized;
                float len = Vector2.Distance(a, b);
                // the gates and the towers on this side: cut out of the run (the run stops at a tower's face)
                var cuts = new List<(float t0, float t1, ThebesGen.Gate g)>();
                foreach (var g in ThebesGen.Gates)
                {
                    float d = ThebesGen.DistTo(new[] { a, b }, g.At.x, g.At.y, out float along);
                    if (d > 3f) continue;
                    float half = g.Width * 0.5f + (g.Postern ? 0f : 8.9f);
                    cuts.Add(((along - half) / len, (along + half) / len, g));
                }
                foreach (var tw in towers)
                {
                    float d = ThebesGen.DistTo(new[] { a, b }, tw.at.x, tw.at.y, out float along);
                    if (d > 1f) continue;
                    float exit = TowerExit(tw.size, tw.yaw, dir) - 0.3f;
                    cuts.Add(((along - exit) / len, (along + exit) / len, null));
                    if (along - exit > 0.5f) tw.ways.Add(-dir);
                    if (along + exit < len - 0.5f) tw.ways.Add(dir);
                }
                cuts.Sort((p, q) => p.t0.CompareTo(q.t0));
                float t = 0f;
                foreach (var c in cuts)
                {
                    if (c.t0 > t) WallRun(Vector2.Lerp(a, b, t), Vector2.Lerp(a, b, c.t0), thick, tall, 14f, true);
                    t = Mathf.Max(t, c.t1);
                    if (c.g != null) GateHouse(c.g, dir, thick, tall);
                }
                if (t < 1f) WallRun(Vector2.Lerp(a, b, t), b, thick, tall, 14f, true);
            }
            foreach (var tw in towers) WalkTower(tw.at.x, tw.at.y, tw.size, tw.yaw, tall, tw.extra, tw.ways, false);
        }

        static void GateHouse(ThebesGen.Gate g, Vector2 along, float thick, float tall)
        {
            Vector2 c = g.At;
            Vector3 dir = new Vector3(along.x, 0f, -along.y).normalized;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float gy = G(c.x, c.y), top = SmoothTop(c.x, c.y, tall);
            Vector3 mid = W(c.x, 0f, c.y);
            Vector3 inward = Vector3.Cross(Vector3.up, dir); // the ring runs clockwise on the plan: its inside is to this side
            if (!ThebesGen.InCity(mid + inward * 8f)) inward = -inward;
            if (g.Postern)
            {
                // a low door in the wall's thickness, its leaf swung open inwards (Ismenias' doing)
                float lintel = gy + 3.1f;
                Vector3 m = mid; m.y = (lintel + top) * 0.5f;
                Solid(k.Stone, m, new Vector3(g.Width + 0.4f, top - lintel, thick), yaw + 90f, J(WallStone));
                foreach (float s in new[] { -1f, 1f }) Solid(k.Stone, mid + dir * s * (g.Width * 0.5f + 0.4f) + Vector3.up * (gy + 1.4f), new Vector3(0.8f, 2.8f + 3f, thick), yaw + 90f, J(WallStone * 0.95f));
                Box(k.Wood, mid + inward * (thick * 0.5f + g.Width * 0.5f) + dir * (g.Width * 0.5f) + Vector3.up * (gy + 1.4f), new Vector3(0.18f, 2.8f, g.Width), yaw + 90f, J(Door));
                Mark("poterna_out", c.x - inward.x * 6f, c.y + inward.z * 6f, 0.2f, inward);
                Mark("poterna_in", c.x + inward.x * 7f, c.y - inward.z * 7f, 0.2f, inward);
                return;
            }
            // two towers, the arch's lintel, the shut leaves
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 tp = mid + dir * s * (g.Width * 0.5f + 4.6f);
                WalkTower(ThebesGen.PX(tp.x), ThebesGen.PY(tp.z), 9.2f, yaw, tall, 5f, new List<Vector2> { along, -along }, s > 0f && !g.Postern);
            }
            float arch = gy + 6.5f;
            Vector3 lm = mid; lm.y = (arch + top) * 0.5f;
            Solid(k.Stone, lm, new Vector3(thick + 0.6f, top - arch, g.Width + 0.4f), yaw, J(WallStone));
            Box(k.Stone, mid + Vector3.up * (arch + 0.3f) + inward * (thick * 0.5f + 0.1f), new Vector3(0.4f, 0.6f, g.Width + 1.2f), yaw, J(Marble));
            // over the arch the walk goes on from one tower to the other: parapets with their merlons either side
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 pc = mid + inward * s * ((thick + 0.6f) * 0.5f - 0.25f);
                Col(pc + Vector3.up * (top + 0.8f), new Vector3(0.5f, 1.6f, g.Width + 0.4f), yaw);
                Box(k.Stone, pc + Vector3.up * (top + 0.5f), new Vector3(0.5f, 1f, g.Width + 0.4f), yaw, J(WallStone * 1.01f, 0.03f));
                for (float u = -g.Width * 0.5f + 0.6f; u < g.Width * 0.5f; u += 2.2f)
                    Box(k.Stone, pc + dir * u + Vector3.up * (top + 1.4f), new Vector3(0.52f, 0.8f, 1.1f), yaw, J(WallStone * 1.04f, 0.05f));
            }
            // the leaves, each on its hinge (they swing open inwards by day once the city has its carts going), the bar across
            var rig = new GateRig { Id = g.Id, Col = Col(mid + Vector3.up * (gy + 3.2f), new Vector3(0.6f, 6.4f, g.Width), yaw) };
            var wood = PS2Materials.Get("gate_leaf", PS2Textures.Wood, Door);
            var iron = PS2Materials.Get("metal_dark", PS2Textures.Metal, new Color(0.45f, 0.45f, 0.5f));
            foreach (float s in new[] { -1f, 1f })
            {
                var hinge = new GameObject("GateLeaf_" + g.Id).transform;
                hinge.SetParent(Root, false);
                hinge.SetPositionAndRotation(mid + dir * s * (g.Width * 0.5f) + Vector3.up * (gy + 3.2f), Quaternion.Euler(0f, yaw, 0f));
                float lw = g.Width * 0.5f - 0.04f;
                PS2Spawn.Box(hinge, "Leaf", new Vector3(0.45f, 6.4f, lw), new Vector3(0f, 0f, -s * lw * 0.5f), wood);
                Vector3 inLocal = hinge.InverseTransformDirection(inward);
                for (int i = 0; i < 5; i++) PS2Spawn.Box(hinge, "Band", new Vector3(0.08f, 0.14f, lw - 0.1f), new Vector3(inLocal.x * 0.26f, -2.4f + i * 1.3f, -s * lw * 0.5f), iron);
                rig.Hinges.Add(hinge);
                rig.Shut.Add(hinge.rotation);
                // open: the leaf (from the hinge to the middle) turned to lie along the inside of the wall
                float ang = Vector3.SignedAngle(-s * dir, inward, Vector3.up) * 0.92f;
                rig.Opened.Add(Quaternion.Euler(0f, ang, 0f) * hinge.rotation);
            }
            Gates[g.Id] = rig;
            // the guards, and where one is let out (the inside, before the leaves)
            Mark("g_" + g.Id + "0", c.x - inward.x * 6f + dir.x * 3f, c.y + inward.z * 6f - dir.z * 3f, 0.1f, -inward);
            Mark("g_" + g.Id + "1", c.x - inward.x * 6f - dir.x * 3f, c.y + inward.z * 6f + dir.z * 3f, 0.1f, -inward);
            Mark("g_" + g.Id + "_in0", c.x + inward.x * 7f + dir.x * 3.5f, c.y - inward.z * 7f - dir.z * 3.5f, 0.1f, inward);
            Mark(g.Id + "_in", c.x + inward.x * 10f, c.y - inward.z * 10f, 0.2f, -inward);
            Brazier(c.x - inward.x * 4f + dir.x * 4f, c.y + inward.z * 4f - dir.z * 4f); // to one side: the carts come through the middle
        }

        // ------------------------------------------------------------------ the city's heart

        static void Market()
        {
            var lot = ThebesGen.LotOf("market");
            Pave(lot.C.x - lot.Half.x, lot.C.y - lot.Half.y, lot.C.x + lot.Half.x, lot.C.y + lot.Half.y, new Color(0.7f, 0.64f, 0.54f), 0.1f);
            // two rows facing each other across the aisle, the same stalls as the agora's (food first: it is the market)
            Trade[] west = { Trade.Fish, Trade.Greens, Trade.Bread, Trade.Oil, Trade.Greens, Trade.Fish, Trade.Potter, Trade.Bread, Trade.Greens };
            Trade[] east = { Trade.Greens, Trade.Oil, Trade.Fish, Trade.Bread, Trade.Cloth, Trade.Greens, Trade.Fish, Trade.Oil, Trade.Potter };
            int n = 0;
            for (int col = 0; col < 2; col++)
                for (int i = 0; i < 9; i++)
                {
                    float X = lot.C.x - 13f + col * 26f, Y = lot.C.y - 48f + i * 12f;
                    Stall(X, Y, col == 0 ? 90f : -90f, (col == 0 ? west : east)[i], "stall" + n);
                    n++;
                }
            foreach (var (hx, hy) in new[] { (lot.C.x - 25f, lot.C.y - 55f), (lot.C.x + 25f, lot.C.y + 55f) }) Heap(hx, hy);
        }

        /// <summary>The tavern of Ismenias: one hall with its counter, tables, the hearth; a back room with straw beds. Its door
        /// looks east, to the lane from the postern.</summary>
        static void Tavern()
        {
            const float X0 = 896f, X1 = 926f, Y0 = 601f, Y1 = 623f, H = 4.4f, T = 0.5f;
            var sp = Span((X0 + X1) * 0.5f, (Y0 + Y1) * 0.5f, 16f, 12f);
            float floor = sp.y + 0.25f, lo = sp.x - 1f;
            Color wall = J(new Color(0.8f, 0.7f, 0.56f), 0.03f);
            // the floor, the footing
            Box(k.Stone, W((X0 + X1) * 0.5f, (lo + floor) * 0.5f, (Y0 + Y1) * 0.5f), new Vector3(X1 - X0 + 0.4f, floor - lo, Y1 - Y0 + 0.4f), 0f, J(WallStone * 0.8f));
            Col(W((X0 + X1) * 0.5f, (lo + floor) * 0.5f, (Y0 + Y1) * 0.5f), new Vector3(X1 - X0 + 0.4f, floor - lo, Y1 - Y0 + 0.4f));
            Box(k.Wood, W((X0 + X1) * 0.5f, floor + 0.02f, (Y0 + Y1) * 0.5f), new Vector3(X1 - X0 - 0.6f, 0.06f, Y1 - Y0 - 0.6f), 0f, J(Timber * 0.9f), 0.5f);
            // the walls (the door in the east one: Y 610..612.8)
            void WallX(float X, float ya, float yb) { if (yb - ya < 0.05f) return; Solid(k.Plaster, W(X, floor + H * 0.5f, (ya + yb) * 0.5f), new Vector3(T, H, yb - ya), 0f, wall); }
            void WallY(float Y, float xa, float xb) { if (xb - xa < 0.05f) return; Solid(k.Plaster, W((xa + xb) * 0.5f, floor + H * 0.5f, Y), new Vector3(xb - xa, H, T), 0f, wall); }
            WallY(Y0, X0, X1); WallY(Y1, X0, X1); WallX(X0, Y0, Y1);
            WallX(X1, Y0, 610f); WallX(X1, 612.8f, Y1);
            Box(k.Plaster, W(X1, floor + 3.5f, 611.4f), new Vector3(T, 1.8f, 2.8f), 0f, wall);
            Box(k.Wood, W(X1 + 0.3f, floor + 2.65f, 611.4f), new Vector3(0.2f, 0.2f, 3.3f), 0f, J(Timber));
            // the inner wall (the back room, its doorway at the north end)
            WallX(906f, Y0, 617f); WallX(906f, 619f, Y1);
            Box(k.Plaster, W(906f, floor + 3.5f, 618f), new Vector3(T, 1.8f, 2f), 0f, wall);
            // windows: dark holes high up
            foreach (float X in new[] { 912f, 920f }) { Box(k.Dark, W(X, floor + 3f, Y0 - 0.27f), new Vector3(0.8f, 0.6f, 0.06f), 0f, Hole); Box(k.Dark, W(X, floor + 3f, Y1 + 0.27f), new Vector3(0.8f, 0.6f, 0.06f), 0f, Hole); }
            // the roof: a ceiling of beams under the tiles
            Gable(k.Roof, W((X0 + X1) * 0.5f, floor + H, (Y0 + Y1) * 0.5f), X1 - X0, Y1 - Y0, 3.4f, 0f, J(Tile));
            for (float X = X0 + 2f; X < X1; X += 3f) Box(k.Wood, W(X, floor + H - 0.15f, (Y0 + Y1) * 0.5f), new Vector3(0.25f, 0.25f, Y1 - Y0 - 0.4f), 0f, J(Timber * 0.8f));
            // the counter along the north wall, amphorae behind it
            Solid(k.Wood, W(917f, floor + 0.55f, 604.6f), new Vector3(9f, 1.1f, 0.9f), 0f, J(Timber * 1.15f));
            for (int i = 0; i < 5; i++) Model("greek_amphora", 913.5f + i * 1.6f, 602.3f, 1.1f, R(0f, 360f), null, floor);
            // tables with benches
            int seat = 0;
            foreach (var t in new[] { new Vector2(911f, 612f), new Vector2(919f, 612f), new Vector2(911f, 619f), new Vector2(919f, 619f) })
            {
                Solid(k.Wood, W(t.x, floor + 0.38f, t.y), new Vector3(2.4f, 0.76f, 1.1f), 0f, J(Timber * 1.2f));
                foreach (float s in new[] { -1f, 1f }) Solid(k.Wood, W(t.x, floor + 0.22f, t.y + s * 1f), new Vector3(2.2f, 0.44f, 0.4f), 0f, J(Timber));
                Marks["tavern_seat" + seat] = W(t.x - 0.4f, floor + 0.05f, t.y + 1.5f);
                Faces["tavern_seat" + seat] = Vector3.forward;
                seat++;
            }
            // the hearth, its fire
            Solid(k.Stone, W(908.5f, floor + 0.25f, 606.5f), new Vector3(2f, 0.5f, 2f), 0f, J(WallStone * 0.8f));
            Brazier(908.5f, 606.5f, true, floor + 0.5f, 12f);
            InnChimney(new Frame(908.5f, 606.5f, 0f, floor), 0f, 0f, H - 0.2f, H + 2.6f, 0f); // (its chimney, its smoke)
            // the back room: straw beds, blankets
            for (int i = 0; i < 5; i++)
            {
                float Y = 603.5f + i * 3.8f;
                Solid(k.Wood, W(899f, floor + 0.18f, Y), new Vector3(2.1f, 0.36f, 1.1f), 0f, J(new Color(0.75f, 0.64f, 0.38f)));
                Box(k.Cloth, W(898.6f, floor + 0.38f, Y), new Vector3(1.3f, 0.08f, 1f), 0f, J(new Color(0.5f, 0.42f, 0.36f), 0.15f));
                Marks["tavern_bed" + i] = W(901.5f, floor + 0.05f, Y);
            }
            // the yard: a well, a cart
            float wy = G(940f, 628f);
            Solid(k.Stone, W(940f, wy + 0.5f, 628f), new Vector3(1.8f, 1f, 1.8f), 0f, J(WallStone));
            Model("supply_cart", 944f, 600f, 2.1f, 0f);
            Marks["tavern_door"] = W(929.5f, G(929.5f, 611.4f) + 0.2f, 611.4f); Faces["tavern_door"] = Vector3.left;
            Marks["tavern_in"] = W(916f, floor + 0.1f, 612.5f); Faces["tavern_in"] = Vector3.right;
            Marks["tavern_keeper"] = W(917f, floor + 0.1f, 603.3f); Faces["tavern_keeper"] = Vector3.back;
            Marks["tavern_sleep"] = W(901.5f, floor + 0.1f, 611f);
            // a step up to the door if the floor stands over the lane
            float dg = G(930f, 611.4f);
            if (floor - dg > 0.15f) Ramp(W(931.5f, dg, 611.4f), W(926.3f, floor, 611.4f), 2.6f, k.Stone, J(WallStone));
            // the sign
            Box(k.Wood, W(927f, floor + 3.2f, 608.6f), new Vector3(0.1f, 0.7f, 1.4f), 0f, J(Timber * 1.2f));
            TavernFloor = floor;
        }
        public static float TavernFloor { get; private set; }
        /// <summary>Inside the tavern's walls (plan box).</summary>
        public static bool InTavern(Vector3 w) { float X = ThebesGen.PX(w.x), Y = ThebesGen.PY(w.z); return X > 896.3f && X < 925.7f && Y > 601.3f && Y < 622.7f && w.y < TavernFloor + 3f; }

        static void Artemis()
        {
            var a = ThebesGen.LotOf("artemis");
            Temple(a.C.x, a.C.y, 180f, 14f, 24f, 6, 10, 6f, Marble);
            Model("statue_athena", a.C.x + 14f, a.C.y + 18f, 3f, 180f, new Color(0.95f, 0.92f, 0.85f));
            ArtemisGarden();
        }

        static void Barracks()
        {
            var b = ThebesGen.LotOf("barracks");
            float X = b.C.x, Y = b.C.y, hw = b.Half.x - 6f, hd = b.Half.y - 6f;
            // the yard's wall with its gate to the east
            WallRun(new Vector2(X - hw, Y - hd), new Vector2(X + hw, Y - hd), 1.2f, 4f, 10f);
            WallRun(new Vector2(X - hw, Y + hd), new Vector2(X + hw, Y + hd), 1.2f, 4f, 10f);
            WallRun(new Vector2(X - hw, Y - hd), new Vector2(X - hw, Y + hd), 1.2f, 4f, 10f);
            WallRun(new Vector2(X + hw, Y - hd), new Vector2(X + hw, Y - 5f), 1.2f, 4f, 10f);
            WallRun(new Vector2(X + hw, Y + 5f), new Vector2(X + hw, Y + hd), 1.2f, 4f, 10f);
            // the long halls, the racks, the stakes for practice
            // (hollow: the sleeping hall to the north, the mess and the armoury to the south, built inside with their own dice)
            hollow = true; House(k, X - 18f, Y - hd + 8f, 180f, 30f, 9f, 5f, Kind.Common); hollow = false;
            float fN = hollowFoot, dN = hollowDx; Color wN = hollowWall;
            dormDoorX = new Frame(X - 18f, Y - hd + 8f, 180f, fN).Plan(dN, 0f).x; // (the yard's shields and spears keep clear of it)
            hollow = true; House(k, X - 18f, Y + hd - 8f, 0f, 30f, 9f, 5f, Kind.Common); hollow = false;
            float fS = hollowFoot, dS = hollowDx; Color wS = hollowWall;
            { var keep = rng; rng = new System.Random(620); Dormitory(new Frame(X - 18f, Y - hd + 8f, 180f, fN), dN, wN); MessHall(new Frame(X - 18f, Y + hd - 8f, 0f, fS), dS, wS); rng = keep; }
            Model("weapon_rack", X + 18f, Y - 10f, 2f, 90f); Model("weapon_rack", X + 18f, Y + 10f, 2f, 90f);
            for (int i = 0; i < 4; i++) Solid(k.Wood, W(X + 4f + i * 4f, G(X + 4f + i * 4f, Y) + 0.9f, Y), new Vector3(0.3f, 1.8f, 0.3f), 0f, J(Timber));
            var blue = new Color(0.16f, 0.2f, 0.42f);
            float y = G(X + hw + 2f, Y);
            foreach (float s in new[] { -1f, 1f }) Box(k.Cloth, W(X + hw + 0.7f, y + 3f, Y + s * 6.5f), new Vector3(0.05f, 2.2f, 1.2f), 0f, blue);
            Mark("barracks", X + hw + 4f, Y, 0.1f, Vector3.right);
            // chapter II: the drain's grate low in the yard's north wall, behind the sleeping hall (one hears the soldiers)
            {
                float gy = G(X - 18f, Y - hd);
                Box(k.Stone, W(X - 18f, gy + 0.35f, Y - hd - 0.62f), new Vector3(1.1f, 0.5f, 0.06f), 0f, new Color(0.06f, 0.05f, 0.05f));
                for (int i = 0; i < 4; i++) Box(k.Wood, W(X - 18.4f + i * 0.27f, gy + 0.35f, Y - hd - 0.66f), new Vector3(0.05f, 0.5f, 0.05f), 0f, new Color(0.25f, 0.22f, 0.2f));
                Mark("barracks_listen", X - 18f, Y - hd - 1.6f, 0.1f, Vector3.back);
            }
            Mark("g_barracks0", X + hw + 2f, Y - 4f, 0.1f, Vector3.right);
            Mark("g_barracks1", X + hw + 2f, Y + 4f, 0.1f, Vector3.right);
            // the watchtower in the yard's west, between the halls, its door to the yard (with its own dice)
            { var keep = rng; rng = new System.Random(616); GreekTower(X - hw + 11f, Y, 90f, "g_btower", blue); rng = keep; }
            // the training ground: the drill ground, dummies, butts, the sparring ring, benches (with its own dice)
            { var keep = rng; rng = new System.Random(618); BarracksYard(X, Y, hw, hd); rng = keep; }
        }

        static void Jail()
        {
            var j = ThebesGen.LotOf("jail");
            float X = j.C.x, Y = j.C.y;
            var sp = Span(X, Y, 20f, 13f);
            float foot = sp.y + 0.2f, lo = sp.x - 1f;
            var grey = new Color(0.45f, 0.42f, 0.38f);
            // (hollow: its walls round the cells; the same throws of the city's dice as the block it was)
            Color body = J(grey);
            Box(k.Stone, W(X, (lo + foot) * 0.5f, Y - 4f), new Vector3(40f, foot - lo, 18f), 0f, body);
            Col(W(X, (lo + foot) * 0.5f, Y - 4f), new Vector3(40f, foot - lo, 18f));
            {
                var jf = new Frame(X, Y - 4f, 180f, foot); const float T = 0.6f;
                FWall(k.Stone, jf, -20f, -9f + T * 0.5f, 20f, -9f + T * 0.5f, 0f, 7f, T, body);
                FWall(k.Stone, jf, -20f + T * 0.5f, -9f, -20f + T * 0.5f, 9f, 0f, 7f, T, body);
                FWall(k.Stone, jf, 20f - T * 0.5f, -9f, 20f - T * 0.5f, 9f, 0f, 7f, T, body);
                FWall(k.Stone, jf, -20f, 9f - T * 0.5f, -1.1f, 9f - T * 0.5f, 0f, 7f, T, body);
                FWall(k.Stone, jf, 1.1f, 9f - T * 0.5f, 20f, 9f - T * 0.5f, 0f, 7f, T, body);
                FWall(k.Stone, jf, -1.1f, 9f - T * 0.5f, 1.1f, 9f - T * 0.5f, 3f, 4f, T, body);
                Box(k.Stone, jf.At(0f, 6.95f, 0f), new Vector3(39f, 0.1f, 17f), 180f, body * 0.7f); // (the ceiling)
            }
            Box(k.Stone, W(X, foot + 7.3f, Y - 4f), new Vector3(40.6f, 0.6f, 18.6f), 0f, J(grey * 1.1f));
            for (int i = 0; i < 8; i++)
            {
                float wx = X - 17f + i * 4.8f;
                Box(k.Dark, W(wx, foot + 5f, Y + 5.03f), new Vector3(0.7f, 0.9f, 0.06f), 0f, Hole);
                for (int b = -1; b <= 1; b++) Box(k.Iron, W(wx + b * 0.2f, foot + 5f, Y + 5.08f), new Vector3(0.06f, 0.9f, 0.06f), 0f, Iron);
            }
            // the door: its leaf of planks and iron bands swung in against the wall (the jail's inside: its own dice)
            {
                Color dc = J(Door * 0.8f);
                var jf = new Frame(X, Y - 4f, 180f, foot);
                var q = Quaternion.Euler(0f, 180f + 168f, 0f); // (back against the wall inside, clear of the guards' table)
                Vector3 hinge = jf.At(-1.05f, 0f, 8.4f);
                BoxP(k.Wood, hinge + q * new Vector3(1f, 1.45f, 0.02f), new Vector3(2f, 2.9f, 0.12f), q, dc);
                for (int b = 0; b < 5; b++) BoxP(k.Iron, hinge + q * new Vector3(1f, 0.4f + b * 0.6f, 0.1f), new Vector3(2f, 0.08f, 0.06f), q, Iron);
                foreach (float s in new[] { -1f, 1f }) Box(k.Stone, jf.At(s * 1.25f, 1.55f, 9.05f), new Vector3(0.35f, 3.1f, 0.25f), 180f, grey * 0.85f);
                Box(k.Stone, jf.At(0f, 3.15f, 9.05f), new Vector3(2.9f, 0.35f, 0.3f), 180f, grey * 0.85f);
                var keep = rng; rng = new System.Random(621); JailInside(jf, 40f, 18f, 7f, 0.6f, grey); rng = keep;
            }
            // the yard's high wall round it, the gate in front of the door (with its own dice); the mark (where one is thrown
            // out, where the carts stop) and the guards outside the gate
            { var keep = rng; rng = new System.Random(617); JailYard(X - 46f, Y - 36f, X + 38f, Y + 10f, X); rng = keep; }
            Mark("jail", X, Y + 14.5f, 0.1f, Vector3.back);
            Mark("g_jail0", X - 3f, Y + 13.5f, 0.1f, Vector3.back);
            Mark("g_jail1", X + 3.5f, Y + 13.5f, 0.1f, Vector3.back);
        }

        /// <summary>The gates' floors: a flat bed of stone through each gate, three metres out of the wall on both sides
        /// (the ground under it was levelled: the streets come up to it).</summary>
        static void GateFloors()
        {
            foreach (var p in ThebesGen.Pads)
            {
                bool cadmea = Vector2.Distance(p.At, ThebesGen.CadmeaGateP) < 40f;
                float along = cadmea ? 9f : 12f, across = cadmea ? 2f * (3.25f + 3f) : 2f * (4.6f + 3f); // 3 m out past the towers' fronts
                Vector3 dir = new Vector3(p.Along.x, 0f, -p.Along.y).normalized;
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; // local z: along the wall, local x: through it
                float y = G(p.At.x, p.At.y);
                Box(k.Stone, W(p.At.x, y - 0.21f, p.At.y), new Vector3(across, 0.7f, along), yaw, J(WallStone * 0.92f, 0.02f));
                // a kerb of darker stone round its edge
                foreach (float s in new[] { -1f, 1f })
                {
                    Box(k.Stone, W(p.At.x, y - 0.15f, p.At.y) + Quaternion.Euler(0f, yaw, 0f) * new Vector3(s * (across * 0.5f - 0.2f), 0f, 0f), new Vector3(0.4f, 0.66f, along + 0.02f), yaw, J(WallStone * 0.78f));
                    Box(k.Stone, W(p.At.x, y - 0.15f, p.At.y) + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, s * (along * 0.5f - 0.2f)), new Vector3(across + 0.02f, 0.66f, 0.4f), yaw, J(WallStone * 0.78f));
                }
            }
        }

        static void Cadmea()
        {
            var c = ThebesGen.LotOf("cadmea");
            float cx = c.C.x, cy = c.C.y, ra = 168f, rb = 78f;
            // its own ring of walls on the hill, the gate to the north (towards the agora)
            int n = 28;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                Vector2 p = new Vector2(cx + Mathf.Sin(a0) * ra, cy - Mathf.Cos(a0) * rb), q = new Vector2(cx + Mathf.Sin(a1) * ra, cy - Mathf.Cos(a1) * rb);
                float mid = (a0 + a1) * 0.5f * Mathf.Rad2Deg;
                if (Mathf.Abs(Mathf.DeltaAngle(mid, 12f)) < 7f) { GateTowersCadmea(p, q); continue; }
                WallRun(p, q, 3f, 6.5f, 12f);
                if (i % 4 == 0) Tower(p.x, p.y, 6.5f, 9f);
            }
            // the palace: a podium, a porch of columns to the north, the hall, a great roof
            float X = cx, Y = cy - 6f, w = 54f, d = 34f;
            var sp = Span(X, Y, w * 0.5f, d * 0.5f);
            float floor = sp.y + 1.2f, lo = sp.x - 1f;
            Box(k.Stone, W(X, (lo + floor) * 0.5f, Y), new Vector3(w + 4f, floor - lo, d + 8f), 0f, J(WallStone * 1.05f));
            Col(W(X, (lo + floor) * 0.5f, Y), new Vector3(w + 4f, floor - lo, d + 8f));
            for (int s = 0; s < 4; s++) { float h = floor - (s + 1) * 0.3f; Box(k.Stone, W(X, (lo + h) * 0.5f, Y - d * 0.5f - 4f - s * 0.6f), new Vector3(24f, h - lo, 0.6f), 0f, J(Marble)); }
            Ramp(W(X, G(X, Y - d * 0.5f - 9f), Y - d * 0.5f - 9f), W(X, floor, Y - d * 0.5f - 3.8f), 22f);
            Solid(k.Plaster, W(X, floor + 4.5f, Y + 3f), new Vector3(w - 6f, 9f, d - 6f), 0f, J(new Color(0.88f, 0.82f, 0.7f)));
            for (int i = 0; i < 12; i++) Column(k.Stone, W(X - w * 0.5f + 2f + i * (w - 4f) / 11f, floor, Y - d * 0.5f + 1f), 0.5f, 8.5f, J(Marble, 0.03f));
            Box(k.Stone, W(X, floor + 9.1f, Y), new Vector3(w, 1.2f, d), 0f, J(Marble));
            Gable(k.Roof, W(X, floor + 9.7f, Y), w, d, 5.5f, 0f, J(Tile * 0.92f), 0.8f);
            Box(k.Dark, W(X, floor + 2.2f, Y - d * 0.5f + 3.04f), new Vector3(3.6f, 4.4f, 0.1f), 0f, J(Door * 0.9f));
            var red = new Color(0.62f, 0.16f, 0.12f);
            foreach (float s in new[] { -1f, 1f }) Box(k.Cloth, W(X + s * 8f, floor + 5.5f, Y - d * 0.5f + 0.4f), new Vector3(2f, 5f, 0.05f), 0f, red); // the Persians' red hangs from the palace now
            Mark("palace", X, Y - d * 0.5f - 8f, 0.1f, Vector3.forward);
            Mark("g_palace0", X - 6f, Y - d * 0.5f - 6f, 0.1f, Vector3.forward);
            Mark("g_palace1", X + 6f, Y - d * 0.5f - 6f, 0.1f, Vector3.forward);
            Brazier(X - 12f, Y - d * 0.5f - 5f); Brazier(X + 12f, Y - d * 0.5f - 5f);
            // gardens and the house of the Persian envoy
            House(k, X - 70f, Y + 20f, 90f, 22f, 18f, 5f, Kind.Noble);
            House(k, X + 72f, Y + 18f, -90f, 22f, 18f, 5f, Kind.Noble);
            for (int i = 0; i < 6; i++) ThebesLand.Tree("cypress_tree", X - 40f + i * 16f, Y + 34f, R(9f, 12f));
        }

        static void GateTowersCadmea(Vector2 p, Vector2 q)
        {
            Vector2 m = (p + q) * 0.5f, d = (q - p).normalized;
            Vector3 wd = new Vector3(d.x, 0f, -d.y).normalized;
            float wy = Mathf.Atan2(wd.x, wd.z) * Mathf.Rad2Deg;
            Tower(m.x - d.x * 7f, m.y - d.y * 7f, 6.5f, 10f, wy, true);
            Tower(m.x + d.x * 7f, m.y + d.y * 7f, 6.5f, 10f, wy);
            // the wall on, from the towers to the stretch's ends (it was left open there)
            WallRun(p, m - d * 9.4f, 3f, 6.5f, 12f);
            WallRun(m + d * 9.4f, q, 3f, 6.5f, 12f);
            // the lintel over the passage
            float gy = G(m.x, m.y), top = SmoothTop(m.x, m.y, 6.5f), arch = gy + 4.6f;
            Solid(k.Stone, W(m.x, (arch + top) * 0.5f, m.y), new Vector3(3.4f, top - arch, 8f), wy, J(WallStone));
            Mark("cadmea_gate", m.x, m.y + 6f, 0.1f, Vector3.forward);
            Mark("g_cadmea0", m.x - d.x * 2.5f, m.y - 4f, 0.1f, Vector3.forward);
            Mark("g_cadmea1", m.x + d.x * 2.5f, m.y - 4f, 0.1f, Vector3.forward);
        }

        static void Atagino()
        {
            var a = ThebesGen.LotOf("atagino");
            House(k, a.C.x, (AtaginoFront + AtaginoBack) * 0.5f, 0f, 32f, AtaginoBack - AtaginoFront, 6f, Kind.Noble); // 8 m before the lot's middle: the garden closes behind it
            AtaginoGarden();
            Mark("atagino", a.C.x, AtaginoFront - 3f, 0.1f, Vector3.back);
        }

        // ------------------------------------------------------------------ homes you walk into
        /// <summary>The houses of the middling quarters you can walk into (the town's homes: kitchen, bedroom, bathroom; the
        /// large ones two of each), furnished, on a base of stone with steps down to the street.</summary>
        public static readonly List<Gladiator.Town.HouseInterior> Homes = new List<Gladiator.Town.HouseInterior>();
        static readonly List<Gladiator.Town.TownLot> homeLots = new List<Gladiator.Town.TownLot>();
        public const int MaxHomes = 26;

        static bool Home(Kit kit, float X, float Y, float yaw, float w0, float d0)
        {
            if (homeLots.Count >= MaxHomes) return false;
            bool big = w0 >= 10.4f && d0 >= 10f;
            if (!big && (w0 < 9.2f || d0 < 8.6f)) return false;
            float w = big ? 10.4f : 9.2f, d = big ? 10f : 8.6f;
            var sp = Span(X, Y, w * 0.5f + 0.6f, d * 0.5f + 1.4f, yaw);
            if (sp.y - sp.x > 2.4f) return false; // too steep a slope
            float floor = sp.y + 0.3f, lo = sp.x - 0.8f;
            int i = homeLots.Count;
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = W(X, 0f, Y);
            Vector3 L(float x, float y, float z) { var v = c + q * new Vector3(x, 0f, z); v.y = y; return v; }
            // the base, out in front for the doorstep
            Box(kit.Stone, L(0f, (lo + floor) * 0.5f, 0.4f), new Vector3(w + 1.2f, floor - lo, d + 2f), yaw, J(WallStone * 0.85f));
            Col(L(0f, (lo + floor) * 0.5f, 0.4f), new Vector3(w + 1.2f, floor - lo, d + 2f), yaw);
            float doorOff = big ? 0f : (i % 2 == 0 ? -0.18f : 0.18f), dx = doorOff * w;
            {
                var fr = L(dx, 0f, d * 0.5f + 2f);
                float drop = floor - ThebesGen.HeightAt(fr.x, fr.z);
                int n = Mathf.Clamp(Mathf.CeilToInt(drop / 0.25f), 0, 10);
                for (int s = 0; s < n; s++)
                {
                    float hgt = floor - (s + 1) * drop / (n + 1);
                    var p = L(dx, 0f, d * 0.5f + 1.6f + s * 0.4f);
                    float gy = ThebesGen.HeightAt(p.x, p.z);
                    Box(kit.Stone, L(dx, (hgt + gy - 0.5f) * 0.5f, d * 0.5f + 1.6f + s * 0.4f), new Vector3(1.8f, hgt - gy + 0.5f, 0.42f), yaw, J(WallStone * 0.95f));
                    Col(L(dx, (hgt + gy - 0.5f) * 0.5f, d * 0.5f + 1.6f + s * 0.4f), new Vector3(1.8f, hgt - gy + 0.5f, 0.42f), yaw);
                }
            }
            DoorTorch(kit, c, yaw, w, d * 0.5f, dx, floor, big, 1.2f); // the torch by the door
            homeLots.Add(new Gladiator.Town.TownLot
            {
                Id = 3000 + i, Kind = Gladiator.Town.BuildingKind.Domus, Center = L(0f, floor, 0f), Front = q * Vector3.forward, Width = w, Depth = d,
                Floors = 1, Tint = i % 6, RoofTint = i % 4, DoorOffset = doorOff, StairSide = 1, Large = big,
            });
            Mark("home" + i, ThebesGen.PX(L(dx, 0f, d * 0.5f + 1f).x), ThebesGen.PY(L(dx, 0f, d * 0.5f + 1f).z), 0.1f, q * Vector3.forward);
            Houses++;
            if (capture) Placed.Add(Rec(X, Y, yaw, w0, d0, 5f, "entrable"));
            return true;
        }

        static void BuildHomes()
        {
            Homes.Clear();
            if (homeLots.Count == 0) return;
            // the walls plastered and the roofs tiled as the rest of the city's houses (not the town's brick-like stone)
            var walls = new Material[Plasters.Length];
            for (int i = 0; i < walls.Length; i++) walls[i] = PS2Materials.Get("teb_home_wall_" + i, Chapter1Land.Grey(PS2Textures.Sand), Plasters[i]);
            Color[] tiles = { Tile * 0.8f, Tile * 0.74f, new Color(0.58f, 0.3f, 0.2f), new Color(0.5f, 0.25f, 0.17f) };
            var roofs = new Material[tiles.Length];
            for (int i = 0; i < roofs.Length; i++) roofs[i] = PS2Materials.Get("teb_home_roof_" + i, Chapter1Land.Grey(PS2Textures.Cloth), tiles[i]);
            var footing = PS2Materials.Get("teb_home_footing", Chapter1Land.Grey(PS2Textures.Stone), WallStone * 0.85f);
            Homes.AddRange(Gladiator.Town.TownBuilder.BuildHomesAt(models, homeLots, walls, roofs, footing, true));
            int ground = 0; foreach (var h in Homes) if (h.Floor == 0) ground++;
            Debug.Log($"[TEB] homes you walk into: {ground} ({homeLots.FindAll(l => l.Large).Count} large)");
            homeLots.Clear();
        }

        // ------------------------------------------------------------------ the quarters
        static Kit Chunk(float X, float Y)
        {
            int key = Mathf.FloorToInt(X / 180f) + Mathf.FloorToInt(Y / 180f) * 100;
            if (!chunks.TryGetValue(key, out var c)) chunks[key] = c = new Kit();
            return c;
        }

        // the ground the houses already stand on (world x/z centre, yaw, half width, half depth)
        struct Foot { public Vector2 C; public float Yaw, Hw, Hd; }
        static readonly List<Foot> feet = new List<Foot>();

        static Vector2 Ax(float yaw) { float a = yaw * Mathf.Deg2Rad; return new Vector2(Mathf.Cos(a), -Mathf.Sin(a)); }
        static Vector2 Fw(float yaw) { float a = yaw * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a), Mathf.Cos(a)); }

        /// <summary>A house of this size here: clear of the others, the streets, the walls and the places?</summary>
        static bool Free(float X, float Y, float yaw, float hw, float hd, float roadPad)
        {
            var c = new Vector2(X - 800f, 700f - Y);
            Vector2 u = Ax(yaw), f = Fw(yaw);
            foreach (var o in feet)
            {
                Vector2 d = o.C - c;
                if (d.sqrMagnitude > (hw + hd + o.Hw + o.Hd + 2f) * (hw + hd + o.Hw + o.Hd + 2f)) continue;
                Vector2 ou = Ax(o.Yaw), of = Fw(o.Yaw);
                bool apart = false;
                foreach (var axis in new[] { u, f, ou, of })
                {
                    float ra = hw * Mathf.Abs(Vector2.Dot(u, axis)) + hd * Mathf.Abs(Vector2.Dot(f, axis));
                    float rb = o.Hw * Mathf.Abs(Vector2.Dot(ou, axis)) + o.Hd * Mathf.Abs(Vector2.Dot(of, axis));
                    if (Mathf.Abs(Vector2.Dot(d, axis)) > ra + rb + 1.1f) { apart = true; break; }
                }
                if (!apart) return false;
            }
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                {
                    Vector2 p = c + u * (hw * i) + f * (hd * j);
                    float PX = p.x + 800f, PY = 700f - p.y;
                    if (ThebesGen.CityDepth(PX, PY) < 8.5f) return false;
                    if (ThebesGen.InLot(PX, PY, 3f, out _)) return false;
                    if (ThebesGen.RoadDist(PX, PY, out _) < roadPad) return false;
                }
            return true;
        }

        static void Take(float X, float Y, float yaw, float hw, float hd) => feet.Add(new Foot { C = new Vector2(X - 800f, 700f - Y), Yaw = yaw, Hw = hw, Hd = hd });

        static Kind KindAt(float X, float Y) => ThebesGen.Inside(ThebesGen.Noble, X, Y) ? Kind.Noble : ThebesGen.Inside(ThebesGen.Popular, X, Y) ? Kind.Small : Kind.Common;

        static void Size(Kind kind, out float w, out float d, out float h)
        {
            if (kind == Kind.Noble) { w = R(19f, 24f); d = R(17f, 22f); h = R(5f, 6f); }
            else if (kind == Kind.Small) { w = R(6.4f, 8.6f); d = R(6f, 8f); h = R(3.4f, 4.4f); }
            else { w = R(9f, 13.4f); d = R(8f, 11.6f); h = R(4.2f, 6.2f); }
        }

        /// <summary>The houses of the quarters as they were raised (for the map editor: it fixes them, each to move by hand).</summary>
        public static readonly List<ThebesMapFile.House> Placed = new List<ThebesMapFile.House>();
        static bool capture; static float walkRec;
        static ThebesMapFile.House Rec(float X, float Y, float yaw, float w, float d, float h, string kind)
        {
            float R2(float v) => Mathf.Round(v * 100f) / 100f;
            var r = new ThebesMapFile.House { x = R2(X), y = R2(Y), yaw = R2(Mathf.Repeat(yaw, 360f)), w = R2(w), d = R2(d), h = R2(h), kind = kind, walk = R2(walkRec) };
            walkRec = 0f;
            return r;
        }

        static readonly string[] NewLots = { "inn_parra", "inn_tuerto", "ring" };
        /// <summary>A house of the map whose footprint falls on the ground of the taverns or the pit (added after the map was made).</summary>
        static bool OnNewLot(float X, float Y, float yaw, float w, float d)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            foreach (var id in NewLots)
            {
                var l = ThebesGen.LotOf(id); if (l == null) continue;
                for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
                {
                    var v = q * new Vector3(i * w * 0.45f, 0f, j * d * 0.45f);
                    float px = X + v.x, py = Y - v.z;
                    if (Mathf.Abs(px - l.C.x) < l.Half.x + 0.5f && Mathf.Abs(py - l.C.y) < l.Half.y + 0.5f) return true;
                }
            }
            return false;
        }

        static void Quarters()
        {
            feet.Clear();
            Placed.Clear(); capture = true;
            var fixd = ThebesMapFile.FixedHouses;
            int cleared = 0;
            if (fixd != null)
            {
                // the map's own houses, each where it was put (its colours from its place, so they stay)
                foreach (var hs in fixd)
                {
                    if (OnNewLot(hs.x, hs.y, hs.yaw, hs.w, hs.d)) { cleared++; continue; } // (the taverns and the pit stand there now)
                    if (HouseOnSite2(hs)) { cleared++; continue; } // (a work going up there now)
                    rng = new System.Random(Mathf.RoundToInt(hs.x * 10f) * 73856093 ^ Mathf.RoundToInt(hs.y * 10f) * 19349663);
                    if (hs.kind == "entrable" && Home(Chunk(hs.x, hs.y), hs.x, hs.y, hs.yaw, hs.w, hs.d)) continue;
                    if (hs.kind == "entrable") { capture = false; Placed.Add(Rec(hs.x, hs.y, hs.yaw, hs.w, hs.d, hs.h, "entrable")); }
                    WalkTo = hs.walk; House(Chunk(hs.x, hs.y), hs.x, hs.y, hs.yaw, hs.w, hs.d, hs.h, hs.kind == "chica" ? Kind.Small : hs.kind == "noble" ? Kind.Noble : Kind.Common);
                    capture = true;
                }
                capture = false; feet.Clear();
                Debug.Log($"[TEB] houses: {fixd.Count - cleared} from the map ({cleared} left out: on the taverns' or the pit's ground)");
                return;
            }
            // first the houses that front the streets (the main ones first), their doors on the street
            for (int rank = 0; rank <= 2; rank++)
                foreach (var r in ThebesGen.Roads)
                    if (r.Paved && r.Rank == rank) Frontage(r);
            // then the backs of the blocks: the nobles' (wide), the people's (packed), the rest (between)
            Fill(Kind.Noble, 31f);
            Fill(Kind.Small, 11f);
            Fill(Kind.Common, 17f);
            feet.Clear();
            capture = false;
        }

        /// <summary>A row of houses down each side of a street, side by side, facing it.</summary>
        static void Frontage(ThebesGen.Line r)
        {
            float half = r.Width * 0.5f;
            for (int s = 0; s + 1 < r.Pts.Length; s++)
            {
                Vector2 a = r.Pts[s], b = r.Pts[s + 1];
                float len = (b - a).magnitude;
                if (len < 6f) continue;
                Vector2 dir = (b - a) / len, side0 = new Vector2(-dir.y, dir.x);
                foreach (float sg in new[] { -1f, 1f })
                {
                    Vector2 side = side0 * sg;
                    // the way the house looks: back to the street (plan to world: y turns)
                    Vector2 fw = new Vector2(-side.x, side.y);
                    float yaw = Mathf.Atan2(fw.x, fw.y) * Mathf.Rad2Deg;
                    float snapped = Mathf.Round(yaw / 90f) * 90f;
                    bool square = Mathf.Abs(Mathf.DeltaAngle(yaw, snapped)) < 4f;
                    if (square) yaw = snapped;
                    for (float t = 3f; t < len - 3f;)
                    {
                        Vector2 p0 = a + dir * t + side * (half + 6f);
                        if (ThebesGen.Hash(p0.x, p0.y, 21) < 0.07f) { t += 6f; continue; } // a gap: a yard, a passage
                        Kind kind = KindAt(p0.x, p0.y);
                        Size(kind, out float w, out float d, out float h);
                        float back = kind == Kind.Noble ? 1.6f : kind == Kind.Small ? 0.7f : 1.1f;
                        // a home you walk into: on the middling streets, square to them
                        bool home = kind == Kind.Common && square && homeLots.Count < MaxHomes && ThebesGen.Hash(p0.x, p0.y, 15) < 0.14f;
                        if (home) { w = 10.6f; d = 10.2f; back = 3.2f; }
                        Vector2 c = a + dir * (t + w * 0.5f) + side * (half + back + d * 0.5f);
                        if (t + w > len + 2f) break;
                        // on a slope the door stands above the street: back from it as far as its steps reach
                        if (!home)
                        {
                            float run = StairRun(c.x, c.y, yaw, w, d, h);
                            if (run > back) { back = Mathf.Min(run + 0.1f, 3.6f); c = a + dir * (t + w * 0.5f) + side * (half + back + d * 0.5f); }
                        }
                        float hd = home ? d * 0.5f + 1.6f : d * 0.5f;
                        if (!Free(c.x, c.y, yaw, w * 0.5f, hd, 0.4f)) { t += 2f; continue; }
                        if (home && Home(Chunk(c.x, c.y), c.x, c.y, yaw, w, d)) Take(c.x, c.y, yaw, w * 0.5f + 0.6f, hd);
                        else
                        {
                            if (home) { Size(kind, out w, out d, out h); c = a + dir * (t + w * 0.5f) + side * (half + 1.1f + d * 0.5f); float run = StairRun(c.x, c.y, yaw, w, d, h); back = run > 1.1f ? Mathf.Min(run + 0.1f, 3.6f) : 1.1f; c += side * (back - 1.1f); if (!Free(c.x, c.y, yaw, w * 0.5f, d * 0.5f, 0.4f)) { t += 2f; continue; } }
                            WalkTo = back + 0.3f; walkRec = WalkTo; House(Chunk(c.x, c.y), c.x, c.y, yaw, w, d, h, kind);
                            Take(c.x, c.y, yaw, w * 0.5f, d * 0.5f);
                        }
                        t += w + (kind == Kind.Noble ? R(2f, 4f) : kind == Kind.Small ? R(0.3f, 1.2f) : R(0.8f, 2.4f));
                    }
                }
            }
        }

        static void Fill(Kind kind, float step)
        {
            for (float X = 350f; X < 1160f; X += step)
                for (float Y = 540f; Y < 1200f; Y += step)
                {
                    float jx = X + (ThebesGen.Hash(X, Y, 11) - 0.5f) * 2.4f, jy = Y + (ThebesGen.Hash(X, Y, 12) - 0.5f) * 2.4f;
                    bool pop = ThebesGen.Inside(ThebesGen.Popular, jx, jy), nob = ThebesGen.Inside(ThebesGen.Noble, jx, jy);
                    if (kind == Kind.Noble ? !nob : kind == Kind.Small ? !pop : (pop || nob)) continue;
                    Size(kind, out float w, out float d, out float h);
                    if (ThebesGen.Hash(X, Y, 13) < (kind == Kind.Small ? 0.06f : 0.1f)) continue; // a gap: a yard, a garden
                    // the door looks to the nearest street (or a random side)
                    ThebesGen.RoadDist(jx, jy, out var road);
                    float yaw = 90f * Mathf.FloorToInt(ThebesGen.Hash(X, Y, 14) * 4f);
                    if (road != null)
                    {
                        ThebesGen.DistTo(road.Pts, jx, jy, out float along);
                        Vector2 at = PointAt(road.Pts, along), to = at - new Vector2(jx, jy);
                        if (to.magnitude < 40f) { Vector3 wd = new Vector3(to.x, 0f, -to.y); yaw = Mathf.Round(Mathf.Atan2(wd.x, wd.z) * Mathf.Rad2Deg / 90f) * 90f; }
                    }
                    if (!Free(jx, jy, yaw, w * 0.5f, d * 0.5f, 1.2f)) continue;
                    House(Chunk(jx, jy), jx, jy, yaw, w, d, h, kind);
                    Take(jx, jy, yaw, w * 0.5f, d * 0.5f);
                }
        }

        static Vector2 PointAt(Vector2[] pts, float along)
        {
            float run = 0f;
            for (int k2 = 0; k2 + 1 < pts.Length; k2++)
            {
                float len = Vector2.Distance(pts[k2], pts[k2 + 1]);
                if (run + len >= along) return Vector2.Lerp(pts[k2], pts[k2 + 1], (along - run) / Mathf.Max(0.001f, len));
                run += len;
            }
            return pts[pts.Length - 1];
        }
    }
}
