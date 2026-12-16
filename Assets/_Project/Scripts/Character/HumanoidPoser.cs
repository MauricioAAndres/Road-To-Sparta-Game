using System.Collections.Generic;
using Gladiator.Combat;
using UnityEngine;
using SK = Gladiator.Character.SomaSkeleton;

namespace Gladiator.Character
{
    /// <summary>
    /// Drives the SOMA rig with MotionBricks clips, in layers:
    ///   1. locomotion (idle, walk, run in four directions) blended by the root's real velocity;
    ///   2. combat guard on the upper body (and the stance on the legs when standing) while armed;
    ///   3. crouch (idle / walk) while the fighter crouches;
    ///   4. actions synced to the Fighter state machine: attack clips mapped onto Windup/Active/Recovery
    ///      through their key-pose markers, block, stagger, death, and the movement actions (dodge roll with a
    ///      procedural spin, back-step, jump, fall, landing, vault and climb);
    ///   4. head looking at the opponent.
    /// The weapon then follows the right hand and the shield the left forearm. Training minigames that drive
    /// Fighter.ArmPivot themselves (ExternalArmControl) get the old IK arm. Without clips: procedural fallback.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class HumanoidPoser : MonoBehaviour
    {
        public HumanoidRig Rig;
        public Fighter Fighter;
        public Transform ArmPivot;
        public Transform WeaponSocket;
        /// <summary>Left hand: second weapon or the bow.</summary>
        public Transform LeftSocket;

        Vector3[] restLocal;
        Vector3 lastPos;
        bool hasLast;
        float phase, moveBlend, time;
        Vector3 moveDir = Vector3.forward;
        Transform shield;
        float shieldCheck;

        // ---- combat layers
        MotionClip guardClip, attackLight, attackHeavy, swordLight, swordHeavy, blockClip, staggerClip, deathClip;
        float bladeAlign, leftBladeAlign;
        // ---- arsenal (milestone C5)
        MotionClip guard2h, h2Light, h2Heavy, block2h, spearGuard2, spear2Light, spear2Heavy, spearLight, spearHeavy, trident2Light, trident2Heavy, tridentHeavy,
                   dualLeft, dualHeavy, bowGuard, bowShoot;
        MotionClip guardCurrent;
        GameObject nockedArrow;
        MotionClip kickClip, stunnedClip, tauntChest, tauntBeckon, cheerClip, waveClip, bowGestureClip, noClip;
        MotionClip[] actIn, actLoop;
        MotionClip dodgeClip, dodgeBackClip, jumpClip, fallClip, landClip, crouchClip, crouchWalkClip, vaultClip, climbClip;
        float crouchWeight, crouchTime, crouchWalkTime, rollAngle;
        bool profilesSet;
        /// <summary>Playback speed of the traversal clips (MotionBricks keys are spaced ~0.6 s apart).</summary>
        const float VaultRate = 1.7f, ClimbRate = 1.75f;
        readonly Quaternion[] layer = new Quaternion[SK.Count];
        float guardTime, actionWeight, guardWeight, stateTime;
        FighterState lastState = FighterState.Idle;
        MotionClip lastAction;
        float lastActionT;
        Vector3 socketLocalPos;
        Quaternion socketLocalRot;
        bool socketSaved;
        /// <summary>Name of the action clip playing (for the autotest), or null.</summary>
        public string ActionPlaying { get; private set; }

        /// <summary>When set (creator preview), drives the locomotion blend instead of the measured velocity.</summary>
        public Vector3? PreviewVelocity;
        /// <summary>Which mode is active (for the autotest / HUD).</summary>
        public bool UsingClips { get; private set; }

        // ---- MotionBricks clip state
        MotionClip idle, walkF, runF, runB, runL, runR;
        readonly Quaternion[] retarget = new Quaternion[SK.Count];
        readonly Quaternion[] blend = new Quaternion[SK.Count];
        readonly Quaternion[] sample = new Quaternion[SK.Count];
        readonly List<(MotionClip clip, float weight)> active = new List<(MotionClip, float)>();
        float clipPhase, idleTime, hipsScale = 1f;
        Vector3 smoothVel;

        // ---- head / look layer and turning in place
        /// <summary>Last head look direction (world), for the autotest.</summary>
        public Vector3 LookDirection => lookDir;
        public Fighter LookTarget { get; private set; }
        Vector3 lookDir;
        float lookSearch, lastYaw, yawRate;
        bool hasYaw;
        static readonly int[] NeckChain = { SK.Neck1, SK.Neck2, SK.Head };
        static readonly float[] NeckShare = { 0.3f, 0.45f, 0.85f };

        public void Init(HumanoidRig rig)
        {
            Rig = rig;
            restLocal = new Vector3[SK.Count];
            for (int i = 0; i < SK.Count; i++) restLocal[i] = rig.Bones[i].localPosition;
            hasLast = false;
            InitClips();
        }

        void InitClips()
        {
            UsingClips = false;
            if (!MotionLibrary.Available) return;
            idle = MotionLibrary.Get("idle"); walkF = MotionLibrary.Get("walk_f"); runF = MotionLibrary.Get("run_f");
            runB = MotionLibrary.Get("run_b"); runL = MotionLibrary.Get("run_l"); runR = MotionLibrary.Get("run_r");
            if (idle == null || walkF == null || runF == null) return;
            // Retarget: rotate each of our T-pose bones onto the SOMA bind-pose bone direction. A clip rotation
            // (relative to the bind pose) then applies on top: world = clip * retarget.
            var J = Rig.Metrics.Joints;
            for (int i = 0; i < SK.Count; i++)
            {
                Vector3 rest = RestDir(J, i);
                int c = System.Array.IndexOf(idle.joints, SK.Names[i]);
                Vector3 bind = c >= 0 ? idle.BindDir[c] : rest;
                retarget[i] = Quaternion.FromToRotation(rest, bind);
                // (a body on its own skeleton stands straight as it is, like the clips' in its bind pose: bent onto that
                // one's spine, bone by bone, its back caved in, its belly came out and its head went forward. Its limbs only)
                if (Rig.Metrics.Own && !IsLimb(i)) retarget[i] = Quaternion.identity;
            }
            hipsScale = J[SK.Hips].y / Mathf.Max(0.1f, idle.bindHipsHeight);
            guardClip = MotionLibrary.Get("guard"); attackLight = MotionLibrary.Get("attack_light");
            attackHeavy = MotionLibrary.Get("attack_heavy");
            swordLight = MotionLibrary.Get("sword_light") ?? attackLight; swordHeavy = MotionLibrary.Get("sword_heavy") ?? attackHeavy; blockClip = MotionLibrary.Get("block");
            staggerClip = MotionLibrary.Get("stagger"); deathClip = MotionLibrary.Get("death");
            guard2h = MotionLibrary.Get("guard_2h"); h2Light = MotionLibrary.Get("h2_light"); h2Heavy = MotionLibrary.Get("h2_heavy");
            block2h = MotionLibrary.Get("block_2h"); spearGuard2 = MotionLibrary.Get("spear_guard_2h");
            spear2Light = MotionLibrary.Get("spear2_light"); spear2Heavy = MotionLibrary.Get("spear2_heavy");
            spearLight = MotionLibrary.Get("spear_light"); spearHeavy = MotionLibrary.Get("spear_heavy");
            trident2Light = MotionLibrary.Get("trident2_light"); trident2Heavy = MotionLibrary.Get("trident2_heavy"); tridentHeavy = MotionLibrary.Get("trident_heavy");
            dualLeft = MotionLibrary.Get("dual_left"); dualHeavy = MotionLibrary.Get("dual_heavy");
            bowGuard = MotionLibrary.Get("bow_guard"); bowShoot = MotionLibrary.Get("bow_shoot");
            kickClip = MotionLibrary.Get("kick"); stunnedClip = MotionLibrary.Get("stunned");
            tauntChest = MotionLibrary.Get("taunt_chest"); tauntBeckon = MotionLibrary.Get("taunt_beckon"); cheerClip = MotionLibrary.Get("cheer");
            waveClip = MotionLibrary.Get("gesture_wave"); bowGestureClip = MotionLibrary.Get("gesture_bow"); noClip = MotionLibrary.Get("gesture_no");
            actIn = new[] { MotionLibrary.Get("act_lie_in"), MotionLibrary.Get("act_sit_in"), MotionLibrary.Get("act_sit_in"), MotionLibrary.Get("act_cook_in"), MotionLibrary.Get("act_chair_in"), MotionLibrary.Get("act_pray_in"), MotionLibrary.Get("act_hammer_in"), MotionLibrary.Get("act_drink_in") };
            actLoop = new[] { MotionLibrary.Get("act_lie"), MotionLibrary.Get("act_sit"), MotionLibrary.Get("act_eat"), MotionLibrary.Get("act_cook"), MotionLibrary.Get("act_chair"), MotionLibrary.Get("act_pray"), MotionLibrary.Get("act_hammer"), MotionLibrary.Get("act_drink") };
            dodgeClip = MotionLibrary.Get("dodge"); dodgeBackClip = MotionLibrary.Get("dodge_back");
            jumpClip = MotionLibrary.Get("jump"); fallClip = MotionLibrary.Get("fall"); landClip = MotionLibrary.Get("land");
            crouchClip = MotionLibrary.Get("crouch"); crouchWalkClip = MotionLibrary.Get("crouch_walk");
            vaultClip = MotionLibrary.Get("vault"); climbClip = MotionLibrary.Get("climb");
            UsingClips = true;
        }

        static bool IsLimb(int i) => i == SK.LeftArm || i == SK.LeftForeArm || i == SK.RightArm || i == SK.RightForeArm
                                  || i == SK.LeftLeg || i == SK.LeftShin || i == SK.RightLeg || i == SK.RightShin;

        static Vector3 RestDir(Vector3[] j, int i)
        {
            Vector3 D(int a, int b) => (j[b] - j[a]).normalized;
            switch (i)
            {
                case SK.Hips: return D(SK.Hips, SK.Spine1);
                case SK.Spine1: return D(SK.Spine1, SK.Spine2);
                case SK.Spine2: return D(SK.Spine2, SK.Chest);
                case SK.Chest: return D(SK.Chest, SK.Neck1);
                case SK.Neck1: return D(SK.Neck1, SK.Neck2);
                case SK.Neck2: return D(SK.Neck2, SK.Head);
                case SK.Head: case SK.Jaw: case SK.LeftEye: case SK.RightEye: return Vector3.up;
                case SK.LeftHandThumbEnd: return D(SK.LeftHand, SK.LeftHandThumbEnd);
                case SK.RightHandThumbEnd: return D(SK.RightHand, SK.RightHandThumbEnd);
                case SK.LeftHandMiddleEnd: return D(SK.LeftHand, SK.LeftHandMiddleEnd);
                case SK.RightHandMiddleEnd: return D(SK.RightHand, SK.RightHandMiddleEnd);
                case SK.LeftToeBase: return D(SK.LeftFoot, SK.LeftToeBase);
                case SK.RightToeBase: return D(SK.RightFoot, SK.RightToeBase);
                case SK.LeftHand: return D(SK.LeftHand, SK.LeftHandMiddleEnd);
                case SK.RightHand: return D(SK.RightHand, SK.RightHandMiddleEnd);
                case SK.LeftFoot: return D(SK.LeftFoot, SK.LeftToeBase);
                case SK.RightFoot: return D(SK.RightFoot, SK.RightToeBase);
                default: return D(i, i + 1); // shoulder->arm->forearm->hand, leg->shin->foot
            }
        }

        /// <summary>Blends the clips for a body-space velocity and writes the world rotation of every joint.</summary>
        /// <summary>Holds the body still at one moment of a clip, facing as the rig's parent does (to bake a pose into a
        /// mesh: the crowd's bodies). False when the clips are missing.</summary>
        public bool PoseStill(MotionClip c, float t)
        {
            if (c == null || Rig == null || idle == null) return false;
            var b = Rig.Bones;
            c.Sample(c.loop ? Mathf.Repeat(t, 1f) : Mathf.Clamp(t, 0f, 0.999f), sample, out Vector3 h);
            for (int i = 0; i < SK.Count; i++) blend[i] = sample[i];
            b[SK.Hips].localPosition = restLocal[SK.Hips] + h * hipsScale;
            WriteRotations(b[SK.Hips].parent != null ? b[SK.Hips].parent.rotation : Quaternion.identity);
            if (ShoulderLoad != null) ShoulderJar(transform, 1f);
            return true;
        }

        /// <summary>A jar carried on the left shoulder (set from outside: the city's people): it sits there, tilted out,
        /// and the left hand holds it by its side.</summary>
        public Transform ShoulderLoad;
        float shoulderBlend;

        void ShoulderJar(Transform body, float w)
        {
            var b = Rig.Bones; float S = Rig.Metrics.S;
            Vector3 sh = b[SK.LeftArm].position;
            ShoulderLoad.SetPositionAndRotation(sh + body.up * 0.05f * S - body.right * 0.05f * S - body.forward * 0.03f * S,
                                                Quaternion.LookRotation(body.forward, body.up) * Quaternion.Euler(0f, 0f, 22f));
            Vector3 grip = ShoulderLoad.position + ShoulderLoad.up * 0.22f - body.right * 0.13f;
            ReachArm(false, grip, -body.right * 0.8f - body.up * 0.4f, w);
        }

        /// <summary>The ground speed at which a clip's stride fits this body (its speed times the body's size).</summary>
        public float StrideSpeed(MotionClip c) => c != null ? c.Speed * hipsScale : 1.4f;

        void PoseFromClips(Vector3 local, float dt, Transform body)
        {
            var b = Rig.Bones;
            smoothVel = Vector3.Lerp(smoothVel, local, 1f - Mathf.Exp(-10f * dt));
            Vector3 v = smoothVel;
            float s = v.magnitude;
            float scale = hipsScale;

            float move = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((s - 0.15f) / 0.9f));
            float cz = s > 1e-3f ? v.z / s : 1f, cx = s > 1e-3f ? v.x / s : 0f;
            float wF = Mathf.Max(0f, cz), wB = runB != null ? Mathf.Max(0f, -cz) : 0f;
            float wR = runR != null ? Mathf.Max(0f, cx) : 0f, wL = runL != null ? Mathf.Max(0f, -cx) : 0f;
            if (runB == null) wF = Mathf.Abs(cz);
            float sum = wF + wB + wR + wL;
            if (sum < 1e-4f) { wF = 1f; sum = 1f; }
            float run = Mathf.Clamp01((s - walkF.Speed * scale) / Mathf.Max(0.1f, (runF.Speed - walkF.Speed) * scale));

            active.Clear();
            void Add(MotionClip c, float w) { if (c != null && w > 1e-3f) active.Add((c, w * move / sum)); }
            Add(walkF, wF * (1f - run));
            Add(runF, wF * run);
            Add(runB, wB);
            Add(runL, wL);
            Add(runR, wR);

            // Shared phase: playback rate from the ground speed (stride scaled to the character's size).
            float rate = 0f, wsum = 0f;
            foreach (var (c, w) in active)
            {
                float clipSpeed = Mathf.Max(0.3f, c.Speed * scale);
                rate += w * Mathf.Clamp(s / clipSpeed, 0.35f, 1.6f) / c.Duration;
                wsum += w;
            }
            if (wsum > 1e-4f) clipPhase = Mathf.Repeat(clipPhase + rate / wsum * dt, 1f);
            idleTime = Mathf.Repeat(idleTime + dt / idle.Duration, 1f);

            float acc = 0f;
            Vector3 hips = Vector3.zero;
            void Mix(MotionClip c, float t, float w)
            {
                c.Sample(t, sample, out Vector3 h);
                float k = acc <= 0f ? 1f : w / (acc + w);
                for (int i = 0; i < SK.Count; i++)
                {
                    Quaternion q = sample[i];
                    if (acc <= 0f) blend[i] = q;
                    else
                    {
                        if (Quaternion.Dot(blend[i], q) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                        blend[i] = Quaternion.Slerp(blend[i], q, k);
                    }
                }
                hips = acc <= 0f ? h : Vector3.Lerp(hips, h, k);
                acc += w;
            }
            for (int i = 0; i < SK.Count; i++) sample[i] = Quaternion.identity;
            Mix(idle, idleTime, Mathf.Max(1e-3f, 1f - move));
            foreach (var (c, w) in active) Mix(c, clipPhase + c.syncPhase, w);

            CombatLayers(ref hips, move, dt);
            CrossFade(ref hips, dt);
            Flinch(dt);

            Vector3 hipsLocal = restLocal[SK.Hips] + hips * scale;
            Quaternion br = body.rotation;
            if (Mathf.Abs(rollAngle) > 0.01f)
            {
                // Dodge roll: spin the whole posed body forward around a point at belly height.
                Quaternion rl = Quaternion.AngleAxis(rollAngle, Vector3.right);
                Vector3 c = new Vector3(0f, restLocal[SK.Hips].y * 0.5f, 0f);
                hipsLocal = c + rl * (hipsLocal - c);
                br = br * rl;
            }
            b[SK.Hips].localPosition = hipsLocal;
            WriteRotations(br);
        }

        bool bonesMoved = true;
        int[] parentOf;      // each joint's parent among the joints (-1: the rig above them)
        Quaternion[] worldRot;

        /// <summary>Every joint to its rotation (the body's, times the blend): worked out down the chain and set as
        /// local rotations, which spares Unity a walk up the hierarchy for every joint.</summary>
        void WriteRotations(Quaternion br)
        {
            var b = Rig.Bones;
            int n = SK.Count;
            if (parentOf == null)
            {
                parentOf = new int[n];
                worldRot = new Quaternion[n];
                for (int i = 0; i < n; i++)
                {
                    parentOf[i] = -2; // not a joint's child, nor the top's: set in world space
                    var par = b[i].parent;
                    for (int j = 0; j < i; j++) if (b[j] == par) { parentOf[i] = j; break; }
                    if (parentOf[i] == -2 && i == SK.Hips) parentOf[i] = -1;
                }
            }
            Quaternion top = b[SK.Hips].parent != null ? b[SK.Hips].parent.rotation : Quaternion.identity;
            for (int i = 0; i < n; i++)
            {
                Quaternion w = br * (blend[i] * retarget[i]);
                worldRot[i] = w;
                int p = parentOf[i];
                if (p >= 0) b[i].localRotation = Quaternion.Inverse(worldRot[p]) * w;
                else if (p == -1) b[i].localRotation = Quaternion.Inverse(top) * w;
                else b[i].rotation = w;
            }
        }

        // ---- one action straight into another (a blow into a stagger, a swing into the guard, the combo's next
        // swing): the body goes over from the pose it was in, in a few hundredths of a second, instead of jumping.
        const float CrossFadeTime = 0.14f;
        MotionClip actionShown, prevShown;
        Quaternion[] prevBlend, fadeFrom;
        Vector3 prevHips, fadeHips;
        float fadeT;
        bool havePrev;

        void CrossFade(ref Vector3 hips, float dt)
        {
            int n = SK.Count;
            if (prevBlend == null) { prevBlend = new Quaternion[n]; fadeFrom = new Quaternion[n]; }
            if (havePrev && actionShown != null && prevShown != null && actionShown != prevShown && dt < 0.2f)
            {
                System.Array.Copy(prevBlend, fadeFrom, n);
                fadeHips = prevHips;
                fadeT = CrossFadeTime;
            }
            prevShown = actionShown;
            if (fadeT > 0f)
            {
                float k = fadeT / CrossFadeTime;
                float w = k * k * (3f - 2f * k);
                for (int i = 0; i < n; i++) Mix(i, fadeFrom[i], w);
                hips = Vector3.Lerp(hips, fadeHips, w);
                fadeT -= dt;
            }
            System.Array.Copy(blend, prevBlend, n);
            prevHips = hips;
            havePrev = true;
        }

        // ---- a blow taken: the upper body jolts away from it and springs back (blocked: a little, on the guard)
        Vector3 flinchAway;
        float flinchAngle, flinchVel;
        static readonly float[] FlinchShare = BuildFlinchShare();

        static float[] BuildFlinchShare()
        {
            var w = new float[SK.Count];
            w[SK.Spine1] = 0.25f; w[SK.Spine2] = 0.45f; w[SK.Chest] = 0.7f;
            w[SK.Neck1] = 0.85f; w[SK.Neck2] = 0.9f; w[SK.Head] = 1f;
            for (int i = SK.Jaw; i <= SK.RightEye; i++) w[i] = 1f;
            for (int i = SK.RightEye + 1; i < SK.LeftLeg; i++) w[i] = 0.7f; // the shoulders and arms go with the chest
            return w;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void HookHits()
        {
            Gladiator.Combat.Fighter.AnyHitResolved -= OnAnyHit;
            Gladiator.Combat.Fighter.AnyHitResolved += OnAnyHit;
        }

        static void OnAnyHit(Gladiator.Combat.HitResult r)
        {
            if (r.Target == null || r.Attacker == null || r.Killed) return;
            var p = r.Target.GetComponentInChildren<HumanoidPoser>();
            if (p == null) return;
            Vector3 away = r.Target.transform.position - r.Attacker.transform.position; away.y = 0f;
            if (away.sqrMagnitude < 1e-4f) away = -r.Target.transform.forward;
            float kick = r.Outcome == Gladiator.Combat.HitOutcome.Blocked ? 200f
                       : r.Type == AttackType.Heavy || r.Power || r.Outcome == Gladiator.Combat.HitOutcome.GuardBreak ? 760f : 500f;
            p.flinchAway = away.normalized;
            p.flinchVel += kick;
        }

        /// <summary>Tests: the jolt of a blow from <paramref name="from"/>, as if struck.</summary>
        public void TestFlinch(Vector3 from, bool heavy)
        {
            Vector3 away = transform.position - from; away.y = 0f;
            flinchAway = away.sqrMagnitude > 1e-4f ? away.normalized : -transform.forward;
            flinchVel += heavy ? 760f : 500f;
        }

        /// <summary>How far the upper body is tipped by a blow now (degrees).</summary>
        public float FlinchNow => flinchAngle;

        void Flinch(float dt)
        {
            if (flinchAngle == 0f && flinchVel == 0f) return;
            // a stiff spring, damped just short of critical: out quickly, back with a little give
            const float k = 180f, c = 22f;
            // in small steps: a long frame (a slow machine) in one step would make the spring blow up (and, blow after
            // blow, end in NaN: the arms then stay out in a T for good)
            if (float.IsNaN(flinchVel) || float.IsInfinity(flinchVel) || float.IsNaN(flinchAngle)) { flinchAngle = 0f; flinchVel = 0f; return; }
            flinchVel = Mathf.Clamp(flinchVel, -3000f, 3000f);
            for (float left = Mathf.Min(dt, 0.25f); left > 1e-5f; )
            {
                float h = Mathf.Min(left, 1f / 60f);
                left -= h;
                flinchVel += (-k * flinchAngle - c * flinchVel) * h;
                flinchAngle = Mathf.Clamp(flinchAngle + flinchVel * h, -6f, 24f);
            }
            if (Mathf.Abs(flinchAngle) < 0.05f && Mathf.Abs(flinchVel) < 1f) { flinchAngle = 0f; flinchVel = 0f; return; }
            Transform body = Fighter != null ? Fighter.transform : transform;
            Vector3 awayBody = Quaternion.Inverse(body.rotation) * flinchAway; awayBody.y = 0f;
            if (awayBody.sqrMagnitude < 1e-4f) return;
            Vector3 axis = Vector3.Cross(Vector3.up, awayBody.normalized); // tips the top of the body away
            for (int i = 0; i < SK.Count; i++)
            {
                float w = FlinchShare[i];
                if (w <= 0f) continue;
                blend[i] = Quaternion.AngleAxis(flinchAngle * w, axis) * blend[i];
            }
        }

        // ---- back from the rag doll: blend up from the pose the body lay in
        Quaternion[] limpRot;
        Vector3 limpHips;
        float limpTime, limpDuration;

        /// <summary>The body was a rag doll in this pose (world rotations, pelvis position): blend from it to the animation.</summary>
        public void BlendFrom(Quaternion[] worldRotations, Vector3 hipsWorld, float seconds)
        {
            limpRot = worldRotations; limpHips = hipsWorld;
            limpTime = limpDuration = Mathf.Max(0.01f, seconds);
            hasLast = false; hasYaw = false;
            smoothVel = Vector3.zero;
        }

        void LateUpdate()
        {
            long t0 = Gladiator.Core.FramePerf.Begin();
            PoseFrame();
            Gladiator.Core.FramePerf.End(Gladiator.Core.FramePerf.Slot.Poser, t0);
        }

        /// <summary>
        /// Crowd level of detail (the big battles turn it on): a body farther than <see cref="LodDistance"/> from the
        /// camera is posed every other frame (with the two frames' time), half the cost, and past
        /// <see cref="LodFarDistance"/> every third one; up close, every frame.
        /// </summary>
        public static bool Lod;
        public const float LodDistance = 24f;
        static int camFrame = -1;
        static Vector3 camPos;
        float poseDt, skippedDt;
        bool crowdBounds;
        static int lodCounter;
        public const float LodFarDistance = 40f;
        readonly int lodPhase = (lodCounter++) % 6; // the far bodies spread over the frames, not all posed on the same one

        /// <summary>On show (the creator's plinth): standing at rest he breathes, his shoulders rising with it, his
        /// arms hang in by his sides, and now and then he looks off to one side and the other.</summary>
        [System.NonSerialized] public bool Showcase;
        float lookFrom, lookTo, lookT = 1f, lookNext;

        /// <summary>Creator: he stands at ease, upright, instead of the clip's ready stance (knees bent, leaning in).</summary>
        public static bool StandTall = true;
        /// <summary>Test: the knee bend (degrees) and forward lean of the last showcase pose, after StandUp.</summary>
        public float KneeBend { get; private set; }
        public float Lean { get; private set; }

        void StandUp(Transform[] b, Vector3 up, Vector3 right, Vector3 fwd)
        {
            if (Rig.Metrics.Own)
            {
                // the hips level (the clip tips them forward: the belt sloped, the belly out, the seat up), the feet where they were
                Vector3 hu = b[SK.Hips].rotation * Vector3.up, pos = b[SK.Hips].position;
                float tip = Mathf.Atan2(Vector3.Dot(hu, fwd), Vector3.Dot(hu, up)) * Mathf.Rad2Deg;
                Quaternion legL = b[SK.LeftLeg].rotation, legR = b[SK.RightLeg].rotation, back = b[SK.Spine1].rotation;
                b[SK.Hips].rotation = Quaternion.AngleAxis(-tip, right) * b[SK.Hips].rotation;
                b[SK.LeftLeg].rotation = legL; b[SK.RightLeg].rotation = legR; b[SK.Spine1].rotation = back;
                // and the back, the neck and the head as the model was made, standing straight; the back's slider bends it from there
                float bend = (Rig.Metrics.Posture - 0.65f) * 24f - 2f;
                for (int i = SK.Spine1; i <= SK.Head; i++)
                {
                    Vector3 u = b[i].rotation * Vector3.up; float l = Mathf.Atan2(Vector3.Dot(u, fwd), Vector3.Dot(u, up)) * Mathf.Rad2Deg;
                    float to = i == SK.Spine1 ? -bend * 0.35f : i == SK.Spine2 ? -bend * 0.7f : i <= SK.Neck2 ? -bend : 0f;
                    b[i].rotation = Quaternion.AngleAxis(to - l, right) * b[i].rotation;
                }
                // the shoulders as made too (the clip has them drawn further back)
                b[SK.LeftShoulder].rotation = Quaternion.AngleAxis(3f, up) * b[SK.LeftShoulder].rotation;
                b[SK.RightShoulder].rotation = Quaternion.AngleAxis(-3f, up) * b[SK.RightShoulder].rotation;
            }
            // legs: the knee nearly straight, the leg turned so the ankle stays over the same spot; the hips rise so the
            // feet stay on the ground, the feet keep their angle to it
            float rise = 0f;
            Vector3[] footP = new Vector3[2]; Quaternion[] footR = new Quaternion[2];
            for (int k = 0; k < 2; k++)
            {
                int thigh = k == 0 ? SK.LeftLeg : SK.RightLeg, shin = thigh + 1, foot = thigh + 2;
                Vector3 hip = b[thigh].position, knee = b[shin].position, ankle = b[foot].position;
                footP[k] = ankle; footR[k] = b[foot].rotation;
                Vector3 dT = (knee - hip).normalized, dS = (ankle - knee).normalized;
                b[shin].rotation = Quaternion.FromToRotation(dS, Vector3.Slerp(dS, dT, 0.8f).normalized) * b[shin].rotation;
                Vector3 now = b[foot].position - hip;
                Vector3 h = Vector3.ProjectOnPlane(ankle - hip, up);
                float L = now.magnitude, v = Mathf.Sqrt(Mathf.Max(0.01f, L * L - h.sqrMagnitude));
                Vector3 want = h - up * v;
                b[thigh].rotation = Quaternion.FromToRotation(now, want) * b[thigh].rotation;
                rise += Vector3.Dot(ankle - b[foot].position, up) * 0.5f;
            }
            b[SK.Hips].position += up * rise;
            for (int k = 0; k < 2; k++) b[k == 0 ? SK.LeftFoot : SK.RightFoot].rotation = footR[k];
            if (Rig.Metrics.Own) return;
            // the trunk upright over the hips (most of the clip's lean taken out)
            Vector3 tv = b[SK.Neck1].position - b[SK.Hips].position;
            float lean = Mathf.Atan2(Vector3.Dot(tv, fwd), Vector3.Dot(tv, up)) * Mathf.Rad2Deg;
            b[SK.Spine1].rotation = Quaternion.AngleAxis(-lean * 0.8f, right) * b[SK.Spine1].rotation;
            // the neck up over the shoulders (the head was carried out in front), the head turned back down as much so
            // he still looks ahead
            Vector3 nv = b[SK.Head].position - b[SK.Neck1].position;
            float nl = Mathf.Atan2(Vector3.Dot(nv, fwd), Vector3.Dot(nv, up)) * Mathf.Rad2Deg;
            if (nl > 0f)
            {
                Quaternion headWas = b[SK.Head].rotation;
                b[SK.Neck1].rotation = Quaternion.AngleAxis(-nl * 0.6f, right) * b[SK.Neck1].rotation;
                b[SK.Head].rotation = headWas;
            }
            Vector3 lt = b[SK.LeftLeg].position, ls = b[SK.LeftShin].position, lf = b[SK.LeftFoot].position;
            KneeBend = Vector3.Angle(ls - lt, lf - ls);
            tv = b[SK.Neck1].position - b[SK.Hips].position;
            Lean = Mathf.Atan2(Vector3.Dot(tv, fwd), Vector3.Dot(tv, up)) * Mathf.Rad2Deg;
        }

        /// <summary>Standing upright, breathing, the arms at his sides. Returns the breath, -1 to 1.</summary>
        float AtRest(Transform[] b, Vector3 up, Vector3 right, Vector3 fwd)
        {
            if (StandTall) StandUp(b, up, right, fwd);
            float br = Mathf.Sin(time * 1.6f);                       // a slow breath, about every four seconds
            float inhale = br * 0.5f + 0.5f;
            b[SK.Spine2].rotation = Quaternion.AngleAxis(-br * 1.2f, right) * b[SK.Spine2].rotation;
            b[SK.Chest].rotation = Quaternion.AngleAxis(-br * 2.4f, right) * b[SK.Chest].rotation;
            for (int side = -1; side <= 1; side += 2)
            {
                int sh = side < 0 ? SK.LeftShoulder : SK.RightShoulder, arm = sh + 1, fore = sh + 2, hand = sh + 3;
                // the shoulders rise a little as he breathes in
                Vector3 outDir = b[arm].position - b[sh].position; outDir -= up * Vector3.Dot(outDir, up);
                if (outDir.sqrMagnitude > 1e-6f) b[sh].rotation = Quaternion.AngleAxis(inhale * 3f, Vector3.Cross(outDir.normalized, up)) * b[sh].rotation;
                // the arm in to his side (not held out), the elbow a touch bent
                Vector3 a = (b[fore].position - b[arm].position).normalized;
                bool own = Rig.Metrics.Own;
                Vector3 want = Vector3.Lerp(a, -up + outDir.normalized * 0.1f + fwd * (own ? 0.05f : 0f), own ? 0.95f : 0.6f).normalized;
                b[arm].rotation = Quaternion.FromToRotation(a, want) * b[arm].rotation;
                Vector3 f2 = (b[hand].position - b[fore].position).normalized;
                Vector3 hang = (Vector3.Lerp(f2, -up, own ? 0.85f : 0.55f) + fwd * (own ? 0.13f : 0.22f)).normalized;   // (the hands by his thighs, not held off them)
                b[fore].rotation = Quaternion.FromToRotation(f2, hang) * b[fore].rotation;
            }
            return br;
        }

        float easeWeight;
        Vector3 easeHips;
        readonly Quaternion[] easeRot = new Quaternion[SK.Count];
        /// <summary>The player's own model, in the game: standing about with nothing in his hands he stands as in the creator,
        /// not in the clips' ready crouch. It comes in over a third of a second and goes as he moves or draws.</summary>
        void StandAtEase(Transform body, float dt, bool dead, bool riding, bool onLadder)
        {
            if (!Rig.Metrics.Own || Fighter == null || Showcase) return;
            bool ease = !dead && !riding && !onLadder && Fighter.State == FighterState.Idle && Fighter.IsGrounded && !Fighter.WeaponInHand
                        && !Fighter.Crouching && !Fighter.HandsFull && PreviewAction == null && PreviewVelocity == null;
            easeWeight = Mathf.MoveTowards(easeWeight, ease ? 1f : 0f, dt * (ease ? 3f : 6f));
            float w = Mathf.SmoothStep(0f, 1f, easeWeight) * (1f - Mathf.SmoothStep(0f, 1f, moveBlend)) * (1f - Mathf.Clamp01(actionWeight)) * (1f - Mathf.Clamp01(guardWeight));
            if (w < 1e-3f) return;
            var b = Rig.Bones;
            easeHips = b[SK.Hips].position;
            for (int i = 0; i < SK.Count; i++) easeRot[i] = b[i].rotation;
            AtRest(b, body.up, body.right, body.forward);
            for (int k = 0; k < 2; k++)      // the palms to his thighs, the hands on along the forearms
            {
                int arm = k == 0 ? SK.LeftArm : SK.RightArm; float sx = Mathf.Sign(Rig.Metrics.Joints[arm].x);
                Vector3 axis = k == 0 ? Vector3.left : Vector3.right, fore = b[arm + 2].position - b[arm + 1].position, inward = -sx * body.right;
                Aim(b[arm + 1], axis, fore, inward, Vector3.down);
                Aim(b[arm + 2], axis, Quaternion.AngleAxis(-6f * sx, body.forward) * fore, inward, Vector3.down);
            }
            if (w > 0.999f) return;
            b[SK.Hips].position = Vector3.Lerp(easeHips, b[SK.Hips].position, w);
            for (int i = 0; i < SK.Count; i++) easeRot[i] = Quaternion.Slerp(easeRot[i], b[i].rotation, w);
            for (int i = 0; i < SK.Count; i++) b[i].rotation = easeRot[i];   // (parents first)
        }

        void ShowcaseIdle()
        {
            if (!Showcase || PreviewAction != null || (PreviewVelocity.HasValue && PreviewVelocity.Value.sqrMagnitude > 1e-4f)) return;
            var b = Rig.Bones;
            Transform body = Rig.transform.parent != null ? Rig.transform.parent : Rig.transform;
            Vector3 up = body.up, right = body.right, fwd = body.forward;
            float br = AtRest(b, up, right, fwd);
            // he looks about: holds a while, turns his head slowly to a new side
            if (time >= lookNext)
            {
                lookFrom = Mathf.Lerp(lookFrom, lookTo, Mathf.SmoothStep(0f, 1f, lookT)); lookT = 0f;
                lookTo = lookTo > 8f || lookTo < -8f ? Random.Range(-6f, 6f) : (Random.value < 0.5f ? -1f : 1f) * Random.Range(18f, 32f);
                lookNext = time + Random.Range(2.5f, 5f);
            }
            lookT = Mathf.Min(1f, lookT + poseDt / 1.2f);
            float yaw = Mathf.Lerp(lookFrom, lookTo, Mathf.SmoothStep(0f, 1f, lookT));
            float nod = Mathf.Sin(time * 0.7f) * 2f - br * 1.2f;
            b[SK.Neck1].rotation = Quaternion.AngleAxis(yaw * 0.35f, up) * b[SK.Neck1].rotation;
            b[SK.Head].rotation = Quaternion.AngleAxis(yaw * 0.65f, up) * Quaternion.AngleAxis(nod, right) * b[SK.Head].rotation;
        }

        void PoseFrame()
        {
            if (Rig == null || restLocal == null) return;
            // a rag doll: physics moves the bones
            if (Fighter != null && Fighter.Ragdolled) { hasLast = false; hasYaw = false; skippedDt = 0f; bonesMoved = true; return; }
            float dtNow = Time.deltaTime;
            if (Lod && !crowdBounds && Rig.Renderer != null)
            {
                // the crowd: fixed bounds around the pelvis instead of new ones measured from the bones every frame,
                // so a body out of the camera's view is culled (not skinned, not drawn)
                crowdBounds = true;
                Rig.Renderer.updateWhenOffscreen = false;
                Rig.Renderer.localBounds = new Bounds(Vector3.zero, new Vector3(3.6f, 3.6f, 3.6f));
            }
            if (Lod && limpRot == null)
            {
                if (camFrame != Time.frameCount) { camFrame = Time.frameCount; var cam = Camera.main; camPos = cam != null ? cam.transform.position : Vector3.zero; }
                float d2 = (transform.position - camPos).sqrMagnitude;
                // past 24 m every other frame, past 40 m (a few pixels tall) every third one
                int every = d2 > LodFarDistance * LodFarDistance ? 3 : d2 > LodDistance * LodDistance ? 2 : 1;
                if (every > 1 && (Time.frameCount + lodPhase) % every != 0 && skippedDt < 0.12f) { skippedDt += dtNow; return; }
            }
            poseDt = dtNow + skippedDt;
            skippedDt = 0f;
            Pose();
            ShowcaseIdle();
            if (limpTime > 0f && limpRot != null)
            {
                limpTime -= Time.deltaTime;
                float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(limpTime / limpDuration));
                var b = Rig.Bones;
                b[SK.Hips].position = Vector3.Lerp(b[SK.Hips].position, limpHips, w);
                for (int i = 0; i < SK.Count; i++) b[i].rotation = Quaternion.Slerp(b[i].rotation, limpRot[i], w); // parents first
                if (limpTime <= 0f) limpRot = null;
            }
        }

        void Pose()
        {
            float dt = poseDt;
            if (dt <= 0f) return;
            time += dt;
            var b = Rig.Bones;
            var M = Rig.Metrics;
            float S = M.S;
            Transform body = Rig.transform.parent != null ? Rig.transform.parent : Rig.transform;

            // ---- locomotion state from the root's real motion
            Vector3 p = transform.position;
            Vector3 vel = hasLast ? (p - lastPos) / dt : Vector3.zero;
            lastPos = p; hasLast = true;
            vel.y = 0f;
            if (vel.sqrMagnitude > 15f * 15f) vel = Vector3.zero; // teleport
            bool dead = Fighter != null && Fighter.State == FighterState.Dead;
            Vector3 local = PreviewVelocity ?? body.InverseTransformDirection(vel);
            local.y = 0f;
            bool riding = Fighter != null && (Fighter.Mounted != null || Fighter.OnBench) && !dead;
            if (riding) local = Vector3.zero; // the horse does the running
            bool onLadder = Fighter != null && Fighter.OnLadder && !dead && !Fighter.Ragdolled;
            if (onLadder) local = Vector3.zero; // hands and feet do the climbing
            float speed = dead ? 0f : local.magnitude;
            moveBlend = Mathf.MoveTowards(moveBlend, Mathf.Clamp01(speed / 1.2f), dt * 4f);
            if (speed > 0.2f) moveDir = Vector3.Slerp(moveDir, local / speed, 1f - Mathf.Exp(-12f * dt)).normalized;
            float run = Mathf.Clamp01(speed / 5f);
            float cycle = Mathf.Lerp(1.1f, 2.1f, run) * S;
            phase = Mathf.Repeat(phase + Mathf.PI * 2f * speed * dt / cycle, Mathf.PI * 2f);

            // ---- reset to rest
            long tr0 = Gladiator.Core.FramePerf.Begin();
            // the clips write every joint's rotation themselves, and the joints' offsets only change in a rag doll
            if (!UsingClips || bonesMoved)
            {
                for (int i = 0; i < SK.Count; i++) b[i].SetLocalPositionAndRotation(restLocal[i], Quaternion.identity);
                bonesMoved = false;
            }
            Gladiator.Core.FramePerf.End(Gladiator.Core.FramePerf.Slot.PReset, tr0);

            // Turning on the spot: feed small sideways steps into the locomotion blend.
            float yaw = body.eulerAngles.y;
            if (hasYaw) yawRate = Mathf.Lerp(yawRate, Mathf.DeltaAngle(lastYaw, yaw) / dt, 1f - Mathf.Exp(-10f * dt));
            lastYaw = yaw; hasYaw = true;
            if (!dead && !riding && PreviewVelocity == null && local.magnitude < 0.6f && Mathf.Abs(yawRate) > 45f)
                local += new Vector3(Mathf.Sign(yawRate) * Mathf.Clamp01((Mathf.Abs(yawRate) - 45f) / 200f) * 1.4f, 0f, 0f);

            if (UsingClips)
            {
                long tc0 = Gladiator.Core.FramePerf.Begin();
                PoseFromClips(dead ? Vector3.zero : local, dt, body);
                if (!dead) StraightenBack(body);
                StandAtEase(body, dt, dead, riding, onLadder);
                if (riding) PoseRider(body);
                else if (!dead && Fighter != null && Fighter.DismountAnim < 1f) PoseGettingOff(body);
                if (onLadder) PoseClimber(body);
                Gladiator.Core.FramePerf.End(Gladiator.Core.FramePerf.Slot.PClips, tc0);
                long th0 = Gladiator.Core.FramePerf.Begin();
                PoseHead(body, dt, dead);
                Gladiator.Core.FramePerf.End(Gladiator.Core.FramePerf.Slot.PHead, th0);
                if (CombatDriven)
                {
                    long tp0 = Gladiator.Core.FramePerf.Begin();
                    shield = Fighter != null && Fighter.EquippedShield != null ? Fighter.EquippedShield.Pivot : null;
                    AttachProps(body);
                    if (riding && Reins) RiderReins(body);
                    Gladiator.Core.FramePerf.End(Gladiator.Core.FramePerf.Slot.PProps, tp0);
                }
                else
                {
                    RestoreSocket();
                    PoseArms(body, dt, dead, true);
                    if (!dead) RelaxHands(body);
                }
                if (onLadder) ClimberHands(body);
                return;
            }

            // ---- hips and spine
            float bob = 0.012f * S + moveBlend * (0.02f + 0.02f * run) * S * Mathf.Abs(Mathf.Sin(phase));
            b[SK.Hips].localPosition = restLocal[SK.Hips] + Vector3.down * bob;
            float twist = moveBlend * 7f * Mathf.Sin(phase) * Mathf.Sign(Vector3.Dot(moveDir, Vector3.forward) + 0.01f);
            float lean = moveBlend * run * 9f;
            float breath = Mathf.Sin(time * 1.7f) * 1.3f;
            b[SK.Hips].localRotation = Quaternion.Euler(0, -twist * 0.6f, 0);
            b[SK.Spine2].localRotation = Quaternion.Euler(lean * 0.5f, twist * 0.7f, 0);
            b[SK.Chest].localRotation = Quaternion.Euler(lean * 0.5f + breath, twist * 0.5f, 0);
            b[SK.Neck1].localRotation = Quaternion.Euler(-lean * 0.6f - breath * 0.5f, 0, 0);
            b[SK.Head].localRotation = Quaternion.Euler(-lean * 0.3f, 0, 0);

            // ---- legs (IK to procedural foot targets in body space)
            float stride = Mathf.Lerp(0.2f, 0.42f, run) * S * moveBlend;
            for (int side = -1; side <= 1; side += 2)
            {
                int leg = side < 0 ? SK.LeftLeg : SK.RightLeg;
                float ph = phase + (side < 0 ? 0f : Mathf.PI);
                float swing = Mathf.Sin(ph), lift = Mathf.Max(0f, Mathf.Cos(ph));
                Vector3 ankle = M.Joints[leg + 2];
                Vector3 target = ankle + moveDir * (stride * swing) + Vector3.up * (lift * moveBlend * (0.07f + 0.06f * run) * S);
                TwoBone(b[leg], b[leg + 1], b[leg + 2], M.Joints[leg], M.Joints[leg + 1], M.Joints[leg + 2],
                    body.TransformPoint(target), body.TransformDirection(new Vector3(side * 0.1f, 0, 1f)), Vector3.down, Vector3.forward);
                float pitch = -swing * 12f * moveBlend + lift * moveBlend * 10f;
                b[leg + 2].rotation = body.rotation * Quaternion.Euler(pitch, 0, 0);
            }

            if (riding) PoseRider(body);
            PoseArms(body, dt, dead, false);
        }

        /// <summary>The pelvis over the feet standing: how high the rider's seat is (for the saddle).</summary>
        public float HipHeight => Rig != null && Rig.Bones != null ? Rig.Bones[SK.Hips].position.y - (Fighter != null ? Fighter.transform.position.y : transform.position.y) : 0.95f;

        /// <summary>Astride: the thighs out round the horse's barrel, the knees forward, the feet hanging down its
        /// flanks; at a gallop the seat rises and falls with the stride.</summary>
        void PoseRider(Transform body)
        {
            var b = Rig.Bones;
            var M = Rig.Metrics;
            float S = M.S;
            if (Fighter.MountAnim < 1f) { PoseMounting(body); return; }
            var h = Fighter.Mounted;
            if (Fighter.OnBench || (h != null && h.Wagon))
            {
                // on a wagon's bench: sat up, the thighs forward, the shins down to the footboard; the ruts shake him a little
                float benchSp = h != null ? h.Speed : Fighter.BenchSpeed;
                ridePhase += poseDt * benchSp * 0.9f;
                b[SK.Hips].position += body.up * (Mathf.Abs(Mathf.Sin(ridePhase * Mathf.PI)) * 0.012f * Mathf.Clamp01(benchSp / 3f) * S);
                for (int side = -1; side <= 1; side += 2)
                {
                    int leg = side < 0 ? SK.LeftLeg : SK.RightLeg;
                    Vector3 hip = b[leg].position;
                    Vector3 target = hip + body.forward * (0.44f * S) - body.up * (0.5f * S) + body.right * (side * 0.05f * S);
                    TwoBone(b[leg], b[leg + 1], b[leg + 2], M.Joints[leg], M.Joints[leg + 1], M.Joints[leg + 2],
                        target, body.TransformDirection(new Vector3(side * 0.1f, 0.3f, 1f)), Vector3.down, Vector3.forward);
                    b[leg + 2].rotation = body.rotation * Quaternion.Euler(0f, side * -6f, 0f);
                }
                return;
            }
            float sp = h != null ? h.Speed : 0f;
            float gallop = Mathf.Clamp01((sp - 3f) / 5f), flat = Mathf.Clamp01((sp - Gladiator.Combat.Fighter.GallopSpeed) / 3f);
            ridePhase += poseDt * sp * 0.55f;
            // at a gallop he rises in the stirrups and his seat follows the horse's bound (higher, and sharper, flat out)
            float bound = Mathf.Abs(Mathf.Sin(ridePhase * Mathf.PI));
            b[SK.Hips].position += body.up * ((bound * (0.015f + 0.05f * gallop + 0.02f * flat) + 0.05f * gallop) * S) + body.forward * (0.06f * gallop * S);
            // leaning into the gallop (down over the neck, flat out)
            if (gallop > 0.01f) b[SK.Spine2].rotation = Quaternion.AngleAxis((14f + 6f * Mathf.Sin(ridePhase * Mathf.PI * 2f) * gallop) * gallop + 14f * flat, body.right) * b[SK.Spine2].rotation;
            for (int side = -1; side <= 1; side += 2)
            {
                int leg = side < 0 ? SK.LeftLeg : SK.RightLeg;
                Vector3 hip = b[leg].position;
                Vector3 target = hip + body.right * (side * 0.3f * S) - body.up * (0.6f * S) + body.forward * (0.12f * S);
                TwoBone(b[leg], b[leg + 1], b[leg + 2], M.Joints[leg], M.Joints[leg + 1], M.Joints[leg + 2],
                    target, body.TransformDirection(new Vector3(side * 0.7f, 0f, 1f)), Vector3.down, Vector3.forward);
                b[leg + 2].rotation = body.rotation * Quaternion.Euler(10f, side * -12f, 0f);
            }
        }
        float ridePhase;

        static float Smooth(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }

        /// <summary>Getting on (the body is in the saddle already, the pose takes it from beside the horse): the near foot
        /// into the stirrup, a spring up, the far leg swung over the rump, down astride.</summary>
        void PoseMounting(Transform body)
        {
            var b = Rig.Bones; var M = Rig.Metrics; float S = M.S;
            float k = Fighter.MountAnim, u = Smooth((k - 0.3f) / 0.7f);
            int near = Fighter.MountSide;
            Vector3 sd = body.right * near, up = body.up, fw = body.forward;
            Vector3 seatHip = b[SK.Hips].position;
            Vector3 standHip = seatHip + sd * 0.85f - up * Fighter.RideLift;
            // the hips: standing beside, then up in an arc and over into the saddle
            Vector3 off = (standHip - seatHip) * (1f - u) + up * (0.32f * Mathf.Sin(u * Mathf.PI) * S) + up * (0.06f * Smooth(k / 0.3f) * (1f - u) * S);
            b[SK.Hips].position += off;
            // bent over the horse as he springs
            b[SK.Spine2].rotation = Quaternion.AngleAxis(24f * Mathf.Sin(u * Mathf.PI), fw) * Quaternion.AngleAxis(-near * 0f, up) * Quaternion.AngleAxis(18f * Mathf.Sin(u * Mathf.PI), body.right) * b[SK.Spine2].rotation;
            float legLen = 0.86f * S;
            for (int side = -1; side <= 1; side += 2)
            {
                int leg = side < 0 ? SK.LeftLeg : SK.RightLeg;
                Vector3 hip = b[leg].position;
                Vector3 astride = hip + body.right * (side * 0.3f * S) - up * (0.6f * S) + fw * (0.12f * S);
                Vector3 target;
                if (side == near)
                {
                    // the near foot: off the ground into the stirrup, and there till he sits
                    Vector3 ground = standHip + body.right * (side * 0.1f * S) - up * legLen;
                    Vector3 stirrup = seatHip + body.right * (side * 0.32f * S) - up * (0.62f * S) + fw * (0.1f * S);
                    float a = Smooth(k / 0.3f);
                    target = k < 0.3f ? Vector3.Lerp(ground, stirrup, a) + up * (0.12f * Mathf.Sin(a * Mathf.PI) * S) : Vector3.Lerp(stirrup, astride, u);
                }
                else
                {
                    // the far leg: stands, then swings high over the rump to the other flank
                    Vector3 ground = standHip - body.right * (near * 0.12f * S) - up * legLen;
                    float sw = Mathf.Sin(u * Mathf.PI);
                    target = Vector3.Lerp(ground, astride, u) + up * (0.55f * sw * S) - fw * (0.4f * sw * S);
                }
                TwoBone(b[leg], b[leg + 1], b[leg + 2], M.Joints[leg], M.Joints[leg + 1], M.Joints[leg + 2],
                    target, body.TransformDirection(new Vector3(side * 0.7f, 0f, 1f)), Vector3.down, Vector3.forward);
                b[leg + 2].rotation = body.rotation * Quaternion.Euler(10f * u, side * -12f * u, 0f);
            }
        }

        /// <summary>Getting off (the body stands on the ground already, the pose brings it down from the saddle): the leg
        /// on the horse's side swung back over it, a drop, the knees taking it. Leaping off a running horse: only the
        /// fall from the saddle into the roll.</summary>
        void PoseGettingOff(Transform body)
        {
            var b = Rig.Bones; var M = Rig.Metrics; float S = M.S;
            float k = Fighter.DismountAnim, e = Smooth(k);
            Vector3 from = Fighter.DismountFrom;
            Vector3 up = body.up;
            if (Fighter.DismountLeap) { b[SK.Hips].position += from * (1f - e); return; }
            Vector3 toHorse = from; toHorse.y = 0f; toHorse = toHorse.sqrMagnitude > 1e-4f ? toHorse.normalized : -body.right;
            // the clip's feet, where they will be when he stands
            Vector3 lf = b[SK.LeftFoot].position, rf = b[SK.RightFoot].position;
            b[SK.Hips].position += from * (1f - e) + up * (0.1f * Mathf.Sin(e * Mathf.PI) * S) - up * (0.08f * Mathf.Sin(Mathf.Clamp01((k - 0.6f) / 0.4f) * Mathf.PI) * S);
            int farSide = Vector3.Dot(toHorse, body.right) >= 0f ? 1 : -1;
            for (int side = -1; side <= 1; side += 2)
            {
                int leg = side < 0 ? SK.LeftLeg : SK.RightLeg;
                Vector3 hip = b[leg].position, clip = side < 0 ? lf : rf;
                Vector3 pose = side == farSide
                    ? hip + toHorse * (0.4f * S) - up * (0.35f * S) + up * (0.25f * Mathf.Sin(Mathf.Clamp01(k / 0.5f) * Mathf.PI) * S)  // swung over the horse
                    : hip - up * (0.82f * S) + toHorse * (0.05f * S);                                                                   // reaching for the ground
                float back = Smooth((k - 0.45f) / 0.55f);
                Vector3 target = Vector3.Lerp(pose, clip, back);
                TwoBone(b[leg], b[leg + 1], b[leg + 2], M.Joints[leg], M.Joints[leg + 1], M.Joints[leg + 2],
                    target, body.TransformDirection(new Vector3(side * 0.2f, 0f, 1f)), Vector3.down, Vector3.forward);
            }
        }

        /// <summary>In the saddle with no weapon in hand: both hands on the reins over the withers, going with the
        /// horse's head at a gallop.</summary>
        void RiderReins(Transform body)
        {
            var b = Rig.Bones; var M = Rig.Metrics; float S = M.S;
            float sp = Fighter.Mounted != null ? Fighter.Mounted.Speed : 0f, gallop = Mathf.Clamp01((sp - 3f) / 5f);
            Vector3 hips = b[SK.Hips].position;
            Vector3 c = hips + body.forward * ((0.4f + 0.06f * gallop * Mathf.Sin(ridePhase * Mathf.PI * 2f)) * S) + body.up * ((0.2f - 0.05f * gallop) * S);
            bool shieldArm = Fighter.EquippedShield != null; // the shield on the left arm: the right hand alone holds the reins
            if (!shieldArm)
                TwoBone(b[SK.LeftArm], b[SK.LeftForeArm], b[SK.LeftHand], M.Joints[SK.LeftArm], M.Joints[SK.LeftForeArm], M.Joints[SK.LeftHand],
                    c - body.right * (0.11f * S), body.TransformDirection(new Vector3(-0.6f, -0.6f, -0.3f)), Vector3.left, Vector3.back);
            TwoBone(b[SK.RightArm], b[SK.RightForeArm], b[SK.RightHand], M.Joints[SK.RightArm], M.Joints[SK.RightForeArm], M.Joints[SK.RightHand],
                c + body.right * (0.11f * S), body.TransformDirection(new Vector3(0.6f, -0.6f, -0.3f)), Vector3.right, Vector3.back);
            if (!shieldArm) b[SK.LeftHand].rotation = body.rotation * Quaternion.Euler(0f, 0f, -80f);
            b[SK.RightHand].rotation = body.rotation * Quaternion.Euler(0f, 0f, 80f);
        }
        bool Reins => Fighter != null && (Fighter.Mounted != null || Fighter.OnBench) && !Fighter.Pillion && Fighter.MountAnim >= 1f && Fighter.State == FighterState.Idle
                      && (Fighter.CurrentWeapon == null || Fighter.Sheathed) && !Fighter.TorchOn;

        // ---- on a ladder: the body leans along it, the hands take the rungs over the head and the feet the rungs
        // below, the left hand with the right foot and then the other pair, each holding its rung while the body
        // rises past it and then reaching for the next but one (the ladder's rungs: 0.4 m up, then every 0.45 m)
        const float RungFirst = 0.4f, RungGap = 0.45f;

        /// <summary>Where along the ladder a hand or foot is: held on a rung half of each two-rung cycle, moving up the other half.
        /// <paramref name="reach"/>: how far above the feet it sits on average; <paramref name="offset"/>: its share of the cycle.</summary>
        static float RungHold(float dist, float reach, float offset, out float moving)
        {
            const float cyc = RungGap * 2f;
            float x = dist / cyc + offset;
            float n = Mathf.Floor(x), f = x - n;
            float c = reach - cyc * offset + RungGap * 0.5f;
            c = RungFirst + RungGap * Mathf.Round((c - RungFirst) / RungGap); // on a rung
            float held = c + cyc * n;
            moving = 0f;
            if (f < 0.5f) return Mathf.Max(0f, held);
            float k = (f - 0.5f) * 2f;
            moving = Mathf.Sin(k * Mathf.PI);
            k = k * k * (3f - 2f * k);
            return Mathf.Max(0f, held + cyc * k);
        }

        Vector3 Rung(float along, float side, float moving, float off)
        {
            Vector3 right = Vector3.Cross(Fighter.LadderOut, Fighter.LadderUp);
            return Fighter.LadderFoot + Fighter.LadderUp * along + right * side + Fighter.LadderOut * (off + moving * 0.12f);
        }

        void PoseClimber(Transform body)
        {
            var b = Rig.Bones;
            var M = Rig.Metrics;
            float S = M.S;
            Vector3 feet = Fighter.transform.position;
            // the whole body along the ladder
            Quaternion lean = Quaternion.FromToRotation(Vector3.up, Fighter.LadderUp);
            b[SK.Hips].SetPositionAndRotation(feet + lean * (b[SK.Hips].position - feet), lean * b[SK.Hips].rotation);
            Vector3 right = Vector3.Cross(Fighter.LadderOut, Fighter.LadderUp);
            for (int side = -1; side <= 1; side += 2)
            {
                int leg = side < 0 ? SK.LeftLeg : SK.RightLeg;
                float along = RungHold(Fighter.LadderDist, 0.2f * S, side > 0 ? 0f : 0.5f, out float mv);
                Vector3 target = Rung(along, side * 0.13f * S, mv, 0.05f);
                TwoBone(b[leg], b[leg + 1], b[leg + 2], M.Joints[leg], M.Joints[leg + 1], M.Joints[leg + 2],
                    target, -Fighter.LadderOut + right * (side * 0.25f), Vector3.down, Vector3.forward);
                b[leg + 2].rotation = lean * body.rotation * Quaternion.Euler(-20f, 0f, 0f);
            }
        }

        void ClimberHands(Transform body)
        {
            float S = Rig.Metrics.S;
            Vector3 right = Vector3.Cross(Fighter.LadderOut, Fighter.LadderUp);
            for (int side = -1; side <= 1; side += 2)
            {
                float along = RungHold(Fighter.LadderDist, 1.7f * S, side < 0 ? 0f : 0.5f, out float mv);
                Vector3 target = Rung(along, side * 0.22f * S, mv, 0.04f);
                ReachArm(side > 0, target, right * (side * 0.8f) - Fighter.LadderUp * 0.6f + Fighter.LadderOut * 0.3f, 1f);
            }
        }

        static bool IsUpper(int i) => i >= SK.Spine1 && i < SK.LeftLeg;

        /// <summary>
        /// The motion clips stoop forward; the creator's POSTURA straightens the back (up to 24 degrees spread over
        /// the spine) and the neck gives most of it back so the gaze stays level.
        /// </summary>
        /// <summary>Empty hands at rest hang on from the forearm with the wrist a little bent towards the palm,
        /// instead of the clips' wrists, which turn the hands forward like paddles.</summary>
        void RelaxHands(Transform body)
        {
            var b = Rig.Bones; var M = Rig.Metrics; float S = M.S;
            // the wrists at least this far out from the hips' middle: the hands hang beside the thighs (and outside a
            // tunic's skirt, which flares to clear them) instead of into the cloth
            // (a tunic's skirt: 1.2 times the hips, and never closer than clears the thighs; see SkirtLoft)
            float skirtR = Mathf.Max(M.HipHalf * 1.0f + 0.01f * S, Mathf.Abs(M.Joints[SK.LeftLeg].x) + M.ThighR * 1.08f + 0.045f * S);
            float minX = skirtR + 0.13f * S;   // the hand just beside the hem
            Vector3 hips = body.InverseTransformPoint(b[SK.Hips].position);
            for (int k = 0; k < 2; k++)
            {
                bool left = k == 0;
                if (left && shield != null) continue;
                if (!left && ArmPivot != null && WeaponSocket != null) continue;
                int arm = left ? SK.LeftArm : SK.RightArm;
                Transform hand = b[arm + 2];
                float sx = Mathf.Sign(M.Joints[arm].x);
                Vector3 w = body.InverseTransformPoint(hand.position);
                // and beside the thigh, a little forward of the hips: the rest clip carries the hands behind the hips,
                // where they hide behind a skirt and the arms look pinned back
                float out0 = (w.x - hips.x) * sx;
                // and the arm nearly straight, the elbow only a little bent, so the hand hangs by the thigh
                float zt = Mathf.Lerp(w.z, hips.z + 0.04f * S, 0.85f);
                Vector3 shL = body.InverseTransformPoint(b[arm].position);
                float reach = Vector3.Distance(M.Joints[arm], M.Joints[arm + 1]) + Vector3.Distance(M.Joints[arm + 1], M.Joints[arm + 2]);
                float x = Mathf.Max(out0, minX), dx = hips.x + x * sx - shL.x, dz = zt - shL.z;
                float yt = shL.y - Mathf.Sqrt(Mathf.Max(0f, reach * reach * 0.95f - dx * dx - dz * dz));
                if (out0 < minX || Mathf.Abs(zt - w.z) > 0.005f * S || w.y > yt + 0.005f * S)
                {
                    w.x = hips.x + x * sx;
                    w.z = zt;
                    w.y = Mathf.Min(w.y, yt);
                    TwoBone(b[arm], b[arm + 1], hand, M.Joints[arm], M.Joints[arm + 1], M.Joints[arm + 2],
                        body.TransformPoint(w), body.TransformDirection(new Vector3(0.5f * sx, -0.3f, -1f)),
                        left ? Vector3.left : Vector3.right, Vector3.back);
                }
                // rest: the hand straight on along the forearm, palm down; the wrist flexes a little about the forward axis
                // the forearm turned so the palm faces the thigh, the hand on along it with the wrist a touch bent in
                Vector3 inward = -sx * body.right;
                Vector3 foreDir = hand.position - b[arm + 1].position;
                Vector3 axis = left ? Vector3.left : Vector3.right;
                Aim(b[arm + 1], axis, foreDir, inward, Vector3.down);
                Aim(hand, axis, Quaternion.AngleAxis(-10f * sx, body.forward) * foreDir, inward, Vector3.down);
            }
        }

        void StraightenBack(Transform body)
        {
            var b = Rig.Bones;
            // shoulders: the collarbones swing back (open chest) or forward (closed), the arms go with them
            // (a body on its own skeleton needs no help to stand straight: as the creator starts it, it is as the clips
            // have it, and the sliders go either way from there)
            bool own = Rig.Metrics.Own;
            float sh = (Rig.Metrics.ShoulderBack - (own ? 0.65f : 0.35f)) * 40f;
            if (Mathf.Abs(sh) > 0.1f)
            {
                Vector3 up = body.up;
                b[SK.LeftShoulder].rotation = Quaternion.AngleAxis(-sh, up) * b[SK.LeftShoulder].rotation;
                b[SK.RightShoulder].rotation = Quaternion.AngleAxis(sh, up) * b[SK.RightShoulder].rotation;
            }
            // and drop (or shrug): each collarbone turns its outer end down, up to 15 degrees
            float drop = ((own ? 0.55f : 0.5f) - Rig.Metrics.ShoulderHeight) * 30f;   // (the clips carry them higher than the player's model was made: shrugged)
            if (Mathf.Abs(drop) > 0.1f)
                for (int k = 0; k < 2; k++)
                {
                    Transform s = b[k == 0 ? SK.LeftShoulder : SK.RightShoulder], arm = b[(k == 0 ? SK.LeftShoulder : SK.RightShoulder) + 1];
                    Vector3 dropAxis = Vector3.Cross(arm.position - s.position, -body.up);
                    if (dropAxis.sqrMagnitude > 1e-8f) s.rotation = Quaternion.AngleAxis(drop, dropAxis.normalized) * s.rotation;
                }
            float a = (Rig.Metrics.Posture - (own ? 0.65f : 0f)) * 24f;
            if (Mathf.Abs(a) < 0.1f) return;
            Vector3 axis = body.right;
            b[SK.Spine1].rotation = Quaternion.AngleAxis(-a * 0.35f, axis) * b[SK.Spine1].rotation;
            b[SK.Spine2].rotation = Quaternion.AngleAxis(-a * 0.35f, axis) * b[SK.Spine2].rotation;
            b[SK.Chest].rotation = Quaternion.AngleAxis(-a * 0.3f, axis) * b[SK.Chest].rotation;
            // The gaze gets the 70% back, but from the head nodding forward on an upright neck, not from the neck
            // leaning forward: that carried the head out in front of the chest (a vulture's neck). The neck is also
            // pulled back a little past that (the clips carry the head forward), and the head nods that much more.
            float tuck = a;
            b[SK.Neck1].rotation = Quaternion.AngleAxis(a * 0.3f - tuck, axis) * b[SK.Neck1].rotation;
            b[SK.Head].rotation = Quaternion.AngleAxis(a * 0.4f + tuck, axis) * b[SK.Head].rotation;
        }

        bool CombatDriven => (Fighter != null && !Fighter.ExternalArmControl) || (Fighter == null && PreviewAction != null);

        /// <summary>Creator preview of the combat clips: "guard" or an action clip name, played in a loop. Null = off.</summary>
        public string PreviewAction
        {
            get => previewAction;
            set { if (value != previewAction) { previewTime = 0f; actionWeight = 0f; } previewAction = value; }
        }
        string previewAction;
        float previewTime;
        /// <summary>Test: holds the previewed action clip at this normalized time (null = it plays).</summary>
        public float? PreviewFreeze;

        /// <summary>Layers 2 and 3: guard stance while armed, then the action of the current fighter state.</summary>
        void CombatLayers(ref Vector3 hips, float move, float dt)
        {
            ActionPlaying = null;
            actionShown = null;
            if (!CombatDriven) { guardWeight = 0f; actionWeight = 0f; return; }

            bool armed, dead, crouching = false, fullBody = false, airborne = false;
            MotionClip clip = null;
            float t = 0f;
            if (Fighter == null)
            {
                // Creator preview: guard, plus the chosen action looping with a short pause.
                armed = true; dead = PreviewAction == "death";
                previewTime += dt;
                crouching = PreviewAction == "crouch";
                var pc = PreviewAction == "guard" || crouching ? null : MotionLibrary.Get(PreviewAction);
                if (pc != null)
                {
                    float cycle = pc.Duration + 0.8f;
                    float tt = Mathf.Repeat(previewTime, cycle);
                    if (tt < pc.Duration + 0.4f) { clip = pc; t = Mathf.Min(1f, tt / pc.Duration); }
                    if (PreviewFreeze.HasValue) { clip = pc; t = PreviewFreeze.Value; }
                }
            }
            else
            {
                Fighter.ExternalDeathAnimation = deathClip != null;
                if (!profilesSet) SetTraverseProfiles();
                crouching = Fighter.Crouching;
                FighterState st = Fighter.State;
                if (st != lastState) { stateTime = 0f; lastState = st; }
                stateTime += dt;
                dead = st == FighterState.Dead || st == FighterState.KnockedOut;
                armed = Fighter.WeaponInHand && !dead;
                if (st != FighterState.Blocking && !(Fighter.ShieldThrust && Fighter.IsAttacking)) thrustGuard = false;
                switch (st)
                {
                    case FighterState.Windup:
                    case FighterState.Active:
                    case FighterState.Recovery:
                    {
                        if (Fighter.ShieldThrust && Fighter.WeaponInHand && blockClip != null)
                        {
                            // over the shield: the body keeps the guard (shield up), the right arm strikes by IK (AttachProps)
                            clip = Fighter.TwoHanded && block2h != null ? block2h : blockClip;
                            t = clip.Marker(0, 0.45f);
                            thrustGuard = true;
                            break;
                        }
                        bool heavy = Fighter.CurrentAttackType == AttackType.Heavy;
                        clip = AttackClipFor(heavy);
                        if (Fighter.CurrentAttackType == AttackType.Kick && kickClip != null) { clip = kickClip; fullBody = true; }
                        if (clip == null) break;
                        float m0 = clip.Marker(0, 0.33f), m1 = clip.Marker(1, 0.55f), p = Fighter.StatePhase;
                        if (clip == bowShoot && st == FighterState.Windup && Fighter.Charging)
                            t = m0 * Mathf.Clamp01(stateTime / 0.35f); // draw, then hold at full draw while charging
                        else
                            t = st == FighterState.Windup ? m0 * p : st == FighterState.Active ? Mathf.Lerp(m0, m1, p) : Mathf.Lerp(m1, 1f, p);
                        var air = Fighter.AirAttack;
                        if (air != AirAttackKind.None)
                        {
                            fullBody = true;
                            airborne = !Fighter.IsGrounded;
                            // Slam: weapon up while dropping; dive kick: leg out for the whole dive.
                            if (air == AirAttackKind.Slam && st == FighterState.Windup) t = m0 * Mathf.Clamp01(stateTime / 0.15f);
                            if (air == AirAttackKind.DiveKick && st == FighterState.Active) t = Mathf.Lerp(m0, m1, Mathf.Clamp01(stateTime / 0.1f));
                        }
                        break;
                    }
                    case FighterState.Blocking:
                        clip = Fighter.TwoHanded && !Fighter.ActiveStats.IsBow && block2h != null ? block2h : blockClip;
                        if (thrustGuard && stateTime < 0.15f) stateTime = 0.15f; // back from a thrust over the shield: it never came down
                        thrustGuard = false;
                        if (clip != null)
                        {
                            float m0 = clip.Marker(0, 0.45f);
                            t = stateTime < 0.15f ? m0 * stateTime / 0.15f : Mathf.Min(1f, m0 + (stateTime - 0.15f) / clip.Duration);
                        }
                        break;
                    case FighterState.Stagger:
                        clip = staggerClip;
                        t = Fighter.StatePhase;
                        break;
                    case FighterState.Taunt:
                        switch (Fighter.TauntKind)
                        {
                            case 0: clip = tauntChest; break;
                            case 1: clip = tauntBeckon; break;
                            case 3: clip = waveClip; break;
                            case 4: clip = bowGestureClip; break;
                            case 5: clip = noClip; break;
                            default: clip = cheerClip; break;
                        }
                        t = Fighter.StatePhase;
                        fullBody = true;
                        break;
                    case FighterState.Activity:
                    {
                        // Sit down / lie down... ("in" clip), hold the loop, get up = the "in" clip backwards.
                        fullBody = true;
                        int k = Fighter.ActivityKind;
                        if (actIn == null || actIn[k] == null) break;
                        float inT = Fighter.ActivityInTime;
                        if (Fighter.ActivityLeaving) { clip = actIn[k]; t = 1f - Fighter.StatePhase; }
                        else if ((stateTime < inT && !Fighter.ActivitySkipIn) || actLoop[k] == null) { clip = actIn[k]; t = Mathf.Min(1f, stateTime / inT); }
                        else { clip = actLoop[k]; t = Mathf.Repeat(Mathf.Max(0f, stateTime - (Fighter.ActivitySkipIn ? 0f : inT)) / actLoop[k].Duration, 1f); }
                        break;
                    }
                    case FighterState.Stunned:
                        // Knocked back first (stagger), then the dazed sway.
                        fullBody = true;
                        if (stateTime < 0.3f && staggerClip != null) { clip = staggerClip; t = stateTime / 0.3f * 0.45f; }
                        else if (stunnedClip != null) { clip = stunnedClip; t = Mathf.Repeat((stateTime - 0.3f) / stunnedClip.Duration, 1f); }
                        break;
                    case FighterState.KnockedOut: // only without a rag doll: the canned fall
                    case FighterState.Dead:
                        clip = deathClip;
                        t = Mathf.Min(1f, stateTime / (clip != null ? clip.Duration * 0.8f : 1f));
                        break;
                    case FighterState.Dodge:
                        clip = Fighter.DodgeBack ? dodgeBackClip : dodgeClip;
                        t = Fighter.StatePhase * 0.92f;
                        fullBody = true;
                        break;
                    case FighterState.Airborne:
                        airborne = fullBody = true;
                        if (Fighter.Jumped && Fighter.AirTime < 0.55f && jumpClip != null)
                        {
                            clip = jumpClip;
                            float m1 = jumpClip.Marker(1, 0.6f);
                            t = Mathf.Lerp(m1, 1f, Mathf.Clamp01(Fighter.AirTime / 0.3f));
                        }
                        else if (fallClip != null)
                        {
                            clip = fallClip;
                            t = Mathf.Repeat(Fighter.AirTime / fallClip.Duration, 1f);
                        }
                        break;
                    case FighterState.Landing:
                        clip = landClip;
                        fullBody = true;
                        if (clip != null)
                        {
                            float m0 = clip.Marker(0, 0.4f);
                            t = Mathf.Lerp(m0 * 0.75f, Fighter.LastFallHeight > 1.3f ? 1f : m0 + 0.2f, Fighter.StatePhase);
                        }
                        break;
                    case FighterState.Traverse:
                        clip = Fighter.CurrentTraverse == TraverseKind.Vault ? vaultClip : climbClip;
                        t = Fighter.StatePhase;
                        fullBody = true;
                        break;
                }
            }

            // Guard: armed fighters keep the sword ready, and the stance when standing still.
            var gclip = GuardClipFor();
            if (gclip != guardCurrent && guardCurrent != null && guardWeight > 0.5f) guardWeight = 0.5f; // grip change: blend in
            guardCurrent = gclip;
            guardWeight = Mathf.MoveTowards(guardWeight, armed && gclip != null ? 1f : 0f, dt * 4f);
            if (guardWeight > 1e-3f && gclip != null)
            {
                guardTime = Mathf.Repeat(guardTime + dt / gclip.Duration, 1f);
                gclip.Sample(guardTime, layer, out Vector3 gh);
                for (int i = 0; i < SK.Count; i++)
                {
                    if (i == SK.Hips) continue;
                    float w = guardWeight * (IsUpper(i) ? 0.85f : 0.9f * (1f - move));
                    if (i == SK.Head || i == SK.Neck1 || i == SK.Neck2) w *= 0.5f;
                    Mix(i, layer[i], w);
                }
                float hw = guardWeight * (1f - move);
                hips = Vector3.Lerp(hips, new Vector3(hips.x, gh.y, hips.z), hw);
                blend[SK.Hips] = Quaternion.Slerp(blend[SK.Hips], layer[SK.Hips], hw * 0.8f);
            }

            // Crouch: low stance (idle) blended with a crouched walk by the ground speed.
            crouchWeight = Mathf.MoveTowards(crouchWeight, crouching && crouchClip != null ? 1f : 0f, dt * 7f);
            if (crouchWeight > 1e-3f)
            {
                float sp = smoothVel.magnitude;
                float walkW = crouchWalkClip != null ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((sp - 0.1f) / 0.6f)) : 0f;
                crouchTime = Mathf.Repeat(crouchTime + dt / crouchClip.Duration, 1f);
                crouchClip.Sample(crouchTime, layer, out Vector3 ch);
                if (walkW > 1e-3f)
                {
                    float rate = Mathf.Clamp(sp / Mathf.Max(0.3f, crouchWalkClip.Speed * hipsScale), 0.4f, 1.8f);
                    crouchWalkTime = Mathf.Repeat(crouchWalkTime + rate * dt / crouchWalkClip.Duration, 1f);
                    crouchWalkClip.Sample(crouchWalkTime, sample, out Vector3 cwh);
                    for (int i = 0; i < SK.Count; i++)
                    {
                        if (IsUpper(i)) continue; // keep the guard arms of the crouch pose
                        Quaternion q = sample[i];
                        if (Quaternion.Dot(layer[i], q) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                        layer[i] = Quaternion.Slerp(layer[i], q, walkW);
                    }
                    ch = Vector3.Lerp(ch, cwh, walkW);
                }
                for (int i = 0; i < SK.Count; i++) Mix(i, layer[i], crouchWeight);
                hips = Vector3.Lerp(hips, new Vector3(hips.x, ch.y, hips.z), crouchWeight);
            }

            // Dodge roll spin, between the dive and the rise keys.
            rollAngle = 0f;
            if (clip != null && clip == dodgeClip)
            {
                float a = clip.Marker(0, 0.25f), c = clip.Marker(2, 0.75f);
                float k = Mathf.Clamp01((t - a * 0.8f) / Mathf.Max(0.05f, c - a * 0.8f));
                rollAngle = 360f * k * k * (3f - 2f * k);
            }

            // Action
            if (clip != null) { lastAction = clip; lastActionT = t; }
            float target = clip != null ? 1f : 0f;
            actionWeight = Mathf.MoveTowards(actionWeight, target, dt * (target > actionWeight ? 14f : 6f));
            bool swinging = armed && clip != null && (clip == swordLight || clip == swordHeavy || clip == dualHeavy);
            bool spear1h = Fighter != null && Fighter.WeaponInHand && Fighter.ActiveStats.Style == WeaponStyle.Spear && !Fighter.TwoHanded;
            bladeAlign = Mathf.MoveTowards(bladeAlign, spear1h ? 1f : swinging ? 0.6f : 0f, dt * 5f);
            leftBladeAlign = Mathf.MoveTowards(leftBladeAlign, armed && clip != null && (clip == dualLeft || clip == dualHeavy) ? 0.6f : 0f, dt * 5f);
            if (actionWeight <= 1e-3f || lastAction == null) return;
            if (clip == null) { clip = lastAction; t = lastActionT; } // fading out: hold the last frame

            ActionPlaying = clip.name;
            actionShown = clip;
            clip.Sample(clip.loop ? t : Mathf.Min(t, 0.999f), layer, out Vector3 ah);
            if (airborne) ah.y = Mathf.Min(ah.y, hips.y); // the jump arc is real; the clip must not add to it
            bool full = dead || fullBody || move < 0.3f;
            for (int i = 0; i < SK.Count; i++)
            {
                float w = actionWeight * (IsUpper(i) || full ? 1f : 0.35f);
                if (!dead && (i == SK.Head || i == SK.Neck2)) w *= 0.6f;
                Mix(i, layer[i], w);
            }
            float hwa = actionWeight * (full ? 1f : 0.3f);
            hips = Vector3.Lerp(hips, ah, hwa);
        }

        /// <summary>Guard stance for what the fighter holds.</summary>
        MotionClip GuardClipFor()
        {
            if (Fighter == null || !Fighter.WeaponInHand) return guardClip;
            var w = Fighter.ActiveStats;
            if (w.IsBow) return bowGuard ?? guardClip;
            if (Fighter.TwoHanded) return w.Style == WeaponStyle.Spear ? (spearGuard2 ?? guardClip) : (guard2h ?? guardClip);
            return guardClip;
        }

        /// <summary>Attack clip for the weapon style, the grip and (two weapons) the hand.</summary>
        MotionClip AttackClipFor(bool heavy)
        {
            if (!Fighter.WeaponInHand) return heavy ? attackHeavy : attackLight;
            var w = Fighter.ActiveStats;
            // sword and spear: the light blows chained are a combo of three different blows (Fighter.ComboStep)
            if (!heavy && Fighter.ComboStep > 0 && Fighter.ComboWeapon)
            {
                bool fin = Fighter.ComboStep == 2;
                MotionClip cc = w.Shape == WeaponShape.Sword ? (fin ? attackHeavy : attackLight)          // a backhand cut, then a cut down from over the shoulder
                              : Fighter.TwoHanded ? (fin ? spear2Heavy : trident2Light)                  // a jab from the hip, then the heavy thrust
                              : (fin ? spearHeavy : tridentHeavy);                                      // a rising thrust, then the overhand thrust stepping in
                if (cc != null) return cc;
            }
            switch (w.Style)
            {
                case WeaponStyle.Bow: return bowShoot ?? swordLight;
                case WeaponStyle.Heavy2H: return (heavy ? h2Heavy : h2Light) ?? (heavy ? swordHeavy : swordLight);
                case WeaponStyle.Spear:
                    // the trident has its own blows: two quick jabs, a plunge from above, a rip upwards with one hand
                    if (w.Shape == WeaponShape.Trident)
                    {
                        var tc = Fighter.TwoHanded ? (heavy ? trident2Heavy : trident2Light) : (heavy ? tridentHeavy : null);
                        if (tc != null) return tc;
                    }
                    if (Fighter.TwoHanded) return (heavy ? spear2Heavy : spear2Light) ?? (heavy ? swordHeavy : swordLight);
                    return (heavy ? spearHeavy : spearLight) ?? (heavy ? swordHeavy : swordLight);
                case WeaponStyle.Dagger:
                    if (Fighter.DualWielding && Fighter.AttackHand == 1 && dualLeft != null) return dualLeft;
                    return heavy ? swordHeavy : attackLight; // quick jabs, overhand stab
            }
            if (Fighter.DualWielding)
            {
                if (Fighter.AttackHand == 1 && dualLeft != null) return dualLeft;
                if (Fighter.AttackHand == 2 && dualHeavy != null) return dualHeavy;
            }
            return heavy ? swordHeavy : swordLight;
        }

        /// <summary>Gives the Fighter the vault/climb paths from the clips' contact keys, scaled to this body.</summary>
        void SetTraverseProfiles()
        {
            profilesSet = true;
            TraverseProfile Make(MotionClip c, float rate)
            {
                if (c == null || c.contactY == null || c.markers == null || c.contactY.Length != c.markers.Length) return null;
                var p = new TraverseProfile
                {
                    Duration = c.Duration / rate,
                    Times = (float[])c.markers.Clone(),
                    ContactY = new float[c.contactY.Length],
                    ContactFwd = new float[c.contactY.Length],
                };
                for (int k = 0; k < c.contactY.Length; k++)
                {
                    p.ContactY[k] = c.contactY[k] < 0f ? -1f : c.contactY[k] * hipsScale;
                    p.ContactFwd[k] = c.contactFwd[k] * hipsScale;
                }
                return p;
            }
            Fighter.VaultProfile = Make(vaultClip, VaultRate);
            Fighter.ClimbProfile = Make(climbClip, ClimbRate);
        }

        void Mix(int i, Quaternion q, float w)
        {
            if (w <= 0f) return;
            if (Quaternion.Dot(blend[i], q) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            blend[i] = Quaternion.Slerp(blend[i], q, w);
        }

        /// <summary>The wrist turned so that the closed hand lies along what it holds (as far as a wrist turns).</summary>
        void TurnHand(int hand, Vector3 along)
        {
            Transform h = Rig.Bones[hand]; Vector3 z = h.rotation * Vector3.forward;
            if (Vector3.Dot(z, along) < 0f) along = -along;
            h.rotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(z, along), 45f) * h.rotation;
        }

        Vector3 GripPoint(int hand, int fingers) => Rig.GripOut != Vector3.zero ? Rig.GripPoint(hand == SK.LeftHand) : Vector3.Lerp(Rig.Bones[hand].position, Rig.Bones[fingers].position, 0.45f);

        /// <summary>
        /// After the body is posed: weapons into the hands, shield on the forearm or the back, bow and arrow.
        /// Two-handed weapons are aimed from one hand to the other (axes/greatswords: left hand below the right;
        /// spears: left hand in front), so the clips' grips decide where the weapon points.
        /// </summary>
        float guardBlend, overheadBlend;

        float carryBlend, torchBlend, overBlend, hugBlend, haulBlend;
        bool thrustGuard;
        Gladiator.Combat.WeaponSwap swap;
        bool swapLooked;

        void AttachProps(Transform body)
        {
            var b = Rig.Bones;
            float S = Rig.Metrics.S;
            bool thrusting = Fighter != null && Fighter.ShieldThrust && Fighter.IsAttacking && Fighter.WeaponInHand;
            // a one-handed spear's blows (not the kick, not the trident's rip upwards) are thrusts at the chest: the hand
            // draws back by the shoulder and drives forward, the point at the enemy's chest, not lifted over his head
            bool spearThrust = Fighter != null && !thrusting && Fighter.IsAttacking && Fighter.WeaponInHand && !Fighter.TwoHanded
                               && Fighter.ActiveStats.Style == WeaponStyle.Spear && Fighter.CurrentAttackType != AttackType.Kick
                               && !(Fighter.ActiveStats.Shape == WeaponShape.Trident && Fighter.CurrentAttackType == AttackType.Heavy)
                               && Fighter.AirAttack == AirAttackKind.None;
            thrusting |= spearThrust;
            // 0..1 while the fighter holds a guard up (smoothed): the blade stands up, the shield comes in front
            bool guarding = Fighter != null && (Fighter.State == FighterState.Blocking || thrusting);
            guardBlend = Mathf.MoveTowards(guardBlend, guarding ? 1f : 0f, poseDt * 9f);
            // a torch: the left hand holds it up in front of the shoulder
            torchBlend = Mathf.MoveTowards(torchBlend, Fighter != null && Fighter.TorchShown ? 1f : 0f, poseDt * 5f);
            if (torchBlend > 0.01f)
            {
                Vector3 sh = b[SK.LeftArm].position;
                ReachArm(false, sh + body.forward * 0.36f * S - body.right * 0.08f * S - body.up * 0.14f * S, -body.right * 0.5f - body.up * 0.9f, torchBlend);
            }
            // arms full: both hands hold the crate or jar carried in front of the chest
            // a fallen body over the right shoulder: the right hand holds it by the legs in front
            var haul = Fighter != null ? Fighter.Hauling : null;
            haulBlend = Mathf.MoveTowards(haulBlend, haul != null ? 1f : 0f, poseDt * 5f);
            if (haulBlend > 0.01f)
            {
                Vector3 rs = b[SK.RightArm].position;
                ReachArm(true, rs + body.forward * 0.3f * S - body.up * 0.24f * S - body.right * 0.04f * S, body.right * 0.7f - body.up * 0.7f, haulBlend); // round the back of his knees
            }
            shoulderBlend = Mathf.MoveTowards(shoulderBlend, ShoulderLoad != null && ShoulderLoad.gameObject.activeSelf ? 1f : 0f, poseDt * 4f);
            if (ShoulderLoad != null && shoulderBlend > 0.01f) ShoulderJar(body, shoulderBlend);
            var load = Fighter != null ? Fighter.Carried : null;
            carryBlend = Mathf.MoveTowards(carryBlend, load != null ? 1f : 0f, poseDt * 6f);
            if (load != null && carryBlend > 0.01f)
            {
                ReachArm(true, load.GripPoint(true), body.right * 0.8f - body.up * 0.5f - body.forward * 0.2f, carryBlend);
                ReachArm(false, load.GripPoint(false), -body.right * 0.8f - body.up * 0.5f - body.forward * 0.2f, carryBlend);
            }
            // a statue or a head held in both arms
            var hug = Fighter != null && load == null ? Fighter.Hug : null;
            hugBlend = Mathf.MoveTowards(hugBlend, hug != null ? 1f : 0f, poseDt * 6f);
            if (hug != null && hugBlend > 0.01f)
            {
                ReachArm(true, hug.position + hug.right * Fighter.HugHalf, body.right * 0.8f - body.up * 0.5f - body.forward * 0.2f, hugBlend);
                ReachArm(false, hug.position - hug.right * Fighter.HugHalf, -body.right * 0.8f - body.up * 0.5f - body.forward * 0.2f, hugBlend);
            }
            // putting the weapon away / drawing it: the hand goes to the belt (or over the shoulder) and comes back
            Weapon carried = Fighter != null ? Fighter.CurrentWeapon : null;
            Vector3 sheathPos = default, offPos = default;
            Quaternion sheathRot = Quaternion.identity, offRot = Quaternion.identity;
            if (carried != null)
            {
                SheathPose(carried.Stats, false, out sheathPos, out sheathRot, out bool onBack);
                bool second = Fighter.OffWeapon != null;
                if (second) SheathPose(Fighter.OffWeapon.Stats, true, out offPos, out offRot, out _);
                float ph = Fighter.SheathPhase;
                var fst = Fighter.State;
                if (ph >= 0f && (fst == FighterState.Idle || fst == FighterState.Blocking))
                {
                    float rw = Mathf.Clamp01(Mathf.Sin(ph * Mathf.PI) * 1.4f);
                    rw = rw * rw * (3f - 2f * rw);
                    Vector3 pole = onBack ? body.right * 0.8f + body.up * 0.6f - body.forward * 0.2f
                                          : body.right * 0.8f - body.up * 0.45f - body.forward * 0.35f;
                    ReachArm(true, sheathPos, pole, rw);
                    if (second) ReachArm(false, offPos, -body.right * 0.8f - body.up * 0.45f - body.forward * 0.35f, rw);
                }
            }
            WeaponStats main = Fighter != null && Fighter.WeaponInHand ? Fighter.ActiveStats : null;
            bool bow = main != null && main.IsBow;
            Vector3 rGrip = GripPoint(SK.RightHand, SK.RightHandMiddleEnd), lGrip = GripPoint(SK.LeftHand, SK.LeftHandMiddleEnd);
            bool twoHandGrip = main != null && !bow && Fighter.TwoHanded && (rGrip - lGrip).magnitude < 0.8f * S;

            // The hoplite's grip over the shield: covered with a one-handed spear (and in any thrust over the shield) the
            // right hand rises above the shoulder and the weapon points forward over the rim, a little down, instead of
            // standing up behind the shield. The thrust draws the hand back and drives it forward along that line.
            bool spearGuard = main != null && !bow && !Fighter.TwoHanded && main.Style == WeaponStyle.Spear && Fighter.State == FighterState.Blocking;
            bool over = main != null && !bow && !twoHandGrip && (thrusting || spearGuard);
            overBlend = Mathf.MoveTowards(overBlend, over ? 1f : 0f, poseDt * 10f);
            Vector3 overDir = body.forward;
            bool overOn = overBlend > 1e-3f && main != null && !bow && !twoHandGrip;
            if (overOn)
            {
                Vector3 fw = body.forward, up = body.up, rt = body.right;
                Vector3 sh = b[SK.RightArm].position;
                Vector3 guardHand = sh + (up * 0.13f + fw * 0.12f - rt * 0.02f) * S;
                Vector3 hand = guardHand;
                if (thrusting)
                {
                    float p = Fighter.StatePhase;
                    Vector3 back = sh + (up * 0.15f - fw * 0.1f + rt * 0.02f) * S;
                    Vector3 outP = sh + (up * 0.07f + fw * 0.52f - rt * 0.1f) * S;
                    // the spear's combo (Fighter.ComboStep): the second blow low from the hip at the belly, the third
                    // drawn further back and driven further out at the face
                    int cs = spearThrust && Fighter.ComboWeapon ? Fighter.ComboStep : 0;
                    if (cs == 1) { back = sh + (-up * 0.3f - fw * 0.12f + rt * 0.08f) * S; outP = sh + (-up * 0.2f + fw * 0.55f - rt * 0.06f) * S; }
                    else if (cs == 2) { back = sh + (up * 0.2f - fw * 0.24f + rt * 0.04f) * S; outP = sh + (up * 0.1f + fw * 0.62f - rt * 0.1f) * S; }
                    switch (Fighter.State)
                    {
                        case FighterState.Windup: hand = Vector3.Lerp(guardHand, back, Mathf.SmoothStep(0f, 1f, p)); break;
                        case FighterState.Active: hand = Vector3.Lerp(back, outP, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p * 1.6f))); break;
                        default: hand = Vector3.Lerp(outP, guardHand, Mathf.SmoothStep(0f, 1f, p)); break;
                    }
                }
                ReachArm(true, hand, rt * 0.8f + up * 0.55f - fw * 0.25f, overBlend);
                overDir = (fw - up * 0.1f - rt * 0.05f).normalized;
                if (spearThrust)
                {
                    // at the chest of a man a stride ahead
                    float aimY = Fighter.ComboWeapon ? (Fighter.ComboStep == 1 ? 0.9f : Fighter.ComboStep == 2 ? 1.55f : 1.2f) : 1.2f;   // belly, face
                    Vector3 chest = Fighter.transform.position + Fighter.transform.forward * 1.5f + Vector3.up * aimY;
                    Vector3 d = chest - hand;
                    if (d.sqrMagnitude > 0.01f) overDir = d.normalized;
                }
            }
            if (WeaponSocket != null && twoHandGrip)
            {
                if (!socketSaved) { socketLocalPos = WeaponSocket.localPosition; socketLocalRot = WeaponSocket.localRotation; socketSaved = true; }
                Vector3 dir = main.Style == WeaponStyle.Spear ? lGrip - rGrip : rGrip - lGrip;
                if (dir.sqrMagnitude > 1e-6f)
                {
                    dir.Normalize();
                    Vector3 up = Vector3.ProjectOnPlane(b[SK.RightHand].rotation * Vector3.up, dir);
                    if (up.sqrMagnitude < 1e-4f) up = Vector3.ProjectOnPlane(Vector3.up, dir);
                    if (up.sqrMagnitude < 1e-4f) up = body.right;
                    if (Rig.GripOut != Vector3.zero) { TurnHand(SK.RightHand, dir); TurnHand(SK.LeftHand, dir); rGrip = Rig.GripPoint(false); }
                    WeaponSocket.SetPositionAndRotation(rGrip, Quaternion.LookRotation(dir, up.normalized));
                }
            }
            else if (WeaponSocket != null && !bow)
            {
                if (!socketSaved) { socketLocalPos = WeaponSocket.localPosition; socketLocalRot = WeaponSocket.localRotation; socketSaved = true; }
                Transform hand = b[SK.RightHand];
                // Fist grip: the blade leaves the fist along the thumb side (+Z of the hand at rest).
                // While swinging, the wrist turns the blade towards the forearm line so it carries the arc.
                Quaternion grip = hand.rotation;
                if (bladeAlign > 1e-3f)
                {
                    Vector3 thumb = grip * Vector3.forward;
                    Vector3 fore = (hand.position - b[SK.RightForeArm].position).normalized;
                    grip = Quaternion.FromToRotation(thumb, Vector3.Slerp(thumb, fore, bladeAlign)) * grip;
                }
                if (guardBlend > 1e-3f)
                {
                    // Guard: the blade stands up and leans across the front (up, a little forward and to the left), edge
                    // to the enemy, instead of pointing back at the head as the raw block pose has it.
                    Vector3 blade = (body.up * 1f + body.forward * 0.3f - body.right * 0.45f).normalized;
                    Quaternion up = Quaternion.LookRotation(blade, -body.forward);
                    grip = Quaternion.Slerp(grip, up, guardBlend);
                }
                if (overOn) grip = Quaternion.Slerp(grip, Quaternion.LookRotation(overDir, body.up), overBlend);
                if (Rig.GripOut != Vector3.zero) { TurnHand(SK.RightHand, grip * Vector3.forward); WeaponSocket.SetPositionAndRotation(Rig.GripPoint(false), grip); }
                else WeaponSocket.SetPositionAndRotation(hand.position + hand.rotation * new Vector3(0.07f * S, -0.01f * S, 0f), grip);
            }

