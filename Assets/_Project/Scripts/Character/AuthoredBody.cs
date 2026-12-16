using System.Collections.Generic;
using UnityEngine;
using SK = Gladiator.Character.SomaSkeleton;

namespace Gladiator.Character
{
    /// <summary>
    /// The body modelled in Blender (MPFB, scripts in Assets/_Project/Blender~, exported by body_step3_export.py to
    /// Resources/Body): a low-poly man, his head too (hair, beard and helmets are made over its shape), weighted to the SOMA joints, with its skin shading painted into
    /// a texture. Each character fits it to its own skeleton: the torso stretched through the hips, shoulders and neck,
    /// every limb segment moved and stretched onto its own bone, and widths scaled with height, muscle and fat.
    /// It stays bound with the arms down the way it was modelled (A-pose): the arm bones get a second slot each in the
    /// renderer, with the A-pose bind, so the rig keeps its T rest pose for everything else.
    /// </summary>
    public static class AuthoredBody
    {
        /// <summary>The SOMA arm joints that get a second, A-pose bind slot after the 30 joints (index 30 + i).</summary>
        public static readonly int[] ArmBones = { SK.LeftArm, SK.LeftForeArm, SK.LeftHand, SK.RightArm, SK.RightForeArm, SK.RightHand };

        [System.Serializable]
        internal class Data
        {
            public float height, neckR, headChinY, headTopY, headAxisZ;
            public string[] downNames; public float[] downJoints;   // (the player's model's arm joints as it was modelled, arms down)
            public int headRows, headCols;
            public float[] headEnv, marks, eyePositions, morphLo, morphHi, markLo, markHi;
            public string[] markNames, morphNames;
            public int[] eyeTriangles, eyeSubs, morphStart, morphIdx, skullIdx;
            public string[] jointNames;
            public float[] joints, positions, uvs, weights;
            public int[] bones, triangles;
            /// <summary>A model with its own hair, beard, eyes and sandals painted and modelled on (the player's own);
            /// its colours in its own map, not the skin tone.</summary>
            public bool ownHead;
            /// <summary>Its hair and beard are modelled on; otherwise it is bald and shaven, and wears the game's.</summary>
            public bool ownHair;
            /// <summary>The triangles of what it wears: in its own colours whatever the skin's tone.</summary>
            public int[] wear;
            /// <summary>The hands closed round a grip: which points move, where to; and where the grip is in the hand, from
            /// the wrist: along the fingers, out of the palm.</summary>
            public int[] gripLeft, gripRight;
            public float[] gripAtLeft, gripAtRight, gripOut;
        }

        static int bodyStart;   // (where the last body built starts in its mesh)
        /// <summary>Where a grip lies in the player's model's right hand, from the wrist, the arm straight out (the left's mirrored).</summary>
        public static Vector3 GripOut(BodyMetrics M) => OwnHead && data.gripOut != null && data.gripOut.Length == 2 ? new Vector3(data.gripOut[0], -data.gripOut[1], 0f) * (M.H / data.height) : Vector3.zero;

        /// <summary>Adds the closed hands to the mesh just built, as two shapes to blend to: the left, the right.</summary>
        public static bool AddGrips(Mesh mesh, BodyMetrics M)
        {
            if (!OwnHead || data.gripLeft == null || data.gripLeft.Length == 0 || last == null) return false;
            float s = M.H / data.height; int n = mesh.vertexCount; var was = mesh.normals;
            foreach (bool left in new[] { true, false })
            {
                var ids = left ? data.gripLeft : data.gripRight; var at = left ? data.gripAtLeft : data.gripAtRight;
                var dv = new Vector3[n]; var dn = new Vector3[n]; var to = new Dictionary<int, Vector3>();
                for (int i = 0; i < ids.Length; i++) { to[ids[i]] = V3(at, i) * s; dv[bodyStart + ids[i]] = to[ids[i]] - last.Pos[ids[i]]; }
                // its normals, closed (joined over the texture's seams, as the open hand's are)
                var sum = new Dictionary<Vector3Int, Vector3>();
                Vector3Int Key(int i) => Vector3Int.RoundToInt(last.Pos[i] * 2000f);
                Vector3 P(int i) => to.TryGetValue(i, out var q) ? q : last.Pos[i];
                for (int t = 0; t < last.Tris.Length; t += 3)
                {
                    int a = last.Tris[t], b = last.Tris[t + 1], c = last.Tris[t + 2];
                    if (!to.ContainsKey(a) && !to.ContainsKey(b) && !to.ContainsKey(c)) continue;
                    Vector3 fn = Vector3.Cross(P(b) - P(a), P(c) - P(a));
                    foreach (int k in new[] { a, b, c }) { sum.TryGetValue(Key(k), out var v); sum[Key(k)] = v + fn; }
                }
                foreach (int i in ids) if (sum.TryGetValue(Key(i), out var v) && v.sqrMagnitude > 1e-14f) dn[bodyStart + i] = v.normalized - was[bodyStart + i];
                mesh.AddBlendShapeFrame(left ? "gripLeft" : "gripRight", 100f, dv, dn, null);
            }
            return true;
        }

        /// <summary>The tunic sewn on the player's own model (Blender~/tunic2_build.py, Resources/Body/hero_tunic): its top,
        /// skinned; its skirt, rows of points for <see cref="SkirtCloth"/>; and which of the body's triangles are under it.</summary>
        [System.Serializable]
        class Tunic
        {
            public float[] positions, uvs, shade, weights, skirt, tuck;
            public float[] legs;   // the thighs, left then right, as capsules: two ends each, x y z radius
            public int[] bones, triangles, trim, hidden, flaps;
            public int skirtCols, skirtRows, skirtPinned, bodyPoints;   // (bodyPoints: of the body it was sewn on)
            public Gear[] gear;
        }
        /// <summary>A piece it wears that lies on the body: the belt, the buckle, a sandal, its laces, the bracer.</summary>
        [System.Serializable]
        class Gear
        {
            public string name;
            public float[] positions, uvs, shade, weights;
            public int[] bones, triangles;
        }

        /// <summary>Adds one of the pieces made with the tunic, by its name.</summary>
        public static void EmitGear(SkinnedMeshBuilder b, BodyMetrics M, string name, int sub)
        {
            var g = System.Array.Find(tunic.gear ?? new Gear[0], q => q.name == name);
            if (g == null) return;
            float s = M.H / data.height; int n = g.positions.Length / 3;
            var pos = new Vector3[n]; var uv = new Vector2[n]; var bw = new BoneWeight[n];
            for (int i = 0; i < n; i++)
            {
                int k = i * 4;
                pos[i] = V3(g.positions, i) * s; uv[i] = new Vector2(g.uvs[i * 2], g.uvs[i * 2 + 1]);
                bw[i] = new BoneWeight { boneIndex0 = Down(g.bones[k]), weight0 = g.weights[k], boneIndex1 = Down(g.bones[k + 1]), weight1 = g.weights[k + 1], boneIndex2 = Down(g.bones[k + 2]), weight2 = g.weights[k + 2], boneIndex3 = Down(g.bones[k + 3]), weight3 = g.weights[k + 3] };
            }
            b.AddRaw2(pos, uv, bw, Wound(g.triangles), sub, new int[0], sub, g.shade);
        }
        static Tunic tunic;
        public static bool HasTunic => Load() != null && tunic != null && tunic.bodyPoints * 3 == model.data.positions.Length;   // (sewn on another body it would not fit)

        /// <summary>The player's model is bound as it was modelled, its arms down: the move of each arm bone from the T the
        /// skeleton rests in to there (its joints there are exported too: downJoints).</summary>
        static Matrix4x4 ArmsDown(BodyMetrics M, int slot)
        {
            float s = M.H / data.height;
            int bone = ArmBones[slot]; string side = slot < 3 ? "Left" : "Right";
            string[] chain = { "Arm", "ForeArm", "Hand", "HandMiddleEnd" };
            Vector3 At(string n) => V3(data.downJoints, System.Array.IndexOf(data.downNames, side + n)) * s;
            Vector3 a = At(chain[slot % 3]), b = At(chain[slot % 3 + 1]);
            return Matrix4x4.Translate(a) * Matrix4x4.Rotate(Quaternion.FromToRotation(J[side + chain[slot % 3 + 1]] - J[side + chain[slot % 3]], b - a)) * Matrix4x4.Translate(-M.Joints[bone]);
        }
        /// <summary>An arm bone's second slot, the one bound with the arms down (any other bone as it is).</summary>
        static int Down(int bone) { int k = System.Array.IndexOf(ArmBones, bone); return k >= 0 ? SK.Count + k : bone; }

