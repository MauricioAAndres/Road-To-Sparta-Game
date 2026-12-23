using System.Collections.Generic;
using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>
    /// From behind, crouching (C), with a dagger on you (in the hand, the second weapon or the pack): E taps to knock a
    /// foe out cold (ABATIR), E held to kill him (EJECUTAR). Only men who fight (with their own wits, an <see cref="EnemyAI"/>),
    /// not beasts, the city's people or the companions. Online only the host's game (it runs the foes); the
    /// knock-downs and deaths reach the others as usual; but in Thebes, where a guest's guards are his own while they are
    /// calm, he may too, and tells the host's game.
    /// </summary>
    public static class Takedown
    {
        public const float Reach = 1.7f;
        /// <summary>Held this long, E kills.</summary>
        public const float HoldToKill = 0.55f;
        /// <summary>How long a man knocked out stays down (seconds).</summary>
        public const float OutCold = 75f;

        public static int KnockedOut { get; private set; }
        /// <summary>On his way to wake a comrade (his own walk is the waking's, not his patrol's).</summary>
        public static bool Helping(Fighter f) => TakedownWake.Helpers.Contains(f);
        public static int Executed { get; private set; }
        /// <summary>While the blow from behind lands (nobody saw it: it raises no alarm).</summary>
        public static bool Silent { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { KnockedOut = 0; Executed = 0; }

        static bool Here { get { var ns = Gladiator.Net.NetSession.Instance; return ns == null || !ns.Active || ns.IsHost || InThebes; } }
        static bool InThebes => Gladiator.Arena.ThebesWatch.Instance != null;
        static bool Guest { get { var ns = Gladiator.Net.NetSession.Instance; return ns != null && ns.Active && !ns.IsHost; } }

        static bool IsDagger(WeaponStats s) => s != null && s.Shape == WeaponShape.Dagger;

        /// <summary>A dagger on him: in the hand, as the second weapon or in the pack.</summary>
        public static bool HasDagger(Fighter p)
        {
            if (p == null) return false;
            if (p.CurrentWeapon != null && IsDagger(p.CurrentWeapon.Stats)) return true;
            var s = Pack.Second(p);
            if (s != null && IsDagger(s.Stats)) return true;
            foreach (var k in Pack.Items) if (IsDagger(Pack.WeaponOf(k))) return true;
            return false;
        }

        /// <summary>Free to do it now (crouching, on his feet, hands free).</summary>
        public static bool CanDo(Fighter by) =>
            by != null && Here && by.IsAlive && by.Crouching && !by.KnockedOut && !by.Ragdolled && !by.InActivity
            && by.Hauling == null && by.Mounted == null && by.IsGrounded;

        /// <summary>Can be taken from behind.</summary>
        public static bool Victim(Fighter by, Fighter f)
        {
            if (f == null || f == by || !f.gameObject.activeInHierarchy || !f.IsAlive || f.KnockedOut || f.Ragdolled) return false;
            if (f.TeamId == by.TeamId || f.Mounted != null || f.VanishWeaponsOnDeath || f.HauledBy != null) return false;
            if (f.GetComponent<EnemyAI>() == null || f.GetComponent<Gladiator.Net.RemoteFighter>() != null) return false;
            if (Guest && (!InThebes || Gladiator.Arena.ThebesWatch.Instance.IndexOf(f) < 0)) return false;
            return true;
        }

        /// <summary>The foe right in front of him with his back turned (null: none).</summary>
        public static Fighter Target(Fighter by)
        {
            if (!CanDo(by) || !HasDagger(by)) return null;
            Vector3 p = by.transform.position;
            Fighter best = null;
            float bd = Reach;
            foreach (var f in Fighter.All)
            {
                if (!Victim(by, f)) continue;
                Vector3 d = f.transform.position - p;
                if (Mathf.Abs(d.y) > 1.2f) continue;
                d.y = 0f;
                float m = d.magnitude;
                if (m >= bd || m < 0.05f) continue;
                Vector3 dir = d / m;
                // he looks away from us, and we look at him
                if (Vector3.Dot(f.transform.forward, dir) < 0.35f) continue;
                if (Vector3.Dot(by.transform.forward, dir) < 0.2f && m > 0.9f) continue;
                bd = m; best = f;
            }
            return best;
        }

        /// <summary>Tap: out cold for a good while. Held: dead.</summary>
        public static bool Do(Fighter by, Fighter f, bool kill)
        {
            if (!CanDo(by) || !Victim(by, f)) return false;
            Vector3 dir = f.transform.position - by.transform.position; dir.y = 0f;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : by.transform.forward;
            by.SetFacing(dir);
            if (Guest)
            {
                // he falls here at once; the host's game does it to its own, and shows him from then on
                if (!Gladiator.Arena.ThebesWatch.Instance.SendTakedown(f, kill, dir)) return false;
                f.NoKnockDown = false;
                f.KnockDown(dir, OutCold);
                if (Audio.AudioManager.Instance != null) Audio.AudioManager.Instance.Play(kill ? "swing_heavy" : "pickup", by.transform.position, 0.65f, 0.05f, kill ? 1.2f : 0.5f);
                return true;
            }
            return Apply(by, f, kill, dir);
        }

        /// <summary>The thing itself (the game that runs the foes).</summary>
        public static bool Apply(Fighter by, Fighter f, bool kill, Vector3 dir)
        {
            if (kill)
            {
                f.NoKnockDown = false;
                Silent = true;
                try { f.ReceiveHit(by, f.Health.Max * 20f, AttackType.Heavy, dir); } finally { Silent = false; }
                if (f.IsAlive) f.Health.TakeDamage(f.Health.Current + 1f);
                Executed++;
                if (Audio.AudioManager.Instance != null) Audio.AudioManager.Instance.Play("swing_heavy", by.transform.position, 0.6f, 0.05f, 1.2f);
                Debug.Log($"[TAKEDOWN] {by.DisplayName} kills {f.DisplayName} from behind (dead: {!f.IsAlive})");
            }
            else
            {
                f.NoKnockDown = false;
                bool down = f.KnockDown(dir, OutCold);
                if (!down) return false;
                KnockedOut++;
                TakedownWake.Add(f); // his comrades may wake him
                if (Audio.AudioManager.Instance != null) Audio.AudioManager.Instance.Play("pickup", by.transform.position, 0.7f, 0.05f, 0.5f);
                Debug.Log($"[TAKEDOWN] {by.DisplayName} knocks {f.DisplayName} out cold from behind ({OutCold:0} s)");
            }
            return true;
        }
    }
    /// <summary>
    /// The men knocked out from behind are not left lying there: a comrade of theirs (the same side, his own wits, on his
    /// feet) who sees one within <see cref="Sees"/> m goes to him, kneels and shakes him awake. Online the host's game
    /// (it runs the foes).
    /// </summary>
    public class TakedownWake : MonoBehaviour
    {
        public const float Sees = 18f, Shake = 2.5f;

        class Down { public Fighter F; public Fighter Helper; public bool HadWits; public float Kneel, LookT; }
        readonly List<Down> down = new List<Down>();
        static TakedownWake instance;
        public static readonly HashSet<Fighter> Helpers = new HashSet<Fighter>();
        public static int Woken { get; private set; }
        public static string LastWoken { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; Helpers.Clear(); Woken = 0; LastWoken = null; }

        public static void Add(Fighter f)
        {
            if (f == null) return;
            if (instance == null) instance = new GameObject("TakedownWake").AddComponent<TakedownWake>();
            foreach (var d in instance.down) if (d.F == f) return;
            instance.down.Add(new Down { F = f, LookT = 1.5f });
        }

        /// <summary>Who is the nearest helper on the way to <paramref name="f"/> (null: nobody yet).</summary>
        public static Fighter HelperOf(Fighter f)
        {
            if (instance == null) return null;
            foreach (var d in instance.down) if (d.F == f) return d.Helper;
            return null;
        }

        void OnDestroy() { if (instance == this) instance = null; foreach (var d in down) Let(d); }

        static Vector3 Body(Fighter f) => f.Rag != null && f.Rag.Active ? f.Rag.Center : f.transform.position;

        void Let(Down d)
        {
            var h = d.Helper;
            d.Helper = null;
            if (h == null) return;
            Helpers.Remove(h);
            if (h.IsAlive) { h.SetCrouch(false); h.Move(Vector3.zero); }
            var ai = h.GetComponent<EnemyAI>();
            if (ai != null && d.HadWits) ai.enabled = true;
        }

        static bool CanHelp(Fighter h, Fighter victim)
        {
            if (h == null || h == victim || !h.gameObject.activeInHierarchy || !h.IsAlive || h.KnockedOut || h.Ragdolled) return false;
            if (h.TeamId != victim.TeamId || Helpers.Contains(h) || h.Mounted != null || h.Hauling != null || h.InActivity) return false;
            if (h.GetComponent<EnemyAI>() == null || h.GetComponent<Gladiator.Net.RemoteFighter>() != null) return false;
            return true;
        }

        void Update()
        {
            var ns = Gladiator.Net.NetSession.Instance;
            if (ns != null && ns.Active && !ns.IsHost) return;
            float dt = Time.deltaTime;
            for (int i = down.Count - 1; i >= 0; i--)
            {
                var d = down[i];
                var f = d.F;
                // up by himself, dead, gone, or on someone's shoulder: nothing to do
                if (f == null || !f.IsAlive || !f.KnockedOut || !f.gameObject.activeInHierarchy)
                {
                    Let(d); down.RemoveAt(i); continue;
                }
                if (f.HauledBy != null) { Let(d); continue; }
                Vector3 body = Body(f);
                if (d.Helper == null)
                {
                    if ((d.LookT -= dt) > 0f) continue;
                    d.LookT = 0.5f;
                    Fighter best = null; float bd = Sees;
                    foreach (var h in Fighter.All)
                    {
                        if (!CanHelp(h, f)) continue;
                        Vector3 to = body - h.transform.position; to.y = 0f;
                        float m = to.magnitude;
                        if (m >= bd) continue;
                        // in plain sight of him (not through a wall)
                        Vector3 eye = h.transform.position + Vector3.up * 1.6f;
                        Vector3 tgt = body + Vector3.up * 0.3f;
                        if (Physics.Linecast(eye, tgt, out var hit, Ragdoll.GroundMask, QueryTriggerInteraction.Ignore) && (hit.point - tgt).magnitude > 0.8f) continue;
                        bd = m; best = h;
                    }
                    if (best == null) continue;
                    d.Helper = best; d.Kneel = 0f;
                    Helpers.Add(best);
                    var ai = best.GetComponent<EnemyAI>();
                    d.HadWits = ai != null && ai.enabled;
                    if (ai != null) ai.enabled = false;
                    Debug.Log($"[TAKEDOWN] {best.DisplayName} sees {f.DisplayName} lying there ({bd:0.0} m) and goes to wake him");
                    continue;
                }
                var w = d.Helper;
                if (!CanHelpStill(w)) { Let(d); continue; }
                Vector3 go = body - w.transform.position; go.y = 0f;
                if (go.magnitude > 1.3f)
                {
                    d.Kneel = 0f;
                    w.SetCrouch(false);
                    w.WalkMode = false;
                    w.Move(go.normalized);
                    w.SetFacing(go);
                    continue;
                }
                w.Move(Vector3.zero);
                w.SetFacing(go);
                w.SetCrouch(true);
                d.Kneel += dt;
                if (d.Kneel < Shake) continue;
                f.WakeUp(0.6f);
                Woken++; LastWoken = f.DisplayName;
                Debug.Log($"[TAKEDOWN] {w.DisplayName} wakes {f.DisplayName}");
                var hud = FindAnyObjectByType<Gladiator.UI.GameHUD>();
                var pcl = FindAnyObjectByType<PlayerController>(); var me = pcl != null ? pcl.GetComponent<Fighter>() : null;
                if (hud != null && me != null && (me.transform.position - f.transform.position).magnitude < 45f)
                    hud.ShowMessage(w.DisplayName.ToUpperInvariant() + " DESPIERTA A " + f.DisplayName.ToUpperInvariant(), 2.5f);
                Let(d);
                down.RemoveAt(i);
            }
        }

        static bool CanHelpStill(Fighter h) => h != null && h.gameObject.activeInHierarchy && h.IsAlive && !h.KnockedOut && !h.Ragdolled && h.Mounted == null;
    }

}
