using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The city wall's towers one goes into and up (as the watchtower of the first chapter): a door at the foot on the
    /// city's side, stairs of stone along the inside walls, a flight to each wall and a landing in each corner, up to the
    /// floor at the height of the wall's walk, where an opening on each side where the wall comes in leads out onto it;
    /// one more flight to the top, its floor and its merlons. A railing round each stairwell; a torch at the foot and
    /// one at the walk's floor.
    /// </summary>
    public static partial class ThebesCity
    {
        /// <summary>A tower one climbs: outside its door, the way up (the corners, in order) to the walk's floor, the ways out
        /// onto the wall, the way on up to its top.</summary>
        public class Climb { public Vector3 Out, Floor, Top; public float Walk, TopY, Foot; public int Flights; public List<Vector3> Up = new List<Vector3>(), ToTop = new List<Vector3>(); public List<(Vector3 door, Vector3 wall)> Ways = new List<(Vector3, Vector3)>(); }
        public static readonly List<Climb> Climbs = new List<Climb>();

        /// <summary>How far from a tower's middle a wall leaving it toward <paramref name="dir"/> (plan) comes out of it.</summary>
        static float TowerExit(float size, float yaw, Vector2 dir)
        {
            Vector3 l = Quaternion.Inverse(Quaternion.Euler(0f, yaw, 0f)) * new Vector3(dir.x, 0f, -dir.y);
            return size * 0.5f / Mathf.Max(0.05f, Mathf.Max(Mathf.Abs(l.x), Mathf.Abs(l.z)));
        }

        static Vector3 FaceN(int f) { f = ((f % 4) + 4) % 4; return f == 0 ? Vector3.forward : f == 1 ? Vector3.right : f == 2 ? Vector3.back : Vector3.left; }

        /// <summary>A tower of the city wall that one goes up: at (X, Y) on the plan, <paramref name="size"/> square, turned
        /// <paramref name="yaw"/>; the wall's walk <paramref name="tall"/> over the ground, its top <paramref name="extra"/>
        /// higher; <paramref name="ways"/> the ways (plan) the walls leave it by (an opening on the walk to each).</summary>
        static void WalkTower(float X, float Y, float size, float yaw, float tall, float extra, List<Vector2> ways, bool fire)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            const float t = 0.7f, Lw = 1.2f;
            float a = size * 0.5f, i = a - t, run = 2f * (i - Lw);
            var sp = Span(X, Y, a, a, yaw);
            float lo = sp.x - 2f, b = sp.y + 0.15f;
            float yw = SmoothTop(X, Y, tall);
            float T = yw + Mathf.Clamp(sp.y + tall + extra + 0.6f - yw, 2.8f, run * 0.8f);
            Vector3 C = W(X, 0f, Y);
            // a point by a face: u along it, v out from the middle
            Vector3 FP(int f, float u, float v, float y) { var p = C + q * (FaceN(f) * v + Vector3.Cross(Vector3.up, FaceN(f)) * u); p.y = y; return p; }
            Vector3 FS(int f, float su, float sy, float sv) => (((f % 4) + 4) % 4) % 2 == 0 ? new Vector3(su, sy, sv) : new Vector3(sv, sy, su);
            void FBox(MeshBuilder m, int f, float u, float v, float y, float su, float sy, float sv, Color c, bool solid)
            {
                if (su <= 0.01f || sy <= 0.01f || sv <= 0.01f) return;
                if (solid) Solid(m, FP(f, u, v, y), FS(f, su, sy, sv), yaw, c); else Box(m, FP(f, u, v, y), FS(f, su, sy, sv), yaw, c);
            }
            float FaceYaw(int f) => yaw + f * 90f;

            // ---- the openings onto the walk (on the face each wall comes in by)
            var holes = new List<Vector4>[4]; for (int f = 0; f < 4; f++) holes[f] = new List<Vector4>(); // (u0, u1, y0, y1)
            var door = new bool[4];
            var outs = new List<(Vector3 door, Vector3 wall)>();
            foreach (var w in ways)
            {
                Vector3 l = Quaternion.Inverse(q) * new Vector3(w.x, 0f, -w.y);
                int f = Mathf.Abs(l.z) >= Mathf.Abs(l.x) ? (l.z > 0f ? 0 : 2) : (l.x > 0f ? 1 : 3);
                float ex = a / Mathf.Max(Mathf.Abs(l.x), Mathf.Abs(l.z));
                float u = Mathf.Clamp(Vector3.Dot(l * ex, Vector3.Cross(Vector3.up, FaceN(f))), -(i - 1.4f), i - 1.4f);
                holes[f].Add(new Vector4(u - 1.3f, u + 1.3f, yw, yw + 2.7f)); door[f] = true;
                var wp = C + new Vector3(w.x, 0f, -w.y) * (ex + 3f); wp.y = yw;
                outs.Add((FP(f, u, a - 0.2f, yw), wp));
            }
            // the face toward the city: its door at the foot (the last flight runs along it, high over the door)
            int fin = -1; float best = -1e9f;
            for (int f = 0; f < 4; f++)
            {
                if (door[f]) continue;
                var p = FP(f, 0f, a + 6f, 0f);
                float depth = ThebesGen.CityDepth(ThebesGen.PX(p.x), ThebesGen.PY(p.z));
                if (depth > best) { best = depth; fin = f; }
            }
            if (fin < 0) { Tower(X, Y, size, tall + extra, yaw, fire); return; }
            holes[fin].Add(new Vector4(-0.9f, 0.9f, b, b + 2.6f));
            int ftop = !door[(fin + 2) % 4] ? (fin + 2) % 4 : !door[(fin + 1) % 4] ? (fin + 1) % 4 : !door[(fin + 3) % 4] ? (fin + 3) % 4 : -1;

            // ---- the foot (solid to the floor), the four walls with their openings
            Solid(k.Stone, W(X, (lo + b) * 0.5f, Y), new Vector3(size, b - lo, size), yaw, J(WallStone * 1.04f, 0.03f));
            Color ws = J(WallStone * 1.04f, 0.03f);
            for (int f = 0; f < 4; f++)
            {
                var hs = holes[f]; hs.Sort((p, r) => p.x.CompareTo(r.x));
                float cu = -a, v = a - t * 0.5f;
                foreach (var h in hs)
                {
                    FBox(k.Stone, f, (cu + h.x) * 0.5f, v, (b + T) * 0.5f, h.x - cu, T - b, t, ws, true);
                    FBox(k.Stone, f, (h.x + h.y) * 0.5f, v, (b + h.z) * 0.5f, h.y - h.x, h.z - b, t, ws, true);
                    FBox(k.Stone, f, (h.x + h.y) * 0.5f, v, (h.w + T) * 0.5f, h.y - h.x, T - h.w, t, ws, true);
                    cu = h.y;
                }
                FBox(k.Stone, f, (cu + a) * 0.5f, v, (b + T) * 0.5f, a - cu, T - b, t, ws, true);
                // slits on the walls with no opening
                if (hs.Count == 0)
                    for (float y = b + 2.4f; y < T - 1.5f; y += 3.4f)
                        foreach (float u in new[] { -a * 0.45f, a * 0.45f })
                            FBox(k.Dark, f, u, a + 0.03f, y, 0.3f, 1.1f, 0.06f, Hole, false);
                // a stone lintel over each opening onto the walk
                foreach (var h in hs) if (h.z > b + 1f) { FBox(k.Stone, f, (h.x + h.y) * 0.5f, a + 0.05f, h.w + 0.15f, h.y - h.x + 0.5f, 0.3f, 0.25f, J(Marble * 0.95f), false); }
            }
            // the door at the foot: its frame, a step or several up to it
            FBox(k.Wood, fin, 0f, a + 0.05f, b + 2.73f, 2.2f, 0.26f, 0.3f, J(Timber * 0.8f), false);
            foreach (float s in new[] { -1f, 1f }) FBox(k.Stone, fin, s * 1.02f, a + 0.05f, b + 1.3f, 0.26f, 2.6f, 0.3f, J(WallStone * 1.12f), false);
            {
                var dp = FP(fin, 0f, a + 1f, 0f);
                float gy = G(ThebesGen.PX(dp.x), ThebesGen.PY(dp.z));
                if (b - gy > 0.2f)
                {
                    int ns = Mathf.CeilToInt((b - gy) / 0.28f);
                    for (int s = 0; s < ns; s++)
                    {
                        float h = (b - gy) * (s + 1) / ns;
                        FBox(k.Stone, fin, 0f, a + 0.25f + (ns - 1 - s) * 0.42f, gy - 0.4f + (h + 0.4f) * 0.5f, 2.2f, h + 0.4f, 0.45f, J(WallStone * 1.02f, 0.04f), true);
                    }
                }
            }

            // ---- the stairs: a flight along each wall, a landing in each corner, the last along the city's side
            void Flight(int f, float y0, float y1)
            {
                Vector3 s0 = FP(f, -(i - Lw), i - Lw * 0.5f, y0), s1 = FP(f, i - Lw, i - Lw * 0.5f, y1), d = s1 - s0;
                float len = d.magnitude; var rot = Quaternion.LookRotation(d / len, Vector3.up);
                Vector3 mid = (s0 + s1) * 0.5f + rot * Vector3.down * 0.14f;
                BoxP(k.Stone, mid, new Vector3(Lw, 0.28f, len + 0.2f), rot, J(WallStone * 0.92f, 0.04f));
                PS2Spawn.BoxCollider(cols, mid, new Vector3(Lw, 0.28f, len + 0.2f), rot);
                int ns = Mathf.Max(3, Mathf.RoundToInt((y1 - y0) / 0.24f));
                float flat = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                for (int s = 0; s < ns; s++)
                {
                    Vector3 p = Vector3.Lerp(s0, s1, (s + 0.5f) / ns);
                    Box(k.Stone, p, new Vector3(Lw - 0.04f, (y1 - y0) / ns + 0.02f, run / ns), flat, J(WallStone * 1.06f, 0.05f));
                }
            }
            void Landing(int f, float y) => FBox(k.Stone, f, i - Lw * 0.5f, i - Lw * 0.5f, y - 0.15f, Lw, 0.3f, Lw, J(WallStone * 0.95f, 0.04f), true);
            // a railing round a stairwell (along face f, open where the stair comes up at its high end)
            void Railing2(int f, float y)
            {
                FBox(k.Wood, f, -0.45f, i - Lw - 0.07f, y + 0.5f, run - 0.9f, 1f, 0.12f, J(Timber * 0.9f), true);
                FBox(k.Wood, f, -(i - Lw) + 0.07f, i - Lw * 0.5f, y + 0.5f, 0.12f, 1f, Lw, J(Timber * 0.9f), true);
            }
            float R = yw - b;
            int nF = Mathf.Clamp(Mathf.FloorToInt(R / 2.4f), 1, 4); float r = R / nF;
            for (int j = 0; j < nF; j++)
            {
                int f = fin - (nF - 1 - j);
                Flight(f, b + j * r, b + (j + 1) * r);
                if (j < nF - 1) Landing(f, b + (j + 1) * r);
            }
            // ---- the walk's floor (the stairwell open over the last flight)
            void FloorWithWell(int f, float y, float th, float outer)
            {
                FBox(k.Stone, f, 0f, (-outer + i - Lw) * 0.5f, y - th * 0.5f, 2f * outer, th, outer + i - Lw, J(WallStone * 0.9f, 0.03f), true);
                FBox(k.Stone, f, 0f, (i + outer) * 0.5f, y - th * 0.5f, 2f * outer, th, outer - i, J(WallStone * 0.9f, 0.03f), true);
                foreach (float s in new[] { -1f, 1f }) FBox(k.Stone, f, s * (i - Lw + outer) * 0.5f, i - Lw * 0.5f, y - th * 0.5f, outer - (i - Lw), th, Lw, J(WallStone * 0.9f, 0.03f), true);
            }
            FloorWithWell(fin, yw, 0.4f, i);
            Railing2(fin, yw);
            // ---- up to the top: one flight along a wall with no opening, the top's floor open over it
            if (ftop >= 0)
            {
                Flight(ftop, yw, T);
                FloorWithWell(ftop, T, 0.6f, a + 0.55f);
                Railing2(ftop, T);
            }
            else Box(k.Stone, W(X, T - 0.3f, Y), new Vector3(size + 1.1f, 0.6f, size + 1.1f), yaw, J(WallStone * 1.1f, 0.03f));
            // the merlons round the top, a parapet one cannot step over
            for (int f = 0; f < 4; f++)
            {
                FBox(k.Stone, f, 0f, a + 0.25f, T + 0.5f, size + 1.1f, 1f, 0.6f, J(WallStone * 1.01f, 0.03f), false);
                for (int s = -1; s <= 1; s++) FBox(k.Stone, f, s * size * 0.36f, a + 0.25f, T + 1.4f, 1.2f, 0.8f, 0.62f, J(WallStone, 0.05f), false);
                var pc = FP(f, 0f, a + 0.25f, T + 0.65f);
                Col(pc, FS(f, size + 1.1f, 1.3f, 0.6f), yaw);
            }
            // torches: at the foot inside the door, on the walk's floor
            WallTorch(k, FP(fin, 1.7f, i, b + 1.9f), FaceYaw(fin) + 180f);
            WallTorch(k, FP(fin, 0f, i, yw + 1.9f), FaceYaw(fin) + 180f);
            if (fire) Brazier(X, Y, false, T, 14f);
            // the way up, for the tests
            var cl = new Climb { Walk = yw, TopY = T, Foot = b, Flights = nF };
            { var o = FP(fin, 0f, a + 2.2f, 0f); o.y = ThebesGen.HeightAt(o.x, o.z); cl.Out = o; }
            cl.Up.Add(FP(fin, 0f, i - 1.6f, b));
            for (int j = 0; j < nF; j++) { int f = fin - (nF - 1 - j); cl.Up.Add(FP(f, -(i - Lw * 0.5f), i - Lw * 0.5f, b + j * r)); cl.Up.Add(FP(f, i - Lw * 0.5f, i - Lw * 0.5f, b + (j + 1) * r)); }
            cl.Floor = FP(0, 0f, 0f, yw);
            cl.Ways.AddRange(outs);
            if (ftop >= 0) { cl.ToTop.Add(FP(ftop, -(i - Lw * 0.5f), i - Lw * 0.5f, yw)); cl.ToTop.Add(FP(ftop, i - Lw * 0.5f, i - Lw * 0.5f, T)); cl.ToTop.Add(FP(0, 0f, 0f, T)); }
            cl.Top = FP(0, 0f, 0f, T);
            Climbs.Add(cl);
            Towers++;
        }
    }
}
