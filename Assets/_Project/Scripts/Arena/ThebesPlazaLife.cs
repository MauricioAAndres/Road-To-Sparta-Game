using System.Collections.Generic;
using Gladiator.Character;
using Gladiator.Combat;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The people of the squares (<see cref="ThebesCity.Plazas"/>): neighbours sat on the benches by the fountains, and by
    /// day children - two running after each other round the basin (turning back when something is in the way, or now and
    /// then for the game), two squatting at knucklebones. Made the first time the player comes near a square (one square at a
    /// time: no hitch), shown only while he is near. By night the children are in bed and only a few old men stay out.
    /// </summary>
    public class ThebesPlazaLife : MonoBehaviour
    {
        class Runner { public Fighter F; public float Ang, Dir = 1f, Turn, StuckT; public Vector3 Last; }
        class Square
        {
            public ThebesCity.Square P; public bool Made, Shown;
            public readonly List<(Fighter f, string seat)> Sitters = new List<(Fighter, string)>(), Squat = new List<(Fighter, string)>();
            public readonly List<Runner> Runners = new List<Runner>();
        }
        readonly List<Square> squares = new List<Square>();
        Fighter player; float checkT;
        public static int Made { get; private set; }

        static readonly string[] Neighbours = { "Vecino", "Vecina", "Anciano", "Ciudadano", "Ciudadana", "Alfarero", "Tejedora", "Anciana" };
        static readonly Color[] Cloth = { new Color(0.8f, 0.76f, 0.66f), new Color(0.6f, 0.5f, 0.36f), new Color(0.5f, 0.56f, 0.6f), new Color(0.7f, 0.45f, 0.3f), new Color(0.75f, 0.7f, 0.5f), new Color(0.55f, 0.6f, 0.45f), new Color(0.62f, 0.36f, 0.32f) };

        public static ThebesPlazaLife Attach(GameObject host, Fighter p)
        {
            var l = host.AddComponent<ThebesPlazaLife>();
            l.player = p;
            foreach (var pl in ThebesCity.Plazas) l.squares.Add(new Square { P = pl });
            Made = 0;
            return l;
        }

        Fighter Person(string name, int seed, Vector3 at, Vector3 face, bool woman, bool child)
        {
            var rng = new System.Random(seed);
            var look = CharacterAppearance.Random(rng, woman);
            look.Name = name; look.Helmet = false; look.Outfit = 1; look.Shirt = 1 + seed % 3;
            look.ClothOverride = Cloth[seed % Cloth.Length] * (0.9f + 0.2f * (float)rng.NextDouble());
            if (child) { look.Height = 0f; look.HeadSize = 0.85f; look.Muscle = 0.1f; look.Fat = 0.2f; look.Beard = 0; look.Jaw = 0.3f; look.Shoulders = 0.25f; }
            var f = CharacterFactory.Create(name, look, at + Vector3.up * 0.1f, Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face : Vector3.forward), 50, ArmorSet.Empty);
            if (f == null) return null;
            foreach (var ai in f.GetComponents<EnemyAI>()) ai.enabled = false;
            if (child) f.transform.localScale = Vector3.one * 0.66f;
            f.Health.Unkillable = true; f.Harmless = true; f.Civilian = true; // (whoever strikes one has the watch on him)
            f.SetFacing(face);
            ThebesWatch.Instance?.Folk.Add(f);
            return f;
        }

        void Make(Square s)
        {
            s.Made = true;
            var M = ThebesCity.Marks; var F = ThebesCity.Faces;
            int seed = 12000 + s.P.Id * 41;
            for (int i = 0; i < s.P.Seats.Count; i++)
            {
                string mark = s.P.Seats[i];
                string who = Neighbours[(s.P.Id + i * 3) % Neighbours.Length];
                var f = Person(who, seed + i, M[mark], F[mark], who.EndsWith("a"), false);
                if (f != null) { s.Sitters.Add((f, mark)); Made++; }
            }
            for (int i = 0; i < s.P.Squat.Count; i++)
            {
                string mark = s.P.Squat[i];
                bool girl = (seed + i) % 3 == 0;
                var f = Person(girl ? "Niña" : "Niño", seed + 10 + i, M[mark], F[mark], girl, true);
                if (f != null) { s.Squat.Add((f, mark)); Made++; }
            }
            if (s.P.Chase)
                for (int i = 0; i < 2; i++)
                {
                    float a = i * 1.3f + s.P.Id;
                    Vector3 at = s.P.At + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * s.P.Ring;
                    at.y = ThebesGen.HeightAt(at.x, at.z);
                    bool girl = (seed + 20 + i) % 3 == 0;
                    var f = Person(girl ? "Niña" : "Niño", seed + 20 + i, at, Vector3.forward, girl, true);
                    if (f == null) continue;
                    f.MoveSpeed *= 0.85f;
                    s.Runners.Add(new Runner { F = f, Ang = a, Dir = 1f, Turn = Random.Range(6f, 12f), Last = at });
                    Made++;
                }
        }

        static void Show(Fighter f, bool on) { if (f != null && f.gameObject.activeSelf != on) f.gameObject.SetActive(on); }

        void Update()
        {
            if (player == null) return;
            float dt = Time.deltaTime;
            bool night = Thebes.Night;
            foreach (var s in squares) if (s.Shown && !night) foreach (var r in s.Runners) Run(s, r, dt);
            if ((checkT -= dt) > 0f) return;
            checkT = 0.5f;
            Vector3 p = player.transform.position;
            bool madeOne = false;
            foreach (var s in squares)
            {
                float d2 = (s.P.At - p).sqrMagnitude;
                if (!s.Made && !madeOne && d2 < 70f * 70f) { Make(s); madeOne = true; }
                if (!s.Made) continue;
                bool near = d2 < 80f * 80f;
                bool sitters = near && (!night || s.P.Id % 3 == 0), kids = near && !night;
                foreach (var (f, _) in s.Sitters) Show(f, sitters);
                foreach (var (f, _) in s.Squat) Show(f, kids);
                foreach (var r in s.Runners) Show(r.F, kids);
                s.Shown = near;
                if (sitters) foreach (var (f, m) in s.Sitters) Sit(f, m, Fighter.ActChair);
                if (kids) foreach (var (f, m) in s.Squat) Sit(f, m, Fighter.ActSitGround);
            }
        }

        static void Sit(Fighter f, string mark, int kind)
        {
            if (f == null || !f.gameObject.activeSelf || f.InActivity || !f.IsGrounded) return;
            var at = ThebesCity.Marks[mark]; var face = ThebesCity.Faces[mark];
            f.TryActivityAt(kind, new Pose(at, Quaternion.LookRotation(face)), at - face * 0.7f, true);
        }

        /// <summary>A child running round the ring: after a point a little ahead on it; back the other way when held up, and
        /// now and then for the game (the other turns too: the chased becomes the chaser).</summary>
        void Run(Square s, Runner r, float dt)
        {
            if (r.F == null || !r.F.gameObject.activeSelf || r.F.InActivity) return;
            Vector3 me = r.F.transform.position;
            Vector3 tgt = s.P.At + new Vector3(Mathf.Cos(r.Ang), 0f, Mathf.Sin(r.Ang)) * s.P.Ring;
            Vector3 to = tgt - me; to.y = 0f;
            if (to.magnitude < 1.3f) r.Ang += r.Dir * 1.1f / s.P.Ring;
            r.F.Move(to.normalized);
            r.F.SetFacing(to);
            // held up (something in the way, the other child, the player): the other way
            if ((r.StuckT += dt) > 0.6f)
            {
                Vector3 moved = me - r.Last; moved.y = 0f;
                if (moved.magnitude < 0.35f) r.Dir = -r.Dir;
                r.Last = me; r.StuckT = 0f;
            }
            if ((r.Turn -= dt) < 0f)
            {
                float nd = -r.Dir;
                foreach (var o in s.Runners) { o.Dir = nd; o.Turn = Random.Range(6f, 12f); }
            }
        }
    }
}
