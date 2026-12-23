using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.PS2Style;
using Gladiator.Progression;
using Gladiator.UI;
using UnityEngine;
using G3 = Gladiator.Arena.Chapter3Gen;

namespace Gladiator.Arena
{
    /// <summary>
    /// The life of Plataea on its last day, and what there is to find on the way. IN THE CITY: neighbours who carry their
    /// things to the square, draw water, pray, stand guard; and three small errands (the smith's last iron, the goat of a
    /// girl, Hera's old image). ABOUT IT: the Persians' horses, to be let loose; a family at Hysiae; bread left behind in
    /// farms and folds; chests; stories cut in stone or told by the place; water, benches, fires and altars to use with E.
    /// What is done before setting out goes with the column (its heart, its rations); after, it counts at once.
    /// </summary>
    public partial class Chapter3Main
    {
        // ------------------------------------------------------------------ what each thing is worth
        static readonly Dictionary<string, float> Worth = new Dictionary<string, float>
        { { "goat_home", 4f }, { "hera_in", 6f }, { "hys_in", 3f }, { "horses_loose", 4f }, { "nymph_gift", 4f }, { "nymph_theft", -8f }, { "pray_plataea", 2f }, { "pray_demeter", 2f }, { "pray_nymphs", 2f }, { "pray_zeus", 2f } };
        static readonly Dictionary<string, int> Bread = new Dictionary<string, int> { { "bread_farm", 8 }, { "bread_hysiae", 6 }, { "bread_folds", 8 }, { "bread_eleutherae", 8 }, { "goat_home", 4 } };
        /// <summary>A thing done that the column will know of: at once if it is on the road, else when it sets out.</summary>
        void Earn(string fact)
        {
            if (Has(fact)) return; Learn(fact); if (!Has("evac")) return;
            if (Worth.TryGetValue(fact, out float w)) Cheer(w, fact); if (Bread.TryGetValue(fact, out int b)) Stock(b);
        }
        /// <summary>What was earned before the column set out.</summary>
        void Earned() { foreach (var kv in Worth) if (Has(kv.Key)) heart = Mathf.Clamp(heart + kv.Value, 0f, 100f); foreach (var kv in Bread) if (Has(kv.Key)) Food += kv.Value; }

        // ------------------------------------------------------------------ the places' things
        public class Thing { public string Id; public Vector3 At; public float Reach = 2.4f; public System.Func<string> Label; public System.Func<bool> On; public System.Action Act; }
        public readonly List<Thing> LifeThings = new List<Thing>();
        public Thing ThingOf(string id) => LifeThings.Find(t => t.Id == id);
        void Put3(string id, Vector3 at, float reach, System.Func<string> label, System.Func<bool> on, System.Action act) => LifeThings.Add(new Thing { Id = id, At = at, Reach = reach, Label = label, On = on, Act = act });
        /// <summary>A point of a place, in the metres its builder used.</summary>
        public static Vector3 Loc(string id, float x, float z, float turn = 0f)
        {
            var p = G3.Of(id); Vector3 w = Chapter3Land.At(p.X, p.Y) + Quaternion.Euler(0f, turn, 0f) * new Vector3(x, 0f, z); w.y = Chapter3Land.HeightAt(w.x, w.z); return w;
        }
        static float RoadAt(Vector3 w) => Chapter3Land.Land.Sample(Chapter3Land.Land.RoadDist, G3.PixelX(w.x), G3.PixelY(w.z));
        /// <summary>There, or the nearest place with nothing in it and out of the road.</summary>
        static Vector3 Clear(Vector3 p)
        {
            for (int ring = 0; ring < 9; ring++) for (int k = 0; k < (ring == 0 ? 1 : 10); k++)
            { Vector3 q = p + Quaternion.Euler(0f, k * 36f + ring * 17f, 0f) * Vector3.forward * ring * 1.3f; q.y = Chapter3Land.HeightAt(q.x, q.z); if (RoadAt(q) > 3.2f && Free(q)) return q; }
            return p;
        }

        class Sight { public string Id, Name; public Vector3 At; public bool Stone; public string[] Says; }
        readonly List<Sight> sights = new List<Sight>();
        public int SightsSeen { get { int n = 0; foreach (var s in sights) if (Has("see_" + s.Id)) n++; return n; } } public int SightsAll => sights.Count;

