using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// Where the carts stop by Ismenias' tavern (north of the way from its door to the street): a long stone trough the
    /// horses and mules drink at, buckets by it; a cart unhitched with a wheel off, its axle on a stack of blocks, the wheel
    /// leant on the trough's end and the wheelwright at it; a lean-to against the market's back with spare wheels, coils of
    /// rope, harness hung on pegs, a bench with tools, bales of hay stacked. The way to the street and the door left clear.
    /// </summary>
    public static partial class ThebesCity
    {
        static void CartStop()
        {
            Color timber = Timber * 1.1f, leather = new Color(0.36f, 0.24f, 0.15f), straw = new Color(0.82f, 0.72f, 0.45f);
            Vector3 P(float x, float y, float up = 0f) => W(x, G(x, y) + up, y);

            // ---- the trough: a long basin of stone, the water in it; a spout from a post at one end, buckets
            {
                const float X0 = 940.6f, X1 = 946.6f, Y = 606.4f;
                float g = Span((X0 + X1) * 0.5f, Y, 3.2f, 0.6f).y;
                float cx = (X0 + X1) * 0.5f, len = X1 - X0;
                Color stone = J(WallStone * 0.95f, 0.02f);
                Solid(k.Stone, W(cx, g + 0.06f, Y), new Vector3(len + 0.2f, 0.12f, 1.05f), 0f, J(WallStone * 0.8f));
                foreach (float s in new[] { -1f, 1f })
                {
                    Box(k.Stone, W(cx, g + 0.42f, Y + s * 0.4f), new Vector3(len, 0.6f, 0.16f), 0f, stone);
                    Box(k.Stone, W(cx + s * (len * 0.5f - 0.08f), g + 0.42f, Y), new Vector3(0.16f, 0.6f, 0.64f), 0f, stone);
                }
                Box(k.Stone, W(cx, g + 0.17f, Y), new Vector3(len - 0.2f, 0.1f, 0.66f), 0f, stone * 0.8f);
                Box(k.Plaster, W(cx, g + 0.62f, Y), new Vector3(len - 0.3f, 0.03f, 0.64f), 0f, new Color(0.3f, 0.42f, 0.44f)); // the water
                Box(k.Stone, W(cx, g + 0.745f, Y), new Vector3(len + 0.04f, 0.05f, 0.98f), 0f, J(WallStone * 1.05f)); // (the rim, open in the middle)
                Box(k.Plaster, W(cx, g + 0.75f, Y), new Vector3(len - 0.32f, 0.06f, 0.66f), 0f, new Color(0.3f, 0.42f, 0.44f));
                Col(W(cx, g + 0.38f, Y), new Vector3(len + 0.2f, 0.76f, 1.05f));
                // the spout: a post of stone at the east end, a lion's mouth of bronze, the water falling
                Solid(k.Stone, W(X1 + 0.35f, g + 0.75f, Y), new Vector3(0.45f, 1.5f, 0.55f), 0f, J(WallStone * 1.05f));
                Box(k.Iron, W(X1 + 0.08f, g + 1.05f, Y), new Vector3(0.14f, 0.12f, 0.16f), 0f, J(Bronze));
                Box(k.Plaster, W(X1 - 0.05f, g + 0.88f, Y), new Vector3(0.05f, 0.3f, 0.05f), 0f, new Color(0.55f, 0.66f, 0.68f));
                foreach (var (x, y) in new[] { (939.9f, 607.3f), (940.2f, 605.6f), (947.6f, 605.5f) })
                    Lathe(k.Wood, P(x, y), 0.38f, new[] { 0f, 0f, 0.44f, 0f, 0.52f, 1f, 0f, 0.95f }, J(Timber * 0.9f), 8);
                // a post with rings to tie the beasts to, each side of the trough
                foreach (float x in new[] { X0 - 1.2f, X1 + 1.3f })
                {
                    Solid(k.Wood, P(x, Y + 0.9f, 0.6f), new Vector3(0.18f, 1.2f, 0.18f), 0f, J(Timber * 0.8f));
                    Box(k.Iron, P(x, Y + 0.79f, 1f), new Vector3(0.14f, 0.14f, 0.03f), 45f, J(Iron * 1.4f));
                }
            }

            // ---- the cart with a wheel off: its axle on blocks, the shafts down on the ground, sacks still in it
            {
                const float CX = 949.6f, CY = 600.4f, Yaw = 75f;
                var f = new Frame(CX, CY, Yaw, Span(CX, CY, 1.6f, 1.6f, Yaw).y);
                var tilt = Quaternion.Euler(0f, Yaw, 0f) * Quaternion.Euler(-3f, 0f, 6f); // (down a little toward the shafts and the missing wheel)
                Vector3 bed = f.At(0f, 0.95f, 0f);
                BoxP(k.Wood, bed, new Vector3(1.5f, 0.1f, 2.6f), tilt, J(timber));
                foreach (float s in new[] { -1f, 1f })
                {
                    BoxP(k.Wood, bed + tilt * new Vector3(s * 0.72f, 0.25f, 0f), new Vector3(0.06f, 0.42f, 2.6f), tilt, J(timber * 0.9f));
                    BoxP(k.Wood, bed + tilt * new Vector3(0f, 0.25f, s * 1.27f), new Vector3(1.5f, 0.42f, 0.06f), tilt, J(timber * 0.9f));
                }
                // the shafts from the front of the bed down to the ground
                foreach (float s in new[] { -0.45f, 0.45f })
                {
                    Vector3 a = bed + tilt * new Vector3(s, -0.08f, 1.2f), b = f.At(s * 1.1f, 0.05f, 3.6f), d = b - a;
                    BoxP(k.Wood, (a + b) * 0.5f, new Vector3(0.09f, 0.09f, d.magnitude), Quaternion.LookRotation(d.normalized, Vector3.up), J(Timber * 0.85f));
                }
                // the axle, the wheel on, the stub on a stack of blocks
                BoxP(k.Iron, bed + tilt * new Vector3(0f, -0.4f, -0.1f), new Vector3(1.9f, 0.09f, 0.09f), tilt, J(Iron * 1.3f));
                Wheel(bed + tilt * new Vector3(0.88f, -0.4f, -0.1f), tilt, 0.52f);
                for (int i = 0; i < 3; i++) Box(k.Wood, f.At(-0.9f, 0.13f + i * 0.17f, -0.1f), new Vector3(0.36f, 0.16f, 0.42f), Yaw + (i % 2) * 90f, J(Timber * 0.75f, 0.06f));
                Col(f.At(0f, 0.75f, 0.2f), new Vector3(1.6f, 1.5f, 3f), Yaw);
                // what it carries: sacks, an amphora on its side
                Sack(bed + tilt * new Vector3(-0.3f, 0.05f, -0.6f), 0.6f); Sack(bed + tilt * new Vector3(0.3f, 0.05f, -0.3f), 0.55f);
                // the wheel taken off, leant on the trough's end; a mallet and a new spoke on the ground
                Wheel(P(947.75f, 604.4f, 0.55f), Quaternion.Euler(0f, 90f, -12f), 0.52f);
                Box(k.Wood, P(948.6f, 602.6f, 0.06f), new Vector3(0.1f, 0.1f, 0.45f), 30f, J(Timber));
                Box(k.Wood, P(948.8f, 602.9f, 0.05f), new Vector3(0.05f, 0.05f, 0.5f), 80f, J(timber * 1.1f));
                FMark(f, "carter0", -1.6f, -0.3f, 1f, 0f, 0.05f);
            }

            // ---- the lean-to against the back of the market's row: its posts, a roof sloping, a back of planks
            {
                const float X0 = 937.8f, X1 = 946.2f, YB = 594.3f, YF = 597.6f;
                float g = Span((X0 + X1) * 0.5f, (YB + YF) * 0.5f, 4.4f, 2f).y;
                float hb = 2.5f, hf = 2.1f, cx = (X0 + X1) * 0.5f;
                foreach (float x in new[] { X0, cx, X1 })
                {
                    Solid(k.Wood, W(x, g + hb * 0.5f, YB), new Vector3(0.16f, hb, 0.16f), 0f, J(Timber * 0.8f));
                    Solid(k.Wood, W(x, g + hf * 0.5f, YF), new Vector3(0.16f, hf, 0.16f), 0f, J(Timber * 0.8f));
                }
                Solid(k.Wood, W(cx, g + hb * 0.5f, YB - 0.1f), new Vector3(X1 - X0 + 0.2f, hb, 0.06f), 0f, J(Timber * 0.95f));
                for (float x = X0 + 0.25f; x < X1; x += 0.25f) Box(k.Dark, W(x, g + hb * 0.5f, YB - 0.06f), new Vector3(0.02f, hb - 0.1f, 0.01f), 0f, new Color(0.25f, 0.19f, 0.13f));
                float slope = Mathf.Atan2(hb - hf, YF - YB) * Mathf.Rad2Deg;
                BoxP(k.Wood, W(cx, g + (hb + hf) * 0.5f + 0.08f, (YB + YF) * 0.5f + 0.15f), new Vector3(X1 - X0 + 0.6f, 0.07f, YF - YB + 0.8f), Quaternion.Euler(-slope, 0f, 0f), J(Timber * 1.05f));
                // spare wheels leant on its back
                for (int i = 0; i < 3; i++) Wheel(W(X0 + 0.9f + i * 0.28f, g + 0.53f, YB + 0.18f + i * 0.08f), Quaternion.Euler(8f + i * 3f, 0f, 0f) * Quaternion.Euler(0f, 90f, 0f), 0.5f);
                // harness and halters hung on pegs, coils of rope
                for (int i = 0; i < 4; i++)
                {
                    float x = 941.2f + i * 0.55f;
                    Box(k.Wood, W(x, g + 1.75f, YB + 0.05f), new Vector3(0.05f, 0.05f, 0.18f), 0f, J(Timber));
                    Box(k.Cloth, W(x, g + 1.4f, YB + 0.1f), new Vector3(0.3f, 0.65f, 0.05f), 0f, J(leather, 0.1f));
                    if (i % 2 == 0) Box(k.Iron, W(x, g + 1.12f, YB + 0.13f), new Vector3(0.18f, 0.05f, 0.04f), 0f, J(Iron * 1.5f));
                }
                foreach (var (x, y, h) in new[] { (943.9f, 595f, 0f), (944.5f, 595.1f, 0f), (944.2f, 595.05f, 0.13f) })
                    Lathe(k.Cloth, W(x, g + h, y), 0.12f, new[] { 0.2f, 0f, 0.3f, 0f, 0.3f, 1f, 0.2f, 1f, 0.2f, 0f }, J(new Color(0.66f, 0.56f, 0.38f)), 10);
                // the bench, tools on it, a spoke being shaped
                Solid(k.Wood, W(945.2f, g + 0.42f, 596.3f), new Vector3(1.6f, 0.84f, 0.6f), 0f, J(Timber * 1.15f));
                for (int i = 0; i < 3; i++) Box(k.Iron, W(944.7f + i * 0.4f, g + 0.86f, 596.25f + R(-0.1f, 0.1f)), new Vector3(0.06f, 0.04f, 0.32f), R(-20f, 20f), J(Iron * 1.5f));
                Box(k.Wood, W(945.3f, g + 0.88f, 596.45f), new Vector3(0.6f, 0.06f, 0.07f), 5f, J(timber * 1.15f));
                // hay: bales stacked under the roof's west end and two outside, a heap loose
                for (int l = 0; l < 3; l++)
                    for (int i = 0; i < 3 - l; i++)
                        Box(k.Cloth, W(939f + i * 0.92f + l * 0.46f, g + 0.22f + l * 0.44f, 595.9f), new Vector3(0.9f, 0.44f, 0.55f), R(-3f, 3f), J(straw, 0.06f));
                Col(W(939.9f, g + 0.66f, 595.9f), new Vector3(2.8f, 1.32f, 0.6f));
                foreach (var (x, y) in new[] { (937f, 599.2f), (937.6f, 600.2f) }) Solid(k.Cloth, P(x, y, 0.22f), new Vector3(0.9f, 0.44f, 0.55f), R(-30f, 30f), J(straw, 0.06f));
                Mound(P(938.9f, 600.8f, -0.02f), 0.8f, 0.35f, J(straw * 0.95f));
            }
        }

        /// <summary>A cart's wheel: the rim in pieces, eight spokes, the hub; its axle along the rotation's local x.</summary>
        static void Wheel(Vector3 hub, Quaternion q, float r)
        {
            Color rim = J(Timber * 0.9f, 0.04f), iron = J(Iron * 1.3f);
            const int seg = 12;
            for (int i = 0; i < seg; i++)
            {
                var rq = q * Quaternion.Euler((i + 0.5f) * 360f / seg, 0f, 0f);
                float chord = 2f * r * Mathf.Sin(Mathf.PI / seg) + 0.02f;
                BoxP(k.Wood, hub + rq * new Vector3(0f, r, 0f), new Vector3(0.1f, 0.09f, chord), rq, rim);
                BoxP(k.Iron, hub + rq * new Vector3(0f, r + 0.05f, 0f), new Vector3(0.11f, 0.02f, chord), rq, iron);
                if (i % 3 == 0) { var sq = q * Quaternion.Euler(i * 360f / seg + 15f, 0f, 0f); BoxP(k.Wood, hub + sq * new Vector3(0f, r * 0.5f, 0f), new Vector3(0.05f, r, 0.05f), sq, rim); }
                if (i % 3 == 0) { var sq = q * Quaternion.Euler(i * 360f / seg + 195f, 0f, 0f); BoxP(k.Wood, hub + sq * new Vector3(0f, r * 0.5f, 0f), new Vector3(0.05f, r, 0.05f), sq, rim); }
            }
            BoxP(k.Wood, hub, new Vector3(0.24f, 0.16f, 0.16f), q, J(Timber * 0.7f));
        }
    }
}
