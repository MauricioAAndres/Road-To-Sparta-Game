using System.Collections;
using Gladiator.Combat;
using Gladiator.Core;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// "-camptest": the road's night and camps. Checks the keys (I: the panel, Tab: lock on), an enemy camp by the road
    /// (six men sitting round the fire who wake when the hoplites come near), the messenger who stops at nightfall,
    /// camping until dawn from the panel (everybody healed, the clock at 8:00), a rest of two hours by day, no camping
    /// with enemies near, and the tents standing the right way up. Lines start with "[CAMPTEST]".
    /// </summary>
    public class CampAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-camptest") < 0) return;
            if (FindAnyObjectByType<CampAutoTest>() != null) return;
            var go = new GameObject("CampAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<CampAutoTest>();
        }

        static void Log(string s) { Debug.Log("[CAMPTEST] " + s); }
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_camp_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        static void Put(Fighter f, Vector3 at)
        {
            if (f == null) return;
            if (f.InActivity) f.StopActivity();
            if (f.Controller != null) f.Controller.enabled = false;
            f.transform.position = at;
            if (f.Controller != null) f.Controller.enabled = true;
        }

        ArenaBootstrap boot;
        JourneyDirector dir;

        /// <summary>The messenger at <paramref name="at"/>, the player just before him, the escort round them.</summary>
        void Party(Vector3 at)
        {
            Vector3 fwd = Journey.Tangent(at.x), right = Vector3.Cross(Vector3.up, fwd);
            Put(boot.Messenger, at);
            Put(boot.Player, at + fwd * 3f + right * 0.5f);
            for (int i = 0; i < boot.Allies.Count; i++) Put(boot.Allies[i], at + ArenaBootstrap.EscortSlot(i, fwd, right));
        }

        IEnumerator Start()
        {
            // the keys
            InputBindings.Load();
            Log($"KEYS info={InputBindings.Short(GameAction.Info)} (expected I) lock on has tab={InputBindings.Short(GameAction.LockOn).Contains("TAB") || HasTab()} (expected True)");

            yield return Wait(1.5f);
            Corinth.SkipStay = true;
            Journey.StartOffline(0);
            float t0 = Time.realtimeSinceStartup;
            while (JourneyDirector.Instance == null && Time.realtimeSinceStartup - t0 < 60f) yield return null;
            yield return Wait(2f);
            dir = JourneyDirector.Instance;
            boot = FindAnyObjectByType<ArenaBootstrap>();
            if (dir == null || boot == null) { Log("FAIL no road"); Application.Quit(1); yield break; }
            var pl = boot.Player;
            var cam = FindAnyObjectByType<ArenaCamera>();
            Log($"START hour {Journey.Clock(Journey.Hour)} (expected 08:00)");

            // ---- an enemy camp: the first encounter of the road made into one
            JourneyDirector.Encounter e = null;
            foreach (var en in dir.Encounters) if (!en.Cleared && !en.InCity) { e = en; break; }
            dir.MakeCamp(e, 1f);
            Party(Journey.OnRoad(e.X - 80f));
            float tw = Time.realtimeSinceStartup;
            while (!e.Started && Time.realtimeSinceStartup - tw < 10f) yield return null;
            yield return Wait(2.5f);
            int sitting = 0, aiOff = 0; float nearest = 999f;
            foreach (var f in e.Foes)
            {
                if (f == null) continue;
                if (f.InActivity && f.ActivityKind == Fighter.ActSitGround) sitting++;
                var ai = f.GetComponent<EnemyAI>(); if (ai != null && !ai.enabled) aiOff++;
                nearest = Mathf.Min(nearest, Vector3.Distance(f.transform.position, pl.transform.position));
            }
            Log($"CAMP {e.Name} started={e.Started} props={e.Props != null} foes {e.Foes.Count} (expected 6) sitting {sitting} (expected 6) waiting ai {aiOff} (expected 6), nearest to the player {nearest:0} m (expected > 60) awake={e.Awake} (expected False)");
            // a look at the camp from the road
            Party(Journey.OnRoad(e.X - 48f));
            yield return Wait(1f);
            if (cam != null) { cam.FocusOverride = e.Fire + Vector3.up * 0.8f; cam.Distance = 13f; cam.Pitch = 24f; cam.Yaw = Quaternion.LookRotation(e.Back).eulerAngles.y + 160f; }
            yield return Wait(0.8f);
            yield return Shot("01_campamento_enemigo");
            Log($"CAMP still asleep with the hoplites 48 m away: awake={e.Awake} (expected False), messenger waiting={dir.MessengerWaiting}");
            if (cam != null) cam.FocusOverride = null;
            // closer: they wake
            Put(pl, e.Fire + new Vector3(-14f, 0f, -e.Back.z * 3f));
            yield return Wait(1.2f);
            int fighting = 0;
            foreach (var f in e.Foes) { var ai = f != null ? f.GetComponent<EnemyAI>() : null; if (ai != null && ai.enabled && !f.InActivity) fighting++; }
            Log($"WAKE at 14 m: awake={e.Awake} (expected True) up and fighting {fighting} (expected 6)");
            // no camping with them about
            Log($"CAMP BLOCK with enemies near: '{dir.CampBlock()}' (expected HAY ENEMIGOS CERCA)");
            foreach (var f in e.Foes) if (f != null && f.IsAlive) f.Health.TakeDamage(f.Health.Current + 1f);
            yield return Wait(2f);
            Log($"CAMP cleared={e.Cleared} (expected True)");

            // ---- nightfall: the messenger stops out in the country
            Party(Journey.OnRoad(e.X + 40f));
            Journey.Hour = 19.9f;
            yield return Wait(6f);
            var m = boot.Messenger;
            Vector3 mp0 = m.transform.position;
            yield return Wait(3f);
            float moved = Vector3.Distance(m.transform.position, mp0);
            Log($"NIGHT hour {Journey.Clock(Journey.Hour)} halt={dir.NightHalt} (expected True) messenger moved {moved:0.0} m in 3 s (expected ~0) waiting={dir.MessengerWaiting}");
            var hud = FindAnyObjectByType<Gladiator.UI.GameHUD>();
            if (hud != null) hud.InfoOpen = true;
            yield return Wait(0.6f);
            yield return Shot("02_noche_panel");
            // hurt, then camp till dawn
            pl.Health.TakeDamage(pl.Health.Max * 0.5f);
            m.Health.TakeDamage(m.Health.Max * 0.4f);
            // nobody about: the next group on the road may have come into range meanwhile
            foreach (var f in Fighter.All.ToArray()) if (f != null && f.IsAlive && f.TeamId != pl.TeamId && !f.Spectator && Vector3.Distance(f.transform.position, pl.transform.position) < 60f) f.Health.TakeDamage(f.Health.Current + 1f);
            yield return Wait(0.5f);
            Log($"CAMP BLOCK at night with nobody about: '{dir.CampBlock()}' (expected none)");
            dir.TryCamp();
            yield return Wait(2.5f);
            int sat = 0; foreach (var f in Fighter.All) if (f != null && f.TeamId == pl.TeamId && f.InActivity && f.ActivityKind == Fighter.ActSitGround) sat++;
            Log($"CAMPING camping={dir.Camping} (expected True) round the fire sitting {sat} (expected {2 + boot.Allies.Count})");
            if (cam != null) { cam.FocusOverride = pl.transform.position + Vector3.up * 0.8f; cam.Distance = 9f; cam.Pitch = 28f; }
            yield return Wait(0.3f);
            yield return Shot("03_acampada");
            if (cam != null) cam.FocusOverride = null;
            float tc = Time.realtimeSinceStartup;
            while (dir.Camping && Time.realtimeSinceStartup - tc < 15f) yield return null;
            yield return Wait(1f);
            Log($"DAWN hour {Journey.Clock(Journey.Hour)} (expected 08:00) player hp {pl.Health.Current:0}/{pl.Health.Max:0} messenger hp {m.Health.Current:0}/{m.Health.Max:0} (expected full) halt={dir.NightHalt}");
            mp0 = m.transform.position;
            yield return Wait(4f);
            Log($"ON AGAIN messenger moved {Vector3.Distance(m.transform.position, mp0):0.0} m in 4 s (expected > 2)");

            // ---- a rest by day: two hours
            Journey.Hour = 12f;
            dir.TryCamp();
            tc = Time.realtimeSinceStartup;
            yield return Wait(0.5f);
            while (dir.Camping && Time.realtimeSinceStartup - tc < 15f) yield return null;
            Log($"DAY REST 12:00 -> {Journey.Clock(Journey.Hour)} (expected 14:00), camps {dir.Camps} (expected 2)");
            Log("DONE");
            Application.Quit(0);
        }

        static bool HasTab()
        {
            // the lock-on's keyboard keys (Short shows only the first)
            var t = typeof(InputBindings).GetField("kb", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var lists = t != null ? t.GetValue(null) as System.Collections.Generic.List<string>[] : null;
            return lists != null && lists[(int)GameAction.LockOn].Contains("kb:tab");
        }
    }
}
