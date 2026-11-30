using System.Collections;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// "-modelstest": the generated 3D models (ModelProps). Lines them all up beside the road for a picture, then looks
    /// at the countryside, a city's agora and a gate, measuring the frame rate in each. Lines start with "[MODELSTEST]".
    /// </summary>
    public class ModelsAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-modelstest") < 0) return;
            if (FindAnyObjectByType<ModelsAutoTest>() != null) return;
            var go = new GameObject("ModelsAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<ModelsAutoTest>();
        }

        public static readonly string[] All =
        {
            "olive_tree", "cypress_tree", "boulder_rock", "hoplite_statue", "campfire", "supply_cart",
            "crates_sacks", "broken_column", "bronze_brazier", "weapon_rack", "greek_amphora",
            "greek_bush", "pine_tree", "oak_tree", "persian_tent", "canvas_tent", "greek_house", "greek_house_big", "trireme", "haystack",
            "goat", "sheep", "horse", "xerxes_throne", "grass_tuft", "dry_grass_patch",
        };

        static void Log(string s) { Debug.Log("[MODELSTEST] " + s); }
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_models_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        Camera cam;

        IEnumerator Look(string name, Vector3 from, Vector3 at)
        {
            cam.transform.position = from;
            cam.transform.rotation = Quaternion.LookRotation(at - from);
            yield return Wait(1f);
            int frames = 0; float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 3f) { frames++; yield return null; }
            Log($"FPS {name}: {frames / (Time.realtimeSinceStartup - t0):0}");
            yield return Shot(name);
        }

        /// <summary>A heavy blow from in front: the player's chest tips back and springs up again.</summary>
        IEnumerator FlinchTest()
        {
            var pl = FindAnyObjectByType<Gladiator.Combat.PlayerController>();
            if (pl == null) yield break;
            var pf = pl.Fighter;
            var poser = pf.GetComponentInChildren<Gladiator.Character.HumanoidPoser>();
            var rig = pf.GetComponentInChildren<Gladiator.Character.HumanoidRig>();
            if (poser == null || rig == null) { Log("FLINCH no poser"); yield break; }
            pl.enabled = false;
            Time.timeScale = 1f;
            pf.Move(Vector3.zero);
            yield return Wait(0.6f);
            var chest = rig.Bones[Gladiator.Character.SomaSkeleton.Chest];
            Vector3 up0 = chest.up;
            poser.TestFlinch(pf.transform.position + pf.transform.forward * 2f, true);
            float most = 0f, peakAt = 0f, settled = -1f;
            for (float t = 0f; t < 1.2f; t += Time.unscaledDeltaTime)
            {
                float a = Vector3.Angle(up0, chest.up);
                if (a > most) { most = a; peakAt = t; }
                if (settled < 0f && t > peakAt + 0.05f && Mathf.Abs(poser.FlinchNow) < 1f) settled = t;
                yield return null;
            }
            Log($"FLINCH heavy blow: chest tipped {most:0} deg at {peakAt:0.00} s (expected 10-25 within 0.15 s), back by {settled:0.00} s (expected < 0.7)");
            pl.enabled = true;
            Time.timeScale = 0.05f;
        }

        /// <summary>The player gets up on a horse, gallops along the road, stops and gets down.</summary>
        IEnumerator RideTest()
        {
            var pl = FindAnyObjectByType<Gladiator.Combat.PlayerController>();
            if (pl == null) { Log("RIDE no player"); yield break; }
            var pf = pl.Fighter;
            pl.enabled = false;
            // nobody about: the road's fights are not this test's
            var jd = JourneyDirector.Instance;
            if (jd != null) foreach (var en in jd.Encounters) en.Cleared = true;
            foreach (var f in Gladiator.Combat.Fighter.All.ToArray())
                if (f != null && f.IsAlive && f.TeamId != pf.TeamId && !f.Spectator) f.Health.TakeDamage(f.Health.Current + 1f);
            if (pf.KnockedOut || pf.Health.Current < pf.Health.Max) pf.Health.Heal(pf.Health.Max);
            Vector3 rp = Journey.OnRoad(300f, 0f);
            var rgo = ModelProps.Spawn(null, "horse", rp + new Vector3(0f, 0f, 1.5f), 2.05f, -90f); // facing +x, along the road
            AnimalLife.Add(rgo, "horse", AnimalLife.Kind.Tethered);
            var hr = Gladiator.Combat.HorseRide.Make(rgo, null);
            var cc = pf.Controller;
            Vector3 c0 = cc != null ? cc.center : Vector3.zero;
            if (cc != null) cc.enabled = false;
            pf.transform.position = rp + new Vector3(0f, 0.05f, 0.3f);
            if (cc != null) cc.enabled = true;
            Time.timeScale = 1f;
            yield return Wait(0.4f);
            bool near = Gladiator.Combat.HorseRide.Nearest(pf.transform.position, 2.6f) == hr;
            bool mounted = pf.TryMount(hr);
            Vector3 start = pf.transform.position;
            float topSpeed = 0f;
            for (float t = 0f; t < 3f; t += Time.unscaledDeltaTime)
            {
                pf.Move(Vector3.right);
                topSpeed = Mathf.Max(topSpeed, pf.RideSpeedNow);
                yield return null;
            }
            float dist = pf.transform.position.x - start.x;
            Vector3 under = hr != null ? hr.transform.position - pf.transform.position : Vector3.one * 9f; under.y = 0f;
            Time.timeScale = 0.05f;
            Vector3 rpos = pf.transform.position;
            cam.transform.position = rpos + new Vector3(1.5f, 1.2f, -6.5f);
            cam.transform.rotation = Quaternion.LookRotation(rpos + Vector3.up * 0.4f - cam.transform.position);
            yield return Shot("1l_a_caballo");
            Time.timeScale = 1f;
            for (float t = 0f; t < 2.5f; t += Time.unscaledDeltaTime) { pf.Move(Vector3.zero); yield return null; }
            float stopped = pf.RideSpeedNow;
            pf.Dismount();
            yield return Wait(0.5f);
            bool restored = cc == null || (cc.center - c0).sqrMagnitude < 1e-4f;
            bool free = hr != null && hr.Rider == null && pf.Mounted == null;
            Log($"RIDE near {near}, mounted {mounted}, galloped {dist:0.0} m in 3 s (top {topSpeed:0.0} m/s), horse under rider {under.magnitude:0.00} m, " +
                $"stopped {stopped:0.0} m/s, dismounted {free}, grounded {pf.IsGrounded}, capsule restored {restored}");
            Time.timeScale = 0.05f;
            pl.enabled = true;
            if (rgo != null) Destroy(rgo);
        }

        IEnumerator Start()
        {
            yield return Wait(1.5f);
            Corinth.SkipStay = true;
            Journey.StartOffline(0);
            float t0 = Time.realtimeSinceStartup;
            while (JourneyDirector.Instance == null && Time.realtimeSinceStartup - t0 < 60f) yield return null;
            yield return Wait(2f);
            var boot = FindAnyObjectByType<ArenaBootstrap>();
            if (JourneyDirector.Instance == null || boot == null) { Log("FAIL no road"); Application.Quit(1); yield break; }
            Time.timeScale = 0.05f; // everybody nearly still while the pictures are taken

            int found = 0;
            foreach (var n in All) if (ModelProps.Has(n)) found++; else Log("MISSING " + n);
            Log($"MODELS found {found}/{All.Length}, placed on the road {ModelProps.Placed} (expected > 100)");

            var ac = FindAnyObjectByType<ArenaCamera>();
            if (ac != null) ac.enabled = false;
            cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();

            // the gallery: every model in a row beside the start of the road
            var gal = new GameObject("Gallery").transform;
            float[] h = { 4f, 6f, 1.4f, 4.2f, 0.8f, 1.9f, 1.2f, 3f, 1.6f, 1.9f, 0.75f, 1.1f, 6f, 5f, 2.6f, 2f, 4f, 6f, 6f, 2.2f, 0.9f, 0.9f, 2.1f, 2.4f, 0.6f, 0.8f };
            float x = 30f;
            for (int i = 0; i < All.Length; i++)
            {
                var sz = ModelProps.SizeOf(All[i], h[i]);
                x += sz.x * 0.5f + 0.8f;
                ModelProps.Spawn(gal, All[i], Journey.OnRoad(x, -2f), h[i], 180f);
                x += sz.x * 0.5f + 0.8f;
            }
            Vector3 mid = Journey.OnRoad(30f + (x - 30f) * 0.5f, -2f);
            yield return Look("1_galeria", mid + new Vector3(0f, 3.2f, 13f), mid + Vector3.up * 1.5f);
            Vector3 left = Journey.OnRoad(30f + (x - 30f) * 0.25f, -2f), right = Journey.OnRoad(30f + (x - 30f) * 0.75f, -2f);
            yield return Look("2_galeria_izq", left + new Vector3(0f, 2.2f, 7f), left + Vector3.up * 1.2f);
            yield return Look("3_galeria_der", right + new Vector3(0f, 2f, 7f), right + Vector3.up * 1f);
            // the weapon rack close up (built in boxes: the spears rest on the rail and the top bar)
            {
                Vector3 rp = Journey.OnRoad(x + 8f, -2f);
                ModelProps.Spawn(gal, "weapon_rack", rp, 1.9f, 20f);
                yield return Look("3b_estante", rp + new Vector3(1.2f, 1.7f, 3.4f), rp + Vector3.up * 1.1f);
                yield return Look("3c_estante_lado", rp + new Vector3(3.4f, 1.4f, 0.6f), rp + Vector3.up * 1.1f);
            }
            // the second batch, further along
            var gal2 = new GameObject("Gallery2").transform;
            float x2 = 120f;
            for (int i = 11; i < All.Length; i++)
            {
                var sz = ModelProps.SizeOf(All[i], h[i]);
                x2 += sz.x * 0.5f + 1.2f;
                ModelProps.Spawn(gal2, All[i], Journey.OnRoad(x2, -3f), h[i], 180f);
                x2 += sz.x * 0.5f + 1.2f;
            }
            float span = x2 - 120f;
            for (int k = 0; k < 3; k++)
            {
                Vector3 c = Journey.OnRoad(120f + span * (k + 0.5f) / 3f, -3f);
                yield return Look("1" + (char)('d' + k) + "_tanda2", c + new Vector3(0f, 4f, 16f), c + Vector3.up * 2f);
            }
            // the third batch: the animals and the throne, from the front and from the side
            var gal3 = new GameObject("Gallery3").transform;
            Vector3 g3 = Journey.OnRoad(200f, -2f);
            for (int i = 20; i < All.Length; i++)
                ModelProps.Spawn(gal3, All[i], g3 + new Vector3((i - 20) * 2.6f, 0f, 0f), h[i], 0f);
            Vector3 g3m = g3 + new Vector3(3.9f, 0f, 0f);
            yield return Look("1g_tanda3_frente", g3m + new Vector3(0f, 1.8f, -8f), g3m + Vector3.up * 0.9f);
            yield return Look("1h_tanda3_lado", g3m + new Vector3(-9f, 1.8f, -1f), g3m + Vector3.up * 0.9f);
            Destroy(gal3.gameObject);
            // the animals' poses: head up, grazing, two steps of the walk, from the side
            var gal4 = new GameObject("Gallery4").transform;
            string[] beasts = { "goat", "sheep", "horse" };
            float[] bh = { 0.9f, 0.9f, 2.1f };
            for (int i = 0; i < 3; i++)
                for (int k = 0; k < 5; k++)
                {
                    float yaw = beasts[i] == "sheep" ? 0f : 90f; // all side-on to the camera
                    var go = ModelProps.Spawn(gal4, beasts[i], g3 + new Vector3(k * 2.8f, 0f, i * 3f), bh[i], yaw);
                    // head up, grazing, a step of the walk, a stride of the run, and the horse rearing
                    int set = k <= 1 ? 0 : k == 2 ? 1 : k == 3 ? 2 : beasts[i] == "horse" ? 3 : 2;
                    AnimalLife.ShowFrame(go, beasts[i], set, k == 0 ? 0 : k == 1 ? 5 : k == 2 ? 2 : k == 3 ? 1 : beasts[i] == "horse" ? 4 : 4);
                }
            Vector3 g4m = g3 + new Vector3(5.6f, 0f, 3f);
            yield return Look("1i_animales_poses", g4m + new Vector3(0f, 2.5f, -14f), g4m + Vector3.up * 0.7f);
            Destroy(gal4.gameObject);
            // a fright: a flock and a tethered horse; something frightens one sheep, the whole flock runs, the horse rears
            var gal5 = new GameObject("Gallery5").transform;
            Vector3 fc = g3 + new Vector3(0f, 0f, 9f);
            var flock = new System.Collections.Generic.List<AnimalLife>();
            for (int k = 0; k < 6; k++)
            {
                var go = ModelProps.Spawn(gal5, "sheep", fc + new Vector3((k % 3) * 1.6f, 0f, (k / 3) * 1.4f), 0.9f, k * 40f);
                var a = AnimalLife.Add(go, "sheep", AnimalLife.Kind.Grazer);
                if (a != null) { a.enabled = true; flock.Add(a); }
            }
            var hgo = ModelProps.Spawn(gal5, "horse", fc + new Vector3(7f, 0f, 0.5f), 2.1f, 90f);
            var horse = AnimalLife.Add(hgo, "horse", AnimalLife.Kind.Tethered);
            if (horse != null) horse.enabled = true;
            cam.transform.position = fc + new Vector3(2f, 4f, -11f);
            cam.transform.rotation = Quaternion.LookRotation(fc + new Vector3(2f, 0.5f, 3f) - cam.transform.position);
            Time.timeScale = 1f;
            yield return Wait(0.5f);
            if (flock.Count > 0) flock[0].Scare(fc + new Vector3(1.6f, 0f, -3f));
            if (horse != null) horse.Scare(fc + new Vector3(7f, 0f, -3f));
            yield return Wait(0.5f);
            bool reared = horse != null && horse.Rearing;
            yield return Wait(0.7f);
            Time.timeScale = 0.05f;
            yield return Shot("1k_susto");
            Time.timeScale = 1f;
            yield return Wait(1.5f);
            int fleeing = 0; float moved = 0f;
            foreach (var a in flock) { if (a.Fleeing) fleeing++; moved += Vector3.Distance(a.transform.position, a.Home); }
            Log($"FRIGHT flock {flock.Count}, fleeing {fleeing}, moved {(flock.Count > 0 ? moved / flock.Count : 0f):0.0} m, horse reared {reared}");
            Time.timeScale = 0.05f;
            Destroy(gal5.gameObject);
            yield return RideTest();
            yield return FlinchTest();
            Vector3 gr = Journey.OnRoad(260f, 0f);
            yield return Look("1j_pasto", gr + new Vector3(0f, 1.6f, 6f), gr + new Vector3(8f, 0f, 14f));
            Destroy(gal2.gameObject);
            Destroy(gal.gameObject);

            // the countryside (olive trees, rocks, ruins) and a city
            float cx = 220f;
            yield return Look("4_campo", Journey.OnRoad(cx, 0f) + new Vector3(-14f, 4f, 2f), Journey.OnRoad(cx + 20f, 0f) + Vector3.up * 1.5f);
            var st = Journey.Stops[2];
            yield return Look("5_agora", new Vector3(st.X - 6f, 3.5f, 2f), new Vector3(st.X + 4f, 1.5f, -12f));
            yield return Look("6_estatua", new Vector3(st.X + 7f, 2.2f, 2f), new Vector3(st.X + 12f, 2.2f, 8.5f));
            yield return Look("7_puerta", new Vector3(st.X - st.HalfLen + 14f, 3f, 0f), new Vector3(st.X - st.HalfLen, 2f, 0f));
            yield return Look("8_calle", new Vector3(st.X - 40f, 3f, 0f), new Vector3(st.X - 25f, 2.5f, 8f));
            var cor = Journey.Stops[3];
            yield return Look("9_campamento_aliado", new Vector3(cor.X + cor.HalfLen + 4f, 3.5f, 0f), new Vector3(cor.X + cor.HalfLen + 26f, 1f, 10f));
            Vector3 coast = Journey.OnRoad(1120f, 0f);
            yield return Look("10_istmo", coast + new Vector3(0f, 5f, 2f), coast + new Vector3(15f, -1f, -40f));
            Time.timeScale = 1f;
            Log("DONE");
            Application.Quit(0);
        }
    }
}
