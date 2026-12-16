using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;
using Ring = Gladiator.Character.SkinnedMeshBuilder.Ring;
using SK = Gladiator.Character.SomaSkeleton;

namespace Gladiator.Character
{
    /// <summary>The built character: SOMA joints + one skinned mesh. Lives under the fighter's body root.</summary>
    public class HumanoidRig : MonoBehaviour
    {
        public CharacterAppearance Appearance;
        public ArmorSet Armor;
        public BodyMetrics Metrics;
        public Transform[] Bones;
        public SkinnedMeshRenderer Renderer;
        public int Triangles;
        /// <summary>Built at the hero's detail (the player: rounder, a face with more to it).</summary>
        public bool Hero;

        /// <summary>Where a grip lies in the right hand, from the wrist (zero: a hand that does not close), and whether the
        /// mesh has the closed hands to blend to.</summary>
        public Vector3 GripOut;
        public bool Closes;
        float gripL = -1f, gripR = -1f;
        public Vector3 GripPoint(bool left)
        {
            Transform h = Bones[left ? SomaSkeleton.LeftHand : SomaSkeleton.RightHand];
            return h.position + h.rotation * new Vector3(left ? -GripOut.x : GripOut.x, GripOut.y, GripOut.z);
        }
        /// <summary>How closed each hand is, 0 open to 1 round a grip.</summary>
        public void Close(float left, float right, float step)
        {
            if (!Closes) return;
            gripL = gripL < 0f ? left : Mathf.MoveTowards(gripL, left, step); gripR = gripR < 0f ? right : Mathf.MoveTowards(gripR, right, step);
            Renderer.SetBlendShapeWeight(0, gripL * 100f); Renderer.SetBlendShapeWeight(1, gripR * 100f);
        }

        public float Height => Metrics.H;
        public float Scale => Metrics.S;
        public Transform Bone(int i) => Bones[i];
    }

    /// <summary>
    /// Procedural low-poly PS2 gladiator (~1.5k triangles) skinned to the 30-joint SOMA skeleton.
    /// Everything is driven by <see cref="CharacterAppearance"/>: proportions, muscle/fat volume, face, hair,
    /// beard, clothes, armour and helmet. Rebuilding takes a couple of milliseconds, so the creator simply
    /// rebuilds the whole character whenever a slider moves.
    /// </summary>
    public static class HumanoidBuilder
    {
        public const int Skin = 0, Cloth = 1, Leather = 2, Metal = 3, Hair = 4, Dark = 5, Crest = 6, Cloth2 = 7, Under = 8, White = 9, Scar = 10, Trim = 11, Plain = 12, BodySkin = 13, Iris = 14, Stubble = 15, BeardHair = 16, HeroHead = 17, HeroWear = 18;

        static int TorsoSeg = 12, LimbSeg = 8, HeadSeg = 12;

        /// <summary>Phase 1 of the tunic's silhouette (slimmer shoulders and chest, thinner cloth and borders).
        /// true builds the tunic as it was before, to compare or to go back: shoulder ring x1.08 and raised 1.5 cm,
        /// chest fit 1.06, cloth 6 mm over the body, neckline border 3.4 cm, hem border 4.5 cm.</summary>
        public static bool LegacyTunic = false;
        /// <summary>Test only: the short tunic's sleeves in the second cloth colour and its skirt in the undershirt
        /// grey, to see which piece makes which shape.</summary>
        public static bool DebugTunicParts = false;
        /// <summary>Phase 2 of the tunic's geometry: a shoulder line that lies on the skin's slope up to the neck, closer
        /// sides, a skirt with less room at the sides, a flatter neckline border and lighter short sleeves.
        /// false = phase 1, as it was.</summary>
        public static bool TunicV2 = true;
        /// <summary>The upper back, the tops of the shoulders and the sides of the chest also hang from the collarbones
        /// (skin and everything over it). The pose rolls the shoulders back and down, the arm's root ~6 cm behind
        /// where the mesh was built; on the chest bone alone the torso stayed put and the tops of the arms stood out
        /// of the back like two pads, which every sleeve copied. false = the chest bone alone, as it was.</summary>
        public static bool ShoulderSkin = true;
        /// <summary>Under a tunic's skirt the thighs are painted in the tunic's cloth, from a little above the hem up:
        /// when a jump, a crouch or a kick pushes a thigh through the skirt it shows as more of the skirt, not skin.</summary>
        public static bool ThighUnderSkirt = true;
        /// <summary>Short tunic: a closed round neck at the base of the neck (false: the old U scoop, open 0.6) and a hem
        /// as wide as the hips (false: 5% wider).</summary>
        public static bool CrewNeck = true;
        /// <summary>The neck grows out of the torso's top ring instead of starting lower inside it (false: the old neck,
        /// whose base left the top ring's rim standing round it like a collar of skin, worst in front).</summary>
        public static bool SmoothNeck = true;
        /// <summary>The tunic's skirt hangs as cloth (SkirtCloth: it swings and falls like the cloak) instead of being
        /// part of the skinned body. False: the skinned skirt as before.</summary>
        public static bool ClothSkirt = true;
        /// <summary>The back of the neck and the trapezius under it slimmer (it read as a turtle's neck from the side).</summary>
        public static bool SlimNape = true;
        /// <summary>Under a tunic's skirt the short bracae are smooth, tight briefs (they hung out under the skirt).</summary>
        public static bool Briefs = true;
        /// <summary>The hero (the player, the creator) gets the body modelled in Blender (<see cref="AuthoredBody"/>)
        /// instead of the lofted one; head, hair, beard and clothes stay as they are.</summary>
        public static bool UseAuthoredBody = true;
        static bool hero;

        /// <summary>Builds the character. <paramref name="armor"/> = what it wears (null: the old helmet/manica/greaves fields).
        /// <paramref name="heroDetail"/>: the player's body, rounder (20 sides about the torso and head, 12 about the limbs,
        /// against 12 and 8) and with a fuller face (eyes with their whites, a stern brow, lips, a scar).</summary>
        public static HumanoidRig Build(Transform parent, CharacterAppearance a, Color sky, Color ground, ArmorSet armor = null, bool heroDetail = false)
        {
            hero = heroDetail;
            TorsoSeg = heroDetail ? 20 : 12; LimbSeg = heroDetail ? 12 : 8; HeadSeg = heroDetail ? 20 : 12;
            try { return BuildNow(parent, a, sky, ground, armor); }
            finally { hero = false; TorsoSeg = 12; LimbSeg = 8; HeadSeg = 12; }
        }

        static HumanoidRig BuildNow(Transform parent, CharacterAppearance a, Color sky, Color ground, ArmorSet armor)
        {
            a.MigrateClothes();
            armor = armor ?? ArmorSet.FromLegacy(a);
            bool authored = UseAuthoredBody && hero && AuthoredBody.Available;
            // the player's own model comes dressed and with its own build: none of our clothes on it, and the skeleton
            // takes its proportions (the sliders for height, posture and shoulders still count)
            bool own = authored && AuthoredBody.IsWhole(a);
            var worn = a;
            if (own)
            {
                worn = a.Clone();
                worn.Shirt = worn.Pants = worn.Shoes = 0;
                worn.Muscle = 0.6f; worn.Fat = 0.25f; worn.Shoulders = worn.LegLength = worn.ArmLength = worn.NeckLength = worn.Neck = worn.HeadSize = 0.5f;
            }
            bool ownTunic = own && a.Shirt > 0 && AuthoredBody.HasTunic, tunicTop = armor[ArmorSlot.Chest] == null;   // (under a breastplate only its skirt)
            var m = new BodyMetrics(worn);
            if (own) AuthoredBody.FitSkeleton(m);
            var go = new GameObject("Humanoid");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<HumanoidRig>();
            rig.Appearance = a.Clone();
            rig.Armor = armor;
            rig.Metrics = m;
            rig.Bones = SK.Create(go.transform, m.Joints);

            var b = new SkinnedMeshBuilder();
            var ctx = new Ctx { A = worn, M = m, B = b, Armor = armor, Authored = authored };
            if (ShoulderSkin) b.WeightRemap = ctx.ShoulderWeights;
            b.Mute = authored;
            ctx.BuildBody();
            b.Mute = false;
            Matrix4x4[] armBind = authored ? AuthoredBody.Emit(b, m, a, BodySkin, ctx.UnderClothes, HeroHead, HeroWear, ownTunic, tunicTop) : null;
            ctx.BuildHead();
            ctx.BuildClothes();
            if (ownTunic) ctx.Skirt = AuthoredBody.EmitTunic(b, m, Cloth, Trim, TrimHeight * 2f, tunicTop);
            if (own && AuthoredBody.HasTunic) ctx.OwnGear(ownTunic, a.Shoes == 1);
            b.Occlusion = ctx.Occlusion;

            Mesh mesh = b.Build("Gladiator_" + a.Name, sky, ground, out int[] used);
            var bind = new Matrix4x4[SK.Count];
            Transform[] skinBones = rig.Bones;
            for (int i = 0; i < SK.Count; i++)
                bind[i] = rig.Bones[i].worldToLocalMatrix * go.transform.localToWorldMatrix;
            if (armBind != null)
            {
                var all2 = new Matrix4x4[SK.Count + armBind.Length];
                var bones2 = new Transform[all2.Length];
                for (int i = 0; i < SK.Count; i++) { all2[i] = bind[i]; bones2[i] = rig.Bones[i]; }
                for (int i = 0; i < armBind.Length; i++) { all2[SK.Count + i] = armBind[i]; bones2[SK.Count + i] = rig.Bones[AuthoredBody.ArmBones[i]]; }
                bind = all2; skinBones = bones2;
            }
            mesh.bindposes = bind;
            if (own) { rig.GripOut = AuthoredBody.GripOut(m); rig.Closes = armor[ArmorSlot.Gloves] == null && AuthoredBody.AddGrips(mesh, m); }

            var skinGo = new GameObject("Mesh");
            skinGo.transform.SetParent(go.transform, false);
            var smr = skinGo.AddComponent<SkinnedMeshRenderer>();
            // Vertices are in the Humanoid object's space; the renderer sits at the same place.
            smr.sharedMesh = mesh;
            smr.bones = skinBones;
            smr.rootBone = rig.Bones[SK.Hips];
            smr.updateWhenOffscreen = true;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; // PS3 look only
            smr.receiveShadows = false;
            smr.skinnedMotionVectors = false;
            armorForMaterials = armor;
            var all = Materials(a);
            if (ownTunic) all[Trim] = FineTrim(a.ClothTint);
            if (own)
            {
                // its hair and beard: one colour, in strands; its painted brows in that colour too (black ones as they are)
                all[BeardHair] = PS2Materials.Get("herohair_" + ColorUtility.ToHtmlStringRGB(a.HairTint), PS2Textures.Strands, a.HairTint * 1.2f + new Color(0.02f, 0.017f, 0.014f));
                if (a.HairColor != 1)
                    all[HeroHead] = PS2Materials.Get("herohead_" + ColorUtility.ToHtmlStringRGB(a.SkinColor) + ColorUtility.ToHtmlStringRGB(a.HairTint), AuthoredBody.HeadShadeBrows(ColorUtility.ToHtmlStringRGB(a.SkinColor) + ColorUtility.ToHtmlStringRGB(a.HairTint), a.HairTint, HeroTone(a)), HeroTone(a));
            }
            var mats = new Material[used.Length];
            for (int i = 0; i < used.Length; i++) mats[i] = PS2Materials.Person(all[used[i]], used[i] == Metal ? 0.3f : used[i] == Leather ? 0.06f : used[i] == Hair || used[i] == White ? 0.08f : 0.025f, true); // (far off they thin out, not pop; only the bronze shines; no holes from inside)
            smr.sharedMaterials = mats;

            rig.Renderer = smr;
            rig.Triangles = b.TriangleCount;
            if (ctx.Skirt != null)
            {
                Material Mat(int id) { int i = System.Array.IndexOf(used, id); return i >= 0 ? mats[i] : PS2Materials.Person(all[id], 0.025f, true); }
                SkirtCloth.Attach(rig, ctx.Skirt, Mat(ctx.Skirt.Mat), Mat(Trim), sky, ground);
            }
            rig.Hero = hero;
            return rig;
        }

        static ArmorSet armorForMaterials;

        static Color UnderTint(ArmorSet set)
        {
            bool heavy = set != null && ((set[ArmorSlot.Chest] != null && set[ArmorSlot.Chest].Heavy) ||
                                         (set[ArmorSlot.Shoulders] != null && set[ArmorSlot.Shoulders].Heavy));
            return heavy ? new Color(0.13f, 0.12f, 0.12f) : new Color(0.42f, 0.41f, 0.4f);
        }

        static Material[] Materials(CharacterAppearance a)
        {
            string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
            return new[]
            {
                PS2Materials.Get("skin_" + Hex(a.SkinColor), PS2Textures.Skin, a.SkinColor),
                PS2Materials.Get("cloth_" + Hex(a.ClothTint), PS2Textures.Cloth, a.ClothTint),
                PS2Materials.Get("leather_body", PS2Textures.Leather, new Color(0.56f, 0.43f, 0.34f)),   // dark: the belt, the sandals, the bracers mark the body's line
                PS2Materials.Get("metal_" + Hex(a.MetalTint), PS2Textures.Metal, a.MetalTint),
                PS2Materials.Get("hair_" + Hex(a.HairTint), PS2Textures.Cloth, a.HairTint),
                PS2Materials.Flat(new Color(0.09f, 0.06f, 0.05f)),
                PS2Materials.Get("cloth_" + Hex(a.CrestTint), PS2Textures.Cloth, a.CrestTint),
                PS2Materials.Get("cloth_" + Hex(a.PantsTint), PS2Textures.Cloth, a.PantsTint),
                // Undershirt worn under chest/shoulder armour: black under iron, grey under leather.
                PS2Materials.Get("cloth_" + Hex(UnderTint(armorForMaterials)), PS2Textures.Cloth, UnderTint(armorForMaterials)),
                // the whites of the eyes: a clean warm white that lights itself a little (deep in the socket under the brow the
                // light and the blue ambient turned them grey-blue)
                PS2Materials.Get("eyewhite", PS2Textures.White, new Color(0.9f, 0.87f, 0.82f), emission: new Color(0.22f, 0.21f, 0.19f)),
                PS2Materials.Get("skin_" + Hex(Scarred(a.SkinColor)), PS2Textures.Skin, Scarred(a.SkinColor)), // an old scar
                TrimMaterial(a.ClothTint),                                                              // the tunic's border
                PS2Materials.Get("plain_" + Hex(a.PantsTint), PS2Textures.White, a.PantsTint),       // smooth cloth with no weave (the briefs)
                PS2Materials.Get("bodyskin_" + Hex(a.SkinColor), AuthoredBody.Shade != null ? AuthoredBody.Shade : PS2Textures.Skin, AuthoredBody.Shade != null ? a.SkinColor * AuthoredBody.ShadeTint : a.SkinColor), // the authored body, its shading painted in
                PS2Materials.Get("iris", PS2Textures.White, new Color(0.36f, 0.23f, 0.13f), emission: new Color(0.08f, 0.05f, 0.03f)), // the iris round the pupil, brown
                PS2Materials.Get("stubble_" + Hex(a.SkinColor) + Hex(a.HairTint), PS2Textures.Skin, Color.Lerp(a.SkinColor, a.HairTint, 0.38f)), // a beard's thin edge: the skin through the hair
                PS2Materials.Get("beard_" + Hex(a.HairTint), PS2Textures.Strands, a.HairTint * 1.35f + new Color(0.02f, 0.017f, 0.014f)), // the short beard: its strands (a little lighter than the hair, or black shows none)
                PS2Materials.Get("herohead_" + Hex(a.SkinColor), AuthoredBody.HeadShade != null ? AuthoredBody.HeadShade : PS2Textures.Skin, HeroTone(a)), // the player's own model, its painted skin in the tone picked
                PS2Materials.Get("herowear", AuthoredBody.HeadShade != null ? AuthoredBody.HeadShade : PS2Textures.Skin, Color.white), // what it wears, as painted
            };
        }

        /// <summary>The tone picked over the one a new hero starts with (as the model was painted).</summary>
        static Color HeroTone(CharacterAppearance a)
        {
            Color c = a.SkinColor, o = new CharacterAppearance().SkinColor;
            return new Color(c.r / o.r, c.g / o.g, c.b / o.b, 1f);
        }

        /// <summary>The tunic's border: a band darker than the cloth with a Greek key in a lighter, golden tone.</summary>
        static Material TrimMaterial(Color cloth)
        {
            Color t = Color.Lerp(cloth * 0.75f, new Color(0.78f, 0.56f, 0.28f), 0.4f);
            var m = PS2Materials.Get("trim_" + ColorUtility.ToHtmlStringRGB(t), PS2Textures.Meander, t);
            m.SetTextureScale("_BaseMap", new Vector2(TrimKeys, 1f / (TrimHeight * 2f)));   // (Loft: v runs 2 per metre)
            return m;
        }
        /// <summary>The player's own tunic's: finer, twelve pairs of keys to the hem.</summary>
        static Material FineTrim(Color cloth)
        {
            Color t = Color.Lerp(cloth * 0.75f, new Color(0.86f, 0.58f, 0.3f), 0.62f);
            var m = PS2Materials.Get("finetrim_" + ColorUtility.ToHtmlStringRGB(t), PS2Textures.MeanderFine, t);
            m.SetTextureScale("_BaseMap", new Vector2(12f, 1f / (TrimHeight * 2f)));
            return m;
        }
        /// <summary>How tall the border is (body scale 1), and how many pairs of keys go round.</summary>
        const float TrimHeight = 0.045f;
        const float TrimKeys = 7f;

        static Color Scarred(Color skin) => Color.Lerp(skin, new Color(0.8f, 0.66f, 0.62f), 0.35f);

