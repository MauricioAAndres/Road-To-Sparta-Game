using UnityEngine;

namespace Gladiator.Character
{
    /// <summary>
    /// The 30-joint SOMA skeleton used by NVIDIA MotionBricks (joint names and order from soma_n1.json), so clips
    /// generated with the model can later be retargeted onto this rig joint by joint.
    /// Our rest pose is a T-pose in body space: Y up, character facing +Z, its left side on -X, and every joint
    /// with identity local rotation. Proportions come from <see cref="BodyMetrics"/>.
    /// </summary>
    public static class SomaSkeleton
    {
        public const int Count = 30;

        public const int Hips = 0, Spine1 = 1, Spine2 = 2, Chest = 3, Neck1 = 4, Neck2 = 5, Head = 6, Jaw = 7, LeftEye = 8, RightEye = 9;
        public const int LeftShoulder = 10, LeftArm = 11, LeftForeArm = 12, LeftHand = 13, LeftHandThumbEnd = 14, LeftHandMiddleEnd = 15;
        public const int RightShoulder = 16, RightArm = 17, RightForeArm = 18, RightHand = 19, RightHandThumbEnd = 20, RightHandMiddleEnd = 21;
        public const int LeftLeg = 22, LeftShin = 23, LeftFoot = 24, LeftToeBase = 25;
        public const int RightLeg = 26, RightShin = 27, RightFoot = 28, RightToeBase = 29;

        public static readonly string[] Names =
        {
            "Hips", "Spine1", "Spine2", "Chest", "Neck1", "Neck2", "Head", "Jaw", "LeftEye", "RightEye",
            "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand", "LeftHandThumbEnd", "LeftHandMiddleEnd",
            "RightShoulder", "RightArm", "RightForeArm", "RightHand", "RightHandThumbEnd", "RightHandMiddleEnd",
            "LeftLeg", "LeftShin", "LeftFoot", "LeftToeBase",
            "RightLeg", "RightShin", "RightFoot", "RightToeBase"
        };

        public static readonly int[] Parents =
        {
            -1, Hips, Spine1, Spine2, Chest, Neck1, Neck2, Head, Head, Head,
            Chest, LeftShoulder, LeftArm, LeftForeArm, LeftHand, LeftHand,
            Chest, RightShoulder, RightArm, RightForeArm, RightHand, RightHand,
            Hips, LeftLeg, LeftShin, LeftFoot,
            Hips, RightLeg, RightShin, RightFoot
        };

        /// <summary>Creates the joint hierarchy under <paramref name="parent"/> at the rest positions (body space).</summary>
        public static Transform[] Create(Transform parent, Vector3[] restPositions)
        {
            var bones = new Transform[Count];
            for (int i = 0; i < Count; i++)
            {
                bones[i] = new GameObject(Names[i]).transform;
                int p = Parents[i];
                bones[i].SetParent(p < 0 ? parent : bones[p], false);
                Vector3 parentPos = p < 0 ? Vector3.zero : restPositions[p];
                bones[i].localPosition = restPositions[i] - parentPos;
                bones[i].localRotation = Quaternion.identity;
            }
            return bones;
        }
    }

    /// <summary>
    /// All the body measurements derived from a <see cref="CharacterAppearance"/>, in metres, body space.
    /// The builder (mesh), the rig (joint positions) and the poser (limb lengths) all read from here.
    /// </summary>
    public class BodyMetrics
    {
        public float H, S, Fem;
        /// <summary>0..1 from the creator's POSTURA: how much the poser straightens the back.</summary>
        public float Posture;
        /// <summary>0..1 from the creator's POSTURA HOMBROS (0.35 = as the animations, more = further back).</summary>
        public float ShoulderBack;
        /// <summary>0..1 from the creator's ALTURA HOMBROS (0.5 = as the animations, less = lower).</summary>
        public float ShoulderHeight;
        public float LegTopY, KneeY, AnkleY, HipsY, Neck1Y, ArmY;
        public float LegX, KneeX, ShoulderHalf, UpperArm, ForeArm, HandLen;
        public float HipHalf, WaistHalf, ChestHalf, ChestFront, BellyFront;
        /// <summary>A warrior's V build (broader shoulders, narrower waist). False: the build as before.</summary>
        public static bool Warrior = true;
        public float NeckR, ThighR, KneeR, CalfR, AnkleR, DeltR, BicepR, ElbowR, ForeR, WristR;
        public float HeadScale, HeadH, ChinY, HeadHalfW, HeadHalfD;
        public readonly Vector3[] Joints = new Vector3[SomaSkeleton.Count];

        /// <summary>The skeleton is the body's own (<see cref="FitTo"/>): it already stands as its maker posed it, so the
        /// clips turn its trunk as it is, not after bending it onto their own spine (see HumanoidPoser.InitClips).</summary>
        public bool Own;

