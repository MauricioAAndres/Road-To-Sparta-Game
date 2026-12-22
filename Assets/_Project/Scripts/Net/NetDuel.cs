using Gladiator.Combat;
using UnityEngine;

namespace Gladiator.Net
{
    /// <summary>
    /// Fighting your own companions online, for practice and to compete (nothing is won by it):
    /// FUEGO AMIGO (the host chooses it for the room: the players' blows and arrows hurt each other), and DUELO
    /// (one player challenges another in Esc > MULTIJUGADOR, the other accepts; both start with full health, the
    /// first left without life loses and nobody dies; afterwards each has the health he had before).
    /// Messages: "FF" 1/0 (the host, now and then), "DREQ" target, "DACC" challenger, "DEND" loser (0 = called off).
    /// </summary>
    public class NetDuel : MonoBehaviour
    {
        public static NetDuel Instance { get; private set; }

        /// <summary>The room's friendly fire (the host's choice).</summary>
        public static bool FriendlyFire { get; private set; }
        /// <summary>The player we are duelling (id), 0 if none.</summary>
        public int Foe { get; private set; }
        /// <summary>A challenge to us not answered yet (the challenger's id), and ours to somebody.</summary>
        public int ChallengeFrom { get; private set; }
        public int ChallengeTo { get; private set; }
        /// <summary>The local player is in a duel (losing it is not "going down" in the chapters).</summary>
        public static bool InDuel => Instance != null && Instance.Foe > 0;
        /// <summary>How the last duel ended (the words shown).</summary>
        public string LastResult { get; private set; }

        NetSession hooked;
        float ffClock, challengeUntil;
        float hpBefore;
        bool unkillableBefore;
        Fighter localAtStart;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("NetDuel");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<NetDuel>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { FriendlyFire = false; }

        // ------------------------------------------------------------------ who may hurt whom
        /// <summary>Two players of the same side who may hurt each other now: friendly fire on, or duelling each
        /// other. Never two on the same horse.</summary>
        public static bool Allows(Fighter a, Fighter b)
        {
            if (a == null || b == null || a == b || Instance == null) return false;
            if (a.Mounted != null && a.Mounted == b.Mounted) return false;
            var av = NetAvatars.Instance;
            var ns = NetSession.Instance;
            if (av == null || ns == null || !ns.Together) return false;
            bool pa = IsPlayer(av, a), pb = IsPlayer(av, b);
            if (!pa || !pb) return false;
            if (FriendlyFire && !LobbyYard.Here) return true; // (the room's yard: only in a duel)
            if (Instance.Foe <= 0) return false;
            var foe = av.Remote(Instance.Foe);
            var me = av.Local;
            return foe != null && me != null && ((a == me && b == foe.Fighter) || (a == foe.Fighter && b == me));
        }

        static bool IsPlayer(NetAvatars av, Fighter f) => f == av.Local || f.GetComponent<RemoteFighter>() is RemoteFighter r && r.PlayerId < NetArena.BotIdBase;

        // ------------------------------------------------------------------ the choices (Esc > MULTIJUGADOR)
        public void SetFriendlyFire(bool on)
        {
            var ns = NetSession.Instance;
            if (ns == null || !ns.IsHost) return;
            Apply(on);
            ns.Send("FF", on ? "1" : "0");
            ffClock = 3f;
        }

        public void Challenge(int id)
        {
            var ns = NetSession.Instance;
            if (ns == null || !ns.Together || Foe > 0 || id == ns.LocalId) return;
            ChallengeTo = id;
            challengeUntil = Time.unscaledTime + 30f;
            ns.Send("DREQ", id.ToString());
            Say("HAS RETADO A " + NameOf(id) + " A DUELO: TIENE QUE ACEPTAR" + (LobbyYard.Here ? "" : " (ESC > MULTIJUGADOR)"), 3.5f);
        }

        public void Accept()
        {
            var ns = NetSession.Instance;
            if (ns == null || ChallengeFrom <= 0 || Foe > 0) return;
            int from = ChallengeFrom;
            ns.Send("DACC", from.ToString());
            Begin(from);
        }

        public void CallOff()
        {
            var ns = NetSession.Instance;
            if (Foe <= 0) { ChallengeTo = 0; return; }
            ns?.Send("DEND", "0");
            End(0);
        }

        public string NameOf(int id)
        {
            var p = NetSession.Instance != null ? NetSession.Instance.Get(id) : null;
            return p != null && p.G != null ? p.G.Name.ToUpperInvariant() : "TU COMPAÑERO";
        }