        /// <summary>Adds the tunic's top, and returns its skirt for the cloth.</summary>
        public static SkirtCloth.Data EmitTunic(SkinnedMeshBuilder b, BodyMetrics M, int cloth, int trim, float trimV, bool top)
        {
            var t = tunic; float s = M.H / data.height;
            if (top)
            {
                int n = t.positions.Length / 3;
                var pos = new Vector3[n]; var uv = new Vector2[n]; var bw = new BoneWeight[n];
                var border = new bool[n]; foreach (int i in t.trim) border[i] = true;
                for (int i = 0; i < n; i++)
                {
                    int k = i * 4;
                    float W(int q) => q < t.weights.Length ? t.weights[q] : 0f;
                    pos[i] = V3(t.positions, i) * s;
                    uv[i] = new Vector2(t.uvs[i * 2], t.uvs[i * 2 + 1] * (border[i] ? trimV : 1f));
                    bw[i] = new BoneWeight { boneIndex0 = Down(t.bones[k]), weight0 = W(k), boneIndex1 = Down(t.bones[k + 1]), weight1 = W(k + 1), boneIndex2 = Down(t.bones[k + 2]), weight2 = W(k + 2), boneIndex3 = Down(t.bones[k + 3]), weight3 = W(k + 3) };
                }
                b.AddRaw2(pos, uv, bw, Wound(t.triangles), cloth, Wound(t.trim), trim, t.shade);
            }
            int N = t.skirtRows * t.skirtCols;
            var d = new SkirtCloth.Data { Rows = t.skirtRows, Cols = t.skirtCols, Pinned = t.skirtPinned, Mat = cloth, TrimV = trimV, Rest = new Vector3[N], Weights = new BW[N], Occlusion = new float[N] };
            if (t.legs != null && t.legs.Length > 0)
            {
                d.Legs = new Vector4[t.legs.Length / 4];
                for (int i = 0; i < d.Legs.Length; i++) d.Legs[i] = new Vector4(t.legs[i * 4], t.legs[i * 4 + 1], t.legs[i * 4 + 2], t.legs[i * 4 + 3]) * s;
            }
            float left = Mathf.Sign(M.Joints[SK.LeftLeg].x);
            for (int j = 0; j < t.skirtRows; j++)
            {
                float half = 0.001f; for (int i = 0; i < t.skirtCols; i++) half = Mathf.Max(half, Mathf.Abs(t.skirt[(j * t.skirtCols + i) * 3]));
                for (int i = 0; i < t.skirtCols; i++)
                {
                    int k = j * t.skirtCols + i; Vector3 v = V3(t.skirt, k);
                    d.Rest[k] = v * s;
                    // (as the other tunics' skirts: each side with its thigh, the middle with both)
                    d.Weights[k] = j < t.skirtPinned ? new BW(SK.Hips) : new BW(SK.RightLeg, SK.LeftLeg, Mathf.Clamp01(0.5f + v.x / half * left * 0.75f));
                    d.Occlusion[k] = Mathf.Lerp(0.75f, 1f, Mathf.SmoothStep(0f, 1f, (j - t.skirtPinned + 1) / 4f));   // (in the belt's shadow)
                }
            }
            return d;
        }

        /// <summary>Blender's front faces wind the other way round once mirrored into Unity's axes.</summary>
        static int[] Wound(int[] t)
        {
            var r = new int[t.Length];
            for (int i = 0; i < r.Length; i += 3) { r[i] = t[i]; r[i + 1] = t[i + 2]; r[i + 2] = t[i + 1]; }
            return r;
        }

        /// <summary>One body: the MPFB one (any hero) or the player's own model (Body/hero_model, the male hero).</summary>
        class Set { public Data data; public Texture2D shade; public Dictionary<string, Vector3> J, MK; }
        static Set mpfb, model, cur;
        static bool tried;
        static Data data => cur?.data;
        static Texture2D shade => (cur == model && mpfb != null ? mpfb : cur)?.shade;
        /// <summary>The player's own model's painted colours (its head), or null.</summary>
        public static Texture2D HeadShade { get { Load(); return model?.shade; } }
        static readonly Dictionary<string, Texture2D> browed = new Dictionary<string, Texture2D>();
        static List<(int at, float k)> browTexels;
        /// <summary>The player's model's painted head with its brows in the hair's colour (they are painted in, black).
        /// <paramref name="tone"/>: the skin's tone the whole is multiplied by, taken out of the brows' colour.</summary>
        public static Texture2D HeadShadeBrows(string key, Color hair, Color tone)
        {
            var src = HeadShade;
            if (src == null || !src.isReadable) return src;
            if (browed.TryGetValue(key, out var got) && got != null) return got;
            var px = src.GetPixels32(); int W = src.width, H = src.height;
            if (browTexels == null) FindBrows(px, W, H);
            Color to = new Color(Mathf.Clamp01(hair.r * 0.95f / tone.r), Mathf.Clamp01(hair.g * 0.95f / tone.g), Mathf.Clamp01(hair.b * 0.95f / tone.b));
            foreach (var (at, k) in browTexels)
            {
                Color c = px[at];
                // (the paint's share of black changed for the hair's colour, the skin between its hairs left)
                px[at] = new Color(Mathf.Clamp01(c.r + (to.r - 0.06f) * k), Mathf.Clamp01(c.g + (to.g - 0.05f) * k), Mathf.Clamp01(c.b + (to.b - 0.04f) * k), 1f);
            }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, src.mipmapCount > 1) { name = "hero_albedo_" + key, filterMode = src.filterMode, wrapMode = src.wrapMode, anisoLevel = src.anisoLevel };
            t.SetPixels32(px); t.Apply(true, false); t.Compress(true); t.Apply(false, true);
            browed[key] = t;
            return t;
        }

