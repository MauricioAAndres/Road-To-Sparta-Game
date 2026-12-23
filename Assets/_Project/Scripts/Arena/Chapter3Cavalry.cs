using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.PS2Style;
using Gladiator.UI;
using UnityEngine;
using G1 = Gladiator.Arena.Chapter1Gen;
using G3 = Gladiator.Arena.Chapter3Gen;

namespace Gladiator.Arena
{
    /// <summary>
    /// The Persian cavalry on the plain: patrols of two or three riders up and down the roads to Plataea, and a post of
    /// men on foot at the bridge of the Asopos. They see a man standing from far in the open, one who crouches from much
    /// nearer, and one who crouches in the wheat hardly at all. Sure of him, they charge from the saddle
    /// (<see cref="RiderAI"/>); if he gets out of sight in the wheat they look for him a while and ride back to their road.
    /// </summary>
    public class Chapter3Cavalry : MonoBehaviour
    {
        public static Chapter3Cavalry Instance { get; private set; }
        public static readonly Color[] Coats = { new Color(0.36f, 0.27f, 0.22f), new Color(0.55f, 0.52f, 0.5f), new Color(0.48f, 0.36f, 0.28f) };

        public class Unit
        {
            public string Id; public bool Riding; public int Men;
            public readonly List<Vector3> Path = new List<Vector3>(); public readonly List<float> Cum = new List<float>();
            public float S, Dir = 1f, Pause, Suspicion, Unseen;
            public bool Awake, Gone, Searching;
            public readonly List<Fighter> Foes = new List<Fighter>(); public readonly List<HorseRide> Horses = new List<HorseRide>();
            public float Len => Cum.Count > 0 ? Cum[Cum.Count - 1] : 0f;
        }
        public readonly List<Unit> Units = new List<Unit>();
        Fighter player; ArenaBootstrap boot; GameHUD hud;
        float warnT; bool taught;
        /// <summary>How sure the surest patrol is of him (0..1).</summary>
        public float Alert { get; private set; }
        public int Beaten { get; private set; }
        public System.Action<string> OnFirstSight;

        public static Chapter3Cavalry Attach(GameObject host, Fighter p, ArenaBootstrap b, GameHUD h)
        {
            var c = host.AddComponent<Chapter3Cavalry>(); c.player = p; c.boot = b; c.hud = h; Instance = c;
            var past = Chapter3Main.Instance; bool late = past != null && past.Has("ch2_traitor_found"); // (Eudoro unmasked: most of them still look for the Spartan inside Thebes)
            c.Add("plain", "plain", 58f, 182f, past != null && past.Has("ch2_res_fodder") ? 2 : 3, 1f); // (their fodder burnt: not every horse can go out)
            if (!late) c.Add("plataea", "plataea", 240f, 318f, 2, 0f);
            c.Add("eastford", "eastford", 176f, 330f, 2, 0.4f);
            if (!late) c.Add("westford", "westford", 160f, 290f, 2, 0.7f);
            // the post at the bridge: on foot, on the north bank
            var post = new Unit { Id = "bridge", Men = 4 }; post.Path.Add(Chapter3Land.At(287.6f, 193.5f)); post.Cum.Add(0f); c.Units.Add(post);
            foreach (var u in c.Units) c.Fill(u);
            Debug.Log($"[CH3] the cavalry: {c.Units.Count} units, {c.Units.ConvertAll(u => u.Id + " " + u.Foes.Count).Count}: {string.Join(", ", c.Units.ConvertAll(u => u.Id + " " + u.Foes.Count + (u.Riding ? " riders " + u.Len.ToString("0") + " m" : " on foot")))}");
            return c;
        }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Add(string id, string road, float y0, float y1, int men, float at)
        {
            var u = new Unit { Id = id, Riding = true, Men = men };
            foreach (var r in G3.Roads) if (r.Id == road)
                foreach (var q in G1.Line(r.Pts))
                {
                    if (q[1] < y0 || q[1] > y1) continue;
                    Vector3 p = Chapter3Land.At(q[0], q[1]);
                    if (u.Path.Count > 0) { Vector3 d = p - u.Path[u.Path.Count - 1]; d.y = 0f; u.Cum.Add(u.Len + d.magnitude); } else u.Cum.Add(0f);
                    u.Path.Add(p);
                }
            u.S = u.Len * at; u.Dir = at >= 0.99f ? -1f : 1f;
            Units.Add(u);
        }

