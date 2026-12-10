using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The city's torches: one on the wall beside every house door (two at the nobles' doors), torches on poles along the
    /// main streets every so many metres. Their wood, iron and flames go into the quarter's meshes; their light is lent by a
    /// small pool of lights that go, at night, to the torches nearest the eye (a thousand real lights would cost too much).
    /// </summary>
    public static partial class ThebesCity
    {
        /// <summary>Every torch's flame (the doors', the streets', the lamps put by hand): a guard sees who stands by one.</summary>
        public static readonly List<Vector3> Torches = new List<Vector3>();
        /// <summary>The torches on poles along the streets (the carts and the walkers keep clear of them).</summary>
        public static readonly List<Vector3> RoadPosts = new List<Vector3>();
        public static int DoorTorches { get; private set; }

        static readonly Color Pitch = new Color(0.16f, 0.12f, 0.09f), FireO = new Color(1f, 0.55f, 0.16f), FireY = new Color(1f, 0.86f, 0.42f), FireR = new Color(0.92f, 0.36f, 0.1f);

        static void ClearTorches() { Torches.Clear(); RoadPosts.Clear(); DoorTorches = 0; ThebesLamps.Spots.Clear(); BackWindows.Clear(); SideWalls.Clear(); Stairs = 0; StairSpots.Clear(); Vines = 0; HouseDoors.Clear(); CityGreen.Clear(); ClearLife(); }

        /// <summary>The flames of a torch (crossed blades, a yellow core) in the kit's fire mesh, unlit.</summary>
        static void FireMesh(Kit kit, Vector3 at, float size, float yaw)
        {
            for (int i = 0; i < 3; i++)
            {
                float a = yaw + i * 60f;
                // a tongue narrowing upward: wide orange at the foot, narrower above, a red-orange tip; a yellow heart
                Box(kit.Fire, at + Vector3.up * size * 0.24f, new Vector3(size * 0.52f, size * 0.48f, 0.02f), a, FireO);
                Box(kit.Fire, at + Vector3.up * size * 0.62f, new Vector3(size * 0.36f, size * 0.4f, 0.02f), a, FireO * 0.97f);
                BoxP(kit.Fire, at + Vector3.up * size * 0.95f, new Vector3(size * 0.17f, size * 0.36f, 0.02f), Quaternion.Euler(0f, a, 6f), FireR);
                Box(kit.Fire, at + Vector3.up * size * 0.3f, new Vector3(size * 0.24f, size * 0.46f, size * 0.1f), a, FireY);
            }
        }

        /// <summary>A torch in an iron bracket on a wall: <paramref name="wall"/> on the wall's face, <paramref name="yaw"/> facing out.</summary>
        static void WallTorch(Kit kit, Vector3 wall, float yaw)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 P(float x, float y, float z) => wall + q * new Vector3(x, y, z);
            Box(kit.Iron, P(0f, 0f, 0.02f), new Vector3(0.14f, 0.34f, 0.04f), yaw, Iron);              // the plate
            Box(kit.Iron, P(0f, 0.02f, 0.14f), new Vector3(0.05f, 0.05f, 0.26f), yaw, Iron);           // the arm
            BoxP(kit.Wood, P(0f, 0.16f, 0.27f), new Vector3(0.07f, 0.6f, 0.07f), q * Quaternion.Euler(14f, 0f, 0f), Timber * 0.9f); // the torch, leaning out
            Box(kit.Iron, P(0f, 0.02f, 0.27f), new Vector3(0.13f, 0.06f, 0.13f), yaw, Iron);           // the ring
            Box(kit.Dark, P(0f, 0.45f, 0.34f), new Vector3(0.12f, 0.12f, 0.12f), yaw, Pitch);          // the pitch-soaked head
            var fl = P(0f, 0.5f, 0.35f);
            FireMesh(kit, fl, 0.34f, yaw);
            Torches.Add(fl);
            ThebesLamps.Spots.Add(new ThebesLamps.Spot { At = fl + Vector3.up * 0.45f, Range = 8.5f, Intensity = 1.5f });
        }

        /// <summary>The torches by a house door: the door's centre on the plan of the house (local <paramref name="dx"/>, the front at
        /// local z <paramref name="z"/>), the floor's height; one on the side toward the middle, both at the nobles'.</summary>
        static void DoorTorch(Kit kit, Vector3 c, float yaw, float w, float z, float dx, float foot, bool two, float gap = 1.15f)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            foreach (float s in two ? new[] { -1f, 1f } : new[] { dx > 0.01f ? -1f : 1f })
            {
                float x = dx + s * gap;
                if (Mathf.Abs(x) > w * 0.5f - 0.3f) continue;
                var at = c + q * new Vector3(x, 0f, z); at.y = foot + 2.05f;
                WallTorch(kit, at, yaw);
                DoorTorches++;
            }
        }

        /// <summary>A torch on a wooden pole with a stone foot (a street's): plan <paramref name="X"/>, <paramref name="Y"/>.</summary>
        static void PostTorch(Kit kit, float X, float Y)
        {
            float g = G(X, Y);
            float yaw = Hash01(Mathf.RoundToInt(X * 7f), Mathf.RoundToInt(Y * 7f)) * 90f;
            Box(kit.Stone, W(X, g + 0.05f, Y), new Vector3(0.5f, 0.3f, 0.5f), yaw, J2(WallStone * 0.9f, X, Y));
            Box(kit.Wood, W(X, g + 1.1f, Y), new Vector3(0.12f, 2f, 0.12f), yaw, Timber * 0.85f);
            Box(kit.Iron, W(X, g + 2.08f, Y), new Vector3(0.24f, 0.06f, 0.24f), yaw, Iron);  // the iron cup
            Box(kit.Iron, W(X, g + 2.2f, Y), new Vector3(0.2f, 0.2f, 0.2f), yaw + 45f, Iron);
            Box(kit.Dark, W(X, g + 2.28f, Y), new Vector3(0.16f, 0.1f, 0.16f), yaw, Pitch);
            var fl = W(X, g + 2.32f, Y);
            FireMesh(kit, fl, 0.42f, yaw);
            Col(W(X, g + 1.1f, Y), new Vector3(0.3f, 2.2f, 0.3f));
            Torches.Add(fl); RoadPosts.Add(W(X, g, Y));
            ThebesLamps.Spots.Add(new ThebesLamps.Spot { At = fl + Vector3.up * 0.55f, Range = 11f, Intensity = 1.8f });
        }

        static Color J2(Color c, float X, float Y) { float f = 0.95f + 0.1f * Hash01(Mathf.RoundToInt(X * 3f), Mathf.RoundToInt(Y * 3f)); return new Color(c.r * f, c.g * f, c.b * f, 1f); }

        /// <summary>Torches on poles along the city's streets: the main ones every 22 m, the streets every 34 m, on alternate
        /// sides, at the edge of the paving; none where a house, a wall, a place or another street stands.</summary>
        static void RoadTorches()
        {
            Physics.SyncTransforms();
            int n = 0;
            var taken = new List<Vector2>();
            foreach (var l in ThebesGen.Roads)
            {
                if (!l.Paved || l.Rank > 1 || l.Pts == null || l.Pts.Length < 2) continue;
                float step = l.Rank == 0 ? 22f : 34f, off = l.Width * 0.5f + 0.55f;
                float run = step * 0.5f; int side = (l.Id ?? "").Length % 2 == 0 ? 1 : -1;
                for (int i = 0; i + 1 < l.Pts.Length; i++)
                {
                    Vector2 a = l.Pts[i], b = l.Pts[i + 1], ab = b - a; float len = ab.magnitude;
                    if (len < 0.5f) continue;
                    Vector2 dir = ab / len, nrm = new Vector2(-dir.y, dir.x);
                    for (; run < len; run += step)
                    {
                        side = -side;
                        Vector2 p = a + dir * run + nrm * (off * side);
                        if (Mathf.Min(run, len - run) < 6f && i + 1 < l.Pts.Length - 1 || Mathf.Min(run, len - run) < 4f) continue; // not at a corner
                        if (ThebesGen.CityDepth(p.x, p.y) < 6f) continue;
                        if (ThebesGen.InLot(p.x, p.y, 1f, out _)) continue;
                        if (ThebesGen.RoadDist(p.x, p.y, out var near) < 0.3f && near != l) continue;
                        if (OnOtherRoad(p, l)) continue;
                        bool close = false; foreach (var t in taken) if ((t - p).sqrMagnitude < 10f * 10f) { close = true; break; }
                        if (close) continue;
                        var wp = W(p.x, G(p.x, p.y) + 1.2f, p.y);
                        if (Physics.CheckBox(wp, new Vector3(0.45f, 1f, 0.45f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
                        PostTorch(Chunk(p.x, p.y), p.x, p.y);
                        taken.Add(p); n++;
                    }
                    run -= len;
                }
            }
            Debug.Log($"[TEB] torches: {DoorTorches} by the doors, {n} on poles along the streets");
        }

        /// <summary>Does this plan point lie on the paving of a street other than <paramref name="mine"/>?</summary>
        static bool OnOtherRoad(Vector2 p, ThebesGen.Line mine)
        {
            foreach (var o in ThebesGen.Roads)
            {
                if (o == mine || o.Pts == null) continue;
                for (int i = 0; i + 1 < o.Pts.Length; i++)
                {
                    Vector2 a = o.Pts[i], ab = o.Pts[i + 1] - a; float ll = ab.sqrMagnitude;
                    float t = ll > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ll) : 0f;
                    if ((p - (a + ab * t)).sqrMagnitude < (o.Width * 0.5f + 0.6f) * (o.Width * 0.5f + 0.6f)) return true;
                }
            }
            return false;
        }
    }

    /// <summary>
    /// The light of the city's torches: a few lights that, at night, go to the torches nearest the eye (and flicker there).
    /// By day they are all out.
    /// </summary>
    public class ThebesLamps : MonoBehaviour
    {
        public struct Spot { public Vector3 At; public float Range, Intensity; }
        public static readonly List<Spot> Spots = new List<Spot>();
        public const int Pool = 24;
        const float Reach = 55f;
        public static int Lit { get; private set; }

        readonly Light[] lights = new Light[Pool];
        readonly TorchFlicker[] flick = new TorchFlicker[Pool];
        readonly int[] at = new int[Pool];
        float next;
        readonly List<(float d, int i)> near = new List<(float, int)>();

        void Awake()
        {
            for (int i = 0; i < Pool; i++)
            {
                var l = new GameObject("TorchLight" + i).AddComponent<Light>();
                l.transform.SetParent(transform, false);
                l.type = LightType.Point; l.color = new Color(1f, 0.64f, 0.32f); l.shadows = LightShadows.None; l.enabled = false;
                lights[i] = l; at[i] = -1;
                flick[i] = l.gameObject.AddComponent<TorchFlicker>(); flick[i].Light = l; flick[i].enabled = false;
            }
        }

        public static bool Dark => Thebes.Hour < 6.8f || Thebes.Hour > 18.3f;

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.35f;
            var cam = Camera.main;
            if (!Dark || cam == null || Spots.Count == 0) { Off(); return; }
            Vector3 eye = cam.transform.position;
            near.Clear();
            for (int i = 0; i < Spots.Count; i++)
            {
                float d = (Spots[i].At - eye).sqrMagnitude;
                if (d < Reach * Reach) near.Add((d, i));
            }
            near.Sort((a, b) => a.d.CompareTo(b.d));
            int keep = Mathf.Min(Pool, near.Count);
            var want = new HashSet<int>(); for (int i = 0; i < keep; i++) want.Add(near[i].i);
            // the lights already on a wanted torch stay; the others go to the torches left
            var free = new List<int>();
            for (int j = 0; j < Pool; j++) { if (at[j] >= 0 && want.Contains(at[j])) want.Remove(at[j]); else free.Add(j); }
            int f = 0;
            foreach (int s in want)
            {
                if (f >= free.Count) break;
                int j = free[f++]; var sp = Spots[s];
                at[j] = s; lights[j].transform.position = sp.At; lights[j].range = sp.Range; flick[j].BaseIntensity = sp.Intensity;
                lights[j].enabled = true; flick[j].enabled = true;
            }
            for (; f < free.Count; f++) { int j = free[f]; at[j] = -1; lights[j].enabled = false; flick[j].enabled = false; }
            Lit = 0; for (int j = 0; j < Pool; j++) if (lights[j].enabled) Lit++;
        }

        void Off()
        {
            for (int j = 0; j < Pool; j++) { at[j] = -1; if (lights[j] != null) { lights[j].enabled = false; flick[j].enabled = false; } }
            Lit = 0;
        }
    }
}