            // Left hand: bow, or a second weapon.
            bool drawing = bow && (Fighter.State == FighterState.Windup || (Fighter.State == FighterState.Active && Fighter.StatePhase < 0.5f))
                           && Fighter.CurrentAttackType != AttackType.Kick;
            if (LeftSocket != null && bow)
            {
                Vector3 fwd, up;
                Vector3 fore = (b[SK.LeftHand].position - b[SK.LeftForeArm].position).normalized;
                if (drawing && (lGrip - rGrip).sqrMagnitude > 0.01f)
                {
                    fwd = (lGrip - rGrip).normalized;
                    up = Vector3.ProjectOnPlane(Vector3.up, fwd);
                    up = Quaternion.AngleAxis(-12f, fwd) * (up.sqrMagnitude > 1e-4f ? up.normalized : Vector3.up);
                }
                else
                {
                    Vector3 chestF = b[SK.Chest].rotation * Vector3.forward;
                    fwd = Vector3.ProjectOnPlane(chestF, fore);
                    if (fwd.sqrMagnitude < 1e-4f) fwd = chestF;
                    fwd.Normalize();
                    up = -fore; // limbs along the forearm, bow hanging by the leg
                }
                LeftSocket.SetPositionAndRotation(lGrip, Quaternion.LookRotation(fwd, up));
                if (nockedArrow == null)
                {
                    nockedArrow = Gladiator.Combat.WeaponFactory.ArrowMesh();
                    nockedArrow.name = "NockedArrow";
                }
                nockedArrow.SetActive(drawing);
                if (drawing) nockedArrow.transform.SetPositionAndRotation(lGrip + fwd * 0.06f, Quaternion.LookRotation(fwd, up));
            }
            else
            {
                if (nockedArrow != null) nockedArrow.SetActive(false);
                if (LeftSocket != null && Fighter != null && Fighter.OffWeapon != null && Fighter.WeaponInHand)
                {
                    Transform hand = b[SK.LeftHand];
                    Quaternion grip = hand.rotation;
                    if (leftBladeAlign > 1e-3f)
                    {
                        Vector3 thumb = grip * Vector3.forward;
                        Vector3 fore = (hand.position - b[SK.LeftForeArm].position).normalized;
                        grip = Quaternion.FromToRotation(thumb, Vector3.Slerp(thumb, fore, leftBladeAlign)) * grip;
                    }
                    if (Rig.GripOut != Vector3.zero) { TurnHand(SK.LeftHand, grip * Vector3.forward); lGrip = Rig.GripPoint(true); }
                    LeftSocket.SetPositionAndRotation(lGrip, grip);
                }
            }