        public static Vector3 Along(List<Vector3> path, List<float> cum, float s, out Vector3 dir)
        {
            dir = Vector3.forward; if (path.Count < 2) return path.Count > 0 ? path[0] : Vector3.zero;
            int lo = 0, hi = cum.Count - 1; s = Mathf.Clamp(s, 0f, cum[hi]);
            while (hi - lo > 1) { int m = (lo + hi) / 2; if (cum[m] <= s) lo = m; else hi = m; }
            Vector3 a = path[lo], b = path[hi]; dir = b - a; dir.y = 0f; dir = dir.sqrMagnitude > 1e-5f ? dir.normalized : Vector3.forward;
            Vector3 p = Vector3.Lerp(a, b, Mathf.InverseLerp(cum[lo], cum[hi], s)); p.y = Chapter3Land.HeightAt(p.x, p.z);
            return p;
        }

        Vector3 Slot(Unit u, int k, out Vector3 face)
        {
            if (!u.Riding)
            {
                face = Vector3.forward; Vector3 a = u.Path[0] + new Vector3((k - (u.Men - 1) * 0.5f) * 1.9f, 0f, k % 2 * 0.8f); a.y = Chapter3Land.HeightAt(a.x, a.z); return a;
            }
            Vector3 p = Along(u.Path, u.Cum, u.S - u.Dir * k * 4.2f, out var d); d *= u.Dir; face = d;
            p += Vector3.Cross(Vector3.up, d) * (k % 2 == 0 ? 0.9f : -0.9f); p.y = Chapter3Land.HeightAt(p.x, p.z);
            return p;
        }

        /// <summary>A Persian on his horse at a point of the land (his brain asleep until he is sent).</summary>
        public static Fighter Rider(ArenaBootstrap boot, Vector3 at, Vector3 face, int k, bool captain, List<HorseRide> horses)
        {
            Chapter3Land.Instance?.Prepare(at);
            var f = captain ? boot.SpawnPersianCommander(at) : boot.SpawnPersian(at, 1 + k % 2, 500 + k * 5 + (k % 2 == 0 ? 0 : 1));
            if (f == null) return null;
            Chapter3Director.Put(f, at + Vector3.up * 0.1f); f.SetFacing(face); f.transform.rotation = Quaternion.LookRotation(face);
            var go = PS2Style.ModelProps.Spawn(null, "horse", at, captain ? 2.2f : 2.05f, Quaternion.LookRotation(face).eulerAngles.y + 180f, captain ? new Color(0.85f, 0.83f, 0.8f) : Coats[k % Coats.Length]);
            var foot = f.GetComponent<EnemyAI>(); if (foot != null) foot.enabled = false;
            if (go != null)
            {
                AnimalLife.Add(go, "horse", AnimalLife.Kind.Tethered); var h = HorseRide.Make(go, null); horses?.Add(h);
                if (!f.TryMount(h, true)) Debug.LogWarning("[CH3] a rider could not get on his horse");
            }
            f.Unhorsable = true;
            var ai = f.gameObject.AddComponent<RiderAI>(); ai.enabled = false;
            if (!captain) f.DisplayName = "Jinete persa";
            return f;
        }

        /// <summary>Online, in a guest's game: the horse of one of the leader's riders, and he on it.</summary>
        public static HorseRide HorseFor(Fighter f, Vector3 at, float yaw, int id)
        {
            at.y = Chapter3Land.HeightAt(at.x, at.z); bool captain = f.DisplayName == Chapter3Main.CaptainName;
            var go = PS2Style.ModelProps.Spawn(null, "horse", at, captain ? 2.2f : 2.05f, yaw + 180f, captain ? new Color(0.85f, 0.83f, 0.8f) : Coats[id % Coats.Length]); if (go == null) return null;
            AnimalLife.Add(go, "horse", AnimalLife.Kind.Tethered); var h = HorseRide.Make(go, null); f.TryMount(h, true); return h;
        }

