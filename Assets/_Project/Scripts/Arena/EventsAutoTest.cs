using System.Collections;
using Gladiator.Combat;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// "-eventstest": the little things of the road (RoadEvents). The bandits hidden behind the rocks spring out when
    /// the hoplites come by and pay with their leader's purse; the wolves go for the shepherd's flock, turn on the
    /// hoplites when they come near and the shepherd feeds everybody when they are dead; the overturned cart is set
    /// right with [E] and the merchant pays. Lines start with "[EVENTSTEST]".
    /// </summary>
    public class EventsAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-eventstest") < 0) return;
            if (FindAnyObjectByType<EventsAutoTest>() != null) return;
            var go = new GameObject("EventsAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<EventsAutoTest>();
        }

        static void Log(string s) { Debug.Log("[EVENTSTEST] " + s); }
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_events_" + name + ".png");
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
        ArenaCamera cam;

        void Party(Vector3 at)
        {
            Vector3 fwd = Journey.Tangent(at.x), right = Vector3.Cross(Vector3.up, fwd);
            Put(boot.Messenger, at);
            Put(boot.Player, at + fwd * 3f + right * 0.5f);
            for (int i = 0; i < boot.Allies.Count; i++) Put(boot.Allies[i], at + ArenaBootstrap.EscortSlot(i, fwd, right));
        }

        IEnumerator Look(string name, Vector3 focus, float yawFrom, float dist = 11f, float pitch = 22f)
        {
            if (cam != null) { cam.FocusOverride = focus; cam.Distance = dist; cam.Pitch = pitch; cam.Yaw = yawFrom; }
            yield return Wait(0.8f);
            yield return Shot(name);
            if (cam != null) cam.FocusOverride = null;
        }

        static RoadEvents.Ev First(RoadEvents ev, RoadEvents.Kind k)
        {
            foreach (var e in ev.Events) if (e.Kind == k) return e;
            return null;
        }

        IEnumerator Start()
        {
            yield return Wait(1.5f);
            Corinth.SkipStay = true;
            Journey.NoNight = true;
            Journey.StartOffline(0);
            float t0 = Time.realtimeSinceStartup;
            while (JourneyDirector.Instance == null && Time.realtimeSinceStartup - t0 < 60f) yield return null;
            yield return Wait(2f);
            var dir = JourneyDirector.Instance;
            boot = FindAnyObjectByType<ArenaBootstrap>();
            var ev = RoadEvents.Instance;
            if (dir == null || boot == null || ev == null) { Log($"FAIL no road or no events (events {(ev != null)})"); Application.Quit(1); yield break; }
            var pl = boot.Player;
            var m = boot.Messenger;
            cam = FindAnyObjectByType<ArenaCamera>();
            int amb = 0, wol = 0, crt = 0, rid = 0;
            foreach (var e in ev.Events) { if (e.Kind == RoadEvents.Kind.Ambush) amb++; else if (e.Kind == RoadEvents.Kind.Wolves) wol++; else if (e.Kind == RoadEvents.Kind.Riders) rid++; else crt++; }
            Log($"PLAN {ev.Events.Count} events (expected ~16): ambushes {amb}, wolves {wol}, carts {crt}, riders {rid}");
            // nobody else on the road: the planned fights are done with
            foreach (var en in dir.Encounters) en.Cleared = true;

            // ---- the ambush
            var a = First(ev, RoadEvents.Kind.Ambush);
            Party(Journey.OnRoad(a.X - 45f));
            ev.StartEvent(a);
            yield return Wait(1.5f);
            int crouched = 0, waiting = 0;
            foreach (var f in a.Foes) { if (f.Crouching) crouched++; var ai = f.GetComponent<EnemyAI>(); if (ai != null && !ai.enabled) waiting++; }
            Log($"AMBUSH at x={a.X:0}: bandits {a.Foes.Count} (expected 5-7) crouched {crouched} waiting {waiting} (expected all), rocks {a.Props.Count}, sprung={a.Sprung} (expected False)");
            Vector3 af = a.Foes[0].transform.position;
            Vector3 fromRoad = Journey.OnRoad(af.x) - af; fromRoad.y = 0f;
            yield return Look("01_emboscada_escondidos", af + Vector3.up * 0.6f, Quaternion.LookRotation(-fromRoad).eulerAngles.y + 35f, 7f, 16f);
            int k0 = Corinth.Kit.Denarii;
            Put(pl, Journey.OnRoad(a.X - 1f));
            yield return Wait(1f);
            int up = 0; foreach (var f in a.Foes) { var ai = f.GetComponent<EnemyAI>(); if (ai != null && ai.enabled && !f.Crouching) up++; }
            Log($"SPRING with the player among them: sprung={a.Sprung} (expected True) up and fighting {up}/{a.Foes.Count}, messenger waits={ev.FightNear(m.transform.position, 40f)} (expected True)");
            yield return Wait(1.5f);
            yield return Look("02_emboscada", pl.transform.position + Vector3.up * 0.8f, Quaternion.LookRotation(Vector3.right).eulerAngles.y + 150f, 9f, 20f);
            foreach (var f in a.Foes) if (f != null && f.IsAlive) f.Health.TakeDamage(f.Health.Current + 1f);
            yield return Wait(1f);
            Log($"AMBUSH done={a.Done} (expected True) reward {a.Reward} drachmas, purse {Corinth.Kit.Denarii - k0} (expected {a.Reward})");

            // ---- the shepherd and the wolves
            var w = First(ev, RoadEvents.Kind.Wolves);
            Party(Journey.OnRoad(w.X - 60f));
            ev.StartEvent(w);
            yield return Wait(1f);
            bool hasModel = ModelProps.Has("wolf");
            int bodies = 0; foreach (var f in w.Foes) if (f.GetComponent<WolfBody>() != null) bodies++;
            Log($"AUDIO on the road: recorded sounds {Gladiator.Audio.AudioManager.Recorded} (expected > 20), mood {Gladiator.Audio.AudioManager.Mood} (expected road, or fight right after the ambush), music {Gladiator.Audio.AudioManager.MusicName} (expected music_road or music_fight), ambience {Gladiator.Audio.AudioManager.AmbienceName} (expected wind_loop_01), wolf sounds {Gladiator.Audio.AudioManager.Has("wolf_howl") && Gladiator.Audio.AudioManager.Has("wolf_growl")}");
            Log($"WOLVES at x={w.X:0}: model={hasModel} wolves {w.Foes.Count} with wolf bodies {bodies}, sheep {w.Sheep.Count} (expected {RoadEvents.FlockSize}), shepherd {(w.Npc != null)}");
            Put(pl, Journey.OnRoad(w.X - 44f));
            Put(m, Journey.OnRoad(w.X - 47f));
            Vector3 wolf0 = w.Foes[0].transform.position;
            yield return Wait(5f);
            Log($"HUNT called={w.Called} (expected True) the first wolf went {Vector3.Distance(w.Foes[0].transform.position, wolf0):0.0} m towards the flock, sheep lost so far {w.Eaten.Count}, engaged={w.Sprung} (expected False)");
            {
                foreach (var s in w.Eaten)
                    if (s != null) { Log($"DEAD SHEEP lies at {Vector3.Angle(s.transform.up, Vector3.up):0} deg from upright (expected ~88), its length level {Mathf.Abs(Vector3.Dot(s.transform.TransformDirection(AnimalLife.FwdOf("sheep")), Vector3.up)):0.00} (expected ~0)"); break; }
            }
            yield return Look("03_lobos_y_rebano", w.At + Vector3.up * 0.5f, Quaternion.LookRotation(Vector3.right).eulerAngles.y + 180f, 15f, 24f);
            Put(pl, w.Foes[0].transform.position + Vector3.left * 6f);
            yield return Wait(1.5f);
            int on = 0; foreach (var f in w.Foes) { var ai = f.GetComponent<EnemyAI>(); if (ai != null && ai.enabled) on++; }
            yield return Wait(0.6f);
            Log($"AUDIO in the fight: mood {Gladiator.Audio.AudioManager.Mood} (road or fight, it follows the fighting), music {Gladiator.Audio.AudioManager.MusicName}");
            Log($"ENGAGE with the player 6 m away: engaged={w.Sprung} (expected True) wolves fighting {on}/{w.Foes.Count}");
            yield return Wait(1.2f);
            yield return Look("04_lobo_ataca", pl.transform.position + Vector3.up * 0.5f, Quaternion.LookRotation(Vector3.forward).eulerAngles.y + 60f, 6f, 14f);
            pl.Health.TakeDamage(pl.Health.Max * 0.4f);
            int k1 = Corinth.Kit.Denarii;
            foreach (var f in w.Foes) if (f != null && f.IsAlive) f.Health.TakeDamage(f.Health.Current + 1f);
            yield return Wait(1.5f);
            Log($"WOLVES done={w.Done} (expected True) sheep lost {w.Eaten.Count}, reward {w.Reward} (paid {Corinth.Kit.Denarii - k1}), player hp {pl.Health.Current:0}/{pl.Health.Max:0} (expected full)");
            yield return Look("05_lobo_muerto", w.Foes[0].transform.position + Vector3.up * 0.3f, Quaternion.LookRotation(Vector3.forward).eulerAngles.y + 40f, 5f, 26f);

            // ---- the overturned cart
            var c = First(ev, RoadEvents.Kind.Cart);
            Party(Journey.OnRoad(c.X - 40f));
            ev.StartEvent(c);
            Put(pl, Journey.OnRoad(c.X - 26f));
            yield return Wait(1f);
            Log($"CART at x={c.X:0}: cart={(c.Cart != null)} tipped {(c.Cart != null ? Vector3.Angle(c.Cart.up, Vector3.up) : 0f):0} deg (expected ~84), merchant {(c.Npc != null)}, called={c.Called} (expected True)");
            yield return Look("06_carro_volcado", c.At + Vector3.up * 0.8f, Quaternion.LookRotation(Vector3.right).eulerAngles.y + 200f, 10f, 22f);
            Vector3 toRoad = Journey.OnRoad(c.X) - c.At; toRoad.y = 0f;
            Put(pl, c.At + toRoad.normalized * 3.2f);
            yield return Wait(0.5f);
            var hud = FindAnyObjectByType<Gladiator.UI.GameHUD>();
            Log($"PROMPT by the cart: '{(hud != null ? hud.PromptOverride : "")}' (expected ENDEREZAR EL CARRO)");
            pl.Health.TakeDamage(pl.Health.Max * 0.3f);
            int k2 = Corinth.Kit.Denarii;
            ev.StartCoroutine(ev.RightCart(c));
            yield return Wait(2.5f);
            Log($"CART done={c.Done} (expected True) upright {(c.Cart != null ? Vector3.Angle(c.Cart.up, Vector3.up) : 99f):0} deg (expected 0) reward {c.Reward} (paid {Corinth.Kit.Denarii - k2}), player hp {pl.Health.Current:0}/{pl.Health.Max:0} (expected full)");
            yield return Look("07_carro_enderezado", c.At + Vector3.up * 0.8f, Quaternion.LookRotation(Vector3.right).eulerAngles.y + 200f, 10f, 22f);

            // ---- the Persian riders
            RoadEvents.Ev r = null; foreach (var e in ev.Events) if (e.Kind == RoadEvents.Kind.Riders && !e.Started) r = e; // the last ones: far from where the others were tried
            Party(Journey.OnRoad(r.X - 90f));
            ev.StartEvent(r);
            yield return Wait(1f);
            int mounted = 0, brains = 0;
            foreach (var f in r.Foes) { if (f.Mounted != null) mounted++; if (f.GetComponent<RiderAI>() != null) brains++; }
            Log($"RIDERS at x={r.X:0}: riders {r.Foes.Count} (expected 2-4) mounted {mounted} with rider AI {brains} (expected all), sprung={r.Sprung} (expected False)");
            yield return Look("08_jinetes_esperan", r.Foes[0].transform.position + Vector3.up * 1.2f, Quaternion.LookRotation(Vector3.left).eulerAngles.y + 200f, 10f, 14f);
            {
                // a heavy blow throws one out of the saddle (the last one, while they all still wait)
                var rider = r.Foes[r.Foes.Count - 1];
                var horse = rider.Mounted;
                var hr = rider.ReceiveHit(pl, 4f, AttackType.Heavy, Vector3.forward);
                yield return Wait(0.3f);
                Log($"UNHORSE a heavy blow: unhorsed={hr.Unhorsed} (expected True) still mounted={(rider.Mounted != null)} (expected False) knocked down={rider.KnockedOut}, horse free={(horse != null && horse.Rider == null)}");
                var lightTest = r.Foes[0];
                var lr = lightTest.ReceiveHit(null, 1f, AttackType.Light, Vector3.forward); // (no spear: the spear throws them now and then)
                yield return null;
                Log($"LIGHT blow on a rider: unhorsed={lr.Unhorsed} (expected False) still mounted={(lightTest.Mounted != null)} (expected True)");
                yield return Wait(3f);
                var footAi = rider.GetComponent<EnemyAI>(); var rideAi = rider.GetComponent<RiderAI>();
                Log($"ON FOOT after the fall: up={(!rider.KnockedOut)} foot AI on={(footAi != null && footAi.enabled)} rider AI off={(rideAi != null && !rideAi.enabled)} (expected True x3)");
            }
            int riderHits = 0, riderBlows = 0;
            System.Action<HitResult> count = h => { if (h.Attacker != null && h.Attacker.Mounted != null && r.Foes.Contains(h.Attacker)) { riderBlows++; if (h.Outcome != HitOutcome.Blocked) riderHits++; } };
            Fighter.AnyHitResolved += count;
            Party(Journey.OnRoad(r.X - 40f));
            pl.Health.SetMax(pl.Health.Max * 6f, true); // he stands there as a target, he must not die of it
            float topSpeed = 0f;
            for (float t = 0f; t < 9f; t += Time.deltaTime)
            {
                foreach (var f in r.Foes) if (f != null && f.Mounted != null) topSpeed = Mathf.Max(topSpeed, f.RideSpeedNow);
                yield return null;
            }
            int charges = 0, swings = 0, stuck = 0;
            foreach (var f in r.Foes) { var ai = f.GetComponent<RiderAI>(); if (ai != null) { charges += ai.Charges; swings += ai.Swings; stuck += ai.Unstuck; } }
            Log($"CHARGE sprung={r.Sprung} (expected True) top speed {topSpeed:0.0} m/s (expected > 7), passes {charges} swings {swings} (expected > 0), blows {riderBlows} landing {riderHits}, wheeled away from walls {stuck}, messenger waits={ev.FightNear(m.transform.position, 40f)}");
            {
                int alive = 0, still = 0; foreach (var f in r.Foes) if (f != null && f.IsAlive) { alive++; if (f.Mounted != null) still++; }
                Log($"AFTER the charge: riders alive {alive}/{r.Foes.Count}, still in the saddle {still}");
                Fighter rider2 = null; foreach (var f in r.Foes) if (f != null && f.IsAlive && f.Mounted != null) { rider2 = f; break; }
                if (rider2 != null) yield return Look("09_carga", rider2.transform.position + Vector3.up * 1.2f, rider2.transform.eulerAngles.y + 120f, 8f, 14f);
            }
            Fighter.AnyHitResolved -= count;
            int k3 = Corinth.Kit.Denarii;
            foreach (var f in r.Foes) if (f != null && f.IsAlive) f.Health.TakeDamage(f.Health.Current + 1f);
            yield return Wait(1.5f);
            Log($"RIDERS done={r.Done} (expected True) reward {r.Reward} (paid {Corinth.Kit.Denarii - k3})");
            pl.Health.SetMax(pl.Health.Max / 6f, true);
            var free = HorseRide.Nearest(pl.transform.position, 80f, 1e6f);
            if (free != null) Put(pl, free.transform.position + free.transform.right * 1.3f);
            yield return Wait(0.5f);
            bool took = free != null && pl.TryMount(free);
            Log($"A PERSIAN HORSE for the player: found={(free != null)} mounted={took} (expected True)");
            if (took) { yield return Look("10_caballo_persa", pl.transform.position + Vector3.up * 1.2f, pl.transform.eulerAngles.y + 140f, 6f, 14f); pl.Dismount(); }
            // ---- down hurt and up again: what he carries stays where it was (the spare on the back / the belt, the size of each)
            {
                var swp = pl.GetComponent<WeaponSwap>();
                string Kit()
                {
                    var sb = new System.Text.StringBuilder();
                    var hw = pl.CurrentWeapon; var sw2 = swp != null ? swp.Spare : null;
                    if (hw != null) sb.Append($"hand {hw.Stats.Name} scale {hw.transform.lossyScale.x:0.00} on {(hw.transform.parent != null ? hw.transform.parent.name : "-")} inHand={pl.WeaponInHand} active={hw.gameObject.activeInHierarchy}; ");
                    if (sw2 != null) sb.Append($"spare {sw2.Stats.Name} scale {sw2.transform.lossyScale.x:0.00} on {(sw2.transform.parent != null ? sw2.transform.parent.name : "-")} {Vector3.Distance(sw2.transform.position, pl.transform.position + Vector3.up * 1.1f):0.00} m from the chest active={sw2.gameObject.activeInHierarchy}; ");
                    if (pl.EquippedShield != null) sb.Append($"shield back={pl.EquippedShield.OnBack} scale {pl.EquippedShield.Pivot.lossyScale.x:0.00}; ");
                    int ws = 0; foreach (var w in pl.GetComponentsInChildren<Weapon>(true)) ws++;
                    sb.Append($"weapons under him {ws}; on the ground near {Weapon.FindNearestGround(pl.transform.position, 3f) != null}");
                    return sb.ToString();
                }
                Put(pl, Journey.OnRoad(pl.transform.position.x + 4f));
                yield return Wait(1f);
                Log("RISE before: " + Kit());
                for (int round = 0; round < 3; round++)
                {
                    if (round == 1 && swp != null) { swp.Swap(); yield return Wait(1f); }
                    if (round == 2) { pl.SetSheathed(true); yield return Wait(1f); }
                    Log($"RISE {round} going down: " + Kit());
                    pl.Health.TakeDamage(pl.Health.Current - 1f); // the journey puts him down hurt
                    yield return Wait(1.5f);
                    Log($"RISE {round} on the ground knocked={pl.KnockedOut}: " + Kit());
                    if (round == 0)
                    {
                        var hd = FindAnyObjectByType<Gladiator.UI.GameHUD>();
                        var dbx = hd != null ? hd.Dialogue : null;
                        Log($"DOWN line speaker={dbx?.Speaker} shown={dbx != null && dbx.Visible} portrait={(dbx != null ? Gladiator.UI.Portraits.Get(dbx.Speaker) : null)?.name} (expected DIENEKES with Portrait_Dienekes)");
                        foreach (var who in new[] { "ARISTODEMO", "LISANDRO", "NISO", "DIENEKES", "LEONIDAS" })
                            Log($"PORTRAIT {who}: {Gladiator.UI.Portraits.Get(who)?.name} (expected Portrait_...)");
                        yield return Shot("11a_dienekes");
                    }
                    float tw = Time.time; while (pl.KnockedOut && Time.time - tw < 10f) yield return null;
                    yield return Wait(1.5f);
                    Log($"RISE {round} up again knocked={pl.KnockedOut}: " + Kit());
                    if (round == 2) yield return Look("11_de_pie_otra_vez", pl.transform.position + Vector3.up * 1.1f, pl.transform.eulerAngles.y + 160f, 4f, 50f);
                    yield return Wait(6.5f); // the journey's cool-down between two downs
                }
            }
            Log("DONE");
            Application.Quit(0);
        }
    }
}
