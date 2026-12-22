using System.Collections.Generic;
using Gladiator.Arena;
using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.PS2Style;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Net
{
    /// <summary>
    /// The arm-wrestling barrel of the online room's yard: two players over it, or one against the strong man who stands
    /// by it (four strengths: the four wrestlers of chapter I). Left and right click in turn push the bar.
    /// Whoever came to the barrel first keeps the bar (the other sends him his pushes) and says who won.
    /// "AW" state|side|other|bar|count|winner, 15 times a second in a match (state 1 at the barrel, 2 pulling, 3 over,
    /// 0 gone; other: the player he is with, 0 nobody or the strong man); "AWP" the pushes of the second player.
    /// Everybody in the yard sees the two arms from the same messages.
    /// </summary>
    public class YardWrestle : MonoBehaviour
    {
        class Seen { public int State, Side, Other; public float Bar; public int Count, Winner; public float At; }
        class Hidden { public Weapon W, Off; public Shield S; public HumanoidPoser P; }

        public const float PushVersus = 0.045f, Push = 0.035f, Same = 0.006f, Limit = 25f;
        static readonly Vector3 Barrel = new Vector3(4.6f, 0f, -3f);
        static readonly Vector3 ManHome = new Vector3(6.7f, 0.05f, -1.9f);
        public static Vector3 At => Barrel;

        LobbyYard yard;
        NetSession session;
        Fighter me, man;
        PlayerController pc;
        WrestleBar ui;
        readonly Dictionary<int, Seen> seen = new Dictionary<int, Seen>();
        readonly Dictionary<Fighter, Hidden> posed = new Dictionary<Fighter, Hidden>();
        readonly HashSet<Fighter> posedNow = new HashSet<Fighter>();

        int state, side, other, last = -1, count, winner;
        bool alone;                    // against the strong man
        float bar = 0.5f, t, sendT, botAcc, pushes, overT, joinT;
        Chapter1Allies.Puller puller;

        /// <summary>Tests: presses a second made by himself, in turn (0: the real buttons).</summary>
        public float BotRate;
        public bool Waiting => state == 1;
        public bool Busy => state >= 2;
        public float Bar => bar;
        /// <summary>The last match we were in: 1 won, -1 lost, 0 a draw; and how many there have been.</summary>
        public int LastResult { get; private set; }
        public int Matches { get; private set; }
        public int Wins { get; private set; }

        public void Init(LobbyYard y, Transform root, Fighter player, PlayerController c)
        {
            yard = y; me = player; pc = c; session = NetSession.Instance;
            Material wood = PS2Materials.Get("wood", PS2Textures.Wood, Color.white);
            Material dark = PS2Materials.Get("wood_dark", PS2Textures.Wood, new Color(0.6f, 0.5f, 0.42f));
            Material iron = PS2Materials.Get("iron", PS2Textures.Metal, new Color(0.45f, 0.42f, 0.4f));
            PS2Spawn.Mesh(root, "Barrel", LowPolyMesh.Cylinder(0.24f, 1.02f, 10), Barrel, dark);
            foreach (float h in new[] { 0.22f, 0.8f }) PS2Spawn.Mesh(root, "Hoop", LowPolyMesh.Cylinder(0.26f, 0.07f, 10), Barrel + Vector3.up * h, iron);
            PS2Spawn.Mesh(root, "BarrelTop", LowPolyMesh.Cylinder(0.3f, 0.06f, 10), Barrel + Vector3.up * 1.02f, wood);
            PS2Spawn.BoxCollider(root, Barrel + Vector3.up * 0.54f, new Vector3(0.3f, 1.08f, 0.44f));
            var look = CharacterFactory.FromLook(new GladiatorLook { Tunic = new Color(0.36f, 0.3f, 0.24f), Helmet = false, Crest = Color.white }, "Bulis");
            look.Muscle = 1f; look.Fat = 0.35f; look.Height = 0.8f; look.Femininity = 0f; look.Outfit = 0; look.Armor = 0; look.HairStyle = 0; look.Beard = 3;
            man = CharacterFactory.Create("Bulis", look, ManHome, Quaternion.LookRotation(Flat(Barrel - ManHome)), 0);
            man.Harmless = true; man.Spectator = true; man.Health.Unkillable = true;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        static Vector3 DirOf(int s) => s == 0 ? Vector3.right : Vector3.left; // (what one looks along, from his side)
        /// <summary>Close to the barrel, his right shoulder before the grip.</summary>
        static Vector3 PlaceOf(int s) => Chapter1Allies.Stand(Barrel, DirOf(s)) + Vector3.up * 0.05f;

        // ------------------------------------------------------------------ E at the barrel
        /// <summary>The words at the barrel, and what E does.</summary>
        public string Offer(out System.Action use)
        {
            use = null;
            if (state == 1) { use = Leave; return other > 0 ? "" : "DEJAR EL BARRIL   (ESPERANDO A UN RIVAL)"; }
            if (state > 1) return "";
            foreach (var kv in seen) if (kv.Value.State >= 2) return "LA PULSEADA  (OCUPADO)";
            foreach (var kv in seen)
                if (kv.Value.State == 1 && kv.Value.Other == 0)
                {
                    int id = kv.Key;
                    use = () => Sit(1, id);
                    return "PULSEAR CON " + NameOf(id);
                }
            use = Choose;
            return "LA PULSEADA";
        }

        string NameOf(int id) { var p = session.Get(id); return p != null && p.G != null ? p.G.Name.ToUpperInvariant() : "TU RIVAL"; }

        void Choose()
        {
            var ops = new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = "CONTRA OTRO JUGADOR", Blurb = "Esperas en el barril: el que se acerque y pulse E tira contra ti.", OnChoose = () => Sit(0, 0) },
            };
            string[] names = { "FACIL", "MEDIO", "DIFICIL", "MUY DIFICIL" };
            string[] how = { "Tira parejo, sin sorpresas.", "Tira a tirones: aguanta cuando aprieta.", "Empuja con todo al principio y se va cansando.", "Afloja, y cuando te confias... ¡zas!" };
            string[] who = { "Lampon", "Ctesifonte", "Polidamante", "Bulis" };
            for (int i = 0; i < 4; i++)
            {
                var w = Chapter1Allies.WrestlerByName(who[i]);
                ops.Add(new ChoiceMenu.Option { Label = "CONTRA BULIS: " + names[i], Blurb = how[i], OnChoose = () => PlayMan(w) });
            }
            ChoiceMenu.Ensure().Open("LA PULSEADA", ops.ToArray());
        }

        /// <summary>To the barrel: the first (side 0) waits, the second (side 1) comes to <paramref name="with"/>.</summary>
        public void Sit(int s, int with)
        {
            if (state != 0 || !Free()) return;
            state = 1; side = s; other = with; alone = false; bar = 0.5f; winner = 0; count = 3; joinT = 2.5f;
            Hold();
            Tell(true);
        }

        public void PlayMan(Chapter1Allies.Wrestler w)
        {
            if (state != 0 || w == null || !Free()) return;
            foreach (var kv in seen) if (kv.Value.State >= 1) { yard.Say("EL BARRIL ESTA OCUPADO", 2f); return; }
            side = 0; other = 0; alone = true;
            puller = new Chapter1Allies.Puller(w, Random.Range(0, 100000));
            Hold();
            Begin();
        }

        /// <summary>On his feet, and not fighting a duel.</summary>
        bool Free() => me != null && me.IsAlive && !me.InActivity && !NetDuel.InDuel;

        void Hold()
        {
            pc.enabled = false;
            me.SetBlock(false); me.Move(Vector3.zero);
            me.Controller.enabled = false;
            me.transform.SetPositionAndRotation(PlaceOf(side), Quaternion.LookRotation(DirOf(side)));
            me.Controller.enabled = true;
            me.SetFacing(DirOf(side));
        }

        void Begin()
        {
            state = 2; t = -1.65f; bar = 0.5f; last = -1; botAcc = 0f; pushes = 0f; count = 3; winner = 0; Matches++;
            var cam = ArenaCamera.Instance;
            if (cam != null)
            {
                cam.enabled = false;
                Vector3 dir = DirOf(side), mid = Barrel + Vector3.up * 1.29f;
                cam.transform.position = mid + Vector3.Cross(Vector3.up, dir) * 2.7f + Vector3.up * 0.5f - dir * 0.3f;
                cam.transform.rotation = Quaternion.LookRotation(mid - Vector3.up * 0.4f - cam.transform.position);
            }
            if (ui == null) ui = new WrestleBar(null);
            ui.Show("PULSEADA CON " + (alone ? "BULIS" : NameOf(other)));
            Tell(true);
            Debug.Log($"[AWR] match: side {side} against {(alone ? "the strong man" : other.ToString())}");
        }

        /// <summary>Away from the barrel, everything as it was.</summary>
        void Leave()
        {
            if (state == 0) return;
            state = 0; other = 0;
            Tell(true);
            ui?.Hide();
            var cam = ArenaCamera.Instance;
            if (cam != null) cam.enabled = true;
            if (pc != null) pc.enabled = true;
        }

        void Over(int who)
        {
            state = 3; overT = 1.8f; winner = who;
            bool won = who == session.LocalId;
            LastResult = won ? 1 : who == 0 ? 0 : -1;
            if (won && !alone) { Wins++; yard.Record("pulso", Wins); }
            bar = who == 0 ? 0.5f : won == (side == 0) ? 1f : 0f;
            ui.Set(side == 0 ? bar : 1f - bar);
            ui.Result(LastResult);
            Gladiator.Audio.AudioManager.At3D(won ? "hit_heavy" : "block", Barrel, 0.5f);
            ArenaCamera.Shake(0.15f);
            Tell(true);
            Debug.Log($"[AWR] over in {t:0.0} s: {(LastResult > 0 ? "won" : LastResult < 0 ? "lost" : "a draw")}");
        }

        // ------------------------------------------------------------------ each frame
        int Pressed(float dt)
        {
            int press = -1;
            if (BotRate > 0f) { botAcc += dt * BotRate; if (botAcc >= 1f) { botAcc -= 1f; press = last == 0 ? 1 : 0; } }
            else if (GameInput.LightAttackPressed) press = 0;
            else if (GameInput.HeavyAttackPressed) press = 1;
            return press;
        }

        void Update()
        {
            if (yard == null || me == null || session == null || !session.Active) return;
            float dt = Time.deltaTime;
            List<int> old = null;
            foreach (var kv in seen) if (Time.unscaledTime - kv.Value.At > 2f || session.Get(kv.Key) == null) (old ??= new List<int>()).Add(kv.Key);
            if (old != null) foreach (int id in old) seen.Remove(id);

            if (state == 1) WaitThere(dt);
            else if (state == 2) Pull(dt);
            else if (state == 3 && (overT -= dt) <= 0f) Leave();
            if (state != 0) { me.Move(Vector3.zero); me.SetFacing(DirOf(side)); }
            Tell(false);
            Poses();
        }

        void WaitThere(float dt)
        {
            if (side == 0)
            {
                foreach (var kv in seen)
                {
                    if (kv.Value.State != 1) continue;
                    if (kv.Value.Other == session.LocalId) { other = kv.Key; Begin(); return; }
                    // two came to wait at once: the later in the room crosses to the other side
                    if (kv.Value.Side == 0 && kv.Value.Other == 0 && kv.Key < session.LocalId) { side = 1; other = kv.Key; joinT = 2.5f; Hold(); Tell(true); return; }
                }
                return;
            }
            if (seen.TryGetValue(other, out var o) && o.State == 2 && o.Other == session.LocalId) { Begin(); return; }
            if ((joinT -= dt) <= 0f) { yard.Say("NO SE PUDO: EL BARRIL ESTA OCUPADO", 2.5f); Leave(); }
        }

        void Pull(float dt)
        {
            Seen o = null;
            if (!alone && (!seen.TryGetValue(other, out o) || o.State == 0)) { yard.Say("TU RIVAL SE HA IDO: SIN GANADOR", 3f); Leave(); return; }
            bool keeps = side == 0; // the first at the barrel keeps the bar
            t += dt;
            if (keeps) count = t < 0f ? Mathf.Clamp(Mathf.CeilToInt(-t / 0.55f), 1, 3) : 0;
            else
            {
                if (o.State == 3 && o.Other == session.LocalId) { Over(o.Winner); return; }
                count = o.Count; bar = o.Bar;
            }
            ui.Count(count > 0 ? count.ToString() : t < 0.6f ? "¡YA!" : "");
            if (count == 0)
            {
                int press = Pressed(dt);
                if (press >= 0)
                {
                    float p = press != last ? (alone ? Push : PushVersus) : Same;
                    last = press;
                    if (keeps) bar += p; else pushes += p;
                }
                if (alone) bar -= puller.Pull(t, dt);
                if (keeps)
                {
                    bar = Mathf.Clamp01(bar);
                    int rival = alone ? -1 : other;
                    if (bar >= 1f) { Over(session.LocalId); return; }
                    if (bar <= 0f) { Over(rival); return; }
                    if (t >= Limit) { Over(Mathf.Abs(bar - 0.5f) < 0.01f ? 0 : bar > 0.5f ? session.LocalId : rival); return; }
                }
            }
            ui.Set(side == 0 ? bar : 1f - bar);
        }

        // ------------------------------------------------------------------ messages
        void Tell(bool now)
        {
            sendT -= Time.unscaledDeltaTime;
            if (!now && (state == 0 || sendT > 0f)) return;
            sendT = state >= 2 ? 0.066f : 0.4f;
            if (pushes > 0f) { session.Send("AWP", other + "|" + NetSession.F(pushes)); pushes = 0f; }
            session.Send("AW", state + "|" + side + "|" + other + "|" + NetSession.F(bar) + "|" + count + "|" + winner);
        }

        public void OnGame(int from, string type, string[] a)
        {
            if (type == "AWP")
            {
                if (a.Length > 1 && a[0] == session.LocalId.ToString() && state == 2 && side == 0 && from == other && count == 0) bar = Mathf.Clamp01(bar - Mathf.Clamp(NetSession.PF(a[1]), 0f, 0.3f));
                return;
            }
            if (a.Length < 6) return;
            int I(int i) => int.TryParse(a[i], out int n) ? n : 0;
            int st = I(0);
            seen.TryGetValue(from, out var had);
            // the others in the yard hear how it ended (told once, by whoever kept the bar)
            if (st == 3 && I(1) == 0 && (had == null || had.State != 3) && I(2) > 0 && I(2) != session.LocalId)
                yard.Say(I(5) == 0 ? "PULSEADA: EMPATE" : NameOf(I(5)) + " LE GANA LA PULSEADA A " + NameOf(I(5) == from ? I(2) : from), 3f);
            if (st == 0) { seen.Remove(from); if (state == 3 || from != other || state == 0) return; seen[from] = new Seen { State = 0, At = Time.unscaledTime }; return; }
            seen[from] = new Seen { State = st, Side = I(1), Other = I(2), Bar = NetSession.PF(a[3]), Count = I(4), Winner = I(5), At = Time.unscaledTime };
        }

        // ------------------------------------------------------------------ the arms
        void Poses()
        {
            posedNow.Clear();
            bool manIn = false; float manBar = 0.5f;
            if (state != 0)
            {
                Arm(me, side == 0 ? bar : 1f - bar);
                if (alone && state >= 2) { manIn = true; manBar = 1f - bar; }
            }
            if (NetAvatars.Instance != null)
                foreach (var kv in seen)
                {
                    if (kv.Value.State < 1) continue;
                    var r = NetAvatars.Instance.Remote(kv.Key);
                    if (r == null || !r.Present) continue;
                    // (our own match: our bar, so both arms go together)
                    float b = state >= 2 && kv.Key == other ? bar : kv.Value.Bar;
                    Arm(r.Fighter, kv.Value.Side == 0 ? b : 1f - b);
                    if (kv.Value.State >= 2 && kv.Value.Other == 0) { manIn = true; manBar = 1f - kv.Value.Bar; }
                }
            if (man != null)
            {
                Vector3 at = manIn ? PlaceOf(1) : ManHome;
                if (Flat(man.transform.position - at).magnitude > 0.3f)
                {
                    man.Controller.enabled = false; man.transform.position = at; man.Controller.enabled = true;
                    man.SetFacing(manIn ? DirOf(1) : Flat(Barrel - ManHome));
                }
                man.Move(Vector3.zero);
                if (manIn) Arm(man, manBar);
            }
            // whoever let go: his arm and what he carries back
            List<Fighter> done = null;
            foreach (var kv in posed) if (kv.Key == null || !posedNow.Contains(kv.Key)) (done ??= new List<Fighter>()).Add(kv.Key);
            if (done != null) foreach (var f in done) Release(f);
        }

        /// <summary>His right arm over the barrel; <paramref name="v"/> how far he is winning (0..1).</summary>
        void Arm(Fighter f, float v)
        {
            posedNow.Add(f);
            if (!posed.TryGetValue(f, out var h)) posed[f] = h = new Hidden { P = f.GetComponent<HumanoidPoser>() };
            // (what he carries may have changed under us)
            if (f.CurrentWeapon != h.W) { h.W = f.CurrentWeapon; if (h.W != null) h.W.gameObject.SetActive(false); }
            if (f.OffWeapon != h.Off) { h.Off = f.OffWeapon; if (h.Off != null) h.Off.gameObject.SetActive(false); }
            if (f.EquippedShield != h.S) { h.S = f.EquippedShield; if (h.S != null && h.S.Visual != null) h.S.Visual.gameObject.SetActive(false); }
            f.ExternalArmControl = true;
            if (f.ArmPivot == null || h.P == null) return;
            Chapter1Allies.Grip(f, h.P, Barrel + Vector3.up * 1.08f, v);
        }

        void Release(Fighter f)
        {
            var h = posed[f];
            posed.Remove(f);
            if (f == null) return;
            f.ExternalArmControl = false;
            if (h.P != null) h.P.FistAt = null;
            if (h.W != null) h.W.gameObject.SetActive(true);
            if (h.Off != null) h.Off.gameObject.SetActive(true);
            if (h.S != null && h.S.Visual != null) h.S.Visual.gameObject.SetActive(true);
        }

        /// <summary>Tests: is this one's arm on the barrel here?</summary>
        public bool ArmOn(Fighter f) => f != null && posed.ContainsKey(f);
        /// <summary>Tests: how far apart the hands of these two are.</summary>
        public static float Hands(Fighter a, Fighter b) => Vector3.Distance(Wrist(a), Wrist(b));
        static Vector3 Wrist(Fighter f) => f.GetComponent<HumanoidPoser>().Rig.Bones[SomaSkeleton.RightHand].position;
        public Fighter StrongMan => man;
        void OnDestroy() { ui?.Destroy(); }
    }
}
