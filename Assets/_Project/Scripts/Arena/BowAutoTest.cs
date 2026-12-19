using System.Collections;
using Gladiator.Character;
using Gladiator.Combat;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// "-bowtest": the bow on the road out of Corinth. The player holds it at guard, walks with it, shoots the quick
    /// arrow and the drawn one, pictured frame by frame from the side, from behind and from the front.
    /// Lines start with "[BOWTEST]"; pictures "autotest_bow_*.png".
    /// </summary>
    public class BowAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-bowtest") < 0) return;
            if (FindAnyObjectByType<BowAutoTest>() != null) return;
            var go = new GameObject("BowAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<BowAutoTest>();
        }

        static void Log(string s) { Debug.Log("[BOWTEST] " + s); }
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_bow_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            var ps = pf.GetComponent<HumanoidPoser>();
            Log($"SCREENSHOT {name} state={pf.State} phase={pf.StatePhase:0.00} clip={(ps != null ? ps.ActionPlaying ?? "-" : "?")} charge={pf.ChargeLevel:0.00}");
        }

        Camera cam; Fighter pf;
        // camera around the player: yaw from his front (0 = in front, 90 = his right side, 180 = behind)
        float camYaw = 90f, camDist = 2.6f, camUp = 0.35f;

        void Frame()
        {
            Transform t = pf.transform;
            Vector3 at = t.position + Vector3.up * 1.2f;
            cam.transform.position = at + Quaternion.Euler(0f, camYaw, 0f) * t.forward * camDist + Vector3.up * camUp;
            cam.transform.rotation = Quaternion.LookRotation(at - cam.transform.position);
        }

        IEnumerator Hold(float secs)
        {
            for (float t = 0f; t < secs; t += Time.deltaTime) { pf.Move(Vector3.zero); Frame(); yield return null; }
        }

        /// <summary>Quick arrow, pictured every <paramref name="step"/> seconds until idle.</summary>
        IEnumerator QuickShot(string view, float step, int max = 10)
        {
            pf.TryAttack(AttackType.Light);
            int n = 0; float next = 0f;
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                pf.Move(Vector3.zero); Frame();
                if (t >= next && n < max) { next += step; yield return Shot($"rapido_{view}_{n++:00}"); }
                else yield return null;
                if (t > 0.2f && pf.State == FighterState.Idle) break;
            }
        }

        IEnumerator DrawnShot(string view)
        {
            pf.SetCharge(true);
            pf.TryAttack(AttackType.Heavy);
            float[] at = { 0.05f, 0.15f, 0.3f, 0.6f, 1.1f };
            int k = 0;
            for (float t = 0f; t < 1.3f; t += Time.deltaTime)
            {
                pf.Move(Vector3.zero); Frame();
                if (k < at.Length && t >= at[k]) yield return Shot($"tenso_{view}_{k++}");
                else yield return null;
            }
            pf.SetCharge(false);
            float[] after = { 0.03f, 0.12f, 0.3f, 0.6f };
            k = 0;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                pf.Move(Vector3.zero); Frame();
                if (k < after.Length && t >= after[k]) yield return Shot($"suelta_{view}_{k++}");
                else yield return null;
            }
            yield return Hold(0.6f);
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

            string which = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mercbow") >= 0 ? "merc" : "plain";
            pf.UnequipAll();
            pf.Equip(WeaponFactory.Create(which == "merc" ? WeaponLibrary.MercBow : WeaponLibrary.Bow));
            Log($"bow {pf.ActiveStats.Name}, two-handed {pf.TwoHanded}, in hand {pf.WeaponInHand}");
            yield return Hold(1.2f);

            // guard, from four sides
            foreach (float y in new[] { 90f, 0f, 270f, 180f }) { camYaw = y; yield return Hold(0.3f); yield return Shot("guardia_" + (int)y); }

            // walking with it, from the side
            camYaw = 90f; camDist = 3.2f;
            for (float t = 0f; t < 2.4f; t += Time.deltaTime)
            {
                pf.WalkMode = true; pf.Move(pf.transform.forward); Frame();
                if (Mathf.Abs(t - 1.6f) < Time.deltaTime * 0.6f) yield return Shot("camina_90"); else yield return null;
            }
            pf.Move(Vector3.zero); camDist = 2.6f;
            yield return Hold(0.8f);

            camYaw = 90f; yield return QuickShot("90", 0.07f);
            yield return Hold(0.8f);
            Time.timeScale = 0.2f; yield return QuickShot("lento", 0.04f, 30); Time.timeScale = 1f;
            yield return Hold(0.8f);
            camYaw = 200f; yield return QuickShot("200", 0.1f);
            yield return Hold(0.8f);
            camYaw = 90f; yield return DrawnShot("90");
            camYaw = 200f; yield return DrawnShot("200");
            camYaw = 330f; yield return DrawnShot("330");
            Log("done");
            yield return Wait(0.5f);
            Application.Quit(0);
        }
    }
}
