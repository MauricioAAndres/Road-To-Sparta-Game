using System.Collections;
using System.Collections.Generic;
using Gladiator.Arena;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gladiator.Town
{
    /// <summary>
    /// The hoplites' stay in Corinth (the town in <see cref="Corinth"/> mode). In the gymnasium (the town's ludus)
    /// wait Aristodemus with the letter and a few of the escort, and Lisandro, a Corinthian captain who has work for a
    /// Spartan:
    ///  1. LOS ESPIAS TEBANOS: a Theban spy hides in the city; find him and bring him down.
    ///  2. LOS EFEBOS: train the city's youths: three exercises at the gymnasium's stations.
    ///  3. LOS JUEGOS ISTMICOS: win a fight in the games (the arena gate).
    /// Aristodemus leaves when the escort has come: from dawn of the day after the arrival (sleep in a bed, or ask him
    /// to rest in the gymnasium until dawn). The town's words are Greek here (drachmas, gymnasium, archon...).
    /// </summary>
    public class CorinthStay : MonoBehaviour
    {
        public const float TalkRange = 2.4f;
        public const float DawnHour = 6f;
        static readonly string[] QuestTitles = { "LOS ESPIAS TEBANOS", "LOS EFEBOS", "LOS JUEGOS ISTMICOS" };
        static readonly int[] Rewards = { 80, 60, 120 };
        const int Trainings = 3;

        public static CorinthStay Instance { get; private set; }
        public Fighter Aristodemo { get; private set; }
        public Fighter Lisandro { get; private set; }
        public Fighter Spy { get; private set; }
        /// <summary>The escort has come: Aristodemus sets off when asked.</summary>
        public bool EscortHere => sim != null && (sim.Day > Corinth.ArrivalDay && sim.Hour >= DawnHour || sim.Day > Corinth.ArrivalDay + 1);
        public bool Leaving { get; private set; }

        TownBootstrap town;
        PlayerController pc;
        TownSimulation sim;
        Text status;
        float confirmUntil, talkCooldown, textScan;
        int confirmWith; // 1 leave, 2 rest until dawn
        int lastStations;
        readonly List<Text> texts = new List<Text>();
        readonly List<Fighter> escort = new List<Fighter>();

        public void Init(TownBootstrap t, PlayerController controller)
        {
            Instance = this;
            town = t;
            pc = controller;
            sim = TownSimulation.Instance;
            bool first = Corinth.ArrivalDay < 0;
            if (first) Corinth.ArrivalDay = sim != null ? sim.Day : 1;
            var gm = GameManager.Instance;
            lastStations = gm != null ? gm.DayCycle.StationsUsedCount : 0;

            // the gymnasium: Aristodemus with the letter, three of the escort, Lisandro the captain
            var lu = town.Ludus;
            Vector3 P(float x, float z) => lu.TransformPoint(new Vector3(x, 0.05f, z));
            Quaternion toSpawn(Vector3 at) { Vector3 d = P(0f, -7.5f) - at; d.y = 0f; return d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : lu.rotation; }
            Vector3 aPos = P(2.6f, -5.2f), lPos = P(-2.6f, -5.2f);
            Aristodemo = Hoplite(ArenaBootstrap.MessengerName, 4242, aPos, toSpawn(aPos));
            for (int i = 0; i < 3; i++)
            {
                Vector3 at = P(4.4f + i * 1.1f, -3.6f + (i & 1) * 0.6f);
                escort.Add(Hoplite(new[] { "Alfeo", "Maron", "Eurito" }[i], 300 + i * 17, at, toSpawn(at)));
            }
            var cl = CharacterFactory.FromLook(new GladiatorLook { Tunic = new Color(0.55f, 0.42f, 0.16f), Skin = new Color(0.78f, 0.6f, 0.45f), Helmet = true, Crest = new Color(0.1f, 0.25f, 0.6f) }, "Lisandro");
            Lisandro = CharacterFactory.Create("Lisandro", cl, lPos, toSpawn(lPos), town.Player.TeamId, Prologue.SpartanArmor());
            Lisandro.Equip(WeaponFactory.Create(WeaponLibrary.Spear));
            Lisandro.Health.Unkillable = true;

            // the line at the top: the city, the day, what is left to do
            var root = town.Hud.Dialogue != null ? (RectTransform)town.Hud.Dialogue.transform.parent : null;
            if (root != null)
            {
                // under the clock, on the right (the stats are on the left, the clock above)
                status = PS2UI.Text(root, "", 12, TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(-12, -40), new Vector2(560, 34), PS2UI.Gold);
                status.horizontalOverflow = HorizontalWrapMode.Overflow;
                status.verticalOverflow = VerticalWrapMode.Overflow;
            }
            // bought a weapon or a shield at the smithy: the hoplite carries it at once
            var prof = gm != null ? gm.Profile : null;
            if (prof != null)
            {
                string Gear() => prof.MainHand + "|" + prof.OffHand + "|" + prof.ShieldId;
                string had = Gear();
                System.Action onChanged = null;
                onChanged = () =>
                {
                    if (this == null || town == null || town.Player == null) { prof.Changed -= onChanged; return; }
                    string now = Gear();
                    if (now == had) return;
                    had = now;
                    town.Player.UnequipAll();
                    Corinth.Arm(town.Player, prof);
                    town.Player.SetSheathed(true, true);
                    Debug.Log("[CORINTH] new gear: " + now);
                };
                prof.Changed += onChanged;
            }
            if (Corinth.Quests[0] == 1) SpawnSpy();
            CheckGames(); // back from a fight in the games
            if (first) StartCoroutine(Welcome());
            Debug.Log($"[CORINTH] in the city: day {(sim != null ? sim.Day : 0)} hour {(sim != null ? sim.Hour : 0):0.0}, arrived on day {Corinth.ArrivalDay}, drachmas {gm?.Profile.Denarii}, quests {Corinth.Quests[0]}{Corinth.Quests[1]}{Corinth.Quests[2]}");
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        Fighter Hoplite(string name, int seed, Vector3 at, Quaternion rot)
        {
            var look = Prologue.SpartanLook(name, seed);
            var f = CharacterFactory.Create(name, look, at, rot, town.Player.TeamId, Prologue.SpartanArmor());
            f.Equip(WeaponFactory.Create(WeaponLibrary.Spear));
            var sh = ShieldLibrary.ById("clipeus");
            if (sh != null) Shield.Attach(f, sh, new Color(0.6f, 0.08f, 0.06f), Prologue.AspisSize);
            f.Health.Unkillable = true;
            f.SetSheathed(true, true);
            return f;
        }

        IEnumerator Welcome()
        {
            yield return new WaitForSeconds(1.2f);
            Say("CORINTO, LA CIUDAD DEL ISTMO.  TIENES " + Money + " DRACMAS", 3.2f);
            yield return new WaitForSeconds(3.3f);
            Say("LOS ARMEROS VENDEN ARMAS, ESCUDOS Y ARMADURAS", 3.2f);
            yield return new WaitForSeconds(3.3f);
            Say("ARISTODEMO: LA ESCOLTA LLEGARA AL AMANECER. HABLA CONMIGO AQUI, EN EL GIMNASIO, CUANDO QUIERAS PARTIR.", 5f);
            yield return new WaitForSeconds(5.2f);
            Say("LISANDRO: ¡ESPARTANO! LA CIUDAD NECESITA BRAZOS COMO LOS TUYOS. VEN A HABLAR CONMIGO.", 4.5f);
        }

        int Money => GameManager.Instance != null ? GameManager.Instance.Profile.Denarii : 0;

        void Say(string s, float seconds = 4f)
        {
            town.Hud.ShowMessage(s, seconds);
            Debug.Log("[CORINTH] " + s);
        }

        void Update()
        {
            if (town == null || town.Player == null || Leaving) return;
            var pl = town.Player;
            talkCooldown -= Time.deltaTime;
            Track();
            CheckSpy();
            CheckTrainings();
            Face(Aristodemo); Face(Lisandro);

            // talking: E near Aristodemus or Lisandro
            Fighter near = Near(Aristodemo) ? Aristodemo : Near(Lisandro) ? Lisandro : null;
            if (near != null && !pl.InActivity && !GameInput.Paused && talkCooldown <= 0f && GameInput.InteractPressed)
            {
                talkCooldown = 0.4f;
                if (near == Aristodemo) TalkAristodemo(); else TalkLisandro();
            }
            if (Time.time > confirmUntil) confirmWith = 0;
        }

        void LateUpdate()
        {
            if (town == null || town.Player == null) return;
            // the prompt last (the town's own prompts are set in Update)
            string key = GameInput.UsingGamepad ? "(A) " : "[E] ";
            if (confirmWith == 1 && Near(Aristodemo)) town.Hud.SetPrompt(key + "PARTIR HACIA ESPARTA");
            else if (confirmWith == 2 && Near(Aristodemo)) town.Hud.SetPrompt(key + "DESCANSAR EN EL GIMNASIO HASTA EL AMANECER");
            else if (Near(Aristodemo)) town.Hud.SetPrompt(key + "HABLAR CON ARISTODEMO");
            else if (Near(Lisandro)) town.Hud.SetPrompt(key + "HABLAR CON LISANDRO");
            Greek();
        }

        bool Near(Fighter f) => f != null && town.Player != null && Flat(f.transform.position - town.Player.transform.position) < TalkRange;
        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        void Face(Fighter f)
        {
            if (f == null || town.Player == null) return;
            Vector3 d = town.Player.transform.position - f.transform.position; d.y = 0f;
            if (d.magnitude < 6f && d.sqrMagnitude > 0.01f) f.SetFacing(d);
        }

        // ------------------------------------------------------------------ Aristodemus: rest, then the road
        public void TalkAristodemo()
        {
            if (confirmWith == 1) { StartCoroutine(Depart()); return; }
            if (confirmWith == 2) { StartCoroutine(RestUntilDawn()); return; }
            if (EscortHere)
            {
                Say("ARISTODEMO: LA ESCOLTA DE ESPARTA HA LLEGADO. EL ISTMO ESTA ABIERTO. ¿PARTIMOS?", 4f);
                confirmWith = 1; confirmUntil = Time.time + 6f;
            }
            else
            {
                Say("ARISTODEMO: LA ESCOLTA LLEGA AL AMANECER. DUERME EN UNA CAMA O DESCANSA AQUI CONMIGO.", 4f);
                confirmWith = 2; confirmUntil = Time.time + 6f;
            }
        }

        /// <summary>Asleep in the gymnasium until the next dawn (the escort comes then).</summary>
        public IEnumerator RestUntilDawn()
        {
            confirmWith = 0;
            if (sim == null) yield break;
            float hours = (24f - sim.Hour) + DawnHour;
            if (sim.Day > Corinth.ArrivalDay) hours = sim.Hour < DawnHour ? DawnHour - sim.Hour : hours;
            town.Hud.SetSleep(true, "DESCANSAS EN EL GIMNASIO...");
            yield return new WaitForSeconds(2.2f);
            sim.AdvanceHours(hours);
            town.Player.Health.Heal(town.Player.Health.Max);
            town.Hud.SetSleep(false);
            Debug.Log($"[CORINTH] rested {hours:0.0} h: day {sim.Day} {sim.Hour:0.0}");
            Say("ARISTODEMO: AMANECE. LA ESCOLTA YA ESTA AQUI. CUANDO QUIERAS, PARTIMOS.", 4.5f);
        }

        IEnumerator Depart()
        {
            confirmWith = 0;
            Leaving = true;
            town.Hud.SetPrompt("");
            Say("ARISTODEMO: ¡EN MARCHA, HOPLITAS! ESPARTA NOS ESPERA AL SUR.", 3f);
            yield return new WaitForSeconds(3f);
            town.Hud.ShowResult("HACIA ESPARTA", "DEJAIS CORINTO CON LA ESCOLTA", 3f);
            yield return new WaitForSeconds(1.5f);
            Corinth.Leave();
        }

        // ------------------------------------------------------------------ Lisandro's errands
        public void TalkLisandro()
        {
            var gm = GameManager.Instance;
            for (int q = 0; q < Corinth.Quests.Length; q++)
            {
                if (Corinth.Quests[q] == 1) { Say("LISANDRO: " + Progress(q), 4.5f); return; }
                if (Corinth.Quests[q] == 0) { Give(q); return; }
            }
            Say("LISANDRO: CORINTO TE DEBE MUCHO, ESPARTANO. QUE LOS DIOSES GUIEN TU CAMINO.", 4f);
        }

        /// <summary>Errand <paramref name="q"/> starts (public for tests).</summary>
        public void Give(int q)
        {
            var gm = GameManager.Instance;
            Corinth.Quests[q] = 1;
            switch (q)
            {
                case 0:
                    SpawnSpy();
                    Say("LISANDRO: UN ESPIA TEBANO SE ESCONDE EN LA CIUDAD Y CUENTA A LOS PERSAS LO QUE VE. ENCUENTRALO.  +" + Rewards[q] + " DRACMAS", 5.5f);
                    break;
                case 1:
                    Corinth.QuestBase[1] = 0;
                    Say("LISANDRO: LOS EFEBOS DE CORINTO QUIEREN APRENDER DE UN ESPARTANO. ENTRENA " + Trainings + " VECES EN EL GIMNASIO.  +" + Rewards[q] + " DRACMAS", 5.5f);
                    break;
                case 2:
                    Corinth.QuestBase[2] = gm != null ? gm.Profile.Wins : 0;
                    Say("LISANDRO: HOY HAY JUEGOS ISTMICOS. GANA UN COMBATE Y CORINTO HABLARA DE ESPARTA.  +" + Rewards[q] + " DRACMAS", 5.5f);
                    break;
            }
            Debug.Log("[CORINTH] errand given: " + QuestTitles[q]);
        }

        string Progress(int q)
        {
            switch (q)
            {
                case 0: return Spy != null ? "EL ESPIA SIGUE SUELTO. MIRA ARRIBA: TE DIGO HACIA DONDE." : "EL ESPIA SE ESCONDE EN LA CIUDAD.";
                case 1: return "LOS EFEBOS ESPERAN: " + Corinth.QuestBase[1] + " DE " + Trainings + " ENTRENAMIENTOS.";
                default: return "LOS JUEGOS ESPERAN: LA PUERTA DE LA ARENA, ENTRE LAS 8 Y LAS 20.";
            }
        }

        void Done(int q)
        {
            if (Corinth.Quests[q] == 2) return;
            Corinth.Quests[q] = 2;
            var gm = GameManager.Instance;
            if (gm != null) gm.Profile.AddDenarii(Rewards[q]);
            town.Hud.ShowResult("¡" + QuestTitles[q] + "!", "ENCARGO CUMPLIDO:  +" + Rewards[q] + " DRACMAS", 3.5f);
            Gladiator.Progression.Experience.Gain(80, "encargo en Corinto");
            Debug.Log($"[CORINTH] errand done: {QuestTitles[q]} +{Rewards[q]} (now {Money})");
        }

        // ---- 1. the spy
        void SpawnSpy()
        {
            if (Spy != null) return;
            // a house far from the gymnasium: he waits by its door
            var lots = new List<TownLot>();
            foreach (var lot in town.Layout.Lots)
                if (!lot.Hidden && (lot.Kind == BuildingKind.Domus || lot.Kind == BuildingKind.Insula) && Flat(lot.Door - town.Ludus.position) > 45f) lots.Add(lot);
            if (lots.Count == 0) foreach (var lot in town.Layout.Lots) if (!lot.Hidden) lots.Add(lot);
            if (lots.Count == 0) return;
            var pick = lots[new System.Random(Corinth.Seed + (sim != null ? sim.Day : 0)).Next(lots.Count)];
            Vector3 at = pick.Door + pick.Front * 1.6f + Vector3.up * 0.05f;
            var look = CharacterFactory.FromLook(new GladiatorLook { Tunic = new Color(0.12f, 0.16f, 0.38f), Skin = new Color(0.72f, 0.55f, 0.42f), Helmet = true, Crest = new Color(0.08f, 0.08f, 0.1f) }, "Tebano");
            Spy = CharacterFactory.Create("Tebano", look, at, Quaternion.LookRotation(pick.Front), 7, null);
            Spy.Equip(WeaponFactory.Create(WeaponLibrary.Spatha));
            Shield.Attach(Spy, ShieldLibrary.ById("parma") ?? ShieldLibrary.Scutum, new Color(0.15f, 0.2f, 0.45f));
            var ai = Spy.gameObject.AddComponent<EnemyAI>();
            ai.OnlyTarget = town.Player;
            ai.Aggression = 1f; ai.BlockChance = 0.45f;
            ai.enabled = false; // he hides until the Spartan finds him
            Debug.Log($"[CORINTH] the Theban spy hides at {at} (lot {pick.Id})");
        }

        bool spySeen;
        void CheckSpy()
        {
            if (Corinth.Quests[0] != 1 || Spy == null) return;
            var ai = Spy.GetComponent<EnemyAI>();
            if (!spySeen && Flat(Spy.transform.position - town.Player.transform.position) < 7f)
            {
                spySeen = true;
                if (ai != null) ai.enabled = true;
                Say("TEBANO: ¡UN ESPARTANO! ¡NO SALDRAS VIVO DE AQUI!", 3f);
            }
            if (!Spy.IsAlive || Spy.KnockedOut)
            {
                Done(0);
                Say("LISANDRO TENDRA SU ESPIA.  EL TEBANO HA CAIDO", 3.5f);
                Spy = null;
            }
        }

        /// <summary>Tests: the spy, wherever he is.</summary>
        public Fighter SpyNow => Spy;

        // ---- 2. the youths
        void CheckTrainings()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            int now = gm.DayCycle.StationsUsedCount;
            if (now > lastStations && Corinth.Quests[1] == 1)
            {
                Corinth.QuestBase[1] += now - lastStations;
                if (Corinth.QuestBase[1] >= Trainings) Done(1);
                else Say("LOS EFEBOS APRENDEN: " + Corinth.QuestBase[1] + " DE " + Trainings, 3f);
            }
            lastStations = now;
        }

        /// <summary>Tests: one exercise more for the youths.</summary>
        public void CountTraining() { if (Corinth.Quests[1] == 1) { Corinth.QuestBase[1]++; if (Corinth.QuestBase[1] >= Trainings) Done(1); } }

        // ---- 3. the games
        void CheckGames()
        {
            var gm = GameManager.Instance;
            if (Corinth.Quests[2] == 1 && gm != null && gm.Profile.Wins > Corinth.QuestBase[2]) Done(2);
        }

        // ------------------------------------------------------------------ the line at the top, the Greek words
        void Track()
        {
            if (status == null || sim == null) return;
            string what;
            if (EscortHere) what = "LA ESCOLTA HA LLEGADO: ARISTODEMO TE ESPERA EN EL GIMNASIO";
            else what = "LA ESCOLTA LLEGA AL AMANECER";
            string q = "";
            if (Corinth.Quests[0] == 1 && Spy != null)
            {
                Vector3 d = Spy.transform.position - town.Player.transform.position; d.y = 0f;
                q = "   ESPIA: " + Mathf.RoundToInt(d.magnitude) + " M AL " + Compass(d);
            }
            else if (Corinth.Quests[1] == 1) q = "   EFEBOS " + Corinth.QuestBase[1] + "/" + Trainings;
            else if (Corinth.Quests[2] == 1) q = "   JUEGOS ISTMICOS: GANA UN COMBATE";
            status.text = "CORINTO  -  DIA " + (sim.Day - Corinth.ArrivalDay + 1) + " EN LA CIUDAD" + q + "\n" + what;
        }

        /// <summary>Which way <paramref name="d"/> points on the screen (the camera looks at the arena: "up").</summary>
        string Compass(Vector3 d)
        {
            var cam = town.Cam != null ? town.Cam.transform : null;
            Vector3 f = cam != null ? cam.forward : Vector3.forward; f.y = 0f; f.Normalize();
            Vector3 r = Vector3.Cross(Vector3.up, f);
            float a = Mathf.Atan2(Vector3.Dot(d, r), Vector3.Dot(d, f)) * Mathf.Rad2Deg;
            string[] dirs = { "NORTE", "NORESTE", "ESTE", "SURESTE", "SUR", "SUROESTE", "OESTE", "NOROESTE" };
            int i = Mathf.RoundToInt(((a + 360f) % 360f) / 45f) % 8;
            return dirs[i];
        }

        /// <summary>Every text on the screen with Corinth's words (the town's own lines speak of denarii and the ludus).</summary>
        void Greek()
        {
            textScan -= Time.unscaledDeltaTime;
            if (textScan <= 0f)
            {
                textScan = 0.5f;
                texts.Clear();
                texts.AddRange(FindObjectsByType<Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
            }
            foreach (var t in texts)
            {
                if (t == null) continue;
                string s = t.text;
                if (string.IsNullOrEmpty(s)) continue;
                string g = Corinth.Localize(s);
                if (!ReferenceEquals(g, s) && g != s) t.text = g;
            }
        }
    }
}
