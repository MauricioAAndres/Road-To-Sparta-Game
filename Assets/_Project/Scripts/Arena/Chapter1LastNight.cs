using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The last night before the gates of Boeotia. The way over the wall chosen, the King's hunters fall on Pantites'
    /// camp with Hidarnes, their captain (the one who sealed the orders found on the leaders' belts). Pantites and his
    /// three take up their spears beside the Spartan; the allies he helped come to the noise: two men of each camp whose
    /// jobs he finished, two of Kleandros' sellswords if he worked for him. Won, the five go over the wall as before;
    /// beaten, the night begins again (no loss). Alone or the host only: a client who takes a way crosses at once.
    /// </summary>
    public class Chapter1LastNight : MonoBehaviour
    {
        public static Chapter1LastNight Instance { get; private set; }
        Fighter player; GameHUD hud; ArenaBootstrap boot;
        public const string Fact = "last_night";
        public const string CaptainName = "Hidarnes, capitan de los cazadores";
        public bool Running { get; private set; }
        public int Tries { get; private set; }
        public bool HelpersCame { get; private set; }
        /// <summary>Tests: won, it does not go on over the wall (that would end the chapter).</summary>
        public bool NoCross;
        public readonly List<Fighter> Foes = new List<Fighter>();
        public readonly List<Fighter> Allies = new List<Fighter>();   // those who came to help (not Pantites' four)
        public Fighter Captain { get; private set; }
        static Chapter1Quests Q => Chapter1Quests.Instance;
        static Gladiator.Net.NetSession Net { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame ? n : null; } }

        public static Chapter1LastNight Attach(GameObject host, Fighter p, GameHUD h, ArenaBootstrap b)
        {
            var c = host.AddComponent<Chapter1LastNight>();
            c.player = p; c.hud = h; c.boot = b;
            Instance = c;
            return c;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Whether the fight comes before the crossing (not won yet; alone, or the host).</summary>
        public bool Due => Q != null && !Q.Has(Fact) && (Net == null || Net.IsHost) && boot != null;

        public void Begin(string way) { if (!Running) StartCoroutine(Run(way)); }

        /// <summary>Who comes: each camp whose jobs were all done and paid, and "mercs" for Kleandros' men.</summary>
        public static List<string> Helpers()
        {
            var l = new List<string>();
            if (Q == null) return l;
            foreach (var c in Chapter1Allies.Camps)
            {
                bool any = false, all = true;
                foreach (var j in Chapter1Allies.Jobs) if (j.Camp == c.Id) { any = true; if (!Q.Has(j.Id + "_paid")) all = false; }
                if (any && all) l.Add(c.Id);
            }
            if (Q.Has("mercs_paid")) l.Add("mercs");
            return l;
        }

        static Vector3 Camp => Chapter1Places.Marks.TryGetValue("msgcamp", out var m) ? m : Chapter1Places.Spot("gates");
        /// <summary>The way they come from: up the road, away from the wall.</summary>
        static Vector3 From
        {
            get { Vector3 d = Camp - Chapter1Places.BoeotiaGate; d.y = 0f; return d.sqrMagnitude > 1f ? d.normalized : Vector3.forward; }
        }
        static Vector3 Ground(Vector3 p) { p.y = Chapter1Land.HeightAt(p.x, p.z) + 0.2f; return p; }

        IEnumerator Run(string way)
        {
            Running = true; Tries++; HelpersCame = false;
            var fade = Chapter1Foes.Instance;
            var dir = Chapter1Director.Instance;
            var helpers = Helpers();
            Debug.Log($"[LAST] the last night (try {Tries}), crossing by the {way}; helpers [{string.Join(", ", helpers)}]");
            if (fade != null) yield return fade.FadeTo(1f, 0.8f);
            if (Net == null) { float h = Chapter1.Hour; if (h < 20.5f && h > 5f) Chapter1.Advance(21f - h); }
            Vector3 c = Camp, from = From, side = Vector3.Cross(Vector3.up, from);
            Chapter1Director.Put(player, Ground(c + from * 5f));
            player.SetFacing(from);
            player.Health.Heal(player.Health.Max);
            int k = 0;
            foreach (var f in Chapter1Main.Escort())
            {
                if (f == null) continue;
                if (!f.gameObject.activeSelf) f.gameObject.SetActive(true);
                if (f.InActivity) f.StopActivity();
                Chapter1Director.Put(f, Ground(c + from * 3.2f + side * ((k - 1.5f) * 1.7f)));
                f.SetFacing(from);
                Arm(f);
                k++;
            }
            yield return new WaitForSeconds(0.4f);
            hud?.ShowBanner("LA ULTIMA NOCHE", "ANTE LAS PUERTAS DE BEOCIA", new Color(1f, 0.55f, 0.3f));
            if (fade != null) yield return fade.FadeTo(0f, 1f);
            yield return new WaitForSeconds(1.5f);
            hud?.HideBanner();
            yield return Say(Chapter1Places.Messengers[0], "¡ESPARTANO, ARRIBA! ¡ANTORCHAS EN EL CAMINO! SON LOS CAZADORES DEL REY... VIENEN POR TI. ¡ESCUDOS, HERMANOS!", 4.5f);
            SpawnFoes(c, from, side, helpers.Count);
            hud?.ShowBanner("¡LOS CAZADORES DEL REY!", "HIDARNES Y SUS HOMBRES CAEN SOBRE EL CAMPAMENTO", new Color(1f, 0.45f, 0.3f));
            StartCoroutine(BannerOff(3f));
            yield return Say(CaptainName, "¡HIDARNES TE SALUDA, ESPARTANO! TE HE SEGUIDO DESDE LAS TERMOPILAS. ESTA NOCHE EL GRAN REY TENDRA TU CABEZA.", 3.5f, false);

            float t0 = Time.time, aim = 0f;
            while (true)
            {
                if (dir != null && dir.Down) { yield return Lost(way); yield break; }
                int alive = 0; foreach (var f in Foes) if (f != null && f.IsAlive) alive++;
                if (alive == 0) break;
                if (!HelpersCame && helpers.Count > 0 && (Time.time - t0 > 12f || alive <= Foes.Count * 0.6f)) CallHelpers(helpers, c, from, side);
                if ((aim -= Time.deltaTime) <= 0f) { aim = 0.4f; Aim(); }
                yield return null;
            }

            // won
            Q?.Set(Fact, false);
            int coins = 25; Chapter1Loot.Drachmas += coins;
            Gladiator.Progression.Experience.Gain(250, "la ultima noche ante las puertas");
            Debug.Log($"[LAST] won: helpers {helpers.Count} ({Allies.Count} men, {AlliesStanding} standing), +{coins} darics; drachmas {Chapter1Loot.Drachmas}");
            yield return new WaitForSeconds(1.5f);
            foreach (var f in AllOfUs()) { var ai = f.GetComponent<EnemyAI>(); if (ai != null) ai.enabled = false; f.Move(Vector3.zero); f.SetBlock(false); }
            hud?.ShowMessage("EN EL CINTO DE HIDARNES: LA ORDEN DEL REY CON TU NOMBRE... Y " + coins + " DARICOS (TIENES " + Chapter1Loot.Drachmas + ")", 4.5f);
            yield return Say(Chapter1Places.Messengers[0], "SE ACABO. NADIE MAS NOS SEGUIRA ESTA NOCHE: EL REY TENDRA QUE BUSCARSE OTRO CAZADOR.", 4f);
            foreach (var id in helpers)
            {
                Fighter who = null; foreach (var f in Allies) if (f != null && f.IsAlive && f.name.EndsWith("|" + id)) { who = f; break; }
                if (who == null) continue;
                yield return Say(who.DisplayName, Farewell(id), 4f);
            }
            yield return Say(Chapter1Places.Messengers[0], "AHORA, A LA MURALLA. ES LA HORA, ESPARTANO.", 3f);
            RestoreEscort();
            Running = false;
            if (NoCross) yield break;
            var main = Chapter1Main.Instance;
            if (main != null) yield return main.Cross(way);
        }

        IEnumerator BannerOff(float s) { yield return new WaitForSeconds(s); hud?.HideBanner(); }

        /// <summary>Beaten: the night begins again, all of it, with nothing lost.</summary>
        IEnumerator Lost(string way)
        {
            Debug.Log($"[LAST] the Spartan fell (try {Tries}): the night begins again");
            yield return null;
            hud?.ShowBanner("HAS CAIDO", "PERO LA NOCHE AUN NO HA TERMINADO...", new Color(1f, 0.4f, 0.3f));
            yield return new WaitForSeconds(2.5f);
            var fade = Chapter1Foes.Instance;
            if (fade != null) yield return fade.FadeTo(1f, 0.8f);
            Clear();
            RestoreEscort();
            Chapter1Director.Instance?.Respawn();
            hud?.ShowMessage("LOS DIOSES TE DAN OTRA OPORTUNIDAD: LA NOCHE VUELVE A EMPEZAR", 3f);
            yield return new WaitForSeconds(0.5f);
            StartCoroutine(Run(way)); // (still Running all the while: nobody else begins it twice)
        }

        static string Farewell(string id)
        {
            switch (id)
            {
                case "focios": return "LOS FOCIOS NO OLVIDAMOS A QUIEN NOS AYUDA, ESPARTANO. QUE ZEUS TE ABRA LAS PUERTAS DE TEBAS.";
                case "corintios": return "CORINTO TE DEBE UNA. CUANDO VUELVAS POR EL ISTMO, PREGUNTA POR ARISTEAS.";
                case "locrios": return "VE CON LOS DIOSES. NOSOTROS SEGUIREMOS ESPERANDO A QUE LOS TEBANOS ABRAN... AUNQUE YA NO LO CREO.";
                default: return "KLEANDROS DICE QUE YA NO LE DEBES NADA. Y QUE SI EN TEBAS PAGAN MEJOR, LE AVISES.";
            }
        }

        // ------------------------------------------------------------------ the fighters
        void Arm(Fighter f)
        {
            f.Harmless = false; f.Spectator = false;
            var ai = f.GetComponent<EnemyAI>();
            if (ai == null) { ai = f.gameObject.AddComponent<EnemyAI>(); ai.Aggression = 0.9f; ai.BlockChance = 0.4f; ai.DodgeChance = 0.15f; ai.NoKicks = true; }
            ai.enabled = false;
        }

        void RestoreEscort()
        {
            foreach (var f in Chapter1Main.Escort())
            {
                if (f == null) continue;
                var ai = f.GetComponent<EnemyAI>(); if (ai != null) { ai.OnlyTarget = null; ai.enabled = false; }
                if (f.KnockedOut) f.WakeUp(0f);
                f.Move(Vector3.zero); f.SetBlock(false);
                f.Harmless = true; f.Spectator = true;
                f.Health.Heal(f.Health.Max);
            }
        }

        void SpawnFoes(Vector3 c, Vector3 from, Vector3 side, int helpers)
        {
            Clear();
            int n = Mathf.Min(12, 8 + helpers); // (more of them when more come to help)
            var fresh = new List<Fighter>();
            for (int k = 0; k < n; k++)
            {
                float across = (k - (n - 1) * 0.5f) * 3.2f;
                Vector3 at = Ground(c + from * (26f + (k % 3) * 2.5f) + side * across);
                bool captain = k == n / 2, archer = k == 0 || k == n - 1;
                var f = boot.SpawnPersian(at, 3, 300 + k * 7, captain);
                Chapter1Director.Put(f, at);
                f.SetFacing(-from);
                if (archer) { f.UnequipAll(); f.Equip(WeaponFactory.Create(WeaponLibrary.PersianBow)); }
                if (captain) { f.DisplayName = CaptainName; f.Health.SetMax(f.Health.Max * 2.2f, true); Captain = f; }
                else f.DisplayName = archer ? "Arquero cazador" : "Cazador persa";
                var ai = f.GetComponent<EnemyAI>(); if (ai != null) ai.OnlyTarget = player;
                Foes.Add(f); fresh.Add(f);
            }
            if (Net != null) Gladiator.Net.NetArena.Instance?.AddBots(fresh);
            Debug.Log($"[LAST] {n} hunters come, {CaptainName} at their head");
        }

        static readonly Dictionary<string, string[]> Names = new Dictionary<string, string[]>
        {
            ["focios"] = new[] { "Damon", "Hipias" }, ["corintios"] = new[] { "Eumenes", "Teages" },
            ["locrios"] = new[] { "Nicandro", "Formion" }, ["mercs"] = new[] { "Sitalces", "Bendis" },
        };

        void CallHelpers(List<string> helpers, Vector3 c, Vector3 from, Vector3 side)
        {
            HelpersCame = true;
            var fresh = new List<Fighter>();
            var said = new List<string>();
            int h = 0;
            foreach (var id in helpers)
            {
                float flank = h % 2 == 0 ? 1f : -1f;
                for (int k = 0; k < 2; k++)
                {
                    Vector3 at = Ground(c + side * flank * (20f + k * 1.8f) + from * (8f + h * 2.5f));
                    string name = Names[id][k];
                    Fighter f;
                    if (id == "mercs")
                    {
                        f = boot.SpawnMercenary(at, 11 + k * 5, 3);
                        boot.Enemies.Remove(f);
                        f.DisplayName = name;
                    }
                    else
                    {
                        var col = Chapter1Allies.Colours("ally_" + id);
                        var look = Prologue.SpartanLook(name, 6100 + h * 37 + k * 11);
                        look.ClothOverride = col.cloth; look.CrestOverride = col.crest;
                        f = CharacterFactory.Create(name, look, at, Quaternion.LookRotation(-side * flank), player.TeamId, Prologue.SpartanArmor());
                        boot.BotLooks[f] = look;
                        f.Equip(WeaponFactory.Create(k == 0 ? WeaponLibrary.Dory : WeaponLibrary.Kopis));
                        if (ShieldLibrary.Aspis != null) Shield.Attach(f, ShieldLibrary.Aspis, col.shield, 1.25f);
                        Gladiator.Progression.StatEffects.ApplyToEnemy(f, 3, true);
                        var a = f.gameObject.AddComponent<EnemyAI>();
                        a.Aggression = 1f; a.BlockChance = 0.4f; a.DodgeChance = 0.15f; a.NoKicks = true;
                    }
                    Chapter1Director.Put(f, at);
                    f.TeamId = player.TeamId;
                    f.Health.SetMax(f.Health.Max * 1.4f, true);
                    f.name = "Ally " + name + "|" + id;
                    if (id != "mercs") Portraits.Tag(f, "Hoplita");
                    Allies.Add(f); fresh.Add(f);
                }
                said.Add(id == "mercs" ? "LOS HOMBRES DE KLEANDROS" : id == "focios" ? "LOS FOCIOS" : id == "corintios" ? "LOS CORINTIOS" : "LOS LOCRIOS");
                h++;
            }
            if (Net != null) Gladiator.Net.NetArena.Instance?.AddBots(fresh);
            hud?.ShowBanner("¡REFUERZOS!", string.Join(", ", said) + " ACUDEN AL RUIDO DE LA PELEA", new Color(0.6f, 0.85f, 1f));
            StartCoroutine(BannerOff(3f));
            var first = Allies.Count > 0 ? Allies[0] : null;
            if (first != null)
            {
                string cry = helpers[0] == "mercs" ? "¡KLEANDROS NOS MANDA, ESPARTANO! ¡A ELLOS!"
                           : "¡" + said[0] + " ESTAMOS CONTIGO, ESPARTANO! ¡" + CampCaptain(helpers[0]).ToUpperInvariant() + " NOS MANDA!";
                if (hud != null && hud.Dialogue != null) hud.Dialogue.Say(first.DisplayName.ToUpperInvariant(), cry, 3.5f);
            }
            Debug.Log($"[LAST] help comes: [{string.Join(", ", helpers)}], {fresh.Count} men");
        }

        static string CampCaptain(string id) { foreach (var c in Chapter1Allies.Camps) if (c.Id == id) return c.Captain; return id; }

        IEnumerable<Fighter> AllOfUs()
        {
            foreach (var f in Chapter1Main.Escort()) if (f != null && f.IsAlive) yield return f;
            foreach (var f in Allies) if (f != null && f.IsAlive) yield return f;
        }
        /// <summary>How many hunters go for the Spartan now (tests).</summary>
        public int OnHim { get; private set; }
        public int AlliesStanding { get { int n = 0; foreach (var f in Allies) if (f != null && f.IsAlive) n++; return n; } }

        /// <summary>Who goes for whom: each of ours for the nearest hunter; each hunter for the nearest of us, the Spartan
        /// counting a little nearer (it is his head they came for).</summary>
        public const int OnPlayer = 3, OnAlly = 2;   // how many hunters may go for one man at once (no dogpiles)
        void Aim()
        {
            var ours = new List<Fighter>(AllOfUs());
            var count = new Dictionary<Fighter, int>();
            // the nearest first: they get the first pick
            var order = new List<Fighter>();
            foreach (var f in Foes) if (f != null && f.IsAlive && f.GetComponent<EnemyAI>() != null) order.Add(f);
            order.Sort((a, b) => Vector3.Distance(a.transform.position, player.transform.position).CompareTo(Vector3.Distance(b.transform.position, player.transform.position)));
            foreach (var f in order)
            {
                var ai = f.GetComponent<EnemyAI>();
                Fighter best = null; float bd = 1e9f;
                void Try(Fighter o, float bias, int cap)
                {
                    if (o == null || !o.IsAlive || o.KnockedOut) return;
                    count.TryGetValue(o, out int c); if (c >= cap) return;
                    float d = Vector3.Distance(f.transform.position, o.transform.position) + bias;
                    if (d < bd) { bd = d; best = o; }
                }
                Try(player, -3f, f == Captain ? 99 : OnPlayer); // (Hidarnes always wants him)
                foreach (var o in ours) Try(o, 0f, OnAlly);
                if (best == null) { Try(player, 0f, 99); foreach (var o in ours) Try(o, 0f, 99); }
                if (best != null) { count.TryGetValue(best, out int c2); count[best] = c2 + 1; }
                ai.OnlyTarget = best;
            }
            OnHim = count.TryGetValue(player, out int ph) ? ph : 0;
            foreach (var o in ours)
            {
                var ai = o.GetComponent<EnemyAI>(); if (ai == null) continue;
                Fighter best = null; float bd = 1e9f;
                foreach (var f in Foes)
                {
                    if (f == null || !f.IsAlive || f.KnockedOut) continue;
                    float d = Vector3.Distance(f.transform.position, o.transform.position);
                    if (d < bd) { bd = d; best = f; }
                }
                ai.OnlyTarget = best;
                if (ai.enabled != (best != null)) ai.enabled = best != null;
                if (best == null) o.Move(Vector3.zero);
            }
        }

        /// <summary>The hunters and the helpers taken away (a night begun again, or the tests).</summary>
        public void Clear()
        {
            foreach (var f in Foes) if (f != null) { boot?.Enemies.Remove(f); Destroy(f.gameObject); }
            foreach (var f in Allies) if (f != null) Destroy(f.gameObject);
            Foes.Clear(); Allies.Clear(); Captain = null;
        }

        IEnumerator Say(string who, string line, float secs, bool upper = true)
        {
            string name = upper ? who.ToUpperInvariant() : who.ToUpperInvariant();
            if (hud != null && hud.Dialogue != null) hud.Dialogue.Say(name, line, secs); else hud?.ShowMessage(name + ": " + line, secs);
            yield return new WaitForSeconds(secs);
        }
    }
}
