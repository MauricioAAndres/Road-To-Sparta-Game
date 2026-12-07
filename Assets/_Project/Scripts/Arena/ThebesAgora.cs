using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The agora of Thebes, built piece by piece from the city's own few materials (no new ones: it all merges into the
    /// agora's meshes): rows of stalls by trade under striped awnings (potters, oil and wine, fish, greens, bread, cloth,
    /// smiths), the pottery turned on a lathe (amphorae, pithoi, kraters), crates, sacks and baskets; the bema one speaks
    /// from, an altar, herms at the ways in, statues on their pedestals and a fountain house. A cross of open ways is kept
    /// clear through it (the streets in, the carts, the people), and the people walk the aisles (<see cref="AgoraWalks"/>).
    /// </summary>
    public static partial class ThebesCity
    {
        /// <summary>The ways the agora's people walk (plan points), between the stalls and not through them.</summary>
        public static readonly List<Vector2[]> AgoraWalks = new List<Vector2[]>();
        /// <summary>How many stalls the agora has (for the tests).</summary>
        public static int AgoraStalls { get; private set; }

        enum Trade { Potter, Oil, Fish, Greens, Bread, Cloth, Smith }

        static readonly Color Clay = new Color(0.72f, 0.4f, 0.24f), ClayDark = new Color(0.55f, 0.3f, 0.18f), Black = new Color(0.16f, 0.13f, 0.11f),
                              Wicker = new Color(0.62f, 0.5f, 0.3f), Burlap = new Color(0.66f, 0.58f, 0.42f), Bronze = new Color(0.62f, 0.46f, 0.26f);

        static void Agora()
        {
            var lot = ThebesGen.LotOf("agora");
            Pave(lot.C.x - lot.Half.x, lot.C.y - lot.Half.y, lot.C.x + lot.Half.x, lot.C.y + lot.Half.y, new Color(0.8f, 0.76f, 0.68f), 0.12f);
            Stoa(lot.C.x, lot.C.y - lot.Half.y + 6f, 180f, 150f, 9f);  // the north side, looking south
            Stoa(lot.C.x - lot.Half.x + 6f, lot.C.y + 10f, 90f, 90f, 9f); // the west side, looking east
            float X = lot.C.x, Y = lot.C.y, y = G(X, Y);
            // Athena in the middle, where the two open ways cross
            Pedestal(X, Y, 3.2f, 2.2f);
            Model("statue_athena", X, Y, 4.2f, 180f, null, y + 2.45f);

            // the stalls, in rows facing each other across their aisle (the backs to the open ways)
            AgoraStalls = 0;
            Trade[] nw1 = { Trade.Potter, Trade.Potter, Trade.Oil, Trade.Potter, Trade.Oil, Trade.Potter, Trade.Oil, Trade.Potter, Trade.Oil };
            Trade[] nw2 = { Trade.Cloth, Trade.Smith, Trade.Cloth, Trade.Potter, Trade.Smith, Trade.Cloth, Trade.Potter, Trade.Smith, Trade.Cloth };
            Trade[] sw1 = { Trade.Fish, Trade.Greens, Trade.Fish, Trade.Greens, Trade.Fish, Trade.Greens, Trade.Greens, Trade.Fish, Trade.Greens };
            Trade[] sw2 = { Trade.Bread, Trade.Greens, Trade.Bread, Trade.Greens, Trade.Bread };
            Trade[] se1 = { Trade.Bread, Trade.Cloth, Trade.Fish, Trade.Cloth, Trade.Bread };
            Row(656f, 760f, 180f, nw1);
            Row(656f, 785f, 0f, nw2);
            Row(656f, 828f, 180f, sw1);
            Row(656f, 851f, 0f, sw2);
            Row(758f, 828f, 180f, se1);
            Trade[] ne1 = { Trade.Smith, Trade.Potter, Trade.Oil, Trade.Cloth, Trade.Smith };
            Row(758f, 785f, 0f, ne1);
            // an island of stalls in the south, between the carts' two ways out (to the Cadmea, to the Electra gate), facing the south stoa
            Row(728f, 845f, 180f, new[] { Trade.Fish, Trade.Greens, Trade.Bread, Trade.Oil });
            // a row along the east side, looking west
            RowN(822f, 826f, 270f, new[] { Trade.Greens, Trade.Potter, Trade.Fish, Trade.Cloth, Trade.Bread });
            // goods stacked at the rows' ends
            foreach (var (gx, gy) in new[] { (660f, 792f), (670f, 822f), (700f, 822f), (760f, 822f), (780f, 822f), (792f, 790f) }) Heap(gx, gy);

            // the north-east: the bema one speaks from, the temple of Zeus Agoraios and its altar, Apollo Ismenios and the hoplite of the city's dead
            Bema(764f, 762f, 180f);
            Temple(790f, 775f);
            Altar(774f, 775f, 270f);
            Pedestal(814f, 762f, 2.4f, 1.8f); Model("statue_apollo", 814f, 762f, 3.6f, 270f, null, G(814f, 762f) + 1.95f);
            Pedestal(814f, 788f, 2.4f, 1.8f); Model("hoplite_statue", 814f, 788f, 3.4f, 270f, null, G(814f, 788f) + 1.95f);
            // the south: a stoa, the fountain house at its end; the council's house in the south-west
            Stoa(738f, 869f, 0f, 46f, 8f);
            Krene(771f, 858f, 0f);
            Bouleuterion(668f, 865f);
            StoaShops(730f, 741f);
            foreach (var (bx, by) in new[] { (761f, 853f), (785f, 853f), (708f, 794f), (754f, 794f), (708f, 820f), (754f, 820f) })
                Solid(k.Stone, W(bx, G(bx, by) + 0.37f, by), new Vector3(2.6f, 0.5f, 0.7f), 0f, J(Marble * 0.95f));
            ThebesLand.Tree("oak_tree", 645f, 868f, 9f);
            // plane trees round Athena (clear of the carts' way through the middle), a pen of goats and sheep for sale
            foreach (var (tx, ty) in new[] { (704f, 804f), (748f, 793f), (714f, 822f), (748f, 822f) }) ThebesLand.Tree("oak_tree", tx, ty, R(7.5f, 9f));
            Pen(686f, 792f); ThebesLand.Tree("oak_tree", 822f, 870f, 9.5f);
            // herms at the ways in
            foreach (var (hx, hy) in new[] { (646f, 794f), (646f, 824f), (818f, 792f), (818f, 822f), (716f, 756f), (750f, 756f), (690f, 870f), (788f, 870f) }) Herm(hx, hy);

            // where the people walk: the open cross (round Athena), the aisles between the rows
            AgoraWalks.Clear();
            AgoraWalks.Add(V2(648f, 811f, 740f, 811f, 740f, 798f, 822f, 798f));
            AgoraWalks.Add(V2(738f, 752f, 738f, 816f, 722f, 816f, 722f, 858f));
            AgoraWalks.Add(V2(650f, 772.5f, 714f, 772.5f, 738f, 772f, 777f, 769.5f));
            AgoraWalks.Add(V2(650f, 839.5f, 714f, 839.5f, 738f, 840f, 790f, 840f));
            AgoraWalks.Add(V2(800f, 816f, 800f, 840f, 756f, 840f, 756f, 858f));
            AgoraWalks.Add(V2(654f, 751f, 714f, 751f, 760f, 751f, 822f, 751f));
            AgoraWalks.Add(V2(648f, 798f, 714f, 798f, 714f, 772.5f, 652f, 772.5f));
            AgoraWalks.Add(V2(822f, 811f, 742f, 811f, 742f, 840f, 650f, 840f));
            AgoraWalks.Add(V2(806f, 820f, 806f, 850f, 760f, 850f, 722f, 850f));
            Mark("agora", X, Y + 8f);
        }

        static Vector2[] V2(params float[] a) { var r = new Vector2[a.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new Vector2(a[i * 2], a[i * 2 + 1]); return r; }

        static void Row(float X0, float Y, float yaw, Trade[] trades)
        {
            for (int i = 0; i < trades.Length; i++)
            {
                float X = X0 + i * 6.6f;
                Stall(X, Y, yaw, trades[i]);
                // now and then something set down between two stalls
                if (i + 1 < trades.Length && R(0f, 1f) < 0.45f)
                {
                    float gx = X + 3.3f, f = G(gx, Y) + 0.12f;
                    if (R(0f, 1f) < 0.5f) Amphora(W(gx, f, Y), R(0.9f, 1.1f), J(Clay));
                    else Sack(W(gx, f, Y), 0.8f);
                }
            }
        }


        /// <summary>A row of stalls down the plan (Y), at one X.</summary>
        static void RowN(float X, float Y0, float yaw, Trade[] trades)
        {
            for (int i = 0; i < trades.Length; i++) Stall(X, Y0 + i * 6.6f, yaw, trades[i]);
        }

        // ------------------------------------------------------------------ the agora's buildings
        /// <summary>The temple of Zeus Agoraios: columns all round on three steps, the cella with its door to the west.</summary>
        static void Temple(float X, float Y)
        {
            const float len = 17f, wid = 11f, tall = 5.6f, step = 0.3f;
            var sp = Span(X, Y, len * 0.5f + 1f, wid * 0.5f + 1f);
            float lo = sp.x - 0.6f, y0 = sp.y + 0.15f;
            for (int s = 0; s < 3; s++)
            {
                float grow = (2 - s) * 0.45f, top = y0 + (s + 1) * step;
                Solid(k.Stone, W(X, (lo + top) * 0.5f, Y), new Vector3(len + 2f * grow, top - lo, wid + 2f * grow), 0f, J(s == 2 ? Marble : WallStone * 1.05f, 0.02f));
            }
            float st = y0 + 3f * step;
            // the cella: walls, the door in the west wall
            const float cl = 11f, cw = 6.4f, t = 0.5f;
            Color wall = J(Marble * 0.97f, 0.02f);
            Solid(k.Stone, W(X + cl * 0.5f, st + tall * 0.5f, Y), new Vector3(t, tall, cw), 0f, wall);
            foreach (float s in new[] { -1f, 1f })
            {
                Solid(k.Stone, W(X, st + tall * 0.5f, Y + s * cw * 0.5f), new Vector3(cl, tall, t), 0f, wall);
                Solid(k.Stone, W(X - cl * 0.5f, st + tall * 0.5f, Y + s * (cw * 0.25f + 0.7f)), new Vector3(t, tall, cw * 0.5f - 1.4f), 0f, wall);
            }
            Box(k.Stone, W(X - cl * 0.5f, st + tall - 0.8f, Y), new Vector3(t, 1.6f, 2.8f), 0f, wall);
            Box(k.Dark, W(X - cl * 0.5f + 0.3f, st + (tall - 1.6f) * 0.5f, Y), new Vector3(0.08f, tall - 1.6f, 2.8f), 0f, Hole);
            Box(k.Wood, W(X - cl * 0.5f - 0.05f, st + (tall - 1.6f) * 0.5f, Y - 1.05f), new Vector3(0.12f, tall - 1.6f, 0.7f), 0f, J(Door)); // a leaf swung back
            // the columns round it
            for (int i = 0; i < 7; i++) foreach (float s in new[] { -1f, 1f })
                {
                    float cx = X - len * 0.5f + 0.8f + i * (len - 1.6f) / 6f, cy = Y + s * (wid * 0.5f - 0.8f);
                    Column(k.Stone, W(cx, st, cy), 0.36f, tall, J(Marble, 0.02f)); Col(W(cx, st + tall * 0.5f, cy), new Vector3(0.7f, tall, 0.7f));
                }
            for (int i = 1; i < 4; i++) foreach (float s in new[] { -1f, 1f })
                {
                    float cx = X + s * (len * 0.5f - 0.8f), cy = Y - wid * 0.5f + 0.8f + i * (wid - 1.6f) / 4f;
                    Column(k.Stone, W(cx, st, cy), 0.36f, tall, J(Marble, 0.02f)); Col(W(cx, st + tall * 0.5f, cy), new Vector3(0.7f, tall, 0.7f));
                }
            // the entablature, the pediments and the roof
            Box(k.Stone, W(X, st + tall + 0.4f, Y), new Vector3(len, 0.8f, wid), 0f, J(Marble));
            Box(k.Plaster, W(X, st + tall + 0.9f, Y), new Vector3(len + 0.1f, 0.2f, wid + 0.1f), 0f, new Color(0.55f, 0.24f, 0.2f)); // the painted frieze
            Gable(k.Roof, W(X, st + tall + 1f, Y), len, wid, wid * 0.22f, 0f, J(Tile), 0.35f);
            Mark("temple", X - len * 0.5f - 2f, Y, 0.1f, Vector3.left);
        }

        /// <summary>The bouleuterion: the council's hall, a porch of columns to the north, stone benches in tiers inside.</summary>
        static void Bouleuterion(float X, float Y)
        {
            const float w = 24f, d = 14f, tall = 6f, t = 0.6f;
            var sp = Span(X, Y, w * 0.5f, d * 0.5f + 3f);
            float lo = sp.x - 0.6f, f = sp.y + 0.3f;
            Color wall = J(Plasters[1], 0.03f);
            Solid(k.Stone, W(X, (lo + f) * 0.5f, Y - 1.2f), new Vector3(w + 0.6f, f - lo, d + 3f), 0f, J(WallStone));
            for (int s = 0; s < 2; s++) Solid(k.Stone, W(X, f - 0.15f - s * 0.15f, Y - d * 0.5f - 2.9f - s * 0.4f), new Vector3(w * 0.5f, 0.3f + (1 - s) * 0.0f, 0.4f), 0f, J(WallStone));
            // the walls; the door in the north wall
            Solid(k.Plaster, W(X, f + tall * 0.5f, Y + d * 0.5f), new Vector3(w, tall, t), 0f, wall);
            foreach (float s in new[] { -1f, 1f })
            {
                Solid(k.Plaster, W(X + s * w * 0.5f, f + tall * 0.5f, Y), new Vector3(t, tall, d), 0f, wall);
                Solid(k.Plaster, W(X + s * (w * 0.25f + 0.8f), f + tall * 0.5f, Y - d * 0.5f), new Vector3(w * 0.5f - 1.6f, tall, t), 0f, wall);
            }
            Box(k.Plaster, W(X, f + tall - 1f, Y - d * 0.5f), new Vector3(3.4f, 2f, t), 0f, wall);
            // the benches inside, in three tiers along the back and the sides
            for (int s = 0; s < 3; s++)
            {
                float h = 0.45f * (s + 1), inset = 1.2f + s * 0.9f;
                Solid(k.Stone, W(X, f + h * 0.5f, Y + d * 0.5f - inset), new Vector3(w - 2f * inset - 1f, h, 0.9f), 0f, J(WallStone * 1.08f));
                foreach (float q in new[] { -1f, 1f }) Solid(k.Stone, W(X + q * (w * 0.5f - inset), f + h * 0.5f, Y + 1f), new Vector3(0.9f, h, d - 2f * inset - 1f), 0f, J(WallStone * 1.08f));
            }
            Solid(k.Stone, W(X, f + 0.5f, Y - 2f), new Vector3(1.4f, 1f, 0.8f), 0f, J(Marble)); // the speaker's stone
            // the porch: four columns, its roof
            for (int i = 0; i < 4; i++) { float cx = X - 6f + i * 4f, cy = Y - d * 0.5f - 2.2f; Column(k.Stone, W(cx, f, cy), 0.32f, tall - 0.4f, J(Marble, 0.02f)); Col(W(cx, f + tall * 0.5f, cy), new Vector3(0.6f, tall, 0.6f)); }
            Box(k.Stone, W(X, f + tall - 0.1f, Y - d * 0.5f - 1.3f), new Vector3(14f, 0.5f, 2.8f), 0f, J(Marble));
            Box(k.Roof, W(X, f + tall + 0.25f, Y - d * 0.5f - 1.3f), new Vector3(14.4f, 0.2f, 3.2f), 0f, J(Tile));
            Box(k.Stone, W(X, f + tall + 0.3f, Y), new Vector3(w + 0.4f, 0.6f, d + 0.4f), 0f, J(WallStone));
            Gable(k.Roof, W(X, f + tall + 0.6f, Y), w, d, d * 0.24f, 0f, J(Tile));
            Mark("bouleuterion", X, Y - d * 0.5f - 4.5f, 0.1f, Vector3.forward);
        }

        /// <summary>Shops inside the north stoa: counters along its back wall with their goods.</summary>
        static void StoaShops(float X, float Y)
        {
            float f = Span(X, Y, 75f, 4.5f, 180f).y + 0.2f;
            for (int i = 0; i < 13; i++)
            {
                float sx = X - 66f + i * 11f, sy = Y - 1.6f;
                Solid(k.Wood, W(sx, f + 0.45f, sy), new Vector3(2.6f, 0.9f, 0.7f), 0f, J(Timber * 1.1f));
                Box(k.Wood, W(sx, f + 0.93f, sy), new Vector3(2.75f, 0.06f, 0.8f), 0f, J(Timber * 1.35f));
                switch (i % 4)
                {
                    case 0: for (int a = 0; a < 3; a++) Amphora(W(sx - 0.8f + a * 0.8f, f + 0.96f, sy), 0.5f, J(a % 2 == 0 ? Clay : ClayDark)); Pithos(W(sx + 2f, f, sy - 1.2f), 1.1f); break;
                    case 1: for (int a = 0; a < 3; a++) Basket(W(sx - 0.8f + a * 0.8f, f + 0.96f, sy), 0.3f, J(new Color(0.5f + a * 0.12f, 0.45f, 0.25f))); Sack(W(sx + 1.9f, f, sy - 1.1f), 0.85f); break;
                    case 2: for (int a = 0; a < 4; a++) Box(k.Cloth, W(sx - 0.9f + a * 0.6f, f + 1.08f, sy), new Vector3(0.25f, 0.25f, 0.7f), 0f, J(new Color(0.3f + a * 0.15f, 0.25f, 0.5f - a * 0.08f))); Crate(W(sx + 2f, f, sy - 1.1f), 0.8f); break;
                    default: for (int a = 0; a < 4; a++) Krater(W(sx - 0.9f + a * 0.6f, f + 0.96f, sy), 0.3f, J(a % 2 == 0 ? Black : Clay)); Amphora(W(sx + 2f, f, sy - 1.1f), 1f, J(Clay)); break;
                }
            }
        }
        /// <summary>The trade of a stall put by hand ("stall_greens"...).</summary>
        static Trade TradeOf(string kind)
        {
            switch (kind)
            {
                case "stall_potter": return Trade.Potter; case "stall_oil": return Trade.Oil; case "stall_fish": return Trade.Fish;
                case "stall_bread": return Trade.Bread; case "stall_cloth": return Trade.Cloth; case "stall_smith": return Trade.Smith;
                default: return Trade.Greens;
            }
        }

        // ------------------------------------------------------------------ a stall
        static void Stall(float X, float Y, float yaw, Trade t, string keeper = null)
        {
            float f = Span(X, Y, 2.3f, 1.5f, yaw).y + 0.12f;
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = W(X, 0f, Y);
            Vector3 L(float x, float y, float z) { var v = c + q * new Vector3(x, 0f, z); v.y = f + y; return v; }
            Color awn = t switch
            {
                Trade.Potter => new Color(0.74f, 0.38f, 0.2f), Trade.Oil => new Color(0.52f, 0.58f, 0.28f), Trade.Fish => new Color(0.28f, 0.44f, 0.62f),
                Trade.Greens => new Color(0.4f, 0.58f, 0.28f), Trade.Bread => new Color(0.84f, 0.68f, 0.38f), Trade.Cloth => new Color(0.6f, 0.22f, 0.44f),
                _ => new Color(0.36f, 0.34f, 0.33f),
            };
            Color cream = new Color(0.9f, 0.86f, 0.74f);
            // posts (front lower), the awning in stripes, the counter, the shelf behind
            foreach (float sx in new[] { -1.95f, 1.95f })
            {
                Solid(k.Wood, L(sx, 1.15f, 1.15f), new Vector3(0.13f, 2.3f, 0.13f), yaw, J(Timber));
                Solid(k.Wood, L(sx, 1.35f, -1.15f), new Vector3(0.13f, 2.7f, 0.13f), yaw, J(Timber));
            }
            Box(k.Wood, L(0f, 2.3f, 1.15f), new Vector3(4.1f, 0.1f, 0.1f), yaw, J(Timber));
            Box(k.Wood, L(0f, 2.7f, -1.15f), new Vector3(4.1f, 0.1f, 0.1f), yaw, J(Timber));
            var tilt = q * Quaternion.Euler(9.5f, 0f, 0f);
            for (int s = 0; s < 5; s++)
                BoxP(k.Cloth, L(-1.84f + s * 0.92f, 2.56f, 0.05f), new Vector3(0.93f, 0.05f, 3.1f), tilt, s % 2 == 0 ? J(awn, 0.04f) : J(cream, 0.03f));
            // the valance: a fringe hanging at the front
            for (int s = 0; s < 5; s++) Box(k.Cloth, L(-1.84f + s * 0.92f, 2.12f, 1.62f), new Vector3(0.9f, 0.3f, 0.03f), yaw, s % 2 == 0 ? J(awn * 0.9f) : J(cream * 0.95f));
            Solid(k.Wood, L(0f, 0.45f, 0.72f), new Vector3(3.7f, 0.9f, 0.75f), yaw, J(Timber * 1.12f));
            Box(k.Wood, L(0f, 0.93f, 0.72f), new Vector3(3.85f, 0.06f, 0.88f), yaw, J(Timber * 1.35f));
            Solid(k.Wood, L(0f, 0.65f, -0.85f), new Vector3(3.6f, 1.3f, 0.45f), yaw, J(Timber * 0.95f));
            float top = 0.96f;
            switch (t)
            {
                case Trade.Potter:
                    for (int i = 0; i < 5; i++) { if (i % 2 == 0) Krater(L(-1.5f + i * 0.75f, top, 0.72f), 0.32f, J(i % 4 == 0 ? Black : Clay)); else Cup(L(-1.5f + i * 0.75f, top, 0.72f), J(Black)); }
                    for (int i = 0; i < 4; i++) Amphora(L(-1.4f + i * 0.9f, 1.3f, -0.85f), 0.62f, J(i % 2 == 0 ? Clay : ClayDark));
                    for (int i = 0; i < 3; i++) Amphora(L(-2.6f + i * 0.0f, 0f, -0.6f + i * 0.6f), 1.05f, J(Clay));
                    Pithos(L(2.55f, 0f, -0.4f), 1.2f);
                    break;
                case Trade.Oil:
                    for (int i = 0; i < 4; i++) Amphora(L(-1.35f + i * 0.9f, top, 0.72f), 0.5f, J(i % 2 == 0 ? ClayDark : Clay));
                    Pithos(L(-1.1f, 0f, -0.2f), 1.35f); Pithos(L(0.2f, 0f, -0.25f), 1.25f); Pithos(L(1.4f, 0f, -0.2f), 1.4f);
                    for (int i = 0; i < 3; i++) Amphora(L(2.55f, 0f, -0.7f + i * 0.6f), 1.05f, J(Clay));
                    break;
                case Trade.Fish:
                    Box(k.Wood, L(0f, top + 0.04f, 0.72f), new Vector3(3.2f, 0.08f, 0.66f), yaw, J(Timber * 0.8f));
                    for (int i = 0; i < 12; i++)
                    {
                        float fx = -1.4f + (i % 6) * 0.55f, fz = 0.55f + (i / 6) * 0.32f;
                        BoxP(k.Iron, L(fx, top + 0.11f, fz), new Vector3(0.42f, 0.07f, 0.12f), q * Quaternion.Euler(0f, R(-14f, 14f), 0f), J(new Color(0.62f, 0.66f, 0.7f), 0.08f));
                    }
                    for (int i = 0; i < 2; i++) Basket(L(-2.55f, 0f, -0.4f + i * 0.8f), 0.42f, J(new Color(0.55f, 0.6f, 0.66f)));
                    Sack(L(2.5f, 0f, -0.3f), 0.8f);
                    break;
                case Trade.Greens:
                    Color[] crop = { new Color(0.45f, 0.62f, 0.25f), new Color(0.74f, 0.24f, 0.16f), new Color(0.88f, 0.55f, 0.15f), new Color(0.48f, 0.3f, 0.45f), new Color(0.7f, 0.66f, 0.3f) };
                    for (int i = 0; i < 4; i++) Basket(L(-1.35f + i * 0.9f, top, 0.72f), 0.34f, J(crop[(i + (int)X) % crop.Length]));
                    for (int i = 0; i < 3; i++) Basket(L(2.55f, 0f, -0.7f + i * 0.65f), 0.44f, J(crop[(i + 2) % crop.Length]));
                    Sack(L(-2.5f, 0f, -0.4f), 0.85f); Sack(L(-2.55f, 0f, 0.45f), 0.75f);
                    break;
                case Trade.Bread:
                    for (int i = 0; i < 9; i++) Loaf(L(-1.5f + (i % 5) * 0.75f, top, 0.6f + (i / 5) * 0.3f), J(new Color(0.72f, 0.5f, 0.26f), 0.08f));
                    for (int i = 0; i < 6; i++) Loaf(L(-1.3f + i * 0.52f, 1.3f, -0.85f), J(new Color(0.66f, 0.44f, 0.22f), 0.08f));
                    Oven(L(2.7f, 0f, -0.3f));
                    Sack(L(-2.5f, 0f, -0.4f), 0.85f);
                    break;
                case Trade.Cloth:
                    Color[] dye = { new Color(0.62f, 0.16f, 0.16f), new Color(0.24f, 0.32f, 0.6f), new Color(0.86f, 0.8f, 0.62f), new Color(0.5f, 0.2f, 0.45f), new Color(0.32f, 0.5f, 0.3f), new Color(0.82f, 0.62f, 0.2f) };
                    for (int i = 0; i < 6; i++) Box(k.Cloth, L(-1.5f + i * 0.6f, top + 0.13f, 0.72f), new Vector3(0.26f, 0.26f, 0.8f), yaw, J(dye[(i + (int)Y) % dye.Length]));
                    for (int i = 0; i < 4; i++) Box(k.Cloth, L(-1.4f + i * 0.93f, 1.6f, -1.12f), new Vector3(0.85f, 1.9f, 0.03f), yaw, J(dye[(i + 2) % dye.Length]));
                    for (int i = 0; i < 3; i++) Box(k.Cloth, L(-1.5f + i * 1.5f, 1.65f, 1.17f), new Vector3(0.55f, 1.1f, 0.02f), yaw, J(dye[(i + 4) % dye.Length]));
                    Crate(L(2.55f, 0f, -0.3f), 0.8f);
                    break;
                case Trade.Smith:
                    for (int i = 0; i < 5; i++) Box(k.Iron, L(-1.4f + i * 0.7f, top + 0.03f, 0.72f), new Vector3(0.09f, 0.04f, 0.7f), yaw, J(new Color(0.55f, 0.55f, 0.58f)));
                    for (int i = 0; i < 3; i++) Box(k.Iron, L(-1.2f + i * 1.2f, 1.4f, -0.85f), new Vector3(0.5f, 0.2f, 0.28f), yaw, J(Bronze));
                    // the anvil on its block, beside the stall
                    Solid(k.Wood, L(2.6f, 0.3f, 0f), new Vector3(0.6f, 0.6f, 0.6f), yaw, J(Timber * 0.8f));
                    Box(k.Iron, L(2.6f, 0.72f, 0f), new Vector3(0.32f, 0.24f, 0.7f), yaw, J(Iron * 1.6f));
                    Model("weapon_rack", c.x + (q * new Vector3(-2.7f, 0f, 0f)).x + 800f, 700f - (c.z + (q * new Vector3(-2.7f, 0f, 0f)).z), 1.7f, yaw + 90f, null, f);
                    break;
            }
            // the stall keeper's place, behind the counter
            var kp = L(0f, 0f, -0.1f);
            if (keeper != null) { Mark(keeper, ThebesGen.PX(kp.x), ThebesGen.PY(kp.z), 0.1f, q * Vector3.forward); return; }
            Mark("astall" + AgoraStalls, ThebesGen.PX(kp.x), ThebesGen.PY(kp.z), 0.1f, q * Vector3.forward);
            AgoraStalls++;
        }

        // ------------------------------------------------------------------ the goods
        static void Lathe(MeshBuilder b, Vector3 foot, float h, float[] rz, Color c, int seg = 9)
        {
            var rings = new List<MeshBuilder.Ring>();
            for (int i = 0; i + 1 < rz.Length; i += 2)
            {
                float r0 = rz[i] * h, y0 = rz[i + 1] * h;
                // the normal leans out where the side swells, up at the top
                float nr = 1f, ny = 0f;
                if (i + 3 < rz.Length) { float dr = rz[i + 2] - rz[i], dy = rz[i + 3] - rz[i + 1]; nr = dy; ny = -dr; }
                if (r0 < 0.001f) { nr = 0f; ny = 1f; }
                rings.Add(new MeshBuilder.Ring(r0, y0, nr, ny));
            }
            b.AddLathe(rings, seg, foot, c);
        }

        /// <summary>An amphora (wine, oil): a slim body, a neck, two handles.</summary>
        static void Amphora(Vector3 foot, float h, Color c)
        {
            Lathe(k.Plaster, foot, h, new[] { 0f, 0f, 0.05f, 0f, 0.07f, 0.06f, 0.16f, 0.26f, 0.2f, 0.5f, 0.17f, 0.7f, 0.08f, 0.8f, 0.06f, 0.93f, 0.085f, 0.97f, 0.07f, 1f, 0f, 1f }, c);
            foreach (float s in new[] { -1f, 1f }) Box(k.Plaster, foot + new Vector3(s * 0.11f * h, 0.86f * h, 0f), new Vector3(0.035f * h, 0.16f * h, 0.035f * h), 0f, c * 0.9f);
        }

        /// <summary>A pithos: the big storage jar, stood in the ground; one bumps into it.</summary>
        static void Pithos(Vector3 foot, float h)
        {
            Lathe(k.Plaster, foot, h, new[] { 0f, 0f, 0.16f, 0f, 0.3f, 0.18f, 0.4f, 0.5f, 0.34f, 0.82f, 0.25f, 0.94f, 0.29f, 0.98f, 0.27f, 1f, 0f, 1f }, J(ClayDark), 10);
            for (int i = 0; i < 3; i++) Lathe(k.Plaster, foot + Vector3.up * (0.3f + i * 0.2f) * h, h, new[] { 0.385f + (i == 1 ? 0.02f : 0f), 0f, 0.4f + (i == 1 ? 0.02f : 0f), 0.025f, 0f, 0.025f }, J(Clay * 0.85f), 10);
            PS2Spawn.BoxCollider(cols, foot + Vector3.up * h * 0.5f, new Vector3(0.75f * h, h, 0.75f * h), Quaternion.identity);
        }

        static void Krater(Vector3 foot, float h, Color c)
            => Lathe(k.Plaster, foot, h, new[] { 0f, 0f, 0.3f, 0f, 0.28f, 0.12f, 0.18f, 0.22f, 0.42f, 0.6f, 0.52f, 1f, 0.46f, 1f, 0f, 0.9f }, c);

        static void Cup(Vector3 foot, Color c)
            => Lathe(k.Plaster, foot, 0.16f, new[] { 0f, 0f, 0.4f, 0f, 0.3f, 0.3f, 1.1f, 0.85f, 1.2f, 1f, 0f, 0.9f }, c);

        static void Loaf(Vector3 foot, Color c)
            => Lathe(k.Plaster, foot, 0.12f, new[] { 0f, 0f, 1.1f, 0f, 1.15f, 0.25f, 0.85f, 0.75f, 0.4f, 0.97f, 0f, 1f }, c, 8);

        /// <summary>A wicker basket heaped with what it holds.</summary>
        static void Basket(Vector3 foot, float h, Color heap)
        {
            Lathe(k.Wood, foot, h, new[] { 0f, 0f, 0.62f, 0f, 0.78f, 0.75f, 0.82f, 0.8f, 0f, 0.8f }, J(Wicker), 9);
            Lathe(k.Cloth, foot + Vector3.up * 0.78f * h, h, new[] { 0.8f, 0f, 0.62f, 0.2f, 0.32f, 0.34f, 0f, 0.38f }, heap, 9);
        }

        static void Sack(Vector3 foot, float h)
            => Lathe(k.Cloth, foot, h, new[] { 0f, 0f, 0.28f, 0f, 0.36f, 0.22f, 0.33f, 0.52f, 0.18f, 0.7f, 0.08f, 0.78f, 0.12f, 0.86f, 0f, 0.88f }, J(Burlap, 0.08f), 8);

        static void Crate(Vector3 foot, float s, float yaw = 0f)
        {
            Solid(k.Wood, foot + Vector3.up * s * 0.5f, new Vector3(s, s, s), yaw, J(Timber * 1.25f));
            var q = Quaternion.Euler(0f, yaw, 0f);
            foreach (float a in new[] { -1f, 1f })
            {
                Box(k.Wood, foot + q * new Vector3(0f, s * 0.5f, a * (s * 0.5f + 0.01f)), new Vector3(s * 1.02f, s * 0.12f, 0.03f), yaw, J(Timber * 0.8f));
                Box(k.Wood, foot + q * new Vector3(a * (s * 0.5f + 0.01f), s * 0.5f, 0f), new Vector3(0.03f, s * 0.12f, s * 1.02f), yaw, J(Timber * 0.8f));
            }
        }

        /// <summary>A beehive oven of clay, its mouth dark.</summary>
        static void Oven(Vector3 foot)
        {
            Lathe(k.Plaster, foot, 1.3f, new[] { 0f, 0f, 0.62f, 0f, 0.62f, 0.2f, 0.56f, 0.5f, 0.38f, 0.8f, 0.12f, 0.98f, 0f, 1f }, J(new Color(0.66f, 0.48f, 0.34f)), 10);
            Box(k.Dark, foot + new Vector3(0f, 0.35f, 0f), new Vector3(0.45f, 0.45f, 1.65f), 0f, Hole);
            PS2Spawn.BoxCollider(cols, foot + Vector3.up * 0.6f, new Vector3(1.5f, 1.1f, 1.5f), Quaternion.identity);
        }

        /// <summary>A heap of goods: crates, sacks, amphorae laid by.</summary>
        static void Heap(float X, float Y)
        {
            float f = G(X, Y) + 0.12f;
            Crate(W(X - 0.7f, f, Y - 0.5f), 0.9f, R(-10f, 10f));
            Crate(W(X - 0.7f, f + 0.9f, Y - 0.5f), 0.7f, R(-20f, 20f));
            Crate(W(X + 0.5f, f, Y - 0.7f), 0.8f, R(-10f, 10f));
            Sack(W(X + 0.6f, f, Y + 0.5f), 0.85f); Sack(W(X - 0.2f, f, Y + 0.8f), 0.75f);
            Amphora(W(X + 1.3f, f, Y + 0.2f), 1f, J(Clay)); Amphora(W(X + 1.4f, f, Y + 0.9f), 0.95f, J(ClayDark));
            Pithos(W(X - 1.6f, f, Y + 0.6f), 1.2f);
        }

        // ------------------------------------------------------------------ the agora's monuments
        static void Pedestal(float X, float Y, float side, float tall)
        {
            float y = G(X, Y) + 0.12f;
            Solid(k.Stone, W(X, y + 0.15f, Y), new Vector3(side + 1f, 0.3f, side + 1f), 0f, J(WallStone));
            Solid(k.Stone, W(X, y + 0.3f + (tall - 0.45f) * 0.5f, Y), new Vector3(side, tall - 0.45f, side), 0f, J(Marble));
            Box(k.Stone, W(X, y + tall - 0.07f, Y), new Vector3(side + 0.4f, 0.3f, side + 0.4f), 0f, J(Marble));
        }

        /// <summary>The bema: a stone platform with its steps at the back, where one stands to speak to the people.</summary>
        static void Bema(float X, float Y, float yaw)
        {
            float f = Span(X, Y, 3.5f, 3f, yaw).y + 0.12f;
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = W(X, 0f, Y);
            Vector3 L(float x, float y, float z) { var v = c + q * new Vector3(x, 0f, z); v.y = f + y; return v; }
            Solid(k.Stone, L(0f, 0.7f, 0.4f), new Vector3(6f, 1.4f, 3.6f), yaw, J(WallStone * 1.05f));
            Box(k.Stone, L(0f, 1.45f, 0.4f), new Vector3(6.3f, 0.12f, 3.9f), yaw, J(Marble));
            for (int s = 0; s < 4; s++) Solid(k.Stone, L(0f, 0.175f + s * 0.35f * 0.5f, -1.6f - (3 - s) * 0.4f), new Vector3(2.4f, 0.35f * (s + 1), 0.4f), yaw, J(WallStone));
            // a low parapet at the front, a herm at each corner
            Solid(k.Stone, L(0f, 1.8f, 2.1f), new Vector3(5.6f, 0.6f, 0.25f), yaw, J(Marble * 0.97f));
            Mark("bema", ThebesGen.PX(L(0f, 0f, 0.4f).x), ThebesGen.PY(L(0f, 0f, 0.4f).z), 1.6f, q * Vector3.forward);
        }

        /// <summary>An altar: a stone block with its horns, a step before it, the hearth on top blackened.</summary>
        static void Altar(float X, float Y, float yaw)
        {
            float f = Span(X, Y, 2f, 1.5f, yaw).y + 0.12f;
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = W(X, 0f, Y);
            Vector3 L(float x, float y, float z) { var v = c + q * new Vector3(x, 0f, z); v.y = f + y; return v; }
            Solid(k.Stone, L(0f, 0.1f, 0.4f), new Vector3(3.6f, 0.2f, 2.6f), yaw, J(WallStone));
            Solid(k.Stone, L(0f, 0.7f, 0f), new Vector3(2.6f, 1f, 1.3f), yaw, J(Marble));
            Box(k.Stone, L(0f, 1.25f, 0f), new Vector3(2.8f, 0.12f, 1.45f), yaw, J(Marble));
            foreach (float a in new[] { -1f, 1f }) foreach (float b in new[] { -1f, 1f }) Box(k.Stone, L(a * 1.25f, 1.42f, b * 0.6f), new Vector3(0.22f, 0.22f, 0.22f), yaw, J(Marble));
            Box(k.Dark, L(0f, 1.33f, 0f), new Vector3(1.6f, 0.05f, 0.8f), yaw, new Color(0.18f, 0.15f, 0.12f));
        }


        /// <summary>A pen of goats and sheep for sale: a wooden fence, a trough, the beasts.</summary>
        static void Pen(float X, float Y)
        {
            float f = G(X, Y) + 0.12f;
            const float hw = 4f, hd = 3f;
            foreach (float s in new[] { -1f, 1f })
            {
                Solid(k.Wood, W(X, f + 0.55f, Y + s * hd), new Vector3(hw * 2f, 0.12f, 0.1f), 0f, J(Timber));
                Box(k.Wood, W(X, f + 0.95f, Y + s * hd), new Vector3(hw * 2f, 0.1f, 0.1f), 0f, J(Timber));
                Solid(k.Wood, W(X + s * hw, f + 0.55f, Y), new Vector3(0.1f, 0.12f, hd * 2f), 0f, J(Timber));
                Box(k.Wood, W(X + s * hw, f + 0.95f, Y), new Vector3(0.1f, 0.1f, hd * 2f), 0f, J(Timber));
                for (int i = -2; i <= 2; i++) Solid(k.Wood, W(X + i * hw * 0.5f, f + 0.6f, Y + s * hd), new Vector3(0.14f, 1.2f, 0.14f), 0f, J(Timber * 0.9f));
                Solid(k.Wood, W(X + s * hw, f + 0.6f, Y), new Vector3(0.14f, 1.2f, 0.14f), 0f, J(Timber * 0.9f));
            }
            Box(k.Wood, W(X + 2.6f, f + 0.25f, Y - 2.2f), new Vector3(2f, 0.5f, 0.6f), 0f, J(Timber * 1.1f));
            Box(k.Dark, W(X + 2.6f, f + 0.48f, Y - 2.2f), new Vector3(1.8f, 0.04f, 0.4f), 0f, new Color(0.35f, 0.45f, 0.25f));
            Model("goat", X - 2.2f, Y - 1f, 0.8f, R(0f, 360f)); Model("goat", X - 0.6f, Y + 1.3f, 0.75f, R(0f, 360f)); Model("goat", X + 2.2f, Y - 1.2f, 0.8f, R(0f, 360f));
            Model("sheep", X + 1f, Y + 1.4f, 0.9f, R(0f, 360f)); Model("sheep", X - 2.4f, Y + 1.5f, 0.85f, R(0f, 360f));
        }
        /// <summary>A herm: a square pillar with a bearded head, at a way in.</summary>
        static void Herm(float X, float Y)
        {
            float f = G(X, Y) + 0.12f;
            Solid(k.Stone, W(X, f + 0.1f, Y), new Vector3(0.7f, 0.2f, 0.7f), 0f, J(WallStone));
            Solid(k.Stone, W(X, f + 0.85f, Y), new Vector3(0.36f, 1.3f, 0.36f), 0f, J(Marble));
            foreach (float s in new[] { -1f, 1f }) Box(k.Stone, W(X + s * 0.24f, f + 1.38f, Y), new Vector3(0.12f, 0.14f, 0.18f), 0f, J(Marble));
            Lathe(k.Stone, W(X, f + 1.5f, Y), 0.42f, new[] { 0f, 0f, 0.2f, 0f, 0.36f, 0.25f, 0.4f, 0.55f, 0.32f, 0.85f, 0f, 1f }, J(Marble), 8);
        }

        /// <summary>The fountain house: a roof on columns over a stone basin, the water from three bronze spouts in the back wall.</summary>
        static void Krene(float X, float Y, float yaw)
        {
            float f = Span(X, Y, 5f, 3.5f, yaw).y + 0.12f;
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = W(X, 0f, Y);
            Vector3 L(float x, float y, float z) { var v = c + q * new Vector3(x, 0f, z); v.y = f + y; return v; }
            const float w = 9f, d = 5.5f, tall = 3.6f;
            Solid(k.Stone, L(0f, 0.15f, 0f), new Vector3(w + 0.8f, 0.3f, d + 0.8f), yaw, J(WallStone));
            Solid(k.Plaster, L(0f, 0.3f + tall * 0.5f, -d * 0.5f + 0.3f), new Vector3(w, tall, 0.6f), yaw, J(Plasters[0]));
            foreach (float s in new[] { -1f, 1f }) Solid(k.Plaster, L(s * (w * 0.5f - 0.3f), 0.3f + tall * 0.5f, -d * 0.25f), new Vector3(0.6f, tall, d * 0.5f), yaw, J(Plasters[0]));
            for (int i = 0; i < 4; i++) Column(k.Stone, L(-w * 0.5f + 0.6f + i * (w - 1.2f) / 3f, 0.3f, d * 0.5f - 0.4f), 0.26f, tall, J(Marble, 0.03f));
            Box(k.Stone, L(0f, 0.3f + tall + 0.3f, 0f), new Vector3(w + 0.4f, 0.6f, d + 0.4f), yaw, J(Marble));
            Gable(k.Roof, L(0f, 0.3f + tall + 0.6f, 0f), w, d, d * 0.25f, yaw, J(Tile));
            // the basin, its water, the spouts
            Solid(k.Stone, L(0f, 0.75f, -0.6f), new Vector3(w - 1.4f, 0.9f, 0.25f), yaw, J(Marble));
            Solid(k.Stone, L(0f, 0.75f, 1.05f), new Vector3(w - 1.4f, 0.9f, 0.25f), yaw, J(Marble));
            foreach (float s in new[] { -1f, 1f }) Solid(k.Stone, L(s * (w * 0.5f - 0.82f), 0.75f, 0.22f), new Vector3(0.25f, 0.9f, 1.9f), yaw, J(Marble));
            var bw = new MeshBuilder(); bw.AddBox(L(0f, 1.1f, 0.22f), new Vector3(w - 1.8f, 0.04f, 1.5f), q, new Color(0.3f, 0f, 0f, 1f));
            PS2Spawn.Mesh(Root, "Krene_water", bw.Build("teb_krene"), Vector3.zero, ThebesLand.WaterMat());
            for (int i = -1; i <= 1; i++)
            {
                Box(k.Iron, L(i * 2.2f, 2f, -d * 0.5f + 0.75f), new Vector3(0.3f, 0.3f, 0.4f), yaw, J(Bronze));
                Box(k.Cloth, L(i * 2.2f, 1.5f, -d * 0.5f + 0.95f), new Vector3(0.07f, 0.85f, 0.07f), yaw, new Color(0.62f, 0.75f, 0.85f)); // the falling water
            }
            for (int i = 0; i < 3; i++) Amphora(L(-w * 0.5f - 0.9f, 0f, -1f + i * 0.7f), 0.95f, J(Clay)); // the water jars left by
            Mark("krene", ThebesGen.PX(L(0f, 0f, 2.6f).x), ThebesGen.PY(L(0f, 0f, 2.6f).z), 0.1f, q * Vector3.back);
        }
    }
}
