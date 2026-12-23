using System.Collections.Generic;
using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.PS2Style;
using Gladiator.UI;
using UnityEngine;
using G1 = Gladiator.Arena.Chapter1Gen;
using G3 = Gladiator.Arena.Chapter3Gen;

namespace Gladiator.Arena
{
    /// <summary>
    /// The people of Plataea on the road: Arimnestos at their head, a loaded cart (not by the shepherds' path) and those
    /// behind it. They follow the way chosen, from the square to the gates of Megara, while the Spartan is near them, and
    /// stop when he lags or there is fighting. Some of them are seen; the count is everybody's.
    /// </summary>
    public class Chapter3Column : MonoBehaviour
    {
        public static Chapter3Column Instance { get; private set; }
        public readonly List<Fighter> People = new List<Fighter>();
        public Fighter Chief { get; private set; }
        public Transform Wagon { get; private set; }
        readonly List<AnimalLife> team = new List<AnimalLife>(); readonly List<Transform> wheels = new List<Transform>();
        public readonly List<Vector3> Path = new List<Vector3>(); readonly List<float> cum = new List<float>();
        public float Len => cum.Count > 0 ? cum[cum.Count - 1] : 0f;
        /// <summary>How far along its way its head is, and how far it may go for now.</summary>
        public float S = 34f, Limit = 34f;
        public bool Halt = true, Sitting;
        public float Pace = 3.4f; public float Speed { get; private set; }
        public string Way { get; private set; }
        public float CampS, AmbushS, MeadowS, HeadsS, NoonS;
        Fighter player; Transform middle;
        public const float WagonAt = 15f;

        public static Chapter3Column Attach(GameObject host, Fighter p)
        {
            var c = host.AddComponent<Chapter3Column>(); c.player = p; Instance = c;
            c.middle = new GameObject("ColumnMiddle").transform; Chapter3Land.Instance.Others.Add(c.middle);
            return c;
        }
        void OnDestroy() { if (Instance == this) Instance = null; if (middle != null) Destroy(middle.gameObject); }

        static List<float[]> Road(string id) { foreach (var r in G3.Roads) if (r.Id == id) return G1.Line(r.Pts); return null; }
        static int Near(List<float[]> l, float x, float y) { int b = 0; float bd = 1e9f; for (int i = 0; i < l.Count; i++) { float d = (l[i][0] - x) * (l[i][0] - x) + (l[i][1] - y) * (l[i][1] - y); if (d < bd) { bd = d; b = i; } } return b; }

        /// <summary>The way, from Plataea's square to Megara: "pass", "woods" or "shepherds".</summary>
        public void SetWay(string way)
        {
            Way = way; Path.Clear(); cum.Clear(); var pts = new List<float[]>(); var pass = Road("pass");
            if (way != "shepherds") pts.AddRange(Road("oldroad"));
            if (way == "pass") pts.AddRange(pass);
            else { pts.AddRange(Road(way)); int from = Near(pass, 332f, 530f); pts.AddRange(pass.GetRange(from, pass.Count - from)); }
            pts.AddRange(Road("down"));
            foreach (var q in pts)
            {
                Vector3 p = Chapter3Land.At(q[0], q[1]);
                if (Path.Count > 0) { Vector3 d = p - Path[Path.Count - 1]; d.y = 0f; if (d.magnitude < 0.4f) continue; cum.Add(Len + d.magnitude); } else cum.Add(0f);
                Path.Add(p);
            }
            Vector2 camp = way == "pass" ? new Vector2(340f, 446f) : way == "woods" ? new Vector2(462f, 452f) : new Vector2(122f, 452f);
            CampS = SAt(camp.x, camp.y); MeadowS = SAt(332f, 530f); HeadsS = SAt(334f, 577f); NoonS = SAt(350f, 642f);
            AmbushS = way == "shepherds" ? CampS * 0.6f : way == "woods" ? SAt(436f, 404f) : SAt(342f, 416f);
            if (Wagon != null && way == "shepherds") { Destroy(Wagon.gameObject); Wagon = null; }
        }
        public float SAt(float px, float py)
        {
            float x = G3.WorldX(px), z = G3.WorldZ(py), bd = 1e9f, s = 0f;
            for (int i = 0; i < Path.Count; i++) { float d = (Path[i].x - x) * (Path[i].x - x) + (Path[i].z - z) * (Path[i].z - z); if (d < bd) { bd = d; s = cum[i]; } }
            return s;
        }
        public Vector3 At(float s, out Vector3 dir) => Chapter3Cavalry.Along(Path, cum, s, out dir);
        public Vector3 At(float s, float side = 0f) { Vector3 p = At(s, out var d); if (side != 0f) { p += Vector3.Cross(Vector3.up, d) * side; p.y = Chapter3Land.HeightAt(p.x, p.z); } return p; }

