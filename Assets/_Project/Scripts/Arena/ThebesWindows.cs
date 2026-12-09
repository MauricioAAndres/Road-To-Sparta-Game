using System.Collections.Generic;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The houses' windows: a wooden frame (sill, lintel, jambs) and two shutters of planks, shut, open flat against the wall
    /// or one of each; natural wood or faded paint; now and then a box of flowers on the sill. And a torch on the wall beside
    /// the back window of each house whose back looks onto open ground (a square, a street, a yard), not onto a neighbour.
    /// </summary>
    public static partial class ThebesCity
    {
        /// <summary>The back windows waiting for their torch: the house's centre (world), the way the back looks, the window's
        /// place along the back, its height, the back's distance from the centre, the house's width.</summary>
        static readonly List<(Vector3 c, float yaw, float x, float y, float z, float w)> BackWindows = new List<(Vector3, float, float, float, float, float)>();
        public static int BackTorches { get; private set; }

        static readonly Color[] ShutterPaint =
        {
            new Color(0.45f, 0.33f, 0.22f), new Color(0.38f, 0.28f, 0.19f), new Color(0.52f, 0.4f, 0.27f), // bare wood
            new Color(0.36f, 0.46f, 0.52f), new Color(0.38f, 0.47f, 0.33f), new Color(0.56f, 0.32f, 0.22f), new Color(0.62f, 0.5f, 0.28f), // faded paint
        };
        static readonly Color[] Blooms = { new Color(0.85f, 0.2f, 0.2f), new Color(0.95f, 0.75f, 0.3f), new Color(0.75f, 0.4f, 0.7f), new Color(0.95f, 0.95f, 0.9f) };

        /// <summary>A window in a wall: the house's centre <paramref name="c"/> (world), the wall looking <paramref name="yaw"/> at
        /// <paramref name="z"/> from the centre, the window <paramref name="x"/> along it, its middle at height <paramref name="y"/>.</summary>
        static void Window(Kit kit, Vector3 c, float yaw, float x, float y, float z)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 P(float lx, float ly, float lz) { var v = c + q * new Vector3(x + lx, 0f, z + lz); v.y = y + ly; return v; }
            int sx = Mathf.RoundToInt(P(0f, 0f, 0f).x * 4f), sz = Mathf.RoundToInt(P(0f, 0f, 0f).z * 4f);
            float h1 = Hash01(sx, sz), h2 = Hash01(sz + 31, sx - 7), h3 = Hash01(sx * 3 + 1, sz * 5 + 2);
            Color wood = Timber * (0.85f + 0.2f * h3);
            Color paint = ShutterPaint[Mathf.Min(ShutterPaint.Length - 1, (int)(h2 * ShutterPaint.Length))] * (0.9f + 0.15f * h1);
            const float W = 0.6f, H = 0.72f;
            // the opening, dark
            Box(kit.Dark, P(0f, 0f, 0.02f), new Vector3(W, H, 0.06f), yaw, Hole);
            // the frame: a jutting sill, the lintel, the jambs
            Box(kit.Wood, P(0f, -H * 0.5f - 0.05f, 0.08f), new Vector3(W + 0.28f, 0.08f, 0.18f), yaw, wood);
            Box(kit.Wood, P(0f, H * 0.5f + 0.05f, 0.06f), new Vector3(W + 0.22f, 0.1f, 0.12f), yaw, wood * 0.95f);
            foreach (float s in new[] { -1f, 1f }) Box(kit.Wood, P(s * (W * 0.5f + 0.045f), 0f, 0.06f), new Vector3(0.09f, H + 0.1f, 0.1f), yaw, wood * 0.92f);
            // the shutters: shut (0), both open (1), the left open and the right shut (2)
            int state = h1 < 0.38f ? 0 : h1 < 0.8f ? 1 : 2;
            foreach (float s in new[] { -1f, 1f })
            {
                bool open = state == 1 || state == 2 && s < 0f;
                float cx = open ? s * (W * 0.5f + 0.09f + W * 0.25f) : s * W * 0.25f;
                float cz = open ? 0.05f : 0.1f;
                Box(kit.Wood, P(cx, 0f, cz), new Vector3(W * 0.5f - 0.02f, H - 0.04f, 0.04f), yaw, paint);
                // two battens across, a little darker
                foreach (float by in new[] { -H * 0.3f, H * 0.3f })
                    Box(kit.Wood, P(cx, by, cz + 0.025f), new Vector3(W * 0.5f - 0.06f, 0.06f, 0.02f), yaw, paint * 0.82f);
            }
            if (state == 0) Box(kit.Dark, P(0f, 0f, 0.125f), new Vector3(0.02f, H - 0.06f, 0.01f), yaw, Hole); // the crack between them
            // a box of flowers on the sill of some open windows
            if (state != 0 && h3 > 0.55f)
            {
                Box(kit.Wood, P(0f, -H * 0.5f - 0.02f, 0.24f), new Vector3(W + 0.06f, 0.16f, 0.18f), yaw, wood * 0.8f);
                for (int i = 0; i < 5; i++)
                {
                    float fx = -W * 0.4f + i * W * 0.2f;
                    Box(kit.Cloth, P(fx, -H * 0.5f + 0.1f, 0.24f), new Vector3(0.12f, 0.14f, 0.12f), yaw + i * 17f, new Color(0.3f, 0.48f, 0.22f));
                    Box(kit.Cloth, P(fx + 0.02f, -H * 0.5f + 0.2f, 0.23f), new Vector3(0.07f, 0.07f, 0.07f), yaw + 45f, Blooms[(int)(Hash01(sx + i, sz) * Blooms.Length) % Blooms.Length]);
                }
            }
        }

        /// <summary>A torch beside the back window of each house whose back looks onto open ground (once the whole city stands,
        /// so a neighbour built after it counts too).</summary>
        static void BackWindowTorches()
        {
            Physics.SyncTransforms();
            int n = 0;
            foreach (var b in BackWindows)
            {
                var q = Quaternion.Euler(0f, b.yaw, 0f);
                Vector3 wall = b.c + q * new Vector3(b.x, 0f, b.z);
                // open ground behind: nothing standing in a box 1.5-4.5 m out from the wall
                Vector3 probe = b.c + q * new Vector3(b.x, 0f, b.z + 3f);
                float g = ThebesGen.HeightAt(probe.x, probe.z);
                if (Physics.CheckBox(new Vector3(probe.x, g + 1.4f, probe.z), new Vector3(1.4f, 1f, 1.4f), q, ~0, QueryTriggerInteraction.Ignore)) continue;
                // beside the window, toward the middle of the wall (or the other side if there is no room)
                float side = b.x > 0.01f ? -1f : 1f, tx = b.x + side * 0.98f;
                if (Mathf.Abs(tx) > b.w * 0.5f - 0.35f) tx = b.x - side * 0.98f;
                if (Mathf.Abs(tx) > b.w * 0.5f - 0.35f) continue;
                var at = b.c + q * new Vector3(tx, 0f, b.z); at.y = b.y - 0.3f;
                WallTorch(Chunk(ThebesGen.PX(wall.x), ThebesGen.PY(wall.z)), at, b.yaw);
                n++;
            }
            BackTorches = n;
            Debug.Log($"[TEB] torches by the back and side windows: {n} of {BackWindows.Count} walls (the rest look onto a neighbour)");
            BackWindows.Clear();
        }
    }
}
