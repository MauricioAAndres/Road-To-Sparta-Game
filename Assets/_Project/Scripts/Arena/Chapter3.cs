using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.PS2Style;
using Gladiator.UI;
using UnityEngine;
using G1 = Gladiator.Arena.Chapter1Gen;
using G3 = Gladiator.Arena.Chapter3Gen;

namespace Gladiator.Arena
{
    /// <summary>
    /// Chapter III: Cithaeron. From Thebes' Electra gate at dawn, over the plain of the Asopos and up the mountain by one
    /// of three ways, through the pass of the Oak Heads to the gates of Megara. Alone for now (its main line:
    /// <see cref="Chapter3Main"/>).
    /// </summary>
    public static class Chapter3
    {
        public static bool Active;
        public const float SetOutHour = 6.2f, MinutesPerSecond = 0.8f;
        public static float Hour = SetOutHour; public static int Day;
        public static void Advance(float hours) { Hour += hours; while (Hour >= 24f) { Hour -= 24f; Day++; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Active = false; Hour = SetOutHour; Day = 0; Resume = false; Past.Clear(); Kit = null; Id = ""; }

        /// <summary>Going on from the save; what chapter II left ("ch2_..."); the pack he comes with (null: as it is).</summary>
        public static bool Resume;
        public static readonly List<string> Past = new List<string>();
        public static List<string> Kit;

        /// <summary>The menu's CONTINUAR.</summary>
        public static void Continue() { Go(true); }

        /// <summary>Straight on from the Electra gate, with what he has and what he did in Thebes.</summary>
        public static void FromThebes(IEnumerable<string> facts)
        {
            Past.Clear(); foreach (var f in facts) Past.Add("ch2_" + f); Kit = Gladiator.Combat.Pack.Save(); Go(false);
        }

        /// <summary>The menu's "CAPITULO III": from the beginning; if chapter II was finished, with what was done in it.</summary>
        public static void FromMenu()
        {
            StartKit(); var c = Progression.ChapterSave.LoadChapter2();
            if (c != null && c.Facts.Contains("left")) { foreach (var f in c.Facts) Past.Add("ch2_" + f); Kit = c.Pack; if (c.Drachmas >= 0) Chapter1Loot.Drachmas = c.Drachmas; }
            Go(false);
        }
        static void StartKit() { Thebes.NewKit(); Kit = null; }
        static void Go(bool resume)
        {
            Prologue.Active = false; Journey.Active = false; Chapter1.Active = false; Thebes.Active = false;
            Active = true; Hour = SetOutHour; Day = 0; Resume = resume; if (resume) Past.Clear();
            GameManager.Ensure().DayCycle.GoToArena(Progression.EncounterType.Waves);
        }

        // ---- together
        /// <summary>This game's name, from save to save.</summary>
        public static string Id = "";
        static Gladiator.Net.NetSession Net { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame ? n : null; } }
        /// <summary>A new chapter III for the room (CAPITULO III, from its beginning): with what the leader did in Thebes, if he finished it.</summary>
        public static Gladiator.Net.NetCampaign FreshCampaign()
        {
            var c = new Gladiator.Net.NetCampaign { Fresh = true }; var t = Progression.ChapterSave.LoadChapter2();
            if (t != null && t.Facts.Contains("left")) foreach (var f in t.Facts) c.Facts.Add("ch2_" + f); return c;
        }
        /// <summary>The party out of Thebes by the Electra gate: each with what he has.</summary>
        public static void TogetherFromThebes(Gladiator.Net.NetSession net, IEnumerable<string> facts)
        {
            Kit = Gladiator.Combat.Pack.Save(); if (!net.IsHost) return;
            var c = new Gladiator.Net.NetCampaign { Id = Thebes.Id }; foreach (var f in facts) c.Facts.Add("ch2_" + f);
            net.StartArena(false, true, Gladiator.Net.NetSession.ModeChapter3, 0, c);
        }
        /// <summary>Online, before the mountain is built.</summary>
        public static void JoinCampaign(Gladiator.Net.NetCampaign c)
        {
            Hour = SetOutHour; Day = 0; Resume = c.Resume; Id = c.Id; Past.Clear(); foreach (var f in c.Facts) Past.Add(f);
            if (c.Fresh)
            {
                StartKit();
                var t = Net != null && Net.IsHost ? Progression.ChapterSave.LoadChapter2() : null; if (t != null && t.Facts.Contains("left")) { Kit = t.Pack; if (t.Drachmas >= 0) Chapter1Loot.Drachmas = t.Drachmas; }
            }
            else if (c.Resume && Net != null && !Net.IsHost) StartKit(); // (unless he has been in this game before: Saved)
            Debug.Log($"[CH3] together: {(c.Fresh ? "a new chapter III" : c.Resume ? "on from the leader's save" : "on from Thebes")}, {Past.Count} facts of chapter II");
        }
        /// <summary>The game to go on with: one's own save, or (joining another's) the leader's, with what this player had in it.</summary>
        public static Progression.ChapterSave.Ch3 Saved()
        {
            var n = Net; if (n == null || n.IsHost) return Progression.ChapterSave.LoadChapter3();
            Progression.ChapterSave.Ch3 s = null; try { s = JsonUtility.FromJson<Progression.ChapterSave.Ch3>(n.Campaign.Ch3); } catch { } if (s == null) return null;
            var k = Progression.ChapterSave.LoadGuest(n.Campaign.Id); s.Drachmas = k != null ? k.Drachmas : Chapter1Loot.Drachmas; s.Pack = k != null ? k.Pack : Gladiator.Combat.Pack.Save(); s.Loot = k != null && k.Loot != null ? k.Loot : new List<string>();
            return s;
        }

        public static void StartOffline() { StartKit(); Go(false); }

        /// <summary>Outside the Electra gate, looking down the road to the south.</summary>
        public static Vector3 StartPos
        {
            get
            {
                if (Resume) { var s = Saved(); if (s != null && s.HasPos) return new Vector3(s.Pos.x, Chapter3Land.HeightAt(s.Pos.x, s.Pos.z) + 0.2f, s.Pos.z); }
                return Chapter3Land.At(330f, 20f, 0.1f);
            }
        }

        public static void Build(Transform parent)
        {
            Chapter3Land.Build(parent, StartPos);
            Chapter1Places.Build3(parent);
            Physics.SyncTransforms();
        }
    }