            // the hands close on what they hold; empty, the fingers hang a little bent
            if (Rig.Closes)
            {
                bool shieldHeld = shield != null && Fighter != null && Fighter.EquippedShield != null && !Fighter.EquippedShield.OnBack;
                bool right = Fighter == null ? WeaponSocket != null : main != null && (!bow || drawing);
                bool left = shieldHeld || twoHandGrip || bow || torchBlend > 0.5f || (Fighter != null && Fighter.OffWeapon != null && Fighter.WeaponInHand);
                Rig.Close(left ? 1f : 0.18f, right ? 1f : 0.18f, poseDt * 8f);
            }

            if (shield != null && Fighter != null && Fighter.EquippedShield != null && Fighter.EquippedShield.OnBack)
            {
                // Slung on the back, face outwards.
                Transform chest = b[SK.Chest];
                Vector3 back = -(chest.rotation * Vector3.forward);
                Vector3 up = chest.rotation * Vector3.up;
                shield.SetPositionAndRotation(chest.position + back * 0.2f * S - up * 0.05f * S, Quaternion.LookRotation(back, up));
            }
            else if (shield != null)
            {
                // Carried: upright on the left forearm, face out to the left side (a little forward), following the
                // arm's position but not its twists. Guard: square in front of the chest, upright, facing forward.
                Vector3 elbow = b[SK.LeftForeArm].position, wrist = b[SK.LeftHand].position;
                Vector3 fwd = body.forward, left = -body.right;
                Vector3 sideN = (left * 0.9f + fwd * 0.35f).normalized;
                Vector3 restPos = Vector3.Lerp(elbow, wrist, 0.5f) + sideN * 0.08f * S;
                Quaternion restRot = Quaternion.LookRotation(sideN, Vector3.up);
                Transform chest = b[SK.Chest];
                Vector3 guardPos = new Vector3(chest.position.x, Mathf.Lerp(chest.position.y, b[SK.Hips].position.y, 0.35f), chest.position.z)
                                   + fwd * 0.42f * S + left * 0.08f * S;
                Quaternion guardRot = Quaternion.LookRotation(fwd, Vector3.up);
                // under the arrows: the shield goes up over the head, face to the sky, tilted a little forward
                overheadBlend = Mathf.MoveTowards(overheadBlend, Fighter.ShieldOverhead && guarding ? 1f : 0f, poseDt * 6f);
                if (overheadBlend > 0.001f)
                {
                    Vector3 headPos = b[SK.Head].position + Vector3.up * 0.32f * S + fwd * 0.12f * S + left * 0.04f * S;
                    Quaternion headRot = Quaternion.LookRotation((Vector3.up + fwd * 0.35f).normalized, -fwd);
                    guardPos = Vector3.Lerp(guardPos, headPos, overheadBlend);
                    guardRot = Quaternion.Slerp(guardRot, headRot, overheadBlend);
                }
                // the forearm goes behind the shield while guarding
                shield.SetPositionAndRotation(Vector3.Lerp(restPos, guardPos, guardBlend), Quaternion.Slerp(restRot, guardRot, guardBlend));
                if (overheadBlend > 0.01f)
                    ReachArm(false, shield.position - Vector3.up * 0.06f * S, -body.right * 0.6f - body.up * 0.4f, overheadBlend * guardBlend);
            }

