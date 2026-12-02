using System.Collections;
using System.Collections.Generic;
using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.PS2Style;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The little things that happen between the cities (alone; online the road keeps to its fights): three in every
    /// stretch, one of each kind, between the planned encounters.
    /// <list type="bullet">
    /// <item>An ambush: bandits crouched behind rocks on both sides of the way spring out as the letter goes by; their
    /// leader carries a purse.</item>
    /// <item>A shepherd whose flock the wolves are after: kill the wolves; bread, cheese and wine for everybody, and
    /// the more sheep saved the more he pays.</item>
    /// <item>A merchant's cart overturned by the road: [E] to set it back on its wheels; he pays and feeds you.</item>
    /// <item>Persian scouts on horseback ride down the road at the hoplites: they charge, strike in passing and wheel
    /// round; a heavy blow or a spear throws them out of the saddle. Their purse, and their horses, are yours.</item>
    /// </list>
    /// </summary>
    public class RoadEvents : MonoBehaviour
    {
        public enum Kind { Ambush, Wolves, Cart, Riders }

        public class Ev
        {
            public Kind Kind;
            public int Segment;
            public float X, Side;
            public bool Started, Sprung, Done;
            public Vector3 At;
            public readonly List<Fighter> Foes = new List<Fighter>();
            public readonly List<GameObject> Props = new List<GameObject>();
            public readonly List<AnimalLife> Sheep = new List<AnimalLife>();
            public readonly HashSet<AnimalLife> Eaten = new HashSet<AnimalLife>();
            public Fighter Npc, Leader;
            public Transform Cart;
            public bool Called, Righting;
            public int Reward;
        }

        public static RoadEvents Instance { get; private set; }
        /// <summary>Off in the other tests (their roads are measured without them); on in the game and "-eventstest".</summary>
        public static bool Off
        {
            get
            {
                string cl = System.Environment.CommandLine;
                return cl.Contains("test") && !cl.Contains("-eventstest");
            }
        }

        public readonly List<Ev> Events = new List<Ev>();
        public const int FlockSize = 6;
        public const float SpringRange = 11f, WolfEngage = 15f, CartReach = 3.4f;

        JourneyDirector dir;
        ArenaBootstrap boot;
        Fighter player;
        GameHUD hud;
        string myPrompt;

        public void Init(JourneyDirector d, ArenaBootstrap b, Fighter p, GameHUD h, int seed)
        {
            Instance = this;
            dir = d; boot = b; player = p; hud = h;
            Plan(seed);
            Debug.Log($"[EVENTS] {Events.Count} on the road: " + string.Join(", ", Events.ConvertAll(e => e.Kind + "@" + e.X.ToString("0"))));
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Plan(int seed)
        {
            var r = new System.Random(seed * 7 + 3);
            float startX = Journey.StartPos(Journey.Checkpoint).x;
            for (int seg = 0; seg < Journey.Stops.Length - 1; seg++)
            {
                var a = Journey.Stops[seg]; var b = Journey.Stops[seg + 1];
                float from = a.X + a.HalfLen + 45f, to = b.X - b.HalfLen - 45f;
                var kinds = new List<Kind> { Kind.Ambush, Kind.Wolves, Kind.Cart, Kind.Riders };
                for (int i = kinds.Count - 1; i > 0; i--) { int j = r.Next(i + 1); (kinds[i], kinds[j]) = (kinds[j], kinds[i]); }
                float[] at = { 0.02f, 0.26f, 0.5f, 0.74f };
                for (int k = 0; k < kinds.Count; k++)
                {
                    float x = Mathf.Lerp(from, to, at[k]) + (float)(r.NextDouble() * 12.0 - 6.0);
                    if (Mathf.Abs(x - Journey.RiverX) < 30f) x = Journey.RiverX + (x < Journey.RiverX ? -32f : 32f);
                    // not on top of a fight
                    foreach (var e in dir.Encounters)
                        if (!e.InCity && Mathf.Abs(e.X - x) < 30f) x = e.X + (x < e.X ? -30f : 30f);
                    if (x < from - 20f || x > to + 20f || x < startX + 30f) continue;
                    float side = r.NextDouble() < 0.5 ? -1f : 1f;
                    if (side < 0f && Journey.CoastFrom < x && x < Journey.CoastTo) side = 1f; // not into the sea
                    Events.Add(new Ev { Kind = kinds[k], Segment = seg, X = x, Side = side });
                }
            }
        }

        float LeadX()
        {
            float x = player != null ? player.transform.position.x : -9999f;
            var m = dir.Messenger;
            if (m != null) x = Mathf.Max(x, m.transform.position.x);
            return x;
        }

        /// <summary>A fight of one of these near <paramref name="p"/> (the messenger waits for it to be over).</summary>
        public bool FightNear(Vector3 p, float range)
        {
            foreach (var e in Events)
            {
                if (!e.Started || e.Done || e.Kind == Kind.Cart) continue;
                if ((e.Kind == Kind.Ambush || e.Kind == Kind.Riders) && !e.Sprung) continue; // hidden, or far down the road: he walks into it
                foreach (var f in e.Foes)
                    if (f != null && f.IsAlive && Flat(f.transform.position - p) < range) return true;
            }
            return false;
        }

        void Update()
        {
            if (dir == null || player == null || dir.Now != JourneyDirector.Stage.Travel || dir.Camping) { Prompt(null); return; }
            if (dir.Siege != null && dir.Siege.Running) { Prompt(null); return; }
            float lead = LeadX();
            string prompt = null;
            foreach (var e in Events)
            {
                if (!e.Started)
                {
                    if (lead > e.X - 75f && lead < e.X + 40f) StartEvent(e);
                    continue;
                }
                if (e.Done)
                {
                    if (lead > e.X + 160f) Tidy(e);
                    continue;
                }
                switch (e.Kind)
                {
                    case Kind.Ambush: Ambush(e); break;
                    case Kind.Wolves: Wolves(e); break;
                    case Kind.Cart: prompt = CartWatch(e) ?? prompt; break;
                    case Kind.Riders: Riders(e); break;
                }
            }
            Prompt(prompt);
        }

        void Prompt(string p)
        {
            if (hud == null) return;
            if (p != null) { hud.PromptOverride = p; myPrompt = p; }
            else if (myPrompt != null) { if (hud.PromptOverride == myPrompt) hud.PromptOverride = null; myPrompt = null; }
        }

        /// <summary>Puts the event up (public for tests).</summary>
        public void StartEvent(Ev e)
        {
            if (e.Started) return;
            e.Started = true;
            float cz = Journey.CenterZ(e.X), hw = Journey.HalfWidth(e.X);
            switch (e.Kind)
            {
                case Kind.Ambush: BuildAmbush(e, cz, hw); break;
                case Kind.Wolves: BuildWolves(e, cz, hw); break;
                case Kind.Cart: BuildCart(e, cz, hw); break;
                case Kind.Riders: BuildRiders(e, cz, hw); break;
            }
            Debug.Log($"[EVENTS] {e.Kind} at x={e.X:0} side {e.Side:0} (stretch {e.Segment})");
        }

        // ------------------------------------------------------------------ the ambush
        void BuildAmbush(Ev e, float cz, float hw)
        {
            int n = 5 + (e.Segment + 1) / 2;
            for (int j = 0; j < n; j++)
            {
                float s = j % 2 == 0 ? e.Side : -e.Side;
                float x = e.X - 4f + (j / 2) * 4.2f + Random.Range(-0.6f, 0.6f);
                float czx = Journey.CenterZ(x), hwx = Journey.HalfWidth(x);
                float off = Mathf.Min(hwx - 2.2f, 9f);
                Vector3 pos = new Vector3(x, 0.05f, czx + s * off);
                // a rock between him and the way
                var rock = ModelProps.Spawn(null, "boulder_rock", new Vector3(x, -0.1f, czx + s * (off - 1.5f)), Random.Range(1.25f, 1.5f), Random.Range(0f, 360f));
                if (rock != null) e.Props.Add(rock);
                var f = boot.SpawnBandit(pos, j, 1 + e.Segment);
                if (j == 0)
                {
                    f.DisplayName = "Cabecilla";
                    f.Health.SetMax(f.Health.Max * 2f, true);
                    e.Leader = f;
                }
                f.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0f, -s));
                var ai = f.GetComponent<EnemyAI>();
                if (ai != null) ai.enabled = false;
                f.SetCrouch(true);
                e.Foes.Add(f);
            }
        }

        void Ambush(Ev e)
        {
            if (!e.Sprung)
            {
                bool go = false;
                var m = dir.Messenger;
                foreach (var f in e.Foes)
                {
                    if (f == null) continue;
                    if (!f.IsAlive || f.Health.Current < f.Health.Max - 0.01f) go = true;
                    if (Flat(player.transform.position - f.transform.position) < SpringRange) go = true;
                    if (m != null && Flat(m.transform.position - f.transform.position) < SpringRange) go = true;
                    if (!go) f.SetCrouch(true);
                }
                // a hoplite or the letter level with them: up they come
                foreach (var who in new[] { player, m })
                    if (who != null && who.transform.position.x > e.X - 5f && who.transform.position.x < e.X + 16f
                        && Mathf.Abs(who.transform.position.z - Journey.CenterZ(who.transform.position.x)) < 13f) go = true;
                if (go) Spring(e);
                return;
            }
            if (AllDown(e))
            {
                e.Done = true;
                e.Reward = 40 + 10 * e.Segment;
                Corinth.Kit.AddDenarii(e.Reward);
                Gladiator.Progression.Experience.Gain(60, "emboscada");
                Say("EL CABECILLA LLEVABA UNA BOLSA:  +" + e.Reward + " DRACMAS", 3.5f);
                Debug.Log($"[EVENTS] ambush at x={e.X:0} beaten: +{e.Reward} drachmas");
            }
        }

        /// <summary>Up from behind the rocks (public for tests).</summary>
        public void Spring(Ev e)
        {
            if (e.Sprung) return;
            e.Sprung = true;
            foreach (var f in e.Foes)
            {
                if (f == null || !f.IsAlive) continue;
                f.SetCrouch(false);
                var ai = f.GetComponent<EnemyAI>();
                if (ai != null) ai.enabled = true;
            }
            hud?.ShowBanner("¡EMBOSCADA!", "CABECILLA: ¡LA BOLSA O LA VIDA, ESPARTANOS!", new Color(1f, 0.55f, 0.2f));
            StartCoroutine(HideBanner(2.5f));
            Debug.Log($"[EVENTS] ambush at x={e.X:0}: {e.Foes.Count} bandits spring out");
        }

        // ------------------------------------------------------------------ the shepherd and the wolves
        void BuildWolves(Ev e, float cz, float hw)
        {
            e.At = new Vector3(e.X, 0.05f, cz + e.Side * (hw - 6f));
            var look = CharacterAppearance.Random(new System.Random(7000 + (int)e.X), false);
            look.Name = "Pastor"; look.Helmet = false; look.Outfit = 1; look.Shirt = 2; look.Beard = 3; look.HairColor = 4;
            look.ClothOverride = new Color(0.55f, 0.47f, 0.33f);
            var sh = CharacterFactory.Create("Pastor", look, e.At, Quaternion.LookRotation(new Vector3(0f, 0f, -e.Side)), 50);
            sh.Harmless = true; sh.Spectator = true; sh.Health.Unkillable = true;
            e.Npc = sh;
            for (int i = 0; i < FlockSize; i++)
            {
                Vector3 p = e.At + new Vector3(Random.Range(-5f, 5f), 0f, -e.Side * Random.Range(1.5f, 5f));
                p.y = 0f;
                var go = ModelProps.Spawn(null, "sheep", p, Random.Range(0.8f, 1f), Random.Range(0f, 360f), null, false);
                var life = AnimalLife.Add(go, "sheep", AnimalLife.Kind.Grazer, 2.5f);
                if (go != null) e.Props.Add(go);
                if (life != null) e.Sheep.Add(life);
            }
            int wolves = 2 + (e.Segment >= 2 ? 1 : 0);
            for (int j = 0; j < wolves; j++)
            {
                float x = e.X + 24f + j * 2.5f;
                Vector3 pos = new Vector3(x, 0.05f, Journey.CenterZ(x) + e.Side * (Journey.HalfWidth(x) - 3f - j * 1.5f));
                var w = WolfBody.Spawn(boot, pos, j, e.Segment);
                var ai = w.GetComponent<EnemyAI>();
                if (ai != null) ai.enabled = false; // after the sheep first
                e.Foes.Add(w);
            }
        }

        readonly Dictionary<Fighter, float> feeding = new Dictionary<Fighter, float>();

        void Wolves(Ev e)
        {
            float lead = LeadX();
            if (!e.Called && lead > e.X - 50f)
            {
                e.Called = true;
                Say("PASTOR: ¡AYUDA, HOPLITAS!  ¡LOS LOBOS SE COMEN MIS OVEJAS!", 3.5f);
            }
            if (!e.Sprung)
            {
                bool engage = false;
                var m = dir.Messenger;
                foreach (var w in e.Foes)
                {
                    if (w == null) continue;
                    if (!w.IsAlive || w.Health.Current < w.Health.Max - 0.01f) engage = true;
                    if (Flat(player.transform.position - w.transform.position) < WolfEngage) engage = true;
                    if (m != null && Flat(m.transform.position - w.transform.position) < 9f) engage = true;
                }
                if (engage) { e.Sprung = true; foreach (var w in e.Foes) { var ai = w != null ? w.GetComponent<EnemyAI>() : null; if (ai != null && w.IsAlive) ai.enabled = true; } Debug.Log($"[EVENTS] the wolves at x={e.X:0} turn on the hoplites ({e.Eaten.Count} sheep lost)"); }
                else if (e.Called) foreach (var w in e.Foes) Hunt(e, w);
            }
            // the shepherd keeps behind his flock, facing the trouble
            if (e.Npc != null)
            {
                Fighter near = null; float nd = 99f;
                foreach (var w in e.Foes) if (w != null && w.IsAlive) { float d = Flat(w.transform.position - e.Npc.transform.position); if (d < nd) { nd = d; near = w; } }
                Vector3 look = (near != null ? near.transform.position : player.transform.position) - e.Npc.transform.position; look.y = 0f;
                if (look.sqrMagnitude > 0.01f) e.Npc.SetFacing(look);
                Vector3 back = e.At - e.Npc.transform.position; back.y = 0f;
                if (near != null && nd < 4f) e.Npc.Move(-look.normalized * 0.6f);
                else if (back.magnitude > 1f) e.Npc.Move(back.normalized * 0.5f);
                else e.Npc.Move(Vector3.zero);
            }
            if (e.Called && AllDown(e))
            {
                e.Done = true;
                int saved = 0; foreach (var s in e.Sheep) if (s != null && !e.Eaten.Contains(s)) saved++;
                e.Reward = 10 + 8 * saved;
                Corinth.Kit.AddDenarii(e.Reward);
                Gladiator.Progression.Experience.Gain(30 + 5 * saved, "el rebaño del pastor");
                HealParty();
                Say("PASTOR: ¡LOS DIOSES OS GUARDEN!  QUESO Y VINO PARA TODOS  (VIDA RECUPERADA, +" + e.Reward + " DRACMAS)", 4f);
                Debug.Log($"[EVENTS] wolves at x={e.X:0} killed: {saved}/{e.Sheep.Count} sheep saved, +{e.Reward} drachmas, party healed");
            }
        }

        /// <summary>Before the hoplites come close a wolf goes after the nearest sheep, and stays over it a while.</summary>
        void Hunt(Ev e, Fighter w)
        {
            if (w == null || !w.IsAlive) return;
            if (feeding.TryGetValue(w, out float until) && Time.time < until) { w.Move(Vector3.zero); return; }
            AnimalLife prey = null; float pd = 999f;
            foreach (var s in e.Sheep)
            {
                if (s == null || e.Eaten.Contains(s)) continue;
                float d = Flat(s.transform.position - w.transform.position);
                if (d < pd) { pd = d; prey = s; }
            }
            if (prey == null) { w.Move(Vector3.zero); return; }
            Vector3 to = prey.transform.position - w.transform.position; to.y = 0f;
            if (pd < 1.3f)
            {
                // down it goes
                e.Eaten.Add(prey);
                prey.enabled = false;
                // over on its side: rolled about its own length (the model faces along its x, not its z)
                Vector3 along = prey.transform.TransformDirection(AnimalLife.FwdOf("sheep")); along.y = 0f;
                if (along.sqrMagnitude < 1e-4f) along = prey.transform.forward;
                prey.transform.rotation = Quaternion.AngleAxis(88f, along.normalized) * prey.transform.rotation;
                prey.transform.position += Vector3.up * 0.2f * prey.transform.lossyScale.y;
                Destroy(prey); // no more life in it
                feeding[w] = Time.time + 7f;
                w.Move(Vector3.zero);
                Gladiator.Audio.AudioManager.At3D("sheep", prey.transform.position, 1f);
                Debug.Log($"[EVENTS] a wolf took a sheep ({e.Eaten.Count} lost)");
                return;
            }
            w.Move(to / pd * (pd < 6f ? 0.85f : 0.5f)); // a trot, then the rush
            w.SetFacing(to);
        }

        // ------------------------------------------------------------------ the overturned cart
        const float CartTilt = 84f;

        void BuildCart(Ev e, float cz, float hw)
        {
            e.At = new Vector3(e.X, 0f, cz + e.Side * (hw - 6.5f));
            float yaw = Random.Range(-20f, 20f);
            var cart = ModelProps.Spawn(null, "supply_cart", e.At, 1.9f, yaw);
            if (cart != null)
            {
                // on its side in the ditch: a pivot on the ground at its low edge
                var pivot = new GameObject("CartOverturned").transform;
                var sz = ModelProps.SizeOf("supply_cart", 1.9f);
                Quaternion yr = Quaternion.Euler(0f, yaw, 0f);
                Vector3 edge = e.At + yr * new Vector3(0f, 0f, -e.Side * sz.z * 0.5f);
                pivot.SetPositionAndRotation(edge, yr);
                cart.transform.SetParent(pivot, true);
                pivot.rotation = yr * Quaternion.Euler(-e.Side * CartTilt, 0f, 0f); // over towards the road
                e.Cart = pivot;
                e.Props.Add(pivot.gameObject);
            }
            // the load spilled on the road side
            Quaternion ry = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = e.At + ry * new Vector3(Random.Range(-1.8f, 1.8f), 0f, -e.Side * Random.Range(4.6f, 5.8f));
                var go = i == 0 ? ModelProps.Spawn(null, "crates_sacks", p, Random.Range(0.8f, 1f), Random.Range(0f, 360f))
                                : ModelProps.Spawn(null, "greek_amphora", p + Vector3.up * 0.25f, 0.65f, Random.Range(0f, 360f), null, false);
                if (go == null) continue;
                if (i > 0) go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 90f); // a jar on its side
                e.Props.Add(go);
            }
            // the merchant, and his horse out of the shafts
            var look = CharacterAppearance.Random(new System.Random(8000 + (int)e.X), true);
            look.Name = "Mercader"; look.Helmet = false; look.Outfit = 2;
            look.ClothOverride = new Color(0.62f, 0.3f, 0.22f);
            Vector3 mp = e.At + ry * new Vector3(3.2f, 0f, -e.Side * 5.4f);
            var npc = CharacterFactory.Create("Mercader", look, mp, Quaternion.LookRotation(e.At - mp), 50);
            npc.Harmless = true; npc.Spectator = true; npc.Health.Unkillable = true;
            e.Npc = npc;
            Vector3 hp = e.At + ry * new Vector3(-6.5f, 0f, -e.Side * 1.5f);
            var horse = ModelProps.Spawn(null, "horse", hp, 2.05f, yaw + 70f, new Color(0.58f, 0.46f, 0.38f));
            if (horse != null)
            {
                AnimalLife.Add(horse, "horse", AnimalLife.Kind.Tethered);
                HorseRide.Make(horse, null);
                e.Props.Add(horse);
            }
        }

        string CartWatch(Ev e)
        {
            float lead = LeadX();
            if (!e.Called && lead > e.X - 28f)
            {
                e.Called = true;
                Say("MERCADER: ¡AY, MI CARRO!  ¿ME AYUDAIS A ENDEREZARLO, HOPLITAS?", 3.5f);
            }
            if (e.Npc != null)
            {
                Vector3 look = player.transform.position - e.Npc.transform.position; look.y = 0f;
                if (look.sqrMagnitude > 0.01f && look.magnitude < 20f) e.Npc.SetFacing(look);
            }
            if (e.Righting || e.Cart == null || !player.IsAlive || player.KnockedOut || player.Mounted != null) return null;
            if (Flat(player.transform.position - e.At) > CartReach + 1.4f) return null;
            string key = GameInput.UsingGamepad ? "(A) " : "[" + InputBindings.Short(GameAction.Interact) + "] ";
            if (GameInput.InteractPressed && !GameInput.Paused) { StartCoroutine(RightCart(e)); return null; }
            return key + "ENDEREZAR EL CARRO";
        }

        /// <summary>The cart back on its wheels; the merchant pays (public for tests).</summary>
        public IEnumerator RightCart(Ev e)
        {
            if (e.Righting || e.Done || e.Cart == null) yield break;
            e.Righting = true;
            Vector3 face = e.At - player.transform.position; face.y = 0f;
            if (face.sqrMagnitude > 0.01f) player.SetFacing(face);
            player.Move(Vector3.zero);
            Quaternion from = e.Cart.rotation;
            Quaternion to = Quaternion.Euler(0f, from.eulerAngles.y, 0f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.6f)
            {
                if (e.Cart == null) yield break;
                float k = t < 0.25f ? t * 0.4f : 0.1f + (t - 0.25f) / 0.75f * 0.9f; // a heave, then over it comes
                e.Cart.rotation = Quaternion.Slerp(from, to, k * k * (3f - 2f * k));
                yield return null;
            }
            if (e.Cart != null) e.Cart.rotation = to;
            e.Done = true;
            e.Reward = 35 + 10 * e.Segment;
            Corinth.Kit.AddDenarii(e.Reward);
            Gladiator.Progression.Experience.Gain(35, "el carro del mercader");
            HealParty();
            Say("MERCADER: ¡GRACIAS, ESPARTANOS!  PAN Y VINO PARA EL CAMINO  (VIDA RECUPERADA, +" + e.Reward + " DRACMAS)", 4f);
            Debug.Log($"[EVENTS] cart at x={e.X:0} set right: +{e.Reward} drachmas, party healed");
        }

        // ------------------------------------------------------------------ the Persian riders
        public const float RidersSpring = 48f;

        void BuildRiders(Ev e, float cz, float hw)
        {
            int n = Mathf.Min(5, 3 + (e.Segment + 1) / 2);
            var m = dir.Messenger;
            for (int j = 0; j < n; j++)
            {
                float x = e.X + 6f + (j % 2) * 3.5f + Random.Range(-0.5f, 0.5f);
                float z = Journey.CenterZ(x) + (j - (n - 1) * 0.5f) * 2.8f;
                Vector3 pos = new Vector3(x, 0f, z);
                if (Physics.Raycast(pos + Vector3.up * 3f, Vector3.down, out var hit, 6f, Ragdoll.WorldMask, QueryTriggerInteraction.Ignore)) pos.y = hit.point.y;
                var go = ModelProps.Spawn(null, "horse", pos, 2.05f, 270f + 180f, j % 2 == 0 ? new Color(0.36f, 0.27f, 0.22f) : new Color(0.55f, 0.52f, 0.5f));
                if (go == null) continue;
                AnimalLife.Add(go, "horse", AnimalLife.Kind.Tethered);
                var horse = HorseRide.Make(go, null);
                e.Props.Add(go);
                var f = boot.SpawnPersian(pos + Vector3.up * 0.05f, 1 + e.Segment, j);
                f.DisplayName = j == 0 ? "Capitan persa" : "Jinete persa";
                f.Health.SetMax(f.Health.Max * (j == 0 ? 2.6f : 1.7f), true); // up there they are hard to reach
                if (j == 0) e.Leader = f;
                if (!f.TryMount(horse, true)) { Debug.LogWarning("[EVENTS] a Persian rider could not get on his horse"); }
                var ai = f.gameObject.AddComponent<RiderAI>();
                ai.Ignore = m;
                var foot = f.GetComponent<EnemyAI>();
                if (foot != null) { foot.enabled = false; foot.Ignore = m; }
                e.Foes.Add(f);
            }
        }

        void Riders(Ev e)
        {
            if (!e.Sprung)
            {
                bool go = LeadX() > e.X - RidersSpring;
                foreach (var f in e.Foes)
                    if (f != null && (!f.IsAlive || f.Health.Current < f.Health.Max - 0.01f || Flat(player.transform.position - f.transform.position) < 25f)) go = true;
                if (go) SpringRiders(e);
                return;
            }
            if (AllDown(e))
            {
                e.Done = true;
                e.Reward = 45 + 10 * e.Segment;
                Corinth.Kit.AddDenarii(e.Reward);
                Gladiator.Progression.Experience.Gain(80, "los jinetes persas");
                Say("EL CAPITAN PERSA LLEVABA PLATA DEL REY:  +" + e.Reward + " DRACMAS   (SUS CABALLOS SON VUESTROS)", 4f);
                Debug.Log($"[EVENTS] riders at x={e.X:0} beaten: +{e.Reward} drachmas");
            }
        }

        /// <summary>The riders come down the road at the gallop (public for tests).</summary>
        public void SpringRiders(Ev e)
        {
            if (e.Sprung) return;
            e.Sprung = true;
            foreach (var f in e.Foes)
            {
                var ai = f != null ? f.GetComponent<RiderAI>() : null;
                if (ai != null) ai.Active = true;
            }
            hud?.ShowBanner("¡JINETES PERSAS!", "UN GOLPE FUERTE O LA LANZA LOS DERRIBA DEL CABALLO", new Color(1f, 0.45f, 0.25f));
            StartCoroutine(HideBanner(3f));
            Debug.Log($"[EVENTS] riders at x={e.X:0}: {e.Foes.Count} Persian horsemen charge");
        }

        // ------------------------------------------------------------------ shared
        static bool AllDown(Ev e)
        {
            foreach (var f in e.Foes) if (f != null && f.IsAlive) return false;
            return true;
        }

        void HealParty()
        {
            if (player != null) player.Health.Heal(player.Health.Max);
            var m = dir.Messenger;
            if (m != null && m.IsAlive) m.Health.Heal(m.Health.Max);
            if (boot != null) foreach (var a in boot.Allies) if (a != null && a.IsAlive) a.Health.Heal(a.Health.Max);
        }

        void Say(string s, float t) => hud?.ShowMessage(s, t);

        IEnumerator HideBanner(float t) { yield return new WaitForSeconds(t); hud?.HideBanner(); }

        void Tidy(Ev e)
        {
            if (e.Props.Count == 0 && e.Npc == null) return;
            foreach (var p in e.Props)
            {
                if (p == null) continue;
                var hr = p.GetComponent<HorseRide>();
                if (hr != null && hr.Rider != null) continue; // somebody rides it away: it goes with him
                Destroy(p);
            }
            e.Props.Clear();
            if (e.Npc != null) Destroy(e.Npc.gameObject);
            e.Npc = null;
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }
    }

    /// <summary>
    /// A wolf: a fighter like any other underneath (it is hit, it bites with the sword it carries, the AI drives it),
    /// with the man's body hidden and the generated wolf model in its place, trotting and running with its baked poses,
    /// lunging when it bites, on its side when it dies.
    /// </summary>
    public class WolfBody : MonoBehaviour
    {
        public const float Height = 0.95f;
        Fighter f;
        GameObject body;
        AnimalLife life;
        float lunge, hideClock;
        bool dead, biting;
        Vector3 fwd = Vector3.back;

        /// <summary>How big the wolf's body is drawn (the alpha of a pack is bigger).</summary>
        public float Size = 1f;

        public static Fighter Spawn(ArenaBootstrap boot, Vector3 pos, int k, int seg, bool alpha = false)
        {
            var look = CharacterAppearance.Random(new System.Random(5100 + k * 31 + seg * 7), false);
            string name = alpha ? "Lobo alfa" : "Lobo";
            look.Name = name; look.Helmet = false;
            var f = CharacterFactory.Create(name, look, pos, Quaternion.LookRotation(Vector3.left), 1, ArmorSet.Empty);
            f.Equip(WeaponFactory.Create(WeaponLibrary.Gladius)); // the bite
            f.VanishWeaponsOnDeath = true; // nothing to pick up from a dead wolf
            f.DisarmResistance = 1f;
            Gladiator.Progression.StatEffects.ApplyToEnemy(f, 1 + seg, true);
            f.Health.SetMax(f.Health.Max * 0.38f, true);
            var ai = f.gameObject.AddComponent<EnemyAI>();
            ai.Aggression = 1.3f; ai.BlockChance = 0f; ai.DodgeChance = 0.3f; ai.DuckChance = 0f; ai.KickChance = 0f; ai.NoKicks = true;
            ai.TauntChance = 0f; ai.ComboChance = 0f; ai.PowerChargeChance = 0f; ai.HeavyChance = 0.15f;
            var wb = f.gameObject.AddComponent<WolfBody>();
            f.BodyKg = 35f;
            if (alpha)
            {
                // the leader of the pack: twice the life and twice the bite
                f.Health.SetMax(f.Health.Max * 2f, true);
                f.DamageMultiplier *= 2f;
                ai.Aggression = 1.45f; ai.DodgeChance = 0.35f; ai.HeavyChance = 0.3f;
                wb.Size = 1.45f;
                f.BodyKg = 55f;
            }
            if (boot != null) boot.Enemies.Add(f);
            return f;
        }

        void Start()
        {
            f = GetComponent<Fighter>();
            body = ModelProps.Spawn(null, "wolf", transform.position, Height * Size, 0f, null, true, 0.01f);
            if (body == null) { enabled = false; return; } // no model: it stays a man in rags
            fwd = AnimalLife.FwdOf("wolf");
            body.transform.SetParent(transform, true);
            life = AnimalLife.Add(body, "wolf", AnimalLife.Kind.Mount);
            if (life != null) life.SetRidden(true);
            Hide();
            Gladiator.Audio.AudioManager.At3D("wolf_howl", transform.position, 1f);
        }

        void Hide()
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (body == null || !r.transform.IsChildOf(body.transform)) r.forceRenderingOff = true;
        }

        void LateUpdate()
        {
            if (body == null || f == null) return;
            float dt = Time.deltaTime;
            if ((hideClock -= dt) <= 0f) { hideClock = 0.5f; Hide(); }
            Vector3 ground = transform.position;
            Vector3 dir = transform.forward; dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward;
            dir.Normalize();
            Quaternion face = Quaternion.LookRotation(dir) * Quaternion.Inverse(Quaternion.LookRotation(fwd));
            if (!f.IsAlive)
            {
                if (!dead) { dead = true; if (life != null) life.Drive(0f, 1f); }
                if (f.HauledBy != null)
                {
                    // carried: across the shoulders, the belly on them, the head out to the right
                    Transform h = f.HauledBy.transform;
                    Vector3 hf = h.forward; hf.y = 0f; hf = hf.sqrMagnitude > 1e-4f ? hf.normalized : Vector3.forward;
                    Vector3 side = Vector3.Cross(Vector3.up, hf);
                    float top = f.Rag != null && f.Rag.Hips != null ? f.Rag.Hips.position.y + 0.08f : h.position.y + 1.5f; // the shoulders (the root of another player's copy may be off his feet)
                    body.transform.SetPositionAndRotation(new Vector3(h.position.x, top - 0.45f * Height * Size, h.position.z) - hf * 0.16f,
                        Quaternion.LookRotation(side) * Quaternion.Inverse(Quaternion.LookRotation(fwd)));
                    return;
                }
                // over on its side (up in the air when thrown)
                float lift = f.Rag != null && f.Rag.Active && f.Rag.Hips != null ? Mathf.Max(0.18f, f.Rag.Hips.position.y - ground.y - 0.3f) : 0.18f;
                body.transform.SetPositionAndRotation(ground + Vector3.up * lift, Quaternion.AngleAxis(84f, dir) * face);
                return;
            }
            float speed = 0f;
            if (f.Controller != null && f.Controller.enabled) { var v = f.Controller.velocity; v.y = 0f; speed = v.magnitude; }
            if (f.IsAttacking && !biting) Gladiator.Audio.AudioManager.At3D("wolf_growl", transform.position + Vector3.up * 0.6f, 0.9f); // it snarls as it lunges
            biting = f.IsAttacking;
            lunge = Mathf.MoveTowards(lunge, f.IsAttacking ? 1f : 0f, dt * (f.IsAttacking ? 7f : 4f));
            float l = Mathf.Sin(lunge * Mathf.PI * 0.5f);
            if (life != null) life.Drive(f.IsAttacking ? 6f : speed, dt);
            body.transform.SetPositionAndRotation(ground + dir * (0.55f * l) + Vector3.up * (0.12f * l),
                                                  Quaternion.AngleAxis(-10f * l, Vector3.Cross(Vector3.up, dir)) * face);
        }
    }
}