        void LifeBegin(ChapterSave.Ch3 save)
        {
            Chapter1Loot.Restore(save != null ? save.Loot : null, Chapter1Loot.Drachmas);
            void See(string id, string name, Vector3 at, bool stone, params string[] says) => sights.Add(new Sight { Id = id, Name = name, At = at, Stone = stone, Says = says });
            See("farm", "LA GRANJA", Loc("farm", -14f, -11.5f), false, "EL CARRO CARGADO, EL YUGO PUESTO, Y NADIE. SE FUERON CORRIENDO, O NO LLEGARON A IRSE.");
            See("bridge", "EL MOJON", Chapter3Land.At(293f, 209f), true, "\"HASTA AQUI TEBAS. DESDE AQUI PLATEA.\" ALGUIEN HA PICADO LA PRIMERA MITAD.");
            See("spring", "LA FUENTE GARGAFIA", Loc("spring", -3.6f, -2.6f), false, "AQUI SE BAÑABA ARTEMISA CUANDO ACTEON LA VIO SIN QUERER.", "EL AGUA SIGUE SALIENDO FRIA. QUIEN TENGA ESTA FUENTE PUEDE PLANTAR UN EJERCITO EN LA LLANURA.");
            See("demeter", "EL TEMPLO DE DEMETER", Loc("demeter", 4f, 14f, 200f), true, "\"LA MADRE BUSCA A LA HIJA. DEJA ALGO DE GRANO.\"", "DICEN QUE QUIEN PELEA CERCA DE ESTE TEMPLO NUNCA CAE DENTRO DEL RECINTO.");
            See("plataea", "EL TROFEO DE MARATON", Loc("plataea", -15f, -9.6f), false, "\"MIL PLATEOS FUERON A MARATON CUANDO NADIE MAS FUE.\"", "DEBAJO, MUY ABAJO, HAY NOMBRES. LOS DE ARRIBA ESTAN GASTADOS DE TANTO TOCARLOS.");
            See("hysiae", "EL POZO DE APOLO", Loc("hysiae", 9f, 4.6f), false, "EN HISIAS DICEN QUE QUIEN BEBE DE ESTE POZO DICE LO QUE VA A PASAR.", "TE OYES HABLAR: \"UN CABALLO BLANCO BAJA DE LA MONTAÑA, Y NO TRAE A NADIE ENCIMA\".");
            See("actaeon", "LA PEÑA DE ACTEON", Loc("actaeon", 5.4f, -1.6f), false, "\"ACTEON DURMIO EN ESTA PEÑA.\"", "VIO LO QUE NO DEBIA Y SUS PROPIOS PERROS LO DESPEDAZARON. SABIAN SU NOMBRE. LE LADRARON IGUAL.");
            See("halt", "EL MONTON DE PIEDRAS", Loc("halt", -10f, 6f), false, "CADA CARRETERO DEJA UNA PIEDRA PARA QUE HERMES LO DEJE BAJAR.", "DEJAS LA TUYA. ENCIMA DE TODAS, LA MAS NUEVA.");
            See("folds", "LA PIEDRA DEL NIÑO", Loc("folds", -1f, -4f), true, "UN PASTOR DE AQUI RECIBIO A UN NIÑO DE TEBAS CON LOS PIES ATADOS, PARA QUE LO DEJARA MORIR.", "NO PUDO. LO REGALO. EL NIÑO SE LLAMABA EDIPO. A VECES LA COMPASION TAMBIEN SALE CARA.");
            See("nymphs", "LA CUEVA DE LAS NINFAS", Loc("nymphs", 1.6f, -3.4f, 150f), false, "LAS NINFAS ESFRAGITIDAS. ANTES HABLABAN POR BOCA DE LOS DE ESTA MONTAÑA.", "HAY CUENTAS, CABALLITOS DE BARRO, UNA COPA DE PLATA. NADIE HA TOCADO NADA EN CIEN AÑOS.");
            See("zeus", "LAS NOVIAS DE ROBLE", Loc("zeus", 0f, -8f), false, "HERA SE FUE ENFADADA A ESTA CUMBRE. ZEUS VISTIO DE NOVIA UN TRONCO Y ANUNCIO SU BODA.", "ELLA LLEGO CORRIENDO, LE ARRANCO EL VELO... Y SE ECHO A REIR. DESDE ENTONCES QUEMAN CATORCE NOVIAS AQUI ARRIBA.");
            See("meadow", "EL PRADO ALTO", Loc("meadow", 12f, -15.6f), false, "PENTEO, REY DE TEBAS, SUBIO A ESPIAR A LAS BACANTES DESDE UN ABETO.", "SU MADRE LO TOMO POR UN LEON. NO CRECE UN SOLO ARBOL EN MEDIO DE ESTE PRADO.");
            See("heads", "LAS CABEZAS DE ROBLE", Loc("heads", 4.8f, 0f), false, "LOS TEBANOS LAS LLAMAN LAS TRES CABEZAS. LOS ATENIENSES, LAS CABEZAS DE ROBLE.", "TODOS LOS QUE CRUZAN LES TOCAN LA BARBA. ESTA LISA COMO UNA MONEDA.");
            See("eleutherae", "ELEUTERAS", Loc("eleutherae", -13f, -4f), true, "\"AQUI NACIO DIONISO.\" OTROS TRES PUEBLOS DICEN LO MISMO.", "LA FORTALEZA LA HICIERON PARA QUE NADIE PASARA. HOY NO QUEDA NADIE PARA CERRAR LA PUERTA.");
            foreach (var s0 in sights)
            {
                var s = s0; if (s.Stone) Stele(s.At, 0f);
                Put3("see_" + s.Id, s.At, 2.6f, () => "MIRAR: " + s.Name, () => !Has("see_" + s.Id), () => StartCoroutine(Look(s)));
            }
            // bread left behind
            void Loaf(string place, Vector3 at, string what) { string f = "bread_" + place; if (!Has(f)) ModelProps.Spawn(props, "crates_sacks", at, 0.7f, 30f); Put3(f, at, 2.4f, () => "RECOGER " + what + "  (+" + Bread[f] + " RACIONES)", () => !Has(f), () => StartCoroutine(TakeBread(f, what))); }
            Loaf("farm", Loc("farm", -3f, 1f), "EL GRANO"); Loaf("hysiae", Loc("hysiae", 12f, -12f), "LAS HABAS SECAS"); Loaf("folds", Loc("folds", 4.6f, -10f), "LOS QUESOS"); Loaf("eleutherae", Loc("eleutherae", 7f, -5f), "LA GALLETA DE LA GUARNICION");
            // the chests the places have
            foreach (var t0 in Chapter1Places.Things) if (t0.Kind == "chest") { var t = t0; Put3("chest_" + t.Where, t.Pos + t.Front * 0.6f, 1.9f, () => "ABRIR EL COFRE", () => true, () => OpenChest(t)); }
            Put3("nymph_cup", Loc("nymphs", -1.6f, -3.6f, 150f), 2f, () => "LA COPA DE PLATA", () => Has("see_nymphs") && !Has("nymph_gift") && !Has("nymph_theft"), CupMenu);
            Put3("horses", Loc("horsecamp", 0f, -24f), 5f, () => "SOLTAR LOS CABALLOS", () => !Has("evac") && !Has("horses_loose"), () => StartCoroutine(LooseHorses()));
            // to use: water, altars, fires, benches
            void Water(string id, Vector3 c, float r) => Put3("water_" + id, c, r + 1.1f, () => "BEBER", () => true, () => Drink(c));
            Water("farm", Loc("farm", 2f, -4f), 1.5f); Water("spring", Loc("spring", 0f, 0f), 2.7f); Water("plataea", Loc("plataea", -11f, 9f), 1.5f); Water("hysiae", Loc("hysiae", 9f, 7f), 1.5f); Water("actaeon", Loc("actaeon", 0f, 5f), 2.3f); Water("meadow", Loc("meadow", 22f, 12f), 1.8f); Water("eleutherae", Loc("eleutherae", -6f, 12f), 1.5f);
            void Altar(string id, Vector3 c, float r) => Put3("pray_" + id, c, r, () => "REZAR", () => true, () => Pray(id, c));
            Altar("plataea", Loc("plataea", 13f, -14f), 2.8f); Altar("demeter", Loc("demeter", 0f, 13f, 200f), 2.6f); Altar("nymphs", Loc("nymphs", 0f, -4.8f, 150f), 2.2f); Altar("zeus", Loc("zeus", 0f, 0f), 9.5f);
            void Hearth(string id, Vector3 c) => Put3("fire_" + id, c, 2.6f, () => "SENTARSE JUNTO AL FUEGO", () => true, () => Rest3(Fighter.ActSitGround, c));
            Hearth("halt", Loc("halt", 0f, 8f)); Hearth("meadow", Loc("meadow", -14f, 14f)); Hearth("eleutherae", Loc("eleutherae", -4f, -8f)); Hearth("folds", Loc("folds", 8f, -5f)); Hearth("charcoal", Loc("charcoal", 3f, -4f));
            foreach (var t0 in Chapter1Places.Things) if (t0.Kind == "bench") { var t = t0; Put3("bench_" + t.Where, t.Pos, 1.7f, () => "SENTARSE EN EL BANCO", () => true, () => Bench3(t)); }
            if (Has("horses_loose")) foreach (var h in CampHorses(false)) { if (h.Blocker != null) Destroy(h.Blocker.gameObject); Destroy(h.gameObject); }
            Neighbours();
            Debug.Log($"[CH3] life: {folk.Count} people about, {LifeThings.Count} things to do, {sights.Count} stories");
        }
        void Stele(Vector3 at, float yaw)
        {
            var m = PS2Materials.Get("stone", PS2Textures.Stone, Color.white); var t = new GameObject("Stele").transform; t.SetParent(props, false); t.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            PS2Spawn.Box(t, "Foot", new Vector3(1.1f, 0.4f, 0.7f), new Vector3(0f, 0.1f, 0.5f), m); PS2Spawn.Box(t, "Slab", new Vector3(0.8f, 1.7f, 0.26f), new Vector3(0f, 1f, 0.5f), m); PS2Spawn.Box(t, "Top", new Vector3(0.95f, 0.2f, 0.36f), new Vector3(0f, 1.92f, 0.5f), m);
        }

