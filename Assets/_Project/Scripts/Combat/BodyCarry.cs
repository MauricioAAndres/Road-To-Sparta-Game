using System.Collections.Generic;
using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>
    /// The fallen (the dead, and the knocked out while they lie there: enemies, companions, wolves and boars, not a
    /// bear) can be lifted onto the shoulder with E, carried at a slower walk (no running, no jumping, the weapon put
    /// away), put down with E or a tap of G, or hurled with an attack (or G held): a body that flies into a foe throws
    /// him down. The rag doll does the hanging: its pelvis is pinned over the carrier's right shoulder and the rest
    /// swings. Online every game hangs its own copy of the body on that player's shoulder ("CRY" through
    /// <see cref="Gladiator.Net.NetArena"/>): only the dead the host's game runs can be lifted, and the host's game decides
    /// who a thrown body bowls over (the knock-downs go to the others as usual).
    /// </summary>
    public static class BodyCarry
    {
        /// <summary>Heavier than this cannot be lifted (kg).</summary>
        public const float MaxKg = 100f;
        public const float Reach = 2f;

        static bool Online { get { var ns = Gladiator.Net.NetSession.Instance; return ns != null && ns.Active; } }
        static Gladiator.Net.NetArena Net => Online ? Gladiator.Net.NetArena.Instance : null;
        /// <summary>This game's own fighter (not another player's copy).</summary>
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward; }
        static bool Mine(Fighter by) => by != null && by.GetComponent<Gladiator.Net.RemoteFighter>() == null;

        /// <summary>Lying there to be lifted. Online: only the dead the host's game runs (every game has its copy of them).</summary>
        public static bool Liftable(Fighter f)
        {
            if (f == null || !f.gameObject.activeInHierarchy || (f.IsAlive && !f.KnockedOut) || f.HauledBy != null
                || f.BodyKg > MaxKg || f.Rag == null || !f.Rag.Active) return false;
            if (!Online) return true;
            var n = Gladiator.Net.NetArena.Instance;
            return !f.IsAlive && n != null && n.CarryId(f) >= 0;
        }

        /// <summary>Free to lift something now.</summary>
        public static bool CanLift(Fighter by) =>
            by != null && by.IsAlive && !by.KnockedOut && !by.Ragdolled && !by.InActivity && !by.HandsFull && by.Mounted == null
            && by.IsGrounded && (by.State == FighterState.Idle || by.State == FighterState.Blocking);

        /// <summary>The nearest fallen body within reach.</summary>
        public static Fighter Nearest(Fighter by, float range = Reach)
        {
            if (by == null) return null;
            Vector3 p = by.transform.position;
            Fighter best = null;
            float bd = range;
            foreach (var f in Fighter.All)
            {
                if (f == null || f == by || !Liftable(f)) continue;
                Vector3 c = f.Rag.Center;
                if (Mathf.Abs(c.y - p.y - 0.2f) > 1.3f) continue;
                Vector3 d = c - p; d.y = 0f;
                float m = d.magnitude;
                if (m < bd) { bd = m; best = f; }
            }
            return best;
        }

        /// <summary>How the load slows the walk (a wolf a little, a man a lot).</summary>
        public static float SlowFor(Fighter f) => f == null ? 1f : Mathf.Lerp(0.72f, 0.5f, Mathf.InverseLerp(30f, MaxKg, f.BodyKg));

        public static bool PickUp(Fighter by, Fighter f)
        {
            if (!Liftable(f) || !CanLift(by)) return false;
            if (by.CurrentWeapon != null && !by.Sheathed) by.SetSheathed(true);
            Attach(by, f);
            if (Mine(by)) Net?.SendCarry("pick", f, Vector3.zero);
            return true;
        }

        /// <summary>Onto <paramref name="by"/>'s shoulder (also another player's copy, as his game says).</summary>
        public static void Attach(Fighter by, Fighter f)
        {
            if (by == null || f == null || f.Rag == null || !f.Rag.Active) return;
            if (by.Hauling != null && by.Hauling != f) Lose(by, false);
            by.Hauling = f;
            f.HauledBy = by;
            f.Rag.Hold(by.transform);
            var c = by.GetComponent<BodyCarrier>();
            if (c == null) c = by.gameObject.AddComponent<BodyCarrier>();
            c.enabled = true;
            if (Audio.AudioManager.Instance != null) Audio.AudioManager.Instance.Play("pickup", by.transform.position, 0.7f, 0.08f, 0.6f);
            Debug.Log($"[CARRY] {by.DisplayName} lifts {f.DisplayName} ({(f.IsAlive ? "knocked out" : "dead")}, {f.BodyKg:0} kg){(Mine(by) ? "" : " (over the net)")}");
        }

        /// <summary>Put it down in front.</summary>
        public static void Drop(Fighter by)
        {
            if (by == null || by.Hauling == null) return;
            Let(by, by.transform.forward * 0.9f + Vector3.up * 0.4f, false);
        }

        /// <summary>Hurl it forwards: the lighter, the further.</summary>
        public static void Throw(Fighter by)
        {
            if (by == null || by.Hauling == null) return;
            float s = Mathf.Lerp(9f, 4.5f, Mathf.InverseLerp(30f, MaxKg, by.Hauling.BodyKg));
            Let(by, by.transform.forward * s + Vector3.up * 3.2f, true);
        }

        static void Let(Fighter by, Vector3 v, bool thrown)
        {
            if (by.Hauling == null) return;
            if (Mine(by)) Net?.SendCarry(thrown ? "throw" : "drop", by.Hauling, v);
            Release(by, v, thrown);
        }

        /// <summary>Let go with this speed (also another player's copy, as his game says).</summary>
        public static void Release(Fighter by, Vector3 v, bool thrown)
        {
            var f = by != null ? by.Hauling : null;
            if (f == null) return;
            by.Hauling = null;
            f.HauledBy = null;
            if (f.Rag != null) f.Rag.Unhold(v);
            Debug.Log($"[CARRY] {by.DisplayName} {(thrown ? "throws" : "puts down")} {f.DisplayName}{(Mine(by) ? "" : " (over the net)")} at {v.magnitude:0.0} m/s, facing {Vector3.SignedAngle(Flat(by.transform.forward), Flat(v), Vector3.up):0} deg off; pelvis {(f.Rag != null && f.Rag.Hips != null ? f.Rag.Hips.position.y - by.transform.position.y : -9f):0.00} chest {(f.Rag != null && f.Rag.Chest != null ? f.Rag.Chest.position.y - by.transform.position.y : -9f):0.00} m up");
            if (thrown)
            {
                if (Audio.AudioManager.Instance != null) Audio.AudioManager.Instance.Play("swing_heavy", by.transform.position, 0.9f, 0.05f, 0.75f);
                var c = by.GetComponent<BodyCarrier>();
                if (c != null) c.Flying(f);
            }
        }

        /// <summary>Let go without a word (the carrier fell, the body woke up or is gone); <paramref name="tell"/>: the other games hear of it.</summary>
        public static void Lose(Fighter by, bool tell = true)
        {
            if (by == null || by.Hauling == null) return;
            Vector3 v = by.transform.forward * 0.5f;
            if (tell && Mine(by)) Net?.SendCarry("drop", by.Hauling, v);
            Release(by, v, false);
        }
    }

    /// <summary>On whoever has carried a body: lets go when he cannot hold it, and follows what he threw.</summary>
    public class BodyCarrier : MonoBehaviour
    {
        class Flight { public Fighter Body; public float Until; public readonly HashSet<Fighter> Hit = new HashSet<Fighter>(); }

        Fighter f;
        readonly List<Flight> flights = new List<Flight>();

        /// <summary>Who decides what a body in the air strikes: offline this game, online the host's (it runs the foes).</summary>
        static bool HitsHere { get { var ns = Gladiator.Net.NetSession.Instance; return ns == null || !ns.Active || ns.IsHost; } }

        void Awake() { f = GetComponent<Fighter>(); }

        public void Flying(Fighter body) { if (HitsHere) flights.Add(new Flight { Body = body, Until = Time.time + 1.6f }); }

        void LateUpdate()
        {
            if (f == null) return;
            var b = f.Hauling;
            if (b == null) return;
            bool cannot = !f.IsAlive || f.KnockedOut || f.Ragdolled || f.InActivity || f.Mounted != null
                          || f.State == FighterState.Stagger || f.State == FighterState.Stunned;
            bool gone = !b.gameObject.activeInHierarchy || (b.IsAlive && !b.KnockedOut) || b.Rag == null || !b.Rag.Active || !b.Rag.Held;
            if (cannot || gone)
            {
                Debug.Log($"[CARRY] {f.DisplayName} lets go of {b.DisplayName} ({(cannot ? "cannot hold it" : "it is up or gone")})");
                BodyCarry.Lose(f);
            }
        }

        void FixedUpdate()
        {
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                var fl = flights[i];
                if (fl.Body == null || Time.time > fl.Until || fl.Body.Rag == null || !fl.Body.Rag.Active || fl.Body.HauledBy != null) { flights.RemoveAt(i); continue; }
                Vector3 c = fl.Body.Rag.Center;
                foreach (var o in Fighter.All)
                {
                    if (o == null || o == f || o == fl.Body || !o.IsAlive || o.KnockedOut || fl.Hit.Contains(o)) continue;
                    if (f != null && o.TeamId == f.TeamId) continue; // a companion is not bowled over
                    if (o.GetComponent<Gladiator.Net.RemoteFighter>() != null) continue; // another player's copy: his own game
                    // against the whole standing man, from the shins to the head
                    Vector3 feet = o.transform.position;
                    Vector3 near = new Vector3(feet.x, Mathf.Clamp(c.y, feet.y + 0.3f, feet.y + 1.7f), feet.z);
                    Vector3 d = near - c;
                    if (d.sqrMagnitude > 0.85f * 0.85f) continue;
                    fl.Hit.Add(o);
                    Vector3 dir = d; dir.y = 0f;
                    dir = dir.sqrMagnitude > 0.001f ? dir.normalized : (f != null ? f.transform.forward : Vector3.forward);
                    o.ReceiveHit(f, Mathf.Clamp(fl.Body.BodyKg * 0.1f, 3f, 9f), AttackType.Heavy, dir);
                    bool down = o.KnockDown(dir, 1.6f);
                    Debug.Log($"[CARRY] the thrown {fl.Body.DisplayName} strikes {o.DisplayName} (thrown down: {down})");
                }
            }
        }
    }
}
