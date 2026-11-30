using UnityEngine;
using UnityEngine.Rendering;

namespace Gladiator.PS2Style
{
    /// <summary>
    /// The hoplites' weapon rack, built in boxes so that everything on it really rests on something (the generated
    /// model left its spears standing in the air): two posts on their feet, a bar at the top and a rail low in front;
    /// three spears stand with their butts on the rail and lean back against the top bar, a short sword lies across two
    /// pegs, and a round shield hangs on the outer side of each post. Faces +z; <see cref="ModelProps.Spawn"/> builds
    /// it for "weapon_rack".
    /// </summary>
    public static class WeaponRackProp
    {
        /// <summary>Its height without the spears (they rise above it), metres at scale 1.</summary>
        public const float Height = 1.9f;

        public static GameObject Build(Transform parent, Vector3 pos, float height, float yaw, bool shadows, float cullScreen)
        {
            var root = new GameObject("weapon_rack");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            root.transform.localScale = Vector3.one * (height / Height);
            var t = root.transform;

            var wood = PS2Materials.Get("rack_wood", PS2Textures.Wood, new Color(0.72f, 0.55f, 0.36f));
            var dark = PS2Materials.Get("rack_wood_dark", PS2Textures.Wood, new Color(0.5f, 0.37f, 0.24f));
            var haft = PS2Materials.Get("wood", PS2Textures.Wood, Color.white);
            var iron = PS2Materials.Get("metal_dark", PS2Textures.Metal, new Color(0.45f, 0.45f, 0.5f));
            var steel = PS2Materials.Get("rack_steel", PS2Textures.Metal, new Color(0.82f, 0.82f, 0.86f));
            var bronze = PS2Materials.Get("brass", PS2Textures.Metal, new Color(1f, 0.78f, 0.35f));
            var leather = PS2Materials.Get("leather", PS2Textures.Leather, Color.white);
            var red = PS2Materials.Get("rack_shield_red", PS2Textures.Metal, new Color(0.62f, 0.1f, 0.07f));

            // the frame
            const float postX = 0.85f, topY = 1.42f, railY = 0.18f, railZ = 0.32f;
            foreach (float x in new[] { -postX, postX })
            {
                PS2Spawn.Box(t, "Foot", new Vector3(0.13f, 0.12f, 0.8f), new Vector3(x, 0.06f, 0.08f), dark);
                PS2Spawn.Box(t, "Post", new Vector3(0.1f, 1.5f, 0.1f), new Vector3(x, 0.12f + 0.75f, 0f), wood);
                PS2Spawn.Box(t, "Cap", new Vector3(0.14f, 0.06f, 0.14f), new Vector3(x, 1.65f, 0f), dark);
                // a brace from the back of the foot to the post
                PS2Spawn.Box(t, "Brace", new Vector3(0.06f, 0.06f, 0.5f), new Vector3(x, 0.3f, -0.17f), dark, Quaternion.Euler(-45f, 0f, 0f));
            }
            PS2Spawn.Box(t, "TopBar", new Vector3(1.86f, 0.1f, 0.1f), new Vector3(0f, topY, 0f), wood);
            PS2Spawn.Box(t, "MidBar", new Vector3(1.6f, 0.07f, 0.07f), new Vector3(0f, 0.72f, 0f), dark);
            PS2Spawn.Box(t, "Rail", new Vector3(1.9f, 0.08f, 0.1f), new Vector3(0f, railY, railZ), wood);
            // the rail sits on the feet: blocks under it where it crosses them
            foreach (float x in new[] { -postX, postX })
                PS2Spawn.Box(t, "RailBlock", new Vector3(0.12f, 0.02f, 0.1f), new Vector3(x, 0.13f, railZ), dark);

            // three spears: the butt in a notch of the rail, the haft against the front of the top bar
            foreach (float x in new[] { -0.55f, -0.25f, 0.05f })
            {
                Vector3 butt = new Vector3(x, railY + 0.04f, railZ);
                Vector3 rest = new Vector3(x, topY, 0.05f + 0.024f);
                Vector3 dir = (rest - butt).normalized;
                var sp = new GameObject("Spear").transform;
                sp.SetParent(t, false);
                sp.localPosition = butt;
                sp.localRotation = Quaternion.LookRotation(dir, Vector3.forward);
                const float L = 2.15f;
                PS2Spawn.Box(sp, "Butt", new Vector3(0.06f, 0.06f, 0.07f), new Vector3(0f, 0f, 0.035f), iron);
                PS2Spawn.Box(sp, "Haft", new Vector3(0.045f, 0.045f, L), new Vector3(0f, 0f, 0.07f + L * 0.5f), haft);
                PS2Spawn.Box(sp, "Socket", new Vector3(0.06f, 0.06f, 0.1f), new Vector3(0f, 0f, 0.07f + L + 0.05f), iron);
                PS2Spawn.Box(sp, "Blade", new Vector3(0.1f, 0.02f, 0.3f), new Vector3(0f, 0f, 0.07f + L + 0.25f), steel);
                PS2Spawn.Box(sp, "Point", new Vector3(0.05f, 0.02f, 0.08f), new Vector3(0f, 0f, 0.07f + L + 0.44f), steel);
                PS2Spawn.Box(t, "Notch", new Vector3(0.09f, 0.03f, 0.12f), new Vector3(x, railY + 0.055f, railZ), dark);
            }

            // a short sword across two pegs at the front of the top bar
            foreach (float x in new[] { 0.32f, 0.66f })
                PS2Spawn.Box(t, "Peg", new Vector3(0.04f, 0.04f, 0.16f), new Vector3(x, topY - 0.02f, 0.12f), dark);
            {
                var sw = new GameObject("Sword").transform;
                sw.SetParent(t, false);
                sw.localPosition = new Vector3(0.02f, topY + 0.02f, 0.15f); // the tip short of the post
                sw.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.forward);
                PS2Spawn.Box(sw, "Pommel", new Vector3(0.07f, 0.07f, 0.05f), new Vector3(0f, 0f, -0.04f), bronze);
                PS2Spawn.Box(sw, "Grip", new Vector3(0.045f, 0.045f, 0.16f), new Vector3(0f, 0f, 0.06f), leather);
                PS2Spawn.Box(sw, "Guard", new Vector3(0.2f, 0.04f, 0.045f), new Vector3(0f, 0f, 0.16f), bronze);
                PS2Spawn.Box(sw, "Blade", new Vector3(0.075f, 0.02f, 0.52f), new Vector3(0f, 0f, 0.44f), steel);
                PS2Spawn.Box(sw, "Tip", new Vector3(0.04f, 0.02f, 0.07f), new Vector3(0f, 0f, 0.73f), steel);
            }

