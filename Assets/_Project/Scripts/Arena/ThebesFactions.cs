using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// Chapter II's two groups with work, three jobs each, one after the other.
    /// THOSE WHO RESIST (Ismenias): a sealed tablet to Hipias at the Cadmea's gate by day; Fanocles the Phocian out of the
    /// jail by night; the Persian camp's fodder set on fire by night. Fanocles fights beside them if the gate is ambushed,
    /// and with the fodder burning fewer Persians are free to wait there.
    /// THE AGORA'S THIEVES (Glauco the Fox, in the agora by day): the purse of Cresilas the merchant (from behind,
    /// crouching); a stolen bundle to Polidoro at the One-Eye's by night; the agora's round drawn off and lost (the alarm
    /// raised on purpose, then the hunters shaken off). Paid in drachmas, the city's only purse besides the pit.
    /// </summary>
    public partial class ThebesMain
    {
        public Fighter Hipias { get; private set; }
        public Fighter Fanocles { get; private set; }
        public Fighter Glauco { get; private set; }
        public Fighter Cresilas { get; private set; }
        Transform hay; Ch1Blaze hayFire;
        bool drawing; // the round drawn off: the alarm raised for Glauco, not yet lost
        public bool Drawing => drawing;
        bool drawSeen; float drawT; // they did come after him

        public static readonly string[] ResJobs = { "res_tablet", "res_prisoner", "res_fodder" };
        public static readonly string[] ThiefJobs = { "th_purse", "th_bundle", "th_round" };
        /// <summary>The job of a group now: the first not done (null when all are).</summary>
        string Next(string[] jobs) { foreach (var j in jobs) if (!Has(j)) return j; return null; }
        /// <summary>A job taken (its "_on" fact) and not done.</summary>
        bool On(string job) => Has(job + "_on") && !Has(job);

        static Vector3 HayAt => ThebesGen.At(198f, 826f, 0.1f);
        static Vector3 GlaucoAt => ThebesGen.At(692f, 846f, 0.1f);
        static Vector3 CresilasAt => ThebesGen.At(770f, 766.3f, 0.1f);
        static Vector3 DrawAt => ThebesGen.At(735f, 805f, 0.1f);

        void BuildFactions()
        {
            var M = ThebesCity.Marks;
            if (M.TryGetValue("cadmea_gate", out var cg))
                Hipias = Civil("Hipias", 7511, cg + Vector3.right * 3f, ThebesCity.Faces.TryGetValue("cadmea_gate", out var cf) ? cf : Vector3.forward, false, new Color(0.35f, 0.38f, 0.5f), "Aldeano");
            if (M.TryGetValue("jail_prisoner", out var jp))
            {
                Fanocles = Civil("Fanocles de Focide", 7522, jp, ThebesCity.Faces.TryGetValue("jail_prisoner", out var jf) ? jf : Vector3.forward, false, new Color(0.62f, 0.55f, 0.38f), "Hoplita");
            }
            Glauco = Civil("Glauco el Zorro", 7533, GlaucoAt, Vector3.right, false, new Color(0.3f, 0.32f, 0.28f), "Aldeano");
            Cresilas = Civil("Cresilas el mercader", 7544, CresilasAt, Vector3.right, false, new Color(0.55f, 0.25f, 0.2f), "Aldeano");
            // the fodder: a stack by the Persian camp's cart
            hay = new GameObject("PersianFodder").transform;
            hay.position = HayAt;
            if (Gladiator.PS2Style.ModelProps.Spawn(hay, "haystack", HayAt, 2.6f, 30f) == null)
                Gladiator.PS2Style.PS2Spawn.Box(hay, "Hay", new Vector3(2.4f, 1.6f, 2.4f), HayAt + Vector3.up * 0.8f, Gladiator.PS2Style.PS2Materials.Get("hay", Gladiator.PS2Style.PS2Textures.Cloth, new Color(0.66f, 0.6f, 0.3f)));
        }

        void FactionPeople()
        {
            bool day = Thebes.Hour >= 7f && Thebes.Hour < 19.5f;
            Show(Hipias, day && On("res_tablet") && !Has("at_names"));
            // Fanocles: in his cell until freed, then at the tavern's table
            if (Fanocles != null)
            {
                if (Has("res_prisoner") && !freedPlaced && Has("tavern") && ThebesCity.Marks.TryGetValue("tavern_seat0", out var s0))
                {
                    freedPlaced = true;
                    Vector3 at = s0 + Vector3.right * 1.6f; at.y = ThebesCity.TavernFloor + 0.1f;
                    ThebesDirector.Put(Fanocles, at);
                    Fanocles.TryActivity(Fighter.ActSitGround, true);
                }
                Show(Fanocles, !Raiding && !Ambushing || Ambushing && Has("res_prisoner") && (Leads || !InFight));
            }
            Show(Glauco, day && Given && Thebes.Hour < 19f && !Has("at_thief"));
            Show(Cresilas, day && On("th_purse"));
            if (hayFire == null && Has("res_fodder") && hay != null)
            {
                // the stack ablaze from all sides, blackened
                hayFire = Ch1Blaze.Make(hay, HayAt + Vector3.up * 1.1f, 2.3f, true);
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.PI * 0.5f + 0.4f;
                    Ch1Blaze.Make(hay, HayAt + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.3f + Vector3.up * 0.4f, 1.2f, false);
                }
                foreach (var r in hay.GetComponentsInChildren<Renderer>())
                    if (r.GetComponentInParent<Ch1Blaze>() == null) foreach (var mt in r.materials) if (mt.HasProperty("_BaseColor")) mt.SetColor("_BaseColor", mt.GetColor("_BaseColor") * 0.35f);
            }
        }
        bool freedPlaced;

        static void Show(Fighter f, bool on) { if (f != null && f.gameObject.activeSelf != on) f.gameObject.SetActive(on); }

        // ------------------------------------------------------------------ what E does
        bool FactionOffer(Vector3 p, ref string want, ref System.Action act)
        {
            var M = ThebesCity.Marks;
            // the resistance
            if (Hipias != null && Hipias.gameObject.activeSelf && Flat(p - Hipias.transform.position) < 2.8f)
            { want = "DARLE LA TABLILLA A HIPIAS"; act = () => StartCoroutine(Tablet()); return true; }
            if (On("res_prisoner") && M.TryGetValue("jail_bars", out var jb) && Flat(p - jb) < 2f && Mathf.Abs(p.y - jb.y) < 2f)
            {
                want = "ABRIR LA CELDA DE FANOCLES";
                act = () => { if (!Thebes.Night) { hud?.ShowMessage("DE DIA LA CARCEL ESTA LLENA DE GUARDIAS: VUELVE DE NOCHE", 3.5f); return; } StartCoroutine(Free()); };
                return true;
            }
            if (On("res_fodder") && Flat(p - HayAt) < 3.2f)
            {
                want = "PRENDER FUEGO AL FORRAJE PERSA";
                act = () => { if (!Thebes.Night) { hud?.ShowMessage("DE DIA EL CAMPAMENTO ESTA DESPIERTO: VUELVE DE NOCHE", 3.5f); return; } Burn(); };
                return true;
            }
            // the thieves
            if (Glauco != null && Glauco.gameObject.activeSelf && Flat(p - Glauco.transform.position) < 2.8f)
            { want = "HABLAR CON GLAUCO EL ZORRO"; act = () => StartCoroutine(GlaucoTalk()); return true; }
            if (Cresilas != null && Cresilas.gameObject.activeSelf && Flat(p - Cresilas.transform.position) < 1.8f && Behind(Cresilas, p))
            { want = "ROBAR LA BOLSA DE CRESILAS"; act = Pick; return true; }
            if (On("th_round") && !drawing && !Has("at_thief") && Flat(p - DrawAt) < 3f)
            {
                want = "TIRAR LAS ANFORAS DEL PUESTO (QUE TE PERSIGA LA RONDA)";
                act = () => { if (!Thebes.Night) { hud?.ShowMessage("GLAUCO QUIERE A LA RONDA DE NOCHE", 3f); return; } Draw(); };
                return true;
            }
            return false;
        }

        static bool Behind(Fighter f, Vector3 p) { Vector3 to = p - f.transform.position; to.y = 0f; return Vector3.Angle(f.transform.forward, to) > 100f; }

        // ------------------------------------------------------------------ Ismenias: those who resist
        void ResistanceMenu()
        {
            var m = ChoiceMenu.Ensure();
            var opts = new List<ChoiceMenu.Option>();
            if (Has("at_names")) { hud?.ShowMessage("ISMENIAS: SE HAN LLEVADO A HIPIAS. ALGUIEN HABLO... NO HAY MAS TRABAJO.", 5f); return; }
            string job = Next(ResJobs);
            if (job == null) { hud?.ShowMessage("ISMENIAS: YA HAS HECHO POR TEBAS MAS QUE MUCHOS TEBANOS. GRACIAS, ESPARTANO.", 4f); return; }
            if (!Has(job + "_on"))
            {
                string label = job == "res_tablet" ? "UNA TABLILLA PARA LA CADMEA" : job == "res_prisoner" ? "UN FOCIO EN LA CARCEL" : "EL FORRAJE DE LOS PERSAS";
                string blurb = job == "res_tablet" ? "Llevale de dia una tablilla sellada a Hipias, junto a la puerta de la Cadmea."
                             : job == "res_prisoner" ? "Fanocles de Focide, de los que pelearon en las Termopilas, espera en la carcel. Abrele la celda de noche."
                             : "Los caballos persas comen del forraje junto a su campamento, al oeste. Quemalo de noche.";
                opts.Add(new ChoiceMenu.Option { Label = label, Blurb = blurb, OnChoose = () => D.Act("m_" + job + "_on") });
            }
            opts.Add(new ChoiceMenu.Option { Label = "OTRA VEZ SERA", OnChoose = () => { } });
            m.Open("ISMENIAS, EL TABERNERO", opts, null, Has(job + "_on") ? "¿YA ESTA HECHO LO QUE TE PEDI?" : "NO TODOS LOS TEBANOS QUIEREN AL PERSA, ESPARTANO. SI TIENES TIEMPO, HAY TRABAJO.");
        }

        IEnumerator Tablet()
        {
            if (!Claim("res_tablet")) yield break;
            talking = true;
            Hipias.SetFacing(player.transform.position - Hipias.transform.position);
            yield return Say("HIPIAS", "¿DE ISMENIAS? BIEN... DILE QUE LOS DE LA CADMEA ESTAREMOS LISTOS CUANDO EL PERSA SE DESCUIDE. Y TOMA, POR LAS MOLESTIAS.");
            if (Taken("res_tablet")) { TooLate(); yield break; }
            hud?.Dialogue?.Hide();
            talking = false;
            Purse += 15;
            hud?.ShowMessage("HIPIAS TE DA 15 DRACMAS  (TIENES " + Purse + ")", 3f);
            D.Act("m_res_tablet");
        }

        IEnumerator Free()
        {
            if (!Claim("res_prisoner")) yield break;
            talking = true;
            if (Fanocles != null) Fanocles.SetFacing(player.transform.position - Fanocles.transform.position);
            yield return Say("FANOCLES DE FOCIDE", "¿UN ESPARTANO? ¡TE VI EN EL PASO, CON LEONIDAS! ... NO SALDRE POR LA PUERTA CONTIGO: POR EL TEJADO DE LA BODEGA LLEGO A LA TABERNA DE ISMENIAS.");
            if (Taken("res_prisoner")) { TooLate(); yield break; }
            hud?.Dialogue?.Hide();
            talking = false;
            Gladiator.Combat.Pack.Receive(Gladiator.Combat.Pack.KeyOf(WeaponLibrary.Kopis));
            hud?.ShowMessage("FANOCLES TE DA UNA KOPIS ESCONDIDA EN LA CELDA. OS VEREIS EN LA TABERNA", 4f);
            D.Act("m_res_prisoner");
        }

        void Burn()
        {
            D.Act("m_res_fodder");
            hud?.ShowMessage("EL FORRAJE ARDE. ¡CORRE!", 3f);
            if (ThebesAlarm.Instance != null) ThebesAlarm.Instance.Raise(player.transform.position, "the Persian fodder burning");
            Debug.Log("[TEB] the Persian fodder set on fire");
        }

        // ------------------------------------------------------------------ Glauco: the agora's thieves
        IEnumerator GlaucoTalk()
        {
            talking = true;
            Glauco.SetFacing(player.transform.position - Glauco.transform.position);
            string job = Next(ThiefJobs);
            if (job == null) { yield return Say("GLAUCO EL ZORRO", "NO HAY MAS TRABAJO, AMIGO. SI VUELVES ALGUN DIA A TEBAS, PREGUNTA POR EL ZORRO."); hud?.Dialogue?.Hide(); talking = false; yield break; }
            if (Has(job + "_on"))
            {
                yield return Say("GLAUCO EL ZORRO", job == "th_purse" ? "CRESILAS SIGUE CON SU BOLSA AL CINTO. POR DETRAS Y AGACHADO, AMIGO, POR DETRAS."
                    : job == "th_bundle" ? "EL FARDO NO SE VA A LLEVAR SOLO AL TUERTO. DE NOCHE, A POLIDORO, EN EL MOSTRADOR."
                    : "DE NOCHE, LAS ANFORAS DEL PUESTO DEL CENTRO. QUE TE PERSIGA LA RONDA, Y QUE TE PIERDA.");
                hud?.Dialogue?.Hide(); talking = false; yield break;
            }
            string line = job == "th_purse" ? "TIENES CARA DE NECESITAR DRACMAS. CRESILAS, EL MERCADER DEL ESTE DEL AGORA, LLEVA UNA BOLSA GORDA. POR DETRAS Y AGACHADO NO TE VE. LA MITAD PARA MI."
                        : job == "th_bundle" ? "BUENAS MANOS. AHORA ESTE FARDO: DE NOCHE A POLIDORO EL TUERTO, EN SU MOSTRADOR. NO LO ABRAS. TE PAGARA EL."
                        : "UNA MAS Y ERES DE LOS NUESTROS. ESTA NOCHE NECESITO A LA RONDA DEL AGORA LEJOS: TIRA LAS ANFORAS DEL PUESTO DEL CENTRO, QUE TE PERSIGAN, Y PIERDELOS.";
            yield return Say("GLAUCO EL ZORRO", line);
            hud?.Dialogue?.Hide();
            talking = false;
            D.Act("m_" + job + "_on");
            if (job == "th_bundle") hud?.ShowMessage("GLAUCO TE DA UN FARDO ATADO CON CUERDA", 3f);
        }

        void Pick()
        {
            if (!player.Crouching)
            {
                hud?.ShowMessage("¡CRESILAS TE HA OIDO! ¡AL LADRON!", 3f);
                Cresilas.SetFacing(player.transform.position - Cresilas.transform.position);
                if (ThebesAlarm.Instance != null) ThebesAlarm.Instance.Raise(player.transform.position, "a thief at Cresilas's purse");
                return;
            }
            Purse += 12;
            hud?.ShowMessage("LE CORTAS LA BOLSA A CRESILAS: 24 DRACMAS, LA MITAD PARA GLAUCO  (+12, TIENES " + Purse + ")", 4f);
            D.Act("m_th_purse");
        }

        /// <summary>The One-Eye's counter: the bundle for Polidoro (by night).</summary>
        void ThiefCounter(string innId, List<ChoiceMenu.Option> l)
        {
            if (innId != "inn_tuerto" || !On("th_bundle") || Has("at_thief")) return;
            l.Add(new ChoiceMenu.Option
            {
                Label = "ENTREGAR EL FARDO DE GLAUCO",
                Blurb = Thebes.Night ? "Polidoro mira a un lado y a otro antes de tomarlo." : "Polidoro no quiere ver el fardo a la luz del dia.",
                Enabled = Thebes.Night,
                OnChoose = () => { if (Has("th_bundle")) { TooLate(); return; } Purse += 20; hud?.ShowMessage("POLIDORO: \"DILE AL ZORRO QUE ESTA BIEN\".  (+20 DRACMAS, TIENES " + Purse + ")", 4f); D.Act("m_th_bundle"); },
            });
        }

        void Draw()
        {
            drawing = true; drawSeen = false; drawT = Time.time;
            hud?.ShowMessage("¡CRASH! LAS ANFORAS RUEDAN POR EL SUELO. ¡AHI VIENE LA RONDA!", 3f);
            if (ThebesAlarm.Instance != null) ThebesAlarm.Instance.Raise(player.transform.position, "the round drawn off for Glauco");
            Debug.Log("[TEB] the agora's round drawn off");
        }

        /// <summary>The round drawn off: lost (the hunt over, not in the jail) is the job done; caught, it is to do again.</summary>
        void FactionUpdate()
        {
            FactionPeople();
            if (!drawing) return;
            var al = ThebesAlarm.Instance;
            if (al == null) return;
            if (al.Hunting) { drawSeen = true; return; }
            if (!drawSeen && Time.time < drawT + 5f) return; // (a guest: the leader's game has yet to send them after him)
            drawing = false;
            if (!drawSeen) return;
            if (D.InScene) { hud?.ShowMessage("GLAUCO: LA PROXIMA VEZ, QUE NO TE COJAN", 3f); return; } // (the jail)
            Purse += 25;
            hud?.ShowMessage("LA RONDA TE HA PERDIDO EL RASTRO. GLAUCO TE MANDA 25 DRACMAS  (TIENES " + Purse + ")", 4f);
            D.Act("m_th_round");
        }

        void FactionQuests(List<KeyValuePair<string, string>> l)
        {
            foreach (var j in ResJobs) if (On(j))
                    l.Add(new KeyValuePair<string, string>("Ismenias: " + (j == "res_tablet" ? "la tablilla" : j == "res_prisoner" ? "el preso focio" : "el forraje"),
                        j == "res_tablet" ? "Llevale la tablilla a Hipias, de dia, junto a la puerta de la Cadmea."
                        : j == "res_prisoner" ? "Fanocles esta en la carcel, en una celda del fondo. Abrele de noche, sin que te vean los guardias."
                        : "El forraje de los caballos persas, junto a su campamento al oeste. Quemalo de noche y corre."));
            foreach (var j in ThiefJobs) if (On(j))
                    l.Add(new KeyValuePair<string, string>("Glauco: " + (j == "th_purse" ? "la bolsa" : j == "th_bundle" ? "el fardo" : "la ronda"),
                        j == "th_purse" ? "Cresilas el mercader, al este del agora, de dia. Por detras y agachado."
                        : j == "th_bundle" ? "El fardo a Polidoro, en la taberna del Tuerto, de noche."
                        : "De noche, tira las anforas del puesto del centro del agora y haz que la ronda te pierda."));
        }
    }
}
