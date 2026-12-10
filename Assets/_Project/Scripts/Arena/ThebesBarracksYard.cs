using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The barracks' yard as a training ground: the drill ground of trodden earth between the halls (two ranks of hoplites
    /// and their officer, <see cref="ThebesBarracksLife"/>), the training dummies (a post, arms, a head of sacking, a shield),
    /// the archery butts against the north wall with their arrows, the sparring ring (sand in a ring of stones), the
    /// soldiers' bench before the south hall, the trough, shields and spears leant against the north hall, baskets of
    /// arrows, crates. The marks where the soldiers stand.
    /// </summary>
    public static partial class ThebesCity
    {
        static void Ground(string kind, float r, params float[] xy)
        {
            var pts = new System.Collections.Generic.List<Vector2>();
            for (int i = 0; i + 1 < xy.Length; i += 2) pts.Add(new Vector2(xy[i], xy[i + 1]));
            CityGreen.Add(new ThebesMapFile.Stroke { kind = kind, r = r, pts = pts });
        }

        /// <summary>A flat eight-sided disc (four bars across at every 45 degrees make the octagon), its face along q's z.</summary>
        static void Octo(MeshBuilder mat, Vector3 c, Quaternion q, float d, float thick, Color col)
        {
            for (int i = 0; i < 4; i++) BoxP(mat, c, new Vector3(d, d * 0.414f, thick), q * Quaternion.Euler(0f, 0f, i * 45f), col);
        }

        /// <summary>A round shield, eight-sided: its face of bronze, the painted field, the boss.</summary>
        static void RoundShield(Vector3 c, Quaternion q, float d, Color field)
        {
            Color rim = J(Bronze * 0.9f, 0.05f);
            Octo(k.Iron, c, q, d, 0.07f, rim);
            Octo(k.Cloth, c + q * new Vector3(0f, 0f, 0.04f), q, d * 0.8f, 0.02f, field);
            BoxP(k.Iron, c + q * new Vector3(0f, 0f, 0.07f), new Vector3(d * 0.16f, d * 0.16f, 0.05f), q, J(Bronze * 1.1f));
        }

        /// <summary>A plan direction (X east, Y south) as a world one.</summary>
        static Vector3 PDir(float nx, float ny) => new Vector3(nx, 0f, -ny).normalized;
        static float PYaw(float nx, float ny) => Mathf.Atan2(nx, -ny) * Mathf.Rad2Deg;

        static int bkRest, bkHack, bkArcher, bkSpar;

        /// <summary>A bench along x with men resting on it (their faces north or south).</summary>
        static void RestBench(float bx, float by, int sit, bool north)
        {
            YardBench(W(bx, G(bx, by), by), 2.6f);
            for (int i = 0; i < sit; i++) Mark("bk_rest" + bkRest++, bx + (sit == 1 ? 0f : i == 0 ? -0.6f : 0.6f), by, 0.1f, north ? Vector3.forward : Vector3.back);
        }

        /// <summary>A training dummy, its face to plan (nx, ny): a post on a cross, the body of straw in sacking with its
        /// cords, the arms, a head of sacking, an old helmet, a shield on one arm.</summary>
        static void Dummy(float dx, float dy, float nx, float ny, Color field)
        {
            float g = G(dx, dy), yaw = PYaw(nx, ny), bar = Mathf.Abs(nx) > 0.5f ? 90f : 0f;
            Color straw = new Color(0.78f, 0.68f, 0.42f);
            Ground("tierra", 1.6f, dx + nx * 0.8f, dy + ny * 0.8f);
            Solid(k.Wood, W(dx, g + 0.9f, dy), new Vector3(0.16f, 1.8f, 0.16f), 0f, J(Timber * 0.8f));
            Box(k.Wood, W(dx, g + 0.06f, dy), new Vector3(0.9f, 0.12f, 0.14f), 0f, J(Timber * 0.7f));
            Box(k.Wood, W(dx, g + 0.06f, dy), new Vector3(0.14f, 0.12f, 0.9f), 0f, J(Timber * 0.7f));
            Box(k.Cloth, W(dx, g + 1.15f, dy), new Vector3(0.46f, 0.62f, 0.32f), bar + R(-6f, 6f), J(Burlap, 0.06f));
            for (int b = 0; b < 3; b++) Box(k.Dark, W(dx, g + 0.92f + b * 0.22f, dy), new Vector3(0.48f, 0.03f, 0.34f), bar, new Color(0.3f, 0.24f, 0.16f));
            Box(k.Wood, W(dx, g + 1.38f, dy), new Vector3(1.3f, 0.1f, 0.1f), bar + R(-4f, 4f), J(Timber * 0.85f));
            Sack(W(dx, g + 1.55f, dy), 0.42f);
            Box(k.Iron, W(dx, g + 1.88f, dy), new Vector3(0.3f, 0.12f, 0.3f), 0f, J(Bronze * 0.8f));
            float px = -ny, py = nx; // (along the arms)
            RoundShield(W(dx + px * 0.5f + nx * 0.22f, g + 1.12f, dy + py * 0.5f + ny * 0.22f), Quaternion.Euler(0f, yaw + R(-10f, 10f), R(-8f, 8f)), 0.8f, J(field, 0.05f));
            for (int s = 0; s < 6; s++) Box(k.Cloth, W(dx + R(-0.25f, 0.25f), g + R(0.9f, 1.4f), dy + R(-0.17f, 0.17f)), new Vector3(0.02f, 0.18f, 0.02f), R(0f, 180f), straw);
        }

        /// <summary>A row of three dummies along (ax, ay) every 6 m, their faces to (nx, ny); two men at the end ones.</summary>
        static void DummyRow(float x0, float y0, float ax, float ay, float nx, float ny, Color field)
        {
            for (int i = 0; i < 3; i++) Dummy(x0 + ax * 6f * i, y0 + ay * 6f * i, nx, ny, field);
            foreach (int i in new[] { 0, 2 }) Mark("bk_hack" + bkHack++, x0 + ax * 6f * i + nx * 1.7f, y0 + ay * 6f * i + ny * 1.7f, 0.1f, PDir(-nx, -ny));
        }

        /// <summary>An archery butt, its face to (nx, ny): straw on two legs, leaning back, painted rings, arrows in it and in
        /// the ground short of it.</summary>
        static void Butt(float bx, float by, float nx, float ny)
        {
            float g = G(bx, by), yaw = PYaw(nx, ny), px = -ny, py = nx;
            Color straw = new Color(0.78f, 0.68f, 0.42f);
            var q = Quaternion.Euler(-12f, yaw, 0f);
            Vector3 c = W(bx, g + 1.05f, by);
            Octo(k.Cloth, c, q, 1.25f, 0.4f, J(straw, 0.05f));
            Octo(k.Cloth, c + q * new Vector3(0f, 0f, 0.21f), q, 0.85f, 0.02f, new Color(0.88f, 0.85f, 0.76f));
            Octo(k.Cloth, c + q * new Vector3(0f, 0f, 0.22f), q, 0.55f, 0.02f, new Color(0.6f, 0.16f, 0.12f));
            Octo(k.Cloth, c + q * new Vector3(0f, 0f, 0.23f), q, 0.22f, 0.02f, new Color(0.12f, 0.1f, 0.08f));
            foreach (float s in new[] { -1f, 1f })
                BoxP(k.Wood, W(bx + px * s * 0.4f - nx * 0.35f, g + 0.7f, by + py * s * 0.4f - ny * 0.35f), new Vector3(0.09f, 1.5f, 0.09f), Quaternion.Euler(-14f, yaw + 180f, 0f), J(Timber * 0.8f));
            Col(W(bx, g + 0.9f, by), Mathf.Abs(nx) > 0.5f ? new Vector3(0.6f, 1.8f, 1.2f) : new Vector3(1.2f, 1.8f, 0.6f));
            int n = 3 + (int)R(0f, 4f);
            for (int a = 0; a < n; a++)
            {
                Vector3 hit = c + q * new Vector3(R(-0.4f, 0.4f), R(-0.4f, 0.4f), 0.2f);
                var aq = q * Quaternion.Euler(R(-8f, 8f), R(-8f, 8f), 0f);
                BoxP(k.Wood, hit + aq * new Vector3(0f, 0f, 0.3f), new Vector3(0.025f, 0.025f, 0.6f), aq, new Color(0.62f, 0.5f, 0.32f));
                BoxP(k.Cloth, hit + aq * new Vector3(0f, 0f, 0.56f), new Vector3(0.06f, 0.06f, 0.1f), aq, new Color(0.85f, 0.82f, 0.75f));
            }
            for (int a = 0; a < 2; a++)
            {
                float d = R(1.5f, 4f), s = R(-1.2f, 1.2f), ax = bx + nx * d + px * s, ay = by + ny * d + py * s;
                var aq = Quaternion.Euler(R(-60f, -40f), yaw + R(-20f, 20f), 0f);
                BoxP(k.Wood, W(ax, G(ax, ay) + 0.2f, ay) + aq * new Vector3(0f, 0f, 0.1f), new Vector3(0.025f, 0.025f, 0.6f), aq, new Color(0.62f, 0.5f, 0.32f));
            }
        }

        /// <summary>A shooting range: three butts from (x0, y0) along (ax, ay) every 8 m, their faces to (nx, ny); the line
        /// (a log on the ground) 11.5 m before them, a basket of arrows, two archers on it.</summary>
        static void Range(float x0, float y0, float ax, float ay, float nx, float ny)
        {
            for (int i = 0; i < 3; i++) Butt(x0 + ax * 8f * i, y0 + ay * 8f * i, nx, ny);
            float mx = x0 + ax * 8f + nx * 11.5f, my = y0 + ay * 8f + ny * 11.5f, g = G(mx, my);
            Log(W(mx, g + 0.1f, my), Quaternion.Euler(0f, Mathf.Abs(ax) > 0.5f ? 90f : 0f, 0f), 16f, 0.12f);
            float bx = mx - ax * 3.5f + nx * 1f, by = my - ay * 3.5f + ny * 1f, bg = G(bx, by);
            Lathe(k.Wood, W(bx, bg, by), 0.55f, new[] { 0.32f, 0f, 0.4f, 0.4f, 0.42f, 1f }, J(new Color(0.6f, 0.48f, 0.3f)), 8);
            for (int a = 0; a < 9; a++) BoxP(k.Wood, W(bx + R(-0.15f, 0.15f), bg + 0.75f, by + R(-0.15f, 0.15f)), new Vector3(0.025f, 0.7f, 0.025f), Quaternion.Euler(R(-10f, 10f), 0f, R(-10f, 10f)), new Color(0.62f, 0.5f, 0.32f));
            foreach (float s in new[] { -2f, 2f }) Mark("bk_archer" + bkArcher++, mx + ax * s + nx * 0.8f, my + ay * s + ny * 0.8f, 0.1f, PDir(-nx, -ny));
        }

        /// <summary>A sparring ring: sand in a ring of stones, two pairs in it, a bench to the north for those waiting.</summary>
        static void SparRing(float cx, float cy)
        {
            float r = 5.5f;
            Ground("tierra", r - 0.3f, cx, cy);
            int n = 30;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n, sx = cx + Mathf.Cos(a) * r, sy = cy + Mathf.Sin(a) * r, s = R(0.35f, 0.55f);
                Box(k.Stone, W(sx, G(sx, sy) + s * 0.25f, sy), new Vector3(s, s * 0.6f, s * 0.8f), a * Mathf.Rad2Deg + R(-15f, 15f), J(WallStone * 0.95f, 0.06f));
            }
            foreach (float dy in new[] { -1.6f, 1.8f })
            {
                Mark("bk_spar" + bkSpar + "a", cx - 1.1f, cy + dy, 0.1f, Vector3.right);
                Mark("bk_spar" + bkSpar + "b", cx + 1.1f, cy + dy, 0.1f, Vector3.left);
                bkSpar++;
            }
            RestBench(cx, cy - r - 1.6f, 2, false);
        }

        static void Trough(float tx, float ty, bool alongY)
        {
            float tg = G(tx, ty);
            Vector3 size = alongY ? new Vector3(0.9f, 0.7f, 3.2f) : new Vector3(3.2f, 0.7f, 0.9f), water = alongY ? new Vector3(0.65f, 0.03f, 2.9f) : new Vector3(2.9f, 0.03f, 0.65f);
            Solid(k.Stone, W(tx, tg + 0.35f, ty), size, 0f, J(WallStone));
            Box(k.Plaster, W(tx, tg + 0.66f, ty), water, 0f, new Color(0.3f, 0.4f, 0.42f));
            float bx = tx + (alongY ? 0.9f : -1f), by = ty + (alongY ? -1f : 0.9f);
            Lathe(k.Wood, W(bx, G(bx, by), by), 0.4f, new[] { 0f, 0f, 0.42f, 0f, 0.5f, 1f, 0f, 0.95f }, J(Timber * 0.9f), 8);
            if (alongY) Ground("tierra", 1.4f, tx, ty - 1.5f, tx, ty + 1.5f); else Ground("tierra", 1.4f, tx - 1.5f, ty, tx + 1.5f, ty);
        }

        /// <summary>The barracks' gate in the east wall (the gap Y-5 to Y+5): a tall pier of stone on each side with its cap
        /// and a torch outside, the lintel over, and the two leaves of planks with their iron bands hung on the piers, half
        /// shut (swung in, a way of three metres left between them).</summary>
        static void BarracksGate(float gx, float Y)
        {
            Color stone = new Color(0.58f, 0.55f, 0.5f), cap = new Color(0.66f, 0.63f, 0.57f);
            float g = G(gx, Y), top = g + 5.4f;
            foreach (float s in new[] { -1f, 1f })
            {
                float py = Y + s * 5.4f, pg = G(gx, py);
                Solid(k.Stone, W(gx, (pg - 0.6f + top) * 0.5f, py), new Vector3(1.7f, top - pg + 0.6f, 1.6f), 0f, J(stone, 0.02f));
                Box(k.Stone, W(gx, top + 0.15f, py), new Vector3(2f, 0.3f, 1.9f), 0f, J(cap));
                Box(k.Stone, W(gx, pg + 0.25f, py), new Vector3(1.95f, 0.5f, 1.85f), 0f, J(stone * 0.9f)); // (its foot)
                WallTorch(k, W(gx + 0.97f, pg + 3f, py), 90f);
                // the leaf: hung on the pier's inner face, swung in 58 degrees
                float len = 4.5f, h = 3.6f, a = 58f * Mathf.Deg2Rad;
                float hx = gx - 0.2f, hy = Y + s * 4.55f;
                float dx = -Mathf.Sin(a), dy = -s * Mathf.Cos(a);
                float cx = hx + dx * len * 0.5f, cy = hy + dy * len * 0.5f, lg = G(cx, cy);
                float yaw = Mathf.Atan2(dx, -dy) * Mathf.Rad2Deg;
                Solid(k.Wood, W(cx, lg + 0.12f + h * 0.5f, cy), new Vector3(0.14f, h, len), yaw, J(Door * 0.8f));
                for (int i = 0; i < 4; i++) // the planks' joints
                    Box(k.Dark, W(cx, lg + 0.12f + h * 0.5f, cy) + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, -len * 0.5f + (i + 1) * len / 5f), new Vector3(0.16f, h - 0.1f, 0.025f), yaw, new Color(0.18f, 0.12f, 0.08f));
                foreach (float bh in new[] { 0.45f, 1.8f, 3.15f })
                    Box(k.Iron, W(cx, lg + 0.12f + bh, cy), new Vector3(0.18f, 0.14f, len + 0.02f), yaw, J(Iron * 1.2f));
                // the hinge post against the pier, the ring to pull it by
                Box(k.Wood, W(hx, lg + 0.12f + h * 0.5f, hy), new Vector3(0.22f, h + 0.1f, 0.22f), 0f, J(Door * 0.7f));
                Vector3 ring = W(cx + dx * len * 0.3f, lg + 1.6f, cy + dy * len * 0.3f) + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.1f, 0f, 0f);
                Box(k.Iron, ring, new Vector3(0.03f, 0.22f, 0.22f), yaw, J(Iron * 1.3f));
            }
            // the lintel across the piers, a stone with the city's shield in bronze
            Box(k.Stone, W(gx, top - 0.5f, Y), new Vector3(1.5f, 1f, 11.6f), 0f, J(stone * 0.95f, 0.02f));
            Box(k.Stone, W(gx, top + 0.05f, Y), new Vector3(1.75f, 0.12f, 11.9f), 0f, J(cap));
            RoundShield(W(gx + 0.78f, top - 0.5f, Y), Quaternion.Euler(0f, 90f, 0f), 0.85f, new Color(0.16f, 0.2f, 0.42f));
            // the threshold of big stones
            Box(k.Stone, W(gx, g + 0.03f, Y), new Vector3(1.8f, 0.1f, 9.2f), 0f, J(WallStone * 0.85f));
        }

        internal static float dormDoorX = -999f;
        static void BarracksYard(float X, float Y, float hw, float hd)
        {
            var blue = new Color(0.16f, 0.2f, 0.42f);
            bkRest = bkHack = bkArcher = bkSpar = 0;

            // ---- the drill ground between the halls: trodden earth, three platoons of two ranks, each with its officer
            for (float y = 714f; y <= 746f; y += 8f) Ground("tierra", 5.5f, 430f, y, 450f, y);
            float[] rows = { Y - 14.5f, Y, Y + 14.5f };
            for (int b = 0; b < 3; b++)
            {
                for (int r = 0; r < 2; r++)
                    for (int i = 0; i < 6; i++)
                        Mark("bk_drill" + (b * 12 + r * 6 + i), 441f - r * 1.45f, rows[b] + (i - 2.5f) * 1.25f, 0.1f, Vector3.right);
                Mark("bk_master" + b, 446.5f, rows[b], 0.1f, Vector3.left);
            }

            // ---- the stakes: the row in the yard and two more beside it, two men at each row
            foreach (float sy in new[] { Y - 6f, Y + 6f })
                for (int i = 0; i < 4; i++) { float sx = X + 4f + i * 4f; Solid(k.Wood, W(sx, G(sx, sy) + 0.9f, sy), new Vector3(0.3f, 1.8f, 0.3f), 0f, J(Timber)); }
            foreach (float sy in new[] { Y - 6f, Y, Y + 6f })
                foreach (float sx in new[] { X + 8f, X + 16f }) Mark("bk_hack" + bkHack++, sx, sy + 1.3f, 0.1f, Vector3.forward);

            // ---- the training dummies: three rows
            DummyRow(484f, 716f, 1f, 0f, 0f, 1f, blue);   // facing south, north of the gate's way
            DummyRow(460f, 711f, 1f, 0f, 0f, 1f, blue);   // facing south, by the north hall's end
            DummyRow(505f, 698f, 0f, 1f, -1f, 0f, blue);  // facing west, against the east wall

            // ---- the shooting ranges: three
            Range(478f, Y - hd + 4.5f, 1f, 0f, 0f, 1f);   // the butts against the north wall
            Range(508.5f, 744f, 0f, 1f, -1f, 0f);         // against the east wall, south of the gate
            Range(403.5f, 742f, 0f, 1f, 1f, 0f);          // against the west wall, south of the tower

            // ---- the sparring rings: three
            SparRing(488f, 751f);
            SparRing(466f, 751f);
            SparRing(411f, 711f);

            // ---- benches before the halls, the troughs
            RestBench(429.5f, Y + hd - 14.6f, 2, true);
            RestBench(446f, Y + hd - 14.6f, 2, true);
            RestBench(433.5f, Y - hd + 15f, 2, false);
            RestBench(449.5f, Y - hd + 15f, 2, false);
            Trough(457.5f, Y + hd - 9f, true);
            Trough(507.5f, 718f, true);
            Trough(402.5f, 697f, true);

            // ---- weapon racks by the shooting lines and the gate
            Model("weapon_rack", 419.5f, 745f, 2f, 90f); Model("weapon_rack", 419.5f, 753f, 2f, 90f);
            Model("weapon_rack", 500f, 739.5f, 2f, 0f);

            // ---- shields and spears leant on the north hall (its front to the south), crates, baskets
            {
                float fy = Y - hd + 13.2f;
                foreach (float xa in new[] { 425f, 441f })
                {
                    // (the group - four shields, then the spears - kept off the north hall's door, and off the jar beside it)
                    float x0 = xa, lo = dormDoorX - 2.6f, hi = dormDoorX + 2.6f;
                    if (x0 < hi && x0 + 5.8f > lo) x0 = (x0 + 2.9f < dormDoorX) ? lo - 5.8f : hi;
                    for (int i = 0; i < 4; i++)
                    {
                        float sx = x0 + i * 1.05f, g = G(sx, fy);
                        RoundShield(W(sx, g + 0.47f, fy - 0.3f), Quaternion.Euler(-14f, 180f, R(-5f, 5f)), 0.9f, J(blue, 0.06f));
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        float sx = x0 + 4.6f + i * 0.22f, g = G(sx, fy);
                        BoxP(k.Wood, W(sx, g + 1.24f, fy - 0.05f), new Vector3(0.05f, 2.5f, 0.05f), Quaternion.Euler(9f, 0f, R(-2f, 2f)), J(Timber)); // (leant: the top against the wall)
                        Box(k.Iron, W(sx, g + 2.58f, fy - 0.3f), new Vector3(0.05f, 0.25f, 0.03f), 0f, J(Bronze));
                    }
                }
                Crate(W(453f, G(453f, fy - 0.5f), fy - 0.5f), 0.8f, 5f);
                Crate(W(453.9f, G(453.9f, fy - 0.4f), fy - 0.4f), 0.7f, -8f);
                Crate(W(453.4f, G(453f, fy - 0.5f) + 0.8f, fy - 0.5f), 0.6f, 20f);
                Barrel(W(452.4f, G(452.4f, fy - 1.6f), fy - 1.6f), 1.0f);
            }
            BarracksGate(X + hw, Y);

            // crates and barrels by the south wall and in the north-west corner
            foreach (var (cx, cy) in new[] { (462f, Y + hd - 2.2f), (478f, Y + hd - 2.2f), (419f, Y - hd + 2.4f) })
            {
                Crate(W(cx, G(cx, cy), cy), 0.8f, R(-10f, 10f));
                Crate(W(cx + 0.95f, G(cx + 0.95f, cy), cy), 0.7f, R(-10f, 10f));
                Crate(W(cx + 0.4f, G(cx, cy) + 0.8f, cy), 0.6f, R(-20f, 20f));
                Barrel(W(cx - 1f, G(cx - 1f, cy), cy), 1f);
                Barrel(W(cx - 1.9f, G(cx - 1.9f, cy + 0.2f), cy + 0.2f), 0.9f);
            }
        }
    }
}
