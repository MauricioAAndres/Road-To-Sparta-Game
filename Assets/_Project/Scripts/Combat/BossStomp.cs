using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>
    /// A boss does not let himself be cut down from the saddle: whoever swings at him from a horse (or hits him from
    /// one) gets a stomp that shakes the ground round him, or a heavy blow, and every rider near is thrown off his horse
    /// and hurt. So the bosses must be fought on foot.
    /// </summary>
    public class BossStomp : MonoBehaviour
    {
        public const float Radius = 5.5f, Windup = 0.45f, Cooldown = 2.2f, HurtFrac = 0.12f;
        Fighter self;
        float next, fireAt = -1f;
        Fighter rider;
        /// <summary>For the tests: how many stomps, how many riders thrown off.</summary>
        public static int Stomps, Thrown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Stomps = 0; Thrown = 0; }

        public static BossStomp Make(Fighter f)
        {
            if (f == null) return null;
            var s = f.GetComponent<BossStomp>() ?? f.gameObject.AddComponent<BossStomp>();
            s.self = f;
            return s;
        }

        void OnEnable()
        {
            Fighter.AnyHitResolved += OnHit;
            Fighter.AnyAttackStarted += OnSwing;
        }
        void OnDisable()
        {
            Fighter.AnyHitResolved -= OnHit;
            Fighter.AnyAttackStarted -= OnSwing;
        }

        void OnHit(HitResult r) { if (r.Target == self && r.Attacker != null && r.Attacker.Mounted != null) Provoke(r.Attacker); }

        void OnSwing(Fighter who, AttackType t)
        {
            if (who == null || who == self || who.Mounted == null || self == null || !self.IsFoe(who)) return;
            Vector3 d = who.transform.position - transform.position; d.y = 0f;
            if (d.magnitude < Radius + 1.5f) Provoke(who);
        }

        /// <summary>A rider went for him: the stomp comes (unless he is down, or just did one).</summary>
        void Provoke(Fighter who)
        {
            if (self == null || !self.IsAlive || self.KnockedOut || Time.time < next || fireAt >= 0f) return;
            rider = who;
            fireAt = Time.time + Windup;
            next = Time.time + Cooldown;
            Vector3 to = who.transform.position - transform.position; to.y = 0f;
            if (to.sqrMagnitude > 0.01f) self.SetFacing(to);
            self.TryAttack(AttackType.Heavy); // the heavy blow comes down with it (if he can swing now)
        }

        void Update()
        {
            if (fireAt < 0f || Time.time < fireAt) return;
            fireAt = -1f;
            if (self == null || !self.IsAlive || self.KnockedOut) return;
            Stomps++;
            Gladiator.Audio.AudioManager.At3D("gate_crash", transform.position, 0.8f);
            Gladiator.Arena.ArenaCamera.Shake(0.35f);
            int thrown = 0;
            foreach (var f in Fighter.All)
            {
                if (f == null || f == self || !f.IsAlive || f.Mounted == null || !self.IsFoe(f)) continue;
                Vector3 d = f.transform.position - transform.position; d.y = 0f;
                if (d.magnitude > Radius && f != rider) continue;
                if (f == rider && d.magnitude > Radius + 3f) continue; // he rode off in time
                f.Health.TakeDamage(f.Health.Max * HurtFrac);
                f.KnockDown(d.sqrMagnitude > 0.01f ? d.normalized : -f.transform.forward, 1.8f);
                thrown++;
            }
            Thrown += thrown;
            Debug.Log($"[BOSS] {self.DisplayName} stomps: {thrown} rider(s) thrown from the saddle");
        }

    }
}