        static readonly string[] Men = { "Eupompo", "Teocles", "Lisandro el herrero", "Nauclides", "Mirmex" }, Women = { "Filina", "Mirrine", "Teano", "Corina", "Glicera", "Melita" };
        public static Fighter Person(string name, int seed, Vector3 at, bool woman, int team, bool old = false)
        {
            var a = CharacterAppearance.Random(new System.Random(seed), false);
            a.Name = name; a.Helmet = false; a.Femininity = woman ? 1f : 0f; a.Outfit = woman ? 2 : 1; a.Shirt = 1 + seed % 3;
            Color[] cl = { new Color(0.62f, 0.52f, 0.4f), new Color(0.5f, 0.46f, 0.42f), new Color(0.7f, 0.62f, 0.48f), new Color(0.46f, 0.38f, 0.34f) };
            a.ClothOverride = cl[seed % cl.Length]; if (!woman) a.Beard = old ? 3 : 1 + (seed & 1); if (old) a.HairColor = 5;
            var f = CharacterFactory.Create(name, a, at, Quaternion.identity, team, ArmorSet.Empty);
            foreach (var ai in f.GetComponents<EnemyAI>()) ai.enabled = false;
            f.Health.Unkillable = true; f.Harmless = true; f.Spectator = true;
            Portraits.Tag(f, woman ? "Aldeana" : "Aldeano");
            return f;
        }

        /// <summary>As many seen as go with it: Arimnestos, six neighbours, and two more for each family that was told.</summary>
        public void Gather(int families, bool elder, bool wagon)
        {
            if (Path.Count == 0) SetWay("pass");
            Chapter3Land.Instance.Prepare(At(S));
            if (Chief == null)
            {
                Chief = Person("Arimnesto, jefe de los plateos", 4711, At(S), false, player.TeamId); var w = WeaponFactory.Create(WeaponLibrary.Dory); Chief.Equip(w); People.Insert(0, Chief); Portraits.Tag(Chief, "Hoplita");
            }
            int want = 7 + families * 2 + (elder ? 1 : 0);
            while (People.Count < want)
            {
                int k = People.Count; bool woman = k % 2 == 0;
                People.Add(elder && k == want - 1 ? Person("Lacon el viejo", 4790, At(S), false, player.TeamId, true) : Person(woman ? Women[k / 2 % Women.Length] : Men[k / 2 % Men.Length], 4720 + k * 7, At(S), woman, player.TeamId));
            }
            if (wagon && Wagon == null)
            {
                Wagon = Chapter1Carts.Rig("Cart_plataea", 2, new Color(0.5f, 0.38f, 0.3f), team, wheels);
                foreach (var col in Wagon.GetComponentsInChildren<Collider>()) Destroy(col);
                Chapter1Carts.Solid(Wagon, 2);
            }
            Place();
        }

        /// <summary>One more behind the others.</summary>
        public Fighter Join(string name, int seed, bool woman)
        {
            var f = Person(name, seed, At(S), woman, player.TeamId); People.Add(f); Chapter3Director.Put(f, Slot(People.Count - 1, out var d) + Vector3.up * 0.15f); f.SetFacing(d); return f;
        }

        public float Off(int k) => Wagon == null ? 1.7f * k : k < 5 ? 1.7f * k : WagonAt + 5.5f + (k - 5) * 1.6f;
        Vector3 Slot(int k, out Vector3 dir) { float s = S - Off(k); Vector3 p = At(s, out dir); p += Vector3.Cross(Vector3.up, dir) * (k == 0 ? 0f : k % 2 == 0 ? 0.9f : -0.9f); p.y = Chapter3Land.HeightAt(p.x, p.z); return p; }

        /// <summary>Everybody at his place, at once.</summary>
        public void Place()
        {
            Chapter3Land.Instance.Prepare(At(S - 15f));
            for (int k = 0; k < People.Count; k++) if (People[k] != null) { Chapter3Director.Put(People[k], Slot(k, out var d) + Vector3.up * 0.15f); People[k].SetFacing(d); }
            Roll(0f);
        }

        /// <summary>From its nearest neighbour to the nearest of the party.</summary>
        public float FromPlayer { get { float b = 1e9f; var m = Chapter3Main.Instance; foreach (var f in People) if (f != null) b = Mathf.Min(b, m != null ? m.NearestOf(f.transform.position) : (f.transform.position - player.transform.position).magnitude); return b; } }

