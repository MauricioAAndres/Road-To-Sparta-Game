using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// A Greek tower of squared stone on the Cadmea, in its north-west, looking over the city: on a stepped plinth, its
    /// faces of ashlar narrowing a little as they rise, a band of stone at each floor, slits below and windows above with
    /// their shutters, the door up a flight of stone steps (a tower's door off the ground), a terrace with battlements on
    /// top, a brazier and the Persians' red banner on its pole there. Two Persian sentries on the terrace ("g_ctower0/1").
    /// Called with its own dice (the city as it was).
    /// </summary>
    public static partial class ThebesCity
    {
        /// <summary>A tower of squared stone: its door toward <paramref name="Yaw"/>, sentries "<paramref name="who"/>0/1" on top
        /// (Persians, or the city's own), the banner the colour of whoever holds it.</summary>
        static void GreekTower(float X, float Y, float Yaw, string who, Color flag)
        {
            const float S = 8f, H = 20.5f;
            var sp = Span(X, Y, S * 0.5f + 1.5f, S * 0.5f + 4.5f, Yaw);
            float lo = sp.x - 1.5f, g0 = sp.y + 0.2f;
            var f = new Frame(X, Y, Yaw, g0);
            Color ashlar = J(new Color(0.78f, 0.74f, 0.66f), 0.02f), band = J(new Color(0.84f, 0.8f, 0.72f), 0.02f), dark = new Color(0.08f, 0.07f, 0.07f);

            // the plinth: two steps, the lower of the hill's rougher stone
            Solid(k.Stone, f.At(0f, (lo - g0) * 0.5f + 0.15f, 0f), new Vector3(S + 2.4f, g0 - lo + 0.3f, S + 2.4f), Yaw, J(WallStone * 0.9f));
            Solid(k.Stone, f.At(0f, 0.5f, 0f), new Vector3(S + 1.2f, 0.4f, S + 1.2f), Yaw, band);
            // the body in three stages, each a little narrower, a band of stone where each floor is
            float[] at = { 0.7f, 6f, 11f, 15.5f, H };
            for (int s = 0; s < 4; s++)
            {
                float w = S - s * 0.3f, y0 = at[s], y1 = at[s + 1];
                Solid(k.Stone, f.At(0f, (y0 + y1) * 0.5f, 0f), new Vector3(w, y1 - y0, w), Yaw, J(ashlar * (1f - s * 0.015f), 0.01f));
                Box(k.Stone, f.At(0f, y1 - 0.15f, 0f), new Vector3(w + 0.35f, 0.3f, w + 0.35f), Yaw, band);
            }
            // the corners drafted: a margin of smoother stone up each edge, stage by stage
            for (int s = 0; s < 4; s++)
            {
                float w = S - s * 0.3f, y0 = at[s], y1 = at[s + 1] - 0.3f;
                foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
                        Box(k.Plaster, f.At(sx * (w * 0.5f - 0.3f), (y0 + y1) * 0.5f, sz * (w * 0.5f - 0.3f)), new Vector3(0.66f, y1 - y0, 0.66f), Yaw, J(band * 1.02f, 0.01f));
            }

            // openings on each face: slits low, small windows in the middle, windows with shutters high
            for (int face = 0; face < 4; face++)
            {
                float fy = Yaw + face * 90f;
                var q = Quaternion.Euler(0f, fy, 0f);
                Vector3 On(float x, float y, float w) => f.At(0f, y, 0f) + q * new Vector3(x, 0f, w * 0.5f + 0.03f);
                float w1 = S, w2 = S - 0.3f, w3 = S - 0.9f, w4 = S - 0.6f; // (the width of the stage each row of openings is in)
                // slits (not over the door)
                foreach (float x in new[] { -2f, 2f }) Box(k.Dark, On(x, 3.6f, w1), new Vector3(0.22f, 1.3f, 0.06f), fy, dark);
                // the middle: one small window, its lintel
                Box(k.Dark, On(0f, 8.4f, w2), new Vector3(0.7f, 1.1f, 0.06f), fy, dark);
                Box(k.Stone, On(0f, 9.05f, w2 + 0.04f), new Vector3(1.1f, 0.2f, 0.12f), fy, band);
                // the third stage: two small windows
                foreach (float x in new[] { -1.5f, 1.5f })
                {
                    Box(k.Dark, On(x, 13.3f, w4), new Vector3(0.6f, 1f, 0.06f), fy, dark);
                    Box(k.Stone, On(x, 13.9f, w4 + 0.04f), new Vector3(1f, 0.18f, 0.12f), fy, band);
                }
                // high: two windows with shutters open
                foreach (float x in new[] { -1.6f, 1.6f })
                {
                    Box(k.Dark, On(x, 18f, w3), new Vector3(0.8f, 1.3f, 0.06f), fy, dark);
                    Box(k.Stone, On(x, 18.75f, w3 + 0.04f), new Vector3(1.2f, 0.2f, 0.12f), fy, band);
                    Box(k.Stone, On(x, 17.3f, w3 + 0.06f), new Vector3(1.05f, 0.1f, 0.16f), fy, band);
                    foreach (float s in new[] { -1f, 1f }) Box(k.Wood, On(x + s * 0.62f, 18f, w3 + 0.06f), new Vector3(0.42f, 1.3f, 0.05f), fy, J(new Color(0.42f, 0.3f, 0.2f), 0.05f));
                }
            }

            // the door off the ground on the north face, a flight of stone steps up to it along the face, a landing
            {
                const float dy = 2.9f;
                Box(k.Dark, f.At(-1.2f, dy + 1.05f, S * 0.5f + 0.03f), new Vector3(1.1f, 2.1f, 0.06f), Yaw, J(Door * 0.8f));
                Box(k.Stone, f.At(-1.2f, dy + 2.25f, S * 0.5f + 0.06f), new Vector3(1.7f, 0.3f, 0.14f), Yaw, band);
                float bot = lo - g0; // (down into the ground: the hill falls away)
                Solid(k.Stone, f.At(-1.2f, (dy + bot) * 0.5f, S * 0.5f + 0.75f), new Vector3(1.8f, dy - bot, 1.5f), Yaw, J(WallStone * 0.95f));
                const int n = 11;
                for (int i = 0; i < n; i++)
                {
                    float top = dy - (i + 1) * 0.25f, x = 0.3f + i * 0.38f;
                    Solid(k.Stone, f.At(x, (top + bot) * 0.5f, S * 0.5f + 0.75f), new Vector3(0.4f, top - bot, 1.5f), Yaw, J(WallStone * 0.95f, 0.02f));
                }
                Box(k.Stone, f.At(1.65f, dy - 0.1f, S * 0.5f + 1.52f), new Vector3(4.4f, 0.12f, 0.08f), Yaw, band); // (the edge of the flight)
                WallTorch(k, f.At(-2.3f, dy + 1.9f, S * 0.5f + 0.02f), Yaw);
            }

            // the terrace on top: its floor, the battlements all round, a brazier, the banner on its pole
            float T = H;
            Solid(k.Stone, f.At(0f, T + 0.05f, 0f), new Vector3(S - 0.6f, 0.1f, S - 0.6f), Yaw, J(WallStone * 0.85f));
            float wt = S - 0.6f;
            for (int face = 0; face < 4; face++)
            {
                float fy = Yaw + face * 90f; var q = Quaternion.Euler(0f, fy, 0f);
                Solid(k.Stone, f.At(0f, T + 0.55f, 0f) + q * new Vector3(0f, 0f, wt * 0.5f - 0.25f), new Vector3(wt, 1.1f, 0.5f), fy, J(ashlar, 0.02f));
                for (int i = 0; i < 5; i++) Solid(k.Stone, f.At(0f, T + 1.45f, 0f) + q * new Vector3(-wt * 0.5f + 0.55f + i * (wt - 1.1f) / 4f, 0f, wt * 0.5f - 0.25f), new Vector3(0.75f, 0.7f, 0.5f), fy, J(ashlar, 0.03f));
            }
            Brazier(f.Plan(1.6f, -1.6f).x, f.Plan(1.6f, -1.6f).y, false, g0 + T + 0.1f, 18f);
            {
                Vector3 pole = f.At(-2.5f, T + 0.1f, -2.5f);
                Box(k.Wood, pole + Vector3.up * 2.5f, new Vector3(0.1f, 5f, 0.1f), Yaw, J(Timber * 0.8f));
                Box(k.Cloth, pole + new Vector3(0f, 4.3f, 0f) + f.Dir(0.75f, 0f), new Vector3(1.4f, 1f, 0.04f), Yaw, flag);
                Box(k.Cloth, pole + new Vector3(0f, 3.86f, 0f) + f.Dir(0.75f, 0f), new Vector3(1.4f, 0.08f, 0.05f), Yaw, new Color(0.8f, 0.62f, 0.25f));
            }
            // the sentries: one looking over the city (north), one to the west
            FMark(f, who + "0", 0.8f, 2.6f, 0f, 1f, T + 0.12f);
            FMark(f, who + "1", -2.4f, 0.6f, -1f, 0f, T + 0.12f);

            // at its foot: amphorae of water and oil, a stack of spears, a cart of stones for the slings
            foreach (var (x, z) in new[] { (3.8f, 5.2f), (4.4f, 5.6f), (4.1f, 6.2f) }) Amphora(f.At(x, 0f, z) + Vector3.up * (G(f.Plan(x, z).x, f.Plan(x, z).y) - g0), 1.1f, J(Clay));
            foreach (float a in new[] { -12f, 0f, 12f }) BoxP(k.Wood, f.At(S * 0.5f + 0.45f, 1.7f, 1.8f + a * 0.02f), new Vector3(0.05f, 2.8f, 0.05f), Quaternion.Euler(0f, Yaw, 0f) * Quaternion.Euler(a, 0f, 8f), J(Timber));
        }
    }
}
