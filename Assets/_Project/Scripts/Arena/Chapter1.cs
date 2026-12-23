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
    /// Chapter I: the road to Thebes. One open land (4.6 by 2.8 km, from the drawn map) between Leonidas' camp in the
    /// pass and the gates of Thebes, with three ways through it: the mountains to the west, the hills, the coast to the
    /// east. For now only the land itself: it is walked from one end to the other, nobody lives in it yet.
    /// </summary>
    public static class Chapter1
    {
        public static bool Active;
        /// <summary>0.8 game minutes a second: a whole day (24 hours) lasts 30 minutes of play.</summary>
        public const float SetOutHour = 8f, MinutesPerSecond = 0.8f;
        public static float Hour = SetOutHour;
        /// <summary>Days gone by since setting out, and the time counted from then (hours).</summary>
        public static int Day;
        public static float Clock => Day * 24f + Hour;
        public static void Advance(float hours) { Hour += hours; while (Hour >= 24f) { Hour -= 24f; Day++; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Active = false; Hour = SetOutHour; Day = 0; }

        public static void StartOffline()
        {
            Prologue.Active = false;
            Journey.Active = false;
            Chapter3.Active = false;
            Active = true;
            Hour = SetOutHour; Day = 0;
            GameManager.Ensure().DayCycle.GoToArena(Progression.EncounterType.Waves);
        }

        /// <summary>In Leonidas' camp, looking south to the gate.</summary>
        public static Vector3 StartPos { get { var c = Chapter1Places.Spot("camp"); return c + new Vector3(0f, 0.1f, -6f); } }

        public static void Build(Transform parent)
        {
            Chapter1Land.Build(parent, StartPos);
            Chapter1Places.Build(parent);
            Physics.SyncTransforms();
        }
    }

    /// <summary>Runs chapter I: the clock, the compass, the names of the places as they are reached, the edges of the
    /// map (nobody walks out into the sea or off the land) and its end at the gate of Thebes.</summary>
    public class Chapter1Director : MonoBehaviour
    {
        public static Chapter1Director Instance { get; private set; }
        static Gladiator.Net.NetSession Net { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame ? n : null; } }
        Gladiator.Net.NetSession hooked;
        public int Downs { get; private set; }
        /// <summary>Lying on the ground, beaten: E to come back (at <see cref="RestSpot"/>), or a companion raises him.</summary>
        public bool Down { get; private set; }
        /// <summary>The last place he rested at (a fire, a bed): where he comes back after a fall.</summary>
        public Vector3 RestSpot;
        /// <summary>Where he comes back when he fell in the fort under the ruins after its way in broke (else null).</summary>
        public Vector3? Trapped;
        public int Respawns { get; private set; }
        public int Raised { get; private set; }
        readonly HashSet<int> downIds = new HashSet<int>();   // the others lying beaten
        float reviveT, syncT, allDownT;
        bool revivePrompt;
        public const float ReviveSeconds = 10f, ReviveLife = 0.3f;
        Fighter player;
        GameHUD hud;
        Vector3 safe;
        float safeT, placeT, bannerOff;
        string inPlace = "";
        bool leaving, gate;
        public readonly HashSet<string> Found = new HashSet<string>();
        public int PutBack { get; private set; }

        public void Init(Fighter p, GameHUD h)
        {
            Instance = this;
            player = p; hud = h;
            safe = p.transform.position;
            Chapter1Land.Instance.Viewer = p.transform;
            if (hud != null && hud.Compass != null)
            {
                hud.Compass.gameObject.SetActive(true);
                hud.Compass.Viewer = Camera.main != null ? Camera.main.transform : null; hud.Compass.Owner = p;
                hud.Compass.Target = Chapter1Places.BoeotiaGate;
                hud.Compass.TargetName = "TEBAS";
            }
            Chapter1Foes.Attach(gameObject, GetComponent<ArenaBootstrap>(), p, h);
            Chapter1Roads.Attach(gameObject, p); // the bridges first: the carts go over them
            Chapter1Carts.Attach(gameObject, p);
            Chapter1Things.Attach(gameObject, p, h, Net != null);
            Chapter1Village.Attach(gameObject, p, h);
            Chapter1Critters.Attach(gameObject, p);
            Chapter1Main.Attach(gameObject, p, h);
            Chapter1Quests.Attach(gameObject, p, h);
            Chapter1Encounters.Attach(gameObject, p, h, GetComponent<ArenaBootstrap>());
            Chapter1LastNight.Attach(gameObject, p, h, GetComponent<ArenaBootstrap>()); // the fight before the crossing
            Chapter1Crossings.Attach(gameObject, p, h); // the crossing itself, seen // what one comes upon on the roads; Filon the pedlar
            Chapter1Allies.Attach(gameObject, p, h, GetComponent<ArenaBootstrap>()); // the allied Greeks' camps: their jobs, their strong men
            Chapter1Map.Attach(gameObject, h);
            // a fallen hoplite lies there: E to come back at his last resting place (together: a companion can raise him)
            p.Health.Unkillable = true;
            RestSpot = Chapter1.StartPos;
            Chapter1Saver.Attach(gameObject, p, this); // the chapter as he left it (his last rest, the quests, the clock)
            StartCoroutine(Opening());
        }

        void OnDestroy()
        {
            if (hooked != null) hooked.GameMessage -= OnNet;
            if (Instance == this) Instance = null;
            DayNightCycle.ForcedHour = null;
            DayNightCycle.Underground = false;
            Fighter.HillStick = 0f;
        }

        IEnumerator Opening()
        {
            yield return new WaitForSeconds(1.2f);
            if (hud != null) hud.ShowBanner("CAPITULO I:  EL CAMINO A TEBAS", "AL SUR ESTA TEBAS.  TRES CAMINOS LLEVAN A ELLA: LA MONTAÑA, LAS COLINAS Y LA COSTA", new Color(1f, 0.8f, 0.25f));
            bannerOff = Time.time + 6f;
            yield return new WaitForSeconds(6.5f);
            if (player != null && player.Mounted == null) hud?.ShowMessage("HAY CABALLOS JUNTO A LA ENTRADA DEL CAMPAMENTO", 4f);
            // the men of the camp have things to tell before he sets out
            yield return new WaitForSeconds(4.5f);
            hud?.ShowMessage("ANTES DE PARTIR, HABLA CON LOS HOMBRES DEL CAMPAMENTO (E)", 4f);
        }

        void Update()
        {
            if (player == null) return;
            float dt = Time.deltaTime;
            Chapter1.Advance(dt * Chapter1.MinutesPerSecond / 60f);
            // together: the host's clock is everybody's
            var nt = Net;
            if (nt != null && nt.IsHost && (syncT -= dt) <= 0f) { syncT = 2f; nt.Send("C1T", Chapter1.Day + "|" + Gladiator.Net.NetSession.F(Chapter1.Hour)); }
            DayNightCycle.ForcedHour = Chapter1.Hour;
            Vector3 p = player.transform.position;
            bool under = Chapter1Foes.Inside != null;
            if (!under) Mist(p, dt);
            if (bannerOff > 0f && Time.time > bannerOff) { bannerOff = 0f; hud?.HideBanner(); }
            bool seen = Chapter1Crossings.Busy; // (the crossing seen: no borders, no places found on the way)
            if (!under && !Down && !seen) Bounds(p, dt);
            if (!seen && (placeT -= dt) <= 0f) { placeT = 0.4f; Places(p); }
            // (the chapter ends over the wall of Thebes: Chapter1Main)
            if (hud != null && Time.frameCount % 20 == 0)
                hud.SetStatus(Journey.Clock(Chapter1.Hour) + "   " + (Chapter1Foes.InsideName ?? Region(p)));
            // beaten: to the ground (E: back at the last resting place; together, a companion can raise him); not in a duel
            bool InDuel = Gladiator.Net.NetDuel.InDuel;
            if (!Down && player.IsAlive && player.Health.Current <= 1.01f && !leaving && !InDuel) GoDown();
            if (Down)
            {
                if (!player.KnockedOut) player.KnockDown(-player.transform.forward, 1e5f);
                if (SplitMate.FirstPressed()) Respawn(); // (split screen: the first player's E only)
                // together: when all are down, all come back
                if (nt != null && nt.IsHost && downIds.Count >= nt.Players.Count - 1)
                {
                    if ((allDownT += dt) > 2.5f) { allDownT = 0f; nt.Send("C1ALL", "1"); Respawn(); }
                }
                else allDownT = 0f;
            }
            else Raise(dt);
            var n = Net;
            if (n != hooked) { if (hooked != null) hooked.GameMessage -= OnNet; hooked = n; if (n != null) n.GameMessage += OnNet; }
        }

        float mist;
        /// <summary>The mountains' mist: thick early and late in the day, up where it is wild; at noon the air is clear and
        /// the lookouts see the whole land.</summary>
        void Mist(Vector3 p, float dt)
        {
            float px = Chapter1Gen.PixelX(p.x), py = Chapter1Gen.PixelY(p.z), h = Chapter1.Hour;
            float high = Mathf.InverseLerp(62f, 105f, p.y) * Chapter1Gen.Wild(px, py);
            float time = h < 12f ? Mathf.InverseLerp(11f, 8f, h) : Mathf.InverseLerp(16f, 19f, h);
            mist = Mathf.MoveTowards(mist, high * Mathf.Max(0.12f, time), dt * 0.12f);
            RenderSettings.fogStartDistance = Mathf.Lerp(320f, 25f, mist);
            RenderSettings.fogEndDistance = Mathf.Lerp(2900f, 520f, mist);
        }

        IEnumerator Again()
        {
            hud?.ShowBanner("HAS CAIDO", "VUELVES AL CAMPAMENTO DE LEONIDAS", new Color(1f, 0.4f, 0.3f));
            yield return new WaitForSeconds(3.5f);
            Chapter1.StartOffline();
        }

        /// <summary>Which of the three ways the player is in.</summary>
        public static string Region(Vector3 p)
        {
            float px = Chapter1Gen.PixelX(p.x), py = Chapter1Gen.PixelY(p.z);
            if (py < 236f && px > 480f && px < 700f) return "EL PASO DE LAS TERMOPILAS";
            if (py > 600f) return "LA LLANURA DE BEOCIA";
            float west = 408f + Mathf.Max(0f, py - 520f) * 0.9f;
            if (px < west) return "EL SENDERO DE LAS MONTAÑAS";
            if (px > 772f) return "EL CAMINO DE LA COSTA";
            return "EL CAMINO DE LAS COLINAS";
        }

        void Places(Vector3 p)
        {
            float px = Chapter1Gen.PixelX(p.x), py = Chapter1Gen.PixelY(p.z);
            string now = "";
            foreach (var pl in Chapter1Gen.Places)
            {
                if (!pl.Shown) continue;
                float dy = (py - pl.Y) * (pl.Id == "thebes" ? 1.6f : 1f), r = pl.R + 4f;
                if ((px - pl.X) * (px - pl.X) + dy * dy < r * r) { now = pl.Id; break; }
            }
            if (Chapter1Foes.Inside != null) now = inPlace; // under the ground: no new names
            if (now == inPlace) return;
            inPlace = now;
            if (now == "") return;
            string name = "";
            foreach (var pl in Chapter1Gen.Places) if (pl.Id == now) name = pl.Name;
            bool first = Found.Add(now);
            if (first) { Chapter1Quests.Instance?.Set("found_" + now); Chapter1Map.Instance?.Rebuild(); } // (its name on the map from now on)
            if (now == "camp" && first) return; // the opening says it
            hud?.ShowBanner(name, first ? "LUGAR DESCUBIERTO  (" + Found.Count + ")" : Region(p), new Color(1f, 0.8f, 0.25f));
            bannerOff = Time.time + 3.2f;
            if (first) Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.3f);
            Debug.Log($"[CH1] reached {name} at {p}");
        }

        /// <summary>Out in the sea, past the edge of the map or under it: back to the last firm ground (public for tests).</summary>
        public static bool Off(Vector3 p)
        {
            float px = Chapter1Gen.PixelX(p.x), py = Chapter1Gen.PixelY(p.z);
            if (px < Chapter1Gen.PX0 + 14 || px > Chapter1Gen.PX0 + Chapter1Gen.W - 8 || py < Chapter1Gen.PY0 + 12 || py > Chapter1Gen.PY0 + Chapter1Gen.H - 8) return true;
            return p.y < -0.95f || p.y < Chapter1Land.HeightAt(p.x, p.z) - 3f;
        }

        void Bounds(Vector3 p, float dt)
        {
            if (!player.IsAlive) return;
            Vector3 feet = p - Vector3.up * player.RideLift; // in the saddle he is higher than the ground he goes on
            if (Off(feet))
            {
                PutBack++;
                hud?.ShowMessage(feet.y < -0.5f ? "EL MAR TE CIERRA EL PASO" : "POR AHI NO SE PUEDE SEGUIR", 2f);
                Put(player, safe);
                Debug.Log($"[CH1] off the land at {p}: back to {safe}");
                return;
            }
            if ((safeT -= dt) > 0f) return;
            safeT = 1f;
            if (player.IsGrounded && feet.y > -0.3f) safe = feet + Vector3.up * 0.2f;
        }

        public static void Put(Fighter f, Vector3 at)
        {
            if (f.InActivity) f.StopActivity();
            Chapter1Land.Instance?.Prepare(at);
            f.Controller.enabled = false;
            f.transform.position = at + Vector3.up * f.RideLift;
            f.Controller.enabled = true;
            // split screen: the second player comes along when the first one is put far (a door, his last rest)
            if (SplitScreen.Second != null && f != SplitScreen.Second && Instance != null && f == Instance.player) SplitMate.Follow(f, at);
        }

        void Gate(Vector3 p)
        {
            Vector3 g = Chapter1Places.BoeotiaGate, d = p - g; d.y = 0f; // (the frontier wall is shut: the chapter ends before its gates)
            bool near = d.magnitude < 9f && player.IsAlive;
            if (hud != null && near != gate) { gate = near; hud.PromptOverride = near ? (GameInput.UsingGamepad ? "(A) " : "[E] ") + "LAS PUERTAS DE BEOCIA: TERMINAR EL CAPITULO I" : null; }
            if (near && !leaving && GameInput.InteractPressed && !GameInput.Paused)
            {
                leaving = true;
                hud.PromptOverride = null;
                Net?.Send("C1END", "1"); // everybody: the end of the chapter
                StartCoroutine(End());
            }
        }

        void OnNet(int from, string type, string payload)
        {
            if (type == "C1END" && System.Array.IndexOf(Thebes.Ways, payload) >= 0) Thebes.Way = payload;
            if (type == "C1END" && !leaving) { leaving = true; if (hud != null) hud.PromptOverride = null; StartCoroutine(End()); }
            else if (type == "C1T") { var a = payload.Split('|'); if (a.Length == 2 && int.TryParse(a[0], out int d)) { Chapter1.Day = d; Chapter1.Hour = Gladiator.Net.NetSession.PF(a[1]); } }
            else if (type == "C1DN") { if (payload == "1") downIds.Add(from); else downIds.Remove(from); }
            else if (type == "C1ALL") { if (Down) Respawn(); }
            else if (type == "C1REV")
            {
                var n = Net;
                if (n != null && int.TryParse(payload, out int who) && who == n.LocalId && Down)
                {
                    var by = n.Get(from);
                    GetUp(ReviveLife);
                    Raised++;
                    hud?.ShowMessage("¡" + (by != null ? by.G.Name.ToUpperInvariant() : "UN COMPAÑERO") + " TE HA LEVANTADO!", 3f);
                }
            }
        }

        // ------------------------------------------------------------------ falling and coming back
        void GoDown()
        {
            Down = true;
            Downs++;
            if (player.Mounted != null) player.Dismount();
            player.KnockDown(-player.transform.forward, 1e5f);
            // fallen in the fort under the ruins after its way in broke: one comes back inside it, by the fallen stones
            Trapped = Chapter1Foes.Instance != null ? Chapter1Foes.Instance.TrappedSpot(player.transform.position) : null;
            string where = Trapped.HasValue ? "A LA ENTRADA DERRUMBADA DEL FUERTE" : "EN TU ULTIMO DESCANSO";
            string sub = Net != null || SplitScreen.Second != null ? "PULSA E PARA REAPARECER " + where + ", O ESPERA A QUE UN COMPAÑERO TE LEVANTE"
                                     : "PULSA E PARA REAPARECER " + where;
            hud?.ShowOwnBanner("HAS CAIDO", sub, new Color(1f, 0.4f, 0.3f));
            bannerOff = 0f;
            Net?.Send("C1DN", "1");
            Debug.Log($"[CH1] the player is down ({Downs})");
        }

        /// <summary>Back at the last resting place (a fire, a bed; at first the camp), whole again.</summary>
        public void Respawn()
        {
            if (!Down) return;
            player.WakeUp(0f);
            Vector3 back = Trapped ?? RestSpot;
            Chapter1Foes.Instance?.SetUnder(back);
            Put(player, back);
            player.Health.Heal(player.Health.Max);
            Down = false;
            Respawns++;
            hud?.HideBanner();
            Net?.Send("C1DN", "0");
            hud?.ShowMessage(Trapped.HasValue ? "VUELVES A LA ENTRADA DERRUMBADA DEL FUERTE: NO HAY OTRA SALIDA QUE SEGUIR ADELANTE" : "VUELVES A TU ULTIMO DESCANSO", 3f);
            Debug.Log($"[CH1] the player comes back at {back}{(Trapped.HasValue ? " (inside the fort, its way in fallen)" : "")}");
            Trapped = null;
        }

        /// <summary>Raised where he lies, with a little life (a companion held E over him).</summary>
        void GetUp(float life)
        {
            if (!Down) return;
            player.WakeUp(0.6f);
            player.Health.Heal(player.Health.Max * life);
            Down = false;
            hud?.HideBanner();
            Net?.Send("C1DN", "0");
        }

        /// <summary>Together: holding E over a companion who lies beaten raises him after 10 seconds.</summary>
        void Raise(float dt)
        {
            var n = Net;
            var av = n != null ? GetComponent<Gladiator.Net.NetAvatars>() : null;
            Gladiator.Net.RemoteFighter near = null;
            if (av != null && player.IsAlive && !player.KnockedOut)
                foreach (var r in av.Remotes)
                    if (r != null && r.Fighter != null && downIds.Contains(r.PlayerId) && (r.Fighter.transform.position - player.transform.position).magnitude < 2.4f) { near = r; break; }
            if (near == null)
            {
                reviveT = 0f;
                if (revivePrompt) { revivePrompt = false; if (hud != null) hud.PromptOverride = null; }
                return;
            }
            string key = GameInput.UsingGamepad ? "(A)" : "E";
            if (GameInput.InteractHeld && !GameInput.Paused) reviveT += dt; else reviveT = 0f;
            if (hud != null) { hud.PromptOverride = reviveT > 0f ? "LEVANTANDO A " + near.Fighter.DisplayName.ToUpperInvariant() + "...  " + Mathf.FloorToInt(reviveT / ReviveSeconds * 100f) + "%" : "MANTEN " + key + " PARA LEVANTAR A " + near.Fighter.DisplayName.ToUpperInvariant(); revivePrompt = true; }
            if (reviveT >= ReviveSeconds)
            {
                reviveT = 0f;
                n.Send("C1REV", near.PlayerId.ToString());
                downIds.Remove(near.PlayerId);
                hud?.ShowMessage("¡HAS LEVANTADO A " + near.Fighter.DisplayName.ToUpperInvariant() + "!", 2.5f);
                Debug.Log($"[CH1] raised player {near.PlayerId}");
            }
        }

        public bool IsDown(int playerId) => downIds.Contains(playerId);

        /// <summary>For the tests: a companion's game says this player raised him (as if he held E over him for 10 s).</summary>
        public void DebugRaised() { GetUp(ReviveLife); Raised++; }

        /// <summary>The end of chapter I (up the wall of Thebes), in every game.</summary>
        public void Finish()
        {
            if (leaving) return;
            leaving = true;
            if (hud != null) hud.PromptOverride = null;
            Net?.Send("C1END", Thebes.Way); // (and by which way: the host takes everybody on by it)
            StartCoroutine(End());
        }

        IEnumerator End()
        {
            Chapter1Saver.Instance?.Finish();
            // how he goes over, seen (everybody, each in his own game)
            if (Chapter1Crossings.Instance != null) { hud?.HideBanner(); yield return Chapter1Crossings.Instance.Play(Thebes.Way); }
            // the clothes the five wear over the wall: the villagers' only when they had no mercenary's
            { var Qe = Chapter1Quests.Instance; Thebes.Villager = Qe != null && !Qe.Has("disguise") && Qe.Has("disguise_v"); Thebes.TakePast(Qe); }
            ScreenCard.Still("ch_end", "FIN DEL CAPITULO I", "DE NOCHE, AL OTRO LADO DE LA MURALLA DE BEOCIA. PANTITES Y SUS HOPLITAS ESPERAN TU SOGA FUERA: TEBAS ESTA CERCA", "");
            Debug.Log("[CH1] over the wall of Boeotia: end of the chapter, on to Thebes");
            yield return new WaitForSecondsRealtime(4f);
            Chapter1.Active = false;
            var net = Net;
            if (net != null)
            {
                // together: the host takes everybody on to chapter II, by the way they crossed
                if (net.IsHost) net.StartArena(false, true, Gladiator.Net.NetSession.ModeChapter2, Mathf.Max(0, System.Array.IndexOf(Thebes.Ways, Thebes.Way)));
                yield break;
            }
            Thebes.StartOffline(Thebes.Way); // straight on to chapter II, inside the wall
        }
    }

    // =====================================================================================================================
    /// <summary>"-ch1test": runs the three ways from the camp to Thebes at speed, checks that the ground is solid and
    /// walkable all along, measures the frames, visits every place and takes pictures.</summary>
    public class Chapter1AutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1test") < 0) return;
            if (FindAnyObjectByType<Chapter1AutoTest>() != null) return;
            var go = new GameObject("Chapter1AutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<Chapter1AutoTest>();
        }

        static void Log(string s) => Debug.Log("[CH1TEST] " + s);
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_ch1_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
        }

        Fighter pl;
        ArenaCamera cam;

        IEnumerator View(string name, Vector3 at, Vector3 look)
        {
            // a picture from a free camera
            cam.enabled = false;
            Chapter1Land.Instance.Viewer = cam.transform;
            cam.transform.position = at; cam.transform.rotation = Quaternion.LookRotation(look - at);
            Chapter1Land.Instance.Prepare(at);
            yield return Wait(1.2f);
            yield return Shot(name);
            cam.enabled = true;
            Chapter1Land.Instance.Viewer = pl.transform;
        }

        /// <summary>Walks on foot towards a point (flat), for up to <paramref name="time"/> seconds; true when there.</summary>
        IEnumerator Walk(Vector3 to, float time, float near = 1f)
        {
            walked = false;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                Vector3 d = to - pl.transform.position; d.y = 0f;
                if (d.magnitude < near) { walked = true; break; }
                pl.Move(d.normalized); pl.SetFacing(d);
                yield return null;
            }
            pl.Move(Vector3.zero);
        }
        bool walked;

        static int Alive(Chapter1Foes.Group g) { int n = 0; foreach (var f in g.Foes) if (f != null && f.IsAlive) n++; return n; }
        static Chapter1Foes.Group G(string id) { foreach (var g in Chapter1Foes.Instance.Groups) if (g.Id == id) return g; return null; }
        static void Down(Chapter1Foes.Group g) { if (g != null) foreach (var f in g.Foes) if (f != null && f.IsAlive) f.Health.TakeDamage(f.Health.Current + 10f); }
        static int Targeting(Chapter1Foes.Group g, Fighter pl) { int n = 0; if (g != null) foreach (var f in g.Foes) { var ai = f != null ? f.GetComponent<EnemyAI>() : null; if (ai != null && ai.enabled && f.IsAlive && ai.Target == pl) n++; } return n; }

        /// <summary>Leonidas' camp: its men, the tents' beds, chests and benches; and a look at the edges of the map.</summary>
        IEnumerator Camp()
        {
            var T = Chapter1Things.Instance;
            int sitting = 0, men = 0;
            var byKind = new Dictionary<string, int>();
            if (T != null) foreach (var f in T.Folk) if (f != null) { men++; if (f.InActivity) sitting++; string kd = T.KindOf(f); byKind[kd] = byKind.TryGetValue(kd, out int c) ? c + 1 : 1; }
            var things = Chapter1Places.Things;
            var where = new Dictionary<string, int>();
            foreach (var t in things) { string k = t.Where + ":" + t.Kind; where[k] = where.TryGetValue(k, out int n) ? n + 1 : 1; }
            var keys = new List<string>(where.Keys); keys.Sort();
            Log($"camp: people {men} (expected 52: 13 of the camp, 3 hunters, 6 refugees, 15 fishermen and 8 villagers hiding, the priestess and 2 girls, Pantites and his 3) [{string.Join(", ", new List<string>(byKind.Keys).ConvertAll(k => k + " " + byKind[k]))}] sitting {sitting} (expected 7: the far ones wait until someone comes); things {things.Count}: {string.Join(", ", keys.ConvertAll(k => k + "=" + where[k]))}");
            if (T == null) yield break;
            // Leonidas' tent: its bed, a chest, a bench
            Vector3 tent = Chapter1Places.Spot("camp") + new Vector3(0f, 0f, 34f);
            Ch1Thing bed = null, chest = null, bench = null;
            foreach (var t in things) if (t.Where == "camp" && (t.Pos - tent).magnitude < 6f) { if (t.Kind == "bed" && bed == null) bed = t; if (t.Kind == "chest") chest = t; if (t.Kind == "bench") bench = t; }
            Log($"camp: in Leonidas' tent bed={bed != null} chest={chest != null} bench={bench != null}");
            yield return View("39_tienda_leonidas_dentro", tent + new Vector3(-2.6f, 2.3f, -0.4f), tent + new Vector3(1.5f, 0.4f, 0.6f));
            if (chest != null)
            {
                Vector3 tc = tent - chest.Pos; tc.y = 0f; Chapter1Director.Put(pl, chest.Pos + tc.normalized * 1.1f + Vector3.up * 0.2f);
                yield return Wait(0.5f);
                var near = T.Near();
                Log($"camp: by the chest E says '{near.label}'");
                T.Use(chest);
                yield return Wait(1.2f);
                Log($"camp: the chest open={chest.Open} lid {(chest.Lid != null ? chest.Lid.localEulerAngles.x : 0f):0} deg");
                cam.SnapToTarget();
                yield return Shot("40_cofre_abierto");
                T.Use(chest);
                yield return Wait(0.8f);
            }
            if (bench != null)
            {
                Chapter1Director.Put(pl, bench.Stand + Vector3.up * 0.1f);
                yield return Wait(0.6f);
                T.Use(bench);
                yield return Wait(1.5f);
                Log($"camp: on the bench sitting={pl.InActivity}");
                pl.StopActivity();
                yield return Wait(1.2f);
            }
            if (bed != null)
            {
                Chapter1Director.Put(pl, bed.Stand + Vector3.up * 0.1f);
                yield return Wait(0.6f);
                pl.Health.TakeDamage(pl.Health.Max * 0.6f);
                float h0 = pl.Health.Current, hour0 = Chapter1.Hour;
                T.Use(bed);
                yield return Wait(1.6f);
                bool lying = pl.InActivity, choosing = T.Choosing;
                cam.SnapToTarget();
                yield return Shot("41_cama_tienda");
                var hud0 = FindAnyObjectByType<GameHUD>();
                Log($"camp: in bed the prompt says '{hud0?.PromptOverride}'");
                T.DebugSleep(6);
                yield return Wait(3.5f);
                Log($"camp: slept lying={lying} chooser={choosing} hp {h0:0} -> {pl.Health.Current:0}/{pl.Health.Max:0} (expected full), hour {hour0:0.0} -> {Chapter1.Hour:0.0} (expected +6, chosen), slept {T.Slept}");
                pl.StopActivity();
                yield return Wait(1.2f);
            }
            // resting by a fire of the camp: an hour, half the life back
            Ch1Thing fire = null;
            foreach (var t in things) if (t.Where == "camp" && t.Kind == "fire") { fire = t; break; }
            yield return Wait(2f); // up from the bed
            if (fire != null)
            {
                Vector3 off = fire.Pos - Chapter1Places.Spot("camp"); off.y = 0f;
                Chapter1Director.Put(pl, fire.Pos + new Vector3(2.2f, 0.3f, -0.6f));
                yield return Wait(0.6f);
                pl.Health.TakeDamage(pl.Health.Max * 0.8f);
                float h1 = pl.Health.Current, hour1 = Chapter1.Clock;
                Log($"camp: by the fire E says '{T.Near().label}'");
                T.Use(fire);
                yield return Wait(4f);
                Log($"camp: rested by the fire sitting={pl.InActivity} hp {h1:0} -> {pl.Health.Current:0} (expected +{pl.Health.Max * 0.5f:0}), time +{Chapter1.Clock - hour1:0.0} h (expected 1)");
                cam.SnapToTarget();
                yield return Shot("47_descanso_fogata");
                pl.StopActivity();
                yield return Wait(1.2f);
                pl.Health.Heal(pl.Health.Max);
                for (float t = 0f; t < 6f && pl.KnockedOut; t += 0.2f) yield return Wait(0.2f); // (thrown down by it: up again first)
            }
            // beaten: down, then E to come back at the last resting place (that fire)
            {
                var D = Chapter1Director.Instance;
                Chapter1Director.Put(pl, Chapter1Places.Spot("camp") + new Vector3(30f, 0.3f, -45f));
                yield return Wait(0.8f);
                pl.Health.TakeDamage(pl.Health.Max * 2f);
                yield return Wait(1.5f);
                Log($"down: alive={pl.IsAlive} down={D.Down} knocked={pl.KnockedOut} hp {pl.Health.Current:0} prompt banner shown");
                yield return Shot("48_caido");
                D.Respawn();
                yield return Wait(1.2f);
                Log($"down: came back at {pl.transform.position} ({(pl.transform.position - D.RestSpot).magnitude:0.0} m from the last rest) hp {pl.Health.Current:0}/{pl.Health.Max:0} down={D.Down} knocked={pl.KnockedOut} respawns={D.Respawns}");
            }
            // a hoplite's tent from inside
            foreach (var t in things)
                if (t.Where == "camp" && t.Kind == "bed" && (t.Pos - tent).magnitude > 15f)
                {
                    yield return View("42_tienda_hoplita_dentro", t.Pos + new Vector3(0f, 1.9f, 0f) + (Chapter1Places.Spot("camp") - t.Pos).normalized * 1.2f, t.Pos);
                    break;
                }
            // talk with a Spartan by the fire
            if (T.Folk.Count > 0 && T.Folk[0] != null)
            {
                Chapter1Director.Put(pl, T.Folk[0].transform.position + Vector3.back * 1.8f + Vector3.up * 0.3f);
                yield return Wait(0.6f);
                Log($"camp: by {T.Folk[0].DisplayName}: E says '{T.Near().label}'");
                yield return View("43_espartanos_fuego", Chapter1Places.Spot("camp") + new Vector3(7f, 3.2f, -2f), Chapter1Places.Spot("camp") + new Vector3(0f, 1f, 8f));
            }
            // the edges: mountains and woods where the land ends
            Vector3 Pp(float px, float py, float up) { float x = Chapter1Gen.WorldX(px), z = Chapter1Gen.WorldZ(py); return new Vector3(x, Mathf.Max(0f, Chapter1Land.HeightAt(x, z)) + up, z); }
            yield return View("44_borde_oeste", Pp(150f, 450f, 40f), Pp(20f, 440f, 60f));
            yield return View("45_borde_sur", Pp(400f, 700f, 30f), Pp(400f, 790f, 40f));
            yield return View("46_borde_norte", Pp(300f, 140f, 40f), Pp(300f, 50f, 60f));
        }

        /// <summary>The enemies of the west: the cave and its wolves, the ruins' ghosts and the crypt, the bandits'
        /// camp to its chief, the Persians' camps.</summary>
        IEnumerator Foes()
        {
            var F = Chapter1Foes.Instance;
            var M = Chapter1Places.Marks;
            Log($"foes: director has them={F != null}; marks {M.Count}: cave door={M.ContainsKey("cave_door")} crypt door={M.ContainsKey("crypt_door")} camps={M.ContainsKey("pcamp1")},{M.ContainsKey("pcamp2")},{M.ContainsKey("pcamp3")}");
            if (F == null) yield break;
            pl.Health.Unkillable = true;
            float hp0 = pl.Health.Max;
            pl.Health.SetMax(hp0 * 50f, true);
            Chapter1.Hour = 11f;

            // ---- the cave: from the foot of the mountain into the dark
            Vector3 cave = M["cave_door"];
            yield return View("06_cuevas", cave + new Vector3(3f, 3.5f, -15f), cave + new Vector3(0f, 2.5f, 3f));
            yield return View("06b_montana_cueva", cave + new Vector3(60f, 70f, -150f), cave + new Vector3(0f, 30f, 60f));
            Chapter1Director.Put(pl, M["cave_out"] + Vector3.up * 0.2f);
            yield return Wait(0.8f);
            cam.SnapToTarget();
            yield return Shot("17_boca_cueva");
            yield return Walk(cave + Vector3.forward * 2f, 6f, 0.4f);
            yield return Wait(1.6f);
            Log($"cave: inside={Chapter1Foes.Inside} (expected cave) at {pl.transform.position} grounded={pl.IsGrounded}");
            var pack = G("pack"); var alpha = G("alpha");
            Log($"cave: wolves {(pack != null ? pack.Foes.Count : 0)} (expected at least 4), alpha={alpha != null}; alpha hp {F.Alpha?.Health.Max:0} vs a wolf {(pack != null && pack.Foes.Count > 0 ? pack.Foes[0].Health.Max : 0):0} (expected x2), bite x{F.Alpha?.DamageMultiplier:0.0} (expected 2), size {F.Alpha?.GetComponent<WolfBody>()?.Size:0.00}");
            cam.SnapToTarget();
            yield return Shot("17_dentro_cueva");
            yield return Walk(M["pack"] + Vector3.back * 4f, 8f, 1f);
            yield return Wait(2.5f);
            Log($"cave: the pack awake={pack?.Awake} going for the player {Targeting(pack, pl)}/{(pack != null ? Alive(pack) : 0)}, alpha awake={alpha?.Awake} (expected False yet)");
            yield return Shot("27_lobos");
            Down(pack);
            yield return Wait(2f);
            Log($"cave: the pack down, cleared={pack?.Cleared}; the alpha awake={alpha?.Awake} (expected True) going for the player={Targeting(alpha, pl)}");
            yield return Wait(1.5f);
            cam.SnapToTarget();
            yield return Shot("28_lobo_alfa");
            Down(alpha);
            yield return Wait(1f);
            Log($"cave: alpha cleared={alpha?.Cleared}");
            Chapter1Director.Put(pl, M["cave_in"]);
            yield return Wait(0.5f);
            yield return Walk(M["cave_exit"], 6f, 0.3f);
            yield return Wait(1.6f);
            float over = pl.transform.position.y - Chapter1Land.HeightAt(pl.transform.position.x, pl.transform.position.z);
            Log($"cave: out again inside={Chapter1Foes.Inside ?? "no"} (expected no) feet {over:0.00} m over the ground, grounded={pl.IsGrounded}");

            // ---- the ruins: the ghosts leave one alone until struck
            Vector3 ruins = M["ruins"];
            Chapter1Director.Put(pl, OnGround(ruins.x - 30f, ruins.z - 30f));
            yield return Wait(2f);
            int ghosts = 0, near = 0; foreach (var g in F.Groups) if (g.Id.StartsWith("ghost")) ghosts++;
            float h1 = pl.Health.Current;
            Fighter one = null; foreach (var g in F.Groups) if (g.Id.StartsWith("ghost") && g.Foes.Count > 0) { one = g.Foes[0]; break; }
            if (one != null) { yield return Walk(one.transform.position, 10f, 2f); }
            yield return Wait(3f);
            foreach (var g in F.Groups) if (g.Id.StartsWith("ghost") && g.Awake) near++;
            Log($"ruins: ghosts {ghosts} (expected 7), awake after walking up to one {near} (expected 0), player hurt {h1 - pl.Health.Current:0} (expected 0)");
            yield return View("29_fantasmas", one != null ? one.transform.position + new Vector3(3f, 2.2f, 4f) : ruins + Vector3.up * 3f, one != null ? one.transform.position + Vector3.up : ruins);
            if (one != null)
            {
                one.Health.TakeDamage(5f); // a blow
                yield return Wait(1.5f);
                int up = 0, goFor = 0;
                foreach (var g in F.Groups) if (g.Id.StartsWith("ghost") && g.Awake) { up++; goFor += Targeting(g, pl); }
                Log($"ruins: struck one: ghosts awake {up} (expected 1 or more), going for the player {goFor}");
                cam.SnapToTarget();
                yield return Shot("30_fantasma_ataca");
                Log($"ruins: a ghost's blood is {(one.BloodColor.HasValue ? one.BloodColor.Value.ToString() : "red")} (expected blue)");
                // run away: they let go (100 m from their posts)
                Chapter1Director.Put(pl, OnGround(ruins.x - 170f, ruins.z - 120f));
                yield return Wait(3f);
                up = 0; foreach (var g in F.Groups) if (g.Id.StartsWith("ghost") && g.Awake) up++;
                Log($"ruins: far away, ghosts still awake {up} (expected 0), gave up {F.Returned}");
                // a ghost's weapon: good among the ruins, gone out of them
                Fighter g2 = null; foreach (var g in F.Groups) if (g.Id.StartsWith("ghost") && !g.Awake && g.Foes.Count > 0 && g.Foes[0] != null && g.Foes[0].IsAlive && g.Foes[0].CurrentWeapon != null) { g2 = g.Foes[0]; break; }
                if (g2 != null)
                {
                    var w = g2.CurrentWeapon;
                    g2.DropWeapon(Vector3.up);
                    yield return Wait(1.2f);
                    yield return Wait(1f);
                    Chapter1Director.Put(pl, w.transform.position + Vector3.right * 0.4f + Vector3.up * 0.3f);
                    yield return Wait(0.5f);
                    bool took = pl.TryPickup(w);
                    yield return Wait(1f);
                    Log($"ruins: took a ghost's {w.Stats.Name}={took} spectral={w.GetComponent<SpectralWeapon>() != null} in hand={pl.CurrentWeapon == w}");
                    Chapter1Director.Put(pl, OnGround(ruins.x + 120f, ruins.z));
                    yield return Wait(1.5f);
                    Log($"ruins: out of the ruins the ghost's weapon is gone={w == null} (expected True), in hand now {pl.CurrentWeapon?.Stats.Name}");
                    var mine = pl.CurrentWeapon;
                    if (mine == null) { pl.Equip(WeaponFactory.Create(WeaponLibrary.Dory)); }
                }
            }
            // the crypt
            Chapter1Director.Put(pl, M["crypt_out"] + Vector3.up * 0.2f);
            yield return Wait(1f);
            cam.SnapToTarget();
            yield return Shot("31_puerta_fuerte");
            yield return Walk(M["crypt_door"] + Vector3.forward * 1.5f, 6f, 0.3f);
            yield return Wait(1.6f);
            Log($"crypt: inside={Chapter1Foes.Inside} (expected crypt) at {pl.transform.position} grounded={pl.IsGrounded}");
            var hall = G("crypt_hall"); var tomb = G("crypt_room");
            Log($"crypt: guardians {(hall != null ? hall.Foes.Count : 0) + (tomb != null ? tomb.Foes.Count : 0)} (expected 4)");
            cam.SnapToTarget();
            yield return Shot("32_fuerte_sala1");
            yield return Walk(M["guard0"] + Vector3.back * 6f, 8f, 1f);
            yield return Wait(1.5f);
            Log($"crypt: the passage's guardian awake={hall?.Awake} going for the player={Targeting(hall, pl)}");
            Down(hall);
            yield return Walk(M["tomb"] + Vector3.back * 6f, 12f, 1.2f);
            yield return Wait(1.5f);
            Log($"crypt: the tomb's guardians awake={tomb?.Awake} going for the player={Targeting(tomb, pl)}; walked through the passage={walked}");
            cam.SnapToTarget();
            yield return Shot("33_fuerte_tumba");
            Down(tomb);
            // the lord of the fort rises from his tomb
            yield return Wait(4.5f);
            var lord = F.Lord;
            Log($"crypt: the lord={lord != null} name={lord?.DisplayName} hp {lord?.Health.Max:0} attack speed x{lord?.AttackSpeedMultiplier:0.00} move {lord?.MoveSpeed:0.0} (player {pl.MoveSpeed:0.0}) weapon={lord?.CurrentWeapon?.Stats.Name} shield={lord?.EquippedShield != null} going for the player={Targeting(G("crypt_lord"), pl)}");
            if (lord != null) { cam.SnapToTarget(); yield return Shot("49_senor_micenas"); yield return View("50_senor_micenas_cerca", lord.transform.position + lord.transform.forward * 3.5f + Vector3.up * 1.8f, lord.transform.position + Vector3.up * 1.3f); }
            Down(G("crypt_lord"));
            yield return Wait(1f);
            Log($"crypt: the way in fell behind the player={Chapter1Foes.Collapsed} (expected True)");
            Chapter1Director.Put(pl, M["crypt_in2"]); // out by the far end, on the mountain
            yield return Wait(0.5f);
            yield return Walk(M["crypt_exit2"], 8f, 0.3f);
            yield return Wait(1.6f);
            Log($"crypt: out again inside={Chapter1Foes.Inside ?? "no"} (expected no) at {pl.transform.position} grounded={pl.IsGrounded}");

            // ---- the bandits
            Vector3 bc = M["bandits"];
            Vector3 dir = new Vector3(Mathf.Sin(60f * Mathf.Deg2Rad), 0f, Mathf.Cos(60f * Mathf.Deg2Rad));
            Chapter1Director.Put(pl, OnGround(bc.x + dir.x * 80f, bc.z + dir.z * 80f));
            yield return Wait(2f);
            var gate = G("bandit_gate"); var camp = G("bandit_camp");
            Log($"bandits: at the gate {(gate != null ? gate.Foes.Count : 0)} (expected 2), in the camp {(camp != null ? camp.Foes.Count : 0)} (expected 8); asleep: gate awake={gate?.Awake} camp awake={camp?.Awake}");
            yield return View("07_bandidos", OnGround(bc.x + dir.x * 60f, bc.z + dir.z * 60f, 12f), bc + Vector3.up * 2f);
            yield return Walk(new Vector3(bc.x + dir.x * 56f, 0f, bc.z + dir.z * 56f), 10f, 1.5f);
            yield return Wait(1.5f);
            Log($"bandits: at the gate: guards awake={gate?.Awake} going for the player={Targeting(gate, pl)}, the camp awake={camp?.Awake} (expected False)");
            string arms = ""; foreach (var f in gate.Foes) arms += f.CurrentWeapon?.Stats.Name + " "; foreach (var f in camp.Foes) arms += f.CurrentWeapon?.Stats.Name + " ";
            Log($"bandits: their arms: {arms}");
            cam.SnapToTarget();
            yield return Shot("34_bandidos_puerta");
            // run 160 m away: they follow up to 100 m from their posts, then walk back
            {
                int r0 = F.Returned;
                var g0 = gate.Foes[0]; Vector3 post = F.HomeOf(g0);
                Chapter1Director.Put(pl, OnGround(bc.x + dir.x * 210f, bc.z + dir.z * 210f));
                yield return Wait(4f);
                Log($"leash: the guards gave up={F.Returned - r0} (expected 2) the gate awake={gate.Awake}; a guard {(g0.transform.position - post).magnitude:0} m from its post");
                yield return Wait(12f);
                Log($"leash: back at the gate: {(g0.transform.position - post).magnitude:0.0} m from its post (expected < 2), awake={gate.Awake} (expected False)");
                Chapter1Director.Put(pl, OnGround(bc.x + dir.x * 80f, bc.z + dir.z * 80f));
                yield return Wait(1f);
                yield return Walk(new Vector3(bc.x + dir.x * 56f, 0f, bc.z + dir.z * 56f), 10f, 1.5f);
                yield return Wait(1.5f);
            }
            {
                var g0 = gate.Foes[1];
                g0.DropWeapon(Vector3.up * 2f);
                yield return Wait(1.5f);
                Log($"bandits: a guard disarmed draws his {g0.CurrentWeapon?.Stats.Name} (expected Cuchillo)");
            }
            Down(gate);
            yield return Walk(new Vector3(bc.x + dir.x * 20f, 0f, bc.z + dir.z * 20f), 12f, 2f);
            yield return Wait(1.5f);
            Log($"bandits: inside the stakes={walked}, the camp awake={camp?.Awake} going for the player={Targeting(camp, pl)}");
            cam.SnapToTarget();
            yield return Shot("35_bandidos_dentro");
            Down(camp);
            yield return Wait(5f);
            var more = G("bandit_more");
            Log($"bandits: all ten down: two more came={more != null && more.Foes.Count == 2} going for the player={Targeting(more, pl)} waves={F.Waves}");
            Down(more);
            yield return Wait(5.5f);
            var chief = F.Chief;
            Log($"bandits: the chief={chief != null} name={chief?.DisplayName} hp {chief?.Health.Max:0} weapon={chief?.CurrentWeapon?.Stats.Name} going for the player={Targeting(G("bandit_chief"), pl)} waves={F.Waves} (expected 2)");
            if (chief != null) { yield return Wait(1f); cam.SnapToTarget(); yield return Shot("36_jefe_bandido"); yield return View("37_jefe_cerca", chief.transform.position + chief.transform.forward * 3.5f + Vector3.up * 1.8f, chief.transform.position + Vector3.up * 1.3f); }
            Down(G("bandit_chief"));
            yield return Wait(3f);
            Log($"bandits: the camp free waves={F.Waves} (expected 3)");
            {
                int lying = 0, pools = 0, arms2 = 0;
                foreach (var f in FindObjectsByType<Fighter>(FindObjectsSortMode.None)) if (!f.IsAlive && (f.transform.position - bc).magnitude < 60f) lying++;
                foreach (var b in BloodPool.Live) if (b != null && (b.transform.position - bc).magnitude < 60f) pools++;
                foreach (var w in Weapon.GroundWeapons) if (w != null && (w.transform.position - bc).magnitude < 60f) arms2++;
                Chapter1.Advance(20f);
                yield return Wait(1f);
                int lying20 = 0; foreach (var f in FindObjectsByType<Fighter>(FindObjectsSortMode.None)) if (!f.IsAlive && (f.transform.position - bc).magnitude < 60f) lying20++;
                Log($"fallen: at the bandits {lying} bodies, {pools} pools of blood, {arms2} arms on the ground; 20 h later still {lying20} bodies (expected the same)");
                Chapter1.Advance(5f);
                yield return Wait(1f);
                int lying25 = 0, pools25 = 0, arms25 = 0;
                foreach (var f in FindObjectsByType<Fighter>(FindObjectsSortMode.None)) if (!f.IsAlive && (f.transform.position - bc).magnitude < 60f) lying25++;
                foreach (var b in BloodPool.Live) if (b != null && (b.transform.position - bc).magnitude < 60f) pools25++;
                foreach (var w in Weapon.GroundWeapons) if (w != null && (w.transform.position - bc).magnitude < 60f) arms25++;
                Log($"fallen: 25 h later {lying25} bodies, {pools25} pools, {arms25} arms (expected 0, 0, 0); day {Chapter1.Day} {Journey.Clock(Chapter1.Hour)}");
                // away from the camp, the next 8 in the morning: the bandits are there again
                Chapter1Director.Put(pl, OnGround(bc.x + dir.x * 320f, bc.z + dir.z * 320f));
                yield return Wait(1f);
                int rev0 = F.Revived;
                float to8 = (8f - Chapter1.Hour + 24f) % 24f; Chapter1.Advance(to8 + 0.05f);
                yield return Wait(1.5f);
                Log($"refill: at {Journey.Clock(Chapter1.Hour)} places filled again {F.Revived - rev0} (expected the bandits and the others cleared a day ago), bandit groups now {(G("bandit_gate") != null ? 1 : 0)} (expected 0 until someone comes)");
                Chapter1Director.Put(pl, OnGround(bc.x + dir.x * 80f, bc.z + dir.z * 80f));
                yield return Wait(2.5f);
                var gate2 = G("bandit_gate"); var camp2 = G("bandit_camp");
                Log($"refill: back at the camp: the gate {(gate2 != null ? gate2.Foes.Count : 0)} (expected 2), the camp {(camp2 != null ? camp2.Foes.Count : 0)} (expected 8), waves={F.Waves} (expected 0)");
                yield return View("51_bandidos_otra_vez", OnGround(bc.x + dir.x * 60f, bc.z + dir.z * 60f, 12f), bc + Vector3.up * 2f);
            }

            // ---- the Persians' camps by the road
            foreach (var id in new[] { "pcamp1", "pcamp2", "pcamp3" })
            {
                Vector3 c = M[id];
                Chapter1Director.Put(pl, OnGround(c.x + 40f, c.z));
                yield return Wait(2.5f);
                var g = G(id);
                int sitting = 0; if (g != null) foreach (var f in g.Foes) if (f != null && f.InActivity) sitting++;
                string parms = ""; if (g != null) foreach (var f in g.Foes) parms += f.CurrentWeapon?.Stats.Name + " ";
                Log($"{id}: persians {(g != null ? g.Foes.Count : 0)} (expected 3 or 4), sitting {sitting}, awake={g?.Awake} (expected False), arms: {parms}");
                if (id == "pcamp1") yield return View("38_campamento_persa", OnGround(c.x + 14f, c.z + 10f, 5f), c + Vector3.up);
                yield return Walk(c, 8f, 12f);
                yield return Wait(1.2f);
                Log($"{id}: close: awake={g?.Awake} (expected True) going for the player={Targeting(g, pl)}");
                Down(g);
                yield return Wait(0.5f);
            }
            pl.Health.SetMax(hp0, true);
        }
        /// <summary>The side quests: what the foes' run left done, then the hunters (the altar, the blood trail, Lysias in
        /// the cave, back to them) and the refugees.</summary>
        IEnumerator Quests()
        {
            var Q = Chapter1Quests.Instance; var T = Chapter1Things.Instance; var M = Chapter1Places.Marks;
            var hud = FindAnyObjectByType<GameHUD>();
            if (Q == null || T == null) { Log("quests: FAIL no quests"); yield break; }
            string St() { var s = ""; foreach (var q in Chapter1Quests.All) s += q.Id + "=" + Q.Stage(q.Id) + "/" + q.Steps.Length + " "; return s; }
            Log($"quests: after the foes: facts [{Q.Facts()}]; {St()}(expected lord 3/3 done; the ruins not given here: nobody asked Dienekes; hunter, bandits not given)");
            Fighter Man(string kind, string name = null) { foreach (var f in T.Folk) if (f != null && (name == null ? f.DisplayName.Contains(kind) : f.DisplayName == name)) return f; return null; }
            // the hunters
            var alk = Man("", "Alkimos el cazador");
            int hunters = 0, refugees = 0; foreach (var f in T.Folk) if (f != null) { if (f.DisplayName.Contains("azador")) hunters++; if (f.DisplayName.Contains("efugia") || f.DisplayName.Contains("anciano")) refugees++; }
            Log($"quests: hunters {hunters} (expected 3), refugees {refugees} (expected 6), Lisias lying={T.Body != null && T.Body.KnockedOut}");
            if (alk != null)
            {
                Chapter1Director.Put(pl, alk.transform.position + alk.transform.forward * 1.8f + Vector3.up * 0.3f);
                yield return Wait(1f);
                int sat = 0; foreach (var f in T.Folk) if (f != null && f.DisplayName.Contains("azador") && f.InActivity) sat++;
                Log($"quests: by Alkimos E says '{T.Near().label}'; Alkimos {(alk.transform.position - Chapter1Places.Spot("hunters")).magnitude:0.0} m from the fire, hunters sitting {sat} (expected 2)");
                T.Talk(alk);
                yield return Wait(1.5f);
                cam.SnapToTarget();
                yield return Shot("52_cazadores");
                yield return View("53_campamento_cazadores", alk.transform.position + new Vector3(6f, 3.5f, 6f), Chapter1Places.Spot("hunters") + Vector3.up);
                Log($"quests: the hunters asked: q_hunter={Q.Has("q_hunter")} stage {Q.Stage("hunter")} (expected 2: the cave was already seen) tracked={Q.Tracked} line '{Q.Line.Replace("\n", " / ")}' banner '{Q.LastBanner}'");
            }
            // the trail: no path left from the road to the cave, blood instead
            {
                var L = Chapter1Land.Land;
                float px = 270f, py = 488f;
                Log($"trail: the old path's ground: road/path {Mathf.Min(L.Sample(L.TrailDist, px, py), L.Sample(L.RoadDist, px, py)):0} m away (expected far), hidden way {L.Sample(L.HiddenDist, px, py):0.0} m (expected ~0); blood bits {Chapter1Places.TrailBits} (expected hundreds)");
                Vector3 al = M["altar"];
                Chapter1Director.Put(pl, OnGround(al.x + 4f, al.z - 3f));
                yield return Wait(1.5f);
                Log($"trail: at the altar fact={Q.Has("altar")}");
                cam.SnapToTarget();
                yield return Shot("54_altar_hermes");
                Vector3 a = OnGround(Chapter1Gen.WorldX(305f), Chapter1Gen.WorldZ(494f)), b = OnGround(Chapter1Gen.WorldX(288f), Chapter1Gen.WorldZ(492f));
                yield return View("55_rastro_sangre", a + (a - b).normalized * 3f + Vector3.up * 2.2f, Vector3.Lerp(a, b, 0.35f));
                yield return View("56_rastro_cerca", Vector3.Lerp(a, b, 0.5f) + Vector3.up * 1.1f + (a - b).normalized * 1.5f, Vector3.Lerp(a, b, 0.6f));
                Vector3 c = OnGround(Chapter1Gen.WorldX(240f), Chapter1Gen.WorldZ(467f)), d = OnGround(Chapter1Gen.WorldX(230f), Chapter1Gen.WorldZ(456f));
                yield return View("57_rastro_lobos", c + (c - d).normalized * 2.5f + Vector3.up * 1.8f, Vector3.Lerp(c, d, 0.4f));
            }
            // the cave: Lysias at the back
            {
                Chapter1Director.Put(pl, M["cave_out"] + Vector3.up * 0.2f);
                yield return Wait(0.8f);
                yield return Walk(M["cave_door"] + Vector3.forward * 2f, 6f, 0.4f);
                yield return Wait(1.6f);
                Vector3 body = M["hunter_body"];
                Chapter1Director.Put(pl, body + new Vector3(1.3f, 0.2f, -0.6f));
                yield return Wait(1f);
                var near = T.Near();
                Log($"cave: inside={Chapter1Foes.Inside} by Lisias E says '{near.label}'; Lisias at {(T.Body != null ? T.Body.transform.position : Vector3.zero)} knocked={T.Body?.KnockedOut}");
                if (near.thing != null) T.Use(near.thing);
                yield return Wait(1f);
                cam.SnapToTarget();
                yield return Shot("58_lisias_cueva");
                yield return View("59_rastro_cueva", body + new Vector3(2.5f, 2.2f, -5f), body + Vector3.up * 0.3f);
                Log($"quests: Lisias found: fact={Q.Has("body")} stage {Q.Stage("hunter")} (expected 3: back to the hunters) compass to {hud?.Compass?.TargetName}");
                Chapter1Director.Put(pl, M["cave_in"]);
                yield return Wait(0.5f);
                yield return Walk(M["cave_exit"], 6f, 0.3f);
                yield return Wait(1.6f);
            }
            if (alk != null)
            {
                Chapter1Director.Put(pl, alk.transform.position + alk.transform.forward * 1.8f + Vector3.up * 0.3f);
                yield return Wait(1f);
                float h0 = pl.Health.Current; pl.Health.TakeDamage(pl.Health.Max * 0.5f); h0 = pl.Health.Current;
                T.Talk(alk);
                yield return Wait(1f);
                Log($"quests: told the hunters: done={Q.Done("hunter")} (expected True) hp {h0:0} -> {pl.Health.Current:0} (their meat)");
                pl.Health.Heal(pl.Health.Max);
                for (float t = 0f; t < 6f && pl.KnockedOut; t += 0.2f) yield return Wait(0.2f); // (thrown down by it: up again first)
            }
            // the refugees: whoever one asks, the same task
            {
                var nic = Man("", "Nicias, anciano de la aldea");
                var one = Man("Refugiada");
                if (one != null)
                {
                    Chapter1Director.Put(pl, OnGround(one.transform.position.x + 1.6f, one.transform.position.z + 0.8f));
                    yield return Wait(1f);
                    int sat = 0; foreach (var f in T.Folk) if (f != null && f.gameObject.activeSelf && (f.DisplayName.StartsWith("Refugi")) && f.InActivity) sat++;
                    Log($"quests: by a refugee E says '{T.Near().label}'; refugees sitting {sat} (expected 5)");
                    T.Talk(one);
                    yield return Wait(1f);
                    Log($"quests: the refugees asked: q_bandits={Q.Has("q_bandits")} stage {Q.Stage("bandits")} (expected 2: Lykos already dead)");
                    cam.SnapToTarget();
                    yield return Shot("60_refugiados");
                    yield return View("61_campo_refugiados", Chapter1Places.Spot("refugees") + new Vector3(16f, 5f, 16f), Chapter1Places.Spot("refugees") + new Vector3(6f, 1f, 4f));
                }
                if (nic != null) { T.Talk(nic); yield return Wait(1f); }
                Log($"quests: told the refugees: done={Q.Done("bandits")} (expected True); all done {Q.Completed} (expected 3: the lord, the hunter, the bandits) {St()}");
            }
            // the journal (Tab)
            if (hud != null)
            {
                GameHUD.ForceInfo = true;
                yield return Wait(0.5f);
                Log($"quests: journal: {hud.InfoExtra?.Invoke().Replace("\n", " | ")}");
                yield return Shot("62_diario");
                GameHUD.ForceInfo = false;
            }
            // the map (M): the parchment with the places written on it, no mark for the player
            if (Chapter1Map.Instance != null)
            {
                float t0 = Time.realtimeSinceStartup;
                Chapter1Map.Force = true;
                yield return Wait(0.6f);
                Log($"map: open={GameHUD.MapOpen} names {Chapter1Map.Instance.Names} (expected 16) quest line hidden={Chapter1Quests.Instance.Line.Length == 0 || !GameHUD.MapOpen} made in {(Time.realtimeSinceStartup - t0):0.00} s");
                yield return Shot("63_mapa");
                Chapter1Map.Force = false;
                yield return Wait(0.3f);
                Log($"map: closed again={!GameHUD.MapOpen}");
            }
        }

        /// <summary>The fishing port: the Persians breaking in (12, in pairs apart), the quest, the pairs one by one, the
        /// people coming out of their houses and the elder thanking the Spartan.</summary>
        IEnumerator PortRaid()
        {
            var Q = Chapter1Quests.Instance; var T = Chapter1Things.Instance; var F = Chapter1Foes.Instance; var M = Chapter1Places.Marks;
            if (Q == null || T == null || F == null || !M.ContainsKey("port")) { Log("port: FAIL nothing to test"); yield break; }
            Vector3 c = M["port"];
            Chapter1.Hour = 10.5f;
            float hpWas = pl.Health.Max; pl.Health.SetMax(6000f, true);
            int fishers = 0, hidden = 0; foreach (var f in T.Folk) if (f != null && Chapter1Places.Folk[T.Folk.IndexOf(f)].Kind == "fisher") { fishers++; if (!f.gameObject.activeSelf) hidden++; }
            Log($"port: houses {Chapter1Places.PortHouses} (expected 10), doors {Chapter1Places.PortDoors.Count}, fishermen {fishers} (expected 15, 1 or 2 a house) hidden {hidden} (expected all)");
            Chapter1Director.Put(pl, OnGround(c.x - 150f, c.z));
            yield return Wait(3f);
            int pairs = 0; float apart = 1e9f; var anchors = new List<Vector3>();
            foreach (var g in F.Groups) if (g.Id.StartsWith("port")) { pairs++; anchors.Add(g.Anchor); }
            for (int a = 0; a < anchors.Count; a++) for (int b = a + 1; b < anchors.Count; b++) apart = Mathf.Min(apart, (anchors[a] - anchors[b]).magnitude);
            Log($"port: persians {F.Raiders.Count} (expected 12) in {pairs} pairs (expected 6), the nearest two pairs {apart:0} m apart (expected > 20); the quest given={Q.Has("q_port")} stage {Q.Stage("port")} line '{Q.Line.Replace("\n", " / ")}'");
            Chapter1Director.Put(pl, OnGround(c.x - 80f, c.z + 6f));
            yield return Wait(2.5f);
            int striking = 0; foreach (var f in F.Raiders) if (f != null && f.State != FighterState.Idle) striking++;
            yield return View("72_puerto_ataque", OnGround(c.x - 30f, c.z + 40f, 16f), c + Vector3.up * 1f);
            Vector3 d0 = M["ppa0"];
            yield return View("73_persas_puerta", d0 + new Vector3(4f, 3f, 5f), d0 + Vector3.up * 1.2f);
            Vector3 d1 = M["ppa1"];
            yield return View("74_casas_pescadores", d1 + new Vector3(-9f, 4f, -10f), d1 + new Vector3(0f, 2f, 4f));
            // the pairs one by one: coming to one wakes it alone
            for (int k = 0; k < 6; k++)
            {
                var g = G("port" + k); if (g == null) continue;
                Vector3 a = g.Anchor;
                Vector3 from = a + (c - a).normalized * 10f; if ((c - a).magnitude < 1f) from = a + Vector3.left * 10f;
                Chapter1Director.Put(pl, OnGround(from.x, from.z));
                yield return Wait(0.6f);
                yield return Walk(a, 6f, 5f);
                yield return Wait(1f);
                int awake = 0; foreach (var o in F.Groups) if (o.Id.StartsWith("port") && o.Awake && !o.Cleared) awake++;
                Log($"port: pair {k}: awake={g.Awake} (expected True) pairs awake {awake} (expected 1) going for the player={Targeting(g, pl)} striking before={striking}");
                if (k == 0) { cam.SnapToTarget(); yield return Shot("75_pareja_persa"); }
                if (k == 5) Chapter1Director.Put(pl, OnGround(c.x - 14f, c.z + 4f));
                Down(g);
                yield return Wait(1f);
            }
            Log($"port: down {F.RaidersDown}/12 port_free={Q.Has("port_free")} stage {Q.Stage("port")} (expected 1) line '{Q.Line.Replace("\n", " / ")}'");
            yield return Wait(9f);
            int outNow = 0; foreach (var f in T.Folk) if (f != null && f.gameObject.activeSelf && Chapter1Places.Folk[T.Folk.IndexOf(f)].Kind == "fisher") outNow++;
            float open = 0f; foreach (var dr in Chapter1Places.PortDoors) if (dr != null) open += 1f;
            Log($"port: came out {T.CameOut} (expected 15), out now {outNow}");
            yield return View("76_pescadores_salen", OnGround(c.x - 4f, c.z + 18f, 6f), OnGround(c.x - 30f, c.z, 1f));
            for (float t = 0f; t < 30f && !Q.Has("port_thanked"); t += 0.5f) yield return Wait(0.5f);
            yield return Wait(1.5f);
            var el = T.Elder;
            Log($"port: the elder {(el != null ? (el.transform.position - pl.transform.position).magnitude : -1f):0.0} m from the player; thanked={Q.Has("port_thanked")} done={Q.Done("port")} (expected True) all done {Q.Completed} (expected 1 alone, 5 in the whole run)");
            cam.SnapToTarget();
            yield return Shot("77_gracias");
            if (el != null) { T.Talk(el); yield return Wait(1f); }
            Log($"port: E by a fisherman says '{T.Near().label}'");
            yield return Wait(8f);
            if (el != null) { T.Talk(el); yield return Wait(1f); }
            Log($"port: Eumeo again: q_trident={Q.Has("q_trident")} stage {Q.Stage("trident")} (expected 0) line '{Q.Line.Replace("\n", " / ")}' compass target {(Q.Objective().HasValue ? "yes" : "none")} (expected none)");
            yield return Wait(12f);
            pl.Health.SetMax(hpWas, true);
        }

        /// <summary>The sanctuary of Artemis: the priestess asks, the statue lying in the Immortal's camp, taken back to
        /// its pedestal, the rite at night and the blessing.</summary>
        IEnumerator Artemis()
        {
            var Q = Chapter1Quests.Instance; var T = Chapter1Things.Instance; var F = Chapter1Foes.Instance; var M = Chapter1Places.Marks;
            if (Q == null || T == null || !M.ContainsKey("priestess") || !M.ContainsKey("statue_loot")) { Log("artemis: FAIL nothing to test"); yield break; }
            Chapter1.Hour = 11f;
            float hpWas = pl.Health.Max; pl.Health.SetMax(6000f, true);
            Vector3 pr = M["priestess"], ped = M["artemis_pedestal"], loot = M["statue_loot"];
            Chapter1Director.Put(pl, OnGround(pr.x + 6f, pr.z - 30f));
            yield return Wait(2.5f);
            Log($"artemis: the statue made={T.StatueUp != null} on the pedestal shown={T.StatueUp != null && T.StatueUp.activeSelf} (expected False) lying in the camp shown={T.StatueDown != null && T.StatueDown.activeSelf} (expected True); priestess={T.Priestess?.DisplayName}");
            yield return View("78_santuario_saqueado", OnGround(ped.x, ped.z, 0f) + (OnGround(pr.x, pr.z, 0f) - OnGround(ped.x, ped.z, 0f)).normalized * 16f + Vector3.up * 6f, ped);
            var p = T.Priestess;
            if (p != null)
            {
                Chapter1Director.Put(pl, p.transform.position + p.transform.forward * 1.8f + Vector3.up * 0.3f);
                yield return Wait(1f);
                Log($"artemis: by the priestess E says '{T.Near().label}'");
                T.Talk(p);
                yield return Wait(1.5f);
                cam.SnapToTarget();
                yield return Shot("79_sacerdotisa");
                Log($"artemis: asked: q_artemis={Q.Has("q_artemis")} stage {Q.Stage("artemis")} (expected 0) line '{Q.Line.Replace("\n", " / ")}'");
            }
            // the Immortal's camp
            Vector3 c3 = M["pcamp3"];
            Chapter1Director.Put(pl, OnGround(c3.x + 40f, c3.z));
            yield return Wait(2.5f);
            yield return View("80_estatua_robada", OnGround(loot.x + 4f, loot.z + 4f, 2.6f), loot + Vector3.up * 0.3f);
            if (F != null) { var g = G("pcamp3"); if (g != null) Down(g); }
            yield return Wait(1f);
            Chapter1Director.Put(pl, OnGround(loot.x + 1.2f, loot.z + 0.4f));
            yield return Wait(1f);
            var n = T.Near();
            Log($"artemis: by the statue E says '{n.label}'");
            if (n.thing != null && n.thing.Kind == "statue") T.Use(n.thing);
            yield return Wait(1f);
            Log($"artemis: taken={Q.Has("statue_taken")} lying one hidden={T.StatueDown != null && !T.StatueDown.activeSelf} stage {Q.Stage("artemis")} (expected 1) compass to {FindAnyObjectByType<GameHUD>()?.Compass?.TargetName}");
            yield return CarryShots("91_estatua");
            // the pedestal
            Vector3 front = ped + (new Vector3(pr.x, ped.y, pr.z) - ped).normalized * 1.6f;
            Chapter1Director.Put(pl, new Vector3(front.x, ped.y - 1.1f, front.z));
            yield return Wait(1f);
            n = T.Near();
            Log($"artemis: by the pedestal E says '{n.label}'");
            if (n.thing != null && n.thing.Kind == "pedestal") T.Use(n.thing);
            yield return Wait(1.5f);
            n = T.Near();
            Log($"artemis: the statue is back without its head: stage {Q.Stage("artemis")} (expected 3: the head was found already) E says '{n.label}'");
            if (n.thing != null && n.thing.Kind == "pedestal") T.Use(n.thing);
            yield return Wait(1f);
            Log($"artemis: head on={Q.Has("head_back")} the whole statue shown={T.FullStatue}");
            Log($"artemis: back={Q.Has("statue_back")} statue shown={T.StatueUp != null && T.StatueUp.activeSelf} braziers lit={Chapter1Places.SanctuaryFlames.Count > 0 && Chapter1Places.SanctuaryFlames[0].activeSelf} stage {Q.Stage("artemis")} (expected 4)");
            yield return View("81_estatua_pedestal", ped + (new Vector3(pr.x, ped.y, pr.z) - ped).normalized * 5.5f + Vector3.up * 0.6f, ped + Vector3.up * 1.2f);
            // the rite (by day: the priestess waits with him for the night)
            float hp0 = pl.Health.Max, sp0 = pl.MoveSpeed;
            if (p != null)
            {
                Chapter1Director.Put(pl, p.transform.position + p.transform.forward * 1.8f + Vector3.up * 0.3f);
                yield return Wait(1f);
                T.Talk(p);
                for (float t = 0f; t < 25f && !Q.Has("rite_done"); t += 0.5f) { yield return Wait(0.5f); if (t > 9f && t < 9.6f) yield return View("82_rito_noche", ped + (new Vector3(pr.x, ped.y, pr.z) - ped).normalized * 9f + Vector3.up * 2.5f, ped + Vector3.up * 1.2f); }
                yield return Wait(1f);
                cam.SnapToTarget();
                yield return Shot("83_bendicion");
            }
            Log($"artemis: the rite at {Journey.Clock(Chapter1.Hour)} done={Q.Has("rite_done")} quest done={Q.Done("artemis")} blessed={Gladiator.Progression.Blessings.Artemis} hp max {hp0:0} -> {pl.Health.Max:0} (expected x1.2) speed {sp0:0.00} -> {pl.MoveSpeed:0.00} (expected x1.08)");
            yield return Wait(6f);
            pl.Health.SetMax(hpWas * Gladiator.Progression.Blessings.Health, true);
        }

        /// <summary>The two towers: in and up the watchtower, the cliff tower barred, down into the catacombs and their
        /// bandits, up into the cliff tower from under it, the bar lifted, and the head on top.</summary>
        IEnumerator Towers()
        {
            var Q = Chapter1Quests.Instance; var T = Chapter1Things.Instance; var F = Chapter1Foes.Instance; var M = Chapter1Places.Marks;
            if (Q == null || T == null || F == null || !M.ContainsKey("tower1") || !M.ContainsKey("cataA_door")) { Log("towers: FAIL nothing to test"); yield break; }
            Chapter1.Hour = 10f;
            float hpWas = pl.Health.Max; pl.Health.SetMax(6000f, true);
            float A = Chapter1Places.TowerA, H = Chapter1Places.TowerH;
            Vector3 c1 = M["tower1"], c2 = M["tower2"];
            float b1 = M["tower1_floor"].y - 0.2f, b2 = M["tower2_floor"].y - 0.2f;
            yield return View("84_torre_vigia", OnGround(c1.x - 14f, c1.z - 18f, 7f), new Vector3(c1.x, b1 + 7f, c1.z));
            yield return View("85_torre_acantilado", OnGround(c2.x - 16f, c2.z - 16f, 7f), new Vector3(c2.x, b2 + 7f, c2.z));
            // in at the door and up the four ramps
            Chapter1Director.Put(pl, OnGround(c1.x, c1.z - A - 5f));
            yield return Wait(1f);
            yield return Walk(new Vector3(c1.x - 0.3f, 0f, c1.z - 2.5f), 6f, 0.6f);
            Log($"towers: into the watchtower by its door={walked} at height {pl.transform.position.y - b1:0.0} over its floor");
            yield return Walk(new Vector3(c1.x - 3.3f, 0f, c1.z - 2.6f), 5f, 0.5f);
            // each floor's stair is an L (up the west wall, a landing, along the north wall), turned half round a floor
            for (int k = 0; k < 4; k++)
            {
                var R = Quaternion.Euler(0f, 180f * k, 0f);
                Vector3 landing = R * new Vector3(-3.3f, 0f, 3.2f), off = R * new Vector3(2.2f, 0f, 3.3f), next = R * new Vector3(3.3f, 0f, 2.4f);
                yield return Walk(new Vector3(c1.x + landing.x, 0f, c1.z + landing.z), 7f, 0.45f);
                Log($"towers: stair {k + 1}: on its landing={walked} height {pl.transform.position.y - b1:0.0} (expected {(k + 0.5f) * H:0.0})");
                yield return Walk(new Vector3(c1.x + off.x, 0f, c1.z + off.z), 7f, 0.45f);
                yield return Wait(0.4f);
                Log($"towers: stair {k + 1}: off it onto the floor={walked} height {pl.transform.position.y - b1:0.0} (expected {(k + 1) * H:0.0})");
                if (k == 0) { cam.SnapToTarget(); yield return Shot("86_torre_dentro"); }
                if (k < 3) yield return Walk(new Vector3(c1.x + next.x, 0f, c1.z + next.z), 5f, 0.45f);
            }
            cam.SnapToTarget();
            yield return Shot("87_torre_arriba");
            yield return View("88_vista_desde_torre", new Vector3(c1.x, b1 + 4f * H + 1.9f, c1.z), new Vector3(c2.x, b2 + 8f, c2.z));
            // the cliff tower: barred
            Chapter1Director.Put(pl, OnGround(c2.x, c2.z - A - 5f));
            yield return Wait(1f);
            yield return Walk(new Vector3(c2.x, 0f, c2.z - 1f), 5f, 0.6f);
            Log($"towers: the cliff tower's door: got in={walked} (expected False) {(new Vector3(pl.transform.position.x - c2.x, 0f, pl.transform.position.z - c2.z)).magnitude:0.0} m from its middle; E says '{T.Near().label}'");
            // down into the catacombs
            Chapter1Director.Put(pl, M["cataA_out"] + Vector3.up * 0.2f);
            yield return Wait(0.8f);
            yield return Walk(M["cataA_door"], 5f, 0.3f);
            yield return Wait(2f);
            int bandits = 0; foreach (var g in F.Groups) if (g.Id.StartsWith("cata_")) bandits += g.Foes.Count;
            Log($"towers: down the stair: inside={Chapter1Foes.Inside} (expected cata) bandits {bandits} (expected 10: 9 and the robber with the trident) at {pl.transform.position}");
            { int d0 = Gladiator.Audio.AudioManager.Drips; yield return Wait(9f); Log($"towers: under the ground: mood {Gladiator.Audio.AudioManager.Mood} (expected under) ambience {Gladiator.Audio.AudioManager.AmbienceName} drops heard {Gladiator.Audio.AudioManager.Drips - d0} (expected 2 or more)"); }
            cam.SnapToTarget();
            yield return Shot("89_catacumbas_entrada");
            Vector3 cb = M["cata_b"], cc = M["cata_c"], cd = M["cata_d"];
            yield return View("90_osario", cb + new Vector3(4.5f, 2.4f, -4.5f), cb + new Vector3(-3f, 1f, 4f));
            yield return View("91_calabozo", cc + new Vector3(3f, 2.4f, 5f), cc + new Vector3(-1f, 1f, -5f));
            yield return View("92_guarida", cd + new Vector3(4.5f, 2.4f, -4.5f), cd + Vector3.up * 0.8f);
            yield return View("93_pasillo", M["cata_in"] + new Vector3(0f, 1.7f, 6f), M["cata_in"] + new Vector3(0f, 1.4f, 18f));
            // through them: the rooms one by one
            foreach (var id in new[] { "cata_bones", "cata_jail", "cata_den" })
            {
                var g = G(id); if (g == null) continue;
                Chapter1Director.Put(pl, g.Anchor + Vector3.up * 0.2f + Vector3.back * 3.5f);
                yield return Wait(1.2f);
                Log($"towers: {id}: awake={g.Awake} going for the player={Targeting(g, pl)}");
                Down(g);
                yield return Wait(0.6f);
            }
            // the temple robber and the trident
            {
                var g = G("cata_boss"); var boss = F.TridentChief;
                Log($"towers: the robber={boss != null} name={boss?.DisplayName} weapon={boss?.CurrentWeapon?.Stats.Name} hp {boss?.Health.Max:0}");
                if (g != null && boss != null)
                {
                    Chapter1Director.Put(pl, g.Anchor + Vector3.up * 0.2f + Vector3.back * 4f);
                    yield return Wait(1.5f);
                    Log($"towers: the robber awake={g.Awake} going for the player={Targeting(g, pl)}");
                    cam.SnapToTarget();
                    yield return Shot("96_jefe_tridente");
                    yield return View("97_jefe_cerca", boss.transform.position + boss.transform.forward * 3.2f + Vector3.up * 1.7f, boss.transform.position + Vector3.up * 1.2f);
                    Down(g);
                    yield return Wait(3f);
                    Weapon tr = null; foreach (var w in Weapon.GroundWeapons) if (w != null && w.Stats == WeaponLibrary.PoseidonTrident) tr = w;
                    Log($"towers: the trident on the ground={tr != null} relic={tr != null && tr.Relic} at {(tr != null ? tr.transform.position.y - Chapter1Places.Under : 0f):0.0} m over the floor");
                    if (tr != null)
                    {
                        Chapter1Director.Put(pl, new Vector3(tr.transform.position.x + 0.5f, Chapter1Places.Under + 0.2f, tr.transform.position.z));
                        yield return Wait(1f);
                        bool got = pl.TryPickup(tr);
                        yield return Wait(1f);
                        Log($"towers: picked up={got} in hand={pl.CurrentWeapon?.Stats.Name} quest trident stage {Q.Stage("trident")} (expected 1) taken={Q.Has("trident_taken")}");
                        cam.SnapToTarget();
                        yield return Shot("98_tridente_en_mano");
                    }
                }
            }
            // up into the cliff tower
            Chapter1Director.Put(pl, M["cataB_in"]);
            yield return Wait(0.8f);
            yield return Walk(M["cataB_exit"], 5f, 0.3f);
            yield return Wait(2f);
            Vector3 q2 = pl.transform.position - c2; q2.y = 0f;
            Log($"towers: up the far stair: inside={Chapter1Foes.Inside ?? "out"} {q2.magnitude:0.0} m from the cliff tower's middle (expected < 4), height {pl.transform.position.y - b2:0.0} over its floor");
            Chapter1Director.Put(pl, new Vector3(c2.x, b2 + 0.3f, c2.z - A + 1.3f));
            yield return Wait(0.8f);
            var n = T.Near();
            Log($"towers: inside by the door E says '{n.label}'");
            if (n.thing != null) T.Use(n.thing);
            yield return Wait(1.5f);
            Log($"towers: unbarred={Q.Has("tower2_open")} door solid={Chapter1Places.CliffDoorCol != null && Chapter1Places.CliffDoorCol.enabled} (expected False)");
            yield return Walk(new Vector3(c2.x, 0f, c2.z - A - 4f), 6f, 0.8f);
            Log($"towers: out of the cliff tower by its door={walked}");
            cam.SnapToTarget();
            yield return Shot("94_puerta_abierta");
            // the top: what lies wrapped on the crate
            Vector3 top = M["tower2_top"], hs = M["head_spot"];
            yield return View("95_cabeza_torre", hs + new Vector3(-1.8f, 1.2f, -2.2f), hs);
            Chapter1Director.Put(pl, new Vector3(hs.x, top.y, hs.z - 1f));
            yield return Wait(0.8f);
            n = T.Near();
            Log($"towers: on top of the cliff tower E says '{n.label}'");
            if (n.thing != null && n.thing.Kind == "head") T.Use(n.thing);
            yield return Wait(1f);
            Log($"towers: head_found={Q.Has("head_found")} shown on the crate={T.StatueHead != null && T.StatueHead.activeSelf} (expected False)");
            yield return CarryShots("93_cabeza");
            // the trident back to the port
            if (T.Elder != null)
            {
                Log($"towers: still holding the trident={T.HoldsTrident}");
                var el = T.Elder;
                Chapter1Director.Put(pl, el.transform.position + el.transform.forward * 1.8f + Vector3.up * 0.3f);
                yield return Wait(1.5f);
                T.Talk(el);
                yield return Wait(2f);
                Log($"towers: trident given back={Q.Has("trident_back")} quest done={Q.Done("trident")} in hand now={pl.CurrentWeapon?.Stats.Name} holding it={T.HoldsTrident} (expected False) on the shrine={T.TridentShown != null}");
                cam.SnapToTarget();
                yield return Shot("99_tridente_devuelto");
                if (M.TryGetValue("poseidon_shrine", out var sh)) yield return View("100_altar_poseidon", sh + new Vector3(1.5f, 1.2f, -5f), sh + Vector3.up * 1f);
            }
            pl.Health.SetMax(hpWas, true);
        }

        /// <summary>The fort under the ruins: the way in falls behind the player, the slab behind the tomb sinks when its
        /// lord falls, the deep fort and its ghosts (the trident of Poseidon hurts them half again more), the way out on
        /// the mountain, the ruins' door shut for good, and the way back in from the mountain.</summary>
        IEnumerator DeepFort()
        {
            var Q = Chapter1Quests.Instance; var F = Chapter1Foes.Instance; var M = Chapter1Places.Marks;
            if (Q == null || F == null || !M.ContainsKey("crypt_origin") || !M.ContainsKey("crypt2_door")) { Log("fort: FAIL nothing to test"); yield break; }
            Chapter1.Hour = 11f;
            float hpWas = pl.Health.Max; pl.Health.SetMax(6000f, true);
            Vector3 o = M["crypt_origin"];
            Log($"fort: the way out on the mountain at {M["ruins_exit"]}, {(new Vector3(M["ruins_exit"].x - M["ruins"].x, 0f, M["ruins_exit"].z - M["ruins"].z)).magnitude:0} m from the ruins, {M["ruins_exit"].y - M["ruins"].y:0} m above them");
            if (!Chapter1Foes.Collapsed)
            {
                Chapter1Director.Put(pl, M["crypt_out"] + Vector3.up * 0.2f);
                yield return Wait(0.8f);
                yield return Walk(M["crypt_door"] + Vector3.forward * 1.5f, 6f, 0.3f);
                yield return Wait(2f);
                Log($"fort: in by the ruins inside={Chapter1Foes.Inside} collapsed={Chapter1Foes.Collapsed} (expected False: still in the first room)");
                Chapter1Director.Put(pl, o + new Vector3(0f, 0.2f, 21f));
                yield return Wait(1.5f);
                Log($"fort: past the first room: collapsed={Chapter1Foes.Collapsed} (expected True) stones shown={Chapter1Places.CryptRubbleIn != null && Chapter1Places.CryptRubbleIn.activeSelf}");
                yield return View("101_derrumbe", o + new Vector3(0f, 2.2f, 21f), o + new Vector3(0f, 1.2f, 14f));
            }
            else if (Chapter1Foes.Inside != "crypt")
            {
                // the way in has fallen already: in by the mountain
                Chapter1Director.Put(pl, M["crypt2_out"] + Vector3.up * 0.2f);
                yield return Wait(0.8f);
                yield return Walk(M["crypt2_door"], 5f, 0.3f);
                yield return Wait(2f);
                Log($"fort: the ruins' way fell before: in by the mountain inside={Chapter1Foes.Inside} (expected crypt)");
            }
            Chapter1Director.Put(pl, o + new Vector3(0f, 0.2f, 19f));
            yield return Wait(0.6f);
            yield return Walk(M["crypt_exit"], 5f, 0.3f);
            yield return Wait(1.5f);
            Log($"fort: back to the stair: inside={Chapter1Foes.Inside} (expected crypt) stopped at {(pl.transform.position - o).z:0.0} m (expected > 16)");
            if (!Q.Has("lord_down"))
            {
                var hall = G("crypt_hall"); var room = G("crypt_room");
                if (hall != null) Down(hall); if (room != null) Down(room);
                yield return Wait(4.5f);
                Down(G("crypt_lord"));
            }
            yield return Wait(4f);
            Log($"fort: the slab behind the tomb solid={Chapter1Places.CryptSlabCol != null && Chapter1Places.CryptSlabCol.enabled} (expected False)");
            Chapter1Director.Put(pl, o + new Vector3(-2.6f, 0.2f, 52.8f));
            yield return Wait(0.5f);
            yield return Walk(o + new Vector3(0f, 0f, 57f), 4f, 0.5f);
            yield return Walk(o + new Vector3(0f, 0f, 66f), 4f, 0.5f);
            Log($"fort: through the gap behind the tomb={walked} now at {(pl.transform.position - o).z:0} m");
            {
                // falling in there: one comes back inside, by the fallen stones
                var D = Chapter1Director.Instance;
                if (D != null)
                {
                    pl.Health.TakeDamage(pl.Health.Max * 2f);
                    yield return Wait(1.5f);
                    bool down = D.Down;
                    D.Respawn();
                    yield return Wait(1f);
                    Vector3 r = pl.transform.position - o;
                    Log($"fort: fell in the fort: down={down} came back inside={Chapter1Foes.Inside} (expected crypt) at {r.z:0.0} m into it (expected ~19.5, past the stones), last rest was {(D.RestSpot - o).magnitude:0} m away");
                    pl.Health.Heal(pl.Health.Max);
                }
            }
            // the hall of pillars and its ghosts; what the trident does to them
            Chapter1Director.Put(pl, o + new Vector3(0f, 0.2f, 72f));
            yield return Wait(1.5f);
            var h2 = G("crypt_hall2"); var bk = G("crypt_barracks");
            Log($"fort: deep ghosts {(h2 != null ? h2.Foes.Count : 0) + (bk != null ? bk.Foes.Count : 0)} (expected 5)");
            yield return View("102_sala_columnas", o + new Vector3(11f, 3.2f, 72f), o + new Vector3(-4f, 1f, 88f));
            yield return View("103_cuartel", o + new Vector3(41.5f, 3f, 81.5f), o + new Vector3(52f, 1f, 95f));
            yield return View("104_cueva_montana", o + new Vector3(40f, 3f, 123f), o + new Vector3(52f, 1.5f, 146f));
            Fighter gh = h2 != null && h2.Foes.Count > 0 ? h2.Foes[0] : null;
            if (gh != null)
            {
                var keep = pl.CurrentWeapon != null ? pl.CurrentWeapon.Stats : WeaponLibrary.Dory;
                var tw = WeaponFactory.Create(WeaponLibrary.PoseidonTrident); pl.Equip(tw);
                yield return Wait(0.3f);
                yield return View("108_tridente_nuevo", tw.transform.position + pl.transform.right * 0.9f + Vector3.up * 0.35f, tw.transform.position + tw.transform.forward * 0.9f);
                float h0 = gh.Health.Current; gh.ReceiveHit(pl, 20f, AttackType.Light, pl.transform.forward); float dT = h0 - gh.Health.Current;
                float sGhost = Fighter.HitScale != null ? Fighter.HitScale(pl, gh) : 1f, sLiving = Fighter.HitScale != null ? Fighter.HitScale(pl, pl) : 1f;
                var tw2 = pl.CurrentWeapon; pl.DropWeapon(Vector3.zero); if (tw2 != null) Destroy(tw2.gameObject);
                pl.Equip(WeaponFactory.Create(keep));
                var gh2 = h2.Foes.Count > 1 ? h2.Foes[1] : gh;
                h0 = gh2.Health.Current; gh2.ReceiveHit(pl, 20f, AttackType.Light, pl.transform.forward); float dS = h0 - gh2.Health.Current;
                Log($"fort: a ghost hit for 20 with the trident lost {dT:0.0}, with the {keep.Name} {dS:0.0} (expected x1.5: {dT / Mathf.Max(0.01f, dS):0.00}); scale on a ghost {sGhost:0.0}, on the living {sLiving:0.0}");
            }
            if (h2 != null) Down(h2); if (bk != null) Down(bk);
            yield return Wait(0.5f);
            // out on the mountain
            Chapter1Director.Put(pl, M["crypt_in2"]);
            yield return Wait(0.8f);
            yield return Walk(M["crypt_exit2"], 6f, 0.3f);
            yield return Wait(2f);
            Vector3 ex = M["ruins_exit"];
            Log($"fort: up the far stair: inside={Chapter1Foes.Inside ?? "out"} (expected out) {(new Vector3(pl.transform.position.x - ex.x, 0f, pl.transform.position.z - ex.z)).magnitude:0.0} m from the mouth, grounded={pl.IsGrounded}");
            if (!mouthShot && Chapter1Places.Marks.TryGetValue("crypt2_out", out var mo) && Chapter1Places.Marks.TryGetValue("crypt2_door", out var md))
            {
                mouthShot = true;
                Vector3 away = mo - md; away.y = 0f; away.Normalize();
                Vector3 eye = mo + away * 16f + Vector3.Cross(Vector3.up, away) * 5f; eye.y = Chapter1Land.HeightAt(eye.x, eye.z) + 4f;
                yield return View("92_boca_montana", eye, md + Vector3.up * 1.5f);
            }
            cam.SnapToTarget();
            yield return Shot("105_salida_montana");
            Vector3 dOut = (M["crypt2_out"] - M["crypt2_door"]); dOut.y = 0f; dOut.Normalize();
            yield return View("106_boca_montana", M["crypt2_out"] + dOut * 6f + Vector3.up * 2.5f, M["crypt2_door"] + Vector3.up * 1.5f);
            yield return View("106b_monte_lejos", M["crypt2_out"] + dOut * 40f + Vector3.up * 14f, M["crypt2_door"]);
            // the ruins' door: shut
            Chapter1Director.Put(pl, M["crypt_out"] + Vector3.up * 0.2f);
            yield return Wait(0.8f);
            yield return Walk(M["crypt_door"] + Vector3.forward * 1.5f, 5f, 0.3f);
            yield return Wait(1.5f);
            Log($"fort: by the ruins' door again: inside={Chapter1Foes.Inside ?? "out"} (expected out: it fell)");
            yield return View("107_ruinas_derrumbadas", M["crypt_out"] + Vector3.up * 2.4f + Vector3.back * 3f, M["crypt_door"] + Vector3.up * 1f);
            // back in from the mountain, and out again
            Chapter1Director.Put(pl, M["crypt2_out"] + Vector3.up * 0.2f);
            yield return Wait(0.8f);
            yield return Walk(M["crypt2_door"], 5f, 0.3f);
            yield return Wait(2f);
            Log($"fort: in by the mountain: inside={Chapter1Foes.Inside} (expected crypt) {(pl.transform.position - o).z:0} m into the fort");
            Chapter1Director.Put(pl, M["crypt_in2"]);
            yield return Wait(0.5f);
            yield return Walk(M["crypt_exit2"], 6f, 0.3f);
            yield return Wait(1.6f);
            pl.Health.SetMax(hpWas, true);
        }

        /// <summary>The save: the first run does some things (quests, a rest by the hunters' fire, the clock, the blessing,
        /// the trident in hand) and leaves; the second comes back to all of it, then reaches the end (chapter II opens).</summary>
        /// <summary>"-ch1duo": two on one horse (the second on the croup strikes and shoots, he does not steer; the
        /// rider gets down and he moves up into the saddle), claiming a horse (the coloured cloth, nobody else takes
        /// its reins, one each), and calling it from afar.</summary>
        IEnumerator DuoRun()
        {
            pl.Health.SetMax(6000f, true);
            var camp = Chapter1Places.Spot("camp");
            var h = HorseRide.Nearest(camp, 90f, 1e6f);
            if (h == null) { Log("duo: FAIL no horse"); yield break; }
            var road = camp + new Vector3(0f, 0f, -45f);
            h.transform.SetPositionAndRotation(OnGround(road.x, road.z, 0f), Quaternion.LookRotation(Vector3.forward));
            Vector3 left = -Vector3.Cross(Vector3.up, h.Forward);
            Chapter1Director.Put(pl, OnGround(road.x, road.z) + left * 1.3f);
            var look = Prologue.SpartanLook("Compañero", 4242);
            var mate = CharacterFactory.Create("Compañero", look, OnGround(road.x, road.z) - left * 1.3f, Quaternion.identity, pl.TeamId);
            var foe = CharacterFactory.Create("Extraño", Prologue.SpartanLook("Extraño", 77), OnGround(road.x, road.z) + h.Forward * 3f, Quaternion.identity, pl.TeamId + 7);
            foe.Harmless = true;
            yield return Wait(1f);
            // claimed by the player: the cloth, and nobody else takes the reins
            h.Claim(pl, Gladiator.Net.NetSession.TeamColors[2], false);
            bool cloth = h.transform.Find("ClaimCloth") != null;
            bool mateDrives = mate.TryMount(h);
            Log($"duo: claimed owner={(h.Owner == pl)} cloth={cloth} (expected True True); the companion may not take the reins: mounted={mateDrives} (expected False)");
            if (mateDrives) mate.Dismount();
            // the player up in the saddle, the companion on the croup
            pl.TryMount(h);
            while (pl.MountAnim < 1f) yield return null;
            bool onCroup = mate.TryMount(h);
            bool foeCroup = foe.TryMount(h);
            Chapter1Director.Put(foe, foe.transform.position + left * 12f); // out of the way of the gallop
            while (mate.MountAnim < 1f) yield return null;
            Log($"duo: companion on the croup={onCroup} pillion={mate.Pillion} passenger={(h.Passenger == mate)} (expected True True True); a stranger may not={foeCroup} (expected False)");
            yield return Side("d01_dos_a_caballo", h, 4.5f);
            // the rider gallops: the croup goes with the horse
            Vector3 runDir = h.Forward;
            for (float t = 0f; t < 3f; t += Time.deltaTime) { pl.Move(runDir); mate.Move(Vector3.left); yield return null; }
            Vector3 seat = h.transform.position - h.Forward * HorseRide.PillionBehind;
            float off = new Vector2(mate.transform.position.x - seat.x, mate.transform.position.z - seat.z).magnitude;
            Log($"duo: at a gallop {pl.RideSpeedNow:0.0} m/s: the companion {off:0.00} m from the croup (expected < 0.1), {mate.transform.position.y - h.transform.position.y:0.00} m over the hooves; still mounted={mate.Mounted == h}");
            yield return Side("d02_galope_a_la_grupa", h, 6f);
            // he strikes to the side from the croup
            Vector3 side = Vector3.Cross(Vector3.up, h.Forward);
            mate.SetFacing(side);
            for (float t = 0f; t < 0.4f; t += Time.deltaTime) { pl.Move(runDir); yield return null; }
            bool struck = mate.TryAttack(AttackType.Light);
            float turned = Vector3.Angle(mate.transform.forward, side);
            yield return Wait(0.15f);
            yield return Side("d03_golpe_desde_la_grupa", h, 5f);
            Log($"duo: a blow from the croup started={struck} (expected True), turned to the side ({turned:0} deg off it, expected < 30)");
            for (float t = 0f; t < 1f; t += Time.deltaTime) { pl.Move(Vector3.zero); yield return null; }
            // the rider gets down: the companion moves up into the saddle? not on the player's own horse
            pl.Dismount();
            yield return Wait(0.8f);
            Log($"duo: rider down from his own horse: the companion stays behind={mate.Pillion && h.Rider == null} (expected True: it is not his horse)");
            mate.Dismount();
            yield return Wait(0.8f);
            // a horse nobody claimed: the companion rides it with the player behind, gets down, the player moves up
            h.Unclaim();
            Chapter1Director.Put(mate, h.transform.position + left * 1.3f + Vector3.up * 0.3f);
            Chapter1Director.Put(pl, h.transform.position - left * 1.3f + Vector3.up * 0.3f);
            yield return Wait(0.6f);
            mate.TryMount(h); while (mate.MountAnim < 1f) yield return null;
            pl.TryMount(h); while (pl.MountAnim < 1f) yield return null;
            mate.Dismount();
            yield return Wait(0.3f);
            Log($"duo: the rider got down: the player moved up into the saddle={(h.Rider == pl && !pl.Pillion)} (expected True)");
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) { pl.Move(Vector3.forward); yield return null; }
            Log($"duo: he steers it now: {pl.RideSpeedNow:0.0} m/s");
            pl.Dismount();
            yield return Wait(1f);
            // one horse each: claiming another frees the first
            h.Claim(pl, Gladiator.Net.NetSession.TeamColors[0], false);
            HorseRide other = null; float best = 1e9f;
            foreach (var x in HorseRide.All) if (x != null && x != h && x.Rider == null) { float d = (x.transform.position - h.transform.position).sqrMagnitude; if (d < best) { best = d; other = x; } }
            if (other != null)
            {
                other.Claim(pl, Gladiator.Net.NetSession.TeamColors[0], false);
                yield return null; // the old cloth goes at the end of the frame
                yield return Side("d04_caballo_reclamado", other, 4.5f);
                Log($"duo: claimed a second horse: the first is free={(h.Owner == null && h.transform.Find("ClaimCloth") == null)}, the second his={(other.Owner == pl)} (expected True True)");
                // called from 40 m away (round the camp): it comes
                Vector3 far = other.transform.position + new Vector3(40f, 0f, 0f);
                Chapter1Director.Put(pl, OnGround(far.x, far.z));
                yield return Wait(0.5f);
                float d0 = (other.transform.position - pl.transform.position).magnitude;
                other.CallTo(pl, false);
                float t0 = Time.time;
                while (other.Coming && Time.time - t0 < 30f) yield return null;
                float d1 = (other.transform.position - pl.transform.position).magnitude;
                Log($"duo: called from {d0:0} m: came in {Time.time - t0:0.0} s to {d1:0.0} m (expected < 4)");
                yield return Side("d05_caballo_llamado", other, 7f);
            }
            Destroy(mate.gameObject); Destroy(foe.gameObject);
        }

        /// <summary>"-ch1roads": the healing kit (1 potion and 2 bandages at the start, what each heals, the chests'
        /// odds), the new camps of the mountain road (Persians and bandits, 3 or 4 each), the Persian patrols walking
        /// their roads, and the carts going up and down.</summary>
        /// <summary>"-ch1village": the burning village and its quest (Nicias, the Persians, the cut, the reward), Dorcas'
        /// market, the mercenaries (neutral), the wolves, the frontier wall (its gates shut, the Theban guards, the
        /// river's grate) and the new small camps.</summary>
        IEnumerator VillageRun()
        {
            var Q = Chapter1Quests.Instance; var T = Chapter1Things.Instance; var F = Chapter1Foes.Instance; var V = Chapter1Village.Instance;
            var M = Chapter1Places.Marks;
            if (Q == null || T == null || F == null || V == null) { Log("village: FAIL nothing to test"); yield break; }
            Vector3 vc = Chapter1Places.Spot("village"), rc = Chapter1Places.Spot("refugees");
            int blazes = Chapter1Places.VillageRuin != null ? Chapter1Places.VillageRuin.GetComponentsInChildren<Ch1Blaze>(true).Length : 0;
            int villagers = 0, refugees = 0; foreach (var m in Chapter1Places.Folk) { if (m.Kind == "villager") villagers++; if (m.Kind == "refugee") refugees++; }
            Log($"village: homes {Chapter1Places.VillageHomes} (expected 10) doors {Chapter1Places.VillageDoors.FindAll(d => d != null).Count}, burning={Chapter1Places.VillageRuin != null && Chapter1Places.VillageRuin.activeSelf} rebuilt shown={Chapter1Places.VillageFixed != null && Chapter1Places.VillageFixed.activeSelf} (expected True/False), fires {blazes}, villagers {villagers} (expected 8) refugees {refugees} (expected 6)");
            Log($"wall: {Chapter1Places.WallPieces} stretches, culverts {Chapter1Places.Culverts} (expected 1), towers {Chapter1Gen.WallTowers.Length / 2}; small camps: {System.Array.FindAll(Chapter1Gen.Places, p => p.Id.StartsWith("mcamp")).Length} mercenaries, {System.Array.FindAll(Chapter1Gen.Places, p => p.Id.StartsWith("bcamp")).Length} bandits, {System.Array.FindAll(Chapter1Gen.Places, p => p.Id.StartsWith("pcamp")).Length} Persians; wolf packs {Chapter1Foes.WolfPackCount}");
            Chapter1.Hour = 11f;
            // 1. the refugees: Nicias gives the quest
            Fighter Nic(bool home) { for (int i = 0; i < T.Folk.Count && i < Chapter1Places.Folk.Count; i++) if (T.Folk[i] != null && Chapter1Places.Folk[i].Kind == (home ? "villager" : "refugee") && T.Folk[i].DisplayName.StartsWith("Nicias")) return T.Folk[i]; return null; }
            Chapter1Director.Put(pl, rc + new Vector3(0f, 0.3f, -3f));
            yield return Wait(2f);
            var nic = Nic(false);
            Log($"village: Nicias in the refugees' camp: {(nic != null && nic.gameObject.activeInHierarchy)}");
            if (nic == null) yield break;
            Chapter1Director.Put(pl, nic.transform.position + nic.transform.forward * 1.8f + Vector3.up * 0.3f);
            yield return Wait(0.5f);
            T.Talk(nic);
            yield return Wait(0.5f);
            Log($"village: asked Nicias: q_village={Q.Has("q_village")} stage {Q.Stage("village")} (expected 0) line '{Q.Line.Replace("\n", " / ")}'");
            // 2. the village burning: ten Persians at the doors
            Chapter1Director.Put(pl, vc + new Vector3(-70f, 0.3f, -20f));
            yield return Wait(3f);
            Log($"village: Persians {F.VillageRaiders.Count} (expected 10) in {F.Groups.FindAll(g => g.Id.StartsWith("vraid")).Count} pairs, the compass shows {Q.FoesShown} of them");
            yield return View("v1_aldea_en_llamas", vc + new Vector3(-48f, 18f, -40f), vc + new Vector3(0f, 2f, 4f));
            yield return View("v2_aldea_llamas_cerca", vc + new Vector3(-20f, 6f, -14f), vc + new Vector3(4f, 3f, 10f));
            Chapter1.Hour = 22f;
            yield return View("v3_aldea_llamas_noche", vc + new Vector3(-48f, 18f, -40f), vc + new Vector3(0f, 2f, 4f));
            Chapter1.Hour = 11f;
            foreach (var g in F.Groups.FindAll(x => x.Id.StartsWith("vraid"))) Down(g);
            yield return Wait(1.5f);
            Log($"village: Persians down {F.VillageDown}/10, village_free={Q.Has("village_free")} stage {Q.Stage("village")} (expected 1) line '{Q.Line.Replace("\n", " / ")}'");
            // 3. back to Nicias: told, then home together (the cut)
            Chapter1Director.Put(pl, nic.transform.position + nic.transform.forward * 1.8f + Vector3.up * 0.3f);
            yield return Wait(1f);
            T.Talk(nic);
            yield return Wait(0.5f);
            Log($"village: told Nicias: stage {Q.Stage("village")} (expected 2) line '{Q.Line.Replace("\n", " / ")}'");
            int d0 = Chapter1Loot.Drachmas; float h0 = Chapter1.Clock;
            T.Talk(nic);
            yield return Wait(4f);
            Log($"village: the cut: in it={V.InScene} rebuilt={Chapter1Village.Rebuilt}");
            yield return Shot("v4_corte_camara");
            for (float t = 0f; t < 40f && (V.InScene || !Chapter1Village.Rebuilt); t += 0.5f) yield return Wait(0.5f);
            yield return Wait(1f);
            yield return Shot("v5_nicias_agradece");
            int home = 0, still = 0;
            for (int i = 0; i < T.Folk.Count && i < Chapter1Places.Folk.Count; i++) { var f = T.Folk[i]; if (f == null) continue; if (Chapter1Places.Folk[i].Kind == "villager" && f.gameObject.activeInHierarchy) home++; if (Chapter1Places.Folk[i].Kind == "refugee" && f.gameObject.activeInHierarchy) still++; }
            Log($"village: rebuilt={Chapter1Village.Rebuilt} done={Q.Done("village")} shots {V.Shots}; burning shown={Chapter1Places.VillageRuin.activeSelf} rebuilt shown={Chapter1Places.VillageFixed.activeSelf} (expected False/True); villagers at home {home} (expected 8), refugees left {still} (expected 0); drachmas {d0} -> {Chapter1Loot.Drachmas} (expected +{Chapter1Village.Reward}); hours gone {Chapter1.Clock - h0:0.0} (expected about 7); player {(pl.transform.position - vc).magnitude:0} m from the village; the map calls the old camp '{System.Array.Find(Chapter1Gen.Places, p => p.Id == "refugees").Name}'");
            yield return View("v6_aldea_reconstruida", vc + new Vector3(-48f, 18f, -40f), vc + new Vector3(0f, 2f, 4f));
            yield return View("v7_mercado", vc + new Vector3(-12f, 4f, -20f), vc + new Vector3(-6f, 1.5f, -7f));
            // 4. Dorcas' market
            Fighter dorcas = null; foreach (var f in T.Folk) if (f != null && f.DisplayName.StartsWith("Dorcas")) dorcas = f;
            Chapter1Director.Put(pl, dorcas.transform.position + dorcas.transform.forward * 1.8f + Vector3.up * 0.3f);
            yield return Wait(0.8f);
            T.OpenTalk(dorcas);
            yield return Wait(0.3f);
            Log($"market: the talk offers '{Chapter1Things.MenuText.Replace("\n", " | ")}'");
            Gladiator.UI.ChoiceMenu.Instance?.Close();
            int p0 = Supplies.Potions, dr = Chapter1Loot.Drachmas;
            string s1 = T.Buy("potion", "POCION DE VIDA", 25);
            Log($"market: a potion: '{s1}' potions {p0} -> {Supplies.Potions}, drachmas {dr} -> {Chapter1Loot.Drachmas}");
            Chapter1Loot.Drachmas += 50;
            string s2 = T.Buy("kopis", "KOPIS", 45);
            var lying = Weapon.FindNearestGround(pl.transform.position, 3f);
            Log($"market: a kopis: '{s2}' at his feet: {lying?.Stats.Name}; drachmas {Chapter1Loot.Drachmas}");
            Chapter1Loot.Drachmas = 3;
            Log($"market: with 3 drachmas a bandage: '{T.Buy("bandage", "VENDAJE", 10)}'");
            // 5. the old refugees' camp: mercenaries now, neutral
            Chapter1Director.Put(pl, rc + new Vector3(30f, 0.3f, -30f));
            yield return Wait(3f);
            var rm = G("refugees");
            Log($"mercenaries in the old camp: {(rm != null ? rm.Foes.Count : 0)} (expected 5), neutral={rm?.Neutral} awake={rm?.Awake}");
            if (rm != null)
            {
                Chapter1Director.Put(pl, rm.Anchor + new Vector3(3f, 0.3f, -3f));
                yield return Wait(2.5f);
                Log($"mercenaries: the player among them, awake={rm.Awake} (expected False: they leave him alone)");
                yield return View("v8_mercenarios", rm.Anchor + new Vector3(10f, 4f, -10f), rm.Anchor);
                rm.Foes[0].Health.TakeDamage(6f);
                yield return Wait(1f);
                Log($"mercenaries: struck one: awake={rm.Awake} (expected True)");
            }
            // 6. a small camp of mercenaries (neutral too), the new bandits' and Persians' camps
            foreach (var id in new[] { "mcamp2", "bcamp4", "pcamp8" })
            {
                Chapter1Director.Put(pl, M[id] + new Vector3(25f, 0.3f, 25f));
                yield return Wait(2.5f);
                var g = G(id);
                Log($"camp {id}: {(g != null ? g.Foes.Count : 0)} men ({(g != null && g.Foes.Count > 0 ? g.Foes[0].DisplayName : "-")}), neutral={g?.Neutral}, awake at 35 m={g?.Awake} (expected False)");
                if (id == "mcamp2") yield return View("v9_campamento_mercenarios", M[id] + new Vector3(12f, 5f, 12f), M[id]);
            }
            // 7. the wolves
            int packs = 0;
            for (int i = 0; i < 3; i++)
            {
                Chapter1Director.Put(pl, M["wolves" + i] + new Vector3(40f, 0.3f, 0f));
                yield return Wait(2f);
                var g = G("wolves" + i);
                if (g != null) packs++;
                Log($"wolves{i}: {(g != null ? g.Foes.Count : 0)} wolves (expected {(i % 2 == 0 ? 3 : 2)}), awake at 40 m={g?.Awake}");
                if (i == 0 && g != null)
                {
                    Chapter1Director.Put(pl, M["wolves0"] + new Vector3(14f, 0.3f, 0f));
                    yield return Wait(1.5f);
                    Log($"wolves0: at 14 m awake={g.Awake} (expected True)");
                    yield return View("v10_lobos", M["wolves0"] + new Vector3(10f, 4f, 8f), M["wolves0"]);
                }
            }
            // 8. the frontier wall: the gates shut, their guards, the towers, the river's grate
            Vector3 gate = Chapter1Places.Spot("gates");
            Chapter1Director.Put(pl, gate + new Vector3(0f, 0.3f, 60f));
            yield return Wait(3f);
            var tg = G("tgate");
            Log($"gates: guards {(tg != null ? tg.Foes.Count : 0)} (expected 4) ({(tg != null && tg.Foes.Count > 0 ? tg.Foes[0].DisplayName : "-")}), awake at 50 m={tg?.Awake}");
            yield return View("v11_puertas_beocia", gate + new Vector3(18f, 9f, 40f), gate + new Vector3(0f, 4f, 0f));
            if (tg != null) Down(tg);
            Chapter1Director.Put(pl, gate + new Vector3(0f, 0.3f, 6f));
            yield return Wait(0.5f);
            yield return Walk(gate + new Vector3(0f, 0f, -20f), 5f);
            Log($"gates: walking south into them, he stopped {pl.transform.position.z - gate.z:0.0} m north of their middle (expected > 0: they are shut)");
            float wx = Chapter1Gen.WorldX(330f), wz = Chapter1Gen.WorldZ(629f);
            Chapter1Director.Put(pl, new Vector3(wx, Chapter1Land.HeightAt(wx, wz + 10f) + 0.3f, wz + 10f));
            yield return Wait(0.6f);
            yield return Walk(new Vector3(wx, 0f, wz - 20f), 6f);
            Log($"wall: walking south into it in the west, he stopped {pl.transform.position.z - wz:0.0} m north of it (expected > 0)");
            for (int i = 0; i < Chapter1Gen.WallTowers.Length / 2; i++)
            {
                Vector3 tw = M["wtower" + i];
                if (i != 1 && i != 4) continue;
                Chapter1Director.Put(pl, tw + new Vector3(0f, 0.3f, 60f));
                yield return Wait(2.5f);
                var g = G("wtower" + i);
                Log($"tower {i}: guards {(g != null ? g.Foes.Count : 0)} (expected 2)");
                yield return View("v12_torre_" + i, tw + new Vector3(20f, 8f, 30f), tw + new Vector3(0f, 6f, -8f));
            }
            if (M.TryGetValue("wall_grate0", out var gr))
            {
                yield return View("v13_reja_del_rio", gr + new Vector3(4f, 3f, 16f), gr + new Vector3(0f, 1.5f, 0f));
                Chapter1Director.Put(pl, new Vector3(gr.x, Chapter1Land.HeightAt(gr.x, gr.z + 8f) + 0.5f, gr.z + 8f));
                yield return Wait(0.6f);
                yield return Walk(gr + new Vector3(0f, 0f, -15f), 6f);
                Log($"grate: wading south along the river, he stopped {pl.transform.position.z - gr.z:0.0} m north of it (expected > 0: barred)");
            }
            var cart = Chapter1Carts.Instance != null ? Chapter1Carts.Instance.Carts.Find(c => c.Road == "puerto-tebas") : null;
            if (cart != null) Log($"carts: puerto-tebas turns back {cart.Path[cart.Path.Count - 1].z - gate.z:0} m north of the gates (expected > 0)");
            Log($"village: all quests done {Q.Completed}, the hour {Journey.Clock(Chapter1.Hour)}");
        }

        /// <summary>"-ch1beasts": bears and boars (they wake, they fight, they fall), and the small life of the land:
        /// birds, hares (they bolt), fish (they leap), the flocks.</summary>
        IEnumerator BeastsRun()
        {
            var F = Chapter1Foes.Instance; var C = Chapter1Critters.Instance; var M = Chapter1Places.Marks;
            if (F == null || C == null) { Log("beasts: FAIL nothing to test"); yield break; }
            Log($"critters: birds {C.Birds}, hares {C.Hares}, fish {C.Fishes}, sheep and goats {C.Grazers}");
            Chapter1.Hour = 10f;
            foreach (var id in new[] { "bear0", "boar0", "boar1" })
            {
                { Vector3 s0 = M[id] + new Vector3(35f, 0f, 0f); s0.y = Chapter1Land.HeightAt(s0.x, s0.z) + 0.4f; Chapter1Director.Put(pl, s0); }
                yield return Wait(2.5f);
                var g = G(id);
                if (g == null) Log($"{id}: nothing yet; mark {M[id]} player {pl.transform.position} ground there {Chapter1Land.HeightAt(M[id].x, M[id].z):0.0}");
                Log($"{id}: {(g != null ? g.Foes.Count : 0)} ({(g != null && g.Foes.Count > 0 ? g.Foes[0].DisplayName + " hp " + g.Foes[0].Health.Max.ToString("0") + " dmg x" + g.Foes[0].DamageMultiplier.ToString("0.0") + " speed " + g.Foes[0].MoveSpeed.ToString("0.0") : "-")}), awake at 35 m={g?.Awake}");
                if (g == null || g.Foes.Count == 0) continue;
                var b = g.Foes[0];
                yield return View("b_" + id + "_quieto", b.transform.position + b.transform.right * 4f + Vector3.up * 1.6f + b.transform.forward * 2f, b.transform.position + Vector3.up * 0.6f);
                { Vector3 s1 = b.transform.position + new Vector3(9f, 0f, 0f); s1.y = Chapter1Land.HeightAt(s1.x, s1.z) + 0.4f; Chapter1Director.Put(pl, s1); }
                float hp0 = pl.Health.Current;
                yield return Wait(4f);
                Log($"{id}: at 9 m awake={g.Awake} (expected False: {(id.StartsWith("bear") ? "a bear is neutral" : "a boar waits till 5 m")})");
                if (id.StartsWith("bear")) { b.Health.TakeDamage(5f); yield return Wait(1f); Log($"{id}: struck: awake={g.Awake} (expected True)"); }
                else { Vector3 s2 = b.transform.position + new Vector3(4f, 0f, 0f); s2.y = Chapter1Land.HeightAt(s2.x, s2.z) + 0.4f; Chapter1Director.Put(pl, s2); yield return Wait(1f); Log($"{id}: at 4 m awake={g.Awake} (expected True)"); }
                yield return Wait(3f);
                Log($"{id}: fighting, it came to {(b.transform.position - pl.transform.position).magnitude:0.0} m, the player's life {hp0:0} -> {pl.Health.Current:0}");
                cam.enabled = false;
                cam.transform.position = pl.transform.position + new Vector3(-5f, 2.5f, -5f); cam.transform.rotation = Quaternion.LookRotation(b.transform.position - cam.transform.position);
                yield return Wait(0.3f);
                yield return Shot("b_" + id + "_ataca");
                cam.enabled = true;
                Down(g);
                yield return Wait(2f);
                Log($"{id}: down={!b.IsAlive} cleared={g.Cleared}");
                yield return View("b_" + id + "_caido", b.transform.position + new Vector3(3f, 2f, 3f), b.transform.position);
                if (Chapter1Director.Instance != null && Chapter1Director.Instance.Down) { Log($"{id}: it beat the player down"); Chapter1Director.Instance.DebugRaised(); }
                pl.Health.Heal(pl.Health.Max);
                for (float t = 0f; t < 6f && pl.KnockedOut; t += 0.2f) yield return Wait(0.2f); // (thrown down by it: up again first)
            }
            // a hare bolts
            int b0 = C.Bolted;
            var hare = GameObject.Find("Critters").transform.Find("Hare");
            if (hare != null)
            {
                Chapter1Director.Put(pl, hare.position + new Vector3(30f, 0.3f, 0f));
                yield return Wait(1f);
                Vector3 h0 = hare.position;
                yield return View("b_liebre", hare.position + new Vector3(2.5f, 1f, 2.5f), hare.position);
                Chapter1Director.Put(pl, hare.position + new Vector3(6f, 0.3f, 0f));
                yield return Wait(2.5f);
                Log($"hare: bolted {C.Bolted - b0} (expected >= 1), ran {(hare.position - h0).magnitude:0} m");
            }
            // birds over a Persian camp, gulls by the port, a flock of goats, the fish in a stream
            yield return View("b_buitres", M["pcamp1"] + new Vector3(30f, 8f, 30f), M["pcamp1"] + new Vector3(0f, 16f, 0f));
            yield return View("b_gaviotas", Chapter1Places.Spot("port") + new Vector3(-10f, 8f, -30f), Chapter1Places.Spot("port") + new Vector3(40f, 20f, 0f));
            { var g = Chapter1Land.HeightAt(Chapter1Gen.WorldX(300f), Chapter1Gen.WorldZ(290f)); var c = new Vector3(Chapter1Gen.WorldX(300f), g, Chapter1Gen.WorldZ(290f)); yield return View("b_cabras", c + new Vector3(10f, 4f, 10f), c); }
            var s = Chapter1Gen.Streams[1]; var q = s.Line[40]; var sp = new Vector3(Chapter1Gen.WorldX(q[0]), s.Level[40], Chapter1Gen.WorldZ(q[1]));
            Chapter1Director.Put(pl, sp + new Vector3(8f, 1f, 0f));
            int j0 = C.Jumps; yield return Wait(30f);
            Log($"fish: leaps in 30 s near the stream {C.Jumps - j0} (somewhere in sight)");
            yield return View("b_rio_peces", sp + new Vector3(4f, 2.5f, 4f), sp);
        }

        /// <summary>Picks the option of the open talk menu whose label holds <paramref name="part"/>; false when none.</summary>
        static bool Pick(string part)
        {
            var menu = Gladiator.UI.ChoiceMenu.Instance;
            if (menu == null || !menu.IsOpen) return false;
            var labels = new List<string>(); string d = menu.Describe();
            for (int i = d.IndexOf('['); i >= 0; i = d.IndexOf('[', i + 1)) { int j = d.IndexOf(']', i); if (j < 0) break; labels.Add(d.Substring(i + 1, j - i - 1)); }
            int k = labels.FindIndex(l => l.Contains(part));
            if (k < 0) return false;
            menu.Select(k); menu.Choose();
            return true;
        }

        /// <summary>"-ch1main": the chapter's own road. Dienekes and Agis; three things to say to anybody, the way to one
        /// or two places; the messenger on the road, his camp (the red cross), the mercenaries' clothes, a skirmish, the
        /// naphtha and the river's grate, over the wall at nightfall, the rope up the wall of Thebes.</summary>
        IEnumerator MainRun()
        {
            var Q = Chapter1Quests.Instance; var T = Chapter1Things.Instance; var F = Chapter1Foes.Instance; var MM = Chapter1Main.Instance; var M = Chapter1Places.Marks;
            if (Q == null || T == null || F == null || MM == null) { Log("main: FAIL nothing to test"); yield break; }
            Fighter Folk(string start) { foreach (var f in T.Folk) if (f != null && f.DisplayName.StartsWith(start)) return f; return null; }
            Fighter merc = null;
            // back to a place: there till its people are there again
            IEnumerator BackTo(string where)
            {
                Chapter1Director.Put(pl, OnGround(M[where].x + 12f, M[where].z + 12f));
                yield return Wait(1f);
                for (float t = 0f; t < 10f; t += 0.5f)
                {
                    var g = G(where); var k = g != null ? g.Foes.Find(x => x != null && x.DisplayName.StartsWith("Kleandros")) : null;
                    if (k != null && k.gameObject.activeInHierarchy) { merc = k; break; }
                    yield return Wait(0.5f);
                }
                pl.Health.Heal(pl.Health.Max);
            }
            IEnumerator TalkTo(Fighter man) { Chapter1Director.Put(pl, man.transform.position + man.transform.forward * 1.8f + Vector3.up * 0.3f); yield return Wait(0.6f); T.OpenTalk(man); yield return Wait(0.3f); }
            // Dienekes: the sword of Mycenae; Agis: his friend in the port
            var dk = Folk("Dienekes"); var ag = Folk("Agis");
            yield return TalkTo(dk);
            Log($"main: Dienekes offers: {Chapter1Things.MenuText}");
            Pick("RUINAS"); yield return Wait(0.3f);
            Log($"main: q_ruins={Q.Has("q_ruins")} the quest '{Chapter1Quests.ById("ruins").Title}'; he says: {Chapter1Things.MenuText}");
            Gladiator.UI.ChoiceMenu.Instance?.Close();
            yield return TalkTo(ag);
            Pick("AGIS"); yield return Wait(0.3f);
            Log($"main: q_friend={Q.Has("q_friend")}: {Chapter1Things.MenuText}");
            Pick("COMO LLEGO"); yield return Wait(0.3f);
            Log($"main: Agis knows the way to: {Chapter1Things.MenuText}");
            Pick("EL "); yield return Wait(0.3f);
            Log($"main: the way: {Chapter1Things.MenuText}");
            Gladiator.UI.ChoiceMenu.Instance?.Close();
            yield return Shot("m0_mapa_al_empezar");
            // out of the camp: the messenger catches him up
            Vector3 camp = Chapter1Places.Spot("camp"); Vector3 road = new Vector3(camp.x, 0f, camp.z - 120f); road.y = Chapter1Land.HeightAt(road.x, road.z) + 0.4f;
            Chapter1Director.Put(pl, road);
            for (float t = 0f; t < 30f && !Q.Has("q_main"); t += 0.5f) yield return Wait(0.5f);
            yield return Shot("m1_mensajero_en_el_camino");
            for (float t = 0f; t < 40f && MM.InScene; t += 0.5f) yield return Wait(0.5f);
            Log($"main: on the road: q_main={Q.Has("q_main")} intercepts {MM.Intercepts}; the quest line '{Q.Line.Replace("\n", " / ")}'");
            Chapter1Map.Force = true; yield return Wait(1f); yield return Shot("m2_mapa_cruz_roja"); Chapter1Map.Force = false; yield return Wait(0.5f);
            // at his camp
            Vector3 mc = M["msgcamp"];
            Chapter1Director.Put(pl, mc + new Vector3(8f, 0.4f, 8f));
            yield return Wait(2f);
            var pan = Folk("Pantites");
            Log($"main: Pantites at his camp: {(pan != null && pan.gameObject.activeInHierarchy)} ({(pan != null ? (pan.transform.position - mc).magnitude : -1f):0.0} m from its middle)");
            yield return View("m3_campamento_pantites", mc + new Vector3(9f, 3f, 9f), mc);
            yield return TalkTo(pan);
            Log($"main: Pantites offers: {Chapter1Things.MenuText}");
            Pick("TEBAS"); yield return Wait(0.3f);
            Log($"main: met={Q.Has("main_met")} rope={Q.Has("rope")} q_naphtha={Q.Has("q_naphtha")}: {Chapter1Things.MenuText}");
            Pick("FALTA"); yield return Wait(0.3f);
            Log($"main: what is missing: {Chapter1Things.MenuText}");
            Gladiator.UI.ChoiceMenu.Instance?.Close();
            // the mercenaries' clothes
            Chapter1Loot.Drachmas = 60;
            Chapter1Director.Put(pl, M["mcamp2"] + new Vector3(20f, 0.4f, 20f));
            yield return Wait(2.5f);
            var kg = G("mcamp2"); merc = kg != null ? kg.Foes.Find(x => x != null && x.DisplayName.StartsWith("Kleandros")) : null;
            if (merc != null)
            {
                Chapter1Director.Put(pl, merc.transform.position + new Vector3(1.6f, 0.3f, 0f)); yield return Wait(0.6f);
                var (_, m2, label) = T.Near();
                Log($"main: by Kleandros E says '{label}'");
                T.OpenTalk(merc); yield return Wait(0.3f);
                Log($"main: Kleandros offers: {Chapter1Things.MenuText}");
                Pick("TRABAJO"); yield return Wait(0.3f);
                Log($"main: q_mercs={Q.Has("q_mercs")} (expected True) disguise={Q.Has("disguise")} (expected False): {Chapter1Things.MenuText}");
                Gladiator.UI.ChoiceMenu.Instance?.Close();
            }
            else Log("main: FAIL no Kleandros");
            // a skirmish: all show till the player strikes
            Chapter1Director.Put(pl, M["skirm0"] + new Vector3(30f, 0.4f, 0f));
            yield return Wait(2.5f);
            var sk = F.Skirmishes.Find(s => s.Index == 0);
            if (sk != null)
            {
                float h0 = 0f; foreach (var (a, b) in sk.Pairs) h0 += a.Health.Current + b.Health.Current;
                yield return View("m4_escaramuza", M["skirm0"] + new Vector3(8f, 2.5f, 6f), M["skirm0"]);
                yield return Wait(4f);
                float h1 = 0f; foreach (var (a, b) in sk.Pairs) h1 += a.Health.Current + b.Health.Current;
                Log($"main: the skirmish: their life {h0:0} -> {h1:0} in 5 s (expected the same: nobody bleeds)");
                Chapter1Director.Put(pl, M["skirm0"] + new Vector3(4f, 0.4f, 0f)); yield return Wait(0.5f);
                sk.Pairs[0].b.Health.TakeDamage(8f);
                yield return Wait(1f);
                Log($"main: struck a Persian: broken={sk.Broken} the mercenaries on the player's side={sk.Mercs.Foes.TrueForAll(f => f.TeamId == pl.TeamId)}, persians awake={sk.Persians.Awake}");
                yield return Wait(4f);
                float h2 = 0f; foreach (var (a, b) in sk.Pairs) h2 += a.Health.Current + b.Health.Current;
                Log($"main: a real fight now: their life {h1:0} -> {h2:0}");
                Down(sk.Persians); yield return Wait(1.5f);
                Log($"main: the Persians down: fact skirm0_mercs={Q.Has("skirm0_mercs")}");
                if (merc != null)
                {
                    int xp0 = Gladiator.Progression.Experience.Xp + Gladiator.Progression.Experience.Level * 100000;
                    yield return TalkTo(merc); Pick("A SALVO"); yield return Wait(0.3f);
                    int xp1 = Gladiator.Progression.Experience.Xp + Gladiator.Progression.Experience.Level * 100000;
                    Log($"main: back with Kleandros: the quest done={Q.Done("mercs")} (expected True) xp +{xp1 - xp0} (expected > 0 while earning={Gladiator.Progression.Experience.Earning}) disguise={Q.Has("disguise")} (expected False) his camp on the map={Q.Has("mercs_paid")}: {Chapter1Things.MenuText}");
                    Gladiator.UI.ChoiceMenu.Instance?.Close();
                    Chapter1Map.Force = true; yield return Wait(0.6f); Log($"main: map names {Chapter1Map.Instance?.Names}"); yield return Shot("m4b_mapa_kleandros");
                    Chapter1Map.Force = false; yield return Wait(0.3f);
                    // the second: three Persian camps, marked on the map
                    yield return TalkTo(merc); Pick("TRABAJO"); yield return Wait(0.3f);
                    Log($"main: Kleandros's second: q_raids={Q.Has("q_raids")} stage {Q.Stage("raids")} (expected 0) compass to the nearest camp={Q.Objective().HasValue}: {Chapter1Things.MenuText}");
                    Gladiator.UI.ChoiceMenu.Instance?.Close();
                    Chapter1Map.Force = true; yield return Wait(0.6f); Log($"main: map names {Chapter1Map.Instance?.Names}"); yield return Shot("m4c_mapa_persas");
                    Chapter1Map.Force = false; yield return Wait(0.3f);
                    foreach (var pc in new[] { "pcamp1", "pcamp2", "pcamp4" })
                    {
                        Chapter1Director.Put(pl, OnGround(M[pc].x + 9f, M[pc].z + 9f)); yield return Wait(2.5f);
                        var chest = Chapter1Places.Things.Find(t => t.Kind == "chest" && t.Where == pc);
                        if (chest == null) { Log($"main: FAIL no chest at {pc}"); continue; }
                        // the chest first, with them standing: it does not count
                        if (pc == "pcamp1") { T.Use(chest); yield return Wait(3.2f); Log($"main: {pc}'s chest with its Persians standing: raided={Q.Has("raided_" + pc)} (expected False)"); T.Use(chest); yield return Wait(0.8f); }
                        Down(G(pc)); yield return Wait(1f);
                        T.Use(chest); yield return Wait(3.2f);
                        if (chest.Open) { T.Use(chest); yield return Wait(0.8f); }
                        Log($"main: {pc} cleared and its chest emptied: raided={Q.Has("raided_" + pc)} (expected True) count {Q.Raided} stage {Q.Stage("raids")}");
                    }
                    Chapter1Map.Force = true; yield return Wait(0.6f); Log($"main: map names {Chapter1Map.Instance?.Names}"); yield return Shot("m4d_mapa_saqueados");
                    Chapter1Map.Force = false; yield return Wait(0.3f);
                    yield return BackTo("mcamp2");
                    yield return TalkTo(merc);
                    Log($"main: Kleandros offers: {Chapter1Things.MenuText}");
                    Pick("SAQUEADOS"); yield return Wait(0.3f);
                    Log($"main: the camps paid={Q.Done("raids")} (expected True) pack has the sword={Pack.Items.Contains("w:espada_mercenario")} the bow={Pack.Items.Contains("w:arco_mercenario")} (expected True), q_naphtha={Q.Has("q_naphtha")} the great camp on the map={Q.Has("found_pfort")} he asks={Chapter1Things.KleandrosAsks(Q)}: {Chapter1Things.MenuText}");
                    Pick("HOMBRES"); yield return Wait(0.5f);
                    Log($"main: with his men: fort_band={Q.Has("fort_band")} band {F.Band.Count} (expected 4) on the player's side={F.Band.TrueForAll(f => f.TeamId == pl.TeamId)}: {Chapter1Things.MenuText}");
                    Gladiator.UI.ChoiceMenu.Instance?.Close();
                    // they keep with him
                    Vector3 w0 = pl.transform.position + pl.transform.forward * 30f; w0 = OnGround(w0.x, w0.z);
                    for (float t = 0f; t < 9f; t += 0.1f) { Vector3 to = w0 - pl.transform.position; to.y = 0f; if (to.magnitude > 1.5f) { pl.Move(to.normalized); pl.SetFacing(to); } else pl.Move(Vector3.zero); yield return Wait(0.1f); }
                    pl.Move(Vector3.zero); yield return Wait(2f);
                    float far = 0f; foreach (var f in F.Band) if (f != null) far = Mathf.Max(far, Vector3.Distance(f.transform.position, pl.transform.position));
                    Log($"main: the four after a walk of 30 m: the farthest {far:0.0} m from him (expected < 15: walking behind a running man)");
                    yield return Shot("m4e_con_los_mercenarios");
                }
                if (merc != null)
                {
                    // his dagger (the takedowns from behind)
                    Chapter1Loot.Drachmas += 40;
                    yield return TalkTo(merc); Pick("VENDES"); yield return Wait(0.3f);
                    bool offered = Chapter1Things.MenuText.Contains("DAGA");
                    Pick("DAGA"); yield return Wait(0.3f);
                    Log($"main: Kleandros sells a dagger: offered={offered} bought={Takedown.HasDagger(pl)} pack [{string.Join(", ", Pack.Items)}]: {Chapter1Things.MenuText}");
                    Gladiator.UI.ChoiceMenu.Instance?.Close();
                }
            }
            else Log("main: FAIL no skirmish");
            // the naphtha and the river's grate
            {
                // the great camp: from the road down from the watchtower, its gate, its posts, its yard, Arsames
                Vector3 fc = M["pfort"], fg = M["pfort_gate"], outDir = fg - fc; outDir.y = 0f; outDir.Normalize();
                Vector3 far = fg + outDir * 60f; far.y = Chapter1Land.HeightAt(far.x, far.z) + 0.4f;
                Chapter1.Hour = 11f; // by day: the alarm
                Chapter1Director.Put(pl, far);
                yield return Wait(2.5f);
                for (float t = 0f; t < 10f && G("pfort_gate") == null; t += 0.5f) yield return Wait(0.5f);
                { float bf = 0f; foreach (var f in Chapter1Foes.Instance.Band) if (f != null) bf = Mathf.Max(bf, Vector3.Distance(f.transform.position, pl.transform.position)); Log($"fort: the four came with him: {Chapter1Foes.Instance.BandAlive} standing, the farthest {bf:0.0} m (expected < 12)"); }
                var fgate = G("pfort_gate"); var farch = G("pfort_arch"); var fyard = G("pfort_yard"); var fguard = G("pfort_guard");
                var FF = Chapter1Foes.Instance;
                int rooted = 0; if (farch != null) foreach (var f in farch.Foes) { var ai = f.GetComponent<EnemyAI>(); if (ai != null && ai.Rooted && f.CurrentWeapon != null && f.CurrentWeapon.Stats.IsBow) rooted++; }
                Log($"fort: gate {(fgate != null ? fgate.Foes.Count : 0)} (expected 4), archers {(farch != null ? farch.Foes.Count : 0)} with bows and rooted {rooted} (expected 4), yard {(fyard != null ? fyard.Foes.Count : 0)} (expected 10), guard {(fguard != null ? fguard.Foes.Count : 0)} (expected 4: Arsames and 3), lord '{(FF.FortLord != null ? FF.FortLord.DisplayName : "-")}' hp {(FF.FortLord != null ? FF.FortLord.Health.Max : 0):0}");
                yield return View("m5_gran_campamento", fg + outDir * 34f + Vector3.up * 16f + Vector3.Cross(Vector3.up, outDir) * 14f, fc);
                yield return View("m5b_campamento_puerta", fg + outDir * 14f + Vector3.up * 3f, fc + Vector3.up * 3f);
                yield return View("m5c_campamento_arriba", fc + Vector3.up * 55f + outDir * 20f, fc);
                Vector3 door = M["pfort_door"], lord = M["pfort_lord"];
                yield return View("m5d_arsames", lord + (lord - door).normalized * 7f + Vector3.up * 2.2f, door + Vector3.up * 1.4f);
                yield return View("m5e_nafta", M["naphtha"] + new Vector3(0f, 2.5f, 0f) + (fc - M["naphtha"]).normalized * 7f, M["naphtha"] + Vector3.up * 0.6f);
                if (M.TryGetValue("pfort_breach", out var br)) yield return View("m5f_brecha", br + (br - fc).normalized * 9f + Vector3.up * 2.5f, br);
                // the archers up on their posts, and they stay there once awake
                Chapter1Director.Put(pl, OnGround(fg.x, fg.z) + Vector3.up * 0.2f);
                yield return Wait(2.5f);
                float moved = 0f; if (farch != null) foreach (var f in farch.Foes) if (f != null && f.IsAlive) moved = Mathf.Max(moved, (f.transform.position - FF.HomeOf(f)).magnitude);
                { int fighting = 0; foreach (var f in FF.Band) { var ai = f != null ? f.GetComponent<EnemyAI>() : null; if (ai != null && ai.enabled && ai.Target != null) fighting++; } Log($"fort: the four fighting {fighting} (expected > 0)"); }
                Log($"fort: at the gate by day: archers awake={farch?.Awake} yard awake={fyard?.Awake} (expected True: the alarm), the archers moved at most {moved:0.0} m from their posts (expected < 1)");
                yield return Shot("m5g_alarma");
                // Arsames: at half his blood he calls two more Immortals out of his tent
                Down(fgate); Down(farch); Down(fyard);
                foreach (var f in fguard.Foes) if (f != null && f.IsAlive && f != FF.FortLord) f.Health.TakeDamage(f.Health.Current + 10f);
                if (FF.FortLord != null) FF.FortLord.Health.TakeDamage(FF.FortLord.Health.Max * 0.55f);
                yield return Wait(0.8f);
                var more = G("pfort_more");
                Log($"fort: Arsames at {(FF.FortLord != null ? FF.FortLord.Health.Current / FF.FortLord.Health.Max : 0f):0.00} called={FF.FortCalled} (expected True), Immortals out {(more != null ? more.Foes.Count : 0)} (expected 2)");
                Down(more); Down(fguard);
                yield return Wait(1f);
                Log($"fort: Arsames down: fact={Q.Has("fort_lord_down")} (expected True)");
            }
            yield return Wait(1f);
            var naph = Chapter1Places.Things.Find(t => t.Kind == "naphtha");
            T.Use(naph); yield return Wait(0.5f);
            Log($"main: naphtha={Q.Has("naphtha")} quest stage {Q.Stage("naphtha")} (expected 1: to Kleandros)");
            var grate = Chapter1Places.Things.Find(t => t.Kind == "grate");
            Chapter1Director.Put(pl, grate.Pos + Vector3.up * 0.5f); yield return Wait(0.6f);
            Log($"main: at the grate before Kleandros's lesson E says '{T.Near().label ?? "(nothing)"}' (expected nothing)");
            // Kleandros: the plunder for his clothes, and how to use the naphtha
            if (merc != null) { yield return BackTo("mcamp2"); yield return TalkTo(merc); Pick("BOTIN"); yield return Wait(0.3f); Log($"main: Kleandros taught={Q.Has("naphtha_taught")} quest stage {Q.Stage("naphtha")} (expected 2) disguise={Q.Has("disguise")} (expected True) his men back {Chapter1Foes.Instance.BandAlive}, lost {Chapter1Foes.Instance.BandLost}: {Chapter1Things.MenuText}"); Gladiator.UI.ChoiceMenu.Instance?.Close(); }
            // the clothes to Pantites: the ways open only after it
            yield return TalkTo(pan);
            Log($"main: Pantites offers: {Chapter1Things.MenuText}");
            Pick("ROPA"); yield return Wait(0.3f);
            Log($"main: clothes given={Q.Has("clothes_given")} (expected True), the main quest at step {Q.Stage("main")} (expected 3): {Chapter1Things.MenuText}");
            Gladiator.UI.ChoiceMenu.Instance?.Close();
            Chapter1Director.Put(pl, grate.Pos + Vector3.up * 0.5f); yield return Wait(0.6f);
            Log($"main: at the grate E says '{T.Near().label}'");
            T.Use(grate); yield return Wait(1f);
            Log($"main: jars placed={Q.Has("naphtha_placed")} shown {T.JarsCount} (expected 3), stage {Q.Stage("naphtha")} (expected 3); E says now '{T.Near().label ?? "(nothing)"}'");
            yield return View("m6_vasijas_en_la_reja", grate.Pos + new Vector3(4f, 2.5f, 5f), grate.Pos + new Vector3(0f, -0.5f, -3f));
            // a blow with the weapon by them
            { var jar = grate.Pos; var g0 = M["wall_grate0"]; Vector3 jp = Vector3.Lerp(jar, g0, 0.55f); Vector3 stand = jp + (jar - jp).normalized * 1.3f; stand.y = Chapter1Land.HeightAt(stand.x, stand.z) + 0.3f;
              Chapter1Director.Put(pl, stand); yield return Wait(0.5f);
              Vector3 to = jp - pl.transform.position; to.y = 0f; pl.transform.rotation = Quaternion.LookRotation(to); pl.SetSheathed(false); yield return Wait(0.4f);
              pl.transform.rotation = Quaternion.LookRotation(to); pl.TryAttack(AttackType.Light); }
            for (float t = 0f; t < 2f && T.JarsCount > 0; t += 0.1f) yield return Wait(0.1f);
            yield return Wait(1.5f);
            yield return View("m7_reja_ardiendo", grate.Pos + new Vector3(6f, 3f, 8f), grate.Pos + Vector3.down * 1f);
            for (float t = 0f; t < 15f && !Q.Has("way_grate"); t += 0.5f) yield return Wait(0.5f);
            Log($"main: struck: the grate burnt way_grate={Q.Has("way_grate")} its bars shown={(Chapter1Places.Grate != null && Chapter1Places.Grate.activeSelf)} (expected False); main step {Q.Stage("main")} (expected 4)");
            yield return Wait(6f);
            Chapter1Director.Put(pl, grate.Pos + Vector3.up * 0.5f); yield return Wait(0.6f);
            Log($"main: at the burnt grate E says '{T.Near().label}'");
            T.Use(grate); yield return Wait(0.5f);
            Log($"main: the warning: {Chapter1Things.MenuText}");
            yield return Shot("m8_aviso_cruzar");
            Pick("TODAVIA"); yield return Wait(1f);
            Log($"main: not yet: crossed={Q.Has("wall_crossed")} (expected False), menu open={(Gladiator.UI.ChoiceMenu.Instance != null && Gladiator.UI.ChoiceMenu.Instance.IsOpen)}");
            // and over: the end of chapter I, then chapter II from the far side
            T.Use(grate); yield return Wait(0.5f);
            Pick("CRUZAR"); yield return Wait(1f);
            for (float t = 0f; t < 20f && !Q.Has("wall_crossed"); t += 0.5f) yield return Wait(0.5f);
            Log($"main: crossed={Q.Has("wall_crossed")} by {Thebes.Way}; the main quest done={Q.Done("main")}");
            yield return Wait(2f);
            yield return Shot("m9_fin_capitulo_1");
            yield return OverTheWall("main");
        }

        /// <summary>"-ch1allies": the three camps of the Greek allies (pictures), each captain's two jobs taken, done and paid
        /// (the band finished, the stolen goods brought back), the four strong men beaten at arm-wrestling (once a day), a
        /// weak arm beaten by Bulis, and the new prices.</summary>
        IEnumerator AlliesRun()
        {
            var A = Chapter1Allies.Instance; var T = Chapter1Things.Instance; var Q = Chapter1Quests.Instance;
            if (A == null || T == null || Q == null) { Log("allies: FAIL nothing to test"); yield break; }
            Chapter1.Hour = 11f;
            Chapter1Loot.Drachmas = 100;
            Log($"allies: {Chapter1Quests.All.Length} quests in all, {Chapter1Allies.Jobs.Length} jobs");
            Fighter FolkNamed(string n) { foreach (var f in T.Folk) if (f != null && f.DisplayName.StartsWith(n)) return f; return null; }
            IEnumerator Before(Fighter man)
            {
                Chapter1Director.Put(pl, man.transform.position + man.transform.forward * 1.8f + Vector3.up * 0.3f);
                yield return Wait(0.8f);
                T.OpenTalk(man); yield return Wait(0.3f);
            }
            foreach (var camp in Chapter1Allies.Camps)
            {
                Vector3 c = Chapter1Places.Marks[camp.Id];
                Chapter1Director.Put(pl, c + new Vector3(0f, 0.4f, -14f));
                yield return Wait(2.5f);
                yield return View("ally_" + camp.Id + "_1", c + new Vector3(16f, 8f, -15f), c + Vector3.up * 1.2f);
                var cap = FolkNamed(camp.Captain); var wr = FolkNamed(camp.Wrestler);
                int men = 0; foreach (var f in T.Folk) if (f != null && Vector3.Distance(f.transform.position, c) < 25f) men++;
                Log($"allies {camp.Id}: captain={cap != null} wrestler={wr != null} people in the camp {men} (expected 5)");
                if (cap == null) continue;
                yield return View("ally_" + camp.Id + "_2", cap.transform.position + cap.transform.forward * 3.5f + Vector3.up * 1.7f, cap.transform.position + Vector3.up * 1.3f);
                foreach (var j in Chapter1Allies.Jobs)
                {
                    if (j.Camp != camp.Id) continue;
                    yield return Before(cap);
                    Log($"allies {j.Id}: {Chapter1Things.MenuText}");
                    ChoiceMenu.Instance?.ChooseLabel("¿NECESITAN AYUDA"); yield return Wait(0.3f);
                    Log($"allies {j.Id} offer: {Chapter1Things.MenuText}");
                    if (j.Kill) yield return Shot("ally_" + camp.Id + "_offer");
                    ChoiceMenu.Instance?.ChooseLabel("CUENTA CONMIGO"); yield return Wait(0.3f);
                    ChoiceMenu.Instance?.Close();
                    var obj = Q.Objective();
                    Vector3 s = Chapter1Places.Marks[j.Id + "_spot"];
                    Log($"allies {j.Id}: taken={Q.Has("q_" + j.Id)} followed={Q.Tracked} compass to the spot={(obj.HasValue && Vector3.Distance(obj.Value, s) < 1f)}");
                    Chapter1Director.Put(pl, s + new Vector3(14f, 0.6f, 14f));
                    yield return Wait(3f);
                    var foes = A.FoesOf(j.Id);
                    int alive = 0; if (foes != null) foreach (var f in foes) if (f != null && f.IsAlive) alive++;
                    Log($"allies {j.Id}: the band made: {alive} {j.Foe}s alive (expected {j.N}) at px ({Chapter1Gen.PixelX(s.x):0},{Chapter1Gen.PixelY(s.z):0})");
                    yield return View("ally_" + j.Id, s + new Vector3(12f, 6f, 12f), s + Vector3.up);
                    if (foes != null) foreach (var f in foes) if (f != null && f.IsAlive) f.Health.TakeDamage(99999f);
                    yield return Wait(1.5f);
                    if (!j.Kill)
                    {
                        Ch1Thing loot = null; foreach (var t in Chapter1Places.Things) if (t.Kind == "allyloot" && t.Key == j.Id) loot = t;
                        Chapter1Director.Put(pl, loot.Pos + new Vector3(1.2f, 0.4f, 0f));
                        yield return Wait(0.6f);
                        var near = T.Near();
                        Log($"allies {j.Id}: by the goods: E would '{near.label}' takeable={A.Takeable(loot)}");
                        A.Take(loot); yield return Wait(0.3f);
                        bool listed = false; foreach (var kv in Pack.QuestSource()) if (kv.Key == j.Item) listed = true;
                        Log($"allies {j.Id}: taken={Q.Has(j.Id + "_got")} in the MISION list={listed}");
                    }
                    else Log($"allies {j.Id}: the band down: done={Q.Has(j.Id + "_done")}");
                    int d0 = Chapter1Loot.Drachmas;
                    yield return Before(cap);
                    Log($"allies {j.Id} back: {Chapter1Things.MenuText}");
                    ChoiceMenu.Instance?.ChooseLabel(j.Kill ? "YA ESTA" : "AQUI TIENES"); yield return Wait(0.3f);
                    Log($"allies {j.Id}: paid={Q.Has(j.Id + "_paid")} drachmas {d0} -> {Chapter1Loot.Drachmas} (expected +{j.Reward}) quest done={Q.Done(j.Id)}; {ChoiceMenu.Instance?.Said}");
                    ChoiceMenu.Instance?.Close();
                }
                yield return Before(cap);
                Log($"allies {camp.Id} after both: {Chapter1Things.MenuText}");
                ChoiceMenu.Instance?.Close();
            }
            // the strong men
            foreach (var w in Chapter1Allies.Wrestlers)
            {
                var man = FolkNamed(w.Name);
                if (man == null) { Log($"wrestle {w.Name}: FAIL not found"); continue; }
                Chapter1Director.Put(pl, man.transform.position + Vector3.forward * 6f + Vector3.up * 0.4f);
                yield return Wait(2.5f);
                yield return Before(man);
                Log($"wrestle {w.Name}: {Chapter1Things.MenuText}");
                int d0 = Chapter1Loot.Drachmas;
                A.BotRate = 9f;
                ChoiceMenu.Instance?.ChooseLabel("¿UNA PULSEADA"); yield return Wait(2.6f);
                yield return Shot("ally_wrestle_" + w.Name + "_a");
                float b0 = A.Bar; yield return Wait(1.2f);
                yield return Shot("ally_wrestle_" + w.Name + "_b");
                Log($"wrestle {w.Name}: the bar {b0:0.00} -> {A.Bar:0.00} under way");
                for (float t = 0f; t < 35f && A.Wrestling; t += 0.25f) yield return Wait(0.25f);
                Log($"wrestle {w.Name}: won={A.LastWon} (expected True) in {A.LastSeconds:0.0} s, drachmas {d0} -> {Chapter1Loot.Drachmas} (expected +{w.Prize}); {ChoiceMenu.Instance?.Said}");
                Log($"wrestle {w.Name}: hands {A.LastHands:0.00} m apart {(A.LastHands < 0.15f ? "ok" : "FAIL")}");
                yield return Shot("ally_wrestle_" + w.Name + "_c");
                ChoiceMenu.Instance?.ChooseLabel("¿UNA PULSEADA"); yield return Wait(0.3f);
                Log($"wrestle {w.Name}: again the same day: wrestling={A.Wrestling} (expected False); {ChoiceMenu.Instance?.Said}");
                ChoiceMenu.Instance?.Close();
            }
            // a weak arm against Bulis, the next day
            {
                Chapter1.Day++;
                var man = FolkNamed("Bulis");
                if (man != null)
                {
                    yield return Before(man);
                    int d0 = Chapter1Loot.Drachmas;
                    A.BotRate = 3.5f;
                    ChoiceMenu.Instance?.ChooseLabel("¿UNA PULSEADA");
                    for (float t = 0f; t < 35f && (A.Wrestling || t < 1f); t += 0.25f) yield return Wait(0.25f);
                    Log($"wrestle Bulis, a weak arm: won={A.LastWon} (expected False) in {A.LastSeconds:0.0} s, drachmas {d0} -> {Chapter1Loot.Drachmas} (expected the same)");
                    ChoiceMenu.Instance?.Close();
                }
                A.BotRate = 0f;
            }
            // the prices now
            var keys = new[] { "w:gladius", "w:kopis", "w:spatha", "w:lanza", "s:parma", "s:clipeus", "a:pectoral_cuero", "a:galea_cuero", "potion", "bandage", "whetstone" };
            var sb = new System.Text.StringBuilder();
            foreach (var k in keys) sb.Append(k).Append(' ').Append(Chapter1Things.WarePrice(k)).Append(" (sells ").Append(Chapter1Things.SellPrice(k)).Append(")  ");
            Log("prices: " + sb);
        }

        /// <summary>"-ch1arms": the campaign's own arsenal laid out on the ground by family (pictures), the Spartan with several
        /// of them in hand and each new shield on his arm, and the smith's lists.</summary>
        IEnumerator ArmsRun()
        {
            var T = Chapter1Things.Instance;
            Chapter1.Hour = 11f;
            Vector3 c = Chapter1Places.Marks.TryGetValue("forge", out var fm) ? fm + new Vector3(0f, 0f, 22f) : pl.transform.position;
            c.y = Chapter1Land.HeightAt(c.x, c.z);
            Chapter1Director.Put(pl, c + new Vector3(0f, 0.4f, -6f));
            yield return Wait(2f);
            var made = new List<GameObject>();
            var fams = new[] { WeaponShape.Sword, WeaponShape.Spear, WeaponShape.Mace, WeaponShape.Axe, WeaponShape.Bow, WeaponShape.Dagger };
            int row = 0; var rowLen = new List<int>();
            foreach (var fam in fams)
            {
                int col = 0;
                foreach (var ws in WeaponLibrary.Greek)
                {
                    bool mine = fam == WeaponShape.Sword ? (ws.Shape == WeaponShape.Sword || ws.Shape == WeaponShape.Greatsword)
                              : fam == WeaponShape.Spear ? (ws.Shape == WeaponShape.Spear || ws.Shape == WeaponShape.Trident)
                              : fam == WeaponShape.Mace ? (ws.Shape == WeaponShape.Mace || ws.Shape == WeaponShape.Maul)
                              : fam == WeaponShape.Axe ? (ws.Shape == WeaponShape.Axe || ws.Shape == WeaponShape.GreatAxe)
                              : ws.Shape == fam;
                    if (!mine) continue;
                    var w = WeaponFactory.Create(ws);
                    Vector3 p = c + new Vector3(col * 0.62f, 0f, row * 6f);
                    p.y = Chapter1Land.HeightAt(p.x, p.z) + 0.6f;
                    w.transform.position = p;
                    w.transform.rotation = ws.IsBow ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.Euler(-90f, 0f, 0f); // (standing, point up)
                    foreach (var rb in w.GetComponentsInChildren<Rigidbody>()) rb.isKinematic = true;
                    w.gameObject.SetActive(true);
                    made.Add(w.gameObject);
                    col++;
                }
                Log($"arms {fam}: {col} laid out");
                rowLen.Add(col);
                row++;
            }
            yield return Wait(0.5f);
            string[] shots = { "arms_swords", "arms_spears", "arms_maces", "arms_axes", "arms_bows", "arms_daggers" };
            for (int r = 0; r < shots.Length; r++)
            {
                float mid = (rowLen[r] - 1) * 0.31f, far = Mathf.Max(2.2f, rowLen[r] * 0.5f), up = r == 1 ? 1.2f : r == 5 ? 0.6f : 0.85f;
                Vector3 m = c + new Vector3(mid, 0f, r * 6f); m.y = Chapter1Land.HeightAt(m.x, m.z) + up;
                yield return View(shots[r], m + new Vector3(0f, 0.25f, -far), m);
            }
            foreach (var g in made) Destroy(g);
            // the blades up close, lying flat
            {
                var flat = new List<GameObject>();
                var close = new[] { WeaponLibrary.BanditHatchet, WeaponLibrary.BanditAxe, WeaponLibrary.WarAxe, WeaponLibrary.Sagaris, WeaponLibrary.GreatWarAxe, WeaponLibrary.LykosAxe, WeaponLibrary.Labrys, WeaponLibrary.KnossosLabrys };
                Vector3 f0 = c + new Vector3(-12f, 0f, 0f);
                for (int i = 0; i < close.Length; i++)
                {
                    var w = WeaponFactory.Create(close[i]);
                    Vector3 p = f0 + new Vector3(i * 0.62f, 0f, 0f); p.y = Chapter1Land.HeightAt(p.x, p.z) + 0.05f;
                    bool axe = close[i].Shape == WeaponShape.Axe || close[i].Shape == WeaponShape.GreatAxe;
                    w.transform.position = p + Vector3.up * 0.04f; w.transform.rotation = axe ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.identity; // (the flat of the blade up, the point north; the axes on their side)
                    foreach (var rb in w.GetComponentsInChildren<Rigidbody>()) rb.isKinematic = true;
                    w.gameObject.SetActive(true); flat.Add(w.gameObject);
                }
                Vector3 fm2 = f0 + new Vector3(2.2f, 0f, 0.7f); fm2.y = Chapter1Land.HeightAt(fm2.x, fm2.z);
                yield return View("arms_close", fm2 + new Vector3(0f, 2.6f, -0.9f), fm2);
                yield return View("arms_close_heads", fm2 + new Vector3(0f, 1.5f, 0.2f), fm2 + new Vector3(0f, 0f, 0.55f));
                foreach (var g in flat) Destroy(g);
            }
            // in his hand, and each shield on his arm
            Vector3 at = c + new Vector3(8f, 0.4f, 0f);
            Chapter1Director.Put(pl, at); pl.SetFacing(Vector3.back);
            yield return Wait(1f);
            var keep = pl.EquippedShield != null ? pl.EquippedShield.Stats : null;
            foreach (var ws in new[] { WeaponLibrary.Dory, WeaponLibrary.XiphosSparta, WeaponLibrary.Kopis, WeaponLibrary.Machaira, WeaponLibrary.Sagaris, WeaponLibrary.Labrys, WeaponLibrary.WarHammer, WeaponLibrary.ScythianBow, WeaponLibrary.PersianMace, WeaponLibrary.Rhomphaia })
            {
                pl.UnequipAll();
                pl.Equip(WeaponFactory.Create(ws));
                yield return Wait(0.6f);
                Vector3 me = pl.transform.position;
                yield return View("arms_hand_" + ws.Id, me + new Vector3(1.6f, 1.5f, -2.6f), me + Vector3.up * 1.1f);
                Log($"arms in hand: {pl.CurrentWeapon?.Stats.Name} ({ws.Grip}, {ws.Style})");
            }
            // the javelin: thrown into the open (it flies point first and sticks), then at a bandit standing still
            {
                var jb = FindAnyObjectByType<ArenaBootstrap>();
                pl.UnequipAll();
                if (pl.EquippedShield != null) pl.EquippedShield.Remove();
                pl.Equip(WeaponFactory.Create(WeaponLibrary.Javelin));
                Shield.Attach(pl, ShieldLibrary.AspisSparta, ShieldLibrary.AspisSparta.Face, ShieldLibrary.AspisSparta.Size);
                pl.SetFacing(Vector3.forward); pl.transform.rotation = Quaternion.LookRotation(Vector3.forward);
                yield return Wait(0.8f);
                Vector3 me = pl.transform.position;
                cam.enabled = false;
                cam.transform.position = me + new Vector3(3.6f, 1.7f, 0.8f);
                cam.transform.rotation = Quaternion.LookRotation(me + new Vector3(0f, 1.4f, 1.2f) - cam.transform.position);
                var jw = pl.CurrentWeapon;
                Time.timeScale = 0.3f;
                bool thrown = pl.TryThrow();
                bool sA = false;
                float maxTilt = 0f;
                for (float t = 0f; t < 6f; t += Time.unscaledDeltaTime)
                {
                    if (!sA && pl.State == FighterState.Windup && pl.StatePhase > 0.8f) { sA = true; yield return Shot("javelin_a"); continue; }
                    if (jw != null && jw.OnGround && t > 0.4f && t < 2.5f)
                    {
                        var rb = jw.GetComponent<Rigidbody>();
                        if (rb != null && !rb.isKinematic && rb.linearVelocity.sqrMagnitude > 4f) maxTilt = Mathf.Max(maxTilt, Vector3.Angle(jw.transform.forward, rb.linearVelocity));
                        if (Mathf.Abs(t - 1.0f) < Time.unscaledDeltaTime) { cam.transform.position = jw.transform.position + new Vector3(4f, 0.6f, -1.5f); cam.transform.rotation = Quaternion.LookRotation(jw.transform.position - cam.transform.position); yield return Shot("javelin_b"); }
                    }
                    yield return null;
                }
                Time.timeScale = 1f;
                yield return Wait(1f);
                if (jw != null)
                {
                    var rb = jw.GetComponent<Rigidbody>();
                    Vector3 lay = jw.transform.position;
                    Log($"javelin: thrown {thrown}, flew {Vector3.Distance(new Vector3(me.x, 0, me.z), new Vector3(lay.x, 0, lay.z)):0.0} m, off its flight at most {maxTilt:0} deg, stuck {(rb != null && rb.isKinematic)}, point down {Vector3.Angle(jw.transform.forward, Vector3.down):0} deg from straight down");
                    cam.transform.position = lay + new Vector3(2.2f, 1.2f, -1.6f);
                    cam.transform.rotation = Quaternion.LookRotation(lay + Vector3.up * 0.3f - cam.transform.position);
                    yield return Wait(0.4f);
                    yield return Shot("javelin_c");
                    // pulled out again
                    Chapter1Director.Put(pl, lay + Vector3.back * 0.6f + Vector3.up * 0.4f);
                    yield return Wait(0.6f);
                    pl.Equip(jw);
                    yield return Wait(0.3f);
                    Log($"javelin: picked up again: {pl.CurrentWeapon == jw}");
                }
                cam.enabled = true;
                // at a bandit
                if (jb != null && pl.CurrentWeapon != null)
                {
                    Vector3 fw = Vector3.forward;
                    Vector3 jat = pl.transform.position + fw * 14f;
                    var dummy = jb.SpawnBandit(jat, 96, 1);
                    Chapter1Director.Put(dummy, jat + Vector3.up * 0.2f);
                    var dai = dummy.GetComponent<EnemyAI>(); if (dai != null) dai.enabled = false;
                    dummy.Health.Unkillable = true;
                    yield return Wait(0.5f);
                    dummy.Health.SetMax(400f); float hp0 = dummy.Health.Current;
                    pl.SetFacing(dummy.transform.position - pl.transform.position);
                    pl.TryThrow();
                    yield return Wait(2.5f);
                    Log($"javelin: at a bandit 14 m off: he lost {hp0 - dummy.Health.Current:0.0} health (a light blow does {WeaponLibrary.Javelin.LightDamage:0})");
                    // the other spears fly the same way; the trident still spins
                    foreach (var sp in new[] { WeaponLibrary.Dory, WeaponLibrary.Xyston, WeaponLibrary.FisherTrident })
                    {
                        pl.UnequipAll();
                        pl.Equip(WeaponFactory.Create(sp));
                        var sw = pl.CurrentWeapon;
                        yield return Wait(1.2f);
                        dummy.Health.SetMax(400f); float h1 = dummy.Health.Current;
                        pl.SetFacing(dummy.transform.position - pl.transform.position);
                        Vector3 st = pl.transform.position;
                        bool tw = pl.TryThrow();
                        float tilt = 0f;
                        for (float t = 0f; t < 2.5f; t += Time.deltaTime)
                        {
                            var rb = sw != null ? sw.GetComponent<Rigidbody>() : null;
                            if (sw != null && sw.OnGround && rb != null && !rb.isKinematic && rb.linearVelocity.sqrMagnitude > 4f && t < 0.6f) tilt = Mathf.Max(tilt, Vector3.Angle(sw.transform.forward, rb.linearVelocity));
                            yield return null;
                        }
                        Log($"javelin: {sp.Name} thrown {tw} from {Vector3.Distance(st, dummy.transform.position):0.0} m, landed {(sw != null ? Vector3.Distance(sw.transform.position, dummy.transform.position) : -1f):0.0} m from him: he lost {h1 - dummy.Health.Current:0.0}, off its flight at most {tilt:0} deg, point first {sp.Javelin}");
                        if (sw != null) Destroy(sw.gameObject);
                    }
                    jb.Enemies.Remove(dummy); Destroy(dummy.gameObject);
                }
                pl.UnequipAll();
                if (pl.EquippedShield != null) pl.EquippedShield.Remove();
            }
            // the styles: each family's light and heavy blow, caught as it lands (slowed down), from the side
            {
                var kits = new (WeaponStats w, ShieldStats s, string tag)[]
                {
                    (WeaponLibrary.XiphosSparta, ShieldLibrary.AspisSparta, "espada"),
                    (WeaponLibrary.WarAxe, ShieldLibrary.AspisSparta, "hacha"),
                    (WeaponLibrary.BronzeMace, ShieldLibrary.Pelta, "maza"),
                    (WeaponLibrary.Encheiridion, null, "daga"),
                    (WeaponLibrary.Dory, ShieldLibrary.AspisSparta, "lanza1"),
                    (WeaponLibrary.Dory, null, "lanza2"),
                    (WeaponLibrary.GreatWarAxe, null, "pesada2"),
                };
                foreach (var kit in kits)
                {
                    pl.UnequipAll();
                    if (pl.EquippedShield != null) pl.EquippedShield.Remove();
                    pl.Equip(WeaponFactory.Create(kit.w));
                    if (kit.s != null) Shield.Attach(pl, kit.s, kit.s.Face, kit.s.Size);
                    pl.SetFacing(Vector3.forward); pl.transform.rotation = Quaternion.LookRotation(Vector3.forward);
                    yield return Wait(0.8f);
                    foreach (var type in new[] { AttackType.Light, AttackType.Heavy })
                    {
                        Vector3 me = pl.transform.position;
                        cam.enabled = false;
                        cam.transform.position = me + new Vector3(2.6f, 1.5f, 1.2f);
                        cam.transform.rotation = Quaternion.LookRotation(me + Vector3.up * 1.1f + Vector3.forward * 0.5f - cam.transform.position);
                        Time.timeScale = 0.25f;
                        bool ok = pl.TryAttack(type);
                        string tag = kit.tag + (type == AttackType.Light ? "_ligero" : "_fuerte");
                        bool shotA = false, shotB = false;
                        for (float t = 0f; t < 8f && (pl.IsAttacking || t < 0.05f); t += Time.unscaledDeltaTime)
                        {
                            if (!shotA && pl.State == FighterState.Windup && pl.StatePhase > 0.85f) { shotA = true; yield return Shot("style_" + tag + "_a"); }
                            else if (!shotB && pl.State == FighterState.Active && pl.StatePhase > 0.5f) { shotB = true; yield return Shot("style_" + tag + "_b"); }
                            else yield return null;
                        }
                        Time.timeScale = 1f;
                        Log($"style {tag}: {kit.w.Name} style {kit.w.Style} two hands {pl.TwoHanded} attacked={ok} shots {shotA}/{shotB}");
                        cam.enabled = true;
                        yield return Wait(0.6f);
                    }
                }
                pl.UnequipAll();
                if (pl.EquippedShield != null) pl.EquippedShield.Remove();
            }
            pl.UnequipAll();
            pl.Equip(WeaponFactory.Create(WeaponLibrary.Dory));
            foreach (var ss in ShieldLibrary.Greek)
            {
                Pack.Items.Clear(); Pack.Items.Add("s:" + ss.Id);
                string why = Pack.Equip(pl, "s:" + ss.Id);
                yield return Wait(0.5f);
                Vector3 me = pl.transform.position;
                yield return View("arms_shield_" + ss.Id, me + new Vector3(2.2f, 1.5f, -1.4f), me + Vector3.up * 1.1f);
                Log($"arms shield: {ss.Id} -> on his arm {pl.EquippedShield?.Stats.Name} (block {ss.BlockLight:0.00}/{ss.BlockHeavy:0.00}, move x{ss.MoveMul:0.00}) {why}");
            }
            // old saves: their Roman arms come back Greek
            Pack.Restore(new List<string> { "w:lanza", "s:clipeus", "w:gladius", "edge:w:gladius=0.500", "w:kopis" });
            Log($"arms old save: {string.Join(",", Pack.Items)} edge kept on xiphos_esparta {Pack.TakeEdge("w:xiphos_esparta"):0.00}");
            // the smith's lists
            var keys = new List<string>(); keys.AddRange(Chapter1Things.SmithSwords); keys.AddRange(Chapter1Things.SmithSpears); keys.AddRange(Chapter1Things.SmithAxes); keys.AddRange(Chapter1Things.SmithDaggers); keys.AddRange(Chapter1Things.SmithShields);
            keys.AddRange(Chapter1Things.SmithMaces); keys.AddRange(Chapter1Things.SmithBows);
            var sb = new System.Text.StringBuilder();
            int missing = 0;
            foreach (var k in keys) { int pr = Chapter1Things.WarePrice(k); if (pr <= 0 || (k.StartsWith("w:") && Pack.WeaponOf(k) == null)) { missing++; sb.Append("MISSING "); } sb.Append(Pack.NameOf(k)).Append(' ').Append(pr).Append(", "); }
            Log($"arms smith ({keys.Count} wares, {missing} missing): " + sb);
            sb.Clear(); missing = 0;
            foreach (var k in Chapter1Encounters.PedlarPersian) { int pr = Chapter1Things.WarePrice(k, 1.15f); if (pr <= 0 || (k.StartsWith("w:") && Pack.WeaponOf(k) == null)) { missing++; sb.Append("MISSING "); } sb.Append(Pack.NameOf(k)).Append(' ').Append(pr).Append(", "); }
            foreach (var k in Chapter1Encounters.PedlarWares) { int pr = Chapter1Things.WarePrice(k, -1f); if (pr <= 0) { missing++; sb.Append("MISSING "); } sb.Append(k).Append(' ').Append(pr).Append(", "); }
            Log($"arms pedlar ({missing} missing): " + sb);
            // the chests: the window, one thing taken, all taken, what is left kept in the save; the unique arms
            {
                Ch1Thing Chest(string where) { foreach (var t in Chapter1Places.Things) if (t.Kind == "chest" && t.Where == where) return t; return null; }
                pl.UnequipAll(); Pack.Items.Clear(); Chapter1Loot.Clear();
                pl.Equip(WeaponFactory.Create(WeaponLibrary.Dory));
                var ch = Chest("falls_cave");
                if (ch != null && T != null)
                {
                    Chapter1Director.Put(pl, ch.Pos + ch.Front * 1.6f + Vector3.up * 0.4f);
                    pl.SetFacing(-ch.Front);
                    yield return Wait(1f);
                    cam.enabled = false;
                    cam.transform.position = ch.Pos + ch.Front * 3.2f + Vector3.up * 2f + Vector3.Cross(Vector3.up, ch.Front) * 1.2f;
                    cam.transform.rotation = Quaternion.LookRotation(ch.Pos + Vector3.up * 0.5f - cam.transform.position);
                    T.ChestWindow(ch, null);
                    yield return Wait(0.4f);
                    Log($"chest: {Chapter1Things.MenuText}");
                    ChoiceMenu.Instance?.Select(2);
                    yield return Wait(0.2f);
                    yield return Shot("chest_window");
                    int d0 = Chapter1Loot.Drachmas;
                    ChoiceMenu.Instance?.ChooseLabel("MONEDAS ANTIGUAS"); yield return Wait(0.3f);
                    Log($"chest: took the coins: drachmas {d0} -> {Chapter1Loot.Drachmas}; now {Chapter1Things.MenuText}");
                    var saved = Chapter1Loot.Saved();
                    Log($"chest: saved [{string.Join(", ", saved)}]");
                    ChoiceMenu.Instance?.Close();
                    Chapter1Loot.Restore(saved, Chapter1Loot.Drachmas);
                    T.ChestWindow(ch, null); yield return Wait(0.3f);
                    Log($"chest: opened again after a reload: {Chapter1Things.MenuText}");
                    ChoiceMenu.Instance?.ChooseLabel("TOMAR TODO"); yield return Wait(0.3f);
                    Log($"chest: all taken: pack [{string.Join(", ", Pack.Items)}] drachmas {Chapter1Loot.Drachmas}; open {(ChoiceMenu.Instance != null && ChoiceMenu.Instance.IsOpen)}");
                    T.ChestWindow(ch, null); yield return Wait(0.3f);
                    Log($"chest: once more: {Chapter1Things.MenuText}");
                    yield return Shot("chest_empty");
                    ChoiceMenu.Instance?.Close();
                    cam.enabled = true;
                    // the unique arms: never sold, never sink, marked in the inventory
                    var sm = default(Fighter); foreach (var f in FindObjectsByType<Fighter>(FindObjectsSortMode.None)) if (f.DisplayName != null && f.DisplayName.Contains("Brontes")) sm = f;
                    if (sm != null) { T.Selling(sm, "A VER", () => { }); yield return Wait(0.3f); Log($"chest: the smith would buy: {Chapter1Things.MenuText}"); ChoiceMenu.Instance?.Close(); }
                    var lw = WeaponFactory.Create(WeaponLibrary.KnossosLabrys);
                    Log($"unique: {string.Join(", ", System.Array.ConvertAll(WeaponLibrary.UniqueIds, id => id + "=" + (WeaponLibrary.ByName(id) != null)))}; the labrys a relic {lw.Relic}; sell price {Chapter1Things.WarePrice("w:labrys_cnosos")}");
                    Destroy(lw.gameObject);
                    var hud = FindAnyObjectByType<GameHUD>();
                    if (hud != null && hud.Inventory != null)
                    {
                        hud.InfoOpen = true; yield return Wait(0.4f);
                        hud.Inventory.SetCat(InventoryView.CatPack); hud.Inventory.Pick("w:labrys_cnosos"); yield return Wait(0.3f);
                        Log("unique card: " + hud.Inventory.CardText.Replace("\n", " | "));
                        yield return Shot("chest_unique_card");
                        hud.InfoOpen = false; yield return Wait(0.3f);
                    }
                }
                else Log("chest: FAIL no falls_cave chest");
            }
        }

        /// <summary>"-ch1enc": the roadside encounters (each of the five, seen through), Filon the pedlar, the smithy (buying
        /// and selling), the philosopher's house, the signposts off the roads, a boss's stomp against a rider, a weapon
        /// picked up going to the second place (never two in the hands), the Thebans' blue cloak.</summary>
        /// <summary>"-ch1cross": the four ways over the wall seen, a picture of every shot.</summary>
        IEnumerator CrossRun()
        {
            var C = Chapter1Crossings.Instance; var Q = Chapter1Quests.Instance;
            if (C == null || Q == null) { Log("cross: FAIL nothing to test"); yield break; }
            foreach (var f in new[] { "way_boat", "way_cart", "way_grate", "way_mine", "clothes_given", "q_main", "main_met", "wall_crossed", "port_free", "village_rebuilt" }) Q.Set(f, false);
            pl.Health.Unkillable = true;
            {
                var byKind = new Dictionary<string, int>(); var own = new List<string>(); int faces = 0, n = 0;
                var people = new List<Fighter>(Fighter.All);
                if (Chapter1Things.Instance != null) foreach (var f in Chapter1Things.Instance.Folk) if (f != null && !people.Contains(f)) people.Add(f);
                foreach (var f in people)
                {
                    if (f == null || f == pl || string.IsNullOrEmpty(f.DisplayName)) continue;
                    n++;
                    string src = Gladiator.UI.Portraits.SourceOf(f), role = Gladiator.UI.Portraits.KindOf(f);
                    if (src != null && (role == null || !string.Equals(src, role, System.StringComparison.OrdinalIgnoreCase))) own.Add(f.DisplayName);
                    else if (src == null) { faces++; string k = role ?? "(sin tipo) " + f.DisplayName; byKind[k] = (byKind.TryGetValue(k, out int c) ? c : 0) + 1; }
                }
                Log($"portraits: {n} people; their own picture: {own.Count} [{string.Join(", ", own)}]; a 3D face: {faces}");
                foreach (var kv in byKind) Log($"portraits: missing {kv.Key}.png for {kv.Value}");
            }
            foreach (var way in new[] { "boat", "cart", "grate", "mine" })
            {
                Chapter1.Hour = 21.5f;
                Chapter1Director.Put(pl, Chapter1Places.Spot("gates") + Vector3.up * 0.4f);
                yield return Wait(1f);
                float t0 = Time.time; string last = null; int shots = 0;
                StartCoroutine(C.Play(way));
                yield return null;
                while (C.Playing && Time.time - t0 < 90f)
                {
                    if (C.Stage != null && C.Stage != last) { last = C.Stage; yield return Wait(1.3f); yield return Shot("cross_" + last); shots++; Log($"cross: {way}: {last} at {Time.time - t0:0.0} s; player at {pl.transform.position:F0}"); }
                    yield return null;
                }
                Log($"cross: {way}: done in {Time.time - t0:0.0} s, {shots} shots; playing {C.Playing}; player parent {(pl.transform.parent != null ? pl.transform.parent.name : "none")}, controller {pl.Controller.enabled}");
            }
            // skipped with E halfway
            {
                float t0 = Time.time;
                StartCoroutine(C.Play("boat"));
                yield return Wait(3f);
                C.Skip();
                while (C.Playing && Time.time - t0 < 30f) yield return null;
                Log($"cross: boat skipped: over in {Time.time - t0:0.0} s");
            }
        }

        bool lastKeep;
        IEnumerator KeepUp() { while (lastKeep) { if (pl != null) pl.Health.Heal(pl.Health.Max); yield return new WaitForSeconds(0.25f); } }

        /// <summary>"-ch1last": the last night before the gates: alone, with every ally, and beaten once.</summary>
        IEnumerator LastRun()
        {
            var L = Chapter1LastNight.Instance; var Q = Chapter1Quests.Instance;
            if (L == null || Q == null) { Log("last: FAIL nothing to test"); yield break; }
            L.NoCross = true;
            Q.Set("clothes_given", false);
            int Fighting() { int n = 0; foreach (var f in Chapter1Main.Escort()) { var ai = f != null ? f.GetComponent<EnemyAI>() : null; if (ai != null && ai.enabled && !f.Harmless) n++; } return n; }
            int Alive() { int n = 0; foreach (var f in L.Foes) if (f != null && f.IsAlive) n++; return n; }
            IEnumerator KillAll() { foreach (var f in new List<Fighter>(L.Foes)) if (f != null && f.IsAlive) f.Health.TakeDamage(99999f); yield return Wait(0.5f); }
            IEnumerator Views(string tag)
            {
                Vector3 me = pl.transform.position, fw = pl.transform.forward, rt = pl.transform.right;
                yield return View(tag + "_wide", me - fw * 7f + rt * 6f + Vector3.up * 8f, me + fw * 8f);
                yield return View(tag + "_close", me - fw * 3f + rt * 2.2f + Vector3.up * 2.2f, me + fw * 4f + Vector3.up * 1f);
            }
            // 1. nobody comes: the Spartan and Pantites' four (kept on his feet while the shots are taken)
            pl.Health.Unkillable = true;
            lastKeep = true; StartCoroutine(KeepUp());
            Log($"last: due={L.Due} helpers [{string.Join(", ", Chapter1LastNight.Helpers())}] hour {Chapter1.Hour:0.0}");
            L.Begin("cart");
            yield return Wait(13f);
            Log($"last: 1 alone: running={L.Running} hour {Chapter1.Hour:0.0} foes {L.Foes.Count} alive {Alive()} captain '{L.Captain?.DisplayName}' hp {L.Captain?.Health.Max:0}; escort fighting {Fighting()}/4");
            yield return Shot("last_1_start");
            yield return Wait(6f);
            yield return Views("last_1");
            Log($"last: 1 after 6 s: alive {Alive()}, on him {L.OnHim} (cap {Chapter1LastNight.OnPlayer} + the captain)");
            int dr = Chapter1Loot.Drachmas;
            yield return KillAll();
            for (float t = 0f; t < 30f && L.Running; t += 0.5f) yield return Wait(0.5f);
            Log($"last: 1 won: fact {Q.Has(Chapter1LastNight.Fact)} running {L.Running} drachmas {dr} -> {Chapter1Loot.Drachmas}; escort back to rest: fighting {Fighting()}; due now {L.Due}");
            // 2. every camp and Kleandros' men come
            Q.Forget(Chapter1LastNight.Fact);
            foreach (var j in Chapter1Allies.Jobs) Q.Set(j.Id + "_paid", false);
            Q.Set("mercs_paid", false);
            Log($"last: 2 helpers [{string.Join(", ", Chapter1LastNight.Helpers())}]");
            L.Begin("boat");
            yield return Wait(13f);
            Log($"last: 2 all: foes {L.Foes.Count}");
            int kill = Mathf.CeilToInt(L.Foes.Count * 0.45f);
            foreach (var f in L.Foes) { if (kill <= 0) break; if (f != null && f.IsAlive && f != L.Captain) { f.Health.TakeDamage(99999f); kill--; } }
            yield return Wait(1.5f);
            Log($"last: 2 help came {L.HelpersCame}: {L.Allies.Count} men [{string.Join(", ", L.Allies.ConvertAll(a => a.DisplayName + " t" + a.TeamId))}]");
            yield return Shot("last_2_help");
            yield return Wait(5f);
            yield return Views("last_2");
            Log($"last: 2 after 6.5 s: alive {Alive()}, allies standing {L.AlliesStanding}, player hp {pl.Health.Current:0}");
            yield return KillAll();
            yield return Wait(7f);
            yield return Shot("last_2_farewell");
            for (float t = 0f; t < 40f && L.Running; t += 0.5f) yield return Wait(0.5f);
            Log($"last: 2 won: fact {Q.Has(Chapter1LastNight.Fact)}");
            L.Clear();
            // 3. he falls: the night begins again
            Q.Forget(Chapter1LastNight.Fact);
            int tries = L.Tries;
            L.Begin("grate");
            yield return Wait(13f);
            lastKeep = false;
            yield return Wait(0.3f);
            pl.Health.TakeDamage(99999f); // (as in the game: he never dies in chapter I, he falls at the last breath)
            yield return Wait(1f);
            Log($"last: 3 fell: down {Chapter1Director.Instance?.Down}");
            yield return Shot("last_3_fallen");
            for (float t = 0f; t < 20f && L.Tries == tries + 1; t += 0.5f) yield return Wait(0.5f);
            lastKeep = true; StartCoroutine(KeepUp());
            yield return Wait(13f);
            Log($"last: 3 again: tries {L.Tries} (expected {tries + 2}) running {L.Running} down {Chapter1Director.Instance?.Down} foes alive {Alive()} hp {pl.Health.Current:0}");
            yield return Shot("last_3_again");
            yield return KillAll();
            for (float t = 0f; t < 40f && L.Running; t += 0.5f) yield return Wait(0.5f);
            Log($"last: 3 won: fact {Q.Has(Chapter1LastNight.Fact)}");
        }

        IEnumerator EncRun()
        {
            var E = Chapter1Encounters.Instance; var T = Chapter1Things.Instance;
            var boot = FindAnyObjectByType<ArenaBootstrap>();
            if (E == null || T == null) { Log("enc: FAIL nothing to test"); yield break; }
            Chapter1.Hour = 11f;
            Chapter1Loot.Drachmas = 400;
            Vector3 P(float px, float py, float up) { float x = Chapter1Gen.WorldX(px), z = Chapter1Gen.WorldZ(py); return new Vector3(x, Mathf.Max(0f, Chapter1Land.HeightAt(x, z)) + up, z); }
            Log($"signs: {Chapter1Places.SignsMoved} moved off the roads");
            // 1. the five encounters, one after the other, on the middle and the coast roads
            float[] spots = { 579,330, 577,360, 869,356, 815,520, 760,566, 470,592, 338,388, 780,243 };
            foreach (var kind in Chapter1Encounters.Kinds)
            {
                bool began = false;
                for (int s = 0; s < spots.Length && !began; s += 2)
                {
                    for (int dir = 0; dir < 2 && !began; dir++)
                    {
                        Chapter1Director.Put(pl, P(spots[s], spots[s + 1], 0.4f));
                        pl.SetFacing(dir == 0 ? Vector3.back : Vector3.forward);
                        pl.transform.rotation = Quaternion.LookRotation(dir == 0 ? Vector3.back : Vector3.forward);
                        yield return Wait(0.6f);
                        E.Force = kind;
                        began = E.TryBegin();
                    }
                }
                if (!began) { Log($"enc {kind}: FAIL could not begin anywhere"); E.Force = null; continue; }
                var e = E.Current;
                Log($"enc {kind}: began at px ({Chapter1Gen.PixelX(e.At.x):0},{Chapter1Gen.PixelY(e.At.z):0}): people {e.People.Count} foes {e.Foes.Count} props {e.Props.Count}");
                Vector3 side = Vector3.Cross(Vector3.up, e.Dir).normalized;
                Vector3 look = e.At + side * 5f;
                yield return View("enc_" + kind + "_1", look + e.Dir * 14f - side * 9f + Vector3.up * 6f, look);
                // walk up to it
                Chapter1Director.Put(pl, e.At - e.Dir * 12f + Vector3.up * 0.3f);
                yield return Wait(1.5f);
                switch (kind)
                {
                    case "wolves":
                    case "persians":
                    {
                        int onMe = 0; foreach (var f in e.Foes) { var ai = f.GetComponent<EnemyAI>(); if (ai != null && ai.OnlyTarget == pl) onMe++; }
                        Log($"enc {kind}: engaged={e.Engaged} foes after the player {onMe}/{e.Foes.Count} (expected all)");
                        yield return Shot("enc_" + kind + "_2");
                        foreach (var f in e.Foes) if (f != null && f.IsAlive) f.Health.TakeDamage(f.Health.Current + 10f);
                        yield return Wait(1.5f);
                        break;
                    }
                    case "quarrel":
                    {
                        var a = e.People[0];
                        Chapter1Director.Put(pl, a.transform.position - e.Dir * 2f + Vector3.up * 0.3f);
                        yield return Wait(1f);
                        yield return Shot("enc_quarrel_2");
                        T.OpenTalk(a); yield return Wait(0.3f);
                        ChoiceMenu.Instance?.ChooseLabel("¿QUE SUCEDE"); yield return Wait(0.3f);
                        Log($"enc quarrel: {Chapter1Things.MenuText}");
                        yield return Shot("enc_quarrel_3");
                        int coins = Chapter1Loot.Drachmas;
                        ChoiceMenu.Instance?.ChooseLabel(Chapter1Encounters.Instance.Current.Story == 0 ? "YO PAGO" : "YO OS DOY"); yield return Wait(1f);
                        Log($"enc quarrel: settled={e.Done} drachmas {coins} -> {Chapter1Loot.Drachmas} (expected -15) potions {Supplies.Potions}");
                        break;
                    }
                    case "cart":
                    {
                        var m = e.People[0];
                        Chapter1Director.Put(pl, m.transform.position + m.transform.forward * 1.6f + Vector3.up * 0.3f);
                        yield return Wait(0.8f);
                        T.OpenTalk(m); yield return Wait(0.3f);
                        Log($"enc cart: {Chapter1Things.MenuText}");
                        yield return Shot("enc_cart_2");
                        ChoiceMenu.Instance?.ChooseLabel("TE AYUDO"); yield return Wait(3f);
                        Log($"enc cart: righted={e.Done} cart upright {(e.Pivot != null ? Vector3.Angle(e.Pivot.up, Vector3.up) : -1f):0} deg (expected 0)");
                        yield return View("enc_cart_3", look + e.Dir * 12f - side * 8f + Vector3.up * 5f, look);
                        break;
                    }
                    case "escort":
                    {
                        var m = e.People[0];
                        Chapter1Director.Put(pl, m.transform.position + m.transform.forward * 1.6f + Vector3.up * 0.3f);
                        yield return Wait(0.8f);
                        T.OpenTalk(m); yield return Wait(0.3f);
                        Log($"enc escort: {Chapter1Things.MenuText}");
                        ChoiceMenu.Instance?.ChooseLabel("TE ACOMPA"); yield return Wait(0.5f);
                        Log($"enc escort: on the way={e.Stage == 1} carter on the bench={m.OnBench} length {e.Length:0} m");
                        // walk along with it a while
                        for (float t = 0f; t < 6f; t += Time.deltaTime) { Vector3 d = e.Cart.position - e.Cart.right * 2.5f - pl.transform.position; d.y = 0f; pl.Move(d.magnitude > 1.5f ? d.normalized : Vector3.zero); yield return null; }
                        Log($"enc escort: after 6 s the cart went {e.Along:0} m (expected ~13)");
                        yield return Shot("enc_escort_2");
                        for (int w = 0; w < 3; w++)
                        {
                            E.SkipEscort(); yield return Wait(0.3f);
                            Chapter1Director.Put(pl, e.Cart.position - e.Cart.forward * 4f - e.Cart.right * 3f + Vector3.up * 0.3f);
                            yield return Wait(1.2f);
                            Log($"enc escort: band {e.Wave}: {e.Foes.Count} bandits, carter down={!m.OnBench}");
                            if (w == 0) yield return Shot("enc_escort_3");
                            foreach (var f in e.Foes) if (f != null && f.IsAlive) f.Health.TakeDamage(f.Health.Current + 10f);
                            yield return Wait(1.2f);
                        }
                        E.SkipEscort(); yield return Wait(1f);
                        Log($"enc escort: arrived={e.Done} paid={e.Paid}");
                        break;
                    }
                }
                Log($"enc {kind}: seen through={(E.Ended.TryGetValue(kind, out int n) ? n : 0) > 0} done={e.Done} drachmas {Chapter1Loot.Drachmas}");
                yield return Wait(1f);
                E.ForceEnd();
                yield return Wait(0.5f);
            }
            // 2. Filon the pedlar
            var ped = E.Pedlar;
            Chapter1Director.Put(pl, E.PedlarAt + Vector3.right * 15f + Vector3.up * 0.4f);
            yield return Wait(2.5f);
            ped = E.Pedlar;
            Vector3 p0 = ped.transform.position;
            Chapter1Director.Put(pl, ped.transform.position + Vector3.right * 30f + Vector3.up * 0.4f);
            yield return Wait(4f);
            Log($"pedlar: active={ped.gameObject.activeSelf} walked {Vector3.Distance(p0, ped.transform.position):0.0} m in 4 s (expected ~5)");
            yield return View("enc_pedlar_1", ped.transform.position + ped.transform.forward * 6f + ped.transform.right * 3f + Vector3.up * 2.2f, ped.transform.position + Vector3.up * 1f);
            Chapter1Director.Put(pl, ped.transform.position + ped.transform.forward * 1.8f + Vector3.up * 0.3f);
            yield return Wait(0.8f);
            T.OpenTalk(ped); yield return Wait(0.3f);
            Log($"pedlar: {Chapter1Things.MenuText}");
            ChoiceMenu.Instance?.ChooseLabel("¿QUE VENDES"); yield return Wait(0.3f);
            Log($"pedlar wares: {Chapter1Things.MenuText}");
            yield return Shot("enc_pedlar_2");
            int before = Pack.Items.Count, dp = Chapter1Loot.Drachmas, bp0 = Supplies.Bandages;
            ChoiceMenu.Instance?.ChooseLabel("CUCHILLA"); yield return Wait(0.3f);
            Log($"pedlar: bought a knife: pack {before} -> {Pack.Items.Count} drachmas {dp} -> {Chapter1Loot.Drachmas} (expected -10) [{string.Join(", ", Pack.Items)}]");
            dp = Chapter1Loot.Drachmas;
            ChoiceMenu.Instance?.ChooseLabel("VENDAJE"); yield return Wait(0.3f);
            Log($"pedlar: bought a bandage: {bp0} -> {Supplies.Bandages}, drachmas {dp} -> {Chapter1Loot.Drachmas} (expected -5)");
            ChoiceMenu.Instance?.ChooseLabel("VOLVER"); yield return Wait(0.3f);
            ChoiceMenu.Instance?.ChooseLabel("¿Y ESAS ARMAS PERSAS"); yield return Wait(0.3f);
            Log($"pedlar persian: {Chapter1Things.MenuText}");
            yield return Shot("enc_pedlar_persian");
            ChoiceMenu.Instance?.ChooseLabel("VOLVER"); yield return Wait(0.3f);
            ChoiceMenu.Instance?.ChooseLabel("QUIERO VENDERTE"); yield return Wait(0.3f);
            Log($"pedlar sell: {Chapter1Things.MenuText}");
            ChoiceMenu.Instance?.Close();
            // 2b. the weapon's edge: blows on a bandit who cannot die, a whetstone
            {
                var wpn = pl.CurrentWeapon;
                Vector3 fw = pl.transform.forward; fw.y = 0f; fw.Normalize();
                Chapter1Director.Put(pl, ped.transform.position + Vector3.right * 25f + Vector3.up * 0.4f);
                yield return Wait(0.5f);
                var dummy = boot.SpawnBandit(pl.transform.position + fw * 1.4f, 95, 1);
                Chapter1Director.Put(dummy, pl.transform.position + fw * 1.4f + Vector3.up * 0.2f);
                dummy.Health.Unkillable = true; var dai = dummy.GetComponent<EnemyAI>(); if (dai != null) dai.enabled = false;
                yield return Wait(0.4f);
                if (wpn != null) wpn.Edge = 1f;
                int w0 = WeaponWear.Worn;
                for (int i = 0; i < 6; i++) { pl.SetFacing(dummy.transform.position - pl.transform.position); pl.TryAttack(i < 4 ? AttackType.Light : AttackType.Heavy); yield return Wait(i < 4 ? 0.8f : 1.4f); }
                Log($"wear: {WeaponWear.Worn - w0} blows landed with {(wpn != null ? wpn.Stats.Name : "-")}: edge {(wpn != null ? wpn.Edge : 1f):0.00} (expected about {1f - 4 * WeaponWear.LightWear - 2 * WeaponWear.HeavyWear:0.00}), damage x{WeaponWear.DamageOf(wpn):0.00}");
                if (wpn != null) wpn.Edge = 0.2f;
                Supplies.Whetstones = 1;
                string sh = WeaponWear.Sharpen(pl);
                Log($"wear: whetstone: edge 0.20 -> {(wpn != null ? wpn.Edge : 0f):0.00} (expected 0.60), stones {Supplies.Whetstones}; '{sh}'");
                if (wpn != null) wpn.Edge = 0.3f;
                boot.Enemies.Remove(dummy); Destroy(dummy.gameObject);
            }
            // 3. the smithy
            Vector3 fc = Chapter1Places.Marks["forge"];
            yield return View("enc_forge_1", fc + new Vector3(16f, 6f, -10f), fc + Vector3.up * 1.5f);
            Fighter smith = null; foreach (var f in T.Folk) if (f != null && f.DisplayName.StartsWith("Brontes")) smith = f;
            Chapter1Director.Put(pl, fc + new Vector3(8f, 0.4f, 0f));
            yield return Wait(2f);
            Log($"forge: smith={smith != null} active={(smith != null && smith.gameObject.activeInHierarchy)}");
            if (smith != null)
            {
                Chapter1Director.Put(pl, smith.transform.position + smith.transform.forward * 1.8f + Vector3.up * 0.3f);
                yield return Wait(0.8f);
                yield return Shot("enc_forge_2");
                T.OpenTalk(smith); yield return Wait(0.3f);
                Log($"forge: {Chapter1Things.MenuText}");
                ChoiceMenu.Instance?.ChooseLabel("QUIERO COMERCIAR"); yield return Wait(0.3f);
                Log($"forge menu: {Chapter1Things.MenuText}");
                ChoiceMenu.Instance?.ChooseLabel("VER ESPADAS"); yield return Wait(0.3f);
                Log($"forge swords: {Chapter1Things.MenuText}");
                yield return Shot("enc_forge_3");
                int d0 = Chapter1Loot.Drachmas;
                ChoiceMenu.Instance?.ChooseLabel("KOPIS"); yield return Wait(0.3f);
                Log($"forge: bought a kopis {d0} -> {Chapter1Loot.Drachmas}; pack [{string.Join(", ", Pack.Items)}]");
                ChoiceMenu.Instance?.ChooseLabel("VOLVER"); yield return Wait(0.3f);
                foreach (var cat in new[] { "VER LANZAS", "VER HACHAS", "VER MAZAS", "VER ARCOS", "VER DAGAS", "VER ESCUDOS", "VER ARMADURA", "VER LA PANOPLIA" })
                {
                    ChoiceMenu.Instance?.ChooseLabel(cat); yield return Wait(0.3f);
                    Log($"forge {cat}: {Chapter1Things.MenuText}");
                    if (cat == "VER ARMADURA") yield return Shot("enc_forge_armour");
                    if (cat == "VER LA PANOPLIA") yield return Shot("enc_forge_panoply");
                    if (cat == "VER LANZAS" || cat == "VER ESCUDOS" || cat == "VER MAZAS") yield return Shot("enc_forge_" + cat.Substring(4).ToLowerInvariant());
                    ChoiceMenu.Instance?.ChooseLabel("VOLVER"); yield return Wait(0.3f);
                }
                d0 = Chapter1Loot.Drachmas; int st0 = Supplies.Whetstones;
                ChoiceMenu.Instance?.ChooseLabel("PIEDRA DE AFILAR"); yield return Wait(0.3f);
                Log($"forge: whetstone bought: {st0} -> {Supplies.Whetstones}, drachmas {d0} -> {Chapter1Loot.Drachmas} (expected -10)");
                d0 = Chapter1Loot.Drachmas; float e0 = pl.CurrentWeapon != null ? pl.CurrentWeapon.Edge : -1f;
                yield return Shot("enc_forge_repair");
                ChoiceMenu.Instance?.ChooseLabel("REPARAR"); yield return Wait(0.3f);
                Log($"forge: repaired: edge {e0:0.00} -> {(pl.CurrentWeapon != null ? pl.CurrentWeapon.Edge : -1f):0.00} (expected 1), drachmas {d0} -> {Chapter1Loot.Drachmas} (expected -15); {Chapter1Things.MenuText}");
                ChoiceMenu.Instance?.ChooseLabel("VENDER"); yield return Wait(0.3f);
                Log($"forge sell: {Chapter1Things.MenuText}");
                yield return Shot("enc_forge_4");
                d0 = Chapter1Loot.Drachmas; int n0 = Pack.Items.Count;
                ChoiceMenu.Instance?.Select(0); ChoiceMenu.Instance?.Choose(); yield return Wait(0.3f);
                Log($"forge: sold the first thing: drachmas {d0} -> {Chapter1Loot.Drachmas}, pack {n0} -> {Pack.Items.Count}; {ChoiceMenu.Instance?.Said}");
                ChoiceMenu.Instance?.Close();
            }
            // 4. the philosopher
            Vector3 sc = Chapter1Places.Marks["sage"];
            yield return View("enc_sage_1", sc + new Vector3(-14f, 6f, -12f), sc + Vector3.up * 1.5f);
            Fighter sage = null; foreach (var f in T.Folk) if (f != null && f.DisplayName.StartsWith("Eudoro")) sage = f;
            Chapter1Director.Put(pl, sc + new Vector3(-6f, 0.4f, -6f));
            yield return Wait(2f);
            if (sage != null)
            {
                Chapter1Director.Put(pl, sage.transform.position + sage.transform.forward * 1.8f + Vector3.up * 0.3f);
                yield return Wait(0.8f);
                T.OpenTalk(sage); yield return Wait(0.3f);
                Log($"sage: {Chapter1Things.MenuText}");
                ChoiceMenu.Instance?.ChooseLabel("¿QUIEN ERES"); yield return Wait(0.5f);
                Log($"sage: met={Chapter1Quests.Instance.Has("sage_met")}; {Chapter1Things.MenuText}");
                yield return Shot("enc_sage_2");
                ChoiceMenu.Instance?.Close();
            }
            Vector3 l1 = Chapter1Places.Spot("look1");
            yield return View("enc_sage_3", l1 + new Vector3(-10f, 8f, -22f), sc + Vector3.up * 2f);
            // 5. the signposts where the roads part
            yield return View("enc_signs_1", P(579, 252, 7f), P(581, 247, 0f));
            yield return View("enc_signs_2", P(347, 368, 6f), P(352, 374, 0f));
            // 6. a weapon picked up: to the second place, not into the left hand
            {
                var swap = pl.GetComponent<WeaponSwap>();
                string main = pl.CurrentWeapon != null ? pl.CurrentWeapon.Stats.Name : "-";
                var spare = swap != null ? swap.Spare : null;
                Log($"pickup: at first main={main} spare={(spare != null ? spare.Stats.Name : "-")} shield={pl.EquippedShield != null}");
                var dropped = pl.CurrentWeapon;
                pl.DropAtFeet(); yield return Wait(0.6f);
                if (swap != null) { swap.Swap(); yield return Wait(1f); }
                if (pl.EquippedShield != null) pl.EquippedShield.Remove();
                yield return Wait(0.3f);
                if (dropped != null) dropped.PlaceAt(pl.transform.position + pl.transform.forward * 0.6f + Vector3.up * 0.2f);
                yield return Wait(0.8f);
                bool got = dropped != null && pl.TryPickup(dropped);
                swap = pl.GetComponent<WeaponSwap>();
                Log($"pickup: took it back={got}: main={(pl.CurrentWeapon != null ? pl.CurrentWeapon.Stats.Name : "-")} left hand={(pl.OffWeapon != null ? pl.OffWeapon.Stats.Name : "-")} (expected -) second={(swap != null && swap.Spare != null ? swap.Spare.Stats.Name : "-")}");
                yield return Shot("enc_pickup");
            }
            // 7. a boss against a rider: the stomp throws him off
            {
                HorseRide horse = null; float hd = 1e9f; foreach (var h in HorseRide.All) if (h != null && h.isActiveAndEnabled && !h.Wagon && h.Rider == null) { float d = Vector3.Distance(h.transform.position, pl.transform.position); if (d < hd) { hd = d; horse = h; } }
                Vector3 bp = P(600, 440, 0.4f);
                if (horse != null)
                {
                    horse.transform.position = bp + Vector3.right * 4f;
                    Chapter1Director.Put(pl, horse.transform.position + horse.transform.right * 1.5f + Vector3.up * 0.2f); yield return Wait(0.6f);
                    pl.TryMount(horse); yield return Wait(1.5f);
                }
                var chief = boot.SpawnBanditChief(bp);
                Chapter1Director.Put(chief, bp);
                BossStomp.Make(chief);
                var cai = chief.GetComponent<EnemyAI>(); if (cai != null) cai.enabled = false;
                yield return Wait(0.5f);
                Vector3 to = chief.transform.position - pl.transform.position; to.y = 0f; pl.SetFacing(to);
                yield return Wait(0.4f);
                Log($"stomp: mounted={pl.Mounted != null} at {Vector3.Distance(pl.transform.position, chief.transform.position):0.0} m from the chief");
                pl.TryAttack(AttackType.Light);
                yield return Wait(0.3f);
                yield return Shot("enc_stomp_1");
                yield return Wait(1.2f);
                Log($"stomp: stomps {BossStomp.Stomps} thrown {BossStomp.Thrown} (expected 1), still mounted={pl.Mounted != null} (expected False), hp {pl.Health.Current:0}/{pl.Health.Max:0}");
                yield return Shot("enc_stomp_2");
                Destroy(chief.gameObject);
                yield return Wait(2f);
            }
            // 8. a Theban in his blue cloak
            {
                Vector3 tp = pl.transform.position + pl.transform.forward * 4f;
                var th = boot.SpawnGreekFoe(tp, 1, 2);
                Chapter1Director.Put(th, tp + Vector3.up * 0.3f);
                var tai = th.GetComponent<EnemyAI>(); if (tai != null) tai.enabled = false;
                var rig = th.GetComponentInChildren<Gladiator.Character.HumanoidRig>();
                Log($"theban: cloak {(th.GetComponent<Gladiator.Character.Cape>() != null)} tint {rig?.Appearance?.CapeTint}");
                yield return Wait(1f);
                yield return View("enc_theban", tp + th.transform.forward * -4f + th.transform.right * 2f + Vector3.up * 2f, tp + Vector3.up * 1.2f);
                Destroy(th.gameObject);
            }
            // 9. the King's hunters: from the second day, once every three days, wherever he walks in the open
            {
                var Q = Chapter1Quests.Instance;
                E.ForceEnd();
                Chapter1Director.Put(pl, P(869, 356, 0.4f));
                pl.Health.Unkillable = true;
                yield return Wait(1f);
                int d0 = Chapter1.Day; float h0 = Chapter1.Hour;
                Chapter1.Day = 1; Chapter1.Hour = 12f;
                Log($"hunters: day 1 due={E.AmbushIsDue} (expected False)");
                Chapter1.Day = 2; Chapter1.Hour = 8f;
                Log($"hunters: day 2 at 8 h due={E.AmbushIsDue} (expected False: later in the day)");
                Chapter1.Hour = 17.5f;
                Log($"hunters: day 2 at 17.5 h due={E.AmbushIsDue} (expected True)");
                bool began = E.TryAmbush();
                var cur = E.Current;
                Log($"hunters: began={began} foes {(cur != null ? cur.Foes.Count : 0)} [{(cur != null ? string.Join(", ", cur.Foes.ConvertAll(f => f.DisplayName + " " + (f.CurrentWeapon != null ? f.CurrentWeapon.Stats.Name : "-") + " " + Vector3.Distance(f.transform.position, pl.transform.position).ToString("0") + " m")) : "")}]");
                yield return Wait(2.5f);
                Vector3 me = pl.transform.position;
                yield return View("enc_hunters_1", me + new Vector3(-12f, 14f, -12f), me);
                yield return Wait(2f);
                float closest = 999f; if (cur != null) foreach (var f in cur.Foes) if (f != null) closest = Mathf.Min(closest, Vector3.Distance(f.transform.position, pl.transform.position));
                Log($"hunters: after 4.5 s the nearest is {closest:0.0} m off (they come for him); hp {pl.Health.Current:0}/{pl.Health.Max:0}");
                yield return View("enc_hunters_2", me + pl.transform.right * 6f + Vector3.up * 3f - pl.transform.forward * 4f, me + Vector3.up * 1f);
                int dr = Chapter1Loot.Drachmas, xp = (Gladiator.Progression.Experience.Level * 10000 + Gladiator.Progression.Experience.Xp);
                if (cur != null) foreach (var f in cur.Foes) if (f != null && f.IsAlive) f.Health.TakeDamage(99999f);
                yield return Wait(2f);
                Log($"hunters: all down: done={cur?.Done} paid={cur?.Paid} drachmas {dr} -> {Chapter1Loot.Drachmas} xp gained {(Gladiator.Progression.Experience.Level * 10000 + Gladiator.Progression.Experience.Xp) - xp} (level*10000+xp); fact ambush_0={Q?.Has("ambush_0")}; scales given={Q?.Has("hunter_scales")}, wears [{string.Join(", ", Chapter1Loot.Worn(pl))}], pack [{string.Join(", ", Pack.Items)}]");
                E.ForceEnd();
                Chapter1.Day = 4; Chapter1.Hour = 20f;
                Log($"hunters: day 4 due={E.AmbushIsDue} (expected False: this turn's band came)");
                Chapter1.Day = 5; Chapter1.Hour = 18f;
                Log($"hunters: day 5 at 18 h due={E.AmbushIsDue} (expected True: the next turn)");
                Chapter1.Day = d0; Chapter1.Hour = h0;
                Log($"hunters: end: hp {pl.Health.Current:0} down={Chapter1Director.Instance?.Down} encounter {(E.Current != null ? E.Current.Kind : "none")}");
                pl.Health.Heal(9999f);
                pl.Health.Unkillable = false;
            }
            // 10. the hoplite's panoply (the smith's bronze): how it looks on him
            {
                var was = Chapter1Loot.Worn(pl);
                var dirP = Chapter1Director.Instance;
                Log($"panoply: before: down={dirP?.Down} alive={pl.IsAlive} hp {pl.Health.Current:0}");
                if (dirP != null && dirP.Down) { dirP.Respawn(); yield return Wait(1.5f); }
                E.ForceEnd();
                pl.Health.Heal(9999f);
                Chapter1.Hour = 12f;
                Chapter1Director.Put(pl, P(869, 356, 0.4f));
                Chapter1Loot.Dress(pl, new List<string> { "casco_corintio", "coraza_bronce", "cnemides" });
                yield return Wait(1f);
                Log($"panoply: wears [{string.Join(", ", Chapter1Loot.Worn(pl))}], weight {pl.Armor.Weight:0.0} kg");
                Vector3 me = pl.transform.position, fw = pl.transform.forward, rt = pl.transform.right;
                yield return View("enc_panoply_front", me + fw * 2.6f + Vector3.up * 1.5f, me + Vector3.up * 1.1f);
                yield return View("enc_panoply_head", me + fw * 0.9f + rt * 0.35f + Vector3.up * 1.75f, me + Vector3.up * 1.65f);
                yield return View("enc_panoply_side", me + rt * 2.6f + Vector3.up * 1.4f, me + Vector3.up * 1.0f);
                yield return View("enc_panoply_back", me - fw * 2.6f + rt * 0.8f + Vector3.up * 1.5f, me + Vector3.up * 1.1f);
                Chapter1Loot.Dress(pl, new List<string> { "casco_corintio", "linotorax", "cnemides" });
                yield return Wait(1f);
                yield return View("enc_panoply_linen", me + fw * 2.4f - rt * 0.9f + Vector3.up * 1.5f, me + Vector3.up * 1.1f);
                Chapter1Loot.Dress(pl, new List<string> { "galea_bronce", "escamas_cazador", "grebas" });
                yield return Wait(1f);
                yield return View("enc_scales_front", me + fw * 2.2f + rt * 0.7f + Vector3.up * 1.5f, me + Vector3.up * 1.15f);
                yield return View("enc_scales_back", me - fw * 2.2f - rt * 0.7f + Vector3.up * 1.5f, me + Vector3.up * 1.15f);
                Chapter1Loot.Dress(pl, was);
            }
            // 11. the sellers buy only so much a day
            {
                var keep = new List<string>(Pack.Items);
                Pack.Items.Clear();
                for (int i = 0; i < 7; i++) Pack.Items.Add("w:cuchillo");
                var said = new List<string>();
                int dr = Chapter1Loot.Drachmas, sold0 = T.SoldToday;
                for (int i = 0; i < 7; i++) said.Add(T.SellWare("w:cuchillo").Substring(0, 24));
                Log($"selling: sold today before {sold0}; seven knives offered: drachmas {dr} -> {Chapter1Loot.Drachmas}, sold today {T.SoldToday} (cap {Chapter1Things.SellPerDay}); left in pack {Pack.Items.Count}; said [{string.Join(" | ", said)}]");
                int d0 = Chapter1.Day; Chapter1.Day = d0 + 1;
                Log($"selling: next day sold today {T.SoldToday} (expected 0); a knife sells: {T.SellWare("w:cuchillo").Substring(0, 24)}");
                Chapter1.Day = d0;
                Pack.Items.Clear(); Pack.Items.AddRange(keep);
            }
        }

        /// <summary>"-ch1mine": the old mine by the wall. Its mouth (found by walking up to it), down into it, its galleries
        /// walked through cell by cell to the far end (a ghost or two on the way), the way out refused without the clothes
        /// given to Pantites, then offered with the warning (stay first, then go on), and chapter II from its crack.</summary>
        IEnumerator MineRun()
        {
            var Q = Chapter1Quests.Instance; var F = Chapter1Foes.Instance; var MM = Chapter1Main.Instance; var M = Chapter1Places.Marks;
            if (Q == null || F == null || MM == null || !M.ContainsKey("mine_door")) { Log("mine: FAIL no mine"); yield break; }
            pl.Health.Unkillable = true;
            Q.Set("q_main"); Q.Set("main_met");
            Vector3 mouth = M["mine"], outside = M["mine_out"];
            Chapter1Director.Put(pl, outside + new Vector3(0f, 0.3f, 14f)); yield return Wait(1.5f);
            Log($"mine: the mouth at {mouth}, ground {Chapter1Land.HeightAt(mouth.x, mouth.z):0.0}, {(mouth - Chapter1Places.BoeotiaGate).magnitude:0} m from the gates; found={Q.Has("mine_found")} (expected False)");
            yield return Walk(outside, 12f, 1.2f);
            yield return Wait(1f);
            Log($"mine: walked up to it={walked}; found={Q.Has("mine_found")} (expected True) the quest '{Q.Line.Replace("\n", " / ")}'");
            yield return View("n1_boca_de_la_mina", outside + new Vector3(10f, 5f, 9f), mouth + new Vector3(0f, 1.5f, 0f));
            yield return View("n2_boca_de_frente", outside + new Vector3(1.5f, 2f, 7f), mouth + new Vector3(0f, 1.4f, 0f));
            // in through the mouth
            yield return Walk(M["mine_door"] + (M["mine_door"] - outside).normalized * 1.5f, 8f, 0.5f);
            for (float t = 0f; t < 4f && Chapter1Foes.Inside != "mine"; t += 0.25f) yield return Wait(0.25f);
            yield return Wait(2.5f);
            int ghosts = 0; foreach (var g in F.Groups) if (g.Id.StartsWith("mghost")) ghosts += g.Foes.Count;
            Log($"mine: inside={Chapter1Foes.Inside} (expected mine) at {pl.transform.position}, grounded={pl.IsGrounded}; ghosts {ghosts} of {Chapter1Places.MineGhosts} places");
            yield return Shot("n3_dentro_de_la_mina");
            // the way through, by the galleries
            int N = Chapter1Places.MineN; var open = Chapter1Places.MineOpen;
            var prev = new Dictionary<(int, int), (int, int)>(); var qq = new Queue<(int, int)>(); qq.Enqueue((0, 0)); prev[(0, 0)] = (-1, -1);
            while (qq.Count > 0)
            {
                var (ci, cj) = qq.Dequeue();
                void Try(int ni, int nj, bool ok) { if (ok && !prev.ContainsKey((ni, nj))) { prev[(ni, nj)] = (ci, cj); qq.Enqueue((ni, nj)); } }
                if (ci + 1 < N) Try(ci + 1, cj, open[ci, cj, 0]); if (ci > 0) Try(ci - 1, cj, open[ci - 1, cj, 0]);
                if (cj + 1 < N) Try(ci, cj + 1, open[ci, cj, 1]); if (cj > 0) Try(ci, cj - 1, open[ci, cj - 1, 1]);
            }
            var path = new List<(int, int)>();
            if (prev.ContainsKey((N - 1, N - 1))) for (var c = (N - 1, N - 1); c.Item1 >= 0; c = prev[c]) path.Insert(0, c);
            Log($"mine: the way through is {path.Count} cells long (0: no way through!), {prev.Count} of {N * N} cells reachable");
            int reached = 0; bool shotGhost = false;
            foreach (var (ci, cj) in path)
            {
                yield return Walk(Chapter1Places.MineCellAt(ci, cj), 8f, 1.3f);
                pl.Health.Heal(pl.Health.Max); if (walked) reached++; else { Log($"mine: stuck on the way to cell {ci},{cj} at {pl.transform.position}"); Chapter1Director.Put(pl, Chapter1Places.MineCellAt(ci, cj)); yield return Wait(0.3f); }
                if (!shotGhost)
                    foreach (var g in new List<Chapter1Foes.Group>(F.Groups))
                        if (g.Id.StartsWith("mghost") && g.Awake && g.Foes.Count > 0 && g.Foes[0] != null && (g.Foes[0].transform.position - pl.transform.position).magnitude < 7f)
                        { shotGhost = true; pl.Move(Vector3.zero); yield return Wait(0.8f); { Vector3 gd = g.Foes[0].transform.position - pl.transform.position; gd.y = 0f; pl.SetFacing(gd); var cam1 = FindAnyObjectByType<ArenaCamera>(); yield return Wait(0.7f); if (cam1 != null) cam1.SnapToTarget(); yield return Wait(0.2f); yield return Shot("n4_espectro_de_minero"); } foreach (var o in F.Groups) if (o.Id.StartsWith("mghost")) Down(o); Log($"mine: a ghost awake by cell {ci},{cj}: {g.Foes[0].DisplayName}"); break; }
            }
            Log($"mine: walked {reached} of {path.Count} cells without help; hp {pl.Health.Current:0}/{pl.Health.Max:0}");
            // the far end: no clothes given yet
            Vector3 end = M["mine_end"];
            yield return Walk(end, 10f, 1.2f);
            yield return Wait(1f);
            bool menu = Gladiator.UI.ChoiceMenu.Instance != null && Gladiator.UI.ChoiceMenu.Instance.IsOpen;
            Log($"mine: at the far end={walked} way_mine={Q.Has("way_mine")} (expected True); a menu without the clothes={menu} (expected False)");
            yield return Shot("n5_salida_sin_ropa");
            // the clothes given: back to the end, the warning
            Q.Set("disguise"); Q.Set("clothes_given");
            yield return Walk(end + (pl.transform.position - end).normalized * 7f + Vector3.back * 7f, 4f, 1f);
            yield return Walk(end, 10f, 1.2f); yield return Wait(0.6f);
            Log($"mine: the warning: {Chapter1Things.MenuText}");
            yield return Shot("n6_aviso_fin_capitulo");
            Pick("SEGUIR"); yield return Wait(1f);
            Log($"mine: keep exploring: crossed={Q.Has("wall_crossed")} (expected False) still inside={Chapter1Foes.Inside}");
            yield return Walk(end + Vector3.back * 7f, 4f, 1f); yield return Wait(0.8f);
            yield return Walk(end, 10f, 1.2f); yield return Wait(0.6f);
            Pick("CONTINUAR"); yield return Wait(1f);
            for (float t = 0f; t < 20f && !Q.Has("wall_crossed"); t += 0.5f) yield return Wait(0.5f);
            Log($"mine: crossed={Q.Has("wall_crossed")} by {Thebes.Way} (expected mine)");
            yield return Wait(2f);
            yield return Shot("n7_fin_capitulo_1");
            yield return OverTheWall("mine");
        }

        /// <summary>After the crossing: chapter II, the arrival, up the steps to the rope, and chapter II's title only after it.</summary>
        IEnumerator OverTheWall(string tag)
        {
            for (float t = 0f; t < 60f && ThebesDirector.Instance == null; t += 0.5f) yield return Wait(0.5f);
            yield return Wait(3f);
            var D = ThebesDirector.Instance; var boot = FindAnyObjectByType<ArenaBootstrap>(); var p2 = boot != null ? boot.Player : null;
            if (D == null || p2 == null) { Log($"{tag}: FAIL chapter II did not start"); yield break; }
            Log($"{tag}: chapter II by {Thebes.Way}, wearing {Gladiator.Combat.Pack.Wearing}; the player {(p2.transform.position - ThebesCity.Marks["arrive_" + Thebes.Way]).magnitude:0.0} m from the arrival; the title shown={D.ChapterTwoShown} (expected False)");
            yield return Shot(tag + "_c2_llegada");
            ThebesDirector.Put(p2, ThebesCity.Marks["rope"]); yield return Wait(0.5f);
            D.Act("rope");
            for (float t = 0f; t < 30f && !(D.Has("rope") && D.ChapterTwoShown); t += 0.5f) yield return Wait(0.5f);
            Log($"{tag}: the rope thrown={D.Has("rope")} the title shown={D.ChapterTwoShown} (expected True)");
            yield return Wait(0.6f);
            yield return Shot(tag + "_c2_titulo");
        }

        IEnumerator RoadsRun()
        {
            // the bridges over the streams and the paved road from the port to Thebes
            var RD = Chapter1Roads.Instance;
            if (RD != null)
            {
                Log($"roads: {RD.Bridges.Count} bridges, paved road {RD.PavedLength:0} m in {RD.PavedPieces} pieces");
                if (Chapter1Carts.Instance != null) foreach (var b in RD.Bridges) foreach (var c in Chapter1Carts.Instance.Carts) { float best = 1e9f; for (int k = 1; k < c.Path.Count; k++) { Vector3 a = c.Path[k - 1], z = c.Path[k]; a.y = z.y = 0f; Vector3 q = new Vector3(b.Centre.x, 0f, b.Centre.z); float t = Mathf.Clamp01(Vector3.Dot(q - a, z - a) / Mathf.Max(1e-4f, (z - a).sqrMagnitude)); best = Mathf.Min(best, (a + (z - a) * t - q).magnitude); } if (best < 12f) Log($"bridge on {b.Road}: the cart {c.Road} goes {best:0.0} m from its middle (expected < 1: on the deck)"); }
                foreach (var b in RD.Bridges)
                    Log($"bridge on '{b.Road}' ({(b.Stone ? "stone" : "timber")}): {b.Span:0} m long, the deck {b.Deck - b.Water:0.0} m over the water at {b.Centre}");
                bool stoneShot = false, woodShot = false;
                foreach (var b in RD.Bridges)
                {
                    if (b.Stone ? stoneShot : woodShot) continue;
                    // over it on foot, from one end to the other
                    Chapter1Director.Put(pl, b.From + Vector3.up * 0.4f);
                    yield return Wait(0.6f);
                    float lowest = 1e9f, t0w = Time.time;
                    while (Time.time - t0w < 14f && new Vector2(pl.transform.position.x - b.To.x, pl.transform.position.z - b.To.z).magnitude > 2f)
                    {
                        Vector3 to = b.To - pl.transform.position; to.y = 0f;
                        pl.Move(to.normalized); pl.SetFacing(to);
                        if (new Vector2(pl.transform.position.x - b.Centre.x, pl.transform.position.z - b.Centre.z).magnitude < 3f) lowest = Mathf.Min(lowest, pl.transform.position.y);
                        yield return null;
                    }
                    pl.Move(Vector3.zero);
                    Log($"bridge on '{b.Road}': walked over it={new Vector2(pl.transform.position.x - b.To.x, pl.transform.position.z - b.To.z).magnitude <= 2.5f} in {Time.time - t0w:0.0} s; over the water he was {lowest - b.Water:0.0} m above it (expected about {b.Deck - b.Water:0.0}: on the deck, not in the stream)");
                    Vector3 side = Vector3.Cross(Vector3.up, (b.To - b.From).normalized);
                    yield return View(b.Stone ? "r_puente_piedra" : "r_puente_madera", b.Centre + side * 16f + Vector3.up * 3f - (b.To - b.From).normalized * 4f, b.Centre);
                    if (b.Stone) stoneShot = true; else woodShot = true;
                    if (stoneShot && woodShot) break;
                }
                // the paved road, near the port and on the way into Thebes
                var port = Chapter1Places.Spot("port");
                foreach (var (name, px, py) in new[] { ("r_empedrado_puerto", 930f, 268f), ("r_empedrado_tebas", 588f, 640f) })
                {
                    Vector3 at = new Vector3(Chapter1Gen.WorldX(px), 0f, Chapter1Gen.WorldZ(py)); at.y = Chapter1Land.HeightAt(at.x, at.z);
                    Chapter1Director.Put(pl, at + Vector3.up * 0.5f);
                    yield return Wait(1f);
                    yield return View(name, at + new Vector3(6f, 3.5f, 9f), at + Vector3.up * 0.5f);
                }
            }
            // the Spartan aspis: red, a bronze rim and the lambda (the player's, close, from the front of the shield)
            {
                var sh = pl.EquippedShield;
                Log($"shield: {(sh != null ? sh.Stats.Id : "none")} lambda={(sh != null && sh.Pivot.Find("LambdaL") != null && sh.Pivot.Find("LambdaR") != null)} (expected True) boss={(sh != null && sh.Pivot.Find("Boss") != null)} (expected False)");
                if (sh != null)
                {
                    pl.SetBlock(true);
                    yield return Wait(0.8f);
                    Vector3 c = sh.Pivot.position, fwd = sh.Pivot.forward;
                    yield return View("r_escudo_lambda", c + fwd * 1.6f + Vector3.up * 0.25f, c);
                    yield return View("r_escudo_lejos", pl.transform.position + pl.transform.forward * 4.5f + Vector3.up * 1.7f, pl.transform.position + Vector3.up * 1.1f);
                    pl.SetBlock(false);
                }
            }
            // the ambiences of our own (no crickets): written out to listen to
            {
                string dir = System.IO.Path.GetDirectoryName(Application.dataPath);
                foreach (var k in new[] { "amb_wind", "amb_fire", "hoof" })
                {
                    var clip = Gladiator.Audio.AudioManager.ClipOf(k);
                    if (clip != null) Gladiator.Audio.SoundSynth.SaveWav(clip, System.IO.Path.Combine(dir, "autotest_sonido_" + k + ".wav"));
                }
                Log($"ambience now '{Gladiator.Audio.AudioManager.AmbienceName}' (expected amb_wind or amb_fire), wind {Gladiator.Audio.AudioManager.ClipOf("amb_wind")?.length:0.0} s, fire {Gladiator.Audio.AudioManager.ClipOf("amb_fire")?.length:0.0} s");
            }
            // the cart standing in the camp
            var CC =Chapter1Carts.Instance != null ? Chapter1Carts.Instance.CampCart : null;
            Log($"camp cart there={CC != null} at {(CC != null ? CC.position : Vector3.zero)} {(CC != null ? CC.position.y - Chapter1Land.HeightAt(CC.position.x, CC.position.z) : 0f):0.00} m over the land");
            if (CC != null)
            {
                yield return View("r_carro_campamento", CC.position + CC.right * 7f + CC.forward * 5f + Vector3.up * 2.6f, CC.position + Vector3.up * 1f);
                yield return View("r_carro_campamento_b", CC.position - CC.right * 6f - CC.forward * 6f + Vector3.up * 3.2f, CC.position + CC.forward * 1.5f + Vector3.up * 1f);
                yield return View("r_carro_arriba", CC.position + CC.forward * 0.8f + Vector3.up * 8f - CC.right * 0.01f, CC.position + CC.forward * 0.8f);
                yield return View("r_carro_lado", CC.position + CC.forward * 0.8f + CC.right * 6.5f + Vector3.up * 1.4f, CC.position + CC.forward * 0.8f + Vector3.up * 1f);
            }
            // the one-horse cart in the camp: driven too
            var W1 = Chapter1Carts.Instance != null ? Chapter1Carts.Instance.CampWagon1 : null;
            if (W1 != null)
            {
                Vector3 l1 = W1.transform.position + W1.Forward * -0.58f - W1.Right * 1.5f;
                Chapter1Director.Put(pl, OnGround(l1.x, l1.z));
                yield return Wait(0.6f);
                bool up1 = pl.TryMount(W1);
                while (pl.MountAnim < 1f) yield return null;
                Vector3 a1 = W1.transform.position;
                for (float t = 0f; t < 3f; t += Time.deltaTime) { pl.Move(W1.Forward); yield return null; }
                Log($"one-horse cart: up={up1} driving={pl.Mounted == W1 && !pl.Pillion} moved {(W1.transform.position - a1).magnitude:0.0} m at {pl.RideSpeedNow:0.0} m/s");
                yield return View("r_carro_1caballo", pl.transform.position + W1.Right * 5.5f + Vector3.up * 1.8f, pl.transform.position);
                pl.Dismount();
                yield return Wait(1.2f);
            }
            // the carters on their carts, and a raid from a camp beaten off
            var CR = Chapter1Carts.Instance;
            if (CR != null)
            {
                Log($"carters: {CR.Carts.FindAll(c => c.Driver != null && c.Driver.OnBench).Count} on the benches of {CR.Carts.Count} carts ({string.Join(", ", CR.Carts.ConvertAll(c => c.Road))})");
                // a horse left in the road before a cart: it steps aside, the cart keeps to the ground
                {
                    var sc = CR.Carts.Find(c => c.Road == "camino-central");
                    var hr = HorseRide.All.Find(h => h != null && !h.Wagon && h.Rider == null);
                    if (sc != null && hr != null)
                    {
                        Vector3 w0 = Chapter1Carts.Where(sc, Chapter1.Clock);
                        Chapter1Director.Put(pl, new Vector3(w0.x + 25f, Chapter1Land.HeightAt(w0.x + 25f, w0.z) + 0.4f, w0.z));
                        yield return Wait(1.5f);
                        Vector3 fw = sc.Root.forward; fw.y = 0f; fw.Normalize();
                        Vector3 hp = sc.Root.position + fw * 7f; hp.y = Chapter1Land.HeightAt(hp.x, hp.z);
                        hr.transform.position = hp;
                        float top = 0f; int m0 = CR.HorsesMoved;
                        for (float t = 0f; t < 6f; t += Time.deltaTime) { float g = Chapter1Land.HeightAt(sc.Root.position.x, sc.Root.position.z); top = Mathf.Max(top, sc.Root.position.y - g); yield return null; }
                        Vector3 rel = hr.transform.position - sc.Root.position; rel.y = 0f;
                        Log($"cart and a horse in the road: the horse moved {(hr.transform.position - hp).magnitude:0.0} m aside (steps {CR.HorsesMoved - m0}), the cart rose at most {top:0.00} m over the ground (expected about 0), now {Mathf.Abs(Vector3.Dot(rel, Vector3.Cross(Vector3.up, fw))):0.0} m off its line");
                    }
                }
                // someone before the horses: the cart stops, and goes on once the way is clear
                {
                    var sc = CR.Carts.Find(c => c.Road == "camino-central");
                    if (sc != null)
                    {
                        Chapter1Director.Put(pl, Chapter1Carts.Where(sc, Chapter1.Clock) + new Vector3(30f, 0f, 0f) + Vector3.up * (Chapter1Land.HeightAt(Chapter1Carts.Where(sc, Chapter1.Clock).x + 30f, Chapter1Carts.Where(sc, Chapter1.Clock).z) + 0.4f));
                        yield return Wait(2f);
                        Vector3 fw = sc.Root.forward; fw.y = 0f; fw.Normalize();
                        Vector3 spot = sc.Root.position + fw * 7f; spot.y = Chapter1Land.HeightAt(spot.x, spot.z) + 0.4f;
                        Chapter1Director.Put(pl, spot);
                        yield return Wait(1f);
                        Vector3 p0 = sc.Root.position; int s0 = sc.Stops;
                        yield return Wait(3f);
                        Log($"cart in the way: stopped={sc.Blocked} stops {sc.Stops - s0} (expected 1), it moved {Vector3.Distance(p0, sc.Root.position):0.0} m in 3 s (expected about 0), the player {Vector3.Distance(pl.transform.position, sc.Root.position):0.0} m from it");
                        yield return View("r_carro_frenado", pl.transform.position + Vector3.Cross(Vector3.up, fw) * 7f + Vector3.up * 3f, sc.Root.position + fw * 3f);
                        Vector3 off = sc.Root.position + Vector3.Cross(Vector3.up, fw) * 9f; off.y = Chapter1Land.HeightAt(off.x, off.z) + 0.4f;
                        Chapter1Director.Put(pl, off);
                        yield return Wait(1f);
                        p0 = sc.Root.position;
                        yield return Wait(3f);
                        Log($"cart, the way clear: stopped={sc.Blocked} it moved {Vector3.Distance(p0, sc.Root.position):0.0} m in 3 s (expected some 4)");
                    }
                }
                var pt = CR.Carts.Find(c => c.Road == "puerto-tebas");
                if (pt != null)
                {
                    Vector3 w0 = Chapter1Carts.Where(pt, Chapter1.Clock - 0.25f);
                    Chapter1Director.Put(pl, OnGround(w0.x, w0.z));
                    yield return Wait(1.5f);
                    yield return View("r_carretero", pt.Root.position + pt.Root.right * -5f + pt.Root.forward * 1f + Vector3.up * 2f, pt.Root.position + pt.Root.forward * -0.6f + Vector3.up * 1.6f);
                }
                var mc = CR.Carts.Find(c => c.Road == "montaña");
                if (mc != null)
                {
                    Vector3 w = Chapter1Carts.Where(mc, Chapter1.Clock);
                    string camp = null; float bd = 1e9f;
                    foreach (var id in new[] { "pcamp1", "pcamp2", "pcamp3", "pcamp4", "pcamp5", "bcamp1", "bcamp2" })
                        if (Chapter1Places.Marks.TryGetValue(id, out var cm)) { float d = new Vector2(cm.x - w.x, cm.z - w.z).magnitude; if (d < bd) { bd = d; camp = id; } }
                    Chapter1Director.Put(pl, OnGround(w.x + 30f, w.z + 30f));
                    yield return Wait(1.5f);
                    bool raided = CR.ForceRaid(mc, camp);
                    float d0 = mc.Delay;
                    float lowHp = 1e9f;
                    for (float t = 0f; t < 25f; t += Time.deltaTime) { if (mc.Driver != null) lowHp = Mathf.Min(lowHp, mc.Driver.Health.Current); yield return null; }
                    Log($"raid from {camp} ({bd:0} m from the cart): started={raided}, raiders {mc.Raid?.Foes.Count} awake={mc.Raid?.Awake}, carter down={mc.DriverDown} his health fell to {lowHp:0} (the raiders reached him), robbed={mc.Robbed > 0}, cart still={mc.Speed < 0.3f}");
                    if (mc.Raid != null && mc.Raid.Foes.Count > 0)
                    {
                        var r0 = mc.Raid.Foes[0];
                        yield return View("r_asalto", r0.transform.position + Vector3.up * 3f + (r0.transform.position - mc.Root.position).normalized * 6f + Vector3.Cross(Vector3.up, (r0.transform.position - mc.Root.position).normalized) * 6f, mc.Root.position + Vector3.up);
                        foreach (var f in mc.Raid.Foes) if (f != null && f.IsAlive) f.Health.TakeDamage(99999f); // beaten off
                    }
                    yield return Wait(5f);
                    Vector3 p1 = mc.Root.position;
                    yield return Wait(3f);
                    Log($"raid over: saved {mc.Saved} robbed {mc.Robbed}, carter back on his bench={mc.Driver != null && mc.Driver.OnBench}, the cart goes on={(mc.Root.position - p1).magnitude > 2f} ({(mc.Root.position - p1).magnitude:0.0} m in 3 s), it stood {(mc.Delay - d0) * 60f:0} game minutes");
                }
            }
            // the camp's wagon: up on the bench with E (as on a horse), driven, then down; its horses stand in the way
            var W = Chapter1Carts.Instance != null ? Chapter1Carts.Instance.CampWagon : null;
            if (W != null)
            {
                Vector3 side = W.Right;
                Log($"day: {24f * 60f / Chapter1.MinutesPerSecond / 60f:0} minutes of play for 24 hours (expected 30)");
                // from its right side: the companion's seat (nobody drives)
                Vector3 rightOf = W.transform.position + W.Forward * -0.58f + side * 1.5f;
                Chapter1Director.Put(pl, OnGround(rightOf.x, rightOf.z));
                yield return Wait(0.6f);
                bool upR = pl.TryMount(W);
                while (pl.MountAnim < 1f) yield return null;
                yield return Wait(0.3f);
                Vector3 secondSeat = W.transform.position + W.Forward * W.SecondSeat.y + W.Right * W.SecondSeat.x;
                Log($"wagon: from the right: up={upR} companion={pl.Pillion && W.Passenger == pl} driver={W.Rider != null} (expected True True False), {new Vector2(pl.transform.position.x - secondSeat.x, pl.transform.position.z - secondSeat.z).magnitude:0.00} m from the right seat");
                yield return View("r_carro_acompanante", W.transform.position + side * 5.5f + W.Forward * -0.5f + Vector3.up * 1.6f, pl.transform.position);
                pl.Dismount();
                yield return Wait(1.2f);
                Vector3 beside = W.transform.position + W.Forward * -0.58f - side * 1.5f;
                Chapter1Director.Put(pl, OnGround(beside.x, beside.z));
                yield return Wait(0.6f);
                var pc = pl.GetComponent<PlayerController>();
                var near = HorseRide.NearestFor(pl, pl.transform.position, 2.6f);
                bool up = pl.TryMount(W);
                while (pl.MountAnim < 1f) yield return null;
                yield return Wait(0.3f);
                float seatErr = (pl.transform.position - W.SeatFor(pl.RideLift)).magnitude;
                Log($"wagon: E finds it={near == W} up on the bench={up} mounted={pl.Mounted == W} seat off by {seatErr:0.00} m, the wagon's blocks off while driven={System.Array.TrueForAll(W.Blockers, c => !c.enabled)}");
                yield return View("r_carro_conducir_quieto", W.transform.position + side * 5.5f + W.Forward * -0.5f + Vector3.up * 1.6f, pl.transform.position);
                Vector3 a = W.transform.position;
                Vector3 go = -W.Forward; // round and into the camp, where there is room (towards the gate it meets the tower)
                for (float t = 0f; t < 4f; t += Time.deltaTime) { pl.Move(go); yield return null; }
                float sp = pl.RideSpeedNow;
                yield return View("r_carro_conducir", pl.transform.position + W.Right * 5.5f + Vector3.up * 1.8f, pl.transform.position);
                pl.Spur = true;
                for (float t = 0f; t < 2.5f; t += Time.deltaTime) { pl.Move(go); yield return null; }
                float sp2 = pl.RideSpeedNow;
                pl.Spur = false;
                for (float t = 0f; t < 2f; t += Time.deltaTime) { pl.Move(Vector3.zero); yield return null; }
                Log($"wagon: driven {(W.transform.position - a).magnitude:0.0} m, {sp:0.0} m/s at a trot and {sp2:0.0} flat out (expected about {Fighter.GallopSpeed * W.TopSpeedMul:0.0} and {Fighter.SpurSpeed * W.TopSpeedMul:0.0}, slower than a horse), hoofbeats heard {Gladiator.Audio.AudioManager.Hoofbeats}");
                pl.Dismount();
                yield return Wait(1.2f);
                Log($"wagon: down={pl.Mounted == null} state {pl.State}, {(pl.transform.position - W.transform.position).magnitude:0.0} m from it, its blocks on again={System.Array.TrueForAll(W.Blockers, c => c.enabled)}");
                // walking into one of its horses
                Vector3 horse = W.transform.position + W.Forward * 2.3f - W.Right * 0.65f;
                Chapter1Director.Put(pl, OnGround(horse.x - W.Right.x * 3f, horse.z - W.Right.z * 3f));
                yield return Wait(0.5f);
                for (float t = 0f; t < 2.5f; t += Time.deltaTime) { pl.Move(W.Right); yield return null; }
                pl.Move(Vector3.zero);
                float across = Vector3.Dot(pl.transform.position - horse, W.Right);
                Log($"wagon: walking into a horse of its team the man stopped {-across:0.00} m short of its middle (expected about 0.5-0.7: not through it)");
            }
            // the hooves: their own rhythm, not a man's steps
            {
                var h = HorseRide.Nearest(Chapter1Places.Spot("camp"), 90f, 1e6f);
                var road = Chapter1Places.Spot("camp") + new Vector3(0f, 0f, -45f);
                h.transform.SetPositionAndRotation(OnGround(road.x, road.z, 0f), Quaternion.LookRotation(Vector3.forward));
                Chapter1Director.Put(pl, OnGround(road.x - 1.3f, road.z));
                yield return Wait(0.5f);
                pl.TryMount(h);
                while (pl.MountAnim < 1f) yield return null;
                foreach (bool spur in new[] { false, true })
                {
                    pl.Spur = spur;
                    for (float t = 0f; t < 2f; t += Time.deltaTime) { pl.Move(Vector3.back); yield return null; }
                    int b0 = Gladiator.Audio.AudioManager.Hoofbeats; float t0b = Time.time;
                    for (float t = 0f; t < 3f; t += Time.deltaTime) { pl.Move(Vector3.back); yield return null; }
                    Log($"hooves: {(spur ? "flat out" : "at a gallop")} {pl.RideSpeedNow:0.0} m/s: {(Gladiator.Audio.AudioManager.Hoofbeats - b0) / (Time.time - t0b):0.0} beats a second (expected 4-7; the man's steps were 10-14)");
                }
                pl.Spur = false;
                pl.Dismount();
                yield return Wait(1f);
            }
            pl.Health.SetMax(100f, true);
            Log($"kit: at the start potions {Supplies.Potions} bandages {Supplies.Bandages} (expected 1 and 2)");
            pl.Health.TakeDamage(70f);
            float h0 = pl.Health.Current;
            string said = Supplies.DrinkPotion(pl);
            Log($"kit: potion: {h0:0} -> {pl.Health.Current:0} (expected +50) '{said}'");
            float h1 = pl.Health.Current;
            said = Supplies.PutBandage(pl);
            float t0 = Time.time; float mid = 0f;
            while (Supplies.BandageLeft > 0f && Time.time - t0 < 12f) { Supplies.Tick(pl, Time.deltaTime); if (mid == 0f && Time.time - t0 > 4f) mid = pl.Health.Current; yield return null; }
            Log($"kit: bandage: {h1:0} -> {mid:0} after 4 s -> {pl.Health.Current:0} after {Time.time - t0:0.0} s (expected +40 over 8 s, about +20 at 4 s) '{said}'; left potions {Supplies.Potions} bandages {Supplies.Bandages} (expected 0 and 1)");
            {
                int pots = Supplies.Potions, bands = Supplies.Bandages, n = 2000;
                var rng = new System.Random(5);
                for (int i = 0; i < n; i++) Supplies.FromChest(rng);
                Log($"kit: {n} chests: potions {(Supplies.Potions - pots) * 100f / n:0.0}% bandages {(Supplies.Bandages - bands) * 100f / n:0.0}% (expected about 10% and 25%)");
                Supplies.Set(pots, bands);
            }
            pl.Health.SetMax(6000f, true);
            var F = Chapter1Foes.Instance;
            var M = Chapter1Places.Marks;
            // the new camps of the mountain road
            foreach (var id in new[] { "bcamp1", "pcamp4", "bcamp2", "pcamp5" })
            {
                if (!M.TryGetValue(id, out var c)) { Log($"camp {id}: FAIL no mark"); continue; }
                Chapter1Director.Put(pl, OnGround(c.x + 40f, c.z + 30f));
                yield return Wait(3f);
                int men = 0; foreach (var g in F.Groups) if (g.Id == id) men = g.Foes.Count;
                float slope = Mathf.Abs(Chapter1Land.HeightAt(c.x + 8f, c.z) - Chapter1Land.HeightAt(c.x - 8f, c.z)) + Mathf.Abs(Chapter1Land.HeightAt(c.x, c.z + 8f) - Chapter1Land.HeightAt(c.x, c.z - 8f));
                Log($"camp {id}: {men} men (expected 3 or 4) at {c}, ground rise across 16 m {slope:0.0} m, chest={Chapter1Places.Things.Exists(t => t.Where == id && t.Kind == "chest")}");
                yield return View("r_" + id, OnGround(c.x + 13f, c.z + 11f, 6f), c + Vector3.up);
            }
            // a patrol: it walks its road while nobody is near
            foreach (var d in Chapter1Foes.PatrolDefs)
            {
                if (!M.TryGetValue(d.Id, out var s)) { Log($"patrol {d.Id}: FAIL no mark"); continue; }
                Chapter1Director.Put(pl, OnGround(s.x + 45f, s.z + 45f));
                yield return Wait(2f);
                Chapter1Foes.Patrol pt = null; foreach (var p in F.Patrols) if (p.Def.Id == d.Id) pt = p;
                if (pt == null) { Log($"patrol {d.Id}: FAIL not there"); continue; }
                Fighter lead = pt.G.Foes.Find(f => f != null && f.IsAlive);
                Vector3 a = lead.transform.position;
                yield return Wait(12f);
                float spread = 0f; foreach (var f in pt.G.Foes) if (f != null) spread = Mathf.Max(spread, (f.transform.position - lead.transform.position).magnitude);
                Log($"patrol {d.Id}: {pt.G.Foes.Count} men (expected {d.Men}), the lead walked {(lead.transform.position - a).magnitude:0.0} m in 12 s (expected about 15-25), towards point {pt.I}, file {spread:0.0} m long, awake={pt.G.Awake}");
                if (d.Id == "patrol1") yield return View("r_patrulla", lead.transform.position + lead.transform.right * 9f + lead.transform.forward * 6f + Vector3.up * 3f, lead.transform.position + Vector3.up);
            }
            // the carts
            var C = Chapter1Carts.Instance;
            Log($"carts: {(C != null ? C.Carts.Count : 0)} (expected 4)");
            if (C != null)
                foreach (var c in C.Carts)
                {
                    Vector3 now = Chapter1Carts.Where(c, Chapter1.Clock + 0.05f);
                    Vector3 behind = Chapter1Carts.Where(c, Chapter1.Clock - 0.25f); // on the road, some way behind it
                    if ((behind - now).magnitude < 5f) behind = Chapter1Carts.Where(c, Chapter1.Clock + 0.3f);
                    Chapter1Director.Put(pl, OnGround(behind.x, behind.z));
                    yield return Wait(1f);
                    Vector3 a = c.Root.position; float clockA = Chapter1.Clock;
                    yield return Wait(5f);
                    Vector3 b = c.Root.position;
                    float ground = b.y - Chapter1Land.HeightAt(b.x, b.z);
                    Log($"cart on '{c.Road}': {c.Horses.Count} horses, moved {(new Vector2(b.x - a.x, b.z - a.z)).magnitude:0.0} m in 5 s (expected about 11), {ground:0.00} m over the land, along {Chapter1Carts.Along(c, Chapter1.Clock):0}/{c.Length:0} m, mountable={HorseRide.Nearest(b, 6f) != null} (expected False); player {(new Vector2(pl.transform.position.x - b.x, pl.transform.position.z - b.z)).magnitude:0} m from it, clock {clockA:0.000} -> {Chapter1.Clock:0.000} shown={c.Root.gameObject.activeSelf} speed {c.Speed:0.0}");
                    if (c.Road == "center" || c.Road == "east")
                        yield return View("r_carro_" + c.Road, b + c.Root.right * 8f + c.Root.forward * 4f + Vector3.up * 3f, b + Vector3.up);
                }
        }

        /// <summary>A picture of <paramref name="h"/> from its side, the game stopped for it.</summary>
        IEnumerator Side(string name, HorseRide h, float dist)
        {
            Vector3 c = h.transform.position + Vector3.up * 1.3f;
            Vector3 at = c + Vector3.Cross(Vector3.up, h.Forward) * dist + h.Forward * (dist * 0.35f) + Vector3.up * 1.2f;
            float ts = Time.timeScale;
            Time.timeScale = 0f;
            cam.enabled = false;
            cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(c - at));
            yield return Shot(name);
            cam.enabled = true;
            Time.timeScale = ts;
        }

        /// <summary>"-ch1horse": on horseback on a slope (the rider stays over the saddle uphill and down), getting on
        /// and off (pictures halfway), the spur, the reins, leaping off at a gallop into a roll; and the fishermen's
        /// homes (the coliseum town's houses): in at a door, the roof hidden.</summary>
        IEnumerator HorseRun()
        {
            float hpWas = pl.Health.Max; pl.Health.SetMax(6000f, true);
            var camp = Chapter1Places.Spot("camp");
            var h = HorseRide.Nearest(camp, 90f, 1e6f);
            if (h == null) { Log("horse: FAIL no horse"); yield break; }
            // a slope: rising 4 to 7 m over 20 m, nothing in the way
            Vector3 foot = Vector3.zero, upDir = Vector3.zero; bool found = false;
            for (int r = 40; r < 900 && !found; r += 20)
                for (int a = 0; a < 24 && !found; a++)
                {
                    float ang = a * 15f * Mathf.Deg2Rad;
                    Vector3 p = camp + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * r;
                    for (int dd = 0; dd < 8 && !found; dd++)
                    {
                        Vector3 dir = Quaternion.Euler(0f, dd * 45f, 0f) * Vector3.forward;
                        float y0 = Chapter1Land.HeightAt(p.x, p.z), y1 = Chapter1Land.HeightAt(p.x + dir.x * 20f, p.z + dir.z * 20f), ym = Chapter1Land.HeightAt(p.x + dir.x * 10f, p.z + dir.z * 10f);
                        if (y0 < 2f || y1 - y0 < 4f || y1 - y0 > 7f || Mathf.Abs(ym - (y0 + y1) * 0.5f) > 1f) continue;
                        if (Physics.CheckCapsule(OnGround(p.x, p.z, 1f), OnGround(p.x + dir.x * 20f, p.z + dir.z * 20f, 1.6f), 1.2f, Ragdoll.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                        foot = p; upDir = dir; found = true;
                    }
                }
            Log($"horse: a slope found={found} at {foot} rising {(found ? Chapter1Land.HeightAt(foot.x + upDir.x * 20f, foot.z + upDir.z * 20f) - Chapter1Land.HeightAt(foot.x, foot.z) : 0f):0.0} m over 20 m");
            if (!found) { foot = camp + new Vector3(0f, 0f, -40f); upDir = Vector3.forward; }
            // the horse at the foot, the rider beside it on its left
            h.transform.SetPositionAndRotation(OnGround(foot.x, foot.z, 0f), Quaternion.LookRotation(-upDir));
            Vector3 left = -Vector3.Cross(Vector3.up, upDir);
            Chapter1Director.Put(pl, OnGround(foot.x + left.x * 1.3f, foot.z + left.z * 1.3f));
            pl.SetSheathed(true, true);
            yield return Wait(1f);
            cam.SnapToTarget();
            bool up = pl.TryMount(h);
            Log($"horse: mounted={up} from side {pl.MountSide} (expected -1: its left)");
            foreach (var at in new[] { 0.15f, 0.5f, 0.8f })
            {
                while (pl.MountAnim < at) yield return null;
                Time.timeScale = 0f; yield return Shot("h01_subir_" + (int)(at * 100)); Time.timeScale = 1f;
            }
            while (pl.MountAnim < 1f) yield return null;
            // how far the rider's hips are from over the saddle, along the horse (the rider in its neck: the bug)
            var poser = pl.GetComponentInChildren<Gladiator.Character.HumanoidPoser>();
            var rig = pl.GetComponentInChildren<Gladiator.Character.HumanoidRig>();
            float Off()
            {
                Vector3 hips = rig.Bones[Gladiator.Character.SomaSkeleton.Hips].position;
                Vector3 saddle = h.transform.position + h.transform.up * h.SaddleY;
                Vector3 fw = h.Forward;
                return Vector3.Dot(hips - saddle, fw);
            }
            float flat = Off();
            float upMax = 0f, downMax = 0f, tilt = 0f;
            for (float t = 0f; t < 3f; t += Time.deltaTime) { pl.Move(upDir); upMax = Mathf.Max(upMax, Mathf.Abs(Off() - flat)); tilt = Mathf.Max(tilt, Mathf.Abs(Mathf.DeltaAngle(0f, h.transform.eulerAngles.x))); yield return null; }
            pl.Move(Vector3.zero);
            cam.SnapToTarget(); yield return Shot("h02_cuesta_arriba");
            for (float t = 0f; t < 2.5f; t += Time.deltaTime) { pl.Move(-upDir); yield return null; }
            for (float t = 0f; t < 2f; t += Time.deltaTime) { pl.Move(-upDir); downMax = Mathf.Max(downMax, Mathf.Abs(Off() - flat)); yield return null; }
            cam.SnapToTarget(); yield return Shot("h03_cuesta_abajo");
            pl.Move(Vector3.zero);
            Log($"horse: rider over the saddle: flat {flat:0.00} m, off by up to {upMax:0.00} m uphill and {downMax:0.00} m downhill (expected < 0.15), the horse leaned up to {tilt:0} deg");
            yield return Wait(1.5f);
            // on flat ground: the gallop, then the spur
            var road = camp + new Vector3(0f, 0f, -45f);
            pl.Dismount(); yield return Wait(0.8f);
            h.transform.SetPositionAndRotation(OnGround(road.x, road.z, 0f), Quaternion.LookRotation(Vector3.forward));
            Chapter1Director.Put(pl, OnGround(road.x - 1.3f, road.z));
            yield return Wait(0.5f);
            pl.TryMount(h);
            while (pl.MountAnim < 1f) yield return null;
            Vector3 runDir = Vector3.back;
            pl.Spur = false;
            for (float t = 0f; t < 3f; t += Time.deltaTime) { pl.Move(runDir); yield return null; }
            float gallop = pl.RideSpeedNow;
            cam.SnapToTarget(); yield return Shot("h04_galope_riendas");
            pl.Spur = true;
            for (float t = 0f; t < 2.5f; t += Time.deltaTime) { pl.Move(runDir); yield return null; }
            float spur = pl.RideSpeedNow;
            cam.SnapToTarget(); yield return Shot("h05_galope_tendido");
            Log($"horse: gallop {gallop:0.0} m/s, spurred {spur:0.0} m/s (expected {Fighter.GallopSpeed:0.0} and {Fighter.SpurSpeed:0.0})");
            pl.Spur = false;
            // armed: the spur does nothing
            pl.SetSheathed(false, true); yield return Wait(0.3f);
            // (the player's controller decides that; here: the weapon drawn, the prompt says no spur)
            pl.SetSheathed(true, true);
            // leaping off at a gallop
            Vector3 before = pl.transform.position;
            pl.LeapOff();
            Log($"horse: leapt off: mounted={pl.Mounted != null} (expected False) state {pl.State} (expected Dodge)");
            yield return Wait(0.12f); cam.SnapToTarget(); Time.timeScale = 0f; yield return Shot("h06_saltar_rodando_a"); Time.timeScale = 1f;
            yield return Wait(0.25f); cam.SnapToTarget(); Time.timeScale = 0f; yield return Shot("h07_saltar_rodando_b"); Time.timeScale = 1f;
            yield return Wait(1.5f);
            Log($"horse: after the roll: state {pl.State} alive={pl.IsAlive} grounded={pl.IsGrounded} {(pl.transform.position - before).magnitude:0.0} m from where he leapt, {pl.transform.position.y - Chapter1Land.HeightAt(pl.transform.position.x, pl.transform.position.z):0.00} m over the ground");
            // getting down slowly
            var h2 = HorseRide.Nearest(pl.transform.position, 30f);
            if (h2 != null)
            {
                Chapter1Director.Put(pl, h2.transform.position - Vector3.Cross(Vector3.up, h2.Forward) * 1.3f + Vector3.up * 0.3f);
                yield return Wait(0.6f);
                pl.TryMount(h2);
                while (pl.MountAnim < 1f) yield return null;
                yield return Wait(0.3f);
                pl.Dismount();
                foreach (var at in new[] { 0.2f, 0.55f })
                {
                    while (pl.DismountAnim < at) yield return null;
                    cam.SnapToTarget(); Time.timeScale = 0f; yield return Shot("h08_bajar_" + (int)(at * 100)); Time.timeScale = 1f;
                }
                yield return Wait(1f);
                Log($"horse: got down: mounted={pl.Mounted != null} state {pl.State} {(pl.transform.position - h2.transform.position).magnitude:0.0} m from the horse");
            }
            // the fishermen's homes
            {
                var homes = Chapter1Places.PortHomes;
                int ground = 0, two = 0; foreach (var hm in homes) { if (hm.Floor == 0) ground++; else two++; }
                Log($"port homes: {homes.Count} storeys, {ground} houses, {two} upper floors; doors {Chapter1Places.PortDoors.FindAll(d => d != null).Count}");
                var po = Chapter1Places.Spot("port");
                yield return View("h09_puerto_casas", po + new Vector3(-10f, 22f, -40f), po + new Vector3(-20f, 0f, 8f));
                Gladiator.Town.HouseInterior pick = null;
                foreach (var hm in homes) if (hm.Floor == 0 && hm.Lot != null && hm.Lot.Large) { pick = hm; break; }
                if (pick == null) foreach (var hm in homes) if (hm.Floor == 0) { pick = hm; break; }
                if (pick != null && pick.Door != null)
                {
                    Vector3 dc = pick.Door.Center, outw = pick.Lot.Front;
                    Chapter1Director.Put(pl, dc + outw * 3f + Vector3.up * 0.4f);
                    yield return Wait(1f);
                    yield return Walk(dc - outw * 2.5f, 6f, 0.5f);
                    yield return Wait(0.6f);
                    var T = Chapter1Things.Instance;
                    Log($"port homes: walked in={walked} door open={pick.Door.IsOpen} inside={pick.Contains(pl.transform.position)} room {pick.RoomAt(pl.transform.position)} roof hidden={(pick.Upper != null && !pick.Upper.activeSelf)} large={pick.Lot.Large} rooms {pick.Rooms.Count} furniture {pick.Furniture.Count}");
                    cam.SnapToTarget(); yield return Shot("h10_casa_dentro");
                    yield return View("h11_casa_desde_arriba", pick.transform.position + Vector3.up * 9f - outw * 2f, pick.transform.position);
                }
                Gladiator.Town.HouseInterior up2 = null;
                foreach (var hm in homes) if (hm.Floor == 1) { up2 = hm; break; }
                if (up2 != null)
                {
                    Chapter1Director.Put(pl, up2.StairBottom + Vector3.up * 0.3f);
                    yield return Wait(0.8f);
                    yield return Walk(up2.StairTop, 8f, 0.5f);
                    yield return Wait(0.3f);
                    if (up2.Door != null) yield return Walk(up2.Door.Center - (up2.Door.Center - up2.StairTop).normalized * -1.5f, 4f, 0.5f);
                    yield return Wait(0.6f);
                    Log($"port homes: up the outside stair: at the top={walked} {pl.transform.position.y - up2.Lot.Center.y:0.0} m over the ground floor (expected about 3.1), inside upstairs={up2.Contains(pl.transform.position)}");
                    cam.SnapToTarget(); yield return Shot("h12_casa_piso_alto");
                }
            }
            pl.Health.SetMax(hpWas, true);
        }

        /// <summary>"-ch1probe": the fixes of the 30th of November: into the wolves' cave from every side, up the
        /// watchtower's L-shaped stairs, the ghosts' arms left to pick up, no horse mounted through the ground from the
        /// fort under the ruins, the horses about the land, the enemies on the compass and the conversation menu.</summary>
        IEnumerator ProbeRun()
        {
            var M = Chapter1Places.Marks; var T = Chapter1Things.Instance; var Q = Chapter1Quests.Instance; var F = Chapter1Foes.Instance;
            float hpWas = pl.Health.Max; pl.Health.SetMax(6000f, true);
            // ---- the horses
            {
                var sb = new System.Text.StringBuilder();
                foreach (var h in HorseRide.All) { if (h == null) continue; string best = "?"; float bd = 1e9f; foreach (var p in Chapter1Gen.Places) { var s = Chapter1Places.Spot(p.Id); float d = new Vector2(s.x - h.transform.position.x, s.z - h.transform.position.z).magnitude; if (d < bd) { bd = d; best = p.Id; } } sb.Append($" {best}({bd:0}m)"); }
                Log($"probe: horses {HorseRide.All.Count} (expected 4 in the camp and 7 about):{sb}");
                var camp = Chapter1Places.Spot("camp");
                yield return View("p01_caballos_entrada", camp + new Vector3(-2f, 4f, -50f), camp + new Vector3(10f, 1f, -30f));
            }
            // ---- the cave: from straight in front, and from either side
            {
                Vector3 door = M["cave_door"], o = M["cave_out"];
                Vector3 fw = door - o; fw.y = 0f; fw.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, fw);
                int k = 0;
                foreach (var from in new[] { o - fw * 10f, o - fw * 6f + side * 9f, o - fw * 6f - side * 9f, o - fw * 25f })
                {
                    Chapter1Director.Put(pl, OnGround(from.x, from.z));
                    yield return Wait(1f);
                    if (k == 0) { cam.SnapToTarget(); yield return Shot("p02_cueva_acercandose"); }
                    yield return Walk(door + fw * 2f + side * (k == 1 ? 2.3f : k == 2 ? -2.3f : 0f), 12f, 0.4f);
                    yield return Wait(1.8f);
                    Log($"probe: cave from approach {k}: inside={Chapter1Foes.Inside ?? "out"} (expected cave), stopped {(new Vector3(pl.transform.position.x - door.x, 0f, pl.transform.position.z - door.z)).magnitude:0.0} m from the door at height {pl.transform.position.y - door.y:0.0}");
                    if (Chapter1Foes.Inside == null) { cam.SnapToTarget(); yield return Shot("p03_cueva_trabado_" + k); }
                    else
                    {
                        Chapter1Director.Put(pl, M["cave_in"] + Vector3.up * 0.2f);
                        yield return Wait(0.6f);
                        yield return Walk(M["cave_exit"], 5f, 0.3f);
                        yield return Wait(2f);
                    }
                    k++;
                }
            }
            // ---- the watchtower: up the four L-shaped stairs, walking
            {
                Vector3 c1 = M["tower1"]; float b1 = M["tower1_floor"].y - 0.2f, H = Chapter1Places.TowerH, A = Chapter1Places.TowerA;
                Chapter1Director.Put(pl, OnGround(c1.x, c1.z - A - 5f));
                yield return Wait(1f);
                yield return Walk(new Vector3(c1.x - 0.3f, 0f, c1.z - 2.5f), 6f, 0.6f);
                yield return Walk(new Vector3(c1.x - 3.3f, 0f, c1.z - 2.6f), 5f, 0.5f);
                for (int k = 0; k < 4; k++)
                {
                    var R = Quaternion.Euler(0f, 180f * k, 0f);
                    Vector3 landing = R * new Vector3(-3.3f, 0f, 3.2f), off = R * new Vector3(2.2f, 0f, 3.3f), next = R * new Vector3(3.3f, 0f, 2.4f);
                    yield return Walk(new Vector3(c1.x + landing.x, 0f, c1.z + landing.z), 7f, 0.45f);
                    Log($"probe: tower stair {k + 1}: landing={walked} height {pl.transform.position.y - b1:0.0} (expected {(k + 0.5f) * H:0.0})");
                    yield return Walk(new Vector3(c1.x + off.x, 0f, c1.z + off.z), 7f, 0.45f);
                    yield return Wait(0.3f);
                    Log($"probe: tower stair {k + 1}: off onto the floor={walked} height {pl.transform.position.y - b1:0.0} (expected {(k + 1) * H:0.0})");
                    cam.SnapToTarget(); yield return Shot("p04_torre_piso" + (k + 1));
                    if (k < 3) yield return Walk(new Vector3(c1.x + next.x, 0f, c1.z + next.z), 5f, 0.45f);
                }
                // and down again
                for (int k = 3; k >= 0; k--)
                {
                    var R = Quaternion.Euler(0f, 180f * k, 0f);
                    Vector3 landing = R * new Vector3(-3.3f, 0f, 3.2f), off = R * new Vector3(2.2f, 0f, 3.3f), foot = R * new Vector3(-3.3f, 0f, -2.6f);
                    yield return Walk(new Vector3(c1.x + off.x, 0f, c1.z + off.z), 5f, 0.45f);
                    yield return Walk(new Vector3(c1.x + landing.x, 0f, c1.z + landing.z), 7f, 0.45f);
                    yield return Walk(new Vector3(c1.x + foot.x, 0f, c1.z + foot.z), 7f, 0.45f);
                    Log($"probe: tower down stair {k + 1}: at its foot={walked} height {pl.transform.position.y - b1:0.0} (expected {k * H:0.0})");
                }
                yield return View("p05_torre_corte", new Vector3(c1.x + 1.5f, b1 + 2f * H + 1.6f, c1.z - 3.6f), new Vector3(c1.x - 2f, b1 + H, c1.z + 2f));
            }
            // ---- the ruins: a ghost falls, its arms stay to be picked up
            {
                Vector3 ru = M["ruins"];
                Chapter1Director.Put(pl, OnGround(ru.x, ru.z - 6f));
                yield return Wait(2.5f);
                Chapter1Foes.Group g = null; foreach (var gr in F.Groups) if (gr.Id.StartsWith("ghost") && gr.Foes.Count > 0 && gr.Foes[0] != null && gr.Foes[0].IsAlive) { g = gr; break; }
                if (g == null) Log("probe: ruins: FAIL no ghost");
                else
                {
                    var gh = g.Foes[0];
                    var held = gh.CurrentWeapon;
                    Chapter1Director.Put(pl, gh.transform.position + Vector3.back * 2.5f + Vector3.up * 0.3f);
                    yield return Wait(0.5f);
                    Down(g);
                    yield return Wait(3.5f);
                    bool there = held != null && held.gameObject != null && held.gameObject.activeInHierarchy;
                    Log($"probe: ruins: the ghost's {(held != null ? held.Stats.Name : "nothing")} still there={there} on the ground={(there && held.OnGround)} (expected True)");
                    if (there)
                    {
                        Chapter1Director.Put(pl, held.transform.position + Vector3.right * 0.6f + Vector3.up * 0.3f);
                        yield return Wait(0.8f);
                        bool got = pl.TryPickup(held);
                        yield return Wait(1.5f);
                        Log($"probe: ruins: picked it up={got} in hand={pl.CurrentWeapon?.Stats.Name} after 1.5 s (expected it)");
                    }
                }
            }
            // ---- the fort under the ruins: the horse left above the door is not to be had from below
            {
                var h = HorseRide.Nearest(Chapter1Places.Spot("camp"), 90f, 1e6f);
                Vector3 o = M["crypt_origin"];
                Vector3 below = o + new Vector3(0f, 0.2f, 21f);
                Chapter1Director.Put(pl, below);
                F.SetUnder(below);
                yield return Wait(1f);
                if (h != null) { Vector3 up = OnGround(pl.transform.position.x + 0.8f, pl.transform.position.z); h.transform.position = new Vector3(up.x, up.y - 0.3f, up.z); }
                yield return Wait(0.3f);
                var near = HorseRide.Nearest(pl.transform.position, 2.6f);
                Log($"probe: crypt: a horse {(h != null ? (h.transform.position.y - pl.transform.position.y).ToString("0") : "?")} m above, the one to mount from below={(near != null)} (expected False)");
                Chapter1Director.Put(pl, M["crypt_out"] + Vector3.up * 0.2f);
                F.SetUnder(pl.transform.position);
                yield return Wait(1f);
                if (h != null) { var c = Chapter1Places.Spot("camp"); h.transform.position = OnGround(c.x + 9f, c.z - 20f, 0f); }
            }
            // ---- the port: its Persians as red diamonds on the compass while that is the quest followed
            {
                Q.Set("q_port");
                for (int k = 0; k < 8 && Q.Tracked != "port"; k++) Q.Next();
                Vector3 po = Chapter1Places.Spot("port");
                Chapter1Director.Put(pl, OnGround(po.x - 60f, po.z - 30f));
                yield return Wait(4f);
                Log($"probe: port: following {Q.Tracked} stage {Q.Stage("port")}, enemies on the compass {Q.FoesShown} (expected some)");
                cam.SnapToTarget();
                yield return Shot("p06_brujula_enemigos");
            }
            // ---- the conversation
            {
                Fighter man = null;
                var camp = Chapter1Places.Spot("camp");
                foreach (var f in T.Folk) if (f != null && (f.transform.position - camp).magnitude < 60f && f.DisplayName.Contains("Hoplita")) { man = f; break; }
                if (man == null) foreach (var f in T.Folk) if (f != null) { man = f; break; }
                Chapter1Director.Put(pl, man.transform.position + man.transform.forward * 1.6f + Vector3.up * 0.3f);
                yield return Wait(1f);
                T.OpenTalk(man);
                yield return Wait(0.5f);
                Log($"probe: talk: {Chapter1Things.MenuText}");
                cam.SnapToTarget();
                yield return Shot("p07_dialogo");
                var menu = ChoiceMenu.Instance;
                foreach (var ask in new[] { "¿HAY ALGUN RUMOR", "¿QUE SABES DE LOS BANDIDOS", "¿QUE SABES DE LOS PERSAS", "¿HAY ", "¿COMO VAN" })
                {
                    bool ok = menu.ChooseLabel(ask);
                    yield return Wait(0.4f);
                    Log($"probe: talk: '{ask}' chosen={ok} -> {menu.Said}");
                }
                menu.ChooseLabel("¿DONDE");
                yield return Wait(0.4f);
                Log($"probe: talk: where: {Chapter1Things.MenuText}");
                menu.ChooseLabel("LA CUEVA");
                yield return Wait(0.4f);
                Log($"probe: talk: the cave -> {menu.Said}");
                yield return Shot("p08_dialogo_donde");
                Vector3 p0 = pl.transform.position;
                yield return Wait(1f);
                Log($"probe: talk: the player stands still with the menu open: moved {(pl.transform.position - p0).magnitude:0.00} m");
                menu.ChooseLabel("ADIOS");
                yield return Wait(0.4f);
                Log($"probe: talk: after goodbye menu open={menu.IsOpen} (expected False) talking with={(T.TalkingWith != null)}");
            }
            // ---- the blood: fewer bits now
            {
                Log($"probe: the blood trail bits {Chapter1Places.TrailBits}");
                Vector3 a = OnGround(Chapter1Gen.WorldX(305f), Chapter1Gen.WorldZ(494f)), b = OnGround(Chapter1Gen.WorldX(288f), Chapter1Gen.WorldZ(492f));
                yield return View("p09_rastro_sangre", a + (a - b).normalized * 3f + Vector3.up * 2.2f, Vector3.Lerp(a, b, 0.35f));
                Vector3 c = OnGround(Chapter1Gen.WorldX(240f), Chapter1Gen.WorldZ(467f)), d = OnGround(Chapter1Gen.WorldX(230f), Chapter1Gen.WorldZ(456f));
                yield return View("p10_rastro_lobos", c + (c - d).normalized * 2.5f + Vector3.up * 1.8f, Vector3.Lerp(c, d, 0.4f));
            }
            pl.Health.SetMax(hpWas, true);
        }

        /// <summary>"-ch1death": falls and comes back (E, and raised by a companion), plain and in armour from a chest;
        /// the body must stand as tall as before, the arms where they were.</summary>
        IEnumerator DeathRun()
        {
            var D = Chapter1Director.Instance;
            string Body()
            {
                var rig = pl.GetComponentInChildren<Gladiator.Character.HumanoidRig>();
                if (rig == null) return "no rig";
                var b = rig.Bones; Transform r = pl.transform;
                float Y(int i) => r.InverseTransformPoint(b[i].position).y;
                return $"hips {Y(Gladiator.Character.SomaSkeleton.Hips):0.00} head {Y(Gladiator.Character.SomaSkeleton.Head):0.00} hands {Y(Gladiator.Character.SomaSkeleton.LeftHand):0.00}/{Y(Gladiator.Character.SomaSkeleton.RightHand):0.00} rig scale {rig.transform.lossyScale.y:0.00} under {(rig.transform.parent != null ? rig.transform.parent.name : "nothing")} rigs {pl.GetComponentsInChildren<Gladiator.Character.HumanoidRig>(true).Length} state {pl.State} hug {(pl.Hug != null)}";
            }
            Vector3 at = Chapter1Places.Spot("camp") + new Vector3(30f, 0.3f, -45f);
            for (int round = 0; round < 4; round++)
            {
                bool dressed = round >= 2, raised = round % 2 == 1;
                if (round == 2) Chapter1Loot.Dress(pl, new List<string> { "casco_micenico", "piel_lobo", "pectoral_cuero" });
                Chapter1Director.Put(pl, at);
                yield return Wait(1.5f);
                Log($"death {round} ({(dressed ? "in armour" : "plain")}, {(raised ? "raised" : "E")}): before: {Body()}");
                if (round == 0) { cam.SnapToTarget(); yield return Shot("95_antes"); }
                pl.Health.TakeDamage(pl.Health.Max * 2f);
                yield return Wait(2.5f);
                Log($"death {round}: down={D.Down} {Body()}");
                if (raised) D.DebugRaised(); else D.Respawn();
                yield return Wait(2.5f);
                Log($"death {round}: back: {Body()}");
                cam.SnapToTarget();
                yield return Shot("95_revivir_" + round);
            }
        }

        IEnumerator SaveRun(bool first)
        {
            var Q = Chapter1Quests.Instance; var D = Chapter1Director.Instance; var S = Chapter1Saver.Instance;
            if (Q == null || D == null || S == null) { Log("save: FAIL no saver"); yield break; }
            Vector3 rest = Chapter1Places.Spot("hunters") + new Vector3(3f, 0.3f, 3f);
            if (first)
            {
                Log($"save: first run: loaded={S.Loaded} (expected False) opened chapters {Gladiator.Progression.ChapterSave.Opened} (expected 1)");
                foreach (var fct in new[] { "q_port", "port_free", "port_thanked", "q_trident", "ruins_seen", "crypt_found", "crypt_collapsed" }) Q.Set(fct);
                D.RestSpot = rest;
                // the chests: the lord's, the wolf's, a Persian camp's and one of Leonidas' camp; then again a day later
                Ch1Thing Chest(string where) { foreach (var t in Chapter1Places.Things) if (t.Kind == "chest" && t.Where == where) return t; return null; }
                string worn0 = string.Join(",", Chapter1Loot.Worn(pl));
                foreach (var w in new[] { "ruins_under", "caves_under", "pcamp1", "camp", "bandits", "catacombs" }) Log($"loot: {w}: '{Chapter1Loot.Open(Chest(w), pl)}' weapons put down {Chapter1Loot.LastWeapons.Count}{(Chapter1Loot.LastWeapons.Count > 0 ? " at " + (Chapter1Loot.LastWeapons[0].transform.position - Chest(w).Pos).magnitude.ToString("0.0") + " m from it" : "")}");
                Log($"loot: camp again at once: '{Chapter1Loot.Open(Chest("camp"), pl)}' (expected empty)");
                Log($"loot: worn before [{worn0}] now [{string.Join(",", Chapter1Loot.Worn(pl))}] (expected the Mycenaean helmet, the pelt, the thigh and arm guards) head guard {pl.Armor.Protection(Gladiator.Character.ArmorZone.Head):0.00} drachmas {Chapter1Loot.Drachmas}");
                Chapter1.Day = 2; Chapter1.Hour = 15.5f;
                Log($"loot: a day later: camp '{Chapter1Loot.Open(Chest("camp"), pl)}' (expected filled again) the lord's '{Chapter1Loot.Open(Chest("ruins_under"), pl)}' (expected empty) drachmas {Chapter1Loot.Drachmas}");
                Gladiator.Progression.Blessings.GrantArtemis(pl);
                var tw = WeaponFactory.Create(WeaponLibrary.PoseidonTrident); tw.Relic = true; pl.Equip(tw);
                yield return Wait(2f);
                S.Save();
                var c = Gladiator.Progression.ChapterSave.LoadChapter1();
                Log($"save: written {S.Writes} times; facts {c?.Facts.Count} trident={c?.Trident} rest={c?.Rest} day {c?.Day} hour {c?.Hour:0.0} blessed={c?.Artemis} hp max {pl.Health.Max:0}");
                {
                    var T = Chapter1Things.Instance;
                    var rs = T.Rumors();
                    Chapter1Things.ForceRumor = true;
                    Fighter man = null; foreach (var f in T.Folk) if (f != null && f.gameObject.activeInHierarchy && !f.DisplayName.Contains("Leonidas")) { man = f; break; }
                    int r0 = T.RumorsTold;
                    if (man != null) { T.Talk(man); yield return Wait(0.5f); if (T.RumorsTold == r0) T.Talk(man); } // the first time a Spartan may send him to the ruins
                    Chapter1Things.ForceRumor = false;
                    Log($"rumours: {rs.Count} that still help (expected 5 or more): {string.Join(" | ", rs.ConvertAll(x => x.Substring(0, Mathf.Min(40, x.Length))))}; {man?.DisplayName} told one={T.RumorsTold - r0 >= 1}");
                    yield return Wait(1f);
                }
                // Esc > GUARDAR PARTIDA a few steps from the fire: he goes on from there
                Vector3 here = OnGround(rest.x + 6f, rest.z + 2f);
                Chapter1Director.Put(pl, here);
                yield return Wait(2f);
                int w0 = S.Writes;
                string why = S.SaveHere();
                c = Gladiator.Progression.ChapterSave.LoadChapter1();
                Log($"save: by the menu: '{why ?? "saved"}' (expected saved) writes +{S.Writes - w0} (expected 1) spot {c?.Pos} {(c != null ? (c.Pos - pl.transform.position).magnitude : -1f):0.0} m from the player; rest kept {c?.Rest}");
            }
            else
            {
                yield return Wait(3f);
                var c0 = Gladiator.Progression.ChapterSave.LoadChapter1();
                Vector3 p = pl.transform.position; p.y = 0f; Vector3 r = c0 != null ? c0.Pos : rest; r.y = 0f;
                Log($"save: second run: loaded={S.Loaded} (expected True) at {(p - r).magnitude:0.0} m from where he saved by the menu (expected ~0) day {Chapter1.Day} hour {Chapter1.Hour:0.0} (expected 2, ~15.5)");
                Log($"save: quests: port={Q.Stage("port")}/2 trident={Q.Stage("trident")} (expected 1: in hand) lord={Q.Stage("lord")} collapsed={Chapter1Foes.Collapsed} done {Q.Completed} line '{Q.Line.Replace("\n", " / ")}'");
                Log($"save: blessed={Gladiator.Progression.Blessings.Artemis} hp max {pl.Health.Max:0} in hand={pl.CurrentWeapon?.Stats.Name} fishermen out={Chapter1Things.Instance?.PortOut}");
                Log($"save: chapters opened before the end {Gladiator.Progression.ChapterSave.Opened} (expected 1)");
                Ch1Thing Chest(string where) { foreach (var t in Chapter1Places.Things) if (t.Kind == "chest" && t.Where == where) return t; return null; }
                Log($"loot: kept: drachmas {Chapter1Loot.Drachmas} worn [{string.Join(",", Chapter1Loot.Worn(pl))}] chests looted {Chapter1Loot.LootedCount} (expected 6) the wolf's again '{Chapter1Loot.Open(Chest("caves_under"), pl)}' (expected empty) tower1 '{Chapter1Loot.Open(Chest("tower1"), pl)}' drachmas {Chapter1Loot.Drachmas}");
                Vector3 me = pl.transform.position;
                yield return View("90_botin_armadura", me + pl.transform.forward * 2.6f + Vector3.up * 1.4f, me + Vector3.up * 1.1f);
                S.Finish();
                var c = Gladiator.Progression.ChapterSave.LoadChapter1();
                Log($"save: at the gates: finished={c?.Finished} chapters opened {Gladiator.Progression.ChapterSave.Opened} (expected 2) label '{Gladiator.Progression.ChapterSave.Chapter2Label}'");
                Gladiator.Progression.ChapterSave.ClearTest();
            }
        }

        /// <summary>What he carries: in his arms with the weapons put away, on his back / at his belt with one drawn.</summary>
        IEnumerator CarryShots(string name)
        {
            var T = Chapter1Things.Instance;
            pl.SetSheathed(true, true);
            yield return Wait(0.6f);
            Transform c = T.CarryShown;
            var rig = pl.GetComponentInChildren<Gladiator.Character.HumanoidRig>();
            float hands = -1f;
            if (rig != null && pl.Hug != null)
            {
                Vector3 h = pl.Hug.position;
                hands = Mathf.Max((rig.Bones[Gladiator.Character.SomaSkeleton.RightHand].position - (h + pl.Hug.right * pl.HugHalf)).magnitude,
                                  (rig.Bones[Gladiator.Character.SomaSkeleton.LeftHand].position - (h - pl.Hug.right * pl.HugHalf)).magnitude);
            }
            Log($"carry: {T.Carrying} shown={c != null} in the arms={pl.Hug != null} hands {hands:0.00} m from their grips (expected < 0.1), chest at {T.CarryChest:0.00} m");
            Vector3 me = pl.transform.position, f = pl.transform.forward, r = pl.transform.right;
            yield return View(name + "_brazos", me + f * 2.4f + r * 1.2f + Vector3.up * 1.6f, me + Vector3.up * 1.05f);
            pl.SetSheathed(false, true);
            yield return Wait(0.6f);
            Log($"carry: weapon drawn: shown={T.CarryShown != null} in the arms={pl.Hug != null} (expected False: on the back / at the belt)");
            yield return View(name + "_arma", me - f * 2.2f + r * 1.4f + Vector3.up * 1.6f, me + Vector3.up * 1.05f);
        }

        bool mouthShot;
        static Vector3 OnGround(float x, float z, float up = 0.3f) => new Vector3(x, Chapter1Land.HeightAt(x, z) + up, z);

        /// <summary>The water: the waterfall the north stream is born from, the streams, the sea along the shore.</summary>
        IEnumerator Water(System.Func<float, float, float, Vector3> P)
        {
            Vector3 top = Chapter1Land.FallsTop, foot = Chapter1Land.FallsFoot;
            Vector3 back = new Vector3(Chapter1Gen.FallsUX, 0f, -Chapter1Gen.FallsUY).normalized, across = Vector3.Cross(Vector3.up, back);
            float g = Chapter1Land.HeightAt(foot.x, foot.z);
            Log($"water: the fall from {top.y:0.0} to {foot.y:0.0} m (drop {top.y - foot.y:0.0}, expected ~15); ground at the pool {g:0.0} (expected under the water {foot.y:0.0}); ground on the lip {Chapter1Land.HeightAt(top.x, top.z):0.0}");
            Chapter1.Hour = 11f;
            yield return Wait(16f); // past the opening words
            Vector3 mid = Vector3.Lerp(top, foot, 0.5f);
            Vector3 eye = foot - back * 34f + across * 8f; eye.y = Mathf.Max(Chapter1Land.HeightAt(eye.x, eye.z), 0f) + 4f;
            yield return View("64_cascada", eye, mid);
            Vector3 eye2 = foot - back * 16f - across * 7f; eye2.y = Mathf.Max(Chapter1Land.HeightAt(eye2.x, eye2.z), 0f) + 2f;
            yield return View("65_cascada_cerca", eye2, mid + Vector3.down * 3f);
            Vector3 eye3 = foot - back * 90f + across * 30f; eye3.y = Mathf.Max(Chapter1Land.HeightAt(eye3.x, eye3.z), 0f) + 22f;
            yield return View("66_cascada_lejos", eye3, foot + back * 6f);
            yield return View("67_arroyo", P(470, 380, 6f), P(500, 381, 0f));
            yield return View("68_arroyo_sur", P(600, 545, 7f), P(625, 534, 0f));
            yield return View("69_costa", P(1000, 270, 14f), P(1035, 300, 0f));
            yield return View("70_puerto_agua", P(944, 246, 40f), P(976, 220, 0f));
            yield return View("71_playa", P(990, 650, 6f), P(1030, 660, 0f));
        }

        IEnumerator Ride(string label, params string[] roads)
        {
            riding = true;
            yield return Run(label, roads);
            riding = false;
        }
        bool riding, coastOnly;

        IEnumerator Run(string label, params string[] roads)
        {
            // each road from where it meets the one before to where it meets the next
            var lines = new List<List<float[]>>();
            foreach (var id in roads)
                foreach (var r in Chapter1Gen.Roads)
                    if (r.Id == id.TrimStart('-')) { var l = Chapter1Gen.Line(r.Pts); if (id.StartsWith("-")) l.Reverse(); lines.Add(l); }
            int Near(List<float[]> l, float[] q) { int b = 0; float bd = 1e9f; for (int i = 0; i < l.Count; i++) { float d = (l[i][0] - q[0]) * (l[i][0] - q[0]) + (l[i][1] - q[1]) * (l[i][1] - q[1]); if (d < bd) { bd = d; b = i; } } return b; }
            for (int i = 0; i + 1 < lines.Count; i++)
            {
                var a = lines[i]; var b = lines[i + 1];
                int cut = Near(a, b[0]), from = Near(b, a[a.Count - 1]);
                float da = Mathf.Abs(a[cut][0] - b[0][0]) + Mathf.Abs(a[cut][1] - b[0][1]), db = Mathf.Abs(b[from][0] - a[a.Count - 1][0]) + Mathf.Abs(b[from][1] - a[a.Count - 1][1]);
                if (da <= db) a.RemoveRange(cut + 1, a.Count - cut - 1); else b.RemoveRange(0, from);
            }
            var way = new List<Vector2>();
            foreach (var l in lines) foreach (var q in l) way.Add(new Vector2(Chapter1Gen.WorldX(q[0]), Chapter1Gen.WorldZ(q[1])));
            {
                // the gates of Boeotia are shut (one crosses the wall by the chapter's own ways): every road ends before them
                Vector3 gs = Chapter1Places.Spot("gates");
                int stop = way.FindIndex(q => Vector2.Distance(q, new Vector2(gs.x, gs.z)) < 14f);
                if (stop > 0) { way.RemoveRange(stop, way.Count - stop); Log($"{label}: ends before the shut gates of Boeotia"); }
            }
            if (way.Count < 2) { Log($"{label}: FAIL nothing to walk"); yield break; }
            // the ground is what is measured: no enemy on the way (a patrol that knocks him down at 4x leaves him lying
            // where the stuck check cannot move him), the enemies back as they were after
            var foes = Chapter1Foes.Instance; var hidden = new List<GameObject>();
            if (foes != null)
            {
                foes.enabled = false;
                foreach (var g in foes.Groups) foreach (var f in g.Foes) if (f != null && f.gameObject.activeSelf) { f.gameObject.SetActive(false); hidden.Add(f.gameObject); }
            }
            // nor the carts: walking behind one he goes at its pace (and the route runs out of time)
            var carts = Chapter1Carts.Instance;
            if (carts != null)
            {
                carts.enabled = false;
                foreach (var c in carts.Carts)
                {
                    void Hide(GameObject go) { if (go != null && go.activeSelf) { go.SetActive(false); hidden.Add(go); } }
                    if (c.Root != null) Hide(c.Root.gameObject);
                    if (c.Driver != null) Hide(c.Driver.gameObject);
                    foreach (var h in c.Horses) if (h != null) Hide(h.gameObject);
                }
            }
            pl.Health.Heal(pl.Health.Max);
            Vector3 s = new Vector3(way[0].x, 0f, way[0].y); s.y = Chapter1Land.HeightAt(s.x, s.z) + 0.2f;
            Chapter1Director.Put(pl, s);
            yield return Wait(0.5f);
            float speed = pl.MoveSpeed;
            if (riding) { Time.timeScale = 3f; speed = Fighter.GallopSpeed; } else { pl.MoveSpeed = 12f; Time.timeScale = 4f; }
            float walkSpeed = riding ? pl.MoveSpeed : speed, leanMax = 0f;
            float t0 = Time.time, real = 0f, worst = 0f, off = 0f, len = 0f, stuck = 0f, sink = 0f, air = 0f, hi = -99f, lo = 999f;
            int frames = 0, stops = 0, k = 1, back0 = Chapter1Director.Instance.PutBack;
            Vector3 last = pl.transform.position;
            while (k < way.Count && Time.time - t0 < 700f)
            {
                Vector3 p = pl.transform.position, to = new Vector3(way[k].x - p.x, 0f, way[k].y - p.z);
                if (to.magnitude < (riding ? 6f : 3.5f)) { k++; continue; }
                pl.Move(to.normalized); pl.SetFacing(to);
                yield return null;
                frames++; real += Time.unscaledDeltaTime; worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                p = pl.transform.position;
                p.y -= pl.RideLift;
                if (riding && pl.Mounted != null) leanMax = Mathf.Max(leanMax, Mathf.Abs(Mathf.DeltaAngle(0f, pl.Mounted.transform.eulerAngles.x)));
                float g = Chapter1Land.HeightAt(p.x, p.z);
                sink = Mathf.Min(sink, p.y - g); off = Mathf.Max(off, p.y - g); hi = Mathf.Max(hi, p.y); lo = Mathf.Min(lo, p.y);
                if (!pl.IsGrounded) air += Time.deltaTime;
                Vector3 m = p - last; m.y = 0f; len += m.magnitude; last = p;
                if (m.magnitude < Time.deltaTime * 2f) stuck += Time.deltaTime; else stuck = 0f;
                if (frames % 600 == 0) Log($"{label}: at px ({Chapter1Gen.PixelX(p.x):0},{Chapter1Gen.PixelY(p.z):0}) point {k}/{way.Count}, {Time.time - t0:0} s");
                if (stuck > 1.5f && coastOnly && stops == 0)
                {
                    // what is in the way: the colliders ahead, and a picture from behind
                    Vector3 fw = to.normalized;
                    foreach (var h in Physics.OverlapSphere(p + fw * 0.9f + Vector3.up * 0.9f, 0.8f, Ragdoll.WorldMask, QueryTriggerInteraction.Ignore))
                        Log($"{label}: in the way: {h.name} (parent {(h.transform.parent != null ? h.transform.parent.name : "-")}) at {h.bounds.center}");
                    Time.timeScale = 1f;
                    yield return View("stuck_" + label.Replace(' ', '_'), p - fw * 6f + Vector3.up * 3f, p + fw * 2f + Vector3.up * 0.8f);
                    Time.timeScale = riding ? 3f : 4f;
                }
                if (stuck > 1.5f) { stops++; stuck = 0f; Log($"{label}: STUCK at px ({Chapter1Gen.PixelX(p.x):0},{Chapter1Gen.PixelY(p.z):0}) y {p.y:0.0}"); Vector3 n = new Vector3(way[Mathf.Min(k + 2, way.Count - 1)].x, 0f, way[Mathf.Min(k + 2, way.Count - 1)].y); n.y = Chapter1Land.HeightAt(n.x, n.z) + 0.3f; Chapter1Director.Put(pl, n); last = n; k = Mathf.Min(k + 3, way.Count); }
            }
            pl.Move(Vector3.zero);
            Time.timeScale = 1f; pl.MoveSpeed = walkSpeed;
            foreach (var go in hidden) if (go != null) go.SetActive(true);
            if (foes != null) foes.enabled = true;
            if (carts != null) carts.enabled = true;
            if (riding) Log($"{label}: the horse leaned up to {leanMax:0} deg, still mounted={pl.Mounted != null}");
            if (k < way.Count) { Vector3 e = pl.transform.position; Log($"{label}: FAIL stopped at px ({Chapter1Gen.PixelX(e.x):0},{Chapter1Gen.PixelY(e.z):0}) y {e.y:0.0}, heading for point {k}/{way.Count} at px ({Chapter1Gen.PixelX(way[k].x):0},{Chapter1Gen.PixelY(way[k].y):0}) after {Time.time - t0:0} s"); yield return Shot("coast_stop_" + label.Replace(' ', '_')); }
            Log($"{label}: done={k >= way.Count} {len:0} m, at a run ({speed:0.0} m/s) {len / speed / 60f:0.0} min = {len / speed * Chapter1.MinutesPerSecond / 60f:0.0} h of the day; heights {lo:0}..{hi:0} m; stuck {stops} (expected 0), put back {Chapter1Director.Instance.PutBack - back0} (expected 0), deepest {sink:0.00} m, highest over the ground {off:0.00} m, in the air {air:0.0} s; {frames / Mathf.Max(0.01f, real):0} fps mean, worst frame {worst * 1000f:0} ms");
        }

        IEnumerator Start()
        {
            yield return Wait(1.5f);
            float t0 = Time.realtimeSinceStartup;
            Chapter1.StartOffline();
            while (Chapter1Director.Instance == null && Time.realtimeSinceStartup - t0 < 60f) yield return null;
            yield return Wait(3f);
            var boot = FindAnyObjectByType<ArenaBootstrap>();
            pl = boot != null ? boot.Player : null;
            cam = FindAnyObjectByType<ArenaCamera>();
            if (pl == null || cam == null) { Log("FAIL no player"); Application.Quit(1); yield break; }
            Log($"loaded in {Time.realtimeSinceStartup - t0:0.0} s; player at {pl.transform.position}, ground {Chapter1Land.HeightAt(pl.transform.position.x, pl.transform.position.z):0.00}, grounded={pl.IsGrounded} full tiles {Chapter1Land.Instance.FullTiles}");
            yield return Wait(10f);
            Log($"after a while: at {pl.transform.position} grounded={pl.IsGrounded}");
            yield return Shot("01_campamento");
            foreach (var c in FindObjectsByType<PlayerController>(FindObjectsSortMode.None)) c.enabled = false;
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1coast") >= 0)
            {
                coastOnly = true;
                // the coast road alone, on foot and on horseback (quick)
                Chapter1.Hour = 10f;
                yield return Run("COSTA", "center", "eastlink", "east", "thebes");
                var hc = HorseRide.Nearest(Chapter1Places.Spot("camp"), 70f, 1e6f);
                if (hc != null) { Chapter1Director.Put(pl, hc.transform.position + hc.transform.right * 1.6f + Vector3.up * 0.2f); yield return Wait(0.6f); pl.TryMount(hc); yield return Wait(0.5f); yield return Ride("COSTA A CABALLO", "eastlink", "east", "thebes"); }
                Log("DONE"); Application.Quit(0); yield break;
            }
            Chapter1.Hour = 10f;
            Vector3 P(float px, float py, float up) { float x = Chapter1Gen.WorldX(px), z = Chapter1Gen.WorldZ(py); return new Vector3(x, Mathf.Max(0f, Chapter1Land.HeightAt(x, z)) + up, z); }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1death") >= 0) { yield return DeathRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1probe") >= 0) { yield return ProbeRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1horse") >= 0) { yield return HorseRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1duo") >= 0) { yield return DuoRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1roads") >= 0) { yield return RoadsRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1village") >= 0) { yield return VillageRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1beasts") >= 0) { yield return BeastsRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1main") >= 0) { yield return MainRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1mine") >= 0) { yield return MineRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1cross") >= 0) { yield return CrossRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1last") >= 0) { yield return LastRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1enc") >= 0) { yield return EncRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1arms") >= 0) { yield return ArmsRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1allies") >= 0) { yield return AlliesRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1fixshots") >= 0)
            {
                var M = Chapter1Places.Marks;
                Vector3 fp = Chapter1Land.FallsFoot;
                { Vector3 bk0 = new Vector3(Chapter1Gen.FallsUX, 0f, -Chapter1Gen.FallsUY).normalized, ac0 = Vector3.Cross(Vector3.up, bk0); foreach (var rk in Chapter1Land.Land.Rocks) { Vector3 d = new Vector3(rk.X - fp.x, 0f, rk.Z - fp.z); if (d.magnitude < 30f) Log($"rock near the pool: back {Vector3.Dot(d, bk0):0.0} across {Vector3.Dot(d, ac0):0.0} r {rk.R:0.0} tall {rk.Tall:0.0} y {rk.Y - fp.y:0.0}"); } }
                { var sb = new System.Text.StringBuilder(); for (int a = 0; a < 8; a++) { Vector3 d = Quaternion.Euler(0f, a * 45f, 0f) * Vector3.forward; sb.Append($" {a * 45}:"); foreach (float r in new[] { 4f, 8f, 12f, 16f }) sb.Append($" {Chapter1Land.HeightAt(fp.x + d.x * r, fp.z + d.z * r) - fp.y:0.0}"); } var st = Chapter1Gen.Streams[0]; Log($"pool at {fp} (level {Chapter1Gen.FallsLevel:0.00}); ground minus the pool by bearing at 4/8/12/16 m:{sb}; stream levels {st.Level[0]:0.0} {st.Level[5]:0.0} {st.Level[10]:0.0} {st.Level[20]:0.0}; up the stream (back) {new Vector3(Chapter1Gen.FallsUX, 0f, -Chapter1Gen.FallsUY)}"); }
                Chapter1Director.Put(pl, fp + new Vector3(25f, 3f, 0f));
                { Vector3 bk = new Vector3(Chapter1Gen.FallsUX, 0f, -Chapter1Gen.FallsUY).normalized; yield return View("f_cascada", fp - bk * 22f + Vector3.up * 3.5f, fp + bk * 8f + Vector3.up * 6f); }
                yield return View("f_cascada_b", fp + new Vector3(-6f, 3f, -16f), fp + new Vector3(4f, 0f, 6f));
                { Vector3 gt = Chapter1Places.Spot("gates"); Chapter1Director.Put(pl, gt + new Vector3(0f, 0.5f, 40f)); yield return Wait(1.5f); yield return View("f_puertas_estatuas", gt + new Vector3(0f, 6f, 34f), gt + new Vector3(0f, 3f, 0f)); }
                { var sa = Chapter1Places.Spot("sanctuary"); Chapter1Director.Put(pl, sa + new Vector3(0f, 0.5f, -25f)); yield return Wait(1.5f); yield return View("f_altar_santuario", sa + new Vector3(2.5f, 2.6f, -11f), sa + new Vector3(0f, 1.2f, -14f)); }
                {
                    // a claimed horse: its cloth, curved; rearing by itself (the cloth with it), and with the player up (F)
                    var hr = HorseRide.All.Find(h => h != null && !h.Wagon && h.Rider == null && h.Life != null);
                    if (hr != null)
                    {
                        Vector3 hp = hr.transform.position; Chapter1Director.Put(pl, hp + new Vector3(5f, 0.4f, 0f)); yield return Wait(1f);
                        hr.Claim(pl, new Color(0.7f, 0.12f, 0.1f), false);
                        Vector3 sideV = hr.transform.right;
                        yield return View("h1_manta", hp + sideV * 3.2f + Vector3.up * 2.2f, hp + Vector3.up * 1.2f);
                        cam.enabled = false; cam.transform.position = hp + sideV * 4f + Vector3.up * 1.6f; cam.transform.rotation = Quaternion.LookRotation(hp + Vector3.up * 1.4f - cam.transform.position); yield return Wait(1f);
                        hr.Life.Scare(hp + Vector3.forward); yield return Wait(0.75f); yield return Shot("h2_se_levanta_solo"); cam.enabled = true;
                        yield return Wait(3f);
                        Chapter1Director.Put(pl, hp + sideV * 1.5f + Vector3.up * 0.4f); yield return Wait(0.5f);
                        bool up = pl.TryMount(hr, true);
                        for (float t = 0f; t < 4f && pl.MountAnim < 1f; t += 0.1f) yield return Wait(0.1f);
                        Vector3 hp2 = hr.transform.position;
                        cam.enabled = false; cam.transform.position = hp2 + hr.transform.right * 4.5f + Vector3.up * 1.8f; cam.transform.rotation = Quaternion.LookRotation(hp2 + Vector3.up * 1.6f - cam.transform.position); yield return Wait(1f);
                        hr.RearUp(); yield return Wait(0.6f);
                        Log($"horse: mounted={up}, rearing={hr.Rearing}, the cloth turned {Quaternion.Angle(Quaternion.identity, hr.transform.Find("ClaimCloth").localRotation):0} deg");
                        yield return Shot("h3_se_levanta_con_jinete"); cam.enabled = true;
                        yield return Wait(2f);
                        Log($"horse: after: rearing={hr.Rearing} cloth back to {Quaternion.Angle(Quaternion.identity, hr.transform.Find("ClaimCloth").localRotation):0} deg");
                        pl.Dismount(); yield return Wait(2f);
                    }
                }
                if (M.TryGetValue("falls_cave", out var gc)) { Vector3 bk2 = new Vector3(Chapter1Gen.FallsUX, 0f, -Chapter1Gen.FallsUY).normalized; Chapter1Director.Put(pl, M["falls_cave_way"] + Vector3.up * 0.5f); yield return Wait(1f); yield return Walk(gc + bk2 * 2f, 6f); Log($"grotto: walked in={walked} the player {Vector3.Distance(pl.transform.position, gc):0.0} m from its middle, {pl.transform.position.y - gc.y:0.0} m over its floor"); yield return View("f_gruta", gc - bk2 * 2.5f + Vector3.up * 1.6f, gc + bk2 * 3f + Vector3.up * 0.5f); yield return View("f_gruta_cofre", gc + bk2 * 1.2f + Vector3.Cross(Vector3.up, bk2) * 1.5f + Vector3.up * 0.9f, gc + bk2 * 3.4f + Vector3.up * 0.3f); yield return View("f_gruta_entrada", M["falls_cave_way"] - bk2 * 3f + Vector3.Cross(Vector3.up, bk2) * 5f + Vector3.up * 2f, gc); var ch = Chapter1Places.Things.Find(t => t.Kind == "chest" && t.Where == "falls_cave"); if (ch != null) Log($"grotto: the chest: {Chapter1Loot.Open(ch, pl)}"); }
                { var us = System.Array.Find(Chapter1Gen.Streams, x => x.Upper); var s0 = us.Line[0]; Vector3 src = new Vector3(Chapter1Gen.WorldX(s0[0]), us.Level[0], Chapter1Gen.WorldZ(s0[1])); Log($"the river above: {us.Line.Count} points from {src} (level {us.Level[0]:0.0}) to the lip (level {us.Level[us.Level.Length - 1]:0.0})"); var mid = us.Line[us.Line.Count / 2]; Vector3 mp = new Vector3(Chapter1Gen.WorldX(mid[0]), us.Level[us.Line.Count / 2], Chapter1Gen.WorldZ(mid[1])); yield return View("f_rio_alto", mp + new Vector3(18f, 10f, 14f), mp); Vector3 e = src + new Vector3(60f, 0f, 0f); yield return View("f_rio_nace", new Vector3(e.x, Chapter1Land.HeightAt(e.x, e.z) + 8f, e.z), src + Vector3.up * 4f); }
                var h = M["hunters"]; Chapter1Director.Put(pl, h + new Vector3(10f, 0.5f, -10f));
                yield return View("f_cazadores", h + new Vector3(4.5f, 2f, -3f), h + new Vector3(4.5f, 1.4f, 4.5f));
                var s = Chapter1Gen.Streams[1]; var q = s.Line[60]; var sp = new Vector3(Chapter1Gen.WorldX(q[0]), s.Level[60], Chapter1Gen.WorldZ(q[1]));
                Chapter1Director.Put(pl, sp + new Vector3(20f, 2f, 0f));
                yield return View("f_rio", sp + new Vector3(8f, 2.2f, 8f), sp);
                if (M.TryGetValue("crypt_deep_in", out var cd)) { Chapter1Foes.Instance?.SetUnder(cd); yield return View("f_cuartel", cd + new Vector3(-4f, 1.8f, -6f), cd + new Vector3(0f, 1f, 6f)); }
                Log("fix shots"); Log("DONE"); Application.Quit(0); yield break;
            }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1mapshot") >= 0)
            {
                // the map as the players see it, then with the plan drawn over it
                Chapter1Map.Force = true;
                yield return Wait(1f);
                yield return Shot("mapa");
                Chapter1Map.Plan = true;
                Chapter1Map.Instance?.Rebuild();
                yield return Wait(1f);
                yield return Shot("mapa_plan");
                Log($"map shots: carts {Chapter1Carts.Instance?.Carts.Count} patrols {Chapter1Foes.PatrolDefs.Length} bridges {Chapter1Roads.Instance?.Bridges.Count}");
                Log("DONE"); Application.Quit(0); yield break;
            }
            // saving the chapter: a first run plays a little and leaves, a second one goes on from there
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1save1") >= 0) { yield return SaveRun(true); Log("DONE"); Application.Quit(0); yield break; }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1save2") >= 0) { yield return SaveRun(false); Log("DONE"); Application.Quit(0); yield break; }
            // the water (alone with -ch1water)
            {
                yield return Water(P);
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1water") >= 0) { Log("DONE"); Application.Quit(0); yield break; }
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1port") >= 0) { yield return PortRaid(); Log("DONE"); Application.Quit(0); yield break; }
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1crypt") >= 0) { yield return DeepFort(); yield return DeepFort(); Log("DONE"); Application.Quit(0); yield break; }
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1artemis") >= 0) { yield return PortRaid(); yield return Towers(); yield return Artemis(); Log("DONE"); Application.Quit(0); yield break; }
            }
            // Leonidas' tent: from which sides one can walk in, and how it looks from inside
            {
                Vector3 tent = Chapter1Places.Spot("camp") + new Vector3(0f, 0f, 34f);
                int ways = 0;
                foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                {
                    Chapter1Director.Put(pl, tent + d * 9f + Vector3.up * 0.2f);
                    yield return Wait(0.3f);
                    float best = 99f;
                    for (float t = 0f; t < 3.2f; t += Time.deltaTime) { pl.Move(-d); pl.SetFacing(-d); yield return null; Vector3 q = pl.transform.position - tent; q.y = 0f; best = Mathf.Min(best, q.magnitude); if (best < 1f) break; }
                    pl.Move(Vector3.zero);
                    if (best < 1.2f) { ways++; cam.SnapToTarget(); yield return Wait(0.5f); yield return Shot("22_dentro_tienda_" + ways); }
                    Log($"tent from {d}: got to {best:0.0} m of its middle");
                }
                Log($"tent: ways in {ways} (expected 1 or 2)");
                Vector3 u = Vector3.up * 2.2f;
                yield return View("23_tienda_este", tent + new Vector3(9f, 2.4f, 3f), tent + u);
                yield return View("24_tienda_oeste", tent + new Vector3(-9f, 2.4f, -3f), tent + u);
                yield return View("25_tienda_dentro", tent + new Vector3(0f, 1.8f, 0f), tent + new Vector3(3f, 2f, 3f));
            }
            yield return Camp();
            yield return Foes();
            yield return Quests();
            yield return PortRaid();
            yield return Towers();
            yield return Artemis();
            yield return DeepFort();
            bool quick = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch1quick") >= 0;
            if (!quick) {
            yield return View("02_vista_norte_sur", P(588, 120, 150f), P(588, 520, 0f));
            yield return View("03_salida_del_paso", P(588, 214, 26f), P(576, 300, 0f));
            yield return View("04_santuario", P(660, 302, 18f), P(648, 286, 4f));
            yield return View("05_ruinas", P(258, 280, 30f), P(236, 262, 3f));
            yield return View("07b_bandidos_alto", P(280, 572, 34f), P(262, 556, 2f));
            yield return View("08_refugiados", P(506, 500, 26f), P(492, 486, 1f));
            yield return View("09_aldea", P(690, 494, 34f), P(672, 474, 1f));
            yield return View("10_puerto", P(944, 246, 40f), P(976, 220, 0f));
            yield return View("11_torres", P(884, 496, 14f), P(899, 486, 9f));
            yield return View("12_puertas_beocia", P(588, 598, 16f), P(588, 616, 5f));
            yield return View("13_tebas", P(588, 640, 46f), P(588, 702, 8f));
            yield return View("14_acantilados", P(1066, 452, 30f), P(1040, 540, 4f));
            Chapter1.Hour = 12.5f;
            yield return View("15_mirador_este", P(350, 373, 3f), P(620, 520, 0f));
            yield return View("19_campamento_desde_fuera", P(600, 232, 14f), P(588, 190, 12f));
            yield return View("20_montana", P(322, 350, 40f), P(300, 300, 10f));
            yield return View("16_desde_arriba", P(588, 560, 900f), P(588, 380, 0f));
            cam.SnapToTarget();

            yield return Run("COLINAS", "center", "thebes");
            yield return Run("MONTAÑA", "center", "westlink", "-cut2", "west", "thebes");
            yield return Run("MONTAÑA POR LAS RUINAS", "center", "westlink", "-cut1", "-west", "ruinsway");
            yield return Run("DE LAS RUINAS A TEBAS", "west", "thebes");
            yield return Run("COSTA", "center", "eastlink", "east", "thebes");
            foreach (var id in new[] { "cut1", "cut2", "cut2b", "banditway", "sanctway", "cut3", "cut4", "villageway", "village2", "refway", "refway2", "towerway" }) yield return Run("ATAJO " + id, id);

            }
            // on horseback: from the camp to the gates of Thebes, and the mountain road, at a gallop
            var horse = HorseRide.Nearest(Chapter1Places.Spot("camp"), 70f, 1e6f);
            Log($"horse in the camp={horse != null} (expected True)");
            if (horse != null)
            {
                Chapter1Director.Put(pl, horse.transform.position + horse.transform.right * 1.6f + Vector3.up * 0.2f);
                yield return Wait(0.6f);
                bool up = pl.TryMount(horse);
                Log($"mounted={up} (expected True)");
                yield return Wait(0.5f);
                yield return Shot("21_caballo");
                yield return Ride("COLINAS A CABALLO", "center", "thebes");
                yield return Ride("MONTAÑA A CABALLO", "westlink", "-cut2", "west");
                yield return Ride("COSTA A CABALLO", "eastlink", "east", "thebes");
                // getting down on steep slopes (the mountain side, the hills, the coast's banks)
                var L = Chapter1Land.Land;
                int tried = 0, good = 0;
                for (int k = 0; k < 4000 && tried < 6; k++)
                {
                    float px = 120f + (k * 37 % 900), py = 120f + (k * 53 % 600);
                    float sl = L.Slope(px, py);
                    if (sl < 0.42f || sl > 0.75f || Chapter1Gen.CoastX(py) - px < 8f) continue;
                    if (pl.Mounted == null) { var h2 = HorseRide.Nearest(pl.transform.position, 6f); if (h2 == null || !pl.TryMount(h2)) break; }
                    Chapter1Director.Put(pl, P(px, py, 0.3f));
                    yield return Wait(0.7f);
                    pl.Dismount();
                    yield return Wait(1f);
                    tried++;
                    Vector3 q = pl.transform.position;
                    float over = q.y - Chapter1Land.HeightAt(q.x, q.z);
                    bool ok = over > -0.2f && over < 0.8f && pl.IsGrounded;
                    if (ok) good++;
                    Log($"steep dismount {tried} at px ({px:0},{py:0}) slope {Mathf.Atan(sl) * Mathf.Rad2Deg:0} deg: feet {over:0.00} m over the ground, grounded={pl.IsGrounded} ok={ok}");
                    if (tried == 1) yield return Shot("26_bajar_en_cuesta");
                    var h3 = HorseRide.Nearest(q, 6f);
                    if (h3 != null) { yield return Wait(0.3f); pl.TryMount(h3); }
                }
                Log($"steep dismounts: {good}/{tried} on their feet (expected all)");
                for (float t = 0f; t < 3f && pl.RideSpeedNow > 0.5f; t += Time.deltaTime) { pl.Move(Vector3.zero); yield return null; }
                pl.Dismount();
                yield return Wait(0.8f);
                float gy = Chapter1Land.HeightAt(pl.transform.position.x, pl.transform.position.z);
                Log($"dismounted: feet {pl.transform.position.y - gy:0.00} m over the ground (expected about 0), grounded={pl.IsGrounded}");
                // and on a steep side
                Chapter1Director.Put(pl, P(318, 300, 0.4f));
                yield return Wait(0.5f);
            }
            // off the land: the sea, the edge
            Chapter1Director.Put(pl, P(976, 250, 0.5f));
            yield return Wait(1.2f);
            int b0 = Chapter1Director.Instance.PutBack;
            pl.MoveSpeed = 9f;
            for (float t = 0f; t < 14f && Chapter1Director.Instance.PutBack == b0; t += Time.deltaTime) { pl.Move(Vector3.right); pl.SetFacing(Vector3.right); yield return null; }
            pl.Move(Vector3.zero);
            Log($"into the sea: put back={Chapter1Director.Instance.PutBack > b0} (expected True)");
            Log($"places found: {Chapter1Director.Instance.Found.Count}: {string.Join(", ", Chapter1Director.Instance.Found)}");
            // the gate of Thebes
            Chapter1Director.Put(pl, Chapter1Places.ThebesGate + new Vector3(0f, 0.3f, 9f));
            pl.SetFacing(Vector3.back);
            yield return Wait(2f);
            var hud = FindAnyObjectByType<GameHUD>();
            Log($"gate prompt: {(hud != null ? hud.PromptOverride : "-")}");
            yield return Shot("18_puerta_tebas");
            Log("DONE");
            Application.Quit(0);
        }
    }
}
