using System.Collections.Generic;
using Gladiator.Combat;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The people of the slave market and of the theatre (their places laid in ThebesTheater.cs). The market by day: the
    /// slaves in the pen wander about it, sit on the straw a while, one of them stands on the stone to be seen (another
    /// every little while); the dealer by his table. One cannot deal with them. The theatre by day: two fighters with
    /// wooden swords and shields go at each other on the orchestra's floor (blows, blocks, a step back), a bout and then
    /// they bow to the seats while the people cheer; a herald by the stage; people seated on the rings watching. Shown
    /// only while the player is near.
    /// </summary>
    public partial class ThebesMain
    {
        class Slave { public Fighter F; public Vector2 To; public float Wait, Walk; public bool OnBlock; }
        readonly List<Slave> slaves = new List<Slave>();
        Fighter dealer, herald; Fighter[] showFighters = new Fighter[2];
        readonly List<(Fighter f, Pose at)> watchers = new List<(Fighter, Pose)>();
        float showT, boutT, blockT; int bouts; bool bowing;
        float[] swingT = new float[2], guardT = new float[2];
        System.Random showDice = new System.Random(8800);
        public int Slaves => slaves.Count;
        public int SlavesShown { get { int n = 0; foreach (var s in slaves) if (s.F != null && s.F.gameObject.activeSelf) n++; return n; } }
        public int Watchers => watchers.Count;
        public int WatchersSeated { get { int n = 0; foreach (var w in watchers) if (w.f != null && w.f.gameObject.activeSelf && w.f.InActivity) n++; return n; } }
        public int Bouts => bouts;
        public int Blows;
        public Fighter[] ShowFighters => showFighters;

        static Vector3 PenWorld(float x, float z)
        {
            var c = ThebesCity.SlavePen;
            var v = ThebesGen.At(c.x, c.y, 0f) + Quaternion.Euler(0f, c.z, 0f) * new Vector3(x, 0f, z);
            v.y = ThebesGen.HeightAt(v.x, v.z); return v;
        }

        void BuildShows()
        {
            int seed = 8801;
            var M = ThebesCity.Marks; var F = ThebesCity.Faces;
            if (ThebesCity.HasSlaves)
            {
                var hh = ThebesCity.SlavePenHalf;
                Color[] rags = { new Color(0.62f, 0.58f, 0.5f), new Color(0.55f, 0.5f, 0.42f), new Color(0.5f, 0.47f, 0.42f), new Color(0.6f, 0.55f, 0.46f) };
                for (int i = 0; i < 7; i++)
                {
                    bool woman = i == 2 || i == 5;
                    var at = PenWorld(((float)showDice.NextDouble() * 2f - 1f) * hh.x * 0.8f, ((float)showDice.NextDouble() * 2f - 1f) * hh.y * 0.5f + 0.4f);
                    var f = Civil(woman ? "Esclava" : "Esclavo", seed++, at, Vector3.forward, woman, rags[i % rags.Length], woman ? "Aldeana" : "Aldeano", woman ? 1 : 0);   // (the men in a loincloth only, the women in a short shift)
                    if (f == null) continue;
                    f.gameObject.SetActive(false);
                    ThebesWatch.Instance?.Folk.Add(f);
                    slaves.Add(new Slave { F = f, To = new Vector2(at.x, at.z), Wait = (float)showDice.NextDouble() * 4f });
                }
                if (M.TryGetValue("slave_dealer", out var da))
                {
                    dealer = Civil("Mercader de esclavos", seed++, da, F.TryGetValue("slave_dealer", out var df) ? df : Vector3.forward, false, new Color(0.35f, 0.18f, 0.2f), "Aldeano");
                    if (dealer != null) { dealer.gameObject.SetActive(false); ThebesWatch.Instance?.Folk.Add(dealer); }
                }
            }
            if (ThebesCity.HasTheater && M.ContainsKey("th_fight_a"))
            {
                string[] who = { "Luchador", "Luchador" };
                Color[] tunic = { new Color(0.55f, 0.16f, 0.12f), new Color(0.14f, 0.24f, 0.46f) };
                for (int i = 0; i < 2; i++)
                {
                    string mk = i == 0 ? "th_fight_a" : "th_fight_b";
                    var f = Civil(who[i], seed++, M[mk], F[mk], false, tunic[i], "Tebano");
                    if (f == null) continue;
                    foreach (var ai in f.GetComponents<EnemyAI>()) ai.enabled = false;
                    f.Equip(WeaponFactory.Create(WeaponLibrary.Rudis));
                    var sh = ShieldLibrary.Boeotian; if (sh != null) Shield.Attach(f, sh, tunic[i] * 0.8f, 1.2f);
                    f.gameObject.SetActive(false);
                    ThebesWatch.Instance?.Folk.Add(f);
                    showFighters[i] = f;
                }
                if (M.TryGetValue("th_herald", out var ha))
                {
                    herald = Civil("Heraldo", seed++, ha, F.TryGetValue("th_herald", out var hf) ? hf : Vector3.forward, false, new Color(0.8f, 0.74f, 0.6f), "Tebano");
                    if (herald != null) { herald.gameObject.SetActive(false); ThebesWatch.Instance?.Folk.Add(herald); }
                }
                // the watchers: on every other seat at most, men and women
                var seats = new List<Pose>(ThebesCity.TheaterSeats);
                for (int i = seats.Count - 1; i > 0; i--) { int j = showDice.Next(i + 1); (seats[i], seats[j]) = (seats[j], seats[i]); }
                int n = Mathf.Min(14, seats.Count);
                for (int i = 0; i < n; i++)
                {
                    bool woman = i % 3 == 1;
                    var p = seats[i];
                    var f = Civil(woman ? "Tebana" : "Tebano", seed++, p.position + p.rotation * Vector3.forward * 0.6f, p.rotation * Vector3.forward, woman,
                        Color.HSVToRGB((float)showDice.NextDouble(), 0.25f + (float)showDice.NextDouble() * 0.3f, 0.45f + (float)showDice.NextDouble() * 0.35f), woman ? "Aldeana" : "Aldeano");
                    if (f == null) continue;
                    f.gameObject.SetActive(false);
                    ThebesWatch.Instance?.Folk.Add(f);
                    watchers.Add((f, p));
                }
            }
            Debug.Log($"[TEB] the shows: {slaves.Count} slaves (dealer {dealer != null}), theatre fighters {(showFighters[0] != null ? 2 : 0)}, herald {herald != null}, {watchers.Count} watching");
        }

        static void Go(Fighter f, Vector3 home, Vector3 look, float tol = 0.35f)
        {
            Vector3 d = home - f.transform.position; d.y = 0f;
            if (d.magnitude > tol) { f.WalkMode = true; f.Move(d.normalized * Mathf.Clamp01(d.magnitude / 0.8f + 0.3f)); }
            else f.Move(Vector3.zero);
            look.y = 0f; if (look.sqrMagnitude > 0.01f) f.SetFacing(look);
        }

        void ShowsUpdate(float dt)
        {
            Vector3 pp = player.transform.position;
            float hr = Thebes.Hour;
            bool market = hr >= 7.5f && hr < 19f, show = hr >= 9f && hr < 18.5f;
            showT -= dt;
            bool check = showT <= 0f; if (check) showT = 0.5f;
            // ---- the slaves
            if (ThebesCity.HasSlaves)
            {
                var pc = ThebesCity.SlavePen;
                bool on = market && Flat(pp - ThebesGen.At(pc.x, pc.y, 0f)) < 90f;
                if (check)
                {
                    foreach (var s in slaves) if (s.F != null && s.F.gameObject.activeSelf != on) { s.F.gameObject.SetActive(on); if (on) { s.OnBlock = false; ThebesDirector.Put(s.F, new Vector3(s.To.x, ThebesGen.HeightAt(s.To.x, s.To.y), s.To.y)); blockT = 1f; } }
                    if (dealer != null && dealer.gameObject.activeSelf != on) { dealer.gameObject.SetActive(on); if (on) ThebesDirector.Put(dealer, ThebesCity.Marks["slave_dealer"]); }
                }
                if (on)
                {
                    var hh = ThebesCity.SlavePenHalf;
                    // one on the stone, another every 40 s
                    if ((blockT -= dt) <= 0f && slaves.Count > 0)
                    {
                        blockT = 40f;
                        // the one shown steps down to the front of the pen; another is put up on the stone
                        foreach (var s in slaves)
                            if (s.OnBlock && s.F != null) { s.OnBlock = false; if (s.F.InActivity) s.F.AbortActivity(); var dn = PenWorld(0f, 0.4f); ThebesDirector.Put(s.F, dn); s.To = new Vector2(dn.x, dn.z); s.Wait = 2f; }
                        var pick = slaves[showDice.Next(slaves.Count)];
                        pick.OnBlock = true;
                        if (pick.F != null && pick.F.gameObject.activeSelf)
                        {
                            if (pick.F.InActivity) pick.F.AbortActivity();
                            var up = ThebesCity.Marks.TryGetValue("slave_block", out var bk) ? bk : pick.F.transform.position;
                            ThebesDirector.Put(pick.F, up + Vector3.up * 0.6f);
                        }
                    }
                    var blockAt = ThebesCity.Marks.TryGetValue("slave_block", out var ba) ? ba : Vector3.zero;
                    var blockFace = ThebesCity.Faces.TryGetValue("slave_block", out var bf) ? bf : Vector3.forward;
                    foreach (var s in slaves)
                    {
                        var f = s.F; if (f == null || !f.gameObject.activeSelf || !f.IsAlive || f.KnockedOut) continue;
                        if (f.State != FighterState.Idle && !f.InActivity) { f.Move(Vector3.zero); continue; }
                        if (s.OnBlock) { if (!f.InActivity) { f.Move(Vector3.zero); f.SetFacing(blockFace); } continue; }
                        if (f.InActivity) { if ((s.Wait -= dt) <= 0f) f.StopActivity(); continue; }
                        if (s.Wait > 0f) { f.Move(Vector3.zero); s.Wait -= dt; continue; }
                        Vector3 to = new Vector3(s.To.x, f.transform.position.y, s.To.y);
                        Vector3 d = to - f.transform.position; d.y = 0f;
                        if (d.magnitude > 0.4f && (s.Walk += dt) < 9f) { f.WalkMode = true; f.Move(d.normalized * 0.55f); f.SetFacing(d); continue; }
                        f.Move(Vector3.zero); s.Walk = 0f;
                        // there: a new place in the pen, after a while (now and then down on the straw instead)
                        if (showDice.NextDouble() < 0.3) { if (f.TryActivity(Fighter.ActSitGround)) { s.Wait = 12f + (float)showDice.NextDouble() * 15f; continue; } }
                        var np = PenWorld(((float)showDice.NextDouble() * 2f - 1f) * hh.x, ((float)showDice.NextDouble() * 2f - 1f) * hh.y * 0.55f + 0.5f);
                        s.To = new Vector2(np.x, np.z); s.Wait = 2f + (float)showDice.NextDouble() * 5f;
                    }
                    if (dealer != null && dealer.gameObject.activeSelf && dealer.State == FighterState.Idle)
                    {
                        Vector3 look = ThebesCity.Faces.TryGetValue("slave_dealer", out var df) ? df : Vector3.forward;
                        if (Flat(pp - dealer.transform.position) < 6f) look = pp - dealer.transform.position;
                        Go(dealer, ThebesCity.Marks["slave_dealer"], look);
                    }
                }
            }
            // ---- the theatre
            if (ThebesCity.HasTheater && showFighters[0] != null && showFighters[1] != null && ThebesCity.Marks.TryGetValue("theater", out var tc))
            {
                bool on = show && Flat(pp - tc) < 80f;
                if (check)
                {
                    for (int i = 0; i < 2; i++) { var f = showFighters[i]; if (f.gameObject.activeSelf != on) { f.gameObject.SetActive(on); if (on) ThebesDirector.Put(f, ThebesCity.Marks[i == 0 ? "th_fight_a" : "th_fight_b"]); } }
                    if (herald != null && herald.gameObject.activeSelf != on) { herald.gameObject.SetActive(on); if (on) ThebesDirector.Put(herald, ThebesCity.Marks["th_herald"]); }
                    foreach (var (f, at) in watchers)
                    {
                        if (f == null) continue;
                        if (f.gameObject.activeSelf != on) { f.gameObject.SetActive(on); if (on) ThebesDirector.Put(f, at.position + at.rotation * Vector3.forward * 0.6f); }
                        if (on && !f.InActivity && f.State == FighterState.Idle && f.IsGrounded) f.TryActivityAt(Fighter.ActChair, at, at.position + at.rotation * Vector3.forward * 0.6f, true);
                    }
                }
                if (on)
                {
                    var toSeats = ThebesCity.Faces.TryGetValue("theater", out var sf) ? sf : Vector3.back;
                    boutT += dt;
                    if (!bowing && boutT > 38f)
                    {
                        // the bout over: both turn to the seats and bow, the people cheer
                        bowing = true; boutT = 0f; bouts++;
                        Gladiator.Audio.AudioManager.At3D("cheer", tc, 0.55f);
                        foreach (var f in showFighters) { f.SetBlock(false); f.Move(Vector3.zero); f.SetFacing(toSeats); }
                    }
                    if (bowing)
                    {
                        if (boutT > 0.5f && boutT < 0.6f) foreach (var f in showFighters) f.TryTaunt(4);
                        if (boutT > 1.5f && boutT < 1.6f && herald != null) herald.TryTaunt(3);
                        if (boutT > 7f) { bowing = false; boutT = 0f; }
                        foreach (var f in showFighters) if (f.State == FighterState.Idle) Go(f, ThebesCity.Marks[f == showFighters[0] ? "th_fight_a" : "th_fight_b"], toSeats);
                    }
                    else
                        for (int i = 0; i < 2; i++)
                        {
                            var f = showFighters[i]; var o = showFighters[1 - i];
                            Vector3 home = ThebesCity.Marks[i == 0 ? "th_fight_a" : "th_fight_b"];
                            // they circle a little round the middle as the bout goes
                            float ang = Mathf.Sin(boutT * 0.25f) * 35f;
                            Vector3 mid = (ThebesCity.Marks["th_fight_a"] + ThebesCity.Marks["th_fight_b"]) * 0.5f;
                            home = mid + Quaternion.Euler(0f, ang, 0f) * (home - mid);
                            Vector3 look = o.transform.position - f.transform.position;
                            if (f.State == FighterState.Idle || f.State == FighterState.Blocking) Go(f, home, look, 0.45f);
                            if ((guardT[i] -= dt) <= 0f) f.SetBlock(false);
                            if ((swingT[i] -= dt) <= 0f)
                            {
                                double r = showDice.NextDouble();
                                if (r < 0.45) { if (f.TryAttack(AttackType.Light)) Blows++; }
                                else if (r < 0.6) { if (f.TryAttack(AttackType.Heavy)) { Blows++; if (showDice.NextDouble() < 0.4) Gladiator.Audio.AudioManager.At3D("cheer_small", tc, 0.3f); } }
                                else { f.SetBlock(true); guardT[i] = 0.6f + (float)showDice.NextDouble() * 0.7f; }
                                swingT[i] = 0.8f + (float)showDice.NextDouble() * 1.2f;
                            }
                        }
                    if (herald != null && herald.gameObject.activeSelf && herald.State == FighterState.Idle)
                        Go(herald, ThebesCity.Marks["th_herald"], (showFighters[0].transform.position + showFighters[1].transform.position) * 0.5f - herald.transform.position);
                }
            }
        }
    }
}
