using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Progression;
using Gladiator.UI;
using UnityEngine;
using G3 = Gladiator.Arena.Chapter3Gen;

namespace Gladiator.Arena
{
    /// <summary>"-ch3test -ch3main": chapter III from the Electra gate to Megara. With "-ch3woods" or "-ch3shepherds" by
    /// those ways; else by the pass, and before it the cavalry of the plain: seen, not seen in the wheat, lost, thrown from
    /// the saddle, a fall. It saves after the camp and goes on from the save.</summary>
    public partial class Chapter3MainTest : MonoBehaviour
    {
        static bool Arg(string a) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), a) >= 0;
        static void Log(string s) => Debug.Log("[CH3TEST] " + s);
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }
        static IEnumerator Game(float s) { float t0 = Time.time; while (Time.time - t0 < s) yield return null; }
        IEnumerator Until(System.Func<bool> ok, float s, string what) { float t0 = Time.time; while (!ok() && Time.time - t0 < s) yield return null; if (!ok()) Check(false, what + " (waited " + s + " s)"); }
        int fails, errors; void Check(bool ok, string what) { if (!ok) fails++; Log((ok ? "ok   " : "FAIL ") + what); }
        string way; Fighter pl; ArenaCamera cam; Chapter3Main M => Chapter3Main.Instance; Chapter3Column C => M.Column;
        IEnumerator Shot(string name)
        {
            float ts = Time.timeScale; Time.timeScale = 1f; cam.SnapToTarget(); yield return Wait(0.35f); yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_c3m_" + way + "_" + name + ".png"), tex.EncodeToPNG()); Destroy(tex); Time.timeScale = ts;
        }
        IEnumerator Go(System.Action start)
        {
            start(); yield return null; float t0 = Time.realtimeSinceStartup;
            while (Chapter3Director.Instance == null && Time.realtimeSinceStartup - t0 < 90f) yield return null;
            yield return Wait(2.5f); var boot = FindAnyObjectByType<ArenaBootstrap>(); pl = boot.Player; cam = FindAnyObjectByType<ArenaCamera>();
            foreach (var c in FindObjectsByType<PlayerController>(FindObjectsSortMode.None)) c.enabled = false;
        }
        /// <summary>What E would do here, done.</summary>
        bool Press(string expect)
        {
            string w = null; System.Action a = null; if (!M.Busy) M.What(ref w, ref a); bool ok = w != null && w.Contains(expect) && a != null;
            Check(ok, $"E here: '{w}' (expected {expect})"); if (ok) a(); return ok;
        }
        void Put(Vector3 at, Vector3 look) { at.y = Chapter3Land.HeightAt(at.x, at.z) + 0.2f; Chapter3Director.Put(pl, at); Vector3 d = look - at; d.y = 0f; if (d.sqrMagnitude > 0.01f) { pl.SetFacing(d); pl.transform.rotation = Quaternion.LookRotation(d); } }
        /// <summary>He stood still among them and fell: up again.</summary>
        IEnumerator Up() { if (pl.Health.Current > 1.01f && !Chapter3Director.Instance.Down) yield break; yield return Wait(0.8f); Log("he had fallen: up again"); Chapter3Director.Instance.Respawn(); yield return Wait(0.8f); }
        IEnumerator Quiet(float s = 90f) { yield return null; yield return Until(() => !M.Busy, s, "the talk over"); }
        IEnumerator Pick(string label) { yield return Until(() => ChoiceMenu.Instance != null && ChoiceMenu.Instance.IsOpen, 60f, "the choice open"); Log("choice: " + ChoiceMenu.Instance?.Describe()); Check(ChoiceMenu.Instance.ChooseLabel(label), "chose " + label); }
        /// <summary>The fight left to them a while, then the foes brought down.</summary>
        IEnumerator Slay(float after, string shot)
        {
            yield return Until(() => M.Fighting && M.Foes.Count > 0, 30f, "the fight begun"); yield return Game(after); if (shot != null) yield return Shot(shot);
            if (Chapter3Director.Instance.Down) { yield return Up(); yield return Game(3f); }
            int riders = 0, hurt = 0; float far = 0f; foreach (var f in M.Foes) if (f != null) { if (f.Mounted != null) riders++; if (f.Health.Current < f.Health.Max) hurt++; far = Mathf.Max(far, (f.transform.position - pl.transform.position).magnitude); }
            Log($"fight: {M.Foes.Count} foes, {riders} riding, {hurt} hurt after {after} s, the farthest at {far:0} m; he has {pl.Health.Current:0}/{pl.Health.Max:0}, people {M.People}");
            foreach (var f in new List<Fighter>(M.Foes)) if (f != null && f.IsAlive) f.Health.TakeDamage(99999f);
            yield return null; if (Chapter3Director.Instance.Down) { yield return Up(); yield return Game(4f); foreach (var f in new List<Fighter>(M.Foes)) if (f != null && f.IsAlive) f.Health.TakeDamage(99999f); }
        }
        IEnumerator Follow(System.Func<bool> until, float limit, string what)
        {
            float t0 = Time.time, s0 = C.S, still = 0f, worst = 0f, sum = 0f, sink = 0f; int n = 0, frames = 0; float real = 0f; Time.timeScale = 8f;
            while (!until() && Time.time - t0 < limit)
            {
                Vector3 to = C.At(C.S - 3f, 3f) - pl.transform.position; to.y = 0f;
                if (to.magnitude > 30f) Put(C.At(C.S - 3f, 3f), C.At(C.S)); else if (to.magnitude > 1f) { pl.Move(to.normalized * Mathf.Clamp01(to.magnitude / 3f)); pl.SetFacing(to); } else pl.Move(Vector3.zero);
                float s = C.S; yield return null; frames++; real += Time.unscaledDeltaTime;
                if (C.S - s < 0.01f * Time.deltaTime) still += Time.deltaTime;
                foreach (var f in C.People) if (f != null) { Vector3 p = f.transform.position; sink = Mathf.Min(sink, p.y - Chapter3Land.HeightAt(p.x, p.z)); }
                for (int k = 1; k < C.People.Count; k++) if (C.People[k] != null) { float d = (C.People[k].transform.position - C.At(C.S - C.Off(k))).magnitude; worst = Mathf.Max(worst, d); sum += d; n++; }
            }
            pl.Move(Vector3.zero); Time.timeScale = 1f;
            Check(until() && sink > -1f, $"{what}: the column from {s0:0} to {C.S:0} of {C.Len:0} m in {Time.time - t0:0} s, still {still:0} s, the furthest from its place {worst:0.0} m (mean {sum / Mathf.Max(1, n):0.0}), feet {sink:0.0}, {frames / Mathf.Max(0.1f, real):0} fps"); if (!until()) { Log("DONE, given up"); Application.Quit(1); while (true) yield return null; }
        }

        IEnumerator Start()
        {
            Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception) errors++; };
            way = Arg("-ch3woods") ? "woods" : Arg("-ch3shepherds") ? "shepherds" : "pass"; Chapter3Main.HoldEnd = true;
            ChapterSave.ClearTest();
            if (way == "shepherds") ChapterSave.StoreChapter2(new ChapterSave.Ch2 { Drachmas = 77, Facts = new List<string> { "tavern", "left", "alfeo_dead", "res_prisoner" } }); // chapter II finished: Alfeo dead, Fanocles freed
            if (Arg("-ch3late"))
            {
                // from the edge of burning Plataea, by the way asked
                var sv = new ChapterSave.Ch3 { Hour = 20.6f, People = way == "woods" ? 22 : 30, Drachmas = 40, S = 71f, HasPos = true, Pos = Chapter3Land.At(196f, 353f) };
                sv.Facts.AddRange(new[] { "set_out", "taught", "river", "plataea_met", "fam0", "fam1", "evac", "rear_won" }); if (way != "woods") sv.Facts.AddRange(new[] { "fam2", "elder", "wheat" }); else sv.Facts.Add("elder_stays"); if (way != "pass") sv.Facts.Add("way_" + way);
                // from Thebes: the Cadmea's men sold but not Glauco, and the traitor unmasked; or Glauco sold; or Alfeo dead and Fanocles freed
                sv.Facts.AddRange(way == "pass" ? new[] { "ch2_at_names", "ch2_th_purse", "ch2_traitor_found" } : way == "woods" ? new[] { Arg("-ch3warn") ? "ch2_at_names" : "ch2_at_thief" } : new[] { "ch2_alfeo_dead", "ch2_res_prisoner" });
                if (Arg("-ch3loose")) sv.Facts.AddRange(new[] { "horses_loose", "smith_done", "smith_spears", "hys_in" }); // (what was done before setting out)
                ChapterSave.StoreChapter3(sv); yield return Go(Chapter3.Continue); Check(C.Way == way && Mathf.Abs(C.S - 71f) < 12f, $"from the save: {C.Way}, camp at {C.CampS:0}, ambush {C.AmbushS:0}, meadow {C.MeadowS:0}, heads {C.HeadsS:0}, Megara {C.Len:0} m");
                if (Arg("-ch3alarm")) yield return Alarm(); else if (Arg("-ch3warn")) yield return Warn(); else { yield return Climb(); yield return Pass(); }
                End(); yield break;
            }
            if (Arg("-ch3life")) { yield return LifeTour(); End(); yield break; }
            yield return Go(Chapter3.FromMenu);
            Check(M.Group.Count == 4 && (way != "shepherds" || Chapter1Loot.Drachmas == 77 && M.Group.Exists(f => f.DisplayName == "Fanocles") && !M.Group.Exists(f => f.DisplayName == "Alfeo")), $"with him: {string.Join(", ", M.Group.ConvertAll(f => f.DisplayName))}; {Chapter1Loot.Drachmas} drachmas");
            {
                // the faces of those who have no painting: photographed, and really in the picture
                foreach (var f in M.Group)
                {
                    var rt = Portraits.Get(f.DisplayName) as RenderTexture; if (rt == null) { Check(Portraits.Get(f.DisplayName) != null, f.DisplayName + ": painted"); continue; }
                    var was = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = was;
                    Color32 bg = t.GetPixel(1, rt.height - 2); int body = 0; foreach (var q in t.GetPixels32()) if (Mathf.Abs(q.r - bg.r) + Mathf.Abs(q.g - bg.g) + Mathf.Abs(q.b - bg.b) > 24) body++;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_c3face_" + f.DisplayName.Split(',')[0] + ".png"), t.EncodeToPNG()); Destroy(t);
                    Check(body * 100 / (rt.width * rt.height) > 15, $"the face of {f.DisplayName}: {body * 100 / (rt.width * rt.height)}% of the picture");
                }
                if (Arg("-ch3face")) { Application.Quit(0); while (true) yield return null; }
            }
            yield return Shot("00_salida"); Time.timeScale = 5f; yield return Until(() => M.Has("set_out"), 60f, "the opening"); Time.timeScale = 1f;
            Check(M.SaveHere() == null && ChapterSave.Last == 3, "saved at the gate");
            if (way == "pass") yield return Plain();
            yield return Plataea();
            End();
        }
        void End()
        {
            Log($"exceptions {errors}, falls {M.Falls}, day {Chapter3.Day + 1} {Journey.Clock(Chapter3.Hour)}; {M.Facts}"); if (errors > 0) fails++;
            Log(fails == 0 ? "DONE PASS" : $"DONE {fails} FAILS"); Application.Quit(0);
        }

        IEnumerator Plain()
        {
            var K = M.Cavalry; var u = K.Units.Find(q => q.Id == "plain");
            // crouching in the wheat while they ride by
            u.S = 0f; u.Dir = 1f; u.Pause = 0f; Vector3 wheat = Chapter3Land.At(315.5f, 85f), field = Chapter3Land.At(293f, 102f);
            Put(field, u.Path[0]); pl.SetCrouch(true); yield return Wait(1f); pl.SetCrouch(true); int stalks = 0; foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.name == "Wheat" && (r.bounds.center - pl.transform.position).magnitude < 30f) stalks++; Check(stalks > 0, stalks + " pieces of wheat round him"); Check(Chapter3Cavalry.Hidden(pl), "crouching in the wheat: hidden"); yield return Shot("01_trigo");
            float top = 0f, near = 1e9f; Time.timeScale = 4f; float t0 = Time.time; Vector3 a0 = u.Foes[0].transform.position; float s0 = u.S;
            while (Time.time - t0 < 110f && !u.Awake) { pl.SetCrouch(true); top = Mathf.Max(top, K.Alert); foreach (var f in u.Foes) if (f != null) near = Mathf.Min(near, (f.transform.position - pl.transform.position).magnitude); yield return null; }
            Time.timeScale = 1f; Vector3 mv = u.Foes[0].transform.position - a0; mv.y = 0f; Check(!u.Awake && near < 75f, $"three riders by at {near:0} m, sure of him at most {top:0.00}, they rode {Mathf.Abs(u.S - s0):0} m (the first {mv.magnitude:0} m from where he was)");
            Check(u.Foes.TrueForAll(f => f.Mounted != null), "all of them in the saddle");
            // standing on the road before them
            Vector3 c = Chapter3Cavalry.Along(u.Path, u.Cum, u.S + u.Dir * 42f, out _); Put(c, u.Foes[0].transform.position); pl.SetCrouch(false); yield return Wait(0.5f); yield return Shot("02_patrulla");
            t0 = Time.time; yield return Until(() => u.Awake, 14f, "seen"); Log($"seen after {Time.time - t0:0.0} s at {(u.Foes[0].transform.position - pl.transform.position).magnitude:0} m"); float hp = pl.Health.Current;
            yield return Game(5f); yield return Shot("03_carga"); yield return Game(9f); int ch = 0, sw = 0; foreach (var f in u.Foes) if (f != null) { var r = f.GetComponent<RiderAI>(); if (r != null) { ch += r.Charges; sw += r.Swings; } }
            Check(ch > 0 && sw > 0, $"they charge: {ch} charges, {sw} blows, he lost {hp - pl.Health.Current:0} of {hp:0}; ours fighting {M.Group.FindAll(f => !f.Harmless).Count}");
            // into the wheat: they lose him
            yield return Up(); if (!u.Awake) { u.S = 0f; u.Dir = 1f; yield return Wait(0.3f); K.Rouse(u); } pl.Health.Heal(pl.Health.Max); Put(field, u.Foes[0].transform.position); pl.SetCrouch(true); yield return Wait(0.3f); yield return Shot("03b_busca"); Time.timeScale = 2f; t0 = Time.time; while (u.Awake && Time.time - t0 < 40f) { pl.SetCrouch(true); yield return null; } Time.timeScale = 1f;
            Check(!u.Awake && !u.Gone, $"lost in the wheat after {Time.time - t0:0} s");
            // a fall: they are back on their road
            pl.SetCrouch(false); K.Rouse(u); yield return Game(1f); pl.Health.TakeDamage(99999f); yield return Wait(1f); bool dn = Chapter3Director.Instance.Down; Chapter3Director.Instance.Respawn(); yield return Wait(1f);
            Check(dn && !u.Awake && u.Foes.Count == 3, $"a fall and up again: the patrol whole on its road ({u.Foes.Count})");
            // thrown from the saddle: on foot; then beaten
            Put(Chapter3Cavalry.Along(u.Path, u.Cum, u.S + u.Dir * 25f, out _), u.Foes[0].transform.position); yield return Wait(0.5f); K.Rouse(u); yield return Game(1f); var one = u.Foes.Find(f => f.Mounted != null); one.Dismount(true); one.KnockDown(Vector3.back, 1.2f); yield return Game(4f);
            Check(one.Mounted == null && (!one.IsAlive || one.GetComponent<EnemyAI>().enabled), "thrown: he fights on foot"); int coins = Chapter1Loot.Drachmas; foreach (var f in u.Foes) if (f != null) f.Health.TakeDamage(99999f); yield return Game(1f);
            Check(u.Gone && Chapter1Loot.Drachmas == coins + 6, "the patrol beaten, +6");
            // the post at the bridge
            var br = K.Units.Find(q => q.Id == "bridge"); Put(Chapter3Land.At(291f, 184f), br.Path[0]); yield return Wait(1f); yield return Shot("04_puente"); yield return Until(() => br.Awake, 12f, "the bridge's guards see him");
            yield return Game(6f); yield return Shot("05_puente_pelea"); foreach (var f in br.Foes) if (f != null) f.Health.TakeDamage(99999f); yield return Game(1f); Check(br.Gone, "the bridge won");
            Put(Chapter3Land.At(289f, 232f), Chapter3Land.At(280f, 260f)); Time.timeScale = 4f; yield return Until(() => M.Has("river"), 5f, "over the river"); yield return Quiet(); Time.timeScale = 1f;
        }

        IEnumerator Plataea()
        {
            foreach (var q in M.Cavalry.Units) if (q.Awake) foreach (var f in q.Foes) if (f != null) f.Health.TakeDamage(99999f);
            Vector3 sq = C.Chief.transform.position; Put(sq + new Vector3(1.6f, 0f, 1.2f), sq); yield return Wait(1f); yield return Shot("06_platea");
            Check(C.People.Count >= 7 && C.Wagon != null, $"in the square: {C.People.Count} and the cart"); Time.timeScale = 5f; yield return Quiet(); Time.timeScale = 1f;
            if (!Press("ARIMNESTO")) yield break; Time.timeScale = 5f; yield return Quiet(); Time.timeScale = 1f; Check(M.Has("plataea_met") && M.People == 8, "met Arimnestos: 8 people");
            for (int i = 0; i < 3; i++)
            {
                if (way == "woods" && i == 2) continue; // (one family is not told)
                var f = M.Families[i]; Check(f != null, "family " + i + " there"); if (f == null) continue; Put(f.transform.position + f.transform.forward * 1.7f, f.transform.position); yield return Wait(0.8f); float drop = f.transform.position.y - Chapter3Land.HeightAt(f.transform.position.x, f.transform.position.z); Check(Mathf.Abs(drop) < 1.2f, $"at the door, {drop:0.0} m over the land");
                yield return Shot("07_familia" + i); if (Press("AVISAR")) { Time.timeScale = 5f; yield return Quiet(); Time.timeScale = 1f; }
            }
            var e = M.Elder; Put(e.transform.position + Vector3.right * 1.8f, e.transform.position); yield return Wait(0.8f); yield return Shot("08_lacon");
            if (Press("LACON")) { Time.timeScale = 5f; yield return Pick(way == "woods" ? "ESTORBAS" : "LOS NIÑOS"); Time.timeScale = 5f; yield return Quiet(); Time.timeScale = 1f; }
            Check(M.Has(way == "woods" ? "elder_stays" : "elder"), "Lacon: " + (M.Has("elder") ? "comes" : "stays"));
            if (way != "woods") for (int k = 0; k < 3; k++)
            {
                Put(M.SacksAt + new Vector3(2f, 0f, -1.5f), M.SacksAt); yield return Wait(0.4f); if (k == 0) yield return Shot("09_sacos"); Press("SACO DE TRIGO"); yield return Wait(0.3f); if (k == 0) yield return Shot("10_saco");
                Put(C.Wagon.position - C.Wagon.right * 2.6f, C.Wagon.position); yield return Wait(0.4f); if (k == 0) yield return Shot("11_carro"); Press("DEJAR EL SACO");
            }
            Check(way == "woods" || M.Has("wheat"), "the wheat loaded"); Check(M.People == (way == "woods" ? 22 : 30), $"{M.People} people");
            Put(sq + new Vector3(1.6f, 0f, 1.2f), sq); yield return Wait(0.6f);
            if (way == "woods") { Chapter3.Hour = Chapter3Main.Dusk + 0.05f; } else Press("ARIMNESTO"); // (night falls on them)
            Time.timeScale = 4f; yield return Pick(way == "pass" ? "EL PASO" : way == "woods" ? "EL BOSQUE" : "EL SENDERO"); yield return Until(() => M.Fighting, 60f, "Plataea burning, the rearguard"); Time.timeScale = 1f; yield return Wait(0.6f); yield return Shot("12_arde");
            // lost once: it begins again
            if (way == "pass") { yield return Game(2f); pl.Health.TakeDamage(99999f); yield return Wait(1f); Chapter3Director.Instance.Respawn(); yield return Game(4f); int alive = M.Foes.FindAll(f => f != null && f.IsAlive).Count; Check(M.Fighting && alive == 5, $"fallen and up: the fight again, {alive} foes"); }
            yield return Slay(7f, "13_retaguardia"); Time.timeScale = 4f; yield return Until(() => M.Has("rear_won"), 20f, "the rearguard won"); yield return Quiet(); Time.timeScale = 1f; Check(C.Way == way && !C.Halt, $"on the way: {C.Way}, camp at {C.CampS:0}, ambush {C.AmbushS:0}, meadow {C.MeadowS:0}, heads {C.HeadsS:0}, Megara {C.Len:0} m");
        }

        /// <summary>To Arimnestos, on the road.</summary>
        IEnumerator Order(string what, string shot)
        {
            Vector3 c = C.Chief.transform.position; Put(c + C.Chief.transform.right * 1.8f, c); yield return null; yield return null; if (!Press("ARIMNESTO")) yield break; yield return Wait(0.3f); if (shot != null) yield return Shot(shot); yield return Pick(what);
        }
        /// <summary>In low heart one sits down: fetched; the next one is not.</summary>
        IEnumerator Stragglers()
        {
            M.DebugColumn(M.Food, 20f); int n = C.People.Count, people = M.People; yield return Follow(() => M.Straggler != null, 90f, "somebody sits down"); var f = M.Straggler; yield return Game(3f);
            Put(f.transform.position + f.transform.forward * 2f, f.transform.position); yield return Wait(0.5f); yield return Shot("14c_rezagado"); Check(f.InActivity && C.People.Count == n - 1, f.DisplayName + " sits by the road"); Press("LEVANTAR"); yield return Game(2f); Check(M.Fetched == 1 && C.People.Count == n && M.People == people, "fetched");
            M.Drop(); Check(M.Straggler != null, "another"); Time.timeScale = 8f; yield return Until(() => M.Straggler == null, 70f, "gone"); Time.timeScale = 1f; Check(M.People == people - 1 && M.Lost == 1, $"not fetched: {M.People} left"); M.DebugColumn(M.Food, 55f);
        }
        IEnumerator AtSpot(string id, string expect, string shot = null)
        {
            var s = M.SpotOf(id); if (s == null) { Check(false, "no spot " + id); yield break; } Vector3 off = pl.transform.position - s.At; Vector3 side = Vector3.Cross(Vector3.up, M.CampAt - s.At); side.y = 0f; Put(s.At + side.normalized * 0.9f, s.At); yield return Wait(0.5f); if (shot != null) yield return Shot(shot); Press(expect); yield return null;
        }
        IEnumerator Meal(string label) { yield return AtSpot("meal", "REPARTIR"); int f = M.Food; float h = M.Heart; yield return Pick(label); yield return Wait(0.2f); Check(M.Fed && M.Food < f && M.Heart > h, $"the meal: {f} -> {M.Food} rations, heart {h:0} -> {M.Heart:0}"); }
        IEnumerator CampNight()
        {
            int n = C.People.FindAll(f => f.InActivity).Count; Check(n >= C.People.Count - 1, $"round the fire: {n}/{C.People.Count}, {M.Lying} lying, {C.People.FindAll(f => f.InActivity && f.ActivityKind == Fighter.ActLie).Count} of them seen so"); Check(M.SaveHere() != null, "no saving before sleeping"); Check(M.Lying == M.Hurt && (M.Hurt > 0 || way == "pass"), $"{M.Hurt} wounded");
            if (way == "shepherds") yield return Goats();
            foreach (var id in way == "shepherds" ? new[] { "forage" } : new[] { "forage", "forage", "forage" }) { int f0 = M.Food; bool one = M.Food == f0; yield return AtSpot(id, "RECOGER", M.Spots.FindAll(q => q.Id == "forage" && q.On()).Count == 3 ? "16b_recoger" : null); yield return Quiet(); Check(M.Food == f0 + 6, $"gathered: {f0} -> {M.Food}"); }
            yield return Meal(way == "woods" ? "MEDIA" : "RACION ENTERA"); yield return Game(4f); Put(M.CampAt + new Vector3(0f, 0f, -8f), M.CampAt); yield return Wait(0.5f); yield return Shot("16c_cena");
            if (way != "woods") while (M.Lying > 0) { int l = M.Lying; yield return AtSpot("hurt", "VENDAR", l == M.Hurt ? "16d_herido" : null); yield return Quiet(); Check(M.Lying == l - 1, $"tended: {M.Lying} left"); if (M.Lying == l) break; }
            if (way != "woods") { yield return AtSpot("story", "LACON", "16e_lacon"); Time.timeScale = 5f; yield return Quiet(); Time.timeScale = 1f; Check(M.Has("story"), "Lacon's story"); }
            if (way == "pass") { yield return AtSpot("damon", "QUE TE MIRA", "16i_damon"); Time.timeScale = 5f; yield return Pick("FUI YO"); Time.timeScale = 5f; yield return Quiet(); Time.timeScale = 1f; Check(M.Has("damon_told"), $"Damon told, heart {M.Heart:0}"); }
            if (way == "woods") { yield return AtSpot("burner", "FRIXO", "16j_carbonero"); Time.timeScale = 5f; yield return Quiet(); Time.timeScale = 1f; Check(M.Has("den_known"), "the charcoal burner's boy"); }
            yield return AtSpot("talk", "PANTITES", "16f_pantites"); yield return Wait(1.5f); yield return Shot("16m_habla"); Time.timeScale = 5f; yield return Pick(way == "woods" ? "ENTONCES" : "MIRA"); if (way == "shepherds") { yield return null; Time.timeScale = 5f; yield return Pick("YO TAMBIEN"); } Time.timeScale = 5f; yield return Quiet(); Time.timeScale = 1f;
            int food = M.Food, people = M.People, lying = M.Lying; yield return AtSpot("sleep", "DORMIR", "16g_manta"); yield return Pick(way == "pass" ? "YO" : way == "woods" ? "NADIE" : "PANTITES");
            if (way == "pass") { yield return Slay(5f, "16h_noche"); yield return Until(() => !M.Fighting, 20f, "the night's fight over"); }
            yield return Until(() => M.Has("camped"), 30f, "dawn"); yield return Quiet(); Check(M.Has("camped") && Mathf.Abs(Chapter3.Hour - 6.7f) < 0.6f && Chapter3.Day == 1, $"slept: day {Chapter3.Day + 1} {Journey.Clock(Chapter3.Hour)}, watch {M.Watch}");
            Check(way == "woods" ? M.Food == Mathf.Max(0, food - 20) && M.People == people - lying : M.Food == food && M.People == people, $"at dawn {M.Food} rations (were {food}), {M.People} people (were {people}, {lying} lying), heart {M.Heart:0}; the wounded over: {M.Hurt}");
        }
        IEnumerator CampNoon()
        {
            yield return Wait(3f); Put(M.CampAt + new Vector3(0f, 0f, 8f), M.CampAt); yield return Wait(1f); yield return Shot("23b_mediodia"); int n = C.People.FindAll(f => f.InActivity).Count; Check(n >= C.People.Count - 1, $"noon's camp: {n}/{C.People.Count} sitting, {M.Lying} wounded, {M.Food} rations, heart {M.Heart:0}");
            if (way != "woods") yield return Meal(M.Food >= M.People ? "RACION ENTERA" : "MEDIA"); while (M.Lying > 0) { int l = M.Lying; yield return AtSpot("hurt", "VENDAR"); yield return Quiet(); if (M.Lying == l) { Check(false, "not tended"); break; } }
            yield return AtSpot("talk", "ARIMNESTO", "23c_arimnesto"); Time.timeScale = 5f; yield return Quiet(); Time.timeScale = 1f; float h = Chapter3.Hour; yield return AtSpot("go", "LEVANTAR EL CAMPO"); yield return Until(() => M.Has("noon"), 10f, "up again"); yield return Quiet();
            Check(M.Has("noon") && !M.AtCamp && Chapter3.Hour > h + 0.9f, $"on again at {Journey.Clock(Chapter3.Hour)}, {M.People} people"); Put(C.At(C.S - 4f, 2.6f), C.At(C.S)); yield return Wait(1f); yield return Shot("23d_sigue");
        }
        IEnumerator Fast5() { Time.timeScale = 5f; yield return Quiet(); Time.timeScale = 1f; }
        void KillNest() { foreach (var f in new List<Fighter>(M.NestMen)) if (f != null && f.IsAlive) f.Health.TakeDamage(99999f); }
        /// <summary>The lookout on Actaeon's rock, silenced from behind.</summary>
        IEnumerator Post()
        {
            yield return Follow(() => M.HeldBy == "post", 300f, "under the lookout"); yield return Until(() => M.Has("post_met"), 5f, "Maron sees it"); yield return Fast5(); float s = C.S; Vector3 at = M.NestAt, road = C.At(C.S);
            Put(at + (road - at).normalized * 34f, at); pl.SetCrouch(true); yield return Wait(1f); yield return Shot("15b_puesto"); Check(M.NestMen.Count == 3 && !M.NestAwake, $"{M.NestMen.Count} lookouts, alert {M.NestAlert:0.00} from 34 m");
            Vector3 b = M.NestMen[0].transform.position - M.NestMen[0].transform.forward * 3f; Put(b, at); pl.SetCrouch(true); yield return Game(3f); yield return Shot("15c_detras"); Check(!M.NestAwake, $"behind them, crouching: alert {M.NestAlert:0.00}"); Check(C.S - s < 0.5f, "the column waits below");
            KillNest(); yield return Game(0.5f); Check(M.Has("post_quiet") && !M.Has("signal"), "the lookout silenced"); pl.SetCrouch(false); yield return Quiet(); yield return Wait(0.5f);
        }
        IEnumerator Log3()
        {
            yield return Until(() => M.Has("log_told"), 60f, "the fir in the way"); yield return Wait(1.2f); yield return Shot("15h_retrato"); foreach (var n in new[] { "PANTITES", "ARIMNESTO", "LACON EL VIEJO" }) if (n[0] != 'L') Check(Portraits.Get(n) != null, "a portrait of " + n); yield return Fast5(); Check(M.HeldBy == "log", "the column held by the fir"); Vector3 l = C.At(C.AmbushS + 13f); Put(C.At(C.AmbushS + 9.6f, 1f), l); yield return Wait(0.8f); yield return Shot("15d_tronco");
            for (int k = 0; k < 3; k++) { Press("APARTAR"); yield return Game(2.7f); yield return Quiet(); } Check(M.Has("log_clear"), "the road clear"); yield return Shot("15e_libre");
        }
        IEnumerator Goats()
        {
            for (int k = 0; k < 3; k++)
            {
                var g = M.SpotOf("goat"); if (g == null) { Check(false, "no goat"); yield break; } if (k == 0) { Vector3 a = g.At; Put(a + Vector3.right * 4f, a); pl.SetCrouch(false); yield return Game(2f); float d = (g.At - pl.transform.position).magnitude; Check(d > 5.5f, $"it runs from him: {d:0.0} m"); yield return Shot("16k_cabra"); }
                pl.SetCrouch(true); yield return null; Put(g.At + Vector3.right * 1.3f, g.At); pl.SetCrouch(true); yield return Game(0.3f); int f0 = M.Food; if (k == 0) yield return Shot("16l_cabra"); Press("COGER"); yield return Game(1.5f); yield return Quiet(); Check(M.Food == f0 + 5, $"caught: {f0} -> {M.Food}"); pl.SetCrouch(false);
            }
        }
        IEnumerator Thespians()
        {
            yield return Follow(() => M.HeldBy == "thes", 400f, "to the Thespians"); yield return Quiet(); int n = M.People, c = C.People.Count; M.WayTargetTest(out var t); Put(t + (C.At(C.S) - t).normalized * 2f, t); yield return Wait(0.8f); yield return Shot("18b_tespias"); if (!Press("EUFRON")) yield break; Time.timeScale = 5f; yield return Pick("SUBID"); Time.timeScale = 5f; yield return Quiet(); Time.timeScale = 1f;
            yield return null; yield return null; Check(M.People == n + 4 && C.People.Count == c + 3 && !M.Held, $"with them: {M.People}, seen {C.People.Count}");
        }
        IEnumerator Den()
        {
            yield return Follow(() => M.HeldBy == "den" || M.Has("den_go"), 500f, "by the den"); Time.timeScale = 5f; yield return Pick("ESPERAD"); yield return null; Time.timeScale = 1f; yield return Quiet(); Vector3 at = M.NestAt, road = C.At(C.S); Put(at + (road - at).normalized * 30f, at); yield return Wait(1f); yield return Shot("18c_guarida");
            Check(M.NestMen.Count == 4, $"{M.NestMen.Count} in the den"); foreach (var f in M.NestMen) Check(Mathf.Abs(f.transform.position.y - Chapter3Land.HeightAt(f.transform.position.x, f.transform.position.z)) < 1f, f.DisplayName + " on the ground");
            var one = M.NestMen[1]; Put(one.transform.position + one.transform.forward * 6f, one.transform.position); yield return Until(() => M.NestAwake, 8f, "seen"); yield return Game(5f); yield return Shot("18d_guarida_pelea"); yield return Up(); yield return Wait(0.3f); int food = M.Food, n = M.People, c = C.People.Count; KillNest(); yield return Until(() => M.Has("den_won"), 5f, "the den won"); yield return Fast5();
            Check(M.Food == food + (M.Has("robbed") ? 40 : 20) && M.People == n + 1 && C.People.Count == c + 1, $"the boy: {n} -> {M.People} people, {food} -> {M.Food} rations"); yield return Shot("18e_chico");
        }
        IEnumerator Ledges()
        {
            yield return Follow(() => M.HeldBy == "cloud" || M.Has("cloud_met"), 500f, "into the cloud"); yield return Fast5(); Check(M.Cairns == 1, "Fanocles lights the first"); yield return Game(4f); yield return Shot("18f_nube");
            yield return Follow(() => M.HeldBy == "cairn", 300f, "to the second cairn"); Put(C.At(C.S - 2f, 2f), C.At(C.S + 10f)); yield return Wait(1f); yield return Shot("18g_espera");
            for (int k = 1; k < 3; k++)
            {
                Vector3 c = M.CairnAt(k), r = C.At(C.SAt(150f, 522f)); Put(c + (C.At(C.S) - c).normalized * 2f, c); yield return Wait(0.8f); if (Press("ENCENDER")) { yield return Game(2.2f); Check(M.Has("cairn" + k), "cairn " + k); yield return Shot("18h_senal" + k); }
                if (k == 1) { yield return Slay(6f, "18i_lobos"); yield return Until(() => !M.Fighting, 15f, "the wolves over"); yield return Quiet(); yield return Follow(() => M.HeldBy == "cairn", 300f, "to the third cairn"); }
            }
            yield return Quiet(); Check(M.Cairns == 3, "three lights"); yield return Wait(0.2f);
        }
        /// <summary>The lookout: seen, fallen, the torches out, seen again and the beacon lit.</summary>
        IEnumerator Alarm()
        {
            foreach (var f in new[] { "ambush", "fox_warned", "warned" }) M.DebugFact(f); C.S = C.SAt(320f, 422f) - 40f; C.Place(); Put(C.At(C.S - 3f, 2f), C.At(C.S)); yield return Wait(1f);
            yield return Follow(() => M.HeldBy == "post", 300f, "under the lookout"); yield return Until(() => M.Has("post_met"), 5f, "Maron sees it"); yield return Fast5(); var one = M.NestMen[1]; Put(one.transform.position + one.transform.forward * 8f, one.transform.position); yield return Until(() => M.NestAwake, 8f, "seen"); yield return Game(1f); Check(M.Fighting && M.SaveHere() != null, "a fight, no saving");
            pl.Health.TakeDamage(99999f); yield return Wait(1f); Check(Chapter3Director.Instance.Down, "fallen"); Chapter3Director.Instance.Respawn(); yield return Game(1.5f); Check(!M.Fighting && !M.NestAwake && !M.Has("signal") && M.NestMen.Count == 3 && M.HeldBy == "post", "up again: the lookout calm as before");
            Vector3 c = C.Chief.transform.position; Put(c + C.Chief.transform.right * 1.8f, c); yield return Wait(0.5f); if (Press("ARIMNESTO")) { yield return Wait(0.3f); yield return Shot("15f_ordenes"); yield return Pick("ANTORCHAS"); } yield return Game(1f); Check(M.Has("post_dark") && !M.Held, "past it in the dark"); yield return Game(4f); Check(C.Speed > 0.5f && C.Speed < 3f, $"slowly: {C.Speed:0.0} m/s");
            one = M.NestMen[1]; Put(one.transform.position + one.transform.forward * 8f, one.transform.position); yield return Until(() => M.NestAwake, 8f, "seen again"); for (float t0 = Time.time; !M.Has("signal") && Time.time - t0 < 12f;) { pl.Health.Heal(pl.Health.Max); yield return null; } Check(M.Has("signal"), "the beacon lit"); pl.Health.Heal(pl.Health.Max); Put(M.NestAt + (C.At(C.S) - M.NestAt).normalized * 22f, M.NestAt); yield return Wait(1.2f); yield return Shot("15g_hoguera"); KillNest(); yield return Game(1f); Check(!M.Fighting && !M.Held, "over, and on");
        }
        /// <summary>The felled fir looked at in time; the one from the Cadmea not listened to.</summary>
        IEnumerator Warn()
        {
            C.S = C.AmbushS - 90f; C.Place(); Put(C.At(C.S - 3f, 2f), C.At(C.S)); yield return Wait(1f); Vector3 l = C.At(C.AmbushS + 13f); Put(C.At(C.AmbushS + 9.6f, 1f), l); yield return Wait(1f); yield return Wait(6f); yield return Shot("w1_tronco"); Press("MIRAR"); yield return Fast5(); Check(M.Has("warned"), "warned by the fir");
            Put(C.At(C.S - 3f, 2f), C.At(C.S)); yield return Follow(() => M.Has("ambush"), 200f, "to the ambush"); yield return Until(() => M.Foes.Count > 0, 5f, "they come"); Check(M.Foes.Count == 4, $"{M.Foes.Count} of them"); yield return Slay(2f, null); yield return Until(() => !M.Fighting, 20f, "over"); yield return Game(1.5f); yield return Fast5(); Check(M.Hurt == 0, "nobody hurt"); yield return Log3();
            yield return Follow(() => M.AtCamp, 400f, "to the camp"); yield return Wait(2f); yield return AtSpot("talk", "PANTITES"); Time.timeScale = 5f; yield return Pick("YO TAMBIEN"); yield return null; yield return Fast5(); float h = M.Heart; yield return AtSpot("sleep", "DORMIR"); yield return Pick("PANTITES"); yield return Until(() => M.Has("camped"), 30f, "dawn"); yield return Quiet();
            Check(M.Has("exposed") && M.Heart < h - 20f, $"Damon has told them: heart {h:0} -> {M.Heart:0}");
        }
        IEnumerator Climb()
        {
            Put(C.At(C.S - 4f, 2.6f), C.At(C.S)); yield return Wait(1f); yield return Shot("14_columna");
            // he goes off: they wait
            Put(C.At(C.S + 120f), C.At(C.S)); yield return Game(3f); float s = C.S; yield return Game(3f); Check(C.S - s < 0.1f, "he is far ahead: the column waits");
            Log($"they set out with {M.Food} rations, heart {M.Heart:0} ({M.HeartName})"); Check(M.Food == (way == "woods" ? 10 : 58), "the rations by the sacks loaded");
            yield return Order("SEGUID ASI", "14b_ordenes"); if (way == "woods") yield return Stragglers();
            yield return Follow(() => M.Has("ambush"), 500f, "to the ambush"); Check(M.Has("warned") == (way == "pass"), $"warned by Glauco: {M.Has("warned")}"); yield return Until(() => M.Foes.Count > 0, 5f, "they come"); Check(M.Foes.Count == (way == "pass" ? 3 : 5), $"{M.Foes.Count} of them"); yield return Slay(8f, "15_emboscada"); Time.timeScale = 4f; yield return Until(() => !M.Fighting, 20f, "the ambush over"); yield return Game(1.5f); yield return Quiet(); Time.timeScale = 1f;
            if (way == "pass") yield return Post();
            if (way == "woods") yield return Log3();
            yield return Follow(() => M.AtCamp, 700f, "to the camp"); yield return Wait(3f); Put(M.CampAt + new Vector3(2.6f, 0f, -2.6f), M.CampAt); yield return Wait(1f); yield return Shot("16_campamento");
            yield return CampNight();
            yield return Wait(1f); yield return Shot("17_alba");
            // from the save
            string facts = M.Facts; int people = M.People; float at = C.S; int food = M.Food; float heart = M.Heart; yield return Go(Chapter3.Continue); yield return Wait(2f);
            Check(M != null && M.Facts == facts && M.People == people && M.Food == food && Mathf.Abs(M.Heart - heart) < 3f && Mathf.Abs(C.S - at) < 12f && C.Way == way && (pl.transform.position - C.At(C.S)).magnitude < 25f, $"CONTINUAR: {M.People} people, column at {C.S:0} (was {at:0}), he is {(pl.transform.position - C.At(C.S)).magnitude:0} m from it"); yield return Shot("18_continuar");
            if (way != "woods") { yield return Order("APRETAD", null); Check(M.Fast, "forced pace"); }
            if (way == "pass") yield return Thespians(); else if (way == "woods") yield return Den(); else yield return Ledges();
            yield return Follow(() => M.Has("meadow"), 700f, "to the meadow"); Time.timeScale = 4f; yield return Quiet(); Time.timeScale = 1f; Check(M.Has("ahead") == (way != "woods"), $"ahead of the riders: {M.Has("ahead")}; heart {M.Heart:0}");
        }

        IEnumerator Pass()
        {
            yield return Shot("19_pradera"); int logs = way == "woods" ? 0 : 1;
            foreach (var (at, w, id) in new[] { (M.LogsAt, "TRONCOS", "prep_logs"), (M.StonesAt, "PIEDRAS", "prep_stones"), (M.PostsAt, "ARQUEROS", "prep_posts") })
            { if (id == "prep_logs" && logs == 0) continue; Put(at + Vector3.forward * 0.8f, at); yield return Wait(0.5f); if (Press(w)) { yield return Game(1.5f); yield return Shot("20_" + id); yield return Quiet(); } Check(M.Has(id), id); }
            yield return Follow(() => C.S >= C.HeadsS + 45f, 400f, "through the pass"); Put(M.HeadsAt + Vector3.back * 1f, M.LogsAt); yield return Wait(1f); yield return Shot("21_paso_listo");
            if (way == "pass") M.DebugColumn(M.Food, 80f); float stood = M.Heart; if (!Press("ESPERAR")) yield break;
            for (int w = 1; w <= 3; w++)
            {
                yield return Until(() => M.Wave == w && M.Fighting, 60f, "wave " + w); int rid = M.Foes.FindAll(f => f.Mounted != null).Count; Check(w == 2 && logs == 0 ? rid == (Arg("-ch3loose") ? 2 : 4) && M.Foes.Count == (Arg("-ch3loose") ? 3 : 4) : w == 3 && logs == 0 ? rid == 1 : rid == 0, $"wave {w}: {M.Foes.Count} foes, {rid} riding"); if (w == 3) Check(M.Captain != null && M.Captain.DisplayName.StartsWith("Artembares"), $"Artembares himself, {M.Captain?.Health.Max:0} of life");
                if (w == 1)
                {
                    Vector3 mouth = C.At(C.HeadsS - 38f); Put(M.StonesAt + Vector3.back * 0.6f, mouth); float t0 = Time.time; while (Time.time - t0 < 14f && !M.Foes.Exists(f => f != null && (f.transform.position - mouth).magnitude < 14f)) yield return null;
                    if (Press("SOLTAR")) { yield return Game(1.0f); yield return Shot("22_piedras"); yield return Game(1.5f); Check(M.Rolled > 0, $"the stones: {M.Rolled} under them"); }
                }
                else Put(M.HeadsAt, M.LogsAt);
                yield return Slay(w == 1 ? 4f : 9f, "23_oleada" + w); yield return Until(() => !M.Fighting, 15f, "wave " + w + " over");
            }
            Time.timeScale = 4f; yield return Until(() => M.Has("stand_won"), 20f, "the pass held"); yield return Quiet(); Time.timeScale = 1f; Check(ChapterSave.LoadChapter3().Facts.Contains("stand_won"), "saved");
            Check(M.DamonStood == (way == "pass"), $"Damon with his spear in the pass: {M.DamonStood}");
            Check(M.Volunteers == (stood >= 70f ? 2 : 0) + (Arg("-ch3loose") ? 2 : 0), $"volunteers {M.Volunteers}, heart {stood:0}");
            yield return Follow(() => M.AtCamp, 700f, "down to noon's camp"); yield return CampNoon();
            yield return Follow(() => M.InScene, 1200f, "down to Megara"); Time.timeScale = 1f; yield return Wait(1f); yield return Shot("24_megara"); Time.timeScale = 4f; yield return Until(() => M.Finished, 60f, "the end"); Time.timeScale = 1f; yield return Wait(2.5f); yield return Shot("25_fin");
            Check(ChapterSave.Opened >= 4 && M.People + M.Lost == (way == "woods" ? 23 : way == "pass" ? 34 : 30), $"the end: {M.People} arrived, {M.Lost} lost");
        }
    }
}