        // ======================================================================================
        class Ctx
        {
            public CharacterAppearance A;
            public BodyMetrics M;
            public SkinnedMeshBuilder B;
            public ArmorSet Armor;
            public SkirtCloth.Data Skirt;
            /// <summary>The body is the authored one (<see cref="AuthoredBody"/>); the tunics are then cut from it.</summary>
            public bool Authored;
            bool BodyTunic => Authored && !LegacyTunic && A.Shirt >= 1 && A.Shirt <= 5;   // the tunic's skirt, when it is cloth (ClothSkirt)
            readonly Dictionary<int, List<Ring>> hands = new Dictionary<int, List<Ring>>();
            readonly Dictionary<int, List<Ring>> feet = new Dictionary<int, List<Ring>>();
            ArmorPiece Piece(ArmorSlot s) => Armor != null ? Armor[s] : null;
            int Mat(ArmorPiece p) => p.Heavy ? Metal : Leather;
            readonly List<(float y, Ring r)> torso = new List<(float, Ring)>();
            readonly Dictionary<int, List<Ring>> arms = new Dictionary<int, List<Ring>>();
            readonly Dictionary<int, List<Ring>> legs = new Dictionary<int, List<Ring>>();

            float S => M.S;
            float HS => M.HeadScale;

            /// <summary>Soft shadow painted into the folds: under the belt, under the chin and the beard, in the armpits.</summary>
            public float Occlusion(Vector3 p)
            {
                float occ = 1f;
                // under the belt (on the body, not the hands hanging beside it)
                float by = M.HipsY + 0.02f * S, legX = Mathf.Abs(M.Joints[SK.LeftLeg].x);
                if (Mathf.Abs(p.x) < legX * 2.3f)
                {
                    float below = (by - 0.03f * S) - p.y, above = p.y - (by + 0.03f * S);
                    if (below >= 0f && below < 0.12f * S) occ *= Mathf.Lerp(0.54f, 1f, Mathf.SmoothStep(0f, 1f, below / (0.13f * S)));
                    if (above >= 0f && above < 0.06f * S) occ *= Mathf.Lerp(0.7f, 1f, above / (0.06f * S));
                }
                // the neck, darkest right under the chin and the beard's underside
                Vector3 nk = M.Joints[SK.Neck1];
                float lowY = M.Neck1Y - 0.03f * S, highY = M.ChinY + 0.015f * S;
                if (p.y > lowY && p.y < highY)
                {
                    float rad = new Vector2(p.x - nk.x, (p.z - nk.z) * (p.z > nk.z ? 0.75f : 1f)).magnitude;
                    float t = Mathf.Clamp01((p.y - lowY) / Mathf.Max(0.01f, highY - lowY));
                    if (rad < 0.14f * HS) occ *= Mathf.Lerp(0.95f, 0.64f, t * t);
                }
                // the base of the neck, where a neckline sits on the skin: a soft ring just round it, darkest close in
                {
                    float dn = new Vector2(p.x - nk.x, (p.z - nk.z) * 0.85f).magnitude;
                    float ny = M.Neck1Y - p.y;
                    if (ny > -0.02f * S && ny < 0.12f * S)
                        occ *= Mathf.Lerp(0.7f, 1f, Mathf.SmoothStep(0f, 1f, (dn - M.NeckR * 1.3f) / (0.08f * S)));
                }
                // the armpits
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 sh = M.Joints[side < 0 ? SK.LeftArm : SK.RightArm];
                    Vector3 pit = new Vector3(sh.x * 0.82f, sh.y - 0.08f * S, sh.z);
                    float d = Vector3.Distance(p, pit);
                    occ *= Mathf.Lerp(0.62f, 1f, Mathf.SmoothStep(0f, 1f, (d - 0.03f * S) / (0.1f * S)));
                    // the hollow over the collarbone, beside the base of the neck, in front
                    Vector3 hollow = new Vector3(side * M.NeckR * 2.1f, M.Neck1Y - 0.03f * S, nk.z + M.NeckR * 1.1f);
                    float dh = Vector3.Distance(p, hollow);
                    occ *= Mathf.Lerp(0.8f, 1f, Mathf.SmoothStep(0f, 1f, dh / (0.04f * S)));
                    // the crease inside the elbow (in front of the joint)
                    Vector3 el = M.Joints[side < 0 ? SK.LeftForeArm : SK.RightForeArm];
                    Vector3 crease = el + Vector3.forward * M.ElbowR * 0.8f;
                    float de = Vector3.Distance(p, crease);
                    occ *= Mathf.Lerp(0.74f, 1f, Mathf.SmoothStep(0f, 1f, de / (0.035f * S)));
                }
                return occ;
            }