    /// <summary>Runs chapter III's land: the clock, the compass to Megara, the names of the places as they are reached, the
    /// doors of the houses, the edges of the map and the falls.</summary>
    public class Chapter3Director : MonoBehaviour
    {
        public static Chapter3Director Instance { get; private set; }
        Fighter player; GameHUD hud; Chapter3Main main;
        Vector3 safe, rest; float safeT, placeT, bannerOff, mist; string inPlace = "";
        public readonly HashSet<string> Found = new HashSet<string>();
        public bool Down { get; private set; } float downAt;
        public int PutBack { get; private set; }
        Gladiator.Town.HouseInterior homeIn;
        public Gladiator.Town.HouseInterior HomeIn => homeIn;

        public void Init(Fighter p, GameHUD h)
        {
            Instance = this; player = p; hud = h; safe = rest = p.transform.position;
            Chapter3Land.Instance.Viewer = p.transform;
            if (hud != null && hud.Compass != null)
            {
                hud.Compass.gameObject.SetActive(true);
                hud.Compass.Viewer = Camera.main != null ? Camera.main.transform : null; hud.Compass.Owner = p;
                var m = G3.Of("megara"); hud.Compass.Target = Chapter3Land.At(m.X, m.Y); hud.Compass.TargetName = "MEGARA";
            }
            Chapter3Map.Attach(gameObject, h);
            p.Health.Unkillable = true;
            if (!Chapter3Main.Off) main = Chapter3Main.Attach(gameObject, p, h, this, GetComponent<ArenaBootstrap>());
            StartCoroutine(Opening());
        }
        void OnDestroy() { if (Instance == this) Instance = null; DayNightCycle.ForcedHour = null; Fighter.HillStick = 0f; Shader.SetGlobalVector(CloudId, Vector4.zero); }

