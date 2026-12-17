using System.Collections;
using Gladiator.Character;
using Gladiator.Combat;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// "-capetest": the Spartan's cloak on the road out of Corinth. The player stands, walks, runs, turns and stops,
    /// pictured from behind and from the side; logs where the hem hangs against his ankles and what it costs.
    /// Lines start with "[CAPETEST]".
    /// </summary>
    public class CapeAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-capetest") < 0) return;
            if (FindAnyObjectByType<CapeAutoTest>() != null) return;
            var go = new GameObject("CapeAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<CapeAutoTest>();
        }

        static void Log(string s) { Debug.Log("[CAPETEST] " + s); }
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_cape_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        Camera cam; Fighter pf;

        void Frame(float back, float side, float up)
        {
            Transform t = pf.transform;
            Vector3 at = t.position + Vector3.up * 1f;
            cam.transform.position = at - t.forward * back + t.right * side + Vector3.up * up;
            cam.transform.rotation = Quaternion.LookRotation(at - cam.transform.position);
        }

        IEnumerator Drive(float secs, Vector3 dirLocal, bool walk, float back, float side, float up, string shot = null, float shotAt = 0f)
        {
            bool shotTaken = false;
            for (float t = 0f; t < secs; t += Time.deltaTime)
            {
                Vector3 d = pf.transform.TransformDirection(dirLocal); d.y = 0f;
                pf.WalkMode = walk;
                pf.Move(d);
                if (d.sqrMagnitude > 0.01f) pf.SetFacing(d);
                Frame(back, side, up);
                if (shot != null && !shotTaken && t >= shotAt) { shotTaken = true; yield return Shot(shot); }
                yield return null;
            }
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
            var cape = pf.GetComponent<Cape>();
            var rig = pf.GetComponentInChildren<HumanoidRig>();
            Log($"player {pf.name}: cape {(cape != null ? "on" : "NONE")}, look cape={rig?.Appearance?.Cape}, body {rig?.Triangles} triangles");
            if (cape == null) { Log("FAIL no cape"); Application.Quit(1); yield break; }
            var mf = cape.transform.Find("Cape")?.GetComponent<MeshFilter>();

            // standing still: let it settle, then where the hem hangs
            pf.Move(Vector3.zero);
            for (float t = 0f; t < 2.5f; t += Time.deltaTime) { pf.Move(Vector3.zero); Frame(3.2f, 0.6f, 0.4f); yield return null; }
            Hem(mf, "standing");
            if (mf != null)
            {
                var mr = mf.GetComponent<MeshRenderer>();
                Log($"drawn? active {mf.gameObject.activeInHierarchy}, renderer {mr.enabled}, visible {mr.isVisible}, layer {mf.gameObject.layer} (cam mask {cam.cullingMask:X}), at {mf.transform.position} (chest {pf.GetComponentInChildren<HumanoidRig>().Bones[SomaSkeleton.Chest].position}), scale {mf.transform.lossyScale}, bounds {mr.bounds}, mat {mr.sharedMaterial?.shader?.name} colour {mr.sharedMaterial?.color}, verts {mf.sharedMesh.vertexCount} tris {mf.sharedMesh.triangles.Length / 3}");
            }
            yield return Shot("1_quieto_espalda");
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { pf.Move(Vector3.zero); Frame(0.2f, 3.2f, 0.3f); yield return null; }
            yield return Shot("2_quieto_costado");
            for (int v = 0; v < 4; v++)
            {
                float yaw = new[] { 180f, 215f, 270f, 20f }[v];
                for (float t = 0f; t < 0.3f; t += Time.deltaTime)
                {
                    pf.Move(Vector3.zero);
                    var at = rig.Bones[SomaSkeleton.Chest].position + Vector3.up * 0.08f;
                    cam.transform.position = at + Quaternion.Euler(0f, yaw, 0f) * pf.transform.forward * 1.5f + Vector3.up * 0.5f;
                    cam.transform.rotation = Quaternion.LookRotation(at - cam.transform.position);
                    yield return null;
                }
                yield return Shot("hombros_" + (int)yaw);
            }
            for (float t = 0f; t < 0.3f; t += Time.deltaTime) { pf.Move(Vector3.zero); Frame(-3.2f, 0.8f, 0.4f); yield return null; }
            yield return Shot("3_quieto_frente");

            // walking, running (from the side, from behind), a turn, stopping
            int s0 = cape.Steps; float w0 = Time.realtimeSinceStartup; int f0 = Time.frameCount;
            yield return Drive(3f, Vector3.forward, true, 0.3f, 3.4f, 0.3f, "4_camina_costado", 2.2f);
            yield return Drive(3f, Vector3.forward, false, 0.3f, 4f, 0.4f, "5_corre_costado", 2.2f);
            yield return Drive(1.5f, Vector3.forward, false, 4f, 0.8f, 0.8f, "6_corre_espalda", 1.2f);
            yield return Drive(1.2f, new Vector3(1f, 0f, 0.4f), false, 4f, 0.8f, 0.8f, "7_gira", 0.6f);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { pf.Move(Vector3.zero); Frame(3.5f, 1.5f, 0.6f); yield return null; }
            yield return Shot("8_frena");
            float secs = Time.realtimeSinceStartup - w0; int frames = Time.frameCount - f0;
            Log($"moving: {frames / secs:0} fps, the cloth stepped {(cape.Steps - s0) / secs:0} times a second");
            for (float t = 0f; t < 2.5f; t += Time.deltaTime) { pf.Move(Vector3.zero); Frame(3.2f, 0.6f, 0.4f); yield return null; }
            Hem(mf, "stopped again");

            // the face: the hero's detail, helmet on, then off (front, three quarters), and a common man's beside it
            {
                var r0 = pf.GetComponentInChildren<HumanoidRig>();
                Log($"the player's body: hero detail {r0.Hero}, {r0.Triangles} triangles");
                IEnumerator Face(string name, float yaw, float dist)
                {
                    for (float t = 0f; t < 0.4f; t += Time.deltaTime)
                    {
                        pf.Move(Vector3.zero);
                        var hd = pf.GetComponentInChildren<HumanoidRig>().Bones[SomaSkeleton.Head].position + Vector3.up * 0.06f;
                        Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * pf.transform.forward;
                        cam.transform.position = hd + dir * dist; cam.transform.rotation = Quaternion.LookRotation(hd - cam.transform.position);
                        yield return null;
                    }
                    yield return Shot(name);
                }
                yield return Face("a_casco", 20f, 0.9f);
                var bare = r0.Appearance.Clone(); bare.Helmet = false;
                CharacterFactory.RebuildBody(pf, bare, NoHelmet(r0.Armor));
                yield return null;
                var r1 = pf.GetComponentInChildren<HumanoidRig>();
                Log($"bare-headed: hero detail {r1.Hero}, {r1.Triangles} triangles");
                yield return Face("b_cara_frente", 0f, 0.75f);
                yield return Face("c_cara_tres_cuartos", 35f, 0.8f);
                pf.HeroDetail = false;
                CharacterFactory.RebuildBody(pf, bare, NoHelmet(r0.Armor));
                yield return null;
                Log($"the same as a common man: {pf.GetComponentInChildren<HumanoidRig>().Triangles} triangles");
                yield return Face("d_cara_comun", 35f, 0.8f);
                pf.HeroDetail = true;
                CharacterFactory.RebuildBody(pf, r0.Appearance, r0.Armor);
                yield return null;
            }

            // in a fight: blows (light, heavy, a kick), guard, a dodge, struck aside, knocked down and up, killed
            {
                pf.Health.Unkillable = false;
                IEnumerator Act(string name, System.Func<bool> act, float shotAt, float secs, float back, float side)
                {
                    bool ok = act();
                    for (float t = 0f; t < secs; t += Time.deltaTime)
                    {
                        Frame(back, side, 0.5f);
                        if (t >= shotAt && shotAt >= 0f) { shotAt = -1f; yield return Shot(name); }
                        yield return null;
                    }
                    Log($"{name}: {(ok ? "done" : "not done")}, state {pf.State}");
                }
                yield return Act("k_ligero", () => pf.TryAttack(AttackType.Light), 0.25f, 1f, 2.6f, 1.6f);
                yield return Act("l_fuerte", () => pf.TryAttack(AttackType.Heavy), 0.45f, 1.4f, 2.4f, -1.8f);
                yield return Act("m_patada", () => pf.TryAttack(AttackType.Kick), 0.3f, 1.1f, 2.8f, 1.2f);
                pf.SetBlock(true);
                yield return Act("n_guardia", () => true, 0.6f, 0.8f, 2.6f, -1.6f);
                pf.SetBlock(false);
                yield return Act("o_esquiva", () => pf.TryDodge(-pf.transform.right), 0.2f, 1f, 3f, 0.5f);
                yield return Act("p_empujon", () => { pf.Shove(-pf.transform.forward * 5f, 0.6f); return true; }, 0.25f, 1.2f, 3f, 1.5f);
                yield return Act("q_derribado", () => pf.KnockDown(-pf.transform.forward, 2f), 0.8f, 4f, 3.2f, 2.2f);
                yield return Act("r_muerto", () => { pf.Health.TakeDamage(99999f); return true; }, 2.5f, 3f, 3.2f, 2.2f);
                Hem(mf, "dead");
            }

            // the cost: the cloth's own time, many cloaks (a file of Spartans beside him)
            var sw = new System.Diagnostics.Stopwatch();
            int many = 0;
            for (int i = 0; i < 24; i++)
            {
                var look = Prologue.SpartanLook("Hoplita" + i, 5000 + i * 7);
                Vector3 at = pf.transform.position + pf.transform.right * (2f + (i % 6) * 1.2f) + pf.transform.forward * (1.5f * (i / 6));
                at.y = pf.transform.position.y + 0.5f;
                var f = CharacterFactory.Create(look.Name, look, at, pf.transform.rotation, pf.TeamId);
                if (f.GetComponent<Cape>() != null) many++;
            }
            yield return Wait(1f);
            for (float t = 0f; t < 0.4f; t += Time.deltaTime) { Frame(4.5f, -4f, 1.2f); yield return null; }
            yield return Shot("9_fila");
            int fr = 0; float a0 = Time.realtimeSinceStartup; long k0 = Cape.Ticks;
            while (Time.realtimeSinceStartup - a0 < 3f) { fr++; yield return null; }
            double ms = (Cape.Ticks - k0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency / Mathf.Max(1, fr);
            Log($"with {many + 1} cloaks: {fr / (Time.realtimeSinceStartup - a0):0} fps, the cloth {ms:0.00} ms a frame for all");
            foreach (var c in FindObjectsByType<Cape>(FindObjectsSortMode.None)) if (c.gameObject != pf.gameObject) c.enabled = false;
            fr = 0; a0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - a0 < 3f) { fr++; yield return null; }
            Log($"the same with their cloths still: {fr / (Time.realtimeSinceStartup - a0):0} fps");
            Log("DONE");
            Application.Quit(0);
        }

        static ArmorSet NoHelmet(ArmorSet a)
        {
            var b = new ArmorSet(); if (a == null) return b;
            for (int i = 0; i < ArmorSet.SlotCount; i++) { b.Pieces[i] = a.Pieces[i]; b.Sides[i] = a.Sides[i]; }
            b.Pieces[(int)ArmorSlot.Helmet] = null;
            return b;
        }

        void Hem(MeshFilter mf, string when)
        {
            var rig = pf.GetComponentInChildren<HumanoidRig>();
            if (mf == null || rig == null) return;
            var v = mf.sharedMesh.vertices; for (int k = 0; k < v.Length; k++) v[k] += mf.transform.position;
            float low = float.MaxValue, hemY = 0f; int n = 0;
            int W = 11, H = 20;
            for (int i = 0; i < W; i++) { float y = v[(H - 1) * W + i].y; hemY += y; n++; low = Mathf.Min(low, y); }
            hemY /= n;
            float ankle = (rig.Bones[SomaSkeleton.LeftFoot].position.y + rig.Bones[SomaSkeleton.RightFoot].position.y) * 0.5f;
            float ground = pf.transform.position.y;
            Vector3 back = pf.transform.InverseTransformPoint(v[(H - 1) * W + W / 2]);
            Log($"{when}: the hem {hemY - ground:0.00} m off the ground (ankles at {ankle - ground:0.00}, lowest point {low - ground:0.00}), its middle {-back.z:0.00} m behind him");
        }
    }
}
