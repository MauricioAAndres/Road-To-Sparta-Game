using System.Collections;
using System.IO;
using System.Linq;
using Gladiator.Arena;
using Gladiator.Character;
using Gladiator.Combat;
using UnityEngine;

namespace Gladiator.Net
{
    /// <summary>
    /// "-carrymp host" and "-carrymp join" (two games): chapter I together. The host lifts a dead rival and the other
    /// game sees him carry it, then puts it down; then a dead rival and a standing guard appear by the other player, who
    /// lifts the body in his game (the host sees it on his shoulder) and throws it at the guard: the host's game knocks
    /// the guard down and the other game sees him fall. Both log "[CARRYMP] ..." and take pictures.
    /// </summary>
    public class CarryMpTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-carrymp");
            if (i < 0 || i + 1 >= args.Length) return;
            var go = new GameObject("CarryMpTest");
            DontDestroyOnLoad(go);
            go.AddComponent<CarryMpTest>().role = args[i + 1];
        }

        string role;

        static void Log(string s) => Debug.Log("[CARRYMP] " + s);
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }
        static IEnumerator Until(System.Func<bool> cond, float max) { for (float t = 0f; t < max && !cond(); t += Time.unscaledDeltaTime) yield return null; }
        static Vector3 Ground(Vector3 v, float up = 0.3f) => new Vector3(v.x, Chapter1Land.HeightAt(v.x, v.z) + up, v.z);
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(Path.GetDirectoryName(Application.dataPath), "autotest_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
        }

        IEnumerator Start()
        {
            yield return role == "host" ? HostFlow() : JoinFlow();
            Log("DONE");
            yield return Wait(0.5f);
            Application.Quit();
        }

        /// <summary>Host: a rival every game knows (its copy goes to the other one).</summary>
        static Fighter Rival(string name, Vector3 at, Vector3 face, int seed)
        {
            var look = CharacterAppearance.Random(new System.Random(seed), false);
            look.Name = name;
            var f = CharacterFactory.Create(name, look, Ground(at, 0.05f), Quaternion.LookRotation(face), 1, ArmorSet.Empty);
            var boot = FindAnyObjectByType<ArenaBootstrap>();
            if (boot != null) boot.BotLooks[f] = look;
            NetArena.Instance?.AddBots(new[] { f });
            return f;
        }

        IEnumerator HostFlow()
        {
            yield return Wait(2f);
            var ns = NetSession.Ensure();
            Log($"HOST ok={ns.Host()}");
            yield return Until(() => ns.Players.Count >= 2, 60f);
            if (ns.Players.Count < 2) { Log("FAIL nobody came"); yield break; }
            yield return Wait(1f);
            ns.StartArena(false, false, NetSession.ModeChapter1);
            yield return Until(() => Chapter1Director.Instance != null && NetAvatars.Instance != null && NetAvatars.Instance.RemoteCount >= 1 && NetArena.Instance != null, 90f);
            var nav = NetAvatars.Instance;
            if (nav == null || nav.RemoteCount < 1 || NetArena.Instance == null) { Log("FAIL chapter I not loaded together"); yield break; }
            var me = nav.Local;
            var pc = me.GetComponent<PlayerController>(); if (pc != null) pc.enabled = false;
            var other = nav.Remotes.First();
            Chapter1.Hour = 10f;
            yield return Wait(3f);
            Vector3 spot = Ground(Chapter1Places.Spot("camp") + new Vector3(0f, 0f, -70f)); // open ground out of the camp (no tents in the way)
            Chapter1Director.Put(me, spot);
            yield return Wait(3f);
            Vector3 fw = Flat(me.transform.forward);
            Log($"host: co-op={NetArena.Instance.Coop}, me at {me.transform.position}, the other at {other.Fighter.transform.position}");

            // 1) the host carries a body
            var a = Rival("Mercenario tebano", me.transform.position + fw * 1.1f, -fw, 9101);
            yield return Wait(2.5f);
            a.Health.TakeDamage(99999f);
            yield return Wait(3.5f);
            bool up = BodyCarry.PickUp(me, a);
            Log($"host lifts the dead rival {NetArena.Instance.CarryId(a)}: {up}, sent {NetArena.Instance.CarrySent}");
            yield return Wait(5f);
            yield return Shot("carrymp_host_lo_lleva");
            BodyCarry.Drop(me);
            Log($"host puts it down; sent {NetArena.Instance.CarrySent}");

            // 2) the other one carries one and throws it at a guard
            yield return Until(() => (other.Fighter.transform.position - me.transform.position).magnitude < 8f, 40f);
            yield return Wait(2f);
            Vector3 ofw = Flat(other.Fighter.transform.forward), op = other.Fighter.transform.position;
            var b = Rival("Hoplita tebano", op + ofw * 1.1f, -ofw, 9202);
            var guard = Rival("Guardia tebano", op + ofw * 3.4f, -ofw, 9303);
            yield return Wait(2.5f);
            b.Health.TakeDamage(99999f);
            Log($"host: a body ({NetArena.Instance.CarryId(b)}) and a guard ({NetArena.Instance.CarryId(guard)}) by the other player");
            yield return Until(() => other.Fighter.Hauling == b, 30f);
            yield return Wait(1.2f);
            Log($"host sees the other carry it: {(other.Fighter.Hauling == b)} (expected True), received {NetArena.Instance.CarryReceived}, the pelvis {(b.Rag != null && b.Rag.Hips != null ? b.Rag.Hips.position.y - other.Fighter.transform.position.y : -1f):0.00} m over his feet (expected about 1.4)");
            { var op2 = other.Fighter.transform.position; var orig = other.Fighter.GetComponentInChildren<HumanoidRig>(); Log($"host: the other's copy root y {op2.y:0.00}, ground there {Chapter1Land.HeightAt(op2.x, op2.z):0.00}, its shoulder y {(orig != null ? orig.Bones[SomaSkeleton.RightArm].position.y : -1f):0.00}, the body centre y {b.Rag.Center.y:0.00}, pelvis y {b.Rag.Hips.position.y:0.00}"); }
            yield return Shot("carrymp_host_ve_al_otro");
            // watch the throw from the moment it leaves his shoulder
            yield return Until(() => other.Fighter.Hauling == null, 30f);
            { Vector3 c0 = b.Rag.Center; float best = 99f; var path = new System.Text.StringBuilder(); float next = 0f;
              for (float t = 0f; t < 1.6f && !guard.KnockedOut; t += Time.deltaTime) { Vector3 gp = guard.transform.position; Vector3 cc = b.Rag.Center; float d = (cc - new Vector3(gp.x, Mathf.Clamp(cc.y, gp.y + 0.3f, gp.y + 1.7f), gp.z)).magnitude; best = Mathf.Min(best, d); if (t >= next) { next += 0.1f; Vector3 rel = cc - c0; path.Append($" [{t:0.0}s fwd {Vector3.Dot(rel, Flat(gp - c0)):0.0} side {Vector3.Dot(rel, Vector3.Cross(Vector3.up, Flat(gp - c0))):0.0} up {rel.y:0.0}]"); } yield return null; }
              Log("host: the path towards the guard:" + path);
              Log($"host: the throw left from {c0.y - Chapter1Land.HeightAt(c0.x, c0.z):0.00} m up, {(guard.transform.position - c0).magnitude:0.0} m from the guard; it came within {best:0.00} m of him"); }
            yield return Until(() => guard.KnockedOut, 1f);
            yield return Shot("carrymp_host_guardia");
            Log($"host: the other threw it; the guard knocked down={guard.KnockedOut} (expected True), hp {guard.Health.Current:0}/{guard.Health.Max:0}");
            yield return Wait(8f);
        }

        IEnumerator JoinFlow()
        {
            yield return Wait(3f);
            var ns = NetSession.Ensure();
            ns.Join("127.0.0.1");
            yield return Until(() => ns.LocalId > 0 || !ns.Active, 10f);
            yield return Until(() => Chapter1Director.Instance != null && NetAvatars.Instance != null && NetAvatars.Instance.RemoteCount >= 1 && NetArena.Instance != null, 120f);
            var nav = NetAvatars.Instance;
            if (nav == null || nav.RemoteCount < 1 || NetArena.Instance == null) { Log("FAIL chapter I not loaded"); yield break; }
            var me = nav.Local;
            var pc = me.GetComponent<PlayerController>(); if (pc != null) pc.enabled = false;
            var host = nav.Remotes.First();

            // 1) the host carries a body: its copy hangs on his shoulder here
            yield return Until(() => host.Fighter.Hauling != null, 60f);
            var a = host.Fighter.Hauling;
            Log($"join sees the host carry: {(a != null ? a.DisplayName : "nothing")} (expected Mercenario tebano), received {NetArena.Instance.CarryReceived}");
            if (a != null)
            {
                // stand beside him to see it
                Vector3 hf = Flat(host.Fighter.transform.forward), hr = Vector3.Cross(Vector3.up, hf);
                Chapter1Director.Put(me, Ground(host.Fighter.transform.position + hr * 3.5f + hf * 1.5f));
                me.transform.rotation = Quaternion.LookRotation(Flat(host.Fighter.transform.position - me.transform.position));
                yield return Wait(2f);
                Log($"join: the copy's pelvis {(a.Rag != null && a.Rag.Hips != null ? a.Rag.Hips.position.y - host.Fighter.transform.position.y : -1f):0.00} m over the host's feet (expected about 1.4)");
                yield return Shot("carrymp_join_ve_al_host");
            }
            yield return Until(() => host.Fighter.Hauling == null, 30f);
            Log($"join: the host put it down: {(host.Fighter.Hauling == null)}");

            // 2) a body at my feet: lift it, then throw it at the guard
            Fighter body = null;
            yield return Until(() => (body = BodyCarry.Nearest(me)) != null, 30f);
            Log($"join: a body within reach: {(body != null ? body.DisplayName : "none")} (expected Hoplita tebano)");
            if (body == null) yield break;
            yield return Wait(0.5f);
            bool up = BodyCarry.PickUp(me, body);
            yield return Wait(2f);
            Log($"join lifts it: {up}, on my shoulder={(me.Hauling == body)}, sent {NetArena.Instance.CarrySent}");
            yield return Shot("carrymp_join_lo_lleva");
            Fighter guard = null;
            foreach (var f in NetArena.Instance.Rivals) if (f != null && f.IsAlive && (guard == null || (f.transform.position - me.transform.position).sqrMagnitude < (guard.transform.position - me.transform.position).sqrMagnitude)) guard = f;
            if (guard != null) me.transform.rotation = Quaternion.LookRotation(Flat(guard.transform.position - me.transform.position));
            yield return Wait(0.3f);
            if (guard != null) me.transform.rotation = Quaternion.LookRotation(Flat(guard.transform.position - me.transform.position)); // (facing him as it goes)
            me.TryAttack(AttackType.Light);
            Log($"join throws it at {(guard != null ? guard.DisplayName : "nobody")} ({(guard != null ? (guard.transform.position - me.transform.position).magnitude : 0f):0.0} m)");
            yield return Wait(0.3f);
            yield return Shot("carrymp_join_lanza");
            if (guard != null) yield return Until(() => guard.KnockedOut, 4f);
            Log($"join: the guard's copy knocked down={(guard != null && guard.KnockedOut)} (expected True, the host's game decides it)");
            yield return Wait(6f);
        }
    }
}
