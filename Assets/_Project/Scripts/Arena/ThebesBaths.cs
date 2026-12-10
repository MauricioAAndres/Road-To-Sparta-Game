using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The public baths: a square of buildings round a court on a stone platform, 54 by 43 metres. The front to the north
    /// (to the street toward the market) closed, with small windows, and in its middle the entrance: a porch of four columns
    /// under a pediment, steps down to the street between two braziers on their piers, blue banners on the wall. Through
    /// the vestibule, the court paved with flagstones: the great pool in the middle (steps down into the water on its south
    /// side), two round basins with their spouts on the east, two statues on their plinths on the west, a cypress in each
    /// corner, pots of plants, braziers. Round the court, colonnades: on the west and the east the dressing rooms (the
    /// cubbies in the wall for the clothes, benches below), at the back a deeper hall where they sit at tables and lie on the
    /// stone benches to be rubbed with oil. All under tiled roofs. Outside, grass between the walls and the streets, trees
    /// (cypresses before the front, olives and pines on the sides), bushes and flowers at the walls' foot.
    /// (Its own dice: the city's are thrown as many times as the old baths threw them.)
    /// </summary>
    public static partial class ThebesCity
    {
        public const float BathX0 = 866f, BathX1 = 920f, BathY0 = 897f, BathY1 = 940f;
        public static int BathThings;

        static void Baths()
        {
            for (int i = 0; i < 20; i++) R(0f, 1f); // (the old baths' twenty throws of the city's dice: the rest of the city as it was)
            var keep = rng; rng = new System.Random(623);
            try { BuildBaths(); } finally { rng = keep; }
        }

        static void BuildBaths()
        {
            BathThings = 0;
            const float X0 = BathX0, X1 = BathX1, Y0 = BathY0, Y1 = BathY1, X = (X0 + X1) * 0.5f, H = 6f, HF = 5.5f, T = 0.7f;
            const float PX0 = 881f, PX1 = 905f, PY0 = 909f, PY1 = 922f; // (the pool)
            const float CX0 = X0 + 7f, CX1 = X1 - 7f, CY0 = Y0 + 7f, CY1 = Y1 - 9f; // (the court)
            const float DX0 = 891f, DX1 = 895f; // (the doorway)
            var sp = Span(X, (Y0 + Y1) * 0.5f, (X1 - X0) * 0.5f + 1f, (Y1 - Y0) * 0.5f + 5f);
            float floor = sp.y + 0.35f, lo = sp.x - 1.2f;
            Color stone = J(WallStone * 1.02f, 0.02f), plaster = new Color(0.9f, 0.86f, 0.76f), marble = J(Marble, 0.02f), tile = J(Tile, 0.03f);
            Color blue = new Color(0.16f, 0.24f, 0.5f), white = new Color(0.92f, 0.9f, 0.84f), poolTile = new Color(0.36f, 0.6f, 0.66f);

            void SolidR(MeshBuilder b, float x0, float y0, float x1, float y1, float yb, float yt, Color c) =>
                Solid(b, W((x0 + x1) * 0.5f, (yb + yt) * 0.5f, (y0 + y1) * 0.5f), new Vector3(x1 - x0, yt - yb, y1 - y0), 0f, c);
            void BoxR(MeshBuilder b, float x0, float y0, float x1, float y1, float yb, float yt, Color c) =>
                Box(b, W((x0 + x1) * 0.5f, (yb + yt) * 0.5f, (y0 + y1) * 0.5f), new Vector3(x1 - x0, yt - yb, y1 - y0), 0f, c);
            void PaveR(float x0, float y0, float x1, float y1, float y, Color c)
            {
                int nx = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 4f)), ny = Mathf.Max(1, Mathf.CeilToInt((y1 - y0) / 4f)), s = k.Pave.VertexCount;
                for (int j = 0; j <= ny; j++)
                    for (int i = 0; i <= nx; i++)
                    {
                        float px = Mathf.Lerp(x0, x1, i / (float)nx), py = Mathf.Lerp(y0, y1, j / (float)ny);
                        k.Pave.Add(W(px, y, py), Vector3.up, new Vector2(px / 3f, py / 3f), J(c, 0.04f));
                    }
                for (int j = 0; j < ny; j++)
                    for (int i = 0; i < nx; i++) { int a = s + j * (nx + 1) + i; k.Pave.Quad(a, a + 1, a + nx + 2, a + nx + 1); }
            }

            // ---- the platform (a hole for the pool), its paving
            {
                float m = 0.4f;
                SolidR(k.Stone, X0 - m, Y0 - m, X1 + m, PY0, lo, floor, stone);
                SolidR(k.Stone, X0 - m, PY1, X1 + m, Y1 + m, lo, floor, stone);
                SolidR(k.Stone, X0 - m, PY0, PX0, PY1, lo, floor, stone);
                SolidR(k.Stone, PX1, PY0, X1 + m, PY1, lo, floor, stone);
                Color flags = new Color(0.86f, 0.82f, 0.74f);
                PaveR(X0, Y0, X1, PY0 - 0.45f, floor + 0.02f, flags);
                PaveR(X0, PY1 + 0.45f, X1, Y1, floor + 0.02f, flags);
                PaveR(X0, PY0 - 0.45f, PX0 - 0.45f, PY1 + 0.45f, floor + 0.02f, flags);
                PaveR(PX1 + 0.45f, PY0 - 0.45f, X1, PY1 + 0.45f, floor + 0.02f, flags);
                // a moulding round the platform's top
                // (not under the porch: its paving lies at the moulding's top, the two would fight)
                BoxR(k.Stone, X0 - m - 0.08f, Y0 - m - 0.08f, DX0 - 4.2f, Y0 - m + 0.1f, floor - 0.18f, floor + 0.02f, stone * 1.08f);
                BoxR(k.Stone, DX1 + 4.2f, Y0 - m - 0.08f, X1 + m + 0.08f, Y0 - m + 0.1f, floor - 0.18f, floor + 0.02f, stone * 1.08f);
            }

            // ---- the pool: its bottom, its walls of blue tiles, the water, a curb round, steps down into it on the south
            {
                SolidR(k.Stone, PX0, PY0, PX1, PY1, lo, floor - 1.05f, stone * 0.8f);
                BoxR(k.Plaster, PX0, PY0, PX1, PY1, floor - 1.06f, floor - 1.04f, poolTile * 0.85f);
                BoxR(k.Plaster, PX0, PY0, PX1, PY0 + 0.04f, floor - 1.05f, floor - 0.02f, poolTile);
                BoxR(k.Plaster, PX0, PY1 - 0.04f, PX1, PY1, floor - 1.05f, floor - 0.02f, poolTile);
                BoxR(k.Plaster, PX0, PY0, PX0 + 0.04f, PY1, floor - 1.05f, floor - 0.02f, poolTile);
                BoxR(k.Plaster, PX1 - 0.04f, PY0, PX1, PY1, floor - 1.05f, floor - 0.02f, poolTile);
                Color curb = marble * 0.96f;
                BoxR(k.Stone, PX0 - 0.45f, PY0 - 0.45f, PX1 + 0.45f, PY0, floor, floor + 0.2f, curb);
                BoxR(k.Stone, PX0 - 0.45f, PY1, PX1 + 0.45f, PY1 + 0.45f, floor, floor + 0.2f, curb);
                BoxR(k.Stone, PX0 - 0.45f, PY0, PX0, PY1, floor, floor + 0.2f, curb);
                BoxR(k.Stone, PX1, PY0, PX1 + 0.45f, PY1, floor, floor + 0.2f, curb);
                for (int i = 0; i < 3; i++)
                    SolidR(k.Stone, 888f, PY1 - 0.55f * (i + 1), 898f, PY1 - 0.55f * i, floor - 1.05f, floor - 0.28f - i * 0.25f, marble * (0.92f - i * 0.04f));
                var bw = new MeshBuilder();
                bw.AddBox(W((PX0 + PX1) * 0.5f, floor - 0.3f, (PY0 + PY1) * 0.5f), new Vector3(PX1 - PX0, 0.04f, PY1 - PY0), Quaternion.identity, new Color(0.2f, 0f, 0f, 0.4f));
                // the round basins on the east of the court: a stone ring, the water in it, a spout on a little column
                foreach (float by in new[] { 912.5f, 919f })
                {
                    float bx = 909f, r = 1.5f, bh = 0.6f;
                    Vector3 foot = W(bx, floor, by);
                    Lathe(k.Stone, foot, bh, new[] { r / bh + 0.2f, 0f, r / bh + 0.2f, 0.85f, r / bh + 0.35f, 0.9f, r / bh + 0.35f, 1f, r / bh, 1f }, marble);
                    Lathe(k.Stone, foot, bh, new[] { r / bh, 1f, r / bh, 0.3f, 0f, 0.3f }, marble * 0.85f, 14);
                    Lathe(bw, foot, bh, new[] { r / bh, 0.82f, 0f, 0.82f }, new Color(0.2f, 0f, 0f, 0.4f), 14);
                    Column(k.Stone, foot, 0.16f, 1.25f, marble);
                    Lathe(k.Stone, foot + Vector3.up * 1.2f, 0.25f, new[] { 0.4f, 0f, 2f, 0.6f, 2.2f, 1f, 1.8f, 1f }, marble * 0.95f);
                    Col(foot + Vector3.up * 0.3f, new Vector3(r * 2f + 0.4f, 0.6f, r * 2f + 0.4f));
                }
                Marks["baths_pool"] = W((PX0 + PX1) * 0.5f, floor, (PY0 + PY1) * 0.5f); Marks["baths_basin"] = W(909f, floor, 915.7f);
                PS2Spawn.Mesh(Root, "BathPool", bw.Build("teb_pool"), Vector3.zero, ThebesLand.WaterMat());
            }

            // ---- the walls round: the front's two closed blocks either side of the doorway, the back wall, the sides
            {
                SolidR(k.Plaster, X0, Y0, DX0, CY0, floor, floor + HF, plaster);
                SolidR(k.Plaster, DX1, Y0, X1, CY0, floor, floor + HF, plaster);
                SolidR(k.Plaster, DX0 - 0.01f, Y0, DX1 + 0.01f, Y0 + T, floor + 4.2f, floor + HF, plaster); // (over the doorway)
                SolidR(k.Plaster, X0, Y1 - T, X1, Y1, floor, floor + H, plaster);
                SolidR(k.Plaster, X0, CY0, X0 + T, Y1, floor, floor + H, plaster);
                SolidR(k.Plaster, X1 - T, CY0, X1, Y1, floor, floor + H, plaster);
                // the wall's foot, a darker band of stone all round outside
                BoxR(k.Stone, X0 - 0.06f, Y0 - 0.06f, DX0 - 0.45f, Y0 + 0.2f, floor, floor + 0.7f, stone * 0.85f); // (not across the doorway)
                BoxR(k.Stone, DX1 + 0.45f, Y0 - 0.06f, X1 + 0.06f, Y0 + 0.2f, floor, floor + 0.7f, stone * 0.85f);
                BoxR(k.Stone, X0 - 0.06f, Y1 - 0.2f, X1 + 0.06f, Y1 + 0.06f, floor, floor + 0.7f, stone * 0.85f);
                BoxR(k.Stone, X0 - 0.06f, Y0, X0 + 0.2f, Y1, floor, floor + 0.7f, stone * 0.85f);
                BoxR(k.Stone, X1 - 0.2f, Y0, X1 + 0.06f, Y1, floor, floor + 0.7f, stone * 0.85f);
                // small windows high in the walls outside, their frames
                void Window(float x, float y, bool alongX, float side)
                {
                    float wy = floor + (alongX && y < Y0 + 1f ? 3.6f : 4.2f);
                    Vector3 c = alongX ? W(x, wy, y + side * 0.02f) : W(x + side * 0.02f, wy, y);
                    Box(k.Dark, c, alongX ? new Vector3(0.6f, 0.8f, 0.04f) : new Vector3(0.04f, 0.8f, 0.6f), 0f, Hole);
                    Box(k.Wood, c + Vector3.down * 0.45f, alongX ? new Vector3(0.8f, 0.1f, 0.1f) : new Vector3(0.1f, 0.1f, 0.8f), 0f, J(Timber));
                    for (int b = -1; b <= 1; b += 2) Box(k.Iron, c, alongX ? new Vector3(0.04f, 0.8f, 0.06f) + Vector3.right * 0f : new Vector3(0.06f, 0.8f, 0.04f), 0f, Iron);
                }
                for (float x = X0 + 4f; x < X1 - 3f; x += 5f) { if (x > DX0 - 7f && x < DX1 + 7f) continue; Window(x, Y0, true, -1f); }
                for (float x = X0 + 4f; x < X1 - 3f; x += 6f) Window(x, Y1, true, 1f);
                for (float y = Y0 + 5f; y < Y1 - 3f; y += 6f) { Window(X0, y, false, -1f); Window(X1, y, false, 1f); }
            }

            // ---- the roofs: the front range, the back hall, the two sides
            Gable(k.Roof, W(X, floor + HF, Y0 + 3.5f), X1 - X0, 7f, 1.9f, 0f, tile);
            Gable(k.Roof, W(X, floor + H, CY1 + 4.5f), X1 - X0, 9f, 2.4f, 0f, tile * 0.97f);
            Gable(k.Roof, W(X0 + 3.5f, floor + H, (CY0 + CY1) * 0.5f), CY1 - CY0, 7f, 1.9f, 90f, tile * 1.02f);
            Gable(k.Roof, W(X1 - 3.5f, floor + H, (CY0 + CY1) * 0.5f), CY1 - CY0, 7f, 1.9f, 90f, tile * 1.02f);

            // ---- the colonnades round the court, the beams over them
            void Colonnade(float ax, float ay, float bx, float by, int n)
            {
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n, x = Mathf.Lerp(ax, bx, t), y = Mathf.Lerp(ay, by, t);
                    Column(k.Stone, W(x, floor, y), 0.3f, H - 0.75f, marble);
                    Col(W(x, floor + (H - 0.75f) * 0.5f, y), new Vector3(0.6f, H - 0.75f, 0.6f));
                }
                bool alongX = Mathf.Abs(bx - ax) > Mathf.Abs(by - ay);
                float len = Mathf.Max(Mathf.Abs(bx - ax), Mathf.Abs(by - ay)) + 0.8f;
                Box(k.Stone, W((ax + bx) * 0.5f, floor + H - 0.4f, (ay + by) * 0.5f), alongX ? new Vector3(len, 0.8f, 0.7f) : new Vector3(0.7f, 0.8f, len), 0f, marble * 0.95f);
                Box(k.Stone, W((ax + bx) * 0.5f, floor + H - 0.04f, (ay + by) * 0.5f), alongX ? new Vector3(len + 0.2f, 0.12f, 0.9f) : new Vector3(0.9f, 0.12f, len + 0.2f), 0f, marble);
            }
            Colonnade(CX0 - 0.35f, CY1 + 0.35f, CX1 + 0.35f, CY1 + 0.35f, 12);
            Colonnade(CX0 - 0.35f, CY0 + 0.6f, CX0 - 0.35f, CY1 - 2.6f, 7);
            Colonnade(CX1 + 0.35f, CY0 + 0.6f, CX1 + 0.35f, CY1 - 2.6f, 7);

            // ---- the entrance: the porch of four columns under its pediment, the steps, the braziers, the banners
            {
                float py = Y0 - 4.5f;
                SolidR(k.Stone, DX0 - 4.2f, py, DX1 + 4.2f, Y0, lo, floor, stone);
                PaveR(DX0 - 4.2f, py, DX1 + 4.2f, Y0, floor + 0.02f, new Color(0.88f, 0.84f, 0.76f));
                foreach (float cx in new[] { X - 4.6f, X - 1.6f, X + 1.6f, X + 4.6f })
                {
                    Column(k.Stone, W(cx, floor, py + 0.7f), 0.32f, 4.6f, marble);
                    Col(W(cx, floor + 2.3f, py + 0.7f), new Vector3(0.64f, 4.6f, 0.64f));
                }
                // the architrave and frieze, the pediment (a gable turned to face the street), its plaque
                BoxR(k.Stone, X - 5.4f, py + 0.2f, X + 5.4f, Y0 + 0.2f, floor + 4.6f, floor + 5.5f, marble * 0.97f);
                Gable(k.Roof, W(X, floor + 5.5f, (py + Y0) * 0.5f + 0.1f), Y0 - py + 1.2f, 10.8f, 2.1f, 90f, tile, 0.3f);
                Box(k.Iron, W(X, floor + 5.05f, py + 0.17f), new Vector3(3.6f, 0.55f, 0.05f), 0f, Bronze); // (the plaque: LOS BAÑOS)
                // the doorway's frame
                foreach (float s in new[] { -1f, 1f }) Solid(k.Stone, W(s < 0 ? DX0 - 0.2f : DX1 + 0.2f, floor + 2.1f, Y0 - 0.1f), new Vector3(0.4f, 4.2f, 0.5f), 0f, marble * 0.95f);
                Box(k.Stone, W(X, floor + 4.35f, Y0 - 0.1f), new Vector3(DX1 - DX0 + 0.9f, 0.3f, 0.55f), 0f, marble * 0.95f);
                // the steps down to the street
                float g = Mathf.Min(G(X - 5f, py - 1f), G(X + 5f, py - 1f)), rise = floor - g;
                int n = Mathf.Max(1, Mathf.CeilToInt(rise / 0.2f));
                for (int i = 0; i < n; i++)
                {
                    float top = floor - i * rise / n, y1 = py - i * 0.38f, y0 = y1 - 0.38f;
                    SolidR(k.Stone, DX0 - 4.2f - 0.3f * i, y0, DX1 + 4.2f + 0.3f * i, y1, lo, top, stone * (0.98f - i * 0.015f));
                }
                // the piers with their braziers either side of the steps, torches on the front wall
                foreach (float s in new[] { -1f, 1f })
                {
                    float bx = X + s * 8.6f, by = py - 0.6f, bg = G(bx, by);
                    SolidR(k.Stone, bx - 0.6f, by - 0.6f, bx + 0.6f, by + 0.6f, bg - 0.4f, floor + 0.9f, stone * 1.05f);
                    Box(k.Stone, W(bx, floor + 0.98f, by), new Vector3(1.4f, 0.16f, 1.4f), 0f, marble);
                    IndoorBrazier(new Frame(bx, by, 0f, floor + 1.06f), 0f, 0f, 13f);
                    WallTorch(k, W(X + s * 13f, floor + 3f, Y0 - 0.02f), 0f);
                }
                // the banners on the front wall either side of the porch, and on the court's side of the front
                void Banner(float x, float y, float face)
                {
                    float by = y + face * 0.04f;
                    // (each layer clear of the one under it: nothing shares a face)
                    Box(k.Wood, W(x, floor + 5f, by + face * 0.06f), new Vector3(1.4f, 0.08f, 0.08f), 0f, J(Timber));
                    Box(k.Cloth, W(x, floor + 3.55f, by), new Vector3(1.15f, 2.8f, 0.04f), 0f, blue);
                    foreach (float s in new[] { -1f, 1f }) Box(k.Cloth, W(x + s * 0.33f, floor + 1.97f, by), new Vector3(0.49f, 0.36f, 0.04f), 0f, blue); // (its tails)
                    Color gold = new Color(0.8f, 0.66f, 0.3f);
                    Box(k.Cloth, W(x, floor + 4.72f, by + face * 0.028f), new Vector3(1.15f, 0.09f, 0.012f), 0f, gold);
                    Box(k.Cloth, W(x, floor + 2.3f, by + face * 0.028f), new Vector3(1.15f, 0.09f, 0.012f), 0f, gold);
                    BoxP(k.Cloth, W(x, floor + 3.6f, by + face * 0.028f), new Vector3(0.5f, 0.5f, 0.012f), Quaternion.Euler(0f, 0f, 45f), white); // (the sign: a white lozenge, a blue one in it)
                    BoxP(k.Cloth, W(x, floor + 3.6f, by + face * 0.04f), new Vector3(0.2f, 0.2f, 0.012f), Quaternion.Euler(0f, 0f, 45f), blue);
                }
                Banner(X - 10.6f, Y0, -1f); Banner(X + 10.6f, Y0, -1f);
                Banner(X - 10f, CY0, 1f); Banner(X + 10f, CY0, 1f);
                Banner(X - 14f, Y1 - T, -1f); Banner(X + 14f, Y1 - T, -1f);
            }

            // ---- the court: statues on the west, cypresses in the corners, pots, braziers
            {
                foreach (var (sy, name, tall) in new[] { (912.5f, "statue_athena", 2.6f), (919f, "statue_apollo", 2.5f) })
                {
                    float sx = 877f;
                    SolidR(k.Stone, sx - 0.7f, sy - 0.7f, sx + 0.7f, sy + 0.7f, floor, floor + 1.1f, marble * 0.95f);
                    Box(k.Stone, W(sx, floor + 1.15f, sy), new Vector3(1.6f, 0.12f, 1.6f), 0f, marble);
                    Box(k.Stone, W(sx, floor + 0.08f, sy), new Vector3(1.7f, 0.16f, 1.7f), 0f, marble * 0.9f);
                    Model(name, sx, sy, tall, 0f, null, floor + 1.2f); // (turned east, to the pool: seen from the pool, at their faces)
                    Col(W(sx, floor + 1.2f + tall * 0.5f, sy), new Vector3(0.75f, tall, 0.75f)); // (one climbing the plinth does not walk into it)
                }
                foreach (var (cx, cy) in new[] { (CX0 + 2.4f, CY0 + 2.2f), (CX1 - 2.4f, CY0 + 2.2f), (CX0 + 2.4f, CY1 - 2.2f), (CX1 - 2.4f, CY1 - 2.2f) })
                {
                    Lathe(k.Stone, W(cx, floor, cy), 0.5f, new[] { 1.8f, 0f, 1.8f, 1f, 1.6f, 1f, 1.6f, 0.85f, 0f, 0.85f }, marble * 0.92f, 12);
                    Box(k.Dark, W(cx, floor + 0.44f, cy), new Vector3(1.4f, 0.02f, 1.4f), 45f, new Color(0.3f, 0.22f, 0.15f));
                    Model("cypress_tree", cx, cy, R(6.5f, 7.5f), R(0f, 360f), null, floor + 0.4f);
                    Col(W(cx, floor + 0.25f, cy), new Vector3(1.6f, 0.5f, 1.6f));
                }
                // pots with plants by the pool's corners and along the colonnades
                void Pot(float x, float y, float s)
                {
                    Lathe(k.Plaster, W(x, floor, y), 0.55f * s, new[] { 0.45f, 0f, 0.62f, 0.55f, 0.7f, 0.92f, 0.76f, 1f, 0.6f, 1f }, J(new Color(0.66f, 0.38f, 0.24f)));
                    Model(R(0f, 1f) < 0.6f ? "greek_bush" : "flowers", x, y, (R(0f, 1f) < 0.6f ? 0.9f : 0.55f) * s, R(0f, 360f), null, floor + 0.5f * s);
                    BathThings++;
                }
                foreach (var (x, y) in new[] { (PX0 - 1.2f, PY0 - 1.2f), (PX1 + 1.2f, PY0 - 1.2f), (PX0 - 1.2f, PY1 + 1.2f), (PX1 + 1.2f, PY1 + 1.2f) }) Pot(x, y, 1.1f);
                for (float x = CX0 + 6f; x < CX1 - 5f; x += 6.5f) { if (Mathf.Abs(x - X) < 3f) continue; Pot(x, CY1 + 1.3f, 0.9f); }
                IndoorBrazier(new Frame(X - 4.5f, CY0 + 1.6f, 0f, floor), 0f, 0f, 12f);
                IndoorBrazier(new Frame(X + 4.5f, CY0 + 1.6f, 0f, floor), 0f, 0f, 12f);
                Model("bronze_brazier", PX0 - 2.6f, (PY0 + PY1) * 0.5f, 1.3f, 0f, null, floor);
            }

            // ---- the dressing rooms on the west and the east: cubbies in the outer wall, a bench below, cloaks on pegs
            foreach (float s in new[] { -1f, 1f })
            {
                float wx = s < 0 ? X0 + T : X1 - T, face = -s; // (the inner face of the outer wall, facing the court)
                for (float y = CY0 + 1.2f; y < CY1 - 0.8f; y += 0.62f)
                    for (int r = 0; r < 3; r++)
                    {
                        Vector3 c = W(wx + face * 0.01f, floor + 1.35f + r * 0.5f, y);
                        Box(k.Dark, c, new Vector3(0.03f, 0.38f, 0.48f), 0f, new Color(0.2f, 0.16f, 0.12f));
                        float u = R(0f, 1f);
                        if (u < 0.35f) Box(k.Cloth, c + Vector3.down * 0.1f + W(0f, 0f, 0f) * 0f, new Vector3(0.05f, 0.14f, 0.36f), 0f, J(u < 0.12f ? white : u < 0.24f ? new Color(0.6f, 0.3f, 0.22f) : new Color(0.5f, 0.48f, 0.36f), 0.08f));
                    }
                Box(k.Wood, W(wx + face * 0.02f, floor + 2.7f, (CY0 + CY1) * 0.5f), new Vector3(0.05f, 0.06f, CY1 - CY0 - 1.6f), 0f, J(Timber));
                SolidR(k.Stone, s < 0 ? wx : wx - 0.55f, CY0 + 0.6f, s < 0 ? wx + 0.55f : wx, CY1 - 0.6f, floor, floor + 0.45f, marble * 0.9f);
                for (float y = CY0 + 2f; y < CY1 - 1f; y += 3.1f)
                    if (R(0f, 1f) < 0.6f) Box(k.Cloth, W(wx + face * 0.08f, floor + 2.15f, y), new Vector3(0.06f, 1.1f, 0.5f), 0f, J(R(0f, 1f) < 0.5f ? white : new Color(0.55f, 0.32f, 0.24f), 0.08f));
                WallTorch(k, W(wx, floor + 3.2f, (CY0 + CY1) * 0.5f), s < 0 ? -90f : 90f);
            }

            // ---- the back hall: tables and benches, the stone beds for the oil, jars of oil, towels on a rail
            {
                float ty = CY1 + 4.6f;
                foreach (float tx in new[] { X - 15f, X - 6f, X + 6f, X + 15f })
                {
                    YardTable(W(tx, floor, ty), 2.4f, 1f);
                    YardBench(W(tx, floor, ty - 1f), 2.4f); YardBench(W(tx, floor, ty + 1f), 2.4f);
                    Lathe(k.Plaster, W(tx - 0.5f, floor + 0.76f, ty), 0.34f, JugShape, J(JugClay));
                    for (int c = 0; c < 3; c++) Lathe(k.Plaster, W(tx + 0.2f + c * 0.3f, floor + 0.76f, ty + R(-0.25f, 0.25f)), 0.1f, new[] { 0.5f, 0f, 0.8f, 0.6f, 0.9f, 1f }, J(JugDark));
                    BathThings++;
                }
                foreach (float bx in new[] { X0 + 3.5f, X0 + 8f, X1 - 8f, X1 - 3.5f })
                {
                    float by = Y1 - T - 1.1f;
                    SolidR(k.Stone, bx - 1.1f, by - 0.4f, bx + 1.1f, by + 0.4f, floor, floor + 0.7f, marble * 0.92f);
                    Box(k.Cloth, W(bx + R(-0.2f, 0.2f), floor + 0.73f, by), new Vector3(1.6f, 0.04f, 0.7f), R(-4f, 4f), white);
                    Amphora(W(bx + 1.5f, floor, by + 0.2f), R(0.75f, 0.9f), J(JugClay));
                }
                Box(k.Wood, W(X, floor + 1.9f, Y1 - T - 0.1f), new Vector3(10f, 0.06f, 0.06f), 0f, J(Timber));
                for (float x = X - 4.6f; x < X + 4.8f; x += 0.75f)
                    if (R(0f, 1f) < 0.75f) Box(k.Cloth, W(x, floor + 1.45f, Y1 - T - 0.13f), new Vector3(0.55f, 0.9f, 0.03f), 0f, J(R(0f, 1f) < 0.7f ? white : new Color(0.62f, 0.66f, 0.72f), 0.06f));
                foreach (float x in new[] { X - 20f, X - 10f, X + 10f, X + 20f }) WallTorch(k, W(x, floor + 3f, Y1 - T), 0f);
            }

            // ---- outside: the grass, the trees, bushes and flowers at the walls' foot
            BathGreen(X0, Y0, X1, Y1, X);
            Mark("baths", X, Y0 - 9.5f);
            Debug.Log($"[TEB] the baths: floor {floor:0.0} over {sp.x:0.0}-{sp.y:0.0}, {BathThings} things");
        }

        static void BathGreen(float X0, float Y0, float X1, float Y1, float X)
        {
            Physics.SyncTransforms();
            bool Free(float x, float y, float r)
            {
                if (ThebesMapFile.Props != null)
                    foreach (var p in ThebesMapFile.Props)
                        if (new Vector2(p.x - x, p.y - y).magnitude < r + ThebesMapFile.PropRadius(p) + 0.6f) return false; // (the map's things)
                if (ThebesGen.RoadDist(x, y, out _) < r + 0.8f) return false;
                return !Physics.CheckSphere(W(x, G(x, y) + r + 0.2f, y), r, ~0, QueryTriggerInteraction.Ignore);
            }
            void Tree(string kind, float x, float y, float tall, float r = 1f)
            {
                if (!Free(x, y, r)) return;
                Model(kind, x, y, tall, R(0f, 360f));
                BathThings++;
            }
            // the grass: before the front (not before the steps), down the sides, a wide band at the back
            Grass(1.6f, X0 - 1f, Y0 - 2.6f, X - 11f, Y0 - 2.6f);
            Grass(1.6f, X + 11f, Y0 - 2.6f, X1 + 1f, Y0 - 2.6f);
            Grass(2.6f, X0 - 4.2f, Y0 + 1f, X0 - 4.2f, Y1 + 2f);
            Grass(3.2f, X1 + 6f, Y0 + 3f, X1 + 6f, Y1 + 2f);
            Grass(4.5f, X0 - 2f, Y1 + 6f, X1 + 6f, Y1 + 6f);
            Grass(2.2f, X0 - 2f, Y1 + 12.5f, X1 + 12f, Y1 + 12.5f);
            // the trees: cypresses before the front, olives and pines down the west, olives and oaks down the east, a row
            // of cypresses along the back
            for (float x = X0 + 1.5f; x < X1; x += 6f) { if (Mathf.Abs(x - X) < 12f) continue; Tree("cypress_tree", x + R(-0.3f, 0.3f), Y0 - 2.8f, R(6f, 7.2f), 0.6f); }
            for (float y = Y0 + 4f; y < Y1; y += 8f) Tree(R(0f, 1f) < 0.5f ? "olive_tree" : "pine_tree", X0 - 4.4f + R(-0.4f, 0.4f), y + R(-0.8f, 0.8f), R(4.5f, 6.5f), 1.2f);
            for (float y = Y0 + 5f; y < Y1; y += 8.5f) Tree(R(0f, 1f) < 0.5f ? "olive_tree" : "oak_tree", X1 + 6f + R(-0.6f, 0.6f), y + R(-0.8f, 0.8f), R(4.5f, 6.5f), 1.4f);
            for (float x = X0 + 4f; x < X1 + 4f; x += 7f) Tree("cypress_tree", x + R(-0.4f, 0.4f), Y1 + 5.2f, R(6f, 7.5f), 0.6f);
            for (float x = X0 + 7.5f; x < X1 + 4f; x += 14f) Tree(R(0f, 1f) < 0.5f ? "olive_tree" : "oak_tree", x + R(-1f, 1f), Y1 + 9.5f, R(4.5f, 6f), 1.4f);
            // bushes and flowers at the walls' foot all round (not before the steps)
            void Foot(float ax, float ay, float bx, float by, float ox, float oy)
            {
                float len = Mathf.Max(Mathf.Abs(bx - ax), Mathf.Abs(by - ay));
                for (float t = 1.5f; t < len - 1f; t += R(2f, 3.4f))
                {
                    float x = Mathf.Lerp(ax, bx, t / len) + ox, y = Mathf.Lerp(ay, by, t / len) + oy;
                    if (Mathf.Abs(x - X) < 11f && y < Y0) continue;
                    if (!Free(x, y, 0.4f)) continue;
                    float r = R(0f, 1f);
                    if (r < 0.5f) Model("greek_bush", x, y, R(0.9f, 1.3f), R(0f, 360f));
                    else if (r < 0.85f) Model("flowers", x, y, R(0.45f, 0.6f), R(0f, 360f));
                    else Model("grass_tuft", x, y, R(0.4f, 0.6f), R(0f, 360f));
                    BathThings++;
                }
            }
            Foot(X0, Y0, X1, Y0, 0f, -1.3f);
            Foot(X0, Y1, X1, Y1, 0f, 1.3f);
            Foot(X0, Y0, X0, Y1, -1.3f, 0f);
            Foot(X1, Y0, X1, Y1, 1.3f, 0f);
        }
    }
}
