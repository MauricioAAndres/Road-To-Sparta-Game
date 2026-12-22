using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>
    /// A shield on the left forearm: scutum (tall rectangle), wooden parma (round) or iron clipeus (round).
    /// Its block numbers apply through Fighter.RecomputeEquipment. With a two-handed weapon or a bow it is slung on
    /// the back (OnBack): it gives no block bonus there and only weighs. The body animator places it every frame;
    /// LateUpdate below is the fallback for the procedural rig.
    /// </summary>
    public class Shield : MonoBehaviour
    {
        public ShieldStats Stats { get; private set; }
        public bool OnBack { get; set; }
        public Transform Pivot => pivot;

        Fighter fighter;
        Transform pivot;
        float scale = 1f;
        static readonly Vector3 RestPos = new Vector3(-0.5f, 1.12f, 0.12f);
        static readonly Quaternion RestRot = Quaternion.Euler(0f, -70f, 0f);
        static readonly Vector3 GuardPos = new Vector3(-0.12f, 1.2f, 0.48f);
        static readonly Quaternion GuardRot = Quaternion.Euler(-5f, -8f, 0f);
        static readonly Vector3 BackPos = new Vector3(0f, 1.15f, -0.2f);
        static readonly Quaternion BackRot = Quaternion.Euler(0f, 180f, 0f);

        public static Shield Attach(Fighter f, Color face) => Attach(f, ShieldLibrary.Scutum, face);

        /// <summary>The same shield made bigger or smaller (the hoplite's aspis covers him from chin to knee).</summary>
        public static Shield Attach(Fighter f, ShieldStats stats, Color face, float size)
        {
            var s = Attach(f, stats, face);
            if (s != null && s.pivot != null) s.pivot.localScale = Vector3.one * size;
            return s;
        }

        public static Shield Attach(Fighter f, ShieldStats stats, Color face)
        {
            var old = f.GetComponent<Shield>();
            if (old != null) old.Remove();

            var s = f.gameObject.AddComponent<Shield>();
            s.fighter = f;
            s.Stats = stats ?? ShieldLibrary.Scutum;
            Transform body = f.BodyRoot != null ? f.BodyRoot : f.transform;
            var rig = f.GetComponentInChildren<Gladiator.Character.HumanoidRig>();
            s.scale = rig != null ? rig.Scale : 1f;
            s.pivot = new GameObject("Shield").transform;
            s.pivot.SetParent(body, false);
            s.pivot.localPosition = RestPos * s.scale;
            s.pivot.localRotation = RestRot;

            var rs = new List<Renderer>(f.FlashRenderers ?? new Renderer[0]);
            s.BuildVisual(face, rs);
            f.FlashRenderers = rs.ToArray();
            LowPolyMesh.BakeAmbient(s.pivot.gameObject, new Color(0.5f, 0.48f, 0.52f), new Color(0.34f, 0.26f, 0.18f));
            f.EquippedShield = s;
            f.RecomputeEquipment();
            return s;
        }

        /// <summary>What is seen of it (to hide it a while: the arm-wrestling).</summary>
        public Transform Visual => pivot;

        /// <summary>Takes the shield off (another one replaces it).</summary>
        public void Remove()
        {
            if (fighter != null && fighter.EquippedShield == this) { fighter.EquippedShield = null; fighter.RecomputeEquipment(); }
            if (pivot != null)
            {
                var keep = new List<Renderer>();
                if (fighter != null && fighter.FlashRenderers != null)
                    foreach (var r in fighter.FlashRenderers) if (r != null && !r.transform.IsChildOf(pivot)) keep.Add(r);
                if (fighter != null) fighter.FlashRenderers = keep.ToArray();
                Destroy(pivot.gameObject);
            }
            Destroy(this);
        }

        void OnDestroy()
        {
            if (fighter != null) fighter.RecomputeEquipment();
        }

        void BuildVisual(Color face, List<Renderer> rs)
        {
            Material bronze = PS2Materials.Get("bronze", PS2Textures.Metal, new Color(0.95f, 0.72f, 0.4f));
            switch (Stats.Shape)
            {
                case ShieldShape.Scutum:
                {
                    Material board = PS2Materials.Get("shield_" + ColorUtility.ToHtmlStringRGB(face), PS2Textures.Cloth, face);
                    rs.Add(PS2Spawn.Box(pivot, "Board", new Vector3(0.58f, 0.86f, 0.06f), Vector3.zero, board).GetComponent<Renderer>());
                    rs.Add(PS2Spawn.Box(pivot, "RimT", new Vector3(0.6f, 0.04f, 0.08f), new Vector3(0, 0.43f, 0), bronze).GetComponent<Renderer>());
                    rs.Add(PS2Spawn.Box(pivot, "RimB", new Vector3(0.6f, 0.04f, 0.08f), new Vector3(0, -0.43f, 0), bronze).GetComponent<Renderer>());
                    rs.Add(PS2Spawn.Box(pivot, "Boss", new Vector3(0.16f, 0.16f, 0.08f), new Vector3(0, 0, 0.05f), bronze).GetComponent<Renderer>());
                    break;
                }
                case ShieldShape.RoundWood:
                {
                    Color paint = Color.Lerp(new Color(0.9f, 0.75f, 0.55f), face, 0.7f);
                    Material wood = PS2Materials.Get("shield_wood_" + ColorUtility.ToHtmlStringRGB(paint), PS2Textures.Wood, paint);
                    Material iron = PS2Materials.Get("metal_dark", PS2Textures.Metal, new Color(0.45f, 0.45f, 0.5f));
                    rs.Add(Disc("Board", 0.31f, 0.05f, 0f, wood));
                    rs.Add(PS2Spawn.Box(pivot, "PlankA", new Vector3(0.6f, 0.03f, 0.055f), new Vector3(0, 0.1f, 0.005f), iron).GetComponent<Renderer>());
                    rs.Add(PS2Spawn.Box(pivot, "PlankB", new Vector3(0.6f, 0.03f, 0.055f), new Vector3(0, -0.1f, 0.005f), iron).GetComponent<Renderer>());
                    rs.Add(Disc("Boss", 0.08f, 0.07f, 0.03f, iron));
                    break;
                }
                case ShieldShape.RoundIron when IsSpartan(face):
                {
                    // the Spartans' aspis: a bronze rim round a red field, and the lambda (Λ, for Lakedaimon) in bronze
                    Material dull = PS2Materials.Get("bronze_dull", PS2Textures.Metal, new Color(0.62f, 0.45f, 0.26f));
                    Material paint = PS2Materials.Get("shield_paint_" + ColorUtility.ToHtmlStringRGB(face), PS2Textures.Cloth, face);
                    rs.Add(Disc("Rim", 0.3f, 0.045f, -0.005f, dull));
                    rs.Add(Disc("Face", 0.272f, 0.05f, 0.005f, bronze));
                    rs.Add(Disc("Paint", 0.245f, 0.052f, 0.006f, paint));
                    // the two legs of the Λ, meeting at the top
                    const float half = 0.155f, foot = 0.112f;
                    float len = Mathf.Sqrt(foot * foot + 4f * half * half), tilt = Mathf.Atan2(foot, 2f * half) * Mathf.Rad2Deg;
                    for (int s = -1; s <= 1; s += 2)
                        rs.Add(PS2Spawn.Box(pivot, s < 0 ? "LambdaL" : "LambdaR", new Vector3(0.045f, len, 0.016f),
                            new Vector3(s * foot * 0.5f, -0.01f, 0.04f), bronze, Quaternion.Euler(0f, 0f, s * tilt)).GetComponent<Renderer>());
                    break;
                }
                case ShieldShape.RoundIron:
                {
                    Material iron = PS2Materials.Get("shield_iron", PS2Textures.Metal, new Color(0.78f, 0.78f, 0.82f));
                    Material dark = PS2Materials.Get("metal_dark", PS2Textures.Metal, new Color(0.45f, 0.45f, 0.5f));
                    Material paint = PS2Materials.Get("shield_paint_" + ColorUtility.ToHtmlStringRGB(face), PS2Textures.Cloth, face);
                    rs.Add(Disc("Rim", 0.3f, 0.045f, -0.005f, dark));
                    rs.Add(Disc("Face", 0.265f, 0.05f, 0.005f, iron));
                    rs.Add(Disc("Paint", 0.2f, 0.052f, 0.006f, paint));
                    rs.Add(Disc("Boss", 0.09f, 0.08f, 0.04f, bronze));
                    break;
                }
                // ---- the campaign's shields (480 BC)
                case ShieldShape.Aspis:
                {
                    // the hoplite's aspis: a wide flat bronze rim (the itys) round a deep bowl; the face painted, and its device
                    bool iron = Stats.Id == "escudo_pesado";
                    Material rimM = iron ? PS2Materials.Get("metal_dark", PS2Textures.Metal, new Color(0.45f, 0.45f, 0.5f)) : PS2Materials.Get("bronze_dull", PS2Textures.Metal, new Color(0.62f, 0.45f, 0.26f));
                    Material shell = iron ? PS2Materials.Get("shield_iron", PS2Textures.Metal, new Color(0.78f, 0.78f, 0.82f)) : bronze;
                    Material paint = PS2Materials.Get("shield_paint_" + ColorUtility.ToHtmlStringRGB(face), PS2Textures.Cloth, face);
                    rs.Add(Disc("Rim", 0.3f, 0.03f, -0.02f, rimM));
                    rs.Add(Disc("Bowl1", 0.262f, 0.04f, 0.0f, shell));
                    rs.Add(Disc("Bowl2", 0.235f, 0.04f, 0.022f, iron ? shell : paint)); // (the bowl's face painted, the rim bare bronze)
                    rs.Add(Disc("Bowl3", 0.2f, 0.04f, 0.04f, iron ? shell : paint));
                    if (IsSpartan(face))
                    {
                        // the lambda (Λ, for Lakedaimon) in bronze
                        const float half = 0.15f, foot = 0.11f;
                        float len = Mathf.Sqrt(foot * foot + 4f * half * half), tilt = Mathf.Atan2(foot, 2f * half) * Mathf.Rad2Deg;
                        for (int s = -1; s <= 1; s += 2)
                            rs.Add(PS2Spawn.Box(pivot, s < 0 ? "LambdaL" : "LambdaR", new Vector3(0.042f, len, 0.016f),
                                new Vector3(s * foot * 0.5f, -0.01f, 0.07f), bronze, Quaternion.Euler(0f, 0f, s * tilt)).GetComponent<Renderer>());
                    }
                    else if (iron)
                        for (int k = 0; k < 8; k++) // the rivets round the iron
                        {
                            float a = k * Mathf.PI / 4f;
                            rs.Add(PS2Spawn.Box(pivot, "Rivet" + k, new Vector3(0.03f, 0.03f, 0.02f), new Vector3(Mathf.Cos(a) * 0.22f, Mathf.Sin(a) * 0.22f, 0.047f), rimM).GetComponent<Renderer>());
                        }
                    else
                    {
                        // a device in bronze: a ring, and a star of rays in it
                        rs.Add(Disc("Ring", 0.1f, 0.016f, 0.066f, bronze));
                        rs.Add(Disc("RingIn", 0.075f, 0.02f, 0.068f, paint));
                        for (int k = 0; k < 4; k++)
                            rs.Add(PS2Spawn.Box(pivot, "Ray" + k, new Vector3(0.025f, 0.3f, 0.014f), new Vector3(0, 0, 0.072f), bronze, Quaternion.Euler(0f, 0f, k * 45f)).GetComponent<Renderer>());
                    }
                    break;
                }
                case ShieldShape.Boeotian:
                case ShieldShape.Taka:
                {
                    // the violin: two ovals one above the other, a narrow waist, so a notch bites into each side.
                    // The Thebans' in bronze and paint with Heracles' club; the Persians' small taka in wicker with a boss.
                    bool taka = Stats.Shape == ShieldShape.Taka;
                    Material edge = taka ? PS2Materials.Get("leather", PS2Textures.Leather, Color.white) : PS2Materials.Get("bronze_dull", PS2Textures.Metal, new Color(0.62f, 0.45f, 0.26f));
                    Color body = taka ? Color.Lerp(new Color(0.75f, 0.62f, 0.4f), face, 0.5f) : face;
                    Material bodyM = taka ? PS2Materials.Get("wicker_" + ColorUtility.ToHtmlStringRGB(body), PS2Textures.Wood, body)
                                          : PS2Materials.Get("shield_paint_" + ColorUtility.ToHtmlStringRGB(body), PS2Textures.Cloth, body);
                    float r = 0.21f, dy = 0.15f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        rs.Add(Oval(s < 0 ? "EdgeLo" : "EdgeHi", r + 0.022f, r * 0.85f + 0.022f, 0.035f, -0.01f, new Vector2(0f, s * dy), edge));
                        rs.Add(Oval(s < 0 ? "BodyLo" : "BodyHi", r, r * 0.85f, 0.045f, 0.004f, new Vector2(0f, s * dy), bodyM));
                    }
                    rs.Add(PS2Spawn.Box(pivot, "WaistEdge", new Vector3(0.3f, 0.2f, 0.035f), new Vector3(0, 0, -0.01f), edge).GetComponent<Renderer>());
                    rs.Add(PS2Spawn.Box(pivot, "Waist", new Vector3(0.26f, 0.2f, 0.045f), new Vector3(0, 0, 0.004f), bodyM).GetComponent<Renderer>());
                    if (taka) rs.Add(Disc("Boss", 0.07f, 0.06f, 0.035f, bronze));
                    else
                    {
                        // Heracles' club, the device of Thebes
                        rs.Add(PS2Spawn.Box(pivot, "Club", new Vector3(0.05f, 0.36f, 0.016f), new Vector3(0, 0.02f, 0.035f), bronze, Quaternion.Euler(0f, 0f, 18f)).GetComponent<Renderer>());
                        rs.Add(PS2Spawn.Box(pivot, "ClubHead", new Vector3(0.09f, 0.12f, 0.018f), new Vector3(-0.045f, 0.18f, 0.036f), bronze, Quaternion.Euler(0f, 0f, 18f)).GetComponent<Renderer>());
                    }
                    break;
                }
                case ShieldShape.Spara:
                {
                    // the Persian infantry's tall wicker shield: canes woven through leather, a stiff leather top
                    Color reed = Color.Lerp(new Color(0.78f, 0.66f, 0.42f), face, 0.4f);
                    Material wick = PS2Materials.Get("wicker_" + ColorUtility.ToHtmlStringRGB(reed), PS2Textures.Wood, reed);
                    Material darkReed = PS2Materials.Get("wicker_" + ColorUtility.ToHtmlStringRGB(reed * 0.7f), PS2Textures.Wood, reed * 0.7f);
                    Material hide = PS2Materials.Get("leather", PS2Textures.Leather, Color.white);
                    rs.Add(PS2Spawn.Box(pivot, "Board", new Vector3(0.52f, 1.02f, 0.035f), Vector3.zero, wick).GetComponent<Renderer>());
                    for (int k = 0; k < 6; k++)
                        rs.Add(PS2Spawn.Box(pivot, "Weave" + k, new Vector3(0.53f, 0.035f, 0.04f), new Vector3(0, -0.4f + k * 0.16f, 0.004f), darkReed).GetComponent<Renderer>());
                    for (int s = -1; s <= 1; s += 2)
                        rs.Add(PS2Spawn.Box(pivot, s < 0 ? "SideL" : "SideR", new Vector3(0.035f, 1.04f, 0.045f), new Vector3(s * 0.265f, 0, 0), hide).GetComponent<Renderer>());
                    rs.Add(PS2Spawn.Box(pivot, "Top", new Vector3(0.56f, 0.07f, 0.05f), new Vector3(0, 0.52f, 0), hide).GetComponent<Renderer>());
                    rs.Add(PS2Spawn.Box(pivot, "Foot", new Vector3(0.56f, 0.05f, 0.05f), new Vector3(0, -0.52f, 0), hide).GetComponent<Renderer>());
                    break;
                }
                case ShieldShape.Pelta:
                {
                    // the Thracian pelta: a crescent of wicker and goatskin, the horns up, a hollow between them
                    Color hideC = Color.Lerp(new Color(0.62f, 0.48f, 0.32f), face, 0.5f);
                    Material skin = PS2Materials.Get("pelta_" + ColorUtility.ToHtmlStringRGB(hideC), PS2Textures.Leather, hideC);
                    Material rimM = PS2Materials.Get("leather", PS2Textures.Leather, new Color(0.55f, 0.4f, 0.28f));
                    const float R = 0.3f; const int N = 15;
                    for (int i = 0; i < N; i++)
                    {
                        float x = -R + (i + 0.5f) * (2f * R / N), u = x / R;
                        float bottom = -Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)) * 0.26f - 0.02f;
                        float top = 0.17f - Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)) * 0.13f; // (the hollow: low in the middle, the horns high)
                        float h = top - bottom;
                        rs.Add(PS2Spawn.Box(pivot, "Slice" + i, new Vector3(2f * R / N + 0.004f, h, 0.04f), new Vector3(x, (top + bottom) * 0.5f, 0f), skin).GetComponent<Renderer>());
                        rs.Add(PS2Spawn.Box(pivot, "Lip" + i, new Vector3(2f * R / N + 0.004f, 0.025f, 0.05f), new Vector3(x, top, 0f), rimM).GetComponent<Renderer>());
                    }
                    rs.Add(Disc("Boss", 0.055f, 0.05f, 0.03f, bronze));
                    break;
                }
                case ShieldShape.Wicker:
                {
                    // a bandit's round of woven twigs: rings of darker withy
                    Color reed = Color.Lerp(new Color(0.7f, 0.58f, 0.38f), face, 0.3f);
                    Material wick = PS2Materials.Get("wicker_" + ColorUtility.ToHtmlStringRGB(reed), PS2Textures.Wood, reed);
                    Material darkReed = PS2Materials.Get("wicker_" + ColorUtility.ToHtmlStringRGB(reed * 0.65f), PS2Textures.Wood, reed * 0.65f);
                    rs.Add(Disc("Board", 0.29f, 0.04f, 0f, darkReed));
                    rs.Add(Disc("Ring1", 0.26f, 0.045f, 0.002f, wick));
                    rs.Add(Disc("Ring2", 0.19f, 0.05f, 0.004f, darkReed));
                    rs.Add(Disc("Ring3", 0.16f, 0.055f, 0.006f, wick));
                    rs.Add(Disc("Ring4", 0.09f, 0.06f, 0.008f, darkReed));
                    break;
                }
            }
        }

        /// <summary>An oval plate facing +Z (a disc stretched), centred at (c.x, c.y).</summary>
        Renderer Oval(string name, float rx, float ry, float thickness, float z, Vector2 c, Material mat)
        {
            var r = Disc(name, rx, thickness, z, mat);
            r.transform.localScale = new Vector3(1f, 1f, ry / rx);
            r.transform.localPosition += new Vector3(c.x, c.y, 0f);
            return r;
        }

        /// <summary>The Spartans' red (their aspis carries the lambda).</summary>
        public static readonly Color SpartanRed = new Color(0.6f, 0.08f, 0.06f);
        static bool IsSpartan(Color c) => Mathf.Abs(c.r - SpartanRed.r) < 0.03f && Mathf.Abs(c.g - SpartanRed.g) < 0.03f && Mathf.Abs(c.b - SpartanRed.b) < 0.03f;

        Renderer Disc(string name, float radius, float thickness, float z, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(pivot, false);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // cylinder axis Y -> facing +Z
            go.transform.localPosition = new Vector3(0f, 0f, z - thickness * 0.5f);
            go.AddComponent<MeshFilter>().sharedMesh = LowPolyMesh.Cylinder(radius, thickness, 10);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; // PS3 look only
            mr.receiveShadows = false;
            return mr;
        }

        void LateUpdate()
        {
            if (fighter == null || pivot == null || fighter.State == FighterState.Dead) return;
            bool guard = fighter.State == FighterState.Blocking && !OnBack;
            float k = 1f - Mathf.Exp(-20f * Time.deltaTime);
            Vector3 pos = OnBack ? BackPos : guard ? GuardPos : RestPos;
            Quaternion rot = OnBack ? BackRot : guard ? GuardRot : RestRot;
            pivot.localPosition = Vector3.Lerp(pivot.localPosition, pos * scale, k);
            pivot.localRotation = Quaternion.Slerp(pivot.localRotation, rot, k);
        }
    }
}
