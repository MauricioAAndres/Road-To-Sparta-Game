using System.Collections.Generic;
using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>
    /// A physical weapon. Either held (parented to a fighter's hand socket, physics off)
    /// or lying on the ground as a pickup (rigidbody on, registered in GroundWeapons).
    /// </summary>
    public class Weapon : MonoBehaviour
    {
        static readonly List<Weapon> ground = new List<Weapon>();
        public static IReadOnlyList<Weapon> GroundWeapons => ground;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { ground.Clear(); SafetyY = -5f; }

        public WeaponStats Stats { get; private set; }
        public Fighter Holder { get; private set; }
        public bool OnGround => Holder == null;
        public bool CanBePickedUp => Holder == null && !Ghost && Time.time >= pickupBlockedUntil;
        /// <summary>Online: the copy of a weapon another player threw. It flies and lands but cannot be picked up or hurt.</summary>
        public bool Ghost;
        /// <summary>A relic of a quest: it never sinks away when dropped.</summary>
        public bool Relic;
        /// <summary>How much of its edge it keeps (1 new, 0 blunt): the player's weapons wear as they strike (<see cref="WeaponWear"/>).</summary>
        public float Edge = 1f;
        /// <summary>Below this a weapon on the ground is lost (it is put back); chapter I lowers it for its places under the ground.</summary>
        public static float SafetyY = -5f;

        Rigidbody body;
        Collider col;
        float pickupBlockedUntil;
        Vector3 safeSpawn;

        public void Init(WeaponStats stats, Rigidbody rb, Collider c)
        {
            Stats = stats;
            body = rb;
            col = c;
            SetPhysics(false);
        }

        void SetPhysics(bool on)
        {
            body.isKinematic = !on;
            body.detectCollisions = on;
            col.enabled = on;
            body.interpolation = on ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
        }

        public void AttachTo(Fighter fighter, Transform socket)
        {
            Holder = fighter;
            ground.Remove(this);
            SetPhysics(false);
            transform.SetParent(socket, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public void Drop(Vector3 velocity)
        {
            Holder = null;
            transform.SetParent(null, true);
            SetPhysics(true);
            body.linearVelocity = velocity;
            body.angularVelocity = Random.insideUnitSphere * 10f;
            pickupBlockedUntil = Time.time + 0.6f;
            safeSpawn = new Vector3(transform.position.x * 0.5f, 1f, transform.position.z * 0.5f);
            // Weapons on the ground never block fighters.
            foreach (var f in Fighter.All)
                if (f != null && f.Controller != null) Physics.IgnoreCollision(col, f.Controller, true);
            if (!ground.Contains(this)) ground.Add(this);
        }

        /// <summary>Teleports a ground weapon (used by the auto-test and spawners).</summary>
        public void PlaceAt(Vector3 position)
        {
            if (!OnGround) return;
            body.position = position;
            transform.position = position;
            body.linearVelocity = Vector3.zero;
        }

        Fighter thrownBy;
        float thrownUntil, thrownDamage;

        /// <summary>Thrown by a fighter: flies spinning and hurts the first rival it touches (once), then lies on the ground.</summary>
        public void Throw(Fighter by, Vector3 velocity, float damage)
        {
            body.position = transform.position;
            body.linearVelocity = velocity;
            body.angularVelocity = by.transform.right * 18f;
            if (Stats.Javelin)
            {
                // point first, no spin: it turns along its flight like an arrow (FixedUpdate) and sticks where it lands
                body.angularVelocity = Vector3.zero;
                body.rotation = transform.rotation = Quaternion.LookRotation(velocity);
                dart = true;
            }
            thrownBy = by;
            thrownDamage = damage;
            thrownUntil = Time.time + 1.6f;
            pickupBlockedUntil = Time.time + 1f;
        }

        /// <summary>Seconds a weapon dropped by a fallen rival lies on the ground before it goes (0: it stays; the prologue sets it).</summary>
        public static float DeadDropLife;
        float expireAt;
        Vector3 fullScale;

        /// <summary>Dropped by a body that fell: it sinks away after <see cref="DeadDropLife"/> seconds unless someone takes it.</summary>
        public void ExpireLater()
        {
            if (DeadDropLife <= 0f || Relic) return;
            expireAt = Time.time + DeadDropLife;
            fullScale = transform.localScale;
        }

        void Update()
        {
            // Safety net: anything that escapes the arena comes back.
            if (OnGround && transform.position.y < SafetyY && Holder == null && ground.Contains(this)) PlaceAt(safeSpawn);
            if (expireAt > 0f)
            {
                if (!OnGround) expireAt = 0f; // picked up: it is someone's now
                else if (Time.time > expireAt)
                {
                    float k = (Time.time - expireAt) / 0.6f; // shrinks away in a moment
                    if (k >= 1f) { Destroy(gameObject); return; }
                    transform.localScale = fullScale * (1f - k);
                }
            }
            if (thrownBy == null) return;
            if (Time.time > thrownUntil || thrownBy.Harmless) { thrownBy = null; return; } // a copy never hurts (its owner decides)
            var hits = Physics.OverlapSphere(col.bounds.center, Mathf.Max(0.35f, Stats.Length * 0.35f), Ragdoll.WorldMask, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                var f = h.GetComponentInParent<Fighter>();
                if (f == null || f == thrownBy || !f.IsAlive || !thrownBy.IsFoe(f)) continue;
                Vector3 dir = body.linearVelocity; dir.y = 0f;
                f.ReceiveHit(thrownBy, thrownDamage, AttackType.Light, dir.sqrMagnitude > 0.01f ? dir.normalized : thrownBy.transform.forward);
                if (!body.isKinematic) body.linearVelocity *= 0.25f;
                if (dart) { dart = false; body.angularVelocity = Random.insideUnitSphere * 6f; } // (it falls off him)
                thrownBy = null;
                break;
            }
        }

        bool dart;

        void FixedUpdate()
        {
            if (!dart) return;
            if (Holder != null || body.isKinematic) { dart = false; return; }
            Vector3 v = body.linearVelocity;
            if (v.sqrMagnitude > 4f) body.MoveRotation(Quaternion.LookRotation(v));
        }

        void OnCollisionEnter(Collision c)
        {
            if (!dart) return;
            dart = false;
            if (c.collider.GetComponentInParent<Fighter>() != null) return;
            // into the ground (or a wall) point first: it stays there, quivering, until someone pulls it out

            // (a flat landing still digs its point in: at least 30 degrees down, the iron buried)
            Vector3 f = transform.forward, flat = new Vector3(f.x, 0f, f.z);
            if (flat.sqrMagnitude > 1e-4f && Vector3.Angle(f, flat) < 30f) transform.rotation = Quaternion.LookRotation(Quaternion.AngleAxis(30f, Vector3.Cross(Vector3.up, flat.normalized)) * flat.normalized);
            transform.position += transform.forward * (Stats.Length * 0.12f);
            body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
        }

        void OnDisable() { ground.Remove(this); }

        public static Weapon FindNearestGround(Vector3 pos, float maxDist)
        {
            Weapon best = null;
            float bestD = maxDist * maxDist;
            foreach (var w in ground)
            {
                if (w == null || !w.CanBePickedUp) continue;
                Vector3 d = w.transform.position - pos;
                d.y = 0f;
                float sq = d.sqrMagnitude;
                if (sq <= bestD) { bestD = sq; best = w; }
            }
            return best;
        }
    }
}
