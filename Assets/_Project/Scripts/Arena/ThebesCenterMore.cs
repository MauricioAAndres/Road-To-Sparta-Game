using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// More for the agora and the market where they stood bare. The agora: stone benches round the fountain between its four
    /// trees, an exedra (a half round of stone seats) to the east with a sundial in its middle, the money-changers' tables
    /// with their scales and coins, a row of stelae with the city's decrees to the south. The market: on its west side carts
    /// unloading, goods piled, the public scale; on its east a pen of goats for sale, hens in wicker cages, a potter's wares
    /// set out on a mat, a seller of baskets. Its own dice; nothing put where something already stands.
    /// </summary>
    public static partial class ThebesCity
    {
        public static int CenterThings;

        static void CenterExtras()
        {
            Physics.SyncTransforms();
            CenterThings = 0;
            float Surf(float X, float Y)
            {
                float g = G(X, Y);
                if (Physics.Raycast(W(X, g + 3f, Y), Vector3.down, out var hit, 5f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.point.y - g) < 0.6f) return hit.point.y;
                return g;
            }
            bool Free(float X, float Y, float r)
            {
                if (ThebesMapFile.Props != null)
                    foreach (var p in ThebesMapFile.Props)
                        if (new Vector2(p.x - X, p.y - Y).magnitude < r + ThebesMapFile.PropRadius(p)) return false; // (the map's things, put later)
                return !Physics.CheckSphere(W(X, Surf(X, Y) + r + 0.15f, Y), r, ~0, QueryTriggerInteraction.Ignore);
            }
            Color marble = new Color(0.86f, 0.83f, 0.76f);

            // ---- the agora: benches between the fountain's trees
            void StoneBench(float X, float Y, float yaw, float len)
            {
                if (!Free(X, Y, 0.6f)) return;
                float y = Surf(X, Y);
                Solid(k.Stone, W(X, y + 0.42f, Y), new Vector3(len, 0.12f, 0.6f), yaw, J(marble, 0.03f));
                foreach (float s in new[] { -1f, 1f }) Box(k.Stone, W(X, y + 0.18f, Y) + Quaternion.Euler(0f, yaw, 0f) * new Vector3(s * (len * 0.5f - 0.3f), 0f, 0f), new Vector3(0.3f, 0.36f, 0.5f), yaw, J(marble * 0.92f, 0.03f));
                CenterThings++;
            }
            // (out past each tree on the diagonals: the aisles cross the middle along the axes)
            foreach (float sx in new[] { -1f, 1f }) foreach (float sy in new[] { -1f, 1f })
                    StoneBench(730f + sx * 16.6f, 806f + sy * 16.6f, sx * sy > 0f ? -45f : 45f, 3.2f);

            // the exedra to the east, open to the west, the sundial in its middle
            {
                float cx = 796f, cy = 821f, rad = 6.2f;
                if (Free(cx, cy, 3f))
                {
                    float y = Surf(cx, cy);
                    Box(k.Pave, W(cx, y + 0.03f, cy), new Vector3(14f, 0.06f, 15f), 0f, J(marble * 0.9f, 0.02f));
                    int n = 14;
                    for (int i = 0; i < n; i++)
                    {
                        float a0 = (-90f + 180f * i / n) * Mathf.Deg2Rad, a1 = (-90f + 180f * (i + 1) / n) * Mathf.Deg2Rad, am = (a0 + a1) * 0.5f;
                        Vector3 p = W(cx + Mathf.Cos(am) * rad, y, cy + Mathf.Sin(am) * rad), pb = W(cx + Mathf.Cos(am) * (rad + 0.55f), y, cy + Mathf.Sin(am) * (rad + 0.55f));
                        Vector3 out_ = (pb - p).normalized; float yaw = Mathf.Atan2(out_.x, out_.z) * Mathf.Rad2Deg;
                        float seg = 2f * rad * Mathf.Sin((a1 - a0) * 0.5f) + 0.06f;
                        Solid(k.Stone, p + Vector3.up * 0.23f, new Vector3(seg, 0.46f, 0.55f), yaw, J(marble * 0.95f, 0.02f));
                        Box(k.Stone, pb + Vector3.up * 0.6f, new Vector3(seg + 0.06f, 1.2f, 0.35f), yaw, J(marble, 0.02f));
                        Box(k.Stone, pb + Vector3.up * 1.24f, new Vector3(seg + 0.1f, 0.08f, 0.45f), yaw, J(marble * 1.04f, 0.02f));
                    }
                    // the ends: a lion's paw block each side
                    foreach (float s in new[] { -1f, 1f }) Solid(k.Stone, W(cx, y + 0.45f, cy + s * (rad + 0.3f)), new Vector3(0.6f, 0.9f, 1f), 0f, J(marble * 0.9f));
                    // the sundial: a column, the bowl, its gnomon
                    Column(k.Stone, W(cx - 0.5f, y, cy), 0.22f, 1.1f, J(marble));
                    Lathe(k.Stone, W(cx - 0.5f, y + 1.1f, cy), 0.25f, new[] { 0.6f, 0f, 1.6f, 0.6f, 1.7f, 1f }, J(marble * 1.05f));
                    BoxP(k.Iron, W(cx - 0.5f, y + 1.45f, cy), new Vector3(0.03f, 0.35f, 0.03f), Quaternion.Euler(38f, 0f, 0f), J(Bronze));
                    for (int i = 0; i < 2; i++) Model("cypress_tree", cx + 2.5f, cy + (i == 0 ? -1f : 1f) * (rad + 1.6f), 6f, 0f);
                    CenterThings++;
                }
            }

            // the money-changers: three tables, a stool behind each, a scale, stacks of coins, a strongbox
            for (int i = 0; i < 3; i++)
            {
                float X = 770f + i * 7f, Y = 797f;
                if (!Free(X, Y, 1f)) continue;
                float y = Surf(X, Y);
                Solid(k.Wood, W(X, y + 0.4f, Y), new Vector3(1.8f, 0.8f, 0.8f), 0f, J(Timber * 1.15f));
                Box(k.Cloth, W(X, y + 0.81f, Y), new Vector3(1.85f, 0.02f, 0.85f), 0f, J(i == 1 ? new Color(0.55f, 0.18f, 0.14f) : Theban, 0.06f));
                Box(k.Cloth, W(X, y + 0.55f, Y + 0.43f), new Vector3(1.85f, 0.5f, 0.02f), 0f, J(i == 1 ? new Color(0.55f, 0.18f, 0.14f) : Theban, 0.06f));
                Solid(k.Wood, W(X, y + 0.25f, Y - 0.9f), new Vector3(0.45f, 0.5f, 0.45f), 0f, J(Timber));
                // the scale: a post, the beam, two pans on cords
                Box(k.Iron, W(X - 0.5f, y + 1.15f, Y), new Vector3(0.04f, 0.7f, 0.04f), 0f, J(Bronze));
                Box(k.Iron, W(X - 0.5f, y + 1.48f, Y), new Vector3(0.6f, 0.03f, 0.03f), 0f, J(Bronze));
                foreach (float s in new[] { -0.28f, 0.28f })
                {
                    Box(k.Dark, W(X - 0.5f + s, y + 1.3f, Y), new Vector3(0.01f, 0.34f, 0.01f), 0f, new Color(0.3f, 0.25f, 0.2f));
                    Lathe(k.Iron, W(X - 0.5f + s, y + 1.11f, Y), 0.05f, new[] { 0.6f, 0f, 2.2f, 1f }, J(Bronze));
                }
                for (int c = 0; c < 5; c++) Lathe(k.Iron, W(X + 0.1f + c * 0.13f, y + 0.82f, Y + R(-0.2f, 0.2f)), R(0.03f, 0.09f), new[] { 1.2f, 0f, 1.2f, 1f }, J(c % 2 == 0 ? new Color(0.78f, 0.74f, 0.66f) : Bronze));
                Solid(k.Wood, W(X + 0.4f, y + 0.2f, Y - 1.4f), new Vector3(0.6f, 0.4f, 0.4f), 0f, J(Door));
                Box(k.Iron, W(X + 0.4f, y + 0.21f, Y - 1.4f), new Vector3(0.62f, 0.06f, 0.42f), 0f, Iron);
                CenterThings++;
            }

            // the stelae of the decrees to the south, facing north
            for (int i = 0; i < 5; i++)
            {
                float X = 760f + i * 8f, Y = 848f;
                if (!Free(X, Y, 0.7f)) continue;
                float y = Surf(X, Y);
                Solid(k.Stone, W(X, y + 0.25f, Y), new Vector3(1.3f, 0.5f, 0.7f), 0f, J(WallStone * 0.9f));
                Solid(k.Stone, W(X, y + 1.5f, Y), new Vector3(0.95f, 2f, 0.22f), 0f, J(marble, 0.03f));
                BoxP(k.Stone, W(X, y + 2.6f, Y), new Vector3(0.75f, 0.75f, 0.24f), Quaternion.Euler(0f, 0f, 45f), J(marble, 0.03f));
                for (int l = 0; l < 9; l++) Box(k.Dark, W(X, y + 2.2f - l * 0.17f, Y - 0.12f), new Vector3(R(0.5f, 0.75f), 0.025f, 0.01f), 0f, new Color(0.35f, 0.32f, 0.28f));
                CenterThings++;
            }

            // ---- the market's west side: carts unloading, goods, the public scale
            void Cart(float X, float Y, float yaw)
            {
                if (!Free(X, Y, 1.4f)) return;
                Model("supply_cart", X, Y, 2.1f, yaw, null, Surf(X, Y) - 0.05f);
                Col(W(X, Surf(X, Y) + 0.7f, Y), new Vector3(1.5f, 1.4f, 3.2f), yaw);
                for (int i = 0; i < 3; i++) Sack(W(X + 1.6f, Surf(X, Y), Y - 0.8f + i * 0.7f), R(0.55f, 0.75f));
                CenterThings++;
            }
            Cart(844f, 766f, 0f); Cart(845f, 830f, 0f);
            foreach (float Y in new[] { 782f, 806f, 842f })
            {
                float X = 844f;
                if (!Free(X, Y, 1.2f)) continue;
                float y = Surf(X, Y);
                Model("crates_sacks", X, Y, 1.2f, R(0f, 360f), null, y - 0.03f);
                for (int i = 0; i < 4; i++) Amphora(W(X + 1.6f + (i % 2) * 0.55f, y, Y - 0.6f + (i / 2) * 0.55f), R(0.9f, 1.05f), J(JugClay));
                CenterThings++;
            }
            {
                // the public scale: a frame of two posts, the beam on a chain, a pan each end, weights in a row
                float X = 846f, Y = 794f;
                if (Free(X, Y, 1f))
                {
                    float y = Surf(X, Y);
                    foreach (float s in new[] { -1.1f, 1.1f }) Solid(k.Wood, W(X, y + 1.3f, Y + s), new Vector3(0.18f, 2.6f, 0.18f), 0f, J(Timber));
                    Box(k.Wood, W(X, y + 2.6f, Y), new Vector3(0.2f, 0.2f, 2.5f), 0f, J(Timber));
                    Box(k.Iron, W(X, y + 2.3f, Y), new Vector3(0.04f, 0.5f, 0.04f), 0f, Iron);
                    Box(k.Iron, W(X, y + 2.05f, Y), new Vector3(0.06f, 0.06f, 1.6f), 0f, J(Bronze));
                    foreach (float s in new[] { -0.75f, 0.75f })
                    {
                        Box(k.Dark, W(X, y + 1.5f, Y + s), new Vector3(0.015f, 1.1f, 0.015f), 0f, new Color(0.3f, 0.25f, 0.2f));
                        Lathe(k.Iron, W(X, y + 0.95f, Y + s), 0.12f, new[] { 0.8f, 0f, 3f, 1f }, J(Bronze));
                    }
                    for (int i = 0; i < 5; i++) Lathe(k.Iron, W(X + 0.9f, y, Y - 0.8f + i * 0.4f), 0.1f + i * 0.04f, new[] { 0.9f, 0f, 0.9f, 0.8f, 0.4f, 1f }, Iron * 1.3f);
                    CenterThings++;
                }
            }

            // ---- the market's east side: the goats' pen, hens in cages, the potter's mat, baskets
            {
                float X = 900f, Y = 762f;
                if (Free(X, Y, 2.2f))
                {
                    float y = Surf(X, Y);
                    const float hx = 2.8f, hy = 2.2f;
                    for (float a = -hx; a <= hx + 0.01f; a += hx / 2f) foreach (float s in new[] { -1f, 1f }) Solid(k.Wood, W(X + a, y + 0.5f, Y + s * hy), new Vector3(0.1f, 1f, 0.1f), 0f, J(Timber * 0.85f));
                    foreach (float s in new[] { -1f, 1f }) Solid(k.Wood, W(X + s * hx, y + 0.5f, Y), new Vector3(0.1f, 1f, 0.1f), 0f, J(Timber * 0.85f));
                    foreach (float h in new[] { 0.45f, 0.9f })
                    {
                        foreach (float s in new[] { -1f, 1f }) Solid(k.Wood, W(X, y + h, Y + s * hy), new Vector3(2f * hx, 0.07f, 0.07f), 0f, J(Timber * 0.8f));
                        foreach (float s in new[] { -1f, 1f }) Solid(k.Wood, W(X + s * hx, y + h, Y), new Vector3(0.07f, 0.07f, 2f * hy), 0f, J(Timber * 0.8f));
                    }
                    Box(k.Cloth, W(X, y + 0.04f, Y), new Vector3(2f * hx - 0.2f, 0.06f, 2f * hy - 0.2f), 0f, J(Straw * 0.8f));
                    for (int i = 0; i < 4; i++)
                    {
                        var g = Model(i == 3 ? "sheep" : "goat", X + R(-1.6f, 1.6f), Y + R(-1.1f, 1.1f), i == 3 ? 0.85f : R(0.72f, 0.85f), R(0f, 360f), null, y - 0.03f);
                        if (g != null) { AnimalLife.Add(g, i == 3 ? "sheep" : "goat", AnimalLife.Kind.Grazer, 0.8f); if (i == 0) GoatSpots.Add(g.transform.position); }
                    }
                    CenterThings++;
                }
            }
            {
                // hens in wicker cages, stacked
                float X = 900f, Y = 786f;
                if (Free(X, Y, 1.2f))
                {
                    float y = Surf(X, Y);
                    Color wick = new Color(0.66f, 0.54f, 0.34f);
                    for (int i = 0; i < 5; i++)
                    {
                        float cx = X - 1f + (i % 3) * 0.9f, cy = Y, cyy = y + (i < 3 ? 0f : 0.62f);
                        if (i >= 3) cx += 0.45f;
                        Box(k.Wood, W(cx, cyy + 0.3f, cy), new Vector3(0.78f, 0.56f, 0.6f), 0f, J(wick * 0.62f, 0.05f));
                        for (int b = 0; b < 6; b++) Box(k.Wood, W(cx - 0.36f + b * 0.144f, cyy + 0.3f, cy - 0.31f), new Vector3(0.04f, 0.6f, 0.03f), 0f, J(wick, 0.06f));
                        Box(k.Wood, W(cx, cyy + 0.6f, cy), new Vector3(0.82f, 0.04f, 0.64f), 0f, J(wick, 0.06f));
                        Box(k.Cloth, W(cx + R(-0.15f, 0.15f), cyy + 0.2f, cy - 0.12f), new Vector3(0.18f, 0.2f, 0.26f), R(0f, 360f), R(0f, 1f) < 0.5f ? new Color(0.93f, 0.91f, 0.86f) : new Color(0.62f, 0.38f, 0.2f));
                    }
                    Col(W(X, y + 0.6f, Y), new Vector3(2.8f, 1.2f, 0.7f));
                    CenterThings++;
                }
            }
            {
                // the potter's wares on a mat: rows of pots, jugs, bowls
                float X = 900f, Y = 810f;
                if (Free(X, Y, 1.2f))
                {
                    float y = Surf(X, Y);
                    Box(k.Cloth, W(X, y + 0.02f, Y), new Vector3(2.6f, 0.03f, 2f), 0f, J(new Color(0.55f, 0.36f, 0.22f)));
                    for (int r = 0; r < 4; r++)
                        for (int c = 0; c < 5; c++)
                        {
                            float px = X - 1.05f + c * 0.52f, py = Y - 0.75f + r * 0.5f;
                            int kind = (r + c) % 3;
                            Lathe(k.Plaster, W(px, y + 0.04f, py), kind == 0 ? R(0.35f, 0.5f) : kind == 1 ? 0.18f : R(0.25f, 0.35f), kind == 0 ? JugShape : kind == 1 ? BowlShape : PotShape, J(R(0f, 1f) < 0.6f ? JugClay : JugDark, 0.06f));
                        }
                    for (int i = 0; i < 3; i++) Amphora(W(X + 1.8f, y, Y - 0.6f + i * 0.6f), R(0.9f, 1.1f), J(JugClay));
                    CenterThings++;
                }
            }
            {
                // baskets of fruit and bread
                float X = 900f, Y = 834f;
                if (Free(X, Y, 1.2f))
                {
                    float y = Surf(X, Y);
                    Color[] fill = { new Color(0.85f, 0.45f, 0.15f), new Color(0.45f, 0.2f, 0.4f), new Color(0.6f, 0.7f, 0.25f), new Color(0.8f, 0.62f, 0.36f), new Color(0.85f, 0.75f, 0.3f) };
                    for (int i = 0; i < 7; i++)
                    {
                        float bx = X - 1.4f + (i % 4) * 0.9f + (i >= 4 ? 0.45f : 0f), by = Y + (i >= 4 ? 0.8f : 0f);
                        Lathe(k.Wood, W(bx, y, by), 0.38f, new[] { 0.7f, 0f, 1.05f, 1f }, J(new Color(0.66f, 0.54f, 0.34f), 0.06f));
                        Color cf = fill[i % fill.Length];
                        for (int f = 0; f < 5; f++) Box(k.Cloth, W(bx + R(-0.18f, 0.18f), y + 0.4f, by + R(-0.18f, 0.18f)), new Vector3(0.12f, 0.12f, 0.12f), R(0f, 90f), J(cf, 0.08f));
                    }
                    Col(W(X, y + 0.2f, Y + 0.4f), new Vector3(3.6f, 0.4f, 1.6f));
                    CenterThings++;
                }
            }
            // a second round along both sides of the market, between the first
            {
                // west: hay and a tethered horse, a heap of barrels
                float X = 845f, Y = 754f;
                if (Free(X, Y, 1.6f))
                {
                    float y = Surf(X, Y);
                    Model("haystack", X, Y, 1.6f, R(0f, 360f), null, y - 0.03f);
                    var hz = Model("horse", X + 2.6f, Y + 1f, 1.65f, 0f, J(new Color(0.5f, 0.36f, 0.26f), 0.12f), y - 0.03f);
                    if (hz != null) AnimalLife.Add(hz, "horse", AnimalLife.Kind.Tethered);
                    CenterThings++;
                }
                X = 845f; Y = 818f;
                if (Free(X, Y, 1.3f))
                {
                    float y = Surf(X, Y);
                    for (int i = 0; i < 5; i++) Barrel(W(X - 0.9f + (i % 3) * 0.85f, y, Y - 0.4f + (i / 3) * 0.85f), R(0.9f, 1.05f));
                    Barrel(W(X - 0.45f, y + 1.02f, Y - 0.4f), 0.95f);
                    CenterThings++;
                }
            }
            {
                // east: grain in open sacks with a scoop, wine in amphorae on their rack, cloth hung to sell, a cart
                float X = 900f, Y = 774f;
                if (Free(X, Y, 1.3f))
                {
                    float y = Surf(X, Y);
                    Color[] grain = { new Color(0.86f, 0.74f, 0.44f), new Color(0.7f, 0.56f, 0.3f), new Color(0.55f, 0.36f, 0.2f), new Color(0.9f, 0.86f, 0.72f) };
                    for (int i = 0; i < 6; i++)
                    {
                        float sx = X - 1.3f + (i % 3) * 0.9f, sy = Y - 0.4f + (i / 3) * 0.85f;
                        Lathe(k.Cloth, W(sx, y, sy), 0.6f, new[] { 0.55f, 0f, 0.62f, 0.5f, 0.58f, 0.9f, 0.62f, 1f }, J(Burlap, 0.06f));
                        Lathe(k.Cloth, W(sx, y + 0.5f, sy), 0.08f, new[] { 4f, 0f, 3f, 1f, 0f, 1.2f }, J(grain[i % grain.Length], 0.05f));
                    }
                    BoxP(k.Wood, W(X - 0.4f, y + 0.66f, Y - 0.4f), new Vector3(0.06f, 0.04f, 0.4f), Quaternion.Euler(-30f, 20f, 0f), J(Timber * 1.2f));
                    Col(W(X - 0.4f, y + 0.3f, Y), new Vector3(2.8f, 0.6f, 1.8f));
                    CenterThings++;
                }
                X = 900f; Y = 798f;
                if (Free(X, Y, 1.3f))
                {
                    float y = Surf(X, Y);
                    foreach (float s in new[] { -1.2f, 1.2f }) Solid(k.Wood, W(X + s, y + 0.35f, Y), new Vector3(0.1f, 0.7f, 1f), 0f, J(Timber));
                    Box(k.Wood, W(X, y + 0.62f, Y - 0.3f), new Vector3(2.5f, 0.06f, 0.06f), 0f, J(Timber));
                    Box(k.Wood, W(X, y + 0.62f, Y + 0.3f), new Vector3(2.5f, 0.06f, 0.06f), 0f, J(Timber));
                    for (int i = 0; i < 5; i++) BoxP(k.Plaster, W(X - 1f + i * 0.5f, y + 0.6f, Y), new Vector3(0.36f, 0.36f, 1.1f), Quaternion.Euler(8f, 0f, 0f), J(JugClay, 0.06f));
                    for (int i = 0; i < 4; i++) Amphora(W(X - 0.9f + i * 0.6f, y, Y + 1f), R(0.95f, 1.1f), J(JugDark));
                    CenterThings++;
                }
                X = 900f; Y = 822f;
                if (Free(X, Y, 1.3f))
                {
                    float y = Surf(X, Y);
                    foreach (float s in new[] { -1.3f, 1.3f }) Solid(k.Wood, W(X + s, y + 1f, Y), new Vector3(0.12f, 2f, 0.12f), 0f, J(Timber));
                    Box(k.Wood, W(X, y + 1.95f, Y), new Vector3(2.8f, 0.08f, 0.08f), 0f, J(Timber));
                    Color[] cl = { new Color(0.75f, 0.3f, 0.22f), new Color(0.3f, 0.38f, 0.58f), new Color(0.82f, 0.66f, 0.3f), new Color(0.92f, 0.9f, 0.84f), new Color(0.5f, 0.3f, 0.5f) };
                    for (int i = 0; i < 5; i++) Box(k.Cloth, W(X - 1f + i * 0.5f, y + 1.35f, Y + R(-0.04f, 0.04f)), new Vector3(0.44f, 1.15f, 0.03f), 0f, J(cl[i], 0.05f));
                    for (int i = 0; i < 3; i++) Box(k.Cloth, W(X - 0.6f + i * 0.6f, y + 0.12f + i * 0.0f, Y + 0.9f), new Vector3(0.5f, 0.22f, 0.4f), R(-10f, 10f), J(cl[(i + 2) % 5], 0.05f));
                    CenterThings++;
                }
                Cart(902f, 846f, 0f);
            }
            Debug.Log($"[TEB] more in the agora and the market: {CenterThings} things");
        }
    }
}
