using System.Collections;
using Gladiator.Character;
using Gladiator.Combat;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// "-combotest": the three-blow light combo of the sword and the spear. On the road out of Corinth the player chains
    /// three light blows with each loadout (sword and shield, spear and shield, spear in both hands), each click pressed
    /// during the blow before it, as a player clicking along would. Logs the combo step and the clip of every blow and
    /// pictures each one at its strike. Lines start with "[COMBOTEST]".
    /// </summary>
    public class ComboAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-combotest") < 0) return;
            if (FindAnyObjectByType<ComboAutoTest>() != null) return;
            var go = new GameObject("ComboAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<ComboAutoTest>();
        }

        static void Log(string s) { Debug.Log("[COMBOTEST] " + s); }
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_combo_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
        }

        Camera cam; Fighter pf;

        void Frame()
        {
            Transform t = pf.transform;
            Vector3 at = t.position + Vector3.up * 1.1f;
            cam.transform.position = at - t.forward * 1.2f + t.right * 3.4f + Vector3.up * 0.5f;
            cam.transform.rotation = Quaternion.LookRotation(at + t.forward * 0.5f - cam.transform.position);
        }

        IEnumerator Start()
        {
            yield return Wait(1.5f);
            Corinth.SkipStay = true;
            Journey.StartOffline(0);
            float t0 = Time.realtimeSinceStartup;
            while (JourneyDirector.Instance == null && Time.realtimeSinceStartup - t0 < 60f) yield return null;
            yield return Wait(2f);
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc == null) { Log("FAIL no player"); Application.Quit(1); yield break; }
            pf = pc.Fighter; pc.enabled = false;
            var ac = FindAnyObjectByType<ArenaCamera>(); if (ac != null) ac.enabled = false;
            cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
            var poser = pf.GetComponent<HumanoidPoser>();

            // the skirt as cloth: standing, walking, running, a turn, stopping; from the side
            var skirt = pf.GetComponentInChildren<SkirtCloth>();
            Log($"skirt cloth: {(skirt != null ? "on" : "NONE")}");
            if (skirt != null)
            {
                void Side(float back, float side) { Transform tr = pf.transform; Vector3 at = tr.position + Vector3.up * 0.8f; cam.transform.position = at - tr.forward * back + tr.right * side + Vector3.up * 0.2f; cam.transform.rotation = Quaternion.LookRotation(at - cam.transform.position); }
                IEnumerator Drive(float secs, Vector3 dirLocal, bool walk, string shot, float shotAt, float back, float side)
                {
                    bool taken = false;
                    for (float t = 0f; t < secs; t += Time.deltaTime)
                    {
                        Vector3 dd = pf.transform.TransformDirection(dirLocal); dd.y = 0f;
                        pf.WalkMode = walk; pf.Move(dd); if (dd.sqrMagnitude > 0.01f) pf.SetFacing(dd);
                        Side(back, side);
                        if (!taken && t >= shotAt) { taken = true; Vector2 h = skirt.HemOffset(); Log($"  {shot}: hem off the skinned skirt mean {h.x * 100f:0.0} cm, most {h.y * 100f:0.0} cm"); yield return Shot("falda_" + shot); }
                        yield return null;
                    }
                }
                Vector3 stay = Vector3.zero;
                // at ease, the weapon put away: from the side, the other, in front; how much he jumps as he sets off, stops, draws
                var rg = pf.GetComponentInChildren<HumanoidRig>(); Vector3 was = Vector3.zero; float jump = 0f; bool watch = true;
                IEnumerator Watch()
                {
                    while (watch)
                    {
                        Vector3 h = pf.transform.InverseTransformPoint(rg.Bones[SomaSkeleton.LeftHand].position);
                        if (was != Vector3.zero && Time.deltaTime < 0.05f) jump = Mathf.Max(jump, (h - was).magnitude / Time.deltaTime);
                        was = h; yield return new WaitForEndOfFrame();
                    }
                }
                pf.SetSheathed(true, true);
                yield return Drive(2f, stay, true, "0_lado", 1.8f, 0f, 2.8f);
                yield return Drive(0.6f, stay, true, "0_lado2", 0.4f, 0f, -2.8f);
                yield return Drive(0.6f, stay, true, "0_frente", 0.4f, -2.8f, 0.6f);
                StartCoroutine(Watch());
                yield return Drive(0.8f, Vector3.forward, true, "0_arranca", 0.15f, 0f, 2.8f); Log($"setting off: the hand's fastest {jump:0.0} m/s"); jump = 0f;
                yield return Drive(1.2f, stay, true, "0_para", 0.2f, 0f, 2.8f); Log($"stopping: {jump:0.0} m/s"); jump = 0f;
                pf.SetSheathed(false);
                yield return Drive(1.5f, stay, true, "0_saca", 0.4f, 0f, 2.8f); Log($"drawing: {jump:0.0} m/s"); watch = false;
                yield return Drive(2f, stay, true, "1_quieto", 1.8f, 0.2f, 2.6f);
                long k0 = SkirtCloth.Ticks; int f0 = Time.frameCount; int s0 = skirt.Steps;
                yield return Drive(2.5f, Vector3.forward, true, "2_camina", 2f, 0.2f, 2.8f);
                yield return Drive(2.5f, Vector3.forward, false, "3_corre", 2f, 0.2f, 3.2f);
                yield return Drive(1.2f, new Vector3(1f, 0f, 0.3f), false, "4_gira", 0.5f, 2.8f, 1f);
                yield return Drive(0.35f, stay, true, "5_frena", 0.3f, 0.2f, 2.8f);
                yield return Drive(2f, stay, true, "6_quieto", 1.9f, 0.2f, 2.8f);
                int fr = Time.frameCount - f0;
                Log($"skirt cost {(SkirtCloth.Ticks - k0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency / Mathf.Max(1, fr):0.000} ms a frame (all skirts), player's stepped {skirt.Steps - s0} times in {fr} frames");
            }

            var loadouts = new (string id, WeaponStats w, ShieldStats sh)[]
            {
                ("espada", WeaponLibrary.Gladius, ShieldLibrary.Wood),
                ("lanza", WeaponLibrary.Spear, ShieldLibrary.Wood),
                ("lanza_2m", WeaponLibrary.Spear, null),
            };
            foreach (var lo in loadouts)
            {
                pf.UnequipAll();
                pf.Equip(WeaponFactory.Create(lo.w));
                if (lo.sh != null) Shield.Attach(pf, lo.sh, new Color(0.7f, 0.12f, 0.08f));
                if (pf.Sheathed) pf.ToggleSheath();
                for (float t = 0f; t < 1.5f; t += Time.deltaTime) { pf.Move(Vector3.zero); Frame(); yield return null; }
                Log($"{lo.id}: {pf.ActiveStats.Name} in hand={pf.WeaponInHand} twoHanded={pf.TwoHanded} combo weapon={pf.ComboWeapon}");
                for (int k = 0; k < 4; k++)
                {
                    // the first click from rest, the next ones during the blow before (buffered)
                    if (k == 0) pf.TryAttack(AttackType.Light);
                    bool shot = false, pressed = false;
                    int step = -1; string clip = "-";
                    float start = Time.time;
                    for (float t = 0f; t < 3f; t += Time.deltaTime)
                    {
                        pf.Move(Vector3.zero); Frame();
                        if (pf.IsAttacking && step < 0) { step = pf.ComboStep; }
                        if (pf.State == FighterState.Active && !shot)
                        {
                            shot = true;
                            clip = poser != null ? poser.ActionPlaying ?? "-" : "?";
                            yield return Shot(lo.id + "_" + k);
                            if (skirt != null) { Vector2 h = skirt.HemOffset(); Log($"  hem off the skinned skirt mean {h.x * 100f:0.0} cm, most {h.y * 100f:0.0} cm"); }
                        }
                        if (shot && !pressed && pf.State == FighterState.Recovery && k < 3) { pressed = true; pf.TryAttack(AttackType.Light); }
                        if (pressed && pf.State == FighterState.Windup) break;   // the next blow has started
                        if (!pf.IsAttacking && shot) break;
                        yield return null;
                    }
                    Log($"  blow {k + 1}: combo step {step}, clip {clip}, {Time.time - start:0.00} s");
                }
                for (float t = 0f; t < 1.5f; t += Time.deltaTime) { pf.Move(Vector3.zero); Frame(); yield return null; }
            }
            Log("DONE");
            Application.Quit(0);
        }
    }
}