        // online, in a guest's game: where the leader's column is
        float netS = -1f, netSpeed;
        public void Follow(float s, float speed) { netS = s; netSpeed = speed; }
        void FollowOn(float dt)
        {
            if (netS < 0f) return; netS += netSpeed * dt; float err = netS - S; Speed = Mathf.MoveTowards(Speed, netSpeed, dt * 3f);
            if (Mathf.Abs(err) > 14f) { S = netS; Place(); } else S += Speed * dt + Mathf.Clamp(err, -2f, 2f) * dt * 0.8f;
        }

        void Roll(float dt)
        {
            if (middle != null) middle.position = At(S - 15f);
            if (Wagon == null) return;
            Vector3 p = At(S - WagonAt, out var d), a = At(S - WagonAt + 2.2f), b = At(S - WagonAt - 2.2f);
            Vector3 fw = a - b; if (fw.sqrMagnitude < 0.01f) fw = d;
            Wagon.SetPositionAndRotation(Vector3.Lerp(p, (a + b) * 0.5f, 0.5f), Quaternion.Slerp(Wagon.rotation, Quaternion.LookRotation(fw.normalized), dt <= 0f ? 1f : 4f * dt));
            foreach (var l in team) if (l != null) l.Drive(Speed, dt);
            foreach (var w in wheels) if (w != null) w.Rotate(Vector3.right, Speed * dt / Chapter1Carts.WheelR * Mathf.Rad2Deg, Space.Self);
        }

        public void Sit(bool on, Vector3 round)
        {
            if (Sitting == on) return; Sitting = on;
            for (int k = 0; k < People.Count; k++)
            {
                var f = People[k]; if (f == null) continue;
                if (!on) { f.StopActivity(); continue; }
                float a = k * 360f / People.Count; Vector3 p = round + Quaternion.Euler(0f, a, 0f) * Vector3.forward * (k % 2 == 0 ? 4.2f : 6f); p.y = Chapter3Land.HeightAt(p.x, p.z) + 0.15f;
                Chapter3Director.Put(f, p); f.SetFacing(round - p); f.transform.rotation = Quaternion.LookRotation(new Vector3(round.x - p.x, 0f, round.z - p.z)); f.Move(Vector3.zero);
            }
        }
        /// <summary>At a camp: those who lie wounded, and what each one does (an activity of <see cref="Fighter"/>).</summary>
        public readonly HashSet<Fighter> Lying = new HashSet<Fighter>();
        public System.Func<Fighter, int> Do;
        int DoOf(Fighter f) => Do != null ? Do(f) : Fighter.ActSitGround;

        void Update()
        {
            if (People.Count == 0 || player == null) return;
            float dt = Time.deltaTime;
            if (Sitting)
            {
                foreach (var f in People) { if (f == null) continue; int a = DoOf(f); if (!f.InActivity) f.TryActivity(a); else if (f.ActivityKind != a) f.StopActivity(); }
                Speed = 0f; Roll(dt); return;
            }
            bool leads = Chapter3Main.Leads; float near = FromPlayer; if (!leads) FollowOn(dt);
            float want = Halt || S >= Limit || near > 55f ? 0f : Pace;
            // he runs ahead: they hurry; he is right in the team's way: it waits
            if (want > 0f && (player.transform.position - At(S + 20f)).magnitude < (player.transform.position - At(S)).magnitude) want = Mathf.Min(4.5f, want * 1.25f);
            if (want > 0f && Wagon != null) { Vector3 rel = Wagon.InverseTransformPoint(player.transform.position); if (Mathf.Abs(rel.x) < 1.6f && rel.z > 0f && rel.z < 6.5f) want = 0f; }
            if (leads) { Speed = Mathf.MoveTowards(Speed, want, dt * 2.5f); S = Mathf.Min(S + Speed * dt, Mathf.Max(S, Limit)); if (S >= Limit) Speed = 0f; }
            if (near < 200f || Speed > 0f)
                for (int k = 0; k < People.Count; k++)
                {
                    var f = People[k]; if (f == null) continue;
                    Vector3 at = Slot(k, out var dir), to = at - f.transform.position; float dy = to.y; to.y = 0f; float d = to.magnitude;
                    if (d > 9f || Mathf.Abs(dy) > 5f) { Chapter3Director.Put(f, at + Vector3.up * 0.2f); f.SetFacing(dir); continue; }
                    if (f.InActivity) { f.StopActivity(); continue; }
                    if (d > 0.35f) { f.WalkMode = false; f.Move(to / d * Mathf.Clamp01((Speed + d * 0.9f) / Mathf.Max(1f, f.MoveSpeed))); f.SetFacing(Speed > 0.3f && d < 1.5f ? dir : to); }
                    else { f.Move(Vector3.zero); f.SetFacing(Speed > 0.3f ? dir : k % 3 == 0 ? player.transform.position - f.transform.position : dir); }
                }
            Roll(dt);
        }
    }
}
