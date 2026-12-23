using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.PS2Style;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// What the column of Plataea needs. FOOD: what was loaded in the square and what is gathered round the camps; a full
    /// ration each is as many as they are. HEART: from the start they had (families together, wheat, old Lacon) it wears
    /// away on the road, more by night or at a forced pace, and with every one lost; bread, tended wounds, talk and won
    /// fights give it back. In good heart they walk faster and two of them stand with the Spartan in the pass; in low heart
    /// somebody sits down by the road, and must be fetched. TWO CAMPS: the night's, on the climb, and noon's under
    /// Eleutherae: supper, the wounded, stories, things to gather, and who keeps watch.
    /// </summary>
    public partial class Chapter3Main
    {
        public int Food { get; private set; }
        float heart = 50f; public float Heart => heart;
        /// <summary>Wounded of the last fight: they lie at the next camp, and who is not tended does not go on.</summary>
        public int Hurt { get; private set; }
        public bool Fast { get; private set; }
        public Fighter Straggler { get; private set; }
        public int Fetched { get; private set; }
        public const int RationsPerSack = 16;
        float stragT, stragLeft, breadHour = -99f; int band = -1;
        static float Clock => Chapter3.Day * 24f + Chapter3.Hour;
        int Half => (People + 1) / 2;

        static int Band(float h) => h >= 70f ? 3 : h >= 45f ? 2 : h >= 25f ? 1 : 0;
        static readonly string[] BandNames = { "ROTO", "BAJO", "FIRME", "ALTO" };
        public string HeartName => BandNames[Band(heart)];
        void Cheer(float by, string why)
        {
            float was = heart; heart = Mathf.Clamp(heart + by, 0f, 100f);
            if (why != null) { Debug.Log($"[CH3] heart {was:0} -> {heart:0}: {why}"); Worth3(0, 0, by, 0, 0); }
        }

        /// <summary>What they set out with.</summary>
        void Provision()
        {
            Food = 10 + (Has("wheat") ? 3 : loaded) * RationsPerSack; heart = 42f + FamiliesTold * 5f + (Has("elder") ? 8f : 0f) + (Has("wheat") ? 8f : 0f); Hurt = 0; Earned(); band = Band(heart);
            Debug.Log($"[CH3] the column sets out: {People} people, {Food} rations, heart {heart:0}");
        }
        void Restore(Progression.ChapterSave.Ch3 s) { if (s.Food < 0) { Provision(); return; } Food = s.Food; heart = s.Heart; Hurt = s.Hurt; heldH = s.Held; band = Band(heart); }

        // ------------------------------------------------------------------ on the road
        void March(float dt)
        {
            Column.Pace = Mathf.Min(4.5f, (3f + heart / 100f * 1.2f) * (Fast ? 1.3f : 1f) * (Has("smith_cart") && Column.Wagon != null ? 1.1f : 1f));
            int b = Band(heart);
            if (b != band)
            {
                if (band >= 0 && !talking) Tell(b > band ? "LA COLUMNA LEVANTA LA CABEZA  (ANIMO " + BandNames[b] + ")" : b == 1 ? "LA COLUMNA ARRASTRA LOS PIES  (ANIMO BAJO: HABLA CON ARIMNESTO)" : b == 0 ? "YA NO PUEDEN MAS: SE IRAN QUEDANDO POR EL CAMINO" : "EMPIEZAN A CANSARSE  (ANIMO " + BandNames[b] + ")", 4f);
                band = b;
            }
            if (Straggler != null) { Waiting(dt); return; }
            if (Column.Speed < 0.3f) return;
            bool night = Chapter3.Hour > 20f || Chapter3.Hour < 6f;
            Cheer(-dt * ((night ? 1f / 24f : 1f / 40f) + (Fast ? 1f / 12f : 0f)), null);
            if (Has("meadow") && !Has("stand_won") || heart >= 45f) { stragT = 0f; return; }
            if ((stragT += dt) >= (heart < 25f ? 35f : 70f)) { stragT = 0f; Drop(); }
        }

        /// <summary>The last of them sits down by the road.</summary>
        public void Drop()
        {
            if (Straggler != null) return; var l = Column.People;
            for (int k = l.Count - 1; k >= 5; k--)
            {
                var f = l[k]; if (f == null || f.DisplayName.StartsWith("Lacon") || f.DisplayName == Damon) continue;
                l.RemoveAt(k); Straggler = f; stragLeft = 60f; f.Move(Vector3.zero); Act("drop", f.DisplayName);
                Tell(f.DisplayName.ToUpperInvariant() + " SE HA SENTADO EN EL CAMINO. VUELVE ATRAS A BUSCAR A QUIEN FALTA", 5f); Debug.Log($"[CH3] {f.DisplayName} sits down, heart {heart:0}"); return;
            }
        }
        void Waiting(float dt)
        {
            var f = Straggler; f.Move(Vector3.zero); if (!f.InActivity) f.TryActivity(Fighter.ActSitGround);
            if ((stragLeft -= dt) > 0f) return;
            Straggler = null; Act("lost"); Lose(1, f.DisplayName.ToUpperInvariant() + " SE HA QUEDADO EN EL CAMINO"); Destroy(f.gameObject);
        }
        void Fetch(bool said)
        {
            var f = Straggler; if (f == null) return; FetchDone(); Act("fetch"); Cheer(4f, "fetched " + f.DisplayName);
            if (said) hud?.ShowMessage(f.DisplayName.ToUpperInvariant() + ": YA VOY, YA VOY... CREI QUE NO VOLVIA NADIE", 3.5f);
        }

        void FetchDone() { var f = Straggler; Straggler = null; f.StopActivity(); Column.People.Add(f); Fetched++; stragT = 0f; }

        // ------------------------------------------------------------------ orders to the column
        void Orders()
        {
            bool can = Food >= Half && Clock - breadHour > 3f;
            string how = heart >= 70f ? "VAN CANTANDO POR LO BAJO, ESPARTANO." : heart >= 45f ? "AGUANTAN. NO ME PIDAS MAS." : heart >= 25f ? "SE CANSAN. PRONTO SE SENTARA ALGUNO." : "ESTAN ROTOS. DALES PAN, O NO LLEGAN.";
            ChoiceMenu.Ensure().Open("ARIMNESTO", new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = "REPARTID PAN SIN PARAR  (" + Half + " RACIONES)", Blurb = Food < Half ? "No queda bastante." : !can ? "Acaban de comer." : "Quedaran " + (Food - Half) + ". Levanta el animo.", Enabled = can, OnChoose = () => { Stock(-Half); breadHour = Clock; Cheer(9f, "bread on the road"); hud?.ShowMessage("EL PAN PASA DE MANO EN MANO  (QUEDAN " + Food + " RACIONES)", 3f); } },
                new ChoiceMenu.Option { Label = Fast ? "VOLVED AL PASO TRANQUILO" : "APRETAD EL PASO", Blurb = Fast ? "Se cansan menos." : "Mas deprisa, para sacar ventaja a Artembares. Les quita el animo.", OnChoose = () => { Fast = !Fast; if (!Leads) Act("pace", Fast ? "1" : "0"); Tell(Fast ? "LA COLUMNA APRIETA EL PASO" : "LA COLUMNA AFLOJA EL PASO", 2.5f); } },
                new ChoiceMenu.Option { Label = "SEGUID ASI", Blurb = "", OnChoose = () => { } },
            }, null, how + "  (" + Food + " RACIONES, ANIMO " + HeartName + ")");
        }

        // ------------------------------------------------------------------ the camps
        public class Spot { public string Id; public Vector3 At; public System.Func<string> Label; public System.Func<bool> On; public System.Action Act; public Transform Prop; }
        public readonly List<Spot> Spots = new List<Spot>();
        public Spot SpotOf(string id) => Spots.Find(s => s.Id == id && s.On());
        bool fed => Has("tmp_fed"); public bool Fed => fed; float eatUntil; Transform campProps; Vector3 noonFire; public string Watch { get; private set; }
        public int Lying => Column.Lying.Count;

        /// <summary>Under the fort of Eleutherae, the flattest ground beside the road.</summary>
        Vector3 NoonFire
        {
            get
            {
                if (noonFire != Vector3.zero) return noonFire; float best = 1e9f;
                for (float s = Column.NoonS - 36f; s <= Column.NoonS + 36f; s += 6f) for (float side = -20f; side <= 20f; side += 2f)
                {
                    if (Mathf.Abs(side) < 11f) continue; Vector3 c = Column.At(s, side); float lo = c.y, hi = c.y;
                    for (int k = 0; k < 8; k++) { Vector3 q = c + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * 6f; float h = Chapter3Land.HeightAt(q.x, q.z); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); }
                    float cost = hi - lo + Mathf.Abs(s - Column.NoonS) * 0.01f; if (cost < best) { best = cost; noonFire = c; }
                }
                Debug.Log($"[CH3] noon's camp at {noonFire}, {best:0.0} m from level"); return noonFire;
            }
        }

        static bool Free(Vector3 p)
        {
            foreach (var c in Physics.OverlapSphere(p + Vector3.up * 1f, 0.6f, ~0, QueryTriggerInteraction.Ignore)) if (c.GetComponentInParent<Fighter>() == null && !(c is MeshCollider) && !(c is TerrainCollider)) return false;
            return true;
        }
        /// <summary>A place near the fire with nothing in it, that way or the next that is free.</summary>
        Vector3 Round(float angle, float r)
        {
            Vector3 c = CampFire;
            for (int k = 0; k < 24; k++) { float a = angle + (k % 2 == 0 ? 1f : -1f) * ((k + 1) / 2) * 12f; Vector3 p = c + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r; p.y = Chapter3Land.HeightAt(p.x, p.z); if (Mathf.Abs(p.y - c.y) < Mathf.Max(1.5f, r * 0.45f) && Free(p)) return p; }
            Vector3 q = c + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * r; q.y = Chapter3Land.HeightAt(q.x, q.z); return q;
        }

        /// <summary>The camp is made, in every game (<paramref name="lying"/>: in a guest's, who lies wounded).</summary>
        IEnumerator Camp(string[] lying = null)
        {
            bool night = !Has("camped"); if (Leads) Fetch(false); facts.RemoveWhere(f => f.StartsWith("tmp_")); if (Leads) Fast = false; Watch = null; Column.Lying.Clear(); Spots.Clear(); Vector3 fire = CampFire; Chapter3Land.Instance.Prepare(fire);
            if (campProps != null) Destroy(campProps.gameObject); campProps = new GameObject("Camp").transform; campProps.SetParent(props, false);
            if (!night)
            {
                ModelProps.Spawn(campProps, "campfire", fire, 0.8f, 30f); PS2Spawn.BoxCollider(campProps, fire + Vector3.up * 0.3f, new Vector3(1.2f, 0.6f, 1.2f));
            }
            // the wounded lie down, the rest sit; one of the women stirs the pot
            if (lying != null) { foreach (var f in Column.People) if (f != null && System.Array.IndexOf(lying, f.DisplayName) >= 0) Column.Lying.Add(f); }
            else for (int k = 0, n = 0; k < Column.People.Count && n < Hurt; k++) if (k % 2 == 1 && k > 1 && Column.People[k] != null && !Column.People[k].DisplayName.StartsWith("Lacon") && Column.People[k].DisplayName != Damon) { Column.Lying.Add(Column.People[k]); n++; }
            Column.Do = f => Column.Lying.Contains(f) ? Fighter.ActLie : Time.time < eatUntil ? Fighter.ActEat : Fighter.ActSitGround;
            if (Leads) { var names = new List<string>(); foreach (var f in Column.Lying) names.Add(f.DisplayName); Act("camp", string.Join(";", names)); }
            Column.Sit(true, fire); D.Rest(fire + new Vector3(3f, 0.3f, -3f));
            var pot = Round(205f, 2.5f); var am = ModelProps.Spawn(campProps, "greek_amphora", pot + new Vector3(0.5f, 0f, 0f), 0.8f, 20f); ModelProps.Spawn(campProps, "crates_sacks", pot - new Vector3(0.7f, 0f, 0f), 0.7f, 60f);
            void Add(string id, Vector3 at, System.Func<string> label, System.Func<bool> on, System.Action act, Transform prop = null) => Spots.Add(new Spot { Id = id, At = at, Label = label, On = on, Act = act, Prop = prop });
            Add("meal", pot, () => (night ? "REPARTIR LA CENA" : "REPARTIR LA COMIDA") + "  (HAY " + Food + " RACIONES, SOIS " + People + ")", () => !fed, MealMenu);
            foreach (var f in Column.Lying) { var w = f; Add("hurt", w.transform.position, () => "VENDAR A " + w.DisplayName.ToUpperInvariant(), () => Column.Lying.Contains(w), () => StartCoroutine(Tend(w))); }
            var old = Column.People.Find(f => f != null && f.DisplayName.StartsWith("Lacon"));
            if (night && old != null) Add("story", old.transform.position, () => "ESCUCHAR A LACON EL VIEJO", () => !Has("story"), () => StartCoroutine(Story()));
            if (night)
            {
                // Pantites by the fire, the others round it, looking out
                for (int i = 0; i < Group.Count; i++) { Vector3 p = i == 0 ? Round(25f, 2.6f) : Round(70f + i * 95f, 9f); Vector3 look = i == 0 ? fire - p : p - fire; look.y = 0f; Chapter3Director.Put(Group[i], p + Vector3.up * 0.15f); Group[i].SetCrouch(false); Group[i].SetFacing(look); Group[i].transform.rotation = Quaternion.LookRotation(look); }
                Add("talk", Round(25f, 2.6f), () => "SENTARTE CON PANTITES JUNTO AL FUEGO", () => !Has("camp_talk"), () => StartCoroutine(CampTalk()));
                Vector3 bed = Round(115f, 2.8f); var m = PS2Spawn.Box(campProps, "Bed", new Vector3(0.85f, 0.04f, 1.9f), bed + Vector3.up * 0.03f, PS2Materials.Get("ch3_bed", PS2Textures.Sand, new Color(0.5f, 0.2f, 0.16f))); foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
                Add("sleep", bed, () => "DORMIR HASTA EL ALBA", () => Has("camp_talk"), () => { if (Leads) Sleep(); else LeaderOnly("CUANDO TODOS ESTEIS LISTOS, EL LIDER DECIDE QUIEN HACE LA GUARDIA"); });
            }
            else
            {
                Add("talk", Column.Chief.transform.position, () => "HABLAR CON ARIMNESTO", () => !Has("noon_talk"), () => StartCoroutine(NoonTalk()));
                Add("go", Round(115f, 2.8f), () => "LEVANTAR EL CAMPO Y BAJAR A MEGARA", () => true, () => { if (Leads) StartCoroutine(BreakCamp()); else LeaderOnly("EL LIDER LEVANTA EL CAMPO CUANDO ESTEIS LISTOS"); });
            }
            CampExtras((id, at, label, on, act) => Add(id, at, label, on, act));
            // something to eat, for who looks for it
            string what = !night ? "HIGOS" : Way == "woods" ? "SETAS" : Way == "shepherds" ? "MORAS" : "BELLOTAS";
            for (int k = 0; k < (night && Way == "shepherds" ? 1 : 3); k++)
            {
                Vector3 p = Round(60f + k * 120f, 17f + k * 4f); var b = ModelProps.Spawn(campProps, "greek_bush", p, 1.1f, k * 80f, new Color(1f, 0.85f, 0.6f)); Spot s = null; string taken = "tmp_for" + k;
                Add("forage", p, () => "RECOGER " + what + "  (+" + Forage + " RACIONES)", () => !Has(taken), () => StartCoroutine(Gather(() => { Learn(taken); if (s.Prop != null) Destroy(s.Prop.gameObject); }, what)), b != null ? b.transform : null); s = Spots[Spots.Count - 1];
            }
            if (Leads) Banner(night ? "ALTO:  EL CAMPAMENTO" : "ALTO AL PIE DE ELEUTERAS", (night ? "LA CENA, " : "LA COMIDA, ") + (Hurt > 0 ? Hurt + (Hurt == 1 ? " HERIDO" : " HERIDOS") + " POR VENDAR, " : "") + (night ? "Y PANTITES QUIERE HABLARTE" : "Y A LO LEJOS, EL MAR"), 5f); yield return null;
        }
        const int Forage = 6;

        bool CampWhat(ref string want, ref System.Action act)
        {
            Vector3 p = player.transform.position; Spot best = null; float bd = 2.6f;
            foreach (var s in Spots) { if (!s.On()) continue; float d = Flat(p - s.At); if (d < bd) { bd = d; best = s; } }
            if (best == null) return false; want = best.Label(); act = best.Act; return true;
        }

        void MealMenu()
        {
            void Eat(int cost, float cheer, string said) { Learn("tmp_fed"); Learn(cost >= People ? "tmp_fed_full" : cost > 0 ? "tmp_fed_half" : "tmp_fed_none"); Stock(-cost); Cheer(cheer, "the meal: " + cost); Ate(cost >= People ? 1f : cost > 0 ? 0.4f : 0f); Tell(said + "  (QUEDAN " + Food + " RACIONES)", 3.5f); }
            ChoiceMenu.Ensure().Open(Has("camped") ? "LA COMIDA" : "LA CENA", new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = "RACION ENTERA  (" + People + ")", Blurb = Food >= People ? "Que hoy nadie se acueste con hambre." : "No hay para todos.", Enabled = Food >= People, OnChoose = () => Eat(People, 18f, "COMEN TODOS, Y ALGUNO SE RIE") },
                new ChoiceMenu.Option { Label = "MEDIA RACION  (" + Half + ")", Blurb = Food >= Half ? "Algo es algo." : "Ni para eso alcanza.", Enabled = Food >= Half, OnChoose = () => Eat(Half, 6f, "MEDIO PAN PARA CADA UNO") },
                new ChoiceMenu.Option { Label = "HOY NO SE COME", Blurb = "Guardar lo que hay. Lo llevaran mal.", OnChoose = () => Eat(0, -12f, "NADIE DICE NADA") },
            }, null, "HAY " + Food + " RACIONES PARA " + People + " BOCAS.");
        }

        void Ate(float heal) { if (heal <= 0f) return; eatUntil = Time.time + 14f; player.Health.Heal(player.Health.Max * heal); breadHour = Clock; }

        IEnumerator Kneel(float secs)
        {
            busy = true; var pc = Freeze(); player.SetCrouch(true); for (float t = 0f; t < secs; t += Time.deltaTime) yield return null;
            player.SetCrouch(false); if (pc != null) pc.enabled = true; busy = false;
        }
        IEnumerator Tend(Fighter f)
        {
            hud?.ShowMessage("LE LIMPIAS LA HERIDA Y LE APRIETAS UN PAÑO...", 2.5f); yield return Kneel(2.6f);
            Column.Lying.Remove(f); Learn("tmp_tend_" + f.DisplayName); Hurt = Mathf.Max(0, Hurt - 1); Worth3(0, 0, 0f, -1, 0); Cheer(5f, "tended " + f.DisplayName); hud?.ShowMessage(f.DisplayName.ToUpperInvariant() + ": MAÑANA ANDO, ESPARTANO. TE LO JURO", 3f);
        }
        IEnumerator Gather(System.Action done, string what)
        {
            yield return Kneel(2f); done(); Stock(Forage); hud?.ShowMessage(what + ": +" + Forage + " RACIONES  (HAY " + Food + ")", 2.5f);
        }
        IEnumerator Story()
        {
            talking = true;
            yield return Say("LACON EL VIEJO", "ACERCAOS, NIÑOS. ¿SABEIS POR QUE PLATEA TIENE UN ALTAR A ZEUS LIBERTADOR Y TEBAS NO? PORQUE EN MARATON, CUANDO ATENAS PIDIO AYUDA, SOLO FUIMOS NOSOTROS.");
            yield return Say("LACON EL VIEJO", "MIL HOMBRES. TODOS LOS QUE HABIA. LOS ATENIENSES LLORARON AL VERNOS LLEGAR.");
            yield return Say("LACON EL VIEJO", "UNA CIUDAD NO SON LAS CASAS. LAS CASAS ARDEN. UNA CIUDAD ES ESTO: LOS QUE ESTAN SENTADOS EN ESTE FUEGO.");
            Hush(); talking = false; Learn("story"); Cheer(12f, "Lacon's story"); hud?.ShowMessage("NADIE HABLA. PERO NADIE MIRA YA HACIA ATRAS", 3.5f);
        }
        IEnumerator NoonTalk()
        {
            talking = true;
            yield return Say("ARIMNESTO", "MIRA, ESPARTANO: EL MAR. Y ESA MANCHA BLANCA, MEGARA. MIS NIETOS NO LO HABIAN VISTO NUNCA.");
            yield return Say("ARIMNESTO", Lost > 3 ? "FALTAN " + Lost + ". ME SE SUS NOMBRES. LOS DIRE EN VOZ ALTA CUANDO VOLVAMOS, PORQUE VOLVEREMOS." : "VOLVEREMOS, ¿SABES? CUANDO GRECIA PELEE, PELEARA EN NUESTRA LLANURA. Y ALLI ESTARE.");
            Hush(); talking = false; Learn("noon_talk"); Cheer(6f, "Arimnestos and the sea");
        }

        /// <summary>Who keeps watch tonight.</summary>
        void Sleep()
        {
            bool dark = !Has("pan_hope");
            ChoiceMenu.Ensure().Open("¿QUIEN HACE LA GUARDIA?", new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = "PANTITES", Blurb = dark ? "Lleva horas mirando el fuego sin verlo." : "Dice que hoy le pesa menos.", OnChoose = () => StartCoroutine(Night("pantites")) },
                new ChoiceMenu.Option { Label = "YO", Blurb = "Dormiras poco. Pero nadie se acercara sin que lo veas.", OnChoose = () => StartCoroutine(Night("self")) },
                new ChoiceMenu.Option { Label = "NADIE. QUE DUERMAN TODOS", Blurb = "Estan agotados. Y el monte, lleno de ojos.", OnChoose = () => StartCoroutine(Night("nobody")) },
            }, null, (fed ? "" : "NO HAN CENADO.  ") + (Lying > 0 ? (Lying == 1 ? "QUEDA UN HERIDO" : "QUEDAN " + Lying + " HERIDOS") + " SIN VENDAR.  " : "") + "MAÑANA, EL PASO.");
        }
        IEnumerator Night(string who)
        {
            Watch = who; busy = true; yield return Await(); busy = false; Act("dark"); InScene = true; var pc = Freeze(); yield return Fade(1f, 1f); string news = "HASTA LA PRADERA Y EL PASO DE LAS CABEZAS DE ROBLE"; bool ok = who == "self" || who == "pantites" && Has("pan_hope");
            if (who == "self")
            {
                if (Chapter3.Hour > 6.7f) { Chapter3.Day++; Chapter3.Hour = 2.2f; } else Chapter3.Hour = Mathf.Clamp(Chapter3.Hour + 0.7f, 2.2f, 5.2f); yield return new WaitForSeconds(0.4f); Act("light", "0"); yield return Fade(0f, 0.8f); if (pc != null) pc.enabled = true; InScene = false;
                Banner(Way == "shepherds" ? "OJOS EN LA OSCURIDAD" : "PASOS EN LA OSCURIDAD", "VIENEN A POR LA COMIDA", 3f, Red); RestAt(CampFire + new Vector3(3f, 0.3f, -3f));
                yield return Fight(() => Raiders(3 + Companions, k => Round(140f + k * 25f, 16f), CampFire), 22f, CampFire + new Vector3(3f, 0f, -3f));
                Cheer(8f, "he kept watch"); yield return new WaitForSeconds(1f); Act("dark"); InScene = true; pc = Freeze(); yield return Fade(1f, 1f);
                news = "NADIE TOCO EL PAN. DORMISTE POCO, PERO DORMISTE";
            }
            else if (!ok) { int gone = Mathf.Min(Food, who == "nobody" ? 20 : 14); Food -= gone; if (gone > 0) Learn("robbed"); news = "ALGUIEN ENTRO DE NOCHE: FALTAN " + gone + " RACIONES"; Cheer(-6f, "robbed at night"); }
            if (who == "nobody") Cheer(4f, "all of them slept");
            float hp = who == "self" ? 0.75f : 1f; if (Chapter3.Hour > 6.7f) Chapter3.Day++; Chapter3.Hour = 6.7f;
            if (hp >= 1f) player.Health.Heal(player.Health.Max); else if (player.Health.Current < player.Health.Max * hp) player.Health.Heal(player.Health.Max * hp - player.Health.Current);
            news = Exposed(Left(news)); Learn("camped"); NestClear(); Column.Sit(false, CampFire); Column.S = Column.CampS; EndCamp(); Act("endcamp", F(Column.CampS));
            Banner("EL ALBA EN EL CITERON", news, 5f); yield return new WaitForSeconds(1f);
            Column.Place(); GroupBeside(); Act("light", F(hp)); yield return Fade(0f, 1.2f); if (pc != null) pc.enabled = true; InScene = false; Save();
        }
        /// <summary>What was left undone at the camp has its price.</summary>
        string Left(string news)
        {
            if (!fed) { Cheer(-14f, "no meal"); news = "NADIE COMIO, Y SE NOTA"; }
            int n = Lying; if (n > 0) { var names = new List<string>(); foreach (var f in Column.Lying) if (f != null) names.Add(f.DisplayName); Act("gone", string.Join(";", names)); Lose(n, "NO LLEGARON AL ALBA"); news = n == 1 ? "UN HERIDO SIN VENDAR NO SE LEVANTO" : n + " HERIDOS SIN VENDAR NO SE LEVANTARON"; foreach (var f in new List<Fighter>(Column.Lying)) if (f != null) { Column.People.Remove(f); Destroy(f.gameObject); } }
            return news;
        }
        void EndCamp() { facts.RemoveWhere(f => f.StartsWith("tmp_")); if (Leads) Hurt = 0; Column.Lying.Clear(); Spots.Clear(); Limits(); Column.Halt = false; Column.Place(); if (campProps != null) Destroy(campProps.gameObject, 25f); campProps = null; }
        IEnumerator BreakCamp()
        {
            busy = true; yield return Await(); busy = false; Act("dark"); InScene = true; var pc = Freeze(); yield return Fade(1f, 0.8f); Chapter3.Advance(1f); player.Health.Heal(player.Health.Max * 0.5f);
            string news = Left("YA SE VE EL MAR. QUEDA LA BAJADA"); Learn("noon"); Column.Sit(false, CampFire); Column.S = Column.NoonS; EndCamp(); Act("endcamp", F(Column.NoonS)); GroupBeside();
            Banner("LA COLUMNA SE PONE EN PIE", news, 4.5f); yield return new WaitForSeconds(0.6f); Column.Place(); Act("light", "0.5"); yield return Fade(0f, 1f); if (pc != null) pc.enabled = true; InScene = false; Save();
        }

        /// <summary>On foot from round about: Persians by the road, bandits in the woods, wolves up on the path.</summary>
        void Raiders(int n, System.Func<int, Vector3> at, Vector3 toward)
        {
            for (int k = 0; k < n; k++)
            {
                Vector3 p = at(k), face = toward - p; face.y = 0f; if (Way == "pass") { Foe(p, face.normalized, 40 + k); continue; }
                Chapter3Land.Instance.Prepare(p); var f = Way == "woods" ? boot.SpawnBandit(p, 5 + k, 2) : WolfBody.Spawn(boot, p, 80 + k, 2); if (f == null) continue;
                Chapter3Director.Put(f, p + Vector3.up * 0.15f); f.SetFacing(face); Foes.Add(f);
            }
        }

        /// <summary>In good heart two of the column's men stand with him in the pass.</summary>
        public int Volunteers { get; private set; }
        void Volunteer()
        {
            if (Has("damon_told")) DamonStood = true; if (DamonStood) Stander(Damon, 4860, HeadsAt + new Vector3(0f, 0f, -3.6f));
            int n = (Band(heart) == 3 ? 2 : 0) + (Has("smith_spears") ? 2 : 0); string[] who = { "Eupompo", "Teocles", "Agis, hijo de Damaso", "Lampon" }; // (in good heart; and those the smith gave a spear)
            for (int k = 0; k < n; k++) { Stander(who[k], 4990 + k * 7, HeadsAt + new Vector3((k % 2 == 0 ? -1f : 1f) * (k < 2 ? 2.2f : 3.6f), 0f, k < 2 ? -2f : -3f)); Volunteers++; }
        }
        void Stander(string name, int seed, Vector3 p)
        {
            p.y = Chapter3Land.HeightAt(p.x, p.z) + 0.2f; var f = Chapter3Column.Person(name, seed, p, false, player.TeamId); f.Equip(WeaponFactory.Create(WeaponLibrary.Dory)); Portraits.Tag(f, "Hoplita"); Chapter3Director.Put(f, p); f.SetFacing(Vector3.forward);
            var ai = f.GetComponent<EnemyAI>() ?? f.gameObject.AddComponent<EnemyAI>(); ai.NoKicks = true; ai.enabled = false; Archers.Add(f); Share(f);
        }
        /// <summary>From the camp to the meadow faster than riders thought.</summary>
        bool Early => Chapter3.Hour - 6.7f - heldH < (Column.MeadowS - Column.CampS) / 4.15f / 75f * (Unmasked ? 1.35f : 1f);

        /// <summary>What there is to do at this camp, for the compass and the inventory.</summary>
        Spot Next { get { foreach (var id in new[] { "meal", "hurt", "damon", "talk", "burner", "story", "goat", "sleep", "go" }) { var s = SpotOf(id); if (s != null) return s; } return null; } }
        static string SpotName(string id) => id == "meal" ? "LA COMIDA" : id == "hurt" ? "UN HERIDO" : id == "story" ? "LACON" : id == "damon" ? "EL QUE TE MIRA" : id == "burner" ? "EL CARBONERO" : id == "goat" ? "UNA CABRA" : id == "sleep" ? "TU MANTA" : id == "go" ? "SEGUIR" : null;

        // the tests
        public void DebugHurt(int n) => Hurt = n;
        public void DebugColumn(int food, float h) { Food = food; heart = h; }
    }
}