        IEnumerator Look(Sight s)
        {
            talking = true; player.Move(Vector3.zero); foreach (var line in s.Says) yield return Say(s.Name, line); Hush(); talking = false;
            Learn("see_" + s.Id); Experience.Gain(15, s.Name); int n = SightsSeen;
            if (n == sights.Count) { Experience.Gain(150, "las historias del Citeron"); if (Has("evac")) Cheer(5f, "all the stories"); Done("TODAS LAS HISTORIAS DEL CITERON", "SE LAS CONTARAS A LOS NIÑOS POR EL CAMINO"); }
            else { hud?.ShowMessage("HISTORIAS DEL CITERON: " + n + " DE " + sights.Count, 2.5f); Quietly(); }
        }
        /// <summary>Saved without a word, if one can save now.</summary>
        void Quietly() { if (!Leads) { Save(); return; } if (Has("set_out") && !D.Down && !Fighting && !readying && !AtCamp && !(Cavalry != null && Cavalry.Chasing)) Save(); }
        IEnumerator TakeBread(string fact, string what)
        {
            yield return Kneel(1.6f); Earn(fact); hud?.ShowMessage(what + ": +" + Bread[fact] + " RACIONES" + (Has("evac") ? "  (HAY " + Food + ")" : " PARA EL CAMINO. LAS CARGAN LOS TUYOS"), 3.5f); Quietly();
        }
        void OpenChest(Ch1Thing t)
        {
            if (!t.Open) { t.Open = true; if (t.Lid != null) t.Lid.localRotation = Quaternion.Euler(-105f, 0f, 0f); Gladiator.Audio.AudioManager.At3D("door_open", t.Pos, 0.7f); }
            Chapter1Things.ShowChest(t, null, player, hud); StartCoroutine(Shut());
            IEnumerator Shut() { while (ChoiceMenu.Instance != null && ChoiceMenu.Instance.IsOpen) yield return null; Quietly(); }
        }
        void CupMenu() => ChoiceMenu.Ensure().Open("LAS NINFAS DEL CITERON", new List<ChoiceMenu.Option>
        {
            new ChoiceMenu.Option { Label = "DEJAR UNA OFRENDA  (5 DRACMAS)", Blurb = Chapter1Loot.Drachmas >= 5 ? "Por los que suben de noche." : "No te queda ni eso.", Enabled = Chapter1Loot.Drachmas >= 5, OnChoose = () => { Chapter1Loot.Drachmas -= 5; Earn("nymph_gift"); hud?.ShowMessage("LAS MONEDAS SUENAN EN LA PIEDRA. LOS TUYOS BAJAN LA CABEZA", 3.5f); Quietly(); } },
            new ChoiceMenu.Option { Label = "LLEVARTE LA COPA", Blurb = "Vale veinticinco dracmas. Los tuyos te estan mirando.", OnChoose = () => { Chapter1Loot.Drachmas += 25; Earn("nymph_theft"); hud?.ShowMessage("+25 DRACMAS. NADIE DICE NADA, PERO LO CONTARAN EN LA COLUMNA", 3.5f); Quietly(); } },
            new ChoiceMenu.Option { Label = "DEJARLO TODO COMO ESTA", Blurb = "", OnChoose = () => { } },
        }, null, "UNA COPA DE PLATA, ENTRE JUGUETES DE BARRO.");

        // ------------------------------------------------------------------ to sit, to drink, to pray
        /// <summary>The clip of sitting on the ground holds the body a little over it (lower, and the feet go in).</summary>
        const float SitDrop = 0.07f;
        bool resting; float restT, restGot, drankAt = -99f;
        bool Rest3(int kind, Vector3 c)
        {
            Vector3 off = player.transform.position - c; off.y = 0f; if (off.sqrMagnitude < 0.01f) off = Vector3.back; off.Normalize(); Vector3 at = c + off * 1.6f; at.y = Chapter3Land.HeightAt(at.x, at.z);
            return Settle(player.TryActivityAt(kind, new Pose(at + Vector3.down * SitDrop, Quaternion.LookRotation(-off)), at));
        }
        void Bench3(Ch1Thing t) => Settle(player.TryActivityAt(Fighter.ActChair, t.Seat, t.Stand));
        bool Settle(bool ok) { if (!ok) { hud?.ShowMessage("AHORA NO", 1.2f); return false; } resting = true; restT = Time.time; restGot = 0f; return true; }
        bool Here(int kind, Vector3 c)
        {
            Vector3 d = c - player.transform.position; d.y = 0f; Vector3 p = player.transform.position; bool ok = player.TryActivityAt(kind, new Pose(p, Quaternion.LookRotation(d.sqrMagnitude > 0.01f ? d.normalized : player.transform.forward)), p);
            if (!ok) hud?.ShowMessage("AHORA NO", 1.2f); return ok;
        }
        void Drink(Vector3 c)
        {
            if (!Here(Fighter.ActDrink, c)) return; if (Time.time - drankAt < 30f) { hud?.ShowMessage("YA NO TIENES SED", 1.8f); return; }
            drankAt = Time.time; float h = player.Health.Max * 0.15f; player.Health.Heal(h); hud?.ShowMessage("AGUA FRIA  (+" + Mathf.RoundToInt(h) + " VIDA)", 2.5f);
        }
        void Pray(string id, Vector3 c)
        {
            if (!Here(Fighter.ActPray, c)) return; bool first = !Has("pray_" + id); Earn("pray_" + id);
            hud?.ShowMessage(!first ? "REZAS EN SILENCIO" : id == "demeter" ? "PIDES PAN PARA EL CAMINO. LOS TUYOS REZAN CONTIGO" : id == "nymphs" ? "PIDES QUE LA MONTAÑA OS DEJE PASAR" : id == "zeus" ? "PIDES A ZEUS CITERONIO UN DIA MAS. SOLO UNO" : "PIDES POR LOS QUE SE VAN. LOS PLATEOS LO HAN VISTO", 3f); if (first) Quietly();
        }

