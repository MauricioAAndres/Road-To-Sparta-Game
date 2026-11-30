using System.Collections;
using System.Collections.Generic;
using Gladiator.Arena;
using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gladiator.Town
{
    /// <summary>
    /// The hoplites' stay in a city of the road other than Corinth: the town scene dressed as that city (its own plan,
    /// names and words), with its townspeople, shops, taverns, temple, errands and requests.
    ///   MEGARA - after the siege is beaten back. Niso, the captain of the walls, waits in the gymnasium with
    ///            Aristodemus and the letter: talk to him to go back to the road.
    ///   SPARTA - after the letter reached the ephors. The ephor waits in the gymnasium with Aristodemus: you are the
    ///            city's guest for as long as you like; talk to him to go home (the gladiator's town).
    /// </summary>
    public class CityStay : MonoBehaviour
    {
        public const float TalkRange = 2.4f;
        public static CityStay Instance { get; private set; }
        public Fighter Host { get; private set; }
        public Fighter Aristodemo { get; private set; }
        public bool Leaving { get; private set; }

        TownBootstrap town;
        TownSimulation sim;
        float talkCooldown, textScan, confirmUntil;
        readonly List<Text> texts = new List<Text>();
        GreekCity city;

        public void Init(TownBootstrap t, PlayerController controller)
        {
            Instance = this;
            town = t;
            sim = TownSimulation.Instance;
            city = Corinth.City;
            bool first = Corinth.ArrivalDay < 0;
            if (first) Corinth.ArrivalDay = sim != null ? sim.Day : 1;

            var lu = town.Ludus;
            Vector3 P(float x, float z) => lu.TransformPoint(new Vector3(x, 0.05f, z));
            Quaternion toSpawn(Vector3 at) { Vector3 d = P(0f, -7.5f) - at; d.y = 0f; return d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : lu.rotation; }
            Vector3 aPos = P(2.6f, -5.2f), hPos = P(-2.6f, -5.2f);
            Aristodemo = Hoplite(ArenaBootstrap.MessengerName, 4242, aPos, toSpawn(aPos));
            if (city == GreekCity.Megara)
            {
                var nl = CharacterFactory.FromLook(new GladiatorLook { Tunic = new Color(0.2f, 0.32f, 0.55f), Skin = new Color(0.76f, 0.58f, 0.43f), Helmet = true, Crest = new Color(0.9f, 0.85f, 0.7f) }, "Niso");
                Host = CharacterFactory.Create("Niso", nl, hPos, toSpawn(hPos), town.Player.TeamId, Prologue.SpartanArmor());
                Host.Equip(WeaponFactory.Create(WeaponLibrary.Spear));
            }
            else
            {
                // the ephor: an old man in a dark cloak, a staff in his hand
                var look = CharacterAppearance.Random(new System.Random(7731), false);
                look.Name = "Eforo";
                look.Femininity = 0f; look.Outfit = 2; look.Shirt = 1; look.ClothColor = 0; look.Helmet = false; look.Armor = 0;
                look.Muscle = 0.25f; look.Fat = 0.3f;
                Host = CharacterFactory.Create("Eforo", look, hPos, toSpawn(hPos), town.Player.TeamId);
                Host.Equip(WeaponFactory.Create(WeaponLibrary.Rudis));
            }
            Host.Health.Unkillable = true;
            Host.SetSheathed(true, true);

            // bought a weapon or a shield at the smithy: the hoplite carries it at once
            var gm = GameManager.Instance;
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
                };
                prof.Changed += onChanged;
            }
            if (first) StartCoroutine(Welcome());
            Debug.Log($"[CITY] in {Corinth.Info.Name}: day {(sim != null ? sim.Day : 0)} hour {(sim != null ? sim.Hour : 0):0.0}, drachmas {gm?.Profile.Denarii}, host {Host.DisplayName}");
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

        int Money => GameManager.Instance != null ? GameManager.Instance.Profile.Denarii : 0;

        void Say(string s, float seconds = 4f)
        {
            town.Hud.ShowMessage(s, seconds);
            Debug.Log("[CITY] " + s);
        }

        IEnumerator Welcome()
        {
            yield return new WaitForSeconds(1.2f);
            if (city == GreekCity.Megara)
            {
                Say("NISO: ¡BIENVENIDOS, ESPARTANOS! MEGARA OS DEBE LA VIDA. LA CIUDAD ES VUESTRA.", 4.5f);
                yield return new WaitForSeconds(4.7f);
                Say("NISO: COMPRAD, DESCANSAD, AYUDAD A LA GENTE. CUANDO QUERAIS SEGUIR, HABLAD CONMIGO EN EL GIMNASIO.", 5f);
                yield return new WaitForSeconds(5.2f);
                Say("ARISTODEMO: NO NOS ENTRETENGAMOS DEMASIADO. LA CARTA NO ESPERA.", 4f);
            }
            else
            {
                Say("EFORO: LA CARTA DE LEONIDAS ESTA EN NUESTRAS MANOS. ESPARTA OS DA LAS GRACIAS.", 4.5f);
                yield return new WaitForSeconds(4.7f);
                Say("EFORO: SED NUESTROS HUESPEDES. LA CIUDAD ENTERA ES VUESTRA HASTA QUE QUERAIS VOLVER.", 5f);
                yield return new WaitForSeconds(5.2f);
                Say("ARISTODEMO: LO HEMOS CONSEGUIDO, HERMANO. DESCANSA: TE LO HAS GANADO.", 4f);
            }
            yield return new WaitForSeconds(4.2f);
            Say(Corinth.Info.Name + ":  TIENES " + Money + " DRACMAS.  LOS VECINOS CON MARCA DORADA NECESITAN AYUDA", 4.5f);
        }

        void Update()
        {
            if (town == null || town.Player == null || Leaving) return;
            var pl = town.Player;
            talkCooldown -= Time.deltaTime;
            Face(Host); Face(Aristodemo);
            Fighter near = Near(Host) ? Host : Near(Aristodemo) ? Aristodemo : null;
            if (near != null && !pl.InActivity && !GameInput.Paused && talkCooldown <= 0f && GameInput.InteractPressed)
            {
                talkCooldown = 0.4f;
                if (near == Host) TalkHost();
                else Say(city == GreekCity.Megara ? "ARISTODEMO: CUANDO NISO NOS DE PASO, SEGUIMOS HACIA EL ISTMO." : "ARISTODEMO: ¿QUIEN LO HUBIERA DICHO EN EL PASO? AQUI ESTAMOS, VIVOS.", 4f);
            }
        }

        /// <summary>The host: go on (Megara: the road; Sparta: home) or stay. Twice E to be sure (public for tests).</summary>
        public void TalkHost()
        {
            if (Time.time < confirmUntil) { Leave(); return; }
            confirmUntil = Time.time + 6f;
            Say(city == GreekCity.Megara ? "NISO: ¿YA OS VAIS? EL CAMINO AL ISTMO ESTA LIBRE. (E OTRA VEZ: PARTIR)"
                                         : "EFORO: ¿VUELVES A TU CIUDAD, HOPLITA? ESPARTA TE RECORDARA. (E OTRA VEZ: VOLVER)", 5f);
        }

        public void Leave()
        {
            if (Leaving) return;
            Leaving = true;
            Say(city == GreekCity.Megara ? "NISO: ¡QUE LOS DIOSES OS GUARDEN EN EL CAMINO!" : "EFORO: VE CON LOS DIOSES.", 2.5f);
            StartCoroutine(LeaveSoon());
        }

        IEnumerator LeaveSoon()
        {
            yield return new WaitForSeconds(1.5f);
            Corinth.Leave();
        }

        void LateUpdate()
        {
            if (town == null || town.Player == null) return;
            string key = GameInput.UsingGamepad ? "(A) " : "[E] ";
            string host = city == GreekCity.Megara ? "NISO" : "EL EFORO";
            if (Near(Host)) town.Hud.SetPrompt(key + (Time.time < confirmUntil ? (city == GreekCity.Megara ? "PARTIR HACIA EL ISTMO" : "VOLVER A CASA") : "HABLAR CON " + host));
            else if (Near(Aristodemo)) town.Hud.SetPrompt(key + "HABLAR CON ARISTODEMO");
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

        /// <summary>The town's words in Greek (drachmas, gymnasium, archon...).</summary>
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

namespace Gladiator.Town
{
    /// <summary>-citytest: Megara (its people, its host, back to the road), then Sparta (the ephor, home); photographs.</summary>
    public class CityAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-citytest") < 0) return;
            if (FindAnyObjectByType<CityAutoTest>() != null) return;
            var go = new GameObject("CityAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<CityAutoTest>();
        }

        static void Log(string s) => Debug.Log("[CITYTEST] " + s);
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_city_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        IEnumerator Visit(GreekCity c, string tag)
        {
            Corinth.Enter(c);
            yield return Wait(14f);
            var town = TownBootstrap.Instance;
            var stay = CityStay.Instance;
            var sim = TownSimulation.Instance;
            Log($"{tag}: scene town={(town != null)} corinth active={Corinth.Active} city={Corinth.City} seed={(town != null ? town.Layout.Seed : 0)} (expected {Corinth.Cities[(int)c].Seed}) stay={(stay != null)} host={(stay != null && stay.Host != null ? stay.Host.DisplayName : "-")} corinthStay={(CorinthStay.Instance != null)} (expected False)");
            if (sim != null) Log($"{tag}: citizens {sim.Citizens.Count}, e.g. {sim.Citizens[0].Name} / {sim.Citizens[1].Name} / {sim.Citizens[2].Name}; requests {CitizenQuests.Quests.Count}");
            if (town != null && town.Governor != null) Log($"{tag}: archon {town.Governor.Name}");
            if (stay != null && stay.Host != null && town != null)
            {
                var pl = town.Player;
                var cc = pl.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
                Vector3 off = stay.Host.transform.forward * 3f;
                pl.transform.SetPositionAndRotation(stay.Host.transform.position + off, Quaternion.LookRotation(-off));
                if (cc != null) cc.enabled = true;
                town.Cam.SnapToTarget();
            }
            yield return Wait(2f);
            yield return Shot(tag + "_anfitrion");
            stay?.TalkHost();
            yield return Wait(1f);
            stay?.TalkHost();
            yield return Wait(14f);
        }

        IEnumerator Start()
        {
            yield return Wait(1.5f);
            Journey.SiegeWon = true; // Megara is entered after the siege
            Journey.Checkpoint = Journey.SiegeStop;
            yield return Visit(GreekCity.Megara, "megara");
            Log($"after Megara: journey={Journey.Active} (expected True) checkpoint={Journey.Checkpoint} (expected {Journey.SiegeStop}) siege won={Journey.SiegeWon} corinth active={Corinth.Active} (expected False) scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
            yield return Shot("megara_camino");
            yield return Visit(GreekCity.Sparta, "esparta");
            Log($"after Sparta: corinth active={Corinth.Active} (expected False) journey={Journey.Active} (expected False) scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} (expected Town) city stay={(CityStay.Instance != null)} (expected False)");
            Log("DONE");
            Application.Quit(0);
        }
    }
}
