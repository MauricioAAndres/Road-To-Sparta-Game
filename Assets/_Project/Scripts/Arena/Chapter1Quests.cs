using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gladiator.Arena
{
    /// <summary>
    /// The side quests of chapter I. What has happened is kept as facts ("ruins_seen", "lord_down"...): a quest is given by
    /// one fact and each of its steps is done by another, so whatever order things happen in, the quest shows the step after
    /// the last one done. Together the facts are shared (each game tells the others what it saw; the host tells everything
    /// now and then), so the party has the same quests. A line at the top right follows one quest (the compass points to
    /// its objective); Tab lists them all, and E there follows another one.
    /// </summary>
    public class Chapter1Quests : MonoBehaviour
    {
        public static Chapter1Quests Instance { get; private set; }

        public class Quest
        {
            public string Id, Title, Given;
            public string[] Steps, Facts, Where; // Where: the mark the compass points to for each step (null: none)
            public bool Ordered; // its steps are done one after the other (a fact found early counts when its turn comes)
            public float[] Kill;  // for the steps that are to kill: how far round the step's mark the enemies are shown on the compass
        }

        static readonly Quest[] Own =
        {
            new Quest { Id = "main", Title = "EL CAMINO A TEBAS", Given = "q_main",
                Steps = new[] { "REUNETE CON PANTITES EN SU CAMPAMENTO, ANTE LAS PUERTAS DE BEOCIA (LA X ROJA DEL MAPA)", "CONSIGUE ROPA DE MERCENARIO O DE ALDEANO PARA TI Y LOS CUATRO (KLEANDROS Y SUS MERCENARIOS, O LA GENTE DE LA ALDEA)", "LLEVALE LA ROPA A PANTITES Y SUS HOPLITAS", "BUSCA UNA FORMA DE CRUZAR LA MURALLA: LOS PESCADORES, LA ALDEA, LOS MERCENARIOS... O ALGO MAS ESCONDIDO", "CRUZA LA MURALLA DE BEOCIA: PANTITES Y LOS SUYOS ESPERARAN FUERA TU SOGA" },
                Facts = new[] { "main_met", "clothes_got", "clothes_given", "way_found", "wall_crossed" }, Where = new[] { "msgcamp", null, "msgcamp", null, null }, Ordered = true },
            new Quest { Id = "friend", Title = "UN AMIGO EN EL PUERTO", Given = "q_friend",
                Steps = new[] { "VE AL PUERTO PESQUERO A VER A EUMEO, EL VIEJO AMIGO DE AGIS" }, Facts = new[] { "q_port" }, Where = new[] { "port" } },
            // Kleandros's three tasks: his men in a fight, three Persian camps, the great camp's plunder (the naphtha)
            new Quest { Id = "mercs", Title = "LA DEUDA DE LOS MERCENARIOS", Given = "q_mercs",
                Steps = new[] { "AYUDA A LOS MERCENARIOS QUE PELEAN CON LOS PERSAS JUNTO AL CAMINO DEL CENTRO", "VUELVE CON KLEANDROS, EN SU CAMPAMENTO DE LAS COLINAS" },
                Facts = new[] { "skirm0_mercs", "mercs_paid" }, Where = new[] { "skirm0", "mcamp2" }, Kill = new[] { 30f, 0f } },
            new Quest { Id = "raids", Title = "TIENDAS ROJAS", Given = "q_raids",
                Steps = new[] { "ATACA Y SAQUEA TRES CAMPAMENTOS PERSAS (0 DE 3): ESTAN MARCADOS EN EL MAPA", "ATACA Y SAQUEA TRES CAMPAMENTOS PERSAS (1 DE 3): ESTAN MARCADOS EN EL MAPA", "ATACA Y SAQUEA TRES CAMPAMENTOS PERSAS (2 DE 3): ESTAN MARCADOS EN EL MAPA", "VUELVE CON KLEANDROS" },
                Facts = new[] { "raid1", "raid2", "raid3", "raids_paid" }, Where = new[] { PersianCampNear, PersianCampNear, PersianCampNear, "mcamp2" }, Ordered = true, Kill = new[] { 30f, 30f, 30f, 0f } },
            new Quest { Id = "naphtha", Title = "FUEGO PERSA", Given = "q_naphtha",
                Steps = new[] { "ROBA EL BOTIN DEL GRAN CAMPAMENTO PERSA, ENTRE LA TORRE VIGIA Y LA MURALLA: ENTRE EL ESTA LA NAFTA", "LLEVALE EL BOTIN A KLEANDROS", "VE A LA REJA DEL RIO, BAJO LA MURALLA, Y PON LAS VASIJAS DE NAFTA CONTRA LOS BARROTES (E)", "GOLPEA LAS VASIJAS CON TU ARMA PARA PRENDER LA NAFTA" },
                Facts = new[] { "naphtha", "naphtha_taught", "naphtha_placed", "way_grate" }, Where = new[] { "naphtha", "mcamp2", "wall_grate0", "wall_grate0" }, Ordered = true, Kill = new[] { 60f, 0f, 0f, 0f } },
            new Quest { Id = "mine", Title = "LA MINA ABANDONADA", Given = "mine_found",
                Steps = new[] { "ATRAVIESA LAS GALERIAS DE LA MINA HASTA SU SALIDA, AL OTRO LADO DE LA MURALLA" }, Facts = new[] { "way_mine" }, Where = new[] { "mine" } },
            new Quest { Id = "ruins", Title = "LA ESPADA PERDIDA DE MICENAS", Given = "q_ruins",
                Steps = new[] { "VE A LAS RUINAS DE LA FORTALEZA MICENICA, AL OESTE", "BUSCA ENTRE LAS RUINAS LA ENTRADA AL FUERTE" },
                Facts = new[] { "ruins_seen", "crypt_found" }, Where = new[] { "ruins", "crypt_door" } },
            new Quest { Id = "lord", Title = "EL SEÑOR DE MICENAS", Given = "crypt_found",
                Steps = new[] { "BAJA AL FUERTE BAJO LAS RUINAS", "ACABA CON LOS GUARDIANES DEL FUERTE", "MATA AL SEÑOR DE MICENAS EN SU TUMBA" },
                Facts = new[] { "crypt_in", "guards_down", "lord_down" }, Where = new[] { "crypt_door", "tomb", "lord" }, Kill = new[] { 0f, 45f, 30f } },
            new Quest { Id = "hunter", Title = "EL CAZADOR PERDIDO", Given = "q_hunter",
                Steps = new[] { "VE AL ALTAR DE HERMES, JUNTO AL CAMINO DE LA MONTAÑA", "SIGUE EL RASTRO DE SANGRE", "BUSCA A LISIAS EN LA CUEVA", "VUELVE CON LOS CAZADORES" },
                Facts = new[] { "altar", "cave_in", "body", "hunters_told" }, Where = new[] { "altar", null, "hunter_body", "hunters" } },
            new Quest { Id = "bandits", Title = "LOS BANDIDOS DE LA MONTAÑA", Given = "q_bandits",
                Steps = new[] { "VE AL CAMPAMENTO DE LOS BANDIDOS, AL SUR DEL CAMINO DE LA MONTAÑA", "DERROTA A LYKOS, EL JEFE DE LOS BANDIDOS", "VUELVE CON NICIAS Y LOS REFUGIADOS" },
                Facts = new[] { "bandits_seen", "chief_down", "refugees_told" }, Where = new[] { "bandits", "bandits", "nicias" }, Kill = new[] { 0f, 75f, 0f } },
            new Quest { Id = "village", Title = "LA ALDEA EN LLAMAS", Given = "q_village",
                Steps = new[] { "EXPULSA A LOS PERSAS QUE ESTAN QUEMANDO LA ALDEA", "VUELVE AL CAMPO DE REFUGIADOS Y HABLA CON NICIAS", "HABLA CON NICIAS: VOLVED JUNTOS A LA ALDEA" },
                Facts = new[] { "village_free", "village_told", "village_rebuilt" }, Where = new[] { "village", "nicias", "nicias" }, Ordered = true, Kill = new[] { 95f, 0f, 0f } },
            new Quest { Id = "port", Title = "EL PUERTO ATACADO", Given = "q_port",
                Steps = new[] { "ELIMINA A LOS 12 PERSAS QUE ATACAN EL PUERTO PESQUERO", "HABLA CON EUMEO, EL ANCIANO DEL PUERTO" },
                Facts = new[] { "port_free", "port_thanked" }, Where = new[] { "port", "port_elder" }, Kill = new[] { 95f, 0f } },
            new Quest { Id = "trident", Title = "EL TRIDENTE DE POSEIDON", Given = "q_trident",
                Steps = new[] { "RECUPERA EL TRIDENTE DE POSEIDON", "DEVUELVE EL TRIDENTE A EUMEO, EN EL PUERTO PESQUERO" },
                Facts = new[] { "trident_taken", "trident_back" }, Where = new[] { null, "port_elder" }, Ordered = true },
            new Quest { Id = "artemis", Title = "LA ESTATUA ROBADA", Given = "q_artemis",
                Steps = new[] { "RECUPERA LA ESTATUA DE ARTEMISA DEL CAMPAMENTO PERSA MAS AL SUR DEL CAMINO DE LA MONTAÑA", "DEVUELVE LA ESTATUA A SU PEDESTAL EN EL SANTUARIO DE ARTEMISA", "ENCUENTRA LA CABEZA DE LA ESTATUA", "PON LA CABEZA EN LA ESTATUA DE ARTEMISA", "HABLA CON LA SACERDOTISA CALIRROE AL CAER LA NOCHE" },
                Facts = new[] { "statue_taken", "statue_back", "head_found", "head_back", "rite_done" }, Where = new[] { "statue_loot", "artemis_pedestal", null, "artemis_pedestal", "priestess" }, Ordered = true, Kill = new[] { 40f, 0f, 0f, 0f, 0f } },
        };

        /// <summary>Every quest: chapter I's own, and the allied captains' jobs.</summary>
        public static readonly Quest[] All = Join(Own, Chapter1Allies.Quests());
        static Quest[] Join(Quest[] a, Quest[] b) { var l = new List<Quest>(a); l.AddRange(b); return l.ToArray(); }

        public static Quest ById(string id) { foreach (var q in All) if (q.Id == id) return q; return null; }

        /// <summary>A quest step's "where" that is no one mark: the nearest Persian camp not yet plundered.</summary>
        public const string PersianCampNear = "pcamp_near";
        /// <summary>The small Persian camps Kleandros wants plundered (the great camp is the third task).</summary>
        public static readonly string[] PersianCamps = { "pcamp1", "pcamp2", "pcamp3", "pcamp4", "pcamp5", "pcamp6", "pcamp7", "pcamp8", "pcampbig" };
        public int Raided { get { int n = 0; foreach (var c in PersianCamps) if (Has("raided_" + c)) n++; return n; } }

        /// <summary>A Persian camp cleared and its chest emptied: one more for Kleandros.</summary>
        public void Plundered(string camp)
        {
            if (System.Array.IndexOf(PersianCamps, camp) < 0 || Has("raided_" + camp)) return;
            Set("raided_" + camp);
            int n = Raided;
            for (int k = 1; k <= Mathf.Min(3, n); k++) Set("raid" + k);
            if (Has("q_raids") && !Has("raids_paid")) hud?.ShowMessage(n >= 3 ? "CAMPAMENTO PERSA SAQUEADO (3 DE 3): VUELVE CON KLEANDROS" : "CAMPAMENTO PERSA SAQUEADO (" + n + " DE 3)", 3.5f);
            Debug.Log($"[CH1] the Persian camp {camp} plundered ({n})");
        }

        /// <summary>Where a step's "where" is now (from <paramref name="p"/>).</summary>
        public Vector3? MarkOf(string where, Vector3 p)
        {
            if (where == null) return null;
            if (where != PersianCampNear) return Chapter1Places.Marks.TryGetValue(where, out var at) ? at : (Vector3?)null;
            Vector3? best = null; float bd = float.MaxValue;
            foreach (var c in PersianCamps)
            {
                if (Has("raided_" + c) || !Chapter1Places.Marks.TryGetValue(c, out var m)) continue;
                float d = (m - p).sqrMagnitude;
                if (d < bd) { bd = d; best = m; }
            }
            return best;
        }

        readonly HashSet<string> facts = new HashSet<string>();
        readonly Dictionary<string, int> stage = new Dictionary<string, int>();
        public string Tracked { get; private set; }
        public int Completed { get; private set; }
        Fighter player; GameHUD hud;
        Text line;
        float checkT, syncT;
        Gladiator.Net.NetSession hooked;
        static Gladiator.Net.NetSession Net { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame ? n : null; } }

        public static Chapter1Quests Attach(GameObject host, Fighter p, GameHUD h)
        {
            var c = host.AddComponent<Chapter1Quests>();
            c.player = p; c.hud = h;
            Instance = c;
            foreach (var q in All) c.stage[q.Id] = -1;
            c.MakeLine();
            if (h != null) { h.InfoExtra = c.Journal; h.InfoAction = c.Next; }
            // the quest objects carried (the inventory's MISION)
            Gladiator.Combat.Pack.QuestSource = () =>
            {
                var l = new List<KeyValuePair<string, string>>();
                if (c.Has("naphtha") && !c.Has("naphtha_placed") && !c.Has("way_grate")) l.Add(c.Has("naphtha_taught") ? new KeyValuePair<string, string>("Vasijas de nafta", "Fuego persa. Kleandros te enseno: en la reja del rio, E para ponerlas contra los barrotes, y un golpe con el arma.")
                                                                                                         : new KeyValuePair<string, string>("Botin de Arsames", "Plata persa y dos vasijas de nafta, robadas del gran campamento. Llevaselo a Kleandros."));
                Chapter1Allies.Carried(c, l);
                if (c.Has("clothes_got") && !c.Has("clothes_given")) l.Add(new KeyValuePair<string, string>("Fardo de ropa", "Ropa " + (c.Has("disguise") ? "de mercenario" : "de aldeano") + " para Pantites y sus tres hoplitas. Llevasela a su campamento, ante las puertas."));
                return l;
            };
            return c;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (hooked != null) hooked.GameMessage -= OnNet;
            if (line != null) Destroy(line.gameObject);
        }

        public bool Has(string fact) => facts.Contains(fact);
        /// <summary>Tests: a fact undone.</summary>
        public void Forget(string fact) => facts.Remove(fact);
        public int FactCount => facts.Count;
        public IEnumerable<string> AllFacts => facts;

        /// <summary>The facts of a saved game, quietly (no banners, nothing told to the others but by the usual sync).</summary>
        public void Restore(IEnumerable<string> saved)
        {
            if (saved == null) return;
            foreach (var f in saved) if (!string.IsNullOrEmpty(f)) facts.Add(f);
            // (a game saved before these facts existed)
            if (facts.Contains("disguise") || facts.Contains("disguise_v")) facts.Add("clothes_got");
            foreach (var w in new[] { "way_boat", "way_cart", "way_grate", "way_mine" }) if (facts.Contains(w)) facts.Add("way_found");
            Completed = 0;
            foreach (var q in All) { stage[q.Id] = Compute(q, facts); if (stage[q.Id] >= q.Steps.Length) Completed++; }
            Tracked = FirstActive();
            Paint();
            Debug.Log($"[CH1] quests restored: {facts.Count} facts, {Completed} done, following {Tracked ?? "none"}");
        }

        /// <summary>-1 not given; 0..n-1 the step to do; n done.</summary>
        public int Stage(string id) => stage.TryGetValue(id, out int s) ? s : -1;
        public bool Done(string id) { var q = ById(id); return q != null && Stage(id) >= q.Steps.Length; }
        public bool Active(string id) { var q = ById(id); int s = Stage(id); return q != null && s >= 0 && s < q.Steps.Length; }

        static int Compute(Quest q, HashSet<string> f)
        {
            if (!f.Contains(q.Given)) return -1;
            int k = 0;
            if (q.Ordered) { while (k < q.Facts.Length && f.Contains(q.Facts[k])) k++; return k; }
            for (int i = 0; i < q.Facts.Length; i++) if (f.Contains(q.Facts[i])) k = i + 1;
            return k;
        }

        /// <summary>Something has happened (said to everybody when it is new).</summary>
        public void Set(string fact, bool tell = true)
        {
            if (string.IsNullOrEmpty(fact) || !facts.Add(fact)) return;
            Debug.Log($"[CH1] quest fact: {fact}");
            // Kleandros's clothes: into the backpack (to put on with I, before the wall)
            if (fact == "disguise" && Gladiator.Combat.Pack.Wearing != "ropa_mercenario" && !Gladiator.Combat.Pack.Items.Contains("c:ropa_mercenario"))
                Gladiator.Combat.Pack.Items.Add("c:ropa_mercenario"); // it is given whatever the weight: the quest needs it
            if (fact == "disguise_v" && Gladiator.Combat.Pack.Wearing != "ropa_aldeano" && !Gladiator.Combat.Pack.Items.Contains("c:ropa_aldeano"))
                Gladiator.Combat.Pack.Items.Add("c:ropa_aldeano");
            if (tell) Net?.Send("C1Q", fact);
            Refresh();
            Follows(fact);
            if (OnMap(fact)) Chapter1Map.Instance?.Rebuild();
        }

        /// <summary>What a fact brings with it: clothes got (of either kind), a way over the wall found (of any kind).</summary>
        /// <summary>The facts that change what the map shows (Kleandros's camp, the Persian camps, the great camp).</summary>
        static bool OnMap(string fact) => fact == "mercs_paid" || fact == "q_raids" || fact == "raids_paid" || fact.StartsWith("raided_") || fact == "found_pfort";

        void Follows(string fact)
        {
            if (fact == "q_naphtha") Set("found_pfort"); // (Kleandros says where it is: on the map from now on)
            if (fact == "disguise" || fact == "disguise_v") Set("clothes_got");
            if (fact.StartsWith("way_") && fact != "way_found") Set("way_found");
        }

        /// <summary>The quests again after the facts changed: new ones, steps done, quests finished.</summary>
        void Refresh()
        {
            foreach (var q in All)
            {
                int was = stage[q.Id], now = Compute(q, facts);
                if (now == was) continue;
                stage[q.Id] = now;
                if (now < 0) continue;
                bool done = now >= q.Steps.Length;
                if (was < 0)
                {
                    if (done) { Completed++; Show("MISION CUMPLIDA", q.Title, new Color(1f, 0.8f, 0.25f)); }
                    else { Show("NUEVA MISION: " + q.Title, q.Steps[now], new Color(0.95f, 0.85f, 0.55f)); Tracked = q.Id; }
                }
                else if (done) { Completed++; Show("MISION CUMPLIDA", q.Title, new Color(1f, 0.8f, 0.25f)); if (Tracked == q.Id) Tracked = FirstActive(); }
                else { hud?.ShowMessage("OBJETIVO: " + q.Steps[now], 3.5f); if (Tracked == null) Tracked = q.Id; }
                Debug.Log($"[CH1] quest {q.Id}: stage {was} -> {now}{(done ? " (done)" : "")}");
            }
            if (Tracked != null && !Active(Tracked)) Tracked = FirstActive();
            Paint();
        }

        string FirstActive() { foreach (var q in All) if (Active(q.Id)) return q.Id; return null; }

        float bannerOff;
        readonly Queue<(string, string, Color)> banners = new Queue<(string, string, Color)>();
        public string LastBanner { get; private set; }
        void Show(string title, string sub, Color c) { banners.Enqueue((title, sub, c)); }
        void NextBanner()
        {
            if (hud == null || banners.Count == 0) return;
            var (title, sub, c) = banners.Dequeue();
            hud.ShowBanner(title, sub, c);
            LastBanner = title + " / " + sub;
            bannerOff = Time.time + 3.6f;
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.18f);
        }

        /// <summary>Tab, E: follow the next quest still to do.</summary>
        public void Next()
        {
            var act = new List<string>();
            foreach (var q in All) if (Active(q.Id)) act.Add(q.Id);
            if (act.Count == 0) { Tracked = null; Paint(); return; }
            int i = Tracked != null ? act.IndexOf(Tracked) : -1;
            Tracked = act[(i + 1) % act.Count];
            Paint();
        }

        /// <summary>The list in the Tab panel.</summary>
        string Journal()
        {
            var sb = new System.Text.StringBuilder("MISIONES" + (FirstActive() != null ? "   [" + (GameInput.UsingGamepad ? "A" : "E") + "] SEGUIR OTRA" : "") + "\n");
            bool any = false;
            foreach (var q in All)
            {
                int s = Stage(q.Id); if (s < 0) continue;
                any = true;
                bool done = s >= q.Steps.Length;
                sb.Append(done ? "  + " : q.Id == Tracked ? "  > " : "  - ").Append(q.Title);
                sb.Append(done ? "  (CUMPLIDA)" : ": " + q.Steps[s]).Append('\n');
            }
            if (!any) sb.Append("  NINGUNA TODAVIA: HABLA CON LA GENTE QUE ENCUENTRES\n");
            return sb.ToString();
        }

        /// <summary>Where the followed quest's objective is (null: nowhere to point at).</summary>
        public Vector3? Objective()
        {
            var q = Tracked != null ? ById(Tracked) : null;
            int s = q != null ? Stage(q.Id) : -1;
            if (q == null || s < 0 || s >= q.Steps.Length || q.Where[s] == null) return null;
            return MarkOf(q.Where[s], player != null ? player.transform.position : Vector3.zero);
        }

        void MakeLine()
        {
            if (hud == null || hud.Compass == null) return;
            var root = hud.Compass.transform.parent as RectTransform;
            var go = new GameObject("Ch1Quest", typeof(RectTransform));
            go.transform.SetParent(root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-12f, -10f);
            rt.sizeDelta = new Vector2(360f, 60f);
            line = go.AddComponent<Text>();
            line.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            line.fontSize = 13; line.alignment = TextAnchor.UpperRight; line.raycastTarget = false;
            line.horizontalOverflow = HorizontalWrapMode.Wrap; line.verticalOverflow = VerticalWrapMode.Overflow;
            line.color = new Color(1f, 0.93f, 0.78f);
            line.supportRichText = true;
            var sh = go.AddComponent<Shadow>(); sh.effectColor = Color.black; sh.effectDistance = new Vector2(1, -1);
            Paint();
        }

        /// <summary>The line at the top right: the followed quest and its step.</summary>
        void Paint()
        {
            if (line == null) return;
            var q = Tracked != null ? ById(Tracked) : null;
            int s = q != null ? Stage(q.Id) : -1;
            line.text = q == null || s < 0 || s >= q.Steps.Length ? "" : "<color=#ffcc55>" + q.Title + "</color>\n" + q.Steps[s];
        }

        public string Line => line != null ? line.text : "";

        void Update()
        {
            if (player == null) return;
            var n = Net;
            if (n != hooked) { if (hooked != null) hooked.GameMessage -= OnNet; hooked = n; if (n != null) n.GameMessage += OnNet; }
            if (Chapter1Crossings.Busy) { if (line != null) line.enabled = false; return; } // (the crossing seen: no quest line, no places come upon)
            if (bannerOff > 0f && Time.time > bannerOff) { bannerOff = 0f; hud?.HideBanner(); }
            if (bannerOff <= 0f && banners.Count > 0) NextBanner();
            // the host tells all it knows now and then (for whoever missed something)
            if (n != null && n.IsHost && (syncT -= Time.deltaTime) <= 0f) { syncT = 5f; if (facts.Count > 0) n.Send("C1QS", string.Join(",", facts)); }
            if (hud != null && hud.Compass != null)
            {
                var at = Objective();
                if (at.HasValue) { hud.Compass.Target = at.Value; hud.Compass.TargetName = Tracked == "hunter" && Stage("hunter") == 3 ? "CAZADORES" : TargetName(); }
                else if (Tracked != null) { hud.Compass.Target = null; }
                else { hud.Compass.Target = Chapter1Places.BoeotiaGate; hud.Compass.TargetName = "TEBAS"; }
            }
            if (hud != null && hud.Compass != null && (foesT -= Time.deltaTime) <= 0f) { foesT = 0.25f; FoesOnCompass(); }
            if (line != null) line.enabled = hud == null || !(hud.InfoOpen || GameHUD.ForceInfo || GameHUD.MapOpen);
            if ((checkT -= Time.deltaTime) > 0f) return;
            checkT = 0.4f;
            See(player.transform.position);
        }

        float foesT;
        /// <summary>A step that is to kill: the enemies still standing round its mark, red diamonds on the compass.</summary>
        void FoesOnCompass()
        {
            var list = hud.Compass.Foes;
            list.Clear();
            var q = Tracked != null ? ById(Tracked) : null;
            int s = q != null ? Stage(q.Id) : -1;
            if (q == null || q.Kill == null || s < 0 || s >= q.Kill.Length || q.Kill[s] <= 0f || q.Where[s] == null) return;
            var at = MarkOf(q.Where[s], player.transform.position);
            if (Chapter1Foes.Instance == null || !at.HasValue) return;
            Chapter1Foes.Instance.Hostiles(at.Value, q.Kill[s], list);
        }

        /// <summary>For the tests: how many enemies the compass shows.</summary>
        public int FoesShown => hud != null && hud.Compass != null ? hud.Compass.Foes.Count : 0;

        string TargetName()
        {
            var q = ById(Tracked); int s = Stage(Tracked);
            switch (q.Where[s]) { case PersianCampNear: return "PERSAS"; case "ruins": return "RUINAS"; case "crypt_door": return "FUERTE"; case "tomb": case "lord": return "TUMBA"; case "altar": return "ALTAR"; case "hunter_body": return "LISIAS"; case "bandits": return "BANDIDOS"; case "refugees": return "REFUGIADOS"; case "nicias": return "NICIAS"; case "msgcamp": return "PANTITES"; case "skirm0": return "MERCENARIOS"; case "mcamp2": return "KLEANDROS"; case "rope_spot": return "LA SOGA"; case "naphtha": return "NAFTA"; case "wall_grate0": return "LA REJA"; case "mine": return "LA MINA"; case "village": return "ALDEA"; case "hunters": return "CAZADORES"; case "port": return "PUERTO"; case "port_elder": return "EUMEO"; case "statue_loot": return "ESTATUA"; case "artemis_pedestal": return "SANTUARIO"; case "priestess": return "SACERDOTISA"; }
            return "";
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        /// <summary>What the player has come to see with his own eyes.</summary>
        void See(Vector3 p)
        {
            var M = Chapter1Places.Marks;
            bool above = p.y > Chapter1Places.Under + 100f;
            if (above)
            {
                if (!Has("ruins_seen") && M.TryGetValue("ruins", out var r) && Flat(p, r) < 60f) Set("ruins_seen");
                if (!Has("crypt_found") && M.TryGetValue("crypt_door", out var cd) && Flat(p, cd) < 9f)
                {
                    hud?.Dialogue?.Say("UNA INSCRIPCION SOBRE LA PUERTA", "AQUI DUERME EL SEÑOR DE MICENAS. MALDITO QUIEN TURBE SU SUEÑO.", 5f);
                    Set("crypt_found");
                }
                if (!Has("altar") && M.TryGetValue("altar", out var al) && Flat(p, al) < 10f)
                {
                    if (Active("hunter")) hud?.ShowMessage("HAY SANGRE JUNTO AL ALTAR... UN RASTRO SE PIERDE ENTRE LOS ARBOLES, HACIA EL OESTE", 4.5f);
                    Set("altar");
                }
                if (!Has("bandits_seen") && M.TryGetValue("bandits", out var b) && Flat(p, b) < 80f) Set("bandits_seen");
                // the sanctuary: plundered (the priestess will tell)
                if (!Has("sanctuary_seen") && M.TryGetValue("sanctuary", out var sa) && Flat(p, sa) < 35f)
                {
                    if (!Has("q_artemis")) hud?.ShowMessage("EL SANTUARIO HA SIDO SAQUEADO. HABLA CON LA SACERDOTISA", 4.5f);
                    Set("sanctuary_seen");
                }
                // the village: burning (its people will tell)
                if (!Has("village_seen") && M.TryGetValue("village", out var vl) && Flat(p, vl) < 120f)
                {
                    if (!Has("village_free")) hud?.Dialogue?.Say("LA ALDEA ARDE", "LOS PERSAS LA ESTAN SAQUEANDO. SU GENTE HUYO AL CAMPO DE REFUGIADOS.", 5f);
                    Set("village_seen");
                }
                // the port: shouts from it as one comes near (while the Persians are there)
                if (!Has("q_port") && M.TryGetValue("port", out var pt) && Flat(p, pt) < 130f)
                {
                    if (!Has("port_free")) hud?.Dialogue?.Say("GRITOS DESDE EL PUERTO", "¡LOS PERSAS! ¡ESTAN ROMPIENDO LAS PUERTAS! ¡QUE ALGUIEN NOS AYUDE, POR LOS DIOSES!", 5f);
                    Set("q_port");
                }
            }
            // the old mine by the wall (a secret: nobody sends one there)
            if (above && !Has("mine_found") && M.TryGetValue("mine", out var mn) && Flat(p, mn) < 16f)
            {
                hud?.Dialogue?.Say("UNA MINA ABANDONADA", "TABLAS PODRIDAS TAPAN LA BOCA DE UNA GALERIA. SALE UN AIRE FRIO, Y DESDE MUY ADENTRO LLEGA UN LAMENTO. LAS GALERIAS VAN HACIA EL SUR... HACIA EL OTRO LADO DE LA MURALLA.", 6f);
                Set("mine_found");
            }
            if (Chapter1Foes.Inside == "crypt") Set("crypt_in");
            if (Chapter1Foes.Inside == "cave") Set("cave_in");
            if (Chapter1Foes.Inside == "mine") Set("mine_found");
        }

        void OnNet(int from, string type, string payload)
        {
            if (type == "C1Q")
            {
                if (!facts.Add(payload)) return;
                Debug.Log($"[CH1] quest fact (from {from}): {payload}");
                Refresh(); Follows(payload);
                // another player took the villagers home: everybody goes with them (the cut, the elder's thanks and his reward)
                if (payload == "village_rebuilt") Chapter1Things.Instance?.HomeFromAfar();
            }
            else if (type == "C1QS")
            {
                bool any = false;
                foreach (var f in payload.Split(',')) if (f.Length > 0 && facts.Add(f)) any = true;
                if (any) Refresh();
            }
        }

        /// <summary>For the tests: the facts known.</summary>
        public string Facts() { var l = new List<string>(facts); l.Sort(); return string.Join(",", l); }
    }
}