        void Fill(Unit u)
        {
            for (int k = 0; k < u.Men; k++)
            {
                Vector3 at = Slot(u, k, out var face); Fighter f;
                if (u.Riding) f = Rider(boot, at, face, k + Units.IndexOf(u) * 3, false, u.Horses);
                else
                {
                    f = boot.SpawnPersian(at, 1 + k % 2, 540 + k);
                    if (f != null) { f.DisplayName = "Guardia del puente"; Chapter3Director.Put(f, at + Vector3.up * 0.1f); f.SetFacing(face); var ai = f.GetComponent<EnemyAI>(); if (ai != null) ai.enabled = false; }
                }
                if (f != null) u.Foes.Add(f);
            }
            Show(u, false); Chapter3Main.Instance?.ShareUnit(u.Foes, true);
        }

        void Empty(Unit u)
        {
            Chapter3Main.Instance?.ShareUnit(u.Foes, false);
            foreach (var f in u.Foes) if (f != null) { boot.Enemies.Remove(f); Destroy(f.gameObject); }
            foreach (var h in u.Horses) if (h != null && (h.Rider == null || u.Foes.Contains(h.Rider))) Destroy(h.gameObject); // (one the player rides away on is his)
            u.Foes.Clear(); u.Horses.Clear();
        }

        static void Show(Unit u, bool on)
        {
            foreach (var f in u.Foes) if (f != null && f.gameObject.activeSelf != on) f.gameObject.SetActive(on);
            foreach (var h in u.Horses) if (h != null && (h.Rider == null || u.Foes.Contains(h.Rider)) && h.gameObject.activeSelf != on) h.gameObject.SetActive(on);
        }

        /// <summary>The Spartan fell: those who were after him are back on their road, whole.</summary>
        public void Reset()
        {
            foreach (var u in Units)
            {
                u.Suspicion = 0f; if (!u.Awake || u.Gone) continue;
                u.Awake = false; Empty(u);
                if (u.Riding) { Vector3 a = u.Path[0] - player.transform.position, b = u.Path[u.Path.Count - 1] - player.transform.position; u.S = a.sqrMagnitude > b.sqrMagnitude ? 0f : u.Len; u.Dir = u.S <= 0f ? 1f : -1f; }
                Fill(u);
            }
        }

        /// <summary>The plain is behind them: nobody rides it any more.</summary>
        public void Leave() { foreach (var u in Units) { Empty(u); u.Gone = true; u.Awake = false; } enabled = false; Alert = 0f; }

        /// <summary>Everybody who is after him now and still stands.</summary>
        public void Awake(List<Fighter> into) { foreach (var u in Units) if (u.Awake) foreach (var f in u.Foes) if (f != null && f.IsAlive) into.Add(f); }
        public bool Chasing { get { foreach (var u in Units) if (u.Awake) return true; return false; } }

        public static bool Hidden(Fighter p) => p.Crouching && p.Mounted == null && G3.InWheat(G3.PixelX(p.transform.position.x), G3.PixelY(p.transform.position.z), -0.2f);

        /// <summary>From how far they see this one.</summary>
        float Range(Fighter player)
        {
            bool wheat = G3.InWheat(G3.PixelX(player.transform.position.x), G3.PixelY(player.transform.position.z), -0.2f);
            float r = player.Mounted != null ? 85f : player.Crouching ? (wheat ? 5f : 30f) : wheat ? 45f : 70f;
            return Chapter3.Hour > 20f || Chapter3.Hour < 5.5f ? r * 0.55f : r;
        }

