using System.Collections;
using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.Progression;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>"-carrytest": the fallen lifted onto the shoulder in chapter I: a dead man (carried, slower, no jump,
    /// thrown into a foe who goes down), a dead wolf, a bear too heavy, and a knocked out companion let go of as he
    /// comes round. Pictures of each.</summary>
    public class CarryAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-carrytest") < 0) return;
            if (FindAnyObjectByType<CarryAutoTest>() != null) return;
            var go = new GameObject("CarryAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<CarryAutoTest>();
        }

        static void Log(string s) => Debug.Log("[CARRYTEST] " + s);
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        Fighter pl;
        ArenaCamera cam;

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_carry_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
        }

        /// <summary>A picture from the side of the player.</summary>
        IEnumerator Side(string name, float wait = 0.4f)
        {
            Vector3 fw = Flat(pl.transform.forward), rt = Vector3.Cross(Vector3.up, fw);
            Vector3 look = pl.transform.position + Vector3.up * 1.1f + fw * 0.6f;
            Vector3 at = pl.transform.position + rt * 3.6f + fw * 1.6f + Vector3.up * 1.7f;
            cam.enabled = false;
            cam.transform.position = at; cam.transform.rotation = Quaternion.LookRotation(look - at);
            yield return Wait(wait);
            yield return Shot(name);
            cam.enabled = true;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward; }
        static Vector3 G(Vector3 p) => new Vector3(p.x, Chapter1Land.HeightAt(p.x, p.z) + 0.05f, p.z);

        Fighter Man(string name, Vector3 at, int team, int seed)
        {
            var look = CharacterAppearance.Random(new System.Random(seed), false);
            look.Name = name;
            var f = CharacterFactory.Create(name, look, G(at), Quaternion.LookRotation(-Flat(pl.transform.forward)), team, ArmorSet.Empty);
            return f;
        }

        IEnumerator Walk(Vector3 dir, float s, System.Action<float> got)
        {
            Vector3 p0 = pl.transform.position;
            for (float t = 0f; t < s; t += Time.deltaTime) { pl.Move(dir); yield return null; }
            pl.Move(Vector3.zero);
            Vector3 d = pl.transform.position - p0; d.y = 0f;
            got(d.magnitude / s);
        }

        IEnumerator Start()
        {
            yield return Wait(1.5f);
            ChapterSave.ClearTest();
            float t0 = Time.realtimeSinceStartup;
            Chapter1.StartOffline();
            while (Chapter1Director.Instance == null && Time.realtimeSinceStartup - t0 < 90f) yield return null;
            yield return Wait(4f);
            var boot = FindAnyObjectByType<ArenaBootstrap>();
            pl = boot != null ? boot.Player : null;
            cam = FindAnyObjectByType<ArenaCamera>();
            if (pl == null || cam == null) { Log("FAIL no player"); Application.Quit(1); yield break; }
            foreach (var c in FindObjectsByType<PlayerController>(FindObjectsSortMode.None)) c.enabled = false;
            Chapter1.Hour = 10f;

            // out of the camp, on open ground
            Vector3 start = G(pl.transform.position + new Vector3(30f, 0f, 22f));
            Chapter1Director.Put(pl, start + Vector3.up * 0.3f);
            yield return Wait(2f);
            Vector3 fw = Flat(pl.transform.forward), rt = Vector3.Cross(Vector3.up, fw);
            float free = 0f, loaded = 0f;
            yield return Walk(fw, 1.5f, v => free = v);
            pl.transform.rotation = Quaternion.LookRotation(fw);
            Log($"walking free: {free:0.00} m/s");

            // a dead man at his feet
            var a = Man("Mercenario tebano", pl.transform.position + fw * 1.1f, 1, 9101);
            yield return Wait(0.5f);
            a.Health.TakeDamage(99999f);
            yield return Wait(3.5f);
            var near = BodyCarry.Nearest(pl);
            Log($"dead man: dead={!a.IsAlive} limp={a.Ragdolled} liftable={BodyCarry.Liftable(a)} nearest={(near != null ? near.DisplayName : "none")} (expected Mercenario tebano)");
            yield return Shot("0_en_el_suelo");
            bool up = BodyCarry.PickUp(pl, a);
            yield return Wait(1.2f);
            float hipsUp = a.Rag != null && a.Rag.Hips != null ? a.Rag.Hips.position.y - pl.transform.position.y : -1f;
            Log($"lifted={up} hauling={(pl.Hauling == a)} the pelvis {hipsUp:0.00} m up (expected about 1.4); weapon put away={(pl.CurrentWeapon == null || pl.Sheathed)}");
            yield return Side("1_hombre_al_hombro");
            yield return Walk(fw, 1.5f, v => loaded = v);
            Log($"walking with him: {loaded:0.00} m/s = {(free > 0f ? loaded / free * 100f : 0f):0}% (expected about 60% for 70 kg); still on the shoulder={(pl.Hauling == a)}, pelvis {a.Rag.Hips.position.y - pl.transform.position.y:0.00} m up");
            Log($"jump={pl.TryJump(fw)} dodge={pl.TryDodge(fw)} (expected False False)");

            // thrown into a foe
            var c2 = Man("Guardia tebano", pl.transform.position + fw * 3.2f, 1, 9202);
            yield return Wait(0.6f);
            Vector3 from = a.Rag.Center;
            pl.TryAttack(AttackType.Light);
            yield return Wait(0.22f);
            yield return Side("2_lanzado", 0f);
            yield return Wait(1.8f);
            Vector3 flew = a.Rag.Center - from; flew.y = 0f;
            Log($"thrown by an attack: hauling after={(pl.Hauling != null)} (expected False), it flew {flew.magnitude:0.0} m; the guard down={c2.KnockedOut} hp {c2.Health.Current:0}/{c2.Health.Max:0} (expected down)");
            yield return Wait(1f);

            // a dead wolf
            pl.transform.rotation = Quaternion.LookRotation(fw);
            var w = WolfBody.Spawn(null, G(pl.transform.position + fw * 1.2f + rt * 0.3f), 77, 1);
            yield return Wait(1f);
            w.Health.TakeDamage(99999f);
            yield return Wait(3f);
            near = BodyCarry.Nearest(pl);
            { Vector3 wd = w.Rag != null ? w.Rag.Center - pl.transform.position : Vector3.zero; Log($"wolf down: dead={!w.IsAlive} limp={w.Ragdolled} kg {w.BodyKg:0} liftable={BodyCarry.Liftable(w)} centre {new Vector2(wd.x, wd.z).magnitude:0.0} m away, {wd.y:0.0} m up"); }
            bool wup = near == w && BodyCarry.PickUp(pl, w);
            yield return Wait(1.2f);
            Log($"wolf: nearest={(near != null ? near.DisplayName : "none")} lifted={wup} ({w.BodyKg:0} kg), slow x{BodyCarry.SlowFor(w):0.00}");
            yield return Side("3_lobo_al_hombro");
            BodyCarry.Drop(pl);
            yield return Wait(1f);
            Log($"wolf put down: hauling={(pl.Hauling != null)} (expected False), it lies {(w.transform.position - pl.transform.position).magnitude:0.0} m away");

            // a dead boar
            pl.transform.rotation = Quaternion.LookRotation(fw);
            var boar = BeastBody.Spawn(null, G(pl.transform.position + fw * 1.3f), BeastBody.Kind.Boar, 5);
            yield return Wait(1f);
            boar.Health.TakeDamage(99999f);
            yield return Wait(3f);
            bool bup = BodyCarry.PickUp(pl, boar);
            yield return Wait(1.2f);
            Log($"boar: lifted={bup} ({boar.BodyKg:0} kg), slow x{BodyCarry.SlowFor(boar):0.00}");
            yield return Side("3b_jabali_al_hombro");
            BodyCarry.Drop(pl);
            yield return Wait(1f);
            Destroy(boar.gameObject);

            // too heavy (a bear)
            var bear = Man("Oso pardo", pl.transform.position - fw * 1.2f, 1, 9303);
            bear.BodyKg = 250f;
            yield return Wait(0.5f);
            bear.Health.TakeDamage(99999f);
            yield return Wait(2.5f);
            Log($"bear ({bear.BodyKg:0} kg): liftable={BodyCarry.Liftable(bear)} (expected False)");
            Destroy(bear.gameObject);
            Destroy(w.gameObject);

            // a companion knocked out: carried until he comes round
            var ally = Man("Hoplita espartano", pl.transform.position + fw * 1.1f, pl.TeamId, 9404);
            yield return Wait(0.5f);
            bool ko = ally.KnockDown(fw, 4.5f);
            yield return Wait(1f);
            bool aup = BodyCarry.PickUp(pl, ally);
            yield return Wait(1.2f);
            Log($"companion: knocked out={ko} lifted={aup} alive={ally.IsAlive}");
            yield return Side("4_companero_desmayado");
            float tw = 0f;
            while (pl.Hauling != null && tw < 8f) { tw += Time.deltaTime; yield return null; }
            yield return Wait(1f);
            Log($"companion came round: hauling={(pl.Hauling != null)} (expected False), he is up={(!ally.KnockedOut && ally.IsAlive)}");

            Log("DONE");
            Application.Quit(0);
        }
    }
}
