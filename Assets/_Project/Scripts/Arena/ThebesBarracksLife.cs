using System.Collections.Generic;
using Gladiator.Character;
using Gladiator.Combat;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The soldiers of the barracks by day (the yard laid in ThebesBarracksYard.cs): two ranks of hoplites at drill before
    /// their officer (shields up, three thrusts of the spear together, a step forward and back again, the officer walking
    /// along the front), two pairs sparring with wooden swords in the ring (blows and blocks at their own pace), men
    /// hacking at the stakes and the dummies, an archer on the shooting line, a few resting on the benches. Made a few at a
    /// time the first time the player comes near by day, shown only while he is near; by night they are in the halls.
    /// Their blows hurt nobody; whoever strikes one has the watch on him.
    /// </summary>
    public class ThebesBarracksLife : MonoBehaviour
    {
        enum Role { Drill, Master, Spar, Hack, Archer, Rest }
        class Soldier
        {
            public Role Role; public string Mark; public Fighter F;
            public float T, BlockT; public int Block; public Soldier Other;
            public Renderer[] Looks; public bool Shadow = true;
        }
        readonly List<Soldier> men = new List<Soldier>();
        Fighter player; float checkT, drillT;
        bool shown; int next;
        Vector3 center;
        public static int Made { get; private set; }
        public static int Shown { get; private set; }

        const float Period = 10f;
        static readonly Color Theban = new Color(0.16f, 0.2f, 0.42f), Crest = new Color(0.08f, 0.08f, 0.1f);

        public static ThebesBarracksLife Attach(GameObject host, Fighter p)
        {
            var l = host.AddComponent<ThebesBarracksLife>();
            l.player = p; Made = 0; Shown = 0;
            var M = ThebesCity.Marks;
            if (!M.TryGetValue("bk_master1", out l.center)) { l.enabled = false; return l; }
            // (one platoon of the drill, a pair in the rings, ... at a time: the yard fills evenly while they are made)
            var lists = new List<List<Soldier>>();
            var drill = new List<Soldier>();
            for (int b = 0; M.ContainsKey("bk_master" + b); b++)
            {
                drill.Add(new Soldier { Role = Role.Master, Mark = "bk_master" + b, Block = b });
                for (int i = 0; i < 12; i++) drill.Add(new Soldier { Role = Role.Drill, Mark = "bk_drill" + (b * 12 + i), Block = b });
            }
            var spar = new List<Soldier>();
            for (int i = 0; M.ContainsKey("bk_spar" + i + "a"); i++)
            {
                var a = new Soldier { Role = Role.Spar, Mark = "bk_spar" + i + "a" };
                var c = new Soldier { Role = Role.Spar, Mark = "bk_spar" + i + "b", Other = a };
                a.Other = c; spar.Add(a); spar.Add(c);
            }
            var rest = new List<Soldier>();
            for (int i = 0; M.ContainsKey("bk_hack" + i); i++) rest.Add(new Soldier { Role = Role.Hack, Mark = "bk_hack" + i });
            for (int i = 0; M.ContainsKey("bk_archer" + i); i++) rest.Add(new Soldier { Role = Role.Archer, Mark = "bk_archer" + i });
            for (int i = 0; M.ContainsKey("bk_rest" + i); i++) rest.Add(new Soldier { Role = Role.Rest, Mark = "bk_rest" + i });
            l.men.AddRange(spar); l.men.AddRange(rest); l.men.AddRange(drill);
            l.men.RemoveAll(s => !M.ContainsKey(s.Mark));
            return l;
        }

        void OnDestroy() { if (shown) HumanoidPoser.Lod = false; }

        const float ShadowRange = 22f;
        bool near;
        /// <summary>The player inside the yard's wall (or in its gate): the soldiers are there only then.</summary>
        static bool InYard(Vector3 p)
        {
            float X = ThebesGen.PX(p.x), Y = ThebesGen.PY(p.z);
            var b = ThebesGen.LotOf("barracks");
            float hw = b.Half.x - 6f, hd = b.Half.y - 6f;
            bool yard = X > b.C.x - hw && X < b.C.x + hw + 0.8f && Y > b.C.y - hd && Y < b.C.y + hd;
            bool gate = X >= b.C.x + hw && X < b.C.x + hw + 3f && Mathf.Abs(Y - b.C.y) < 5f;
            return yard || gate;
        }

        static bool Open => Thebes.Hour >= 7f && Thebes.Hour < 19.5f;

        Fighter Make(Soldier s, int seed)
        {
            var at = ThebesCity.Marks[s.Mark];
            var face = ThebesCity.Faces.TryGetValue(s.Mark, out var fc) ? fc : Vector3.forward;
            string name = s.Role == Role.Master ? "Oficial tebano" : s.Role == Role.Archer ? "Arquero tebano" : "Soldado tebano";
            var look = Prologue.SpartanLook(name, 4100 + seed * 37);
            look.Name = name;
            look.ClothOverride = Theban * (0.9f + 0.05f * (seed % 4));
            look.CrestOverride = Crest;
            look.Cape = 0; // no cloaks in the barracks: many men in little room (the cloth costs)
            bool armed = s.Role == Role.Drill || s.Role == Role.Master;
            if (!armed) look.Helmet = false; // (at the stakes, in the ring, resting: in their tunics)
            var f = CharacterFactory.Create(name, look, at + Vector3.up * 0.1f, Quaternion.LookRotation(face), 50, armed ? Prologue.SpartanArmor() : ArmorSet.Empty);
            if (f == null) return null;
            foreach (var ai in f.GetComponents<EnemyAI>()) ai.enabled = false;
            switch (s.Role)
            {
                case Role.Drill: case Role.Master: f.Equip(WeaponFactory.Create(s.Role == Role.Master ? WeaponLibrary.Kopis : WeaponLibrary.Spear)); break;
                case Role.Spar: case Role.Hack: f.Equip(WeaponFactory.Create(WeaponLibrary.Rudis)); break;
                case Role.Archer: f.Equip(WeaponFactory.Create(WeaponLibrary.Bow)); break;
            }
            if (s.Role == Role.Drill || s.Role == Role.Spar)
            {
                var sh = ShieldLibrary.ById("clipeus");
                if (sh != null) Shield.Attach(f, sh, new Color(0.12f, 0.14f, 0.3f), 1.3f);
            }
            f.Health.Unkillable = true; f.Harmless = true; f.Civilian = true; // (blows that hurt nobody; whoever strikes one has the watch on him)
            f.SetFacing(face);
            ThebesWatch.Instance?.Folk.Add(f);
            return f;
        }

        static void Show(Fighter f, bool on) { if (f != null && f.gameObject.activeSelf != on) f.gameObject.SetActive(on); }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void Update()
        {
            if (player == null) return;
            float dt = Time.deltaTime;
            if (shown) Drive(dt);
            // made a few at a time (no hitch) while the player comes near by day, hidden until he is in the yard
            if (near && next < men.Count)
                for (int i = 0; i < 3 && next < men.Count; i++, next++)
                {
                    var s = men[next];
                    s.F = Make(s, next);
                    if (s.F == null) continue;
                    Made++;
                    s.Looks = s.F.GetComponentsInChildren<Renderer>(true);
                    Show(s.F, shown);
                }
            if ((checkT -= dt) > 0f) return;
            checkT = 0.5f;
            Vector3 p = player.transform.position;
            near = Open && Flat(center - p).magnitude < 110f;
            bool want = Open && InYard(p);
            if (want != shown)
            {
                shown = want; foreach (var s in men) Show(s.F, want);
                HumanoidPoser.Lod = want; // (a crowd of eighty: the far bodies posed every other or third frame, those out of view not at all)
            }
            int n = 0;
            foreach (var s in men) if (s.F != null && s.F.gameObject.activeSelf) n++;
            Shown = n;
            if (!shown) return;
            foreach (var s in men) if (s.Role == Role.Rest) Sit(s);
            // shadows only for those near the camera (eighty bodies drawn twice is what costs)
            var cam = Camera.main; Vector3 c = cam != null ? cam.transform.position : p;
            foreach (var s in men)
            {
                if (s.F == null || s.Looks == null) continue;
                bool sh = (s.F.transform.position - c).sqrMagnitude < ShadowRange * ShadowRange;
                if (sh == s.Shadow) continue;
                s.Shadow = sh;
                foreach (var r in s.Looks) if (r != null) r.shadowCastingMode = sh ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        static void Sit(Soldier s)
        {
            var f = s.F;
            if (f == null || !f.gameObject.activeSelf || f.InActivity || !f.IsGrounded) return;
            var at = ThebesCity.Marks[s.Mark]; var face = ThebesCity.Faces[s.Mark];
            f.TryActivityAt(Fighter.ActChair, new Pose(at, Quaternion.LookRotation(face)), at - face * 0.7f, true);
        }

        /// <summary>Walks a man to a point (slowly), and keeps him facing where he should; far off (pushed): put back.</summary>
        static void Go(Fighter f, Vector3 to, Vector3 face, float speed = 0.35f)
        {
            Vector3 d = Flat(to - f.transform.position);
            if (d.magnitude > 5f) { ThebesWatch.Place(f, to); return; }
            f.Move(d.magnitude > 0.2f ? d.normalized * speed : Vector3.zero);
            f.SetFacing(face);
        }

        void Drive(float dt)
        {
            var M = ThebesCity.Marks; var F = ThebesCity.Faces;
            drillT += dt;
            foreach (var s in men)
            {
                // (each platoon a few seconds after the one before)
                float off = s.Block * 3.3f, ph = (drillT + off) % Period, prev = (drillT - dt + off) % Period;
                bool cross(float at) => prev < at && ph >= at;
                bool thrust = cross(3f) || cross(4.2f) || cross(5.4f);
                var f = s.F;
                if (f == null || !f.gameObject.activeSelf || f.InActivity) continue;
                Vector3 home = M[s.Mark], face = F[s.Mark];
                switch (s.Role)
                {
                    case Role.Drill:
                    {
                        // shields up, three thrusts together, a step forward, back to the line
                        float step = ph < 6f ? 0f : ph < 7.5f ? 1.2f : 0f;
                        Go(f, home + face * step, face, ph >= 6f && ph < 9.5f ? 0.3f : 0.4f);
                        f.SetBlock(ph > 0.8f && ph < 2.8f || ph > 6f && ph < 9.5f);
                        if (thrust) f.TryAttack(AttackType.Light);
                        break;
                    }
                    case Role.Master:
                    {
                        // walking along the front, his face to the men at the turns and while they strike
                        Vector3 along = Vector3.Cross(Vector3.up, face).normalized;
                        float u = Mathf.Sin((drillT + off) * Mathf.PI * 2f / (Period * 2f)) * 4f;
                        Vector3 to = home + along * u;
                        bool walking = ph < 2.8f || ph > 6f;
                        if (walking) { Vector3 d = Flat(to - f.transform.position); Go(f, to, d.magnitude > 0.3f ? d : face, 0.28f); }
                        else Go(f, f.transform.position, face);
                        break;
                    }
                    case Role.Spar:
                    {
                        Vector3 other = s.Other != null && s.Other.F != null && s.Other.F.gameObject.activeSelf ? s.Other.F.transform.position : M[s.Other != null ? s.Other.Mark : s.Mark];
                        Vector3 look = Flat(other - f.transform.position);
                        Go(f, home, look.sqrMagnitude > 0.01f ? look : face, 0.45f);
                        if ((s.BlockT -= dt) <= 0f) f.SetBlock(false);
                        if ((s.T -= dt) <= 0f)
                        {
                            float r = Random.value;
                            if (r < 0.45f) f.TryAttack(AttackType.Light);
                            else if (r < 0.6f) f.TryAttack(AttackType.Heavy);
                            else { f.SetBlock(true); s.BlockT = Random.Range(0.6f, 1.3f); }
                            s.T = Random.Range(0.8f, 2f);
                        }
                        break;
                    }
                    case Role.Hack:
                    {
                        Go(f, home, face);
                        if ((s.T -= dt) <= 0f) { f.TryAttack(Random.value < 0.25f ? AttackType.Heavy : AttackType.Light); s.T = Random.Range(1.1f, 1.9f); }
                        break;
                    }
                    case Role.Archer:
                        Go(f, home, face);
                        break;
                }
            }
        }
    }
}
