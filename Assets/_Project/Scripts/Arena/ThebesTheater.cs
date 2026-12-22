using System.Collections.Generic;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// Two places of the city's own life: the slave market in the agora (a pen of stakes and rope, the stone where they
    /// are shown, the dealer's table and stool; the slaves wander in it: one cannot deal with them) and a small theatre
    /// in the middle of the city (five rings of stone seats round the orchestra's floor, the stage house behind it with
    /// its doors and painted boards), where two fighters show off with wooden swords before whoever sits to watch.
    /// The theatre's ground is chosen with the two works' (before the houses: <see cref="PlanSites"/>); the pen's on the
    /// agora's paving once all of it stands. Both with their own dice.
    /// </summary>
    public static partial class ThebesCity
    {
        /// <summary>The slave pen: its middle (plan X, Y), half sizes inside the stakes, yaw. Zero if there was no room.</summary>
        public static Vector3 SlavePen; public static Vector2 SlavePenHalf; public static bool HasSlaves;
        /// <summary>The theatre's seats (world: where the body sits, facing the orchestra), and whether it was built.</summary>
        public static readonly List<Pose> TheaterSeats = new List<Pose>();
        public static bool HasTheater;

        // ================================================================== the slave market
        static void SlaveMarket()
        {
            HasSlaves = false;
            Physics.SyncTransforms();
            var lot = ThebesGen.LotOf("agora");
            const float hw = 4.6f, hd = 3.4f;
            Vector2 want = new Vector2(690f, 806f);
            Vector2 best = Vector2.zero; float bestYaw = 0f, bd = float.MaxValue;
            for (float y = lot.C.y - lot.Half.y + 5f; y <= lot.C.y + lot.Half.y - 5f; y += 1f)
                for (float x = lot.C.x - lot.Half.x + 5f; x <= lot.C.x + lot.Half.x - 5f; x += 1f)
                {
                    float d = (new Vector2(x, y) - want).sqrMagnitude;
                    if (d >= bd) continue;
                    foreach (float yaw in new[] { 0f, 90f })
                    {
                        var q = Quaternion.Euler(0f, yaw, 0f);
                        bool ok = true;
                        for (int i = -1; i <= 1 && ok; i++) for (int j = -1; j <= 1 && ok; j++)
                            {
                                var o = q * new Vector3(i * (hw + 1.5f), 0f, j * (hd + 1.5f));
                                if (ThebesGen.RoadDist(x + o.x, y - o.z, out _) < 2.5f) ok = false;
                            }
                        if (!ok) continue;
                        var sp = Span(x, y, hw + 1.6f, hd + 1.6f, yaw);
                        if (sp.y - sp.x > 0.8f) continue;
                        // nothing on its ground, and a way round it (the dealer stands before it)
                        if (Physics.CheckBox(W(x, sp.y + 1.35f, y), new Vector3(hw + 1.6f, 1.1f, hd + 1.6f), q, ~0, QueryTriggerInteraction.Ignore)) continue;
                        bd = d; best = new Vector2(x, y); bestYaw = yaw;
                    }
                }
            if (bd == float.MaxValue) { Debug.Log("[TEB] no room in the agora for the slave market"); return; }
            float X = best.x, Y = best.y, yw = bestYaw;
            var g = new Frame(X, Y, yw, 0f);
            Color stake = J(Timber * 0.8f), stone = new Color(0.7f, 0.66f, 0.58f), cloth = new Color(0.5f, 0.2f, 0.16f);
            // the stakes and their ropes all round (no gap: they are let out by the dealer)
            StakeFence(g, -hw, -hd, hw, -hd); StakeFence(g, hw, -hd, hw, hd); StakeFence(g, hw, hd, -hw, hd); StakeFence(g, -hw, hd, -hw, -hd);
            // the stone they are shown on, at the back, its two steps; a post with an iron ring on it
            var sp0 = Span(X, Y, hw, hd, yw);
            var f = new Frame(X, Y, yw, sp0.y);
            // (and unseen, the pen shut up to a man's height: the crowd's plan keeps off it, nobody climbs the rope)
            Col(f.At(0f, 1.2f, -hd), new Vector3(2f * hw + 0.2f, 2.4f, 0.2f), yw); Col(f.At(0f, 1.2f, hd), new Vector3(2f * hw + 0.2f, 2.4f, 0.2f), yw);
            Col(f.At(-hw, 1.2f, 0f), new Vector3(0.2f, 2.4f, 2f * hd + 0.2f), yw); Col(f.At(hw, 1.2f, 0f), new Vector3(0.2f, 2.4f, 2f * hd + 0.2f), yw);
            Solid(k.Stone, f.At(0f, 0.3f - 0.25f, -hd + 1.3f), new Vector3(3.2f, 0.6f + 0.5f, 1.9f), yw, J(stone));
            Solid(k.Stone, f.At(0f, 0.15f - 0.25f, -hd + 2.55f), new Vector3(1.4f, 0.3f + 0.5f, 0.6f), yw, J(stone * 0.95f));
            Solid(k.Wood, f.At(1.9f, 1.1f, -hd + 1.3f), new Vector3(0.18f, 2.2f, 0.18f), yw, stake);
            Box(k.Iron, f.At(1.9f, 1.7f, -hd + 1.18f), new Vector3(0.22f, 0.22f, 0.05f), yw, new Color(0.3f, 0.3f, 0.32f));
            // a cloth over the back on two poles (shade for the dealer's goods), the straw on the ground, a trough of water
            foreach (float x in new[] { -hw + 0.3f, hw - 0.3f }) Solid(k.Wood, f.At(x, 1.4f, -hd - 0.2f), new Vector3(0.14f, 2.8f, 0.14f), yw, stake);
            BoxP(k.Cloth, f.At(0f, 2.55f, -hd + 0.6f), new Vector3(2f * hw - 0.2f, 0.04f, 2.2f), Quaternion.Euler(-12f, yw, 0f), J(cloth));
            for (int i = 0; i < 6; i++) Box(k.Cloth, f.At(R(-hw + 0.8f, hw - 0.8f), 0.04f, R(-hd + 0.6f, hd - 0.6f)), new Vector3(R(0.6f, 1.2f), 0.03f, R(0.4f, 0.9f)), yw + R(0f, 90f), J(new Color(0.75f, 0.66f, 0.4f)));
            Solid(k.Wood, f.At(-hw + 1.1f, 0.22f, hd - 0.7f), new Vector3(1.4f, 0.44f, 0.5f), yw, J(Timber));
            // outside, before the front: the dealer's table (his tablet and his purse) and his stool
            Solid(k.Wood, f.At(1.6f, 0.4f, hd + 1.3f), new Vector3(1.4f, 0.08f, 0.7f), yw, J(Timber * 1.1f));
            foreach (float dx in new[] { -0.6f, 0.6f }) Box(k.Wood, f.At(1.6f + dx, 0.18f, hd + 1.3f), new Vector3(0.08f, 0.36f, 0.6f), yw, J(Timber * 0.8f));
            Col(f.At(1.6f, 0.2f, hd + 1.3f), new Vector3(1.4f, 0.4f, 0.7f), yw);
            Box(k.Wood, f.At(1.4f, 0.46f, hd + 1.25f), new Vector3(0.3f, 0.03f, 0.22f), yw, new Color(0.72f, 0.6f, 0.4f));
            Box(k.Cloth, f.At(2.0f, 0.5f, hd + 1.3f), new Vector3(0.16f, 0.14f, 0.16f), yw, new Color(0.4f, 0.3f, 0.2f));
            Box(k.Wood, f.At(1.6f, 0.22f, hd + 2.1f), new Vector3(0.4f, 0.44f, 0.4f), yw, J(Timber * 0.9f));
            var fw = Quaternion.Euler(0f, yw, 0f) * Vector3.forward;
            Mark("slave_dealer", f.Plan(1.6f, hd + 2.35f).x, f.Plan(1.6f, hd + 2.35f).y, 0.1f, -fw);
            Mark("slave_block", f.Plan(0f, -hd + 1.3f).x, f.Plan(0f, -hd + 1.3f).y, 0.1f, fw);
            SlavePen = new Vector3(X, Y, yw); SlavePenHalf = new Vector2(hw - 0.55f, hd - 0.55f); HasSlaves = true;
            Debug.Log($"[TEB] the slave market at ({X:0},{Y:0}) yaw {yw:0}");
        }

        // ================================================================== the theatre
        const float TheaterOz = 2.6f;            // (the orchestra's middle, toward the front of its ground)
        static void Theater(float X, float Y, float yaw)
        {
            HasTheater = true; TheaterSeats.Clear();
            var sp = Span(X, Y, 12f, 10.5f, yaw);
            float lo = sp.x - 0.4f;
            var g = new Frame(X, Y, yaw, 0f);
            var oc = g.Plan(0f, TheaterOz);
            float fl = G(oc.x, oc.y) + 0.06f;
            var f = new Frame(X, Y, yaw, fl);
            Color seat = new Color(0.8f, 0.76f, 0.66f), earth = new Color(0.72f, 0.62f, 0.46f), ring = new Color(0.66f, 0.62f, 0.55f), wall = new Color(0.78f, 0.7f, 0.56f), paint = new Color(0.55f, 0.2f, 0.14f), blue = new Color(0.2f, 0.3f, 0.5f);
            // the orchestra: beaten earth, its ring of stones; under the floor the ground filled to it
            Solid(k.Pave, f.At(0f, (lo - fl) * 0.5f, TheaterOz), new Vector3(11f, fl - lo, 11f), yaw, J(earth, 0.02f));
            for (int i = 0; i < 28; i++)
            {
                float a = i * Mathf.PI * 2f / 28f;
                Box(k.Stone, f.At(Mathf.Sin(a) * 4.6f, 0.05f, TheaterOz + Mathf.Cos(a) * 4.6f), new Vector3(1.05f, 0.1f, 0.3f), yaw + a * Mathf.Rad2Deg, J(ring, 0.03f));
            }
            Solid(k.Stone, f.At(0f, 0.25f, TheaterOz), new Vector3(0.7f, 0.5f, 0.7f), yaw, J(seat * 0.95f)); // (the thymele in the middle)
            // the rings of seats behind it, each a step higher, in stone blocks, two aisles of steps up through them
            const int Rings = 5; const float R0 = 5.7f, Step = 1.0f, Rise = 0.42f;
            for (int r = 0; r < Rings; r++)
            {
                float rad = R0 + r * Step + Step * 0.5f, top = fl + Rise * (r + 1);
                float span = 104f * Mathf.Deg2Rad;
                int n = Mathf.CeilToInt(2f * span * rad / 1.25f);
                for (int i = 0; i < n; i++)
                {
                    float a = -span + (i + 0.5f) * 2f * span / n;
                    if (Mathf.Abs(Mathf.Abs(a * Mathf.Rad2Deg) - 38f) < 4.5f) continue;   // (the aisles)
                    var c = f.At(Mathf.Sin(a) * rad, 0f, TheaterOz - Mathf.Cos(a) * rad);
                    var cp = new Vector2(ThebesGen.PX(c.x), ThebesGen.PY(c.z));
                    float bot = Mathf.Min(G(cp.x, cp.y), fl) - 0.3f;
                    float len = 2f * span * rad / n + 0.06f;
                    var q = Quaternion.Euler(0f, yaw + 180f - a * Mathf.Rad2Deg, 0f);
                    BoxP(k.Stone, new Vector3(c.x, (bot + top) * 0.5f, c.z), new Vector3(len, top - bot, Step + 0.02f), q, J(seat, 0.04f));
                    PS2Style.PS2Spawn.BoxCollider(cols, new Vector3(c.x, (bot + top) * 0.5f, c.z), new Vector3(len, top - bot, Step), q);
                    // the seat: on the front edge of this ring, the feet on the ring below
                    if (r < Rings - 1 && i % 2 == 0)
                    {
                        float sr = R0 + r * Step + 0.32f;
                        var sAt = f.At(Mathf.Sin(a) * sr, Rise * r, TheaterOz - Mathf.Cos(a) * sr);
                        var face = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)); face = Quaternion.Euler(0f, yaw, 0f) * face;
                        TheaterSeats.Add(new Pose(sAt, Quaternion.LookRotation(face)));
                    }
                }
                // the aisles' steps (half a rise each)
                foreach (float sa in new[] { -38f, 38f })
                {
                    float a = sa * Mathf.Deg2Rad;
                    for (int h = 0; h < 2; h++)
                    {
                        float sr = R0 + r * Step + 0.25f + h * 0.5f, st = fl + Rise * r + Rise * 0.5f * (h + 1);
                        var c = f.At(Mathf.Sin(a) * sr, 0f, TheaterOz - Mathf.Cos(a) * sr);
                        float bot = fl - 0.3f;
                        var q = Quaternion.Euler(0f, yaw + 180f - sa, 0f);
                        BoxP(k.Stone, new Vector3(c.x, (bot + st) * 0.5f, c.z), new Vector3(1.0f, st - bot, 0.5f), q, J(seat * 0.92f, 0.03f));
                        PS2Style.PS2Spawn.BoxCollider(cols, new Vector3(c.x, (bot + st) * 0.5f, c.z), new Vector3(1.0f, st - bot, 0.5f), q);
                    }
                }
            }
            // a low wall round the top ring
            {
                float rad = R0 + Rings * Step + 0.15f, top = fl + Rise * Rings + 0.9f; float span = 104f * Mathf.Deg2Rad;
                int n = Mathf.CeilToInt(2f * span * rad / 1.5f);
                for (int i = 0; i < n; i++)
                {
                    float a = -span + (i + 0.5f) * 2f * span / n;
                    var c = f.At(Mathf.Sin(a) * rad, 0f, TheaterOz - Mathf.Cos(a) * rad);
                    float bot = fl + Rise * Rings - 0.2f;
                    var q = Quaternion.Euler(0f, yaw + 180f - a * Mathf.Rad2Deg, 0f);
                    BoxP(k.Stone, new Vector3(c.x, (bot + top) * 0.5f, c.z), new Vector3(2f * span * rad / n + 0.05f, top - bot, 0.3f), q, J(wall, 0.03f));
                    PS2Style.PS2Spawn.BoxCollider(cols, new Vector3(c.x, (bot + top) * 0.5f, c.z), new Vector3(2f * span * rad / n, top - bot, 0.3f), q);
                }
            }
            // the stage house across the front: its wall with three doors, the boards painted between them, a roof beam,
            // and before it the low stage (the fighters stay on the orchestra's floor)
            float sz = TheaterOz + 5.6f, sh = 3.4f;
            FWall(k.Plaster, f, -7.5f, sz, -2.6f, sz, -0.3f, sh + 0.3f, 0.5f, J(wall));
            FWall(k.Plaster, f, -1.0f, sz, 1.0f, sz, -0.3f, sh + 0.3f, 0.5f, J(wall));
            FWall(k.Plaster, f, 2.6f, sz, 7.5f, sz, -0.3f, sh + 0.3f, 0.5f, J(wall));
            foreach (var (x0, x1) in new[] { (-2.6f, -1.0f), (1.0f, 2.6f) }) Box(k.Plaster, f.At((x0 + x1) * 0.5f, sh - 0.4f, sz), new Vector3(x1 - x0, 0.8f, 0.5f), yaw, J(wall));
            Box(k.Wood, f.At(0f, sh + 0.12f, sz - 0.2f), new Vector3(15.4f, 0.24f, 1.1f), yaw, J(Timber * 0.9f));
            foreach (float x in new[] { -5f, 4.6f }) Box(k.Cloth, f.At(x, 1.6f, sz - 0.27f), new Vector3(2.6f, 1.8f, 0.04f), yaw, J(x < 0f ? paint : blue));
            foreach (float x in new[] { -6.6f, -3.3f, 3.3f, 6.6f }) Box(k.Stone, f.At(x, 1.5f, sz - 0.4f), new Vector3(0.32f, 3f, 0.32f), yaw, J(seat));
            Solid(k.Wood, f.At(0f, 0.2f, sz - 1.25f), new Vector3(9f, 0.4f, 1.9f), yaw, J(Timber * 1.05f));
            // the two fighters' places, facing each other across the middle; the herald's at the stage's edge
            Mark("th_fight_a", f.Plan(-1.4f, TheaterOz + 0.6f).x, f.Plan(-1.4f, TheaterOz + 0.6f).y, 0.1f, Quaternion.Euler(0f, yaw, 0f) * Vector3.right);
            Mark("th_fight_b", f.Plan(1.4f, TheaterOz + 0.6f).x, f.Plan(1.4f, TheaterOz + 0.6f).y, 0.1f, Quaternion.Euler(0f, yaw, 0f) * Vector3.left);
            Mark("th_herald", f.Plan(-3.2f, sz - 2.6f).x, f.Plan(-3.2f, sz - 2.6f).y, 0.1f, Quaternion.Euler(0f, yaw, 0f) * Vector3.back);
            Mark("theater", oc.x, oc.y, 0.1f, Quaternion.Euler(0f, yaw, 0f) * Vector3.back);
            Debug.Log($"[TEB] the theatre at ({X:0},{Y:0}) yaw {yaw:0}: {TheaterSeats.Count} seats");
        }
    }
}
