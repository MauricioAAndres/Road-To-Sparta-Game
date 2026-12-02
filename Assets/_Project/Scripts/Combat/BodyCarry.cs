using System.Collections.Generic;
using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>
    /// The fallen (the dead, and the knocked out while they lie there: enemies, companions, wolves and boars, not a
    /// bear) can be lifted onto the shoulder with E, carried at a slower walk (no running, no jumping, the weapon put
    /// away), put down with E or a tap of G, or hurled with an attack (or G held): a body that flies into a foe throws
    /// him down. The rag doll does the hanging: its pelvis is pinned over the carrier's right shoulder and the rest
    /// swings. Offline only for now (the bodies are not shared over the net).
    /// </summary>
    public static class BodyCarry
    {
        /// <summary>Heavier than this cannot be lifted (kg).</summary>
        public const float MaxKg = 100f;
        public const float Reach = 2f;

        static bool Online { get { var ns = Gladiator.Net.NetSession.Instance; return ns != null && ns.Active; } }

        /// <summary>Lying there to be lifted.</summary>
        public static bool Liftable(Fighter f) =>
            f != null && f.gameObject.activeInHierarchy && (!f.IsAlive || f.KnockedOut) && f.HauledBy == null
            && f.BodyKg <= MaxKg && f.Rag != null && f.Rag.Active;

        /// <summary>Free to lift something now.</summary>
        public static bool CanLift(Fighter by) =>
            by != null && by.IsAlive && !by.KnockedOut && !by.Ragdolled && !by.InActivity && !by.HandsFull && by.Mounted == null
            && by.IsGrounded && (by.State == FighterState.Idle || by.State == FighterState.Blocking);

        /// <summary>The nearest fallen body within reach (null online).</summary>
        public static Fighter Nearest(Fighter by, float range = Reach)
        {
            if (by == null || Online) return null;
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
            by.Hauling = f;
            f.HauledBy = by;
            f.Rag.Hold(by.transform);
            var c = by.GetComponent<BodyCarrier>();
            if (c == null) c = by.gameObject.AddComponent<BodyCarrier>();
            c.enabled = true;
            if (Audio.AudioManager.Instance != null) Audio.AudioManager.Instance.Play("pickup", by.transform.position, 0.7f, 0.08f, 0.6f);
            Debug.Log($"[CARRY] {by.DisplayName} lifts {f.DisplayName} ({(f.IsAlive ? "knocked out" : "dead")}, {f.BodyKg:0} kg)");
            return true;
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
            if (Audio.AudioManager.Instance != null) Audio.AudioManager.Instance.Play("swing_heavy", by.transform.position, 0.9f, 0.05f, 0.75f);
        }

        static void Let(Fighter by, Vector3 v, bool thrown)
        {
            var f = by.Hauling;
            by.Hauling = null;
            if (f == null) return;
            f.HauledBy = null;
            if (f.Rag != null) f.Rag.Unhold(v);
            Debug.Log($"[CARRY] {by.DisplayName} {(thrown ? "throws" : "puts down")} {f.DisplayName}");
            if (thrown) { var c = by.GetComponent<BodyCarrier>(); if (c != null) c.Flying(f); }
        }

        /// <summary>Let go without a word (the carrier fell, the body woke up or is gone).</summary>
        public static void Lose(Fighter by)
        {
            if (by == null) return;
            var f = by.Hauling;
            by.Hauling = null;
            if (f == null) return;
            f.HauledBy = null;
            if (f.Rag != null) f.Rag.Unhold(by.transform.forward * 0.5f);
        }
    }

    /// <summary>On whoever has carried a body: lets go when he cannot hold it, and follows what he threw.</summary>
    public class BodyCarrier : MonoBehaviour
    {
        class Flight { public Fighter Body; public float Until; public readonly HashSet<Fighter> Hit = new HashSet<Fighter>(); }

        Fighter f;
        readonly List<Flight> flights = new List<Flight>();

        void Awake() { f = GetComponent<Fighter>(); }

        public void Flying(Fighter body) { flights.Add(new Flight { Body = body, Until = Time.time + 1.6f }); }

        void LateUpdate()
        {
            if (f == null) return;
            var b = f.Hauling;
            if (b == null) return;
            bool cannot = !f.IsAlive || f.KnockedOut || f.Ragdolled || f.InActivity || f.Mounted != null
                          || f.State == FighterState.Stagger || f.State == FighterState.Stunned;
            bool gone = b == null || !b.gameObject.activeInHierarchy || (b.IsAlive && !b.KnockedOut) || b.Rag == null || !b.Rag.Active || !b.Rag.Held;
            if (cannot || gone)
            {
                Debug.Log($"[CARRY] {f.DisplayName} lets go of {(b != null ? b.DisplayName : "it")} ({(cannot ? "cannot hold it" : "it is up or gone")})");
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
                    Vector3 d = o.transform.position + Vector3.up * 0.9f - c;
                    if (d.sqrMagnitude > 0.95f * 0.95f) continue;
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
