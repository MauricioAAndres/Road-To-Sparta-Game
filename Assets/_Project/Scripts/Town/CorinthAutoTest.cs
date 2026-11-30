using System.Collections;
using Gladiator.Arena;
using Gladiator.Combat;
using Gladiator.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Gladiator.Town
{
    /// <summary>
    /// "-corinthtest": the stay in Corinth. Goes into the city as the journey does, checks the Greek town (names,
    /// drachmas, the hoplite's own gear, Aristodemus and Lisandro in the gymnasium), does Lisandro's three errands,
    /// buys a weapon, rests until dawn and sets off: the road starts again at Corinth with the weapon bought.
    /// Lines start with "[CORINTHTEST]".
    /// </summary>
    public class CorinthAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-corinthtest") < 0) return;
            if (FindAnyObjectByType<CorinthAutoTest>() != null) return;
            var go = new GameObject("CorinthAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<CorinthAutoTest>();
        }

        static void Log(string s) { Debug.Log("[CORINTHTEST] " + s); }
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_corinth_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        static void Put(Fighter f, Vector3 at)
        {
            var cc = f.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            f.transform.position = at;
            if (cc != null) cc.enabled = true;
        }

        IEnumerator Start()
        {
            yield return Wait(1.5f);
            var gm = GameManager.Ensure();
            var gladiator = gm.Profile;
            gladiator.Denarii = 777; // the gladiator's own purse: must not be the one spent in Corinth
            Corinth.Enter();
            float t0 = Time.realtimeSinceStartup;
            while (CorinthStay.Instance == null && Time.realtimeSinceStartup - t0 < 60f) yield return null;
            var stay = CorinthStay.Instance;
            var town = TownBootstrap.Instance;
            if (stay == null || town == null) { Log("FAIL no Corinth after 60 s"); Application.Quit(1); yield break; }
            yield return Wait(2f);
            var sim = TownSimulation.Instance;
            var pl = town.Player;
            var prof = gm.Profile;

            int greek = 0, roman = 0;
            foreach (var c in sim.Citizens)
            {
                string first = c.Name.Split(' ')[0];
                if (System.Array.IndexOf(Corinth.MaleNames, first) >= 0 || System.Array.IndexOf(Corinth.FemaleNames, first) >= 0) greek++; else roman++;
            }
            Log($"CITY seed={town.Layout.Seed} (expected {Corinth.Seed}) citizens {sim.Citizens.Count}: greek names {greek}, others {roman} (expected 0); e.g. '{sim.Citizens[0].Name}', '{sim.Citizens[sim.Citizens.Count / 2].Name}'; governor '{(town.Governor != null ? town.Governor.Fighter.DisplayName : "-")}'");
            Log($"KIT profile is the kit={prof == Corinth.Kit} (expected True), drachmas {prof.Denarii} (expected {Corinth.StartingDrachmas}), gladiator's purse untouched {gladiator.Denarii} (expected 777)");
            Log($"GEAR weapon={pl.CurrentWeapon?.Stats.Name} (expected Lanza) shield={pl.EquippedShield?.Stats.Name} (expected Clipeus) armour pieces={pl.GetComponentsInChildren<Renderer>().Length > 0}");
            Log($"GYMNASIUM aristodemo={stay.Aristodemo != null} lisandro={stay.Lisandro != null}, player {Vector3.Distance(pl.transform.position, stay.Aristodemo.transform.position):0.0} m from Aristodemo; arrived day {Corinth.ArrivalDay}, now day {sim.Day} {sim.Hour:0.0} h, escort here={stay.EscortHere} (expected False)");

            // the welcome lines: the talking box with Aristodemus
            var box = town.Hud.Dialogue;
            for (float tw = 0f; tw < 20f && !(box != null && box.Visible && box.Speaker == "ARISTODEMO"); tw += Time.unscaledDeltaTime) yield return null;
            Log($"DIALOGUE shown={box != null && box.Visible} speaker={box?.Speaker} (expected ARISTODEMO) line='{box?.Text}'");
            var cam = town.Cam;
            cam.FocusOverride = (pl.transform.position + stay.Aristodemo.transform.position) * 0.5f + Vector3.up * 1.2f; cam.Distance = 6f; cam.Pitch = 18f;
            yield return Wait(0.6f);
            yield return Shot("01_gimnasio");
            cam.FocusOverride = null; cam.Distance = 11f; cam.Pitch = 40f;

            // words on the screen: no denarii, no ludus
            int bad = 0; string badText = "";
            foreach (var t in FindObjectsByType<Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (t.text != null && (t.text.Contains("DENARI") || t.text.Contains("denari") || t.text.Contains("LUDUS"))) { bad++; badText = t.text; }
            Log($"WORDS roman words on screen {bad} (expected 0) {badText}");

            // too early to leave
            stay.TalkAristodemo();
            yield return Wait(0.5f);
            Log($"EARLY aristodemo says '{box?.Text}' (expected: the escort comes at dawn)");

            // ---- 1. the spy
            int before = prof.Denarii;
            stay.Give(0);
            yield return Wait(0.5f);
            var spy = stay.SpyNow;
            Log($"SPY given={Corinth.Quests[0] == 1} spy={spy != null} at {(spy != null ? Vector3.Distance(spy.transform.position, pl.transform.position).ToString("0") : "-")} m");
            if (spy != null)
            {
                Put(pl, spy.transform.position + spy.transform.forward * 3f);
                yield return Wait(2.5f);
                var ai = spy.GetComponent<EnemyAI>();
                Log($"SPY found: fights={ai != null && ai.enabled} (expected True), target player={ai?.Target == pl}");
                cam.FocusOverride = (pl.transform.position + spy.transform.position) * 0.5f + Vector3.up * 1f; cam.Distance = 6.5f; cam.Pitch = 20f;
                yield return Wait(0.5f);
                yield return Shot("02_espia");
                cam.FocusOverride = null; cam.Distance = 11f; cam.Pitch = 40f;
                spy.Health.TakeDamage(spy.Health.Current + 1f);
                yield return Wait(1f);
            }
            Log($"SPY done={Corinth.Quests[0] == 2} drachmas {before} -> {prof.Denarii} (expected +80)");

            // ---- 2. the youths
            stay.TalkLisandro();
            yield return Wait(0.3f);
            Log($"YOUTHS given={Corinth.Quests[1] == 1}");
            for (int i = 0; i < 3; i++) stay.CountTraining();
            yield return Wait(0.5f);
            Log($"YOUTHS done={Corinth.Quests[1] == 2} drachmas {prof.Denarii}");

            // ---- 3. the games (a won fight counts when the town opens again after it)
            stay.TalkLisandro();
            yield return Wait(0.3f);
            Log($"GAMES given={Corinth.Quests[2] == 1}, wins at start {Corinth.QuestBase[2]}");

            // ---- the smithy: an axe and a parma
            prof.Owned.Add("hacha");
            prof.MainHand = "hacha";
            prof.ShieldId = "parma";
            prof.NotifyChanged();
            yield return Wait(0.5f);
            Log($"BOUGHT weapon now {pl.CurrentWeapon?.Stats.Name} (expected Hacha) shield {pl.EquippedShield?.Stats.Name} (expected Parma)");

            // ---- the night: rest in the gymnasium, the escort comes
            int day0 = sim.Day;
            yield return stay.RestUntilDawn();
            yield return Wait(0.5f);
            Log($"DAWN day {day0} -> {sim.Day} hour {sim.Hour:0.0} escort here={stay.EscortHere} (expected True)");
            stay.TalkAristodemo();
            yield return Wait(0.4f);
            Log($"LEAVE asked: '{box?.Text}'");
            cam.FocusOverride = stay.Aristodemo.transform.position + Vector3.up * 1.2f; cam.Distance = 5f; cam.Pitch = 15f;
            yield return Wait(0.3f);
            yield return Shot("03_partir");
            cam.FocusOverride = null;
            stay.TalkAristodemo(); // yes, we go
            float tl = Time.realtimeSinceStartup;
            while (JourneyDirector.Instance == null && Time.realtimeSinceStartup - tl < 60f) yield return null;
            yield return Wait(3f);
            var boot = FindAnyObjectByType<ArenaBootstrap>();
            var rp = boot != null ? boot.Player : null;
            Log($"ROAD journey={Journey.Active} checkpoint={Journey.Checkpoint} (expected {Corinth.StopIndex}) corinth active={Corinth.Active} (expected False) profile back to the gladiator={gm.Profile == gladiator} purse {gm.Profile.Denarii} (expected 777)");
            Log($"ROAD player weapon={rp?.CurrentWeapon?.Stats.Name} (expected Hacha) shield={rp?.EquippedShield?.Stats.Name} (expected Parma) at x={(rp != null ? rp.transform.position.x : 0):0} (Corinth {Journey.Stops[Corinth.StopIndex].X:0})");
            yield return Wait(1f);
            yield return Shot("04_camino");
            Log("DONE");
            Application.Quit(0);
        }
    }
}