        /// <summary>Takes the joints of a modelled body (arms straight out, as ours), scaled evenly to this height, and
        /// the lengths that go with them.</summary>
        public void FitTo(System.Collections.Generic.Dictionary<string, Vector3> J, float height, float chinY)
        {
            Own = true;
            float k = H / height;
            for (int i = 0; i < SomaSkeleton.Count; i++)
                if (J.TryGetValue(SomaSkeleton.Names[i], out var v)) Joints[i] = v * k;
            var j = Joints;
            LegTopY = j[SomaSkeleton.LeftLeg].y; KneeY = j[SomaSkeleton.LeftShin].y; AnkleY = j[SomaSkeleton.LeftFoot].y;
            HipsY = j[SomaSkeleton.Hips].y; Neck1Y = j[SomaSkeleton.Neck1].y; ArmY = j[SomaSkeleton.LeftArm].y;
            LegX = Mathf.Abs(j[SomaSkeleton.LeftLeg].x); KneeX = Mathf.Abs(j[SomaSkeleton.LeftShin].x);
            ShoulderHalf = Mathf.Abs(j[SomaSkeleton.LeftArm].x);
            UpperArm = Vector3.Distance(j[SomaSkeleton.LeftArm], j[SomaSkeleton.LeftForeArm]);
            ForeArm = Vector3.Distance(j[SomaSkeleton.LeftForeArm], j[SomaSkeleton.LeftHand]);
            HandLen = Vector3.Distance(j[SomaSkeleton.LeftHand], j[SomaSkeleton.LeftHandMiddleEnd]);
            ChinY = chinY * k; HeadH = H - ChinY; HeadScale = HeadH / 0.245f;
            HeadHalfW = 0.08f * HeadScale; HeadHalfD = 0.1f * HeadScale;
            ThighR = 0.062f * k; KneeR = 0.045f * k; CalfR = 0.047f * k;   // (measured on it: what keeps its skirt off its legs)
            Vector3 hd = j[SomaSkeleton.Head];
            j[SomaSkeleton.Jaw] = hd + new Vector3(0, -0.01f, 0.03f) * HeadScale;
            j[SomaSkeleton.LeftEye] = new Vector3(-0.032f * HeadScale, ChinY + HeadH * 0.55f, hd.z + HeadHalfD * 0.8f);
            j[SomaSkeleton.RightEye] = new Vector3(0.032f * HeadScale, ChinY + HeadH * 0.55f, hd.z + HeadHalfD * 0.8f);
            for (int side = -1; side <= 1; side += 2)
            {
                int hand = side < 0 ? SomaSkeleton.LeftHand : SomaSkeleton.RightHand;
                j[hand + 1] = j[hand] + new Vector3(side * 0.06f, -0.01f, 0.06f) * S;
            }
        }

