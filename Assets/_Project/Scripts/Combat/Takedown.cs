using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>
    /// From behind, crouching (C), with a dagger on you (in the hand, the second weapon or the pack): E taps to knock a
    /// foe out cold (ABATIR), E held to kill him (EJECUTAR). Only men who fight (with their own wits, an <see cref="EnemyAI"/>),
    /// not beasts, the city's people or the companions. Online only the host's game (it runs the foes); the
    /// knock-downs and deaths reach the others as usual.
    /// </summary>
    public static class Takedown
    {
        public const float Reach = 1.7f;
        /// <summary>Held this long, E kills.</summary>
        public const float HoldToKill = 0.55f;
        /// <summary>How long a man knocked out stays down (seconds).</summary>
        public const float OutCold = 75f;

        public static int KnockedOut { get; private set; }
        public static int Executed { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { KnockedOut = 0; Executed = 0; }

        static bool Here { get { var ns = Gladiator.Net.NetSession.Instance; return ns == null || !ns.Active || ns.IsHost; } }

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
            if (kill)
            {
                f.NoKnockDown = false;
                f.ReceiveHit(by, f.Health.Max * 20f, AttackType.Heavy, dir);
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
                if (Audio.AudioManager.Instance != null) Audio.AudioManager.Instance.Play("pickup", by.transform.position, 0.7f, 0.05f, 0.5f);
                Debug.Log($"[TAKEDOWN] {by.DisplayName} knocks {f.DisplayName} out cold from behind ({OutCold:0} s)");
            }
            return true;
        }
    }
}
