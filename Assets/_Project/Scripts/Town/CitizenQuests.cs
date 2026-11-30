using System.Collections.Generic;
using Gladiator.Arena;
using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.PS2Style;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Town
{
    public enum QuestKind { Lost, Thief, Delivery }
    public enum QuestStage { Offered, Active, Return, Done, Failed }

    /// <summary>One townsperson's request for the day.</summary>
    public class CitizenQuest
    {
        public QuestKind Kind;
        public QuestStage Stage;
        public int GiverId, TargetId = -1;
        public string Item, Title;
        public int Reward, Xp;
        public Vector3 Spot;          // where the lost thing lies, where the thief hides
        public bool Carried;          // the thing is in your hands
        public float Deadline;        // day * 24 + hour
    }

    /// <summary>
    /// The townspeople's own requests: every day three of them need a hand and wear a gold mark over the head. Talk to
    /// one (E) and he tells you what happened:
    ///   LOST     - he lost something (a ring, a purse, an amulet...) somewhere in town: find it (a light marks the
    ///              place), pick it up, bring it back to him.
    ///   THIEF    - a thief took something from him: find the thief (a light), beat him down, take it back, return it.
    ///   DELIVERY - a parcel for somebody else in town: find that person (a light) and hand it over.
    /// Paid in coin and experience, and the townsperson likes you better. One request at a time, besides the scribe's
    /// errands; a request kept past its time is lost. Offline only (online the town is shared).
    /// </summary>
    public class CitizenQuests : MonoBehaviour
    {
        public const int PerDay = 3;
        public const float Hours = 4f;
        static readonly string[] LostItems = { "EL ANILLO DE PLATA", "LA BOLSA DE MONEDAS", "EL AMULETO DE ATENEA", "LA LLAVE DE BRONCE", "EL COLLAR DE AMBAR", "LA ESTATUILLA DE HERMES" };
        static readonly string[] Parcels = { "UNA CESTA DE HIGOS", "UN ANFORA DE ACEITE", "UNA CARTA SELLADA", "UN MANTO NUEVO", "UN QUESO DE CABRA" };

        // the day's requests survive a trip to the arena (the town is rebuilt)
        static int questDay = -1, questSeed;
        static readonly List<CitizenQuest> quests = new List<CitizenQuest>();
        public static IReadOnlyList<CitizenQuest> Quests => quests;
        public static CitizenQuest Current { get { foreach (var q in quests) if (q.Stage == QuestStage.Active || q.Stage == QuestStage.Return) return q; return null; } }
        public static int Completed { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { questDay = -1; quests.Clear(); Completed = 0; }

        TownBootstrap town;
        TownManager manager;
        Fighter player;
        GameObject beacon, item;
        Fighter thief;
        bool thiefDown;
        float thiefGone = -1f;
        readonly Dictionary<int, GameObject> marks = new Dictionary<int, GameObject>();
        Material gold, blue;
        /// <summary>What the prompt line says when nothing else does: the request in hand.</summary>
        public string IdlePrompt { get; private set; } = "";
        public string LastOutcome { get; private set; } = "";

        static bool Online { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame; } }
        static string Coin => Gladiator.Arena.Corinth.Active ? "DRACMAS" : "DENARIOS";
        float Now { get { var sim = TownSimulation.Instance; return sim != null ? sim.Day * 24f + sim.Hour : Time.time / 60f; } }

        public void Init(TownBootstrap t, TownManager m)
        {
            town = t; manager = m; player = t.Player;
            gold = PS2Materials.Flat(new Color(1f, 0.82f, 0.2f), 0.25f);
            blue = PS2Materials.Flat(new Color(0.35f, 0.75f, 1f), 0.25f);
            if (Online) return;
            EnsureQuests();
            var cur = Current;
            if (cur != null) Resume(cur);
            int open = quests.FindAll(q => q.Stage == QuestStage.Offered).Count;
            if (cur == null && open > 0) StartCoroutine(Tell(7f, "HOY " + open + (open == 1 ? " VECINO NECESITA" : " VECINOS NECESITAN") + " AYUDA: BUSCA LAS MARCAS DORADAS SOBRE SUS CABEZAS"));
            Debug.Log($"[QUESTS] {quests.Count} requests today: " + string.Join(" | ", quests.ConvertAll(q => q.Title + " (" + q.Stage + ")")));
        }

        System.Collections.IEnumerator Tell(float after, string line)
        {
            yield return new WaitForSeconds(after);
            if (town != null && town.Hud != null && Current == null) town.Hud.ShowMessage(line, 5f);
        }

        // ---- for the tests: what E would do at the right place
        public void TestPickUp() { var q = Current; if (q != null) PickUp(q); }
        public void TestFinish() { var q = Current; if (q != null) Finish(q, null); }
        public Fighter Thief => thief;
        public GameObject LostThing => item;

        // ------------------------------------------------------------------ the day's requests
        public void EnsureQuests()
        {
            var sim = TownSimulation.Instance;
            if (sim == null) return;
            if (questDay == sim.Day && questSeed == town.Layout.Seed && quests.Count > 0) return;
            questDay = sim.Day; questSeed = town.Layout.Seed;
            quests.Clear();
            var rng = new System.Random(town.Layout.Seed * 977 + sim.Day * 61);
            // grown townspeople, not the watch, not the shopkeepers' counters (they stay behind them)
            var pool = sim.Citizens.FindAll(c => c.Age >= 18 && c.Job != Job.Guardia);
            for (int i = 0; i < PerDay && pool.Count > 1; i++)
            {
                var giver = pool[rng.Next(pool.Count)];
                pool.Remove(giver);
                var kind = (QuestKind)(i % 3);
                var q = new CitizenQuest { Kind = kind, GiverId = giver.Id, Stage = QuestStage.Offered };
                switch (kind)
                {
                    case QuestKind.Lost:
                        q.Item = LostItems[rng.Next(LostItems.Length)];
                        q.Title = q.Item + " DE " + giver.Name.ToUpperInvariant();
                        q.Reward = 30 + 5 * rng.Next(5); q.Xp = 50;
                        break;
                    case QuestKind.Thief:
                        q.Item = LostItems[rng.Next(LostItems.Length)];
                        q.Title = "EL LADRON DE " + giver.Name.ToUpperInvariant();
                        q.Reward = 60 + 10 * rng.Next(4); q.Xp = 90;
                        break;
                    default:
                        var to = pool[rng.Next(pool.Count)];
                        q.TargetId = to.Id;
                        q.Item = Parcels[rng.Next(Parcels.Length)];
                        q.Title = "UN ENCARGO PARA " + to.Name.ToUpperInvariant();
                        q.Reward = 25 + 5 * rng.Next(5); q.Xp = 40;
                        break;
                }
                // somewhere in the streets, away from the giver's house
                q.Spot = StreetSpot(rng);
                quests.Add(q);
            }
        }

        Vector3 StreetSpot(System.Random rng)
        {
            var lots = town.Layout.Lots.FindAll(l => !l.Hidden && Flat(l.Center - town.Layout.Fountain) > 20f);
            if (lots.Count == 0) return town.Layout.Fountain;
            var lot = lots[rng.Next(lots.Count)];
            Vector3 want = lot.Center + lot.Front * (lot.Depth * 0.5f + 3.2f) + lot.Right * ((float)rng.NextDouble() - 0.5f) * lot.Width * 0.6f;
            return TownNavMesh.Snap(want, out var at, 6f) ? at : want;
        }

        CitizenData Citizen(int id)
        {
            var sim = TownSimulation.Instance;
            return sim != null ? sim.Citizens.Find(c => c.Id == id) : null;
        }

        CitizenQuest OfferBy(int citizenId)
        {
            foreach (var q in quests) if (q.GiverId == citizenId && (q.Stage == QuestStage.Offered || q.Stage == QuestStage.Return)) return q;
            return null;
        }

        /// <summary>Where a townsperson is now (in the street, or at the door of his house when he is inside).</summary>
        Vector3? WhereIs(int citizenId)
        {
            foreach (var n in town.Spawner.Active) if (n.Citizen != null && n.Citizen.Id == citizenId) return n.transform.position;
            var sim = TownSimulation.Instance;
            var c = Citizen(citizenId);
            if (sim == null || c == null) return null;
            var loc = sim.WhereIs(c, sim.Hour);
            if (loc.Indoors && loc.PlaceId != null && loc.PlaceId.StartsWith("home") && int.TryParse(loc.PlaceId.Substring(4), out int lot))
            {
                var h = town.HouseOfLot(lot);
                if (h != null && h.Door != null) return h.Door.Center + h.transform.forward * 0.8f;
            }
            return loc.Position;
        }

        /// <summary>Is the townsperson at his house's door while inside (you knock and he comes out to the door).</summary>
        bool AtTheirDoor(int citizenId, Vector3 p)
        {
            foreach (var n in town.Spawner.Active) if (n.Citizen != null && n.Citizen.Id == citizenId) return false; // he is out: talk to him
            var w = WhereIs(citizenId);
            return w.HasValue && Flat(w.Value - p) < 2.4f;
        }

        // ------------------------------------------------------------------ talking (called by the town's E handler)
        /// <summary>The request things near the player: prompt and E. True if it took the moment.</summary>
        public bool Handle(Vector3 p, string key)
        {
            if (town == null || player == null || Online) return false;
            var cur = Current;
            // the lost thing on the ground
            if (cur != null && cur.Kind == QuestKind.Lost && !cur.Carried && item != null && Flat(item.transform.position - p) < 1.8f)
            {
                town.Hud.SetPrompt(key + "RECOGER " + cur.Item);
                if (GameInput.InteractPressed) PickUp(cur);
                return true;
            }
            // the thief down on the street: take it back
            if (cur != null && cur.Kind == QuestKind.Thief && cur.Stage == QuestStage.Active && thiefDown && thief != null && Flat(thief.transform.position - p) < 2.2f)
            {
                town.Hud.SetPrompt(key + "RECUPERAR " + cur.Item);
                if (GameInput.InteractPressed) PickUp(cur);
                return true;
            }
            // the parcel's receiver (in the street, or at his door)
            if (cur != null && cur.Kind == QuestKind.Delivery && cur.Stage == QuestStage.Active)
            {
                var near = town.Spawner.Nearest(p, 2.3f);
                bool here = (near != null && near.Citizen != null && near.Citizen.Id == cur.TargetId) || AtTheirDoor(cur.TargetId, p);
                if (here)
                {
                    var to = Citizen(cur.TargetId);
                    town.Hud.SetPrompt(key + "ENTREGAR " + cur.Item + " A " + (to != null ? to.Name.ToUpperInvariant() : "SU DUEÑO"));
                    if (GameInput.InteractPressed) Finish(cur, near);
                    return true;
                }
            }
            // a townsperson with a request (or waiting for what you bring back)
            var npc = town.Spawner.Nearest(p, 2.3f);
            CitizenQuest q = npc != null && npc.Citizen != null && !npc.Fleeing && !npc.Controlled ? OfferBy(npc.Citizen.Id) : null;
            if (q == null && cur != null && cur.Stage == QuestStage.Return && AtTheirDoor(cur.GiverId, p)) q = cur;
            if (q == null) return false;
            var giver = Citizen(q.GiverId);
            string who = giver != null ? giver.Name.ToUpperInvariant() : "EL VECINO";
            if (q.Stage == QuestStage.Return)
            {
                town.Hud.SetPrompt(key + "DEVOLVER " + q.Item + " A " + who);
                if (GameInput.InteractPressed) Finish(q, npc);
            }
            else
            {
                town.Hud.SetPrompt(key + "HABLAR CON " + who + "  (NECESITA AYUDA)");
                if (GameInput.InteractPressed) Offer(q, npc);
            }
            return true;
        }

        string Story(CitizenQuest q)
        {
            switch (q.Kind)
            {
                case QuestKind.Lost: return "¡Ay, he perdido " + Lower(q.Item) + " por las calles! ¿Me ayudas a buscar?";
                case QuestKind.Thief: return "¡Un ladron me ha robado " + Lower(q.Item) + " y se esconde en el barrio! Dale su merecido y devuélveme lo robado.";
                default:
                    var to = Citizen(q.TargetId);
                    return "¿Le llevarias " + Lower(q.Item) + " a " + (to != null ? to.Name : "un amigo") + (to != null ? " (" + to.JobName + ")" : "") + "? Yo no puedo dejar lo mio.";
            }
        }

        static string Lower(string s) => string.IsNullOrEmpty(s) ? s : s.ToLowerInvariant();

        void Offer(CitizenQuest q, CitizenNPC npc)
        {
            var giver = Citizen(q.GiverId);
            if (npc != null && npc.Fighter != null) { Vector3 to = player.transform.position - npc.transform.position; to.y = 0f; npc.Fighter.SetFacing(to); }
            var cur = Current;
            var opts = new List<ChoiceMenu.Option>();
            if (cur != null)
            {
                town.Hud.ShowMessage((giver != null ? giver.Name.ToUpperInvariant() + ": " : "") + "VEO QUE YA ANDAS OCUPADO. VUELVE CUANDO ACABES.", 4f);
                return;
            }
            opts.Add(new ChoiceMenu.Option
            {
                Label = "TE AYUDO   (" + q.Reward + " " + Coin + ", " + q.Xp + " EXP)",
                Blurb = Story(q) + "  Plazo: " + Mathf.RoundToInt(Hours) + " horas.",
                OnChoose = () => Accept(q),
            });
            opts.Add(new ChoiceMenu.Option { Label = "AHORA NO", Blurb = Story(q), OnChoose = () => { } });
            ChoiceMenu.Ensure().Open(giver != null ? giver.Name.ToUpperInvariant() + " (" + giver.JobName.ToUpperInvariant() + ")" : "UN VECINO", opts);
            manager.MenuOpenedByService();
        }

        /// <summary>Takes a request (public for tests).</summary>
        public bool Accept(CitizenQuest q)
        {
            if (q == null || q.Stage != QuestStage.Offered || Current != null) return false;
            q.Stage = QuestStage.Active;
            q.Carried = q.Kind == QuestKind.Delivery;
            q.Deadline = Now + Hours;
            Resume(q);
            town.Hud.ShowMessage("ACEPTADO: " + q.Title + "  (" + Mathf.RoundToInt(Hours) + " h)", 4.5f);
            Gladiator.Audio.AudioManager.UI("ui_select");
            Debug.Log($"[QUESTS] accepted {q.Kind}: {q.Title} spot={q.Spot}");
            return true;
        }

        void PickUp(CitizenQuest q)
        {
            q.Carried = true;
            q.Stage = QuestStage.Return;
            if (item != null) Destroy(item);
            item = null;
            town.Hud.ShowMessage("TIENES " + q.Item + ": DEVUELVESELO A SU DUEÑO (LO MARCA UNA LUZ AZUL)", 4.5f);
            Gladiator.Audio.AudioManager.UI("ui_select");
            Debug.Log($"[QUESTS] picked up {q.Item}");
        }

        /// <summary>The request done: paid, liked better.</summary>
        void Finish(CitizenQuest q, CitizenNPC npc)
        {
            q.Stage = QuestStage.Done;
            Completed++;
            LastOutcome = "done";
            var gm = GameManager.Instance;
            if (gm != null) gm.Profile.AddDenarii(q.Reward);
            var sim = TownSimulation.Instance;
            var giver = Citizen(q.GiverId);
            if (sim != null && giver != null) sim.ChangeRelation(giver, 10);
            if (npc != null && npc.Fighter != null) { Vector3 to = player.transform.position - npc.transform.position; to.y = 0f; npc.Fighter.SetFacing(to); }
            ClearWorld();
            string thanks = q.Kind == QuestKind.Delivery ? "¡GRACIAS! YA LO ESPERABA." : "¡LOS DIOSES TE LO PAGUEN, FORASTERO!";
            var speaker = q.Kind == QuestKind.Delivery ? Citizen(q.TargetId) : giver;
            town.Hud.ShowMessage((speaker != null ? speaker.Name.ToUpperInvariant() + ": " : "") + thanks, 4.5f);
            town.Hud.ShowResult("¡" + q.Title + "!", "AYUDA CUMPLIDA:  +" + q.Reward + " " + Coin, 3.5f);
            Gladiator.Progression.Experience.Gain(q.Xp, "ayuda a un vecino");
            Gladiator.Audio.AudioManager.UI("ui_select");
            Debug.Log($"[QUESTS] done {q.Kind}: {q.Title} +{q.Reward} +{q.Xp} xp");
        }

        void Fail(CitizenQuest q, string outcome, string message)
        {
            q.Stage = QuestStage.Failed;
            LastOutcome = outcome;
            ClearWorld();
            town.Hud.ShowMessage(message, 4.5f);
            Debug.Log($"[QUESTS] failed {q.Kind}: {outcome}");
        }

        // ------------------------------------------------------------------ the world: the light, the lost thing, the thief
        void Resume(CitizenQuest q)
        {
            ClearWorld();
            beacon = new GameObject("QuestBeacon");
            beacon.transform.SetParent(transform, false);
            PS2Spawn.Box(beacon.transform, "Ray", new Vector3(0.14f, 9f, 0.14f), new Vector3(0, 7.5f, 0), blue);
            PS2Spawn.Box(beacon.transform, "Head", new Vector3(0.5f, 0.5f, 0.5f), new Vector3(0, 3.0f, 0), blue, Quaternion.Euler(45f, 0f, 45f));
            if (q.Kind == QuestKind.Lost && !q.Carried)
            {
                item = new GameObject("LostItem");
                item.transform.position = q.Spot + Vector3.up * 0.12f;
                PS2Spawn.Box(item.transform, "Thing", new Vector3(0.22f, 0.14f, 0.22f), Vector3.zero, gold, Quaternion.Euler(0f, 30f, 0f));
                PS2Spawn.Box(item.transform, "Glint", new Vector3(0.08f, 0.5f, 0.08f), new Vector3(0, 0.4f, 0), gold);
            }
            if (q.Kind == QuestKind.Thief && q.Stage == QuestStage.Active) SpawnThief(q);
        }

        void SpawnThief(CitizenQuest q)
        {
            var look = CharacterAppearance.Random(new System.Random(q.GiverId * 13 + questDay), true);
            look.Name = "Ladron";
            look.Armor = 0; look.Helmet = false; look.Outfit = 1; look.ClothColor = 7; look.Shirt = 1;
            look.Femininity = 0f;
            thief = CharacterFactory.Create("Ladron", look, q.Spot + Vector3.up * 0.05f, Quaternion.identity, 9);
            thief.Health.SetMax(90f, true);
            thief.MinHealth = 1f;
            thief.DamageMultiplier = 0.7f;
            thief.MoveSpeed = 4.4f;
            thief.Equip(WeaponFactory.Create(WeaponLibrary.Dagger));
            var ai = thief.gameObject.AddComponent<EnemyAI>();
            ai.OnlyTarget = player;
            ai.enabled = false;
            thiefDown = false;
            thiefGone = -1f;
        }

        void ClearWorld()
        {
            if (beacon != null) Destroy(beacon);
            if (item != null) Destroy(item);
            beacon = item = null;
            if (thief != null && thiefGone < 0f) { Destroy(thief.gameObject); thief = null; }
        }

        /// <summary>Where the light stands now (tests, the prompt).</summary>
        public Vector3? Target()
        {
            var q = Current;
            if (q == null) return null;
            if (q.Stage == QuestStage.Return) return WhereIs(q.GiverId);
            switch (q.Kind)
            {
                case QuestKind.Lost: return q.Spot;
                case QuestKind.Thief: return thief != null ? thief.transform.position : q.Spot;
                default: return WhereIs(q.TargetId);
            }
        }

        // ------------------------------------------------------------------ every frame
        void Update()
        {
            if (town == null || player == null || Online) return;
            UpdateMarks();
            if (thiefGone >= 0f && Time.time > thiefGone) { if (thief != null) Destroy(thief.gameObject); thief = null; thiefGone = -1f; }
            var q = Current;
            if (q == null) { IdlePrompt = ""; return; }
            float left = q.Deadline - Now;
            int m = Mathf.Max(0, Mathf.RoundToInt(left * 60f));
            IdlePrompt = q.Title + (q.Stage == QuestStage.Return ? ": DEVUELVESELO" : "") + "   (queda " + (m / 60) + " h " + (m % 60).ToString("00") + " min)";
            if (left <= 0f)
            {
                Fail(q, "late", "SE TE PASO EL PLAZO: " + q.Title + " QUEDA SIN HACER");
                return;
            }
            var target = Target();
            if (beacon != null && target.HasValue)
            {
                beacon.transform.position = new Vector3(target.Value.x, 0f, target.Value.z);
                beacon.transform.Rotate(0f, 90f * Time.deltaTime, 0f);
            }
            if (item != null) item.transform.Rotate(0f, 60f * Time.deltaTime, 0f);
            if (q.Kind == QuestKind.Thief && q.Stage == QuestStage.Active) UpdateThief(q);
        }

        void UpdateThief(CitizenQuest q)
        {
            if (thief == null) { SpawnThief(q); return; }
            if (thiefDown) return;
            var ai = thief.GetComponent<EnemyAI>();
            float d = Flat(thief.transform.position - player.transform.position);
            bool near = d < 10f && !player.KnockedOut;
            if (ai != null && ai.enabled != near) { ai.enabled = near; if (!near) { thief.Move(Vector3.zero); thief.SetBlock(false); } }
            if (thief.Health.Normalized <= 0.15f)
            {
                thiefDown = true;
                if (ai != null) ai.enabled = false;
                Vector3 dir = thief.transform.position - player.transform.position; dir.y = 0f;
                thief.KnockDown(dir.sqrMagnitude > 0.01f ? dir.normalized : -thief.transform.forward, 600f);
                thiefGone = Time.time + 40f;
                town.Hud.ShowMessage("¡EL LADRON ESTA EN EL SUELO!  RECUPERA " + q.Item, 4f);
                Debug.Log("[QUESTS] thief beaten");
                return;
            }
            if (player.Health.Normalized <= 0.2f)
            {
                if (ai != null) ai.enabled = false;
                thief.Move(Vector3.zero);
                thiefGone = Time.time + 6f;
                Fail(q, "beaten", "EL LADRON TE HA PODIDO Y HA HUIDO CON " + q.Item);
            }
        }

        /// <summary>A gold diamond over each townsperson who asks for help, a blue one over who waits for you.</summary>
        CitizenQuest marksFor;
        QuestStage marksStage;
        void UpdateMarks()
        {
            var cur = Current;
            if (cur != marksFor || (cur != null && cur.Stage != marksStage))
            {
                // the request changed: the marks change colour (gold: asks for help; blue: waits for you)
                foreach (var mk0 in marks.Values) if (mk0 != null) Destroy(mk0);
                marks.Clear();
                marksFor = cur;
                marksStage = cur != null ? cur.Stage : QuestStage.Offered;
            }
            var want = new HashSet<int>();
            foreach (var q in quests)
            {
                if (q.Stage == QuestStage.Offered && cur == null) want.Add(q.GiverId);
                if (q.Stage == QuestStage.Return) want.Add(q.GiverId);
                if (q.Stage == QuestStage.Active && q.Kind == QuestKind.Delivery) want.Add(q.TargetId);
            }
            foreach (var n in town.Spawner.Active)
            {
                if (n == null || n.Citizen == null) continue;
                int id = n.Citizen.Id;
                bool on = want.Contains(id);
                marks.TryGetValue(id, out var mk);
                if (on && mk == null)
                {
                    mk = new GameObject("QuestMark");
                    mk.transform.SetParent(n.transform, false);
                    mk.transform.localPosition = new Vector3(0f, 2.35f, 0f);
                    bool waiting = cur != null;
                    PS2Spawn.Box(mk.transform, "Gem", new Vector3(0.26f, 0.26f, 0.26f), Vector3.zero, waiting ? blue : gold, Quaternion.Euler(45f, 0f, 45f));
                    marks[id] = mk;
                }
                else if (!on && mk != null) { Destroy(mk); marks.Remove(id); }
                if (mk != null) mk.transform.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
            }
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        void OnDestroy() { ClearWorld(); }
    }
}

namespace Gladiator.Town
{
    /// <summary>-queststest: into the town; takes and finishes the day's three requests (lost thing, thief, parcel); photographs.</summary>
    public class QuestsAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-queststest") < 0) return;
            if (FindAnyObjectByType<QuestsAutoTest>() != null) return;
            var go = new GameObject("QuestsAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<QuestsAutoTest>();
        }

        static void Log(string s) => Debug.Log("[QUESTSTEST] " + s);
        static System.Collections.IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        System.Collections.IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_quests_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        static void Put(Fighter f, Vector3 at, Vector3 face)
        {
            var cc = f.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            face.y = 0f;
            f.transform.SetPositionAndRotation(at + Vector3.up * 0.05f, face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face) : f.transform.rotation);
            if (cc != null) cc.enabled = true;
            var t = TownBootstrap.Instance;
            if (t != null && t.Cam != null) t.Cam.SnapToTarget();
        }

        System.Collections.IEnumerator Start()
        {
            Gladiator.Progression.Experience.ResetForTest();
            yield return Wait(1.5f);
            Gladiator.UI.ScreenCard.LoadScene("Town");
            yield return Wait(12f);
            var town = TownBootstrap.Instance;
            if (town == null || town.Quests == null) { Log("FAIL no town or no quests"); Application.Quit(1); yield break; }
            var qs = town.Quests;
            var pl = town.Player;
            var gm = Core.GameManager.Instance;
            int money0 = gm.Profile.Denarii;
            Log($"requests: {CitizenQuests.Quests.Count} (expected 3): " + string.Join(" | ", System.Linq.Enumerable.Select(CitizenQuests.Quests, q => q.Kind + " '" + q.Title + "' " + q.Reward + "/" + q.Xp)));
            // stand by a townsperson with a request, if one of them is out in the street
            yield return Wait(1f);
            var sim = TownSimulation.Instance;
            // walk by the townspeople with a request until one of them is in the street with his body
            bool seen = false;
            for (int tries = 0; tries < 8 && !seen; tries++)
            {
                foreach (var q in CitizenQuests.Quests)
                {
                    CitizenNPC body = null;
                    foreach (var n in town.Spawner.Active) if (n != null && n.Citizen != null && n.Citizen.Id == q.GiverId) body = n;
                    if (body == null)
                    {
                        var c = sim.Citizens.Find(x => x.Id == q.GiverId);
                        var loc = sim.WhereIs(c, sim.Hour);
                        if (!loc.Indoors) { Put(pl, loc.Position + new Vector3(3f, 0f, 2f), -new Vector3(3f, 0f, 2f)); yield return Wait(2f); }
                        continue;
                    }
                    Vector3 off = body.transform.forward * 3.2f + body.transform.right * 0.8f;
                    Put(pl, body.transform.position + off, -off);
                    yield return Wait(1.5f);
                    Log($"by giver {body.Citizen.Name}: mark over the head={body.transform.Find("QuestMark") != null} (expected True)");
                    yield return Shot("01_vecino_con_marca");
                    seen = true;
                    break;
                }
                if (!seen) yield return Wait(3f);
            }
            if (!seen) Log("no giver was out in the street to photograph");
            int done = 0;
            foreach (var q in CitizenQuests.Quests)
            {
                bool ok = qs.Accept(q);
                yield return Wait(0.5f);
                var target = qs.Target();
                Log($"{q.Kind}: accepted={ok} stage={q.Stage} target={(target.HasValue ? target.Value.ToString("F0") : "-")} prompt='{qs.IdlePrompt}'");
                if (q.Kind == QuestKind.Lost)
                {
                    Vector3 back = town.Layout.Fountain - q.Spot; back.y = 0f; back = back.normalized * 3.5f;
                    Put(pl, q.Spot + back, -back);
                    yield return Wait(1.5f);
                    Log($"lost thing on the ground={qs.LostThing != null}");
                    yield return Shot("02_objeto_perdido");
                    qs.TestPickUp();
                }
                else if (q.Kind == QuestKind.Thief)
                {
                    yield return Wait(0.5f);
                    var th = qs.Thief;
                    Vector3 away = town.Layout.Fountain - q.Spot; away.y = 0f; away = away.normalized * 5f;
                    Put(pl, q.Spot + away, -away);
                    yield return Wait(3f);
                    Log($"thief={(th != null)} ai on={(th != null && th.GetComponent<EnemyAI>().enabled)} player hp {pl.Health.Normalized:0.00}");
                    yield return Shot("03_ladron");
                    if (th != null) th.Health.TakeDamage(th.Health.Current - 0.1f * th.Health.Max);
                    yield return Wait(1.5f);
                    Log($"thief down={th != null && th.KnockedOut} stage={q.Stage}");
                    qs.TestPickUp();
                    Log($"after taking it back: stage={q.Stage} (expected Return) target={qs.Target()}");
                }
                yield return Wait(0.5f);
                qs.TestFinish();
                yield return Wait(1f);
                Log($"{q.Kind}: stage={q.Stage} (expected Done)");
                if (q.Stage == QuestStage.Done) done++;
                yield return Wait(3f);
            }
            Log($"RESULT done {done}/3 (expected 3), coins {money0} -> {gm.Profile.Denarii}, level {Gladiator.Progression.Experience.Level} xp {Gladiator.Progression.Experience.Xp}, completed {CitizenQuests.Completed}");
            yield return Shot("04_cumplida");
            Log("DONE");
            Application.Quit(0);
        }
    }
}