        public BodyMetrics(CharacterAppearance a)
        {
            float fem = Fem = Mathf.Clamp01(a.Femininity);
            Posture = Mathf.Clamp01(a.Posture);
            ShoulderBack = Mathf.Clamp01(a.ShoulderBack);
            ShoulderHeight = Mathf.Clamp01(a.ShoulderHeight);
            float mus = a.Muscle, fat = a.Fat;
            H = a.HeightMeters;
            float s = S = H / 1.8f;

            LegTopY = H * (0.515f + (a.LegLength - 0.5f) * 0.05f);
            AnkleY = 0.075f * s;
            KneeY = AnkleY + (LegTopY - AnkleY) * 0.49f;
            HipsY = LegTopY + 0.04f * s;
            ArmY = H * 0.822f - (Mathf.Clamp01(a.NeckLength) - 0.5f) * 0.05f * s;   // a longer neck: the shoulders lower, the head where it was
            Neck1Y = ArmY + 0.025f * s;

            LegX = s * (0.085f + fem * 0.012f + fat * 0.015f);
            KneeX = LegX * 0.9f;
            ShoulderHalf = s * (0.175f + (a.Shoulders - 0.5f) * 0.05f - fem * 0.025f + mus * 0.015f);
            float armLen = H * 0.33f * (1f + (a.ArmLength - 0.5f) * 0.12f);
            UpperArm = armLen * 0.54f;
            ForeArm = armLen * 0.46f;
            HandLen = 0.18f * s;

            HipHalf = s * (0.15f + fem * 0.035f + fat * 0.05f);
            WaistHalf = s * (0.125f - fem * 0.018f + fat * 0.085f + mus * 0.01f);
            ChestHalf = s * (0.155f + mus * 0.035f + fat * 0.035f + (a.Shoulders - 0.5f) * 0.03f - fem * 0.02f);
            ChestFront = s * (0.1f + mus * 0.03f + fat * 0.03f + fem * 0.03f);
            BellyFront = s * (0.09f + fat * 0.1f);
            if (Warrior)
            {
                // a warrior's build (a man's; a woman's less so): broader shoulders and chest over a narrower waist and
                // flatter belly, a V from the shoulders down instead of a barrel
                float m = 1f - fem * 0.7f;
                ShoulderHalf += s * 0.016f * m;
                ChestHalf += s * 0.012f * m;
                ChestFront += s * 0.008f * m;
                WaistHalf -= s * 0.014f * m;
                BellyFront -= s * 0.014f * m;
            }

            // GROSOR CUELLO: 50% as it always was (0.061), down to much thinner, up only to the old 100% (0.072)
            static float NeckBase(float n) => n < 0.5f ? Mathf.Lerp(0.038f, 0.061f, n / 0.5f) : Mathf.Lerp(0.061f, 0.072f, (n - 0.5f) / 0.5f);
            NeckR = s * (NeckBase(a.Neck) + mus * 0.01f + fat * 0.008f - fem * 0.008f);
            // (Warrior: slimmer legs at the middle of MUSCULO, and the slider moves them more: lean to heavy)
            ThighR = Warrior ? s * (0.06f + mus * 0.04f + fat * 0.03f + fem * 0.014f) : s * (0.078f + mus * 0.026f + fat * 0.035f + fem * 0.012f);
            KneeR = s * (0.045f + fat * 0.01f);
            CalfR = Warrior ? s * (0.044f + mus * 0.03f + fat * 0.012f) : s * (0.056f + mus * 0.022f + fat * 0.012f);
            AnkleR = s * 0.03f;
            DeltR = s * (0.05f + mus * 0.024f + fat * 0.01f);
            BicepR = s * (0.04f + mus * 0.024f + fat * 0.016f - fem * 0.005f);
            ElbowR = s * (0.032f + fat * 0.006f);
            ForeR = s * (0.037f + mus * 0.014f + fat * 0.008f);
            WristR = s * 0.025f;

            HeadScale = Mathf.Lerp(0.9f, 1.12f, a.HeadSize) * (0.75f + 0.25f * s);
            HeadH = 0.245f * HeadScale;
            ChinY = H - HeadH;
            HeadHalfW = 0.08f * HeadScale * (1f - 0.05f * fem);
            HeadHalfD = 0.1f * HeadScale;

            var j = Joints;
            float tor = Neck1Y - HipsY;
            j[SomaSkeleton.Hips] = new Vector3(0, HipsY, 0);
            j[SomaSkeleton.Spine1] = new Vector3(0, HipsY + tor * 0.1f, 0);
            j[SomaSkeleton.Spine2] = new Vector3(0, HipsY + tor * 0.3f, 0);
            j[SomaSkeleton.Chest] = new Vector3(0, HipsY + tor * 0.52f, 0);
            j[SomaSkeleton.Neck1] = new Vector3(0, Neck1Y, 0);
            j[SomaSkeleton.Head] = new Vector3(0, ChinY + 0.05f * HeadScale, 0);
            j[SomaSkeleton.Neck2] = (j[SomaSkeleton.Neck1] + j[SomaSkeleton.Head]) * 0.5f;
            j[SomaSkeleton.Jaw] = j[SomaSkeleton.Head] + new Vector3(0, -0.01f, 0.03f) * HeadScale;
            j[SomaSkeleton.LeftEye] = new Vector3(-0.032f * HeadScale, ChinY + HeadH * 0.55f, HeadHalfD * 0.8f);
            j[SomaSkeleton.RightEye] = new Vector3(0.032f * HeadScale, ChinY + HeadH * 0.55f, HeadHalfD * 0.8f);

            for (int side = -1; side <= 1; side += 2)
            {
                bool left = side < 0;
                int sh = left ? SomaSkeleton.LeftShoulder : SomaSkeleton.RightShoulder;
                j[sh] = new Vector3(side * 0.04f * s, ArmY - 0.01f * s, 0);
                j[sh + 1] = new Vector3(side * ShoulderHalf, ArmY, -0.01f * s);
                j[sh + 2] = j[sh + 1] + new Vector3(side * UpperArm, 0, 0);
                j[sh + 3] = j[sh + 2] + new Vector3(side * ForeArm, 0, 0);
                j[sh + 4] = j[sh + 3] + new Vector3(side * 0.06f * s, -0.01f * s, 0.06f * s);
                j[sh + 5] = j[sh + 3] + new Vector3(side * HandLen, 0, 0);

                int leg = left ? SomaSkeleton.LeftLeg : SomaSkeleton.RightLeg;
                j[leg] = new Vector3(side * LegX, LegTopY, 0);
                j[leg + 1] = new Vector3(side * KneeX, KneeY, 0.005f * s);
                j[leg + 2] = new Vector3(side * KneeX, AnkleY, -0.01f * s);
                j[leg + 3] = new Vector3(side * KneeX, 0.025f * s, 0.12f * s);
            }
        }
    }
}