        public bool Sees(Fighter by, out float d) => Sees(by, player, out d);
        bool Sees(Fighter by, Fighter player, out float d)
        {
            Vector3 eye = by.transform.position + Vector3.up * 1.6f, to = player.transform.position + Vector3.up * (player.Crouching ? 0.8f : 1.4f) - eye; d = to.magnitude;
            float r = Range(player); if (d > r) return false;
            Vector3 fl = to; fl.y = 0f; if (d > Mathf.Min(8f, r) && Vector3.Angle(by.transform.forward, fl) > 75f) return false;
            // the lie of the land, walls and rocks between
            return !(Physics.Raycast(eye, to / d, out var hit, d - 0.8f, Ragdoll.WorldMask, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<Fighter>() == null && hit.collider.GetComponentInParent<HorseRide>() == null);
        }

        void Update()
        {
            if (player == null) return;
            float dt = Time.deltaTime, top = 0f; bool quiet = Chapter3Main.Instance != null && Chapter3Main.Instance.InScene;
            var M = Chapter3Main.Instance; var party = M != null ? M.Standing : new List<Fighter> { player }; Fighter seen = null; // (whoever of the party is on his feet)
            foreach (var u in Units)
            {
                if (u.Gone) continue;
                Vector3 c = u.Riding ? Along(u.Path, u.Cum, u.S, out _) : u.Path[0];
                float far = M != null ? M.NearestOf(c) : (c - player.transform.position).magnitude; Fighter who = null;
                if (!u.Awake)
                {
                    bool on = far < 230f; Show(u, on);
                    March(u, dt, on);
                    if (!on || quiet || party.Count == 0) { u.Suspicion = Mathf.MoveTowards(u.Suspicion, 0f, dt * 0.3f); continue; }
                    if (!taught && far < 170f && u.Riding) { taught = true; OnFirstSight?.Invoke(u.Id); }
                    float best = 0f;
                    foreach (var f in u.Foes) if (f != null && f.IsAlive) foreach (var q in party) if (Sees(f, q, out float d)) { float k = 0.3f + 1.3f * (1f - d / Range(q)); if (k > best) { best = k; who = q; } }
                    foreach (var f in u.Foes) if (f != null && f.IsAlive && f.Health.Current < f.Health.Max - 0.5f) best = 99f; // struck
                    foreach (var f in u.Foes) if (f == null || !f.IsAlive) best = 99f;
                    u.Suspicion = Mathf.Clamp01(u.Suspicion + (best > 0f ? best * dt : -0.18f * dt));
                    if (u.Suspicion > top) { top = u.Suspicion; seen = who; }
                    if (u.Suspicion >= 1f) Rouse(u);
                }
                else Hunt(u, dt);
            }
            Alert = top;
            if (top > 0.25f && (warnT -= dt) <= 0f) { warnT = 0.8f; M?.Warn(seen, "¡CUIDADO! TE ESTAN VIENDO  (" + Mathf.RoundToInt(top * 100f) + "%)", 0.9f); }
        }

        void March(Unit u, float dt, bool shown)
        {
            if (u.Riding)
            {
                if (u.Pause > 0f) u.Pause -= dt;
                else
                {
                    u.S += u.Dir * Fighter.RideWalkSpeed * 0.95f * dt;
                    if (u.S <= 0f || u.S >= u.Len) { u.S = Mathf.Clamp(u.S, 0f, u.Len); u.Dir = -u.Dir; u.Pause = 5f; }
                }
            }
            for (int k = 0; k < u.Foes.Count; k++)
            {
                var f = u.Foes[k]; if (f == null || !f.IsAlive) continue;
                Vector3 at = Slot(u, k, out var face);
                if (!shown) { f.transform.position = at + Vector3.up * (f.RideLift + 0.1f); continue; }
                Vector3 to = at - f.transform.position; to.y = 0f; float d = to.magnitude;
                if (d > 60f || (f.transform.position.y < Chapter3Land.HeightAt(f.transform.position.x, f.transform.position.z) - 2f)) { Chapter3Director.Put(f, at + Vector3.up * 0.1f); continue; }
                f.WalkMode = d < 9f || !u.Riding && d < 5f;
                if (d > (u.Riding ? 1.2f : 0.6f)) { f.Move(to.normalized * Mathf.Clamp01(d / 2f)); f.SetFacing(to); } else { f.Move(Vector3.zero); f.SetFacing(face); }
            }
        }

        public void Rouse(Unit u)
        {
            u.Awake = true; u.Searching = false; u.Unseen = 0f; u.Suspicion = 0f;
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.35f);
            Chapter3Main.Instance?.Tell(u.Riding ? "¡LOS JINETES TE HAN VISTO!  PELEA, O PIERDELOS AGACHADO EN EL TRIGO" : "¡LOS GUARDIAS DEL PUENTE TE HAN VISTO!", 3.5f);
            foreach (var f in u.Foes) if (f != null && f.IsAlive) Send(f, true);
            hud?.ResetEnemies(u.Foes.FindAll(f => f != null && f.IsAlive));
            Debug.Log($"[CH3] the {u.Id} have seen him: {u.Foes.Count} men");
        }

