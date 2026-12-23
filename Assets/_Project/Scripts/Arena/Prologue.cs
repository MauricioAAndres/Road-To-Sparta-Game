using System.Collections;
using System.Collections.Generic;
using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.PS2Style;
using Gladiator.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gladiator.Arena
{
    /// <summary>
    /// The campaign's prologue: Thermopylae, 480 BC. The arena scene builds the narrow pass between the cliffs and the
    /// sea instead of the arena, the player stands in the Spartan line with a handful of hoplites, and three waves of
    /// Persians come up the pass (the arena's wave mode: online co-op works as it does in the arena). When the last
    /// wave breaks, Leonidas calls the player to the camp, gives him a letter for Sparta and sends him west along the
    /// coast road, where the prologue ends.
    /// </summary>
    public static class Prologue
    {
        /// <summary>The prologue is on (offline: chosen in the menu; online: the host's arena mode).</summary>
        public static bool Active;
        /// <summary>The letter from Leonidas is in the player's hands.</summary>
        public static bool HasLetter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Active = false; HasLetter = false; Waiting.Clear(); Rows.Clear(); LeftInHost = 0; }

        /// <summary>
        /// One long battle, not waves: the host keeps <see cref="ReserveRows"/> rows of <see cref="RowSize"/> standing in
        /// its front and sends one row after another up the pass, refilling the reserve from the army behind, until
        /// <see cref="StreamTotal"/> men have come out (times the co-op scale). The arena's wave counter sees a single wave.
        /// </summary>
        public static readonly int[] Waves = { 16 };
        public const int RowSize = 4, ReserveRows = 4, StreamTotal = 600;
        /// <summary>Persians fighting at the line at once: from the first to the last of the battle (times the co-op scale).</summary>
        public const int AtLineFirst = 36, AtLineLast = 44; // (more ran the battle at 30 fps)
        /// <summary>The Persians standing in the host's front, waiting to be sent against the line.</summary>
        public static readonly List<Fighter> Waiting = new List<Fighter>();
        /// <summary>The same men by rows, the front row (the next one sent) first.</summary>
        public static readonly List<List<Fighter>> Rows = new List<List<Fighter>>();
        public const float RowGap = 1.15f, RowStep = 1.4f;
        /// <summary>Men of the army still to come out (not yet in the reserve rows); the battle cannot end before 0.</summary>
        public static int LeftInHost;
        public static int StreamTotalNow(float waveScale) => Mathf.RoundToInt(StreamTotal * Mathf.Max(1f, waveScale));
        /// <summary>Where reserve row <paramref name="r"/> stands (0: the front one, the next sent).</summary>
        public static float RowX(int r) => HostFront - 1.2f - (ReserveRows - 1 - r) * RowStep;
        /// <summary>(Kept for the arena manager: with one wave there is no pause.)</summary>
        public const float WavePause = 15f;
        /// <summary>The arrows: the first volley this long after the battle starts, then every <see cref="VolleyEvery"/> s.</summary>
        public const float FirstVolley = 55f, VolleyEvery = 60f;

        // the pass: runs along x, the cliffs to the north (+z), the sea to the south (-z). Three ranks of fifteen
        // shields close it from the cliff to the sea.
        public const float HalfWidth = 9.2f, WestEnd = -62f, EastEnd = 84f;
        public const float WallX = 1.5f;
        /// <summary>The edge of the sea cliff on the south side (the road is open down to it).</summary>
        public const float CliffZ = -9.6f;
        /// <summary>A Persian lower than this went over the cliff.</summary>
        public const float FallenY = -2.5f;
        /// <summary>The front of the Persian host: the army stands east of it, the companies come out of it.</summary>
        public const float HostFront = 50f; // room before it: the line can push well forward
        public static readonly Vector3 PlayerStart = new Vector3(LineFrontX, 0.05f, 0f);
        public static readonly Vector3 LeonidasSpot = new Vector3(-14f, 0.05f, 2.4f);
        public static readonly Vector3 ExitSpot = new Vector3(-56f, 0.05f, -1f);

        // the Spartan line: five ranks of fifteen across the pass, the player in the middle of the front rank; the
        // first three strike (the spears of the second and third over the shoulders), the last two cover and push
        public const int LineRanks = 5, LineFiles = 15, CentreFile = 7, StrikingRanks = 3;
        public const float LineSpacing = 1.24f, LineFrontX = 10.5f; // fifteen files close the pass from the rocks to the cliff
        public static Vector3 LineSlot(int rank, int file) => new Vector3(LineFrontX - rank * Phalanx.RankGap, 0.05f, (file - CentreFile) * LineSpacing);
        /// <summary>The front-rank files the players take (online, in the order they join): the middle first.</summary>
        public static readonly int[] PlayerFiles = { 7, 6, 8, 5, 9, 4, 10, 3 };
        public static Vector3 PlayerSpot(int slot) => LineSlot(0, PlayerFiles[Mathf.Clamp(slot, 0, PlayerFiles.Length - 1)]);

        /// <summary>Starts the prologue offline: the arena scene in wave mode, with the pass.</summary>
        public static void StartOffline()
        {
            Active = true;
            Chapter1.Active = false; Thebes.Active = false; Chapter3.Active = false;
            Journey.Active = false;
            HasLetter = false;
            var gm = GameManager.Ensure();
            gm.DayCycle.GoToArena(Progression.EncounterType.Waves);
        }

        /// <summary>A Spartan's body: bronze helmet with a crest, greaves, a red cloak-tunic.</summary>
        public static CharacterAppearance SpartanLook(string name, int seed)
        {
            var a = CharacterAppearance.Random(new System.Random(seed), false);
            a.Name = name;
            a.Femininity = 0f;
            a.Outfit = 1; a.Shirt = 1; a.Pants = 0;
            a.ClothOverride = new Color(0.6f, 0.08f, 0.06f);
            a.CrestOverride = new Color(0.75f, 0.1f, 0.08f);
            a.Helmet = true;
            a.Cape = 1;
            a.Beard = 2 + (seed & 1);
            a.Muscle = Mathf.Max(a.Muscle, 0.65f);
            a.SkinTone = Mathf.Clamp(a.SkinTone, 1, 4);
            return a;
        }

        /// <summary>The hoplite's aspis is big: the round shield drawn this much larger than the arena's clipeus.</summary>
        public const float AspisSize = 1.5f;

        public static ArmorSet SpartanArmor() => ArmorSet.FromIds(new[] { "galea_bronce", "grebas" });

        static readonly Color[] PersianRobes =
        {
            // violet, sky blue, blue, pink: no yellow or red (the Greeks wear those, in the siege the Megarians gold)
            new Color(0.42f, 0.18f, 0.5f), new Color(0.35f, 0.62f, 0.82f), new Color(0.15f, 0.3f, 0.62f), new Color(0.85f, 0.42f, 0.62f),
        };

        /// <summary>A Persian soldier: a long coloured robe, trousers, bare head (the tiara is cloth), no metal.</summary>
        public static CharacterAppearance PersianLook(string name, int seed)
        {
            var a = CharacterAppearance.Random(new System.Random(seed), false);
            a.Name = name;
            a.Femininity = 0f;
            a.Outfit = 2; a.Shirt = 3; a.Pants = 2; a.Shoes = 0;
            a.ClothOverride = PersianRobes[seed & 3];
            a.Helmet = false;
            a.Beard = 2 + (seed % 2);
            a.HairColor = 1;
            a.SkinTone = Mathf.Clamp(a.SkinTone + 1, 2, 6);
            return a;
        }
    }

    /// <summary>Builds the pass of Thermopylae: road, cliffs, the sea, the Phocian wall, the Spartan camp, the Persian host
    /// waiting in the haze, and the invisible edges that keep everybody on the road.</summary>
    public static class PassBuilder
    {
        /// <summary>The invisible rail at the edge of the sea cliff (the Persians are let through it: they can fall).</summary>
        public static Collider EdgeWall;
        static readonly Color AmbientSky = new Color(0.5f, 0.5f, 0.56f);
        static readonly Color AmbientGround = new Color(0.32f, 0.26f, 0.2f);

        public static void Build(Transform parent)
        {
            var root = new GameObject("Thermopylae").transform;
            root.SetParent(parent, false);
            var cols = new GameObject("Colliders").transform;
            cols.SetParent(root, false);
            var rng = new System.Random(480);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            Material ground = PS2Materials.Get("pass_ground", PS2Textures.Sand, new Color(0.78f, 0.7f, 0.56f));
            Material road = PS2Materials.Get("pass_road", PS2Textures.Sand, new Color(0.6f, 0.52f, 0.42f));
            Material rock = PS2Materials.Get("pass_rock", PS2Textures.Sand, new Color(0.58f, 0.55f, 0.52f)); // rough, not brick
            Material rockDark = PS2Materials.Get("pass_rock_dark", PS2Textures.Sand, new Color(0.42f, 0.4f, 0.38f));
            Material wallStone = PS2Materials.Get("pass_wall", PS2Textures.Sand, new Color(0.7f, 0.66f, 0.6f));
            Material tent = PS2Materials.Get("pass_tent", PS2Textures.Cloth, new Color(0.82f, 0.76f, 0.62f));
            Material tentRed = PS2Materials.Get("pass_tent_red", PS2Textures.Cloth, new Color(0.6f, 0.1f, 0.08f));
            Material wood = PS2Materials.Get("wood", PS2Textures.Wood, Color.white);
            Material shrub = PS2Materials.Get("pass_shrub", PS2Textures.Cloth, new Color(0.3f, 0.38f, 0.22f));
            Material ember = PS2Materials.Flat(new Color(1f, 0.55f, 0.12f), 0.3f);

            float len = Prologue.EastEnd - Prologue.WestEnd, midX = (Prologue.EastEnd + Prologue.WestEnd) * 0.5f;
            // ---- the ground, a beaten road down the middle; to the south it ends at the edge of the sea cliff
            float north = Prologue.HalfWidth + 15f, south = Prologue.CliffZ;
            PS2Spawn.Box(root, "Ground", new Vector3(len + 40f, 0.2f, north - south), new Vector3(midX, -0.1f, (north + south) * 0.5f), ground, null, 0.25f);
            PS2Spawn.BoxCollider(cols, new Vector3(midX, -0.1f, (north + south) * 0.5f), new Vector3(len + 40f, 0.2f, north - south));
            PS2Spawn.Box(root, "Road", new Vector3(len, 0.02f, 4.2f), new Vector3(midX, 0.01f, -0.5f), road, null, 0.35f);
            // dry grass and stones thin out towards the edge
            for (int i = 0; i < 40; i++)
            {
                float x = R(Prologue.WestEnd, Prologue.EastEnd), z = R(south + 0.6f, -Prologue.HalfWidth + 1f), s = R(0.3f, 0.8f);
                PS2Spawn.Box(root, "EdgeStone", new Vector3(s * 1.3f, s * 0.5f, s), new Vector3(x, s * 0.15f, z), rockDark, Quaternion.Euler(R(-10f, 10f), R(0f, 360f), R(-10f, 10f)));
            }

            // ---- the sea cliff to the south: a sheer drop to the water, rocks in the surf below
            const float seaY = -7f;
            var sea = PS2Spawn.Box(root, "Sea", new Vector3(len + 260f, 0.1f, 200f), new Vector3(midX, seaY, south - 100f), SeaMaterial(), null, 0f);
            sea.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            PS2Spawn.BoxCollider(cols, new Vector3(midX, seaY - 1.6f, south - 40f), new Vector3(len + 260f, 0.4f, 80f)); // the sea bed: whoever falls sinks there
            for (float x = Prologue.WestEnd - 20f; x < Prologue.EastEnd + 40f; x += R(2.5f, 4.5f))
            {
                // the face of the cliff: its top stays just under the edge of the road
                float d = R(1.5f, 3.5f), h = -seaY + R(0.2f, 0.8f);
                PS2Spawn.Box(root, "SeaCliff", new Vector3(R(3f, 5.5f), h, d), new Vector3(x, seaY + h * 0.5f - 1.0f, south - d * 0.5f - R(0f, 0.8f)),
                    rng.NextDouble() < 0.5 ? rock : rockDark, Quaternion.Euler(R(-2f, 2f), R(-8f, 8f), R(-2f, 2f)), 0.2f);
            }
            for (int i = 0; i < 30; i++)
            {
                float x = R(Prologue.WestEnd - 10f, Prologue.EastEnd + 20f), z = south - R(4f, 16f), s = R(0.8f, 2.4f);
                PS2Spawn.Box(root, "SurfRock", new Vector3(s * 1.4f, s, s), new Vector3(x, seaY + s * 0.3f, z), rockDark, Quaternion.Euler(R(-20f, 20f), R(0f, 360f), R(-20f, 20f)));
            }
            // the Persian fleet in the bay below
            for (int i = 0; i < 6; i++)
                ModelProps.Spawn(root, "trireme", new Vector3(R(Prologue.WestEnd, Prologue.EastEnd + 40f), seaY - 0.5f, south - R(28f, 75f)), R(5.5f, 7f), R(-30f, 30f) + 90f, null, false);
            // the edge stops the Spartans (and the players), not the Persians: whoever is pushed over falls into the sea
            EdgeWall = PS2Spawn.BoxCollider(cols, new Vector3(midX, 1.5f, south + 0.45f), new Vector3(len + 40f, 3f, 0.3f));

            // ---- the cliffs to the north: a jumble of tall rocks rising to the mountain
            for (float x = Prologue.WestEnd - 10f; x < Prologue.EastEnd + 30f; x += R(3f, 5.5f))
            {
                float h = R(9f, 22f), w = R(4f, 8f), d = R(5f, 9f);
                PS2Spawn.Box(root, "Cliff", new Vector3(w, h, d), new Vector3(x, h * 0.5f - 0.5f, Prologue.HalfWidth + d * 0.5f + R(-0.6f, 0.8f)), rng.NextDouble() < 0.5 ? rock : rockDark,
                    Quaternion.Euler(R(-4f, 4f), R(-12f, 12f), R(-4f, 4f)), 0.2f);
                bool battleGround = x > -3f && x < Prologue.HostFront + 2f; // the line needs the whole width there
                bool byLeonidas = Mathf.Abs(x - Prologue.LeonidasSpot.x) < 7f;
                if (rng.NextDouble() < 0.55 && !battleGround && !byLeonidas)
                {
                    float s = R(0.8f, 2f);
                    Vector3 bp = new Vector3(x + R(-1.5f, 1.5f), s * 0.45f, Prologue.HalfWidth - R(0.2f, 1.2f));
                    var brot = Quaternion.Euler(R(-10f, 10f), R(0f, 360f), R(-10f, 10f));
                    if (ModelProps.Spawn(root, "boulder_rock", new Vector3(bp.x, -0.1f, bp.z), s * 1.1f, brot.eulerAngles.y) == null)
                        PS2Spawn.Box(root, "Boulder", new Vector3(s * 1.3f, s, s * 1.1f), bp, rock, brot);
                    PS2Spawn.BoxCollider(cols, new Vector3(x, 0.8f, Prologue.HalfWidth - 0.6f), new Vector3(s * 1.2f, 1.6f, s));
                }
                if (rng.NextDouble() < 0.4)
                {
                    Vector3 ssz = new Vector3(R(0.8f, 1.6f), R(0.5f, 0.9f), R(0.8f, 1.4f)), sp = new Vector3(x + R(-2f, 2f), 0.3f, Prologue.HalfWidth - R(0f, 1.5f));
                    if (ModelProps.Spawn(root, "greek_bush", new Vector3(sp.x, 0f, sp.z), ssz.y * 1.3f, R(0f, 360f), null, false) == null)
                        PS2Spawn.Box(root, "Shrub", ssz, sp, shrub);
                }
            }
            PS2Spawn.BoxCollider(cols, new Vector3(midX, 4f, Prologue.HalfWidth + 0.3f), new Vector3(len + 60f, 8f, 0.6f));
            // the ends of the road: the Persian host to the east, the long coast road to the west
            float spanZ = Prologue.HalfWidth + 2f - Prologue.CliffZ, midZ = (Prologue.HalfWidth + 2f + Prologue.CliffZ) * 0.5f;
            PS2Spawn.BoxCollider(cols, new Vector3(Prologue.EastEnd, 2f, midZ), new Vector3(0.6f, 4f, spanZ));
            PS2Spawn.BoxCollider(cols, new Vector3(Prologue.WestEnd - 4f, 2f, midZ), new Vector3(0.6f, 4f, spanZ));
            // the front of the host: nobody walks into the Persian army (its companies come out on this side of it)
            PS2Spawn.BoxCollider(cols, new Vector3(Prologue.HostFront + 0.4f, 2f, midZ), new Vector3(0.6f, 4f, spanZ));

            // ---- the Phocian wall: dry stone across the pass, a gap in the middle where the phalanx stands
            for (int side = -1; side <= 1; side += 2)
            {
                float z0 = side * 2.6f, z1 = side < 0 ? Prologue.CliffZ + 0.2f : Prologue.HalfWidth + 0.5f;
                float zc = (z0 + z1) * 0.5f, zl = Mathf.Abs(z1 - z0);
                PS2Spawn.Box(root, "PhocianWall", new Vector3(1.4f, 2.1f, zl), new Vector3(Prologue.WallX, 1.05f, zc), wallStone, null, 0.4f);
                PS2Spawn.BoxCollider(cols, new Vector3(Prologue.WallX, 1.05f, zc), new Vector3(1.4f, 2.1f, zl));
                for (float z = Mathf.Min(z0, z1) + 0.4f; z < Mathf.Max(z0, z1); z += 0.9f)
                    PS2Spawn.Box(root, "WallTop", new Vector3(1.5f, 0.25f, 0.8f), new Vector3(Prologue.WallX + R(-0.05f, 0.05f), 2.2f, z), rockDark, Quaternion.Euler(0, R(-6f, 6f), 0));
            }

            // ---- the camp behind the wall: tents, a fire, spears stacked, Leonidas' red tent
            Vector3[] tents = { new Vector3(-10f, 0, 4.1f), new Vector3(-18f, 0, 4.2f), new Vector3(-26f, 0, 3.9f), new Vector3(-13f, 0, -4.4f), new Vector3(-21f, 0, -4.5f), new Vector3(-30f, 0, -4.2f) };
            for (int i = 0; i < tents.Length; i++) Tent(root, cols, tents[i], i == 0 ? tentRed : tent, wood, R(-8f, 8f));
            Vector3 fire = new Vector3(-17f, 0, -0.4f);
            bool fireModel = ModelProps.Spawn(root, "campfire", fire, 0.8f, 20f) != null;
            for (int k = 0; k < 7 && !fireModel; k++)
            {
                float a = k / 7f * Mathf.PI * 2f;
                PS2Spawn.Box(root, "FireStone", new Vector3(0.35f, 0.22f, 0.3f), fire + new Vector3(Mathf.Cos(a) * 0.7f, 0.11f, Mathf.Sin(a) * 0.7f), rockDark, Quaternion.Euler(0, a * Mathf.Rad2Deg, 0));
            }
            if (!fireModel) PS2Spawn.Box(root, "Embers", new Vector3(0.8f, 0.1f, 0.8f), fire + Vector3.up * 0.06f, ember);
            var fl = new GameObject("CampFire").AddComponent<Light>();
            fl.transform.SetParent(root, false);
            fl.transform.position = fire + Vector3.up * 1f;
            fl.type = LightType.Point; fl.range = 7f; fl.intensity = 1.2f; fl.color = new Color(1f, 0.62f, 0.3f); fl.shadows = LightShadows.None;
            // the camp's gear (the generated models): spear racks, supplies, jars, braziers before Leonidas' tent
            bool racks = ModelProps.Spawn(root, "weapon_rack", new Vector3(-8f, 0f, -3.5f), 1.9f, 90f) != null;
            if (racks)
            {
                PS2Spawn.BoxCollider(cols, new Vector3(-8f, 0.9f, -3.5f), new Vector3(1.2f, 1.8f, 1.2f));
                ModelProps.Spawn(root, "weapon_rack", new Vector3(-24f, 0f, 1.9f), 1.9f, -90f);
                PS2Spawn.BoxCollider(cols, new Vector3(-24f, 0.9f, 1.9f), new Vector3(1.2f, 1.8f, 1.2f));
            }
            if (ModelProps.Spawn(root, "crates_sacks", new Vector3(-27.5f, 0f, -2.2f), 1.2f, 15f) != null)
                PS2Spawn.BoxCollider(cols, new Vector3(-27.5f, 0.55f, -2.2f), new Vector3(1.4f, 1.1f, 1.4f));
            foreach (var jar in new[] { new Vector3(-15.2f, 0f, -2.1f), new Vector3(-15.8f, 0f, -2.5f), new Vector3(-20.5f, 0f, 2.1f) })
                ModelProps.Spawn(root, "greek_amphora", jar, 0.75f, R(0f, 360f), null, false);
            foreach (float bx in new[] { -8.2f, -11.8f })
                if (ModelProps.Spawn(root, "bronze_brazier", new Vector3(bx, 0f, 2f), 1.5f, R(0f, 360f)) != null)
                    PS2Spawn.BoxCollider(cols, new Vector3(bx, 0.75f, 2f), new Vector3(0.5f, 1.5f, 0.5f));
            for (int k = 0; k < 6 && !racks; k++)
                PS2Spawn.Box(root, "StackedSpear", new Vector3(0.05f, 2.6f, 0.05f), new Vector3(-8f, 1.25f, -3.5f) + new Vector3(Mathf.Cos(k) * 0.25f, 0, Mathf.Sin(k) * 0.25f), wood, Quaternion.Euler(Mathf.Cos(k) * 8f, 0, Mathf.Sin(k) * 8f));

            // ---- the way west: two stones and a pole with a red rag mark the coast road out of the pass
            Vector3 ex = Prologue.ExitSpot;
            PS2Spawn.Box(root, "MilestoneA", new Vector3(0.6f, 1.4f, 0.6f), ex + new Vector3(0, 0.7f, 3.2f), wallStone);
            PS2Spawn.Box(root, "MilestoneB", new Vector3(0.6f, 1.4f, 0.6f), ex + new Vector3(0, 0.7f, -3.2f), wallStone);
            PS2Spawn.Box(root, "ExitPole", new Vector3(0.1f, 3.2f, 0.1f), ex + new Vector3(0.5f, 1.6f, 3.2f), wood);
            PS2Spawn.Box(root, "ExitRag", new Vector3(0.05f, 0.6f, 0.8f), ex + new Vector3(0.55f, 2.8f, 3.6f), tentRed);

            // ---- the Persian host waiting in the haze to the east (one mesh: a few hundred figures)
            Host(root, rng);

            LowPolyMesh.BakeAmbient(root.gameObject, AmbientSky, AmbientGround);
        }

        static Material SeaMaterial()
        {
            var sh = Shader.Find("Gladiator/PS2_Glass");
            if (sh == null) return PS2Materials.Get("pass_sea", PS2Textures.White, new Color(0.16f, 0.36f, 0.5f));
            var m = new Material(sh) { name = "PS2_pass_sea" };
            m.SetColor("_BaseColor", new Color(0.12f, 0.33f, 0.48f, 0.92f));
            return m;
        }

        public static void Tent(Transform root, Transform cols, Vector3 at, Material cloth, Material wood, float yaw)
        {
            // the generated tents: the Persians' striped one for the enemy camps, the linen one (dyed as the cloth) for the Greeks
            bool persian = cloth != null && cloth.name.Contains("dark");
            Color tint = Color.white;
            if (!persian && cloth != null && cloth.HasProperty("_BaseColor"))
            {
                Color bc = cloth.GetColor("_BaseColor");
                float m = Mathf.Max(0.01f, Mathf.Max(bc.r, Mathf.Max(bc.g, bc.b)));
                tint = new Color(bc.r / m, bc.g / m, bc.b / m);
            }
            if (ModelProps.Spawn(root, persian ? "persian_tent" : "canvas_tent", at, persian ? 2.7f : 2.1f, yaw - 90f, tint) != null)
            {
                PS2Spawn.BoxCollider(cols, at + Vector3.up * 0.9f, new Vector3(3.2f, 1.8f, 2.2f), Quaternion.Euler(0, yaw, 0));
                return;
            }
            var t = new GameObject("Tent").transform;
            t.SetParent(root, false);
            t.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            PS2Spawn.Box(t, "SideA", new Vector3(3.2f, 0.06f, 2.3f), new Vector3(0, 1.05f, 0.75f), cloth, Quaternion.Euler(48f, 0, 0));
            PS2Spawn.Box(t, "SideB", new Vector3(3.2f, 0.06f, 2.3f), new Vector3(0, 1.05f, -0.75f), cloth, Quaternion.Euler(-48f, 0, 0));
            PS2Spawn.Box(t, "Ridge", new Vector3(3.4f, 0.08f, 0.08f), new Vector3(0, 1.9f, 0), wood);
            foreach (float x in new[] { -1.6f, 1.6f }) PS2Spawn.Box(t, "Pole", new Vector3(0.08f, 1.9f, 0.08f), new Vector3(x, 0.95f, 0), wood);
            PS2Spawn.BoxCollider(cols, at + Vector3.up * 0.9f, new Vector3(3.2f, 1.8f, 2.2f), Quaternion.Euler(0, yaw, 0));
        }

        static void Host(Transform root, System.Random rng)
        {
            var b = new MeshBuilder();
            Color[] robes = { new Color(0.42f, 0.18f, 0.5f), new Color(0.35f, 0.62f, 0.82f), new Color(0.15f, 0.3f, 0.62f), new Color(0.85f, 0.42f, 0.62f) };
            Color gold = new Color(0.85f, 0.66f, 0.18f), cloth = new Color(0.5f, 0.1f, 0.12f), wood = new Color(0.35f, 0.24f, 0.14f);
            // the host fills the pass from its front back into the haze: real Persians (the fighters' own bodies, drawn
            // many times over), in companies of one colour, each nation in its dress
            var men = new List<PersianHostCrowd.Man>();
            for (float x = Prologue.HostFront + 1.2f; x < Prologue.EastEnd + 20f; x += 1.3f)
            {
                int block = Mathf.FloorToInt((x - Prologue.HostFront) / 9f);
                for (float z = Prologue.CliffZ + 0.7f; z < Prologue.HalfWidth - 0.3f; z += 1.05f)
                {
                    float jx = x + (float)rng.NextDouble() * 0.4f, jz = z + (float)rng.NextDouble() * 0.4f;
                    int robe = rng.NextDouble() < 0.75 ? (block + (z > 0f ? 1 : 0)) % robes.Length : rng.Next(robes.Length);
                    men.Add(new PersianHostCrowd.Man { Pos = new Vector3(jx, 0f, jz), Yaw = -90f + ((float)rng.NextDouble() - 0.5f) * 24f, Robe = robe });
                }
            }
            var crowd = new GameObject("PersianHostMen").AddComponent<PersianHostCrowd>();
            crowd.transform.SetParent(root, false);
            crowd.Init(men);
            // the standards over the companies: tall poles with a square of cloth and a golden disc
            for (float x = Prologue.HostFront + 3f; x < Prologue.EastEnd + 16f; x += 7f)
                for (int k = 0; k < 2; k++)
                {
                    float z = k == 0 ? Prologue.CliffZ + 2.6f + (float)rng.NextDouble() : Prologue.HalfWidth - 2.6f - (float)rng.NextDouble();
                    b.AddBox(new Vector3(x, 2.6f, z), new Vector3(0.08f, 5.2f, 0.08f), Quaternion.identity, wood);
                    b.AddBox(new Vector3(x, 4.5f, z + 0.45f), new Vector3(0.04f, 0.9f, 0.85f), Quaternion.identity, k == 0 ? cloth : robes[rng.Next(robes.Length)]);
                    b.AddBox(new Vector3(x, 5.35f, z), new Vector3(0.06f, 0.4f, 0.4f), Quaternion.Euler(45f, 0, 0), gold);
                }
            var go = PS2Spawn.Mesh(root, "PersianStandards", b.Build("PersianStandards"), Vector3.zero, PS2Materials.Get("pass_host", PS2Textures.White, Color.white));
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Debug.Log("[PROLOGUE] Persian host: " + men.Count + " men");
        }
    }

    /// <summary>
    /// After the battle: Leonidas calls, gives the letter and sends the messenger(s) west; at the road out of the pass the
    /// prologue ends. Online every player's game runs its own copy; talking to Leonidas and reaching the road are told
    /// to the others (whoever takes the letter takes it for all; the host reaching the road ends it for all).
    /// </summary>
    public class PrologueDirector : MonoBehaviour
    {
        public static PrologueDirector Instance { get; private set; }
        public enum Stage { Battle, CallToCamp, Talking, Road, Done }
        public Stage Now { get; private set; } = Stage.Battle;
        public Fighter Leonidas { get; private set; }

        Fighter player;
        GameHUD hud;
        Transform beacon;
        float doneAt = -1f;
        Gladiator.Net.NetSession hooked;

        public static readonly string[] Speech =
        {
            "LEONIDAS: HAS LUCHADO BIEN. ESCUCHA.",
            "UN TRAIDOR LES ENSEÑO EL SENDERO DE LA MONTAÑA.",
            "MAÑANA NOS RODEARAN. NOSOTROS NOS QUEDAMOS.",
            "ARISTODEMO LLEVARA ESTA CARTA A LOS EFOROS DE ESPARTA.",
            "TU Y TUS HERMANOS LO ESCOLTAREIS. QUE LLEGUE VIVO.",
            "ID AL OESTE POR LA COSTA. NO OS DETENGAIS.",
        };

        public void Init(Fighter p, GameHUD h)
        {
            Instance = this;
            HumanoidPoser.Lod = true; // a battle of a hundred and more: the far bodies are posed every other frame
            PlanarShadow.Crowd = true; // ... and cast no shadow
            BloodPool.MaxPools = 90; // and the oldest blood dries away: six hundred pools were six hundred more things to draw
            Weapon.DeadDropLife = 5f; // the weapons of the fallen sink away (a battle of six hundred would bury the pass)
            player = p;
            hud = h;
            // a prologue: he is hurt (he staggers, he bleeds) but never killed, and there is no health bar to watch
            if (player != null) player.Health.Unkillable = true;
            if (hud != null) hud.HideHealth = true;
            // Leonidas by his tent: a Spartan with a bigger crest who does not fight in the line
            var look = Prologue.SpartanLook("Leonidas", 480);
            look.Beard = 3; look.HairColor = 4; look.Muscle = 0.85f; look.Height = 0.62f;
            Leonidas = CharacterFactory.Create("Leonidas", look, Prologue.LeonidasSpot, Quaternion.LookRotation(Vector3.right), p.TeamId, Prologue.SpartanArmor());
            Leonidas.Equip(WeaponFactory.Create(WeaponLibrary.Dory));
            var sh = ShieldLibrary.AspisSparta;
            if (sh != null) Shield.Attach(Leonidas, sh, new Color(0.6f, 0.08f, 0.06f), Prologue.AspisSize);
            Leonidas.SetSheathed(true, true);
            Leonidas.Harmless = true;
            Leonidas.Health.SetMax(1000000f, true);
            Leonidas.DisarmResistance = 1f;
            if (hud != null)
            {
                hud.ShowMessage("TERMOPILAS, AÑO 480 ANTES DE CRISTO", 3.5f);
                StartCoroutine(Later(3.6f, () => { if (Now == Stage.Battle) hud.ShowMessage("¡EL EJERCITO PERSA LLENA EL PASO! ¡AGUANTA LA LINEA!", 3.5f); }));
                StartCoroutine(Later(7.4f, () => { if (Now == Stage.Battle) hud.ShowMessage("V: FALANGE   -   EN ELLA  F: EMPUJAR   T: AGUANTAR", 4f); }));
            }
        }

        static IEnumerator Later(float s, System.Action a) { yield return new WaitForSeconds(s); a(); }

        void OnEnable() { Fighter.AnyDied += NoteFallen; }
        void OnDisable() { Fighter.AnyDied -= NoteFallen; }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (hooked != null) hooked.GameMessage -= OnNet;
            HumanoidPoser.Lod = false;
            PlanarShadow.Crowd = false;
            Weapon.DeadDropLife = 0f;
            BloodPool.MaxPools = 0;
        }

        // ------------------------------------------------------------------ the fallen
        // two hundred Persians come up the pass: their bodies (ragdolls) are cleared away after a while, out of the
        // way of the frame rate (the ones far from the player first)
        readonly Dictionary<Fighter, float> fallenAt = new Dictionary<Fighter, float>();
        readonly List<Fighter> clearing = new List<Fighter>();
        /// <summary>Bodies cleared so far (for the tests).</summary>
        public int Cleared { get; private set; }

        void NoteFallen(Fighter f)
        {
            if (f != null && player != null && f.TeamId != player.TeamId && f != Leonidas) fallenAt[f] = Time.time;
        }

        void ClearFallen()
        {
            if (fallenAt.Count == 0 || Time.frameCount % 20 != 0) return;
            clearing.Clear();
            foreach (var kv in fallenAt)
            {
                var f = kv.Key;
                if (f == null) { clearing.Add(f); continue; }
                float dead = Time.time - kv.Value;
                if (dead > 40f || (dead > 15f && Flat(f.transform.position - player.transform.position) > 12f)) clearing.Add(f);
            }
            foreach (var f in clearing)
            {
                fallenAt.Remove(f);
                if (f == null) continue;
                f.gameObject.SetActive(false);
                Cleared++;
            }
        }

        static Gladiator.Net.NetSession Net { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame ? n : null; } }

        /// <summary>The last wave broke: off to the camp.</summary>
        public void AfterBattle()
        {
            if (Now != Stage.Battle) return;
            Now = Stage.CallToCamp;
            hud?.ResetEnemies(new List<Fighter>()); // the bars of the fallen go
            hud?.ShowMessage("¡LOS PERSAS RETROCEDEN!  LEONIDAS TE LLAMA", 4f);
            hud?.SetStatus("VE AL CAMPAMENTO: HABLA CON LEONIDAS");
            // the line lets its man through: after the battle the player walks through the ranks to the camp
            var b = FindBoot();
            if (b != null && player != null && player.Controller != null)
                foreach (var a in b.Allies)
                    if (a != null && a.Controller != null) Physics.IgnoreCollision(a.Controller, player.Controller, true);
            Debug.Log("[PROLOGUE] battle won: to the camp");
            Gladiator.Progression.Experience.Gain(150, "las Termopilas");
        }

        /// <summary>Leonidas speaks and hands over the letter (public for tests; online: for everybody).</summary>
        public void TakeLetter(bool tell = true)
        {
            if (Now != Stage.CallToCamp && Now != Stage.Battle) return;
            Now = Stage.Talking;
            if (tell) Net?.Send("PLL", "1");
            StartCoroutine(Speak());
        }

        IEnumerator Speak()
        {
            string who = null;
            for (int li = 0; li < Speech.Length; li++)
            {
                string line = Speech[li], said = line;
                if (DialogueBox.Split(line, out var sp, out var tx)) { who = sp; said = tx; }
                if (hud != null && hud.Dialogue != null && who != null) hud.Dialogue.Say(who, said, 3.4f, li < Speech.Length - 1);
                else hud?.ShowMessage(line, 3.4f);
                if (Leonidas != null && player != null)
                {
                    Vector3 to = player.transform.position - Leonidas.transform.position; to.y = 0f;
                    if (to.sqrMagnitude > 0.01f) Leonidas.SetFacing(to);
                }
                yield return DialogueBox.Wait(hud != null ? hud.Dialogue : null, 3.5f);
            }
            Prologue.HasLetter = true;
            Now = Stage.Road;
            hud?.ShowMessage("NUEVA MISION: ESCOLTAR A ARISTODEMO Y LA CARTA DE LEONIDAS", 3.5f);
            hud?.SetStatus("AL OESTE: SAL DEL PASO POR EL CAMINO DE LA COSTA");
            Beacon();
            Debug.Log("[PROLOGUE] letter taken");
        }

        void Beacon()
        {
            if (beacon != null) return;
            beacon = new GameObject("RoadBeacon").transform;
            beacon.position = Prologue.ExitSpot;
            var m = PS2Materials.Flat(new Color(1f, 0.85f, 0.3f), 0f);
            var col = PS2Spawn.Box(beacon, "Light", new Vector3(0.5f, 12f, 0.5f), new Vector3(0, 6f, 0), m);
            col.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Out of the pass: the end of the prologue (online: for everybody).</summary>
        public void ReachRoad(bool tell = true)
        {
            if (Now == Stage.Done) return;
            Now = Stage.Done;
            if (tell) Net?.Send("PLE", "1");
            doneAt = Time.unscaledTime;
            hud?.ShowBanner("FIN DEL PROLOGO", "SIGUE: EL CAMINO A ESPARTA        E / ENTER  -  (A): continuar", new Color(1f, 0.8f, 0.25f));
            Debug.Log("[PROLOGUE] reached the road: end of the prologue");
        }

        void OnNet(int from, string type, string payload)
        {
            if (type == "PLL") TakeLetter(false);
            else if (type == "PLE") ReachRoad(false);
            else if (type == "PAV") StartVolley(false);
        }

        void Update()
        {
            long t0 = FramePerf.Begin();
            // (no bar to watch: his wounds close again in a few seconds, he never lies there at 1)
            if (player != null && player.IsAlive && player.Health.Normalized < 1f) player.Health.Heal(player.Health.Max * 0.25f * Time.deltaTime);
            Direct();
            FramePerf.End(FramePerf.Slot.Director, t0);
        }

        // the Persians in the fight (alive, up, not standing in the host's reserve): gathered once a frame
        readonly List<Fighter> foes = new List<Fighter>();
        readonly HashSet<Fighter> waitingSet = new HashSet<Fighter>();

        void CollectFoes(ArenaBootstrap boot)
        {
            foes.Clear();
            waitingSet.Clear();
            foreach (var w in Prologue.Waiting) if (w != null) waitingSet.Add(w);
            foreach (var e in boot.Enemies)
                if (e != null && e.IsAlive && e.isActiveAndEnabled && !waitingSet.Contains(e)) foes.Add(e);
        }

        void Direct()
        {
            var n = Gladiator.Net.NetSession.Instance;
            if (n != hooked) { if (hooked != null) hooked.GameMessage -= OnNet; hooked = n; if (n != null) n.GameMessage += OnNet; }
            if (player == null) return;
            ClearFallen();
            Vector3 p = player.transform.position;
            if (Leonidas != null && Now != Stage.Talking)
            {
                Leonidas.Move(Vector3.zero);
                Vector3 to = p - Leonidas.transform.position; to.y = 0f;
                Leonidas.SetFacing(to.magnitude < 6f && to.sqrMagnitude > 0.01f ? to : Vector3.right);
            }
            // between waves (and after the battle) the Spartans go back to their places in the line
            var boot = FindBoot();
            if (boot != null)
            {
                bool host = Net == null || Net.IsHost;
                // Persians who went over the sea cliff are gone
                if (host)
                    foreach (var e in boot.Enemies)
                        if (e != null && e.IsAlive && e.transform.position.y < Prologue.FallenY)
                        {
                            e.Health.TakeDamage(e.Health.Current + 1f);
                            Fell++;
                            if (Fell == 1 || Fell % 5 == 0) hud?.ShowMessage(Fell == 1 ? "¡UN PERSA CAE AL MAR!" : Fell + " PERSAS AL MAR", 2f);
                        }
                while (returning.Count < boot.Allies.Count) returning.Add(false);
                // a Persian who slipped through the line into the camp: the nearest hoplite goes after him
                hunters.Clear();
                foreach (var e in boot.Enemies)
                {
                    // (behind the third rank: the ranks at the back do not strike, so somebody has to go after him)
                    if (e == null || !e.IsAlive || !e.isActiveAndEnabled || e.transform.position.x > Prologue.LineFrontX - (Prologue.StrikingRanks - 0.5f) * Phalanx.RankGap) continue;
                    if (!warnedBreak.Contains(e)) { warnedBreak.Add(e); hud?.ShowMessage("¡UN PERSA HA CRUZADO LA LINEA!", 2.5f); }
                    int best = -1; float bd = 1e9f;
                    for (int i = 0; i < boot.Allies.Count; i++)
                    {
                        var a = boot.Allies[i];
                        if (a == null || !a.IsAlive || hunters.ContainsKey(i)) continue;
                        float d = Flat(a.transform.position - e.transform.position);
                        if (d < bd) { bd = d; best = i; }
                    }
                    if (best >= 0) hunters[best] = e;
                }
                if (host) ReleaseRows(boot);
                if (host) WatchVolley(boot);
                CollectFoes(boot);
                for (int i = 0; i < boot.Allies.Count; i++)
                {
                    var a = boot.Allies[i];
                    if (a == null || !a.IsAlive) continue;
                    // the line breathes: a wounded hoplite gets some strength back while he holds his place
                    a.Health.Heal(1.5f * Time.deltaTime);
                    if (Phalanx.Instance != null && Phalanx.Instance.Has(a)) { returning[i] = true; continue; } // shield to shield with the player
                    var ai = a.GetComponent<EnemyAI>();
                    int rank = i < boot.AllyRanks.Count ? boot.AllyRanks[i] : 0;
                    if (rank > 0 && !hunters.ContainsKey(i)) { RearRank(a, ai, boot.AllyPosts[i], rank, boot); continue; }
                    a.ReachBonus = 0f;
                    if (hunters.TryGetValue(i, out var prey))
                    {
                        Vector3 tp = Via(a.transform.position, prey.transform.position) - a.transform.position; tp.y = 0f;
                        if (Flat(prey.transform.position - a.transform.position) < 3f) { if (ai != null && !ai.enabled) ai.enabled = true; }
                        else
                        {
                            if (ai != null && ai.enabled) { ai.enabled = false; a.SetBlock(false); a.SetCharge(false); }
                            a.Move(tp.normalized); a.SetFacing(tp);
                        }
                        returning[i] = true; // and back to his place afterwards
                        continue;
                    }
                    Vector3 post = boot.AllyPosts[i];
                    // the line holds the pass: it waits at its place until the Persians come within reach of it,
                    // fights them there and never chases them down the road
                    float nearest = 999f;
                    foreach (var e in foes) nearest = Mathf.Min(nearest, Flat(e.transform.position - post));
                    float ahead = Flat(a.transform.position - post);
                    // (a short leash: he steps out to strike and comes back, the wall of shields stays where it is)
                    if (!returning[i] && ahead > 3.5f) returning[i] = true;
                    if (returning[i] && ahead < 1.2f) returning[i] = false;
                    bool engage = nearest < 4.5f && !returning[i];
                    if (engage) { if (ai != null && !ai.enabled) ai.enabled = true; continue; }
                    if (ai != null && ai.enabled) { ai.enabled = false; a.SetBlock(false); a.SetCharge(false); }
                    Vector3 to = Via(a.transform.position, post) - a.transform.position; to.y = 0f;
                    if (Flat(post - a.transform.position) > 0.5f && to.sqrMagnitude > 0.0001f) { a.Move(to.normalized * (ahead > 3f ? 1f : 0.6f)); a.SetFacing(to); }
                    else { a.Move(Vector3.zero); a.SetFacing(Vector3.right); }
                    if (!a.IsAttacking) a.SetBlock(Phalanx.Cover);
                }
            }
            switch (Now)
            {
                case Stage.CallToCamp:
                    if (Leonidas != null && Flat(Leonidas.transform.position - p) < 2.8f)
                    {
                        hud?.ShowMessage("[E] HABLAR CON LEONIDAS", 0.25f);
                        if (GameInput.InteractPressed) TakeLetter();
                    }
                    break;
                case Stage.Road:
                    if (Flat(Prologue.ExitSpot - p) < 3.5f && (Net == null || Net.IsHost)) ReachRoad();
                    else if (Flat(Prologue.ExitSpot - p) < 3.5f) hud?.ShowMessage("ESPERA AL ANFITRION EN EL CAMINO", 0.25f);
                    break;
                case Stage.Done:
                    if (Time.unscaledTime - doneAt > 1.5f && (GameInput.ConfirmPressed || GameInput.InteractPressed)) Leave();
                    break;
            }
        }

        bool leaving;
        void Leave()
        {
            if (leaving) return;
            leaving = true;
            Prologue.Active = false;
            var net = Net;
            // on to chapter I: the road to Thebes (online: everybody together, the host's game runs its enemies)
            if (net != null) { if (net.IsHost) net.StartArena(false, false, Gladiator.Net.NetSession.ModeChapter1, 0); return; }
            // alone: chapter I, the road to Thebes
            Chapter1.StartOffline();
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        // ------------------------------------------------------------------ the ranks behind
        readonly Dictionary<Fighter, float> rearCooldown = new Dictionary<Fighter, float>();
        /// <summary>Counters for the tests: spear blows the second and third ranks struck over the front men.</summary>
        public int RearStrikes { get; private set; }

        /// <summary>
        /// A man of the second or third rank: he keeps his place behind the front rank (never runs forward into it),
        /// covers, and drives the spear over the shoulders of the men in front at whatever comes within its reach.
        /// </summary>
        void RearRank(Fighter a, EnemyAI ai, Vector3 post, int rank, ArenaBootstrap boot)
        {
            if (ai != null && ai.enabled) { ai.enabled = false; a.SetBlock(false); a.SetCharge(false); }
            a.ReachBonus = rank * Phalanx.RankGap + 0.2f;
            if (a.KnockedOut) return;
            Vector3 to = Via(a.transform.position, post) - a.transform.position; to.y = 0f;
            float off = Flat(post - a.transform.position);
            if (off > 0.4f && to.sqrMagnitude > 0.0001f) a.Move(to.normalized * Mathf.Clamp(off / 1.2f, 0.3f, 1f));
            else a.Move(Vector3.zero);
            if (rank >= Prologue.StrikingRanks)
            {
                // the ranks at the back: too far to reach anybody; they stand, shields up when it is time, and push
                a.SetFacing(Vector3.right);
                if (!a.IsAttacking) a.SetBlock(Phalanx.Cover);
                return;
            }
            Fighter foe = null; float fd = 7f;
            foreach (var e in foes)
            {
                if (e.KnockedOut) continue;
                Vector3 te = e.transform.position - a.transform.position; te.y = 0f;
                float de = te.magnitude;
                if (de < fd && Vector3.Angle(te, Vector3.right) < 70f) { fd = de; foe = e; }
            }
            Vector3 face = Vector3.right;
            if (foe != null) { Vector3 tf = foe.transform.position - a.transform.position; tf.y = 0f; if (Vector3.Angle(tf, Vector3.right) < 60f) face = tf; }
            a.SetFacing(face);
            rearCooldown.TryGetValue(a, out float cd);
            cd -= Time.deltaTime;
            if (foe != null && cd <= 0f && !a.IsAttacking && fd - a.Radius - foe.Radius <= a.ActiveStats.Reach + a.ReachBonus + 0.3f)
            {
                if (a.TryShieldThrust() || a.TryAttack(AttackType.Light)) { cd = Random.Range(1.6f, 2.8f); RearStrikes++; }
            }
            else if (!a.IsAttacking) a.SetBlock(Phalanx.Cover || (foe != null && fd < 5f));
            rearCooldown[a] = cd;
        }

        // ------------------------------------------------------------------ the host sends its rows
        float releaseAt, nextVolleyAt = -1f;
        /// <summary>Rows sent out of the host so far (for the tests).</summary>
        public int Companies { get; private set; }

        /// <summary>
        /// The front of the host: rows of four standing ready, facing the line. Every few seconds the front row breaks
        /// away and comes up the pass, the rows behind step up and the army brings a new one up at the back, until all
        /// of it has come out. The longer the battle, the quicker the rows and the more of them at the line at once
        /// (and the tougher: Immortals among them). A row with a man hurt or a Spartan close goes at once. Nobody is
        /// sent in the last seconds before the arrows, nor while they fall.
        /// </summary>
        void ReleaseRows(ArenaBootstrap boot)
        {
            if (Now != Stage.Battle) return;
            if (nextVolleyAt < 0f && Companies == 0) nextVolleyAt = Time.time + Prologue.FirstVolley;
            float scale = Mathf.Max(1f, boot.WaveScale);
            Prologue.Waiting.RemoveAll(f => f == null || !f.IsAlive);
            foreach (var row in Prologue.Rows) row.RemoveAll(f => f == null || !Prologue.Waiting.Contains(f));
            Prologue.Rows.RemoveAll(r => r.Count == 0);
            // the reserve stands in its rows, stepping up as the row in front leaves
            for (int r = 0; r < Prologue.Rows.Count; r++)
                foreach (var w in Prologue.Rows[r])
                {
                    if (w.KnockedOut) continue;
                    float dx = Prologue.RowX(r) - w.transform.position.x;
                    w.Move(Mathf.Abs(dx) > 0.25f ? new Vector3(Mathf.Sign(dx) * 0.45f, 0f, 0f) : Vector3.zero);
                    w.SetFacing(Vector3.left);
                }
            int total = Prologue.StreamTotalNow(boot.WaveScale);
            float progress = 1f - Mathf.Clamp01((Prologue.LeftInHost + Prologue.Waiting.Count) / (float)Mathf.Max(1, total));
            int fighting = 0;
            foreach (var e in boot.Enemies) if (e != null && e.IsAlive && !Prologue.Waiting.Contains(e)) fighting++;
            int cap = Mathf.RoundToInt(Mathf.Lerp(Prologue.AtLineFirst, Prologue.AtLineLast, progress) * scale);
            // a row every 0.7 s while there is room at the line: the press of men at the shields stays full
            float every = 0.7f / Mathf.Sqrt(scale);
            var vol = ArrowVolley.Instance;
            bool arrows = (nextVolleyAt > 0f && Time.time > nextVolleyAt - 7f) || (vol != null && vol.Running);
            bool provoked = false;
            foreach (var w in Prologue.Waiting)
            {
                if (w.Health.Current < w.Health.Max - 0.5f) { provoked = true; break; }
                foreach (var s in Fighter.All)
                    if (s != null && s.IsAlive && s.TeamId != w.TeamId && Flat(s.transform.position - w.transform.position) < 6f) { provoked = true; break; }
                if (provoked) break;
            }
            bool due = Companies == 0 || (Time.time >= releaseAt && fighting + Prologue.RowSize <= cap && !arrows);
            if (Prologue.Rows.Count > 0 && (provoked || due))
            {
                var row = Prologue.Rows[0];
                Prologue.Rows.RemoveAt(0);
                foreach (var f in row)
                {
                    Prologue.Waiting.Remove(f);
                    var ai = f.GetComponent<EnemyAI>();
                    if (ai != null) ai.enabled = true;
                }
                Companies++;
                releaseAt = Time.time + every * Random.Range(0.85f, 1.15f);
                int left = Prologue.LeftInHost + Prologue.Waiting.Count;
                if (Companies == 1) hud?.ShowMessage("¡UNA FILA SE DESPRENDE DEL EJERCITO PERSA!", 2.5f);
                else if (left == 0) hud?.ShowMessage("¡LA ULTIMA FILA PERSA!", 2.5f);
                else if (Companies % 6 == 0) hud?.ShowMessage("¡SIGUEN SALIENDO FILAS!  (" + left + " POR SALIR)", 2f);
                Debug.Log($"[PROLOGUE] row {Companies} sent: {row.Count} men, {fighting} already at the line (cap {cap}), {left} still to come, next in {releaseAt - Time.time:0.0} s");
            }
            // the army brings a new row up at the back once the others have stepped up
            if (Prologue.LeftInHost > 0 && Prologue.Rows.Count < Prologue.ReserveRows)
            {
                bool room = true;
                if (Prologue.Rows.Count > 0)
                    foreach (var w in Prologue.Rows[Prologue.Rows.Count - 1])
                        if (w.transform.position.x > Prologue.RowX(Prologue.ReserveRows - 1) - 0.9f) { room = false; break; }
                if (room)
                {
                    int strength = 1 + Mathf.FloorToInt(progress * 5.5f);
                    var fresh = boot.SpawnPersianRow(Prologue.RowX(Prologue.ReserveRows - 1) + 0.3f, strength);
                    Prologue.LeftInHost = Mathf.Max(0, Prologue.LeftInHost - fresh.Count);
                    if (boot.Manager != null) boot.Manager.AddWaveEnemies(fresh);
                    if (Gladiator.Net.NetArena.Instance != null) Gladiator.Net.NetArena.Instance.AddBots(fresh);
                }
            }
        }

        // ------------------------------------------------------------------ the arrows, now and then
        /// <summary>Every minute or so the Persian archers loose over the line (no rows are sent just before it).</summary>
        void WatchVolley(ArenaBootstrap boot)
        {
            if (Now != Stage.Battle || nextVolleyAt < 0f || Time.time < nextVolleyAt) return;
            bool more = Prologue.LeftInHost > 0 || Prologue.Waiting.Count > 0;
            nextVolleyAt = more ? Time.time + Prologue.VolleyEvery : -1f;
            StartVolley(true);
        }

        /// <summary>Starts the volley here (online: tells the others, each one's game hurts its own player).</summary>
        public void StartVolley(bool tell = true)
        {
            if (tell) Net?.Send("PAV", "1");
            var v = GetComponent<ArrowVolley>() ?? gameObject.AddComponent<ArrowVolley>();
            var b = FindBoot();
            v.Begin(player, hud, b != null ? b.Allies : null);
        }

        /// <summary>Where to walk to reach <paramref name="goal"/>: through the gap in the Phocian wall when it is on the other side.</summary>
        static Vector3 Via(Vector3 from, Vector3 goal)
        {
            bool fromEast = from.x > Prologue.WallX, goalEast = goal.x > Prologue.WallX;
            if (fromEast == goalEast) return goal;
            // to the mouth of the gap on this side, then through it
            Vector3 mouth = new Vector3(Prologue.WallX + (fromEast ? 1.4f : -1.4f), from.y, 0f);
            if (Mathf.Abs(from.z) > 1.6f || Mathf.Abs(from.x - Prologue.WallX) > 2.2f) return mouth;
            return new Vector3(Prologue.WallX + (fromEast ? -1.6f : 1.6f), from.y, Mathf.Clamp(goal.z, -1.5f, 1.5f));
        }

        readonly List<bool> returning = new List<bool>();
        readonly Dictionary<int, Fighter> hunters = new Dictionary<int, Fighter>();
        readonly HashSet<Fighter> warnedBreak = new HashSet<Fighter>();
        /// <summary>Persians who went over the sea cliff.</summary>
        public int Fell { get; private set; }
        ArenaBootstrap boot;
        ArenaBootstrap FindBoot() { if (boot == null) boot = GetComponent<ArenaBootstrap>(); return boot; }
    }

    /// <summary>
    /// Between the assaults the Persian archers loose over the pass: the sky goes dark with the arrows for a few seconds
    /// ("their arrows will hide the sun"). The Spartans put the shields up over their heads; the player has to cover
    /// too (the block button or E, held), or the arrows find him. Online every game runs its own copy (the host starts
    /// it for all) and hurts only its own player.
    /// </summary>
    public class ArrowVolley : MonoBehaviour
    {
        public static ArrowVolley Instance { get; private set; }
        public bool Running { get; private set; }
        /// <summary>The sky is dark and the arrows are falling (the part where the cover counts).</summary>
        public bool Falling { get; private set; }
        /// <summary>For the tests: volleys so far, arrows that found the player, arrows his shield took, damage taken.</summary>
        public int Volleys, PlayerHits, PlayerCovered;
        public float PlayerDamage;
        /// <summary>Persians the volley killed (their own archers do not wait for them to get out of the way).</summary>
        public int PersiansKilled;

        public const float Warning = 2.4f, Darkness = 4.6f, TickEvery = 0.5f, DamagePerTick = 6.5f, ArrowsPerSecond = 130f;

        Fighter player;
        GameHUD hud;
        List<Fighter> allies;
        Mesh arrowMesh;
        Material arrowMat;
        Image shade;
        float dark; // 0..1
        readonly List<Arrow> flying = new List<Arrow>();
        readonly List<GameObject> stuck = new List<GameObject>();

        class Arrow { public Transform T; public Vector3 V; }
        readonly List<Fighter> raised = new List<Fighter>();
        readonly List<Fighter> exposed = new List<Fighter>();

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; Phalanx.Cover = false; }

        public void Begin(Fighter p, GameHUD h, List<Fighter> line)
        {
            if (Running) return;
            player = p; hud = h; allies = line;
            StartCoroutine(Run());
        }

        static bool Covered(Fighter f) => f != null && f.State == FighterState.Blocking;

        IEnumerator Run()
        {
            Running = true;
            Volleys++;
            Debug.Log("[PROLOGUE] arrow volley " + Volleys);
            Phalanx.Cover = true; // the line raises its shields
            SetOverhead(true);
            hud?.ShowMessage("¡ARQUEROS PERSAS!  ¡ESCUDOS ARRIBA!   MANTEN SHIFT O E  (RB)", Warning + 0.4f);
            for (float t = 0f; t < Warning; t += Time.deltaTime) { dark = Mathf.Clamp01((t - Warning + 0.9f) / 0.9f); Apply(); yield return null; }
            Falling = true;
            Gladiator.Audio.AudioManager.Flat2D("arrows", 0.9f); // the whistle of thousands of arrows coming down
            hud?.ShowMessage("¡SUS FLECHAS TAPAN EL SOL!", 2.2f);
            float tick = 0f, spawnAcc = 0f; bool spoke = false;
            for (float t = 0f; t < Darkness; t += Time.deltaTime)
            {
                dark = 1f;
                Apply();
                SetOverhead(true);
                if (!spoke && t > 2.2f) { spoke = true; hud?.ShowMessage("DIENEKES: ¡MEJOR!  ¡ASI PELEAREMOS A LA SOMBRA!", 2.4f); }
                spawnAcc += Time.deltaTime * ArrowsPerSecond;
                while (spawnAcc >= 1f) { spawnAcc -= 1f; Spawn(); }
                tick += Time.deltaTime;
                if (tick >= TickEvery && t > 0.5f) { tick -= TickEvery; Strike(); }
                yield return null;
            }
            Falling = false;
            hud?.ShowMessage("LA LLUVIA DE FLECHAS PASA.  ¡A LA LINEA!", 2.5f);
            for (float t = 0f; t < 1.2f; t += Time.deltaTime) { dark = 1f - t / 1.2f; Apply(); yield return null; }
            dark = 0f; Apply();
            Phalanx.Cover = false;
            SetOverhead(false);
            Running = false;
            Debug.Log($"[PROLOGUE] volley {Volleys} over: player hit {PlayerHits} covered {PlayerCovered} damage {PlayerDamage:0}, persians killed so far {PersiansKilled}");
            yield return new WaitForSeconds(14f);
            foreach (var s in stuck) if (s != null) Destroy(s);
            stuck.Clear();
        }

        void SetOverhead(bool on)
        {
            if (allies == null) return;
            foreach (var a in allies) if (a != null) a.ShieldOverhead = on && a.IsAlive;
        }

        /// <summary>One tick of the arrows on the player: covered, they stick in the shield; open, they hurt (never below 15%).</summary>
        void Strike()
        {
            if (player == null || !player.IsAlive || player.KnockedOut) return;
            if (Covered(player))
            {
                PlayerCovered++;
                if (player.EquippedShield != null) HitFeedback.Sparks(player.EquippedShield.Pivot.position + Vector3.up * 0.1f, new Color(0.9f, 0.8f, 0.5f), 3, 2f);
                return;
            }
            float dmg = Mathf.Min(DamagePerTick, player.Health.Current - player.Health.Max * 0.15f);
            if (dmg <= 0f) return;
            player.Health.TakeDamage(dmg);
            PlayerDamage += dmg;
            PlayerHits++;
            HitFeedback.Sparks(player.transform.position + Vector3.up * 1.4f, new Color(0.55f, 0.03f, 0.02f), 6, 3f);
            if (PlayerHits == 1 || PlayerHits % 3 == 0) hud?.ShowMessage("¡TE ALCANZAN LAS FLECHAS!  ¡CUBRETE!  (SHIFT / E)", 1.2f);
        }

        // ---- the look: a cloud of arrows, the light gone
        Color fog0, amb0, bg0; float sunI0 = -1f;

        void Apply()
        {
            if (sunI0 < 0f)
            {
                var s = RenderSettings.sun;
                sunI0 = s != null ? s.intensity : 1f;
                fog0 = RenderSettings.fogColor; amb0 = RenderSettings.ambientLight;
                bg0 = Camera.main != null ? Camera.main.backgroundColor : Color.black;
            }
            Color night = new Color(0.1f, 0.11f, 0.17f);
            if (RenderSettings.sun != null) RenderSettings.sun.intensity = Mathf.Lerp(sunI0, sunI0 * 0.2f, dark);
            RenderSettings.fogColor = Color.Lerp(fog0, night, dark * 0.85f);
            RenderSettings.ambientLight = Color.Lerp(amb0, amb0 * 0.35f, dark);
            if (Camera.main != null) Camera.main.backgroundColor = Color.Lerp(bg0, night, dark * 0.85f);
            if (shade == null && dark > 0f) MakeShade();
            if (shade != null) shade.color = new Color(0.02f, 0.03f, 0.08f, 0.6f * dark);
        }

        void MakeShade()
        {
            var go = new GameObject("ArrowShade", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = Camera.main;
            c.planeDistance = 1.5f; // behind the HUD (at 1): the messages stay readable
            c.sortingOrder = -5;
            var img = new GameObject("Shade", typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(go.transform, false);
            var rt = (RectTransform)img.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            img.raycastTarget = false;
            shade = img;
        }

        void Spawn()
        {
            if (arrowMesh == null)
            {
                var b = new MeshBuilder();
                b.AddBox(new Vector3(0, 0, 0f), new Vector3(0.025f, 0.025f, 0.85f), Quaternion.identity, new Color(0.3f, 0.22f, 0.12f));
                b.AddBox(new Vector3(0, 0, 0.45f), new Vector3(0.04f, 0.04f, 0.1f), Quaternion.identity, new Color(0.2f, 0.2f, 0.22f));
                b.AddBox(new Vector3(0, 0, -0.38f), new Vector3(0.12f, 0.005f, 0.12f), Quaternion.identity, new Color(0.85f, 0.85f, 0.8f));
                arrowMesh = b.Build("Arrow");
                arrowMat = PS2Materials.Get("pass_host", PS2Textures.White, Color.white);
            }
            // where it comes down: all over the line, from the cliff to the sea and from its last rank to the ground in
            // front of it (a few more around the player, where he looks)
            Vector3 at = player != null && Random.value < 0.15f
                ? player.transform.position + new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f))
                : new Vector3(Random.Range(Prologue.LineFrontX - Prologue.LineRanks * Phalanx.RankGap - 1.5f, Prologue.LineFrontX + 6f), 0f,
                              Random.Range(Prologue.CliffZ + 0.4f, Prologue.HalfWidth - 0.3f));
            at.y = 0f;
            Vector3 from = at + new Vector3(Random.Range(7f, 10f), Random.Range(13f, 17f), Random.Range(-1.5f, 1.5f));
            Vector3 v = (at - from).normalized * Random.Range(20f, 25f);
            var go = PS2Spawn.Mesh(transform, "Arrow", arrowMesh, from, arrowMat, Quaternion.LookRotation(v));
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            flying.Add(new Arrow { T = go.transform, V = v });
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (flying.Count == 0) return;
            raised.Clear();
            exposed.Clear();
            // online the host decides who dies (the Persians are its bots); every game still sees the arrows
            var net = Gladiator.Net.NetSession.Instance;
            bool decides = net == null || !net.InGame || net.IsHost;
            int team = player != null ? player.TeamId : 0;
            foreach (var f in Fighter.All)
            {
                if (f == null || !f.IsAlive) continue;
                if (f.EquippedShield != null && Covered(f)) raised.Add(f);
                else if (decides && Falling && f.TeamId != team && !f.KnockedOut) exposed.Add(f);
            }
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var a = flying[i];
                if (a.T == null) { flying.RemoveAt(i); continue; }
                Vector3 p = a.T.position + a.V * dt;
                bool landed = false;
                if (p.y < 2.4f)
                {
                    // into a raised shield on the way down
                    foreach (var f in raised)
                    {
                        Vector3 sp = f.EquippedShield.Pivot.position;
                        Vector3 d = p - sp; d.y = 0f;
                        if (d.sqrMagnitude < 0.3f && p.y < sp.y + 0.1f)
                        {
                            a.T.position = new Vector3(p.x, sp.y + 0.05f, p.z);
                            a.T.SetParent(f.EquippedShield.Pivot, true);
                            landed = true;
                            break;
                        }
                    }
                }
                // into a Persian caught in the open: one arrow is enough
                if (!landed && p.y < 1.9f && p.y > 0.25f)
                {
                    for (int k = 0; k < exposed.Count; k++)
                    {
                        var e = exposed[k];
                        if (!e.IsAlive) continue;
                        Vector3 d = p - e.transform.position; d.y = 0f;
                        if (d.sqrMagnitude > 0.1f) continue;
                        a.T.position = p;
                        a.T.SetParent(e.transform, true); // it goes down with him
                        HitFeedback.Sparks(p, new Color(0.55f, 0.03f, 0.02f), 6, 3f);
                        e.Health.TakeDamage(e.Health.Current + 1f);
                        PersiansKilled++;
                        landed = true;
                        break;
                    }
                }
                if (!landed && p.y <= 0.15f)
                {
                    a.T.position = new Vector3(p.x, 0.15f, p.z); // stuck in the ground, the shaft standing out
                    landed = true;
                }
                if (landed) { stuck.Add(a.T.gameObject); flying.RemoveAt(i); continue; }
                a.T.position = p;
            }
        }
    }

    /// <summary>"-prologuetest": plays the prologue with bot input and takes pictures (the pass, the line, a wave, Leonidas, the road).</summary>
    public class PrologueAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-prologuetest") < 0) return;
            if (FindAnyObjectByType<PrologueAutoTest>() != null) return;
            var go = new GameObject("PrologueAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<PrologueAutoTest>();
        }

        static void Log(string s) { Debug.Log("[PROLOGUETEST] " + s); }
        static float MinX(List<Fighter> l) { float m = 999f; foreach (var f in l) if (f != null) m = Mathf.Min(m, f.transform.position.x); return m; }
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_prologue_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        IEnumerator Start()
        {
            UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            GameSettings.CameraMode = 0;
            GameSettings.Apply(false);
            GameSettings.GraphicsPreset = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ps3") >= 0 ? 1 : 0; // (-ps3: as most play it)
            GameSettings.Apply(false);
            yield return Wait(0.5f);
            Prologue.StartOffline();
            ArenaBootstrap boot = null;
            for (float t = 0f; t < 20f && boot == null; t += 0.1f) { boot = FindAnyObjectByType<ArenaBootstrap>(); yield return Wait(0.1f); }
            yield return Wait(1.5f);
            if (boot == null || !boot.Pass) { Log("FAIL the pass did not load: boot=" + (boot != null)); Application.Quit(1); yield break; }
            var pl = boot.Player;
            var man = boot.Manager;
            var cam = Camera.main.GetComponent<ArenaCamera>();
            var dir = PrologueDirector.Instance;
            int[] perRank = new int[Prologue.LineRanks];
            foreach (int r in boot.AllyRanks) perRank[Mathf.Clamp(r, 0, perRank.Length - 1)]++;
            float zMin = 99f, zMax = -99f;
            foreach (var p in boot.AllyPosts) { zMin = Mathf.Min(zMin, p.z); zMax = Mathf.Max(zMax, p.z); }
            Log($"LINE {boot.Allies.Count} hoplites (expected 70) by rank {string.Join("/", perRank)} (expected 14/14/14/14/14), from z={zMin:0.0} to {zMax:0.0} (cliff edge {Prologue.CliffZ}, rocks {Prologue.HalfWidth}); " +
                $"reserve in the host's front {Prologue.Waiting.Count} in {Prologue.Rows.Count} rows (expected {Prologue.RowSize * Prologue.ReserveRows} in {Prologue.ReserveRows}, or one row fewer if one already left) at x>={MinX(Prologue.Waiting):0}, still in the army {Prologue.LeftInHost}");
            Log($"START pass={boot.Pass} encounter={man.Encounter} allies={boot.Allies.Count} first wave={man.Enemies.Count} (expected {Prologue.Waves[0]}) " +
                $"player weapon={pl.CurrentWeapon?.Stats.Name} shield={(pl.EquippedShield != null ? pl.EquippedShield.Stats.Name : "-")} armour={pl.Armor?.Count} leonidas={(dir != null && dir.Leonidas != null)}");
            {
                // the hoplite's two weapons, the plumes (only Leonidas), the shields, the Persians' gear
                var sw = pl.GetComponent<WeaponSwap>();
                string w0 = pl.CurrentWeapon?.Stats.Name;
                bool s1 = sw != null && sw.Swap(); string w1 = pl.CurrentWeapon?.Stats.Name;
                bool s2 = sw != null && sw.Swap(); string w2 = pl.CurrentWeapon?.Stats.Name;
                int bows = 0, spears = 0, swords = 0, shields = 0; float hpSum = 0f;
                foreach (var e in man.Enemies)
                {
                    if (e.CurrentWeapon != null && e.CurrentWeapon.Stats.IsBow) bows++;
                    else if (e.CurrentWeapon != null && e.CurrentWeapon.Stats.Name == "Lanza") spears++; else swords++;
                    if (e.EquippedShield != null) shields++;
                    hpSum += e.Health.Max;
                }
                Log($"GEAR swap {w0} -> {w1} ({s1}) -> {w2} ({s2}); aspis scale={pl.EquippedShield?.Pivot.localScale.x:0.00}; persians spears={spears} swords={swords} shields={shields} bows={bows} (expected 0) mean hp={hpSum / Mathf.Max(1, man.Enemies.Count):0}; " +
                    $"ally unkillable={boot.Allies.TrueForAll(a => a.Health.Unkillable)} edge={PassBuilder.EdgeWall != null}");
            }
            yield return Shot("01_el_paso");
            cam.FocusOverride = new Vector3(14f, 1.5f, 0f); cam.Distance = 26f; cam.Pitch = 22f; cam.Yaw = -90f;
            yield return Wait(0.8f);
            yield return Shot("02_vista_del_paso");
            // the host seen from behind the line: the army fills the far end of the pass, a company coming out of it
            cam.FocusOverride = new Vector3(24f, 2f, 0f); cam.Distance = 22f; cam.Pitch = 12f; cam.Yaw = 90f;
            yield return Wait(2.5f);
            yield return Shot("02c_el_ejercito_persa");
            Log($"HOST rows sent {dir.Companies} (expected 1 or 2 by now), reserve {Prologue.Waiting.Count} in {Prologue.Rows.Count} rows (expected {Prologue.ReserveRows} rows: refilled), still in the army {Prologue.LeftInHost}");
            cam.FocusOverride = null; cam.Distance = 7f; cam.Pitch = 30f; cam.Yaw = -90f;

            // fight: the player stays in the line and swings at whoever comes; the allies do the rest
            var pc = pl.GetComponent<PlayerController>();
            pc.enabled = false;
            float t0 = Time.time, nextDiag = 0f; int lastWave = 1; bool shotFight = false, pushed = false, shotCliff = false;
            float maxAllyAhead = 0f, earlyAllyAhead = 0f; string earlyWho = "-"; bool contact = false;
            Fighter overEdge = null, breaker = null; float breakAt = 0f; bool breakLogged = false;
            int frames = 0, secFrames = 0, maxFighters = 0; float secTime = 0f, worstFps = 999f, tFps = Time.unscaledTime;
            bool shotVolley = false, phxDone = false; int volleyWatch = 0, volleyLogged = 0; float lastVolleyDamage = 0f; int lastVolleyCovered = 0;
            int kicks = 0;
            System.Action<Fighter, AttackType> onAttack = (who, kind) => { if (kind == AttackType.Kick && who != null && who.TeamId != pl.TeamId) kicks++; };
            Fighter.AnyAttackStarted += onAttack;
            FramePerf.HookPlayerLoop(); FramePerf.On = true; FramePerf.Reset();
            int diagFrames = 0; float diagTime = 0f, maxAtLine = 0, maxAtShields = 0;
            while (!man.MatchOver && Time.time - t0 < 1200f)
            {
                diagFrames++; diagTime += Time.unscaledDeltaTime;
                // how far the line strays from its places (before the Persians arrive it should not move at all)
                if (!contact)
                    foreach (var e in man.Enemies)
                        if (e != null && e.IsAlive && !Prologue.Waiting.Contains(e) && e != overEdge && e.transform.position.x < Prologue.LineFrontX + 6.5f) { contact = true; break; }
                for (int ai = 0; ai < boot.Allies.Count; ai++)
                {
                    var al = boot.Allies[ai];
                    if (al == null) continue;
                    float ah = al.transform.position.x - boot.AllyPosts[ai].x;
                    maxAllyAhead = Mathf.Max(maxAllyAhead, ah);
                    if (!contact && Mathf.Abs(ah) > earlyAllyAhead)
                    {
                        earlyAllyAhead = Mathf.Abs(ah);
                        var eai = al.GetComponent<EnemyAI>();
                        earlyWho = $"#{ai} rank {(ai < boot.AllyRanks.Count ? boot.AllyRanks[ai] : -1)} at {al.transform.position} post {boot.AllyPosts[ai]} ai {(eai != null && eai.enabled)} state {al.State} after {Time.time - t0:0.0} s";
                    }
                }
                // one Persian of the first wave is pushed over the sea cliff
                if (!pushed && Time.time - t0 > 1f)
                {
                    pushed = true;
                    foreach (var e in man.Enemies) if (e != null && e.IsAlive) { overEdge = e; }
                    if (overEdge != null)
                    {
                        Prologue.Waiting.Remove(overEdge);
                        overEdge.Controller.enabled = false;
                        overEdge.transform.position = new Vector3(30f, 0.1f, Prologue.CliffZ + 1.2f);
                        overEdge.Controller.enabled = true;
                        overEdge.GetComponent<EnemyAI>().enabled = false;
                    }
                }
                // after a while: one Persian appears inside the camp (as if he slipped through): the line must hunt him down
                if (breaker == null && !breakLogged && Time.time - t0 > 40f)
                {
                    foreach (var e in man.Enemies) if (e != null && e.IsAlive && !Prologue.Waiting.Contains(e)) breaker = e;
                    if (breaker != null)
                    {
                        Prologue.Waiting.Remove(breaker);
                        breaker.GetComponent<EnemyAI>().enabled = true;
                        breaker.Controller.enabled = false;
                        breaker.transform.position = new Vector3(-30f, 0.1f, 3f);
                        breaker.Controller.enabled = true;
                        breakAt = Time.time;
                    }
                }
                if (breaker != null && !breakLogged && (!breaker.IsAlive || Time.time - breakAt > 60f))
                {
                    breakLogged = true;
                    Log($"BREAK persian in the camp dead={!breaker.IsAlive} after {Time.time - breakAt:0} s (expected dead)");
                }
                if (overEdge != null && overEdge.IsAlive && Time.time - t0 < 8f) { overEdge.Move(Vector3.back); overEdge.SetFacing(Vector3.back); }
                if (overEdge != null && !shotCliff && Time.time - t0 > 2.2f)
                {
                    shotCliff = true;
                    cam.FocusOverride = new Vector3(30f, 0f, Prologue.CliffZ); cam.Distance = 14f; cam.Pitch = 25f; cam.Yaw = 0f;
                    yield return Wait(0.6f);
                    yield return Shot("02b_al_mar");
                    cam.FocusOverride = null; cam.Distance = 7f; cam.Pitch = 30f;
                    Log($"FALL persian y={overEdge.transform.position.y:0.0} alive={overEdge.IsAlive} fell={dir.Fell}");
                }
                // frame rate: the mean and the worst second
                frames++; secFrames++; secTime += Time.unscaledDeltaTime;
                if (secTime >= 1f) { worstFps = Mathf.Min(worstFps, secFrames / secTime); secFrames = 0; secTime = 0f; }
                int fightersNow = 0; foreach (var f in Fighter.All) if (f != null && f.IsAlive) fightersNow++;
                maxFighters = Mathf.Max(maxFighters, fightersNow);
                // the arrows: in the first volley the player stands open (they must hurt), in the others he covers
                var vol = ArrowVolley.Instance;
                if (vol != null && vol.Running)
                {
                    bool cover = vol.Volleys >= 2;
                    pl.SetBlock(cover); pl.ShieldOverhead = cover && Phalanx.Cover;
                    if (vol.Falling && !shotVolley && vol.Volleys == 2)
                    {
                        shotVolley = true;
                        yield return Wait(1.2f);
                        cam.FocusOverride = pl.transform.position + Vector3.up * 1.2f; cam.Distance = 9f; cam.Pitch = 18f; cam.Yaw = -60f;
                        yield return Wait(0.5f);
                        yield return Shot("03c_lluvia_de_flechas");
                        cam.FocusOverride = null; cam.Distance = 7f; cam.Pitch = 30f; cam.Yaw = -90f;
                        int up = 0, line = 0;
                        foreach (var a in boot.Allies) if (a != null && a.IsAlive && !a.KnockedOut) { line++; if (a.State == FighterState.Blocking && a.ShieldOverhead) up++; }
                        Log($"VOLLEY dark: shields over the heads {up}/{line} (expected all), sun {RenderSettings.sun?.intensity:0.00}");
                    }
                    volleyWatch = vol.Volleys;
                }
                else if (volleyWatch > volleyLogged && vol != null)
                {
                    volleyLogged = volleyWatch;
                    pl.SetBlock(false); pl.ShieldOverhead = false;
                    float dmg = vol.PlayerDamage - lastVolleyDamage; int cov = vol.PlayerCovered - lastVolleyCovered;
                    lastVolleyDamage = vol.PlayerDamage; lastVolleyCovered = vol.PlayerCovered;
                    Log(volleyLogged == 1
                        ? $"VOLLEY 1 the player stood open: damage {dmg:0} (expected > 0), covered ticks {cov} (expected 0)"
                        : $"VOLLEY {volleyLogged} the player covered: damage {dmg:0} (expected 0), covered ticks {cov} (expected > 0)");
                }
                // the orders: when the first company reaches the line the player forms the phalanx, holds, then shoves
                var phx = Phalanx.Instance;
                if (!phxDone && man.Wave == 1 && Time.time - t0 > 6f)
                {
                    Fighter close = null; float cd = 99f;
                    foreach (var e in man.Enemies) if (e != null && e.IsAlive && !Prologue.Waiting.Contains(e)) { float d = Vector3.Distance(e.transform.position, pl.transform.position); if (d < cd) { cd = d; close = e; } }
                    if (close != null && cd < 7f)
                    {
                        phxDone = true;
                        pl.Move(Vector3.zero); pl.SetFacing(Vector3.right);
                        phx.Request(pl);
                        int[] rk = new int[6];
                        foreach (var m in phx.Members) { var s = phx.SlotOf(m); if (s.HasValue) rk[Mathf.Clamp(Mathf.RoundToInt(Vector3.Dot(pl.transform.position - s.Value, phx.Front) / Phalanx.RankGap), 0, 5)]++; }
                        Log($"PHALANX formed={phx.Active} members={phx.Members.Count} by rank {rk[0] + 1}/{rk[1]}/{rk[2]}/{rk[3]}/{rk[4]} (expected 15/15/15/15/11 with the player)");
                        phx.Order(pl, Phalanx.OrderHold);
                        for (float t = 0f; t < 4f; t += Time.deltaTime) { pl.SetBlock(true); pl.Move(Vector3.zero); pl.SetFacing(Vector3.right); pl.Health.Heal(pl.Health.Max); yield return null; }
                        int hf = 0; foreach (var m in phx.Members) if (m.HoldFast && m.State == FighterState.Blocking) hf++;
                        Log($"ORDER hold: holding={phx.Holding} members planted and covered {hf}/{phx.Members.Count}, player speed {pl.MoveSpeed:0.0}");
                        yield return Shot("03b_falange_aguanta");
                        pl.SetBlock(false);
                        // the shove: wait for Persians in front of the shields
                        for (float t = 0f; t < 10f; t += Time.deltaTime)
                        {
                            bool inFront = false;
                            foreach (var e in man.Enemies)
                                if (e != null && e.IsAlive && !e.KnockedOut && e.transform.position.x > pl.transform.position.x && e.transform.position.x - pl.transform.position.x < 2.4f) { inFront = true; break; }
                            if (inFront) break;
                            pl.Move(Vector3.zero); pl.Health.Heal(pl.Health.Max);
                            yield return null;
                        }
                        float px0 = pl.transform.position.x; int sh0 = phx.Shoved;
                        phx.Order(pl, Phalanx.OrderPush);
                        yield return Wait(0.25f);
                        yield return Shot("03d_falange_empuja");
                        yield return Wait(0.6f);
                        Log($"ORDER push: pushes {phx.Pushes} (expected 1) enemies thrown back {phx.Shoved - sh0} (expected > 0), the line stepped {pl.transform.position.x - px0:0.00} m, holding after it {phx.Holding} (expected False)");
                        bool again = phx.Push();
                        Log($"ORDER push again at once refused={!again} (cooldown {Phalanx.PushCooldown} s)");
                        yield return Wait(6f);
                        phx.Request(pl); // break: back to the line's own way of fighting
                        Log($"PHALANX broken={!phx.Active} speed back {pl.MoveSpeed:0.0}");
                    }
                }
                pl.Health.Heal(pl.Health.Max); // the test watches the battle, it does not lose it
                Fighter near = null; float nd = 99f;
                foreach (var e in man.Enemies) if (e != null && e.IsAlive && !Prologue.Waiting.Contains(e)) { float d = Vector3.Distance(e.transform.position, pl.transform.position); if (d < nd) { nd = d; near = e; } }
                if (near != null && Vector3.Distance(near.transform.position, Prologue.PlayerStart) > 8f)
                {
                    // nobody close to the line: back to my place in it
                    Vector3 home = Prologue.PlayerStart - pl.transform.position; home.y = 0f;
                    pl.Move(home.magnitude > 0.8f ? home.normalized * 0.8f : Vector3.zero);
                    if (home.magnitude > 0.8f) pl.SetFacing(home); else pl.SetFacing(Vector3.right);
                }
                else if (near != null)
                {
                    Vector3 to = near.transform.position - pl.transform.position; to.y = 0f;
                    pl.SetFacing(to);
                    pl.Move(nd > 2.2f ? to.normalized * 0.8f : Vector3.zero);
                    if (nd < 2.6f && pl.State == FighterState.Idle) pl.TryAttack(Random.value < 0.7f ? AttackType.Light : AttackType.Heavy);
                }
                if (!shotFight && Time.time - t0 > 9f) { shotFight = true; yield return Shot("03_la_linea"); }
                if (man.Wave != lastWave) { lastWave = man.Wave; Log($"WAVE {man.Wave} after {Time.time - t0:0} s, enemies now {man.Enemies.Count}, allies alive {boot.Allies.FindAll(a => a.IsAlive).Count}"); }
                if (Time.time - t0 >= nextDiag)
                {
                    nextDiag += 10f;
                    int atLine = 0, waitingN = 0, down = 0; float frontX = 99f;
                    foreach (var e in man.Enemies) if (e != null && e.IsAlive) { if (Prologue.Waiting.Contains(e)) waitingN++; else { atLine++; frontX = Mathf.Min(frontX, e.transform.position.x); } }
                    foreach (var a2 in boot.Allies) if (a2 != null && a2.KnockedOut) down++;
                    int atShields = 0;
                    foreach (var e in man.Enemies) if (e != null && e.IsAlive && !Prologue.Waiting.Contains(e) && e.transform.position.x < Prologue.LineFrontX + 4f) atShields++;
                    maxAtLine = Mathf.Max(maxAtLine, atLine);
                    maxAtShields = Mathf.Max(maxAtShields, atShields);
                    Log($"CROWD {Time.time - t0:0}s at the shields (within 4 m of the front rank) {atShields}, on the way {atLine - atShields}");
                    float fr = Mathf.Max(1, diagFrames);
                    Log($"DIAG {Time.time - t0:0}s persians at the line {atLine} (closest x={frontX:0}) waiting {waitingN}, rows {dir.Companies}, hoplites down {down}, rear strikes {dir.RearStrikes}, fighters {fightersNow}, " +
                        $"fps {diagFrames / Mathf.Max(0.001f, diagTime):0}; ms per frame: frame {diagTime * 1000f / fr:0.0} ai {FramePerf.Ms(FramePerf.Slot.EnemyAI) / fr:0.00} pose {FramePerf.Ms(FramePerf.Slot.Poser) / fr:0.00} " +
                        $"fighters {FramePerf.Ms(FramePerf.Slot.Fighter) / fr:0.00} director {FramePerf.Ms(FramePerf.Slot.Director) / fr:0.00} phalanx {FramePerf.Ms(FramePerf.Slot.Phalanx) / fr:0.00} | " +
                        $"pose: reset {FramePerf.Ms(FramePerf.Slot.PReset) / fr:0.00} clips {FramePerf.Ms(FramePerf.Slot.PClips) / fr:0.00} head {FramePerf.Ms(FramePerf.Slot.PHead) / fr:0.00} props {FramePerf.Ms(FramePerf.Slot.PProps) / fr:0.00} | " +
                        $"fighter: move {FramePerf.Ms(FramePerf.Slot.FMove) / fr:0.00} hits {FramePerf.Ms(FramePerf.Slot.FHits) / fr:0.00} | capes {Cape.Ticks * 1000.0 / System.Diagnostics.Stopwatch.Frequency / fr:0.00} ({Object.FindObjectsByType<Cape>(FindObjectsSortMode.None).Length})");
                    Log($"LOOP {Time.time - t0:0}s ms per frame: physics {FramePerf.Ms(FramePerf.Slot.Fixed) / fr:0.0} update {FramePerf.Ms(FramePerf.Slot.Update) / fr:0.0} " +
                        $"lateupdate {FramePerf.Ms(FramePerf.Slot.PreLate) / fr:0.0} render {FramePerf.Ms(FramePerf.Slot.PostLate) / fr:0.0}; batches {FramePerf.Batches} setpass {FramePerf.SetPass} tris {FramePerf.Tris / 1000}k gc {FramePerf.GcBytes / 1024}KB; cap {Application.targetFrameRate} vsync {QualitySettings.vSyncCount} " +
                        $"sparks {Object.FindObjectsByType<SparkParticle>(FindObjectsSortMode.None).Length} blood {Object.FindObjectsByType<BloodPool>(FindObjectsSortMode.None).Length} " +
                        $"weapons {Object.FindObjectsByType<Weapon>(FindObjectsSortMode.None).Length} renderers {Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Length}");
                    FramePerf.Reset(); Cape.Ticks = 0; diagFrames = 0; diagTime = 0f;
                }
                yield return null;
            }
            pl.Move(Vector3.zero);
            Fighter.AnyAttackStarted -= onAttack;
            FramePerf.On = false;
            Log($"CROWD most persians out of the host at once {maxAtLine} (expected >= 32), at the shields {maxAtShields} (expected ~ 28-38)");
            Log($"BATTLE over={man.MatchOver} won={man.PlayerWon} after {Time.time - t0:0} s, waves cleared {man.WavesCleared}/{Prologue.Waves.Length}, down {man.EnemiesDown}, " +
                $"player kills {man.PlayerKills}, allies alive {boot.Allies.FindAll(a => a.IsAlive).Count}/{boot.Allies.Count}, stage={dir.Now} (expected CallToCamp)");
            yield return Wait(4f); // the line walks back to its places
            float off = 0f; int offI = -1;
            for (int ai = 0; ai < boot.Allies.Count; ai++)
            {
                Vector3 dv = boot.Allies[ai].transform.position - boot.AllyPosts[ai]; dv.y = 0f;
                if (dv.magnitude > off) { off = dv.magnitude; offI = ai; }
            }
            Log($"POSTS farthest hoplite from his place after the battle {off:0.0} m (expected < 1.5)");
            if (offI >= 0)
            {
                var fa = boot.Allies[offI];
                var fai = fa.GetComponent<EnemyAI>();
                Log($"POSTS that one: #{offI} rank {(offI < boot.AllyRanks.Count ? boot.AllyRanks[offI] : -1)} at {fa.transform.position} post {boot.AllyPosts[offI]} weapon {(fa.CurrentWeapon != null ? fa.CurrentWeapon.Stats.Name : "none")} ai {(fai != null && fai.enabled)} state {fa.State} phalanx {(Phalanx.Instance != null && Phalanx.Instance.Has(fa))}");
            }
            Log($"LINE before contact moved {earlyAllyAhead:0.0} m (expected < 1), farthest ahead in the fight {maxAllyAhead:0.0} m (expected < 9); persians into the sea {dir.Fell}");
            Log($"LINE the one who moved early: {earlyWho}");
            Log($"RANKS behind struck {dir.RearStrikes} times over the front men (expected > 0); rows sent {dir.Companies} (expected {Prologue.StreamTotal / Prologue.RowSize}); volleys {ArrowVolley.Instance?.Volleys} (expected >= 2); persian kicks {kicks} (expected 0)");
            Log($"PERF mean {frames / Mathf.Max(1f, Time.unscaledTime - tFps):0} fps, worst second {worstFps:0} fps, most fighters at once {maxFighters}, bodies cleared away {dir.Cleared}");
            yield return Wait(1.5f);
            yield return Shot("04_tras_la_batalla");

            // the player walks to the sea cliff: the invisible rail stops him at the edge
            float minZ = 99f;
            for (float t = 0f; t < 5f; t += Time.deltaTime)
            {
                pl.Move(Vector3.back); pl.SetFacing(Vector3.back);
                minZ = Mathf.Min(minZ, pl.transform.position.z);
                yield return null;
            }
            pl.Move(Vector3.zero);
            Log($"EDGE player stopped at z={minZ:0.0} y={pl.transform.position.y:0.0} (cliff at {Prologue.CliffZ}, expected z > {Prologue.CliffZ} and y ~ 0)");
            // some seconds after the last Persian fell: the weapons of the fallen are gone
            Log($"CLEANUP weapons left on the ground {Weapon.GroundWeapons.Count} (expected < 10), persians killed by the arrows {(ArrowVolley.Instance != null ? ArrowVolley.Instance.PersiansKilled : -1)} (expected > 0)");
            cam.FocusOverride = pl.transform.position + Vector3.up; cam.Distance = 6f; cam.Pitch = 20f; cam.Yaw = 180f;
            yield return Wait(0.6f);
            yield return Shot("04b_borde_del_acantilado");
            cam.FocusOverride = null; cam.Distance = 7f; cam.Pitch = 30f;
            for (float t = 0f; t < 8f && Vector3.Distance(pl.transform.position, Prologue.PlayerStart) > 1f; t += Time.deltaTime)
            {
                Vector3 to = Prologue.PlayerStart - pl.transform.position; to.y = 0f; pl.SetFacing(to); pl.Move(to.normalized); yield return null;
            }

            // to Leonidas
            var lp = dir.Leonidas.transform.position;
            Vector3 gap = new Vector3(Prologue.WallX - 1.5f, 0f, 0f);
            bool through = pl.transform.position.x < Prologue.WallX;
            for (float t = 0f; t < 40f && Vector3.Distance(pl.transform.position, lp) > 2.2f; t += Time.deltaTime)
            {
                if (!through && Mathf.Abs(pl.transform.position.x - gap.x) < 1f && Mathf.Abs(pl.transform.position.z) < 1.5f) through = true;
                Vector3 goal = through ? lp : gap;
                Vector3 to = goal - pl.transform.position; to.y = 0f; pl.SetFacing(to); pl.Move(to.normalized); yield return null;
            }
            pl.Move(Vector3.zero);
            yield return Wait(0.5f);
            dir.TakeLetter();
            cam.FocusOverride = (pl.transform.position + lp) * 0.5f + Vector3.up * 1.4f; cam.Distance = 4.5f; cam.Pitch = 10f;
            cam.Yaw = Quaternion.LookRotation(Vector3.Cross(Vector3.up, lp - pl.transform.position)).eulerAngles.y;
            yield return Wait(2f);
            yield return Shot("05_leonidas");
            {
                var gh = Object.FindAnyObjectByType<GameHUD>();
                var db = gh != null ? gh.Dialogue : null;
                var ptex = db != null ? Portraits.Get(db.Speaker) as RenderTexture : null;
                if (ptex != null)
                {
                    var prevRt = RenderTexture.active; RenderTexture.active = ptex;
                    var rd = new Texture2D(ptex.width, ptex.height, TextureFormat.RGBA32, false); rd.ReadPixels(new Rect(0, 0, ptex.width, ptex.height), 0, 0); rd.Apply();
                    RenderTexture.active = prevRt;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_prologue_05b_retrato.png"), rd.EncodeToPNG());
                    var lf = DialogueBox.FindFighter("LEONIDAS");
                    var lrig = lf != null ? lf.GetComponentInChildren<HumanoidRig>() : null;
                    Log($"PORTRAIT leonidas at {lf?.transform.position} forward {lf?.transform.forward} head {(lrig != null ? lrig.Bones[6].position.ToString() : "?")} center px {rd.GetPixel(48, 48)}");
                    Color32 bg = rd.GetPixel(1, 1); int bodyPx = 0; foreach (var c32 in rd.GetPixels32()) if (c32.a > 0 && Mathf.Abs(c32.r - bg.r) + Mathf.Abs(c32.g - bg.g) + Mathf.Abs(c32.b - bg.b) > 30) bodyPx++;
                    Log($"PORTRAIT face {ptex.width}x{ptex.height}: {bodyPx * 100 / (ptex.width * ptex.height)}% of it is the face, not the background (expected > 25)");
                }
                Log($"DIALOGUE box shown={db != null && db.Visible} speaker={db?.Speaker} portrait={(db != null ? Portraits.Get(db.Speaker) : null)?.name} line='{db?.Text}' (expected LEONIDAS with a portrait)");
                var probe = new Texture2D(300, 200, TextureFormat.RGBA32, false);
                var pcol = new Color32[300 * 200];
                for (int i = 0; i < pcol.Length; i++) pcol[i] = (i % 300) < 50 || (i % 300) >= 250 ? new Color32(0, 0, 255, 255) : new Color32(200, 120, 40, 255);
                probe.SetPixels32(pcol); probe.Apply();
                var cr = Portraits.Crunch(probe);
                Color32 mid = cr.GetPixel(48, 48), edge = cr.GetPixel(1, 48);
                Log($"PORTRAIT picture 300x200 -> {cr.width}x{cr.height}, middle {mid.r},{mid.g},{mid.b} (expected ~200,120,40), edge {edge.r},{edge.g},{edge.b} (expected not blue: cropped square)");
            }
            for (float t = 0f; t < 25f && dir.Now == PrologueDirector.Stage.Talking; t += Time.deltaTime) yield return null;
            cam.FocusOverride = null; cam.Distance = 7f; cam.Pitch = 30f;
            Log($"LETTER has it={Prologue.HasLetter} stage={dir.Now} (expected Road)");

            // west along the road
            float tr = Time.time;
            Vector3 lastP = pl.transform.position; float checkAt = Time.time + 1f, sideUntil = -1f;
            while (dir.Now == PrologueDirector.Stage.Road && Time.time - tr < 40f)
            {
                Vector3 to = Prologue.ExitSpot - pl.transform.position; to.y = 0f;
                // somebody in the way (a hoplite, the fire): step aside a moment, as a player would
                if (Time.time >= checkAt)
                {
                    if ((pl.transform.position - lastP).magnitude < 0.5f) sideUntil = Time.time + 0.8f;
                    lastP = pl.transform.position; checkAt = Time.time + 1f;
                }
                if (Time.time < sideUntil) to = Vector3.Cross(Vector3.up, to.normalized) + to.normalized * 0.3f;
                pl.SetFacing(to); pl.Move(to.normalized);
                if (Time.time - tr > 4f && Time.time - tr - Time.deltaTime <= 4f) yield return Shot("06_camino_al_oeste");
                yield return null;
            }
            pl.Move(Vector3.zero);
            yield return Wait(1f);
            yield return Shot("07_fin_del_prologo");
            Log($"ROAD reached after {Time.time - tr:0} s stage={dir.Now} (expected Done)");
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-thench1") >= 0)
            {
                // on from the end of the prologue, as the player does (E at the end): into chapter I
                dir.SendMessage("Leave");
                float t1 = Time.realtimeSinceStartup;
                while (Chapter1Director.Instance == null && Time.realtimeSinceStartup - t1 < 60f) yield return null;
                yield return Wait(4f);
                var b2 = FindAnyObjectByType<ArenaBootstrap>();
                var p2 = b2 != null ? b2.Player : null;
                Vector3 at = p2 != null ? p2.transform.position : Vector3.zero;
                Log($"CHAPTER I after the prologue: director={Chapter1Director.Instance != null} chapter active={Chapter1.Active} prologue active={Prologue.Active} journey active={Journey.Active} scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} player at {at} start {Chapter1.StartPos} grounded={p2 != null && p2.IsGrounded} hp {(p2 != null ? p2.Health.Normalized : 0f):0.00} card up={Gladiator.UI.ScreenCard.Showing} timeScale={Time.timeScale} took {Time.realtimeSinceStartup - t1:0.0} s");
                yield return Shot("08_capitulo_1");
            }
            Log("DONE");
            yield return Wait(0.5f);
            Application.Quit(0);
        }
    }
}
