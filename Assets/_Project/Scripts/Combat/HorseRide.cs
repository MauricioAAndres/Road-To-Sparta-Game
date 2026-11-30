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

        /// <summary>The height of the saddle over the hooves.</summary>
        public float SaddleY => transform.localScale.y * 0.63f;
        /// <summary>How far ahead of the horse's middle the rider sits (nearer the withers).</summary>
        public const float SeatAhead = 0.22f;
        /// <summary>The way the horse faces (the model faces its -z).</summary>
        public Vector3 Forward { get { Vector3 f = transform.rotation * Vector3.back; f.y = 0f; return f.sqrMagnitude > 1e-4f ? f.normalized : Vector3.forward; } }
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

        internal void Take(Fighter f)
        {
            Rider = f;
            // it goes with its rider now, out of the stretch of road it was put on (which may be put to sleep)
            transform.SetParent(null, true);
            if (Blocker != null) { Blocker.transform.SetParent(transform, true); Blocker.enabled = false; }
            if (Life != null) Life.SetRidden(true);
            lastPos = transform.position;
            Speed = 0f;
            trampled.Clear();
        }

        internal void Release()
        {
            Rider = null;
            Speed = 0f;
            if (Life != null) Life.SetRidden(false);
            if (Blocker != null) Blocker.enabled = true;
        }

        /// <summary>Under the rider: on the ground below him, facing his way.</summary>
        internal void Follow(Fighter f)
        {
            Vector3 p = f.transform.position - Vector3.up * f.RideLift - f.transform.forward * SeatAhead; p.y = f.transform.position.y - f.RideLift;
            Vector3 fw = f.transform.forward; fw.y = 0f;
            Quaternion r = fw.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(fw) * Quaternion.Euler(0f, 180f, 0f) : transform.rotation;
            // on hilly ground it leans with the slope
            if (Fighter.HillStick > 0f)
            {
                Vector3 ahead = fw.sqrMagnitude > 1e-4f ? fw.normalized : Forward;
                float a = GroundUnder(p + ahead * 0.85f, p.y), b = GroundUnder(p - ahead * 0.75f, p.y);
                tilt = Mathf.Lerp(tilt, Mathf.Clamp(Mathf.Atan2(a - b, 1.6f) * Mathf.Rad2Deg, -28f, 28f), 1f - Mathf.Exp(-9f * Time.deltaTime));
                r = r * Quaternion.Euler(tilt, 0f, 0f); // the model faces its -z: nose up is +x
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

        void LateUpdate()
        {
            if (Rider == null) return;
            if (Rider.Mounted != this) { Release(); return; }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Follow(Rider);
            Vector3 d = transform.position - lastPos; d.y = 0f;
            lastPos = transform.position;
            float measured = d.magnitude / dt;
            if (measured > 30f) measured = Speed; // a jump of the rider (teleported): not a speed
            Speed = Mathf.Lerp(Speed, measured, 1f - Mathf.Exp(-8f * dt));
            if (Life != null) Life.Drive(Speed, dt);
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
                if (f == null || f == Rider || !f.IsAlive || f.TeamId == Rider.TeamId) continue;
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
