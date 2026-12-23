using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Progression;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>"-ch3test -ch3main -ch3life": Plataea's people and errands, the Persians' horses, Hysiae, what each place
    /// has, the things to use, the save, and what of it goes with the column.</summary>
    public partial class Chapter3MainTest
    {
        Chapter3Main.Thing T(string id) => M.ThingOf(id);
        /// <summary>Before a thing, on the side from which it can be had.</summary>
        IEnumerator By(string id, float off = 1.2f)
        {
            var t = T(id); if (t == null) { Check(false, "no " + id); yield break; }
            for (int k = 0; k < 12; k++)
            {
                Vector3 p = t.At + Quaternion.Euler(0f, 180f + k * 30f, 0f) * Vector3.forward * off; p.y = Chapter3Land.HeightAt(p.x, p.z); bool free = true;
                foreach (var c in Physics.OverlapCapsule(p + Vector3.up * 0.7f, p + Vector3.up * 1.5f, 0.35f, ~0, QueryTriggerInteraction.Ignore)) if (!c.transform.IsChildOf(pl.transform) && !(c is MeshCollider)) free = false;
                if (free || k == 11) { if (!free) Log("no free side at " + id); Put(p, t.At); break; }
            }
            yield return Wait(0.5f);
        }
        IEnumerator Speech() { Time.timeScale = 5f; yield return Quiet(); Time.timeScale = 1f; yield return null; }
        IEnumerator Meet3(string name, string shot) { var f = M.FolkOf(name); Check(f != null, name + " there"); if (f == null) yield break; Vector3 d = f.transform.forward; Fighter near = null; float nd = 5f; foreach (var o in FindObjectsByType<Fighter>(FindObjectsSortMode.None)) if (o != f && o != pl && !M.Group.Contains(o)) { float q = (o.transform.position - f.transform.position).magnitude; if (q < nd) { nd = q; near = o; } } if (near != null) { d = f.transform.position - near.transform.position; d.y = 0f; d.Normalize(); } /* (not nearer to another) */ Put(f.transform.position + d * 1.6f, f.transform.position); yield return Wait(0.6f); if (shot != null) yield return Shot(shot); Press("HABLAR CON " + name.ToUpperInvariant()); yield return null; }

        IEnumerator LifeTour()
        {
            way = "life"; yield return Go(Chapter3.FromMenu); Time.timeScale = 5f; yield return Until(() => M.Has("set_out"), 60f, "the opening"); Time.timeScale = 1f; var D = Chapter3Director.Instance; Chapter3.Hour = 8f;
            int before = Chapter1Loot.Drachmas;
            if (!Arg("-ch3sit")) {
            // the farm: a chest, grain, a story, water
            yield return By("chest_farm"); yield return Shot("01_granja"); if (Press("COFRE")) { yield return Wait(0.3f); yield return Shot("02_cofre"); yield return Pick("TOMAR TODO"); yield return Wait(0.3f); Check(Chapter1Loot.Drachmas == before + 5, $"from the chest: {before} -> {Chapter1Loot.Drachmas}"); }
            yield return By("bread_farm"); if (Press("RECOGER")) yield return Speech(); Check(M.Has("bread_farm"), "the grain");
            yield return By("see_farm"); if (Press("MIRAR")) { yield return Wait(1.5f); yield return Shot("03_historia"); yield return Speech(); } Check(M.SightsSeen == 1, "a story");
            pl.Health.TakeDamage(pl.Health.Max * 0.4f); float hp = pl.Health.Current; yield return By("water_farm", 2.1f); if (Press("BEBER")) { yield return Wait(1.2f); yield return Shot("04_beber"); } Check(pl.Health.Current > hp, $"he drinks: {hp:0} -> {pl.Health.Current:0}"); yield return Game(1f); Press("LEVANTARSE"); yield return Game(2f);
            // the horses: from behind, crouching, without a cry; then the whole camp awake
            Vector3 hc = Chapter3Main.Loc("horsecamp", 0f, -40f); Put(hc, T("horses").At); pl.SetCrouch(true); yield return Until(() => M.NestMen != null, 5f, "the horses' guards"); yield return Wait(1f); pl.SetCrouch(true); int had = M.HorsesLeft; yield return Shot("05_caballos"); Check(M.NestMen != null && M.NestMen.Count == 4 && !M.NestAwake && had >= 7, $"{had} horses, {M.NestMen?.Count} guards, alert {M.NestAlert:0.00}");
            Put(T("horses").At + Vector3.back * 2f, T("horses").At); yield return Wait(0.4f); Press("SOLTAR LOS CABALLOS"); yield return Until(() => M.Has("horses_loose"), 8f, "loose"); yield return Game(2.2f); yield return Shot("06_desbocados"); yield return Until(() => M.NestAwake, 5f, "they wake"); Check(M.Fighting, "the guards come"); for (float t = 0f; t < 4f; t += Time.deltaTime) { pl.Health.Heal(200f); yield return null; } yield return Slay(1f, "07_mozos"); // (standing among four of them he may fall, and then they calm down) yield return Until(() => M.Has("camp_won"), 10f, "the camp won"); yield return Game(8f); Check(M.HorsesLeft <= 1 && !M.Fighting, $"{M.HorsesLeft} horse left");
            yield return By("chest_horsecamp"); if (Press("COFRE")) { yield return Pick("TOMAR TODO"); yield return Wait(0.3f); ChoiceMenu.Instance?.Close(); }
            // the other places before Plataea
            foreach (var id in new[] { "bridge", "spring", "demeter" }) { yield return By("see_" + id); yield return Wait(0.5f); yield return Speech(); yield return Shot("08_" + id); if (Press("MIRAR")) yield return Speech(); }
            yield return By("pray_demeter", 1.9f); if (Press("REZAR")) { yield return Wait(1.5f); yield return Shot("09_rezar"); } Check(M.Has("pray_demeter"), "a prayer"); yield return Game(1f); Press("LEVANTARSE"); yield return Game(2f);
            yield return By("bench_spring", 1f); if (Press("SENTARSE")) { yield return Game(3f); yield return Shot("10_banco"); Check(pl.InActivity, "sitting"); Press("LEVANTARSE"); yield return Game(2f); }
            // Hysiae: nobody goes before Plataea does
            var hy = Chapter3Main.Loc("hysiae", -7f, 3f); Put(hy, Chapter3Main.Loc("hysiae", -7f, 6f)); yield return Wait(1.5f); yield return Speech(); yield return Meet3("Nicandro de Hisias", "11_hisias"); yield return Speech(); Check(!M.Has("hys_in"), "not before Plataea");
            }
            // Plataea
            Vector3 sq = C.Chief.transform.position; Put(sq + new Vector3(1.6f, 0f, 1.2f), sq); yield return Wait(2f); Time.timeScale = 5f; yield return Quiet(); Time.timeScale = 1f; Check(M.FolkSeen >= 18, $"{M.FolkSeen} neighbours about"); string w0 = M.Walkers; float t0 = Time.realtimeSinceStartup; int fr = Time.frameCount; yield return Wait(6f); Check(M.Walkers != w0, $"they come and go: {w0} -> {M.Walkers}; {(Time.frameCount - fr) / (Time.realtimeSinceStartup - t0):0} fps");
            yield return High("12_plaza", sq, 26f, 200f); yield return High("12b_plaza", sq, 30f, 60f); yield return High("12c_pozo", Chapter3Main.Loc("plataea", -11f, 9f), 9f, 200f); yield return High("12d_portico", Chapter3Main.Loc("plataea", -25f, 32f), 9f, 160f); yield return High("12f_sentados", Chapter3Main.Loc("plataea", -25f, 31f), 4f, 200f); yield return High("12g_cabra", M.GoatNow.transform.position, 5f, 240f); yield return High("12h_mirto", M.FolkOf("Mirto").transform.position, 4f, 60f); yield return High("12e_altar", Chapter3Main.Loc("plataea", 13f, -14f), 9f, 210f);
            { var es = M.FolkOf("Estilbon"); Transform hip = null; foreach (var t in es.GetComponentsInChildren<Transform>()) if (hip == null && (t.name.ToLower().Contains("hip") || t.name.ToLower().Contains("pelvis"))) hip = t; string H() => $"{hip?.name} {hip.position.y - Chapter3Land.HeightAt(hip.position.x, hip.position.z):0.00}"; string h1 = H(); Put(es.transform.position + es.transform.forward * 4f, es.transform.position); yield return Wait(3f); Log($"sitting: hips {h1} with him far, {H()} near; {es.InActivity} {es.ActivityKind}"); string Y(Fighter f) { Physics.Raycast(f.transform.position + Vector3.up * 0.6f, Vector3.down, out var hh, 3f, Ragdoll.GroundMask, QueryTriggerInteraction.Ignore); return $"{f.DisplayName}: body {f.transform.position.y - Chapter3Land.HeightAt(f.transform.position.x, f.transform.position.z):0.00} over the land, {f.transform.position.y - hh.point.y:0.00} over {hh.collider?.name}, scale {f.transform.localScale.y:0.00}"; } pl.TryActivity(Fighter.ActSitGround); yield return Wait(5f); Log(Y(es)); Log(Y(pl)); yield return High("12i_sentado", es.transform.position, 4f, 200f); yield return High("12j_sentado", es.transform.position, 3f, 90f); Put(sq + new Vector3(1.6f, 0f, 1.2f), sq); yield return Wait(1f); if (Arg("-ch3sit")) { End(); yield break; } }
            Press("ARIMNESTO"); yield return Speech(); Check(M.Has("plataea_met"), "met Arimnestos");
            yield return Meet3("Dexipo", null); yield return Wait(1.2f); yield return Shot("13_vecino"); yield return Speech();
            yield return Meet3("Damaso el herrero", "14_herrero"); Time.timeScale = 5f; yield return Pick("LANZAS"); yield return Speech(); Check(M.Has("smith_spears"), "the spears");
            yield return Meet3("Mirto", "15_mirto"); yield return Speech(); Check(M.Has("goat_ask"), "the goat asked for"); var g = M.GoatNow; Put(g.transform.position + new Vector3(0f, 0f, -1.8f), g.transform.position); yield return Wait(0.5f); yield return Shot("16_nieve"); Press("NIEVE"); yield return null; Vector3 girl = M.FolkOf("Mirto").transform.position; Put(girl + new Vector3(0f, 0f, 14f), girl); yield return Game(3f); yield return Shot("17_nieve_sigue"); yield return Meet3("Mirto", null); yield return Speech(); Check(M.Has("goat_home"), "the goat home");
            yield return Meet3("Climene, sacerdotisa de Hera", "18_climene"); yield return Speech(); yield return Wait(0.5f); yield return Shot("19_hera"); Put(C.Wagon.position - C.Wagon.right * 2.6f, C.Wagon.position); yield return Wait(0.4f); Press("HERA"); Check(M.Has("hera_in"), "Hera in the cart");
            yield return By("see_plataea"); if (Press("MIRAR")) yield return Speech(); yield return By("water_plataea", 2.2f);
            // the gate, a street
            var gd = M.FolkOf("Guardia de la puerta norte"); if (gd != null) { Put(gd.transform.position + gd.transform.forward * -4f, gd.transform.position); yield return Wait(1f); yield return Shot("20_puerta"); } else Check(false, "no guard at the north gate");
            yield return By("see_hysiae"); if (Press("MIRAR")) yield return Speech(); int n = M.People; yield return Wait(1f); yield return Meet3("Nicandro de Hisias", null); yield return Speech(); Check(M.Has("hys_in") && M.People == n + 4, $"those of Hysiae: {n} -> {M.People}");
            // on from the save: all of it still so
            yield return Wait(1f); Check(M.SaveHere() == null, "saved"); string facts = M.Facts; int dr = Chapter1Loot.Drachmas; yield return Go(Chapter3.Continue); yield return Wait(1.5f); Check(M.Facts == facts && Chapter1Loot.Drachmas == dr && Chapter1Loot.LootedCount == 2 && M.GoatNow == null, $"CONTINUAR: {Chapter1Loot.LootedCount} chests looted, {dr} drachmas"); Check(M.HorsesLeft <= 1, "the horses still gone");
            yield return By("chest_farm"); if (Press("COFRE")) { yield return Wait(0.3f); Check(ChoiceMenu.Instance.Describe().Contains("CERRAR") && !ChoiceMenu.Instance.Describe().Contains("TOMAR TODO"), "the chest is empty"); ChoiceMenu.Instance.Close(); yield return Wait(0.4f); }
            // they set out: it goes with them
            var fam = M.Families[0]; Put(fam.transform.position + fam.transform.forward * 1.7f, fam.transform.position); yield return Wait(1f); if (Press("AVISAR")) yield return Speech(); sq = C.Chief.transform.position; Put(sq + new Vector3(1.6f, 0f, 1.2f), sq); yield return Wait(1f); Press("ARIMNESTO"); Time.timeScale = 4f; yield return Pick("EL PASO"); yield return Until(() => M.Fighting, 60f, "the rearguard"); Time.timeScale = 1f;
            Check(M.Food == 10 + 8 + 4 && Mathf.Abs(M.Heart - (42f + 5f + 4f + 6f + 3f + 4f + 2f)) < 1f, $"with the column: {M.Food} rations, heart {M.Heart:0}"); Check(M.FolkSeen == 0 && C.People.Exists(f => f != null && f.DisplayName == "Doris de Hisias"), "the streets empty; those of Hysiae in the column");
            yield return Slay(3f, "21_arde"); yield return Until(() => M.Has("rear_won"), 20f, "won"); yield return Speech();
            // up on the mountain
            foreach (var id in new[] { "actaeon", "halt", "folds", "nymphs", "zeus", "meadow", "heads", "eleutherae" }) { yield return By("see_" + id); yield return Shot("22_" + id); if (Press("MIRAR")) yield return Speech(); }
            Check(M.SightsSeen == M.SightsAll, $"all the stories: {M.SightsSeen}/{M.SightsAll}"); float h0 = M.Heart; yield return By("nymph_cup", 1f); if (Press("COPA")) { yield return Wait(0.3f); yield return Shot("23_copa"); yield return Pick("LLEVARTE"); } Check(M.Has("nymph_theft") && M.Heart < h0 - 6f, $"the cup taken: heart {h0:0} -> {M.Heart:0}");
            foreach (var id in new[] { "zeus", "eleutherae", "den" }) { yield return By("chest_" + id); yield return Shot("24_cofre_" + id); if (Press("COFRE")) { yield return Pick("TOMAR TODO"); yield return Wait(0.3f); ChoiceMenu.Instance?.Close(); yield return Wait(0.3f); } }
            int food = M.Food; foreach (var id in new[] { "folds", "eleutherae" }) { yield return By("bread_" + id); if (Press("RECOGER")) yield return Speech(); } Check(M.Food == food + 16, $"bread on the way: {food} -> {M.Food}");
            yield return By("fire_folds", 1.8f); yield return Wait(1f); yield return Meet3("Tirsis el pastor", "25_pastor"); yield return Speech(); yield return By("fire_halt", 1.8f); if (Press("FUEGO")) { yield return Game(3f); yield return Shot("26_fuego"); }
        }
        IEnumerator High(string name, Vector3 c, float d, float yaw)
        {
            cam.enabled = false; Vector3 at = c + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * d; at.y = Chapter3Land.HeightAt(at.x, at.z) + d * 0.4f; cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(c + Vector3.up * 1f - at)); yield return Wait(0.3f); yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_c3m_" + way + "_" + name + ".png"), tex.EncodeToPNG()); Destroy(tex); cam.enabled = true;
        }
    }
}