        // ------------------------------------------------------------------ every frame
        int foundWas = -1; float lifeT;
        Fighter GoatWith { get { if (goatHeld) return player; foreach (var r in Others3()) if (Tells(r, 1) == "goat") return r.Fighter; return null; } }
        void LifeStep(float dt)
        {
            if (resting) { if (!player.InActivity) resting = false; else if (Time.time - restT > 2f && restGot < player.Health.Max * 0.35f && player.Health.Current < player.Health.Max) { float h = player.Health.Max * 0.01f * dt; player.Health.Heal(h); restGot += h; } }
            FolkStep(dt); GoatStep(dt);
            if (!Has("evac"))
            {
                if (nest != null && nest.Id == "horses") NestStep(dt);
                if ((lifeT -= dt) <= 0f)
                {
                    lifeT = 0.5f; float d = NearestOf(Loc("horsecamp", 0f, 0f));
                    if (Leads && nest == null && d < 130f && !Has("camp_won") && !Has("horses_loose")) NestMake("horses", Loc("horsecamp", 0f, 0f), FillHorses); else if (nest != null && nest.Id == "horses" && !nest.Awake && d > 170f) NestClear();
                }
            }
            if (foundWas < 0) foundWas = D.Found.Count;
            else if (D.Found.Count > foundWas) { foundWas = D.Found.Count; if (foundWas == 10) Experience.Gain(100, "diez lugares del Citeron"); else if (foundWas == G3.Places.Length) Experience.Gain(300, "todos los lugares del Citeron"); }
        }
        void LifeWhat(Vector3 p, ref string want, ref System.Action act)
        {
            if (NearFight || AtCamp || player.Mounted != null || Chased) return;
            if (player.InActivity) { if (!player.ActivityLeaving) { want = "LEVANTARSE"; act = () => player.StopActivity(); } return; }
            if (hera != null) { if (Column.Wagon != null && Flat(p - Column.Wagon.position) < 4.2f) { want = "DEJAR A HERA EN EL CARRO"; act = HeraIn; } return; }
            float bd = 1e9f; Folk who = null; foreach (var f in folk) if (f.F != null && f.F.gameObject.activeSelf) { float d = Flat(f.F.transform.position - p); if (d < 2.4f && d < bd) { bd = d; who = f; } }
            if (goat != null && GoatWith == null && !Has("goat_home") && Flat(goat.transform.position - p) < 2.6f && Has("goat_ask")) { want = "COGER A NIEVE"; act = () => { goatHeld = true; hud?.ShowMessage("NIEVE TE SIGUE. LLEVASELA A MIRTO", 3f); }; return; }
            if (who != null) { var f = who; want = "HABLAR CON " + f.Name.ToUpperInvariant(); act = () => StartCoroutine(TalkTo(f)); return; }
            foreach (var t in LifeThings) { float d = Flat(t.At - p) / t.Reach; if (d < 1f && d < bd && Mathf.Abs(t.At.y - p.y) < 4f && t.On()) { bd = d; want = t.Label(); act = t.Act; } }
        }
        bool LifeTarget(out Vector3 at, out string name)
        {
            at = Vector3.zero; name = null;
            if (hera != null && Column.Wagon != null) { at = Column.Wagon.position; name = "EL CARRO"; return true; }
            if (goatHeld && !Has("goat_home")) { at = girlAt; name = "MIRTO"; return true; }
            return false;
        }
        void LifeQuests(System.Action<string, string> Q)
        {
            if (!Has("evac"))
            {
                if (Has("goat_ask") && !Has("goat_home")) Q("La cabra de Mirto", "Se llama Nieve y se asusto con los cuernos. Mirto cree que se escondio detras del templo de Hera.");
                if (Has("hera_ask") && !Has("hera_in")) Q("La imagen de Hera", "La sacerdotisa pide que alguien lleve la talla al carro de la plaza.");
                if (D.Found.Contains("horsecamp") && !Has("horses_loose")) Q("Los caballos persas", "Estan atados al este de la llanura, con cuatro guardias. Si se sueltan, Artembares subira al paso con menos jinetes. Agachado tardan mas en verte.");
                if (Has("plataea_met") && !Has("hys_in") && D.Found.Contains("hysiae")) Q("Los de Hisias", "Al pie de la montaña queda una familia. Nadie les ha dicho que Platea se va.");
            }
            Q("El Citeron", "Lugares: " + D.Found.Count + " de " + G3.Places.Length + ". Historias: " + SightsSeen + " de " + sights.Count + ". Si te apartas, la columna te espera.");
        }

        // ------------------------------------------------------------------ the neighbours
        class Folk
        {
            public string Name; public int Seed, Act = -1; public Vector3 At, Face; public bool Woman, Old, Spear, Stay; public string[] Before, After; public System.Func<IEnumerator> Own;
            public Fighter F; public List<Vector3> Path; public float S, Dir = 1f, Pause, Side, Try; public Transform Pack; public int Said;
        }
        readonly List<Folk> folk = new List<Folk>(); Vector3 girlAt, heraAt; Transform heraProp, hera; GameObject goat; AnimalLife goatLife; bool goatHeld;
        public int FolkSeen { get { int n = 0; foreach (var f in folk) if (f.F != null && f.F.gameObject.activeSelf) n++; return n; } }
        public Fighter FolkOf(string name) => folk.Find(f => f.Name == name)?.F; public GameObject GoatNow => goat;
        /// <summary>For the tests: how far the walkers have gone from the square.</summary>
        public string Walkers { get { var l = new List<string>(); foreach (var f in folk) if (f.Path != null && f.F != null) l.Add(Flat(f.F.transform.position - square).ToString("0")); return string.Join(",", l); } }