        /// <summary>The texels the brows are painted on: over the upper lid, dark, from the face's own triangles there.</summary>
        static void FindBrows(Color32[] px, int W, int H)
        {
            browTexels = new List<(int, float)>(); var most = new Dictionary<int, float>(); var d = model.data;
            Vector3 brow = model.MK["LeftBrow"];
            for (int i = 0; i < d.triangles.Length; i += 3)
            {
                int a = d.triangles[i], b = d.triangles[i + 1], c = d.triangles[i + 2];
                Vector3 A = V3(d.positions, a), B = V3(d.positions, b), C = V3(d.positions, c);
                if (Mathf.Max(A.z, B.z, C.z) < brow.z - 0.05f || Mathf.Max(A.y, B.y, C.y) < brow.y - 0.006f || Mathf.Min(A.y, B.y, C.y) > brow.y + 0.0125f) continue;
                Vector2 ua = new Vector2(d.uvs[a * 2] * W, d.uvs[a * 2 + 1] * H), ub = new Vector2(d.uvs[b * 2] * W, d.uvs[b * 2 + 1] * H), uc = new Vector2(d.uvs[c * 2] * W, d.uvs[c * 2 + 1] * H);
                float area = (ub.x - ua.x) * (uc.y - ua.y) - (uc.x - ua.x) * (ub.y - ua.y); if (Mathf.Abs(area) < 1e-6f) continue;
                int x0 = Mathf.Max(0, (int)Mathf.Min(ua.x, ub.x, uc.x) - 7), x1 = Mathf.Min(W - 1, (int)Mathf.Max(ua.x, ub.x, uc.x) + 7);
                int y0 = Mathf.Max(0, (int)Mathf.Min(ua.y, ub.y, uc.y) - 7), y1 = Mathf.Min(H - 1, (int)Mathf.Max(ua.y, ub.y, uc.y) + 7);
                float hA = Mathf.Abs(area) / Mathf.Max(0.01f, (uc - ub).magnitude), hB = Mathf.Abs(area) / Mathf.Max(0.01f, (uc - ua).magnitude), hC = Mathf.Abs(area) / Mathf.Max(0.01f, (ub - ua).magnitude);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float qx = x + 0.5f, qy = y + 0.5f;
                        float wb = ((qx - ua.x) * (uc.y - ua.y) - (uc.x - ua.x) * (qy - ua.y)) / area, wc = ((ub.x - ua.x) * (qy - ua.y) - (qx - ua.x) * (ub.y - ua.y)) / area, wa = 1f - wb - wc;
                        // (some texels past its edges too, as at the edge: what is painted round the piece shows along its
                        // seam, and from afar all over a small one)
                        if (wa * hA < -7f || wb * hB < -7f || wc * hC < -7f) continue;
                        wa = Mathf.Max(0f, wa); wb = Mathf.Max(0f, wb); wc = Mathf.Max(0f, wc); float all = wa + wb + wc; wa /= all; wb /= all; wc /= all;
                        Vector3 p = A * wa + B * wb + C * wc;
                        float u = Mathf.Abs(p.x);
                        // (its lower edge: level, down a little at the outer end, over the lid)
                        float low = brow.y - 0.0020f - 0.0035f * Mathf.Clamp01((u - 0.029f) / 0.009f), high = brow.y + 0.0105f;
                        if (u < 0.0075f || u > 0.0440f || p.y < low || p.y > high || p.z < brow.z - 0.05f) continue;
                        int at = y * W + x;
                        Color32 q = px[at]; float lum = (q.r * 0.3f + q.g * 0.59f + q.b * 0.11f) / 255f;
                        float k = Mathf.Clamp01((0.52f - lum) / 0.34f) * Mathf.Clamp01((p.y - low) / 0.0012f);
                        if (k > 0.01f && (!most.TryGetValue(at, out float was) || k > was)) most[at] = k;
                    }
            }
            foreach (var kv in most) browTexels.Add((kv.Key, kv.Value));
        }

        static Dictionary<string, Vector3> J => cur.J;
        static Dictionary<string, Vector3> MK => cur.MK;

        static Set Read(string json, string tex)
        {
            var ta = Resources.Load<TextAsset>(json);
            if (ta == null) return null;
            var s = new Set { data = JsonUtility.FromJson<Data>(ta.text), shade = Resources.Load<Texture2D>(tex) };
            s.J = new Dictionary<string, Vector3>();
            for (int i = 0; i < s.data.jointNames.Length; i++)
                s.J[s.data.jointNames[i]] = new Vector3(s.data.joints[i * 3], s.data.joints[i * 3 + 1], s.data.joints[i * 3 + 2]);
            s.MK = new Dictionary<string, Vector3>();
            if (s.data.markNames != null)
                for (int i = 0; i < s.data.markNames.Length; i++)
                    s.MK[s.data.markNames[i]] = new Vector3(s.data.marks[i * 3], s.data.marks[i * 3 + 1], s.data.marks[i * 3 + 2]);
            return s;
        }

        static Data Load()
        {
            if (!tried)
            {
                tried = true;
                mpfb = Read("Body/body_low", "Body/body_skin_shade");
                model = Read("Body/hero_model", "Body/hero_albedo");
                cur = mpfb ?? model;
                var tn = Resources.Load<TextAsset>("Body/hero_tunic");
                if (tn != null && model != null) tunic = JsonUtility.FromJson<Tunic>(tn.text);
            }
            return data;
        }

        public static bool Available => Load() != null;

        /// <summary>Picks the body for this hero (the player's own model for a man, the MPFB one otherwise). Before Emit.</summary>
        public static void Select(CharacterAppearance a)
        {
            Load();
            cur = model != null && (a.Femininity < 0.5f || mpfb == null) ? model : mpfb;
        }
        /// <summary>The body picked has its own hair, beard, eyes and sandals (nothing is built over them).</summary>
        public static bool OwnHead => Load() != null && cur.data.ownHead;
        public static bool OwnHair => OwnHead && cur.data.ownHair;

        /// <summary>The head editor's slider behind each of the exported morphs (0..1, 0.5 the head as modelled).</summary>
        static float MorphValue(CharacterAppearance a, string name)
        {
            switch (name)
            {
                case "FaceWidth": return a.FaceWidth;
                case "FaceShape": return a.FaceShape;
                case "Cheeks": return a.Cheeks;
                case "Cheekbones": return a.Cheekbones;
                case "Jaw": return a.Jaw;
                case "Chin": return a.Chin;
                case "Nose": return a.Nose;
                case "NoseWidth": return a.NoseWidth;
                case "Lips": return a.Lips;
                case "Ears": return a.Ears;
                default: return 0.5f;
            }
        }
        /// <summary>What the skin tone is multiplied by for the painted texture: the head's skin colour over the painted
        /// texture's lit colour (near white, the head's texture is tan), so head and body match on every skin tone.</summary>
        public static Color ShadeTint => new Color(Gladiator.PS2Style.PS2Textures.SkinBase.r / 1.00f, Gladiator.PS2Style.PS2Textures.SkinBase.g / 0.98f, Gladiator.PS2Style.PS2Textures.SkinBase.b / 0.95f, 1f);
        public static Texture2D Shade { get { Load(); return shade; } }

        /// <summary>A limb segment: the body's bone (from, dir, length) onto the character's (bind position and direction).</summary>
        struct Seg
        {
            public Vector3 Pb, Db, Pg, Dg; public float Along, Across; public Quaternion R;
            public Vector3 Map(Vector3 v)
            {
                Vector3 d = v - Pb;
                float a = Vector3.Dot(d, Db);
                Vector3 across = d - Db * a;
                return Pg + R * (Db * (a * Along) + across * Across);
            }
        }

        /// <summary>Adds the fitted body to <paramref name="b"/> and returns the A-pose binds of <see cref="ArmBones"/>
        /// (in the Humanoid's space, like the other bindposes). <paramref name="underClothes"/> may pull a point (and the
        /// joint it mostly follows) in where clothes cover it.</summary>
        /// <summary>The player's own model is picked: the whole body is it, at its own proportions (<see cref="FitSkeleton"/>),
        /// its hair, beard, loincloth, belt, bracer and sandals on it.</summary>
        public static bool IsWhole(CharacterAppearance a) { Select(a); return OwnHead; }

        /// <summary>The skeleton onto the player's model, instead of the model onto the skeleton: its own joints, scaled evenly.</summary>
        public static void FitSkeleton(BodyMetrics M) => M.FitTo(J, data.height, data.headChinY);

        /// <summary>Adds the body to <paramref name="b"/>. The player's own model goes in as it is, only scaled evenly (its
        /// skeleton is its own), its arms bound down as it was exported, in <paramref name="headSub"/>; the MPFB one is fitted (EmitSet).</summary>
        public static Matrix4x4[] Emit(SkinnedMeshBuilder b, BodyMetrics M, CharacterAppearance a, int sub, System.Func<Vector3, int, Vector3> underClothes = null, int headSub = -1, int wearSub = -1, bool underTunic = false, bool tunicTop = true)
        {
            Select(a);
            if (!OwnHead) return EmitSet(cur, b, M, a, sub, underClothes);
            var d = data;
            float s = M.H / d.height;
            int n = d.positions.Length / 3;
            var pos = new Vector3[n]; var rest = new Vector3[n]; var uv = new Vector2[n]; var bw = new BoneWeight[n];
            var down = new Matrix4x4[ArmBones.Length]; var up = new Matrix4x4[ArmBones.Length]; var armBind = new Matrix4x4[ArmBones.Length];
            for (int i = 0; i < down.Length; i++) { down[i] = ArmsDown(M, i); up[i] = down[i].inverse; armBind[i] = Matrix4x4.Translate(-M.Joints[ArmBones[i]]) * up[i]; }
            for (int i = 0; i < n; i++)
            {
                int k = i * 4, main = k;
                for (int q = k + 1; q < k + 4; q++) if (d.weights[q] > d.weights[main]) main = q;
                pos[i] = V3(d.positions, i) * s;
                int slot = System.Array.IndexOf(ArmBones, d.bones[main]);
                rest[i] = slot >= 0 ? up[slot].MultiplyPoint3x4(pos[i]) : pos[i];   // (an arm's point where it is with the arm out, as the clothes are built)
                if (underClothes != null) { rest[i] = underClothes(rest[i], d.bones[main]); pos[i] = slot >= 0 ? down[slot].MultiplyPoint3x4(rest[i]) : rest[i]; }
                uv[i] = new Vector2(d.uvs[i * 2], d.uvs[i * 2 + 1]);
                bw[i] = new BoneWeight { boneIndex0 = Down(d.bones[k]), weight0 = d.weights[k], boneIndex1 = Down(d.bones[k + 1]), weight1 = d.weights[k + 1], boneIndex2 = Down(d.bones[k + 2]), weight2 = d.weights[k + 2], boneIndex3 = Down(d.bones[k + 3]), weight3 = d.weights[k + 3] };
            }
            var tris = Wound(d.triangles);
            var worn = new HashSet<int>(d.wear ?? new int[0]);
            var wear = new List<int>(); var bare = new List<int>(tris.Length);
            if (underTunic)
            {
                for (int i = 0; i < pos.Length && i < tunic.tuck.Length; i++) { pos[i].x *= tunic.tuck[i]; pos[i].z *= tunic.tuck[i]; }
                // what the tunic covers is not drawn: nothing of the chest can come through it, nor the loincloth's flaps through the skirt
                var off = new HashSet<int>(tunic.flaps); if (tunicTop) off.UnionWith(tunic.hidden);
                var l = new List<int>(tris.Length);
                for (int i = 0; i < tris.Length; i += 3) if (!off.Contains(i / 3)) { l.Add(tris[i]); l.Add(tris[i + 1]); l.Add(tris[i + 2]); }
                tris = l.ToArray();
            }
            for (int i = 0; i < tris.Length; i += 3) { var to = worn.Contains(i / 3) ? wear : bare; to.Add(tris[i]); to.Add(tris[i + 1]); to.Add(tris[i + 2]); }
            bodyStart = b.VertexCount;
            // (the brows' ridge is full of tiny folds, dark specks in a light brow: those look out as the brow does)
            var face = new Vector3[pos.Length]; float hs = s; Vector3 bl = cur.MK["LeftBrow"] * s, br = cur.MK["RightBrow"] * s;
            for (int i = 0; i < pos.Length; i++)
            {
                Vector3 q = pos[i], m = q.x < 0f ? bl : br;
                if (q.z > m.z - 0.04f * hs && q.y > m.y - 0.002f * hs && q.y < m.y + 0.009f * hs && Mathf.Abs(q.x) > 0.007f * hs && Mathf.Abs(q.x) < 0.043f * hs)
                    face[i] = new Vector3(Mathf.Sign(q.x) * Mathf.Clamp01((m.z - q.z) / (0.03f * hs)), 0.1f, 0.8f).normalized;
            }
            b.AddRaw2(pos, uv, bw, bare.ToArray(), headSub, wear.ToArray(), wearSub, null, face);
            last = new Fit { Pos = pos, Rest = rest, W = bw, Tris = tris, ArmRootX = Mathf.Abs(M.Joints[SK.LeftArm].x) };
            Head = new HeadFit { chinB = d.headChinY, topB = d.headTopY, axisB = d.headAxisZ, jzB = J["Head"].z, rows = d.headRows, cols = d.headCols, env = d.headEnv,
                                 sx = s, sy = s, sz = s, chinG = M.ChinY, zG = M.Joints[SK.Head].z, marks = new Dictionary<string, Vector3>(MK) };
            return armBind;
        }

        static Matrix4x4[] EmitSet(Set set, SkinnedMeshBuilder b, BodyMetrics M, CharacterAppearance a, int sub, System.Func<Vector3, int, Vector3> underClothes)
        {
            cur = set;
            var d = set.data;
            Vector3[] G = M.Joints;
            float s = M.H / d.height;
            float wf = 0.9f + 0.2f * a.Muscle + 0.25f * (a.Fat - 0.25f);

            // ---- the torso: heights through the hips, the arm roots and the neck; widths from the hips to the shoulders
            float[] yb = { J["Hips"].y, J["LeftArm"].y, J["Neck1"].y };
            float[] yg = { G[SK.Hips].y, G[SK.LeftArm].y, G[SK.Neck1].y };
            float kHip = G[SK.LeftLeg].x / J["LeftLeg"].x, kSh = G[SK.LeftArm].x / J["LeftArm"].x;
            Vector3 Torso(Vector3 v)
            {
                float y;
                if (v.y < yb[1]) y = yg[0] + (v.y - yb[0]) * (yg[1] - yg[0]) / (yb[1] - yb[0]);
                else y = yg[1] + (v.y - yb[1]) * (yg[2] - yg[1]) / (yb[2] - yb[1]);
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(yb[0], yb[1], v.y));
                float kx = Mathf.Lerp(kHip, kSh, t) * Mathf.Lerp(wf, 1f, t * 0.5f);
                return new Vector3(v.x * kx, y, G[SK.Hips].z + (v.z - J["Hips"].z) * s * wf);
            }
            // ---- the head: onto the game's head, its height from the chin up, its width and depth
            var hf = new HeadFit { chinB = d.headChinY, topB = d.headTopY, axisB = d.headAxisZ, jzB = J["Head"].z, rows = d.headRows, cols = d.headCols, env = d.headEnv };
            {
                // (the same scale every way, from its height: scaled to the old head's width as well it came out thin)
                hf.sy = M.HeadH / (hf.topB - hf.chinB); hf.sx = hf.sz = hf.sy;
                hf.chinG = M.ChinY; hf.zG = G[SK.Head].z; hf.jaw = 0f;   // (the jaw slider is one of the head's morphs)
            }
            Head = hf;
            // ---- the neck: from its base up into the head (the head joint where the head puts it), its thickness from the slider
            float yTop = hf.Map(J["Head"]).y;
            float kNy = (yTop - G[SK.Neck1].y) / (J["Head"].y - J["Neck1"].y);
            // thickness: at its base with the shoulders (the trapezius), up top exactly the game's neck, the one its
            // head sits on, so no part of this neck shows under the jaw
            // (about as thick as the body's own neck at the slider's middle, thinner or thicker from there)
            float kTop = s * M.NeckR / (M.S * 0.068f) * 1.12f;   // (a strong neck: a little over the body's own)
            Vector3 Neck(Vector3 v)
            {
                Vector3 q = v - J["Neck1"];
                // (from the shoulders' to the game's neck's thickness, then at the top the head's own, which it runs into)
                float g = Mathf.Clamp01(q.y / (J["Head"].y - J["Neck1"].y));
                float k = g < 0.6f ? Mathf.Lerp(s * wf, kTop, Mathf.SmoothStep(0f, 1f, g / 0.6f)) : Mathf.Lerp(kTop, hf.sx, Mathf.SmoothStep(0f, 1f, (g - 0.6f) / 0.4f));
                float kz = g < 0.6f ? k : Mathf.Lerp(kTop, hf.sz, Mathf.SmoothStep(0f, 1f, (g - 0.6f) / 0.4f));
                // the body's neck leans forward as it rises, the game's head sits straight over its neck: follow the game's axis
                float f = Mathf.Clamp01(q.y / (J["Head"].y - J["Neck1"].y));
                float z = (q.z - (J["Head"].z - J["Neck1"].z) * f) * kz + (G[SK.Head].z - G[SK.Neck1].z) * f;
                return G[SK.Neck1] + new Vector3(q.x * k, q.y * kNy, z);
            }

            // ---- the limbs, each onto its bone; the arms keep the body's A-pose (their bind), the legs go onto the rest
            var seg = new Seg[SK.Count];
            var has = new bool[SK.Count];
            var bind = new Matrix4x4[ArmBones.Length];
            float limbW = s * wf;
            void Make(int i, string from, string to, Vector3 pg, Vector3 dg, float lenG, float across)
            {
                Vector3 pb = J[from], v = J[to] - pb;
                seg[i] = new Seg { Pb = pb, Db = v.normalized, Pg = pg, Dg = dg, Along = lenG / v.magnitude, Across = across, R = Quaternion.FromToRotation(v.normalized, dg) };
                has[i] = true;
            }
            for (int side = -1; side <= 1; side += 2)
            {
                string S = side < 0 ? "Left" : "Right";
                int sh = side < 0 ? SK.LeftShoulder : SK.RightShoulder, arm = sh + 1, fore = sh + 2, hand = sh + 3, mid = sh + 5;
                Vector3 p = G[arm];
                string[] names = { S + "Arm", S + "ForeArm", S + "Hand", S + "HandMiddleEnd" };
                int[] joints = { arm, fore, hand, mid };
                for (int k = 0; k < 3; k++)
                {
                    Vector3 db = (J[names[k + 1]] - J[names[k]]).normalized;
                    float lenG = Vector3.Distance(G[joints[k + 1]], G[joints[k]]);
                    Make(joints[k], names[k], names[k + 1], p, db, lenG, limbW);
                    Quaternion r = Quaternion.FromToRotation(new Vector3(side, 0, 0), db);
                    bind[System.Array.IndexOf(ArmBones, joints[k])] = Matrix4x4.TRS(p, r, Vector3.one).inverse;
                    p += db * lenG;
                }
                int leg = side < 0 ? SK.LeftLeg : SK.RightLeg, shin = leg + 1, foot = leg + 2, toe = leg + 3;
                Vector3 Dir(int x, int y) => (G[y] - G[x]).normalized;
                Make(leg, S + "Leg", S + "Shin", G[leg], Dir(leg, shin), Vector3.Distance(G[leg], G[shin]), limbW);
                Make(shin, S + "Shin", S + "Foot", G[shin], Dir(shin, foot), Vector3.Distance(G[shin], G[foot]), limbW);
                Make(foot, S + "Foot", S + "ToeBase", G[foot], Dir(foot, toe), Vector3.Distance(G[foot], G[toe]), s);
                Make(toe, S + "ToeBase", S + "ToeEnd", G[toe], Dir(foot, toe), Vector3.Distance(J[S + "ToeBase"], J[S + "ToeEnd"]) * s, s);
            }

            Vector3 MapBy(int bone, Vector3 v)
            {
                if (has[bone]) return seg[bone].Map(v);
                if (bone == SK.Head || bone == SK.Jaw) return hf.Map(v);
                if (bone == SK.Neck1 || bone == SK.Neck2) return Neck(v);
                return Torso(v);
            }

            var rests = new Vector3[d.positions.Length / 3];
            var unbind = new Matrix4x4[bind.Length];
            for (int i = 0; i < bind.Length; i++) unbind[i] = bind[i].inverse;
            int n = d.positions.Length / 3;
            var pos = new Vector3[n];
            var uv = new Vector2[n];
            var bw = new BoneWeight[n];
            // the head editor: each slider between its morph's two ends, the middle as modelled; the landmarks with them
            var nose = new Vector3[n];
            var marks = new Dictionary<string, Vector3>(MK);
            if (d.morphNames != null)
                for (int m = 0; m < d.morphNames.Length; m++)
                {
                    float sv = MorphValue(a, d.morphNames[m]);
                    float lo = Mathf.Clamp01((0.5f - sv) * 2f), hi = Mathf.Clamp01((sv - 0.5f) * 2f);
                    if (lo <= 0f && hi <= 0f) continue;
                    for (int k = d.morphStart[m]; k < d.morphStart[m + 1]; k++)
                        nose[d.morphIdx[k]] += V3(d.morphLo, k) * lo + V3(d.morphHi, k) * hi;
                    for (int k = 0; k < d.markNames.Length; k++)
                    {
                        int q = m * d.markNames.Length + k;
                        marks[d.markNames[k]] += V3(d.markLo, q) * lo + V3(d.markHi, q) * hi;
                    }
                }
            hf.marks = marks;
            hf.FitOutline(d, nose);
            for (int i = 0; i < n; i++)
            {
                Vector3 v = new Vector3(d.positions[i * 3], d.positions[i * 3 + 1], d.positions[i * 3 + 2]) + nose[i];
                Vector3 acc = Vector3.zero;
                int[] bi = new int[4]; float[] wi = new float[4];
                float tot = 0f, best = 0f; int main = SK.Hips;
                for (int k = 0; k < 4; k++)
                {
                    bi[k] = d.bones[i * 4 + k]; wi[k] = d.weights[i * 4 + k];
                    if (wi[k] <= 0f) continue;
                    acc += MapBy(bi[k], v) * wi[k]; tot += wi[k];
                    if (wi[k] > best) { best = wi[k]; main = bi[k]; }
                    int slot = System.Array.IndexOf(ArmBones, bi[k]);
                    if (slot >= 0) bi[k] = SK.Count + slot;   // the A-pose bind of that arm bone
                }
                pos[i] = tot > 0f ? acc / tot : Torso(v);
                if (underClothes != null)
                {
                    // an arm point is checked where it would be with the arm out (the rest the clothes are built in)
                    int slot = System.Array.IndexOf(ArmBones, main);
                    if (slot >= 0)
                    {
                        Vector3 rest = G[main] + bind[slot].MultiplyPoint3x4(pos[i]);
                        pos[i] = unbind[slot].MultiplyPoint3x4(underClothes(rest, main) - G[main]);
                    }
                    else pos[i] = underClothes(pos[i], main);
                }
                {
                    int slot = System.Array.IndexOf(ArmBones, main);
                    rests[i] = slot >= 0 ? G[main] + bind[slot].MultiplyPoint3x4(pos[i]) : pos[i];
                }
                uv[i] = new Vector2(d.uvs[i * 2], d.uvs[i * 2 + 1]);
                bw[i] = new BoneWeight { boneIndex0 = bi[0], weight0 = wi[0], boneIndex1 = bi[1], weight1 = wi[1], boneIndex2 = bi[2], weight2 = wi[2], boneIndex3 = bi[3], weight3 = wi[3] };
            }
            // Blender's front faces wind the other way round once mirrored into Unity's axes
            var tris = new int[d.triangles.Length];
            for (int i = 0; i < tris.Length; i += 3) { tris[i] = d.triangles[i]; tris[i + 1] = d.triangles[i + 2]; tris[i + 2] = d.triangles[i + 1]; }
            b.AddRaw(pos, uv, bw, tris, sub);
            last = new Fit { Pos = pos, Rest = rests, W = bw, Tris = tris, ArmRootX = Mathf.Abs(G[SK.LeftArm].x) };
            return bind;
        }
        // ---------------------------------------------------------------- the head
        /// <summary>
        /// The authored head fitted onto a character: the body's head scaled to the game's head (its height from the
        /// chin up, its width and depth), the jaw slider widening it low down. <see cref="Point"/> is the head's own
        /// shape smoothed (no nose, ears or lips), the way the old head's surface was given by height and angle: hair,
        /// beard and helmets are made over it, so they sit on this head.
        /// </summary>
        static Vector3 V3(float[] f, int k) => new Vector3(f[k * 3], f[k * 3 + 1], f[k * 3 + 2]);

        public class HeadFit
        {
            internal float sx, sy, sz, chinB, topB, axisB, jzB, chinG, zG, jaw;
            internal int rows, cols; internal float[] env;
            /// <summary>The outline's crown (the head editor can raise it over the modelled one).</summary>
            internal float topE;
            internal Dictionary<string, Vector3> marks;
            /// <summary>The outline follows the head editor: the modelled one moved out or in, cell by cell, by how far the
            /// sliders moved the skull's vertices in it (a wider, squarer or fuller head keeps its hair and beard on it).</summary>
            internal void FitOutline(Data d, Vector3[] delta)
            {
                env = (float[])env.Clone();
                if (d.skullIdx == null) return;
                var sum = new float[rows * cols]; var cnt = new int[rows * cols]; var most = new float[rows * cols];
                float top = topB;
                float dt = 1f / (rows - 1), da = 360f / cols;
                foreach (int i in d.skullIdx)
                {
                    if (delta[i].sqrMagnitude < 1e-12f) continue;
                    Vector3 v = V3(d.positions, i), w = v + delta[i];
                    float r0 = Mathf.Sqrt(v.x * v.x + (v.z - axisB) * (v.z - axisB)), r1 = Mathf.Sqrt(w.x * w.x + (w.z - axisB) * (w.z - axisB));
                    top = Mathf.Max(top, w.y);   // (a taller crown: the hair goes up with it)
                    if (r0 < 0.045f) continue;
                    float t = (v.y - chinB) / (topB - chinB), ang = Mathf.Repeat(Mathf.Atan2(v.z - axisB, v.x) * Mathf.Rad2Deg, 360f);
                    for (int ri = 0; ri < rows; ri++)
                    {
                        if (Mathf.Abs(t - ri * dt) > dt * 1.5f) continue;
                        for (int ci = 0; ci < cols; ci++)
                        {
                            if (Mathf.Abs(Mathf.DeltaAngle(ang, ci * da)) > da * 1.5f) continue;
                            sum[ri * cols + ci] += r1 - r0; cnt[ri * cols + ci]++; most[ri * cols + ci] = Mathf.Max(most[ri * cols + ci], r1 - r0);
                        }
                    }
                }
                for (int k = 0; k < env.Length; k++)
                    // (out by the most any of its vertices went out, so none comes through the hair or beard; in by the average)
                    if (cnt[k] > 0 && env[k] > 0f) env[k] = Mathf.Max(0.01f, env[k] + (most[k] > 0f ? most[k] : sum[k] / cnt[k]));
                topE = top;
            }
            public float H => (topB - chinB) * sy;
            public float AxisZ => zG + (axisB - jzB) * sz;
            public Vector3 Center => new Vector3(0f, chinG + 0.45f * H, AxisZ);
            public Vector3 Map(Vector3 v)
            {
                float t = (v.y - chinB) / (topB - chinB);
                float j = t < 0.35f ? jaw * (1f - Mathf.Clamp01(t) / 0.35f) : 0f;
                float fx = 1f + j / 0.75f, fz = v.z > axisB ? 1f + j * 0.5f / 0.85f : 1f;
                return new Vector3(v.x * sx * fx, chinG + (v.y - chinB) * sy, zG + ((axisB - jzB) + (v.z - axisB) * fz) * sz);
            }
            float Env(float t, float aDeg)
            {
                float fi = Mathf.Clamp01(t) * (rows - 1), fj = Mathf.Repeat(aDeg, 360f) / 360f * cols;
                int i0 = Mathf.Min((int)fi, rows - 2), j0 = (int)fj % cols, j1 = (j0 + 1) % cols;
                float ti = fi - i0, tj = fj - Mathf.Floor(fj);
                float E(int i, int j) => env[i * cols + j];
                float R(int i) => Mathf.Lerp(E(i, j0), E(i, j1), tj);
                // (over the last row to the crown, a dome: a straight line cut into the skull under the hair)
                if (i0 == rows - 2) return R(i0) * Mathf.Sqrt(Mathf.Max(0f, 1f - ti * ti));
                return Mathf.Lerp(R(i0), R(i0 + 1), ti);
            }
            /// <summary>Like the old head's surface: t from the chin (0) to the crown (1), below 0 under the chin
            /// (narrowing), the angle 0 at its right and 90 in front, inflate out from its middle.</summary>
            public Vector3 Point(float t, float aDeg, float inflate = 1f)
            {
                float tc = Mathf.Clamp01(t), a = aDeg * Mathf.Deg2Rad, r = Env(tc, aDeg);
                Vector3 p = Map(new Vector3(Mathf.Cos(a) * r, chinB + tc * ((topE > 0f ? topE : topB) - chinB), axisB + Mathf.Sin(a) * r));
                float shrink = t < 0f ? Mathf.Clamp01(1f + t * 1.2f) : 1f;
                Vector3 c = Center;
                float y = c.y + (p.y - c.y) * inflate + (t - tc) * H * inflate;
                return new Vector3(p.x * inflate * shrink, y, c.z + (p.z - c.z) * inflate * shrink);
            }
        }
        /// <summary>The head of the last body emitted (null before one is).</summary>
        public static HeadFit Head { get; private set; }

        /// <summary>A landmark of the face (LeftEye, RightEye, LeftBrow, RightBrow, Mouth) on the last body emitted.</summary>
        public static Vector3 Mark(string name) => Head.Map(Head.marks != null ? Head.marks[name] : MK[name]);

        /// <summary>The eyes: a low ball each in its socket, white with the front dark.</summary>
        public static void EmitEyes(SkinnedMeshBuilder b, int white, int dark, int iris)
        {
            var d = Load();
            if (d == null || Head == null || d.eyePositions == null) return;
            int n = d.eyePositions.Length / 3;
            var pos = new Vector3[n]; var uv = new Vector2[n]; var bw = new BoneWeight[n];
            for (int i = 0; i < n; i++)
            {
                // (each ball moved as its eye's landmark is by the head editor)
                string eye = i < n / 2 ? "LeftEye" : "RightEye";
                Vector3 shift = Head.marks != null ? Head.marks[eye] - MK[eye] : Vector3.zero;
                pos[i] = Head.Map(new Vector3(d.eyePositions[i * 3], d.eyePositions[i * 3 + 1], d.eyePositions[i * 3 + 2]) + shift);
                bw[i] = new BoneWeight { boneIndex0 = SK.Head, weight0 = 1f };
            }
            for (int sub = 0; sub < 3; sub++)   // (0 the white, 1 the pupil, 2 the iris)
            {
                var tris = new List<int>();
                for (int k = 0; k < d.eyeSubs.Length; k++)
                    if (d.eyeSubs[k] == sub) { tris.Add(d.eyeTriangles[k * 3]); tris.Add(d.eyeTriangles[k * 3 + 2]); tris.Add(d.eyeTriangles[k * 3 + 1]); }
                b.AddRaw(pos, uv, bw, tris.ToArray(), sub == 0 ? white : sub == 1 ? dark : iris);
            }
        }
        // ---------------------------------------------------------------- clothes made from the body
        class Fit { public Vector3[] Pos, Rest; public BoneWeight[] W; public int[] Tris; public float ArmRootX; }
        static Fit last;

        struct SV { public Vector3 P, R, N; public BoneWeight W; }

        static BoneWeight Blend(BoneWeight a, BoneWeight b, float t)
        {
            var acc = new Dictionary<int, float>();
            void Put(int i, float w) { if (w <= 0f) return; acc.TryGetValue(i, out float o); acc[i] = o + w; }
            Put(a.boneIndex0, a.weight0 * (1 - t)); Put(a.boneIndex1, a.weight1 * (1 - t)); Put(a.boneIndex2, a.weight2 * (1 - t)); Put(a.boneIndex3, a.weight3 * (1 - t));
            Put(b.boneIndex0, b.weight0 * t); Put(b.boneIndex1, b.weight1 * t); Put(b.boneIndex2, b.weight2 * t); Put(b.boneIndex3, b.weight3 * t);
            var l = new List<KeyValuePair<int, float>>(acc);
            l.Sort((x, y) => y.Value.CompareTo(x.Value));
            var bi = new int[4]; var bw = new float[4]; float tot = 0f;
            for (int k = 0; k < 4 && k < l.Count; k++) { bi[k] = l[k].Key; bw[k] = l[k].Value; tot += bw[k]; }
            if (tot <= 0f) { bw[0] = 1f; tot = 1f; }
            return new BoneWeight { boneIndex0 = bi[0], weight0 = bw[0] / tot, boneIndex1 = bi[1], weight1 = bw[1] / tot, boneIndex2 = bi[2], weight2 = bw[2] / tot, boneIndex3 = bi[3], weight3 = bw[3] / tot };
        }

        static SV Lerp(SV a, SV b, float t) => new SV { P = Vector3.Lerp(a.P, b.P, t), R = Vector3.Lerp(a.R, b.R, t), N = Vector3.Lerp(a.N, b.N, t).normalized, W = Blend(a.W, b.W, t) };

        /// <summary>Keeps the part of a polygon where f(rest position) is on the kept side of level.</summary>
        static List<SV> Clip(List<SV> poly, System.Func<Vector3, float> f, float level, bool keepBelow)
        {
            var o = new List<SV>();
            int n = poly.Count;
            for (int i = 0; i < n; i++)
            {
                SV a = poly[i], b = poly[(i + 1) % n];
                float fa = f(a.R) - level, fb = f(b.R) - level;
                if (!keepBelow) { fa = -fa; fb = -fb; }
                bool ina = fa <= 0f, inb = fb <= 0f;
                if (ina) o.Add(a);
                if (ina != inb) o.Add(Lerp(a, b, fa / (fa - fb)));
            }
            return o;
        }

        /// <summary>
        /// A garment cut from the body itself: the body's surface where <paramref name="cut"/> (on the rest pose, the
        /// arms out) is not above 0, moved out along its normal by <paramref name="off"/> and moving with exactly the
        /// body's weights, so the skin never comes through it. Where <paramref name="border"/> is within
        /// <paramref name="borderW"/> of 0 it is the border band (<paramref name="borderSub"/>), its Greek key run
        /// round by <paramref name="borderU"/> (0..1 a turn). Edges are cut along the fields, not along triangles.
        /// </summary>
        /// <summary>The trunk between two heights as an ellipse that holds all of it (bind pose): its middle, its half
        /// width, how far it reaches in front and behind. False when there is no authored body.</summary>
        public static bool Girth(float y0, float y1, out Vector3 c, out float ru, out float rf, out float rb)
        {
            c = Vector3.zero; ru = rf = rb = 0f;
            var f = last; if (f == null) return false;
            float mx = 0f, zMin = float.MaxValue, zMax = float.MinValue;
            for (int i = 0; i < f.Pos.Length; i++)
            {
                var p = f.Pos[i]; if (p.y < y0 || p.y > y1 || !IsTrunk(f.W[i])) continue;
                mx = Mathf.Max(mx, Mathf.Abs(p.x)); zMin = Mathf.Min(zMin, p.z); zMax = Mathf.Max(zMax, p.z);
            }
            if (mx <= 0f) return false;
            c = new Vector3(0f, (y0 + y1) * 0.5f, (zMin + zMax) * 0.5f);
            ru = mx; rf = zMax - c.z; rb = c.z - zMin;
            float q = 1f;   // (the trunk is squarer than an ellipse: grown till no point sticks out)
            for (int i = 0; i < f.Pos.Length; i++)
            {
                var p = f.Pos[i]; if (p.y < y0 || p.y > y1 || !IsTrunk(f.W[i])) continue;
                float dz = p.z - c.z, ex = p.x / ru, ez = dz / (dz >= 0f ? rf : rb);
                q = Mathf.Max(q, Mathf.Sqrt(ex * ex + ez * ez));
            }
            ru *= q; rf *= q; rb *= q;
            return true;
        }

        static bool IsTrunk(BoneWeight w)
        {
            int b = w.boneIndex0; float m = w.weight0;
            if (w.weight1 > m) { b = w.boneIndex1; m = w.weight1; }
            if (w.weight2 > m) { b = w.boneIndex2; m = w.weight2; }
            if (w.weight3 > m) { b = w.boneIndex3; }
            return b == SK.Hips || b == SK.Spine1 || b == SK.Spine2 || b == SK.Chest;
        }

        public static void Shell(SkinnedMeshBuilder b, int sub, int borderSub, float off, System.Func<Vector3, float> cut,
                                 System.Func<Vector3, float> border, float borderW, System.Func<Vector3, float> borderU, float borderV, float uvScale, int drape = 0, bool bindPose = false, System.Func<Vector3, float> offAt = null, float looseBelt = 0f, float looseChest = 0f, float blouse = 0f)
        {
            var f = last;
            if (f == null) return;
            int n = f.Pos.Length;
            // normals welded by position (the body splits its vertices along its UV seams)
            var acc = new Dictionary<Vector3Int, Vector3>();
            var key = new Vector3Int[n];
            for (int i = 0; i < n; i++) key[i] = Vector3Int.RoundToInt(f.Pos[i] * 2000f);
            for (int i = 0; i < f.Tris.Length; i += 3)
            {
                int a = f.Tris[i], c1 = f.Tris[i + 1], c2 = f.Tris[i + 2];
                Vector3 fn = Vector3.Cross(f.Pos[c1] - f.Pos[a], f.Pos[c2] - f.Pos[a]);
                foreach (int k in new[] { a, c1, c2 }) { acc.TryGetValue(key[k], out var s); acc[key[k]] = s + fn; }
            }
            var sv = new SV[n];
            for (int i = 0; i < n; i++)
            {
                if (!acc.TryGetValue(key[i], out Vector3 nn)) continue;   // (a point of the body under the tunic, in no triangle drawn)
                nn = nn.normalized;
                // (the rest position moves out too, so the fields see the cloth where it is)
                Vector3 rr = bindPose ? f.Pos[i] : f.Rest[i];
                sv[i] = new SV { P = f.Pos[i] + nn * (offAt != null ? offAt(rr) : off), R = rr, N = nn, W = f.W[i] };   // (offAt: a layer of varying thickness)   // (bindPose: the fields on the body as it stands, the head where its landmarks are)
            }
            if (drape > 0)
            {
                // cloth, not paint: smoothed over its welded neighbours a few times, never closer to the body than off, so it
                // bridges the hollows (between the pecs, the abs, the small of the back) and hangs instead of clinging
                var id = new Dictionary<Vector3Int, int>(); var wi = new int[n];
                for (int i = 0; i < n; i++) { if (!id.TryGetValue(key[i], out int k)) id[key[i]] = k = id.Count; wi[i] = k; }
                int m = id.Count;
                var nb = new List<int>[m]; for (int k = 0; k < m; k++) nb[k] = new List<int>();
                var basePos = new Vector3[m]; var nrm = new Vector3[m]; var cur = new Vector3[m];
                for (int i = 0; i < n; i++) { basePos[wi[i]] = f.Pos[i]; nrm[wi[i]] = acc[key[i]].normalized; cur[wi[i]] = sv[i].P; }
                for (int i = 0; i < f.Tris.Length; i += 3)
                    for (int e = 0; e < 3; e++)
                    {
                        int a = wi[f.Tris[i + e]], c = wi[f.Tris[i + (e + 1) % 3]];
                        if (!nb[a].Contains(c)) nb[a].Add(c);
                        if (!nb[c].Contains(a)) nb[c].Add(a);
                    }
                var nxt = new Vector3[m];
                for (int it = 0; it < drape; it++)
                {
                    for (int k = 0; k < m; k++)
                    {
                        if (nb[k].Count == 0) { nxt[k] = cur[k]; continue; }
                        Vector3 s = Vector3.zero; foreach (int c in nb[k]) s += cur[c];
                        // (only out along its own normal: it never slides over the body, only stands off the hollows)
                        float d = Mathf.Max(off, Vector3.Dot(Vector3.Lerp(cur[k], s / nb[k].Count, 0.7f) - basePos[k], nrm[k]));
                        nxt[k] = basePos[k] + nrm[k] * d;
                    }
                    var tmp = cur; cur = nxt; nxt = tmp;
                }
                for (int i = 0; i < n; i++) sv[i].P = cur[wi[i]];
            }
            if (looseChest > looseBelt)
            {
                // loose cloth on the trunk: from the chest down it hangs as straight as the chest is broad (the abs, the
                // waist under it don't show through), and just over the belt it blouses out a little before the belt
                // gathers it in. Only out, round the trunk's own middle, height by height: it never slides over the body.
                bool Trunk(BoneWeight w) => IsTrunk(w);   // (not the shoulders: the deltoids would hang a flap at the sides)
                // the chest's profile from the front and from the back, across x (a curtain hangs from each)
                const float X0 = -0.3f, dx = 0.01f; const int NX = 61;
                var front = new float[NX]; var backZ = new float[NX];
                for (int k = 0; k < NX; k++) { front[k] = float.MinValue; backZ[k] = float.MaxValue; }
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = f.Pos[i]; if (p.y < looseChest - 0.08f || p.y > looseChest || !Trunk(f.W[i])) continue;
                    int k = Mathf.Clamp(Mathf.RoundToInt((p.x - X0) / dx), 0, NX - 1);
                    front[k] = Mathf.Max(front[k], p.z); backZ[k] = Mathf.Min(backZ[k], p.z);
                }
                // (cloth spans a hollow: between the pecs, the spine's groove; the profile filled up to its two sides' highs)
                {
                    var fl = new float[NX]; var fr = new float[NX]; var bl0 = new float[NX]; var br0 = new float[NX];
                    float mf = float.MinValue, mb = float.MaxValue;
                    for (int k = 0; k < NX; k++) { if (front[k] > float.MinValue) { mf = Mathf.Max(mf, front[k]); mb = Mathf.Min(mb, backZ[k]); } fl[k] = mf; bl0[k] = mb; }
                    mf = float.MinValue; mb = float.MaxValue;
                    for (int k = NX - 1; k >= 0; k--) { if (front[k] > float.MinValue) { mf = Mathf.Max(mf, front[k]); mb = Mathf.Min(mb, backZ[k]); } fr[k] = mf; br0[k] = mb; }
                    for (int k = 0; k < NX; k++)
                        if (front[k] > float.MinValue) { front[k] = Mathf.Max(front[k], Mathf.Min(fl[k], fr[k])); backZ[k] = Mathf.Min(backZ[k], Mathf.Max(bl0[k], br0[k])); }
                }
                for (int it = 0; it < 4; it++)
                {
                    var fN = (float[])front.Clone(); var bN = (float[])backZ.Clone();
                    for (int k = 0; k < NX; k++)
                    {
                        float fs = 0f, bs = 0f; int c = 0;
                        for (int j = k - 1; j <= k + 1; j++)
                            if (j >= 0 && j < NX && front[j] > float.MinValue) { fs += front[j]; bs += backZ[j]; c++; }
                        if (c > 0) { fN[k] = fs / c; bN[k] = bs / c; }
                    }
                    front = fN; backZ = bN;
                }
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = sv[i].P; if (p.y < looseBelt || p.y > looseChest || !Trunk(f.W[i])) continue;
                    int k = Mathf.Clamp(Mathf.RoundToInt((p.x - X0) / dx), 0, NX - 1);
                    if (front[k] == float.MinValue) continue;
                    float nz = acc[key[i]].normalized.z;
                    float dir = Mathf.Clamp01((Mathf.Abs(nz) - 0.15f) / 0.45f);   // (facing front or back; the sides as they are)
                    if (dir <= 0f) continue;
                    float t = Mathf.Clamp01((p.y - looseBelt) / 0.07f), w = t * t * (3f - 2f * t);   // (gathered at the belt)
                    float bl = blouse * Mathf.Sin(Mathf.Clamp01((p.y - looseBelt) / 0.1f) * Mathf.PI);
                    if (nz > 0f)
                    {
                        float zt = front[k] + off;
                        p.z = Mathf.Max(p.z, p.z + (Mathf.Max(0f, zt - p.z) * w + bl) * dir);
                    }
                    else
                    {
                        float zt = backZ[k] - off;
                        p.z = Mathf.Min(p.z, p.z - (Mathf.Max(0f, p.z - zt) * w + bl) * dir);
                    }
                    sv[i].P = p;
                }
            }
            var cp = new List<Vector3>(); var cu = new List<Vector2>(); var cw = new List<BoneWeight>(); var ct = new List<int>();
            var cn = new List<Vector3>();
            var bp = new List<Vector3>(); var bu = new List<Vector2>(); var bw = new List<BoneWeight>(); var bt = new List<int>();
            void Emit(List<SV> poly, bool isBorder)
            {
                if (poly.Count < 3) return;
                var P = isBorder ? bp : cp; var U = isBorder ? bu : cu; var W = isBorder ? bw : cw; var T = isBorder ? bt : ct;
                int s0 = P.Count;
                var us = new float[poly.Count];
                if (isBorder)
                {
                    for (int i = 0; i < poly.Count; i++) us[i] = borderU(poly[i].R);
                    float mn = Mathf.Min(us), mx = Mathf.Max(us);
                    if (mx - mn > 0.5f) for (int i = 0; i < us.Length; i++) if (us[i] < 0.5f) us[i] += 1f;   // across the turn's seam
                }
                for (int i = 0; i < poly.Count; i++)
                {
                    var v = poly[i];
                    P.Add(v.P); W.Add(v.W); if (!isBorder) cn.Add(v.N);
                    if (isBorder) U.Add(new Vector2(us[i], Mathf.Clamp01((border(v.R) + borderW) / borderW) * borderV));
                    else
                    {
                        bool arm = Mathf.Abs(v.R.x) > f.ArmRootX;
                        U.Add(arm ? new Vector2((v.R.y + v.R.z) * uvScale, Mathf.Abs(v.R.x) * uvScale) : new Vector2((v.R.x + v.R.z) * uvScale, v.R.y * uvScale));
                    }
                }
                for (int i = 1; i + 1 < poly.Count; i++) { T.Add(s0); T.Add(s0 + i); T.Add(s0 + i + 1); }
            }
            // hair and beard on the player's model: its head has large triangles, and a line cut across them came out as a saw.
            // Near the line they are halved, longest edge first, until they are small (each edge by itself, so the two
            // triangles at it halve it alike and no crack opens)
            var pieces = new List<List<SV>>();
            if (bindPose && OwnHead)
            {
                const float near = 0.016f, small = 0.0055f;
                var todo = new Stack<(List<SV> t, int deep)>();
                for (int i = 0; i < f.Tris.Length; i += 3) todo.Push((new List<SV> { sv[f.Tris[i]], sv[f.Tris[i + 1]], sv[f.Tris[i + 2]] }, 0));
                while (todo.Count > 0)
                {
                    var (t, deep) = todo.Pop();
                    float c0 = cut(t[0].R), c1 = cut(t[1].R), c2 = cut(t[2].R);
                    float reach = near + Mathf.Max(Vector3.Distance(t[0].R, t[1].R), Vector3.Distance(t[1].R, t[2].R), Vector3.Distance(t[2].R, t[0].R));
                    if (c0 > reach && c1 > reach && c2 > reach) continue;
                    int e = -1; float most = small;
                    for (int k = 0; k < 3; k++)
                    {
                        float ca = k == 0 ? c0 : k == 1 ? c1 : c2, cb = k == 0 ? c1 : k == 1 ? c2 : c0, len = Vector3.Distance(t[k].R, t[(k + 1) % 3].R);
                        // (a long edge counts from further off: the line may pass by its middle with both its ends away from it)
                        if (len > most && (Mathf.Min(Mathf.Abs(ca), Mathf.Abs(cb)) < near + len * 0.6f || ca * cb < 0f)) { most = len; e = k; }
                    }
                    if (e < 0 || deep >= 14) { pieces.Add(t); continue; }
                    SV a = t[e], z = t[(e + 1) % 3], o = t[(e + 2) % 3];
                    var m = new SV { R = (a.R + z.R) * 0.5f, N = (a.N + z.N).normalized, W = Blend(a.W, z.W, 0.5f) };
                    m.P = m.R + m.N * (offAt != null ? offAt(m.R) : off);
                    todo.Push((new List<SV> { a, m, o }, deep + 1)); todo.Push((new List<SV> { m, z, o }, deep + 1));
                }
            }
            else for (int i = 0; i < f.Tris.Length; i += 3) pieces.Add(new List<SV> { sv[f.Tris[i]], sv[f.Tris[i + 1]], sv[f.Tris[i + 2]] });
            foreach (var tri in pieces)
            {
                bool anyIn = false, allIn = true;
                foreach (var v in tri) { bool inn = cut(v.R) <= 0f; anyIn |= inn; allIn &= inn; }
                if (!anyIn) continue;
                var kept = allIn ? tri : Clip(tri, cut, 0f, true);
                if (border == null) { Emit(kept, false); continue; }
                Emit(Clip(kept, border, -borderW, true), false);
                Emit(Clip(kept, border, -borderW, false), true);
            }
            if (ct.Count > 0) b.AddRaw(cp.ToArray(), cu.ToArray(), cw.ToArray(), ct.ToArray(), sub, null, bindPose ? cn.ToArray() : null);
            if (bt.Count > 0) b.AddRaw(bp.ToArray(), bu.ToArray(), bw.ToArray(), bt.ToArray(), borderSub);
        }
    }
}
