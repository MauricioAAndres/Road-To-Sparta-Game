using System.Collections;
using System.Collections.Generic;
using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.PS2Style;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The siege of Megara (chapter I, the second city). The hoplites slept in the city; at dawn the gates are shut and
    /// a Persian army of <see cref="ArmySize"/> comes up the road from the east in companies, carrying ladders. They lean
    /// them on the west wall and climb one at a time; who reaches the top jumps down into the city and fights. Inside
    /// wait the player, his escort and a small Megarian levy. E by the foot of a ladder (inside) throws it down, with
    /// whoever is on it; the Persians raise it again a while later.
    /// Megara falls when <see cref="FallsAt"/> Persians stand inside at once; it holds when the whole army is down.
    /// When only <see cref="BreachAt"/> are left they break the gate down and come in through it (and the defenders can
    /// go out at them): the end is a battle in the open. The Persians fight the men; the messenger they leave alone.
    /// </summary>
    public class MegaraSiege : MonoBehaviour
    {
        public const int ArmySize = 300, CompanySize = 20, MaxOutside = 64, FallsAt = 30, Levy = 26;
        public const float ClimbTime = 8f, OverTime = 0.8f, ClimbGap = 0.2f, RaiseAgain = 9f, ToppleRange = 3f;
        /// <summary>A Megarian on the walkway with nobody to fight throws down a ladder that has stood this long by his post.</summary>
        public const float DefendersTopple = 10f;
        public int ToppledByLevy { get; private set; }
        /// <summary>Men on one ladder at once (each starts when the one above is a third of the way up).</summary>
        public const int ClimbersPerLadder = 2;
        /// <summary>Persians left when they break down the gate.</summary>
        public const int BreachAt = 100;
        /// <summary>The gate is down: they come in through it.</summary>
        public bool Breached { get; private set; }
        /// <summary>Persians who came into the city through the broken gate.</summary>
        public int ThroughGate { get; private set; }
        /// <summary>A ladder carrier who has not reached his place by then plants it where it belongs.</summary>
        public const float CarryTimeout = 32f;
        static readonly float[] SpotZ = { -22f, -16f, -10f, 10f, 16f, 22f }; // six ladders, clear of the bastions by the gate

        public bool Running { get; private set; }
        public bool Won { get; private set; }
        public int Spawned { get; private set; }
        public int Killed { get; private set; }
        public int Inside { get; private set; }
        public int Climbed { get; private set; }
        public int Toppled { get; private set; }
        public int MostInside { get; private set; }
        /// <summary>Persians outside the wall now, and the most there were at once.</summary>
        public int Outside { get; private set; }
        public int MostOutside { get; private set; }
        /// <summary>Most men on one ladder at once, and the most ladders standing at once.</summary>
        public int MostOnLadder { get; private set; }
        public int MostLadders { get; private set; }
        /// <summary>Defenders who went down the ramps to fight, and who dropped off the walkway (should be none).</summary>
        public int WentDown => wentDown.Count;
        public int FellOff { get; private set; }
        readonly HashSet<Fighter> wentDown = new HashSet<Fighter>();
        readonly Dictionary<Fighter, float> lastY = new Dictionary<Fighter, float>();
        /// <summary>Where the defence is (the compass): inside the west wall.</summary>
        public Vector3 Objective => new Vector3(wallX, PassBuilderWalk, 0f);
        /// <summary>The walkway's height (feet on it).</summary>
        public const float PassBuilderWalk = RoadBuilder.WallH + 0.05f;
        /// <summary>The outer face of the west wall (the ladders lean on it) and the walkway's middle.</summary>
        float Outer => wallX - RoadBuilder.WallT * 0.5f;
        static bool OnWall(Fighter f) => f != null && f.transform.position.y > 3f;
        public float WallX => wallX;
        public readonly List<Fighter> Megarians = new List<Fighter>();

        internal enum Step { Carry, Approach, Climb, Over, Inside, Brawl, Field }

        internal class Attacker
        {
            public Fighter F;
            public Step Step;
            public Spot Spot;
            public float T;
            public Transform Carried;
            public float Born;
            public bool In; // (Field) through the gate
        }

        public class Spot
        {
            public float Z;
            public Vector3 Base, Top, Land;
            public Transform Ladder;
            public bool Planted, Coming;
            public float NextClimb, RaiseAt = -1f, PlantedAt;
            internal readonly List<Attacker> Climbers = new List<Attacker>();
            public int OnIt => Climbers.Count;
        }

        public readonly List<Spot> Spots = new List<Spot>();
        readonly List<Attacker> army = new List<Attacker>();
        readonly Dictionary<Fighter, float> deadAt = new Dictionary<Fighter, float>();

        JourneyDirector dir;
        ArenaBootstrap boot;
        Fighter player;
        GameHUD hud;
        float wallX, nextCompany, statusT, defendT;
        int companies;
        GameObject gate;
        Material ladderWood;

        public void Init(JourneyDirector d, ArenaBootstrap b, Fighter p, GameHUD h)
        {
            dir = d; boot = b; player = p; hud = h;
            var megara = Journey.Stops[Journey.SiegeStop];
            wallX = megara.X - megara.HalfLen;
            ladderWood = PS2Materials.Get("ladder_wood", PS2Textures.Wood, new Color(0.62f, 0.48f, 0.3f));
            HumanoidPoser.Lod = true; // a battle of a hundred: the far bodies posed every other frame
            PlanarShadow.Crowd = true;
            Weapon.DeadDropLife = 6f; // the weapons of the fallen go after a while (three hundred would cover the walkway)

            // the gates shut: oak doors across the west gate
            var wood = PS2Materials.Get("gate_oak", PS2Textures.Wood, new Color(0.45f, 0.3f, 0.18f));
            const float gh = RoadBuilder.GateH;
            gate = PS2Spawn.Box(null, "MegaraGate", new Vector3(0.7f, gh, 10.2f), new Vector3(wallX, gh * 0.5f, 0f), wood);
            gate.AddComponent<BoxCollider>();
            foreach (float y in new[] { 1.2f, 3.6f }) PS2Spawn.Box(gate.transform, "Bar", new Vector3(1.1f, 0.4f, 10.4f), new Vector3(0f, y - gh * 0.5f, 0f), wood);

            foreach (float z in SpotZ)
            {
                // the top of the climb on the ladder itself (it rests on the parapet): his hands and feet go on its rungs
                Vector3 bs = new Vector3(Outer - 3.3f, 0.05f, z);
                Vector3 up = (new Vector3(Outer - 0.1f, 6.5f, z) - bs).normalized;
                Spots.Add(new Spot { Z = z, Base = bs, Top = bs + up * (5.15f / up.y), Land = new Vector3(Outer + 1.5f, PassBuilderWalk, z) });
            }

            // nobody of ours outside the walls; the escort and the levy at the west wall
            // the player on the walkway over the gate; half the defenders up on the wall, half below it
            Inward(player, new Vector3(wallX + 0.6f, PassBuilderWalk, 1.5f));
            RoadBuilder.PassRails(player.Controller);
            // two spare ladders lying inside the walls: for whoever fell off the walkway (E: up with it, E: climb)
            foreach (float z in new[] { -13f, 13f })
            {
                var sp = new Spare { Z = z, Base = new Vector3(Inner + 1.5f, 0.05f, z), Land = new Vector3(wallX + 0.6f, PassBuilderWalk, z) };
                sp.Ladder = LadderProp(null);
                Lay(sp);
                spares.Add(sp);
            }
            var posts = new List<Vector3>();
            int all = Levy + boot.Allies.Count;
            for (int i = 0; i < all; i++)
            {
                float z = Mathf.Lerp(-22f, 22f, (i + 0.5f) / all);
                posts.Add(i % 2 == 0 ? new Vector3(wallX + 0.4f, PassBuilderWalk, z)
                                     : new Vector3(wallX + RoadBuilder.WallT * 0.5f + 3.5f + (i % 3) * 1.4f, 0.05f, z));
            }
            int k = 0;
            foreach (var a in boot.Allies)
                if (a != null && a.IsAlive)
                {
                    Inward(a, posts[k]); Post(a, posts[k]); a.NoKnockDown = true; k++;
                    a.Health.SetMax(a.Health.Max * 1.6f, true); // the escort holds the wall: tougher than on the road
                }
            for (int i = 0; i < Levy; i++, k++)
            {
                var f = Megarian(i, posts[k]);
                Post(f, posts[k]);
                f.NoKnockDown = true; // up on the walkway a knock-down would throw him off it
            }
            Running = true;
            nextCompany = Time.time + 2f;
            StartCoroutine(Opening());
            Debug.Log($"[SIEGE] Megara: gates shut at {Journey.Clock(Journey.Hour)}, west wall x={wallX:0}, {Spots.Count} ladder places, defenders {boot.Allies.Count} + {Levy}, army {ArmySize}");
        }

        readonly Dictionary<Fighter, Vector3> postOf = new Dictionary<Fighter, Vector3>();
        void Post(Fighter f, Vector3 at) { postOf[f] = at; }

        static void Inward(Fighter f, Vector3 at)
        {
            if (f == null) return;
            if (f.InActivity) f.StopActivity();
            if (f.Controller != null) f.Controller.enabled = false;
            f.transform.position = at;
            if (f.Controller != null) f.Controller.enabled = true;
        }

        IEnumerator Opening()
        {
            yield return Gladiator.UI.ScreenCard.Interlude("ch_megara", "EL ASEDIO DE MEGARA", "LAS PUERTAS SE CIERRAN. LOS PERSAS SUBEN CON ESCALERAS CONTRA LA MURALLA", 5f);
            hud?.ShowBanner("ASEDIO DE MEGARA", "LAS PUERTAS SE CIERRAN: " + ArmySize + " PERSAS SUBEN POR EL CAMINO CON ESCALERAS", new Color(1f, 0.8f, 0.25f));
            yield return new WaitForSeconds(4f);
            hud?.HideBanner();
            string key = GameInput.UsingGamepad ? "(A)" : InputBindings.Short(GameAction.Interact);
            string[] lines =
            {
                "NISO: ¡ESPARTANOS! LOS PERSAS VIENEN A POR MEGARA. ¡A LA MURALLA OESTE!",
                "ARISTODEMO: QUE NO ENTREN. YO GUARDO LA CARTA EN EL AGORA.",
                "DERRIBA SUS ESCALERAS (" + key + " AL PIE, POR DENTRO) Y ACABA CON LOS QUE SALTEN.",
                "SI ENTRAN " + FallsAt + " A LA VEZ, MEGARA CAE.",
            };
            foreach (var l in lines) { hud?.ShowMessage(l, 3.6f); yield return new WaitForSeconds(3.8f); }
        }

        void OnDestroy()
        {
            HumanoidPoser.Lod = false;
            PlanarShadow.Crowd = false;
            Weapon.DeadDropLife = 0f;
        }

        void Update()
        {
            if (!Running || player == null) { CleanBodies(); return; }
            if (dir.Now != JourneyDirector.Stage.Travel) { Running = false; return; }
            Companies();
            int inside = 0, outside = 0;
            for (int i = army.Count - 1; i >= 0; i--)
            {
                var a = army[i];
                if (a.F == null || !a.F.IsAlive)
                {
                    if (a.F != null) deadAt[a.F] = Time.time;
                    if (a.Spot != null) a.Spot.Climbers.Remove(a);
                    if (a.Carried != null) { a.Spot.Coming = false; Destroy(a.Carried.gameObject); }
                    army.RemoveAt(i);
                    Killed++;
                    continue;
                }
                Drive(a);
                if (a.Step == Step.Inside || a.Step == Step.Field && a.In) inside++; else outside++;
            }
            Inside = inside;
            MostInside = Mathf.Max(MostInside, inside);
            Outside = outside;
            MostOutside = Mathf.Max(MostOutside, outside);
            int standing = 0;
            foreach (var s in Spots) { if (s.Planted) standing++; MostOnLadder = Mathf.Max(MostOnLadder, s.Climbers.Count); }
            MostLadders = Mathf.Max(MostLadders, standing);
            CallUp();
            Ladders();
            Defend();
            Reinforce();
            CleanBodies();
            if ((statusT -= Time.deltaTime) <= 0f)
            {
                statusT = 0.4f;
                int up = 0; foreach (var s in Spots) if (s.Planted) up++;
                hud?.SetStatus(Breached ? $"ASEDIO DE MEGARA   ¡LA PUERTA HA CAIDO!   PERSAS {ArmySize - Killed}/{ArmySize}"
                                        : $"ASEDIO DE MEGARA   PERSAS {ArmySize - Killed}/{ArmySize}   DENTRO {inside}/{FallsAt}   ESCALERAS {up}   PUERTA A {BreachAt}");
            }
            if (!Breached && inside >= FallsAt) { Lose(); return; }
            if (!Breached && ArmySize - Killed <= BreachAt) Breach();
            if (Spawned >= ArmySize && army.Count == 0) Win();
        }

        // ------------------------------------------------------------------ the army comes in companies
        void Companies()
        {
            if (Spawned >= ArmySize || Time.time < nextCompany) return;
            int outsideNow = 0;
            foreach (var a in army) if (a.Step != Step.Inside) outsideNow++;
            if (outsideNow > MaxOutside - CompanySize) return;
            nextCompany = Time.time + (companies < 3 ? 3f : Breached ? 5f : 12f);
            int n = Mathf.Min(CompanySize, ArmySize - Spawned);
            int wave = 1 + companies / 4;
            companies++;
            float x0 = wallX - 72f;
            for (int j = 0; j < n; j++)
            {
                float sx = x0 - (j / 5) * 1.6f + Random.Range(-0.4f, 0.4f);
                Vector3 pos = new Vector3(sx, 0.05f, Journey.CenterZ(sx) + Mathf.Lerp(-8f, 8f, ((j % 5) + 0.5f) / 5f) + Random.Range(-0.6f, 0.6f)); // on the road (it winds out there)
                var f = boot.SpawnPersian(pos, wave, Spawned);
                f.Health.SetMax(f.Health.Max * 0.6f, true); // worn out by the climb in armour: they fall quicker than in the field
                f.transform.rotation = Quaternion.LookRotation(Vector3.right);
                var ai = f.GetComponent<EnemyAI>();
                if (ai != null) { ai.enabled = false; ai.Ignore = dir.Messenger; } // they march and climb on orders; they fight once inside (the men, not the messenger)
                var a = new Attacker { F = f, Step = Breached ? Step.Field : Step.Approach, Born = Time.time };
                // they press past each other (a carrier walled in by the crowd never reached his place)
                if (f.Controller != null)
                    foreach (var o in army) if (o.F != null && o.F.Controller != null) Physics.IgnoreCollision(f.Controller, o.F.Controller, true);
                // the first ones of a company carry a ladder to a place that has none
                if (j < 2 && !Breached) // two ladders a company, till every place has one
                {
                    Spot free = null;
                    foreach (var s in Spots) if (!s.Planted && !s.Coming && s.RaiseAt < 0f) { free = s; break; }
                    if (free != null)
                    {
                        free.Coming = true;
                        a.Step = Step.Carry; a.Spot = free;
                        a.Carried = LadderProp(f.transform);
                        a.Carried.localPosition = new Vector3(0f, 2.15f, -3.3f); // its middle over his head
                        a.Carried.localRotation = Quaternion.Euler(90f, 0f, 0f); // flat over the head, along the march
                    }
                }
                army.Add(a);
                Spawned++;
            }
            Debug.Log($"[SIEGE] company {companies}: {n} men (army sent {Spawned}/{ArmySize})");
        }

        /// <summary>A ladder: two rails and the rungs, 6.6 m (its foot at the origin, along local +y).</summary>
        Transform LadderProp(Transform parent)
        {
            var t = new GameObject("Ladder").transform;
            if (parent != null) t.SetParent(parent, false);
            foreach (float x in new[] { -0.3f, 0.3f }) PS2Spawn.Box(t, "Rail", new Vector3(0.09f, 6.6f, 0.09f), new Vector3(x, 3.3f, 0f), ladderWood);
            for (float y = 0.4f; y < 6.5f; y += 0.45f) PS2Spawn.Box(t, "Rung", new Vector3(0.62f, 0.06f, 0.07f), new Vector3(0f, y, 0f), ladderWood);
            foreach (var r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }

        Quaternion Leaning(Spot s)
        {
            Vector3 up = (new Vector3(Outer - 0.1f, 6.5f, s.Z) - s.Base).normalized; // resting on the parapet
            return Quaternion.LookRotation(Vector3.Cross(up, Vector3.forward), up);
        }

        void Plant(Spot s, Transform ladder)
        {
            if (ladder == null) ladder = LadderProp(null);
            ladder.SetParent(null, true);
            ladder.SetPositionAndRotation(s.Base, Leaning(s));
            s.Ladder = ladder;
            s.Planted = true; s.Coming = false; s.RaiseAt = -1f; s.PlantedAt = Time.time;
            Gladiator.Audio.AudioManager.At3D("ladder", s.Top, 1f); // its head knocks against the parapet
            Debug.Log($"[SIEGE] ladder up at z={s.Z:0}");
            s.NextClimb = Time.time + 0.8f;
        }

        // ------------------------------------------------------------------ one Persian outside the wall
        void Drive(Attacker a)
        {
            var f = a.F;
            Vector3 p = f.transform.position;
            switch (a.Step)
            {
                case Step.Carry:
                {
                    bool late = Time.time - a.Born > CarryTimeout;
                    if (late && f.Controller != null) { f.Controller.enabled = false; f.transform.position = a.Spot.Base + Vector3.left * 0.6f; f.Controller.enabled = true; Debug.Log($"[SIEGE] the ladder for z={a.Spot.Z:0} was late: planted"); }
                    if (late || WalkTo(f, a.Spot.Base + Vector3.left * 0.6f, 1f))
                    {
                        Plant(a.Spot, a.Carried);
                        a.Carried = null;
                        a.Step = Step.Approach;
                        if (Spots.TrueForAll(s => s.Planted || s == a.Spot) || Climbed == 0) hud?.ShowMessage("¡ESCALERAS CONTRA LA MURALLA!", 2.5f);
                    }
                    break;
                }
                case Step.Field:
                {
                    var fai = f.GetComponent<EnemyAI>();
                    bool inCity = p.x > Inner + 0.4f || OnWall(f);
                    if (inCity && !a.In) { a.In = true; ThroughGate++; RoadBuilder.PassRails(f.Controller); if (ThroughGate == 1) Debug.Log("[SIEGE] the first Persian comes in through the broken gate"); }
                    bool brawl = !inCity && PlayerOutside && Flat(player.transform.position - p) < 9f;
                    if (inCity || brawl)
                    {
                        if (fai != null) { fai.Ignore = dir.Messenger; fai.OnlyTarget = brawl ? player : null; if (!fai.enabled) fai.enabled = true; }
                        break;
                    }
                    if (fai != null && fai.enabled) { fai.enabled = false; fai.OnlyTarget = null; f.SetBlock(false); }
                    // through the gate: to its mouth, then in
                    float gz = Mathf.Clamp(p.z, -3.2f, 3.2f);
                    if (p.x < Outer - 2.5f) WalkTo(f, new Vector3(Outer - 1f, 0.05f, gz), 1f);
                    else WalkTo(f, new Vector3(Inner + 3f, 0.05f, gz), 1f);
                    break;
                }
                case Step.Brawl:
                {
                    var bai = f.GetComponent<EnemyAI>();
                    if (!PlayerOutside || Flat(player.transform.position - p) > 14f)
                    {
                        if (bai != null) { bai.enabled = false; bai.OnlyTarget = null; }
                        a.Step = Step.Approach;
                    }
                    break;
                }
                case Step.Approach:
                {
                    if (PlayerOutside && Flat(player.transform.position - p) < 6f)
                    {
                        var bai = f.GetComponent<EnemyAI>();
                        if (bai != null) { bai.OnlyTarget = player; bai.enabled = true; }
                        a.Step = Step.Brawl;
                        break;
                    }
                    if (a.Spot == null || !a.Spot.Planted && !a.Spot.Coming && a.Spot.RaiseAt < 0f) a.Spot = BestSpot(p);
                    var s = a.Spot;
                    if (s == null || !s.Planted)
                    {
                        // no ladder yet: they wait in a crowd out of reach, facing the walls
                        Vector3 wait = new Vector3(Outer - 9f - (army.IndexOf(a) % 4) * 1.3f, 0.05f, (s != null ? s.Z : 0f) + ((army.IndexOf(a) % 5) - 2) * 1.1f);
                        if (WalkTo(f, wait, 0.8f)) f.SetFacing(Vector3.right);
                        break;
                    }
                    // in line at the foot; the first one goes up when the ladder is free
                    int place = 0;
                    foreach (var o in army) if (o != a && o.Spot == s && o.Step == Step.Approach && Flat(o.F.transform.position - s.Base) < Flat(p - s.Base)) place++;
                    Vector3 line = s.Base + new Vector3(-0.9f - place * 1.1f, 0f, ((place % 3) - 1) * 0.7f);
                    bool there = WalkTo(f, line, 1f);
                    break; // the ladder calls the next man up itself (CallUp)
                }
                case Step.Climb:
                {
                    a.T += Time.deltaTime / ClimbTime;
                    f.ClimbAt(a.Spot.Base, a.Spot.Top, a.T);
                    if (a.T >= 1f) { a.Step = Step.Over; a.T = 0f; f.OnLadder = false; }
                    break;
                }
                case Step.Over:
                {
                    a.T += Time.deltaTime / OverTime;
                    float t = Mathf.Clamp01(a.T);
                    Vector3 crest = new Vector3(Outer + 0.3f, 6.6f, a.Spot.Z); // over the parapet onto the walkway
                    Vector3 off = a.Spot.Top + f.LadderOut * Fighter.LadderGap; // where the ladder left him
                    f.transform.position = t < 0.4f ? Vector3.Lerp(off, crest, t / 0.4f) : Vector3.Lerp(crest, a.Spot.Land, (t - 0.4f) / 0.6f);
                    if (a.T >= 1f)
                    {
                        if (f.Controller != null) f.Controller.enabled = true;
                        RoadBuilder.PassRails(f.Controller); // he may jump down into the city
                        a.Spot.Climbers.Remove(a);
                        a.Spot.NextClimb = Time.time + ClimbGap;
                        a.Step = Step.Inside;
                        Climbed++;
                        var ai = f.GetComponent<EnemyAI>();
                        if (ai != null) { ai.Ignore = dir.Messenger; ai.OnlyTarget = null; ai.enabled = true; } // the men on the walls, not the messenger
                        if (Climbed == 1) hud?.ShowMessage("¡HAN SALTADO DENTRO!  ¡A ELLOS!", 2.5f);
                    }
                    break;
                }
            }
        }

        /// <summary>Every standing ladder takes the nearest man waiting at its foot, up to three on it at once
        /// (each starts when the one above him is a third of the way up).</summary>
        void CallUp()
        {
            foreach (var s in Spots)
            {
                if (!s.Planted || Time.time < s.NextClimb || s.Climbers.Count >= ClimbersPerLadder) continue;
                if (s.Climbers.Count > 0) { var last = s.Climbers[s.Climbers.Count - 1]; if (last.Step == Step.Climb && last.T < 0.4f) continue; }
                Attacker next = null; float nd = 4.5f;
                foreach (var a in army)
                {
                    if (a.Step != Step.Approach || a.F == null) continue;
                    float d = Flat(a.F.transform.position - s.Base);
                    if (d < nd) { nd = d; next = a; }
                }
                if (next == null) continue;
                var f = next.F;
                next.Spot = s;
                s.Climbers.Add(next);
                next.Step = Step.Climb; next.T = 0f;
                f.Move(Vector3.zero);
                if (f.Controller != null) f.Controller.enabled = false;
                f.transform.position = s.Base;
                f.SetFacing(Vector3.right);
            }
        }

        Spot BestSpot(Vector3 p)
        {
            Spot best = null; float bd = float.MaxValue;
            foreach (var s in Spots)
            {
                if (!s.Planted && !s.Coming && s.RaiseAt < 0f) continue;
                int queue = 0; foreach (var o in army) if (o.Spot == s && o.Step == Step.Approach) queue++;
                float d = Mathf.Abs(p.z - s.Z) + queue * 2.5f + (s.Planted ? 0f : 6f);
                if (d < bd) { bd = d; best = s; }
            }
            return best;
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        static bool WalkTo(Fighter f, Vector3 at, float pace)
        {
            // far from the walls they keep to the road (it winds; the hills on either side are no way through)
            Vector3 p0 = f.transform.position;
            if (Mathf.Abs(at.x - p0.x) > 6f)
            {
                float ax = p0.x + Mathf.Sign(at.x - p0.x) * 4f;
                float cz = Journey.CenterZ(ax), hw = Journey.HalfWidth(ax) - 2.5f;
                at.z = Mathf.Clamp(at.z, cz - hw, cz + hw);
            }
            Vector3 d = at - f.transform.position; d.y = 0f;
            float m = d.magnitude;
            if (m < 0.6f) { f.Move(Vector3.zero); return true; }
            f.Move(d / m * pace);
            f.SetFacing(d);
            return false;
        }

        // ------------------------------------------------------------------ ladders: down with E, up again later
        void Ladders()
        {
            Spot near = null; float nd = ToppleRange;
            foreach (var s in Spots)
            {
                if (s.Planted)
                {
                    float d = Vector3.Distance(player.transform.position, s.Land); // on the walkway, where it rests
                    if (d < nd) { nd = d; near = s; }
                }
                else if (s.RaiseAt > 0f && Time.time >= s.RaiseAt)
                {
                    // a Persian at the foot raises it again (if any is left outside)
                    bool any = false;
                    foreach (var a in army) if (a.Step == Step.Approach && Flat(a.F.transform.position - s.Base) < 14f) { any = true; break; }
                    if (any) { Plant(s, s.Ladder); hud?.ShowMessage("¡VUELVEN A LEVANTAR LA ESCALERA!", 2f); }
                }
            }
            string key = GameInput.UsingGamepad ? "(A) " : "[" + InputBindings.Short(GameAction.Interact) + "] ";
            bool press = !GameInput.Paused && GameInput.InteractPressed && player.IsAlive && !player.KnockedOut && !climbing;
            string prompt = null;
            if (climbing) { }
            else if (near != null)
            {
                prompt = key + "DERRIBAR LA ESCALERA";
                if (press) Topple(near);
            }
            else
            {
                Vector3 pp = player.transform.position;
                // the spare ladders inside: up against the wall, then up it
                foreach (var sp in spares)
                {
                    if (pp.y > 1.5f) break;
                    if (!sp.Up && Flat(pp - sp.LyingAt) < 2.6f) { prompt = key + "LEVANTAR LA ESCALERA"; if (press) RaiseSpare(sp); break; }
                    if (sp.Up && Flat(pp - sp.Base) < 2f) { prompt = key + "SUBIR POR LA ESCALERA"; if (press) StartCoroutine(PlayerClimb(sp.Base, InnerTop(sp.Z), sp.Land)); break; }
                }
                // outside the wall: a Persian ladder (thrown down: raise it; standing: climb it)
                if (prompt == null && PlayerOutside)
                    foreach (var s in Spots)
                    {
                        if (s.Ladder == null) continue;
                        if (!s.Planted && Flat(pp - s.Base) < 4.5f) { prompt = key + "LEVANTAR LA ESCALERA"; if (press) { Plant(s, s.Ladder); s.NextClimb = Time.time + 3f; } break; }
                        if (s.Planted && s.Climbers.Count == 0 && Flat(pp - s.Base) < 2f) { prompt = key + "SUBIR POR LA ESCALERA"; if (press) { s.NextClimb = Time.time + ClimbTime + 1f; StartCoroutine(PlayerClimb(s.Base, s.Top, s.Land)); } break; }
                    }
            }
            if (hud != null) hud.PromptOverride = prompt;
        }

        // ------------------------------------------------------------------ the player's ladders
        public class Spare
        {
            public float Z;
            public Vector3 Base, Land, LyingAt;
            public Transform Ladder;
            public bool Up;
        }
        public readonly List<Spare> spares = new List<Spare>();
        bool climbing;
        /// <summary>The player is climbing a ladder.</summary>
        public bool PlayerClimbing => climbing;
        /// <summary>The inner face of the west wall.</summary>
        float Inner => wallX + RoadBuilder.WallT * 0.5f;
        bool PlayerOutside => player != null && player.transform.position.x < Outer - 0.3f && player.transform.position.y < 1.5f;
        /// <summary>The top of the climb up a spare ladder against the inner face (on the ladder, as it leans).</summary>
        Vector3 InnerTop(float z)
        {
            Vector3 bs = new Vector3(Inner + 1.5f, 0.05f, z);
            Vector3 up = (new Vector3(Inner + 0.1f, 6.5f, z) - bs).normalized;
            return bs + up * (5.15f / up.y);
        }

        void Lay(Spare sp)
        {
            sp.Up = false;
            sp.LyingAt = new Vector3(Inner + 3.2f, 0.1f, sp.Z);
            // flat on the ground, along the wall
            sp.Ladder.SetPositionAndRotation(sp.LyingAt + Vector3.back * 3.3f, Quaternion.LookRotation(Vector3.up, Vector3.forward));
        }

        /// <summary>A spare ladder up against the inner face of the wall (public for tests).</summary>
        public void RaiseSpare(Spare sp)
        {
            sp.Up = true;
            Vector3 up = (new Vector3(Inner + 0.1f, 6.5f, sp.Z) - sp.Base).normalized;
            sp.Ladder.SetPositionAndRotation(sp.Base, Quaternion.LookRotation(Vector3.Cross(up, Vector3.back), up));
            hud?.ShowMessage("ESCALERA CONTRA LA MURALLA", 1.5f);
        }

        /// <summary>The player up a ladder onto the walkway (public for tests).</summary>
        public IEnumerator PlayerClimb(Vector3 from, Vector3 top, Vector3 land)
        {
            if (climbing) yield break;
            climbing = true;
            var pc = player.Controller;
            player.Move(Vector3.zero);
            if (pc != null) pc.enabled = false;
            Vector3 face = top - from; face.y = 0f;
            if (face.sqrMagnitude > 0.01f) player.SetFacing(face);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 3.2f)
            {
                if (player == null || !player.IsAlive) break;
                player.ClimbAt(from, top, t);
                yield return null;
            }
            Vector3 off = player.transform.position;
            player.OnLadder = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
            {
                player.transform.position = Vector3.Lerp(off, land, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.8f;
                yield return null;
            }
            player.transform.position = land;
            if (pc != null) pc.enabled = true;
            climbing = false;
            Debug.Log("[SIEGE] the player climbed a ladder onto the walkway");
        }

        /// <summary>Tests: what the ladders and the men outside are doing.</summary>
        public string Report()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var s in Spots) sb.Append($"[z{s.Z:0} {(s.Planted ? "up" : s.Coming ? "coming" : s.RaiseAt > 0f ? "down" : "none")} on{s.Climbers.Count} next{Mathf.Max(0f, s.NextClimb - Time.time):0.0} raise{(s.RaiseAt > 0f ? s.RaiseAt - Time.time : -1f):0}] ");
            var steps = new Dictionary<Step, int>();
            int noSpot = 0, atBase = 0;
            foreach (var a in army)
            {
                steps.TryGetValue(a.Step, out int n); steps[a.Step] = n + 1;
                if (a.Step == Step.Approach && a.Spot == null) noSpot++;
                if (a.Step == Step.Approach && a.Spot != null && Flat(a.F.transform.position - a.Spot.Base) < 2f) atBase++;
            }
            foreach (var kv in steps) sb.Append(kv.Key + "=" + kv.Value + " ");
            sb.Append($"noSpot={noSpot} atBase={atBase}");
            Attacker lead = null;
            foreach (var a in army) if (a.Step == Step.Field && a.F != null && (lead == null || a.F.transform.position.x > lead.F.transform.position.x)) lead = a;
            if (lead != null) sb.Append($" field lead at x{lead.F.transform.position.x - wallX:0.0} z{lead.F.transform.position.z:0.0} (wall x0) in {lead.In}");
            int tPl = 0, tDef = 0, tNone = 0, aiOff = 0, near = 0;
            foreach (var a in army)
            {
                if (a.Step != Step.Field || !a.In || a.F == null) continue;
                var ai = a.F.GetComponent<EnemyAI>();
                if (ai == null || !ai.enabled) { aiOff++; continue; }
                if (ai.Target == null) tNone++; else if (ai.Target == player) tPl++; else tDef++;
                if (ai.Target != null && Flat(ai.Target.transform.position - a.F.transform.position) < 3f) near++;
            }
            int dOn = 0, dFoe = 0;
            var defs = new List<Fighter>(Megarians); defs.AddRange(boot.Allies);
            int dAlive = 0, dWall = 0, dKo = 0, dIdle = 0; float dNear = 0f; var wallAt = new System.Text.StringBuilder();
            foreach (var d in defs)
            {
                if (d == null || !d.IsAlive) continue;
                dAlive++; if (OnWall(d)) { dWall++; wallAt.Append($" z{d.transform.position.z:0}{(rampSide.TryGetValue(d, out float rs) ? (rs > 0f ? ">" : "<") : "")}"); } if (d.KnockedOut) dKo++;
                var ai = d.GetComponent<EnemyAI>();
                if (ai != null && ai.enabled) { dOn++; if (ai.Target != null && Flat(ai.Target.transform.position - d.transform.position) < 3f) dFoe++; }
                else if (!OnWall(d)) { dIdle++; dNear += d.transform.position.x - wallX; }
            }
            sb.Append($" | in: target player {tPl} defender {tDef} none {tNone} aioff {aiOff} close {near} | defenders alive {dAlive}/{defs.Count} on wall {dWall} [{wallAt}] ko {dKo} fighting {dOn} close {dFoe} idle below {dIdle} (mean x{(dIdle > 0 ? dNear / dIdle : 0f):0})");
            return sb.ToString();
        }

        /// <summary>Throws the ladder down with whoever is on it (public for tests).</summary>
        public void Topple(Spot s)
        {
            if (!s.Planted) return;
            s.Planted = false;
            s.RaiseAt = Time.time + RaiseAgain;
            Toppled++;
            foreach (var c in s.Climbers.ToArray())
            {
                if (c.F == null) continue;
                c.F.OnLadder = false;
                if (c.F.Controller != null) c.F.Controller.enabled = true;
                c.F.transform.position = s.Base + Vector3.left * 1.2f; // down to the foot of the wall
                c.F.Health.TakeDamage(c.F.Health.Current + 1f); // the fall from the wall
            }
            s.Climbers.Clear();
            if (s.Ladder != null) StartCoroutine(Fall(s.Ladder, s));
            hud?.ShowMessage("¡ESCALERA ABAJO!", 1.6f);
            Debug.Log($"[SIEGE] ladder at z={s.Z:0} thrown down ({Toppled})");
        }

        IEnumerator Fall(Transform ladder, Spot s)
        {
            Quaternion from = ladder.rotation, to = Quaternion.LookRotation(Vector3.up, Vector3.left);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
            {
                if (ladder == null || s.Planted) yield break;
                ladder.rotation = Quaternion.Slerp(from, to, t * t);
                yield return null;
            }
            if (ladder != null && !s.Planted) ladder.rotation = to;
        }

        // ------------------------------------------------------------------ the defenders
        // where each defender off his AI is walking: thought out every 0.3 s, but given to him every frame (a fighter's
        // move lasts one frame: given only on the thinking frames, he took a step every 0.3 s and crawled to the ramps)
        readonly Dictionary<Fighter, Vector3> defMove = new Dictionary<Fighter, Vector3>();
        void Go(Fighter d, Vector3 v) { defMove[d] = v; d.Move(v); }

        void Defend()
        {
            foreach (var kv in defMove)
            {
                var d = kv.Key;
                if (d == null || !d.IsAlive) continue;
                var dai = d.GetComponent<EnemyAI>();
                if (dai != null && dai.enabled) continue;
                d.Move(kv.Value);
            }
            if ((defendT -= Time.deltaTime) > 0f) return;
            defendT = 0.3f;
            defMove.Clear();
            var list = new List<Fighter>(Megarians);
            foreach (var a in boot.Allies) if (a != null) list.Add(a);
            foreach (var d in list)
            {
                if (d == null || !d.IsAlive || d.KnockedOut) continue;
                // he was up on the wall and is on the ground now: by a ramp, or he dropped off
                Vector3 dp = d.transform.position;
                if (dp.y > 4f) lastY[d] = 1f;
                else if (dp.y < 1f && lastY.ContainsKey(d))
                {
                    lastY.Remove(d);
                    float cxm = Journey.Stops[Journey.SiegeStop].X;
                    bool byRamp = false;
                    foreach (float sd in new[] { -1f, 1f })
                        if (Mathf.Abs(dp.z - RoadBuilder.RampFoot(wallX, cxm, sd).z) < 3f) byRamp = true;
                    if (byRamp) wentDown.Add(d);
                    else { FellOff++; Debug.Log($"[SIEGE] {d.DisplayName} left the walkway away from the ramps, now at {dp} (ai {(d.GetComponent<EnemyAI>()?.enabled == true ? "fighting" : "off")})"); }
                }
                var ai = d.GetComponent<EnemyAI>();
                bool wasOnWall = wallLevel.TryGetValue(d, out bool wl) && wl;
                if (wallLevel.ContainsKey(d) && wasOnWall != OnWall(d)) rampSide.Remove(d); // got where he was going
                wallLevel[d] = OnWall(d);
                // the nearest Persian over the wall (one on the same level counts nearer: the walkway is up a ramp)
                Fighter foe = null; float fd = Breached ? 60f : 30f;
                foreach (var a in army)
                {
                    if (!(a.Step == Step.Inside || a.Step == Step.Field && a.In) || a.F == null || !a.F.IsAlive) continue;
                    // his own stretch: on the walkway a few metres either side of his post, below a little more (all of it once the gate is down)
                    if (!Breached && postOf.TryGetValue(d, out var home) && Mathf.Abs(a.F.transform.position.z - home.z) > (home.y > 3f ? 9f : 16f)) continue;
                    float dd = Flat(a.F.transform.position - d.transform.position) + (OnWall(a.F) != OnWall(d) ? 14f : 0f);
                    if (dd < fd) { fd = dd; foe = a.F; }
                }
                if (foe != null)
                {
                    if (!OnWall(foe) && OnWall(d))
                    {
                        // down into the city by the ramp (the rail keeps him from jumping)
                        if (ai != null && ai.enabled) { ai.enabled = false; ai.OnlyTarget = null; }
                        Down(d, foe.transform.position.z);
                        wentDown.Add(d);
                        continue;
                    }
                    if (OnWall(foe) && !OnWall(d))
                    {
                        // up to the walkway first (straight at him would only meet the wall)
                        if (ai != null && ai.enabled) { ai.enabled = false; ai.OnlyTarget = null; }
                        Up(d, foe.transform.position.z);
                        continue;
                    }
                    rampSide.Remove(d);
                    if (ai != null) { ai.OnlyTarget = foe; if (!ai.enabled) ai.enabled = true; }
                    continue;
                }
                if (ai != null && ai.enabled) { ai.enabled = false; ai.OnlyTarget = null; d.SetBlock(false); }
                // nobody to fight: a ladder that has stood a while by his post goes down
                if (OnWall(d) && postOf.TryGetValue(d, out var hp2))
                    foreach (var s in Spots)
                        if (s.Planted && Time.time - s.PlantedAt > DefendersTopple && Mathf.Abs(s.Z - hp2.z) < 5f && Vector3.Distance(d.transform.position, s.Land) < 6f)
                        {
                            Topple(s);
                            ToppledByLevy++;
                            break;
                        }
                if (postOf.TryGetValue(d, out var post))
                {
                    if (post.y > 3f && !OnWall(d)) { Up(d, post.z); continue; }
                    Vector3 to = post - d.transform.position; to.y = 0f;
                    if (to.magnitude > 0.8f) { Go(d, to.normalized * (to.magnitude > 4f ? 1f : 0.6f)); d.SetFacing(to); }
                    else { Go(d, Vector3.zero); d.SetFacing(Vector3.left); }
                }
            }
        }

        // the ramp a defender is on his way to, kept till he gets there (chosen again every 0.3 s from where the nearest
        // Persian stands, a foe in the gate's mouth, z near 0, sent him to one ramp and the other in turn: he paced the
        // walkway and never came down)
        readonly Dictionary<Fighter, float> rampSide = new Dictionary<Fighter, float>();
        readonly Dictionary<Fighter, bool> wallLevel = new Dictionary<Fighter, bool>();

        float RampSide(Fighter d, float z, bool up)
        {
            if (rampSide.TryGetValue(d, out float side)) return side;
            float cx = Journey.Stops[Journey.SiegeStop].X;
            Vector3 p = d.transform.position;
            // the ramp nearer to him, unless the foe is well over on the other side
            float near = Mathf.Abs(p.z - (up ? RoadBuilder.RampFoot(wallX, cx, 1f) : RoadBuilder.RampTop(wallX, cx, 1f)).z)
                       <= Mathf.Abs(p.z - (up ? RoadBuilder.RampFoot(wallX, cx, -1f) : RoadBuilder.RampTop(wallX, cx, -1f)).z) ? 1f : -1f;
            side = Mathf.Abs(z) > 12f && Mathf.Sign(z) != near && Mathf.Abs(p.z) < 6f ? Mathf.Sign(z) : near;
            rampSide[d] = side;
            return side;
        }

        /// <summary>A defender on the walkway goes down by a ramp (the nearer one, or the one towards <paramref name="z"/>).</summary>
        void Down(Fighter d, float z)
        {
            float cx = Journey.Stops[Journey.SiegeStop].X;
            float side = RampSide(d, z, false);
            Vector3 foot = RoadBuilder.RampFoot(wallX, cx, side), top = RoadBuilder.RampTop(wallX, cx, side);
            Vector3 p = d.transform.position;
            bool onRamp = Flat(p - top) < 1.4f || p.y < RoadBuilder.WallH - 0.4f;
            Vector3 goal = onRamp ? foot : top;
            Vector3 to = goal - p; to.y = 0f;
            if (to.magnitude > 0.5f) { Go(d, to.normalized); d.SetFacing(to); }
        }

        /// <summary>A defender below goes up to the walkway by a ramp (the nearer one, or the one towards <paramref name="z"/>).</summary>
        void Up(Fighter d, float z)
        {
            float cx = Journey.Stops[Journey.SiegeStop].X;
            float side = RampSide(d, z, true);
            Vector3 foot = RoadBuilder.RampFoot(wallX, cx, side), top = RoadBuilder.RampTop(wallX, cx, side);
            Vector3 p = d.transform.position;
            bool onRamp = p.y > 0.35f || Flat(p - foot) < 1.4f;
            Vector3 goal = onRamp ? top : foot;
            Vector3 to = goal - p; to.y = 0f;
            if (to.magnitude > 0.5f) { Go(d, to.normalized); d.SetFacing(to); }
        }

        void CleanBodies()
        {
            // the fallen of the siege are carried off after a while (two hundred bodies would choke the frame)
            List<Fighter> gone = null;
            foreach (var kv in deadAt) if (Time.time - kv.Value > 12f) (gone ?? (gone = new List<Fighter>())).Add(kv.Key);
            if (gone == null) return;
            foreach (var f in gone)
            {
                deadAt.Remove(f);
                if (f == null) continue;
                boot.Enemies.Remove(f);
                Destroy(f.gameObject);
            }
        }

        static readonly string[] MegarianNames = { "Teagenes", "Orsipo", "Praxis", "Eupalino", "Alcatoo", "Megareo", "Hiperion", "Clito", "Poliido", "Escirón", "Biante" };

        /// <summary>A hoplite of Megara (gold cloak, spear and aspis) on our side, AI off till there is somebody to fight.</summary>
        Fighter Megarian(int i, Vector3 at)
        {
            string name = i == 0 ? "Niso" : MegarianNames[(i - 1) % MegarianNames.Length];
            var look = Prologue.SpartanLook(name, 7000 + i * 13);
            look.ClothOverride = new Color(0.78f, 0.62f, 0.18f); // Megara's colour: the gold of its banners
            var f = CharacterFactory.Create(name, look, at, Quaternion.LookRotation(Vector3.left), player.TeamId, Prologue.SpartanArmor());
            f.Equip(WeaponFactory.Create(WeaponLibrary.Spear));
            var sh = ShieldLibrary.ById("clipeus");
            if (sh != null) Shield.Attach(f, sh, new Color(0.75f, 0.6f, 0.15f), Prologue.AspisSize);
            var ai = f.gameObject.AddComponent<EnemyAI>();
            ai.Aggression = 0.85f; ai.BlockChance = 0.55f; ai.NoKicks = true; ai.KickChance = 0f;
            ai.enabled = false;
            Megarians.Add(f);
            return f;
        }

        /// <summary>When the gate falls the city's own guard comes down the main street to meet them.</summary>
        public const int Guard = 12;
        public int GuardCame { get; private set; }

        /// <summary>A place in the main street, <paramref name="i"/> in a column four abreast (nearer the gate if a house is in the way).</summary>
        Vector3 Street(int i)
        {
            Vector3 at = new Vector3(wallX + 24f + (i / 4) * 1.6f, 0.05f, -3f + (i % 4) * 2f);
            for (int t = 0; t < 8 && Physics.CheckCapsule(at + Vector3.up * 0.5f, at + Vector3.up * 1.5f, 0.35f, Ragdoll.WorldMask, QueryTriggerInteraction.Ignore); t++) at.x -= 2f;
            return at;
        }

        // ------------------------------------------------------------------ fresh men from the city
        /// <summary>Every so often the city sends men down the main street to fill the posts of the fallen.</summary>
        public const float ReinforceEvery = 5f;
        public const int ReinforceBatch = 4;
        public int Reinforced { get; private set; }
        readonly List<Vector3> freePosts = new List<Vector3>();
        float nextReinforce, nextReinforceMsg;

        void Reinforce()
        {
            // the fallen: their posts are free, their bodies carried off after a while
            for (int i = Megarians.Count - 1; i >= 0; i--)
            {
                var m = Megarians[i];
                if (m == null) { Megarians.RemoveAt(i); continue; }
                if (m.IsAlive) continue;
                if (postOf.TryGetValue(m, out var p)) { freePosts.Add(p); postOf.Remove(m); }
                Megarians.RemoveAt(i);
                defMove.Remove(m); rampSide.Remove(m); wallLevel.Remove(m); lastY.Remove(m);
                deadAt[m] = Time.time;
            }
            foreach (var a in boot.Allies)
                if (a != null && !a.IsAlive && postOf.TryGetValue(a, out var p)) { freePosts.Add(p); postOf.Remove(a); }
            if (freePosts.Count == 0 || Time.time < nextReinforce) return;
            nextReinforce = Time.time + ReinforceEvery;
            int n = Mathf.Min(ReinforceBatch, freePosts.Count);
            for (int i = 0; i < n; i++)
            {
                // the wall's posts first: the walkway is where the ladders come
                int pick = 0;
                for (int j = 1; j < freePosts.Count; j++) if (freePosts[j].y > freePosts[pick].y) pick = j;
                Vector3 post = freePosts[pick];
                freePosts.RemoveAt(pick);
                var f = Megarian(Levy + Guard + Reinforced, Street(i));
                Post(f, post);
                f.NoKnockDown = true;
                Reinforced++;
            }
            if (Time.time >= nextReinforceMsg)
            {
                nextReinforceMsg = Time.time + 25f;
                hud?.ShowMessage("¡REFUERZOS! HOPLITAS DE MEGARA SALEN DE LA CIUDAD A OCUPAR LOS PUESTOS DE LOS CAIDOS", 3f);
            }
            Debug.Log($"[SIEGE] reinforcements: {n} Megarians come down the main street ({Reinforced} so far, {freePosts.Count} posts still empty)");
        }

        IEnumerator CityGuard()
        {
            yield return new WaitForSeconds(6f);
            for (int i = 0; i < Guard; i++)
            {
                if (!Running) yield break;
                Vector3 at = Street(i);
                var f = Megarian(Levy + i, at);
                f.DisplayName = "Guardia de Megara";
                GuardCame++;
            }
            hud?.ShowMessage("¡LA GUARDIA DE MEGARA BAJA POR LA CALLE MAYOR!", 3f);
            Debug.Log($"[SIEGE] the city guard comes down to the gate: {Guard} hoplites");
        }

        // ------------------------------------------------------------------ the gate goes down
        /// <summary>Only <see cref="BreachAt"/> left: they break the gate and come in through it (public for tests).</summary>
        public void Breach()
        {
            if (Breached) return;
            Breached = true;
            foreach (var a in army)
            {
                if (a.Step != Step.Approach && a.Step != Step.Carry && a.Step != Step.Brawl) continue; // the climbers go on up
                if (a.Carried != null) { if (a.Spot != null) a.Spot.Coming = false; Destroy(a.Carried.gameObject); a.Carried = null; }
                a.Spot = null;
                a.Step = Step.Field;
                RoadBuilder.PassRails(a.F.Controller);
            }
            if (gate != null) StartCoroutine(GateFalls(gate));
            StartCoroutine(CityGuard());
            hud?.ShowBanner("¡DERRIBAN LA PUERTA!", "QUEDAN " + (ArmySize - Killed) + " PERSAS: ENTRAN POR LA PUERTA.  ¡SAL A POR ELLOS!", new Color(1f, 0.55f, 0.2f));
            StartCoroutine(HideBannerSoon());
            Debug.Log($"[SIEGE] the gate goes down: {ArmySize - Killed} Persians left, {army.Count} in the field");
        }

        IEnumerator HideBannerSoon() { yield return new WaitForSeconds(3.5f); hud?.HideBanner(); }

        /// <summary>The oak doors fall in, flat on the ground inside the gate.</summary>
        IEnumerator GateFalls(GameObject g)
        {
            Gladiator.Audio.AudioManager.Flat2D("gate_crash", 1f);
            foreach (var c in g.GetComponentsInChildren<Collider>()) c.enabled = false;
            const float gh = RoadBuilder.GateH;
            Vector3 pivot = new Vector3(wallX + 0.35f, 0f, 0f);
            Vector3 off0 = new Vector3(-0.35f, gh * 0.5f, 0f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
            {
                if (g == null) yield break;
                float ang = 88f * t * t;
                var r = Quaternion.Euler(0f, 0f, -ang);
                g.transform.SetPositionAndRotation(pivot + r * off0, r);
                yield return null;
            }
            if (g == null) yield break;
            var rf = Quaternion.Euler(0f, 0f, -88f);
            g.transform.SetPositionAndRotation(pivot + rf * off0 - Vector3.up * 0.5f, rf); // flat in the dust: walked over
        }

        // ------------------------------------------------------------------ the end
        void Lose()
        {
            Running = false;
            if (hud != null) hud.PromptOverride = null;
            Debug.Log($"[SIEGE] Megara falls: {Inside} Persians inside, {Killed} down of {Spawned} sent");
            dir.Fail("¡MEGARA HA CAIDO!", "LOS PERSAS HAN TOMADO LA CIUDAD");
        }

        void Win()
        {
            Running = false;
            Won = true;
            Journey.SiegeWon = true;
            Gladiator.Progression.Experience.Gain(250, "el asedio de Megara");
            if (hud != null) hud.PromptOverride = null;
            if (gate != null) Destroy(gate);
            foreach (var s in Spots) if (s.Ladder != null) Destroy(s.Ladder.gameObject, 2f);
            foreach (var f in Fighter.All) if (f != null && f.IsAlive && f.TeamId == player.TeamId) f.Health.Heal(f.Health.Max);
            foreach (var m in Megarians) { if (m == null) continue; var ai = m.GetComponent<EnemyAI>(); if (ai != null) ai.enabled = false; }
            foreach (var a in boot.Allies) if (a != null) { a.NoKnockDown = false; if (a.IsAlive) a.Health.SetMax(a.Health.Max / 1.6f, true); } // the road again: as before
            Corinth.Kit.AddDenarii(100);
            StartCoroutine(Victory());
            Debug.Log($"[SIEGE] Megara holds: {Killed} Persians down, {Climbed} got over the wall, {Toppled} ladders thrown down, most inside at once {MostInside}");
        }

        IEnumerator Victory()
        {
            hud?.ShowBanner("¡MEGARA RESISTE!", "LOS PERSAS SE RETIRAN.  LOS MEGARENSES OS DAN 100 DRACMAS", new Color(1f, 0.8f, 0.25f));
            yield return new WaitForSeconds(4.5f);
            hud?.HideBanner();
            hud?.ShowMessage("NISO: MEGARA NO OLVIDARA A LOS ESPARTANOS. ¡ID CON LOS DIOSES!", 3.6f);
            yield return new WaitForSeconds(3.8f);
            hud?.ShowMessage("ARISTODEMO: EL CAMINO AL ISTMO ESTA LIBRE. ¡EN MARCHA, HOPLITAS!", 3.6f);
            var net = Gladiator.Net.NetSession.Instance;
            if ((net == null || !net.InGame) && !Corinth.SkipStay && !Corinth.Visited.Contains(GreekCity.Megara))
            {
                yield return new WaitForSeconds(3.8f);
                hud?.ShowMessage("NISO: ¡ENTRAD EN MEGARA, ESPARTANOS! LA CIUDAD OS ABRE SUS PUERTAS.", 4f);
                yield return OfferCity();
            }
        }

        /// <summary>While the hoplites are by Megara: E goes into the city (a living town: shops, taverns, its people).</summary>
        IEnumerator OfferCity()
        {
            var stop = Journey.Stops[Journey.SiegeStop];
            string key = GameInput.UsingGamepad ? "(A) " : "[E] ";
            string line = key + "ENTRAR EN MEGARA   (TIENDAS, TABERNAS Y VECINOS QUE NECESITAN AYUDA)";
            for (float t = 0f; t < 240f && Journey.Active; t += Time.deltaTime)
            {
                bool by = player != null && player.IsAlive && Mathf.Abs(player.transform.position.x - stop.X) < stop.HalfLen + 12f;
                if (hud != null)
                {
                    if (by && string.IsNullOrEmpty(hud.PromptOverride)) hud.PromptOverride = line;
                    else if (!by && hud.PromptOverride == line) hud.PromptOverride = null;
                }
                if (by && t > 0.5f && GameInput.InteractPressed && !GameInput.Paused)
                {
                    if (hud != null) hud.PromptOverride = null;
                    Debug.Log("[SIEGE] into the city of Megara");
                    Corinth.Enter(GreekCity.Megara);
                    yield break;
                }
                yield return null;
            }
            if (hud != null && hud.PromptOverride == line) hud.PromptOverride = null;
        }
    }
}