        Folk One(string name, int seed, Vector3 at, Vector3 look, int act, bool woman, string[] before, string[] after = null)
        { Vector3 f = look - at; f.y = 0f; var o = new Folk { Name = name, Seed = seed, At = at, Face = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward, Act = act, Woman = woman, Before = before, After = after ?? before }; folk.Add(o); return o; }
        void Neighbours()
        {
            Vector3 L(float x, float z) => Clear(Loc("plataea", x, z)); string[] T(params string[] s) => s;
            if (!Has("evac"))
            {
                // the errands
                Vector3 sm = L(20f, -9f); var smith = One("Damaso el herrero", 5010, sm, square, Fighter.ActHammer, false, T("NO PARO POR NADIE. ESTE HIERRO NO SE LO QUEDA UN PERSA.")); smith.Own = Smith;
                girlAt = L(-25f, -21f); var girl = One("Mirto", 5017, girlAt, square, -1, true, T("NIEVE ES MAS LISTA QUE MI HERMANO. MI HERMANO SE PERDIO EN EL PORTICO.")); girl.Own = Girl;
                heraAt = L(-41f, 14f); var pr = One("Climene, sacerdotisa de Hera", 5023, L(-39f, 16f), square, -1, true, T("LA DIOSA NO CABE EN UN CARRO. PERO SU MADERA SI.")); pr.Own = Priestess;
                if (!Has("hera_in")) { heraProp = HeraMade(props); heraProp.position = heraAt; heraProp.rotation = Quaternion.LookRotation(Vector3.right); }
                if (!Has("goat_home")) { Vector3 g = Clear(Loc("plataea", -83f, 5f)); goat = ModelProps.Spawn(props, "goat", g, 0.8f, 90f, new Color(1f, 1f, 1f)); if (goat != null) goatLife = AnimalLife.Add(goat, "goat", AnimalLife.Kind.Mount); }
                // about the square
                Vector3 well = Loc("plataea", -11f, 9f), altar = Loc("plataea", 13f, -14f);
                One("Filira", 5031, well + Vector3.back * 2.1f, well, Fighter.ActDrink, true, T("EL POZO NO SE PUEDE CARGAR EN UN CARRO. HE LLENADO TODO LO QUE TENIA TAPA."), T("¿ES VERDAD QUE ARRIBA HAY FUENTES? ME LO DIJO MI ABUELA, Y MENTIA MUCHO."));
                One("Gorgo la aguadora", 5038, well + Vector3.right * 2.2f, well, -1, true, T("SI LOS PERSAS TIENEN SED, QUE BEBAN DEL ASOPO. YO A ESTE POZO LE ECHO PIEDRAS."));
                One("Polixo", 5044, altar + Vector3.back * 2.2f, altar, Fighter.ActPray, true, T("ZEUS LIBERTADOR. ESE NOMBRE SE LO PUSIMOS NOSOTROS. A VER SI SE ACUERDA."));
                One("Carias", 5052, altar + Vector3.left * 2.4f, altar, Fighter.ActPray, false, T("REZO POR LA CASA. A MI YA ME DEFIENDO YO."));
                Vector3 porch = Loc("plataea", -24f, 33f);
                One("Estilbon", 5059, L(-27f, 31f), porch + Vector3.back * 6f, Fighter.ActSitGround, false, T("DICEN QUE EN MEGARA EL PAN ES NEGRO. BUENO. NEGRO TAMBIEN SE COME."), T("YA HE ATADO MIS COSAS. CABEN EN UN PAÑUELO. SESENTA AÑOS EN UN PAÑUELO.")).Old = true;
                One("Baucis", 5066, L(-23.5f, 31f), porch + Vector3.back * 6f, Fighter.ActSitGround, true, T("ESTILBON NO HA SALIDO DE LA MURALLA EN SU VIDA. LO LLEVO YO DE LA MANO."));
                Vector3 pa = L(8f, -10f); One("Nicias", 5073, pa, pa + Vector3.right, -1, false, T("¿ESPARTANOS? PUES LLEGAIS TARDE A LAS TERMOPILAS Y PRONTO AL INCENDIO."), T("SI ARIMNESTO DICE QUE NOS VAMOS, NOS VAMOS. EN MARATON TAMPOCO SE EQUIVOCO."));
                One("Dexipo", 5080, pa + Vector3.right * 1.7f, pa, -1, false, T("LOS CABALLOS PERSAS ESTAN ATADOS AL ESTE, PASADA LA GRANJA. CUATRO GUARDIAS Y MUCHO VINO. YO ESO LO DIGO Y LO DEJO AHI."));
                One("Simo el carretero", 5087, L(18.5f, 9f), Loc("plataea", 16f, 6f), Fighter.ActHammer, false, T("ESTA RUEDA NO LLEGA A MEGARA. PERO SI LLEGA A LA PRIMERA CURVA, YA ES CUESTA ABAJO PARA OTRO."), T("SI SUBIS POR EL SENDERO DE LOS PASTORES, OLVIDAOS DEL CARRO. LO DIGO CON DOLOR."));
                // the guards inside the gates, and those who come and go by the streets
                foreach (var (road, name, seed) in new[] { ("plataea", "Guardia de la puerta norte", 5094), ("oldroad", "Guardia de la puerta este", 5101), ("shepherds", "Guardia de la puerta sur", 5108), ("westford", "Guardia de la puerta oeste", 5115) })
                {
                    var way = Street(road, 12f, 108f); if (way.Count < 2) continue; Vector3 a = way[way.Count - 1], d = (a - way[way.Count - 2]).normalized, at = Clear(a + Vector3.Cross(Vector3.up, d) * 4.6f);
                    One(name, seed, at, at + d, -1, false, T("DESDE AQUI SE VE EL POLVO. TODAVIA ESTAN LEJOS. TODAVIA."), T("CUANDO SALGA EL ULTIMO CARRO CIERRO LA PUERTA. LA COSTUMBRE.")).Spear = true;
                }
                int w = 0; foreach (var road in new[] { "plataea", "shepherds", "westford" }) for (int k = 0; k < 2; k++, w++)
                {
                    var way = Street(road, 24f, 88f); if (way.Count < 2) continue; string[] n = { "Lisis", "Praxila", "Menon", "Eunice", "Corebo", "Teano" };
                    var f = One(n[w], 5122 + w * 7, way[0], way[1], -1, w % 2 == 1, T("PERDONA, PESA. HABLA MIENTRAS ANDO.", "TODAVIA ME QUEDAN DOS VIAJES. EL TELAR NO CABE. EL TELAR SE QUEDA."), T("¿ES VERDAD QUE NOS LLEVAIS A TODOS? A TODOS TODOS.", "HE CERRADO CON LLAVE. NO SE PARA QUE.")); f.Path = way; f.Side = k == 0 ? 2.3f : -2.3f; f.S = k * 30f; f.Dir = k == 0 ? 1f : -1f;
                }
                if (!Has("hys_in"))
                {
                    Vector3 h = Clear(Loc("hysiae", -7f, 6f)); var ni = One("Nicandro de Hisias", 4930, h, Loc("hysiae", 0f, 0f), Fighter.ActSitGround, false, T("")); ni.Own = Hysians;
                    One("Doris de Hisias", 4937, Clear(h + new Vector3(3.2f, 0f, -0.8f)), Loc("hysiae", 0f, 0f), -1, true, T("YO YA LE HE DICHO QUE NOS VAMOS. PERO EL ESPERA A QUE SE LO DIGA ALGUIEN CON ESPADA."));
                }
            }
            // up on the mountain they stay
            One("Tirsis el pastor", 5164, Clear(Loc("folds", 6f, -7f)), Loc("folds", 8f, -5f), Fighter.ActSitGround, false, T("LOS QUESOS DE LA CHOZA LLEVALOS. YO CON LAS CABRAS TENGO.", "ARRIBA, EN LA CORNISA, HAY UNA CUEVA CON JUGUETES. NO TOQUES NADA, O TOCALO, PERO NO DUERMAS LUEGO AQUI.")).Stay = true;
            One("Frinico, el ultimo de Eleuteras", 5171, Clear(Loc("eleutherae", -6f, -9f)), Loc("eleutherae", -4f, -8f), Fighter.ActSitGround, false, T("ERAMOS CUARENTA. SE FUERON A LOS BARCOS CON TEMISTOCLES. ALGUIEN TENIA QUE APAGAR EL FUEGO.", "EN EL COFRE QUEDA LO DEL CAPITAN. NO VA A VOLVER A POR ELLO.")).Stay = true;
        }
        /// <summary>A road from the square outwards, between those distances.</summary>
        List<Vector3> Street(string id, float from, float to)
        {
            var l = new List<Vector3>(); foreach (var r in G3.Roads) if (r.Id == id) foreach (var q in Chapter1Gen.Line(r.Pts)) { Vector3 p = Chapter3Land.At(q[0], q[1]); float d = Flat(p - square); if (d >= from && d <= to) l.Add(p); }
            l.Sort((a, b) => Flat(a - square).CompareTo(Flat(b - square))); return l;
        }

