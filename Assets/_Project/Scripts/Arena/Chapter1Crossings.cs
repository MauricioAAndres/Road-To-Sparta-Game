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
    /// The end of chapter I seen: how the Spartan goes over the frontier wall, by the way he chose. Teon's boat out of
    /// the fishing port, round the wall's end in the sea, ashore on the beach beyond; Cleon's cart with the Spartan under
    /// the straw, stopped and searched at the gates of Boeotia, and on through them; the five crouching through the
    /// river under the burnt grate while a sentry's torch goes by above; the crack at the end of the mine up into the
    /// night past the wall. Each player sees it in his own game (the end of the chapter reaches all); E skips it.
    /// </summary>
    public class Chapter1Crossings : MonoBehaviour
    {
        public static Chapter1Crossings Instance { get; private set; }
        Fighter player; GameHUD hud;
        /// <summary>Which shot is on screen now ("boat_1"...): the tests take their pictures by it.</summary>
        public string Stage { get; private set; }
        public bool Playing { get; private set; }
        /// <summary>A crossing on screen: the map's other doings wait (places, borders, quests, foes, encounters).</summary>
        public static bool Busy => Instance != null && Instance.Playing;
        /// <summary>One of the people in the crossing (the village keeps its hands off him).</summary>
        public static bool Holds(Fighter f) => Instance != null && Instance.Playing && Instance.borrowed.Contains(f);
        bool skip;
        Camera cam; ArenaCamera arenaCam;
        readonly List<GameObject> temp = new List<GameObject>();
        readonly List<Fighter> seated = new List<Fighter>();
        readonly List<Fighter> borrowed = new List<Fighter>();

        public static Chapter1Crossings Attach(GameObject host, Fighter p, GameHUD h)
        {
            var c = host.AddComponent<Chapter1Crossings>();
            c.player = p; c.hud = h;
            Instance = c;
            return c;
        }
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Tests: as if E were pressed.</summary>
        public void Skip() { if (Playing) skip = true; }
        void Update() { if (Playing && Time.time > skipFrom && GameInput.InteractPressed) skip = true; }
        float skipFrom;

        /// <summary>The crossing by this way, start to end (from black, to black).</summary>
        public IEnumerator Play(string way)
        {
            if (Playing || player == null) yield break;
            Playing = true; skip = false; skipFrom = Time.time + 1f;
            var pc = player.GetComponent<PlayerController>();
            bool pcWas = pc != null && pc.enabled;
            if (pc != null) pc.enabled = false;
            player.Move(Vector3.zero); player.SetBlock(false);
            if (player.Mounted != null) player.Dismount();
            cam = Camera.main; arenaCam = cam != null ? cam.GetComponent<ArenaCamera>() : null;
            if (arenaCam != null) arenaCam.enabled = false;
            var land = Chapter1Land.Instance;
            if (land != null && cam != null) land.Viewer = cam.transform;
            Debug.Log($"[CROSS] the crossing by the {way} begins");
            hud?.ShowMessage((GameInput.UsingGamepad ? "(A)" : "[E]") + " SALTAR", 3f);
            switch (way)
            {
                case "boat": yield return Boat(); break;
                case "cart": yield return Cart(); break;
                case "mine": yield return Mine(); break;
                default: yield return Grate(); break;
            }
            yield return Fade(1f, 0.8f);
            // all back as it was (the end card follows, then Thebes)
            foreach (var f in seated) Unseat(f);
            seated.Clear();
            foreach (var f in borrowed) if (f != null) { f.Move(Vector3.zero); f.SetCrouch(false); }
            borrowed.Clear();
            foreach (var g in temp) if (g != null) Destroy(g);
            temp.Clear();
            ShowBody(player, true);
            player.SetCrouch(false);
            if (arenaCam != null) arenaCam.enabled = true;
            if (land != null) land.Viewer = player.transform;
            if (pc != null) pc.enabled = pcWas;
            hud?.HideBanner();
            Debug.Log($"[CROSS] the crossing by the {way} ends{(skip ? " (skipped)" : "")}");
            Stage = null;
            Playing = false;
        }

        // ------------------------------------------------------------------ the boat
        IEnumerator Boat()
        {
            var boat = BuildBoat();
            Vector3 east = Vector3.right;
            // the five on the benches, Teon at the stern with his oar
            Seat(player, boat, new Vector3(0.35f, 0.62f, 1.7f));
            int k = 0;
            foreach (var f in Party())
            {
                Vector3 at = new Vector3(k % 2 == 0 ? -0.4f : 0.4f, 0.62f, k < 2 ? 0.55f : -0.65f);
                if (k == 0) at = new Vector3(-0.35f, 0.62f, 1.7f);
                Seat(f, boat, at); k++;
            }
            var teon = Folk("Teon");
            if (teon != null) { Borrow(teon); Stand(teon, boat, new Vector3(0f, 0.18f, -2.75f), Quaternion.identity); }

            // 1. out of the port at dusk
            Vector3 a0 = Sea(222f, 6f), a1 = a0 + east * 26f + Vector3.back * 6f;
            Place(boat, a0, a1 - a0);
            Stage = "boat_1";
            hud?.ShowBanner("LA BARCA DE TEON", "SALE DEL PUERTO CON LA ULTIMA LUZ", new Color(0.7f, 0.85f, 1f));
            System.Action onBoat = () => Look(boat.position - boat.forward * 9f + boat.right * 6f + Vector3.up * 4.5f, boat.position + Vector3.up * 1f);
            onBoat();
            yield return Fade(0f, 0.8f);
            yield return Sail(boat, a0, a1, 5f, onBoat);
            hud?.HideBanner();
            if (teon != null) Say(teon, "REMAD SI QUEREIS, ESPARTANOS. CON ESTE VIENTO DEL NORTE, EN UNA NOCHE ESTAMOS AL OTRO LADO.", 4f);
            // 2. down the coast in the open sea
            yield return Fade(1f, 0.5f);
            Vector3 b0 = Sea(420f, 70f), b1 = Sea(452f, 70f);
            Stage = "boat_2";
            yield return Fade(0f, 0.5f, () => Look(b0 + east * 12f + Vector3.up * 5f + Vector3.forward * 4f, b0));
            yield return Sail(boat, b0, b1, 4.5f, () => Look(boat.position + east * 12f + Vector3.up * 5f + Vector3.forward * 4f, boat.position));
            // 3. round the wall's end in the sea, under its last tower
            yield return Fade(1f, 0.5f);
            Vector3 wallEnd = new Vector3(Chapter1Gen.WorldX(1086f), 0f, Chapter1Gen.WorldZ(610f));
            wallEnd.y = Mathf.Max(0f, Chapter1Land.HeightAt(wallEnd.x, wallEnd.z)) + 4f;
            Vector3 c0 = Sea(598f, 38f), c1 = Sea(628f, 38f);
            Stage = "boat_3";
            hud?.ShowBanner("LA MURALLA DE BEOCIA", "TERMINA EN EL MAR. ALLI NADIE VIGILA LAS OLAS", new Color(0.7f, 0.85f, 1f));
            yield return Fade(0f, 0.5f, () => Look(c0 + east * 34f + Vector3.up * 9f + Vector3.back * 8f, wallEnd));
            yield return Sail(boat, c0, c1, 6f, () => Look(boat.position + east * 30f + Vector3.up * 9f + Vector3.forward * 2f, Vector3.Lerp(wallEnd, boat.position, 0.55f)));
            hud?.HideBanner();
            // 4. ashore on the beach past the wall
            yield return Fade(1f, 0.5f);
            Vector3 land = Way("boat", Chapter1Places.Spot("gates"));
            Vector3 d1 = land; for (int i = 0; i < 40 && Chapter1Land.HeightAt(d1.x, d1.z) > -0.35f; i++) d1 += east * 1.5f;
            d1.y = 0.02f; Vector3 d0 = d1 + east * 12f;
            Stage = "boat_4";
            Place(boat, d0, d1 - d0);
            System.Action shore = () => Look(Vector3.Lerp(land, d1, 0.5f) + Vector3.up * 3f + Vector3.forward * 9f, boat.position + Vector3.up * 0.8f);
            yield return Fade(0f, 0.5f, shore);
            yield return Sail(boat, d0, d1, 3.5f, shore);
            // they jump down into the shallows and walk up the beach
            foreach (var f in new List<Fighter>(seated)) Unseat(f);
            seated.Clear();
            k = 0;
            foreach (var f in Everyone())
            {
                Vector3 at = Ground(land + east * (3f + (k % 3) * 1.2f) + Vector3.forward * ((k / 3) * 1.4f - 0.7f));
                Chapter1Director.Put(f, at); k++;
            }
            if (teon != null) Say(teon, "QUE LOS DIOSES OS GUARDEN. YO VUELVO ANTES DE QUE AMANEZCA.", 3f);
            yield return Walk(Everyone(), -east, 3f, false, () => Look(land + Vector3.up * 2.5f - east * 9f + Vector3.forward * 4f, land + east * 2f));
        }

        Transform BuildBoat()
        {
            var root = new GameObject("TeonBoat").transform;
            temp.Add(root.gameObject);
            var plank = PS2Materials.Get("wagon_plank", PS2Textures.Wood, new Color(0.62f, 0.47f, 0.32f));
            var dark = PS2Materials.Get("wagon_dark", PS2Textures.Wood, new Color(0.4f, 0.29f, 0.19f));
            var sail = PS2Materials.Get("boat_sail", PS2Textures.Cloth, new Color(0.86f, 0.8f, 0.66f));
            void B(string n, Vector3 s, Vector3 at, Material m, Quaternion? r = null) => PS2Spawn.Box(root, n, s, at, m, r);
            B("Keel", new Vector3(1.9f, 0.16f, 6.4f), new Vector3(0f, 0.05f, 0f), dark);
            for (int s = -1; s <= 1; s += 2)
            {
                B("Side", new Vector3(0.12f, 0.75f, 5.8f), new Vector3(s * 1f, 0.38f, 0f), plank);
                B("Bow", new Vector3(0.12f, 0.85f, 1.9f), new Vector3(s * 0.55f, 0.45f, 3.4f), plank, Quaternion.Euler(0f, -s * 28f, 0f));
                B("Stern", new Vector3(0.12f, 0.8f, 1.4f), new Vector3(s * 0.62f, 0.42f, -3.25f), plank, Quaternion.Euler(0f, s * 32f, 0f));
                B("Gunwale", new Vector3(0.16f, 0.06f, 5.8f), new Vector3(s * 1f, 0.78f, 0f), dark);
            }
            B("Stem", new Vector3(0.14f, 1.3f, 0.14f), new Vector3(0f, 0.7f, 4.15f), dark, Quaternion.Euler(-18f, 0f, 0f));
            foreach (float z in new[] { 1.7f, 0.55f, -0.65f }) B("Bench", new Vector3(1.9f, 0.08f, 0.36f), new Vector3(0f, 0.55f, z), dark);
            B("Mast", new Vector3(0.14f, 4.4f, 0.14f), new Vector3(0f, 2.3f, 1.1f), dark);
            B("Yard", new Vector3(2.8f, 0.09f, 0.09f), new Vector3(0f, 4.1f, 1.18f), dark);
            B("Sail", new Vector3(2.6f, 2.6f, 0.04f), new Vector3(0f, 2.75f, 1.2f), sail, Quaternion.Euler(-6f, 0f, 0f));
            B("Oar", new Vector3(0.08f, 0.08f, 3f), new Vector3(0.5f, 0.6f, -3.6f), plank, Quaternion.Euler(18f, 12f, 0f));
            foreach (var c in root.GetComponentsInChildren<Collider>()) Destroy(c);
            return root;
        }

        /// <summary>A point of the sea off the coast at this row of the map, this many metres out (and in water).</summary>
        static Vector3 Sea(float py, float metres)
        {
            Vector3 p = new Vector3(Chapter1Gen.WorldX(Chapter1Gen.CoastX(py)) + metres, 0f, Chapter1Gen.WorldZ(py));
            for (int i = 0; i < 60 && Chapter1Land.HeightAt(p.x, p.z) > -0.8f; i++) p.x += 3f;
            p.y = 0.02f;
            return p;
        }

        static void Place(Transform t, Vector3 at, Vector3 dir)
        {
            dir.y = 0f;
            t.SetPositionAndRotation(at, Quaternion.LookRotation(dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.forward));
        }

        IEnumerator Sail(Transform boat, Vector3 a, Vector3 b, float secs, System.Action follow)
        {
            Vector3 dir = b - a; dir.y = 0f;
            for (float t = 0f; t < secs && !skip; t += Time.deltaTime)
            {
                float k = t / secs;
                Vector3 p = Vector3.Lerp(a, b, k);
                p.y = 0.02f + Mathf.Sin(t * 1.7f) * 0.06f;
                boat.SetPositionAndRotation(p, Quaternion.LookRotation(dir) * Quaternion.Euler(Mathf.Sin(t * 1.3f) * 2f, 0f, Mathf.Sin(t * 0.9f) * 3f));
                follow?.Invoke();
                yield return null;
            }
            Place(boat, b, dir);
        }

        // ------------------------------------------------------------------ the cart
        IEnumerator Cart()
        {
            Vector3 gate = Chapter1Places.BoeotiaGate;
            Vector3 north = Vector3.forward, side = Vector3.right;
            var lives = new List<AnimalLife>(); var wheels = new List<Transform>();
            var cart = Chapter1Carts.Rig("CleonCart", 1, new Color(0.45f, 0.32f, 0.22f), lives, wheels);
            temp.Add(cart.gameObject);
            var straw = PS2Materials.Get("straw", PS2Textures.Cloth, new Color(0.85f, 0.72f, 0.38f));
            var load = cart.Find("crates_sacks"); if (load != null) load.gameObject.SetActive(false);
            var cleon = Folk("Cleon");
            if (cleon != null) { Borrow(cleon); SeatAt(cleon, cart, new Vector3(-0.3f, Chapter1Carts.BenchY, Chapter1Carts.BenchZ)); }

            // 1. in the village: into the back of the cart, under the straw
            Vector3 v = Chapter1Places.Spot("village") + new Vector3(10f, 0f, -12f);
            Place(cart, Ground(v) - Vector3.up * 0.2f, -north);
            Chapter1Director.Put(player, Ground(cart.position + cart.right * 1.6f - cart.forward * 2.2f));
            player.SetFacing(-cart.right);
            Stage = "cart_1";
            hud?.ShowBanner("EL CARRO DE CLEON", "AL ANOCHECER, EN LA ALDEA", new Color(0.95f, 0.85f, 0.55f));
            yield return Fade(0f, 0.8f, () => Look(cart.position + cart.right * 6f - cart.forward * 6f + Vector3.up * 3f, cart.position - cart.forward * 1.5f + Vector3.up * 0.8f));
            if (cleon != null) Say(cleon, "ARRIBA, ESPARTANO, Y METETE BAJO LA PAJA. PASE LO QUE PASE, NI UN RUIDO.", 3.5f);
            yield return Hold(2.2f);
            SeatAt(player, cart, new Vector3(0.1f, 0.89f, -1.9f));
            ShowBody(player, false);
            var pile = PS2Spawn.Box(cart, "Straw", new Vector3(1.24f, 0.5f, 2.3f), new Vector3(0f, 1.12f, -1.5f), straw, Quaternion.Euler(0f, 0f, 2f));
            PS2Spawn.Box(cart, "Straw2", new Vector3(0.9f, 0.3f, 1.6f), new Vector3(0.05f, 1.45f, -1.55f), straw, Quaternion.Euler(0f, 8f, -3f));
            foreach (var c in cart.GetComponentsInChildren<Collider>()) Destroy(c);
            yield return Hold(1.6f);
            hud?.HideBanner();
            // 2. down the road to the gates
            yield return Fade(1f, 0.5f);
            Vector3 r0 = Ground(gate + north * 40f) - Vector3.up * 0.2f, r1 = Ground(gate + north * 9f) - Vector3.up * 0.2f;
            Stage = "cart_2";
            yield return Fade(0f, 0.5f, () => Look(r0 - north * 3f + side * 7f + Vector3.up * 3f, r0));
            yield return Roll(cart, r0, r1, 6f, lives, wheels, () => Look(cart.position - north * 2f + side * 7f + Vector3.up * 3.2f, cart.position + Vector3.up));
            // 3. the gate: a guard walks round it and pokes the straw with his spear
            var guard = Guard(Ground(gate + north * 6.5f + side * 1.8f));
            Stage = "cart_3";
            if (guard != null)
            {
                Say(guard, "¡ALTO! ¿QUE LLEVAS AHI, CAMPESINO, A ESTAS HORAS?", 3f);
                Vector3 back = cart.position - cart.forward * 3.4f;
                yield return Steer(guard, Ground(cart.position + side * 1.9f), 2.2f, () => Look(cart.position + side * 5f + north * 4f + Vector3.up * 2.6f, cart.position + Vector3.up));
                if (cleon != null) Say(cleon, "TRIGO PARA LA GUARNICION, SEÑOR. COMO CADA SEMANA.", 3f);
                yield return Steer(guard, Ground(back + side * 0.9f), 2.2f, () => Look(back + side * 4f - north * 2.5f + Vector3.up * 2.2f, cart.position + Vector3.up * 0.9f));
                guard.SetFacing(cart.position - guard.transform.position);
                Stage = "cart_4";
                yield return Hold(0.4f);
                guard.TryAttack(AttackType.Light);
                yield return Hold(1.4f);
                guard.TryAttack(AttackType.Light);
                yield return Hold(1.2f);
                Say(guard, "MMM... PAJA. PASA. Y DILE A TU MUJER QUE EL PAN DEL MES PASADO ESTABA DURO.", 3.5f);
                yield return Hold(2.6f);
            }
            // 4. on through, and out of the straw past the wall
            yield return Fade(1f, 0.5f);
            Vector3 s0 = Ground(gate - north * 9f) - Vector3.up * 0.2f, s1 = Ground(gate - north * 24f) - Vector3.up * 0.2f;
            Stage = "cart_5";
            yield return Fade(0f, 0.5f, () => Look(s1 - north * 4.5f - side * 4f + Vector3.up * 2.4f, s0));
            yield return Roll(cart, s0, s1, 4f, lives, wheels, () => Look(s1 - north * 4.5f - side * 4f + Vector3.up * 2.4f, cart.position + Vector3.up));
            Unseat(player); seated.Remove(player);
            ShowBody(player, true);
            Chapter1Director.Put(player, Ground(cart.position - cart.right * 1.6f - cart.forward * 2f));
            player.SetFacing(-north);
            if (pile != null) pile.transform.localScale = new Vector3(1f, 0.6f, 1f);
            if (cleon != null) Say(cleon, "YA ESTAS AL OTRO LADO, ESPARTANO. AQUI NO NOS HEMOS VISTO NUNCA.", 3.5f);
            yield return Walk(new List<Fighter> { player }, -north, 2.5f, false, () => Look(s1 - north * 4.5f - side * 4f + Vector3.up * 2.4f, player.transform.position + Vector3.up));
        }

        IEnumerator Roll(Transform cart, Vector3 a, Vector3 b, float secs, List<AnimalLife> horses, List<Transform> wheels, System.Action follow)
        {
            Vector3 dir = b - a; dir.y = 0f;
            float speed = dir.magnitude / secs;
            for (float t = 0f; t < secs && !skip; t += Time.deltaTime)
            {
                Vector3 p = Vector3.Lerp(a, b, t / secs);
                p.y = Chapter1Land.HeightAt(p.x, p.z);
                cart.SetPositionAndRotation(p, Quaternion.LookRotation(dir));
                foreach (var h in horses) if (h != null) h.Drive(speed, Time.deltaTime);
                foreach (var w in wheels) if (w != null) w.Rotate(Vector3.right, speed * Time.deltaTime / Chapter1Carts.WheelR * Mathf.Rad2Deg, Space.Self);
                follow?.Invoke();
                yield return null;
            }
            foreach (var h in horses) if (h != null) h.Drive(0f, Time.deltaTime);
        }

        Fighter Guard(Vector3 at)
        {
            var boot = FindAnyObjectByType<ArenaBootstrap>();
            if (boot == null) return null;
            var g = boot.SpawnGreekFoe(at, 1, 2);
            boot.Enemies.Remove(g);
            Chapter1Director.Put(g, at);
            foreach (var ai in g.GetComponents<EnemyAI>()) ai.enabled = false;
            g.Harmless = true; g.Health.Unkillable = true; g.TeamId = player.TeamId;
            g.DisplayName = "Guardia tebano";
            temp.Add(g.gameObject);
            return g;
        }

        IEnumerator Steer(Fighter f, Vector3 to, float secs, System.Action follow)
        {
            for (float t = 0f; t < secs && !skip; t += Time.deltaTime)
            {
                Vector3 d = to - f.transform.position; d.y = 0f;
                if (d.magnitude > 0.4f) { f.WalkMode = true; f.Move(d.normalized); f.SetFacing(d); } else f.Move(Vector3.zero);
                follow?.Invoke();
                yield return null;
            }
            f.Move(Vector3.zero);
        }

        // ------------------------------------------------------------------ the burnt grate
        IEnumerator Grate()
        {
            Vector3 g = Chapter1Places.Marks.TryGetValue("wall_grate0", out var m) ? m : Chapter1Places.BoeotiaGate;
            Vector3 south = Way("grate", g - Vector3.forward * 12f);
            Vector3 dir = south - g; dir.y = 0f; dir = dir.sqrMagnitude > 1f ? dir.normalized : Vector3.back;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            var all = Everyone();
            // 1. down to the river, crouching, to the black arch where the grate was
            int k = 0;
            foreach (var f in all) { Chapter1Director.Put(f, Ground(g - dir * (11f + (k / 2) * 1.6f) + side * ((k % 2) * 1.2f - 0.6f))); f.SetFacing(dir); k++; }
            Stage = "grate_1";
            hud?.ShowBanner("BAJO LA REJA QUEMADA", "DE NOCHE, CON EL AGUA AL PECHO", new Color(0.7f, 0.8f, 1f));
            yield return Fade(0f, 0.8f, () => Look(g - dir * 18f + side * 5f + Vector3.up * 2.4f, g + Vector3.up * 1.5f));
            Say(Chapter1Places.Messengers[0], "AGACHAOS Y NI UNA PALABRA. ARRIBA HAY UN CENTINELA CON ANTORCHA.", 3.5f);
            // the sentry's torch above the arch
            var torch = Ch1Blaze.Make(null, g + Vector3.up * 9.5f - side * 6f, 0.35f, true);
            if (torch != null) temp.Add(torch.gameObject);
            yield return Walk(all, dir, 5f, true, () =>
            {
                if (torch != null) torch.transform.position = g + Vector3.up * 9.5f + side * (Mathf.PingPong(Time.time * 1.2f, 12f) - 6f);
                Look(g - dir * 18f + side * 5f + Vector3.up * 2.4f, g + Vector3.up * 1.5f);
            });
            hud?.HideBanner();
            // 2. out on the other side, under the wall, still crouching; then up
            yield return Fade(1f, 0.5f);
            k = 0;
            foreach (var f in all) { Chapter1Director.Put(f, Ground(g + dir * (3f + (k / 2) * 1.4f) + side * ((k % 2) * 1.2f - 0.6f))); f.SetFacing(dir); k++; }
            if (torch != null) torch.transform.position = g + Vector3.up * 9.5f + side * 4f;
            Stage = "grate_2";
            yield return Fade(0f, 0.5f, () => Look(g + dir * 16f - side * 4f + Vector3.up * 2.2f, g + Vector3.up * 2.5f));
            yield return Walk(all, dir, 4.5f, true, () =>
            {
                if (torch != null) torch.transform.position = g + Vector3.up * 9.5f + side * (4f - Mathf.PingPong(Time.time * 1.2f, 8f));
                Look(g + dir * 16f - side * 4f + Vector3.up * 2.2f, g + dir * 4f + Vector3.up * 1.5f);
            });
            Stage = "grate_3";
            foreach (var f in all) f.SetCrouch(false);
            Say(Chapter1Places.Messengers[0], "ESTAMOS DENTRO DE BEOCIA. NADIE NOS HA VISTO... QUE SIGA ASI.", 3f);
            yield return Hold(2.5f);
        }

        // ------------------------------------------------------------------ the mine
        IEnumerator Mine()
        {
            Vector3 mine = Chapter1Places.Spot("mine");
            float px = Chapter1Gen.PixelX(mine.x);
            Vector3 outAt = Ground(new Vector3(mine.x, 0f, Chapter1Gen.WorldZ(WallPy(px) + 14f)));
            // the crack among the rocks, black, and the Spartan coming up out of it
            var rock = PS2Materials.Get("crack_rock", PS2Textures.Stone, new Color(0.42f, 0.4f, 0.38f));
            var dark = PS2Materials.Get("crack_dark", PS2Textures.Stone, new Color(0.05f, 0.05f, 0.05f));
            var crack = new GameObject("MineCrack").transform; temp.Add(crack.gameObject);
            crack.position = outAt - Vector3.up * 0.2f;
            PS2Spawn.Box(crack, "Hole", new Vector3(1.6f, 0.06f, 2.2f), new Vector3(0f, 0.04f, 0f), dark);
            for (int r = 0; r < 6; r++)
            {
                float a = (r + 0.3f) / 6f * Mathf.PI * 2f;
                var b = ModelProps.Spawn(crack, "boulder_rock", Vector3.zero, 0.9f + (r % 3) * 0.45f, r * 61f, new Color(0.5f, 0.48f, 0.45f));
                if (b != null) b.transform.localPosition = new Vector3(Mathf.Cos(a) * 1.7f, -0.15f, Mathf.Sin(a) * 2f);
                else PS2Spawn.Box(crack, "Rock", new Vector3(0.9f, 0.6f, 0.8f), new Vector3(Mathf.Cos(a) * 1.5f, 0.2f, Mathf.Sin(a) * 1.8f), rock, Quaternion.Euler(r * 13f, r * 51f, r * 7f));
            }
            foreach (var c in crack.GetComponentsInChildren<Collider>()) Destroy(c);
            if (player.Controller != null) player.Controller.enabled = false;
            player.transform.SetPositionAndRotation(outAt - Vector3.up * 1.9f, Quaternion.LookRotation(Vector3.back));
            player.SetCrouch(true);
            Stage = "mine_1";
            hud?.ShowBanner("LA SALIDA DE LA MINA", "UNA GRIETA SUBE DE LAS GALERIAS HASTA LA NOCHE", new Color(0.8f, 0.75f, 0.65f));
            System.Action close = () => Look(outAt + Vector3.back * 4.5f + Vector3.right * 2.2f + Vector3.up * 1.6f, outAt + Vector3.up * 0.4f);
            yield return Fade(0f, 0.8f, close);
            for (float t = 0f; t < 3f && !skip; t += Time.deltaTime)
            {
                player.transform.position = outAt - Vector3.up * Mathf.Lerp(1.9f, 0f, Mathf.SmoothStep(0f, 1f, t / 3f));
                close();
                yield return null;
            }
            Chapter1Director.Put(player, outAt);
            if (player.Controller != null) player.Controller.enabled = true;
            hud?.HideBanner();
            // up, and away from the wall under the stars
            Stage = "mine_2";
            yield return Hold(1f);
            player.SetCrouch(false);
            Look(outAt + Vector3.back * 9f + Vector3.right * 4f + Vector3.up * 3f, outAt + Vector3.forward * 10f + Vector3.up * 4f);
            hud?.ShowMessage("AL OTRO LADO DE LA MURALLA, BAJO LAS ESTRELLAS", 3f);
            yield return Walk(new List<Fighter> { player }, Vector3.back, 3f, false, () => Look(outAt + Vector3.back * 9f + Vector3.right * 4f + Vector3.up * 3f, player.transform.position + Vector3.up));
        }

        /// <summary>The wall's row of the map at this column (pixels).</summary>
        static float WallPy(float px)
        {
            var w = Chapter1Gen.WallPts;
            for (int k = 2; k < w.Length; k += 2)
                if (px <= w[k]) { float t = Mathf.InverseLerp(w[k - 2], w[k], px); return Mathf.Lerp(w[k - 1], w[k + 1], t); }
            return w[w.Length - 1];
        }

        // ------------------------------------------------------------------ helpers
        /// <summary>Pantites' four (the messenger and his three).</summary>
        List<Fighter> Party()
        {
            var l = new List<Fighter>();
            foreach (var f in Chapter1Main.Escort()) if (f != null) { Borrow(f); l.Add(f); }
            return l;
        }
        List<Fighter> Everyone() { var l = new List<Fighter> { player }; l.AddRange(Party()); return l; }

        void Borrow(Fighter f)
        {
            if (!f.gameObject.activeSelf) f.gameObject.SetActive(true);
            if (f.InActivity) f.StopActivity();
            if (!borrowed.Contains(f)) borrowed.Add(f);
        }

        static Fighter Folk(string name)
        {
            var T = Chapter1Things.Instance; if (T == null) return null;
            foreach (var f in T.Folk) if (f != null && f.DisplayName == name) return f;
            return null;
        }

        static Vector3 Way(string id, Vector3 or)
        {
            foreach (var w in Chapter1Main.Ways()) if (w.id == id) return w.at;
            return or;
        }

        static Vector3 Ground(Vector3 p) { p.y = Mathf.Max(Chapter1Land.HeightAt(p.x, p.z), -1.2f) + 0.2f; return p; }

        /// <summary>Sat on something that moves (OnBench: the seated pose), its hips on the seat.</summary>
        void Seat(Fighter f, Transform on, Vector3 seat)
        {
            var poser = f.GetComponentInChildren<Gladiator.Character.HumanoidPoser>();
            float hip = poser != null ? poser.HipHeight : 0.95f;
            SeatAt(f, on, new Vector3(seat.x, seat.y - hip, seat.z)); // (as the carters: the seated pose keeps the hips where they stand)
        }
        void SeatAt(Fighter f, Transform on, Vector3 local)
        {
            if (f == null) return;
            if (f.Controller != null) f.Controller.enabled = false;
            f.SetCrouch(false); f.SetBlock(false); f.Move(Vector3.zero);
            f.OnBench = true;
            f.transform.SetParent(on, false);
            f.transform.localPosition = local;
            f.transform.localRotation = Quaternion.identity;
            if (!seated.Contains(f)) seated.Add(f);
        }
        void Stand(Fighter f, Transform on, Vector3 local, Quaternion rot)
        {
            if (f.Controller != null) f.Controller.enabled = false;
            f.transform.SetParent(on, false);
            f.transform.localPosition = local; f.transform.localRotation = rot;
            if (!seated.Contains(f)) seated.Add(f);
        }
        void Unseat(Fighter f)
        {
            if (f == null) return;
            f.OnBench = false;
            f.transform.SetParent(null, true);
            Vector3 p = f.transform.position;
            f.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(f.transform.forward, Vector3.up).normalized + Vector3.forward * 1e-4f);
            Chapter1Director.Put(f, Ground(p));
            if (f.Controller != null) f.Controller.enabled = true;
        }

        static void ShowBody(Fighter f, bool on)
        {
            if (f == null) return;
            foreach (var r in f.GetComponentsInChildren<Renderer>(true)) r.enabled = on;
        }

        IEnumerator Walk(List<Fighter> who, Vector3 dir, float secs, bool crouch, System.Action follow)
        {
            foreach (var f in who) if (f != null) { f.SetCrouch(crouch); f.WalkMode = true; }
            for (float t = 0f; t < secs && !skip; t += Time.deltaTime)
            {
                foreach (var f in who) if (f != null) { f.Move(dir); f.SetFacing(dir); }
                follow?.Invoke();
                yield return null;
            }
            foreach (var f in who) if (f != null) f.Move(Vector3.zero);
        }

        IEnumerator Hold(float secs) { for (float t = 0f; t < secs && !skip; t += Time.deltaTime) yield return null; }

        void Shot(Vector3 at, Vector3 look) => Look(at, look);
        void Look(Vector3 at, Vector3 look)
        {
            if (cam == null) return;
            cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation((look - at).sqrMagnitude > 1e-4f ? look - at : Vector3.forward));
            Chapter1Land.Instance?.Prepare(at);
        }

        IEnumerator Fade(float to, float secs, System.Action before = null)
        {
            before?.Invoke();
            var f = Chapter1Foes.Instance;
            if (f != null) yield return f.FadeTo(to, skip ? 0.05f : secs);
        }

        void Say(Fighter who, string line, float secs) => Say(who != null ? who.DisplayName : "", line, secs);
        void Say(string who, string line, float secs)
        {
            if (skip) return;
            if (hud != null && hud.Dialogue != null) hud.Dialogue.Say(who.ToUpperInvariant(), line, secs); else hud?.ShowMessage(who.ToUpperInvariant() + ": " + line, secs);
        }
    }
}
