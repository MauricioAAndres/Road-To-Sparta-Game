using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The other three taverns dressed inside as Ismenias' is: a floor of flagstones, the walls painted (a band below, a dark
    /// line over it, a stripe high up), a shelf of jugs and bowls over the counter's, and garlic, herbs, sausages and a ham
    /// hung from the beams. The One-Eyed's is poorer: earth colours, no stripe, the wall blackened over the hearth.
    /// Called with its own dice (the city as it was).
    /// </summary>
    public static partial class ThebesCity
    {
        static float ParraFloor, TuertoFloor, LechuzaFloor;
        static readonly float[] JugShape = { 0.3f, 0f, 0.48f, 0.3f, 0.36f, 0.7f, 0.17f, 0.86f, 0.24f, 1f };
        static readonly float[] CupShape = { 0.25f, 0f, 0.3f, 0.35f, 0.55f, 1f }, BowlShape = { 0.3f, 0f, 0.55f, 0.55f, 0.6f, 1f };
        static readonly Color JugClay = new Color(0.72f, 0.42f, 0.26f), JugDark = new Color(0.55f, 0.3f, 0.18f);

        static void InnsDress()
        {
            Color ochre = new Color(0.58f, 0.3f, 0.2f), earth = new Color(0.55f, 0.45f, 0.33f), blue = new Color(0.24f, 0.32f, 0.42f), green = new Color(0.3f, 0.4f, 0.3f), red = new Color(0.5f, 0.18f, 0.14f);

            // the Vine (faces north): one hall, 15.5 x 10.5 inside
            {
                var f = new Frame(ParraX, ParraY, 0f, ParraFloor);
                RoomFloor(f, -7.75f, -9.25f, 7.75f, 1.25f, new Color(0.8f, 0.7f, 0.56f));
                RoomPaint(f, -7.75f, -9.25f, 7.75f, 1.25f, -1.3f, 1.3f, ochre, green, 3.25f);
                JugShelf(f, 1f, -9.25f, 6f, 2.45f);
                foreach (float x in new[] { -6f, -3f }) Hangings(f, x, -8.6f, -5.4f, 4.2f - 0.28f, true);
                foreach (float x in new[] { 0f, 3f }) Hangings(f, x, -8.6f, -6.6f, 4.2f - 0.28f, true);
            }
            // the One-Eyed's (faces west): a poor room, 9.5 x 7.5 inside
            {
                var f = new Frame(984f, 918f, 270f, TuertoFloor);
                RoomFloor(f, -4.775f, -3.775f, 4.775f, 3.775f, new Color(0.62f, 0.55f, 0.46f));
                RoomPaint(f, -4.775f, -3.775f, 4.775f, 3.775f, -1.1f, 1.1f, earth * 0.85f, Color.clear, 0f);
                // soot over the hearth, up the wall and the corner
                Box(k.Dark, f.At(-3.9f, 2.2f, -3.76f), new Vector3(1.8f, 2.6f, 0.02f), f.Yaw, new Color(0.2f, 0.18f, 0.16f));
                Box(k.Dark, f.At(-4.76f, 2.2f, -2.9f), new Vector3(0.02f, 2.6f, 1.6f), f.Yaw, new Color(0.22f, 0.19f, 0.17f));
                JugShelf(f, 1.4f, -3.775f, 4f, 2.4f);
                Hangings(f, -3.5f, -3.2f, -1.2f, 3.8f - 0.25f, false); // (smoked over the fire)
                Hangings(f, 1.1f, -3.3f, -1.8f, 3.8f - 0.25f, true);
            }
            // the Owl (faces west): the hall below, 13.5 x 9.5 inside; the room above with the couches
            {
                var f = new Frame(LechuzaX, LechuzaY, 270f, LechuzaFloor);
                var fu = new Frame(LechuzaX, LechuzaY, 270f, LechuzaFloor + 3.9f);
                RoomFloor(f, -6.75f, -4.75f, 6.75f, 4.75f, new Color(0.82f, 0.74f, 0.6f));
                RoomPaint(f, -6.75f, -4.75f, 6.75f, 4.75f, -1.2f, 1.2f, ochre, blue, 2.85f);
                JugShelf(f, 2f, -4.75f, 4.6f, 2.45f);
                // from the beams under the floor above (they run across, at z -4, -2...)
                for (float x = -0.5f; x <= 4.6f; x += R(0.5f, 0.8f)) HangOne(f, x, -4f, 3.6f - 0.2f, R(0.35f, 0.7f));
                for (float x = 3.5f; x <= 6.5f; x += R(0.5f, 0.8f)) HangOne(f, x, -2f, 3.6f - 0.2f, R(0.35f, 0.7f));
                RoomPaint(fu, -6.75f, -4.75f, 6.75f, 4.75f, -1f, 1f, red, new Color(0.85f, 0.75f, 0.45f), 2.3f);
            }
        }

        /// <summary>A floor of flagstones over the room's boards (inside its walls' inner faces).</summary>
        static void RoomFloor(Frame f, float x0, float z0, float x1, float z1, Color c) =>
            Box(k.Pave, f.At((x0 + x1) * 0.5f, 0.07f, (z0 + z1) * 0.5f), new Vector3(x1 - x0 - 0.1f, 0.04f, z1 - z0 - 0.1f), f.Yaw, J(c, 0.03f));

        /// <summary>The walls painted on their inner faces: a band below, a dark line over it, a stripe high up (none when its
        /// colour is clear); the front wall open between <paramref name="d0"/> and <paramref name="d1"/> (the door).</summary>
        static void RoomPaint(Frame f, float x0, float z0, float x1, float z1, float d0, float d1, Color dado, Color stripe, float stripeY)
        {
            const float e = 0.012f;
            Color line = new Color(0.18f, 0.15f, 0.14f);
            void Run(float xa, float za, float xb, float zb)
            {
                float len = Mathf.Max(Mathf.Abs(xb - xa), Mathf.Abs(zb - za));
                if (len < 0.05f) return;
                bool alongX = Mathf.Abs(xb - xa) > Mathf.Abs(zb - za);
                void Band(float lo, float hi, Color c)
                {
                    var size = alongX ? new Vector3(len, hi - lo, 0.02f) : new Vector3(0.02f, hi - lo, len);
                    Box(k.Plaster, f.At((xa + xb) * 0.5f, (lo + hi) * 0.5f, (za + zb) * 0.5f), size, f.Yaw, c);
                }
                Band(0.08f, 1.15f, dado);
                Band(1.15f, 1.23f, line);
                if (stripe.a > 0f) { Band(stripeY, stripeY + 0.15f, stripe); Band(stripeY + 0.15f, stripeY + 0.2f, dado * 1.1f); }
            }
            Run(x0, z0 + e, x1, z0 + e);                                   // the back
            Run(x0 + e, z0, x0 + e, z1); Run(x1 - e, z0, x1 - e, z1);      // the sides
            Run(x0, z1 - e, d0, z1 - e); Run(d1, z1 - e, x1, z1 - e);      // the front, round the door
        }

        /// <summary>A shelf on the back wall (z its inner face) with jugs and bowls on it.</summary>
        static void JugShelf(Frame f, float x, float z, float w, float y)
        {
            Box(k.Wood, f.At(x, y, z + 0.2f), new Vector3(w, 0.06f, 0.4f), f.Yaw, J(Timber * 1.05f));
            foreach (float s in new[] { -0.45f, 0f, 0.45f }) Box(k.Wood, f.At(x + s * w, y - 0.14f, z + 0.07f), new Vector3(0.06f, 0.24f, 0.14f), f.Yaw, J(Timber * 0.8f));
            for (float a = x - w * 0.5f + 0.25f; a < x + w * 0.5f - 0.2f; a += R(0.4f, 0.65f))
            {
                if (R(0f, 1f) < 0.55f) Lathe(k.Plaster, f.At(a, y + 0.03f, z + 0.22f), R(0.28f, 0.42f), JugShape, J(R(0f, 1f) < 0.5f ? JugClay : JugDark));
                else Lathe(k.Plaster, f.At(a, y + 0.03f, z + 0.22f), 0.12f, new[] { 0.5f, 0f, 1f, 1f }, J(JugDark));
            }
        }

        /// <summary>Things hung on strings from a beam at x, between z0 and z1 (mixed, or only sausages and hams).</summary>
        static void Hangings(Frame f, float x, float z0, float z1, float beamY, bool mixed)
        {
            for (float z = z0; z < z1; z += R(0.45f, 0.8f)) HangOne(f, x + R(-0.08f, 0.08f), z, beamY, R(0.4f, 0.8f), mixed ? R(0f, 1f) : R(0.65f, 1f));
        }

        static void HangOne(Frame f, float x, float z, float beamY, float drop, float r = -1f)
        {
            if (r < 0f) r = R(0f, 1f);
            Box(k.Dark, f.At(x, beamY - drop * 0.5f, z), new Vector3(0.015f, drop, 0.015f), f.Yaw, new Color(0.3f, 0.26f, 0.2f));
            Color c = r < 0.35f ? new Color(0.88f, 0.84f, 0.74f) : r < 0.65f ? new Color(0.36f, 0.44f, 0.24f) : r < 0.9f ? new Color(0.5f, 0.24f, 0.16f) : new Color(0.6f, 0.36f, 0.24f);
            Vector3 sz = r < 0.35f ? new Vector3(0.16f, 0.22f, 0.16f) : r < 0.65f ? new Vector3(0.18f, 0.32f, 0.14f) : r < 0.9f ? new Vector3(0.07f, 0.4f, 0.07f) : new Vector3(0.26f, 0.42f, 0.2f);
            Box(k.Cloth, f.At(x, beamY - drop - sz.y * 0.5f, z), sz, f.Yaw + R(0f, 90f), J(c, 0.08f));
        }
    }
}
