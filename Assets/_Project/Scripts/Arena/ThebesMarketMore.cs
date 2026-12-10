using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The market fuller: each row of stalls doubled back to back (a second stall behind each, looking out to the sides of the
    /// market), and stalls between the first ones (two gaps kept in each row to pass through, at Y 782 and 818); some of the
    /// new pairs under a pergola with its vine in place of their awnings. Down the middle of the aisle three pergolas with
    /// their vines, a table under each end and benches to sit. With its own dice: the rest of the city does not change.
    /// </summary>
    public static partial class ThebesCity
    {
        public static int MarketMoreStalls { get; private set; }

        static void MarketMore()
        {
            Physics.SyncTransforms();
            var lot = ThebesGen.LotOf("market");
            float WX = lot.C.x - 13f, EX = lot.C.x + 13f; // (the two rows: the west one looks east, the east one west)
            Trade[] trades = { Trade.Greens, Trade.Fish, Trade.Bread, Trade.Oil, Trade.Potter, Trade.Cloth, Trade.Greens, Trade.Bread, Trade.Smith, Trade.Fish };
            int n = 0, things = 0;
            MarketMoreStalls = 0;

            bool Clear(float X, float Y, float yaw)
            {
                if (ThebesMapFile.Props != null)
                    foreach (var p in ThebesMapFile.Props)
                        if (new Vector2(p.x - X, p.y - Y).magnitude < 3f + ThebesMapFile.PropRadius(p)) return false; // (the map's things)
                var q = Quaternion.Euler(0f, yaw, 0f);
                float g = G(X, Y);
                return !Physics.CheckBox(W(X, g + 1.2f, Y) + q * new Vector3(0f, 0f, 0.25f), new Vector3(2.75f, 0.85f, 1.3f), q, ~0, QueryTriggerInteraction.Ignore);
            }
            void One(float X, float Y, float yaw, bool awning)
            {
                if (!Clear(X, Y, yaw)) return;
                Stall(X, Y, yaw, trades[rng.Next(trades.Length)], "mstall" + n, awning);
                n++; MarketMoreStalls++;
                Physics.SyncTransforms();
            }

            // the stalls: behind each of the first ones, and between them (where a pergola, without their awnings)
            float[] first = new float[9], between = { 758f, 770f, 794f, 806f, 830f, 842f };
            for (int i = 0; i < 9; i++) first[i] = lot.C.y - 48f + i * 12f;
            const float back = 3.1f; // (from a stall to the one behind it, their awnings meeting over the gap)
            foreach (float Y in first) { One(WX - back, Y, -90f, true); One(EX + back, Y, 90f, true); }
            for (int i = 0; i < between.Length; i++)
            {
                float Y = between[i];
                bool westVine = i % 2 == 1, eastVine = i % 2 == 0;
                One(WX, Y, 90f, !westVine); One(WX - back, Y, -90f, !westVine);
                One(EX, Y, -90f, !eastVine); One(EX + back, Y, 90f, !eastVine);
                if (westVine) { VinePergola(WX - back - 1.9f, Y - 3f, WX + 1.9f, Y + 3f, 3.15f); things++; }
                if (eastVine) { VinePergola(EX - 1.9f, Y - 3f, EX + back + 1.9f, Y + 3f, 3.15f); things++; }
            }

            // down the middle of the aisle: three pergolas, a table each end under them, benches either side
            float MX = lot.C.x;
            foreach (float Y in new[] { lot.C.y - 30f, lot.C.y, lot.C.y + 30f })
            {
                float x0 = MX - 4.5f, x1 = MX + 4.5f, y0 = Y - 2.6f, y1 = Y + 2.6f;
                if (Physics.CheckBox(W(MX, G(MX, Y) + 1.2f, Y), new Vector3(5f, 0.9f, 3f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
                VinePergola(x0, y0, x1, y1, 2.9f);
                foreach (float tx in new[] { MX - 2.2f, MX + 2.2f })
                {
                    float g = G(tx, Y);
                    YardTable(W(tx, g, Y), 2.6f);
                    foreach (float s in new[] { -1f, 1f }) YardBench(W(tx, g, Y + s * 0.98f), 2.6f);
                    // on the table: a jug, cups, bread or fruit
                    if (R(0f, 1f) < 0.7f) Lathe(k.Plaster, W(tx + R(-0.8f, 0.8f), g + 0.76f, Y + R(-0.2f, 0.2f)), R(0.32f, 0.4f), JugShape, J(R(0f, 1f) < 0.6f ? JugClay : JugDark, 0.06f));
                    for (int c = 0; c < 3; c++) Lathe(k.Plaster, W(tx + R(-1.1f, 1.1f), g + 0.76f, Y + R(-0.35f, 0.35f)), 0.1f, new[] { 0.5f, 0f, 0.8f, 0.6f, 0.9f, 1f }, J(JugDark));
                    if (R(0f, 1f) < 0.5f) Loaf(W(tx + R(-0.6f, 0.6f), g + 0.76f, Y + R(-0.25f, 0.25f)), J(new Color(0.72f, 0.5f, 0.26f), 0.08f));
                }
                things++;
            }
            // a third row down the middle: stalls back to back between the pergolas (the passages at 782 and 818 kept), one
            // pair in three under its own vine
            {
                int pair = 0;
                foreach (float Y in new[] { 752f, 758f, 764f, 776f, 788f, 794f, 806f, 812f, 824f, 836f, 842f, 848f })
                {
                    bool vine = pair % 3 == 1; pair++;
                    int before = MarketMoreStalls;
                    One(MX - back * 0.5f, Y, -90f, !vine); One(MX + back * 0.5f, Y, 90f, !vine);
                    if (vine && MarketMoreStalls - before == 2) { VinePergola(MX - back * 0.5f - 1.9f, Y - 3f, MX + back * 0.5f + 1.9f, Y + 3f, 3.15f); things++; }
                }
            }
            // stone benches by the passages through the rows, against the stalls' sides
            foreach (float Y in new[] { 782f, 818f })
                foreach (float X in new[] { WX - back * 0.5f, EX + back * 0.5f })
                    foreach (float s in new[] { -1f, 1f })
                    {
                        float by = Y + s * 2.3f, g = G(X, by);
                        if (Physics.CheckBox(W(X, g + 0.5f, by), new Vector3(1.6f, 0.3f, 0.35f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
                        Solid(k.Stone, W(X, g + 0.42f, by), new Vector3(2.6f, 0.12f, 0.55f), 0f, J(new Color(0.86f, 0.83f, 0.76f), 0.03f));
                        foreach (float e in new[] { -1f, 1f }) Box(k.Stone, W(X + e * 1f, g + 0.18f, by), new Vector3(0.3f, 0.36f, 0.45f), 0f, J(new Color(0.79f, 0.76f, 0.7f), 0.03f));
                        things++;
                    }
            things += MarketEdges(lot);
            Debug.Log($"[TEB] the market fuller: {MarketMoreStalls} stalls more, {things} pergolas and benches");
        }

        /// <summary>Round the market's edges, where it stood bare: olive trees and cypresses in round stone planters, and
        /// between them goods waiting (crates, sacks, barrels, jars, baskets), never on a street's way in.</summary>
        static int MarketEdges(ThebesGen.Lot lot)
        {
            Physics.SyncTransforms();
            int put = 0;
            float x0 = lot.C.x - lot.Half.x, x1 = lot.C.x + lot.Half.x, y0 = lot.C.y - lot.Half.y, y1 = lot.C.y + lot.Half.y;
            bool Free(float x, float y, float r)
            {
                if (ThebesMapFile.Props != null)
                    foreach (var p in ThebesMapFile.Props)
                        if (new Vector2(p.x - x, p.y - y).magnitude < r + ThebesMapFile.PropRadius(p) + 0.6f) return false;
                if (ThebesGen.RoadDist(x, y, out _) < r + 0.8f) return false;
                return !Physics.CheckSphere(W(x, G(x, y) + r + 0.2f, y), r, ~0, QueryTriggerInteraction.Ignore);
            }
            Color marble = new Color(0.86f, 0.83f, 0.76f);
            void Tree(float x, float y)
            {
                float g = G(x, y);
                Lathe(k.Stone, W(x, g, y), 0.5f, new[] { 1.7f, 0f, 1.7f, 1f, 1.5f, 1f, 1.5f, 0.85f, 0f, 0.85f }, J(marble * 0.9f, 0.03f), 12);
                Box(k.Dark, W(x, g + 0.44f, y), new Vector3(1.3f, 0.02f, 1.3f), 45f, new Color(0.3f, 0.22f, 0.15f));
                if (R(0f, 1f) < 0.65f) Model("olive_tree", x, y, R(4.2f, 5.4f), R(0f, 360f), null, g + 0.4f);
                else Model("cypress_tree", x, y, R(6f, 7.5f), R(0f, 360f), null, g + 0.4f);
                Col(W(x, g + 0.25f, y), new Vector3(1.5f, 0.5f, 1.5f));
            }
            void Goods(float x, float y)
            {
                float g = G(x, y);
                switch (rng.Next(4))
                {
                    case 0: Crate(W(x, g, y), 0.8f, R(-10f, 10f)); Crate(W(x + 0.9f, g, y + 0.1f), 0.7f, R(-10f, 10f)); Crate(W(x + 0.4f, g + 0.75f, y), 0.6f, R(-20f, 20f)); Sack(W(x - 0.8f, g, y + 0.5f), 0.8f); break;
                    case 1: for (int i = 0; i < 4; i++) Barrel(W(x - 0.5f + (i % 2) * 0.85f, g, y - 0.4f + (i / 2) * 0.85f), R(0.9f, 1.05f)); break;
                    case 2: for (int i = 0; i < 5; i++) Amphora(W(x - 1f + i * 0.5f, g, y + R(-0.1f, 0.1f)), R(0.95f, 1.15f), J(R(0f, 1f) < 0.5f ? JugClay : JugDark)); Pithos(W(x + 1.6f, g, y), 1.3f); break;
                    default: for (int i = 0; i < 4; i++) Sack(W(x - 0.9f + i * 0.6f, g, y + R(-0.15f, 0.15f)), R(0.7f, 0.9f)); Basket(W(x, g, y + 0.8f), 0.42f, J(new Color(0.85f, 0.45f, 0.15f))); break;
                }
                Col(W(x + 0.3f, g + 0.45f, y + 0.2f), new Vector3(2.6f, 0.9f, 1.6f));
            }
            // along the four edges, a step in from the street, every 8 m: a tree, goods, a tree...
            var spots = new System.Collections.Generic.List<Vector2>();
            for (float y = y0 + 4f; y <= y1 - 4f; y += 8f) { spots.Add(new Vector2(x0 + 3f, y)); spots.Add(new Vector2(x1 - 3f, y)); }
            for (float x = x0 + 11f; x <= x1 - 11f; x += 8f) { spots.Add(new Vector2(x, y0 + 3f)); spots.Add(new Vector2(x, y1 - 3f)); }
            int i0 = 0;
            foreach (var p in spots)
            {
                bool tree = i0++ % 2 == 0;
                if (!Free(p.x, p.y, tree ? 1.1f : 1.5f)) continue;
                if (tree) Tree(p.x, p.y); else Goods(p.x, p.y);
                Physics.SyncTransforms();
                put++;
            }
            return put;
        }

        /// <summary>A pergola over a rectangle of the plan: posts at its corners and halfway along, beams, slats, a vine thick
        /// over it with tendrils hanging at its edges and bunches of grapes under.</summary>
        static void VinePergola(float PX0, float PY0, float PX1, float PY1, float high)
        {
            float top = G((PX0 + PX1) * 0.5f, (PY0 + PY1) * 0.5f) + high;
            foreach (float x in new[] { PX0, (PX0 + PX1) * 0.5f, PX1 })
                foreach (float y in new[] { PY0, PY1 })
                {
                    float g = G(x, y);
                    Solid(k.Wood, W(x, (g + top) * 0.5f, y), new Vector3(0.16f, top - g, 0.16f), 0f, J(Timber * 0.85f));
                }
            foreach (float y in new[] { PY0, PY1 }) Box(k.Wood, W((PX0 + PX1) * 0.5f, top + 0.08f, y), new Vector3(PX1 - PX0 + 0.6f, 0.16f, 0.14f), 0f, J(Timber * 0.8f));
            for (float x = PX0 - 0.2f; x <= PX1 + 0.2f; x += 0.55f) Box(k.Wood, W(x, top + 0.2f, (PY0 + PY1) * 0.5f), new Vector3(0.08f, 0.07f, PY1 - PY0 + 0.7f), 0f, J(Timber * 0.9f));
            Color leaf = new Color(0.3f, 0.45f, 0.2f);
            int leaves = Mathf.RoundToInt((PX1 - PX0) * (PY1 - PY0) * 2.2f);
            for (int i = 0; i < leaves; i++)
            {
                float s0 = R(0.4f, 0.8f);
                BoxP(k.Cloth, W(R(PX0 - 0.3f, PX1 + 0.3f), top + R(0.22f, 0.45f), R(PY0 - 0.3f, PY1 + 0.3f)), new Vector3(s0, s0 * 0.5f, s0), Quaternion.Euler(R(-15f, 15f), R(0f, 90f), R(-15f, 15f)), J(Color.Lerp(leaf, new Color(0.42f, 0.55f, 0.24f), R(0f, 1f)), 0.08f));
            }
            int hang = Mathf.RoundToInt((PX1 - PX0 + PY1 - PY0) * 0.8f);
            for (int i = 0; i < hang; i++)
            {
                bool side = i % 2 == 0;
                float x = side ? (R(0f, 1f) < 0.5f ? PX0 : PX1) + R(-0.25f, 0.25f) : R(PX0, PX1), y = side ? R(PY0, PY1) : (R(0f, 1f) < 0.5f ? PY0 : PY1) + R(-0.25f, 0.25f);
                float d = R(0.3f, 0.7f);
                Box(k.Cloth, W(x, top + 0.2f - d * 0.5f, y), new Vector3(0.22f, d, 0.22f), R(0f, 90f), J(Color.Lerp(leaf, new Color(0.36f, 0.5f, 0.22f), R(0f, 1f)), 0.08f));
            }
            for (int i = 0; i < hang; i++) Box(k.Dark, W(R(PX0, PX1), top - 0.05f, R(PY0, PY1)), new Vector3(0.13f, 0.22f, 0.13f), 0f, J(new Color(0.3f, 0.12f, 0.3f), 0.1f));
        }
    }
}