            // a round shield hung on the outer side of each post
            foreach (float s in new[] { -1f, 1f })
            {
                var sh = new GameObject("Shield").transform;
                sh.SetParent(t, false);
                sh.localPosition = new Vector3(s * (postX + 0.05f), 1.02f, 0f);
                sh.localRotation = Quaternion.Euler(0f, 0f, s * -90f) * Quaternion.Euler(0f, 0f, 0f); // its face (local y) out along x
                Disc(sh, "Rim", 0.9f, 0.035f, 0.02f, bronze);
                Disc(sh, "Face", 0.78f, 0.04f, 0.035f, red);
                Disc(sh, "Boss", 0.2f, 0.05f, 0.06f, bronze);
                PS2Spawn.Box(t, "Hook", new Vector3(0.12f, 0.04f, 0.04f), new Vector3(s * (postX + 0.06f), 1.46f, 0f), iron);
            }

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.9f, 0.05f);
            col.size = new Vector3(2.05f, 1.8f, 0.8f);

            var rends = root.GetComponentsInChildren<Renderer>();
            foreach (var r in rends)
            {
                r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            if (cullScreen > 0f)
            {
                var lod = root.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(cullScreen, rends) });
                lod.RecalculateBounds();
            }
            return root;
        }

        /// <summary>A flat disc (a squat cylinder) of <paramref name="diameter"/> along the parent's local up, raised by <paramref name="lift"/>.</summary>
        static void Disc(Transform parent, string name, float diameter, float thick, float lift, Material mat)
        {
            // the cylinder's base is at y = 0: centred on lift
            PS2Spawn.Mesh(parent, name, LowPolyMesh.Cylinder(diameter * 0.5f, thick, 14), new Vector3(0f, lift - thick * 0.5f, 0f), mat);
        }
    }
}