        IEnumerator Opening()
        {
            yield return new WaitForSeconds(1.2f);
            hud?.ShowBanner("CAPITULO III:  EL CITERON", Chapter3.Resume ? "DIA " + (Chapter3.Day + 1) + "  " + Journey.Clock(Chapter3.Hour) + "   " + Region(player.transform.position) : "TEBAS QUEDA ATRAS.  MEGARA ESTA DETRAS DE LA MONTAÑA", new Color(1f, 0.8f, 0.25f));
            bannerOff = Time.time + 6.5f;
        }

        void Update()
        {
            if (player == null) return;
            float dt = Time.deltaTime; Chapter3.Advance(dt * Chapter3.MinutesPerSecond / 60f); DayNightCycle.ForcedHour = Chapter3.Hour;
            Vector3 p = player.transform.position;
            Mist(p, dt);
            if (bannerOff > 0f && Time.time > bannerOff) { bannerOff = 0f; hud?.HideBanner(); }
            if (!Down) Bounds(p, dt);
            Homes(p);
            if (!Down && (placeT -= dt) <= 0f) { placeT = 0.4f; Places(p); }
            if (hud != null && Time.frameCount % 20 == 0) hud.SetStatus((main != null ? "DIA " + (Chapter3.Day + 1) + "  " : "") + Journey.Clock(Chapter3.Hour) + "   " + Region(p) + (main != null ? main.Status : ""));
            if (main != null && hud != null && hud.Compass != null && Time.frameCount % 10 == 0 && main.Target(out var goal, out var gn)) { hud.Compass.Target = goal; hud.Compass.TargetName = gn; }
            if (!Down && player.IsAlive && player.Health.Current <= 1.01f)
            {
                Down = true; downAt = Time.time; if (player.Mounted != null) player.Dismount();
                if (!player.KnockDown(-player.transform.forward, 1e5f)) player.StayDown(1e5f); bannerOff = 0f;
                hud?.ShowOwnBanner("HAS CAIDO", !Party ? "PULSA E PARA REAPARECER EN EL ULTIMO LUGAR AL QUE LLEGASTE" : main != null && main.Scripted ? "ESPERA A QUE UN COMPAÑERO TE LEVANTE (MANTENIENDO E 10 SEGUNDOS)" : "UN COMPAÑERO PUEDE LEVANTARTE, O PULSA E PARA REAPARECER EN EL ULTIMO LUGAR", new Color(1f, 0.4f, 0.3f));
            }
            if (Down) { if (!player.KnockedOut) player.KnockDown(-player.transform.forward, 1e5f); if (GameInput.InteractPressed && !GameInput.Paused && (!Party || !(main != null && main.Scripted) && Time.time - downAt > 1.5f)) Respawn(); }
        }
        /// <summary>With somebody else in the party.</summary>
        static bool Party { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame && n.Players.Count > 1; } }
        /// <summary>Raised by a companion where he lies, or the fight is won.</summary>
        public void GetUp()
        {
            if (!Down) return; Down = false; player.WakeUp(0.6f); player.Health.Heal(player.Health.Max * 0.3f); player.UntouchableUntil = Time.time + 3f; hud?.HideBanner();
        }
        public void Respawn()
        {
            if (!Down) return;
            player.WakeUp(0f); Put(player, rest); player.Health.Heal(player.Health.Max); Down = false; hud?.HideBanner(); main?.OnRespawn();
        }
        /// <summary>Where he gets up if he falls, from now on.</summary>
        public void Rest(Vector3 at) { at.y = Chapter3Land.HeightAt(at.x, at.z) + 0.2f; rest = at; }
        public void BannerFor(float secs) => bannerOff = Time.time + secs;

