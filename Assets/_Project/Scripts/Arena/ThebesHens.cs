using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The hens before the doors (<see cref="ThebesCity.Flocks"/>): little birds of a few boxes (white, brown, black), each
    /// scratching about its flock's place - a few quick steps, a stop, pecking at the ground, a look about - and running off
    /// in a flutter when someone comes right up, back afterwards. Made the first time the player comes near a flock, shown
    /// only near and by day (at night they are shut in); only those near the eye are moved.
    /// </summary>
    public class ThebesHens : MonoBehaviour
    {
        class Hen
        {
            public Transform T, Body; public Vector3 Home, Pos, Goal; public float Yaw, Wait, Peck, Hop, Speed; public bool Rest;
        }
        class Flock { public Vector3 Home; public int N, Seed; public bool Made, Shown; public readonly List<Hen> Hens = new List<Hen>(); }
        readonly List<Flock> flocks = new List<Flock>();
        Fighter player; float checkT;
        Transform root;
        static Mesh[] meshes; static Material mat;
        public static int Made { get; private set; }
        public static int Moved { get; private set; }

        public static ThebesHens Attach(GameObject host, Fighter p)
        {
            var h = host.AddComponent<ThebesHens>();
            h.player = p; Made = 0;
            foreach (var f in ThebesCity.Flocks) h.flocks.Add(new Flock { Home = f.home, N = f.n, Seed = f.seed });
            h.root = new GameObject("hens").transform;
            h.root.SetParent(ThebesCity.Root != null ? ThebesCity.Root : host.transform, false);
            AnimalLife.GroundAt = (x, z) => ThebesGen.HeightAt(x, z); // (the goats, dogs and horses walk on the city's ground)
            return h;
        }

        void OnDestroy() { AnimalLife.GroundAt = null; }

        /// <summary>A hen of boxes, its feet at the origin, facing +z.</summary>
        static Mesh HenMesh(Color plume, string name)
        {
            var b = new MeshBuilder();
            Color leg = new Color(0.85f, 0.65f, 0.2f), comb = new Color(0.8f, 0.12f, 0.1f), dark = plume * 0.85f;
            b.AddBox(new Vector3(0f, 0.2f, 0f), new Vector3(0.19f, 0.17f, 0.28f), Quaternion.identity, plume);
            b.AddBox(new Vector3(0f, 0.19f, -0.02f), new Vector3(0.21f, 0.13f, 0.22f), Quaternion.Euler(0f, 0f, 0f), dark); // (the wings)
            b.AddBox(new Vector3(0f, 0.29f, -0.15f), new Vector3(0.12f, 0.16f, 0.07f), Quaternion.Euler(-28f, 0f, 0f), dark); // the tail
            b.AddBox(new Vector3(0f, 0.31f, 0.12f), new Vector3(0.1f, 0.13f, 0.1f), Quaternion.identity, plume); // the neck, the head
            b.AddBox(new Vector3(0f, 0.33f, 0.185f), new Vector3(0.035f, 0.03f, 0.05f), Quaternion.identity, leg); // the beak
            b.AddBox(new Vector3(0f, 0.4f, 0.13f), new Vector3(0.02f, 0.05f, 0.08f), Quaternion.identity, comb);
            b.AddBox(new Vector3(0f, 0.28f, 0.17f), new Vector3(0.02f, 0.04f, 0.03f), Quaternion.identity, comb); // (the wattle)
            foreach (float s in new[] { -1f, 1f }) b.AddBox(new Vector3(s * 0.045f, 0.06f, 0.01f), new Vector3(0.02f, 0.12f, 0.02f), Quaternion.identity, leg);
            return b.Build(name);
        }

        void Make(Flock f)
        {
            f.Made = true;
            if (meshes == null)
            {
                meshes = new[] { HenMesh(new Color(0.93f, 0.91f, 0.86f), "hen_white"), HenMesh(new Color(0.62f, 0.38f, 0.2f), "hen_brown"), HenMesh(new Color(0.2f, 0.18f, 0.17f), "hen_black"), HenMesh(new Color(0.78f, 0.6f, 0.36f), "hen_buff") };
                mat = Chapter1Land.Painted("teb_hens", Chapter1Land.Grey(PS2Textures.Cloth));
            }
            var r = new System.Random(f.Seed);
            float Rn(float a, float b) => a + (b - a) * (float)r.NextDouble();
            for (int i = 0; i < f.N; i++)
            {
                float a = Rn(0f, Mathf.PI * 2f), d = Rn(0.3f, 1.4f);
                Vector3 p = f.Home + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                p.y = ThebesGen.HeightAt(p.x, p.z);
                var go = new GameObject("hen");
                go.transform.SetParent(root, false);
                go.transform.position = p;
                var body = PS2Spawn.Mesh(go.transform, "body", meshes[r.Next(meshes.Length)], Vector3.zero, mat);
                var mr = body.GetComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                float s = Rn(0.85f, 1.1f); go.transform.localScale = Vector3.one * s;
                var h = new Hen { T = go.transform, Body = body.transform, Home = f.Home, Pos = p, Goal = p, Yaw = Rn(0f, 360f), Wait = Rn(0f, 2f), Speed = Rn(0.55f, 0.8f) };
                go.transform.rotation = Quaternion.Euler(0f, h.Yaw, 0f);
                f.Hens.Add(h);
                Made++;
            }
        }

        static void Show(Flock f, bool on) { foreach (var h in f.Hens) if (h.T.gameObject.activeSelf != on) h.T.gameObject.SetActive(on); }

        void Update()
        {
            if (player == null) return;
            float dt = Time.deltaTime;
            var cam = Camera.main;
            Vector3 eye = cam != null ? cam.transform.position : player.transform.position, pp = player.transform.position;
            int moved = 0;
            foreach (var f in flocks)
                if (f.Shown && (f.Home - eye).sqrMagnitude < 45f * 45f)
                    foreach (var h in f.Hens) { Step(h, dt, pp); moved++; }
            Moved = moved;
            if ((checkT -= dt) > 0f) return;
            checkT = 0.5f;
            bool day = !Thebes.Night;
            bool madeOne = false;
            foreach (var f in flocks)
            {
                float d2 = (f.Home - pp).sqrMagnitude;
                if (!f.Made && !madeOne && day && d2 < 60f * 60f) { Make(f); madeOne = true; }
                if (!f.Made) continue;
                bool on = day && d2 < 75f * 75f;
                if (on != f.Shown) { f.Shown = on; Show(f, on); }
            }
        }

        static float Rnd(float a, float b) => Random.Range(a, b);

        void Step(Hen h, float dt, Vector3 player)
        {
            Vector3 away = h.Pos - player; away.y = 0f;
            float pd = away.magnitude;
            bool flee = pd < 2.3f;
            if (flee)
            {
                // off in a flutter, away from whoever comes, not too far from home
                Vector3 to = h.Pos + away.normalized * 2.5f;
                Vector3 off = to - h.Home; off.y = 0f;
                if (off.magnitude > 4.5f) to = h.Home + off.normalized * 4.5f + Vector3.Cross(Vector3.up, away.normalized) * 1.5f;
                h.Goal = to; h.Rest = false;
            }
            Vector3 mv = h.Goal - h.Pos; mv.y = 0f;
            float speed = flee ? 2.6f : h.Speed;
            if (mv.magnitude > 0.08f && !h.Rest)
            {
                Vector3 step = mv.normalized * Mathf.Min(mv.magnitude, speed * dt);
                h.Pos += step;
                float want = Mathf.Atan2(mv.x, mv.z) * Mathf.Rad2Deg;
                h.Yaw = Mathf.MoveTowardsAngle(h.Yaw, want, 540f * dt);
                h.Hop += dt * (flee ? 22f : 14f);
                h.Body.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(h.Hop)) * (flee ? 0.07f : 0.025f), 0f);
                h.Body.localRotation = Quaternion.Euler(flee ? -12f : 0f, 0f, 0f);
            }
            else
            {
                h.Body.localPosition = Vector3.zero;
                if (!h.Rest) { h.Rest = true; h.Wait = Rnd(0.8f, 3.2f); }
                // pecking at the ground now and then, or a look about
                if ((h.Peck -= dt) < 0f) h.Peck = Rnd(0.15f, 0.9f);
                bool down = h.Peck < 0.18f && h.Wait > 0.3f;
                h.Body.localRotation = Quaternion.Euler(down ? 38f : 0f, 0f, 0f);
                if ((h.Wait -= dt) <= 0f)
                {
                    float a = Rnd(0f, Mathf.PI * 2f), d = Rnd(0.2f, 2.2f);
                    h.Goal = h.Home + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                    h.Rest = false;
                    if (Random.value < 0.3f) h.Yaw += Rnd(-70f, 70f);
                }
            }
            h.Pos.y = ThebesGen.HeightAt(h.Pos.x, h.Pos.z);
            h.T.SetPositionAndRotation(h.Pos, Quaternion.Euler(0f, h.Yaw, 0f));
        }
    }
}
