using System.Collections;
using System.IO;
using Gladiator.Arena;
using Gladiator.Combat;
using Gladiator.Progression;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Net
{
    /// <summary>
    /// "-roomcamptest host|join": the campaign from the room's table, two games. The leader starts chapter I from its
    /// beginning, saves away from the camp, goes on with it (CONTINUAR); the same with chapter II; and a new chapter I,
    /// which leaves his save alone. The other must find himself beside him each time, with the same things done.
    /// Saves are the tests' own copy.
    /// </summary>
    public class RoomCampaignTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-roomcamptest");
            if (i < 0 || i + 1 >= args.Length || FindAnyObjectByType<RoomCampaignTest>() != null) return;
            var go = new GameObject("RoomCampaignTest");
            DontDestroyOnLoad(go);
            go.AddComponent<RoomCampaignTest>().host = args[i + 1] == "host";
        }

        bool host, over;
        int fails;
        static void Log(string s) => Debug.Log("[CAMPTEST] " + s);
        void Check(bool ok, string what) { if (!ok) fails++; Log((ok ? "ok   " : "FAIL ") + what); }
        void Update() { if (!over && Time.unscaledTime > 420f) { over = true; Log("DONE FAIL timeout"); Application.Quit(1); } }
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }
        static IEnumerator Until(System.Func<bool> c, float max) { for (float t = 0f; t < max && !c(); t += Time.unscaledDeltaTime) yield return null; }
        static Fighter Me { get { var b = FindAnyObjectByType<ArenaBootstrap>(); return b != null ? b.Player : null; } }
        static RemoteFighter Other(int id) => NetAvatars.Instance != null ? NetAvatars.Instance.Remote(id) : null;

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Application.dataPath), "autotest_camp_" + name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
        }

        IEnumerator Start()
        {
            yield return Wait(2f);
            if (host) { ChapterSave.ClearTest(); yield return Host(); } else yield return Join();
            over = true;
            Log(fails == 0 ? "DONE PASS" : "DONE FAIL " + fails);
            yield return Wait(1f);
            Application.Quit(fails == 0 ? 0 : 1);
        }

        // what the two games go through, in this order: (the room's choice, chapter, name)
        static readonly (int choice, int chapter, string name)[] Rounds =
        {
            (RoomSettings.ChapterOne, 1, "1_nuevo"), (RoomSettings.Continue, 1, "1_continuar"),
            (RoomSettings.ChapterTwo, 2, "2_nuevo"), (RoomSettings.Continue, 2, "2_continuar"),
            (RoomSettings.ChapterOne, 1, "1_otra_vez"),
        };

        static bool Loaded(int chapter) => chapter == 1 ? Chapter1Saver.Instance != null && Me != null : ThebesDirector.Instance != null && Me != null;

        /// <summary>Both: in the chapter, beside the other, at the right place with the right things done.</summary>
        IEnumerator Here((int choice, int chapter, string name) r)
        {
            yield return Until(() => Loaded(r.chapter), 60f);
            Check(Loaded(r.chapter), r.name + ": in the chapter");
            if (!Loaded(r.chapter)) yield break;
            int other = host ? 2 : 1;
            yield return Until(() => Other(other) != null && Other(other).Present, 40f);
            yield return Wait(r.name == "2_nuevo" ? 14f : 4f);
            var o = Other(other);
            float d = o != null && o.Present ? Vector3.Distance(o.transform.position, Me.transform.position) : -1f;
            Check(d >= 0f && d < 6f, $"{r.name}: beside the other ({d:0.0} m), me at {Me.transform.position}");
            if (r.chapter == 1)
            {
                bool cont = r.choice == RoomSettings.Continue, fact = Chapter1Quests.Instance.Has("found_pfort");
                float camp = Vector3.Distance(Me.transform.position, Chapter1.StartPos);
                Check(fact == cont && (camp > 25f) == cont, $"{r.name}: done before {fact} (expected {cont}), {camp:0} m from the camp, day {Chapter1.Day} hour {Chapter1.Hour:0.0}");
                if (cont) Check(Chapter1.Day == 2 && Chapter1.Hour > 14.9f && Chapter1.Hour < 16f, r.name + ": the leader's clock");
            }
            else
            {
                var D = ThebesDirector.Instance; bool cont = r.choice == RoomSettings.Continue;
                Check(D.Has("tavern") == cont && D.Has("m_seal") == false && D.Has("seal") == cont, $"{r.name}: tavern {D.Has("tavern")} seal {D.Has("seal")} (expected {cont}), rope {D.Has("rope")}");
                Check(ThebesCity.InTavern(Me.transform.position) == cont, r.name + ": in the tavern only when going on");
                Check(Thebes.Day == (cont ? 2 : 1), $"{r.name}: day {Thebes.Day} hour {Thebes.Hour:0.0}, {Chapter1Loot.Drachmas} drachmas");
            }
            yield return Shot((host ? "host_" : "join_") + r.name);
        }

        IEnumerator Host()
        {
            var ns = NetSession.Ensure();
            Check(ns.Host(), "room made");
            yield return Until(() => LobbyYard.Here && Other(2) != null && Other(2).Present, 60f);
            ns.SetRoom(r => r.Mode = RoomSettings.Campaign);
            Check(ns.Room.Chapter == RoomSettings.ChapterOne, "no saved game: CAPITULO I offered");
            ns.SetRoom(r => r.Chapter = RoomSettings.Continue);
            Check(ns.StartBlocker() != null, "CONTINUAR refused without one: " + ns.StartBlocker());
            foreach (var r in Rounds)
            {
                yield return Until(() => LobbyYard.Here && Other(2) != null && Other(2).Present, 40f);
                ns.SetRoom(x => x.Mode = RoomSettings.Waves);
                ns.SetRoom(x => x.Mode = RoomSettings.Campaign);
                if (r.choice == RoomSettings.Continue) Check(ns.Room.Chapter == RoomSettings.Continue, "a saved game: CONTINUAR offered first");
                ns.SetRoom(x => x.Chapter = r.choice);
                Log("the table: " + ns.Room.ChapterLabel);
                if (r.name == "1_continuar") { WaitingRoom.Show(); yield return Wait(0.6f); yield return Shot("mesa"); WaitingRoom.Instance.Close(false); }
                Check(ns.StartBlocker() == null, "can start");
                ns.SetReady(true);
                yield return Until(() => ns.Phase == NetSession.PhaseArena, 40f);
                yield return Here(r);
                if (r.name == "1_nuevo")
                {
                    Vector3 at = Chapter1.StartPos + new Vector3(30f, 0f, -45f); at.y = Chapter1Land.HeightAt(at.x, at.z) + 0.2f;
                    Chapter1Director.Put(Me, at); yield return Wait(1.5f);
                    Chapter1Quests.Instance.Set("found_pfort");
                    Chapter1.Day = 2; Chapter1.Hour = 15f;
                    string why = Chapter1Saver.Instance.SaveHere();
                    Check(why == null, "saved away from the camp " + why);
                }
                if (r.name == "2_nuevo")
                {
                    var D = ThebesDirector.Instance;
                    D.Learn("tavern"); D.Learn("seal"); Thebes.Day = 2; Thebes.Hour = 10f; D.Save();
                    Check(ChapterSave.Last == 2, "chapter II saved: the last one");
                }
                if (r.name == "1_otra_vez")
                {
                    var c = ChapterSave.LoadChapter1();
                    Check(c != null && c.Facts.Contains("found_pfort"), "the save as it was, until he saves");
                    Chapter1Saver.Instance.Save();
                    c = ChapterSave.LoadChapter1();
                    Check(c != null && !c.Facts.Contains("found_pfort") && ChapterSave.Last == 1, "saved: the new one instead, and CONTINUAR goes on with it");
                }
                yield return Wait(4f);
                ns.BackToLobby();
                yield return Wait(1f);
            }
            yield return Wait(2f);
            ns.Leave();
        }

        IEnumerator Join()
        {
            var ns = NetSession.Ensure();
            yield return Wait(2f);
            ns.Join("127.0.0.1");
            yield return Until(() => LobbyYard.Here, 40f);
            foreach (var r in Rounds)
            {
                yield return Until(() => ns.CountingDown, 60f);
                ns.SetReady(true);
                yield return Until(() => ns.Phase == NetSession.PhaseArena, 40f);
                yield return Here(r);
                yield return Until(() => ns.Phase == NetSession.PhaseLobby || !ns.Active, 60f);
            }
            yield return Until(() => !ns.Active, 30f);
        }
    }
}
