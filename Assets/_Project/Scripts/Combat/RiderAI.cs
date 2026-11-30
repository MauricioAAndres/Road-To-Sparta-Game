using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>
    /// A rider who fights from the saddle (the Persian scouts of the road). He does not stand and trade blows: he picks a
    /// man, gallops at him passing a little to one side, swings as he goes by (the horse's speed in the blow, and the
    /// men in its way knocked aside), rides on a dozen metres, wheels round and comes again. A heavy blow, a kick or a
    /// spear thrust that gets through throws him out of the saddle (<see cref="Fighter.Unhorsable"/>); on his feet the
    /// ordinary <see cref="EnemyAI"/> takes over and his horse stays where it is, for whoever wants it.
    /// </summary>
    [RequireComponent(typeof(Fighter))]
    public class RiderAI : MonoBehaviour
    {
        enum Phase { Charge, Pass }

        /// <summary>Waiting (sat on the horse, still) until something sets this.</summary>
        [System.NonSerialized] public bool Active;
        /// <summary>Never goes for this one (the messenger: the hoplites are the ones who must stop them).</summary>
        [System.NonSerialized] public Fighter Ignore;
        /// <summary>How far past his man he rides before he turns (s at the gallop).</summary>
        public float PassTime = 1.4f;

        /// <summary>For tests: charges made, swings made, times stuck against something.</summary>
        public int Charges { get; private set; }
        public int Swings { get; private set; }
        public int Unstuck { get; private set; }
        public Fighter Target { get; private set; }

        Fighter self;
        EnemyAI foot;
        Phase phase;
        float retargetIn, passUntil, attackCd, side = 1f, stuckFor;
        Vector3 passDir;
        bool swungThisPass;

        void Awake()
        {
            self = GetComponent<Fighter>();
            foot = GetComponent<EnemyAI>();
        }

        void Start()
        {
            if (self.Mounted != null && foot != null) foot.enabled = false;
            self.Unhorsable = true;
        }

        void Update()
        {
            if (self == null) return;
            if (!self.IsAlive) { enabled = false; return; }
            if (self.Mounted == null)
            {
                // thrown (or got down): on foot, like any other
                if (!self.KnockedOut)
                {
                    if (foot != null) { foot.Ignore = Ignore; foot.enabled = true; }
                    enabled = false;
                }
                return;
            }
            if (foot != null && foot.enabled) foot.enabled = false;
            self.WalkMode = false;
            if (!Active) { self.Move(Vector3.zero); return; }
            float dt = Time.deltaTime;
            attackCd -= dt;

            retargetIn -= dt;
            if (retargetIn <= 0f || Target == null || !Target.IsAlive || Target.KnockedOut)
            {
                retargetIn = 0.6f;
                var t = FindTarget();
                if (t != Target && phase == Phase.Charge) swungThisPass = false;
                Target = t;
            }
            if (Target == null) { self.Move(Vector3.zero); return; }

            Vector3 me = transform.position;
            Vector3 to = Target.transform.position - me; to.y = 0f;
            float dist = to.magnitude;
            Vector3 dir = dist > 0.01f ? to / dist : transform.forward;
            Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
            float reach = self.ActiveStats.Reach + 0.5f + self.Radius + Target.Radius;

            if (phase == Phase.Charge)
            {
                // at him, a little to one side: the blow goes down past the horse's shoulder
                Vector3 across = Vector3.Cross(Vector3.up, dir) * side;
                float offset = Mathf.Clamp01((dist - 2f) / 10f) * 1.4f;
                Vector3 aim = Target.transform.position + across * offset - me; aim.y = 0f;
                self.Move(aim.sqrMagnitude > 0.01f ? aim.normalized : dir);
                if (!swungThisPass && attackCd <= 0f && dist <= reach + 0.9f && Vector3.Angle(fwd, dir) < 105f)
                {
                    var type = Random.value < 0.35f ? AttackType.Heavy : AttackType.Light;
                    if (self.TryAttack(type)) { Swings++; swungThisPass = true; attackCd = 1.1f; }
                }
                // gone by him (or right on him): ride on, then come again
                if ((Vector3.Dot(fwd, to) < 0f && dist < 7f) || dist < 1.2f || (swungThisPass && !self.IsAttacking && dist < 4f))
                {
                    phase = Phase.Pass;
                    passDir = fwd;
                    passUntil = Time.time + PassTime * Random.Range(0.8f, 1.25f);
                    Charges++;
                }
            }
            else
            {
                self.Move(passDir);
                if (Time.time >= passUntil)
                {
                    phase = Phase.Charge;
                    swungThisPass = false;
                    side = Random.value < 0.5f ? -1f : 1f;
                    retargetIn = 0f;
                }
            }

            // against a wall, a rock, a cart: wheel away from it
            if (self.RideSpeedNow < 1.2f && !self.IsAttacking && self.State != FighterState.Stagger && self.State != FighterState.Stunned)
            {
                stuckFor += dt;
                if (stuckFor > 1.3f)
                {
                    stuckFor = 0f;
                    Unstuck++;
                    phase = Phase.Pass;
                    passDir = Quaternion.Euler(0f, Random.value < 0.5f ? 130f : -130f, 0f) * fwd;
                    passUntil = Time.time + 1.3f;
                }
            }
            else stuckFor = 0f;
        }

        Fighter FindTarget()
        {
            Fighter best = null;
            float bestD = 70f;
            foreach (var f in Fighter.All)
            {
                if (f == null || f == self || f == Ignore || !f.IsAlive || f.KnockedOut || f.TeamId == self.TeamId || f.Spectator || f.Harmless) continue;
                if (!f.isActiveAndEnabled) continue;
                float d = Vector3.Distance(f.transform.position, transform.position);
                if (f == Target) d -= 3f; // keeps to his man a while
                if (d < bestD) { bestD = d; best = f; }
            }
            return best;
        }
    }
}
