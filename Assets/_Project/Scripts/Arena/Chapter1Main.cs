using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The chapter's own road: Pantites the messenger and his three hoplites are to cross into Thebes, and the Spartan
    /// with them. They stop him on the road once he leaves Leonidas' camp and go ahead to camp before the gates of
    /// Boeotia. There: Thebes has gone over to the Persians and its guards watch the gate, so they need mercenaries'
    /// clothes and another way over the frontier wall (a fisherman's boat round it by sea, a villager's cart through the
    /// gate, or the river's grate burnt with the Persians' naphtha), and Pantites gives the Spartan a rope. Once over the
    /// wall, at night and crouching, the rope takes them up the wall of Thebes: the end of the chapter.
    /// </summary>
    public class Chapter1Main : MonoBehaviour
    {
        public static Chapter1Main Instance { get; private set; }
        Fighter player; GameHUD hud;
        readonly List<Fighter> party = new List<Fighter>(); // the four on the road (the intercept)
        public bool InScene { get; private set; }
        public int Intercepts { get; private set; }
        static Chapter1Quests Q => Chapter1Quests.Instance;
        static Gladiator.Net.NetSession Net { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame ? n : null; } }

        public static Chapter1Main Attach(GameObject host, Fighter p, GameHUD h)
        {
            var c = host.AddComponent<Chapter1Main>();
            c.player = p; c.hud = h;
            Instance = c;
            return c;
        }

        void OnDestroy() { if (Instance == this) Instance = null; foreach (var f in party) if (f != null) Destroy(f.gameObject); }

        /// <summary>The messenger's men among the people of the map (at their camp once they have met the Spartan).</summary>
        public static IEnumerable<Fighter> Escort()
        {
            var T = Chapter1Things.Instance; if (T == null) yield break;
            for (int i = 0; i < T.Folk.Count && i < Chapter1Places.Folk.Count; i++)
            {
                var k = Chapter1Places.Folk[i].Kind;
                if ((k == "messenger" || k == "escort") && T.Folk[i] != null) yield return T.Folk[i];
            }
        }
        /// <summary>Pantites and his men have their clothes: the ways over the wall can be taken.</summary>
        public static bool Ready => Q != null && Q.Has("clothes_given");
        bool mineAsked;

        float checkT;
        void Update()
        {
            if (player == null || Q == null || Chapter1Crossings.Busy) return;
            if ((checkT -= Time.deltaTime) > 0f) return;
            checkT = 0.4f;
            // out of Leonidas' camp: they catch him up on the road
            if (!Q.Has("q_main") && !InScene && player.IsAlive && Chapter1Foes.Inside == null)
            {
                Vector3 camp = Chapter1Places.Spot("camp"); Vector3 d = player.transform.position - camp; d.y = 0f;
                if (d.magnitude > 80f && d.magnitude < 400f) StartCoroutine(Intercept());
            }
            if (Q.Has("main_met") && !Q.Has("main_ready") && Ready && Q.Has("way_found")) Q.Set("main_ready");
            // the far end of the mine: the way out on the other side of the wall
            if (Chapter1Foes.Inside == "mine" && !InScene && player.IsAlive && Chapter1Places.Marks.TryGetValue("mine_end", out var end))
            {
                Vector3 d = player.transform.position - end; d.y = 0f;
                if (d.magnitude < 2.6f && !mineAsked && !(ChoiceMenu.Instance != null && ChoiceMenu.Instance.IsOpen)) { mineAsked = true; MineEnd(); }
                else if (d.magnitude > 6f) mineAsked = false;
            }
        }

        public const string NoReturn = "SI CRUZAS, TERMINA EL CAPITULO I: NO PODRAS VOLVER A ESTE LADO DE LA MURALLA.";
        public const string NeedClothes = "PRIMERO LLEVALE LA ROPA A PANTITES Y SUS HOPLITAS, EN SU CAMPAMENTO ANTE LAS PUERTAS: SIN ELLA NO PUEDEN SEGUIRTE A TEBAS.";

        /// <summary>The far end of the mine's galleries: a crack up to the night, past the wall.</summary>
        void MineEnd()
        {
            if (!Q.Has("way_mine")) Q.Set("way_mine");
            if (!Ready) { hud?.Dialogue?.Say("LA SALIDA DE LA MINA", "UNA GRIETA SUBE HASTA LA NOCHE, YA AL OTRO LADO DE LA MURALLA. " + NeedClothes, 6f); return; }
            Offer("mine", "LA SALIDA DE LA MINA", "UNA GRIETA SUBE HASTA EL AIRE LIBRE: ESTAS AL OTRO LADO DE LA MURALLA DE BEOCIA. SI SALES, TERMINA EL CAPITULO I Y NO PODRAS REGRESAR.", "CONTINUAR: SALIR AL OTRO LADO", "SEGUIR EXPLORANDO");
        }

        /// <summary>A way over the wall offered (a boat, a cart, the burnt grate, the mine): to take it now, which ends the
        /// chapter with no way back, or to stay. Without the clothes given to Pantites, only that.</summary>
        public void Offer(string way, string who, string said, string go = "CRUZAR AHORA", string stay = "TODAVIA NO: SEGUIR EXPLORANDO")
        {
            if (!Ready) { if (hud != null && hud.Dialogue != null) hud.Dialogue.Say(who, NeedClothes, 5f); else hud?.ShowMessage(NeedClothes, 5f); return; }
            var opts = new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = go, OnChoose = () =>
                {
                    ChoiceMenu.Instance?.Close();
                    var night = Chapter1LastNight.Instance;
                    if (night != null && night.Due) night.Begin(way); // (the King's hunters first: then over the wall)
                    else StartCoroutine(Cross(way));
                } },
                new ChoiceMenu.Option { Label = stay, OnChoose = () => { ChoiceMenu.Instance?.Close(); hud?.ShowMessage("CUANDO ESTES LISTO, VUELVE AQUI", 2.5f); } },
            };
            ChoiceMenu.Ensure().Open(who, opts, null, said.Contains("NO PODRAS") ? said : said + "  " + NoReturn);
            Offers++;
            Debug.Log($"[CH1] the way over by the {way} offered");
        }
        public int Offers { get; private set; }

        Fighter Man(string name, int seed, Vector3 at, bool messenger)
        {
            var look = Prologue.SpartanLook(name, 8800 + seed * 41);
            if (messenger) { look.Helmet = false; look.ClothOverride = new Color(0.55f, 0.12f, 0.1f); }
            var f = CharacterFactory.Create(name, look, at, Quaternion.identity, player.TeamId, messenger ? Gladiator.Character.ArmorSet.Empty : Prologue.SpartanArmor());
            f.Equip(WeaponFactory.Create(WeaponLibrary.Dory));
            var sh = ShieldLibrary.AspisSparta;
            if (sh != null && !messenger) Shield.Attach(f, sh, Shield.SpartanRed, Prologue.AspisSize);
            f.Health.Unkillable = true; f.Harmless = true; f.Spectator = true;
            return f;
        }

        /// <summary>On the road out of the camp: four men come up behind him at a run, Pantites speaks, and they go on ahead.</summary>
        IEnumerator Intercept()
        {
            InScene = true;
            Intercepts++;
            Vector3 p = player.transform.position, back = Chapter1Places.Spot("camp") - p; back.y = 0f; back.Normalize();
            for (int k = 0; k < Chapter1Places.Messengers.Length; k++)
            {
                Vector3 at = p + back * (16f + k * 1.6f) + Vector3.Cross(Vector3.up, back) * ((k % 2 == 0 ? -1f : 1f) * 1.2f);
                at.y = Chapter1Land.HeightAt(at.x, at.z) + 0.2f;
                party.Add(Man(Chapter1Places.Messengers[k], k, at, k == 0));
            }
            // they run up to him
            for (float t = 0f; t < 6f; t += Time.deltaTime)
            {
                bool all = true;
                for (int k = 0; k < party.Count; k++)
                {
                    var f = party[k]; Vector3 to = player.transform.position - f.transform.position; to.y = 0f;
                    if (to.magnitude > 2.6f + k * 0.9f) { all = false; f.WalkMode = false; f.Move(to.normalized); f.SetFacing(to); } else { f.Move(Vector3.zero); f.SetFacing(to); }
                }
                if (all) break;
                yield return null;
            }
            foreach (var f in party) f.Move(Vector3.zero);
            Q.Set("q_main");
            string who = Chapter1Places.Messengers[0].ToUpperInvariant();
            yield return Say(who, "¡ESPARTANO, ESPERA! SOY PANTITES. LEONIDAS ME ENVIA A TEBAS CON UN MENSAJE, Y ESTOS TRES HOPLITAS ME GUARDAN LA ESPALDA. TU VIENES CON NOSOTROS.");
            yield return Say(who, "NOSOTROS NOS ADELANTAMOS: MONTAREMOS UN CAMPAMENTO ANTE LAS PUERTAS DE BEOCIA, ENTRE LA MURALLA Y LA ALDEA. TE ESPERAREMOS ALLI DENTRO DE UNAS HORAS. LO HE MARCADO EN TU MAPA.");
            hud?.ShowMessage("EN EL MAPA (M): UNA X ROJA MARCA EL CAMPAMENTO DE PANTITES", 4f);
            Chapter1Map.Instance?.Rebuild();
            // and away they go, down the road
            Vector3 gates = Chapter1Places.Spot("gates");
            for (float t = 0f; t < 25f; t += Time.deltaTime)
            {
                bool seen = false;
                foreach (var f in party)
                {
                    if (f == null) continue;
                    Vector3 to = gates - f.transform.position; to.y = 0f;
                    f.Move(to.normalized); f.SetFacing(to);
                    if ((f.transform.position - player.transform.position).magnitude < 70f) seen = true;
                }
                if (!seen) break;
                yield return null;
            }
            foreach (var f in party) if (f != null) Destroy(f.gameObject);
            party.Clear();
            InScene = false;
            Debug.Log("[CH1] the messenger met the Spartan on the road; he waits at his camp before the gates");
        }

        IEnumerator Say(string who, string line)
        {
            float secs = Mathf.Clamp(line.Length * 0.055f, 3.5f, 7f);
            if (hud != null && hud.Dialogue != null) hud.Dialogue.Say(who, line, secs); else hud?.ShowMessage(who + ": " + line, secs);
            yield return new WaitForSeconds(secs);
        }

        // ------------------------------------------------------------------ over the wall
        /// <summary>The ways over the frontier wall found so far: id, what the Spartan says to choose it, where they come out.</summary>
        public static List<(string id, string label, Vector3 at)> Ways()
        {
            var l = new List<(string, string, Vector3)>();
            if (Q == null) return l;
            if (Q.Has("way_boat")) l.Add(("boat", "EN LA BARCA DE TEON, POR EL MAR", BoatLanding()));
            if (Q.Has("way_cart")) l.Add(("cart", "ESCONDIDOS EN EL CARRO DE CLEON, POR LAS PUERTAS", Ground(Chapter1Places.Spot("gates") + new Vector3(0f, 0f, -16f))));
            if (Q.Has("way_grate") && Chapter1Places.Marks.TryGetValue("grate_south", out var gs)) l.Add(("grate", "POR EL RIO, BAJO LA REJA QUEMADA", gs));
            if (Q.Has("way_mine")) l.Add(("mine", "POR LAS GALERIAS DE LA MINA ABANDONADA", Chapter1Places.Spot("mine")));
            return l;
        }

        static Vector3 Ground(Vector3 p) { p.y = Chapter1Land.HeightAt(p.x, p.z) + 0.2f; return p; }

        /// <summary>A beach south of the wall's sea end, where the boat puts them ashore.</summary>
        static Vector3 BoatLanding()
        {
            float py = 642f;
            for (float px = Chapter1Gen.CoastX(py) - 2f; px > 900f; px -= 1f)
            {
                var w = new Vector3(Chapter1Gen.WorldX(px), 0f, Chapter1Gen.WorldZ(py));
                if (Chapter1Land.HeightAt(w.x, w.z) > 1.2f) return Ground(w + new Vector3(-6f, 0f, 0f));
            }
            return Ground(new Vector3(Chapter1Gen.WorldX(1000f), 0f, Chapter1Gen.WorldZ(642f)));
        }

        /// <summary>That evening the five go over by the way chosen: a cut, and night falls on them past the wall.</summary>
        public IEnumerator Cross(string way)
        {
            if (InScene) yield break;
            InScene = true;
            var foes = Chapter1Foes.Instance;
            var pc = player.GetComponent<PlayerController>(); bool pcWas = pc != null && pc.enabled; if (pc != null) pc.enabled = false;
            if (foes != null) yield return foes.FadeTo(1f, 0.9f);
            string sub = way == "boat" ? "TEON TE LLEVA EN SU BARCA, BORDEANDO LA MURALLA POR EL MAR"
                       : way == "cart" ? "CLEON CRUZA LAS PUERTAS CON SU CARRO; TU, BAJO LA PAJA"
                       : way == "mine" ? "TREPAS POR LA GRIETA Y SALES A LA NOCHE, AL OTRO LADO DE LA MURALLA"
                       : "ENTRAS POR EL RIO, BAJO LA REJA QUEMADA, CON EL AGUA AL PECHO";
            hud?.ShowBanner("AL ANOCHECER", sub, new Color(0.75f, 0.8f, 1f));
            if (Net == null) { float h = Chapter1.Hour; Chapter1.Advance(h < 22f ? 22f - h : 24f - h + 22f); }
            // over the wall of Boeotia: chapter I ends here; chapter II (Thebes) starts inside, by this same way
            Q.Set("wall_crossed");
            Thebes.Way = way;
            yield return new WaitForSeconds(2.2f);
            InScene = false;
            Debug.Log($"[CH1] over the wall of Boeotia by the {way}: the end of chapter I (Thebes next)");
            Chapter1Director.Instance?.Finish();
            yield break;
        }

        /// <summary>Past the wall: the four keep close behind him, crouching when he does.</summary>
        void Follow()
        {
            int k = 0;
            foreach (var f in Escort())
            {
                if (f == null) continue;
                if (!f.gameObject.activeSelf) f.gameObject.SetActive(true);
                Vector3 to = player.transform.position - f.transform.position; to.y = 0f;
                float keep = 2.6f + k * 1.4f;
                if (to.magnitude > 60f) { Vector3 s = Ground(player.transform.position - to.normalized * keep); f.Controller.enabled = false; f.transform.position = s; f.Controller.enabled = true; }
                else if (to.magnitude > keep) { f.WalkMode = to.magnitude < keep + 4f; f.Move(to.normalized); f.SetFacing(to); }
                else f.Move(Vector3.zero);
                k++;
            }
        }

        /// <summary>Whether the rope can be thrown now (night, crouching), and what stops it.</summary>
        public string RopeBlock()
        {
            float h = Chapter1.Hour;
            if (h > 5f && h < 20.5f) return "ES DE DIA: LOS GUARDIAS DE LA MURALLA OS VERIAN. ESPERAD A LA NOCHE (DESCANSA JUNTO A UN FUEGO O DUERME)";
            if (!player.Crouching) return "AGACHATE: DE PIE, OS VERIAN LOS CENTINELAS DE LA MURALLA";
            return null;
        }

        /// <summary>The rope over the wall of Thebes: up they go, one after another, in the dark. The end of the chapter.</summary>
        public IEnumerator Climb()
        {
            if (InScene) yield break;
            InScene = true;
            var foes = Chapter1Foes.Instance;
            yield return Say(Chapter1Places.Messengers[0].ToUpperInvariant(), "LA SOGA, ESPARTANO. TU PRIMERO... CUANDO ESTES ARRIBA, SUBIREMOS NOSOTROS.");
            if (foes != null) yield return foes.FadeTo(1f, 1f);
            hud?.ShowBanner("LA MURALLA DE TEBAS", "UNO TRAS OTRO, EN SILENCIO, SUBIS POR LA SOGA", new Color(0.75f, 0.8f, 1f));
            Q.Set("thebes_in");
            yield return new WaitForSeconds(3f);
            hud?.HideBanner();
            InScene = false;
            Debug.Log("[CH1] up the wall of Thebes with the rope: the end of chapter I");
            Chapter1Director.Instance?.Finish();
        }
    }
}
