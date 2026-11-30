using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Town
{
    /// <summary>
    /// Things in the homes you can use:
    ///   THE CHEST - every home but yours has one by a wall. E rummages through it: a few coins, once a day. If somebody
    ///               of the family is at home they see you: "¡LADRON!", the family likes you much less and the watch
    ///               (if a guard is in sight) gives you a warning.
    ///   THE FOOD  - a basket of bread and figs and a jug of wine: E eats (a fifth of your health back), once a day per
    ///               home. In your own house it is yours and comes back every day; in another's, if they see you, they
    ///               do not like it.
    /// Offline only (online the homes are shared).
    /// </summary>
    public class HouseGoods : MonoBehaviour
    {
        public const float Reach = 1.5f, FoodHeal = 0.2f;

        public class Thing
        {
            public bool Chest;
            public HouseInterior House;
            public Vector3 Pos;
            public GameObject Go;
            public Transform Lid;
            public GameObject Food;
            public string Key;
        }

        // what was used today (seed:lot:kind -> the day)
        static readonly Dictionary<string, int> used = new Dictionary<string, int>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { used.Clear(); }

        public readonly List<Thing> Things = new List<Thing>();
        int homes, failDoor, failNear, failRay, failBox;
        TownBootstrap town;
        float lidOpen;
        Thing lidThing;
        public int Thefts { get; private set; }
        public int Seen { get; private set; }

        static string Coin => Gladiator.Arena.Corinth.Active ? "DRACMAS" : "DENARIOS";
        static int Day => TownSimulation.Instance != null ? TownSimulation.Instance.Day : 1;
        static bool Online { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame; } }

        public void Init(TownBootstrap t)
        {
            town = t;
            if (Online || t.Houses == null) return;
            var rng = new System.Random(t.Layout.Seed * 41 + 3);
            var root = new GameObject("HouseGoods").transform;
            root.SetParent(transform, false);
            Physics.SyncTransforms();
            int mask = Ragdoll.WorldMask & ~(1 << Ragdoll.FighterLayer);
            foreach (var h in t.Houses)
            {
                if (h == null || h.Floor != 0 || h.Lot == null || !h.Lot.IsHome) continue;
                homes++;
                bool mine = HouseDeeds.Owns(t.Layout.Seed, h.Lot.Id);
                if (h.Lot.ForSale && !mine) continue;
                if (!mine) Place(h, true, rng, root, mask);
                Place(h, false, rng, root, mask);
            }
            Debug.Log($"[GOODS] homes={homes} tries: door {failDoor}, near {failNear}, ray {failRay}, box {failBox}");
            Debug.Log($"[GOODS] {Things.FindAll(x => x.Chest).Count} chests, {Things.FindAll(x => !x.Chest).Count} baskets of food");
        }

        void Place(HouseInterior h, bool chest, System.Random rng, Transform root, int mask)
        {
            for (int t = 0; t < 30; t++)
            {
                int wall = rng.Next(4);
                float u = (float)rng.NextDouble() * 1.8f - 0.9f;
                // against a wall first; later tries anywhere in the room, a step from the walls
                float off = t < 18 ? 0.66f : 0.9f + (float)rng.NextDouble() * Mathf.Max(0f, Mathf.Min(h.HalfX, h.HalfZ) - 1.6f);
                float x = wall < 2 ? (wall == 0 ? -1f : 1f) * (h.HalfX - off) : u * (h.HalfX - 0.7f);
                float z = wall < 2 ? u * (h.HalfZ - 0.7f) : (wall == 2 ? -1f : 1f) * (h.HalfZ - off);
                Vector3 p = h.transform.TransformPoint(new Vector3(x, 0f, z));
                Vector3 dd = p - h.Lot.Door; dd.y = 0f;
                if (dd.magnitude < 2.4f) { failDoor++; continue; }
                bool near = false;
                foreach (var o in Things) if (o.House == h && (o.Pos - p).sqrMagnitude < 1.6f * 1.6f) near = true;
                if (near) { failNear++; continue; }
                // facing into the room (its back to the wall)
                Vector3 inward = wall == 0 ? Vector3.right : wall == 1 ? Vector3.left : wall == 2 ? Vector3.forward : Vector3.back;
                Quaternion rot = h.transform.rotation * Quaternion.LookRotation(inward);
                if (!Free(ref p, rot, mask)) continue;
                var th = new Thing { Chest = chest, House = h, Pos = p, Key = town.Layout.Seed + ":" + h.Lot.Id + ":" + (chest ? "c" : "f") };
                if (chest) BuildChest(th, root, rot); else BuildFood(th, root, rot);
                Things.Add(th);
                if (!chest && used.TryGetValue(th.Key, out int d) && d == Day) th.Food.SetActive(false);
                return;
            }
        }

        bool Free(ref Vector3 p, Quaternion rot, int mask)
        {
            if (!Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out RaycastHit hit, 2.5f, mask, QueryTriggerInteraction.Ignore)) { failRay++; return false; }
            if (hit.rigidbody != null) { failRay++; return false; }
            if (hit.point.y > p.y + 0.3f || hit.point.y < p.y - 0.6f) { failRay++; return false; }
            p.y = hit.point.y;
            var hits = Physics.OverlapBox(p + Vector3.up * 0.34f, new Vector3(0.46f, 0.26f, 0.28f), rot, mask, QueryTriggerInteraction.Ignore);
            if (hits.Length > 0) { failBox++; return false; }
            return true;
        }

        void BuildChest(Thing th, Transform root, Quaternion rot)
        {
            var go = new GameObject("Chest");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(th.Pos, rot);
            var wood = PS2Materials.Get("chest_wood", PS2Textures.Wood, new Color(0.45f, 0.27f, 0.13f));
            var iron = PS2Materials.Get("chest_iron", PS2Textures.Metal, new Color(0.35f, 0.33f, 0.3f));
            var brass = PS2Materials.Get("chest_brass", PS2Textures.Metal, new Color(0.85f, 0.65f, 0.25f));
            PS2Spawn.Box(go.transform, "Body", new Vector3(0.9f, 0.45f, 0.52f), new Vector3(0f, 0.225f, 0f), wood);
            foreach (float bx in new[] { -0.32f, 0.32f }) PS2Spawn.Box(go.transform, "Band", new Vector3(0.06f, 0.47f, 0.54f), new Vector3(bx, 0.235f, 0f), iron);
            // the lid turns on its back edge
            var hinge = new GameObject("Lid").transform;
            hinge.SetParent(go.transform, false);
            hinge.localPosition = new Vector3(0f, 0.45f, -0.26f);
            PS2Spawn.Box(hinge, "Top", new Vector3(0.92f, 0.12f, 0.54f), new Vector3(0f, 0.06f, 0.27f), wood);
            foreach (float bx in new[] { -0.32f, 0.32f }) PS2Spawn.Box(hinge, "Band", new Vector3(0.06f, 0.13f, 0.56f), new Vector3(bx, 0.06f, 0.27f), iron);
            PS2Spawn.Box(go.transform, "Lock", new Vector3(0.12f, 0.12f, 0.04f), new Vector3(0f, 0.4f, 0.27f), brass);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.28f, 0f); col.size = new Vector3(0.92f, 0.56f, 0.54f);
            LowPolyMesh.BakeAmbient(go, new Color(0.46f, 0.4f, 0.4f), new Color(0.3f, 0.2f, 0.14f));
            th.Go = go; th.Lid = hinge;
        }

        void BuildFood(Thing th, Transform root, Quaternion rot)
        {
            var go = new GameObject("FoodBasket");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(th.Pos, rot);
            var wicker = PS2Materials.Get("basket", PS2Textures.Wood, new Color(0.72f, 0.58f, 0.32f));
            var bread = PS2Materials.Get("bread", PS2Textures.Sand, new Color(0.78f, 0.52f, 0.25f));
            var fig = PS2Materials.Flat(new Color(0.38f, 0.16f, 0.32f), 0.4f);
            var clay = PS2Materials.Get("jug_clay", PS2Textures.Sand, new Color(0.7f, 0.36f, 0.2f));
            // a low wooden stand, the basket on it, a jug beside
            PS2Spawn.Box(go.transform, "Stand", new Vector3(0.75f, 0.32f, 0.45f), new Vector3(0f, 0.16f, 0f), wicker);
            var food = new GameObject("Food");
            food.transform.SetParent(go.transform, false);
            PS2Spawn.Box(food.transform, "Basket", new Vector3(0.42f, 0.12f, 0.32f), new Vector3(-0.1f, 0.38f, 0f), wicker);
            PS2Spawn.Box(food.transform, "Bread", new Vector3(0.24f, 0.1f, 0.13f), new Vector3(-0.15f, 0.47f, 0.02f), bread, Quaternion.Euler(0f, 20f, 0f));
            PS2Spawn.Box(food.transform, "Bread2", new Vector3(0.2f, 0.09f, 0.12f), new Vector3(-0.04f, 0.47f, -0.07f), bread, Quaternion.Euler(0f, -35f, 0f));
            for (int i = 0; i < 4; i++)
                PS2Spawn.Box(food.transform, "Fig", new Vector3(0.06f, 0.06f, 0.06f), new Vector3(-0.22f + i * 0.06f, 0.47f, 0.09f), fig, Quaternion.Euler(30f, i * 40f, 0f));
            PS2Spawn.Box(food.transform, "Jug", new Vector3(0.14f, 0.26f, 0.14f), new Vector3(0.24f, 0.45f, 0.02f), clay);
            PS2Spawn.Box(food.transform, "JugNeck", new Vector3(0.07f, 0.08f, 0.07f), new Vector3(0.24f, 0.62f, 0.02f), clay);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.25f, 0f); col.size = new Vector3(0.75f, 0.5f, 0.45f);
            LowPolyMesh.BakeAmbient(go, new Color(0.46f, 0.4f, 0.4f), new Color(0.3f, 0.2f, 0.14f));
            th.Go = go; th.Food = food;
        }

        Thing NearestThing(Vector3 p)
        {
            Thing best = null; float bd = Reach;
            foreach (var t in Things)
            {
                if (t.Go == null) continue;
                Vector3 d = t.Pos - p; d.y = 0f;
                if (Mathf.Abs(t.Pos.y - p.y) > 1.2f) continue;
                if (d.magnitude < bd) { bd = d.magnitude; best = t; }
            }
            return best;
        }

        bool Used(Thing t) => used.TryGetValue(t.Key, out int d) && d == Day;
        bool Mine(Thing t) => HouseDeeds.Owns(town.Layout.Seed, t.House.Lot.Id);

        /// <summary>The prompt and E by a chest or a basket (called by the town's E handler).</summary>
        public bool Handle(Vector3 p, string key)
        {
            if (town == null || town.Player == null || Online) return false;
            var pl = town.Player;
            if (pl.State != FighterState.Idle || pl.InActivity) return false;
            var t = NearestThing(p);
            if (t == null) return false;
            if (t.Chest)
            {
                town.Hud.SetPrompt(Used(t) ? "EL COFRE ESTA VACIO (MAÑANA QUIZA HAYA ALGO)" : key + "REGISTRAR EL COFRE   (ES DE OTROS: SI TE VEN, ES ROBAR)");
                if (!Used(t) && GameInput.InteractPressed) Rummage(t);
            }
            else
            {
                bool mine = Mine(t);
                town.Hud.SetPrompt(Used(t) ? "YA NO QUEDA COMIDA HOY" : key + "COMER PAN, HIGOS Y VINO" + (mine ? "   (TU CASA)" : "   (NO ES TUYO)"));
                if (!Used(t) && GameInput.InteractPressed) Eat(t);
            }
            return true;
        }

        /// <summary>Who of the family is at home now (their names), if anybody.</summary>
        public List<CitizenData> AtHome(HouseInterior h)
        {
            var list = new List<CitizenData>();
            var sim = TownSimulation.Instance;
            if (sim == null) return list;
            string home = "home" + h.Lot.Id;
            foreach (var c in sim.Citizens)
            {
                if (c.HomeId != home) continue;
                var loc = sim.WhereIs(c, sim.Hour);
                if (loc.Indoors && loc.PlaceId == home) list.Add(c);
            }
            // and anybody standing in the house with a body (a visitor, a family member back early)
            foreach (var n in town.Spawner.Active)
                if (n != null && n.Citizen != null && h.Contains(n.transform.position) && !list.Contains(n.Citizen)) list.Add(n.Citizen);
            return list;
        }

        /// <summary>Goes through the chest (public for tests): coins, and trouble if the family is at home.</summary>
        public int Rummage(Thing t)
        {
            if (t == null || Used(t)) return 0;
            used[t.Key] = Day;
            lidThing = t; lidOpen = 2.5f;
            var rng = new System.Random(t.Key.GetHashCode() ^ Day * 7919);
            int coins = rng.NextDouble() < 0.2 ? 0 : 5 + rng.Next(5) * 5;
            var gm = GameManager.Instance;
            if (coins > 0 && gm != null) gm.Profile.AddDenarii(coins);
            Thefts++;
            Gladiator.Audio.AudioManager.UI("ui_select");
            var seen = AtHome(t.House);
            if (seen.Count > 0)
            {
                Seen++;
                var sim = TownSimulation.Instance;
                foreach (var c in seen) sim?.ChangeRelation(c, -20);
                town.Hud.ShowMessage(seen[0].Name.ToUpperInvariant() + ": ¡LADRON! ¡FUERA DE MI CASA!", 4f);
                if (town.Guards != null) town.Guards.Offence("¡HAS ROBADO EN UNA CASA!");
                Debug.Log($"[GOODS] chest {t.Key}: {coins} coins, seen by {seen[0].Name} (+{seen.Count - 1})");
            }
            else
            {
                town.Hud.ShowMessage(coins > 0 ? "NADIE TE HA VISTO:  +" + coins + " " + Coin : "EL COFRE SOLO TIENE ROPA VIEJA", 3.5f);
                Debug.Log($"[GOODS] chest {t.Key}: {coins} coins, nobody saw");
            }
            return coins;
        }

        /// <summary>Eats from the basket (public for tests): a fifth of the health back.</summary>
        public void Eat(Thing t)
        {
            if (t == null || Used(t)) return;
            used[t.Key] = Day;
            var pl = town.Player;
            pl.Health.Heal(pl.Health.Max * FoodHeal);
            if (t.Food != null) t.Food.SetActive(false);
            bool mine = Mine(t);
            var seen = mine ? new List<CitizenData>() : AtHome(t.House);
            if (seen.Count > 0)
            {
                var sim = TownSimulation.Instance;
                foreach (var c in seen) sim?.ChangeRelation(c, -8);
                town.Hud.ShowMessage(seen[0].Name.ToUpperInvariant() + ": ¡EH! ¡ESA ERA NUESTRA CENA!", 3.5f);
            }
            else town.Hud.ShowMessage(mine ? "COMES EN TU CASA: TE SIENTA BIEN" : "COMES A ESCONDIDAS: TE SIENTA BIEN", 3f);
            Gladiator.Audio.AudioManager.UI("ui_select");
            Debug.Log($"[GOODS] ate at {t.Key} (mine={mine}, seen={seen.Count})");
        }

        void Update()
        {
            if (lidThing == null || lidThing.Lid == null) return;
            lidOpen -= Time.deltaTime;
            float k = lidOpen > 0.6f ? Mathf.Clamp01((2.5f - lidOpen) / 0.3f) : Mathf.Clamp01(lidOpen / 0.6f);
            lidThing.Lid.localRotation = Quaternion.Euler(-100f * k, 0f, 0f);
            if (lidOpen <= 0f) { lidThing.Lid.localRotation = Quaternion.identity; lidThing = null; }
        }
    }
}