        /// <summary>Early and late in the day the mountain is in the clouds; at noon one sees from the pass to the sea.</summary>
        static readonly int CloudId = Shader.PropertyToID("_PS2_Cloud"), CloudColorId = Shader.PropertyToID("_PS2_CloudColor"); // (its own cloud: the engine's fog is not in the built game)
        void Mist(Vector3 p, float dt)
        {
            float h = Chapter3.Hour, high = Mathf.InverseLerp(110f, 220f, p.y), time = h < 12f ? Mathf.InverseLerp(10.5f, 7f, h) : Mathf.InverseLerp(17f, 20f, h);
            mist = Mathf.MoveTowards(mist, high * Mathf.Max(0.05f, time), dt * 0.12f);
            RenderSettings.fogStartDistance = Mathf.Lerp(320f, 30f, mist); RenderSettings.fogEndDistance = Mathf.Lerp(3300f, 600f, mist);
            float cl = main != null ? main.Fog : 0f; Color fc = RenderSettings.fogColor; Shader.SetGlobalVector(CloudId, new Vector4(3f, Mathf.Lerp(160f, 46f, cl), Mathf.Clamp01(cl * 1.6f), 0f)); Shader.SetGlobalColor(CloudColorId, fc);
        }

        public static string Region(Vector3 p)
        {
            float px = G3.PixelX(p.x), py = G3.PixelY(p.z);
            if (py < 202f) return "LA LLANURA DE TEBAS";
            if (py < 392f) return "LA LLANURA DE PLATEA";
            if (py > 690f) return "LA TIERRA DE MEGARA";
            if (py > 548f && py < 604f && px > 300f && px < 372f) return "EL PASO DEL CITERON";
            return py > 577f ? "LA LADERA SUR DEL CITERON" : px < 262f ? "EL SENDERO DE LOS PASTORES" : px > 392f ? "EL BOSQUE DEL CITERON" : "EL CAMINO DEL PASO";
        }

        void Places(Vector3 p)
        {
            float px = G3.PixelX(p.x), py = G3.PixelY(p.z); string now = "", name = "";
            foreach (var pl in G3.Places) { float r = pl.R + 3f; if ((px - pl.X) * (px - pl.X) + (py - pl.Y) * (py - pl.Y) < r * r) { now = pl.Id; name = pl.Name; break; } }
            if (now == inPlace) return;
            inPlace = now; if (now == "") return;
            bool first = Found.Add(now); if (player.IsGrounded && (main == null || !main.Fighting || !Chapter3Main.Leads)) rest = p;
            if (main != null && (main.InScene || main.Fighting || bannerOff > 0f)) { if (first) Chapter3Map.Instance?.Rebuild(); return; }
            if (first) Chapter3Map.Instance?.Rebuild();
            if (now == "electra" && first) return; // (the opening says it)
            hud?.ShowBanner(name, first ? "LUGAR DESCUBIERTO  (" + Found.Count + " DE " + G3.Places.Length + ")" : Region(p), new Color(1f, 0.8f, 0.25f)); bannerOff = Time.time + 3.2f;
            if (first) Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.3f);
            Debug.Log($"[CH3] reached {name} at {p}");
        }

        /// <summary>A home's door opens as one comes up to it and shuts behind him; inside, its roof hides and its hearth is lit.</summary>
        void Homes(Vector3 p)
        {
            Gladiator.Town.HouseInterior inside = null;
            foreach (var h in Chapter1Places.PortHomes)
            {
                if (h == null) continue;
                if (h.Contains(p)) inside = h;
                var dr = h.Door; if (dr == null) continue;
                Vector3 c = dr.Center; float dd = (new Vector3(p.x - c.x, 0f, p.z - c.z)).magnitude, dy = Mathf.Abs(p.y - c.y);
                if (dd < 1.9f && dy < 1.6f && !dr.IsOpen) dr.SetOpen(true); else if (dr.IsOpen && dd > 4.5f) dr.SetOpen(false);
                if (inside == null && dd < 2.4f && dy < 1.6f) inside = h;
            }
            if (inside == homeIn) return;
            if (homeIn != null) { homeIn.ShowUpper(true); homeIn.SetLights(false); }
            homeIn = inside;
            if (homeIn != null) { homeIn.ShowUpper(false); homeIn.SetLights(true); }
        }

