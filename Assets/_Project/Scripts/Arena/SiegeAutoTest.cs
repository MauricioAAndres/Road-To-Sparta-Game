using System.Collections;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// "-siegetest": from Thebes to Megara and its siege. A body left on the road stays until the next city; in Megara
    /// the messenger waits on the agora; sleeping there (the I panel) brings the dawn and the Persian army with ladders;
    /// they climb and jump in, a ladder is thrown down and raised again; the test then helps the defence to the end
    /// (Megara holds, the gate opens, the road goes on). Also: the compass and the red health bar.
    /// Lines start with "[SIEGETEST]".
    /// </summary>
    public class SiegeAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-siegetest") < 0) return;
            if (FindAnyObjectByType<SiegeAutoTest>() != null) return;
            var go = new GameObject("SiegeAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<SiegeAutoTest>();
        }

        static void Log(string s) { Debug.Log("[SIEGETEST] " + s); }
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_siege_" + name + ".png");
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
        void Party(Vector3 at)
        {
            Vector3 fwd = Journey.Tangent(at.x), right = Vector3.Cross(Vector3.up, fwd);
            Put(boot.Messenger, at);
            Put(boot.Player, at + fwd * 3f + right * 0.5f);
            for (int i = 0; i < boot.Allies.Count; i++) Put(boot.Allies[i], at + ArenaBootstrap.EscortSlot(i, fwd, right));
        }

        IEnumerator Start()
        {
            yield return Wait(1.5f);
            Corinth.SkipStay = true;
            Journey.StartOffline(1); // from Thebes
            float t0 = Time.realtimeSinceStartup;
            while (JourneyDirector.Instance == null && Time.realtimeSinceStartup - t0 < 60f) yield return null;
            yield return Wait(2f);
            var dir = JourneyDirector.Instance;
            boot = FindAnyObjectByType<ArenaBootstrap>();
            var hud = FindAnyObjectByType<GameHUD>();
            var pl = boot.Player;
            pl.Health.Unkillable = true;
            Log($"HUD health colour {GameHUD.PlayerColor} (expected red), compass on={hud.Compass != null && hud.Compass.isActiveAndEnabled} target '{hud.Compass?.TargetName}' (expected MEGARA)");

            // stamina: the guard drains it, at zero the guard gives way; a roll costs it
            var guard = boot.SpawnPersian(Journey.OnRoad(445f, -4f), 1, 1);
            var gai = guard.GetComponent<EnemyAI>(); if (gai != null) gai.enabled = false;
            yield return Wait(0.3f);
            float s0 = guard.Stamina;
            guard.SetBlock(true);
            yield return Wait(3f);
            float s1 = guard.Stamina;
            guard.SetBlock(false);
            Log($"STAMINA a Persian holding his shield up 3 s: {s0:0} -> {s1:0} (expected about -18) state {guard.State}");
            yield return Wait(2.5f);
            Log($"STAMINA back to {guard.Stamina:0} after lowering it (expected > {s1:0})");
            guard.Health.TakeDamage(guard.Health.Current + 1f);
            float s2 = pl.Stamina;
            bool rolled = pl.TryDodge(Vector3.right);
            Log($"STAMINA back to {s2:0} after the guard (expected > {s1:0}); roll ok={rolled} -> {pl.Stamina:0} (expected -{Fighter.DodgeCost:0})");
            yield return Wait(1.5f);
            pl.SpendStamina(500f);
            yield return null;
            Log($"STAMINA exhausted: state {pl.State} (expected Stunned) stamina {pl.Stamina:0}");
            var tired = boot.SpawnPersian(Journey.OnRoad(440f, 4f), 1, 0);
            yield return null;
            tired.SetBlock(true);
            yield return Wait(0.5f);
            tired.SpendStamina(500f);
            yield return null;
            Log($"STAMINA a Persian behind his shield worn out: state {tired.State} (expected Stunned)");
            tired.Health.TakeDamage(tired.Health.Current + 1f);
            yield return Wait(3f);

            // a body on the road stays until the next city
            var foe = boot.SpawnPersian(Journey.OnRoad(700f, 3f), 1, 0);
            foe.Health.TakeDamage(foe.Health.Current + 1f);
            Party(Journey.OnRoad(640f));
            yield return Wait(6f);
            Log($"BODY on the road 60 m behind after 6 s: still there={foe != null} (expected True)");

            // Megara
            Party(Journey.OnRoad(Journey.Stops[Journey.SiegeStop].X - 30f));
            float tm = Time.realtimeSinceStartup;
            while (dir.Reached < Journey.SiegeStop && Time.realtimeSinceStartup - tm < 30f) yield return null;
            yield return Wait(1f);
            Log($"MEGARA reached={dir.Reached} body cleared={foe == null} (expected True) siege pending={dir.SiegePending} (expected True)");
            yield return Wait(8f);
            var m = boot.Messenger;
            Vector3 agora = Journey.OnRoad(Journey.Stops[Journey.SiegeStop].X + 8f);
            Log($"AGORA messenger {Vector3.Distance(m.transform.position, agora):0.0} m from the agora (expected < 3), compass '{hud.Compass?.TargetName}' (expected ARISTODEMO), camp line '{dir.CampBlock()}' (expected none)");
            Party(agora);
            // the Theban guard left behind may have followed: nobody about before sleeping
            foreach (var f in Fighter.All.ToArray()) if (f != null && f.IsAlive && f.TeamId != pl.TeamId && !f.Spectator) f.Health.TakeDamage(f.Health.Current + 1f);
            yield return Wait(0.5f);
            dir.TryCamp();
            float ts = Time.realtimeSinceStartup;
            while (dir.Siege == null && Time.realtimeSinceStartup - ts < 20f) yield return null;
            var siege = dir.Siege;
            if (siege == null) { Log("FAIL no siege after sleeping"); Application.Quit(1); yield break; }
            yield return Wait(1f);
            Log($"DAWN hour {Journey.Clock(Journey.Hour)} (expected 08:00) siege running={siege.Running} megarians {siege.Megarians.Count} (expected {MegaraSiege.Levy}) player on the walkway y={pl.transform.position.y:0.0} (expected ~5.5) compass '{hud.Compass?.TargetName}' (expected LA MURALLA)");
            int upWall = 0; foreach (var f in siege.Megarians) if (f != null && f.transform.position.y > 3f) upWall++;
            Log($"WALKWAY megarians up on the wall {upWall} (expected ~{MegaraSiege.Levy / 2}), player grounded={pl.IsGrounded}");

            // the first ladders and climbers
            float tl = Time.realtimeSinceStartup;
            while (siege.Climbed < 2 && Time.realtimeSinceStartup - tl < 90f) yield return null;
            float tl6 = Time.realtimeSinceStartup;
            int up = 0;
            while (Time.realtimeSinceStartup - tl6 < 40f) { up = 0; foreach (var s in siege.Spots) if (s.Planted) up++; if (up >= 6) break; yield return null; }
            Log($"LADDERS up {up}/{siege.Spots.Count} (expected 6), climbed over {siege.Climbed} after {Time.realtimeSinceStartup - tl:0} s, sent {siege.Spawned}, most on one ladder {siege.MostOnLadder} (expected 2)");
            var cam = FindAnyObjectByType<ArenaCamera>();
            MegaraSiege.Spot planted = null; foreach (var s in siege.Spots) if (s.Planted) { planted = s; break; }
            if (cam != null && planted != null)
            {
                cam.FocusOverride = planted.Top + new Vector3(3f, -2.5f, 0f); cam.Distance = 14f; cam.Pitch = 22f;
                cam.Yaw = Quaternion.LookRotation(Vector3.left).eulerAngles.y + 25f;
            }
            yield return Wait(1.2f);
            yield return Shot("01_escaleras");
            // a man on a ladder close up, from the side: hands and feet on the rungs
            {
                Fighter climber = null;
                float tc = Time.realtimeSinceStartup;
                while (climber == null && Time.realtimeSinceStartup - tc < 30f)
                {
                    foreach (var f in Fighter.All) if (f != null && f.IsAlive && f.OnLadder && f.LadderDist > 1.5f && f.LadderDist < 3.5f) { climber = f; break; }
                    if (climber == null) yield return null;
                }
                Log($"CLIMBER on a ladder found={(climber != null)} {(climber != null ? $"{climber.LadderDist:0.0} m up, gap to the ladder {Vector3.Dot(climber.transform.position - climber.LadderFoot, climber.LadderOut):0.00} (expected {Fighter.LadderGap})" : "")}");
                if (cam != null && climber != null)
                {
                    cam.FocusOverride = climber.transform.position + Vector3.up * 0.9f; cam.Distance = 4.5f; cam.Pitch = 8f;
                    cam.Yaw = Quaternion.LookRotation(Vector3.forward).eulerAngles.y + 200f;
                    yield return Wait(0.5f);
                    yield return Shot("01b_trepando");
                    yield return Wait(0.6f);
                    yield return Shot("01c_trepando_mas");
                }
            }
            if (cam != null) { cam.FocusOverride = null; cam.Distance = 7f; cam.Pitch = 30f; }
            yield return Wait(4f);
            yield return Shot("02_dentro");

            // throw a ladder down, and it comes back
            if (planted != null)
            {
                Put(pl, planted.Land + Vector3.right * 0.8f);
                yield return Wait(0.3f);
                Log($"PROMPT near the ladder: '{hud.PromptOverride}' (expected DERRIBAR LA ESCALERA)");
                siege.Topple(planted);
                yield return Wait(1f);
                Log($"TOPPLE planted={planted.Planted} (expected False) toppled {siege.Toppled}");
                yield return Wait(MegaraSiege.RaiseAgain + 2f);
                Log($"RAISED again planted={planted.Planted} (expected True if Persians wait at its foot)");
            }

            // a spare ladder inside: up against the wall, and up it
            var spare = siege.spares[0];
            Put(pl, spare.LyingAt + Vector3.right * 1f);
            yield return Wait(0.4f);
            Log($"SPARE prompt by the lying ladder: '{hud.PromptOverride}' (expected LEVANTAR LA ESCALERA)");
            siege.RaiseSpare(spare);
            Put(pl, spare.Base + Vector3.right * 0.8f);
            yield return Wait(0.4f);
            Log($"SPARE up={spare.Up} prompt '{hud.PromptOverride}' (expected SUBIR POR LA ESCALERA)");
            yield return siege.PlayerClimb(spare.Base, new Vector3(spare.Base.x - 1.1f, 5.2f, spare.Z), spare.Land);
            yield return Wait(0.6f);
            Log($"SPARE climbed: player y={pl.transform.position.y:0.0} (expected ~5.5) grounded={pl.IsGrounded}");
            // off the map: back on the road
            Put(pl, Journey.OnRoad(siege.WallX + 20f, 80f));
            yield return Wait(1.2f);
            Log($"OFFMAP back on the road: z off the middle {Mathf.Abs(pl.transform.position.z - Journey.CenterZ(pl.transform.position.x)):0} m (expected < 30)");
            Put(pl, new Vector3(siege.WallX + 0.6f, MegaraSiege.PassBuilderWalk, 1.5f));
            int upNow = 0; foreach (var f in siege.Megarians) if (f != null && f.IsAlive && f.transform.position.y > 3f) upNow++;
            int alive = 0; foreach (var f in siege.Megarians) if (f != null && f.IsAlive) alive++;
            int north = 0, south = 0;
            foreach (var f in siege.Megarians) if (f != null && f.IsAlive && f.transform.position.y > 3f) { if (f.transform.position.z > 0f) north++; else south++; }
            Log($"SPREAD megarians on the walkway: {south} south, {north} north (expected both > 0)");
            Log($"LEVY ladders thrown down by the Megarians {siege.ToppledByLevy}");
            Log($"RAILS megarians on the wall {upNow}, alive {alive}/{MegaraSiege.Levy}, went down the ramps {siege.WentDown}, dropped off the walkway {siege.FellOff} (expected 0); most persians outside at once {siege.MostOutside} (expected ~60)");

            // the test lends a hand: the Persians fall where they are (the levy and the escort fight the ones inside)
            float tw = Time.realtimeSinceStartup;
            int mostInside = 0;
            float nextLog = 0f, breachAt = -1f;
            int msgTargets = 0;
            bool gateLogged = false;
            // two minutes as it comes (the player on the walkway, doing nothing), then the test lends a hand
            while (!siege.Won && dir.Now == JourneyDirector.Stage.Travel && Time.realtimeSinceStartup - tw < 300f)
            {
                float el = Time.realtimeSinceStartup - tw;
                mostInside = Mathf.Max(mostInside, siege.Inside);
                if (el >= nextLog) { nextLog += 20f; Log($"ALONE {el:0} s: inside {siege.Inside} (falls at {MegaraSiege.FallsAt}) outside {siege.Outside} down {siege.Killed}/{siege.Spawned} climbed {siege.Climbed} toppled {siege.Toppled} (levy {siege.ToppledByLevy}) most on a ladder {siege.MostOnLadder} reinforcements {siege.Reinforced}"); Log("  " + siege.Report()); }
                foreach (var f in Fighter.All)
                    if (f != null && f.IsAlive && f.TeamId != pl.TeamId) { var fa = f.GetComponent<EnemyAI>(); if (fa != null && fa.enabled && fa.Target == m) msgTargets++; }
                if (siege.Breached && breachAt < 0f)
                {
                    breachAt = el;
                    Log($"BREACH at {el:0} s: {MegaraSiege.ArmySize - siege.Killed} left (expected {MegaraSiege.BreachAt}), inside {siege.Inside}");
                }
                if (breachAt >= 0f && !gateLogged && el - breachAt > 40f)
                {
                    gateLogged = true;
                    var gt = GameObject.Find("MegaraGate");
                    Log($"GATE down={(gt == null || gt.transform.up.y < 0.2f)} (expected True), through the gate {siege.ThroughGate} (expected > 0), stage {dir.Now}, messenger alive {m.IsAlive}"); Log("  " + siege.Report());
                    if (cam != null) { cam.FocusOverride = new Vector3(siege.WallX + 1f, 1f, 0f); cam.Distance = 16f; cam.Pitch = 24f; cam.Yaw = Quaternion.LookRotation(Vector3.left).eulerAngles.y + 35f; }
                    yield return Wait(0.6f);
                    yield return Shot("03b_puerta_derribada");
                    if (cam != null) cam.FocusOverride = null;
                }
                bool help = el > 45f && (breachAt < 0f || el - breachAt > 45f);
                if (help)
                    foreach (var f in Fighter.All.ToArray())
                        if (f != null && f.IsAlive && f.TeamId != pl.TeamId && !f.Spectator && f.transform.position.x < siege.WallX - 0.5f) f.Health.TakeDamage(f.Health.Current + 1f);
                yield return Wait(help ? 1.5f : 0.5f);
            }
            if (dir.Now != JourneyDirector.Stage.Travel) { Log($"FELL in the {Time.realtimeSinceStartup - tw:0} s without help"); Log("DONE"); Application.Quit(0); yield break; }
            Log($"MESSENGER targeted by Persian AIs in {msgTargets} checks (expected 0)");
            { int mAlive = 0; foreach (var f in siege.Megarians) if (f != null && f.IsAlive) mAlive++; Log($"REINFORCE fresh Megarians from the city {siege.Reinforced} (expected > 0), Megarians alive at the end {mAlive}"); }
            Log($"END won={siege.Won} (expected True) stage={dir.Now} killed {siege.Killed}/{MegaraSiege.ArmySize} climbed {siege.Climbed} toppled {siege.Toppled} most inside {siege.MostInside} (falls at {MegaraSiege.FallsAt}) after {Time.realtimeSinceStartup - tw:0} s");
            yield return Wait(2f);
            var gate = GameObject.Find("MegaraGate");
            Log($"AFTER gate open={gate == null} (expected True) siege won flag={Journey.SiegeWon} drachmas {Corinth.Kit.Denarii}");
            yield return Shot("03_megara_resiste");
            Party(m.transform.position); // the hoplites with him again (he waits for them otherwise)
            yield return Wait(0.5f);
            Vector3 mp0 = m.transform.position;
            yield return Wait(10f);
            Log($"ON messenger moved {Vector3.Distance(m.transform.position, mp0):0.0} m in 10 s (expected > 5), compass '{hud.Compass?.TargetName}' (expected CORINTO)");
            Log("DONE");
            Application.Quit(0);
        }
    }
}