namespace Gladiator.Town
{
    /// <summary>-goodstest: a chest with nobody home, a chest with the family in, a basket of food; photographs.</summary>
    public class GoodsAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-goodstest") < 0) return;
            if (FindAnyObjectByType<GoodsAutoTest>() != null) return;
            var go = new GameObject("GoodsAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<GoodsAutoTest>();
        }

        static void Log(string s) => Debug.Log("[GOODSTEST] " + s);
        static System.Collections.IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        System.Collections.IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_goods_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        static void Put(Fighter f, HouseGoods.Thing t)
        {
            var cc = f.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            Vector3 fwd = t.Go.transform.forward; fwd.y = 0f;
            f.transform.SetPositionAndRotation(t.Pos + fwd * 1.15f + Vector3.up * 0.05f, Quaternion.LookRotation(-fwd));
            if (cc != null) cc.enabled = true;
            var tb = TownBootstrap.Instance;
            if (tb != null && tb.Cam != null) tb.Cam.SnapToTarget();
        }

        System.Collections.IEnumerator Start()
        {
            yield return Wait(1.5f);
            Gladiator.UI.ScreenCard.LoadScene("Town");
            yield return Wait(12f);
            var town = TownBootstrap.Instance;
            var goods = town != null ? town.Goods : null;
            if (goods == null) { Log("FAIL no town"); Application.Quit(1); yield break; }
            var pl = town.Player;
            var gm = GameManager.Instance;
            Log($"chests {goods.Things.FindAll(x => x.Chest).Count}, baskets {goods.Things.FindAll(x => !x.Chest).Count} (expected dozens)");
            HouseGoods.Thing empty = null, full = null;
            foreach (var t in goods.Things)
            {
                if (!t.Chest) continue;
                int n = goods.AtHome(t.House).Count;
                if (n == 0 && empty == null) empty = t;
                if (n > 0 && full == null) full = t;
            }
            Log($"a chest with nobody home={(empty != null)}, a chest with the family in={(full != null)}");
            if (empty != null)
            {
                Put(pl, empty);
                yield return Wait(2f);
                yield return Shot("01_cofre");
                int m0 = gm.Profile.Denarii, w0 = town.Guards.Warnings;
                int got = goods.Rummage(empty);
                yield return Wait(0.6f);
                yield return Shot("02_cofre_abierto");
                Log($"nobody home: +{got} coins ({m0} -> {gm.Profile.Denarii}) warnings {w0}->{town.Guards.Warnings} (expected no change) again={goods.Rummage(empty)} (expected 0: once a day)");
            }
            if (full != null)
            {
                var fam = goods.AtHome(full.House);
                int r0 = fam[0].Relation;
                Put(pl, full);
                yield return Wait(1.5f);
                goods.Rummage(full);
                yield return Wait(1f);
                Log($"family in: {fam[0].Name} relation {r0} -> {fam[0].Relation} (expected -20) seen={goods.Seen} (expected 1) warnings={town.Guards.Warnings}");
                yield return Shot("03_ladron_visto");
            }
            var basket = goods.Things.Find(x => !x.Chest);
            if (basket != null)
            {
                yield return Wait(4f);
                Put(pl, basket);
                pl.Health.TakeDamage(pl.Health.Max * 0.5f);
                float h0 = pl.Health.Current;
                yield return Wait(1.5f);
                yield return Shot("04_comida");
                goods.Eat(basket);
                yield return Wait(0.5f);
                Log($"ate: health {h0:0} -> {pl.Health.Current:0} (expected +{pl.Health.Max * HouseGoods.FoodHeal:0}) food gone={(basket.Food != null && !basket.Food.activeSelf)}");
            }
            Log("DONE");
            Application.Quit(0);
        }
    }
}
