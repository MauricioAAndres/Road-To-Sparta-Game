using System.Collections.Generic;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// Two more works going up in the middle of Thebes, each on ground the city left free (found once the houses stand:
    /// no house, wall, stall, road or thing of the map's in it, its front toward the nearest street):
    /// a temple rising on its steps (the back columns whole under a beam, the side ones a few drums high, the front only
    /// their bases; the drums and a capital waiting, shear legs lifting one, a scaffold round a column), and a big house
    /// of mudbrick (its walls rising, the floor above framed in timber, a scaffold, and before it the brickmakers' yard:
    /// the mud pit, the straw, the bricks drying in rows, the moulds). Their own dice; the builders: "site0_*", "site1_*".
    /// </summary>
    public static partial class ThebesCity
    {
        public static readonly List<Vector3> Sites = new List<Vector3>(); // (plan X, Y, yaw)
        static readonly List<Vector2> SiteHalf = new List<Vector2>();
        static readonly Vector2[] SiteSize = { new Vector2(8.5f, 11.5f), new Vector2(8f, 12f), new Vector2(12f, 10.5f) };
        public static int SiteHousesLeft;

        /// <summary>Where the two works go, chosen before the houses rise: near the middle of the city, off the streets
        /// (their front toward one), clear of the city's public buildings and places, on ground nearly flat, where stood no
        /// more than two of the map's plain houses (those are left out, as on the taverns' ground: each house has its own
        /// dice, the rest of the city is as it was).</summary>
        static void PlanSites()
        {
            Physics.SyncTransforms();
            Sites.Clear(); SiteHalf.Clear(); SiteHousesLeft = 0;
            var away = new List<Vector2> { new Vector2(946f, 630f), new Vector2(730f, 840f), new Vector2(712f, 852f) };
            var cand = new List<Vector2>();
            for (float Y = 600f; Y <= 1020f; Y += 3f) for (float X = 520f; X <= 1060f; X += 3f) cand.Add(new Vector2(X, Y));
            Vector2 mid = new Vector2(770f, 840f);
            cand.Sort((a, b) => (a - mid).sqrMagnitude.CompareTo((b - mid).sqrMagnitude));
            int tried = 0;
            // (the third: the theatre, bigger: it may take up to six plain houses, a little more slope)
            for (int s = 0; s < 3; s++)
            {
                float hw = SiteSize[s].x, hd = SiteSize[s].y;
                bool got = false;
                roomHouses = s == 2 ? 6 : 2; roomSlope = s == 2 ? 3.2f : 2.2f;
                foreach (var c in cand)
                {
                    bool near = false; foreach (var a in away) if ((a - c).magnitude < (s == 2 ? 45f : 70f)) near = true;
                    if (near) continue;
                    if (ThebesGen.CityDepth(c.x, c.y) < hd + 8f || ThebesGen.InLot(c.x, c.y, hd + 2f, out _)) continue;
                    float bestYaw = -1f, bestFront = 1e9f; int bestHouses = 0;
                    for (int r = 0; r < 4; r++)
                    {
                        float yaw = r * 90f;
                        tried++;
                        if (!Room(c.x, c.y, hw, hd, yaw, out int houses)) continue;
                        var q = Quaternion.Euler(0f, yaw, 0f);
                        var fv = q * new Vector3(0f, 0f, hd + 3f);
                        float front = ThebesGen.RoadDist(c.x + fv.x, c.y - fv.z, out _);
                        if (front < bestFront) { bestFront = front; bestYaw = yaw; bestHouses = houses; }
                    }
                    if (bestYaw < 0f || bestFront > 6f) continue;
                    Sites.Add(new Vector3(c.x, c.y, bestYaw)); SiteHalf.Add(new Vector2(hw, hd));
                    SiteHousesLeft += bestHouses;
                    away.Add(c);
                    got = true; break;
                }
                if (!got) Debug.Log($"[TEB] no room for the work {s}");
            }
            Debug.Log($"[TEB] the new works: {string.Join("; ", Sites.ConvertAll(v => $"({v.x:0},{v.y:0}) yaw {v.z:0}"))}, {SiteHousesLeft} houses of the map left out for them ({tried} tries; turned down: slope {Why[0]}, something built {Why[1]}, road {Why[2]}, lot {Why[3]}, houses {Why[4]})");
        }

        static bool HouseOnSite2(ThebesMapFile.House h)
        {
            for (int i = 0; i < Sites.Count; i++) if (HouseOnSite(h, Sites[i].x, Sites[i].y, SiteHalf[i].x, SiteHalf[i].y, Sites[i].z)) return true;
            return false;
        }

        /// <summary>Is a plan point on the ground of one of the new works?</summary>
        public static bool InSite(float X, float Y, float pad)
        {
            for (int i = 0; i < Sites.Count; i++) if (Inside(X, Y, Sites[i].x, Sites[i].y, SiteHalf[i].x + pad, SiteHalf[i].y + pad, Sites[i].z)) return true;
            return false;
        }

        /// <summary>The works themselves, once the city stands round them (what small things stand on their ground, cleared).</summary>
        static void NewSites()
        {
            Physics.SyncTransforms();
            for (int s = 0; s < Sites.Count; s++)
            {
                var v = Sites[s]; var h = SiteHalf[s];
                var sp = Span(v.x, v.y, h.x, h.y, v.z);
                int cleared = 0;
                foreach (var hit in Physics.OverlapBox(W(v.x, sp.y + 2.6f, v.y), new Vector3(h.x, 2f, h.y), Quaternion.Euler(0f, v.z, 0f), ~0, QueryTriggerInteraction.Ignore))
                {
                    var m = MapThing(hit.transform);
                    if (m == null) continue;
                    foreach (var cl in m.GetComponentsInChildren<Collider>()) cl.enabled = false;
                    Object.Destroy(m); cleared++;
                }
                if (s == 0) TempleRising(v.x, v.y, v.z); else if (s == 1) MudbrickHouse(v.x, v.y, v.z); else Theater(v.x, v.y, v.z);
                Debug.Log($"[TEB] work {s} built at ({v.x:0},{v.y:0}) ({cleared} small things cleared)");
            }
        }

        static readonly int[] Why = new int[6];
        static int roomHouses = 2; static float roomSlope = 2.2f;
        static bool Room(float X, float Y, float hw, float hd, float yaw, out int houses)
        {
            houses = 0;
            var sp = Span(X, Y, hw, hd, yaw);
            if (sp.y - sp.x > roomSlope) { Why[0]++; return false; }
            var q = Quaternion.Euler(0f, yaw, 0f);
            for (float a = -hw; a <= hw + 0.01f; a += 2f)
                for (float b = -hd; b <= hd + 0.01f; b += 2f)
                {
                    var o = q * new Vector3(a, 0f, b);
                    float px = X + o.x, py = Y - o.z;
                    if (ThebesGen.RoadDist(px, py, out _) < 1.5f) { Why[2]++; return false; }
                    if (ThebesGen.InLot(px, py, 1f, out _)) { Why[3]++; return false; }
                }
            // the public buildings (the houses are not up yet)
            if (Physics.CheckBox(W(X, sp.y + 2.6f, Y), new Vector3(hw, 2f, hd), q, ~0, QueryTriggerInteraction.Ignore)) { Why[1]++; return false; }
            var fx = ThebesMapFile.FixedHouses;
            if (fx != null)
                foreach (var h in fx)
                {
                    if (Mathf.Abs(h.x - X) > hw + hd + h.w + h.d) continue;
                    if (!HouseOnSite(h, X, Y, hw, hd, yaw)) continue;
                    if (h.kind == "entrable" || h.kind == "noble" || ++houses > roomHouses) { Why[4]++; return false; }
                }
            return true;
        }

        /// <summary>Does a house of the map stand (in part) on the box? (its corners, its middle, the box's corners in it)</summary>
        static bool HouseOnSite(ThebesMapFile.House h, float X, float Y, float hw, float hd, float yaw)
        {
            var hq = Quaternion.Euler(0f, h.yaw, 0f);
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
                {
                    var v = hq * new Vector3(i * h.w * 0.5f, 0f, j * h.d * 0.5f);
                    if (Inside(h.x + v.x, h.y - v.z, X, Y, hw + 0.6f, hd + 0.6f, yaw)) return true;
                }
            var q = Quaternion.Euler(0f, yaw, 0f);
            for (int i = -1; i <= 1; i += 2) for (int j = -1; j <= 1; j += 2)
                {
                    var v = q * new Vector3(i * hw, 0f, j * hd);
                    if (Inside(X + v.x, Y - v.z, h.x, h.y, h.w * 0.5f, h.d * 0.5f, h.yaw)) return true;
                }
            return false;
        }

        /// <summary>The small things of the map put about the streets (pots, trees, torches, fences): cleared to make room
        /// for a work. Not the houses, the walls, the stalls (those are the city's colliders).</summary>
        static readonly List<GameObject> Soft = new List<GameObject>();
        static GameObject MapThing(Transform t)
        {
            while (t != null && t.parent != models) t = t.parent;
            if (t == null) return null;
            string n = t.name;
            if (n.Contains("stall") || n.Contains("house") || n.Contains("tent") || n.Contains("statue")) return null;
            return t.gameObject;
        }

        static bool Inside(float px, float py, float X, float Y, float hw, float hd, float yaw)
        {
            var o = Quaternion.Euler(0f, -yaw, 0f) * new Vector3(px - X, 0f, -(py - Y));
            return Mathf.Abs(o.x) < hw && Mathf.Abs(o.z) < hd;
        }

        static void Drum(Vector3 foot, float r, float h, Color c) => Lathe(k.Stone, foot, h, new[] { r / h, 0f, r / h, 1f, 0f, 1f }, c, 12);

        /// <summary>A fence of stakes from one point of the frame to another (on the ground), with its rails.</summary>
        static void StakeFence(Frame g, float x0, float z0, float x1, float z1)
        {
            Color stake = J(Timber * 0.8f);
            var a = g.Plan(x0, z0); var b = g.Plan(x1, z1);
            float L = Vector2.Distance(a, b); int n = Mathf.Max(1, Mathf.CeilToInt(L / 1.6f));
            for (int i = 0; i <= n; i++) { var p = Vector2.Lerp(a, b, i / (float)n); Box(k.Wood, W(p.x, G(p.x, p.y) + 0.55f, p.y), new Vector3(0.1f, 1.1f, 0.1f), 0f, stake); }
            for (int i = 0; i < n; i++)
            {
                var p = Vector2.Lerp(a, b, (i + 0.5f) / n); var d = b - a; float yaw = Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg;
                Box(k.Wood, W(p.x, G(p.x, p.y) + 0.8f, p.y), new Vector3(0.08f, 0.1f, L / n + 0.05f), yaw, stake);
                Box(k.Wood, W(p.x, G(p.x, p.y) + 0.4f, p.y), new Vector3(0.06f, 0.08f, L / n + 0.05f), yaw, stake);
                Col(W(p.x, G(p.x, p.y) + 0.45f, p.y), new Vector3(0.12f, 0.9f, L / n), yaw);
            }
        }

        static void ShearLegs(Frame g, float x, float z, float h, Color load, bool drum)
        {
            Vector3 top = g.Ground(x, z, h);
            foreach (var (dx, dz) in new[] { (-1.3f, 1f), (1.3f, 1f), (0f, -1.4f) })
            {
                Vector3 b0 = g.Ground(x + dx, z + dz), d = top - b0;
                var q = Quaternion.LookRotation(d.normalized, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
                BoxP(k.Wood, (b0 + top) * 0.5f, new Vector3(0.16f, d.magnitude + 0.3f, 0.16f), q, J(Timber * 0.85f));
                Col(b0 + Vector3.up * 0.6f, new Vector3(0.25f, 1.2f, 0.25f));
            }
            Box(k.Dark, top + Vector3.down * (h * 0.3f), new Vector3(0.04f, h * 0.6f, 0.04f), 0f, new Color(0.45f, 0.38f, 0.28f));
            Vector3 hang = top + Vector3.down * (h * 0.6f + 0.4f);
            if (drum) Drum(hang - Vector3.up * 0.4f, 0.5f, 0.85f, load); else Box(k.Stone, hang, new Vector3(0.9f, 0.5f, 0.6f), g.Yaw + 10f, load);
            Box(k.Wood, top, new Vector3(0.3f, 0.3f, 0.3f), 0f, J(Timber * 0.7f));
        }

        /// <summary>Poles, a floor of planks and its ladder: a scaffold <paramref name="len"/> long along local z at x, its floor at h.</summary>
        static void Scaffold(Frame f, float x, float z0, float len, float h)
        {
            Color pole = J(Timber * 0.85f), plank = J(Timber * 1.15f);
            int n = Mathf.Max(2, Mathf.CeilToInt(len / 2.8f) + 1);
            for (int i = 0; i < n; i++) foreach (float dx in new[] { -0.4f, 0.4f })
                    Solid(k.Wood, f.At(x + dx, (h + 1.2f) * 0.5f - 0.3f, z0 + i * len / (n - 1)), new Vector3(0.11f, h + 1.2f + 0.6f, 0.11f), f.Yaw, pole);
            Solid(k.Wood, f.At(x, h, z0 + len * 0.5f), new Vector3(1f, 0.07f, len), f.Yaw, plank);
            Box(k.Wood, f.At(x + 0.4f, h + 1f, z0 + len * 0.5f), new Vector3(0.06f, 0.06f, len), f.Yaw, pole);
            for (int i = 0; i < n; i++) Box(k.Wood, f.At(x, h - 0.1f, z0 + i * len / (n - 1)), new Vector3(1f, 0.1f, 0.1f), f.Yaw, pole);
            Vector3 a = f.At(x - 0.5f - h * 0.35f, 0f, z0 + 0.3f), b = f.At(x - 0.5f, h + 0.1f, z0 + 0.3f), d = b - a;
            var q = Quaternion.LookRotation(d.normalized, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
            foreach (float s in new[] { -0.22f, 0.22f }) BoxP(k.Wood, (a + b) * 0.5f + f.Dir(0f, s), new Vector3(0.06f, d.magnitude, 0.06f), q, pole);
            int rungs = Mathf.CeilToInt(h / 0.35f);
            for (int i = 1; i < rungs; i++) Box(k.Wood, Vector3.Lerp(a, b, i / (float)rungs), new Vector3(0.05f, 0.05f, 0.5f), f.Yaw, pole);
        }

        // ================================================================== the temple rising on its steps
        static void TempleRising(float X, float Y, float yaw)
        {
            const float sw = 5.2f, sd = 8.2f; // (the top step's half sizes)
            var sp = Span(X, Y, sw + 1.2f, sd + 1.2f, yaw);
            float lo = sp.x - 0.4f, top = sp.y + 0.95f;
            var g = new Frame(X, Y, yaw, 0f);
            var f = new Frame(X, Y, yaw, top);
            Color marble = new Color(0.86f, 0.83f, 0.76f), raw = new Color(0.74f, 0.7f, 0.62f);
            // the three steps (the lowest still rough on one side)
            for (int s = 0; s < 3; s++)
            {
                float e = (2 - s) * 0.55f, y1 = top - s * 0.32f;
                Solid(k.Stone, f.At(0f, (lo + y1) * 0.5f - top, 0f), new Vector3(2f * (sw + e), y1 - lo, 2f * (sd + e)), yaw, J(s == 2 ? raw : marble, 0.03f));
            }
            // the columns: the back row whole under its beam, the sides falling toward the front, the front only bases
            var xs = new[] { -4.2f, -1.4f, 1.4f, 4.2f };
            var zs = new[] { -7.2f, -4.3f, -1.4f, 1.5f, 4.4f, 7.2f };
            const float cr = 0.48f, dh = 1.05f;
            void Column(float x, float z, int drums, bool capital)
            {
                Drum(f.At(x, 0f, z), cr + 0.12f, 0.18f, J(marble * 0.95f, 0.02f));
                for (int i = 0; i < drums; i++) Drum(f.At(x, 0.18f + i * dh, z), cr - i * 0.012f, dh - 0.02f, J(marble, 0.025f));
                if (drums > 0) Col(f.At(x, (0.18f + drums * dh) * 0.5f, z), new Vector3(1f, 0.18f + drums * dh, 1f), yaw);
                if (capital) { float y = 0.18f + drums * dh; Box(k.Stone, f.At(x, y + 0.15f, z), new Vector3(1.25f, 0.3f, 1.25f), yaw, J(marble)); Drum(f.At(x, y - 0.05f, z), cr + 0.1f, 0.22f, J(marble)); }
            }
            foreach (float x in xs) Column(x, zs[0], 5, true);
            Box(k.Stone, f.At(0f, 0.18f + 5 * dh + 0.55f, zs[0]), new Vector3(9.8f, 0.5f, 1.1f), yaw, J(marble * 0.97f)); // (the beam over the back)
            int[] side = { 5, 4, 3, 2, 1, 0 };
            for (int i = 1; i < zs.Length; i++) foreach (float x in new[] { xs[0], xs[3] }) Column(x, zs[i], side[i] - (x > 0f && i > 2 ? 1 : 0), side[i] == 5);
            foreach (float x in new[] { xs[1], xs[2] }) Column(x, zs[zs.Length - 1], 0, false);
            // the cella's walls begun inside: a few courses, the door's gap toward the front
            FWall(k.Stone, f, -2.3f, -5.6f, 2.3f, -5.6f, 0f, 1.6f, 0.5f, J(marble * 0.92f));
            FWall(k.Stone, f, -2.3f, -5.6f, -2.3f, 3f, 0f, 1.1f, 0.5f, J(marble * 0.92f));
            FWall(k.Stone, f, 2.3f, -5.6f, 2.3f, 0.5f, 0f, 0.65f, 0.5f, J(marble * 0.92f));
            FWall(k.Stone, f, -2.3f, 3f, -0.9f, 3f, 0f, 0.4f, 0.5f, J(marble * 0.92f));
            // a scaffold up the side of the tallest column still rising
            Scaffold(f, xs[0] + 1.3f, zs[1] - 1f, 6f, 3.4f);
            // the shear legs at the front, lifting a drum onto a base
            ShearLegs(g, xs[1], sd + 3.2f, 6.2f, J(marble), true);
            // what waits: drums lying in a row, a capital, blocks of the beam, a sledge, chips, the stonecutters' bench
            for (int i = 0; i < 5; i++)
            {
                var p = f.Plan(-sw - 2.4f, -5f + i * 2.2f); float gy = G(p.x, p.y);
                Octo(k.Stone, W(p.x, gy + cr, p.y), Quaternion.Euler(0f, yaw + 90f, 0f), cr * 2f, dh - 0.05f, J(marble, 0.03f));
                Col(W(p.x, gy + cr, p.y), new Vector3(1.1f, 1f, 1.1f), yaw);
            }
            {
                Vector3 c = g.Ground(sw + 2.3f, -4f);
                Box(k.Stone, c + Vector3.up * 0.22f, new Vector3(1.25f, 0.44f, 1.25f), yaw + 20f, J(marble));
                Drum(c + Vector3.up * 0.44f, cr + 0.1f, 0.25f, J(marble));
                Col(c + Vector3.up * 0.35f, new Vector3(1.3f, 0.7f, 1.3f), yaw);
            }
            for (int i = 0; i < 3; i++) { Vector3 c = g.Ground(sw + 2.4f, -0.5f + i * 1.4f); Solid(k.Stone, c + Vector3.up * 0.3f, new Vector3(2.6f, 0.55f, 1.05f), yaw + 90f + R(-4f, 4f), J(marble * 0.97f)); }
            {
                Vector3 c = g.Ground(sw + 2.4f, 5f);
                foreach (float x in new[] { -0.55f, 0.55f }) Box(k.Wood, c + g.Dir(x, 0f) + Vector3.up * 0.1f, new Vector3(0.18f, 0.16f, 3f), yaw, J(Timber));
                Solid(k.Stone, c + Vector3.up * 0.65f, new Vector3(1.3f, 0.95f, 2f), yaw, J(raw));
            }
            for (int i = 0; i < 40; i++) { var p = f.Plan(R(-sw - 3.5f, sw + 3.5f), R(-sd - 2.5f, -sd - 0.8f)); float s = R(0.1f, 0.3f); Box(k.Stone, W(p.x, G(p.x, p.y) + s * 0.3f, p.y), new Vector3(s, s * 0.5f, s * 0.8f), R(0f, 360f), J(marble * 0.95f, 0.06f)); }
            {
                Vector3 c = g.Ground(-sw - 2f, -sd - 2f);
                Solid(k.Wood, c + Vector3.up * 0.4f, new Vector3(2f, 0.8f, 0.8f), yaw, J(Timber * 1.05f));
                for (int i = 0; i < 3; i++) Box(k.Iron, c + g.Dir(-0.6f + i * 0.5f, 0f) + Vector3.up * 0.83f, new Vector3(0.07f, 0.05f, 0.35f), yaw + R(-12f, 12f), J(Iron * 1.5f));
            }
            // the fence, open at the front; a torch at its way in
            float FX = sw + 4.3f, FZ0 = -sd - 3.3f, FZ1 = sd + 5.2f;
            StakeFence(g, -FX, FZ0, FX, FZ0); StakeFence(g, -FX, FZ0, -FX, FZ1); StakeFence(g, FX, FZ0, FX, FZ1);
            StakeFence(g, -FX, FZ1, -2.2f, FZ1); StakeFence(g, 3.6f, FZ1, FX, FZ1);
            var t0 = g.Plan(-2.6f, FZ1 + 0.5f); GProp("torch_ground", t0.x, t0.y, 0f);
            // the builders: on the scaffold, at the drums, at the bench, at the shear legs
            FMark(f, "site0_0", xs[0] + 1.3f, zs[1] + 0.3f, -1f, 0f, 3.45f);
            { var p = f.Plan(-sw - 2.4f, -0.6f + 1.1f); Marks["site0_1"] = W(p.x, G(p.x, p.y) + 0.05f, p.y); Faces["site0_1"] = g.Dir(-1f, 0f); }
            { var p = f.Plan(-sw - 2f, -sd - 1.2f); Marks["site0_2"] = W(p.x, G(p.x, p.y) + 0.05f, p.y); Faces["site0_2"] = g.Dir(0f, -1f); }
            { var p = f.Plan(xs[1] + 1.6f, sd + 2.2f); Marks["site0_3"] = W(p.x, G(p.x, p.y) + 0.05f, p.y); Faces["site0_3"] = g.Dir(-1f, 0f); }
            Marks["site0"] = g.Ground(0f, FZ1 + 2f, 0.1f);
        }

        // ================================================================== the big house of mudbrick, its brickmakers
        static void MudbrickHouse(float X, float Y, float yaw)
        {
            const float hw = 5f, hd = 4.5f, T = 0.55f, bz = -4.5f; // (the house over the back; the brick yard before it)
            var g = new Frame(X, Y, yaw, 0f);
            var hc = g.Plan(0f, bz);
            var sp = Span(hc.x, hc.y, hw + 0.4f, hd + 0.4f, yaw);
            float lo = sp.x - 0.5f, floor = sp.y + 0.35f;
            var f = new Frame(hc.x, hc.y, yaw, floor);
            Color brick = new Color(0.68f, 0.55f, 0.4f), stone = WallStone * 0.9f;
            Solid(k.Stone, f.At(0f, (lo - floor) * 0.5f, 0f), new Vector3(2f * hw + 0.5f, floor - lo, 2f * hd + 0.5f), yaw, J(stone));
            Box(k.Stone, f.At(0f, 0.01f, 0f), new Vector3(2f * hw - 0.6f, 0.02f, 2f * hd - 0.6f), yaw, J(new Color(0.5f, 0.42f, 0.32f)));
            // the walls in courses of brick: the back whole to the floor above, the sides stepping down, the front round its door
            void Courses(float x0, float z0, float x1, float z1, float h)
            {
                FWall(k.Plaster, f, x0, z0, x1, z1, 0f, h, T, J(brick, 0.03f));
                float len = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(z1 - z0));
                for (float y = 0.35f; y < h - 0.1f; y += 0.35f) FWall(k.Dark, f, x0, z0, x1, z1, y, 0.03f, T + 0.03f, new Color(0.55f, 0.45f, 0.34f), false);
            }
            Courses(-hw, -hd + T * 0.5f, hw, -hd + T * 0.5f, 3.4f);
            for (int i = 0; i < 4; i++)
            {
                float z0 = -hd + T + i * (2f * hd - T) / 4f, z1 = z0 + (2f * hd - T) / 4f;
                Courses(-hw + T * 0.5f, z0, -hw + T * 0.5f, z1, 3.2f - i * 0.45f);
                Courses(hw - T * 0.5f, z0, hw - T * 0.5f, z1, 2.4f - i * 0.5f);
            }
            Courses(-hw, hd - T * 0.5f, -1.1f, hd - T * 0.5f, 1.2f);
            Courses(1.1f, hd - T * 0.5f, hw, hd - T * 0.5f, 0.7f);
            // the floor above framed in timber over the back half: posts, beams, joists; rafters bare over it
            foreach (float x in new[] { -hw + 0.4f, 0f, hw - 0.4f }) Solid(k.Wood, f.At(x, 1.7f, 0f), new Vector3(0.2f, 3.4f, 0.2f), yaw, J(Timber * 0.9f));
            Box(k.Wood, f.At(0f, 3.5f, 0f), new Vector3(2f * hw, 0.24f, 0.24f), yaw, J(Timber * 0.85f));
            for (int i = 0; i < 6; i++) Box(k.Wood, f.At(-hw + 0.8f + i * (2f * hw - 1.6f) / 5f, 3.55f, -hd * 0.5f), new Vector3(0.16f, 0.16f, hd + 0.3f), yaw, J(Timber * 0.95f, 0.04f));
            for (int i = 0; i < 4; i++) Box(k.Wood, f.At(-hw + 1f + i * 0.5f, 3.66f, -hd * 0.5f), new Vector3(0.45f, 0.05f, hd), yaw, J(Timber * 1.15f, 0.04f)); // (the first boards laid)
            foreach (float x in new[] { -hw + 0.6f, -1.5f })
                foreach (float s in new[] { -1f, 1f })
                    BoxP(k.Wood, f.At(x, 4.25f, -hd * 0.5f + s * 1.2f), new Vector3(0.12f, 0.12f, 2.8f), Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(s * 28f, 0f, 0f), J(Timber * 0.85f));
            // the scaffold along the low side
            Scaffold(f, hw + 0.9f, -hd + 0.6f, 2f * hd - 1.2f, 1.7f);
            // before it, the brickmakers' yard: the mud pit, the straw, the bricks drying in rows, the moulds, the water
            {
                Vector3 pit = g.Ground(-2.5f, 5.8f);
                Box(k.Dark, pit + Vector3.up * 0.02f, new Vector3(3.2f, 0.04f, 2.4f), yaw, new Color(0.3f, 0.22f, 0.15f));
                foreach (float s in new[] { -1f, 1f }) { Box(k.Plaster, pit + g.Dir(s * 1.75f, 0f) + Vector3.up * 0.15f, new Vector3(0.3f, 0.3f, 2.6f), yaw, J(brick * 0.8f)); Box(k.Plaster, pit + g.Dir(0f, s * 1.35f) + Vector3.up * 0.15f, new Vector3(3.6f, 0.3f, 0.3f), yaw, J(brick * 0.8f)); }
                Model("haystack", g.Plan(-5.3f, 7.6f).x, g.Plan(-5.3f, 7.6f).y, 1.5f, R(0f, 90f), new Color(0.8f, 0.72f, 0.45f));
                Amphora(g.Ground(-0.4f, 7.4f), 1.1f, J(new Color(0.72f, 0.4f, 0.24f)));
                Lathe(k.Wood, g.Ground(0.4f, 7.6f), 0.45f, new[] { 0f, 0f, 0.5f, 0f, 0.55f, 1f, 0f, 0.95f }, J(Timber * 0.9f), 8);
            }
            for (int r = 0; r < 5; r++)
                for (int i = 0; i < 9; i++)
                {
                    Vector3 c = g.Ground(0.8f + i * 0.5f, 3.4f + r * 0.9f, 0.07f);
                    Box(k.Plaster, c, new Vector3(0.36f, 0.13f, 0.6f), yaw + R(-3f, 3f), J(r < 2 ? brick * 1.08f : new Color(0.55f, 0.42f, 0.3f), 0.04f));
                }
            for (int l = 0; l < 5; l++)
                for (int i = 0; i < 4; i++)
                    Box(k.Plaster, g.Ground(-hw - 1.3f + (l % 2) * 0.15f, 3f + i * 0.65f, 0.07f + l * 0.14f), new Vector3(0.6f, 0.13f, 0.36f), yaw, J(brick * 1.1f, 0.03f));
            Col(g.Ground(-hw - 1.2f, 4f, 0.4f), new Vector3(0.9f, 0.8f, 2.8f), yaw);
            foreach (float x in new[] { 1.2f, 2f }) Box(k.Wood, g.Ground(x, 8.2f, 0.06f), new Vector3(0.5f, 0.1f, 0.8f), yaw, J(Timber * 1.1f));
            // timber waiting along the side, tiles stacked on edge
            for (int l = 0; l < 3; l++) for (int i = 0; i < 4 - l; i++) Box(k.Wood, g.Ground(hw + 2.4f + i * 0.25f + l * 0.12f, 2.5f, 0.12f + l * 0.2f), new Vector3(0.2f, 0.2f, 5.5f), yaw, J(Timber * 1.05f, 0.05f));
            Col(g.Ground(hw + 2.8f, 2.5f, 0.4f), new Vector3(1.1f, 0.8f, 5.7f), yaw);
            for (int row = 0; row < 2; row++) for (int i = 0; i < 9; i++) Box(k.Roof, g.Ground(hw + 2f + i * 0.13f, 6.6f + row * 0.55f, 0.2f), new Vector3(0.05f, 0.4f, 0.45f), yaw, J(Tile, 0.04f));
            Col(g.Ground(hw + 2.5f, 6.9f, 0.2f), new Vector3(1.3f, 0.4f, 1.1f), yaw);
            // the fence round it all, open toward the street
            float FX = hw + 3.6f, FZ0 = bz - hd - 1.8f, FZ1 = 10.6f;
            StakeFence(g, -FX, FZ0, FX, FZ0); StakeFence(g, -FX, FZ0, -FX, FZ1); StakeFence(g, FX, FZ0, FX, FZ1);
            StakeFence(g, -FX, FZ1, -2f, FZ1); StakeFence(g, 2f, FZ1, FX, FZ1);
            var t0 = g.Plan(-2.4f, FZ1 + 0.5f); GProp("torch_ground", t0.x, t0.y, 0f);
            // the builders: on the scaffold, at the bricks, in the mud pit
            FMark(f, "site1_0", hw + 0.9f, 0f, -1f, 0f, 1.75f);
            Marks["site1_1"] = g.Ground(2.6f, 2.6f, 0.05f); Faces["site1_1"] = g.Dir(0f, 1f);
            Marks["site1_2"] = g.Ground(-2.5f, 7.6f, 0.05f); Faces["site1_2"] = g.Dir(0f, -1f);
            Marks["site1"] = g.Ground(0f, FZ1 + 2f, 0.1f);
        }
    }
}