        public static bool Off(Vector3 p)
        {
            float px = G3.PixelX(p.x), py = G3.PixelY(p.z);
            return px < 8f || px > G3.W - 9f || py < 6f || py > G3.H - 8f || p.y < Chapter3Land.HeightAt(p.x, p.z) - 3f;
        }
        void Bounds(Vector3 p, float dt)
        {
            if (!player.IsAlive) return;
            Vector3 feet = p - Vector3.up * player.RideLift;
            if (Off(feet)) { PutBack++; hud?.ShowMessage("POR AHI NO SE PUEDE SEGUIR", 2f); Put(player, safe); Debug.Log($"[CH3] off the land at {p}: back to {safe}"); return; }
            if ((safeT -= dt) > 0f) return;
            safeT = 1f; if (player.IsGrounded) safe = feet + Vector3.up * 0.2f;
        }

        public static void Put(Fighter f, Vector3 at)
        {
            if (f.InActivity) f.StopActivity();
            Chapter3Land.Instance?.Prepare(at);
            f.Controller.enabled = false; f.transform.position = at + Vector3.up * f.RideLift; f.Controller.enabled = true;
        }
    }

    // =====================================================================================================================
    /// <summary>"-ch3test": the three ways from Thebes to Megara on foot at speed and one on horseback (solid, walkable
    /// ground, frames), a picture of every place, a house, the map, the edges and a fall. "-ch3shots": the pictures alone;
    /// "-ch3ways": the ways alone (with "-ch3a", "-ch3b" or "-ch3c", a third of them, to run them at the same time).</summary>
    public class Chapter3AutoTest : MonoBehaviour
    {
        static bool Has(string a) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), a) >= 0;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!Has("-ch3test") || FindAnyObjectByType<Chapter3AutoTest>() != null) return;
            var go = new GameObject("Chapter3AutoTest"); DontDestroyOnLoad(go); go.AddComponent<Chapter3AutoTest>();
        }
        static void Log(string s) => Debug.Log("[CH3TEST] " + s);
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }
        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_ch3_" + name + ".png"), tex.EncodeToPNG()); Destroy(tex);
        }
        Fighter pl; ArenaCamera cam; int fails;
        void Check(bool ok, string what) { if (!ok) fails++; Log((ok ? "ok   " : "FAIL ") + what); }

        IEnumerator View(string name, Vector3 at, Vector3 look)
        {
            float g = Chapter3Land.HeightAt(at.x, at.z) + 1.5f; if (at.y < g) at.y = g;
            cam.enabled = false; Chapter3Land.Instance.Viewer = cam.transform; cam.transform.position = at; cam.transform.rotation = Quaternion.LookRotation(look - at);
            Chapter3Land.Instance.Prepare(at); yield return Wait(0.9f); yield return Shot(name); cam.enabled = true; Chapter3Land.Instance.Viewer = pl.transform;
        }

        IEnumerator Run(string label, bool riding, params string[] roads)
        {
            var lines = new List<List<float[]>>();
            foreach (var id in roads) foreach (var r in G3.Roads) if (r.Id == id.TrimStart('-')) { var l = G1.Line(r.Pts); if (id[0] == '-') l.Reverse(); lines.Add(l); }
            int Near(List<float[]> l, float[] q) { int b = 0; float bd = 1e9f; for (int i = 0; i < l.Count; i++) { float d = (l[i][0] - q[0]) * (l[i][0] - q[0]) + (l[i][1] - q[1]) * (l[i][1] - q[1]); if (d < bd) { bd = d; b = i; } } return b; }
            for (int i = 0; i + 1 < lines.Count; i++)
            {
                var a = lines[i]; var b = lines[i + 1]; int cut = Near(a, b[0]), from = Near(b, a[a.Count - 1]);
                float da = Mathf.Abs(a[cut][0] - b[0][0]) + Mathf.Abs(a[cut][1] - b[0][1]), db = Mathf.Abs(b[from][0] - a[a.Count - 1][0]) + Mathf.Abs(b[from][1] - a[a.Count - 1][1]);
                if (da <= db) a.RemoveRange(cut + 1, a.Count - cut - 1); else b.RemoveRange(0, from);
            }
            var way = new List<Vector2>(); foreach (var l in lines) foreach (var q in l) way.Add(new Vector2(G3.WorldX(q[0]), G3.WorldZ(q[1])));
            pl.Health.Heal(pl.Health.Max);
            if (!riding) { Chapter3Director.Put(pl, new Vector3(way[0].x, Chapter3Land.HeightAt(way[0].x, way[0].y) + 0.2f, way[0].y)); yield return Wait(0.5f); }
            float speed = pl.MoveSpeed; if (riding) Time.timeScale = 3f; else { pl.MoveSpeed = 12f; Time.timeScale = 4f; }
            float t0 = Time.time, real = 0f, worst = 0f, len = 0f, stuck = 0f, sink = 0f, off = 0f, air = 0f, hi = -99f, lo = 999f, hp0 = pl.Health.Current; int frames = 0, stops = 0, k = 1, back0 = Chapter3Director.Instance.PutBack; Vector3 last = pl.transform.position;
            while (k < way.Count && Time.time - t0 < 900f)
            {
                Vector3 p = pl.transform.position, to = new Vector3(way[k].x - p.x, 0f, way[k].y - p.z);
                if (to.magnitude < (riding ? 6f : 3.5f)) { k++; continue; }
                pl.Move(to.normalized); pl.SetFacing(to); yield return null;
                frames++; real += Time.unscaledDeltaTime; worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                p = pl.transform.position; p.y -= pl.RideLift; float g = Chapter3Land.HeightAt(p.x, p.z);
                sink = Mathf.Min(sink, p.y - g); off = Mathf.Max(off, p.y - g); hi = Mathf.Max(hi, p.y); lo = Mathf.Min(lo, p.y); if (!pl.IsGrounded) air += Time.deltaTime;
                Vector3 m = p - last; m.y = 0f; len += m.magnitude; last = p;
                if (m.magnitude < Time.deltaTime * 1.5f) stuck += Time.deltaTime; else stuck = 0f;
                if (stuck > 2f)
                {
                    stops++; stuck = 0f; string by = "";
                    foreach (var c in Physics.OverlapSphere(p + to.normalized * 0.9f + Vector3.up * 0.9f, 0.8f, ~0, QueryTriggerInteraction.Ignore)) if (!c.transform.IsChildOf(pl.transform)) by += " " + c.name + "/" + c.bounds.center;
                    Log($"{label}: stopped at px ({G3.PixelX(p.x):0.0},{G3.PixelY(p.z):0.0}) point {k}/{way.Count}, {p}: {by}");
                    if (stops <= 3) { cam.SnapToTarget(); yield return Shot("alto_" + label.Replace(' ', '_') + stops); }
                    k = Mathf.Min(way.Count - 1, k + 6); if (stops > 12) break;
                    Chapter3Director.Put(pl, new Vector3(way[k].x, Chapter3Land.HeightAt(way[k].x, way[k].y) + 0.3f, way[k].y));
                }
            }
            pl.Move(Vector3.zero); pl.MoveSpeed = speed; Time.timeScale = 1f;
            Check(k >= way.Count && stops == 0 && sink > -0.6f && Chapter3Director.Instance.PutBack == back0, $"{label}: {len:0} m, point {k}/{way.Count}, stops {stops}, height {lo:0}..{hi:0}, feet {sink:0.00}..{off:0.00} from the land, in the air {air:0.0} s, life lost {hp0 - pl.Health.Current:0}, {frames / Mathf.Max(0.01f, real):0} frames/s, worst {worst * 1000f:0} ms");
            yield return Wait(0.5f);
        }

        IEnumerator Start()
        {
            yield return Wait(1.5f); float t0 = Time.realtimeSinceStartup;
            if (Has("-ch3main")) { gameObject.AddComponent<Chapter3MainTest>(); yield break; }
            Chapter3Main.Off = true; Chapter3.StartOffline();
            while (Chapter3Director.Instance == null && Time.realtimeSinceStartup - t0 < 90f) yield return null;
            yield return Wait(3f);
            var boot = FindAnyObjectByType<ArenaBootstrap>(); pl = boot != null ? boot.Player : null; cam = FindAnyObjectByType<ArenaCamera>();
            if (pl == null || cam == null) { Log("FAIL no player"); Application.Quit(1); yield break; }
            Log($"loaded in {Time.realtimeSinceStartup - t0:0.0} s; at {pl.transform.position} grounded={pl.IsGrounded}; {HorseRide.All.Count} horses");
            yield return Wait(Has("-ch3ways") ? 0f : 7f); yield return Shot("00_salida");
            foreach (var c in FindObjectsByType<PlayerController>(FindObjectsSortMode.None)) c.enabled = false;
            if (!Has("-ch3ways")) yield return Pictures();
            if (!Has("-ch3shots"))
            {
                Chapter3.Hour = 9f; int part = Has("-ch3a") ? 1 : Has("-ch3b") ? 2 : Has("-ch3c") ? 3 : 0;
                if (part == 0 || part == 1) {
                yield return Run("EL PASO", false, "plain", "pass", "down");
                yield return Run("EL BOSQUE", false, "woods");
                }
                if (part == 0 || part == 2) {
                yield return Run("LOS PASTORES", false, "plataea", "shepherds");
                yield return Run("LA CUMBRE", false, "summit");
                yield return Run("VADO DEL ESTE", false, "farmway"); yield return Run("VADO DEL ESTE B", false, "eastford"); yield return Run("VADO DEL OESTE", false, "westford"); yield return Run("CAMINO VIEJO", false, "oldroad");
                foreach (var id in new[] { "springway", "actaeonway", "denway", "fortway" }) yield return Run(id, false, id);
                }
                if (part == 0 || part == 3) {
                // on horseback, the cart road from end to end
                Chapter3Director.Put(pl, Chapter3.StartPos); yield return Wait(0.5f); HorseRide h = null; float bd = 1e9f;
                foreach (var q in HorseRide.All) if (q != null && !q.Wagon) { float d = (q.transform.position - pl.transform.position).magnitude; if (d < bd) { bd = d; h = q; } }
                if (h != null)
                {
                    Log($"nearest horse to the start: {bd:0} m");
                    Chapter3Director.Put(pl, h.transform.position + h.transform.right * 1.6f + Vector3.up * 0.2f); yield return Wait(0.6f); pl.TryMount(h); yield return Wait(2.5f);
                    Check(pl.Mounted != null, "on a horse"); Chapter3Director.Put(pl, Chapter3Land.At(329f, 40f, 0.2f)); yield return Wait(1f);
                    if (pl.Mounted != null) { yield return Run("EL PASO A CABALLO", true, "plain", "pass", "down"); pl.Dismount(); yield return Wait(2f); }
                }
                // the edge: put back; a fall: down and up again
                Chapter3Director.Put(pl, Chapter3Land.At(300f, 60f, 0.2f)); yield return Wait(2f); int b0 = Chapter3Director.Instance.PutBack;
                pl.Controller.enabled = false; pl.transform.position = Chapter3Land.At(5f, 60f, 1f); pl.Controller.enabled = true; yield return Wait(1f);
                Check(Chapter3Director.Instance.PutBack > b0 && G3.PixelX(pl.transform.position.x) > 100f, "past the edge: put back");
                pl.Health.TakeDamage(pl.Health.Max * 2f); yield return Wait(1.2f); bool dn = Chapter3Director.Instance.Down; Chapter3Director.Instance.Respawn(); yield return Wait(1f);
                Check(dn && !Chapter3Director.Instance.Down && pl.Health.Current > 1.5f, "a fall: down, and up again");
                }
            }
            Log(fails == 0 ? "DONE PASS" : $"DONE {fails} FAILS"); Application.Quit(0);
        }

        IEnumerator Pictures()
        {
            Chapter3.Hour = 10.5f; pl.Health.Unkillable = true; Vector3 A(float x, float y, float up = 0f) => Chapter3Land.At(x, y, up);
            foreach (var p in G3.Places)
            {
                Vector3 c = A(p.X, p.Y); float r = p.R * G3.Cell, d = Mathf.Max(24f, r * 1.25f);
                Chapter3Director.Put(pl, c + new Vector3(0f, 0.3f, p.Id == "electra" ? 0f : -3f));
                // from the side the road comes from, and from above
                float a = p.Id == "megara" || p.Id == "heads" ? 0f : p.Id == "electra" ? 180f : p.Id == "nymphs" ? 150f : p.Id == "eleutherae" ? 270f : 200f; Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                yield return View(p.Id, c + dir * d + Vector3.up * d * 0.28f, c + Vector3.up * 2f);
                yield return View(p.Id + "_alto", c + dir * d * 1.5f + Vector3.up * d * 1.1f, c);
            }
            // the look of the land
            yield return View("v_llanura", A(329f, 42f, 4f), A(300f, 200f, 60f));
            yield return View("v_trigo", A(343f, 84f, 1.7f), A(356f, 84f, 1.2f));
            yield return View("v_citeron", A(300f, 330f, 30f), A(320f, 560f, 60f));
            yield return View("v_platea", A(262f, 300f, 60f), A(185f, 350f, 0f));
            yield return View("v_curvas", A(300f, 398f, 90f), A(345f, 470f, 0f));
            yield return View("v_bosque", A(441f, 409f, 2.5f), A(456f, 432f, 4f));
            yield return View("v_cornisa", A(150f, 512f, 3f), A(168f, 536f, 5f));
            yield return View("v_paso", A(334f, 545f, 6f), A(334f, 590f, 6f));
            yield return View("v_paso_norte", A(335f, 556f, 18f), A(320f, 300f, 0f));
            yield return View("v_paso_sur", A(337f, 604f, 14f), A(300f, 780f, 0f));
            yield return View("v_cumbre_norte", A(132f, 575f, 7f), A(250f, 300f, 0f));
            yield return View("v_cumbre_sur", A(134f, 586f, 9f), A(300f, 800f, 0f));
            yield return View("v_borde_este", A(500f, 300f, 30f), A(576f, 320f, 30f)); yield return View("v_borde_oeste", A(70f, 520f, 40f), A(0f, 540f, 40f));
            yield return View("v_vado", A(436f, 194f, 4f), A(431f, 210f, 0f));
            // a house of Plataea, from inside
            var homes = Chapter1Places.PortHomes; Log($"homes: {homes.Count} storeys, {Chapter1Places.Homes3} houses to go into, {Chapter1Places.Houses3} shut");
            if (homes.Count > 0) { Chapter3Director.Put(pl, homes[0].transform.position + Vector3.up * 0.4f); yield return Wait(1.5f); cam.SnapToTarget(); yield return Wait(0.5f); Log($"home: inside={Chapter3Director.Instance.HomeIn != null} at {pl.transform.position} lot {homes[0].Lot.Center} grounded={pl.IsGrounded}"); yield return Shot("casa_dentro"); }
            // as one plays it: behind the player on the road
            foreach (var q in new[] { new Vector3(313f, 100f, 200f), new Vector3(185f, 346f, 180f), new Vector3(368f, 468f, 260f), new Vector3(334f, 560f, 180f) })
            { Chapter3Director.Put(pl, A(q.x, q.y, 0.2f)); pl.SetFacing(Quaternion.Euler(0f, q.z, 0f) * Vector3.forward); yield return Wait(1f); cam.SnapToTarget(); yield return Wait(0.6f); yield return Shot("j_" + (int)q.x + "_" + (int)q.y); }
            Chapter3.Hour = 7f; Chapter3Director.Put(pl, A(332f, 530f, 0.2f)); yield return Wait(9f); yield return Shot("niebla_7h");
            Chapter3.Hour = 22f; Chapter3Director.Put(pl, A(185f, 346f, 0.2f)); yield return Wait(2f); yield return Shot("noche_platea"); Chapter3.Hour = 10.5f;
            foreach (var p in G3.Places) Chapter3Director.Instance.Found.Add(p.Id);
            Chapter3Map.Instance.Rebuild(); Chapter3Map.Force = true; yield return Wait(1f); yield return Shot("mapa"); Chapter3Map.Force = false; yield return Wait(0.3f);
        }
    }
}
