using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The agora's parts beyond the plain stalls: the galleries under the stoas (shops, tables of goods, the stores, a corner
    /// to sit), the square with its fountain, the awnings (big stalls) and the small stalls, barrels, the city's corner (an
    /// open altar in its precinct, stelae, columns with offerings) and the ways in, each marked by its herms.
    /// </summary>
    public static partial class ThebesCity
    {
        /// <summary>The yaw that looks from one point of the plan to another.</summary>
        static float ALook(float X, float Y, float tX, float tY) => Mathf.Atan2(tX - X, -(tY - Y)) * Mathf.Rad2Deg;

        /// <summary>One of the editor's things (a bench, a lamp, a fountain...), on the agora's paving; lit if it burns.</summary>
        static void AProp(string kind, float X, float Y, float yaw, float tall = 0f, float? y = null)
        {
            if (tall <= 0f) tall = ThebesProps.Tall(kind);
            var pos = W(X, y ?? G(X, Y) + 0.1f, Y);
            ThebesProps.Build(models, kind, pos, tall, yaw);
            if (ThebesProps.Lit(kind, out var fl, out float fs, out float fr, out float fi)) { float sc = tall / ThebesProps.Tall(kind); Flame(pos + Quaternion.Euler(0f, yaw, 0f) * (fl * sc), fs * sc, fr, fi); }
        }

        /// <summary>Where a stall's keeper stands (one of the agora's: the watch puts a man at every other one).</summary>
        static void KeeperMark(Vector3 at, Vector3 face)
        {
            string id = "astall" + AgoraStalls;
            Marks[id] = at + Vector3.up * 0.1f; Faces[id] = face;
            AgoraStalls++;
        }

        // ------------------------------------------------------------------ the galleries
        /// <summary>The inside of a stoa, bay by bay (two of its columns' spans each): a shop at its back wall, two tables of
        /// goods, the stores (jars, crates, sacks, the scales), or a corner to sit; a torch on the back wall every other bay.
        /// The strip before the columns is kept clear to walk.</summary>
        static void Gallery(float X, float Y, float yaw, float len, float deep, int seed)
        {
            var sp = Span(X, Y, len * 0.5f, deep * 0.5f, yaw);
            float fl = sp.y + 0.2f;
            var f = new Frame(X, Y, yaw, fl);
            float back = -deep * 0.5f + 0.6f;
            const float bay = 7.2f;
            int n = Mathf.FloorToInt((len - 1.2f) / bay);
            float x0 = -n * bay * 0.5f;
            int[] plan = { 0, 1, 0, 2, 0, 3, 0, 0, 1, 0, 2, 3 };
            Trade[] tr = { Trade.Potter, Trade.Cloth, Trade.Oil, Trade.Smith, Trade.Bread, Trade.Greens, Trade.Fish, Trade.Cloth, Trade.Potter, Trade.Oil };
            for (int b = 0; b < n; b++)
            {
                float bx = x0 + (b + 0.5f) * bay;
                Trade t = tr[(b * 3 + seed) % tr.Length];
                switch (plan[(b + seed) % plan.Length])
                {
                    case 0: { var p = f.Plan(bx, back + 1.1f); Stall(p.x, p.y, yaw, t, null, false, fl); break; }
                    case 1: // two tables of goods, the seller between them, stools before them
                        foreach (float s in new[] { -1.75f, 1.75f })
                        {
                            Trade tt = s < 0f ? t : tr[(b * 3 + seed + 4) % tr.Length];
                            Solid(k.Wood, f.At(bx + s, 0.39f, back + 2.3f), new Vector3(2.4f, 0.78f, 0.95f), yaw, J(Timber * 1.15f));
                            Box(k.Wood, f.At(bx + s, 0.8f, back + 2.3f), new Vector3(2.55f, 0.05f, 1.05f), yaw, J(Timber * 1.35f));
                            TableGoods(tt, f.At, bx + s, 0.83f, back + 2.3f, 2.2f, yaw);
                            foreach (float u in new[] { -0.6f, 0.6f }) Solid(k.Wood, f.At(bx + s + u, 0.22f, back + 3.25f), new Vector3(0.4f, 0.44f, 0.4f), yaw, J(Timber * 0.9f));
                            Crate(f.At(bx + s - 0.5f, 0f, back + 0.5f), 0.8f, yaw + R(-8f, 8f));
                            if (R(0f, 1f) < 0.6f) Sack(f.At(bx + s + 0.6f, 0f, back + 0.45f), 0.8f); else Amphora(f.At(bx + s + 0.6f, 0f, back + 0.45f), 1f, J(Clay));
                        }
                        KeeperMark(f.At(bx, 0f, back + 1.3f), f.Dir(0f, 1f));
                        break;
                    case 2: // the stores: big jars along the wall, crates stacked, sacks, the scales on their bench
                        for (int i = 0; i < 3; i++) Pithos(f.At(bx - 2.6f + i * 1.15f, 0f, back + 0.6f), R(1.15f, 1.4f));
                        Crate(f.At(bx + 1.1f, 0f, back + 0.55f), 0.95f, yaw + R(-6f, 6f));
                        Crate(f.At(bx + 1.1f, 0.95f, back + 0.55f), 0.75f, yaw + R(-15f, 15f));
                        Crate(f.At(bx + 2.2f, 0f, back + 0.6f), 0.85f, yaw + R(-6f, 6f));
                        for (int i = 0; i < 3; i++) Sack(f.At(bx - 2.2f + i * 0.75f, 0f, back + 1.75f), R(0.75f, 0.9f));
                        for (int i = 0; i < 3; i++) Amphora(f.At(bx + 1.2f + i * 0.6f, 0f, back + 1.7f), 0.95f, J(i % 2 == 0 ? Clay : ClayDark));
                        Scales(f, bx + 2.6f, back + 2.4f, yaw);
                        break;
                    default: // a corner to sit: a stone bench along the wall, another before it, a jar of water, a plant
                        Solid(k.Stone, f.At(bx, 0.23f, back + 0.35f), new Vector3(5f, 0.46f, 0.6f), yaw, J(Marble * 0.93f));
                        Solid(k.Stone, f.At(bx, 0.23f, back + 2.6f), new Vector3(3.2f, 0.46f, 0.6f), yaw, J(Marble * 0.93f));
                        AProp("pot_plant", f.Plan(bx - 2.9f, back + 0.4f).x, f.Plan(bx - 2.9f, back + 0.4f).y, 0f, 0f, fl);
                        AProp("jar_big", f.Plan(bx + 2.9f, back + 0.5f).x, f.Plan(bx + 2.9f, back + 0.5f).y, R(0f, 360f), 0f, fl);
                        // cloths hung on the wall to dry, in the shop's colours
                        for (int i = 0; i < 3; i++) Box(k.Cloth, f.At(bx - 1.4f + i * 1.4f, 2.4f, back + 0.04f), new Vector3(1f, 1.4f, 0.03f), yaw, J(new Color(0.55f + i * 0.12f, 0.3f + i * 0.08f, 0.25f), 0.06f));
                        break;
                }
                if (b % 2 == 1) WallTorch(k, f.At(bx - bay * 0.5f, 2.7f, back), yaw);
            }
        }

        /// <summary>A pair of scales on a small table: the beam on its post, the two bronze pans.</summary>
        static void Scales(Frame f, float x, float z, float yaw)
        {
            Solid(k.Wood, f.At(x, 0.38f, z), new Vector3(0.9f, 0.76f, 0.6f), yaw, J(Timber * 1.2f));
            Box(k.Wood, f.At(x, 1.05f, z), new Vector3(0.06f, 0.55f, 0.06f), yaw, J(Timber * 0.8f));
            Box(k.Iron, f.At(x, 1.3f, z), new Vector3(0.8f, 0.04f, 0.04f), yaw, J(Bronze));
            foreach (float s in new[] { -0.38f, 0.38f })
            {
                Box(k.Iron, f.At(x + s, 1.12f, z), new Vector3(0.015f, 0.34f, 0.015f), yaw, J(Bronze));
                Lathe(k.Iron, f.At(x + s, 0.92f, z), 0.06f, new[] { 0f, 0f, 2.2f, 0f, 2.6f, 1f, 0f, 1f }, J(Bronze));
            }
        }

        /// <summary>What a table holds by its trade, laid out along its width.</summary>
        static void TableGoods(Trade t, System.Func<float, float, float, Vector3> L, float x, float top, float z, float w, float yaw)
        {
            int n = Mathf.Max(2, Mathf.FloorToInt(w / 0.72f));
            float step = w / n, a = x - w * 0.5f + step * 0.5f;
            var q = Quaternion.Euler(0f, yaw, 0f);
            Color[] crop = { new Color(0.45f, 0.62f, 0.25f), new Color(0.74f, 0.24f, 0.16f), new Color(0.88f, 0.55f, 0.15f), new Color(0.48f, 0.3f, 0.45f), new Color(0.7f, 0.66f, 0.3f) };
            Color[] dye = { new Color(0.62f, 0.16f, 0.16f), new Color(0.24f, 0.32f, 0.6f), new Color(0.86f, 0.8f, 0.62f), new Color(0.5f, 0.2f, 0.45f), new Color(0.32f, 0.5f, 0.3f), new Color(0.82f, 0.62f, 0.2f) };
            for (int i = 0; i < n; i++)
            {
                float u = a + i * step;
                switch (t)
                {
                    case Trade.Potter: if (i % 3 == 0) Krater(L(u, top, z), 0.3f, J(Black)); else if (i % 3 == 1) Amphora(L(u, top, z), 0.48f, J(Clay)); else { Cup(L(u - 0.15f, top, z), J(Black)); Cup(L(u + 0.18f, top, z + 0.15f), J(Clay)); } break;
                    case Trade.Oil: Amphora(L(u, top, z), 0.5f, J(i % 2 == 0 ? ClayDark : Clay)); break;
                    case Trade.Fish: for (int j = 0; j < 2; j++) BoxP(k.Iron, L(u, top + 0.04f, z - 0.15f + j * 0.3f), new Vector3(0.42f, 0.07f, 0.12f), q * Quaternion.Euler(0f, R(-16f, 16f), 0f), J(new Color(0.62f, 0.66f, 0.7f), 0.08f)); break;
                    case Trade.Greens: Basket(L(u, top, z), 0.32f, J(crop[((i + (int)x) % crop.Length + crop.Length) % crop.Length])); break;
                    case Trade.Bread: Loaf(L(u - 0.15f, top, z - 0.15f), J(new Color(0.72f, 0.5f, 0.26f), 0.08f)); Loaf(L(u + 0.15f, top, z + 0.15f), J(new Color(0.66f, 0.44f, 0.22f), 0.08f)); break;
                    case Trade.Cloth: Box(k.Cloth, L(u, top + 0.12f, z), new Vector3(0.5f, 0.24f, 0.75f), yaw, J(dye[((i + (int)z) % dye.Length + dye.Length) % dye.Length])); break;
                    default: Box(k.Iron, L(u, top + 0.03f, z), new Vector3(0.09f, 0.05f, 0.7f), yaw, J(new Color(0.55f, 0.55f, 0.58f))); if (i % 2 == 0) Box(k.Iron, L(u + 0.2f, top + 0.1f, z), new Vector3(0.3f, 0.18f, 0.25f), yaw, J(Bronze)); break;
                }
            }
        }

        // ------------------------------------------------------------------ big and small stalls, barrels
        /// <summary>An awning: a big cloth on six posts over a long table, the stock behind (a keeper).</summary>
        static void Toldo(float X, float Y, float yaw, Trade t)
        {
            float f = Span(X, Y, 3.4f, 2.3f, yaw).y + 0.12f;
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = W(X, 0f, Y);
            Vector3 L(float x, float y, float z) { var v = c + q * new Vector3(x, 0f, z); v.y = f + y; return v; }
            Color awn = AwnColor(t);
            foreach (float x in new[] { -3.1f, 0f, 3.1f })
            {
                Solid(k.Wood, L(x, 1.3f, 2f), new Vector3(0.15f, 2.6f, 0.15f), yaw, J(Timber));
                Solid(k.Wood, L(x, 1.5f, -2f), new Vector3(0.15f, 3f, 0.15f), yaw, J(Timber));
            }
            foreach (float z in new[] { -2f, 2f }) Box(k.Wood, L(0f, z > 0f ? 2.6f : 3f, z), new Vector3(6.4f, 0.1f, 0.1f), yaw, J(Timber));
            BoxP(k.Cloth, L(0f, 2.86f, 0f), new Vector3(6.7f, 0.05f, 4.6f), q * Quaternion.Euler(5.7f, 0f, 0f), J(awn * 0.95f, 0.03f));
            // the scalloped edge, in the cream and the colour by turns
            Color cream = new Color(0.9f, 0.86f, 0.74f);
            for (int s = 0; s < 8; s++) Box(k.Cloth, L(-2.94f + s * 0.84f, 2.45f, 2.3f), new Vector3(0.82f, 0.32f, 0.03f), yaw, s % 2 == 0 ? J(cream) : J(awn * 0.85f));
            foreach (float sx in new[] { -3.35f, 3.35f }) Box(k.Cloth, L(sx, 2.6f, 0f), new Vector3(0.03f, 0.3f, 4.5f), yaw, J(awn * 0.85f));
            // the long table, the goods on it; the stock behind
            Solid(k.Wood, L(0f, 0.42f, 0.6f), new Vector3(5.4f, 0.84f, 1f), yaw, J(Timber * 1.12f));
            Box(k.Wood, L(0f, 0.87f, 0.6f), new Vector3(5.55f, 0.06f, 1.1f), yaw, J(Timber * 1.35f));
            TableGoods(t, L, 0f, 0.9f, 0.6f, 5.2f, yaw);
            switch (t)
            {
                case Trade.Bread: Sack(L(-2.4f, 0f, -1.4f), 0.9f); Sack(L(-1.6f, 0f, -1.5f), 0.8f); Basket(L(2.3f, 0f, -1.4f), 0.45f, J(new Color(0.72f, 0.5f, 0.26f))); break;
                case Trade.Smith:
                    Solid(k.Wood, L(-2.2f, 0.3f, -1.2f), new Vector3(0.6f, 0.6f, 0.6f), yaw, J(Timber * 0.8f));
                    Box(k.Iron, L(-2.2f, 0.72f, -1.2f), new Vector3(0.32f, 0.24f, 0.7f), yaw, J(Iron * 1.6f));
                    Model("weapon_rack", ThebesGen.PX(L(1.8f, 0f, -1.5f).x), ThebesGen.PY(L(1.8f, 0f, -1.5f).z), 1.7f, yaw, null, f);
                    break;
                case Trade.Cloth: for (int i = 0; i < 5; i++) Box(k.Cloth, L(-2.6f + i * 1.3f, 1.7f, -1.97f), new Vector3(1.1f, 2f, 0.03f), yaw, J(new Color(0.3f + i * 0.12f, 0.25f + (i % 2) * 0.2f, 0.55f - i * 0.08f))); Crate(L(2.4f, 0f, -1.3f), 0.8f, yaw); break;
                case Trade.Greens: for (int i = 0; i < 4; i++) Basket(L(-2.4f + i * 1.4f, 0f, -1.35f), 0.46f, J(new Color(0.45f + i * 0.1f, 0.55f, 0.25f))); break;
                default: for (int i = 0; i < 3; i++) Pithos(L(-2.2f + i * 1.3f, 0f, -1.35f), R(1.1f, 1.3f)); Amphora(L(2.5f, 0f, -1.3f), 1f, J(Clay)); break;
            }
            KeeperMark(L(0f, 0f, -0.4f), q * Vector3.forward);
        }

        /// <summary>A small stall: a trestle table under a cloth on four poles, baskets on the ground beside it (a keeper).</summary>
        static void SmallStall(float X, float Y, float yaw, Trade t)
        {
            float f = Span(X, Y, 1.5f, 1.2f, yaw).y + 0.12f;
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = W(X, 0f, Y);
            Vector3 L(float x, float y, float z) { var v = c + q * new Vector3(x, 0f, z); v.y = f + y; return v; }
            Color awn = AwnColor(t);
            foreach (float x in new[] { -1.15f, 1.15f })
            {
                Solid(k.Wood, L(x, 1.2f, -0.75f), new Vector3(0.09f, 2.4f, 0.09f), yaw, J(Timber * 0.9f));
                Box(k.Wood, L(x, 0.95f, 0.9f), new Vector3(0.07f, 1.9f, 0.07f), yaw, J(Timber * 0.9f));
            }
            BoxP(k.Cloth, L(0f, 2.15f, 0.07f), new Vector3(2.6f, 0.04f, 1.9f), q * Quaternion.Euler(14f, 0f, 0f), J(Color.Lerp(awn, new Color(0.86f, 0.8f, 0.66f), 0.35f), 0.04f));
            Solid(k.Wood, L(0f, 0.37f, 0.3f), new Vector3(1.9f, 0.74f, 0.8f), yaw, J(Timber * 1.05f));
            Box(k.Wood, L(0f, 0.77f, 0.3f), new Vector3(2.05f, 0.05f, 0.9f), yaw, J(Timber * 1.3f));
            TableGoods(t, L, 0f, 0.8f, 0.3f, 1.8f, yaw);
            switch (t)
            {
                case Trade.Greens: case Trade.Bread: Basket(L(-1.55f, 0f, 0.5f), 0.4f, J(new Color(0.62f, 0.5f, 0.24f))); Basket(L(1.55f, 0f, 0.1f), 0.42f, J(new Color(0.5f, 0.6f, 0.26f))); break;
                case Trade.Potter: case Trade.Oil: Amphora(L(-1.55f, 0f, 0.3f), 0.95f, J(Clay)); Amphora(L(1.55f, 0f, 0.4f), 0.9f, J(ClayDark)); break;
                default: Sack(L(-1.55f, 0f, 0.3f), 0.8f); Crate(L(1.55f, 0f, 0.2f), 0.7f, yaw + 10f); break;
            }
            KeeperMark(L(0f, 0f, -0.35f), q * Vector3.forward);
        }

        /// <summary>A barrel: staves bellied, iron hoops; one bumps into it.</summary>
        static void Barrel(Vector3 foot, float h)
        {
            Lathe(k.Wood, foot, h, new[] { 0f, 0f, 0.3f, 0f, 0.36f, 0.25f, 0.375f, 0.5f, 0.36f, 0.75f, 0.3f, 1f, 0f, 1f }, J(Timber * 1.15f, 0.06f), 10);
            foreach (var (y, r) in new[] { (0.1f, 0.33f), (0.33f, 0.37f), (0.67f, 0.37f), (0.9f, 0.33f) })
                Lathe(k.Iron, foot + Vector3.up * y * h, h, new[] { r + 0.01f, 0f, r + 0.012f, 0.035f, 0f, 0.035f }, J(Iron * 1.4f), 10);
            PS2Spawn.BoxCollider(cols, foot + Vector3.up * h * 0.5f, new Vector3(0.7f * h, h, 0.7f * h), Quaternion.identity);
        }

        /// <summary>A few barrels stood together (one on its fellows when there are four).</summary>
        static void Barrels(float X, float Y, int n)
        {
            float f = G(X, Y) + 0.12f;
            var at = new[] { new Vector2(-0.45f, -0.4f), new Vector2(0.45f, -0.35f), new Vector2(0f, 0.42f) };
            for (int i = 0; i < Mathf.Min(n, 3); i++) Barrel(W(X + at[i].x, f, Y + at[i].y), R(0.95f, 1.1f));
            if (n > 3) Barrel(W(X, f + 1.0f, Y - 0.2f), 0.9f);
        }

        // ------------------------------------------------------------------ the square
        /// <summary>The square: a round floor of stone in rings, the big fountain in its middle, benches round it looking in,
        /// bronze lamps behind them, plane trees in their planters with flowers at the four corners. Kept low and open: the
        /// carts and the people cross it all round.</summary>
        static void Plaza(float X, float Y)
        {
            RoundPave(X, Y, 11f);
            AProp("fountain_big", X, Y, 0f, ThebesProps.Tall("fountain_big") * 1.15f, G(X, Y) + 0.13f);
            foreach (var (dx, dy) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
            {
                float bx = X + dx * 4.95f, by = Y + dy * 4.95f;
                AProp("bench_stone", bx, by, ALook(bx, by, X, Y));
                // pots at the bench's ends
                float side = ALook(bx, by, X, Y) + 90f;
                Vector3 sd = Quaternion.Euler(0f, side, 0f) * Vector3.forward;
                foreach (float s in new[] { -1.6f, 1.6f }) AProp("pot_flowers", bx + sd.x * s, by - sd.z * s, 0f);
                AProp("lamp_bronze", X + dx * 7f, Y + dy * 7f, 0f);
                float tx = X + dx * 13f, ty = Y + dy * 13f;
                ThebesLand.Tree("oak_tree", tx, ty, R(7.5f, 8.5f));
                ThebesProps.Planter(models, W(tx, G(tx, ty) + 0.09f, ty), 8f * OakPlanter);
                AProp("flowerbed", tx + dx * 3.1f, ty, 90f); AProp("flowerbed", tx, ty + dy * 3.1f, 0f);
            }
        }

        /// <summary>A round floor of stone following the ground, in rings of two stones by turns.</summary>
        static void RoundPave(float X, float Y, float r)
        {
            const int seg = 32;
            Color[] tone = { new Color(0.86f, 0.83f, 0.76f), new Color(0.7f, 0.66f, 0.58f) };
            float r0 = 0f; int band = 0;
            while (r0 < r - 0.01f)
            {
                float r1 = Mathf.Min(r, r0 + (band == 0 ? 4.6f : band % 2 == 1 ? 0.8f : 2.2f));
                Color c = J(tone[band % 2], 0.02f);
                int s = k.Pave.VertexCount;
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg;
                    foreach (float rr in new[] { r0, r1 })
                    {
                        float px = X + Mathf.Cos(a) * rr, py = Y + Mathf.Sin(a) * rr;
                        k.Pave.Add(W(px, G(px, py) + 0.15f, py), Vector3.up, new Vector2(px / 2f, py / 2f), c);
                    }
                }
                for (int i = 0; i < seg; i++) { int a = s + i * 2; k.Pave.Quad(a, a + 2, a + 3, a + 1); }
                r0 = r1; band++;
            }
        }

        // ------------------------------------------------------------------ the city's corner
        /// <summary>A stele: a slab of marble on its base, a little pediment, the decree cut in lines, a relief over it.</summary>
        static void Stele(float X, float Y, float yaw, float h)
        {
            float f = G(X, Y) + 0.12f;
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = W(X, 0f, Y);
            Vector3 L(float x, float y, float z) { var v = c + q * new Vector3(x, 0f, z); v.y = f + y; return v; }
            Solid(k.Stone, L(0f, 0.17f, 0f), new Vector3(1f, 0.34f, 0.6f), yaw, J(WallStone));
            Solid(k.Stone, L(0f, 0.34f + h * 0.5f, 0f), new Vector3(0.74f, h, 0.2f), yaw, J(Marble, 0.03f));
            Gable(k.Stone, L(0f, 0.34f + h, 0f), 0.22f, 0.8f, 0.24f, yaw + 90f, J(Marble), 0.02f);
            Box(k.Stone, L(0f, 0.34f + h * 0.8f, 0.105f), new Vector3(0.56f, h * 0.26f, 0.02f), yaw, J(Marble * 0.85f));
            for (int i = 0; i < 6; i++) Box(k.Dark, L(0f, 0.34f + h * 0.18f + i * h * 0.075f, 0.106f), new Vector3(0.52f, 0.025f, 0.01f), yaw, new Color(0.4f, 0.37f, 0.33f));
        }

        /// <summary>A bronze tripod: three legs, the bowl on them, its two ring handles.</summary>
        static void Tripod(Vector3 foot, float h)
        {
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f;
                var q = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(-8f, 0f, 0f);
                BoxP(k.Iron, foot + Quaternion.Euler(0f, a, 0f) * Vector3.forward * h * 0.16f + Vector3.up * h * 0.36f, new Vector3(0.035f, h * 0.74f, 0.035f), q, J(Bronze));
            }
            Lathe(k.Iron, foot + Vector3.up * h * 0.66f, h * 0.36f, new[] { 0f, 0f, 0.5f, 0.15f, 0.8f, 0.6f, 0.82f, 1f, 0f, 0.9f }, J(Bronze));
            foreach (float s in new[] { -1f, 1f }) Box(k.Iron, foot + new Vector3(s * h * 0.26f, h * 1.06f, 0f), new Vector3(0.03f, h * 0.16f, h * 0.14f), 0f, J(Bronze));
        }

        /// <summary>A column standing alone with an offering on it: a tripod (0) or a little bronze Athena (1).</summary>
        static void Votive(float X, float Y, int kind)
        {
            float f = G(X, Y) + 0.12f;
            Solid(k.Stone, W(X, f + 0.2f, Y), new Vector3(1f, 0.4f, 1f), 0f, J(WallStone));
            Column(k.Stone, W(X, f + 0.4f, Y), 0.22f, 2.8f, J(Marble, 0.03f));
            Box(k.Stone, W(X, f + 3.27f, Y), new Vector3(0.7f, 0.14f, 0.7f), 0f, J(Marble));
            if (kind == 0) Tripod(W(X, f + 3.34f, Y), 0.9f);
            else Model("statue_athena", X, Y, 1f, R(0f, 360f), new Color(0.62f, 0.46f, 0.26f), f + 3.34f);
        }

        /// <summary>The open altar of Zeus Agoraios where his temple stood: a low wall of stone round its precinct (open to the
        /// square), the altar with its fire in the middle, tripods beside it, offerings at its foot, stelae along the back,
        /// columns with offerings, laurels, torches at the way in.</summary>
        static void Sanctuary(float X, float Y)
        {
            // the precinct: local x along the plan's Y, its front (+z) to the west
            var fs = new Frame(X, Y, 270f, G(X, Y));
            Color stone = J(WallStone, 0.03f);
            FLowWall(fs, -6f, -8f, 6f, -8f, 0.9f, 0.45f, stone);
            FLowWall(fs, -6f, -8f, -6f, 8f, 0.9f, 0.45f, stone);
            FLowWall(fs, 6f, -8f, 6f, 8f, 0.9f, 0.45f, stone);
            FLowWall(fs, -6f, 8f, -1.7f, 8f, 0.9f, 0.45f, stone);
            FLowWall(fs, 1.7f, 8f, 6f, 8f, 0.9f, 0.45f, stone);
            foreach (float s in new[] { -1f, 1f }) FLowWall(fs, s * 1.9f, 8f, s * 1.9f, 8f, 1.6f, 0.6f, J(Marble * 0.95f));
            Pave(X - 7.7f, Y - 5.7f, X + 7.7f, Y + 5.7f, new Color(0.86f, 0.83f, 0.77f), 0.15f);
            // the altar, its fire
            Altar(X + 0.5f, Y, 270f);
            float af = Span(X + 0.5f, Y, 2f, 1.5f, 270f).y + 0.12f;
            Flame(W(X + 0.5f, af + 1.36f, Y), 0.55f, 11f, 1.5f);
            Tripod(W(X + 0.5f, G(X + 0.5f, Y - 3.4f) + 0.15f, Y - 3.4f), 1.3f);
            Tripod(W(X + 0.5f, G(X + 0.5f, Y + 3.4f) + 0.15f, Y + 3.4f), 1.3f);
            // the offerings at its foot: fruit in baskets, wine, oil, a krater
            float g = G(X - 2.4f, Y) + 0.15f;
            Basket(W(X - 2.6f, g, Y - 1.4f), 0.36f, J(new Color(0.74f, 0.24f, 0.16f)));
            Basket(W(X - 2.6f, g, Y + 1.4f), 0.34f, J(new Color(0.48f, 0.3f, 0.45f)));
            Amphora(W(X - 2.2f, g, Y - 2.2f), 0.8f, J(Clay)); Amphora(W(X - 2.2f, g, Y + 2.2f), 0.75f, J(ClayDark));
            Krater(W(X - 2.9f, g, Y), 0.34f, J(Black));
            // the stelae along the back, columns with offerings at the front corners, laurels
            for (int i = 0; i < 4; i++) Stele(X + 7f, Y - 4.2f + i * 2.8f, 270f, 1.6f + (i % 2) * 0.35f);
            Votive(X - 6.3f, Y - 4.5f, 1); Votive(X - 6.3f, Y + 4.5f, 0);
            AProp("pot_plant", X + 4f, Y - 5f, 0f, 1.3f); AProp("pot_plant", X + 4f, Y + 5f, 0f, 1.3f);
            // the way in: torches either side
            AProp("torch_ground", X - 9.4f, Y - 2.6f, 0f); AProp("torch_ground", X - 9.4f, Y + 2.6f, 0f);
            Mark("altar", X - 3.8f, Y, 0.1f, Vector3.right);
        }

        // ------------------------------------------------------------------ the ways in
        /// <summary>A way into the agora from a street: a strip of darker flags from (X0, Y0) in to (X1, Y1), a herm on each side
        /// where it comes in.</summary>
        static void AgoraWay(float X0, float Y0, float X1, float Y1, float wide)
        {
            Vector2 a = new Vector2(X0, Y0), b = new Vector2(X1, Y1), d = (b - a).normalized, s = new Vector2(-d.y, d.x);
            float hw = wide * 0.5f;
            Pave(Mathf.Min(X0, X1) - (Mathf.Abs(d.x) < 0.5f ? hw : 0f), Mathf.Min(Y0, Y1) - (Mathf.Abs(d.y) < 0.5f ? hw : 0f),
                 Mathf.Max(X0, X1) + (Mathf.Abs(d.x) < 0.5f ? hw : 0f), Mathf.Max(Y0, Y1) + (Mathf.Abs(d.y) < 0.5f ? hw : 0f), new Color(0.66f, 0.62f, 0.55f), 0.14f);
            var lot = ThebesGen.LotOf("agora");
            // the herms just inside the agora's edge
            Vector2 inAt = a;
            for (float t = 0f; t < (b - a).magnitude; t += 0.5f)
            {
                var p = a + d * t;
                if (Mathf.Abs(p.x - lot.C.x) < lot.Half.x - 1.5f && Mathf.Abs(p.y - lot.C.y) < lot.Half.y - 1.5f) { inAt = p; break; }
            }
            foreach (float k2 in new[] { -1f, 1f }) { var h = inAt + s * k2 * (hw + 0.7f); Herm(h.x, h.y); }
        }
    }
}