        // ------------------------------------------------------------------ the duel
        void Begin(int id)
        {
            var me = NetAvatars.Instance != null ? NetAvatars.Instance.Local : null;
            if (me == null) return;
            Foe = id;
            ChallengeFrom = ChallengeTo = 0;
            localAtStart = me;
            hpBefore = me.Health.Current;
            unkillableBefore = me.Health.Unkillable;
            me.Health.Unkillable = true; // nobody dies: at the last drop of life the duel is lost
            me.Health.Heal(me.Health.Max);
            Say("¡DUELO CONTRA " + NameOf(id) + "!  GANA QUIEN DEJE AL OTRO SIN VIDA  (SIN RECOMPENSA)", 4f);
            Debug.Log("[DUEL] against player " + id);
        }

        /// <summary>The duel is over: <paramref name="loser"/> lost it (0: called off, or one went away).</summary>
        void End(int loser, string why = null)
        {
            int foe = Foe;
            Foe = 0;
            var me = localAtStart;
            localAtStart = null;
            if (me != null)
            {
                me.Health.Unkillable = unkillableBefore;
                me.Health.SetNet(Mathf.Max(1f, hpBefore), me.Health.Max); // back to the health he had before
            }
            var ns = NetSession.Instance;
            string text = why ?? (loser == 0 ? "DUELO TERMINADO"
                        : ns != null && loser == ns.LocalId ? "HAS PERDIDO EL DUELO CONTRA " + NameOf(foe)
                        : "¡HAS GANADO EL DUELO CONTRA " + NameOf(foe) + "!");
            Say(text, 4f);
            LastResult = text;
            Debug.Log("[DUEL] over, loser " + loser);
        }

        void Update()
        {
            var ns = NetSession.Instance;
            if (ns != hooked)
            {
                if (hooked != null) hooked.GameMessage -= OnGame;
                hooked = ns;
                if (hooked != null) hooked.GameMessage += OnGame;
            }
            if (ns == null || !ns.Active)
            {
                if (FriendlyFire) Apply(false);
                if (Foe > 0) End(0, "");
                ChallengeFrom = ChallengeTo = 0;
                return;
            }
            // the host tells the room now and then (those who came in late learn it too)
            if (ns.IsHost && ns.Together && (ffClock -= Time.unscaledDeltaTime) <= 0f) { ffClock = 3f; ns.Send("FF", FriendlyFire ? "1" : "0"); }
            if (ChallengeTo > 0 && Time.unscaledTime > challengeUntil) ChallengeTo = 0;
            if (ChallengeFrom > 0 && Time.unscaledTime > challengeUntil) ChallengeFrom = 0;
            if (Foe <= 0) return;
            var av = NetAvatars.Instance;
            var me = av != null ? av.Local : null;
            var foe = av != null ? av.Remote(Foe) : null;
            if (!ns.Together || me == null || me != localAtStart) { End(0, ""); return; } // a scene changed under us
            if (foe == null || foe.Fighter == null) { End(0, "TU RIVAL SE HA IDO: DUELO TERMINADO"); return; }
            if (foe.Present && (foe.Fighter.transform.position - me.transform.position).sqrMagnitude > 70f * 70f)
            { ns.Send("DEND", "0"); End(0, "OS HABEIS ALEJADO: DUELO TERMINADO"); return; }
            // our last drop of life: we lost (our game decides, it is our health)
            if (me.Health.Current <= 1.01f)
            {
                ns.Send("DEND", ns.LocalId.ToString());
                End(ns.LocalId);
            }
        }

        void OnGame(int from, string type, string payload)
        {
            var ns = NetSession.Instance;
            if (ns == null) return;
            int.TryParse(payload, out int n);
            switch (type)
            {
                case "FF":
                    if (ns.IsHost) return;
                    bool on = payload == "1";
                    if (on != FriendlyFire) { Apply(on); }
                    break;
                case "DREQ":
                    if (n != ns.LocalId || Foe > 0) return;
                    ChallengeFrom = from;
                    challengeUntil = Time.unscaledTime + 30f;
                    Say(NameOf(from) + (LobbyYard.Here ? " TE RETA A DUELO:  E PARA ACEPTAR" : " TE RETA A DUELO:  ESC > MULTIJUGADOR > ACEPTAR DUELO"), 5f);
                    break;
                case "DACC":
                    if (n != ns.LocalId || ChallengeTo != from || Foe > 0) return;
                    Begin(from);
                    break;
                case "DEND":
                    if (from != Foe) return;
                    End(n == 0 ? 0 : from);
                    break;
            }
        }

        void Apply(bool on)
        {
            FriendlyFire = on;
            Say(on ? "FUEGO AMIGO: SI  (LOS GOLPES ENTRE COMPAÑEROS HACEN DAÑO)" : "FUEGO AMIGO: NO", 3f);
            Debug.Log("[DUEL] friendly fire " + on);
        }

        static void Say(string s, float t)
        {
            if (string.IsNullOrEmpty(s)) return;
            if (LobbyYard.Here) { LobbyYard.Instance.Say(s, t); return; }
            var hud = FindAnyObjectByType<Gladiator.UI.GameHUD>();
            if (hud != null) hud.ShowMessage(s, t);
        }
    }
}
