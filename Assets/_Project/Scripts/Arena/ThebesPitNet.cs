using System.Collections;
using System.Collections.Generic;
using System.Text;
using Gladiator.Combat;
using Gladiator.Net;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The pit online. A bout is run by the game of the player who fights it (or bets on it); the others see it: "TBPIT"
    /// (who against whom), "TBPITS" (the boxers, ten times a second), "TBPITA" / "TBPITM" (a blow thrown, a dodge) and
    /// "TBPITE" (how it ended). Their own boxers play it out as puppets, harmless, their wits off. One bout at a time for
    /// the whole party; two begun at once: the one of the lower player number stays, the other gets his money back.
    /// </summary>
    public partial class ThebesInnLife
    {
        static NetSession Net { get { var n = NetSession.Instance; return n != null && n.InGame ? n : null; } }

        /// <summary>A companion's bout, as this game sees it.</summary>
        public class Seen { public int Who, A = -1, B; public float LastAt; public bool AHarmless, BHarmless; }
        Seen seenBout;
        public Seen Watched => seenBout;
        /// <summary>Tests: blows of a companion's bout seen here; bouts of one's own called off for his.</summary>
        public int BlowsSeen { get; private set; }
        public int CalledOff { get; private set; }

        class Puppet { public Vector3 Pos, Vel; public float Yaw, At; public int Flags; public bool Has; }
        readonly Dictionary<int, Puppet> puppets = new Dictionary<int, Puppet>();
        float pitSendT;
        readonly Dictionary<int, Vector3> sentPos = new Dictionary<int, Vector3>();

        int Index(Fighter f) { for (int i = 0; i < Rivals.Count; i++) if (Rivals[i].F == f) return i; return -1; }
        bool PitNear => Flat(player.transform.position - ringAt).magnitude < 30f;
        string NameOf(int id) { var p = Net != null ? Net.Get(id) : null; return p != null ? p.G.Name.ToUpperInvariant() : "UN COMPAÑERO"; }

        bool Taken()
        {
            if (seenBout == null) return false;
            hud?.ShowMessage("HIPODAMO: ESPERA A QUE TERMINE ESTA PELEA", 2.5f);
            return true;
        }

        // ------------------------------------------------------------------ the one who fights it
        void TellStart(Bout b)
        {
            sentPos.Clear();
            Net?.Send("TBPIT", (b.PlayerIn ? -1 : Index(b.A)) + "|" + Index(b.B));
        }

        void TellEnd(Bout b)
        {
            if (Net == null) return;
            // who won: 1 the first (the player), 0 the second
            bool first = b.PlayerIn ? b.Won : (b.Won ? b.Pick : b.Pick == b.Ra ? b.Rb : b.Ra) == b.Ra;
            Net.Send("TBPITE", first ? "1" : "0");
        }

        void OnBoxerAttack(Fighter f, AttackType type)
        {
            if (Net == null || bout == null || f == player || f != bout.A && f != bout.B) return;
            Net.Send("TBPITA", Index(f) + "|" + (int)type);
        }

        void OnBoxerMove(Fighter f, string kind)
        {
            if (Net == null || bout == null || f == player || f != bout.A && f != bout.B) return;
            if (kind != "dodge" && kind != "dodge_back") return;
            Vector3 v = f.Controller != null ? Flat(f.Controller.velocity) : Vector3.zero;
            Net.Send("TBPITM", Index(f) + "|" + kind + "|" + NetSession.F(v.x) + "|" + NetSession.F(v.z));
        }

        void SendStates()
        {
            var sb = new StringBuilder();
            foreach (var f in new[] { bout.A, bout.B })
            {
                int i = f == player ? -1 : Index(f);
                if (i < 0) continue;
                Vector3 p = f.transform.position, v = sentPos.TryGetValue(i, out var was) ? (p - was) / 0.1f : Vector3.zero;
                v.y = 0f; if (v.magnitude > 9f) v = Vector3.zero;
                sentPos[i] = p;
                int fl = (f.State == FighterState.Blocking ? 1 : 0) | (f.MeleeCharging ? 4 : 0) | (f.KnockedOut ? 8 : 0);
                if (sb.Length > 0) sb.Append(';');
                sb.Append(i).Append(',').Append(NetSession.F(p.x)).Append(',').Append(NetSession.F(p.y)).Append(',').Append(NetSession.F(p.z)).Append(',')
                  .Append(NetSession.F(f.transform.eulerAngles.y)).Append(',').Append(NetSession.F(v.x)).Append(',').Append(NetSession.F(v.z)).Append(',')
                  .Append(fl).Append(',').Append(NetSession.F(f.Health.Current)).Append(',').Append(NetSession.F(f.Health.Max));
            }
            Net.Send("TBPITS", sb.ToString());
        }

        /// <summary>His bout began at the same moment as another's, who has the ring: the money back, out of the pit.</summary>
        void CallOff()
        {
            var b = bout; if (b == null) return;
            bout = null; CalledOff++;
            Purse += b.Bet;
            Calm(b.A == player ? null : b.A); Calm(b.B);
            if (b.PlayerIn) { player.AutoDraw = savedDraw; ThebesDirector.Put(player, ThebesCity.Marks["ring_out"]); }
            foreach (var r in Rivals) if (r.F == b.A || r.F == b.B) Back(r);
            hud?.HideBanner();
            hud?.ShowMessage("TU COMPAÑERO LLEGO ANTES AL FOSO" + (b.Bet > 0 ? ": HIPODAMO TE DEVUELVE " + b.Bet + " DRACMAS" : ""), 3.5f);
            Debug.Log("[TEB] pit: called off, a companion has the ring");
        }

        // ------------------------------------------------------------------ the others
        public void OnNet(int from, string type, string payload)
        {
            var n = Net; if (n == null) return;
            var a = payload.Split('|');
            if (type == "TBPIT")
            {
                if (a.Length < 2 || !int.TryParse(a[0], out int ia) || !int.TryParse(a[1], out int ib) || ib < 0 || ib >= Rivals.Count || ia >= Rivals.Count) return;
                if (bout != null) { if (from > n.LocalId) return; CallOff(); }
                if (seenBout != null) { if (from > seenBout.Who) return; Release(false); }
                seenBout = new Seen { Who = from, A = ia, B = ib, LastAt = Time.time };
                puppets.Clear();
                Hold(ia, "ring_a"); Hold(ib, "ring_b");
                if (ia >= 0) seenBout.AHarmless = Harm(ia);
                seenBout.BHarmless = Harm(ib);
                if (PitNear) { hud?.ShowBanner("PELEA EN EL FOSO", (ia < 0 ? NameOf(from) : Rivals[ia].Name.ToUpperInvariant()) + "  CONTRA  " + Rivals[ib].Name.ToUpperInvariant(), new Color(1f, 0.75f, 0.3f)); D?.BannerFor(2.5f); }
                Debug.Log($"[TEB] pit: a companion's bout: {(ia < 0 ? NameOf(from) : Rivals[ia].Name)} against {Rivals[ib].Name}");
                return;
            }
            if (seenBout == null || from != seenBout.Who) return;
            seenBout.LastAt = Time.time;
            if (type == "TBPITS")
            {
                foreach (var e in payload.Split(';'))
                {
                    var s = e.Split(',');
                    if (s.Length < 10 || !int.TryParse(s[0], out int i) || i != seenBout.A && i != seenBout.B) continue;
                    if (!puppets.TryGetValue(i, out var p)) puppets[i] = p = new Puppet();
                    p.Pos = new Vector3(NetSession.PF(s[1]), NetSession.PF(s[2]), NetSession.PF(s[3])); p.Yaw = NetSession.PF(s[4]);
                    p.Vel = new Vector3(NetSession.PF(s[5]), 0f, NetSession.PF(s[6])); int.TryParse(s[7], out p.Flags); p.At = Time.time; p.Has = true;
                    Rivals[i].F.Health.SetNet(Mathf.Max(1f, NetSession.PF(s[8])), NetSession.PF(s[9]));
                }
            }
            else if (type == "TBPITA" && a.Length > 1 && Boxer(a[0], out var fa)) { if (fa.TryAttack((AttackType)Mathf.Clamp(int.TryParse(a[1], out int t) ? t : 0, 0, 2))) BlowsSeen++; }
            else if (type == "TBPITM" && a.Length > 3 && Boxer(a[0], out var fm)) fm.TryDodge(a[1] == "dodge_back" ? Vector3.zero : new Vector3(NetSession.PF(a[2]), 0f, NetSession.PF(a[3])).normalized);
            else if (type == "TBPITE")
            {
                bool first = payload == "1";
                var B = Rivals[seenBout.B]; var A = seenBout.A >= 0 ? Rivals[seenBout.A] : null;
                if (first) { B.Lost++; if (A != null) A.Won++; } else { B.Won++; if (A != null) A.Lost++; }
                if (A != null) pairNext++;
                string an = A != null ? A.Name.ToUpperInvariant() : NameOf(from), bn = B.Name.ToUpperInvariant();
                if (PitNear) { hud?.ShowBanner("GANA " + (first ? an : bn), an + "  CONTRA  " + bn, new Color(1f, 0.85f, 0.3f)); D?.BannerFor(3f); }
                Debug.Log($"[TEB] pit: the companion's bout over: {(first ? an : bn)} wins");
                StartCoroutine(SeenAfter(seenBout));
            }
        }

        bool Boxer(string s, out Fighter f)
        {
            f = null;
            if (!int.TryParse(s, out int i) || i != seenBout.A && i != seenBout.B || i < 0) return false;
            f = Rivals[i].F;
            return f != null && f.gameObject.activeInHierarchy && !f.KnockedOut;
        }

        bool Harm(int i) { var f = Rivals[i].F; bool was = f.Harmless; f.Harmless = true; return was; }

        void Hold(int i, string mark)
        {
            if (i < 0) return;
            var f = Rivals[i].F;
            Calm(f);
            if (!f.gameObject.activeSelf) return;
            if (f.KnockedOut) f.WakeUp(0f);
            ThebesWatch.Place(f, ThebesCity.Marks[mark]); f.SetFacing(ThebesCity.Faces[mark]);
        }

        IEnumerator SeenAfter(Seen s)
        {
            yield return new WaitForSeconds(3.5f);
            if (seenBout == s) Release(true);
        }

        /// <summary>The boxers one's own again, back at the fence.</summary>
        void Release(bool back)
        {
            var s = seenBout; seenBout = null;
            puppets.Clear();
            if (s == null) return;
            foreach (var (i, harmless) in new[] { (s.A, s.AHarmless), (s.B, s.BHarmless) })
            {
                if (i < 0) continue;
                var r = Rivals[i];
                r.F.Harmless = harmless; r.F.SetBlock(false); r.F.SetCharge(false); r.F.Move(Vector3.zero);
                if (r.F.KnockedOut) r.F.WakeUp(0.3f);
                r.F.Health.SetMax(r.Hp, true);
                if (back) Back(r);
            }
        }

        void NetUpdate(float dt)
        {
            var n = Net;
            if (n == null) { if (seenBout != null) Release(true); return; }
            if (bout != null && (pitSendT -= dt) <= 0f) { pitSendT = 0.1f; SendStates(); }
            if (seenBout == null) return;
            if (n.Get(seenBout.Who) == null || Time.time > seenBout.LastAt + 8f) { Release(true); return; } // he left
            foreach (var kv in puppets)
            {
                var f = Rivals[kv.Key].F; var p = kv.Value;
                if (!p.Has || f == null || !f.gameObject.activeInHierarchy) continue;
                if ((p.Flags & 8) != 0) { if (!f.KnockedOut && !f.Ragdolled) f.KnockDown(-f.transform.forward, 1e5f); continue; }
                if (f.KnockedOut) { f.WakeUp(0.5f); continue; }
                if (f.Ragdolled) continue;
                Vector3 err = p.Pos + p.Vel * Mathf.Min(Time.time - p.At, 0.25f) - f.transform.position;
                if (err.magnitude > 2f) { ThebesWatch.Place(f, p.Pos); err = Vector3.zero; }
                Vector3 want = p.Vel + Flat(err) * 3f;
                f.WalkMode = false;
                f.Move(want.magnitude < 0.2f ? Vector3.zero : want / Mathf.Max(0.5f, f.MoveSpeed));
                f.SetFacing(Quaternion.Euler(0f, p.Yaw, 0f) * Vector3.forward);
                f.SetBlock((p.Flags & 1) != 0); f.SetCharge((p.Flags & 4) != 0);
            }
        }
    }
}