        void FolkStep(float dt)
        {
            Vector3 me = player.transform.position; bool made = false;
            foreach (var f in folk)
            {
                Vector3 at = f.F != null ? f.F.transform.position : f.At; float far = Flat(at - me);
                if (f.F == null)
                {
                    if (made || far > 150f) continue; made = true; Chapter3Land.Instance.Prepare(f.At); // (one a frame)
                    f.F = Chapter3Column.Person(f.Name, f.Seed, f.At, f.Woman, player.TeamId, f.Old); Chapter3Director.Put(f.F, f.At + Vector3.up * 0.15f); f.F.SetFacing(f.Face); f.F.transform.rotation = Quaternion.LookRotation(f.Face);
                    if (f.Name == "Mirto") f.F.transform.localScale = Vector3.one * 0.72f;
                    if (f.Spear) { f.F.Equip(WeaponFactory.Create(WeaponLibrary.Dory)); Portraits.Tag(f.F, "Hoplita"); }
                    if (f.Path != null) { var g = PS2Spawn.Box(f.F.transform, "Bundle", new Vector3(0.5f, 0.4f, 0.32f), Vector3.zero, PS2Materials.Get("ch3_sack", PS2Textures.Sand, new Color(0.72f, 0.6f, 0.42f))); foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c); g.transform.localPosition = new Vector3(0f, 1.4f, -0.3f); f.Pack = g.transform; }
                    continue;
                }
                bool on = far < 165f || f.F.gameObject.activeSelf && far < 185f; if (f.F.gameObject.activeSelf != on) f.F.gameObject.SetActive(on); if (!on) continue;
                if (f.Path != null) { Carry(f, dt, far); continue; }
                f.F.Move(Vector3.zero); if (f.Act < 0) { if (far < 6f && !f.Spear) f.F.SetFacing(me - at); else f.F.SetFacing(f.Face); } else if (!f.F.InActivity && (f.Try -= dt) <= 0f) { f.Try = 1.5f; f.F.SetFacing(f.Face); if (f.Act == Fighter.ActSitGround) f.F.TryActivityAt(f.Act, new Pose(at + Vector3.down * SitDrop, Quaternion.LookRotation(f.Face)), at); else f.F.TryActivity(f.Act); }
            }
        }
        /// <summary>To the square with a bundle on the back, and out again for another.</summary>
        void Carry(Folk f, float dt, float far)
        {
            f.F.WalkMode = true; if (f.Pack != null) f.Pack.gameObject.SetActive(f.Dir < 0f);
            if (talking && far < 4f || (f.Pause -= dt) > 0f) { f.F.Move(Vector3.zero); return; }
            int k = Mathf.Clamp(Mathf.RoundToInt(f.S), 0, f.Path.Count - 1); int nk = Mathf.Clamp(k + 1, 0, f.Path.Count - 1), pk = Mathf.Max(0, nk - 1); Vector3 dir = f.Path[nk] - f.Path[pk]; dir.y = 0f; dir.Normalize();
            Vector3 goal = f.Path[k] + Vector3.Cross(Vector3.up, dir) * f.Side, to = goal - f.F.transform.position; to.y = 0f;
            if (to.magnitude < 1.4f)
            {
                f.Try = 0f; f.S = k + f.Dir; if (f.S < 0f || f.S > f.Path.Count - 1) { f.Dir = -f.Dir; f.S = Mathf.Clamp(f.S, 0f, f.Path.Count - 1); f.Pause = 4f + f.Seed % 4; } return;
            }
            if ((f.Try += dt) > 14f) { f.Try = 0f; f.Dir = -f.Dir; f.S = Mathf.Clamp(k + f.Dir, 0f, f.Path.Count - 1); } // (something in the way)
            f.F.Move(to.normalized); f.F.SetFacing(to);
        }
        IEnumerator TalkTo(Folk f)
        {
            if (f.Own != null) { yield return f.Own(); yield break; }
            yield return Chat(f);
        }
        IEnumerator Chat(Folk f)
        {
            talking = true; var l = Has("plataea_met") ? f.After : f.Before; yield return Say(f.Name.ToUpperInvariant(), l[f.Said++ % l.Length]); Hush(); talking = false;
        }
        /// <summary>The column goes: nobody is left in the streets.</summary>
        void LifeEnd()
        {
            for (int i = folk.Count - 1; i >= 0; i--) if (!folk[i].Stay) { if (folk[i].F != null) Destroy(folk[i].F.gameObject); folk.RemoveAt(i); }
            if (goat != null) Destroy(goat); if (heraProp != null) Destroy(heraProp.gameObject); if (hera != null) Destroy(hera.gameObject); hera = null; goatHeld = false; if (nest != null && nest.Id == "horses") { NestClear(); Fighting = false; }
        }

