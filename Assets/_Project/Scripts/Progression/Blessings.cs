using System;
using Gladiator.Combat;
using UnityEngine;

namespace Gladiator.Progression
{
    public enum God { None, Ares, Athena, Hermes, Apollo }

    /// <summary>
    /// A god's favour, bought with an offering at a temple's altar: one at a time, for <see cref="Minutes"/> minutes of
    /// play (it follows you from the town to the road and the arena).
    ///   ARES    - +20% damage.
    ///   ATENEA  - +25% health.
    ///   HERMES  - +15% attack and running speed.
    ///   APOLO   - healed at once, and +50% experience.
    /// </summary>
    public static class Blessings
    {
        public const float Minutes = 8f;
        public static God Active { get; private set; }
        static float until; // unscaled seconds since start

        public static readonly (God god, string name, string what, int price)[] Offers =
        {
            (God.Ares, "ARES", "+20% DE DAÑO", 30),
            (God.Athena, "ATENEA", "+25% DE VIDA", 30),
            (God.Hermes, "HERMES", "+15% DE VELOCIDAD AL ATACAR Y AL CORRER", 25),
            (God.Apollo, "APOLO", "TE CURA DEL TODO Y +50% DE EXPERIENCIA", 25),
        };

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Active = God.None; until = 0f; Changed = null; Artemis = false; }

        /// <summary>Seconds of favour left (0: none).</summary>
        public static float Left
        {
            get
            {
                if (Active == God.None) return 0f;
                float l = until - Time.unscaledTime;
                if (l <= 0f) { Active = God.None; Changed?.Invoke(); return 0f; }
                return l;
            }
        }

        public static string Name(God g) { foreach (var o in Offers) if (o.god == g) return o.name; return ""; }

        public static float Damage => Left > 0f && Active == God.Ares ? 1.2f : 1f;
        public static float Health => (Left > 0f && Active == God.Athena ? 1.25f : 1f) * (Artemis ? ArtemisHealth : 1f);
        public static float Speed => (Left > 0f && Active == God.Hermes ? 1.15f : 1f) * (Artemis ? ArtemisSpeed : 1f);

        /// <summary>Artemis' blessing (chapter I: her statue given back to her sanctuary): for good, besides any other.</summary>
        public static bool Artemis { get; private set; }
        public const float ArtemisHealth = 1.2f, ArtemisSpeed = 1.08f;
        /// <summary>Chapter I started again from nothing: her blessing goes with it.</summary>
        public static void ForgetArtemis() { Artemis = false; Changed?.Invoke(); }

        public static void GrantArtemis(Fighter player)
        {
            if (Artemis) return;
            Artemis = true;
            var gm = Gladiator.Core.GameManager.Instance;
            if (gm != null && player != null && gm.Profile != null) StatEffects.Refresh(player, gm.Profile);
            else if (player != null) { player.Health.SetMax(player.Health.Max * ArtemisHealth, false); player.MoveSpeed *= ArtemisSpeed; }
            if (player != null) player.Health.Heal(player.Health.Max);
            Debug.Log($"[BLESS] Artemis for good: hp max {(player != null ? player.Health.Max : 0f):0}, speed {(player != null ? player.MoveSpeed : 0f):0.00}");
            Changed?.Invoke();
        }
        public static float XpMul => Left > 0f && Active == God.Apollo ? 1.5f : 1f;

        /// <summary>The god's favour from now on (replaces any other).</summary>
        public static void Grant(God g)
        {
            Active = g;
            until = Time.unscaledTime + Minutes * 60f;
            Debug.Log($"[BLESS] {Name(g)} for {Minutes} minutes");
            Changed?.Invoke();
        }

        /// <summary>A short line for the HUD: "ARES 6:12" (empty with no favour).</summary>
        public static string Line()
        {
            float l = Left;
            if (l <= 0f) return Artemis ? "BENDICION DE ARTEMISA" : "";
            int s = Mathf.CeilToInt(l);
            return "BENDICION DE " + Name(Active) + " " + (s / 60) + ":" + (s % 60).ToString("00");
        }

        // the player's numbers follow the favour as it starts and ends
        static God applied;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Watch()
        {
            var go = new GameObject("BlessingsWatch");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideInHierarchy;
            go.AddComponent<Watcher>();
        }

        class Watcher : MonoBehaviour
        {
            float t;
            void Update()
            {
                if ((t -= Time.unscaledDeltaTime) > 0f) return;
                t = 0.5f;
                God now = Left > 0f ? Active : God.None;
                if (now == applied) return;
                applied = now;
                var gm = Gladiator.Core.GameManager.Instance;
                var p = Experience.Player;
                if (gm != null && p != null && p.isActiveAndEnabled && p.IsAlive) StatEffects.Refresh(p, gm.Profile);
                if (now == God.None) Debug.Log("[BLESS] the favour has ended");
            }
        }
    }
}
