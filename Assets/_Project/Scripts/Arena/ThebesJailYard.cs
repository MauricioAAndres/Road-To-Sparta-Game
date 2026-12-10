using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The jail's yard: a high wall of dark stone round the jail (its coping, a pier every few metres, a band of iron
    /// spikes on top), the gate in the south wall in front of the jail's door (two piers with their torches, a lintel,
    /// the heavy doors of planks and iron open inward), and in the yard a well, a trough, a bench for the guards, a pile of
    /// chains and the stocks. The ground inside trodden darker. The jail's mark (where one is thrown out, where the carts
    /// stop) and its guards outside the gate.
    /// </summary>
    public static partial class ThebesCity
    {
        /// <summary>Grass the city lays by itself (under what the map's painter laid): painted with the map's floors.</summary>
        static readonly System.Collections.Generic.List<ThebesMapFile.Stroke> CityGreen = new System.Collections.Generic.List<ThebesMapFile.Stroke>();

        static void Grass(float r, params float[] xy)
        {
            var pts = new System.Collections.Generic.List<Vector2>();
            for (int i = 0; i + 1 < xy.Length; i += 2) pts.Add(new Vector2(xy[i], xy[i + 1]));
            CityGreen.Add(new ThebesMapFile.Stroke { kind = "pasto", r = r, pts = pts });
        }

        /// <summary>Green round the jail's wall, between it and the streets and squares: grass, trees in a row, bushes and
        /// flowers at the wall's foot (the way to the gate and the guards there left clear).</summary>
        static void JailGreen(float X0, float Y0, float X1, float Y1, float gateX)
        {
            // the grass: a strip along each side
            Grass(2.1f, X0 + 2f, Y1 + 4.2f, gateX - 6f, Y1 + 3.9f);
            Grass(1.3f, gateX + 6f, Y1 + 3.2f, X1 - 10f, Y1 + 2.4f);
            Grass(2.4f, X0 - 4.4f, Y0 + 3f, X0 - 4.4f, Y1 - 2f);
            Grass(2.8f, X1 + 7.5f, Y0 + 3f, X1 + 7.5f, Y1 - 3f);
            Grass(1.5f, X0 + 2f, Y0 - 2.8f, X1 - 2f, Y0 - 2.8f);
            // trees in a row: cypresses along the street, olives and pines on the sides
            for (float x = X0 + 5f; x < gateX - 7f; x += 7f) Model("cypress_tree", x + R(-0.4f, 0.4f), Y1 + 4.3f, R(6f, 7.5f), R(0f, 360f));
            for (float y = Y0 + 7f; y < Y1 - 4f; y += 8.5f) Model(R(0f, 1f) < 0.5f ? "olive_tree" : "pine_tree", X0 - 4.4f + R(-0.5f, 0.5f), y + R(-0.8f, 0.8f), R(4.5f, 7.5f), R(0f, 360f));
            for (float y = Y0 + 6f; y < Y1 - 4f; y += 9f) Model(R(0f, 1f) < 0.5f ? "oak_tree" : "olive_tree", X1 + 7.5f + R(-0.6f, 0.6f), y + R(-0.8f, 0.8f), R(4.5f, 7f), R(0f, 360f));
            // bushes and flowers at the wall's foot, all round (not before the gate)
            void Foot(float ax, float ay, float bx, float by, float ox, float oy)
            {
                float len = Mathf.Max(Mathf.Abs(bx - ax), Mathf.Abs(by - ay));
                for (float t = 2f; t < len - 1f; t += R(2.2f, 3.6f))
                {
                    float x = Mathf.Lerp(ax, bx, t / len) + ox, y = Mathf.Lerp(ay, by, t / len) + oy;
                    if (Mathf.Abs(x - gateX) < 6.5f && y > Y1) continue;
                    float r = R(0f, 1f);
                    if (r < 0.55f) Model("greek_bush", x, y, R(0.9f, 1.3f), R(0f, 360f));
                    else if (r < 0.85f) Model("flowers", x, y, R(0.45f, 0.6f), R(0f, 360f));
                    else Model("grass_tuft", x, y, R(0.4f, 0.6f), R(0f, 360f));
                }
            }
            Foot(X0, Y1, X1, Y1, 0f, 1.35f);
            Foot(X0, Y0, X0, Y1, -1.35f, 0f);
            Foot(X1, Y0, X1, Y1, 1.35f, 0f);
            Foot(X0, Y0, X1, Y0, 0f, -1.35f);
        }

        static void JailYard(float X0, float Y0, float X1, float Y1, float gateX)
        {
            JailGreen(X0, Y0, X1, Y1, gateX);
            const float tall = 5f, thick = 0.8f, gateHalf = 2.2f;
            Color stone = new Color(0.47f, 0.44f, 0.4f), cap = new Color(0.55f, 0.52f, 0.47f);
            // a run of wall: pieces of ~4 m each standing on its own ground, a pier at each joint, coping, spikes
            void Run(float ax, float ay, float bx, float by)
            {
                Vector2 a = new Vector2(ax, ay), b = new Vector2(bx, by);
                float len = Vector2.Distance(a, b); if (len < 0.2f) return;
                int n = Mathf.Max(1, Mathf.CeilToInt(len / 4f));
                Vector2 d = (b - a) / len;
                float yaw = Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg + 90f; // (local x along the run)
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = Vector2.Lerp(a, b, i / (float)n), q = Vector2.Lerp(a, b, (i + 1) / (float)n), m = (p + q) * 0.5f;
                    float l = Vector2.Distance(p, q);
                    float lo = Mathf.Min(Mathf.Min(G(p.x, p.y), G(q.x, q.y)), G(m.x, m.y)) - 0.6f, top = Mathf.Max(G(p.x, p.y), G(q.x, q.y)) + tall;
                    Solid(k.Stone, W(m.x, (lo + top) * 0.5f, m.y), new Vector3(l + 0.02f, top - lo, thick), yaw, J(stone, 0.03f));
                    Box(k.Stone, W(m.x, top + 0.1f, m.y), new Vector3(l + 0.04f, 0.2f, thick + 0.25f), yaw, J(cap, 0.02f));
                    // spikes along the top
                    for (float s = -l * 0.5f + 0.3f; s < l * 0.5f; s += 0.45f)
                    {
                        Vector3 c = W(m.x + d.x * s, top + 0.38f, m.y + d.y * s);
                        Box(k.Iron, c, new Vector3(0.04f, 0.36f, 0.04f), yaw, J(Iron * 1.2f));
                    }
                    Box(k.Iron, W(m.x, top + 0.25f, m.y), new Vector3(l, 0.04f, 0.05f), yaw, J(Iron * 1.2f));
                    // the pier at its start
                    float pl = G(p.x, p.y) - 0.6f, pt = G(p.x, p.y) + tall + 0.35f;
                    Solid(k.Stone, W(p.x, (pl + pt) * 0.5f, p.y), new Vector3(1.1f, pt - pl, thick + 0.5f), yaw, J(stone * 0.92f, 0.03f));
                    Box(k.Stone, W(p.x, pt + 0.12f, p.y), new Vector3(1.3f, 0.24f, thick + 0.7f), yaw, J(cap, 0.02f));
                }
                { float pl = G(b.x, b.y) - 0.6f, pt = G(b.x, b.y) + tall + 0.35f; Solid(k.Stone, W(b.x, (pl + pt) * 0.5f, b.y), new Vector3(1.1f, pt - pl, thick + 0.5f), yaw, J(stone * 0.92f, 0.03f)); Box(k.Stone, W(b.x, pt + 0.12f, b.y), new Vector3(1.3f, 0.24f, thick + 0.7f), yaw, J(cap, 0.02f)); }
            }
            Run(X0, Y0, X1, Y0);                     // north
            Run(X0, Y0, X0, Y1); Run(X1, Y0, X1, Y1); // west, east
            Run(X0, Y1, gateX - gateHalf - 0.9f, Y1); Run(gateX + gateHalf + 0.9f, Y1, X1, Y1); // south, round the gate

            // the gate: two tall piers, the lintel over, a torch on each pier outside, the doors open inward
            {
                float g = G(gateX, Y1), top = g + tall + 1.4f;
                foreach (float s in new[] { -1f, 1f })
                {
                    float x = gateX + s * (gateHalf + 0.5f);
                    Solid(k.Stone, W(x, (g - 0.6f + top) * 0.5f, Y1), new Vector3(1.6f, top - g + 0.6f, 1.8f), 0f, J(stone * 0.9f, 0.02f));
                    Box(k.Stone, W(x, top + 0.15f, Y1), new Vector3(1.9f, 0.3f, 2.1f), 0f, J(cap));
                    WallTorch(k, W(x, g + 3f, Y1 + 0.92f), 180f);
                    // the door, swung in against the inside of the wall, its iron bands
                    float hx = gateX + s * gateHalf, dx = s * -0.06f;
                    Vector3 c = W(hx + dx - s * 0.06f, g + 1.7f, Y1 - gateHalf * 0.5f - 0.6f);
                    Solid(k.Wood, c, new Vector3(0.12f, 3.4f, gateHalf), 0f, J(Door * 0.75f));
                    for (int i = 0; i < 3; i++) Box(k.Iron, c + new Vector3(-s * 0.07f, -1.2f + i * 1.2f, 0f), new Vector3(0.02f, 0.12f, gateHalf + 0.02f), 0f, J(Iron * 1.2f));
                }
                Box(k.Stone, W(gateX, top - 0.6f, Y1), new Vector3(2f * gateHalf + 0.2f, 1.2f, 1.6f), 0f, J(stone * 0.95f, 0.02f));
                Box(k.Iron, W(gateX, top - 0.6f, Y1 + 0.82f), new Vector3(1.1f, 0.6f, 0.04f), 0f, J(Bronze)); // (a plaque of bronze)
                // the threshold of big stones, the floor of the passage
                Box(k.Stone, W(gateX, g + 0.03f, Y1), new Vector3(2f * gateHalf, 0.1f, 1.8f), 0f, J(WallStone * 0.85f));
            }

            // in the yard: a well, a trough, the guards' bench and table, chains heaped, the stocks
            {
                Model("well_small", X0 + 6f, Y0 + 6f, 1f, 0f);
                Lathe(k.Wood, W(X0 + 7.2f, G(X0 + 7.2f, Y0 + 5f), Y0 + 5f), 0.4f, new[] { 0f, 0f, 0.42f, 0f, 0.5f, 1f, 0f, 0.95f }, J(Timber * 0.9f), 8);
                float tx = X1 - 7f, ty = Y0 + 4f, tg = G(tx, ty);
                Solid(k.Stone, W(tx, tg + 0.35f, ty), new Vector3(3f, 0.7f, 0.8f), 0f, J(stone));
                Box(k.Plaster, W(tx, tg + 0.66f, ty), new Vector3(2.7f, 0.03f, 0.55f), 0f, new Color(0.3f, 0.4f, 0.42f));
                // the guards' corner by the gate (inside, west of it): a bench against the wall, a table, a jug, dice
                float bx = gateX - 7f, by = Y1 - 1.1f, bg = G(bx, by);
                Solid(k.Stone, W(bx, bg + 0.23f, by), new Vector3(2.6f, 0.46f, 0.5f), 0f, J(cap));
                YardTable(W(bx, bg, by - 1.6f), 1.6f, 0.8f);
                Lathe(k.Plaster, W(bx - 0.4f, bg + 0.76f, by - 1.6f), 0.36f, JugShape, J(JugClay));
                Box(k.Plaster, W(bx + 0.3f, bg + 0.79f, by - 1.55f), new Vector3(0.05f, 0.05f, 0.05f), 20f, new Color(0.92f, 0.9f, 0.84f));
                Box(k.Plaster, W(bx + 0.4f, bg + 0.79f, by - 1.7f), new Vector3(0.05f, 0.05f, 0.05f), 50f, new Color(0.92f, 0.9f, 0.84f));
                // spears leant on the wall by the bench
                for (int i = 0; i < 3; i++) BoxP(k.Wood, W(bx + 1.8f + i * 0.25f, bg + 1.3f, Y1 - 0.65f), new Vector3(0.05f, 2.6f, 0.05f), Quaternion.Euler(10f, 0f, 0f), J(Timber));
                // the stocks: two posts, the beams with their holes, on the yard's east side
                float sx = X1 - 10f, sy = Y1 - 9f, sg = G(sx, sy);
                foreach (float s in new[] { -1f, 1f }) Solid(k.Wood, W(sx + s * 0.9f, sg + 0.5f, sy), new Vector3(0.18f, 1f, 0.18f), 0f, J(Timber * 0.75f));
                Box(k.Wood, W(sx, sg + 0.45f, sy), new Vector3(2f, 0.22f, 0.12f), 0f, J(Timber * 0.85f));
                Box(k.Wood, W(sx, sg + 0.68f, sy), new Vector3(2f, 0.22f, 0.12f), 0f, J(Timber * 0.85f));
                for (int i = 0; i < 3; i++) Box(k.Dark, W(sx - 0.55f + i * 0.55f, sg + 0.565f, sy + 0.065f), new Vector3(0.12f, 0.12f, 0.02f), 0f, new Color(0.1f, 0.08f, 0.07f));
                // chains in a heap by the jail's wall, an iron ring in the wall
                for (int i = 0; i < 14; i++) Box(k.Iron, W(sx + 4f + R(-0.4f, 0.4f), sg + R(0.03f, 0.15f), sy - 4f + R(-0.3f, 0.3f)), new Vector3(0.1f, 0.04f, 0.06f), R(0f, 180f), J(Iron * 1.1f, 0.05f));
                // the ground trodden by the walls and from the gate to the door
                Box(k.Stone, W(gateX, G(gateX, Y1 - 3f) + 0.02f, Y1 - 3f), new Vector3(3.6f, 0.03f, 5f), 0f, J(new Color(0.42f, 0.38f, 0.32f)));
            }
        }
    }
}
