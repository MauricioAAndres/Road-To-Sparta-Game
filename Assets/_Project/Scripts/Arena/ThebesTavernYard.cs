using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// Ismenias' tavern dressed, inside and out. North of it a little market (stalls in a row facing the tavern, crates,
    /// sacks and jars between them); south of it the tables under the open sky and a pergola, a fire in a ring of stones
    /// with a spit over it and logs round it to sit on, neighbours sitting there. Inside, a floor of flagstones, the walls
    /// painted below and a stripe above, shelves with jugs over the counter, garlic, herbs and sausages hung from the
    /// beams, jugs and cups on the tables; the back room's planks and a chest. Called with its own dice (the city as it was).
    /// </summary>
    public static partial class ThebesCity
    {
        /// <summary>The seats outside Ismenias' tavern (made a "square" of their own: neighbours sit there).</summary>
        static readonly List<string> YardSeats = new List<string>();
        public static Vector3 TavernFire { get; private set; }

        static void TavernYard()
        {
            YardSeats.Clear();
            Color clay = new Color(0.72f, 0.42f, 0.26f), clayDark = new Color(0.55f, 0.3f, 0.18f);
            float[] jug = { 0.3f, 0f, 0.48f, 0.3f, 0.36f, 0.7f, 0.17f, 0.86f, 0.24f, 1f };

            // ---- north: the market, in a row facing the tavern
            Stall(902.5f, 589f, 180f, Trade.Bread);
            SmallStall(908.5f, 589.3f, 180f, Trade.Greens);
            Stall(914.5f, 589f, 180f, Trade.Oil);
            Stall(921f, 589f, 180f, Trade.Potter);
            SmallStall(927f, 589.3f, 180f, Trade.Fish);
            Stall(933f, 589f, 180f, Trade.Cloth);
            Model("crates_sacks", 905.8f, 587.9f, 1.05f, R(0f, 360f));
            Model("crates_sacks", 924.1f, 587.7f, 0.95f, R(0f, 360f));
            for (int i = 0; i < 3; i++) Model("greek_amphora", 910.6f + i * 0.55f, 587.6f + (i % 2) * 0.4f, R(0.85f, 1.1f), R(0f, 360f));
            for (int i = 0; i < 2; i++) Model("greek_amphora", 929.6f + i * 0.6f, 587.7f, R(0.9f, 1.1f), R(0f, 360f));
            Barrel(W(935.2f, G(935.2f, 590.6f), 590.6f), 0.9f);
            Barrel(W(918f, G(918f, 591.3f), 591.3f), 0.8f);
            Crate(W(917.1f, G(917.1f, 591f), 591f), 0.7f, R(-10f, 10f));
            GProp("torch_ground", 899.2f, 591.5f, 0f); GProp("torch_ground", 935.6f, 591.6f, 0f); // (the way from the north street to the door left clear)

            // ---- south: the tables under the sky and a pergola, the fire
            float fx = 913.5f, fy = 632.5f, fg = G(fx, fy);
            TavernFire = W(fx, fg, fy);
            for (int i = 0; i < 11; i++)
            {
                float a = i / 11f * Mathf.PI * 2f, x = fx + Mathf.Cos(a) * 0.9f, y = fy + Mathf.Sin(a) * 0.9f;
                Box(k.Stone, W(x, G(x, y) + 0.1f, y), new Vector3(R(0.3f, 0.4f), R(0.2f, 0.3f), R(0.26f, 0.34f)), R(0f, 360f), J(WallStone * 0.7f, 0.08f));
            }
            Mound(W(fx, fg - 0.02f, fy), 0.75f, 0.05f, new Color(0.16f, 0.14f, 0.13f)); // ash
            Brazier(fx, fy, true, null, 15f);
            // the spit: two forked posts, the bar, the roast on it
            foreach (float s in new[] { -1f, 1f })
            {
                Solid(k.Wood, W(fx + s * 1.15f, fg + 0.62f, fy), new Vector3(0.1f, 1.24f, 0.1f), 0f, J(Timber * 0.8f));
                foreach (float t in new[] { -1f, 1f }) BoxP(k.Wood, W(fx + s * 1.15f, fg + 1.28f, fy + t * 0.05f), new Vector3(0.06f, 0.2f, 0.05f), Quaternion.Euler(t * 25f, 0f, 0f), J(Timber * 0.8f));
            }
            Box(k.Iron, W(fx, fg + 1.2f, fy), new Vector3(2.6f, 0.05f, 0.05f), 0f, new Color(0.25f, 0.24f, 0.23f));
            Box(k.Cloth, W(fx, fg + 1.13f, fy), new Vector3(0.8f, 0.3f, 0.34f), 0f, new Color(0.45f, 0.26f, 0.14f));
            Box(k.Cloth, W(fx, fg + 1.13f, fy), new Vector3(0.9f, 0.2f, 0.24f), 0f, new Color(0.38f, 0.21f, 0.11f));
            // logs round it to sit on, a seat on each
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad, x = fx + Mathf.Cos(a) * 2.5f, y = fy + Mathf.Sin(a) * 2.5f;
                float yaw = Mathf.Atan2(Mathf.Cos(a), -Mathf.Sin(a)) * Mathf.Rad2Deg, g = G(x, y);
                Solid(k.Wood, W(x, g + 0.2f, y), new Vector3(1.7f, 0.4f, 0.42f), yaw, J(new Color(0.42f, 0.32f, 0.22f)));
                YardSeat(W(x, g + 0.02f, y), (TavernFire - W(x, g, y)).normalized);
            }
            // the tables (a top of planks on legs), their benches (a plank on two trestles), what is on them; neighbours at them
            foreach (var t in new[] { new Vector2(901.6f, 628.3f), new Vector2(901.6f, 635.5f), new Vector2(925f, 628.3f), new Vector2(925f, 635.5f), new Vector2(907.6f, 628.3f), new Vector2(907.6f, 635.5f), new Vector2(919.2f, 639.2f) })
            {
                float g = Span(t.x, t.y, 1.3f, 1.4f).y;
                YardTable(W(t.x, g, t.y));
                foreach (float s in new[] { -1f, 1f })
                {
                    YardBench(W(t.x, g, t.y + s * 1f), 2.2f);
                    foreach (float u in new[] { -0.55f, 0.55f }) if (R(0f, 1f) < 0.6f) YardSeat(W(t.x + u, g + 0.02f, t.y + s * 1f), new Vector3(0f, 0f, s)); // (facing the table)
                }
                Lathe(k.Plaster, W(t.x + R(-0.5f, 0.5f), g + 0.76f, t.y), 0.42f, jug, J(clay));
                for (int c = 0; c < 3; c++) Lathe(k.Plaster, W(t.x + R(-1f, 1f), g + 0.76f, t.y + R(-0.35f, 0.35f)), 0.12f, CupShape, J(clayDark));
                Box(k.Wood, W(t.x + R(-0.6f, 0.6f), g + 0.79f, t.y + R(-0.2f, 0.2f)), new Vector3(0.36f, 0.03f, 0.36f), 0f, J(new Color(0.78f, 0.62f, 0.36f))); // bread
                if (R(0f, 1f) < 0.5f) Lathe(k.Plaster, W(t.x + R(-0.9f, 0.9f), g + 0.76f, t.y + R(-0.25f, 0.25f)), 0.12f, BowlShape, J(clay * 0.9f));
            }
            // the pergola over the west tables, both rows of them: posts, beams, the slats, a vine over it
            {
                const float PX0 = 898.1f, PX1 = 910.2f, PY0 = 625.7f, PY1 = 638.6f; float top = G(904f, 632f) + 2.7f;
                foreach (float x in new[] { PX0, (PX0 + PX1) * 0.5f, PX1 })
                    foreach (float y in new[] { PY0, (PY0 + PY1) * 0.5f, PY1 })
                    {
                        float g = G(x, y);
                        Solid(k.Wood, W(x, (g + top) * 0.5f, y), new Vector3(0.16f, top - g, 0.16f), 0f, J(Timber * 0.85f));
                    }
                foreach (float x in new[] { PX0, (PX0 + PX1) * 0.5f, PX1 }) Box(k.Wood, W(x, top + 0.08f, (PY0 + PY1) * 0.5f), new Vector3(0.14f, 0.16f, PY1 - PY0 + 0.6f), 0f, J(Timber * 0.8f));
                for (float y = PY0 - 0.2f; y <= PY1 + 0.2f; y += 0.55f) Box(k.Wood, W((PX0 + PX1) * 0.5f, top + 0.2f, y), new Vector3(PX1 - PX0 + 0.7f, 0.07f, 0.08f), 0f, J(Timber * 0.9f));
                Color leaf = new Color(0.3f, 0.45f, 0.2f);
                for (int i = 0; i < 340; i++)
                {
                    float s0 = R(0.4f, 0.8f);
                    BoxP(k.Cloth, W(R(PX0 - 0.3f, PX1 + 0.3f), top + R(0.22f, 0.45f), R(PY0 - 0.3f, PY1 + 0.3f)), new Vector3(s0, s0 * 0.5f, s0), Quaternion.Euler(R(-15f, 15f), R(0f, 90f), R(-15f, 15f)), J(Color.Lerp(leaf, new Color(0.42f, 0.55f, 0.24f), R(0f, 1f)), 0.08f));
                }
                // tendrils hanging down at the edges, the grapes
                for (int i = 0; i < 26; i++)
                {
                    bool side = i % 2 == 0; float x = side ? (R(0f, 1f) < 0.5f ? PX0 : PX1) + R(-0.25f, 0.25f) : R(PX0, PX1), y = side ? R(PY0, PY1) : (R(0f, 1f) < 0.5f ? PY0 : PY1) + R(-0.25f, 0.25f);
                    float d = R(0.3f, 0.8f);
                    Box(k.Cloth, W(x, top + 0.2f - d * 0.5f, y), new Vector3(0.22f, d, 0.22f), R(0f, 90f), J(Color.Lerp(leaf, new Color(0.36f, 0.5f, 0.22f), R(0f, 1f)), 0.08f));
                }
                for (int i = 0; i < 22; i++) Box(k.Dark, W(R(PX0, PX1), top - 0.05f, R(PY0, PY1)), new Vector3(0.13f, 0.22f, 0.13f), 0f, J(new Color(0.3f, 0.12f, 0.3f), 0.1f));
            }
            // against the tavern's wall: jars of wine, firewood stacked, crates, barrels; logs leant up; a torch each end
            for (int i = 0; i < 4; i++) Model("greek_amphora", 908.2f + i * 0.62f, 624.2f, R(1f, 1.2f), R(0f, 360f));
            LogPile(913.6f, 623.95f, 2.6f, 4);
            LogPile(899.9f, 623.95f, 1.8f, 3);
            Crate(W(917.6f, G(917.6f, 624.1f), 624.1f), 0.8f, R(-6f, 6f)); Crate(W(917.6f, G(917.6f, 624.1f) + 0.8f, 624.1f), 0.6f, R(-15f, 15f));
            Crate(W(918.6f, G(918.6f, 624.15f), 624.15f), 0.7f, R(-6f, 6f));
            Sack(W(919.5f, G(919.5f, 624f), 624f), 0.8f); Sack(W(920.1f, G(920.1f, 624.2f), 624.2f), 0.7f);
            foreach (var (x, y) in new[] { (922.3f, 624.4f), (923.2f, 624.3f), (922.75f, 625.1f) }) Barrel(W(x, G(x, y), y), 0.9f);
            Barrel(W(928.1f, G(928.1f, 624.4f), 624.4f), 0.9f);
            Barrel(W(929.2f, G(929.2f, 624.6f), 624.6f), 0.85f);
            for (int i = 0; i < 5; i++) // long poles leant on the wall
            {
                float x = 903.1f + i * 0.28f + R(-0.05f, 0.05f), len = R(2.6f, 3.2f), lean = R(14f, 20f);
                var q = Quaternion.Euler(lean, R(-4f, 4f), 0f); // (the top toward the wall)
                float py = 623.3f + len * Mathf.Sin(lean * Mathf.Deg2Rad);
                Vector3 foot = W(x, G(x, py), py);
                Log(foot + q * Vector3.up * len * 0.5f, q * Quaternion.Euler(90f, 0f, 0f), len, R(0.1f, 0.14f));
            }
            // by the tavern's east wall, south of its door: crates and sacks
            Crate(W(927.1f, G(927.1f, 619.5f), 619.5f), 0.75f, R(-8f, 8f)); Crate(W(927.1f, G(927.1f, 620.4f), 620.4f), 0.75f, R(-8f, 8f));
            Crate(W(927.1f, G(927.1f, 620f) + 0.75f, 620f), 0.6f, R(-15f, 15f));
            Sack(W(927f, G(927f, 621.4f), 621.4f), 0.85f); Sack(W(927.2f, G(927.2f, 622.2f), 622.2f), 0.75f);
            Model("greek_amphora", 927f, 618.4f, 1.1f, R(0f, 360f));
            foreach (var (x, y) in new[] { (896.9f, 625f), (929.3f, 639.2f) }) GProp("torch_ground", x, y, 0f);

            // ---- east, between the yard and the alley: a house going up
            BuildingSite(946f, 630f);
            // ---- north of the way to the street: where the carts stop, the trough
            CartStop();

            // ---- inside
            TavernInside(jug, clay, clayDark);
        }

        /// <summary>A table: a top of planks (the joints drawn) on four legs, a rail between them; solid as a whole.</summary>
        static void YardTable(Vector3 foot, float len = 2.4f, float wid = 1.05f)
        {
            Color top = J(Timber * 1.2f, 0.04f), leg = J(Timber * 0.9f);
            Box(k.Wood, foot + new Vector3(0f, 0.725f, 0f), new Vector3(len, 0.07f, wid), 0f, top);
            for (int i = 1; i < 4; i++) Box(k.Dark, foot + new Vector3(0f, 0.762f, -wid * 0.5f + i * wid / 4f), new Vector3(len - 0.04f, 0.005f, 0.02f), 0f, new Color(0.25f, 0.19f, 0.13f));
            foreach (float sx in new[] { -1f, 1f })
            {
                foreach (float sz in new[] { -1f, 1f }) Box(k.Wood, foot + new Vector3(sx * (len * 0.5f - 0.18f), 0.345f, sz * (wid * 0.5f - 0.12f)), new Vector3(0.1f, 0.69f, 0.1f), 0f, leg);
                Box(k.Wood, foot + new Vector3(sx * (len * 0.5f - 0.18f), 0.2f, 0f), new Vector3(0.07f, 0.07f, wid - 0.3f), 0f, leg);
            }
            Box(k.Wood, foot + new Vector3(0f, 0.2f, 0f), new Vector3(len - 0.4f, 0.07f, 0.07f), 0f, leg);
            Box(k.Wood, foot + new Vector3(0f, 0.63f, 0f), new Vector3(len - 0.3f, 0.1f, wid - 0.2f), 0f, J(Timber * 0.8f)); // (the frame under the top)
            Col(foot + new Vector3(0f, 0.38f, 0f), new Vector3(len, 0.76f, wid));
        }

        /// <summary>A bench along x: a plank on two trestles, a rail between them.</summary>
        static void YardBench(Vector3 foot, float len)
        {
            Color seat = J(Timber, 0.04f), leg = J(Timber * 0.8f);
            Box(k.Wood, foot + new Vector3(0f, 0.41f, 0f), new Vector3(len, 0.06f, 0.36f), 0f, seat);
            foreach (float sx in new[] { -1f, 1f })
            {
                Box(k.Wood, foot + new Vector3(sx * (len * 0.5f - 0.25f), 0.19f, 0f), new Vector3(0.08f, 0.38f, 0.3f), 0f, leg);
                Box(k.Wood, foot + new Vector3(sx * (len * 0.5f - 0.25f), 0.04f, 0f), new Vector3(0.1f, 0.08f, 0.38f), 0f, leg);
            }
            Box(k.Wood, foot + new Vector3(0f, 0.18f, 0f), new Vector3(len - 0.5f, 0.06f, 0.06f), 0f, leg);
            Col(foot + new Vector3(0f, 0.22f, 0f), new Vector3(len, 0.44f, 0.4f));
        }

        /// <summary>A log: two boxes rolled 45 degrees about its length (an eight-sided trunk), its bark rough.</summary>
        static void Log(Vector3 c, Quaternion q, float len, float r)
        {
            Color bark = J(new Color(0.42f, 0.32f, 0.22f), 0.1f);
            BoxP(k.Wood, c, new Vector3(r * 1.7f, r * 1.7f, len), q, bark);
            BoxP(k.Wood, c, new Vector3(r * 1.7f, r * 1.7f, len), q * Quaternion.Euler(0f, 0f, 45f), bark * 0.92f);
            foreach (float s in new[] { -1f, 1f }) BoxP(k.Wood, c + q * new Vector3(0f, 0f, s * len * 0.5f), new Vector3(r * 1.5f, r * 1.5f, 0.02f), q * Quaternion.Euler(0f, 0f, 22.5f), J(new Color(0.72f, 0.58f, 0.4f), 0.06f));
        }

        /// <summary>Firewood stacked against a wall (the wall's face at y, the pile along x): short logs, their cut ends out,
        /// in rows each shifted half a log, the top row shorter.</summary>
        static void LogPile(float X, float Y, float len, int rows)
        {
            const float r = 0.12f, step = 0.25f, depth = 0.55f;
            float g = G(X, Y);
            int per = Mathf.Max(2, Mathf.FloorToInt(len / step));
            for (int row = 0; row < rows; row++)
            {
                int n = per - (row % 2) - (row == rows - 1 ? 2 : 0);
                float x0 = X - (n - 1) * step * 0.5f;
                for (int i = 0; i < n; i++)
                    Log(W(x0 + i * step + R(-0.02f, 0.02f), g + r + row * 0.22f, Y + depth * 0.5f + R(-0.05f, 0.05f)), Quaternion.Euler(R(-3f, 3f), R(-4f, 4f), R(0f, 45f)), depth + R(-0.06f, 0.06f), r);
            }
            Col(W(X, g + rows * 0.11f, Y + depth * 0.5f), new Vector3(len, rows * 0.22f, depth));
        }

        static void YardSeat(Vector3 at, Vector3 face)
        {
            string id = "tavern_yard_seat" + YardSeats.Count;
            face.y = 0f; Marks[id] = at; Faces[id] = face.sqrMagnitude > 1e-4f ? face.normalized : Vector3.forward;
            YardSeats.Add(id);
        }

        static void TavernInside(float[] jug, Color clay, Color clayDark)
        {
            float floor = TavernFloor, T = 0.25f;
            // the main room's floor of flagstones (the back room keeps its planks, their joints drawn)
            Box(k.Pave, W(916f, floor + 0.07f, 612f), new Vector3(19.4f, 0.04f, 21.4f), 0f, J(new Color(0.8f, 0.7f, 0.56f), 0.03f));
            for (float x = 896.7f; x < 905.6f; x += 0.32f) Box(k.Dark, W(x, floor + 0.056f, 612f), new Vector3(0.025f, 0.01f, 21.3f), 0f, new Color(0.24f, 0.18f, 0.13f));
            // the walls painted: a band below (red ochre in the hall, earth in the back room), a dark line over it, a stripe high up
            Color ochre = new Color(0.58f, 0.3f, 0.2f), earth = new Color(0.55f, 0.45f, 0.33f), line = new Color(0.18f, 0.15f, 0.14f), blue = new Color(0.24f, 0.32f, 0.42f);
            void Band(float x0, float y0, float x1, float y1, Color c, float lo, float hi)
            {
                Vector3 a = W(x0, floor + (lo + hi) * 0.5f, y0), b = W(x1, floor + (lo + hi) * 0.5f, y1);
                Vector3 m = (a + b) * 0.5f, d = b - a; float len = d.magnitude;
                if (len < 0.05f) return;
                float yaw = Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg;
                Box(k.Plaster, m, new Vector3(len, hi - lo, 0.02f), yaw, c);
            }
            void Paint(float x0, float y0, float x1, float y1, Color dado)
            {
                Band(x0, y0, x1, y1, dado, 0.08f, 1.15f);
                Band(x0, y0, x1, y1, line, 1.15f, 1.23f);
                Band(x0, y0, x1, y1, blue, 2.95f, 3.1f);
                Band(x0, y0, x1, y1, ochre * 1.1f, 3.1f, 3.16f);
            }
            float n = 601f + T + 0.012f, s = 623f - T - 0.012f, e = 926f - T - 0.012f, wi = 906f + T + 0.012f, wb = 906f - T - 0.012f, w0 = 896f + T + 0.012f;
            Paint(906.25f, n, 925.75f, n, ochre); Paint(906.25f, s, 925.75f, s, ochre);
            Paint(e, 601.25f, e, 610f, ochre); Paint(e, 612.8f, e, 622.75f, ochre);
            Paint(wi, 601.25f, wi, 617f, ochre); Paint(wi, 619f, wi, 622.75f, ochre);
            Paint(896.25f, n, 905.75f, n, earth); Paint(896.25f, s, 905.75f, s, earth);
            Paint(w0, 601.25f, w0, 622.75f, earth); Paint(wb, 601.25f, wb, 617f, earth); Paint(wb, 619f, wb, 622.75f, earth);
            // shelves over the jars behind the counter, jugs and bowls on them
            for (int l = 0; l < 2; l++)
            {
                float sy = floor + 2.05f + l * 0.6f;
                Box(k.Wood, W(917f, sy, 601.45f), new Vector3(8.4f, 0.06f, 0.4f), 0f, J(Timber * 1.05f));
                foreach (float x in new[] { 913.2f, 917f, 920.8f }) Box(k.Wood, W(x, sy - 0.14f, 601.32f), new Vector3(0.06f, 0.24f, 0.14f), 0f, J(Timber * 0.8f));
                for (float x = 913.3f; x < 920.8f; x += R(0.45f, 0.7f))
                {
                    if (R(0f, 1f) < 0.5f) Lathe(k.Plaster, W(x, sy + 0.03f, 601.5f), R(0.3f, 0.45f), jug, J(R(0f, 1f) < 0.5f ? clay : clayDark));
                    else Lathe(k.Plaster, W(x, sy + 0.03f, 601.5f), 0.12f, new[] { 0.5f, 0f, 1f, 1f }, J(clayDark));
                }
            }
            // a jar of wine and cups on the counter
            Lathe(k.Plaster, W(915f, floor + 1.13f, 604.6f), 0.55f, jug, J(clay));
            for (int c = 0; c < 4; c++) Lathe(k.Plaster, W(917f + c * 0.45f, floor + 1.13f, 604.7f), 0.12f, new[] { 0.3f, 0f, 0.5f, 1f }, J(clayDark));
            // hung from the beams over the counter and the hearth: garlic, herbs, sausages, a ham
            float beamY = floor + 4.4f - 0.28f;
            foreach (float bx in new[] { 907f, 913f, 916f, 919f })
                for (float y = 602.6f; y < 607.4f; y += R(0.45f, 0.8f))
                {
                    float drop = R(0.5f, 0.9f), r = R(0f, 1f);
                    Box(k.Dark, W(bx, beamY - drop * 0.5f, y), new Vector3(0.015f, drop, 0.015f), 0f, new Color(0.3f, 0.26f, 0.2f));
                    Color c = r < 0.35f ? new Color(0.88f, 0.84f, 0.74f) : r < 0.65f ? new Color(0.36f, 0.44f, 0.24f) : r < 0.9f ? new Color(0.5f, 0.24f, 0.16f) : new Color(0.6f, 0.36f, 0.24f);
                    Vector3 sz = r < 0.35f ? new Vector3(0.16f, 0.22f, 0.16f) : r < 0.65f ? new Vector3(0.18f, 0.32f, 0.14f) : r < 0.9f ? new Vector3(0.07f, 0.4f, 0.07f) : new Vector3(0.26f, 0.42f, 0.2f);
                    Box(k.Cloth, W(bx, beamY - drop - sz.y * 0.5f, y), sz, R(0f, 90f), J(c, 0.08f));
                }
            // on the tables inside: a jug, cups, bread
            foreach (var t in new[] { new Vector2(911f, 612f), new Vector2(919f, 612f), new Vector2(911f, 619f), new Vector2(919f, 619f) })
            {
                Lathe(k.Plaster, W(t.x + R(-0.5f, 0.5f), floor + 0.76f, t.y), 0.4f, jug, J(clay));
                for (int c = 0; c < 2; c++) Lathe(k.Plaster, W(t.x + R(-1f, 1f), floor + 0.76f, t.y + R(-0.3f, 0.3f)), 0.12f, new[] { 0.3f, 0f, 0.5f, 1f }, J(clayDark));
                Box(k.Wood, W(t.x + R(-0.6f, 0.6f), floor + 0.78f, t.y + R(-0.2f, 0.2f)), new Vector3(0.34f, 0.03f, 0.34f), 0f, J(new Color(0.78f, 0.62f, 0.36f)));
            }
            // the back room: a chest, a rug, pegs with cloaks
            Solid(k.Wood, W(904.6f, floor + 0.3f, 621.8f), new Vector3(1.2f, 0.6f, 0.6f), 0f, J(Timber * 1.1f));
            Box(k.Iron, W(904.6f, floor + 0.5f, 621.48f), new Vector3(1.24f, 0.06f, 0.02f), 0f, new Color(0.3f, 0.28f, 0.25f));
            Box(k.Cloth, W(902.4f, floor + 0.065f, 612f), new Vector3(1.6f, 0.02f, 9f), 0f, J(new Color(0.5f, 0.22f, 0.16f)));
            for (int i = 0; i < 4; i++)
            {
                float y = 604f + i * 4.6f;
                Box(k.Wood, W(w0 + 0.1f, floor + 1.75f, y), new Vector3(0.2f, 0.05f, 0.05f), 0f, J(Timber));
                if (i % 2 == 0) Box(k.Cloth, W(w0 + 0.12f, floor + 1.25f, y), new Vector3(0.06f, 1f, 0.55f), 0f, J(new Color(0.45f, 0.36f, 0.26f), 0.1f));
            }
        }
    }
}
