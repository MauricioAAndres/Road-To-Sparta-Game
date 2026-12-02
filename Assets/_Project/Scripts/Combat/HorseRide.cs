using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>
    /// A horse that can be ridden (the generated horse prop of the road and the camp). [E] beside it mounts it
    /// (<see cref="Fighter.TryMount"/>); then the rider's body goes where the rider goes and the horse is put under
    /// him every frame, walking or galloping with its baked poses (AnimalLife). At a gallop it knocks aside the men in
    /// its way. Left behind, it stands where it was left (with its collider) until somebody takes it again.
    /// </summary>
    public class HorseRide : MonoBehaviour
    {
        public static readonly List<HorseRide> All = new List<HorseRide>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); }

        public AnimalLife Life;
        public Collider Blocker;
        public Fighter Rider { get; private set; }
        /// <summary>The second one, on the croup behind the rider: he does not steer, he fights (sword, spear, bow).</summary>
        public Fighter Passenger { get; private set; }
        /// <summary>The player who claimed it (T wheel): only he takes the reins, and he can call it. One horse each.</summary>
        public Fighter Owner { get; private set; }
        /// <summary>How far behind the horse's middle the one on the croup sits.</summary>
        public const float PillionBehind = 0.45f;
        /// <summary>The local player claimed a horse or called his ("claim" / "call"): the others online do the same.</summary>
        public static event System.Action<Fighter, HorseRide, string> LocalOrder;

        /// <summary>The height of the saddle over the hooves (a wagon: its bench).</summary>
        public float SaddleY => SeatHeight >= 0f ? SeatHeight : transform.localScale.y * 0.63f;
        /// <summary>How far ahead of the horse's middle the rider sits (nearer the withers).</summary>
        public const float SeatAhead = 0.22f;
        /// <summary>The way the horse faces (the model faces its -z; a wagon's root faces its +z).</summary>
        public Vector3 Forward { get { Vector3 f = transform.rotation * (Wagon ? Vector3.forward : Vector3.back); f.y = 0f; return f.sqrMagnitude > 1e-4f ? f.normalized : Vector3.forward; } }
        public Vector3 Right => Vector3.Cross(Vector3.up, Forward);

        // ------------------------------------------------------------------ a wagon: driven like a horse from its bench
        /// <summary>A wagon and its team as one (the root is the wagon): the driver sits on the bench, a companion
        /// beside him; slower than a horse ridden, wider in its turns; it cannot be claimed or called.</summary>
        public bool Wagon;
        /// <summary>The seat: its height over the ground (-1: a horse's saddle), how far ahead of the root and to the side.</summary>
        public float SeatHeight = -1f, Ahead = SeatAhead, Side;
        /// <summary>Where the second one sits: x to the side, z ahead of the root (a horse: on the croup).</summary>
        public Vector2 SecondSeat = new Vector2(0f, -PillionBehind);
        /// <summary>From the driver to the front of what he drives (the horses' noses): what stops against a wall.</summary>
        public float NoseAhead = 0.95f;
        public float TopSpeedMul = 1f, TurnMul = 1f;
        /// <summary>Each frame it is driven (speed m/s, dt): a wagon walks its horses and turns its wheels.</summary>
        public System.Action<float, float> Driven;
        /// <summary>More colliders that stand in people's way while nobody drives it (a wagon's body and horses).</summary>
        public Collider[] Blockers;

        /// <summary>Where the driver's body goes, lifted <paramref name="lift"/> off the ground.</summary>
        public Vector3 SeatFor(float lift) => transform.position + Vector3.up * lift + Forward * Ahead + Right * Side;

        void Block(bool on)
        {
            if (Blocker != null) Blocker.enabled = on;
            if (Blockers != null) foreach (var c in Blockers) if (c != null) c.enabled = on;
        }
        /// <summary>Ground speed, measured (m/s).</summary>
        public float Speed { get; private set; }

        Vector3 lastPos;
        readonly Dictionary<Fighter, float> trampled = new Dictionary<Fighter, float>();

        /// <summary>Makes the horse prop <paramref name="horse"/> rideable; <paramref name="blocker"/> is the collider
        /// that keeps people out of it while it stands.</summary>
        public static HorseRide Make(GameObject horse, Collider blocker)
        {
            if (horse == null) return null;
            var h = horse.AddComponent<HorseRide>();
            h.Life = horse.GetComponent<AnimalLife>();
            h.Blocker = blocker;
            return h;
        }

        /// <summary>A horse for somebody else's rider (online): a horse where we have none.</summary>
        public static HorseRide SpawnAt(Vector3 at, float yaw)
        {
            if (Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out var hit, 4f, Ragdoll.WorldMask, QueryTriggerInteraction.Ignore)) at = hit.point;
            var go = ModelProps.Spawn(null, "horse", at, 2.05f, yaw + 180f, new Color(0.62f, 0.5f, 0.44f));
            if (go == null) return null;
            AnimalLife.Add(go, "horse", AnimalLife.Kind.Tethered);
            return Make(go, null);
        }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        /// <summary>The free horse nearest to <paramref name="p"/> within <paramref name="range"/> (on the ground plane),
        /// no more than <paramref name="rise"/> above or below it (not the one left up at the door, from a cellar under it).</summary>
        public static HorseRide Nearest(Vector3 p, float range, float rise = 3.5f)
        {
            HorseRide best = null;
            float bestD = range * range;
            foreach (var h in All)
            {
                if (h == null || h.Rider != null || !h.isActiveAndEnabled) continue;
                Vector3 d = h.transform.position - p;
                if (Mathf.Abs(d.y) > rise) continue;
                d.y = 0f;
                float dd = d.sqrMagnitude;
                if (dd < bestD) { bestD = dd; best = h; }
            }
            return best;
        }

        /// <summary>Who may get on it: in the saddle when it is free (and his, or nobody's); on the croup behind a rider of
        /// his own side when that seat is free.</summary>
        /// (A wagon: either seat is free on its own; the driver's is the left one, the companion's the right one.)
        public bool CanDrive(Fighter f) => Rider == null && (Wagon ? Passenger != f : Passenger == null) && (Owner == null || Owner == f);
        public bool CanRideBehind(Fighter f) => Passenger == null && (Wagon && Rider == null || Rider != null && Rider != f && Rider.MountAnim >= 1f && Rider.TeamId == f.TeamId);
        /// <summary>A wagon: from which seat <paramref name="f"/> would get on, standing where he stands (true: the right one, the companion's).</summary>
        public bool RightSide(Fighter f) => Wagon && Vector3.Dot(f.transform.position - transform.position, Right) > 0f;

        /// <summary>The horse <paramref name="f"/> can get on nearest to <paramref name="p"/> (saddle or croup).</summary>
        public static HorseRide NearestFor(Fighter f, Vector3 p, float range, float rise = 3.5f)
        {
            HorseRide best = null;
            float bestD = range * range;
            foreach (var h in All)
            {
                if (h == null || !h.isActiveAndEnabled) continue;
                if (h.Wagon ? !(h.RightSide(f) ? h.CanRideBehind(f) : h.CanDrive(f)) : !(h.CanDrive(f) || h.CanRideBehind(f))) continue; // a wagon: the seat on his side
                Vector3 d = h.transform.position - p;
                if (Mathf.Abs(d.y) > rise) continue;
                d.y = 0f;
                if (d.sqrMagnitude < bestD) { bestD = d.sqrMagnitude; best = h; }
            }
            return best;
        }

        /// <summary>Any horse near <paramref name="p"/>, ridden or not (online: the one another player means);
        /// <paramref name="ridden"/>: only one with a rider and a free croup.</summary>
        public static HorseRide NearestAny(Vector3 p, float range, bool ridden = false)
        {
            HorseRide best = null;
            float bestD = range * range;
            foreach (var h in All)
            {
                if (h == null || !h.isActiveAndEnabled) continue;
                if (ridden && ((h.Rider == null && !h.Wagon) || h.Passenger != null)) continue;
                Vector3 d = h.transform.position - p; d.y *= 0.5f;
                if (d.sqrMagnitude < bestD) { bestD = d.sqrMagnitude; best = h; }
            }
            return best;
        }

        /// <summary>The horse <paramref name="f"/> has claimed, or null.</summary>
        public static HorseRide OwnedBy(Fighter f)
        {
            if (f == null) return null;
            foreach (var h in All) if (h != null && h.Owner == f) return h;
            return null;
        }

        // ------------------------------------------------------------------ claimed: the coloured saddle cloth
        GameObject cloth;

        /// <summary><paramref name="f"/> claims it (his other horse, if any, is free again); the saddle cloth takes his
        /// colour. <paramref name="announce"/>: the local player did it (the others online are told).</summary>
        public void Claim(Fighter f, Color colour, bool announce)
        {
            if (f == null || (Owner != null && Owner != f)) return;
            var old = OwnedBy(f);
            if (old != null && old != this) old.Unclaim();
            Owner = f;
            if (cloth != null) Destroy(cloth);
            // a blanket over its back under the saddle, hanging down both flanks, and a band of the colour on the chest
            Vector3 s = transform.lossyScale;
            Vector3 Local(Vector3 world) => new Vector3(world.x / Mathf.Max(0.01f, s.x), world.y / Mathf.Max(0.01f, s.y), world.z / Mathf.Max(0.01f, s.z));
            var mat = Gladiator.PS2Style.PS2Materials.Get("horse_cloth_" + ColorUtility.ToHtmlStringRGB(colour), null, colour);
            var trim = Gladiator.PS2Style.PS2Materials.Get("horse_cloth_trim", null, new Color(0.85f, 0.66f, 0.25f));
            cloth = new GameObject("ClaimCloth");
            cloth.transform.SetParent(transform, false);
            // the model faces its -z: the seat is a little forward of the middle
            // the blanket laid over the round of its back: strips round an arch, then down the flanks
            const int N = 9; const float Rad = 0.4f, Arc = 72f;
            float stripW = 2f * Rad * Mathf.Sin(Arc / (N - 1) * Mathf.Deg2Rad) * 1.08f;
            for (int i = 0; i < N; i++)
            {
                float a = Mathf.Lerp(-Arc, Arc, i / (float)(N - 1)), ar = a * Mathf.Deg2Rad;
                Vector3 at = new Vector3(Mathf.Sin(ar) * Rad, SaddleY - 0.02f + (Mathf.Cos(ar) - 1f) * Rad, -0.05f);
                PS2Spawn.Box(cloth.transform, "Blanket", Local(new Vector3(stripW, 0.05f, 0.95f)), Local(at), mat, Quaternion.Euler(0f, 0f, -a));
            }
            float ex = Mathf.Sin(Arc * Mathf.Deg2Rad) * Rad, ey = SaddleY - 0.02f + (Mathf.Cos(Arc * Mathf.Deg2Rad) - 1f) * Rad;
            // the flanks hang lower in the middle than at the ends: a rounded edge (in slices), its gold hem following it
            const int Sl = 13; const float Len = 0.9f;
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < Sl; k++)
                {
                    float z = -0.05f - Len * 0.5f + Len * (k + 0.5f) / Sl, u = (k + 0.5f) / Sl * 2f - 1f;
                    float h = 0.24f * (1f - 0.55f * u * u);
                    PS2Spawn.Box(cloth.transform, "Flank", Local(new Vector3(0.035f, h, Len / Sl + 0.005f)), Local(new Vector3(side * (ex + 0.01f), ey - h * 0.5f + 0.01f, z)), mat);
                    PS2Spawn.Box(cloth.transform, "Trim", Local(new Vector3(0.045f, 0.035f, Len / Sl + 0.005f)), Local(new Vector3(side * (ex + 0.012f), ey - h + 0.01f, z)), trim);
                }
            // the seat: a raised pommel before and a cantle behind (the model faces its -z), in the cloth's colour, edged in gold
            PS2Spawn.Box(cloth.transform, "Pommel", Local(new Vector3(0.26f, 0.12f, 0.07f)), Local(new Vector3(0f, SaddleY + 0.06f, -0.46f)), trim, Quaternion.Euler(-18f, 0f, 0f));
            PS2Spawn.Box(cloth.transform, "Cantle", Local(new Vector3(0.32f, 0.14f, 0.07f)), Local(new Vector3(0f, SaddleY + 0.07f, 0.34f)), mat, Quaternion.Euler(22f, 0f, 0f));
            if (announce) LocalOrder?.Invoke(f, this, "claim");
            Debug.Log($"[HORSE] {f.name} claimed a horse at {transform.position}");
        }

        public void Unclaim()
        {
            Owner = null;
            if (cloth != null) Destroy(cloth);
            cloth = null;
        }

        // ------------------------------------------------------------------ called (T wheel): it comes to its owner
        Fighter calledBy;
        float callSpeed, callTime, stuckClock, lastDist;
        public bool Coming => calledBy != null;

        /// <summary>Comes to <paramref name="f"/> at a gallop, round what is in its way; too far, or stuck, it turns up
        /// out of sight behind him.</summary>
        public void CallTo(Fighter f, bool announce)
        {
            if (f == null || Rider != null) return;
            calledBy = f;
            callTime = 0f; stuckClock = 0f; callSpeed = 0f;
            lastDist = float.MaxValue;
            transform.SetParent(null, true);
            if (Blocker != null) Blocker.transform.SetParent(transform, true); Block(false);
            if (Life != null) Life.SetRidden(true);
            Gladiator.Audio.AudioManager.At3D("horse_neigh", transform.position + Vector3.up * 1.5f, 0.9f);
            if (announce) LocalOrder?.Invoke(f, this, "call");
        }

        void StopCall()
        {
            calledBy = null;
            callSpeed = 0f;
            Speed = 0f;
            if (Life != null) { Life.Drive(0f, 1f); if (Rider == null && Passenger == null) Life.SetRidden(false); }
            if (Rider == null && Passenger == null) Block(true);
        }

        void Update()
        {
            if (Owner == null && cloth != null) Unclaim(); // its owner left the game
            if (calledBy == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (Rider != null || !calledBy.IsAlive || calledBy.Mounted != null) { StopCall(); return; }
            Vector3 me = transform.position;
            Vector3 to = calledBy.transform.position - me; to.y = 0f;
            float d = to.magnitude;
            if (d < 3f) { StopCall(); return; }
            callTime += dt;
            // no nearer for a while (a wall, a river), or very far: it turns up behind him, out of sight
            if (d < lastDist - 1f) { lastDist = d; stuckClock = 0f; } else stuckClock += dt;
            if (d > 80f || stuckClock > 3f || callTime > 35f)
            {
                ComeUpBehind(calledBy);
                stuckClock = 0f; lastDist = float.MaxValue;
                return;
            }
            Vector3 dir = to / d;
            float want = d > 14f ? Fighter.GallopSpeed : d > 6f ? 4.5f : 2.2f;
            // round what is in its way: the first free heading of a few, nearest the straight one
            Vector3 chest = me + Vector3.up * 1.1f;
            if (Blocked(chest, dir))
            {
                bool found = false;
                foreach (float a in new[] { 35f, -35f, 70f, -70f, 110f, -110f })
                {
                    Vector3 alt = Quaternion.Euler(0f, a, 0f) * dir;
                    if (!Blocked(chest, alt)) { dir = alt; found = true; break; }
                }
                if (!found) want = 0f;
            }
            callSpeed = Mathf.MoveTowards(callSpeed, want, 6f * dt);
            Vector3 fw = Vector3.RotateTowards(Forward, dir, 200f * Mathf.Deg2Rad * dt, 0f);
            fw.y = 0f; fw = fw.sqrMagnitude > 1e-4f ? fw.normalized : dir;
            Vector3 p = me + fw * callSpeed * dt;
            if (Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var hit, 5f, Ragdoll.WorldMask, QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
            transform.SetPositionAndRotation(p, Quaternion.LookRotation(fw) * Quaternion.Euler(0f, 180f, 0f));
            Speed = callSpeed;
            if (rearing > 0f && Life != null) { rearing = Mathf.Max(0f, rearing - dt); Life.RiddenRear(RearCurve(rearing)); }
            else if (Life != null) Life.Drive(Speed, dt);
            ClothFollows();
            RiderFollows();
            Driven?.Invoke(Speed, dt);
        }

        static bool Blocked(Vector3 from, Vector3 dir)
        {
            return Physics.SphereCast(from, 0.45f, dir, out var hit, 2.2f, Ragdoll.WorldMask, QueryTriggerInteraction.Ignore)
                   && hit.normal.y < 0.6f && hit.collider.GetComponentInParent<Fighter>() == null;
        }

        /// <summary>Puts it on open ground some way behind <paramref name="f"/> (else beside him), facing him.</summary>
        void ComeUpBehind(Fighter f)
        {
            Vector3 c = f.transform.position, back = -f.transform.forward; back.y = 0f;
            back = back.sqrMagnitude > 1e-4f ? back.normalized : Vector3.back;
            foreach (float dist in new[] { 12f, 7f, 4f })
                for (int i = 0; i < 8; i++)
                {
                    Vector3 dir = Quaternion.Euler(0f, (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 45f, 0f) * back;
                    Vector3 at = c + dir * dist;
                    if (!Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out var hit, 8f, Ragdoll.WorldMask, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.7f) continue;
                    at = hit.point;
                    if (Physics.CheckCapsule(at + Vector3.up * 0.7f, at + Vector3.up * 1.6f, 0.55f, Ragdoll.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                    Vector3 face = c - at; face.y = 0f;
                    transform.SetPositionAndRotation(at, Quaternion.LookRotation(face.sqrMagnitude > 1e-4f ? face.normalized : -dir) * Quaternion.Euler(0f, 180f, 0f));
                    callSpeed = Mathf.Min(callSpeed, 4.5f);
                    return;
                }
        }

        // ------------------------------------------------------------------ the croup
        internal void TakePassenger(Fighter f)
        {
            Passenger = f;
            if (calledBy != null) StopCall();
            SeatPassenger();
        }

        internal void DropPassenger(Fighter f)
        {
            if (Passenger != f) return;
            Passenger = null;
            if (Rider == null && calledBy == null)
            {
                if (Life != null) Life.SetRidden(false);
                Block(true);
            }
        }

        /// <summary>The one on the croup goes where the croup is (behind the saddle, with the horse's lean).</summary>
        void SeatPassenger()
        {
            var p = Passenger;
            if (p == null) return;
            if (p.Mounted != this) { Passenger = null; return; }
            p.transform.position = transform.position + transform.up * p.RideLift + Forward * SecondSeat.y + Right * SecondSeat.x;
        }

        internal void Take(Fighter f)
        {
            if (calledBy != null) StopCall();
            Rider = f;
            // it goes with its rider now, out of the stretch of road it was put on (which may be put to sleep)
            transform.SetParent(null, true);
            if (Blocker != null) Blocker.transform.SetParent(transform, true); Block(false);
            if (Life != null) Life.SetRidden(true);
            lastPos = transform.position;
            Speed = 0f;
            trampled.Clear();
        }

        internal void Release()
        {
            Rider = null;
            Speed = 0f;
            var p = Passenger;
            if (p != null && p.Mounted == this && p.IsAlive)
            {
                // the one behind moves up into the saddle, if he may take the reins; else he stays sat, the horse stands
                if (!Wagon && (Owner == null || Owner == p)) { Passenger = null; p.MoveUpToSaddle(this); } // (on a wagon he stays in his seat)
                return;
            }
            Passenger = null;
            if (Life != null) Life.SetRidden(false);
            Block(true);
        }

        /// <summary>Under the rider: on the ground below him, facing his way.</summary>
        internal void Follow(Fighter f)
        {
            Vector3 fr = Vector3.Cross(Vector3.up, f.transform.forward);
            Vector3 p = f.transform.position - Vector3.up * f.RideLift - f.transform.forward * Ahead - fr * Side; p.y = f.transform.position.y - f.RideLift;
            Vector3 fw = f.transform.forward; fw.y = 0f;
            Quaternion r = fw.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(fw) * (Wagon ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f)) : transform.rotation;
            // on hilly ground it leans with the slope
            if (Fighter.HillStick > 0f)
            {
                Vector3 ahead = fw.sqrMagnitude > 1e-4f ? fw.normalized : Forward;
                float a = GroundUnder(p + ahead * 0.85f, p.y), b = GroundUnder(p - ahead * 0.75f, p.y);
                tilt = Mathf.Lerp(tilt, Mathf.Clamp(Mathf.Atan2(a - b, 1.6f) * Mathf.Rad2Deg, -28f, 28f), 1f - Mathf.Exp(-9f * Time.deltaTime));
                r = r * Quaternion.Euler(Wagon ? -tilt : tilt, 0f, 0f); // the horse model faces its -z: nose up is +x (a wagon faces +z)
                // it leans about the saddle (where the rider sits), not about its hooves: else uphill the saddle went
                // back from under him (he sat in its neck) and downhill forward (he sat on its rump)
                p += (Vector3.up - r * Vector3.up) * SaddleY;
            }
            transform.SetPositionAndRotation(p, r);
        }

        float tilt;
        static float GroundUnder(Vector3 p, float own)
        {
            return Physics.Raycast(p + Vector3.up * 1.4f, Vector3.down, out var hit, 3f, Ragdoll.WorldMask, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.55f ? hit.point.y : own;
        }

        // ------------------------------------------------------------------ rearing (F in the saddle), and the cloth with it
        float rearing;
        Transform riderRig; Vector3 rigPos; Quaternion rigRot;
        /// <summary>Up on its hind legs (F in the saddle): a second and a half, the rider with it.</summary>
        public bool Rearing => rearing > 0f;
        public void RearUp()
        {
            if (Wagon || Rider == null || rearing > 0f || Life == null) return;
            rearing = RearTime;
            riderRig = null;
            var rig = Rider.GetComponentInChildren<Gladiator.Character.HumanoidRig>();
            if (rig != null && rig.transform != Rider.transform) { riderRig = rig.transform; rigPos = riderRig.localPosition; rigRot = riderRig.localRotation; }
            Gladiator.Audio.AudioManager.Instance?.Play("horse_neigh", transform.position + Vector3.up * 1.5f, 1f, 0.05f);
            Debug.Log("[HORSE] rears up under its rider");
        }
        const float RearTime = 1.6f;

        /// <summary>How far up it is <paramref name="left"/> seconds before the end: quickly up, a moment there, down.</summary>
        static float RearCurve(float left) { float t = RearTime - left; return t < 0.35f ? t / 0.35f : left < 0.5f ? left / 0.5f : 1f; }

        /// <summary>The cloth on its back turns with the body as it rears (the poses bend the mesh, not the horse).</summary>
        void ClothFollows()
        {
            if (cloth == null || Life == null) return;
            var q = Life.RearTurn(Life.RearNow, out Vector3 pivot);
            cloth.transform.localRotation = q;
            cloth.transform.localPosition = pivot - q * pivot;
        }

        /// <summary>The rider tips back with it, about its hind hooves (his body only: the man stays where he is).</summary>
        void RiderFollows()
        {
            if (riderRig == null || Rider == null) return;
            if (rearing <= 0f) { riderRig.localPosition = rigPos; riderRig.localRotation = rigRot; riderRig = null; return; }
            var q = Life.RearTurn(Life.RearNow, out Vector3 pivot);
            Vector3 pw = transform.TransformPoint(pivot);
            Quaternion qw = transform.rotation * q * Quaternion.Inverse(transform.rotation);
            Vector3 basePos = Rider.transform.TransformPoint(rigPos);
            riderRig.position = pw + qw * (basePos - pw);
            riderRig.rotation = qw * (Rider.transform.rotation * rigRot);
        }

        void LateUpdate()
        {
            ClothFollows();
            if (Rider == null) { if (riderRig != null) { rearing = 0f; riderRig = null; } SeatPassenger(); return; }
            if (Rider.Mounted != this) { Release(); return; }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Follow(Rider);
            SeatPassenger();
            Vector3 d = transform.position - lastPos; d.y = 0f;
            lastPos = transform.position;
            float measured = d.magnitude / dt;
            if (measured > 30f) measured = Speed; // a jump of the rider (teleported): not a speed
            Speed = Mathf.Lerp(Speed, measured, 1f - Mathf.Exp(-8f * dt));
            if (rearing > 0f && Life != null) { rearing = Mathf.Max(0f, rearing - dt); Life.RiddenRear(RearCurve(rearing)); }
            else if (Life != null) Life.Drive(Speed, dt);
            ClothFollows();
            RiderFollows();
            Driven?.Invoke(Speed, dt);
            if (Speed > 5f) Trample();
        }

        /// <summary>At a gallop the men in front are knocked aside (not the rider's own side).</summary>
        void Trample()
        {
            Vector3 me = transform.position, fw = Forward;
            float now = Time.time;
            for (int i = 0; i < Fighter.All.Count; i++)
            {
                var f = Fighter.All[i];
                if (f == null || f == Rider || f == Passenger || !f.IsAlive || f.TeamId == Rider.TeamId) continue;
                Vector3 to = f.transform.position - me; to.y = 0f;
                if (to.sqrMagnitude > 2.4f * 2.4f) continue;
                float ahead = Vector3.Dot(to, fw);
                if (ahead < 0.2f || Mathf.Abs(Vector3.Dot(to, Vector3.Cross(Vector3.up, fw))) > 1.1f) continue;
                if (trampled.TryGetValue(f, out float t) && now - t < 1.2f) continue;
                trampled[f] = now;
                Vector3 side = Vector3.Cross(Vector3.up, fw) * (Vector3.Dot(to, Vector3.Cross(Vector3.up, fw)) >= 0f ? 1f : -1f);
                f.Shove((fw * 0.7f + side * 0.7f).normalized * Mathf.Min(9f, Speed * 0.9f), 0.8f);
            }
        }
    }
}