            // put away: the weapons hang where they are carried
            if (carried != null && !Fighter.WeaponInHand)
            {
                Transform sock = carried.Stats.IsBow && LeftSocket != null ? LeftSocket : WeaponSocket;
                if (sock != null)
                {
                    if (sock == WeaponSocket && !socketSaved) { socketLocalPos = WeaponSocket.localPosition; socketLocalRot = WeaponSocket.localRotation; socketSaved = true; }
                    sock.SetPositionAndRotation(sheathPos, sheathRot);
                }
                if (Fighter.OffWeapon != null && LeftSocket != null) LeftSocket.SetPositionAndRotation(offPos, offRot);
            }

            // the other weapon carried (Q): the spear across the back, the short sword at the belt
            if (Fighter != null)
            {
                if (!swapLooked) { swap = Fighter.GetComponent<Gladiator.Combat.WeaponSwap>(); swapLooked = true; }
                var spare = swap != null ? swap.Spare : null;
                if (spare != null)
                {
                    bool both1h = carried != null && carried.Stats.Grip == Grip.OneHand && !carried.Stats.IsBow;
                    SheathPose(spare.Stats, both1h, out Vector3 sp, out Quaternion sr, out bool onBackSpare);
                    Transform bone = onBackSpare ? b[SK.Chest] : b[SK.Hips];
                    if (spare.transform.parent != bone) spare.transform.SetParent(bone, true); // a rag doll carries it along
                    if (!spare.gameObject.activeSelf) spare.gameObject.SetActive(true);
                    spare.transform.SetPositionAndRotation(sp, sr);
                }
            }
        }

        /// <summary>
        /// Where a weapon that is put away sits (its grip, and where it points): one-handers hang from the belt at the
        /// left hip (a second one at the right hip); two-handers, spears, tridents and the bow go across the back.
        /// </summary>
        public void SheathPose(WeaponStats s, bool second, out Vector3 pos, out Quaternion rot, out bool back)
        {
            var b = Rig.Bones;
            float S = Rig.Metrics.S;
            back = s.Grip != Grip.OneHand || s.IsBow;
            if (!back)
            {
                Transform h = b[SK.Hips];
                Vector3 r = h.rotation * Vector3.right, u = h.rotation * Vector3.up, f = h.rotation * Vector3.forward;
                float side = second ? 1f : -1f; // the main weapon on the left: the right hand crosses to draw it
                pos = h.position + (r * side * 0.2f + u * 0.07f + f * 0.03f) * S;
                Vector3 dir = (-u * 0.9f - f * 0.42f + r * side * 0.1f).normalized;
                rot = Quaternion.LookRotation(dir, r * side);
                return;
            }
            Transform c = b[SK.Chest];
            Vector3 cr = c.rotation * Vector3.right, cu = c.rotation * Vector3.up, cf = c.rotation * Vector3.forward;
            bool shieldBack = Fighter != null && Fighter.EquippedShield != null && Fighter.EquippedShield.OnBack;
            Vector3 mid = c.position - cf * (shieldBack ? 0.29f : 0.19f) * S + cu * 0.02f * S;
            Vector3 slant = (cu * 0.85f + cr * 0.52f).normalized; // from the left hip up to the right shoulder
            if (s.IsBow)
            {
                // limbs along the slant, flat against the back
                pos = mid;
                rot = Quaternion.LookRotation(Vector3.Cross(-cf, slant).normalized, slant);
            }
            else if (s.Style == WeaponStyle.Spear)
            {
                // held a third of the way up the haft: the point up over the right shoulder
                pos = mid - slant * (s.Length * 0.17f);
                rot = Quaternion.LookRotation(slant, -cf);
            }
            else
            {
                // the grip over the right shoulder, the blade (or the head) down to the left hip
                pos = mid + slant * 0.4f * S;
                rot = Quaternion.LookRotation(-slant, -cf);
            }
        }

        /// <summary>Moves a hand towards a point (weight 0..1) with the arm's two-bone IK, blending from the pose it had.</summary>
        void ReachArm(bool right, Vector3 target, Vector3 pole, float w)
        {
            if (w <= 1e-3f) return;
            var b = Rig.Bones;
            var M = Rig.Metrics;
            int iu = right ? SK.RightArm : SK.LeftArm, il = right ? SK.RightForeArm : SK.LeftForeArm, ih = right ? SK.RightHand : SK.LeftHand;
            Quaternion ru = b[iu].rotation, rl = b[il].rotation;
            Vector3 goal = Vector3.Lerp(b[ih].position, target, w);
            Vector3 bendNow = b[il].position - b[iu].position;
            Vector3 p = Vector3.Slerp(bendNow.normalized, pole.normalized, w);
            TwoBone(b[iu], b[il], b[ih], M.Joints[iu], M.Joints[il], M.Joints[ih], goal, p, right ? Vector3.right : Vector3.left, Vector3.back);
            float k = Mathf.Clamp01(w * 4f);
            Quaternion nu = b[iu].rotation, nl = b[il].rotation;
            b[iu].rotation = Quaternion.Slerp(ru, nu, k);
            b[il].rotation = Quaternion.Slerp(rl, nl, k);
        }

        void OnDestroy()
        {
            if (nockedArrow != null) Destroy(nockedArrow);
        }

        void RestoreSocket()
        {
            if (socketSaved && WeaponSocket != null) WeaponSocket.SetLocalPositionAndRotation(socketLocalPos, socketLocalRot);
        }

        /// <summary>
        /// Head layer: the generated clips look down when walking and up when running, so the neck chain is turned
        /// towards a steady gaze: the current opponent (AI target, or the nearest rival for the player), or straight
        /// ahead and slightly down. Limited to +-75 deg of yaw and +-35 deg of pitch from the body.
        /// </summary>
        void PoseHead(Transform body, float dt, bool dead)
        {
            if (dead || ActionPlaying == "death" || rollAngle != 0f || ActionPlaying == "vault" || ActionPlaying == "climb" || ActionPlaying == "land") return;
            var b = Rig.Bones;
            Vector3 headPos = b[SK.Head].position;
            Vector3 fwd = body.forward; fwd.y = 0f;
            fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
            Vector3 desired = Quaternion.AngleAxis(6f, Vector3.Cross(Vector3.up, fwd)) * fwd;

            if (Fighter != null && (lookSearch -= dt) <= 0f) { LookTarget = FindLookTarget(); lookSearch = 0.25f; }
            if (LookTarget != null && LookTarget.IsAlive)
            {
                if (lookRigOf != LookTarget) { lookRigOf = LookTarget; lookRig = LookTarget.GetComponentInChildren<HumanoidRig>(); }
                var tr = lookRig;
                Vector3 aim = tr != null ? tr.Bones[SK.Head].position : LookTarget.transform.position + Vector3.up * 1.6f;
                Vector3 to = aim - headPos;
                Vector3 flat = new Vector3(to.x, 0f, to.z);
                if (flat.sqrMagnitude > 0.01f)
                {
                    float yawTo = Mathf.Clamp(Vector3.SignedAngle(fwd, flat, Vector3.up), -75f, 75f);
                    float pitch = Mathf.Clamp(-Mathf.Atan2(to.y, flat.magnitude) * Mathf.Rad2Deg, -35f, 35f);
                    Vector3 dir = Quaternion.AngleAxis(yawTo, Vector3.up) * fwd;
                    desired = Quaternion.AngleAxis(pitch, Vector3.Cross(Vector3.up, dir)) * dir;
                }
            }
            if (lookDir.sqrMagnitude < 0.5f) lookDir = desired;
            lookDir = Vector3.Slerp(lookDir, desired, 1f - Mathf.Exp(-8f * dt)).normalized;

            for (int k = 0; k < NeckChain.Length; k++)
            {
                Transform t = b[NeckChain[k]];
                Vector3 face = b[SK.Head].rotation * Vector3.forward;
                Quaternion fix = Quaternion.FromToRotation(face, lookDir);
                t.rotation = Quaternion.Slerp(Quaternion.identity, fix, NeckShare[k]) * t.rotation;
            }
        }

        Fighter lookRigOf;
        HumanoidRig lookRig;

        Fighter FindLookTarget()
        {
            var ai = Fighter.GetComponent<EnemyAI>();
            if (ai != null && ai.Target != null && ai.Target.IsAlive) return ai.Target;
            Fighter best = null;
            float bestScore = float.MaxValue;
            Vector3 p = transform.position, fwd = transform.forward;
            foreach (var f in Fighter.All)
            {
                if (f == null || f == Fighter || !f.IsAlive) continue;
                Vector3 to = f.transform.position - p; to.y = 0f;
                float d = to.magnitude;
                bool rival = f.TeamId != Fighter.TeamId;
                if (d > (Fighter.Spectator ? 45f : rival ? 14f : 5f)) continue;
                float score = d - (rival ? 6f : 0f) - Vector3.Dot(fwd, to / Mathf.Max(d, 0.01f)) * 2f;
                if (score < bestScore) { bestScore = score; best = f; }
            }
            return best;
        }

        /// <summary>Arm layer. With clips, the arms keep the clip pose unless they hold something.</summary>
        void PoseArms(Transform body, float dt, bool dead, bool fromClips)
        {
            var b = Rig.Bones;
            var M = Rig.Metrics;
            float S = M.S;
            float run = Mathf.Clamp01(moveBlend * 0.6f);
            float reach = M.UpperArm + M.ForeArm;
            shield = Fighter != null && Fighter.EquippedShield != null ? Fighter.EquippedShield.Pivot : null;
            bool blocking = Fighter != null && Fighter.State == FighterState.Blocking;

            // Left arm: shield grip, guard, or relaxed swing.
            if (!fromClips || (shield != null && !dead) || blocking)
            {
                Vector3 target;
                if (shield != null && !dead)
                {
                    Vector3 chest = b[SK.Chest].position;
                    target = shield.position + (chest - shield.position).normalized * 0.07f * S;
                }
                else
                {
                    float sw = -Mathf.Sin(phase) * moveBlend * (0.1f + 0.12f * run) * S;
                    Vector3 tb = blocking
                        ? new Vector3(-0.08f * S, M.ArmY - 0.1f * S, 0.32f * S)
                        : M.Joints[SK.LeftArm] + new Vector3(0.05f * S, -reach * 0.93f, 0.04f * S) + moveDir * sw + Vector3.up * (run * moveBlend * 0.12f * S);
                    target = body.TransformPoint(tb);
                }
                TwoBone(b[SK.LeftArm], b[SK.LeftForeArm], b[SK.LeftHand], M.Joints[SK.LeftArm], M.Joints[SK.LeftForeArm], M.Joints[SK.LeftHand],
                    target, body.TransformDirection(new Vector3(-0.5f, -0.3f, -1f)), Vector3.left, Vector3.back);
            }

            // Right arm: follows the combat arm pivot (weapon socket) when there is one.
            if (ArmPivot != null && WeaponSocket != null && !dead)
            {
                TwoBone(b[SK.RightArm], b[SK.RightForeArm], b[SK.RightHand], M.Joints[SK.RightArm], M.Joints[SK.RightForeArm], M.Joints[SK.RightHand],
                    WeaponSocket.position, body.TransformDirection(new Vector3(0.6f, -1f, -0.7f)), Vector3.right, Vector3.back);
                b[SK.RightHand].rotation = ArmPivot.rotation * Quaternion.Euler(0, -90f, 0);
            }
            else if (!fromClips)
            {
                float sw = Mathf.Sin(phase) * moveBlend * (0.1f + 0.12f * run) * S;
                Vector3 tb = M.Joints[SK.RightArm] + new Vector3(-0.05f * S, -reach * 0.93f, 0.04f * S) + moveDir * sw;
                TwoBone(b[SK.RightArm], b[SK.RightForeArm], b[SK.RightHand], M.Joints[SK.RightArm], M.Joints[SK.RightForeArm], M.Joints[SK.RightHand],
                    body.TransformPoint(tb), body.TransformDirection(new Vector3(0.5f, -0.3f, -1f)), Vector3.right, Vector3.back);
            }
        }

        /// <summary>Two-bone IK. Rest joint positions give the bone lengths; localAxis is the bone direction and
        /// localBend the side the middle joint bends towards, both in the bone's rest frame.</summary>
        static void TwoBone(Transform upper, Transform lower, Transform end, Vector3 restA, Vector3 restB, Vector3 restC,
                            Vector3 target, Vector3 pole, Vector3 localAxis, Vector3 localBend)
        {
            float l1 = Vector3.Distance(restA, restB), l2 = Vector3.Distance(restB, restC);
            Vector3 s = upper.position;
            Vector3 toT = target - s;
            float d = toT.magnitude;
            Vector3 dir = d > 1e-4f ? toT / d : Vector3.down;
            d = Mathf.Clamp(d, Mathf.Abs(l1 - l2) + 1e-3f, l1 + l2 - 1e-4f);
            float cosA = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f);
            float sinA = Mathf.Sqrt(1f - cosA * cosA);
            Vector3 bend = Vector3.ProjectOnPlane(pole, dir);
            if (bend.sqrMagnitude < 1e-6f) bend = Vector3.ProjectOnPlane(Vector3.forward, dir);
            bend.Normalize();
            Vector3 e = s + dir * (l1 * cosA) + bend * (l1 * sinA);
            Vector3 t = s + dir * d;
            Aim(upper, localAxis, e - s, bend, localBend);
            Aim(lower, localAxis, t - e, bend, localBend);
        }

        static void Aim(Transform bone, Vector3 localAxis, Vector3 worldDir, Vector3 worldUp, Vector3 localUp)
        {
            if (worldDir.sqrMagnitude < 1e-8f) return;
            bone.rotation = Quaternion.LookRotation(worldDir, worldUp) * Quaternion.Inverse(Quaternion.LookRotation(localAxis, localUp));
        }
    }
}