        /// <summary>Sent at them (or called off): from the saddle, or on foot once he is out of it.</summary>
        public static void Send(Fighter f, bool on)
        {
            var ride = f.GetComponent<RiderAI>(); var foot = f.GetComponent<EnemyAI>();
            f.WalkMode = false;
            if (ride != null && f.Mounted != null) { ride.enabled = true; ride.Active = on; if (foot != null) foot.enabled = false; }
            else if (foot != null) { if (ride != null && ride.enabled && !f.KnockedOut) ride.enabled = false; foot.enabled = on; }
            if (!on) { f.Move(Vector3.zero); f.SetBlock(false); }
        }

        void Hunt(Unit u, float dt)
        {
            int left = 0; float near = 1e9f; bool seen = false; var party = Chapter3Main.Instance.Standing;
            foreach (var f in u.Foes)
            {
                if (f == null || !Chapter3Main.Stands(f)) continue; left++;
                foreach (var q in party) { float d = (f.transform.position - q.transform.position).magnitude; near = Mathf.Min(near, d); if (d < 140f && !(Hidden(q) && d > (u.Searching ? 3f : 7f))) seen = true; }
            }
            if (left == 0)
            {
                u.Awake = false; u.Gone = true; Beaten++; int coins = 2 * u.Men; Chapter3Main.Instance.Pay(coins, 25 * u.Men, "la patrulla de la llanura");
                Chapter3Main.Instance.Tell(u.Riding ? "LA PATRULLA HA CAIDO  (+" + coins + " DRACMAS)" : "EL PUENTE ES VUESTRO  (+" + coins + " DRACMAS)", 3.5f); hud?.ResetEnemies(new List<Fighter>());
                Debug.Log($"[CH3] the {u.Id} beaten"); return;
            }
            u.Unseen = seen ? 0f : u.Unseen + dt;
            if (!seen && !u.Searching) { u.Searching = true; foreach (var f in u.Foes) if (f != null && f.IsAlive) Send(f, false); Chapter3Main.Instance.Tell("TE HAN PERDIDO DE VISTA: NO TE LEVANTES", 3f); }
            else if (seen) { u.Searching = false; foreach (var f in u.Foes) if (f != null && f.IsAlive) { var r = f.GetComponent<RiderAI>(); if (f.Mounted != null ? r != null && !r.Active : f.GetComponent<EnemyAI>() is EnemyAI e && !e.enabled && !f.KnockedOut) Send(f, true); } }
            else foreach (var f in u.Foes) if (f != null && f.IsAlive) f.Move(Vector3.zero);
            if (u.Unseen < 6f) return;
            // given up: back to their road
            u.Awake = u.Searching = false; u.Suspicion = 0f;
            foreach (var f in u.Foes)
            {
                if (f == null) continue; Send(f, false); var r = f.GetComponent<RiderAI>(); if (r != null) r.enabled = false; var e = f.GetComponent<EnemyAI>(); if (e != null) e.enabled = false;
                f.Health.Heal(f.Health.Max);
            }
            u.Foes.RemoveAll(f => f == null || !f.IsAlive);
            hud?.ResetEnemies(new List<Fighter>()); Chapter3Main.Instance.Tell("LOS JINETES VUELVEN AL CAMINO", 2.5f);
            Debug.Log($"[CH3] the {u.Id} have lost him");
        }
    }
}
