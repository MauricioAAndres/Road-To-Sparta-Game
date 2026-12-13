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
        public const int Skin = 0, Cloth = 1, Leather = 2, Metal = 3, Hair = 4, Dark = 5, Crest = 6, Cloth2 = 7, Under = 8, White = 9, Scar = 10, Trim = 11;

        static int TorsoSeg = 12, LimbSeg = 8, HeadSeg = 12;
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
            var m = new BodyMetrics(a);
            var go = new GameObject("Humanoid");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<HumanoidRig>();
            rig.Appearance = a.Clone();
            rig.Armor = armor;
            rig.Metrics = m;
            rig.Bones = SK.Create(go.transform, m.Joints);

            var b = new SkinnedMeshBuilder();
            var ctx = new Ctx { A = a, M = m, B = b, Armor = armor };
            ctx.BuildBody();
            ctx.BuildHead();
            ctx.BuildClothes();
            b.Occlusion = ctx.Occlusion;

            Mesh mesh = b.Build("Gladiator_" + a.Name, sky, ground, out int[] used);
            var bind = new Matrix4x4[SK.Count];
            for (int i = 0; i < SK.Count; i++)
                bind[i] = rig.Bones[i].worldToLocalMatrix * go.transform.localToWorldMatrix;
            mesh.bindposes = bind;

            var skinGo = new GameObject("Mesh");
            skinGo.transform.SetParent(go.transform, false);
            var smr = skinGo.AddComponent<SkinnedMeshRenderer>();
            // Vertices are in the Humanoid object's space; the renderer sits at the same place.
            smr.sharedMesh = mesh;
            smr.bones = rig.Bones;
            smr.rootBone = rig.Bones[SK.Hips];
            smr.updateWhenOffscreen = true;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; // PS3 look only
            smr.receiveShadows = false;
            smr.skinnedMotionVectors = false;
            armorForMaterials = armor;
            var all = Materials(a);
            var mats = new Material[used.Length];
            for (int i = 0; i < used.Length; i++) mats[i] = PS2Materials.Person(all[used[i]], used[i] == Metal ? 0.3f : used[i] == Leather ? 0.06f : used[i] == Hair || used[i] == White ? 0.08f : 0.025f, true); // (far off they thin out, not pop; only the bronze shines; no holes from inside)
            smr.sharedMaterials = mats;

            rig.Renderer = smr;
            rig.Triangles = b.TriangleCount;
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
                PS2Materials.Flat(new Color(0.82f, 0.79f, 0.72f)),                                   // the whites of the eyes
                PS2Materials.Get("skin_" + Hex(Scarred(a.SkinColor)), PS2Textures.Skin, Scarred(a.SkinColor)), // an old scar
                TrimMaterial(a.ClothTint),                                                              // the tunic's border
            };
        }

        /// <summary>The tunic's border: a band darker than the cloth with a Greek key in a lighter, golden tone.</summary>
        static Material TrimMaterial(Color cloth)
        {
            Color t = Color.Lerp(cloth * 0.75f, new Color(0.78f, 0.56f, 0.28f), 0.4f);
            var m = PS2Materials.Get("trim_" + ColorUtility.ToHtmlStringRGB(t), PS2Textures.Meander, t);
            m.SetTextureScale("_BaseMap", new Vector2(TrimKeys, 1f / (TrimHeight * 2f)));   // (Loft: v runs 2 per metre)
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
                    if (below >= 0f && below < 0.1f * S) occ *= Mathf.Lerp(0.7f, 1f, Mathf.SmoothStep(0f, 1f, below / (0.1f * S)));
                    if (above >= 0f && above < 0.04f * S) occ *= Mathf.Lerp(0.86f, 1f, above / (0.04f * S));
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
                T(Ty(0.99f), Mathf.Lerp(M.NeckR * 1.5f, M.ShoulderHalf, Mathf.Lerp(0.2f, 0.55f, M.ShoulderHeight) + mus * 0.08f), M.NeckR * 1.3f, M.NeckR * 1.45f, SK.Chest);
                T(Ty(1.04f), M.NeckR * 1.2f, M.NeckR * 1.12f, M.NeckR * 1.2f, new BW(SK.Chest, SK.Neck1, 0.5f));
                var tr = new List<Ring>();
                foreach (var t in torso) tr.Add(t.r);
                B.Loft(tr, TorsoSeg, Skin, true, false);

                // Neck up into the head.
                var neck = new List<Ring>
                {
                    new Ring(new Vector3(0, y1 - 0.02f * S, 0), Vector3.right, Vector3.forward, M.NeckR * 1.1f, M.NeckR, M.NeckR * 1.1f, SK.Neck1),
                    new Ring(M.Joints[SK.Neck2], Vector3.right, Vector3.forward, M.NeckR, M.NeckR * 0.95f, M.NeckR, new BW(SK.Neck1, SK.Neck2, 0.5f)),
                    new Ring(M.Joints[SK.Head] + new Vector3(0, 0.01f, 0), Vector3.right, Vector3.forward, M.NeckR * 0.95f, M.NeckR * 0.9f, M.NeckR, new BW(SK.Neck2, SK.Head, 0.7f)),
                };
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
                    R(j0 - dir * 0.05f * S + Vector3.down * 0.01f * S, M.DeltR, M.DeltR * 0.95f, M.DeltR, new BW(sh, arm, 0.6f)),
                    R(j0 + dir * 0.06f * S, M.DeltR, M.DeltR, M.DeltR * 0.95f, arm),
                    R(Vector3.Lerp(j0, j1, 0.5f), M.BicepR * 0.92f, M.BicepR * (1.05f + mus * 0.1f), M.BicepR, arm),
                    R(j1, M.ElbowR, M.ElbowR, M.ElbowR * 1.05f, new BW(arm, fore, 0.5f)),
                    R(Vector3.Lerp(j1, j2, 0.3f), M.ForeR, M.ForeR * 1.05f, M.ForeR, fore),
                    R(j2 - dir * 0.01f * S, M.WristR * 0.8f, M.WristR, M.WristR, new BW(fore, hand, 0.4f)),
                };
                arms[side] = rings;
                B.Loft(rings, LimbSeg, Skin, false, false);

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
                    R(Vector3.Lerp(knee, ankle, 0.3f), M.CalfR, 0.9f, 1.15f, shin),
                    R(Vector3.Lerp(knee, ankle, 0.75f), M.AnkleR * 1.15f, 1f, 1f, shin),
                    R(ankle + Vector3.up * 0.02f * S, M.AnkleR, 1f, 1f, new BW(shin, foot, 0.5f)),
                };
                legs[side] = rings;
                B.Loft(rings, LimbSeg, Skin, false, true);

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

            Vector3 HeadCenter => new Vector3(0, M.ChinY + M.HeadH * 0.45f, 0.01f * HS);

            /// <summary>Point on the head surface: t = 0 chin .. 1 crown (t &lt; 0 hangs below the chin), a = angle (90 deg = face).</summary>
            Vector3 HeadPoint(float t, float aDeg, float inflate = 1f)
            {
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
                int cols = HeadSeg; const int rows = 5;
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
                float[] rowsT = { 0f, 0.08f, 0.15f, 0.22f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f, 0.78f, 0.85f, 0.92f, 0.97f, 1f };
                Vector3 ctr = HeadCenter;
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

                // Hair (hidden under a helmet)
                var helmet = Piece(ArmorSlot.Helmet);
                if (helmet == null)
                {
                    switch (A.HairStyle)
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
                switch (helmet != null && helmet.Model == 2 ? 0 : A.Beard)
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
                            float tHigh = Mathf.Lerp(0.5f, 0.27f, Mathf.Sin(a * Mathf.Deg2Rad));
                            return HeadPoint(Mathf.Lerp(low, tHigh, r / (float)rows), a, 1.07f);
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
            void SkirtLoft(List<Ring> rings, int mat, bool trim = false, int pleats = 0, int hipRows = 1)
            {
                int cols = TorsoSeg, rows = rings.Count - 1;
                float leftSign = Mathf.Sign(M.Joints[SK.LeftLeg].x);
                // Below the waist every ring must clear the thighs (and shorts over them) with room to spare, more in
                // front and lower down: the thighs lean forward in every pose and would poke through a tight skirt.
                float thigh = M.ThighR * 1.15f + 0.03f * S, legX = Mathf.Abs(M.Joints[SK.LeftLeg].x);
                var rs = new List<Ring>();
                for (int r = 0; r < rings.Count; r++)
                {
                    var rr = rings[r];
                    if (r == 0) { rr.RU = Mathf.Max(rr.RU * 1.06f, legX + thigh + 0.03f * S); rr.RVPos = Mathf.Max(rr.RVPos * 1.1f, thigh * 1.35f); rr.RVNeg *= 1.04f; }   // waist: a little room in front of the belly/crotch
                    else
                    {
                        float k = r / Mathf.Max(1f, rows);
                        rr.RU = Mathf.Max(rr.RU, legX + thigh + 0.03f * S);
                        rr.RVPos = Mathf.Max(rr.RVPos * 0.85f, thigh * (1.3f + 0.1f * k));   // room for the thighs, not a prow
                        rr.RVNeg = Mathf.Max(rr.RVNeg, thigh * 1.08f);
                    }
                    rs.Add(rr);
                }
                // tuck: one more ring above the waist, tight and under the belt, so the top edge closes against the
                // tunic/body and there is no open ledge to see the skin through
                {
                    var t = rings[0]; t.C.y += 0.07f * S; t.RVPos *= 1.08f; if (hipRows == 0) t = t.Inflated(0.8f, 0f);   // under another skirt: well inside it
                    rs.Insert(0, t); rows++;
                }
                Vector3 inside = (rs[0].C + rs[rs.Count - 1].C) * 0.5f;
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
                    float k = Mathf.Clamp01(1f - TrimHeight * S / Mathf.Max(0.01f, Vector3.Distance(lo.C, hi.C)));
                    Sheet(new List<Ring> { Mid(hi, lo, k).Inflated(1.012f, 0.002f * S), lo.Inflated(1.012f, 0.002f * S) }, Trim, -1);
                }

                void Sheet(List<Ring> list, int m, int hipRows)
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
                    }, inside, m);
                }
            }

            /// <summary>Where the shirt's skirt ends, or 0 if the shirt has none.</summary>
            float TunicHem()
            {
                switch (A.Shirt)
                {
                    case 1: return M.KneeY + 0.16f * S;
                    case 2: return M.KneeY + 0.2f * S;
                    case 3: case 5: return M.KneeY - 0.02f * S;
                    default: return 0f;
                }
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
                switch (A.Pants)
                {
                    case 1:
                    case 2:
                    {
                        // Bracae: shorts to above the knee, or trousers to the ankle. Under a tunic's skirt only the legs
                        // are drawn, from the upper thigh down, so no band of them shows through the cloth at the hips.
                        bool underSkirt = A.Shirt == 1 || A.Shirt == 2 || A.Shirt == 3 || A.Shirt == 5;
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
                            Ring a = OnSkirt(tunicHem + 0.04f * S).Inflated(0.82f, 0f);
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
                void Skirt(float hem, float flare)
                {
                    Ring sk0 = hip.Inflated(1.07f, add); sk0.C.y = M.LegTopY - 0.02f * S;
                    Ring sk1 = hip.Inflated(1.2f * flare, 0.015f * S); sk1.C.y = M.LegTopY - 0.15f * S;
                    Ring sk2 = hip.Inflated(1.46f * flare, 0.04f * S); sk2.C.y = hem;
                    Ring skm = sk1; skm.C = Vector3.Lerp(sk1.C, sk2.C, 0.5f); skm.RU = Mathf.Lerp(sk1.RU, sk2.RU, 0.5f);
                    skm.RVPos = Mathf.Lerp(sk1.RVPos, sk2.RVPos, 0.5f); skm.RVNeg = Mathf.Lerp(sk1.RVNeg, sk2.RVNeg, 0.5f);
                    sk0.W = sk1.W = skm.W = sk2.W = SK.Hips;
                    SkirtLoft(new List<Ring> { sk0, sk1, skm, sk2 }, Cloth, true);
                }
                // A tunic's body up to a round neckline that hugs the neck. The top of the torso is a nearly flat shelf
                // from the shoulders to the neck, and scaling it outwards does not lift it, so the skin there would show
                // through; the shoulder ring is lifted a little and the last ring is a collar a little out from the neck.
                const float ScoopTrimW = 0.042f;   // the scoop neckline's border, metres (times S)
                // yFrom: where the body starts (the skirt is separate). open: 0 = a collar round the neck, 1 = a wide
                // round neckline halfway out to the shoulders and a little lower.
                List<Ring> TunicBody(float yFrom, float open = 0f)
                {
                    // every body ring on the way up (sampling between them would cut the chest and let it show)
                    var rs = new List<Ring> { TorsoAt(yFrom).Inflated(1.05f, add) };
                    foreach (var t in torso)
                        if (t.y > yFrom + 0.01f * S && t.y <= Ty(0.935f)) rs.Add(t.r.Inflated(1.05f, add));
                    Ring shoulder = TorsoAt(Ty(0.99f)).Inflated(1.08f, add * 2f); shoulder.C.y += 0.015f * S;
                    // The collar sits round the base of the neck, centred on the neck (which leans forward of the chest),
                    // not raised: a collar higher than the shoulders reads as a hump from the side.
                    Vector3 nk = M.Joints[SK.Neck1];
                    Ring collar = TorsoAt(Ty(1.04f));
                    collar.C = new Vector3(0f, Ty(1.04f) + 0.006f * S, Mathf.Lerp(collar.C.z, nk.z, 0.6f));
                    collar.RU = Mathf.Max(collar.RU, M.NeckR * 1.2f) * 1.04f + add * 2f;
                    collar.RVPos = Mathf.Max(collar.RVPos, M.NeckR * 1.15f) * 1.04f + add * 2f;
                    collar.RVNeg = Mathf.Max(collar.RVNeg, M.NeckR * 1.2f) * 1.04f + add * 2f;
                    if (open > 0f)
                    {
                        // A scoop: halfway out to the shoulders at the sides, at the base of the neck behind, and down
                        // on the chest in front, lying on it (the rings' front dips). The shoulder ring dips a little
                        // further in front, so the cloth there is a band under the border, not a flap over the chest.
                        Ring wide = Mid(shoulder, collar, 1f - 0.5f * open);
                        wide.C.y = collar.C.y; wide.C.z = collar.C.z;
                        wide.W = SK.Chest;   // it lies on the chest: half on the neck, the neck's pose would pull its front inside
                        wide.RVNeg = collar.RVNeg * (1f + 0.3f * open);
                        float yF = collar.C.y - open * 0.085f * S;
                        Ring onChest = TorsoAt(yF).Inflated(1.05f, add * 1.5f);
                        wide.RVPos = onChest.C.z + onChest.RVPos - wide.C.z;
                        wide.Dip = wide.C.y - yF;
                        float yS = yF - ScoopTrimW * S * 0.9f;   // the cloth's edge in front meets the border's lower edge
                        Ring belowChest = TorsoAt(yS).Inflated(1.05f, add * 1.5f);
                        shoulder.RVPos = Mathf.Max(shoulder.RVPos, belowChest.C.z + belowChest.RVPos - shoulder.C.z);
                        shoulder.Dip = Mathf.Max(0f, shoulder.C.y - yS);
                        // its outer edges (the armholes) come in and down to lie on the round of the shoulder
                        shoulder.RU *= 0.985f;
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
                            Ring at = TorsoAt(yt).Inflated(1.05f, add);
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
                    B.Loft(new List<Ring> { m.Inflated(1.02f, add * 0.6f), b.Inflated(1.02f, add * 0.6f) }, TorsoSeg, Trim, false, false);
                }
                // A broad border round a scoop neckline, lying on the chest and shoulders just outside the edge.
                // bareSide/yCut: an exomis, its edge cut down on the diagonal to under that arm (see ExomisCut).
                void ScoopTrim(Ring edge, float w, float bareSide = 0f, float yCut = 0f)
                {
                    Ring o = edge;
                    // the same width all the way round: out over the shoulders as far as down the chest and the back
                    o.RU += w * 0.8f; o.RVNeg += w * 0.8f; o.C.y -= w * 0.3f; o.Dip += w * 0.65f;
                    float yFront = o.C.y - o.Dip;
                    Ring ch = TorsoAt(yFront).Inflated(1.07f, add * 2.5f);
                    o.RVPos = ch.C.z + ch.RVPos - o.C.z;
                    Ring e0 = edge.Inflated(1.01f, add * 1.2f), e1 = o.Inflated(1f, add * 1.5f);
                    if (bareSide != 0f)
                    {
                        // on the bare side the border runs along the cut, lying on the body under it
                        e0 = e0.WithAlt(TorsoAt(yCut).Inflated(1.07f, add * 1.6f), bareSide);
                        e1 = e1.WithAlt(TorsoAt(yCut - w * 0.9f).Inflated(1.07f, add * 1.6f), bareSide);
                    }
                    B.Loft(new List<Ring> { e0, e1 }, TorsoSeg, Trim, false, false);
                }
                // An exomis: on the bare side every ring above the armpit is pulled down to it, so the cloth's top edge
                // runs on a diagonal from the covered shoulder, across the chest and the back, to under the bare arm.
                void ExomisCut(List<Ring> body, float bareSide, float yCut)
                {
                    for (int i = 0; i < body.Count; i++)
                    {
                        Ring r = body[i];
                        if (r.C.y <= yCut) continue;
                        body[i] = r.WithAlt(TorsoAt(yCut).Inflated(1.05f, add), bareSide);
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
                Ring SleeveTop(Ring r) { r = r.Inflated(1.12f, add); r.C.y += 0.012f * S; return r; }
                void SleeveTrim(Ring end, Ring before, float mul)
                {
                    float k = Mathf.Clamp01(1f - TrimHeight * 0.8f * S / Mathf.Max(0.01f, Vector3.Distance(end.C, before.C)));
                    B.Loft(new List<Ring> { Mid(before, end, k).Inflated(mul, add * 2f), end.Inflated(mul, add * 2f) }, LimbSeg, Trim, false, false);
                }
                switch (A.Shirt)
                {
                    case 1: // short tunic: short sleeves, skirt to mid-thigh, a round neckline with the border
                    {
                        var body = TunicBody(M.LegTopY - 0.02f * S, 0.75f);
                        B.Loft(body, TorsoSeg, Cloth, false, false);
                        Skirt(TunicHem(), 1f);
                        ScoopTrim(body[body.Count - 1], ScoopTrimW * S * 0.85f);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var ar = arms[side];
                            B.Loft(new List<Ring> { SleeveTuck(ar[0]), SleeveTop(ar[0]), ar[1].Inflated(1.18f, add), ar[2].Inflated(1.2f, add) }, LimbSeg, Cloth, false, false);
                            SleeveTrim(ar[2], ar[1], 1.23f);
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
                        var body = TunicBody(M.LegTopY - 0.02f * S, 0.6f);
                        B.Loft(body, TorsoSeg, Cloth, false, false);
                        Skirt(TunicHem(), 1.05f);
                        ScoopTrim(body[body.Count - 1], ScoopTrimW * S * 0.8f);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var ar = arms[side];
                            var sl = new List<Ring> { SleeveTuck(ar[0]) };
                            for (int i = 0; i < ar.Count; i++) sl.Add(i == 0 ? SleeveTop(ar[0]) : ar[i].Inflated(i == ar.Count - 1 ? 1.25f : 1.1f, add));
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
                float by = M.HipsY + 0.02f * S;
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
                    // Sole + straps (sandals); caligae lace up the shin.
                    var sole = new List<Ring>();
                    foreach (var r in f) { var q = r.Inflated(1.08f, add); sole.Add(q); }
                    B.Loft(new List<Ring> { Flat(sole[0]), Flat(sole[1]), Flat(sole[2]), Flat(sole[3]) }, LimbSeg, Leather, true, true);
                    B.Loft(new List<Ring> { Band(f[1], 0.012f), Band(f[1], -0.012f) }, LimbSeg, Leather, false, false);
                    B.Loft(new List<Ring> { lg[6].Inflated(1.12f, add), Mid(lg[6], lg[5], 0.3f).Inflated(1.12f, add) }, LimbSeg, Leather, false, false);
                    if (A.Shoes == 1)
                        for (int k = 1; k <= 3; k++)
                        {
                            Ring r0 = Mid(lg[6], lg[4], k / 3.6f).Inflated(1.12f, add);
                            Ring r1 = Mid(lg[6], lg[4], k / 3.6f + 0.05f).Inflated(1.12f, add);
                            B.Loft(new List<Ring> { r0, r1 }, LimbSeg, Leather, false, false);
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
                    else if (left && armP == null && gloves == null)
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