        // ------------------------------------------------------------------ the errands
        IEnumerator Smith()
        {
            var me = folk.Find(q => q.Own == (System.Func<IEnumerator>)Smith) ?? folk[0]; if (Has("smith_done") || !Has("plataea_met")) { yield return Chat(me); yield break; }
            talking = true; yield return Say("DAMASO EL HERRERO", "ME QUEDA CARBON PARA UNA COSA. UNA. DIME QUE OS HACE FALTA AHI ARRIBA."); Hush(); talking = false;
            ChoiceMenu.Ensure().Open("DAMASO EL HERRERO", new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = "LANZAS PARA LOS QUE QUIERAN PELEAR", Blurb = "Dos plateos mas estaran contigo si hay que aguantar el paso.", OnChoose = () => Forge("smith_spears", "MI HIJO COGERA UNA. NO ME LO HA DICHO, PERO LO SE.") },
                new ChoiceMenu.Option { Label = "REFUERZA EL CARRO", Blurb = "Llantas y ejes nuevos: la columna ira mas deprisa. (Por el sendero de los pastores no hay carro.)", OnChoose = () => Forge("smith_cart", "ESE CARRO VA A LLEGAR A MEGARA AUNQUE NO LLEGUE LA MULA.") },
                new ChoiceMenu.Option { Label = "DEJAME PENSARLO", Blurb = "", OnChoose = () => { } },
            }, null, "CARBON PARA UNA COSA.");
        }
        void Forge(string what, string line) { Learn(what); Learn("smith_done"); StartCoroutine(Go()); IEnumerator Go() { talking = true; yield return Say("DAMASO EL HERRERO", line); Hush(); talking = false; Done(what == "smith_spears" ? "LANZAS PARA LA COLUMNA" : "EL CARRO, REFORZADO", "DAMASO GASTA SU ULTIMO CARBON"); } }
        IEnumerator Girl()
        {
            talking = true;
            if (Has("goat_home")) yield return Say("MIRTO", "NIEVE DICE QUE VA DELANTE CONTIGO. LO HA DICHO ELLA.");
            else if (goatHeld)
            {
                yield return Say("MIRTO", "¡NIEVE! ¡TONTA! ...NO LLORABA, ERA EL POLVO."); Hush(); talking = false; Earn("goat_home"); goatHeld = false; Pay(0, 40, "la cabra de Mirto"); Done("NIEVE HA VUELTO", "LA COLUMNA TENDRA LECHE  (+" + Bread["goat_home"] + " RACIONES)"); yield break;
            }
            else { yield return Say("MIRTO", "MI PADRE DICE QUE NOS VAMOS, PERO NIEVE NO ESTA. ES UNA CABRA. SE ASUSTO CON LOS CUERNOS."); yield return Say("MIRTO", "SIEMPRE SE ESCONDE DETRAS DEL TEMPLO DE HERA. A MI NO ME DEJAN IR. ¿VAS TU?"); Learn("goat_ask"); }
            Hush(); talking = false;
        }
        IEnumerator Priestess()
        {
            talking = true;
            if (Has("hera_in")) { yield return Say("CLIMENE", "VA ENTRE LOS SACOS DE TRIGO. HA ESTADO EN SITIOS PEORES: UNA VEZ LA QUISO QUEMAR SU MARIDO."); Hush(); talking = false; yield break; }
            yield return Say("CLIMENE", "EL TEMPLO ARDERA, YA LO SE. PERO ELLA NO. LA TALLO UN PLATEO CUANDO TEBAS ERA UN PRADO."); yield return Say("CLIMENE", "YO NO PUEDO CON ELLA. LLEVALA AL CARRO. CON CUIDADO, QUE ES RENCOROSA."); Hush(); Learn("hera_ask"); talking = false;
            if (heraProp != null && !heraProp.gameObject.activeSelf) { hud?.ShowMessage("TU COMPAÑERO YA LA LLEVA AL CARRO", 2.5f); yield break; }
            if (carrying || heraProp == null) { hud?.ShowMessage("YA LLEVAS ALGO A CUESTAS", 2f); yield break; }
            hera = heraProp; heraProp = null; hera.SetParent(player.transform, false); OnBack(hera); hud?.ShowMessage("LLEVAS A HERA A CUESTAS. AL CARRO DE LA PLAZA", 3.5f);
        }
        static void OnBack(Transform hera) { hera.localScale = Vector3.one * 0.8f; hera.localPosition = new Vector3(0f, 0.8f, -0.34f); hera.localRotation = Quaternion.Euler(-8f, 180f, 0f); }
        void HeraIn() { Destroy(hera.gameObject); hera = null; Earn("hera_in"); Pay(0, 40, "la imagen de Hera"); Done("HERA VIENE CON VOSOTROS", "LOS QUE CARGAN EL CARRO SE HAN CALLADO UN MOMENTO"); }
        static Transform HeraMade(Transform parent)
        {
            var t = new GameObject("Hera").transform; t.SetParent(parent, false); var wood = PS2Materials.Get("ch3_hera", PS2Textures.Wood, new Color(0.5f, 0.33f, 0.18f)); var cloth = PS2Materials.Get("ch3_hera_veil", PS2Textures.Sand, new Color(0.86f, 0.8f, 0.66f));
            void B(Vector3 s, Vector3 p, Material m) { var g = PS2Spawn.Box(t, "Hera", s, p, m); foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c); }
            B(new Vector3(0.34f, 0.95f, 0.26f), new Vector3(0f, 0.48f, 0f), wood); B(new Vector3(0.24f, 0.28f, 0.22f), new Vector3(0f, 1.1f, 0f), wood); B(new Vector3(0.32f, 0.42f, 0.2f), new Vector3(0f, 1.08f, -0.06f), cloth); B(new Vector3(0.42f, 0.5f, 0.22f), new Vector3(0f, 0.55f, -0.06f), cloth); B(new Vector3(0.3f, 0.1f, 0.28f), new Vector3(0f, 1.3f, 0f), wood);
            foreach (float s in new[] { -1f, 1f }) B(new Vector3(0.05f, 0.04f, 0.02f), new Vector3(s * 0.06f, 1.13f, 0.115f), PS2Materials.Get("ch3_hera_eye", PS2Textures.Wood, new Color(0.08f, 0.06f, 0.05f)));
            return t;
        }
        void GoatStep(float dt)
        {
            var with = goat != null ? GoatWith : null; if (goat == null || Flat(goat.transform.position - player.transform.position) > 90f && with == null) return;
            Vector3 goal = with != null ? with.transform.position : Has("goat_home") ? girlAt : goat.transform.position, to = goal - goat.transform.position; to.y = 0f; float d = to.magnitude, sp = d < 1.9f ? 0f : Mathf.Clamp((d - 1.6f) * 2f, 0.8f, 6f);
            if (d > 40f && with != null) { goat.transform.position = goal - to.normalized * 3f; return; }
            if (sp > 0f) { Vector3 dir = to.normalized, p = goat.transform.position + dir * sp * dt; p.y = Chapter3Land.HeightAt(p.x, p.z); goat.transform.position = p; goat.transform.rotation = Quaternion.Slerp(goat.transform.rotation, Quaternion.LookRotation(-dir), 8f * dt); }
            if (goatLife != null) goatLife.Drive(sp, dt);
        }
        IEnumerator Hysians()
        {
            talking = true;
            if (Has("hys_in")) { yield return Say("NICANDRO DE HISIAS", "VE TU DELANTE. NOSOTROS CONOCEMOS EL CAMINO VIEJO."); Hush(); talking = false; yield break; }
            yield return Say("NICANDRO DE HISIAS", "HISIAS SON CUATRO CASAS Y UN POZO. LOS PERSAS NO SE MOLESTARAN... ¿VERDAD?");
            if (!Has("plataea_met")) { yield return Say("NICANDRO DE HISIAS", "SI ARIMNESTO DICE QUE HAY QUE IRSE, QUE LO DIGA. YO HAGO LO QUE HAGA PLATEA."); Hush(); talking = false; yield break; }
            yield return Say("NICANDRO DE HISIAS", "¿PLATEA ENTERA? ...DORIS, COGE A LOS NIÑOS. TENIAS RAZON. NO, NO HACE FALTA QUE LO REPITAS.");
            Hush(); talking = false; Earn("hys_in"); Grow(4); HysiansGo(); Done("LOS DE HISIAS SE UNEN", "CUATRO MAS.  LA COLUMNA: " + People);
        }

        void HysiansGo() { foreach (var f in folk) if (f.F != null && f.Name.EndsWith("Hisias")) Destroy(f.F.gameObject, 5f); folk.RemoveAll(f => f.Name.EndsWith("Hisias")); }

        // ------------------------------------------------------------------ the Persians' horses
        public int HorsesLeft => CampHorses(true).Count;
        List<HorseRide> CampHorses(bool all)
        {
            Vector3 c = Loc("horsecamp", 0f, 0f); var l = new List<HorseRide>(); foreach (var h in HorseRide.All) if (h != null && !h.Wagon && h.Rider == null && h.Owner == null && Flat(h.transform.position - c) < 48f) l.Add(h);
            l.Sort((a, b) => Flat(a.transform.position - c).CompareTo(Flat(b.transform.position - c))); if (!all && l.Count > 0) l.RemoveAt(0); return l; // (one is left, for who wants it)
        }
        void FillHorses(Nest n)
        {
            Vector3[] at = { Loc("horsecamp", -9f, -13f), Loc("horsecamp", 13f, -14f), Loc("horsecamp", 3f, 3.4f), Loc("horsecamp", -4f, 27f) }; Vector3[] face = { new Vector3(-0.4f, 0f, 1f), new Vector3(1f, 0f, -0.3f), new Vector3(-0.6f, 0f, 1f), new Vector3(1f, 0f, 0.4f) };
            for (int k = 0; k < 4; k++) { Vector3 p = Clear(at[k]); Chapter3Land.Instance.Prepare(p); NestMan(n, boot.SpawnPersian(p, 1, 740 + k), p, face[k], "Mozo de caballos persa"); }
        }
        IEnumerator LooseHorses()
        {
            D.Rest(player.transform.position); yield return Kneel(2.4f); if (D.Down || Has("horses_loose") || Has("evac")) yield break;
            Earn("horses_loose"); Pay(0, 120, "los caballos persas"); Stampede(player.transform.position);
            Banner("LOS CABALLOS SE DESBOCAN", "ARTEMBARES SUBIRA AL PASO CON MENOS JINETES", 4f); if (nest == null) Quietly();
        }
        void Stampede(Vector3 c)
        {
            var run = CampHorses(false); Gladiator.Audio.AudioManager.At3D("horse_neigh", c, 1f); Debug.Log($"[CH3] {run.Count} horses let loose");
            foreach (var h in run) StartCoroutine(Bolt(h, c)); if (nest != null && nest.Id == "horses" && !nest.Done) nest.Sus = 1.5f; // (they wake at the next step)
        }
        IEnumerator Bolt(HorseRide h, Vector3 from)
        {
            if (h == null) yield break; var go = h.gameObject; var life = h.Life != null ? h.Life : go.GetComponent<AnimalLife>(); if (h.Blocker != null) Destroy(h.Blocker.gameObject); h.enabled = false; if (life != null) life.SetRidden(true);
            Vector3 d = go.transform.position - from; d.y = 0f; Vector3 dir = Quaternion.Euler(0f, d.x * 1.5f, 0f) * Vector3.back; float sp = 0f; // (all of them north and away, spreading)
            for (float t = 0f; t < 11f && go != null; t += Time.deltaTime)
            {
                float dt = Time.deltaTime; sp = Mathf.MoveTowards(sp, 11f, 9f * dt); Vector3 p = go.transform.position + dir * sp * dt; p.y = Chapter3Land.HeightAt(p.x, p.z); go.transform.position = p;
                go.transform.rotation = Quaternion.Slerp(go.transform.rotation, Quaternion.LookRotation(-dir), 6f * dt); if (life != null) life.Drive(sp, dt); yield return null;
            }
            if (go != null) Destroy(go);
        }
        void HorsesWon(bool quiet)
        {
            foreach (var f in nest.Men) if (f != null) { boot.Enemies.Remove(f); Bury(f, 40f); } nest = null; Learn("camp_won"); Pay(8, 0, "");
            Done("EL CAMPAMENTO ES TUYO", (quiet ? "NI UN GRITO" : "NO QUEDA NADIE EN PIE") + "  (+8 DRACMAS)" + (Has("horses_loose") ? "" : ".  SUELTA LOS CABALLOS"));
        }
    }
}
