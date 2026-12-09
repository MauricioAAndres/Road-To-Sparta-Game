using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// A house going up beside Ismenias' tavern (between its yard and the alley): the footing laid, the stone walls rising in
    /// courses (the back one whole, the sides falling toward the front, the front only begun round the door), two posts and
    /// a beam inside for the floor above, a scaffold along one side with its ladder, shear legs with a block on the rope,
    /// what waits to go up (cut stones stacked, rubble, sand, the lime in its trough, beams, tiles), the builders' lean-to,
    /// a fence of stakes open toward the yard. Two builders work there ("build0", "build1").
    /// </summary>
    public static partial class ThebesCity
    {
        static void BuildingSite(float X, float Y)
        {
            const float Yaw = 270f, hw = 4f, hd = 5f, T = 0.5f; // (its front toward the yard, west)
            var sp = Span(X, Y, hw + 0.5f, hd + 0.5f, Yaw);
            float lo = sp.x - 0.5f, floor = sp.y + 0.15f;
            var g = new Frame(X, Y, Yaw, 0f);
            var f = new Frame(X, Y, Yaw, floor);
            Vector3 On(float x, float z, float up = 0f) { var p = g.Plan(x, z); return W(p.x, G(p.x, p.y) + up, p.y); }
            Color stone = WallStone * 1.02f, raw = new Color(0.66f, 0.6f, 0.52f);

            // the footing, the floor of beaten earth inside
            Solid(k.Stone, f.At(0f, (lo - floor) * 0.5f, 0f), new Vector3(2f * hw + 0.6f, floor - lo, 2f * hd + 0.6f), Yaw, J(stone * 0.85f));
            Box(k.Stone, f.At(0f, 0.01f, 0f), new Vector3(2f * hw - 0.4f, 0.02f, 2f * hd - 0.4f), Yaw, J(new Color(0.5f, 0.42f, 0.32f)));
            // the walls in courses: the back whole, the sides stepping down toward the front, the front low round the door
            Solid(k.Stone, f.At(0f, 1.3f, -hd + T * 0.5f), new Vector3(2f * hw, 2.6f, T), Yaw, J(stone, 0.02f));
            for (int i = 0; i < 9; i++)
            {
                float z0 = -hd + T + i * 1f, hA = Mathf.Max(0.8f, 2.6f - i * 0.22f), hB = Mathf.Max(0.35f, 1.9f - i * 0.2f);
                float l = Mathf.Min(1f, hd - T - z0 + T);
                Solid(k.Stone, f.At(-hw + T * 0.5f, hA * 0.5f, z0 + l * 0.5f), new Vector3(T, hA, l), Yaw, J(stone, 0.02f));
                Solid(k.Stone, f.At(hw - T * 0.5f, hB * 0.5f, z0 + l * 0.5f), new Vector3(T, hB, l), Yaw, J(stone, 0.02f));
            }
            Solid(k.Stone, f.At(-2.35f, 0.45f, hd - T * 0.5f), new Vector3(2.3f, 0.9f, T), Yaw, J(stone, 0.02f));
            Solid(k.Stone, f.At(2.35f, 0.3f, hd - T * 0.5f), new Vector3(2.3f, 0.6f, T), Yaw, J(stone, 0.02f));
            foreach (float s in new[] { -1f, 1f }) Box(k.Stone, f.At(s * 1.05f, 0.08f, hd - T * 0.5f), new Vector3(0.3f, 0.16f, T + 0.1f), Yaw, J(Marble * 0.9f)); // (the door's sill stones)
            // stones set on the top courses, waiting to be pushed in place; a start of the wall between the rooms
            Box(k.Stone, f.At(-hw + T * 0.5f, 2.6f - 4f * 0.22f + 0.2f, 0.6f), new Vector3(T, 0.4f, 0.7f), Yaw + 7f, J(raw));
            Box(k.Stone, f.At(hw - T * 0.5f, 1.9f - 2f * 0.2f + 0.2f, -2.3f), new Vector3(T, 0.4f, 0.6f), Yaw - 5f, J(raw));
            Solid(k.Stone, f.At(-2.2f, 0.35f, 0f), new Vector3(3.2f, 0.7f, 0.4f), Yaw, J(stone, 0.02f));
            // inside: two posts and a beam for the floor above, a few joists laid on the back wall
            foreach (float x in new[] { -1.6f, 1.6f }) Solid(k.Wood, f.At(x, 1.5f, -1.5f), new Vector3(0.2f, 3f, 0.2f), Yaw, J(Timber * 0.9f));
            Box(k.Wood, f.At(0f, 3.1f, -1.5f), new Vector3(2f * hw - 0.6f, 0.22f, 0.22f), Yaw, J(Timber * 0.85f));
            for (int i = 0; i < 4; i++) Box(k.Wood, f.At(-2.4f + i * 1.6f, 2.72f, -hd + 1.85f), new Vector3(0.16f, 0.16f, 2.7f), Yaw, J(Timber * 0.95f, 0.04f));

            // the scaffold along the west side: poles, a floor of planks, braces, a ladder up to it
            Color pole = J(Timber * 0.85f), plank = J(Timber * 1.15f);
            const float sx0 = -hw - 0.55f, sx1 = -hw - 1.35f;
            for (int i = 0; i < 4; i++) foreach (float x in new[] { sx0, sx1 }) Solid(k.Wood, f.At(x, 1.6f, -hd + 0.6f + i * 2.9f), new Vector3(0.11f, 3.2f, 0.11f), Yaw, pole);
            Solid(k.Wood, f.At((sx0 + sx1) * 0.5f, 1.7f, 0f), new Vector3(1f, 0.07f, 2f * hd - 0.6f), Yaw, plank);
            for (int i = 0; i < 4; i++) Box(k.Wood, f.At((sx0 + sx1) * 0.5f, 1.6f, -hd + 0.6f + i * 2.9f), new Vector3(1f, 0.1f, 0.1f), Yaw, pole);
            for (int i = 0; i < 3; i++) BoxP(k.Wood, f.At(sx1, 0.85f, -hd + 2.05f + i * 2.9f), new Vector3(0.06f, 0.06f, 3.3f), Quaternion.Euler(0f, Yaw, 0f) * Quaternion.Euler(-30f, 0f, 0f), pole);
            {
                Vector3 a = f.At(sx1 - 0.6f, 0f, hd - 0.6f), b = f.At(sx1 - 0.05f, 1.95f, hd - 0.6f), d = b - a; var q = Quaternion.LookRotation(d.normalized, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
                foreach (float s in new[] { -0.22f, 0.22f }) BoxP(k.Wood, (a + b) * 0.5f + f.Dir(0f, s), new Vector3(0.06f, d.magnitude, 0.06f), q, pole);
                for (int i = 1; i < 7; i++) Box(k.Wood, Vector3.Lerp(a, b, i / 7f), new Vector3(0.05f, 0.05f, 0.5f), Yaw, pole);
            }
            // on the planks: a basket of stones, a trowel's bucket
            Lathe(k.Wood, f.At((sx0 + sx1) * 0.5f, 1.74f, -1.5f), 0.32f, new[] { 0f, 0f, 0.5f, 0f, 0.6f, 1f, 0f, 1f }, J(Burlap * 0.9f), 8);
            Lathe(k.Wood, f.At((sx0 + sx1) * 0.5f, 1.74f, 1.8f), 0.3f, new[] { 0f, 0f, 0.45f, 0f, 0.55f, 1f, 0f, 0.92f }, J(Timber), 8);

            // the shear legs in front, by the door: three poles tied at the top, the rope, a block hanging on it
            {
                Vector3 top = On(2.3f, hd + 1.6f, 4.6f);
                foreach (var (x, z) in new[] { (1.1f, hd + 2.6f), (3.5f, hd + 2.6f), (2.3f, hd + 0.35f) })
                {
                    Vector3 b0 = On(x, z), d = top - b0; var q = Quaternion.LookRotation(d.normalized, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
                    BoxP(k.Wood, (b0 + top) * 0.5f, new Vector3(0.16f, d.magnitude + 0.3f, 0.16f), q, J(Timber * 0.85f));
                    Col(b0 + Vector3.up * 0.6f, new Vector3(0.25f, 1.2f, 0.25f));
                }
                Box(k.Dark, top + Vector3.down * 1.5f, new Vector3(0.04f, 3f, 0.04f), 0f, new Color(0.45f, 0.38f, 0.28f));
                Box(k.Stone, top + Vector3.down * 3.25f, new Vector3(0.9f, 0.5f, 0.6f), Yaw + 10f, J(raw));
                Box(k.Wood, top, new Vector3(0.3f, 0.3f, 0.3f), 0f, J(Timber * 0.7f));
            }

            // what waits behind (east): cut stones stacked, rubble, sand, the lime in its trough, beams, tiles
            for (int p = 0; p < 3; p++)
            {
                float x = -2.8f + p * 2.6f, z = -hd - 1.9f;
                for (int l = 0; l < 3 - (p % 2); l++)
                    for (int i = 0; i < 2 - (l == 2 ? 1 : 0); i++)
                        Box(k.Stone, On(x + (i - 0.5f) * 0.72f * (l == 2 ? 0f : 1f), z, 0.2f + l * 0.42f) , new Vector3(0.68f, 0.4f, 0.95f), Yaw + R(-4f, 4f), J(raw, 0.04f));
                Col(On(x, z, 0.6f), new Vector3(1.5f, 1.2f, 1.5f), Yaw);
            }
            Mound(On(-3.3f, -hd - 3.9f, -0.02f), 1.3f, 0.7f, J(stone * 0.85f));                     // rubble
            for (int i = 0; i < 10; i++) Box(k.Stone, On(-3.3f + R(-0.9f, 0.9f), -hd - 3.9f + R(-0.9f, 0.9f), R(0.1f, 0.45f)), new Vector3(R(0.2f, 0.35f), R(0.15f, 0.25f), R(0.2f, 0.35f)), R(0f, 360f), J(stone * 0.9f, 0.08f));
            Mound(On(0.2f, -hd - 3.9f, -0.02f), 1.2f, 0.6f, J(new Color(0.78f, 0.68f, 0.5f)));        // sand
            // the lime trough: a box of planks, the white in it, a hoe left across it
            {
                Vector3 c = On(3.2f, -hd - 3.7f);
                Solid(k.Wood, c + Vector3.up * 0.2f, new Vector3(1.8f, 0.4f, 1f), Yaw, J(Timber * 0.9f));
                Box(k.Plaster, c + Vector3.up * 0.37f, new Vector3(1.66f, 0.04f, 0.86f), Yaw, new Color(0.9f, 0.88f, 0.82f));
                Box(k.Wood, c + Vector3.up * 0.45f, new Vector3(0.05f, 0.05f, 1.5f), Yaw + 30f, J(Timber));
                Lathe(k.Wood, On(4.4f, -hd - 3.2f), 0.4f, new[] { 0f, 0f, 0.42f, 0f, 0.5f, 1f, 0f, 0.95f }, J(Timber * 0.9f), 8);
            }
            // beams laid on two sleepers along the south side, tiles stacked on edge in rows
            foreach (float z in new[] { -2.5f, 2.5f }) Box(k.Wood, On(hw + 1.35f, z, 0.08f), new Vector3(1.1f, 0.16f, 0.2f), Yaw, J(Timber * 0.7f));
            for (int l = 0; l < 3; l++)
                for (int i = 0; i < 4 - l; i++) Box(k.Wood, On(hw + 0.95f + i * 0.25f + l * 0.12f, 0f, 0.26f + l * 0.2f), new Vector3(0.2f, 0.2f, 6.2f + R(-0.3f, 0.3f)), Yaw, J(Timber * 1.05f, 0.05f));
            Col(On(hw + 1.35f, 0f, 0.4f), new Vector3(1.1f, 0.8f, 6.4f), Yaw);
            for (int row = 0; row < 3; row++)
            {
                float z = hd - 0.6f + row * 0.55f;
                for (int i = 0; i < 9; i++) Box(k.Roof, On(hw + 0.8f + i * 0.13f, z, 0.2f), new Vector3(0.05f, 0.4f, 0.45f), Yaw, J(Tile, 0.04f));
                Col(On(hw + 1.3f, z, 0.2f), new Vector3(1.2f, 0.4f, 0.5f), Yaw);
            }

            // the builders' lean-to in the back corner: four posts, a roof of planks sloping, the bench, tools on it
            {
                var c = g.Plan(-hw - 0.9f, -hd - 3.3f); float gy = G(c.x, c.y);
                var fs = new Frame(c.x, c.y, Yaw, gy);
                foreach (var (x, z) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) }) Solid(k.Wood, fs.At(x, x < 0f ? 1.15f : 1f, z), new Vector3(0.12f, x < 0f ? 2.3f : 2f, 0.12f), Yaw, J(Timber * 0.85f));
                BoxP(k.Wood, fs.At(0f, 2.2f, 0f), new Vector3(2.5f, 0.07f, 2.4f), Quaternion.Euler(0f, Yaw, 0f) * Quaternion.Euler(0f, 0f, -7f), J(Timber * 0.95f));
                Solid(k.Wood, fs.At(-0.5f, 0.4f, 0f), new Vector3(0.7f, 0.8f, 1.9f), Yaw, J(Timber * 1.1f));
                for (int i = 0; i < 4; i++) Box(k.Iron, fs.At(-0.5f, 0.83f, -0.6f + i * 0.4f), new Vector3(0.4f, 0.05f, 0.07f), Yaw + R(-10f, 10f), J(Iron * 1.5f));
                Sack(fs.At(0.6f, 0f, 0.6f), 0.75f); Sack(fs.At(0.65f, 0f, -0.2f), 0.7f);
            }

            // the fence of stakes round it all, open toward the yard (in front of the door) and toward the alley
            Color stake = J(Timber * 0.8f);
            void Fence(float x0, float z0, float x1, float z1)
            {
                var a = g.Plan(x0, z0); var b = g.Plan(x1, z1);
                float L = Vector2.Distance(a, b); int n = Mathf.Max(1, Mathf.CeilToInt(L / 1.6f));
                for (int i = 0; i <= n; i++) { var p = Vector2.Lerp(a, b, i / (float)n); Box(k.Wood, W(p.x, G(p.x, p.y) + 0.55f, p.y), new Vector3(0.1f, 1.1f, 0.1f), 0f, stake); }
                for (int i = 0; i < n; i++)
                {
                    var p = Vector2.Lerp(a, b, (i + 0.5f) / n); var d = b - a; float yaw = Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg;
                    Solid(k.Wood, W(p.x, G(p.x, p.y) + 0.8f, p.y), new Vector3(0.08f, 0.1f, L / n + 0.05f), yaw, stake);
                    Box(k.Wood, W(p.x, G(p.x, p.y) + 0.4f, p.y), new Vector3(0.06f, 0.08f, L / n + 0.05f), yaw, stake);
                    Col(W(p.x, G(p.x, p.y) + 0.45f, p.y), new Vector3(0.12f, 0.9f, L / n), yaw);
                }
            }
            const float FX = 6.3f, FZ0 = -9.1f, FZ1 = 9.2f;
            Fence(-FX, FZ0, -1.5f, FZ0); Fence(1.5f, FZ0, FX, FZ0); // east, toward the alley: a gap for the carts of stone
            Fence(-FX, FZ0, -FX, FZ1); Fence(FX, FZ0, FX, FZ1);  // the sides
            Fence(-FX, FZ1, -1.4f, FZ1); Fence(4.6f, FZ1, FX, FZ1); // west, toward the yard: open in front of the door
            // a torch each side of the way in, for the night
            var t0 = g.Plan(-1.9f, FZ1 + 0.5f); GProp("torch_ground", t0.x, t0.y, 0f);
            // the two who work there: one on the scaffold at the wall, one at the lime
            FMark(f, "build0", (sx0 + sx1) * 0.5f, 0.4f, 1f, 0f, 1.75f);
            FMark(g, "build1", 3.2f, -hd - 2.7f, 0f, -1f, G(g.Plan(3.2f, -hd - 2.7f).x, g.Plan(3.2f, -hd - 2.7f).y) + 0.05f);
        }
    }
}