            // ---------------------------------------------------------------- body
            /// <summary>See <see cref="ShoulderSkin"/>: pure chest weights out towards the arm's root and up towards the
            /// shoulder line move to that side's collarbone, fully at the arm's root.</summary>
            public BW ShoulderWeights(Vector3 p, BW w)
            {
                if (w.A != SK.Chest || (w.B != SK.Chest && w.WB > 0f)) return w;
                float armX = Mathf.Abs(M.Joints[SK.LeftArm].x);
                float y0 = M.HipsY, y1 = M.Neck1Y;
                float h = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Mathf.Lerp(y0, y1, 0.6f), Mathf.Lerp(y0, y1, 0.9f), p.y));
                float s = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(M.NeckR * 1.2f, armX * 0.95f, Mathf.Abs(p.x)));
                float k = h * s;
                if (k <= 0.001f) return w;
                bool left = p.x * Mathf.Sign(M.Joints[SK.LeftArm].x) > 0f;
                return new BW(SK.Chest, left ? SK.LeftShoulder : SK.RightShoulder, k);
            }

            /// <summary>The authored body (<see cref="AuthoredBody"/>) is fuller than the lofted one the clothes were made
            /// over: where they cover it, its points are pulled just inside the lofted skin. The hips always (loincloth,
            /// briefs, skirts), the trunk under a shirt, the arms under sleeves, the thighs under trousers or skirts, the shins
            /// under long trousers.</summary>
            public Vector3 UnderClothes(Vector3 p, int bone)
            {
                const float lim = 0.95f;
                Vector3 Pull(Ring r, Vector3 q)
                {
                    float du = Vector3.Dot(q - r.C, r.U), dv = Vector3.Dot(q - r.C, r.V);
                    float rv = dv > 0f ? r.RVPos : r.RVNeg;
                    float e = Mathf.Sqrt(du * du / (r.RU * r.RU) + dv * dv / (rv * rv));
                    if (e <= lim) return q;
                    float k = lim / e;
                    return q - r.U * (du * (1f - k)) - r.V * (dv * (1f - k));
                }
                Ring Along(List<Ring> rs, float y, bool byX = false)
                {
                    // rings in order along the limb or the trunk (heights, or for an arm out to the side |x|): the pair round y
                    float K(Ring r) => byX ? Mathf.Abs(r.C.x) : r.C.y;
                    for (int i = 0; i + 1 < rs.Count; i++)
                    {
                        float y0 = K(rs[i]), y1 = K(rs[i + 1]);
                        if ((y - y0) * (y - y1) <= 0f) return Mid(rs[i], rs[i + 1], Mathf.Abs(y1 - y0) < 1e-5f ? 0f : (y - y0) / (y1 - y0));
                    }
                    return Mathf.Abs(y - K(rs[0])) < Mathf.Abs(y - K(rs[rs.Count - 1])) ? rs[0] : rs[rs.Count - 1];
                }
                bool trunk = bone <= SK.Chest || bone == SK.LeftShoulder || bone == SK.RightShoulder;
                bool upperArm = bone == SK.LeftArm || bone == SK.RightArm;
                if (A.Shirt > 0 && !BodyTunic && (trunk || upperArm))
                {
                    // the shoulder line: from the base of the neck out over the deltoid, the cloth sits on it
                    float ax = Mathf.Abs(p.x), armX = Mathf.Abs(M.Joints[SK.LeftArm].x), x0 = M.NeckR * 1.4f;
                    if (ax > x0 && ax < armX + 0.12f * S)
                    {
                        float yMax = Mathf.Lerp(M.Neck1Y - 0.015f * S, M.ArmY + M.DeltR * 0.55f, Mathf.Clamp01((ax - x0) / (armX - x0))) - 0.012f * S;
                        if (p.y > yMax) p.y = yMax;
                    }
                }
                if (trunk)
                {
                    bool covered = (A.Shirt > 0 && !BodyTunic) || Piece(ArmorSlot.Chest) != null || (!OwnHead && p.y < M.LegTopY + 0.06f * S);
                    if (!covered || torso.Count < 2) return p;
                    var rs = new List<Ring>(); foreach (var t in torso) rs.Add(t.r);
                    rs.Sort((x, y) => x.C.y.CompareTo(y.C.y));
                    if (p.y > rs[rs.Count - 1].C.y) return p;
                    return Pull(Along(rs, p.y), p);
                }
                int arm = bone == SK.LeftArm || bone == SK.LeftForeArm ? -1 : bone == SK.RightArm || bone == SK.RightForeArm ? 1 : 0;
                if (arm != 0)
                {
                    // sleeves: the short tunic's over the upper arm, the long one's to the wrist
                    bool upper = bone == SK.LeftArm || bone == SK.RightArm;
                    // (armour is made over the lofted arm too: shoulder guards, bracers)
                    bool armour = Armor != null && (upper ? Armor.Covers(ArmorSlot.Shoulders, arm) : Armor.Covers(ArmorSlot.Arms, arm));
                    bool sleeve = !BodyTunic && (A.Shirt == 3 || (A.Shirt == 1 && upper));
                    if (!(armour || sleeve) || !arms.TryGetValue(arm, out var ar)) return p;
                    return Pull(Along(ar, Mathf.Abs(p.x), true), p);
                }
                int side = bone == SK.LeftLeg || bone == SK.LeftShin ? -1 : bone == SK.RightLeg || bone == SK.RightShin ? 1 : 0;
                if (side == 0 || !legs.TryGetValue(side, out var lr)) return p;
                bool thigh = bone == SK.LeftLeg || bone == SK.RightLeg;
                bool skirt = A.Shirt == 1 || A.Shirt == 2 || A.Shirt == 3 || A.Shirt == 5;   // a tunic with a skirt
                // (and under the leg armour, made over the lofted leg: thigh guards, greaves)
                bool guard = Armor != null && (Armor.Covers(ArmorSlot.Legs, side) || (!thigh && Armor.Covers(ArmorSlot.Ankles, side)));
                if (!guard && (thigh ? (A.Pants == 0 && !skirt) : A.Pants != 2)) return p;
                return Pull(Along(lr, p.y), p);
            }

            public void BuildBody()
            {
                float fem = M.Fem, mus = A.Muscle, fat = A.Fat;
                float y0 = M.HipsY, y1 = M.Neck1Y;
                float Ty(float f) => Mathf.Lerp(y0, y1, f);
                float hipBack = S * (0.1f + fem * 0.025f + fat * 0.03f);
                float hipFront = S * (0.09f + fat * 0.04f);
                float backDepth = S * (0.09f + mus * 0.012f);

                void T(float y, float halfW, float front, float back, BW w, float z = 0f) =>
                    torso.Add((y, new Ring(new Vector3(0, y, z), Vector3.right, Vector3.forward, halfW, front, back, w)));

                T(M.LegTopY - 0.07f * S, M.HipHalf * 0.55f, S * 0.07f, S * 0.07f, SK.Hips, -0.005f * S);
                T(M.LegTopY, M.HipHalf, hipFront, hipBack, SK.Hips, -0.01f * S);
                T(Ty(0.18f), M.WaistHalf * 1.05f + fat * 0.03f * S, M.BellyFront, S * 0.085f, new BW(SK.Hips, SK.Spine1, 0.5f));
                T(Ty(0.33f), M.WaistHalf, S * 0.09f + fat * 0.08f * S, S * 0.08f, new BW(SK.Spine1, SK.Spine2, 0.5f));
                T(Ty(0.52f), Mathf.Lerp(M.WaistHalf, M.ChestHalf, 0.7f), S * (0.1f + mus * 0.02f + fat * 0.03f) + fem * 0.02f * S, backDepth, new BW(SK.Spine2, SK.Chest, 0.5f));
                // Bust: grows with a feminine build (complexion slider), from nothing at 35% to full at 100%.
                // It is part of the torso rings, so tunics, shirts and armour (built over the same rings) follow it.
                float bust = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, fem));
                if (bust > 0.01f)
                {
                    T(Ty(0.59f), Mathf.Lerp(M.WaistHalf, M.ChestHalf, 0.85f), M.ChestFront * 0.95f + bust * 0.04f * S, backDepth, new BW(SK.Spine2, SK.Chest, 0.7f));
                    T(Ty(0.665f), M.ChestHalf, M.ChestFront + fem * 0.015f * S + bust * 0.075f * S, backDepth * 1.03f, SK.Chest);
                    T(Ty(0.74f), M.ChestHalf, M.ChestFront + bust * 0.045f * S, backDepth * 1.05f, SK.Chest);
                }
                else
                    T(Ty(0.70f), M.ChestHalf, M.ChestFront + fem * 0.015f * S, backDepth * 1.05f, SK.Chest);
                T(Ty(0.84f), M.ChestHalf + mus * 0.01f * S, M.ChestFront * 0.85f, backDepth, SK.Chest);
                // The shoulder line: ALTURA HOMBROS makes it slope down from the neck (low) or stay square (high).
                float shLow = 1f - M.ShoulderHeight;
                T(Ty(0.93f - shLow * 0.03f), Mathf.Max(M.ChestHalf * 0.9f, M.ShoulderHalf * (0.9f - shLow * 0.08f)), S * 0.068f, S * (0.075f + mus * 0.01f), SK.Chest);
                T(Ty(0.99f), Mathf.Lerp(M.NeckR * 1.5f, M.ShoulderHalf, Mathf.Lerp(0.2f, 0.55f, M.ShoulderHeight) + mus * 0.08f), M.NeckR * (SmoothNeck ? 1.2f : 1.3f), M.NeckR * (SlimNape ? 1.26f : 1.45f), SK.Chest);   // (SlimNape: a softer slope from the back up into the nape, no step)
                // (SmoothNeck: its front close to the neck's, so the chest slopes up into the throat instead of a shelf in front of it)
                T(Ty(1.04f), M.NeckR * 1.34f, M.NeckR * (SmoothNeck ? 1.02f : 1.18f), M.NeckR * (SlimNape ? 0.96f : 1.32f), new BW(SK.Chest, SK.Neck1, ShoulderSkin ? 0.2f : 0.5f));   // (ShoulderSkin: half on the neck, its back rose like a flap behind the neck whenever the head leant forward)   // a broad base: the trapezius
                var tr = new List<Ring>();
                foreach (var t in torso) tr.Add(t.r);
                B.Loft(tr, TorsoSeg, Skin, true, false);

                // Neck up into the head.
                var neck = new List<Ring>
                {
                    new Ring(new Vector3(0, y1 - 0.02f * S, 0), Vector3.right, Vector3.forward, M.NeckR * 1.2f, M.NeckR * 1.04f, M.NeckR * 1.2f, SK.Neck1),
                    new Ring(M.Joints[SK.Neck2], Vector3.right, Vector3.forward, M.NeckR, M.NeckR * 0.95f, M.NeckR, new BW(SK.Neck1, SK.Neck2, 0.5f)),
                    new Ring(M.Joints[SK.Head] + new Vector3(0, 0.01f, 0), Vector3.right, Vector3.forward, M.NeckR * 0.95f, M.NeckR * 0.9f, M.NeckR, new BW(SK.Neck2, SK.Head, 0.7f)),
                };
                if (SmoothNeck)
                {
                    // the base is the torso's top ring itself (same size, same weights): the neck tapers up out of it,
                    // halfway to the second joint already the neck's own width, on the neck
                    Ring top = torso[torso.Count - 1].r;
                    Ring half = Mid(top, neck[1], 0.45f);
                    half.RU = M.NeckR * 1.08f; half.RVPos = M.NeckR * 0.98f; half.RVNeg = M.NeckR * (SlimNape ? 0.88f : 1.1f);   // (0.78: a step in from the base, a ledge over the hump)
                    half.W = new BW(SK.Neck1, SK.Neck2, 0.15f);
                    neck[0] = top;
                    neck.Insert(1, half);
                    // the throat fuller up to the jaw (the head sits forward of the neck: thin in front, the throat
                    // ran back from the base and left the base standing out in front like a shelf)
                    Ring n2 = neck[2]; n2.RVPos = M.NeckR * 1.1f; neck[2] = n2;
                    Ring n3 = neck[3]; n3.RVPos = M.NeckR * 1.2f; neck[3] = n3;
                    half.RVPos = M.NeckR * 1.04f; neck[1] = half;
                    if (SlimNape) { n2 = neck[2]; n2.RVNeg = M.NeckR * 0.8f; neck[2] = n2; n3 = neck[3]; n3.RVNeg = M.NeckR * 0.8f; neck[3] = n3; }
                }
                B.Loft(neck, LimbSeg, Skin, false, false);

                for (int side = -1; side <= 1; side += 2) { BuildArm(side); BuildLeg(side); }
            }

            void BuildArm(int side)
            {
                bool left = side < 0;
                int sh = left ? SK.LeftShoulder : SK.RightShoulder, arm = sh + 1, fore = sh + 2, hand = sh + 3;
                Vector3 dir = new Vector3(side, 0, 0);
                Vector3 j0 = M.Joints[arm], j1 = M.Joints[fore], j2 = M.Joints[hand];
                float mus = A.Muscle;
                Ring R(Vector3 c, float ru, float rvF, float rvB, BW w) => new Ring(c, Vector3.up, Vector3.forward, ru, rvF, rvB, w);
                var rings = new List<Ring>
                {
                    // the deltoid sits a little low and rounded on the joint: higher, its top stood up like a fin over the
                    // hanging arm, and every sleeve built over it did the same
                    R(j0 - dir * 0.05f * S + Vector3.down * (0.01f * S + M.DeltR * 0.18f), M.DeltR * 0.9f, M.DeltR * 0.95f, M.DeltR, new BW(sh, arm, ShoulderSkin ? 0.2f : 0.6f)),
                    // (ShoulderSkin: this ring is inside the shoulder joint; 60% on the arm it tilted with the hanging
                    // arm and its edge stood up towards the neck, a pad on each shoulder. On the collarbone it stays
                    // part of the shoulder and the deltoid rounds over from it.)
                    R(j0 + dir * 0.06f * S + Vector3.down * M.DeltR * 0.16f, M.DeltR * 0.88f, M.DeltR, M.DeltR * 0.95f, arm),
                    R(Vector3.Lerp(j0, j1, 0.5f), M.BicepR * 0.92f, M.BicepR * (1.05f + mus * 0.1f), M.BicepR, arm),
                    R(j1, M.ElbowR, M.ElbowR, M.ElbowR * 1.05f, new BW(arm, fore, 0.5f)),
                    R(Vector3.Lerp(j1, j2, 0.3f), M.ForeR, M.ForeR * 1.05f, M.ForeR, fore),
                    R(j2 - dir * 0.01f * S, M.WristR * 0.8f, M.WristR, M.WristR, new BW(fore, hand, 0.4f)),
                };
                arms[side] = rings;
                // The skin has a few more rings than the clothes use: the triceps behind the upper arm, the arm slimming
                // above the elbow, the forearm's muscle just under the elbow and the forearm slimming to the wrist.
                var skin = new List<Ring>
                {
                    rings[0], rings[1],
                    R(Vector3.Lerp(j0, j1, 0.5f), M.BicepR * 0.92f, M.BicepR * (1.05f + mus * 0.1f), M.BicepR * (1.02f + mus * 0.06f), arm),
                    R(Vector3.Lerp(j0, j1, 0.8f), M.BicepR * 0.8f, M.BicepR * 0.82f, M.BicepR * 0.9f, arm),
                    rings[3],
                    R(Vector3.Lerp(j1, j2, 0.17f), M.ForeR * 1.02f, M.ForeR * (1.02f + mus * 0.05f), M.ForeR * 0.98f, fore),
                    rings[4],
                    R(Vector3.Lerp(j1, j2, 0.66f), M.ForeR * 0.82f, M.ForeR * 0.86f, M.ForeR * 0.82f, fore),
                    rings[5],
                };
                B.Loft(skin, LimbSeg, Skin, false, false);

                // Hand: flat paddle (palm down) + thumb.
                var h = new List<Ring>
                {
                    R(j2 - dir * 0.01f * S, 0.022f * S, 0.04f * S, 0.035f * S, hand),
                    R(j2 + dir * 0.09f * S, 0.018f * S, 0.046f * S, 0.04f * S, hand),
                    R(j2 + dir * 0.17f * S, 0.012f * S, 0.04f * S, 0.035f * S, hand),
                };
                hands[side] = h;
                B.Loft(h, 6, Skin, false, true);
                Vector3 thumbEnd = M.Joints[sh + 4];
                Vector3 thumbBase = j2 + dir * 0.02f * S + Vector3.forward * 0.03f * S;
                B.Box((thumbBase + thumbEnd) * 0.5f, new Vector3(0.022f * S, 0.02f * S, Vector3.Distance(thumbBase, thumbEnd) + 0.01f * S),
                    Quaternion.LookRotation(thumbEnd - thumbBase), Skin, hand);
            }

            void BuildLeg(int side)
            {
                bool left = side < 0;
                int leg = left ? SK.LeftLeg : SK.RightLeg, shin = leg + 1, foot = leg + 2, toe = leg + 3;
                Vector3 hip = M.Joints[leg], knee = M.Joints[shin], ankle = M.Joints[foot];
                Ring R(Vector3 c, float r, float front, float back, BW w) => new Ring(c, Vector3.right, Vector3.forward, r, r * front, r * back, w);
                var rings = new List<Ring>
                {
                    R(hip + Vector3.up * 0.03f * S, M.ThighR * 0.95f, 1f, 1f, new BW(SK.Hips, leg, 0.7f)),
                    R(new Vector3(hip.x, M.LegTopY - 0.08f * S, 0), M.ThighR, 1.05f, 1f, leg),
                    R(Vector3.Lerp(hip, knee, 0.55f), M.ThighR * 0.8f, 1.05f, 0.95f, leg),
                    R(knee, M.KneeR, 1f, 1f, new BW(leg, shin, 0.5f)),
                    R(Vector3.Lerp(knee, ankle, 0.3f), M.CalfR * 1.06f, 0.92f, 1.32f, shin),   // the calf's round behind
                    R(Vector3.Lerp(knee, ankle, 0.75f), M.AnkleR * 1.15f, 1f, 1f, shin),
                    R(ankle + Vector3.up * 0.02f * S, M.AnkleR, 1f, 1f, new BW(shin, foot, 0.5f)),
                };
                legs[side] = rings;
                // the skin has one more ring, where the calf narrows into the shin, for the calf's curve
                var skin = new List<Ring>(rings);
                skin.Insert(5, R(Vector3.Lerp(knee, ankle, 0.52f), M.CalfR * 0.86f, 0.92f, 1.02f, shin));
                float hem = ThighUnderSkirt ? TunicHem() : 0f, ySplit = hem + 0.06f * S;
                int cut = 1;
                while (cut < skin.Count && skin[cut].C.y > ySplit) cut++;
                if (hem > 0f && cut < skin.Count && skin[cut - 1].C.y > ySplit)
                {
                    // the cloth-coloured thigh down to a ring a little above the hem, the skin from there
                    Ring a = skin[cut - 1], b2 = skin[cut];
                    Ring split = Mid(a, b2, (a.C.y - ySplit) / Mathf.Max(0.001f, a.C.y - b2.C.y));
                    var upper = skin.GetRange(0, cut); upper.Add(split);
                    var lower = new List<Ring> { split }; lower.AddRange(skin.GetRange(cut, skin.Count - cut));
                    B.Loft(upper, LimbSeg, Cloth, false, false);
                    B.Loft(lower, LimbSeg, Skin, false, true);
                }
                else
                    B.Loft(skin, LimbSeg, Skin, false, true);

                // Sandal / caliga: loft heel -> toe, flat sole on the ground.
                float x = ankle.x;
                Ring F(float z, float cy, float halfW, float up, BW w) => new Ring(new Vector3(x, cy, z * S), Vector3.right, Vector3.up, halfW * S, up * S, cy, w);
                var f = new List<Ring>
                {
                    F(-0.06f, 0.045f * S, 0.038f, 0.036f, foot),
                    F(0.01f, 0.05f * S, 0.046f, 0.045f, foot),
                    F(0.11f, 0.03f * S, 0.052f, 0.026f, new BW(foot, toe, 0.5f)),
                    F(0.18f, 0.022f * S, 0.04f, 0.017f, toe),
                };
                feet[side] = f;
                // Bare foot (skin); sandals, caligae or boots are added over it in BuildClothes.
                B.Loft(f, LimbSeg, Skin, true, true);
            }

            // ---------------------------------------------------------------- head
            static readonly float[] HT = { 0f, 0.15f, 0.3f, 0.5f, 0.7f, 0.85f, 0.95f, 1f };
            static readonly float[] HW = { 0.5f, 0.74f, 0.9f, 0.98f, 1f, 0.88f, 0.6f, 0f };
            static readonly float[] HDF = { 0.62f, 0.8f, 0.94f, 1f, 1f, 0.85f, 0.55f, 0f };
            static readonly float[] HDB = { 0.4f, 0.55f, 0.75f, 0.97f, 1.05f, 0.9f, 0.55f, 0f };

            static float Interp(float[] arr, float t)
            {
                if (t <= 0f) return arr[0];
                for (int i = 1; i < HT.Length; i++)
                    if (t <= HT[i]) return Mathf.Lerp(arr[i - 1], arr[i], (t - HT[i - 1]) / (HT[i] - HT[i - 1]));
                return arr[arr.Length - 1];
            }

            Vector3 HeadCenter => AuthoredHead ? AuthoredBody.Head.Center : new Vector3(0, M.ChinY + M.HeadH * 0.45f, 0.01f * HS);
            /// <summary>The head is the authored body's (it came with it): hair, beard and helmets go over its shape.</summary>
            bool AuthoredHead => Authored && AuthoredBody.Head != null;
            /// <summary>The body is the player's own model: its face, hair, beard and clothes are part of it.</summary>
            bool OwnHead => Authored && AuthoredBody.OwnHead;
            bool OwnHair => Authored && AuthoredBody.OwnHair;

            /// <summary>Point on the head surface: t = 0 chin .. 1 crown (t &lt; 0 hangs below the chin), a = angle (90 deg = face).</summary>
            Vector3 HeadPoint(float t, float aDeg, float inflate = 1f)
            {
                if (AuthoredHead) return AuthoredBody.Head.Point(t, aDeg, inflate);
                float tc = Mathf.Clamp01(t);
                float a = aDeg * Mathf.Deg2Rad;
                float jaw = tc < 0.35f ? (A.Jaw - 0.5f) * 0.32f * (1f - tc / 0.35f) : 0f;
                float wf = Interp(HW, tc) + jaw;
                float s = Mathf.Sin(a), c = Mathf.Cos(a);
                float df = s >= 0f ? Interp(HDF, tc) + jaw * 0.5f : Interp(HDB, tc);
                float shrink = t < 0f ? Mathf.Clamp01(1f + t * 1.2f) : 1f;
                float zc = 0.015f * HS + (0.35f - Mathf.Min(tc, 0.35f)) * 0.05f * HS;
                float cy = M.ChinY + M.HeadH * 0.45f;
                float y = cy + (t * M.HeadH - M.HeadH * 0.45f) * inflate;
                return new Vector3(c * M.HeadHalfW * wf * shrink * inflate, y, zc + s * M.HeadHalfD * df * shrink * inflate);
            }

            /// <summary>Patch over the skull from tLow(angle) up to the crown (hair caps, helmet).</summary>
            void Cap(float frontT, float backT, float inflate, int sub, float jitter = 0f)
            {
                // (over the authored head's rounder crown more rows: a straight row from the last ring up to the top cut into it)
                int cols = HeadSeg, rows = AuthoredHead ? 9 : 5;
                Vector3 ctr = HeadCenter;
                B.Grid(cols, rows, (c, r) =>
                {
                    float a = c / (float)cols * 360f;
                    float f = (Mathf.Sin(a * Mathf.Deg2Rad) + 1f) * 0.5f;
                    float tLow = Mathf.Lerp(backT, frontT, f * f);
                    float t = Mathf.Lerp(tLow, 1f, r / (float)rows);
                    Vector3 p = HeadPoint(t, a, inflate);
                    if (jitter > 0f && r > 0 && r < rows && c % cols != 0)
                        p += (p - ctr).normalized * jitter * (Mathf.PerlinNoise(c * 1.7f, r * 2.3f) - 0.3f);
                    return p;
                }, (c, r) => SK.Head, ctr, sub);
            }

            void Chain(float frontT, float backT, float inflate, Vector3 boxSize, int count, int sub)
            {
                Vector3 ctr = HeadCenter;
                Vector3 P(float th) => th < 0.5f ? HeadPoint(Mathf.Lerp(frontT, 1f, th * 2f), 90f, inflate)
                                                 : HeadPoint(Mathf.Lerp(1f, backT, (th - 0.5f) * 2f), 270f, inflate);
                for (int i = 0; i < count; i++)
                {
                    float th = (i + 0.5f) / count;
                    Vector3 p = P(th), tan = P(th + 0.02f) - P(th - 0.02f);
                    Vector3 up = (p - ctr).normalized;
                    B.Box(p + up * boxSize.y * 0.4f, boxSize, Quaternion.LookRotation(tan, up), sub, SK.Head);
                }
            }

            public void BuildHead()
            {
                Vector3 ctr = HeadCenter;
                if (OwnHead) { }   // (the player's model: its face, hair and beard are its own)
                else if (AuthoredHead) BuildAuthoredFace(ctr);
                else BuildFace(ctr);
                BuildHair(ctr);
            }

            /// <summary>The face on the authored head: its eyes, the brows over them, the mouth out of a full beard, the scar.</summary>
            void BuildAuthoredFace(Vector3 ctr)
            {
                AuthoredBody.EmitEyes(B, White, Dark, Iris);
                float T(Vector3 p) => (p.y - M.ChinY) / M.HeadH;
                // the brows: a layer of the face itself in the hair's colour, on the brow ridge (it follows its curve, the
                // boxes stood off it at their ends): thick and low by the nose, thinner and a little up outwards
                Vector3 bl = AuthoredBody.Mark("LeftBrow"), br = AuthoredBody.Mark("RightBrow");
                float half = Mathf.Abs(bl.x - br.x) * 0.5f;
                float Brow(Vector3 p)
                {
                    if (p.z < bl.z - 0.045f * HS || p.y < bl.y - 0.03f * HS) return 1f;
                    Vector3 b = p.x < 0f ? bl : br;
                    float w = Mathf.Abs(p.x) - Mathf.Abs(b.x);                 // outwards from the brow's middle
                    float len = 0.019f * HS, inner = half - 0.006f * HS;          // (its inner end short of the middle: a gap over the nose)
                    float along = w > 0f ? w / len : -w / Mathf.Min(len, inner);
                    float k = Mathf.Clamp01(w / len * 0.5f + 0.5f);              // 0 at the inner end, 1 at the outer
                    float yc = b.y + 0.001f * HS + 0.004f * HS * k;
                    float h = Mathf.Lerp(0.0062f, 0.0032f, k) * HS;
                    return Mathf.Max(along - 1f, Mathf.Abs(p.y - yc) / h - 1f);
                }
                AuthoredBody.Shell(B, Hair, Hair, 0.0012f * S, Brow, null, 0f, null, 0f, 2f, 0, true);
                // the mouth: under a full beard it stands out of it (the beard parts there), a lower lip under it
                if (A.Beard >= 3 && Piece(ArmorSlot.Helmet)?.Model != 2)   // (only the long one: the short one is cut from the face, the lips show)
                {
                    float tm = T(AuthoredBody.Mark("Mouth"));
                    B.Box(HeadPoint(tm, 90f, 1.06f), new Vector3(0.036f, 0.007f, 0.01f) * HS, Quaternion.identity, Dark, SK.Head);
                    B.Box(HeadPoint(tm - 0.027f, 90f, 1.066f), new Vector3(0.03f, 0.009f, 0.012f) * HS, Quaternion.identity, Skin, SK.Head);
                }
                if (hero)
                {
                    // an old scar down through the left brow onto the cheek
                    // (on the skin by the outer corner of the eye)
                    // (short and pressed into it: a straight piece stands off a curved face at its ends)
                    Vector3 sc = AuthoredBody.Mark("LeftScar");
                    Quaternion sq = Quaternion.LookRotation(new Vector3(sc.x * 1.6f, 0, sc.z - ctr.z).normalized) * Quaternion.Euler(0, 0, 14f);
                    B.Box(sc - sq * Vector3.forward * 0.004f * HS, new Vector3(0.004f, 0.036f, 0.006f) * HS, sq, Scar, SK.Head);
                }
            }

            void BuildFace(Vector3 ctr)
            {
                float[] rowsT = { 0f, 0.08f, 0.15f, 0.22f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f, 0.78f, 0.85f, 0.92f, 0.97f, 1f };
                B.Grid(HeadSeg, rowsT.Length - 1, (c, r) => HeadPoint(rowsT[r], c / (float)HeadSeg * 360f), (c, r) => SK.Head, ctr, Skin);
                var chin = new List<Vector3>();
                for (int i = 0; i < HeadSeg; i++) chin.Add(HeadPoint(0f, i / (float)HeadSeg * 360f));
                B.Fan(HeadPoint(0f, 90f) * 0.5f + HeadPoint(0f, 270f) * 0.5f, chin, Vector3.down, Skin, SK.Head);

                // Face
                float n = A.Nose;
                float spread = 6f + n * 5f;
                // (the eyes sit a little under the middle of the head, the nose between them and the mouth)
                Vector3 apex = HeadPoint(0.355f, 90f) + Vector3.forward * (0.012f + n * 0.022f) * HS + Vector3.down * 0.004f * HS;
                B.Pyramid(HeadPoint(0.315f, 90f - spread), HeadPoint(0.315f, 90f + spread), HeadPoint(0.5f, 90f + spread * 0.6f), HeadPoint(0.5f, 90f - spread * 0.6f), apex, Skin, SK.Head);
                // the bridge of the nose: from between the brows down onto it (it gives the face its line)
                B.Box(HeadPoint(0.46f, 90f, 1.0f) + Vector3.forward * (0.004f + n * 0.006f) * HS, new Vector3(0.015f + n * 0.004f, 0.06f, 0.014f) * HS, Quaternion.Euler(-14f, 0f, 0f), Skin, SK.Head);
                for (int side = -1; side <= 1; side += 2)
                {
                    float ang = 90f - side * 27f;
                    Vector3 e = HeadPoint(0.515f, ang, 0.985f);
                    Quaternion fr = Quaternion.LookRotation(new Vector3(e.x, 0, e.z - ctr.z).normalized);
                    if (hero)
                    {
                        // the eye: its white, the dark of it a little in, and a heavy lid over it
                        B.Box(e, new Vector3(0.026f, 0.011f, 0.01f) * HS, fr, White, SK.Head);
                        B.Box(e + fr * new Vector3(side * 0.002f, -0.0005f, 0.004f) * HS, new Vector3(0.011f, 0.011f, 0.006f) * HS, fr, Dark, SK.Head);
                        B.Box(e + fr * new Vector3(0f, 0.0065f, 0.003f) * HS, new Vector3(0.03f, 0.004f, 0.012f) * HS, fr * Quaternion.Euler(0, 0, side * 4f), Skin, SK.Head);
                        // a stern brow: thick, the inner end down
                        Vector3 hb = HeadPoint(0.6f, 90f - side * 24f, 1.03f);
                        B.Box(hb, new Vector3(0.04f, 0.011f, 0.016f) * HS, fr * Quaternion.Euler(0, 0, side * -12f), Hair, SK.Head);
                        // (no separate cheekbone piece: its flat faces caught the light as a hard patch under the eye)
                    }
                    else B.Box(e, new Vector3(0.024f, 0.011f, 0.012f) * HS, fr, Dark, SK.Head);
                    Vector3 brow = HeadPoint(0.605f, 90f - side * 25f, 1.02f);
                    if (!hero) B.Box(brow, new Vector3(0.034f, 0.008f, 0.014f) * HS, fr * Quaternion.Euler(0, 0, side * 6f), Hair, SK.Head);
                    Vector3 ear = HeadPoint(0.47f, side > 0 ? 0f : 180f, 0.98f);
                    B.Box(ear, new Vector3(0.014f, 0.05f, 0.032f) * HS, Quaternion.identity, Skin, SK.Head);
                }
                // the mouth: under a full beard it stands out of it (the beard parts there), a lower lip under it
                float lipOut = A.Beard >= 2 && Piece(ArmorSlot.Helmet)?.Model != 2 ? 1.085f : 0.995f;
                B.Box(HeadPoint(0.205f, 90f, lipOut), new Vector3(0.036f, 0.007f, 0.01f) * HS, Quaternion.identity, Dark, SK.Head);
                if (hero || A.Beard >= 2) B.Box(HeadPoint(0.178f, 90f, lipOut + 0.006f), new Vector3(0.03f, 0.009f, 0.012f) * HS, Quaternion.identity, Skin, SK.Head);
                if (hero)
                {
                    // an old scar down through the left brow onto the cheek
                    Vector3 sc = HeadPoint(0.53f, 90f + 33f, 1.012f);
                    Quaternion sq = Quaternion.LookRotation(new Vector3(sc.x, 0, sc.z - ctr.z).normalized) * Quaternion.Euler(0, 0, 14f);
                    B.Box(sc, new Vector3(0.0045f, 0.075f, 0.004f) * HS, sq, Scar, SK.Head);
                }
            }

            // ---- the authored head's short hair and beard: layers of the head itself, cut by these fields (at or under 0
            // is kept), so they lie on the skull and the jaw as they are, whatever the head editor made of them
            static float Steps(float a, float[] at, float[] v)
            {
                if (a <= at[0]) return v[0];
                for (int i = 1; i < at.Length; i++)
                    if (a <= at[i]) { float k = (a - at[i - 1]) / (at[i] - at[i - 1]); k = k * k * (3f - 2f * k); return Mathf.Lerp(v[i - 1], v[i], k); }
                return v[v.Length - 1];
            }
            // (across the face by the eyes: 0 the middle, 1 an eye's middle, ~1.9 the ear; and how far back, from the eyes)
            float FaceU(Vector3 p) => Mathf.Abs(p.x - HeadCenter.x) / Mathf.Max(0.01f, Mathf.Abs(AuthoredBody.Mark("LeftEye").x - HeadCenter.x));
            float FaceBack(Vector3 p) => (AuthoredBody.Mark("LeftEye").z - p.z) / HS;
            /// <summary>Short hair: over the hairline a little over the brows in front, over the ears, down to the nape behind them.</summary>
            float HairCut(Vector3 p)
            {
                float brow = (AuthoredBody.Mark("LeftBrow").y + AuthoredBody.Mark("RightBrow").y) * 0.5f;
                float mouth = AuthoredBody.Mark("Mouth").y;
                float u = FaceU(p), back = FaceBack(p);
                // in front: a level hairline, a little up at the temples; at the sides over the ears; behind them down to the nape
                float front = Steps(u, new[] { 0f, 1.1f, 1.6f }, new[] { brow + 0.03f * HS, brow + 0.036f * HS, brow + 0.026f * HS });
                float line = Steps(back, new[] { 0.06f, 0.1f, 0.13f, 0.17f }, new[] { front, brow + 0.03f * HS, brow + 0.012f * HS, mouth + 0.006f * HS });
                // (the player's model: sideburns in front of the ears, down into the beard, and round over them)
                if (OwnHead) line = Steps(back, new[] { 0.042f, 0.054f, 0.070f, 0.080f, 0.112f, 0.135f }, new[] { front, brow - 0.03f * HS, brow - 0.03f * HS, brow + 0.016f * HS, brow + 0.014f * HS, mouth + 0.004f * HS });
                return line - p.y;
            }
            /// <summary>The short beard (or the goatee): from sideburn to sideburn under the cheekbones, a moustache over the
            /// lip, under the jaw a little; the lips bare, nothing behind the sideburns.</summary>
            float BeardCut(Vector3 p, bool goatee)
            {
                // (the Mouth landmark sits at the nose's foot: the lips are about 2.3 cm under it)
                Vector3 m = AuthoredBody.Mark("Mouth");
                float nose = m.y, lips = m.y - 0.023f * HS;
                float eye = (AuthoredBody.Mark("LeftEye").y + AuthoredBody.Mark("RightEye").y) * 0.5f;
                float u = FaceU(p), back = FaceBack(p);
                if (OwnHead && goatee)
                {
                    // round the mouth and over the chin: an oval, its ends drawn in, the lips bare
                    float gx = (p.x - m.x) / (0.0315f * HS), gy = (p.y - (lips - 0.02f * HS)) / ((p.y > lips - 0.02f * HS ? 0.039f : 0.05f) * HS);
                    float g = (Mathf.Pow(Mathf.Pow(Mathf.Abs(gx), 2.6f) + Mathf.Pow(Mathf.Abs(gy), 2.6f), 1f / 2.6f) - 1f) * 0.03f * HS;
                    g = Mathf.Max(g, (back - 0.02f) * HS);   // (under the chin only, not back to the throat)
                    float lx = (p.x - m.x) / (0.023f * HS), ly = (p.y - (lips - 0.002f * HS)) / (0.0085f * HS), lo = Mathf.Sqrt(lx * lx + ly * ly) - 1f;
                    return lo < 0f ? Mathf.Max(g, -lo * 0.01f * HS) : g;
                }
                if ((!OwnHead && back > 0.088f) || (goatee && u > 0.8f)) return 1f;
                float top = goatee ? lips + 0.016f * HS
                                   : Steps(u, new[] { 0f, 0.35f, 0.7f, 1.05f, 1.45f, 1.75f }, new[] { nose - 0.004f * HS, nose - 0.006f * HS, lips + 0.008f * HS, nose - 0.006f * HS, nose + 0.002f * HS, eye - 0.01f * HS });
                // (the player's model has a narrower face between its eyes and its ears further round: the cheek's line runs on
                // longer, then up in front of the ear into the hair's sideburn)
                if (OwnHead && !goatee)
                {
                    top = Steps(u, new[] { 0f, 0.4f, 0.9f, 1.5f, 2.3f }, new[] { nose - 0.004f * HS, nose - 0.006f * HS, lips + 0.007f * HS, lips + 0.014f * HS, nose + 0.002f * HS });
                    top = Steps(back, new[] { 0.046f, 0.06f }, new[] { top, eye - 0.006f * HS });
                }
                // (under the jaw: down the throat a little in front, up to the jaw's angle at the back)
                float bottom = goatee ? lips - 0.05f * HS : Mathf.Lerp(lips - 0.055f * HS, lips - 0.03f * HS, Mathf.Clamp01(back / 0.085f));
                float v = Mathf.Max(p.y - top, bottom - p.y);
                if (OwnHead) v = Mathf.Max(v, (back - Mathf.Lerp(0.064f, 0.074f, Mathf.Clamp01((p.y - bottom) / (0.05f * HS)))) * HS);   // (its back edge, along the jaw's angle in front of the ear)
                // the lips (and a little under the lower one) bare
                float ex = (p.x - m.x) / (0.023f * HS), ey = (p.y - (lips - 0.002f * HS)) / (0.0085f * HS);
                float lip = Mathf.Sqrt(ex * ex + ey * ey) - 1f;   // (an oval round the lips, not a box)
                if (lip < 0f && back < 0.04f) v = Mathf.Max(v, -lip * 0.01f * HS);
                return v;
            }

            // ---- the player's model's hair: a layer of its own head, thin at its edge, and locks of hair over it
            static float Noise(int i) => Mathf.Repeat(Mathf.Sin(i * 12.9898f) * 43758.547f, 1f);
            /// <summary>A layer of hair over the head where <paramref name="cut"/> is at or under 0, up to this thick inside.</summary>
            void HairLayer(System.Func<Vector3, float> cut, float thick, int sub = BeardHair)
            {
                AuthoredBody.Shell(B, sub, sub, 0f, cut, null, 0f, null, 0f, sub == Stubble ? 2f : 15f, 0, true, p =>
                {
                    float k = Mathf.Clamp01(-cut(p) / (0.014f * HS));
                    return Mathf.Lerp(0.0014f, thick, k * k * (3f - 2f * k)) * HS;
                });
            }
            /// <summary>A lock of hair along these points: flat against the head, each point with its half width and half depth.</summary>
            void Lock(Vector3[] p, float[] wide, float[] deep, int seg = 6)
            {
                Vector3 ax = HeadCenter; var rings = new List<Ring>();
                for (int i = 0; i < p.Length; i++)
                {
                    Vector3 t = (p[Mathf.Min(i + 1, p.Length - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
                    Vector3 o = p[i] - ax; if (o.y < 0f) o.y = 0f;
                    o = Vector3.ProjectOnPlane(o, t); o = o.sqrMagnitude > 1e-8f ? o.normalized : Vector3.forward;
                    rings.Add(new Ring(p[i], Vector3.Cross(t, o), o, wide[i] * HS, deep[i] * HS, deep[i] * HS, SK.Head));
                }
                B.Loft(rings, seg, BeardHair, true, true, 3f);
            }
            Vector3 At(float t, float a, float inflate = 1f) => HeadPoint(t, a, inflate);

            void BuildOwnHair()
            {
                switch (A.HairStyle)
                {
                    case 1: HairLayer(HairCut, 0.0095f); break;
                    case 2:      // short curls, close together, as the statues have them
                    {
                        HairLayer(HairCut, 0.009f);
                        float[] ts = { 0.2f, 0.28f, 0.36f, 0.44f, 0.52f, 0.6f, 0.68f, 0.76f, 0.84f, 0.91f, 0.965f };
                        Vector3 c = HeadCenter; int n = 0;
                        for (int r = 0; r < ts.Length; r++)
                        {
                            float rad = Vector3.Distance(At(ts[r], 0f), At(ts[r], 180f)) * 0.5f;
                            int count = Mathf.Max(5, Mathf.RoundToInt(2f * Mathf.PI * rad / (0.0215f * HS)));
                            for (int i = 0; i < count; i++)
                            {
                                n++;
                                Vector3 p = At(ts[r] + (Noise(n) - 0.5f) * 0.025f, (i + (r % 2) * 0.5f + (Noise(n + 500) - 0.5f) * 0.3f) / count * 360f);
                                if (HairCut(p) > -0.006f * HS) continue;
                                Vector3 o = (p - c).normalized, u = Vector3.Cross(o, Vector3.up); u = u.sqrMagnitude > 1e-4f ? u.normalized : Vector3.right;
                                u = Quaternion.AngleAxis(Noise(n + 900) * 360f, o) * u; Vector3 v = Vector3.Cross(o, u);
                                float q = Mathf.Lerp(0.0135f, 0.0175f, Noise(n + 200)) * HS;
                                Ring R(float h, float k) => new Ring(p + o * h * q, u, v, q * k, q * k * 0.85f, q * k * 0.85f, SK.Head);
                                B.Loft(new List<Ring> { R(0f, 1f), R(0.65f, 0.92f), R(1.1f, 0.5f) }, 6, BeardHair, false, true, 8f);
                            }
                        }
                        break;
                    }
                    case 3:      // drawn back and tied
                    {
                        HairLayer(HairCut, 0.0075f);
                        Vector3 q = At(0.6f, 270f) + Vector3.forward * 0.012f * HS;
                        Vector3 T(float x, float y, float z) => q + new Vector3(x, y, z) * HS;
                        B.Loft(new List<Ring>
                        {
                            new Ring(T(0f, 0.002f, -0.012f), Vector3.right, Vector3.up, 0.0165f * HS, 0.0165f * HS, 0.0165f * HS, SK.Head),
                            new Ring(T(0f, 0.004f, -0.024f), Vector3.right, Vector3.up, 0.0165f * HS, 0.0165f * HS, 0.0165f * HS, SK.Head),
                        }, 8, Leather, true, true);
                        for (int k = -2; k <= 2; k++)
                        {
                            float x = k * 0.0085f, len = 1f - Mathf.Abs(k) * 0.13f - (k == 1 ? 0.06f : 0f), b = k % 2 == 0 ? 0f : 0.006f;
                            Lock(new[] { T(x * 0.5f, 0f, 0.004f), T(x * 0.6f, 0.005f, -0.022f), T(x * 1.1f, -0.012f, -0.046f - b), T(x * 1.7f, -0.07f * len, -0.058f - b), T(x * 1.8f, -0.14f * len, -0.052f - b), T(x * 1.2f, -0.205f * len, -0.04f), T(x * 0.7f, -0.245f * len, -0.034f) },
                                 new[] { 0.010f, 0.010f, 0.013f, 0.0155f, 0.0145f, 0.0095f, 0.002f }, new[] { 0.010f, 0.011f, 0.013f, 0.0135f, 0.012f, 0.008f, 0.002f });
                        }
                        break;
                    }
                    case 4:      // a crest from the brow to the nape, the sides shaved close
                    {
                        float w = 0.021f * HS;
                        HairLayer(HairCut, 0.0016f, Stubble);
                        float Strip(Vector3 p) => Mathf.Max(HairCut(p), Mathf.Abs(p.x - HeadCenter.x) - w);
                        AuthoredBody.Shell(B, BeardHair, BeardHair, 0f, Strip, null, 0f, null, 0f, 15f, 0, true, p =>
                        {
                            float x = Mathf.Clamp01(Mathf.Abs(p.x - HeadCenter.x) / w), e = Mathf.Clamp01(-HairCut(p) / (0.045f * HS));
                            return Mathf.Lerp(0.002f, 0.044f, Mathf.Pow(1f - x * x, 0.7f) * Mathf.Sqrt(e)) * HS;
                        });
                        break;
                    }
                    case 5:      // long, loose to the shoulders, behind the face
                    {
                        HairLayer(HairCut, 0.010f);
                        for (int layer = 0; layer < 2; layer++)
                        {
                            int count = layer == 0 ? 13 : 12;
                            for (int i = 0; i < count; i++)
                            {
                                // from over one ear round the back to over the other
                                float s = (i + (layer == 0 ? 0f : 0.5f)) / 12f, a = Mathf.Lerp(174f, 366f, s);
                                int id = layer * 40 + i;
                                float back = Mathf.Clamp01(-Mathf.Sin(a * Mathf.Deg2Rad));
                                float wave = (Noise(id) - 0.5f) * 7f, drift = Mathf.Lerp(9f, 0f, back) * (s < 0.5f ? 1f : -1f);   // (the front ones swept back over the ear)
                                float inf = layer == 0 ? 1.03f : 1.075f;
                                Vector3 p0 = At(0.955f, a - drift * 0.3f, 0.985f), p1 = At(0.8f, a, inf - 0.005f), p2 = At(0.55f, a + drift * 0.6f + wave * 0.3f, inf + 0.035f), p3 = At(0.34f, a + drift + wave, inf + 0.05f);
                                Vector3 o = new Vector3(p3.x - HeadCenter.x, 0f, p3.z - HeadCenter.z).normalized;
                                // (it falls to the shoulder at the sides, lower down the back)
                                float end = M.ChinY - Mathf.Lerp(0.012f, 0.085f, back) * HS - Noise(id + 70) * 0.018f * HS + (layer == 1 ? 0.012f * HS : 0f);
                                Vector3 p5 = new Vector3(p3.x, end, p3.z) + o * Mathf.Lerp(0.004f, 0.016f, back) * HS, p4 = Vector3.Lerp(p3, p5, 0.5f) + o * 0.007f * HS, p6 = p5 + Vector3.down * 0.02f * HS - o * 0.008f * HS;
                                Lock(new[] { p0, p1, p2, p3, p4, p5, p6 }, new[] { 0.006f, 0.0155f, 0.019f, 0.020f, 0.019f, 0.0135f, 0.002f }, new[] { 0.003f, 0.0055f, 0.0075f, 0.0085f, 0.009f, 0.0065f, 0.0015f });
                            }
                        }
                        break;
                    }
                }
            }

            /// <summary>The long beard: the short one, and locks of it hanging from the jaw and the chin, together to a blunt point.</summary>
            void LongBeard()
            {
                float[] an = { 38f, 52f, 64f, 77f, 90f, 103f, 116f, 128f, 142f };
                for (int layer = 0; layer < 2; layer++)
                    for (int i = layer; i < an.Length - layer; i++)
                    {
                        float a = layer == 0 ? an[i] : an[i] + 6.5f; if (layer == 1 && i == an.Length - 2) break;
                        float mid = Mathf.Clamp01(1f - Mathf.Abs(a - 90f) / 55f);
                        float top = Mathf.Lerp(0.2f, layer == 0 ? 0.07f : 0.1f, Mathf.Sqrt(mid));
                        Vector3 p0 = At(top + 0.06f, a, 0.975f), p1 = At(top, a, (layer == 0 ? 1.01f : 1.03f) + 0.02f * mid), chin = At(0.02f, 90f, 1f);
                        float len = (Mathf.Lerp(0.045f, 0.105f, mid) + (Noise(i + layer * 20) - 0.5f) * 0.012f - layer * 0.014f) * HS;
                        Vector3 p3 = new Vector3(Mathf.Lerp(p1.x, 0f, 0.5f), M.ChinY - len, Mathf.Lerp(p1.z, chin.z - 0.012f * HS, 0.65f));
                        Vector3 p2 = Vector3.Lerp(p1, p3, 0.5f) + new Vector3(p1.x * 0.14f, 0f, 0.005f * HS), p4 = p3 + new Vector3(-p3.x * 0.25f, -0.016f * HS, -0.003f * HS);
                        Lock(new[] { p0, p1, p2, p3, p4 }, new[] { 0.008f, 0.0145f, 0.0155f, 0.010f, 0.0018f }, new[] { 0.003f, 0.0075f, 0.0105f, 0.008f, 0.0015f });
                    }
            }

            void BuildHair(Vector3 ctr)
            {
                // Hair (hidden under a helmet)
                var helmet = Piece(ArmorSlot.Helmet);
                if (helmet == null && OwnHead && !OwnHair) BuildOwnHair();
                else if (helmet == null && !OwnHair)
                {
                    if (AuthoredHead && A.HairStyle == 1) AuthoredBody.Shell(B, Hair, Hair, 0.009f * S, HairCut, null, 0f, null, 0f, 2f, 0, true);
                    else switch (A.HairStyle)
                    {
                        case 1: Cap(0.72f, 0.3f, 1.07f, Hair); break;
                        case 2: Cap(0.68f, 0.24f, 1.13f, Hair, 0.014f * HS); break;
                        case 3:
                        {
                            Cap(0.74f, 0.3f, 1.07f, Hair);
                            Vector3 p0 = HeadPoint(0.6f, 270f, 1.07f);
                            Ring TR(Vector3 c, float r) => new Ring(c, Vector3.right, Vector3.forward, r * HS, r * HS, r * HS, SK.Head);
                            B.Loft(new List<Ring>
                            {
                                TR(p0 + new Vector3(0, 0.01f, 0.02f) * HS, 0.022f),
                                TR(p0 + new Vector3(0, -0.06f, -0.035f) * HS, 0.03f),
                                TR(p0 + new Vector3(0, -0.18f, -0.05f) * HS, 0.024f),
                                TR(p0 + new Vector3(0, -0.28f, -0.04f) * HS, 0.01f),
                            }, 6, Hair, true, true);
                            break;
                        }
                        case 4: Chain(0.74f, 0.32f, 1.0f, new Vector3(0.022f, 0.06f, 0.05f) * HS, 7, Hair); break;
                        case 5:
                        {
                            Cap(0.72f, 0.2f, 1.08f, Hair);
                            for (int layer = 0; layer < 2; layer++)
                            {
                                float inf = layer == 0 ? 1.1f : 1.07f;
                                Vector3 inside = layer == 0 ? ctr : ctr + Vector3.back * 2f;
                                B.Grid(8, 3, (c, r) =>
                                {
                                    float a = Mathf.Lerp(200f, 340f, c / 8f);
                                    float t = Mathf.Lerp(0.6f, -0.55f, r / 3f);
                                    Vector3 p = HeadPoint(Mathf.Max(t, 0.05f), a, inf);
                                    if (t < 0.05f) p += Vector3.down * (0.05f - t) * M.HeadH + Vector3.back * (0.05f - t) * 0.04f;
                                    return p;
                                }, (c, r) => SK.Head, inside, Hair);
                            }
                            break;
                        }
                    }
                }

                // Beard (hidden inside the closed helm)
                int beard = (helmet != null && helmet.Model == 2) || OwnHair ? 0 : A.Beard;
                if (AuthoredHead && (beard == 1 || beard == 2 || (OwnHead && beard == 3)))
                {
                    // a layer of the face: thin at its edge (a band of stubble, the skin showing through), thicker inside and
                    // thickest on the chin and under the jaw, so it has a body and a soft rim instead of a flat cut-out
                    bool goatee = beard == 1;
                    float lips = AuthoredBody.Mark("Mouth").y - 0.023f * HS;
                    Vector3 mouth = AuthoredBody.Mark("Mouth");
                    // (round the mouth, the moustache and under the lip: full, no stubble rim, or the moustache is all rim)
                    bool AtMouth(Vector3 p) => Mathf.Abs(p.x - mouth.x) < 0.034f * HS && p.y > lips - 0.024f * HS && p.y < mouth.y + 0.004f * HS && FaceBack(p) < 0.05f;
                    float Rim(Vector3 p) => AtMouth(p) ? -1f : BeardCut(p, goatee);
                    float Thick(Vector3 p)
                    {
                        float inside = AtMouth(p) ? 0.75f : Mathf.Clamp01(-BeardCut(p, goatee) / (0.014f * HS));
                        float chin = Mathf.Clamp01((lips - 0.012f * HS - p.y) / (0.03f * HS));
                        if (beard == 3) chin = -0.5f;   // (its locks hang over the chin)
                        return (0.0012f + inside * inside * (3f - 2f * inside) * (0.0065f + 0.006f * chin)) * HS;
                    }
                    AuthoredBody.Shell(B, BeardHair, Stubble, 0f, p => BeardCut(p, goatee), OwnHead ? (System.Func<Vector3, float>)null : Rim, (OwnHead ? 0.0045f : 0.009f) * HS, p => 0f, 0f, 15f, 0, true, Thick);   // (uv 15: a strand ~1 mm)
                    if (beard == 3) LongBeard();
                    beard = 0;
                }
                switch (beard)
                {
                    case 1:
                        B.Grid(4, 3, (c, r) => HeadPoint(Mathf.Lerp(-0.1f, 0.2f, r / 3f), Mathf.Lerp(60f, 120f, c / 4f), 1.08f), (c, r) => SK.Head, ctr, Hair);
                        break;
                    case 2:
                    case 3:
                    {
                        float low = A.Beard == 2 ? -0.04f : -0.45f;
                        int rows = A.Beard == 2 ? 3 : 5;
                        B.Grid(10, rows, (c, r) =>
                        {
                            float a = Mathf.Lerp(8f, 172f, c / 10f);
                            // its top edge follows the jaw: thin sideburns up to the ear, then down under the cheekbone, so
                            // the cheeks show (it ran straight from the ear to over the mouth: a mask over half the face)
                            float sn = Mathf.Sin(a * Mathf.Deg2Rad);
                            float tHigh = sn < 0.35f ? Mathf.Lerp(0.48f, 0.36f, sn / 0.35f) : Mathf.Lerp(0.36f, 0.25f, (sn - 0.35f) / 0.65f);
                            return HeadPoint(Mathf.Lerp(low, tHigh, r / (float)rows), a, AuthoredHead ? 1.045f : 1.07f);   // (the authored head's outline is its fullest: closer, or it stood off the cheeks)
                        }, (c, r) => SK.Head, ctr, Hair);
                        break;
                    }
                }

                if (helmet != null)
                {
                    if (helmet.Model == 0) BuildLeatherCap(ctr);
                    else if (helmet.Model == 1) BuildHelmet(ctr);
                    else BuildClosedHelm(ctr);
                }
            }

            /// <summary>Light helmet 1: hardened leather cap with a chin strap.</summary>
            void BuildLeatherCap(Vector3 ctr)
            {
                Cap(0.62f, 0.3f, 1.12f, Leather);
                B.Grid(HeadSeg, 1, (c, r) =>
                {
                    float a = c / (float)HeadSeg * 360f;
                    float f = (Mathf.Sin(a * Mathf.Deg2Rad) + 1f) * 0.5f;
                    return HeadPoint(Mathf.Lerp(0.3f, 0.62f, f * f) + r * 0.06f, a, 1.15f);
                }, (c, r) => SK.Head, ctr, Leather);
                for (int side = -1; side <= 1; side += 2)
                    B.Box(HeadPoint(0.2f, 90f - side * 70f, 1.06f), new Vector3(0.01f, 0.12f, 0.02f) * HS, Quaternion.Euler(0, 0, side * 10f), Leather, SK.Head);
            }

            /// <summary>Heavy helmet: closed murmillo helm (face grille, wide brim, tall crest, neck guard).</summary>
            void BuildClosedHelm(Vector3 ctr)
            {
                const float inf = 1.22f;
                Cap(0.04f, 0.12f, inf, Metal);
                B.Grid(HeadSeg, 1, (c, r) =>
                {
                    float a = c / (float)HeadSeg * 360f;
                    float f = (Mathf.Sin(a * Mathf.Deg2Rad) + 1f) * 0.5f;
                    float t = Mathf.Lerp(0.12f, 0.04f, f * f);
                    return HeadPoint(t, a, r == 0 ? inf : inf + 0.4f) + Vector3.down * (r * 0.03f * HS);
                }, (c, r) => SK.Head, ctr + Vector3.down * 1f, Metal);
                // Grille: dark visor with metal bars.
                for (int k = -2; k <= 2; k++)
                {
                    Vector3 p = HeadPoint(0.5f, 90f + k * 11f, inf + 0.03f);
                    B.Box(p, new Vector3(0.008f, 0.16f, 0.012f) * HS, Quaternion.LookRotation(new Vector3(p.x, 0, p.z - ctr.z).normalized), Metal, SK.Head);
                }
                for (int k = 0; k < 2; k++)
                {
                    Vector3 p = HeadPoint(0.42f + k * 0.16f, 90f, inf + 0.035f);
                    B.Box(p, new Vector3(0.13f, 0.008f, 0.012f) * HS, Quaternion.identity, Metal, SK.Head);
                }
                B.Box(HeadPoint(0.5f, 90f, inf - 0.02f), new Vector3(0.12f, 0.15f, 0.01f) * HS, Quaternion.identity, Dark, SK.Head);
                Chain(0.55f, 0.15f, inf, new Vector3(0.04f, 0.16f, 0.07f) * HS, 9, Crest);
            }

            void BuildHelmet(Vector3 ctr)
            {
                const float inf = 1.17f;
                Cap(0.64f, 0.3f, inf, Metal);
                // Brim following the helmet's lower edge.
                B.Grid(HeadSeg, 1, (c, r) =>
                {
                    float a = c / (float)HeadSeg * 360f;
                    float f = (Mathf.Sin(a * Mathf.Deg2Rad) + 1f) * 0.5f;
                    float t = Mathf.Lerp(0.3f, 0.64f, f * f);
                    return HeadPoint(t, a, r == 0 ? inf : inf + 0.25f) + Vector3.down * (r * 0.015f * HS);
                }, (c, r) => SK.Head, ctr + Vector3.down * 1f, Metal);
                if (!A.NoCrest) Chain(0.66f, 0.3f, inf, new Vector3(0.03f, 0.11f, 0.06f) * HS, 7, Crest);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 g = HeadPoint(0.3f, 90f - side * 72f, 1.12f);
                    B.Box(g, new Vector3(0.012f, 0.08f, 0.06f) * HS, Quaternion.Euler(0, -side * 18f, 0), Metal, SK.Head);
                }
            }

            // ---------------------------------------------------------------- clothes and armour
            Ring TorsoAt(float y)
            {
                if (y <= torso[0].y) return torso[0].r;
                for (int i = 1; i < torso.Count; i++)
                {
                    if (y > torso[i].y) continue;
                    var a = torso[i - 1]; var b = torso[i];
                    float k = (y - a.y) / (b.y - a.y);
                    var r = a.r;
                    r.C = Vector3.Lerp(a.r.C, b.r.C, k);
                    r.RU = Mathf.Lerp(a.r.RU, b.r.RU, k);
                    r.RVPos = Mathf.Lerp(a.r.RVPos, b.r.RVPos, k);
                    r.RVNeg = Mathf.Lerp(a.r.RVNeg, b.r.RVNeg, k);
                    r.W = k < 0.5f ? a.r.W : b.r.W;
                    return r;
                }
                return torso[torso.Count - 1].r;
            }

            List<Ring> TorsoBand(float yFrom, float yTo, int steps, float mul, float add)
            {
                var list = new List<Ring>();
                for (int i = 0; i <= steps; i++) list.Add(TorsoAt(Mathf.Lerp(yFrom, yTo, i / (float)steps)).Inflated(mul, add));
                return list;
            }

            /// <summary>
            /// A skirt (rings from the waist down) whose lower part follows the legs: each vertex on the left half leans
            /// on the left thigh, on the right half on the right thigh, more the lower and the more to the side it is.
            /// So a leg swinging forward carries its side of the skirt with it instead of poking through it.
            /// </summary>
            /// pleats: dark pleat lines drawn on the cloth itself (so they move with it). hipRows: how many of the rings
            /// (after the tuck) stay on the hips; 0 for a skirt that starts low, under another one, so it hangs like it.
            void SkirtLoft(List<Ring> rings, int mat, bool trim = false, int pleats = 0, int hipRows = 1, float trimH = TrimHeight, bool snugSides = false, int keepTop = 0)
            {
                int cols = TorsoSeg, rows = rings.Count - 1;
                float leftSign = Mathf.Sign(M.Joints[SK.LeftLeg].x);
                // Below the waist every ring must clear the thighs (and shorts over them) with room to spare, more in
                // front and lower down: the thighs lean forward in every pose and would poke through a tight skirt.
                float thigh = M.ThighR * 1.08f + 0.025f * S, legX = Mathf.Abs(M.Joints[SK.LeftLeg].x);
                var rs = new List<Ring>();
                for (int r = 0; r < rings.Count; r++)
                {
                    var rr = rings[r];
                    if (r < keepTop) { rs.Add(rr); continue; }   // (rings that stay under the belt as they are)
                    // snug (phase 2 tunics): at the sides the cloth is weighted to that side's thigh alone, so it turns
                    // with it and needs only a little room over it; the front and back (half on each leg) keep theirs
                    // (only from the upper thigh down: just under the belt the thigh swings the most inside the cloth)
                    float sideRoom = legX + thigh + 0.02f * S;
                    if (snugSides)
                    {
                        float k = Mathf.InverseLerp(1f, rings.Count - 1, r);
                        sideRoom = Mathf.Lerp(sideRoom, legX + M.ThighR * 1.03f + 0.012f * S, k);
                        rr.RU = Mathf.Max(rr.RU * Mathf.Lerp(1f, 0.93f, k), sideRoom);
                    }
                    if (r == 0) { rr.RU = Mathf.Max(rr.RU * 1.02f, sideRoom); rr.RVPos = Mathf.Max(rr.RVPos * 1.1f, thigh * 1.35f); rr.RVNeg *= 1.04f; }   // waist: a little room in front of the belly/crotch
                    else
                    {
                        float k = r / Mathf.Max(1f, rows);
                        if (!snugSides) rr.RU = Mathf.Max(rr.RU, sideRoom);
                        rr.RVPos = Mathf.Max(rr.RVPos * 0.85f, thigh * (1.3f + 0.1f * k));   // room for the thighs, not a prow
                        rr.RVNeg = Mathf.Max(rr.RVNeg, thigh * 1.08f);
                    }
                    // straight down (CrewNeck): no ring below narrower at the sides than the one above it; the hem
                    // came in under the room left round the hips, and the skirt puffed out like a pumpkin
                    if (snugSides && CrewNeck && r > 0) rr.RU = Mathf.Max(rr.RU, rs[r - 1].RU);
                    rs.Add(rr);
                }
                // tuck: one more ring above the waist, tight and under the belt, so the top edge closes against the
                // tunic/body and there is no open ledge to see the skin through
                {
                    var t = rings[0]; if (keepTop > 0) t.C.y += 0.03f * S; else { t.C.y += 0.07f * S; t.RVPos *= 1.08f; } if (hipRows == 0) t = t.Inflated(0.8f, 0f);   // under another skirt: well inside it
                    rs.Insert(0, t); rows++;
                }
                Vector3 inside = (rs[0].C + rs[rs.Count - 1].C) * 0.5f;
                if (ClothSkirt && trim && snugSides && !LegacyTunic && pleats == 0) { Skirt = ClothSkirtData(rs, mat, trimH, leftSign, keepTop); return; }
                Sheet(rs, mat, hipRows);
                for (int k = 0; k < pleats; k++)
                {
                    // a thin strip just over the cloth, from the first ring under the tuck to the hem
                    float ang = (k + 0.5f) / pleats * Mathf.PI * 2f, half = 0.012f * S / Mathf.Max(0.05f, rs[rs.Count - 1].RU);
                    var strip = new List<Ring>();
                    for (int r = 1; r < rs.Count; r++) strip.Add(rs[r].Inflated(1.008f, 0.0025f * S));
                    Vector3 SP(int c, int r) => strip[r].Point(ang + (c - 0.5f) * 2f * half);
                    B.Grid(1, strip.Count - 1, SP, (c, r) =>
                    {
                        if (r + 1 <= hipRows) return new BW(SK.Hips);
                        Vector3 v = SP(c, r);
                        float u = (v.x - strip[r].C.x) / Mathf.Max(0.001f, strip[r].RU) * leftSign;
                        return new BW(SK.RightLeg, SK.LeftLeg, Mathf.Clamp01(0.5f + u * 0.75f));
                    }, inside, Dark);
                }
                if (trim)
                {
                    // the border round the hem: a band just over the cloth's last stretch, as tall as TrimHeight
                    Ring lo = rs[rs.Count - 1], hi = rs[rs.Count - 2];
                    float k = Mathf.Clamp01(1f - trimH * S / Mathf.Max(0.01f, Vector3.Distance(lo.C, hi.C)));
                    // (one row of the Greek key from the top of the band to the hem: v ran 0..1 there, eleven rows of it,
                    // and it read as thin stripes)
                    Sheet(new List<Ring> { Mid(hi, lo, k).Inflated(1.012f, 0.002f * S), lo.Inflated(1.012f, 0.002f * S) }, Trim, -1, TrimHeight * 2f);
                }

                void Sheet(List<Ring> list, int m, int hipRows, float vSpan = 1f)
                {
                    Vector3 P(int c, int r) => list[r].Point(c / (float)cols * Mathf.PI * 2f);
                    B.Grid(cols, list.Count - 1, P, (c, r) =>
                    {
                        // waist ring: on the hips. Below it the cloth hangs from BOTH thighs: each side on its own leg and
                        // the front and back middle half on each, so it stays between the legs like real cloth instead of
                        // being dragged by one thigh while the other pokes through.
                        if (r <= hipRows) return new BW(SK.Hips);
                        Vector3 v = P(c, r);
                        float u = (v.x - list[r].C.x) / Mathf.Max(0.001f, list[r].RU) * leftSign;   // +1 left side .. -1 right side
                        float wLeft = Mathf.Clamp01(0.5f + u * 0.75f);
                        return new BW(SK.RightLeg, SK.LeftLeg, wLeft);
                    }, inside, m, vSpan);
                }
            }

            /// <summary>The skirt's rings (the tuck, the waist, down to the hem) as rows of points for the cloth: the tuck
            /// and the waist pinned to the hips, then even rows down to the border, then the hem. Each point weighted as
            /// the skinned skirt was (the far ones ride on the legs like that).</summary>
            SkirtCloth.Data ClothSkirtData(List<Ring> rs, int mat, float trimH, float leftSign, int keepTop = 0)
            {
                int cols = hero ? 20 : 14, free = hero ? 9 : 7;
                int pin = 1 + Mathf.Max(1, keepTop);   // (the tuck and the rings kept under the belt: pinned to the hips)
                float yTop = rs[pin - 1].C.y, yHem = rs[rs.Count - 1].C.y, yTrim = yHem + trimH * S;
                Ring At(float y)
                {
                    for (int i = pin - 1; i < rs.Count - 1; i++)
                        if (y >= rs[i + 1].C.y) return Mid(rs[i], rs[i + 1], Mathf.InverseLerp(rs[i].C.y, rs[i + 1].C.y, y));
                    return rs[rs.Count - 1];
                }
                var rows = new List<Ring>(); for (int i = 0; i < pin; i++) rows.Add(rs[i]);
                for (int k = 1; k < free; k++) rows.Add(At(Mathf.Lerp(yTop, yTrim, k / (free - 1f))));
                rows.Add(rs[rs.Count - 1]);
                // the sides close over the thighs (the skinned skirt left room for them to swing inside it and stood
                // out wide; the cloth's thighs push it out when they need to), a little wider down to the hem
                {
                    float legX = Mathf.Abs(M.Joints[SK.LeftLeg].x), snug = legX + M.ThighR * 1.02f + 0.01f * S;
                    float y0 = rows[pin - 1].C.y, y1 = rows[rows.Count - 1].C.y;
                    for (int r = pin - 1; r < rows.Count; r++)
                    {
                        Ring rr = rows[r];
                        float t = Mathf.InverseLerp(y0, y1, rr.C.y);
                        if (r < pin) continue;
                        rr.RU = Mathf.Max(snug, Mathf.Lerp(rows[0].RU * 1.02f, snug * 1.06f, t));
                        // and over the hips and the shorts on them (they showed through at the sides under the belt)
                        if (rr.C.y >= torso[0].y) rr.RU = Mathf.Max(rr.RU, TorsoAt(rr.C.y).RU * 1.07f + 0.012f * S);
                        rows[r] = rr;
                    }
                }
                // the front straight from the tuck under the belt down to the hem: the waist ring left room in front
                // for the thighs and stood out under the belt like a roll (the cloth's thighs push it out as they need)
                {
                    int top = keepTop > 0 ? pin - 1 : 0;
                    float zTop = rows[top].C.z + rows[top].RVPos, zHem = rows[rows.Count - 1].C.z + rows[rows.Count - 1].RVPos;
                    float y0 = rows[top].C.y, y1 = rows[rows.Count - 1].C.y;
                    for (int r = keepTop > 0 ? pin : 1; r < rows.Count; r++)
                    {
                        Ring rr = rows[r];
                        float z = Mathf.Lerp(zTop, Mathf.Max(zTop, zHem), Mathf.InverseLerp(y0, y1, rr.C.y));
                        rr.RVPos = Mathf.Max(0.03f * S, z - rr.C.z);
                        if (rr.C.y >= torso[0].y) { Ring sk = TorsoAt(rr.C.y); rr.RVPos = Mathf.Max(rr.RVPos, sk.C.z + sk.RVPos * 1.07f + 0.012f * S - rr.C.z); }
                        // over the fronts of the thighs (and the shorts on them) where they are, out at the sides: a
                        // straight front came in there and the shorts showed through in two patches
                        {
                            float lx = Mathf.Abs(M.Joints[SK.LeftLeg].x), lz = M.Joints[SK.LeftLeg].z + M.ThighR * 1.2f + 0.026f * S;
                            float q = lx / Mathf.Max(0.001f, rr.RU);
                            if (q < 0.97f) rr.RVPos = Mathf.Max(rr.RVPos, (lz - rr.C.z) / Mathf.Sqrt(1f - q * q));
                        }
                        rows[r] = rr;
                    }
                }
                if (keepTop > 0)
                {
                    // out of the belt it widens gently to the room the legs need (a jump to it stood out as a ledge),
                    // never in closer than the authored body there (its hips and seat)
                    Ring k0 = rows[pin - 1];
                    for (int r = pin; r < rows.Count; r++)
                    {
                        Ring rr = rows[r];
                        float t = Mathf.Clamp01((k0.C.y - rr.C.y) / (0.16f * S)), w = t * t * (3f - 2f * t);
                        float zf = Mathf.Lerp(k0.C.z + k0.RVPos, rr.C.z + rr.RVPos, w), zb = Mathf.Lerp(k0.C.z - k0.RVNeg, rr.C.z - rr.RVNeg, w);
                        float ru = Mathf.Lerp(k0.RU, rr.RU, w);
                        if (AuthoredBody.Girth(rr.C.y - 0.02f * S, rr.C.y + 0.02f * S, out var gc, out var gu, out var gf, out var gb))
                        {
                            float g = 0.012f * S;
                            ru = Mathf.Max(ru, gu + g); zf = Mathf.Max(zf, gc.z + gf + g); zb = Mathf.Min(zb, gc.z - gb - g);
                        }
                        float cz = (zf + zb) * 0.5f;
                        rr.RU = ru; rr.C.z = cz; rr.RVPos = zf - cz; rr.RVNeg = cz - zb;
                        // and never in again lower down: it flares from the belt to the hem (it bulged at the hips)
                        Ring up = rows[r - 1];
                        if (r > pin)
                        {
                            float uf = up.C.z + up.RVPos, ub = up.C.z - up.RVNeg;
                            rr.RU = Mathf.Max(rr.RU, up.RU * 1.01f);
                            float f2 = Mathf.Max(rr.C.z + rr.RVPos, uf + 0.002f * S), b2 = Mathf.Min(rr.C.z - rr.RVNeg, ub - 0.002f * S);
                            rr.C.z = (f2 + b2) * 0.5f; rr.RVPos = f2 - rr.C.z; rr.RVNeg = rr.C.z - b2;
                        }
                        rows[r] = rr;
                    }
                }
                var d = new SkirtCloth.Data { Rows = rows.Count, Cols = cols, Pinned = pin, Mat = mat, TrimV = TrimHeight * 2f };
                d.Rest = new Vector3[d.Rows * cols]; d.Weights = new BW[d.Rest.Length]; d.Occlusion = new float[d.Rest.Length];
                for (int r = 0; r < d.Rows; r++)
                    for (int c = 0; c < cols; c++)
                    {
                        Vector3 v = rows[r].Point(c / (float)cols * Mathf.PI * 2f);
                        int k = r * cols + c;
                        d.Rest[k] = v;
                        float u = (v.x - rows[r].C.x) / Mathf.Max(0.001f, rows[r].RU) * leftSign;
                        d.Weights[k] = r < d.Pinned ? new BW(SK.Hips) : new BW(SK.RightLeg, SK.LeftLeg, Mathf.Clamp01(0.5f + u * 0.75f));
                        d.Occlusion[k] = Mathf.Clamp01(Occlusion(v));
                    }
                return d;
            }

            /// <summary>Where the shirt's skirt ends, or 0 if the shirt has none.</summary>
            /// <summary>Where the authored body's short bracae end: a hand over the knee.</summary>
            float ShortsLow => M.KneeY + 0.07f * S;
            /// <summary>The belt's middle (its band 3 cm up and down).</summary>
            float BeltY => M.HipsY + 0.02f * S;
            float TunicHem()
            {
                // (a body tunic over a skirt has none of its own: it stops at the hips and the skirt goes over it,
                // the tunic's skirt hung outside the skirt worn with it)
                if (BodyTunic && A.Pants >= 3) return 0f;
                switch (A.Shirt)
                {
                    case 1: return BodyTunic && A.Pants == 1 ? ShortsLow + 0.1f * S : M.KneeY + (ClothSkirt ? 0.12f : 0.16f) * S;   // (over the authored body's shorts: shorter, they show under it)   // (cloth: to just over the knee, the shorts under it out of sight)
                    case 2: return M.KneeY + 0.2f * S;
                    case 3: case 5: return M.KneeY - 0.02f * S;
                    default: return 0f;
                }
            }

            /// <summary>The player's model's belt, sandals and bracer, where no armour takes their place.</summary>
            public void OwnGear(bool belt, bool laces)
            {
                if (belt) { AuthoredBody.EmitGear(B, M, "belt", Leather); AuthoredBody.EmitGear(B, M, "buckle", Metal); }
                for (int side = -1; side <= 1; side += 2)
                {
                    string n = side < 0 ? "Left" : "Right";
                    if (Piece(ArmorSlot.Boots) == null) AuthoredBody.EmitGear(B, M, "sandal" + n, Leather);
                    if (laces && Piece(ArmorSlot.Boots) == null && !(Piece(ArmorSlot.Ankles) != null && Armor.Covers(ArmorSlot.Ankles, side))) AuthoredBody.EmitGear(B, M, "laces" + n, Leather);
                }
                if (Piece(ArmorSlot.Gloves) == null && !(Piece(ArmorSlot.Arms) != null && Armor.Covers(ArmorSlot.Arms, -1))) AuthoredBody.EmitGear(B, M, "bracer", Leather);
            }

            public void BuildClothes()
            {
                float fem = M.Fem;
                float y0 = M.HipsY, y1 = M.Neck1Y;
                float Ty(float f) => Mathf.Lerp(y0, y1, f);
                float crotch = M.LegTopY - 0.07f * S;
                float add = 0.006f * S;
                Ring hip = TorsoAt(M.LegTopY);
                var chest = Piece(ArmorSlot.Chest);

                // ---- pants (second cloth colour)
                if (!OwnHead) switch (A.Pants)   // (the player's own model has its loincloth, belt, bracer and sandals on)
                {
                    case 1:
                    case 2:
                    {
                        // Bracae: shorts to above the knee, or trousers to the ankle. Under a tunic's skirt only the legs
                        // are drawn, from the upper thigh down, so no band of them shows through the cloth at the hips.
                        bool underSkirt = A.Shirt == 1 || A.Shirt == 2 || A.Shirt == 3 || A.Shirt == 5;
                        if (Authored && A.Pants == 1)
                        {
                            // the authored body's shorts: cut from the body (snug, never through it), from the waist to a hand
                            // over the knee, so they show under the short tunic's hem
                            float top = M.LegTopY + 0.05f * S, low = ShortsLow;
                            AuthoredBody.Shell(B, Cloth2, Cloth2, 0.005f * S, r => Mathf.Max(low - r.y, r.y - top), null, 0f, null, 0f, 2f, 6);
                            break;
                        }
                        if (underSkirt && A.Pants == 1 && Briefs)
                        {
                            // briefs: tight on the hips and the top of the thighs, no weave, well above the skirt's hem
                            float tight = 0.0025f * S;
                            B.Loft(TorsoBand(crotch, M.LegTopY + 0.05f * S, 2, 1.0f, tight), TorsoSeg, Plain, true, false);
                            for (int side = -1; side <= 1; side += 2)
                            {
                                var lg = legs[side];
                                Ring end = Mid(lg[1], lg[2], 0.25f).Inflated(1.0f, tight);
                                B.Loft(new List<Ring> { lg[0].Inflated(1.0f, tight), lg[1].Inflated(1.0f, tight), end }, LimbSeg, Plain, false, false);
                            }
                            break;
                        }
                        if (!underSkirt) B.Loft(TorsoBand(crotch, M.LegTopY + 0.06f * S, 2, 1.05f, add), TorsoSeg, Cloth2, true, false);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var lg = legs[side];
                            var rings = underSkirt
                                ? new List<Ring> { lg[1].Inflated(1.02f, 0f), lg[2].Inflated(1.1f, add) }
                                : new List<Ring> { lg[0].Inflated(1.06f, add), lg[1].Inflated(1.08f, add), lg[2].Inflated(1.1f, add) };
                            if (A.Pants == 1)
                            {
                                Ring knee = lg[3].Inflated(1.1f, add);
                                knee.C = Vector3.Lerp(lg[2].C, lg[3].C, 0.6f);
                                rings.Add(knee);
                            }
                            else
                                for (int i = 3; i <= 6; i++) rings.Add(lg[i].Inflated(i == 6 ? 1.15f : 1.08f, add));
                            B.Loft(rings, LimbSeg, Cloth2, false, false);
                        }
                        break;
                    }
                    case 3:
                    case 4:
                    {
                        // Skirts: a short pleated kilt (above the knee) or a long one (to mid-calf), over a hip wrap.
                        float hem = A.Pants == 3 ? M.KneeY + 0.1f * S : Mathf.Lerp(M.KneeY, 0f, 0.45f);
                        Ring k0 = hip.Inflated(1.08f, add); k0.C.y = M.LegTopY + 0.03f * S;
                        Ring k1 = hip.Inflated(1.24f, 0.012f * S); k1.C.y = M.LegTopY - 0.12f * S;
                        Ring k2 = hip.Inflated(A.Pants == 3 ? 1.5f : 1.42f, 0.04f * S); k2.C.y = hem;
                        // Under a tunic with a skirt only what hangs below the tunic's hem is drawn (two skirts one in
                        // the other cut through each other wherever the legs move them apart); none if it is shorter.
                        float tunicHem = TunicHem();
                        if (tunicHem > 0f && hem >= tunicHem - 0.03f * S) break;
                        Ring OnSkirt(float y)
                        {
                            float t = Mathf.InverseLerp(k1.C.y, hem, y);
                            Ring r = Mid(k1, k2, t); r.C.y = y; return r;
                        }
                        List<Ring> kr;
                        if (tunicHem > 0f)
                        {
                            // from a little above the tunic's hem, a little inside it
                            Ring a = OnSkirt(tunicHem + 0.04f * S).Inflated(0.62f, 0f);
                            kr = new List<Ring> { a, OnSkirt(Mathf.Lerp(a.C.y, hem, 0.5f)), k2 };
                        }
                        else
                        {
                            B.Loft(TorsoBand(crotch, M.LegTopY + 0.06f * S, 2, 1.05f, add), TorsoSeg, Cloth2, true, false);
                            kr = new List<Ring> { k0, k1, OnSkirt(Mathf.Lerp(k1.C.y, hem, 0.5f)), k2 };
                        }
                        for (int i = 0; i < kr.Count; i++) { var r = kr[i]; r.W = SK.Hips; kr[i] = r; }
                        SkirtLoft(kr, Cloth2, false, 8, tunicHem > 0f ? 0 : 1);
                        break;
                    }
                    default:
                    {
                        // Subligaculum: wrap around the hips + front and back flaps.
                        B.Loft(TorsoBand(crotch, M.LegTopY + 0.05f * S, 2, 1.05f, add), TorsoSeg, Cloth2, true, false);
                        float zf = hip.C.z + hip.RVPos + 0.012f * S;
                        float zb = hip.C.z - hip.RVNeg - 0.012f * S;
                        B.Box(new Vector3(0, M.LegTopY - 0.1f * S, zf), new Vector3(0.15f, 0.22f, 0.012f) * S, Quaternion.Euler(-4f, 0, 0), Cloth2, SK.Hips);
                        B.Box(new Vector3(0, M.LegTopY - 0.08f * S, zb), new Vector3(0.17f, 0.18f, 0.012f) * S, Quaternion.Euler(6f, 0, 0), Cloth2, SK.Hips);
                        break;
                    }
                }

                // ---- shirt (tunic)
                // how far the tunic's cloth stands off the body (phase 1: 4 mm instead of the 6 mm of everything else)
                float tAdd = LegacyTunic ? add : 0.004f * S;
                // the borders: neckline (scoop) and hem, metres
                float scoopW = LegacyTunic ? 0.042f * 0.8f : 0.025f;   // (ScoopTrimW * 0.8 before)
                float hemTrim = LegacyTunic ? TrimHeight : 0.042f;   // (0.028: a thin line; the border reads as a band of Greek key like the sleeves' at 4 cm)
                void Skirt(float hem, float flare)
                {
                    Ring sk0 = BodyTunic ? hip.Inflated(0.96f, 0f) : hip.Inflated(1.07f, tAdd); sk0.C.y = BodyTunic ? BeltY - 0.015f * S : M.LegTopY - 0.02f * S;   // (body tunic: its top tucked in, under the belt)
                    if (BodyTunic && AuthoredBody.Girth(BeltY - 0.028f * S, BeltY + 0.028f * S, out var gc, out var gu, out var gf, out var gb))
                    {   // (just inside the belt, so it comes out from under it)
                        float g = 0.014f * S;
                        sk0.C = new Vector3(sk0.C.x, sk0.C.y, gc.z); sk0.RU = gu + g; sk0.RVPos = gf + g; sk0.RVNeg = gb + g;
                        // and straight down out of it, so it shows only under the belt
                        var skb = sk0; skb.C.y = BeltY - 0.034f * S;   // (no wider: the belt's bevelled edge is just outside it)
                        sk0.W = skb.W = SK.Hips;
                        Ring s1 = hip.Inflated(1.0f * flare, 0.01f * S); s1.C.y = M.LegTopY - 0.15f * S;
                        Ring s2 = hip.Inflated((CrewNeck ? 1.02f : 1.05f) * flare, 0.02f * S); s2.C.y = hem;
                        s1.RVNeg *= 1.1f; s2.RVNeg *= 1.1f;
                        Ring sm = s1; sm.C = Vector3.Lerp(s1.C, s2.C, 0.5f); sm.RU = Mathf.Lerp(s1.RU, s2.RU, 0.5f);
                        sm.RVPos = Mathf.Lerp(s1.RVPos, s2.RVPos, 0.5f); sm.RVNeg = Mathf.Lerp(s1.RVNeg, s2.RVNeg, 0.5f);
                        s1.W = sm.W = s2.W = SK.Hips;
                        SkirtLoft(new List<Ring> { sk0, skb, s1, sm, s2 }, DebugTunicParts ? Under : Cloth, true, 0, 1, hemTrim, TunicV2, 2);
                        return;
                    }
                    // nearly straight down, only a little flared (it still clears the thighs: see SkirtLoft)
                    Ring sk1 = hip.Inflated(1.0f * flare, 0.01f * S); sk1.C.y = M.LegTopY - 0.15f * S;
                    Ring sk2 = hip.Inflated((CrewNeck ? 1.02f : 1.05f) * flare, 0.02f * S); sk2.C.y = hem;
                    sk1.RVNeg *= 1.1f; sk2.RVNeg *= 1.1f;   // room behind for the seat
                    Ring skm = sk1; skm.C = Vector3.Lerp(sk1.C, sk2.C, 0.5f); skm.RU = Mathf.Lerp(sk1.RU, sk2.RU, 0.5f);
                    skm.RVPos = Mathf.Lerp(sk1.RVPos, sk2.RVPos, 0.5f); skm.RVNeg = Mathf.Lerp(sk1.RVNeg, sk2.RVNeg, 0.5f);
                    sk0.W = sk1.W = skm.W = sk2.W = SK.Hips;
                    SkirtLoft(new List<Ring> { sk0, sk1, skm, sk2 }, DebugTunicParts ? Under : Cloth, true, 0, 1, hemTrim, TunicV2);
                }
                // A tunic's body up to a round neckline that hugs the neck. The top of the torso is a nearly flat shelf
                // from the shoulders to the neck, and scaling it outwards does not lift it, so the skin there would show
                // through; the shoulder ring is lifted a little and the last ring is a collar a little out from the neck.
                // how high the body's upper slope (shoulders up to the neck) is at a distance r from the middle
                float SkinTopY(float r)
                {
                    for (int i = torso.Count - 1; i > 0; i--)
                    {
                        var hi = torso[i]; var lo = torso[i - 1];
                        if (r <= hi.r.RU) return hi.y;
                        if (r <= lo.r.RU) return Mathf.Lerp(hi.y, lo.y, (r - hi.r.RU) / Mathf.Max(0.001f, lo.r.RU - hi.r.RU));
                    }
                    return torso[0].y;
                }
                // Sets the back of a ring (its middle behind) on the skin of the back at height y, gap out from it.
                // The rings over the shoulders, halfway to the neck and round the neck all had their backs at about
                // the same height and further back than the ring under them: from the side they made a shelf that
                // stood out behind the neck in a point once the head leant forward.
                Ring BackAt(Ring r, float y, float gap)
                {
                    Ring skin = TorsoAt(y);
                    r.BackDip = Mathf.Max(0f, r.C.y - y);
                    r.RVNeg = Mathf.Max(0.02f * S, r.C.z - (skin.C.z - skin.RVNeg - gap));
                    return r;
                }
                const float ScoopTrimW = 0.042f;   // the scoop neckline's border, metres (times S)
                // yFrom: where the body starts (the skirt is separate). open: 0 = a collar round the neck, 1 = a wide
                // round neckline halfway out to the shoulders and a little lower.
                List<Ring> TunicBody(float yFrom, float open = 0f)
                {
                    // every body ring on the way up (sampling between them would cut the chest and let it show)
                    // a little closer at the waist and fuller at the chest, so the cloth shows the body's V
                    // (round the hips it stays over the loincloth's wrap and the belt)
                    float Fit(float y) => y < Ty(0.33f)
                        ? Mathf.Lerp(1.06f, 1.0f, Mathf.InverseLerp(Ty(0.15f), Ty(0.33f), y))
                        : Mathf.Lerp(1.0f, LegacyTunic ? 1.06f : 1.03f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Ty(0.33f), Ty(0.72f), y)));
                    // phase 2: the sides closer than the front and back (the front keeps the chest's fullness): the
                    // cloth's width follows the body's, slightly fitted at the waist, instead of a box round it
                    Ring Body(Ring r, float y)
                    {
                        float f = Fit(y);
                        Ring o = r.Inflated(f, tAdd);
                        if (TunicV2 && y > Ty(0.2f))
                        {
                            float side = y < Ty(0.4f) ? 0.985f : Mathf.Lerp(0.985f, 1.005f, Mathf.InverseLerp(Ty(0.4f), Ty(0.8f), y));
                            // sleeveless: by the armholes the chest and the round of the shoulder in front came through
                            // the cloth in patches (the arm's root stands out there): a little fuller up there
                            if (open >= 0.8f && y > Ty(0.74f)) { float k = Mathf.InverseLerp(Ty(0.74f), Ty(0.9f), y); float mk = Mathf.Clamp01(A.Muscle - 0.5f) * 2f; side += (0.065f + 0.05f * mk) * k; o.RVPos += 0.02f * S * k; }   // (wider at the sides for a heavier chest; not in front: the cloth rose under the border)
                            o.RU = r.RU * side + tAdd;
                            o.RVNeg = r.RVNeg * Mathf.Min(f, 1.02f) + tAdd;
                        }
                        return o;
                    }
                    var rs = new List<Ring> { Body(TorsoAt(yFrom), yFrom) };
                    foreach (var t in torso)
                        if (t.y > yFrom + 0.01f * S && t.y <= Ty(0.935f)) rs.Add(Body(t.r, t.y));
                    Ring shoulder = TorsoAt(Ty(0.99f)).Inflated(LegacyTunic ? 1.08f : 1.02f, add * 2f);   // (12 mm here in both: with 8 mm the shoulder skin shows through) if (LegacyTunic) shoulder.C.y += 0.015f * S;
                    // The collar sits round the base of the neck, centred on the neck (which leans forward of the chest),
                    // not raised: a collar higher than the shoulders reads as a hump from the side.
                    Vector3 nk = M.Joints[SK.Neck1];
                    Ring collar = TorsoAt(Ty(1.04f));
                    collar.C = new Vector3(0f, Ty(1.04f) + 0.006f * S, Mathf.Lerp(collar.C.z, nk.z, 0.6f));
                    collar.RU = Mathf.Max(collar.RU, M.NeckR * 1.2f) * 1.04f + tAdd * 2f;
                    collar.RVPos = Mathf.Max(collar.RVPos, M.NeckR * 1.15f) * 1.04f + tAdd * 2f;
                    collar.RVNeg = Mathf.Max(collar.RVNeg, M.NeckR * 1.2f) * 1.04f + tAdd * 2f;
                    if (open > 0f)
                    {
                        // A scoop: halfway out to the shoulders at the sides, at the base of the neck behind, and down
                        // on the chest in front, lying on it (the rings' front dips). The shoulder ring dips a little
                        // further in front, so the cloth there is a band under the border, not a flap over the chest.
                        Ring wide = Mid(shoulder, collar, 1f - 0.5f * open);
                        wide.C.y = collar.C.y; wide.C.z = collar.C.z;
                        wide.W = SK.Chest;   // it lies on the chest: half on the neck, the neck's pose would pull its front inside
                        // a smaller opening comes round the neck in a circle, not a wide flat oval
                        if (open < 0.8f) wide.RU = Mathf.Lerp(collar.RU, wide.RU, 0.7f);
                        // behind, it lies on the base of the neck (wider, it stood out behind the neck like a collar
                        // in profile once the neck leant forward)
                        wide.RVNeg = collar.RVNeg * (TunicV2 ? 1.03f : 1f + 0.3f * open);
                        // and it comes down a little behind too, onto the top of the back (see BackAt)
                        if (TunicV2) wide = BackAt(wide, wide.C.y - (open < 0.3f ? 0.008f : 0.02f + 0.015f * open) * S, tAdd * 1.5f);   // (a closed neck stays up at the base of the neck: lower, the top of the back showed bare above it)
                        float yF = collar.C.y - open * 0.085f * S;
                        Ring onChest = TorsoAt(yF).Inflated(1.05f, tAdd * 1.5f);
                        wide.RVPos = onChest.C.z + onChest.RVPos - wide.C.z;
                        wide.Dip = wide.C.y - yF;
                        float yS = yF - scoopW / 0.8f * S * 0.9f;   // the cloth's edge in front meets the border's lower edge
                        Ring belowChest = TorsoAt(yS).Inflated(1.05f, tAdd * 1.5f);
                        shoulder.RVPos = Mathf.Max(shoulder.RVPos, belowChest.C.z + belowChest.RVPos - shoulder.C.z);
                        shoulder.Dip = Mathf.Max(0f, shoulder.C.y - yS);
                        // its outer edges (the armholes) come in and down to lie on the round of the shoulder
                        shoulder.RU *= open >= 0.8f ? 1.01f : 0.985f;   // (sleeveless: the arm's root showed through it inside the armhole)
                        if (open >= 0.8f) shoulder.RVPos += 0.016f * S;
                        shoulder.SideDrop = 0.007f * S;
                        // The scoop goes lower than the top chest rings; their fronts step down under it too, or the
                        // cloth between them would rise in front of the border and the chest.
                        int first = rs.Count;
                        while (first > 1 && rs[first - 1].C.y > yS - 0.03f * S) first--;
                        int n = rs.Count - first;
                        for (int j = 0; j < n; j++)
                        {
                            Ring r = rs[first + j];
                            float yt = yS - 0.012f * S * (n - j);
                            if (r.C.y <= yt) continue;
                            Ring at = TorsoAt(yt).Inflated(1.05f, tAdd);
                            r.RVPos = Mathf.Max(r.RVPos, at.C.z + at.RVPos - r.C.z);
                            r.Dip = r.C.y - yt;
                            rs[first + j] = r;
                        }
                        collar = wide;
                    }
                    rs.Add(shoulder); rs.Add(collar);
                    return rs;
                }
                // the border at the neck and round a sleeve's end
                void NeckTrim(List<Ring> body)
                {
                    Ring a = body[body.Count - 2], b = body[body.Count - 1];
                    float k = Mathf.Clamp01(1f - TrimHeight * 1.2f * S / Mathf.Max(0.01f, Vector3.Distance(a.C, b.C) + (a.RU - b.RU)));
                    Ring m = Mid(a, b, k);
                    B.Loft(new List<Ring> { m.Inflated(1.02f, tAdd * 0.6f), b.Inflated(1.02f, tAdd * 0.6f) }, TorsoSeg, Trim, false, false);
                }
                // A broad border round a scoop neckline, lying on the chest and shoulders just outside the edge.
                // bareSide/yCut: an exomis, its edge cut down on the diagonal to under that arm (see ExomisCut).
                void ScoopTrim(Ring edge, float w, float bareSide = 0f, float yCut = 0f)
                {
                    // phase 1: every neckline border as wide as scoopW; the texture is stretched to match, so the
                    // Greek key keeps its shape in the thinner band instead of being cut
                    float uvV = 2f;
                    if (!LegacyTunic) { uvV = 2f * w / (scoopW * S); w = scoopW * S; }
                    Ring o = edge;
                    // the same width all the way round: out over the shoulders as far as down the chest and the back
                    o.RU += w * 0.8f; o.RVNeg += w * 0.8f; o.C.y -= w * 0.3f; o.Dip += w * 0.65f;
                    float yFront = o.C.y - o.Dip;
                    Ring ch = TunicV2 ? TorsoAt(yFront).Inflated(1.065f, tAdd * 2.5f)   /* (at 1.045 the cloth, at 1.05, covered it in front) */ : TorsoAt(yFront).Inflated(1.07f, tAdd * 2.5f);
                    o.RVPos = ch.C.z + ch.RVPos - o.C.z;
                    Ring e0 = edge.Inflated(1.01f, tAdd * 1.2f), e1 = o.Inflated(1f, tAdd * 1.5f);
                    if (TunicV2)
                    {
                        // behind, the border goes down the back from the edge, lying on it
                        float yb = edge.C.y - edge.BackDip;
                        e0 = BackAt(e0, yb, tAdd * 3f);   // (with the cloth's 6 mm under it, 8 mm buried the border)
                        e1 = BackAt(e1, yb - w * 0.9f, tAdd * 3f);
                    }
                    if (bareSide != 0f)
                    {
                        // on the bare side the border runs along the cut, lying on the body under it
                        e0 = e0.WithAlt(TorsoAt(yCut).Inflated(1.07f, tAdd * 1.6f), bareSide);
                        e1 = e1.WithAlt(TorsoAt(yCut - w * 0.9f).Inflated(1.07f, tAdd * 1.6f), bareSide);
                    }
                    // one row of the Greek key across the band: Loft runs v along the distance between the rings' centres,
                    // which here is far less than the band's width (it showed a thin slice of the pattern, a dark line)
                    if (!LegacyTunic) uvV = TrimHeight * 2f / Mathf.Max(0.002f * S, Vector3.Distance(e0.C, e1.C));
                    B.Loft(new List<Ring> { e0, e1 }, TorsoSeg, Trim, false, false, uvV);
                }
                // An exomis: on the bare side every ring above the armpit is pulled down to it, so the cloth's top edge
                // runs on a diagonal from the covered shoulder, across the chest and the back, to under the bare arm.
                void ExomisCut(List<Ring> body, float bareSide, float yCut)
                {
                    for (int i = 0; i < body.Count; i++)
                    {
                        Ring r = body[i];
                        if (r.C.y <= yCut) continue;
                        body[i] = r.WithAlt(TorsoAt(yCut).Inflated(1.05f, tAdd), bareSide);
                    }
                }
                // A sleeve's top: the top of the upper arm stands above the body's sloping shoulder line, so the sleeve
                // starts with a small ring tucked inside the tunic, towards the neck and down, then goes up and out over
                // the shoulder a little above the arm. Its open end is hidden and it moves with the arm.
                Ring SleeveTuck(Ring r)
                {
                    Ring t = r.Inflated(0.55f, 0f);
                    t.C += new Vector3(-Mathf.Sign(r.C.x) * 0.05f * S, -M.DeltR * 0.75f, 0f);
                    return t;
                }
                // The sleeve's top ring leans in towards the neck: its top lies on the shoulder's slope and the sleeve
                // rounds down over the deltoid, instead of standing up square over it.
                Ring SleeveTop(Ring r)
                {
                    float side = Mathf.Sign(r.C.x), tilt = 40f * Mathf.Deg2Rad;
                    r = r.Inflated(1.1f, add);   // (sleeves keep 6 mm: with 4 mm the deltoid shows through)
                    r.RVNeg *= 0.86f; r.RVPos *= 0.94f;   // flat on the shoulder blade and the chest: no padded lobes behind
                    r.U = new Vector3(-side * Mathf.Sin(tilt), Mathf.Cos(tilt), 0f);
                    r.C.y -= 0.004f * S;
                    return r;
                }
                // over the deltoid: a little lower and flatter on top than the arm's ring, so the cloth does not
                // stand up in a point over the shoulder
                Ring SleeveUpper(Ring r, float mul)
                {
                    r = r.Inflated(mul, add);
                    r.C.y -= M.DeltR * 0.14f; r.RU *= 0.93f;
                    return r;
                }
                // With sleeves the body's shoulder ring ends further in and slopes down at its ends: its outer corner
                // was what stood up over the hanging arm like a fin; the sleeve covers the shoulder's round instead.
                void SlopeShoulder(List<Ring> body)
                {
                    Ring sh = body[body.Count - 2];
                    if (!TunicV2) { sh.RU *= 0.94f; sh.SideDrop += 0.013f * S; }
                    else
                    {
                        // phase 2: the ring is set on the skin: the shoulder slopes up to the neck, and a ring cut in
                        // from its edge at the same height ran under it (the skin showing by the neckline)
                        // out over the arm's root (the top of the deltoid stands there when the arm hangs: the sleeve
                        // copied it as a pad) and down over it at the ends
                        sh.RU *= 0.94f; sh.SideDrop += 0.013f * S;
                        float lift = SkinTopY(sh.RU) + tAdd - (sh.C.y - sh.SideDrop);
                        if (lift > 0f) sh.C.y += lift;
                        body[body.Count - 2] = sh;
                        // halfway to the collar one more ring, set on the skin too (a straight run from the shoulder to
                        // the collar cut under the trapezius)
                        Ring col = body[body.Count - 1];
                        Ring mid = Mid(sh, col, 0.5f);
                        mid.Dip = Mathf.Lerp(sh.Dip, col.Dip, 0.5f); mid.SideDrop = sh.SideDrop * 0.4f;
                        float lm = SkinTopY(mid.RU) + tAdd - (mid.C.y - mid.SideDrop);
                        if (lm > 0f) mid.C.y += lm;
                        mid.W = SK.Chest;
                        body.Insert(body.Count - 1, mid);
                        // behind, the shoulder ring and this one go down the back in even steps from the ring under
                        // them to the neckline's back, each lying on the back (see BackAt)
                        Ring under = body[body.Count - 4];
                        float y0 = under.C.y - under.BackDip, y1 = col.C.y - col.BackDip;
                        for (int k = 1; k <= 2; k++)
                            body[body.Count - 4 + k] = BackAt(body[body.Count - 4 + k], Mathf.Lerp(y0, y1, k / 3f), tAdd * 1.5f);
                        return;
                    }
                    body[body.Count - 2] = sh;
                }
                Ring SleeveCap(Ring top, Ring next)
                {
                    // halfway out, half as leant: a round cap instead of a corner
                    Ring m = Mid(top, next, 0.5f);
                    m.U = (top.U + Vector3.up).normalized;
                    return m;
                }
                void SleeveTrim(Ring end, Ring before, float mul)
                {
                    float k = Mathf.Clamp01(1f - TrimHeight * 0.8f * S / Mathf.Max(0.01f, Vector3.Distance(end.C, before.C)));
                    B.Loft(new List<Ring> { Mid(before, end, k).Inflated(mul, tAdd * 2f), end.Inflated(mul, tAdd * 2f) }, LimbSeg, Trim, false, false);
                }
                // The tunic cut from the authored body (see AuthoredBody.Shell): it moves with the body's own weights, so
                // nothing of the body comes through it in any pose. Necklines, sleeves and armholes are cuts across fields
                // on the rest pose (arms out); the neckline, the sleeves' ends and the exomis' diagonal get the border.
                if (BodyTunic)
                {
                    int shirt = A.Shirt;
                    float armX = Mathf.Abs(M.Joints[SK.LeftArm].x), nz = M.Joints[SK.Neck1].z;
                    float open = shirt == 1 ? (CrewNeck ? 0f : 0.6f) : shirt == 3 ? 0.5f : 1f;
                    // a cone round the neck: on the shelf of the shoulders it cuts a round opening (rOpen out from the neck),
                    // down the chest and the back a level line; wider and a little lower in front for the open necklines
                    float rOpen = Mathf.Lerp(M.NeckR * 1.3f + 0.006f * S, armX * 0.5f, open), dip = Mathf.Lerp(0.008f, 0.035f, open) * S;
                    float FNeck(Vector3 r)
                    {
                        float dx = r.x, dz = r.z - nz, rr = Mathf.Sqrt(dx * dx + dz * dz) + 1e-5f;
                        float front = Mathf.Max(0f, dz / rr);
                        return (r.y - M.Neck1Y + dip * front * front) + (rOpen * (1f + 0.25f * open * front) - rr);
                    }
                    float yFrom = shirt == 4 ? M.HipsY - 0.02f * S : BeltY - 0.018f * S;   // (under the belt: the skirt comes out from under it)
                    float FBottom(Vector3 r) => yFrom - r.y;
                    bool sleeves = shirt == 1 || shirt == 3;
                    float endX = 0f;
                    if (sleeves) { var ar = arms[-1]; endX = Mathf.Abs((shirt == 1 ? ar[2] : ar[ar.Count - 1]).C.x); }
                    float FSleeve(Vector3 r) => Mathf.Abs(r.x) - endX;
                    float armhole = armX - 0.004f * S;
                    float FArmhole(Vector3 r) => Mathf.Abs(r.x) - armhole;
                    float bare = Mathf.Sign(M.Joints[SK.RightArm].x), yCut = Ty(0.74f);
                    float FExomis(Vector3 r) => r.x * bare <= 0f ? -1f : r.y - (M.Neck1Y - (M.Neck1Y - yCut) * Mathf.Clamp01(r.x * bare / armX));
                    float Cut(Vector3 r)
                    {
                        float c = Mathf.Max(FNeck(r), FBottom(r));
                        c = Mathf.Max(c, sleeves ? FSleeve(r) : FArmhole(r));
                        if (shirt == 2) c = Mathf.Max(c, FExomis(r));
                        return c;
                    }
                    float Border(Vector3 r)
                    {
                        float c = FNeck(r);
                        if (sleeves) c = Mathf.Max(c, FSleeve(r));
                        if (shirt == 2) c = Mathf.Max(c, FExomis(r));
                        return c;
                    }
                    float BorderU(Vector3 r) => Mathf.Abs(r.x) > armX
                        ? Mathf.Atan2(r.y - M.ArmY, r.z) / (2f * Mathf.PI) + 0.5f
                        : Mathf.Atan2(r.x, r.z - nz) / (2f * Mathf.PI) + 0.5f;
                    AuthoredBody.Shell(B, DebugTunicParts ? Under : Cloth, Trim, 0.009f * S, Cut, Border, 0.032f * S, BorderU, TrimHeight * 2f, 2f, 14, false, null, BeltY + 0.045f * S, M.ArmY - 0.05f * S, 0.006f * S);   // (draped over the hollows, hanging loose from the chest, bloused over the belt)
                    if (shirt != 4 && TunicHem() > 0f) Skirt(TunicHem(), (shirt == 2 ? 0.95f : shirt == 1 ? 1f : 1.05f) * 1.12f);   // (flared: it falls loose from the belt)
                }
                else switch (A.Shirt)
                {
                    case 1: // short tunic: short sleeves, skirt to mid-thigh, a round neckline with the border
                    {
                        var body = TunicBody(M.LegTopY - 0.02f * S, CrewNeck ? 0.2f : 0.6f);
                        SlopeShoulder(body);
                        B.Loft(body, TorsoSeg, Cloth, false, false);
                        Skirt(TunicHem(), 1f);
                        ScoopTrim(body[body.Count - 1], ScoopTrimW * S * 0.8f);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var ar = arms[side];
                            Ring st = SleeveTop(ar[0]), s1 = SleeveUpper(ar[1], 1.15f);
                            float endMul = TunicV2 ? 1.1f : 1.16f;
                            B.Loft(new List<Ring> { SleeveTuck(ar[0]), st, SleeveCap(st, s1), s1, ar[2].Inflated(endMul, TunicV2 ? add : tAdd) }, LimbSeg, DebugTunicParts ? Cloth2 : Cloth, false, false);
                            SleeveTrim(ar[2], ar[1], endMul + 0.03f);
                        }
                        break;
                    }
                    case 2: // exomis: the sleeveless tunic over the left shoulder only, cut on the diagonal, right shoulder and arm bare
                    {
                        float bare = Mathf.Sign(M.Joints[SK.RightArm].x), yCut = Ty(0.74f);
                        var body = TunicBody(M.LegTopY - 0.02f * S, 1f);
                        ExomisCut(body, bare, yCut);
                        B.Loft(body, TorsoSeg, Cloth, false, false);
                        Skirt(TunicHem(), 0.95f);
                        ScoopTrim(body[body.Count - 1], ScoopTrimW * S, bare, yCut);
                        break;
                    }
                    case 3: // long tunic: long sleeves to the wrist, skirt to the knee, a round neckline with the border
                    {
                        var body = TunicBody(M.LegTopY - 0.02f * S, 0.55f);
                        SlopeShoulder(body);
                        B.Loft(body, TorsoSeg, Cloth, false, false);
                        Skirt(TunicHem(), 1.05f);
                        ScoopTrim(body[body.Count - 1], ScoopTrimW * S * 0.8f);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var ar = arms[side];
                            Ring st = SleeveTop(ar[0]), s1 = SleeveUpper(ar[1], 1.12f);
                            var sl = new List<Ring> { SleeveTuck(ar[0]), st, SleeveCap(st, s1), s1 };
                            for (int i = 2; i < ar.Count; i++) sl.Add(ar[i].Inflated(i == ar.Count - 1 ? 1.25f : 1.16f, tAdd));   // room for the forearm muscle and the triceps
                            B.Loft(sl, LimbSeg, Cloth, false, false);
                            SleeveTrim(sl[sl.Count - 1], sl[sl.Count - 2], 1.03f);
                        }
                        break;
                    }
                    case 4: // sleeveless tunic: broad shoulders, bare arms, a wide round neckline with the border, to the waist
                    {
                        var body = TunicBody(M.HipsY - 0.02f * S, 1f);
                        B.Loft(body, TorsoSeg, Cloth, false, false);
                        ScoopTrim(body[body.Count - 1], ScoopTrimW * S);
                        break;
                    }
                    case 5: // sleeveless long tunic (chiton): the sleeveless tunic's top, skirt to the knee
                    {
                        var body = TunicBody(M.LegTopY - 0.02f * S, 1f);
                        B.Loft(body, TorsoSeg, Cloth, false, false);
                        Skirt(TunicHem(), 1.05f);
                        ScoopTrim(body[body.Count - 1], ScoopTrimW * S);
                        break;
                    }
                    default: // bare chest (a band for female gladiators)
                        if (fem > 0.5f && chest == null) B.Loft(TorsoBand(Ty(0.6f), Ty(0.78f), 2, 1.05f, add), TorsoSeg, Cloth, false, false);
                        break;
                }

                // Belt
                float by = BeltY;
                if (BodyTunic)
                {
                    // cut from the body too, over the tunic, and down far enough to hold the skirt's top under it
                    float lo = by - 0.028f * S, hi = by + 0.028f * S;
                    // a smooth band round the trunk (cut from the body it followed every bump and broke up behind), as
                    // wide as the trunk is anywhere in it, clear of the tunic and of the skirt's tucked-in top
                    if (AuthoredBody.Girth(lo, hi, out var gc, out var gu, out var gf, out var gb))
                    {
                        float clear = 0.026f * S;
                        Ring Band(float y, float inset)
                        {
                            var r = new Ring(new Vector3(0f, y, gc.z), Vector3.right, Vector3.forward, gu + clear - inset, gf + clear - inset, gb + clear - inset, new BW(SK.Hips, SK.Spine1, 0.25f));
                            return r;
                        }
                        float e = 0.003f * S;
                        B.Loft(new List<Ring> { Band(lo, e), Band(lo + e, 0f), Band(hi - e, 0f), Band(hi, e) }, TorsoSeg, Leather, false, false);
                    }
                    else
                        AuthoredBody.Shell(B, Leather, Leather, 0.024f * S, r => Mathf.Max(lo - r.y, r.y - hi), null, 0f, null, 0f, 2f, 14);
                }
                else if (!OwnHead)
                    B.Loft(TorsoBand(by - 0.03f * S, by + 0.03f * S, 1, A.Shirt == 0 ? 1.08f : 1.12f, add * 2f), TorsoSeg, Leather, false, false);

                // ---- shoes (under boots, if any)
                var boots = Piece(ArmorSlot.Boots);
                for (int side = -1; side <= 1; side += 2)
                {
                    var f = feet[side];
                    var lg = legs[side];
                    if (boots != null)
                    {
                        // Boots: the whole foot plus the lower shin.
                        var bf = new List<Ring>();
                        foreach (var r in f) bf.Add(r.Inflated(1.18f, add));
                        B.Loft(bf, LimbSeg, Mat(boots), true, true);
                        B.Loft(new List<Ring> { lg[6].Inflated(1.3f, add * 2f), lg[5].Inflated(1.25f, add * 2f),
                                                Mid(lg[4], lg[5], 0.5f).Inflated(1.2f, add * 2f) }, LimbSeg, Mat(boots), false, false);
                        if (boots.Heavy)
                            B.Box(f[3].C + new Vector3(0, 0.02f * S, -0.01f * S), new Vector3(0.09f, 0.04f, 0.08f) * S, Quaternion.identity, Metal, side < 0 ? SK.LeftToeBase : SK.RightToeBase);
                        continue;
                    }
                    if (OwnHead) continue;
                    // Sole + straps (sandals); caligae lace up the shin.
                    var sole = new List<Ring>();
                    foreach (var r in f) { var q = r.Inflated(1.08f, add); sole.Add(q); }
                    B.Loft(new List<Ring> { Flat(sole[0]), Flat(sole[1]), Flat(sole[2]), Flat(sole[3]) }, LimbSeg, Leather, true, true);
                    B.Loft(new List<Ring> { Band(f[1], 0.012f), Band(f[1], -0.012f) }, LimbSeg, Leather, false, false);
                    B.Loft(new List<Ring> { lg[6].Inflated(1.12f, add), Mid(lg[6], lg[5], 0.3f).Inflated(1.12f, add) }, LimbSeg, Leather, false, false);
                    if (A.Shoes == 1)
                    {
                        // the laces climb the leg to under the knee, round the calf: each band on the leg's own rings
                        // (ankle, lower shin, calf, knee), so it hugs the muscle instead of cutting a straight line in
                        Ring On(float t)
                        {
                            t = Mathf.Clamp01(t) * 3f;
                            int i = Mathf.Min(2, (int)t);
                            return Mid(lg[6 - i], lg[5 - i], t - i).Inflated(1.1f, add);
                        }
                        for (int k = 1; k <= 4; k++)
                        {
                            float t0 = k / 5f + 0.02f;
                            B.Loft(new List<Ring> { On(t0), On(t0 + 0.035f) }, LimbSeg, Leather, false, false);
                        }
                    }
                }

                BuildUndershirt(add);
                BuildArmor(add);
            }

            /// <summary>
            /// Under a chest piece or shoulder guards the bare skin between plates looks wrong: a grey/black undershirt
            /// (body and sleeves to the elbow) goes under them unless a tunic already covers the body.
            /// </summary>
            void BuildUndershirt(float add)
            {
                if (Piece(ArmorSlot.Chest) == null && Piece(ArmorSlot.Shoulders) == null) return;
                if (A.Shirt == 1 || A.Shirt == 3) return; // tunics already cover it
                float y0 = M.HipsY, y1 = M.Neck1Y;
                B.Loft(TorsoBand(M.HipsY - 0.03f * S, Mathf.Lerp(y0, y1, 1.02f), 7, 1.035f, add * 0.6f), TorsoSeg, Under, false, false);
                for (int side = -1; side <= 1; side += 2)
                {
                    var ar = arms[side];
                    B.Loft(new List<Ring> { ar[0].Inflated(1.04f, add * 0.6f), ar[1].Inflated(1.08f, add * 0.6f), ar[2].Inflated(1.1f, add * 0.6f),
                                            ar[3].Inflated(1.14f, add * 0.6f) }, LimbSeg, Under, false, false);
                }
            }

            static Ring Mid(Ring a, Ring b, float k)
            {
                var r = a;
                r.C = Vector3.Lerp(a.C, b.C, k);
                r.RU = Mathf.Lerp(a.RU, b.RU, k);
                r.RVPos = Mathf.Lerp(a.RVPos, b.RVPos, k);
                r.RVNeg = Mathf.Lerp(a.RVNeg, b.RVNeg, k);
                r.Dip = Mathf.Lerp(a.Dip, b.Dip, k);
                r.SideDrop = Mathf.Lerp(a.SideDrop, b.SideDrop, k);
                r.BackDip = Mathf.Lerp(a.BackDip, b.BackDip, k);
                r.AltK = Mathf.Lerp(a.AltK, b.AltK, k);
                r.AltC = Vector3.Lerp(a.AltC, b.AltC, k);
                r.AltRU = Mathf.Lerp(a.AltRU, b.AltRU, k);
                r.AltRVPos = Mathf.Lerp(a.AltRVPos, b.AltRVPos, k);
                r.AltRVNeg = Mathf.Lerp(a.AltRVNeg, b.AltRVNeg, k);
                r.W = k < 0.5f ? a.W : b.W;
                return r;
            }

            /// <summary>Foot ring squashed into a thin sole at the bottom.</summary>
            Ring Flat(Ring r)
            {
                var q = r;
                q.RVPos = 0.012f * S; // the foot rings use V = up: keep only a thin slab above the ground
                return q;
            }

            Ring Band(Ring r, float dz)
            {
                var q = r.Inflated(1.12f, 0.004f * S);
                q.C += new Vector3(0, 0, dz * S);
                return q;
            }

            /// <summary>Armour pieces (light = leather, heavy = metal) over the clothes.</summary>
            void BuildArmor(float add)
            {
                float y0 = M.HipsY, y1 = M.Neck1Y;
                float Ty(float f) => Mathf.Lerp(y0, y1, f);

                var chest = Piece(ArmorSlot.Chest);
                if (chest != null)
                {
                    if (!chest.Heavy)
                    {
                        B.Loft(TorsoBand(Ty(0.12f), Ty(0.93f), 6, 1.13f, add * 2f), TorsoSeg, Leather, false, false);
                        B.Loft(TorsoBand(Ty(0.1f), Ty(0.16f), 1, 1.17f, add * 2f), TorsoSeg, Metal, false, false); // bronze trim
                    }
                    else
                    {
                        for (int k = 0; k < 6; k++)
                        {
                            float ya = Mathf.Lerp(Ty(0.1f), Ty(0.62f), k / 6f);
                            B.Loft(TorsoBand(ya, ya + 0.05f * S, 1, 1.15f + k * 0.004f, add * 2f), TorsoSeg, Metal, false, false);
                        }
                        B.Loft(TorsoBand(Ty(0.64f), Ty(0.97f), 3, 1.15f, add * 2f), TorsoSeg, Metal, false, false);
                    }
                }

                var shoulders = Piece(ArmorSlot.Shoulders);
                var armP = Piece(ArmorSlot.Arms);
                var gloves = Piece(ArmorSlot.Gloves);
                for (int side = -1; side <= 1; side += 2)
                {
                    bool left = side < 0;
                    int sh = left ? SK.LeftShoulder : SK.RightShoulder, arm = sh + 1;
                    var ar = arms[side];
                    if (shoulders != null && Armor.Covers(ArmorSlot.Shoulders, side))
                    {
                        Vector3 j0 = M.Joints[arm];
                        int layers = 3;
                        for (int k = 0; k < layers; k++)
                        {
                            float w = shoulders.Heavy ? 0.19f : 0.15f;
                            Vector3 p = j0 + new Vector3(side * (0.0f + k * 0.025f), 0.05f - k * 0.045f, 0f) * S;
                            B.Box(p, new Vector3(w * 0.85f, shoulders.Heavy ? 0.03f : 0.02f, w) * S,
                                Quaternion.Euler(0, 0, -side * (18f + k * 14f)), Mat(shoulders), new BW(sh, arm, 0.75f));
                        }
                    }
                    if (armP != null && Armor.Covers(ArmorSlot.Arms, side))
                    {
                        var rings = new List<Ring>();
                        int from = armP.Heavy ? 1 : 3;
                        for (int i = from; i < ar.Count; i++) rings.Add(ar[i].Inflated(armP.Heavy ? 1.22f : 1.16f, add * 2f));
                        B.Loft(rings, LimbSeg, Mat(armP), false, false);
                        if (armP.Heavy) B.Box(ar[3].C + Vector3.back * 0.035f * S, new Vector3(0.07f, 0.07f, 0.04f) * S, Quaternion.identity, Metal, new BW(arm, arm + 1, 0.5f));
                    }
                    else if (left && armP == null && gloves == null && !OwnHead)
                    {
                        // Leather bracer on the shield forearm (default look).
                        B.Loft(new List<Ring> { ar[4].Inflated(1.15f, add), ar[5].Inflated(1.25f, add) }, LimbSeg, Leather, false, false);
                    }
                    if (gloves != null && Armor.Covers(ArmorSlot.Gloves, side))
                    {
                        var h = hands[side];
                        var g = new List<Ring> { ar[5].Inflated(1.45f, add * 2f) };
                        foreach (var r in h) g.Add(r.Inflated(1.2f, add));
                        B.Loft(g, 6, Mat(gloves), false, true);
                    }
                }

                var legP = Piece(ArmorSlot.Legs);
                var ankles = Piece(ArmorSlot.Ankles);
                for (int side = -1; side <= 1; side += 2)
                {
                    var lg = legs[side];
                    int leg = side < 0 ? SK.LeftLeg : SK.RightLeg;
                    if (legP != null && Armor.Covers(ArmorSlot.Legs, side))
                    {
                        B.Loft(new List<Ring> { lg[1].Inflated(1.14f, add * 2f), lg[2].Inflated(1.16f, add * 2f), Mid(lg[2], lg[3], 0.7f).Inflated(1.18f, add * 2f) },
                            LimbSeg, Mat(legP), false, false);
                        if (legP.Heavy)
                            B.Box(lg[3].C + Vector3.forward * (lg[3].RVPos + 0.02f * S), new Vector3(0.08f, 0.09f, 0.035f) * S, Quaternion.identity, Metal, new BW(leg, leg + 1, 0.5f));
                    }
                    if (ankles != null && Armor.Covers(ArmorSlot.Ankles, side))
                    {
                        if (ankles.Heavy)
                            B.Loft(new List<Ring> { lg[3].Inflated(1.2f, add * 2f), lg[4].Inflated(1.15f, add * 2f), lg[5].Inflated(1.3f, add * 2f), lg[6].Inflated(1.35f, add * 2f) },
                                LimbSeg, Metal, false, false);
                        else
                            B.Loft(new List<Ring> { Mid(lg[4], lg[5], 0.6f).Inflated(1.22f, add * 2f), lg[5].Inflated(1.24f, add * 2f), lg[6].Inflated(1.28f, add * 2f) },
                                LimbSeg, Leather, false, false);
                    }
                }
            }
        }
    }
}
