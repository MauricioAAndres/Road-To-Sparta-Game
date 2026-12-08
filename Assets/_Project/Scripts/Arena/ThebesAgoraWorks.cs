using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// Two more things of the agora: the watch's post in its north-east corner (a small stone house, two of the city's
    /// guards at it: <see cref="ThebesWatch"/> puts them at "g_agora0" and "g_agora1"), and the temple the city is building
    /// south of the square, half done: the platform on its steps, columns whole on the finished side and a drum or two
    /// high on the other, the cella's walls going up, a scaffold, a crane with its treadwheel and a block on its rope, the
    /// stones and drums waiting, the masons' shed, a fence of stakes round the yard (the masons at "work0".."work2").
    /// </summary>
    public static partial class ThebesCity
    {
        // ------------------------------------------------------------------ the watch's post
        static void GuardPost(float X, float Y)
        {
            const float Yaw = 180f, H = 3.2f, T = 0.45f;
            var f0 = new Frame(X, Y, Yaw, 0f);
            var sp = Span(X, Y, 3.4f, 2.9f, Yaw);
            float floor = sp.y + 0.2f, lo = sp.x - 0.8f;
            var f = new Frame(X, Y, Yaw, floor);
            Color wall = J(WallStone * 1.05f, 0.03f);
            Solid(k.Stone, f.At(0f, (lo - floor) * 0.5f, 0f), new Vector3(6.8f, floor - lo, 5.8f), Yaw, J(WallStone * 0.8f));
            Box(k.Stone, f.At(0f, 0.02f, 0f), new Vector3(5.8f, 0.05f, 4.8f), Yaw, J(new Color(0.55f, 0.5f, 0.44f)), 0.5f);
            FWall(k.Stone, f, -3.2f, -2.5f, 3.2f, -2.5f, 0f, H, T, wall);
            FWall(k.Stone, f, -3f, -2.5f, -3f, 2.5f, 0f, H, T, wall);
            FWall(k.Stone, f, 3f, -2.5f, 3f, 2.5f, 0f, H, T, wall);
            FWall(k.Stone, f, -3.2f, 2.5f, -0.65f, 2.5f, 0f, H, T, wall);
            FWall(k.Stone, f, 0.65f, 2.5f, 3.2f, 2.5f, 0f, H, T, wall);
            FWall(k.Stone, f, -0.65f, 2.5f, 0.65f, 2.5f, 2.3f, H - 2.3f, T, wall);
            Box(k.Wood, f.At(0f, 2.25f, 2.78f), new Vector3(1.6f, 0.16f, 0.16f), Yaw, J(Timber));
            // a barred window on each side, the shield of the city over the door
            foreach (float s in new[] { -1f, 1f })
            {
                Box(k.Dark, f.At(s * 3.24f, 1.9f, 0.3f), new Vector3(0.06f, 0.6f, 0.8f), Yaw, Hole);
                for (int i = 0; i < 3; i++) Box(k.Iron, f.At(s * 3.27f, 1.9f, 0.05f + i * 0.25f), new Vector3(0.04f, 0.6f, 0.04f), Yaw, Iron);
            }
            foreach (float a in new[] { 0f, 45f }) BoxP(k.Iron, f.At(0f, 2.78f, 2.76f), new Vector3(0.62f, 0.62f, 0.05f), Quaternion.Euler(0f, Yaw, 0f) * Quaternion.Euler(0f, 0f, a), J(Bronze));
            Gable(k.Roof, f.At(0f, H, 0f), 6.4f, 5.4f, 1.5f, Yaw, J(Tile * 0.95f));
            // inside: a cot, a table and a stool, the spears and shields on their rack, a chest
            Solid(k.Wood, f.At(-2f, 0.25f, -1.5f), new Vector3(1.8f, 0.5f, 0.9f), Yaw, J(Timber));
            Box(k.Cloth, f.At(-2f, 0.53f, -1.5f), new Vector3(1.7f, 0.1f, 0.8f), Yaw, J(new Color(0.5f, 0.44f, 0.34f)));
            Solid(k.Wood, f.At(1.4f, 0.4f, -0.6f), new Vector3(1.2f, 0.8f, 0.8f), Yaw, J(Timber * 1.15f));
            Solid(k.Wood, f.At(1.4f, 0.22f, 0.4f), new Vector3(0.4f, 0.44f, 0.4f), Yaw, J(Timber * 0.9f));
            Cup(f.At(1.2f, 0.8f, -0.6f), J(Black)); Loaf(f.At(1.6f, 0.8f, -0.5f), J(new Color(0.72f, 0.5f, 0.26f)));
            FModel(f, "weapon_rack", 1.6f, -2f, 1.7f, 0f);
            Crate(f.At(-2.3f, 0f, 0.9f), 0.7f, Yaw);
            // outside: a bench by the door, a brazier, a spear and a shield leant on the wall
            Solid(k.Stone, f.At(2f, 0.23f, 3.2f), new Vector3(1.8f, 0.46f, 0.5f), Yaw, J(Marble * 0.9f));
            var bp = f.Plan(-4.6f, 3.6f); Brazier(bp.x, bp.y);
            BoxP(k.Wood, f.At(-1.3f, 1.2f, 2.85f), new Vector3(0.05f, 2.5f, 0.05f), Quaternion.Euler(0f, Yaw, 0f) * Quaternion.Euler(-8f, 0f, 0f), J(Timber));
            foreach (float a in new[] { 0f, 45f }) BoxP(k.Iron, f.At(-2.2f, 0.42f, 2.82f), new Vector3(0.72f, 0.72f, 0.05f), Quaternion.Euler(0f, Yaw, 0f) * Quaternion.Euler(-10f, 0f, a), J(Bronze));
            WallTorch(k, f.At(-0.95f, 2.2f, 2.73f), Yaw);
            // the two of the watch: one at the door, one by the bench
            FMark(f, "g_agora0", -0.2f, 3.6f, 0f, 1f, 0.1f);
            FMark(f, "g_agora1", 2.6f, 4f, 0.5f, 1f, 0.1f);
            Mark("guardpost", X, Y + 4.5f, 0.1f, Vector3.back);
        }

        // ------------------------------------------------------------------ the temple being built
        static void TempleWorks(float X, float Y)
        {
            const float Yaw = 0f, wid = 10f, len = 15f, step = 0.3f;
            var sp = Span(X, Y, wid * 0.5f + 1f, len * 0.5f + 1f, Yaw);
            float lo = sp.x - 0.6f, y0 = sp.y + 0.15f, st = y0 + 3f * step;
            var g = new Frame(X, Y, Yaw, 0f);
            var f = new Frame(X, Y, Yaw, st);
            // the platform on its three steps (the top course of marble laid, the lower of the poorer stone)
            for (int s = 0; s < 3; s++)
            {
                float grow = (2 - s) * 0.45f, top = y0 + (s + 1) * step;
                Solid(k.Stone, g.At(0f, (lo + top) * 0.5f, 0f), new Vector3(wid + 2f * grow, top - lo, len + 2f * grow), Yaw, J(s == 2 ? Marble : WallStone * 1.05f, 0.02f));
            }
            // the masons' ramp up the front, of beaten earth and planks
            { var a = f.Plan(0f, len * 0.5f + 4.2f); Ramp(W(a.x, G(a.x, a.y), a.y), f.At(0f, 0f, len * 0.5f - 0.2f), 2.6f, k.Wood, J(Timber * 0.8f)); }

            // the columns: whole at the back and on the west side, the rest a drum or two high (or only the base)
            int whole = 0, part = 0;
            void Col_(float x, float z)
            {
                var foot = f.At(x, 0f, z);
                bool done = z < -1.5f || (x < 0f && z < 3.5f);
                if (done) { Column(k.Stone, foot, 0.34f, 5.2f, J(Marble, 0.02f)); whole++; return; }
                int drums = Mathf.FloorToInt(Hash01(Mathf.RoundToInt(x * 7f), Mathf.RoundToInt(z * 7f)) * 3.2f);
                b_(foot, drums); part++;
            }
            void b_(Vector3 foot, int drums)
            {
                Box(k.Stone, foot + Vector3.up * 0.12f, new Vector3(0.88f, 0.24f, 0.88f), 0f, J(Marble));
                for (int i = 0; i < drums; i++) Lathe(k.Stone, foot + Vector3.up * (0.24f + i * 0.95f), 1f, new[] { 0.33f, 0f, 0.33f, 0.93f, 0f, 0.93f }, J(Marble, 0.03f), 10);
                Col(foot + Vector3.up * (0.24f + drums * 0.95f) * 0.5f, new Vector3(0.7f, 0.24f + drums * 0.95f, 0.7f));
            }
            float cx = wid * 0.5f - 0.7f, cz = len * 0.5f - 0.7f;
            for (int i = 0; i < 9; i++) foreach (float s in new[] { -1f, 1f }) Col_(s * cx, -cz + i * 2f * cz / 8f);
            for (int i = 1; i < 5; i++) foreach (float s in new[] { -1f, 1f }) Col_(-cx + i * 2f * cx / 5f, s * cz);
            // the architrave laid where the columns are whole: along the back, down the west side to the middle
            Box(k.Stone, f.At(0f, 5.5f, -cz), new Vector3(wid - 0.6f, 0.6f, 0.8f), Yaw, J(Marble));
            Box(k.Stone, f.At(-cx, 5.5f, (-cz + 2.5f) * 0.5f), new Vector3(0.8f, 0.6f, cz + 2.5f), Yaw, J(Marble));

            // the cella going up: the back wall whole, the side walls in courses falling toward the front, the front only begun
            Color wall = J(Marble * 0.96f, 0.02f);
            const float ch = 4.6f, cw = 3f;
            Solid(k.Stone, f.At(0f, ch * 0.5f, -5f), new Vector3(2f * cw + 0.5f, ch, 0.5f), Yaw, wall);
            for (int i = 0; i < 9; i++)
            {
                float z0 = -5f + i * 1f, hW = Mathf.Max(0.5f, ch - i * 0.55f), hE = Mathf.Max(0.4f, ch - 1.2f - i * 0.6f);
                Solid(k.Stone, f.At(-cw, hW * 0.5f, z0 + 0.5f), new Vector3(0.5f, hW, 1f), Yaw, wall);
                Solid(k.Stone, f.At(cw, hE * 0.5f, z0 + 0.5f), new Vector3(0.5f, hE, 1f), Yaw, wall);
            }
            foreach (float s in new[] { -1f, 1f }) Solid(k.Stone, f.At(s * 2f, 0.25f, 4f), new Vector3(1.6f, 0.5f, 0.5f), Yaw, wall);
            // a block set down on the wall's top course, waiting to be pushed in place
            Box(k.Stone, f.At(cw, Mathf.Max(0.4f, ch - 1.2f - 4f * 0.6f) + 0.3f, -0.5f), new Vector3(0.5f, 0.6f, 1.1f), Yaw + 6f, J(Marble * 1.02f));

            // the scaffold along the east wall: poles, two floors of planks, a ladder
            Color pole = J(Timber * 0.85f), plank = J(Timber * 1.15f);
            for (int i = 0; i < 4; i++) foreach (float x in new[] { 3.4f, 4.3f })
                {
                    float z = -4.5f + i * 2.6f;
                    Solid(k.Wood, f.At(x, 2.4f, z), new Vector3(0.12f, 4.8f, 0.12f), Yaw, pole);
                }
            foreach (float y in new[] { 1.9f, 3.6f })
            {
                Solid(k.Wood, f.At(3.85f, y, -0.6f), new Vector3(1.1f, 0.08f, 8.2f), Yaw, plank);
                for (int i = 0; i < 4; i++) Box(k.Wood, f.At(3.85f, y - 0.1f, -4.5f + i * 2.6f), new Vector3(1.1f, 0.1f, 0.1f), Yaw, pole);
            }
            for (int i = 0; i < 3; i++) BoxP(k.Wood, f.At(4.3f, 1.9f, -3.2f + i * 2.6f), new Vector3(0.06f, 0.06f, 3.6f), Quaternion.Euler(-46f, Yaw, 0f), pole);
            foreach (float s in new[] { -1f, 1f }) Box(k.Wood, f.At(4.55f + s * 0.22f, 0.95f, 3.4f), new Vector3(0.06f, 1.9f, 0.06f), Yaw, pole);
            for (int i = 0; i < 6; i++) Box(k.Wood, f.At(4.55f, 0.15f + i * 0.33f, 3.4f), new Vector3(0.5f, 0.05f, 0.05f), Yaw, pole);
            // tools on the planks, a bucket of mortar
            Box(k.Iron, f.At(3.7f, 2f, -2f), new Vector3(0.06f, 0.06f, 0.7f), Yaw + 20f, J(Iron * 1.5f));
            Lathe(k.Wood, f.At(3.9f, 1.94f, 0.8f), 0.35f, new[] { 0f, 0f, 0.6f, 0f, 0.7f, 1f, 0f, 0.95f }, J(Timber), 8);

            // the crane east of the platform: two legs, the boom over the columns, the rope with a block, the treadwheel
            {
                var c0 = g.Plan(9f, 0.5f); float gy = G(c0.x, c0.y) + 0.12f;
                Vector3 baseA = W(c0.x, gy, c0.y - 1.2f), baseB = W(c0.x, gy, c0.y + 1.2f), top = W(c0.x - 3.4f, gy + 8f, c0.y);
                foreach (var bb in new[] { baseA, baseB })
                {
                    Vector3 d = top - bb; var rq = Quaternion.LookRotation(d.normalized) * Quaternion.Euler(90f, 0f, 0f);
                    BoxP(k.Wood, (bb + top) * 0.5f, new Vector3(0.22f, d.magnitude, 0.22f), rq, J(Timber * 0.9f));
                }
                Solid(k.Wood, W(c0.x, gy + 0.15f, c0.y), new Vector3(1.2f, 0.3f, 3f), 0f, J(Timber * 0.75f));
                // the rope from the top down to the block hanging over the cella's east wall
                Box(k.Dark, top + Vector3.down * 2.4f, new Vector3(0.05f, 4.8f, 0.05f), 0f, new Color(0.45f, 0.38f, 0.28f));
                Box(k.Stone, top + Vector3.down * 5.1f, new Vector3(1f, 0.6f, 0.7f), 0f, J(Marble));
                Box(k.Wood, top, new Vector3(0.4f, 0.4f, 0.6f), 0f, J(Timber));
                // the treadwheel beside the legs: a ring of planks on its axle, the spokes
                Vector3 hub = W(c0.x + 1.2f, gy + 1.9f, c0.y);
                const int seg = 14; const float rw = 1.75f;
                for (int i = 0; i < seg; i++)
                {
                    float a = (i + 0.5f) * 360f / seg;
                    var rq = Quaternion.Euler(a, 0f, 0f);
                    BoxP(k.Wood, hub + rq * new Vector3(0f, rw, 0f), new Vector3(1.1f, 0.12f, 2f * rw * Mathf.Sin(Mathf.PI / seg) + 0.05f), rq, J(Timber * 1.05f, 0.04f));
                    if (i % 2 == 0) foreach (float s in new[] { -0.5f, 0.5f }) BoxP(k.Wood, hub + rq * new Vector3(s, rw * 0.5f, 0f), new Vector3(0.07f, rw, 0.07f), rq, J(Timber * 0.8f));
                }
                Box(k.Wood, hub, new Vector3(1.6f, 0.2f, 0.2f), 0f, J(Timber * 0.7f));
                foreach (float s in new[] { -0.75f, 0.75f }) Solid(k.Wood, W(c0.x + 1.2f + s, gy + 0.95f, c0.y), new Vector3(0.15f, 1.9f, 0.3f), 0f, J(Timber * 0.8f));
                PS2Spawn.BoxCollider(cols, hub, new Vector3(1.2f, 3.6f, 3.6f), Quaternion.identity);
            }

            // what waits to be raised: drums standing and lying, blocks stacked, on the west side and by the crane
            for (int i = 0; i < 5; i++)
            {
                var p = g.Plan(-7.8f, -5.5f + i * 2.4f); float gy = G(p.x, p.y) + 0.12f;
                if (i % 2 == 0) { Lathe(k.Stone, W(p.x, gy, p.y), 1f, new[] { 0.33f, 0f, 0.33f, 0.93f, 0f, 0.93f }, J(Marble, 0.03f), 10); PS2Spawn.BoxCollider(cols, W(p.x, gy + 0.47f, p.y), new Vector3(0.7f, 0.93f, 0.7f), Quaternion.identity); }
                else { Solid(k.Stone, W(p.x, gy + 0.35f, p.y), new Vector3(1.4f, 0.7f, 0.9f), R(-10f, 10f), J(Marble * 0.98f)); Solid(k.Stone, W(p.x, gy + 1.0f, p.y), new Vector3(1.1f, 0.6f, 0.8f), R(-15f, 15f), J(Marble)); }
            }
            for (int i = 0; i < 3; i++)
            {
                var p = g.Plan(8.6f + (i % 2) * 1.2f, 5.2f + i * 1.1f); float gy = G(p.x, p.y) + 0.12f;
                Lathe(k.Stone, W(p.x, gy, p.y), 1f, new[] { 0.33f, 0f, 0.33f, 0.93f, 0f, 0.93f }, J(Marble, 0.03f), 10);
                PS2Spawn.BoxCollider(cols, W(p.x, gy + 0.47f, p.y), new Vector3(0.7f, 0.93f, 0.7f), Quaternion.identity);
            }
            // the masons' shed: a roof of planks on four posts over the bench, the tools
            {
                var s0 = g.Plan(10.5f, -5.5f); float gy = G(s0.x, s0.y) + 0.12f;
                var fs = new Frame(s0.x, s0.y, 270f, gy);
                foreach (var (x, z) in new[] { (-1.4f, -1f), (1.4f, -1f), (-1.4f, 1f), (1.4f, 1f) }) Solid(k.Wood, fs.At(x, z < 0f ? 1.2f : 1.05f, z), new Vector3(0.12f, z < 0f ? 2.4f : 2.1f, 0.12f), 270f, J(Timber * 0.85f));
                BoxP(k.Wood, fs.At(0f, 2.3f, 0f), new Vector3(3.2f, 0.08f, 2.4f), Quaternion.Euler(0f, 270f, 0f) * Quaternion.Euler(8f, 0f, 0f), J(Timber * 0.95f));
                Solid(k.Wood, fs.At(0f, 0.4f, -0.4f), new Vector3(2.4f, 0.8f, 0.7f), 270f, J(Timber * 1.1f));
                for (int i = 0; i < 4; i++) Box(k.Iron, fs.At(-0.8f + i * 0.5f, 0.84f, -0.4f), new Vector3(0.07f, 0.06f, 0.4f), 270f, J(Iron * 1.5f));
                Sack(fs.At(1.7f, 0f, 0.6f), 0.8f); Barrel(fs.At(-1.8f, 0f, 0.5f), 0.95f);
            }
            // the fence of stakes round the yard, open at the front (where the ramp is) and on the west
            Color stake = J(Timber * 0.8f);
            void FenceRun(float x0, float z0, float x1, float z1)
            {
                var a = g.Plan(x0, z0); var b = g.Plan(x1, z1);
                float L = Vector2.Distance(a, b); int n = Mathf.Max(1, Mathf.CeilToInt(L / 1.6f));
                for (int i = 0; i <= n; i++) { var p = Vector2.Lerp(a, b, i / (float)n); Box(k.Wood, W(p.x, G(p.x, p.y) + 0.12f + 0.55f, p.y), new Vector3(0.1f, 1.1f, 0.1f), 0f, stake); }
                for (int i = 0; i < n; i++)
                {
                    var p = Vector2.Lerp(a, b, (i + 0.5f) / n); var d = b - a; float yaw = Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg;
                    Solid(k.Wood, W(p.x, G(p.x, p.y) + 0.12f + 0.8f, p.y), new Vector3(0.08f, 0.1f, L / n + 0.05f), yaw, stake);
                    Box(k.Wood, W(p.x, G(p.x, p.y) + 0.12f + 0.4f, p.y), new Vector3(0.06f, 0.08f, L / n + 0.05f), yaw, stake);
                }
            }
            const float FX0 = -10.5f, FX1 = 15.8f, FZ0 = -10.3f, FZ1 = 12.3f;
            FenceRun(FX0, FZ0, FX1, FZ0);                 // south
            FenceRun(FX1, FZ0, FX1, FZ1);                 // east
            FenceRun(FX1, FZ1, 2f, FZ1); FenceRun(-2f, FZ1, FX0, FZ1);   // north, the gap for the ramp
            FenceRun(FX0, FZ1, FX0, 3f); FenceRun(FX0, -1f, FX0, FZ0);   // west, a gap
            // a torch at each gap, for the night watchman's round
            var t0 = g.Plan(2.6f, FZ1 + 0.6f); AProp("torch_ground", t0.x, t0.y, 0f);
            var t1 = g.Plan(-2.6f, FZ1 + 0.6f); AProp("torch_ground", t1.x, t1.y, 0f);
            // where the masons work: one at the blocks by the crane, one on the scaffold, one at the drums on the west
            FMark(g, "work0", 7.4f, 1.2f, -1f, 0f, G(g.Plan(7.4f, 1.2f).x, g.Plan(7.4f, 1.2f).y) + 0.1f);
            FMark(f, "work1", 3.85f, -1.5f, -1f, 0f, 1.95f);
            FMark(g, "work2", -6.6f, -3.1f, -1f, 0f, G(g.Plan(-6.6f, -3.1f).x, g.Plan(-6.6f, -3.1f).y) + 0.1f);
            Debug.Log($"[TEB] the temple being built: {whole} columns whole, {part} begun");
        }
    }
}
