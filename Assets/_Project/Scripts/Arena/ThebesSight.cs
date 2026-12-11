using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// One rule for who is shown in Thebes: everything is measured from the camera (flat). People thin out in a dither
    /// from <see cref="FadeFrom"/> and are gone at <see cref="FadeTo"/> (the PS2 shader's _PS2_Fade), so a group is
    /// shown only once its nearest man would still be invisible, and hidden a little farther (no flicker at the edge).
    /// </summary>
    public static class ThebesSight
    {
        public const float FadeFrom = 82f, FadeTo = 96f;
        /// <summary>Shown when nearer than this (all of it still invisible), hidden past <see cref="HideAt"/>.</summary>
        public const float ShowAt = FadeTo + 1f, HideAt = FadeTo + 5f;
        static readonly int FadeId = Shader.PropertyToID("_PS2_Fade");

        public static void On(bool on) => Shader.SetGlobalVector(FadeId, on ? new Vector4(FadeFrom, FadeTo, 0f, 0f) : Vector4.zero);

        /// <summary>Where one looks from: the camera, else the player.</summary>
        public static Vector3 Eye(Component player)
        {
            var c = Camera.main;
            return c != null ? c.transform.position : player != null ? player.transform.position : Vector3.zero;
        }

        public static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        /// <summary>Whether a group about <paramref name="at"/> (its people up to <paramref name="spread"/> m from it) is to be shown.</summary>
        public static bool Show(bool shown, Vector3 eye, Vector3 at, float spread)
        {
            float d = Flat(eye, at) - spread;
            return shown ? d < HideAt : d < ShowAt;
        }

        /// <summary>Whether to make a group's people now (a little before they would be shown).</summary>
        public static bool Make(Vector3 eye, Vector3 at, float spread) => Flat(eye, at) - spread < ShowAt + 12f;
    }
}
