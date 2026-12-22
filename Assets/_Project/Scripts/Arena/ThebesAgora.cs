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
            float X = lot.C.x, Y = lot.C.y;
            AgoraStalls = 0;

            // the two stoas, each cut in two where a street comes in (the north one from the main street, the west one from
            // the west road): the ways in through them, a torch on each side of the gap
            Stoa(691.5f, 741f, 180f, 73f, 9f); Stoa(771.5f, 741f, 180f, 67f, 9f);
            Stoa(638f, 789f, 90f, 38f, 9f); Stoa(638f, 839f, 90f, 42f, 9f);
            {
                float yn = Span(691.5f, 741f, 36.5f, 4.5f, 180f).y + 0.2f, yn2 = Span(771.5f, 741f, 33.5f, 4.5f, 180f).y + 0.2f;
                WallTorch(k, W(728.32f, yn + 2.6f, 741f), 90f); WallTorch(k, W(737.68f, yn2 + 2.6f, 741f), 270f);
                float yw = Span(638f, 789f, 19f, 4.5f, 90f).y + 0.2f, yw2 = Span(638f, 839f, 21f, 4.5f, 90f).y + 0.2f;
                WallTorch(k, W(638f, yw + 2.6f, 808.32f), 180f); WallTorch(k, W(638f, yw2 + 2.6f, 817.68f), 0f);
            }
            // B: the north gallery, D: the west one (shops, tables of goods, the stores, a corner to sit)
            Gallery(691.5f, 741f, 180f, 73f, 9f, 0);
            Gallery(771.5f, 741f, 180f, 67f, 9f, 5);
            Gallery(638f, 789f, 90f, 38f, 9f, 2);
            Gallery(638f, 839f, 90f, 42f, 9f, 7);

            // A: the square in the middle: the fountain on its round floor, benches round it, lamps, plane trees in planters
            Plaza(X, Y + 1f);
            // Athena, moved off the carts' cross to look at the square
            Pedestal(760f, 786f, 3.2f, 2.2f, Mathf.Round(ALook(760f, 786f, X, Y) / 90f) * 90f);
            Model("statue_athena", 760f, 786f, 4.2f, ALook(760f, 786f, X, Y), null, G(760f, 786f) + 2.45f);

            // C: the market in the west, in groups that differ (stalls big and small, the awnings, barrels, a cart, the pen)
            // row A (facing south) and row B (facing north) across their aisle; row C beyond the walk
            Stall(656f, 757.5f, 180f, Trade.Potter); Stall(662.6f, 757.5f, 180f, Trade.Potter);
            Toldo(676f, 757.6f, 180f, Trade.Potter);
            Stall(690f, 757.5f, 180f, Trade.Oil); Stall(696.6f, 757.5f, 180f, Trade.Oil);
            SmallStall(706f, 757.8f, 180f, Trade.Greens); SmallStall(711.5f, 757.8f, 180f, Trade.Bread);
            Stall(658f, 766f, 0f, Trade.Cloth); Stall(664.6f, 766f, 0f, Trade.Smith);
            Barrels(671.4f, 766.2f, 4);
            Stall(677.6f, 766f, 0f, Trade.Cloth);
            Toldo(690.5f, 765.6f, 0f, Trade.Smith);
            SmallStall(703f, 765.8f, 0f, Trade.Potter);
            Heap(711f, 766f);
            SmallStall(655.5f, 777.7f, 180f, Trade.Bread); SmallStall(661f, 777.7f, 180f, Trade.Greens);
            Stall(668f, 777.5f, 180f, Trade.Bread);
            Model("supply_cart", 678.5f, 779f, 2.2f, 75f);
            Toldo(692f, 777.6f, 180f, Trade.Greens);
            Stall(704f, 777.5f, 180f, Trade.Fish); Stall(710.6f, 777.5f, 180f, Trade.Greens);
            Pen(686f, 795f);
            Heap(700f, 793f); Barrels(668f, 793f, 3);
            AProp("well_roof", 709f, 795f, 30f);
            // the south-west: row D, the island of awnings (bread, cloth), row E before the council's house
            Stall(655f, 828f, 180f, Trade.Fish); Stall(661.6f, 828f, 180f, Trade.Greens); Stall(668.2f, 828f, 180f, Trade.Fish);
            Barrels(674.2f, 827.6f, 3);
            SmallStall(679.5f, 828.2f, 180f, Trade.Greens); SmallStall(685f, 828.2f, 180f, Trade.Oil);
            Toldo(661f, 840f, 180f, Trade.Bread); Oven(W(666.4f, G(666.4f, 838.4f) + 0.12f, 838.4f));
            Toldo(677f, 840f, 0f, Trade.Cloth);
            SmallStall(656f, 847.8f, 0f, Trade.Potter); Stall(662.6f, 847.5f, 0f, Trade.Oil);
            Heap(670f, 848f);
            Stall(677f, 847.5f, 0f, Trade.Smith); SmallStall(684f, 847.8f, 0f, Trade.Fish);
            // the east, between the square, the fountain house and the tavern
            Stall(754f, 829f, 180f, Trade.Cloth); Stall(760.6f, 829f, 180f, Trade.Potter);
            Toldo(772f, 829.1f, 180f, Trade.Oil);
            SmallStall(782f, 829.2f, 180f, Trade.Greens); SmallStall(787.5f, 829.2f, 180f, Trade.Bread);
            Stall(754f, 846f, 0f, Trade.Bread); Barrels(760.4f, 846.4f, 4);
            Stall(766.5f, 846f, 0f, Trade.Fish);
            SmallStall(776f, 846.3f, 0f, Trade.Cloth); Heap(786f, 846.5f);
            // lamps at the rows' ends
            foreach (var (lx, ly) in new[] { (650.5f, 762f), (718.5f, 762f), (650.5f, 781.5f), (718.5f, 781.5f), (650.5f, 836.5f), (688.5f, 836.5f), (749.5f, 833f), (794f, 841.5f) })
                AProp("lamp_post", lx, ly, 0f);

            // E: the city's corner in the north-east: the bema with seats before it, the open altar in its precinct (where
            // the temple was), the stelae of the city's decrees, columns with offerings, Apollo Ismenios, the hoplite
            Bema(764f, 762f, 180f);
            foreach (float by in new[] { 769f, 772.6f }) foreach (float bx in new[] { 760.5f, 767.5f })
                    Solid(k.Stone, W(bx, G(bx, by) + 0.37f, by), new Vector3(2.6f, 0.5f, 0.7f), 0f, J(Marble * 0.95f));
            Votive(756.2f, 762f, 0); Votive(771.8f, 762f, 1);
            AProp("torch_ground", 756.2f, 757.6f, 0f); AProp("torch_ground", 771.8f, 757.6f, 0f);
            Sanctuary(792f, 774f);
            for (int i = 0; i < 6; i++) Stele(778f + i * 4f, 755f, 180f, 1.7f + (i % 3) * 0.25f);
            GuardPost(817f, 741f);
            Pedestal(814f, 762f, 2.4f, 1.8f, 270f); Model("statue_apollo", 814f, 762f, 3.6f, 270f, null, G(814f, 762f) + 1.95f);
            Pedestal(814f, 788f, 2.4f, 1.8f, 270f); Model("hoplite_statue", 814f, 788f, 3.4f, 270f, null, G(814f, 788f) + 1.95f);

            // the temple the city is building, south of the square (half done)
            TempleWorks(730f, 840f);
            // the south: a stoa, the fountain house at its end; the council's house in the south-west
            Stoa(738f, 869f, 0f, 46f, 8f);
            Krene(771f, 858f, 0f);
            Bouleuterion(668f, 865f);
            ThebesLand.Tree("oak_tree", 645f, 868f, 9f); ThebesLand.Tree("oak_tree", 822f, 870f, 9.5f);

            // F: the ways in: a herm each side, a strip of darker flags from the street, nothing big within reach
            AgoraWay(733f, 731f, 733f, 756f, 9f);      // the main street, through the north stoa
            AgoraWay(626f, 813f, 650f, 813f, 9f);      // the west road, through the west stoa
            AgoraWay(626f, 752.5f, 648f, 752.5f, 8f);  // from the armourer's
            AgoraWay(699f, 879f, 699f, 858f, 8f);      // the way down to the Cadmea
            AgoraWay(805.5f, 879f, 805.5f, 856f, 8f);  // to the Electra gate
            AgoraWay(834f, 808f, 818f, 808f, 10f);     // from the market

            // where the people walk: before the north stoa, round the square, the aisles between the rows
            AgoraWalks.Clear();
            AgoraWalks.Add(V2(648f, 749.5f, 822f, 749.5f));
            AgoraWalks.Add(V2(733f, 750.5f, 730f, 795f, 741f, 806f, 730f, 817f, 719f, 806f, 730f, 795f));
            AgoraWalks.Add(V2(647f, 813f, 719f, 806f));
            AgoraWalks.Add(V2(741f, 806f, 826f, 808f));
            AgoraWalks.Add(V2(730f, 817f, 718f, 826f, 718f, 852f, 692f, 852f));
            AgoraWalks.Add(V2(718f, 852f, 796f, 852f, 804f, 846f, 804f, 812f));
            AgoraWalks.Add(V2(646.5f, 752f, 646.5f, 858f));
            AgoraWalks.Add(V2(650f, 772f, 722f, 772f));
            AgoraWalks.Add(V2(650f, 833f, 690f, 833f));
            AgoraWalks.Add(V2(748f, 837.5f, 795f, 837.5f));
            AgoraWalks.Add(V2(742f, 766.3f, 781f, 766.3f, 781f, 784f, 806f, 784f));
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
            // chapter II: the city's seal in a chest on the speaker's stone; two sentries at the porch, by the door
            Marks["seal_box"] = W(X, f + 1f, Y - 2f);
            {
                Vector3 door = W(X, f + 0.1f, Y - d * 0.5f), out_ = W(X, f + 0.1f, Y - d * 0.5f - 2f);
                Vector3 face = out_ - door; face.y = 0f; face.Normalize();
                Marks["seal_post0"] = W(X - 2.2f, f + 0.1f, Y - d * 0.5f - 1.1f); Faces["seal_post0"] = face;
                Marks["seal_post1"] = W(X + 2.2f, f + 0.1f, Y - d * 0.5f - 1.1f); Faces["seal_post1"] = face;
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

        static Color AwnColor(Trade t) => t switch
            {
                Trade.Potter => new Color(0.74f, 0.38f, 0.2f), Trade.Oil => new Color(0.52f, 0.58f, 0.28f), Trade.Fish => new Color(0.28f, 0.44f, 0.62f),
                Trade.Greens => new Color(0.4f, 0.58f, 0.28f), Trade.Bread => new Color(0.84f, 0.68f, 0.38f), Trade.Cloth => new Color(0.6f, 0.22f, 0.44f),
                _ => new Color(0.36f, 0.34f, 0.33f),
            };

        /// <summary>A stall's posts (the front ones lower) and its awning in stripes with the fringe hanging at the front.</summary>
        static void StallAwning(System.Func<float, float, float, Vector3> L, float yaw, Quaternion q, Color awn, Color cream)
        {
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
        }

        // ------------------------------------------------------------------ a stall
        static void Stall(float X, float Y, float yaw, Trade t, string keeper = null, bool awning = true, float? floor = null)
        {
            float f = floor ?? Span(X, Y, 2.3f, 1.5f, yaw).y + 0.12f;
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = W(X, 0f, Y);
            Vector3 L(float x, float y, float z) { var v = c + q * new Vector3(x, 0f, z); v.y = f + y; return v; }
            Color awn = AwnColor(t);
            Color cream = new Color(0.9f, 0.86f, 0.74f);
            // posts (front lower), the awning in stripes, the counter, the shelf behind (no posts nor awning under a stoa's roof)
            if (awning) StallAwning(L, yaw, q, awn, cream);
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
            KeeperMark(kp, q * Vector3.forward);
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
            LatheInside(b, rings, seg, foot, c);
        }

        /// <summary>A turned thing open at its mouth (a cup, a pot, a jar, a bucket) seen from above: its inside wall (the
        /// same profile a little in, facing the axis) and a floor at its bottom, so one does not see through it.</summary>
        public static void LatheInsidePublic(MeshBuilder b, List<MeshBuilder.Ring> rings, int seg, Vector3 foot, Color c) => LatheInside(b, rings, seg, foot, c);
        static void LatheInside(MeshBuilder b, List<MeshBuilder.Ring> rings, int seg, Vector3 foot, Color c)
        {
            if (rings.Count < 2 || rings[rings.Count - 1].Radius < 0.001f) return; // (closed at the top)
            float lo = float.MaxValue, rLo = 0f, hi = float.MinValue;
            foreach (var r in rings) { if (r.Y < lo) { lo = r.Y; rLo = r.Radius; } hi = Mathf.Max(hi, r.Y); }
            float th = Mathf.Max(0.004f, (hi - lo) * 0.03f);
            var inside = new List<MeshBuilder.Ring>();
            foreach (var r in rings) inside.Add(new MeshBuilder.Ring(Mathf.Max(0f, r.Radius - th), Mathf.Max(r.Y, lo + th), r.NR, r.NY));
            b.AddLathe(inside, seg, foot, c * 0.72f, true);
            if (rLo > 0.001f) b.AddLathe(new List<MeshBuilder.Ring> { new MeshBuilder.Ring(Mathf.Max(0f, rLo - th), lo + th, 0f, 1f), new MeshBuilder.Ring(0f, lo + th, 0f, 1f) }, seg, foot, c * 0.6f);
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
        /// <summary>A statue's pedestal: two steps, a moulded base, the die of smooth marble with a sunk panel on each face
        /// (letters cut in the front one, a bronze wreath on the others), a moulded cornice the statue stands on. Its top is
        /// where it was (the statues' heights are set by it). Its own dice: the city is untouched.</summary>
        static void Pedestal(float X, float Y, float side, float tall, float front = 0f)
        {
            float y = G(X, Y) + 0.12f, top = y + tall + 0.08f;
            R(0f, 1f); R(0f, 1f); R(0f, 1f); // (the old pedestal took three throws of the city's dice: the rest of the city as it was)
            var pr = new System.Random((int)(X * 31f + Y * 7f));
            Color M(Color c, float v = 0.03f) { float m = 1f + ((float)pr.NextDouble() * 2f - 1f) * v; return new Color(c.r * m, c.g * m, c.b * m, 1f); }
            Color marble = M(Marble), vein = M(Marble * 0.86f), shade = M(Marble * 0.78f), step = M(WallStone * 1.02f);
            // the steps (stone, the upper one marble), the base's mouldings
            Box(k.Stone, W(X, y - 0.05f, Y), new Vector3(side + 1.5f, 0.34f, side + 1.5f), 0f, step); // (no wall: the carts' ways as they were)
            Solid(k.Plaster, W(X, y + 0.24f, Y), new Vector3(side + 0.9f, 0.24f, side + 0.9f), 0f, marble);
            Box(k.Plaster, W(X, y + 0.42f, Y), new Vector3(side + 0.42f, 0.12f, side + 0.42f), 0f, vein);
            Box(k.Plaster, W(X, y + 0.52f, Y), new Vector3(side + 0.2f, 0.08f, side + 0.2f), 0f, marble);
            // the die
            float d0 = y + 0.56f, d1 = top - 0.42f, dh = d1 - d0;
            Solid(k.Plaster, W(X, (d0 + d1) * 0.5f, Y), new Vector3(side, dh, side), 0f, marble);
            // each face: a sunk panel with its frame; the front's letters, a wreath on the others
            for (int i = 0; i < 4; i++)
            {
                float yaw = front + i * 90f;
                var q = Quaternion.Euler(0f, yaw, 0f);
                Vector3 c = W(X, 0f, Y);
                Vector3 L(float x, float yy, float z) { var v = c + q * new Vector3(x, 0f, z); v.y = yy; return v; }
                float out0 = side * 0.5f, pw = side * 0.66f, ph = dh * 0.66f, pm = (d0 + d1) * 0.5f;
                Box(k.Plaster, L(0f, pm, out0 + 0.012f), new Vector3(pw, ph, 0.03f), yaw, shade);
                foreach (float s in new[] { -1f, 1f })
                {
                    Box(k.Plaster, L(s * (pw * 0.5f + 0.04f), pm, out0 + 0.03f), new Vector3(0.08f, ph + 0.16f, 0.06f), yaw, vein);
                    Box(k.Plaster, L(0f, pm + s * (ph * 0.5f + 0.04f), out0 + 0.03f), new Vector3(pw + 0.16f, 0.08f, 0.06f), yaw, vein);
                }
                if (i == 0)
                {
                    // three lines of letters cut dark into the panel (the shortest under)
                    Color cut = new Color(0.32f, 0.29f, 0.25f);
                    for (int l = 0; l < 3; l++)
                    {
                        float lw = pw * (l == 2 ? 0.5f : 0.8f), ly = pm + ph * 0.24f - l * ph * 0.22f;
                        for (float x = -lw * 0.5f; x < lw * 0.5f - 0.05f; x += 0.13f)
                        {
                            if (pr.NextDouble() < 0.12) continue; // (a space between the words)
                            float lh = l == 0 ? 0.16f : 0.12f;
                            Box(k.Dark, L(x + 0.05f, ly, out0 + 0.03f), new Vector3(0.08f, lh, 0.012f), yaw, cut);
                        }
                    }
                }
                else
                {
                    // a laurel wreath of bronze gone green, its ribbon hanging
                    Color bronze = new Color(0.36f, 0.42f, 0.3f), ribbon = new Color(0.42f, 0.36f, 0.22f);
                    float rr = Mathf.Min(pw, ph) * 0.3f;
                    for (int j = 0; j < 14; j++)
                    {
                        float a = (j + 0.5f) / 14f * Mathf.PI * 2f;
                        if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 270f)) < 22f) continue; // (open below, where the ribbon ties)
                        BoxP(k.Iron, L(Mathf.Cos(a) * rr, pm + Mathf.Sin(a) * rr, out0 + 0.05f), new Vector3(0.12f, 0.07f, 0.04f), q * Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f + 25f), bronze);
                    }
                    foreach (float s in new[] { -1f, 1f }) BoxP(k.Iron, L(s * 0.06f, pm - rr - 0.16f, out0 + 0.04f), new Vector3(0.05f, 0.3f, 0.02f), q * Quaternion.Euler(0f, 0f, s * 12f), ribbon);
                }
            }
            // the cornice: a band, a moulding out, the slab on top
            Box(k.Plaster, W(X, top - 0.37f, Y), new Vector3(side + 0.08f, 0.1f, side + 0.08f), 0f, vein);
            Box(k.Plaster, W(X, top - 0.25f, Y), new Vector3(side + 0.32f, 0.14f, side + 0.32f), 0f, marble);
            Box(k.Plaster, W(X, top - 0.09f, Y), new Vector3(side + 0.5f, 0.18f, side + 0.5f), 0f, M(Marble * 1.03f));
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
            Pen(Model("goat", X - 2.2f, Y - 1f, 0.8f, R(0f, 360f)), "goat"); Pen(Model("goat", X - 0.6f, Y + 1.3f, 0.75f, R(0f, 360f)), "goat"); Pen(Model("goat", X + 2.2f, Y - 1.2f, 0.8f, R(0f, 360f)), "goat");
            Pen(Model("sheep", X + 1f, Y + 1.4f, 0.9f, R(0f, 360f)), "sheep"); Pen(Model("sheep", X - 2.4f, Y + 1.5f, 0.85f, R(0f, 360f)), "sheep");
            void Pen(GameObject a, string kind) { if (a != null) AnimalLife.Add(a, kind, AnimalLife.Kind.Grazer, 0.7f); } // (they graze and shuffle about in the pen)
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
            // the basin against the back wall (the spouts pour into it), its water
            Solid(k.Stone, L(0f, 0.75f, -0.45f), new Vector3(w - 1.4f, 0.9f, 0.25f), yaw, J(Marble));
            foreach (float s in new[] { -1f, 1f }) Solid(k.Stone, L(s * (w * 0.5f - 0.82f), 0.75f, -1.3f), new Vector3(0.25f, 0.9f, 1.7f), yaw, J(Marble));
            Box(k.Stone, L(0f, 0.32f, -1.3f), new Vector3(w - 1.4f, 0.06f, 1.7f), yaw, J(Marble * 0.8f));
            var bw = new MeshBuilder(); bw.AddBox(L(0f, 1.05f, -1.32f), new Vector3(w - 1.85f, 0.04f, 1.45f), q, new Color(0.3f, 0f, 0f, 0.4f)); // (still water: no swell)
            PS2Spawn.Mesh(Root, "Krene_water", bw.Build("teb_krene"), Vector3.zero, ThebesLand.WaterMat());
            for (int i = -1; i <= 1; i++)
            {
                Box(k.Iron, L(i * 2.2f, 2f, -d * 0.5f + 0.75f), new Vector3(0.3f, 0.3f, 0.4f), yaw, J(Bronze));
                Box(k.Cloth, L(i * 2.2f, 1.5f, -d * 0.5f + 0.95f), new Vector3(0.07f, 0.95f, 0.07f), yaw, new Color(0.62f, 0.75f, 0.85f)); // the falling water
            }
            for (int i = 0; i < 3; i++) Amphora(L(-w * 0.5f - 0.9f, 0f, -1f + i * 0.7f), 0.95f, J(Clay)); // the water jars left by
            Mark("krene", ThebesGen.PX(L(0f, 0f, 2.6f).x), ThebesGen.PY(L(0f, 0f, 2.6f).z), 0.1f, q * Vector3.back);
        }
    }
}
