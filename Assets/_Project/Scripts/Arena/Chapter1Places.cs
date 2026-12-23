using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The places of chapter I's map, as bare sets (nobody lives in them yet): Leonidas' camp, the sanctuary of Artemis,
    /// the Mycenaean ruins, the caves, the bandits' camp, the refugees, the village, the fishing port, the watchtowers,
    /// the gates of Boeotia, Thebes behind its walls, and the lookouts and signposts along the roads.
    /// </summary>
    /// <summary>Something in chapter I one uses with E: a chest (it opens: see Chapter1Loot), a bed on the floor (sleep), a bench (sit).</summary>
    public class Ch1Thing
    {
        public string Kind;      // "chest", "bed", "bench"
        public string Where;     // the place it is in (for the logs and the tests)
        public Vector3 Pos;      // its middle, on the ground
        public Pose Seat;        // bed, bench: where the body goes
        public Vector3 Stand;    // and where one stands up again
        public Transform Lid;    // chest
        public bool Open;
        /// <summary>A chest a boss guards: when the boss comes back, its loot does not (for when chests hold loot).</summary>
        public bool Boss;
        /// <summary>Chest: its name in the save ("place#n") and the side its lock faces (where what it holds is put down).</summary>
        public string Key;
        public Vector3 Front;
    }

    /// <summary>A man of the camp: where he is, which way he looks, whether he sits by a fire, who he is.</summary>
    public struct Ch1Folk { public Vector3 At, Face; public bool Sit, Ally; public string Name; public string Kind; public Vector3 From; public int Door; } // Kind: "spartan", "ally", "hunter", "refugee", "fisher" (From: the door of his house he comes out of; Door: its index in PortDoors)

    public static partial class Chapter1Places
    {
        /// <summary>The chests, beds and benches of the map.</summary>
        public static readonly List<Ch1Thing> Things = new List<Ch1Thing>();
        /// <summary>The Spartans and the allied Greeks in Leonidas' camp.</summary>
        public static readonly List<Ch1Folk> Folk = new List<Ch1Folk>();
        /// <summary>The doors of the fishermen's houses (their hinges: they open when the people come out).</summary>
        public static readonly List<Transform> PortDoors = new List<Transform>();
        /// <summary>The fishermen's homes (the coliseum town's houses): every storey, to hide the roof of the one the
        /// player is in.</summary>
        public static readonly List<Gladiator.Town.HouseInterior> PortHomes = new List<Gladiator.Town.HouseInterior>();
        static readonly List<Gladiator.Town.TownLot> portLots = new List<Gladiator.Town.TownLot>();
        /// <summary>The fires of the sanctuary's braziers (lit once the goddess is back).</summary>
        public static readonly List<GameObject> SanctuaryFlames = new List<GameObject>();
        /// <summary>The houses of the port (for the tests).</summary>
        public static int PortHouses;
        /// <summary>The village: its homes (built like the port's), their doors, and what is laid over it: the Persians' work
        /// (fires, smoke, wreckage) while they hold it, the villagers' (their market, things put right) once it is rebuilt.</summary>
        public static readonly List<Transform> VillageDoors = new List<Transform>();
        static readonly List<Gladiator.Town.TownLot> villageLots = new List<Gladiator.Town.TownLot>();
        public static int VillageHomes;
        public static GameObject VillageRuin, VillageFixed;
        static string where = "";
        static Transform root, models, cols;
        static System.Random rng;
        static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        static MeshBuilder stone, wood, plaster, roof, cloth, dark, rocks;
        /// <summary>How deep under the land the cave and the crypt are built (one goes into them through their doors).</summary>
        public const float Under = -500f;
        /// <summary>Points of the places for the ones who live in them (doors, where the enemies stand).</summary>
        public static readonly Dictionary<string, Vector3> Marks = new Dictionary<string, Vector3>();
        static void Mark(string k, float x, float y, float z) => Marks[k] = W(x, y, z);
        static Vector3 o;      // the place being built
        static float turn;     // and which way it faces (degrees)

        static readonly Color Grey = new Color(0.62f, 0.6f, 0.55f), Marble = new Color(0.9f, 0.88f, 0.82f), Timber = new Color(0.52f, 0.38f, 0.25f), Tile = new Color(0.68f, 0.33f, 0.21f);
        static readonly Color[] Walls = { new Color(0.86f, 0.78f, 0.63f), new Color(0.8f, 0.68f, 0.52f), new Color(0.9f, 0.85f, 0.75f), new Color(0.74f, 0.62f, 0.48f) };

        static Color J(Color c, float j = 0.07f) { float k = 1f + R(-j, j); return new Color(c.r * k, c.g * k, c.b * k, 1f); }
        static Vector3 W(float x, float y, float z) => o + Quaternion.Euler(0f, turn, 0f) * new Vector3(x, y, z);
        static Quaternion Q(float yaw = 0f, float pitch = 0f, float roll = 0f) => Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(pitch, yaw, roll);

        static void Box(MeshBuilder b, float x, float y, float z, float sx, float sy, float sz, Color c, float yaw = 0f, bool solid = true, float pitch = 0f, float roll = 0f)
        {
            b.AddBox(W(x, y, z), new Vector3(sx, sy, sz), Q(yaw, pitch, roll), c, 0.3f);
            if (solid) PS2Spawn.BoxCollider(cols, W(x, y, z), new Vector3(sx, sy, sz), Q(yaw, pitch, roll));
        }
        static bool Model(string name, float x, float z, float tall, float yaw = 0f, Color? tint = null, float y = 0f) => ModelProps.Spawn(models, name, W(x, y, z), tall, turn + yaw, tint) != null;

        /// <summary>The ground under a point of the place, above the place's own level.</summary>
        static float G(float x, float z) { var p = W(x, 0f, z); return Chapter1Land.HeightAt(p.x, p.z) - o.y; }

        public static Vector3 Spot(string id)
        {
            foreach (var p in Chapter1Gen.Places) if (p.Id == id) { float x = Chapter1Gen.WorldX(p.X), z = Chapter1Gen.WorldZ(p.Y); return new Vector3(x, Chapter1Land.HeightAt(x, z), z); }
            return Vector3.zero;
        }

        public static void Build(Transform parent)
        {
            rng = new System.Random(480);
            Marks.Clear(); Things.Clear(); Folk.Clear(); PortDoors.Clear(); PortHomes.Clear(); portLots.Clear(); PortHouses = 0;
            VillageDoors.Clear(); villageLots.Clear(); VillageHomes = 0; VillageRuin = VillageFixed = null;
            root = new GameObject("Chapter1Places").transform; root.SetParent(parent, false);
            models = new GameObject("Models").transform; models.SetParent(root, false);
            cols = new GameObject("Colliders").transform; cols.SetParent(root, false);
            int n = 0;
            foreach (var p in Chapter1Gen.Places)
            {
                stone = new MeshBuilder(); wood = new MeshBuilder(); plaster = new MeshBuilder(); roof = new MeshBuilder(); cloth = new MeshBuilder(); dark = new MeshBuilder(); rocks = new MeshBuilder();
                o = Spot(p.Id); turn = 0f; where = p.Id;
                switch (p.Id)
                {
                    case "camp": Camp(); break;
                    case "sanctuary": Sanctuary(); break;
                    case "ruins": Ruins(); break;
                    case "caves": Caves(); break;
                    case "bandits": Bandits(); break;
                    case "refugees": Refugees(); break;
                    case "village": Village(); break;
                    case "port": Port(); break;
                    case "tower1": case "tower2": Tower(p.Id); break;
                    case "gates": Gates(); break;
                    case "thebes": Thebes(); break;
                    case "look1": turn = 90f; Lookout(); break;
                    case "look2": turn = 90f; Lookout(); break;
                    case var pc when pc.StartsWith("pcamp"): PersianCamp(p.Id); break;
                    case var bc when bc.StartsWith("bcamp"): BanditCamp(); break;
                    case var mc when mc.StartsWith("mcamp"): MercCamp(); break;
                    case "msgcamp": MsgCamp(); break;
                    case "pfort": turn = FortTurn; PersianFort(); break;
                    case "hunters": Hunters(); break;
                    case "altar": Altar(); break;
                    case "mine": turn = 180f; MineMouth(); break; // (its mouth to the north, where one comes from)
                    case "forge": turn = 90f; Forge(); break;   // (its open side to the east, to the road)
                    case "sage": turn = 225f; SageHouse(); break; // (its porch to the south-west, to the lookout)
                    case "focios": turn = 0f; AllyCamp("focios", new Color(0.5f, 0.56f, 0.4f), new Color(0.22f, 0.42f, 0.2f), "Alcmeon el focio", "Lampon el pastor", new[] { "Eupolemo", "Crisipo", "Nicandro" }); break;
                    case "corintios": turn = 0f; AllyCamp("corintios", new Color(0.82f, 0.78f, 0.68f), new Color(0.85f, 0.8f, 0.66f), "Aristeas de Corinto", "Polidamante", new[] { "Licofron", "Timoleon", "Eumelo" }); break;
                    case "locrios": turn = 0f; AllyCamp("locrios", new Color(0.7f, 0.6f, 0.42f), new Color(0.75f, 0.55f, 0.18f), "Menon el locrio", "Ctesifonte", new[] { "Anfidamante", "Onesimo", "Fedro" }); break;
                    default: continue;
                }
                // a horse or two about the land, where one would leave it
                switch (p.Id)
                {
                    case "port": HorseSomewhere(-10f, 16f, 90f); break;
                    case "tower1": HorseSomewhere(8f, -9f, 180f); break;
                    case "bandits": HorseSomewhere(0f, -24f, 0f); HorseSomewhere(6f, -26f, 20f); break;
                    case "village": HorseSomewhere(-6f, 2f, 90f); break;
                    case "refugees": HorseSomewhere(10f, -12f, 200f); break;
                    case "sanctuary": HorseSomewhere(0f, -18f, 160f); break;
                }
                Flush(p.Id); n++;
                if (p.Id == "tower1")
                {
                    // the catacombs under the watchtower (their far end comes up in the cliff tower)
                    stone = new MeshBuilder(); wood = new MeshBuilder(); plaster = new MeshBuilder(); roof = new MeshBuilder(); cloth = new MeshBuilder(); dark = new MeshBuilder(); rocks = new MeshBuilder();
                    o = new Vector3(o.x, Under, o.z); turn = 0f;
                    where = "catacombs";
                    Catacombs();
                    Flush("catacombs");
                }
                if (p.Id == "mine")
                {
                    // its galleries, under the ground: a maze, and its far end past the wall
                    stone = new MeshBuilder(); wood = new MeshBuilder(); plaster = new MeshBuilder(); roof = new MeshBuilder(); cloth = new MeshBuilder(); dark = new MeshBuilder(); rocks = new MeshBuilder();
                    o = new Vector3(o.x, Under, o.z); turn = 0f;
                    where = "mine_under";
                    MineInside();
                    Flush("mine_under");
                    int gone = Chapter1Land.Instance != null ? Chapter1Land.Instance.ClearTrees(Marks["mine_out"], 12f) : 0;
                    Debug.Log($"[CH1] the old mine: {MineGhosts} ghosts' places, {gone} trees taken from before its mouth");
                }
                if (p.Id == "caves" || p.Id == "ruins")
                {
                    // and what is under them
                    stone = new MeshBuilder(); wood = new MeshBuilder(); plaster = new MeshBuilder(); roof = new MeshBuilder(); cloth = new MeshBuilder(); dark = new MeshBuilder(); rocks = new MeshBuilder();
                    o = new Vector3(o.x, Under, o.z); turn = 0f;
                    where = p.Id + "_under";
                    if (p.Id == "caves") CaveInside(); else Crypt();
                    Flush(p.Id + "_under");
                    if (p.Id == "ruins")
                    {
                        // the far end of the fort under the ground comes out on the mountain: a mouth in the slope
                        stone = new MeshBuilder(); wood = new MeshBuilder(); plaster = new MeshBuilder(); roof = new MeshBuilder(); cloth = new MeshBuilder(); dark = new MeshBuilder(); rocks = new MeshBuilder();
                        var (at, yaw) = CryptMouthSpot(Spot("ruins"));
                        o = at; turn = yaw; where = "ruins_exit";
                        CryptMouth();
                        Flush("ruins_exit");
                        // the pines keep away from the mouth and from the slope in front of it
                        int gone = Chapter1Land.Instance != null ? Chapter1Land.Instance.ClearTrees(Marks["crypt2_out"], 11f) + Chapter1Land.Instance.ClearTrees(W(0f, 0f, -12f), 9f) : 0;
                        Debug.Log($"[CH1] the mountain's mouth: {gone} trees taken away from before it");
                    }
                }
            }
            stone = new MeshBuilder(); wood = new MeshBuilder(); plaster = new MeshBuilder(); roof = new MeshBuilder(); cloth = new MeshBuilder(); dark = new MeshBuilder(); rocks = new MeshBuilder();
            Signs();
            Flush("signs");
            Debug.Log($"[CH1] signs: {SignsMoved} signposts and milestones moved off the roads");
            stone = new MeshBuilder(); wood = new MeshBuilder(); plaster = new MeshBuilder(); roof = new MeshBuilder(); cloth = new MeshBuilder(); dark = new MeshBuilder(); rocks = new MeshBuilder();
            Wall();
            stone = new MeshBuilder(); wood = new MeshBuilder(); plaster = new MeshBuilder(); roof = new MeshBuilder(); cloth = new MeshBuilder(); dark = new MeshBuilder(); rocks = new MeshBuilder();
            FallsCave();
            Flush("falls_cave");
            BloodTrail();
            Debug.Log($"[CH1] places built: {n}, {cols.childCount} colliders, {models.childCount} models; {Things.Count} things to use, {Folk.Count} men in the camp; a tent of 3.4 m is {ModelProps.SizeOf("canvas_tent", 3.4f)}");
        }

        static void Flush(string id) => FlushTo(root, id);
        static void FlushTo(Transform parent, string id)
        {
            void F(MeshBuilder b, string k, Material m) { if (b.VertexCount > 0) PS2Spawn.Mesh(parent, id + "_" + k, b.Build(id + "_" + k), Vector3.zero, m); }
            F(stone, "stone", Chapter1Land.Painted("ch1_stone", Chapter1Land.Grey(PS2Textures.Stone)));
            F(rocks, "rocks", Chapter1Land.Painted("ch1_rock", Chapter1Land.Grey(PS2Textures.Sand)));
            F(wood, "wood", Chapter1Land.Painted("ch1_wood", Chapter1Land.Grey(PS2Textures.Wood)));
            F(plaster, "plaster", Chapter1Land.Painted("ch1_plaster", Chapter1Land.Grey(PS2Textures.Sand)));
            F(roof, "roof", Chapter1Land.Painted("ch1_roof", Chapter1Land.Grey(PS2Textures.Cloth)));
            F(cloth, "cloth", Chapter1Land.Painted("ch1_cloth", Chapter1Land.Grey(PS2Textures.Cloth)));
            F(dark, "dark", Chapter1Land.Painted("ch1_dark", Chapter1Land.Grey(PS2Textures.Sand)));
        }

        // ------------------------------------------------------------------ pieces
        /// <summary>A ring of sharpened stakes round the place; <paramref name="gate"/>: the opening's direction (degrees, 180 south).</summary>
        static void Palisade(float rad, float gate, float gateWidth, float tall)
        {
            int n = Mathf.RoundToInt(rad * 2f * Mathf.PI / 1.05f);
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / n, off = Mathf.Abs(Mathf.DeltaAngle(a, gate)) * Mathf.Deg2Rad * rad;
                if (off < gateWidth * 0.5f) continue;
                float x = Mathf.Sin(a * Mathf.Deg2Rad) * rad, z = Mathf.Cos(a * Mathf.Deg2Rad) * rad, y = G(x, z), t = tall * R(0.9f, 1.1f);
                wood.AddBox(W(x, y + t * 0.5f - 0.4f, z), new Vector3(0.95f, t + 0.8f, 0.6f), Q(a, R(-2f, 2f), R(-2f, 2f)), J(Timber, 0.14f));
                wood.AddBox(W(x, y + t + 0.1f, z), new Vector3(0.5f, 0.6f, 0.5f), Q(a + 45f), J(Timber * 1.1f, 0.1f));
                if (i % 4 == 0) PS2Spawn.BoxCollider(cols, W(x, y + 2f, z), new Vector3(4.6f, 5f, 0.8f), Q(a));
            }
        }

        static void Fire(float x, float z, float tall = 0.8f) => FireAt(x, G(x, z), z, tall);
        static void FireAt(float x, float y, float z, float tall = 0.8f)
        {
            Model("campfire", x, z, tall, R(0f, 360f), null, y);
            var l = new GameObject("Fire").AddComponent<Light>();
            l.transform.SetParent(models, false); l.transform.position = W(x, y + 1.2f, z);
            l.type = LightType.Point; l.range = 10f; l.intensity = 1.5f; l.color = new Color(1f, 0.62f, 0.3f); l.shadows = LightShadows.None;
            l.gameObject.AddComponent<TorchFlicker>().Light = l;
            l.GetComponent<TorchFlicker>().BaseIntensity = 1.5f;
            PS2Spawn.BoxCollider(cols, W(x, y + 0.3f, z), new Vector3(1.2f, 0.6f, 1.2f));
            Things.Add(new Ch1Thing { Kind = "fire", Where = where, Pos = W(x, y, z), Stand = W(x, y, z) });
        }

        static void Tent(float x, float z, float yaw, float tall, Color tint, bool persian = false)
        {
            float y = G(x, z);
            string name = persian ? "persian_tent" : "canvas_tent";
            var go = ModelProps.Spawn(models, name, W(x, y, z), tall, turn + yaw, tint);
            if (go == null) return;
            // the cloth itself is solid: one walks in by the door
            var solid = ModelProps.SolidMesh(name);
            if (solid != null) go.AddComponent<MeshCollider>().sharedMesh = solid;
            else { var s = ModelProps.SizeOf(name, tall); PS2Spawn.BoxCollider(cols, W(x, y + tall * 0.42f, z), new Vector3(s.x * 0.85f, tall * 0.84f, s.z * 0.8f), Q(yaw)); }
        }

        static void House(float x, float z, float yaw, float w, float d, float h, bool big = false)
        {
            float y = G(x, z);
            if (ModelProps.SpawnBox(models, big ? "greek_house_big" : "greek_house", W(x, y - 0.1f, z), w, h + 1.5f, d, turn + yaw, J(Color.white, 0.06f)) != null)
                PS2Spawn.BoxCollider(cols, W(x, y + h * 0.5f, z), new Vector3(w * 0.92f, h, d * 0.92f), Q(yaw));
            else { Box(plaster, x, y + h * 0.5f, z, w, h, d, J(Walls[rng.Next(Walls.Length)]), yaw); Box(roof, x, y + h + 0.2f, z, w + 0.6f, 0.4f, d + 0.6f, J(Tile), yaw, false); }
        }

        static void Column(float x, float y, float z, float rad, float tall, Color c)
        {
            stone.AddBox(W(x, y + 0.15f, z), new Vector3(rad * 2.6f, 0.3f, rad * 2.6f), Q(), c);
            for (int k = 0; k < 2; k++) stone.AddBox(W(x, y + tall * 0.5f, z), new Vector3(rad * 1.75f, tall, rad * 1.75f), Q(k * 45f), c, 0.3f);
            stone.AddBox(W(x, y + tall, z), new Vector3(rad * 2.7f, 0.35f, rad * 2.7f), Q(), c);
            PS2Spawn.BoxCollider(cols, W(x, y + tall * 0.5f, z), new Vector3(rad * 2f, tall, rad * 2f), Q());
        }

        // ------------------------------------------------------------------ the places
        static void Camp()
        {
            Palisade(62f, 180f, 12f, 4.2f);
            // the gate: two towers of timber, the lambda's red banners
            foreach (float s in new[] { -1f, 1f })
            {
                float gx = s * 8.5f, gz = -61f, gy = G(gx, gz);
                foreach (float a in new[] { -1.3f, 1.3f }) foreach (float b in new[] { -1.3f, 1.3f }) Box(wood, gx + a, gy + 3.2f, gz + b, 0.4f, 7.4f, 0.4f, J(Timber), 0f);
                Box(wood, gx, gy + 5.2f, gz, 3.6f, 0.25f, 3.6f, J(Timber * 1.1f)); Box(wood, gx, gy + 7.1f, gz, 4f, 0.25f, 4f, J(Timber * 0.9f), 0f, false);
                Box(cloth, gx, gy + 3.6f, gz - 1.6f, 1.8f, 2.8f, 0.06f, new Color(0.62f, 0.1f, 0.08f), 0f, false);
                Model("bronze_brazier", s * 5f, -56f, 1.5f, 0f, null, G(s * 5f, -56f));
                Box(cloth, s * 4f + R(-0.2f, 0.2f), G(s * 4f, -50f) + 3.5f, -50f, 0.06f, 1.4f, 1.8f, new Color(0.62f, 0.1f, 0.08f), 0f, false);
                Box(wood, s * 4f, G(s * 4f, -50f) + 2.2f, -49f, 0.14f, 4.6f, 0.14f, J(Timber), 0f, false);
            }
            // Leonidas' tent at the back, the hoplites' in two rows, the fires between
            Tent(0f, 34f, 0f, 7f, new Color(0.95f, 0.55f, 0.48f));
            Furnish(0f, 34f, 0f, 7f, true);
            for (int k = 0; k < 5; k++) foreach (float s in new[] { -1f, 1f }) { Tent(s * (27f + (k % 2) * 5f), 24f - k * 15f, s * 90f, 4.2f, J(new Color(1f, 0.95f, 0.85f), 0.05f)); Furnish(s * (27f + (k % 2) * 5f), 24f - k * 15f, s * 90f, 4.2f, false); }
            // the men of the camp: by the fires, at the gate, at the racks; and the allied Greeks (Thespians)
            void Man(float x, float z, float fx, float fz, bool sit, bool ally, string name) => Folk.Add(new Ch1Folk { At = W(x, G(x, z) + 0.15f, z), Face = Quaternion.Euler(0f, turn, 0f) * new Vector3(fx, 0f, fz), Sit = sit, Ally = ally, Name = name, Kind = ally ? "ally" : "spartan" });
            for (int k = 0; k < 3; k++) { float a = (k * 120f + 30f) * Mathf.Deg2Rad; Man(Mathf.Sin(a) * 2.7f, 8f + Mathf.Cos(a) * 2.7f, -Mathf.Sin(a), -Mathf.Cos(a), true, false, k == 0 ? "Dienekes" : "Hoplita espartano"); }
            foreach (float s in new[] { -1f, 1f })
            {
                for (int k = 0; k < 2; k++) { float a = (k * 150f + (s > 0f ? 200f : 20f)) * Mathf.Deg2Rad; Man(s * 15f + Mathf.Sin(a) * 2.6f, -14f + Mathf.Cos(a) * 2.6f, -Mathf.Sin(a), -Mathf.Cos(a), true, s > 0f, s > 0f ? "Aliado tespio" : "Hoplita espartano"); }
                Man(s * 4.5f, -58.5f, 0f, -1f, false, false, "Centinela espartano");
                Man(s * 14f, 11.2f, 0f, -1f, false, s > 0f, s > 0f ? "Aliado tespio" : "Hoplita espartano");
                Man(s * 5f, 30f, 0f, -1f, false, false, s < 0f ? "Agis, guardia de Leonidas" : "Guardia de Leonidas");
            }
            Fire(0f, 8f, 1.1f); Fire(-15f, -14f); Fire(15f, -14f);
            foreach (float s in new[] { -1f, 1f })
            {
                Model("weapon_rack", s * 14f, 14f, 1.9f, s * 60f, null, G(s * 14f, 14f));
                Model("crates_sacks", s * 20f, 36f, 1.3f, R(0f, 90f), null, G(s * 20f, 36f));
                Model("supply_cart", s * 33f, 40f, 2.1f, s * 35f, null, G(s * 33f, 40f));
                Model("bronze_brazier", s * 7f, 26f, 1.4f, 0f, null, G(s * 7f, 26f));
            }
            // four horses at the rail inside the gate (one for each of the companions, when they play together)
            for (int k = 0; k < 4; k++) Horse(9f, -20f - k * 7f, 205f);
            for (int k = 0; k < 6; k++) Model("greek_amphora", -38f + R(-3f, 3f), 20f + R(-4f, 4f), 0.9f, R(0f, 360f), null, 0f);
        }

        /// <summary>A horse at its rail somewhere near (<paramref name="px"/>, <paramref name="pz"/>): the first spot round
        /// it, ring by ring, that is fairly flat, above the water and clear of anything built.</summary>
        static void HorseSomewhere(float px, float pz, float yaw)
        {
            Physics.SyncTransforms();
            for (int ring = 0; ring < 9; ring++)
                for (int k = 0; k < (ring == 0 ? 1 : 8); k++)
                {
                    float a = (k * 45f + ring * 20f) * Mathf.Deg2Rad, r = ring * 3f, x = px + Mathf.Sin(a) * r, z = pz + Mathf.Cos(a) * r;
                    float lo = 1e9f, hi = -1e9f;
                    foreach (var q in new[] { new Vector2(-1.4f, -1.8f), new Vector2(5.4f, -1.8f), new Vector2(-1.4f, 2.2f), new Vector2(5.4f, 2.2f), new Vector2(2f, 0f), new Vector2(0f, 0f) })
                    { float g = G(x + q.x, z + q.y); lo = Mathf.Min(lo, g); hi = Mathf.Max(hi, g); }
                    if (hi - lo > 0.9f || lo + o.y < 0.6f) continue;
                    if (Physics.CheckBox(W(x + 2f, hi + 1.4f, z + 0.2f), new Vector3(3.5f, 0.95f, 2.2f), Q(), ~0, QueryTriggerInteraction.Ignore)) continue;
                    Horse(x, z, yaw);
                    if (Chapter3.Active) Chapter3Land.Instance?.ClearTrees(W(x + 2f, 0f, z), 4.5f);
                    else if (Chapter1Land.Instance != null) Chapter1Land.Instance.ClearTrees(W(x + 2f, 0f, z), 4.5f);
                    Debug.Log($"[CH1] a horse at {where}, {r:0} m from where it was meant");
                    return;
                }
            Debug.Log($"[CH1] no room for a horse at {where}");
        }

        /// <summary>A horse at a hitching rail, for whoever wants to ride.</summary>
        static void Horse(float x, float z, float yaw)
        {
            float y = G(x, z);
            var at = W(x, y, z);
            var horse = ModelProps.Spawn(models, "horse", at, 2.05f, turn + yaw, new Color(0.62f, 0.5f, 0.44f));
            if (horse == null) return;
            AnimalLife.Add(horse, "horse", AnimalLife.Kind.Tethered);
            Gladiator.Combat.HorseRide.Make(horse, PS2Spawn.BoxCollider(cols, at + Vector3.up * 0.8f, new Vector3(0.7f, 1.6f, 1.9f), Q(yaw)));
            // the rail, a trough of water and a heap of hay beside it
            foreach (float s in new[] { -1.4f, 1.4f }) Box(wood, x + s + 2.6f, y + 0.6f, z + 1.6f, 0.2f, 1.4f, 0.2f, J(Timber));
            Box(wood, x + 2.6f, y + 1.1f, z + 1.6f, 3.4f, 0.16f, 0.16f, J(Timber));
            Model("haystack", x + 4.4f, z - 0.6f, 1.3f, R(0f, 360f), null, G(x + 4.4f, z - 0.6f));
        }

        static void Sanctuary()
        {
            turn = 180f; // its front to the south, towards the road
            float y = 0f;
            for (int k = 0; k < 3; k++) Box(stone, 0f, y + 0.2f + k * 0.4f, 0f, 22f - k * 1.2f, 0.4f, 15f - k * 1.2f, J(Marble, 0.03f));
            for (int i = 0; i < 6; i++) foreach (float s in new[] { -1f, 1f }) Column(-8.4f + i * 3.36f, 1.2f, s * 5f, 0.48f, 6.2f, Marble);
            foreach (float s in new[] { -1f, 1f }) foreach (float z in new[] { -1.8f, 1.8f }) Column(s * 8.4f, 1.2f, z, 0.48f, 6.2f, Marble);
            Box(stone, -2f, 4.2f, 0f, 9.5f, 6f, 5.6f, Marble * 0.93f);
            Box(stone, 0f, 7.9f, 0f, 19.4f, 0.8f, 12.4f, Marble, 0f, false);
            foreach (float s in new[] { -1f, 1f }) Box(roof, 0f, 9.2f, s * 3.15f, 20f, 0.25f, 6.7f, J(Tile), 0f, false, s * 16f);
            foreach (float s in new[] { -1f, 1f }) for (int k = 0; k < 4; k++) Box(stone, s * 9.5f, 8.5f + k * 0.4f, 0f, 0.4f, 0.4f, 12f * (1f - k * 0.24f), Marble, 0f, false);
            // the goddess' pedestal between the cella and the front columns: empty (the Persians took her)
            Box(stone, 0f, 1.2f + 0.65f, 3.9f, 1.4f, 1.3f, 1.2f, J(Marble * 0.97f, 0.02f));
            Box(stone, 0f, 1.2f + 1.36f, 3.9f, 1.6f, 0.14f, 1.4f, J(Marble, 0.02f), 0f, false);
            Box(stone, 0f, 1.2f + 0.08f, 3.9f, 1.7f, 0.16f, 1.5f, J(Marble, 0.02f), 0f, false);
            Mark("artemis_pedestal", 0f, 1.2f + 1.43f, 3.9f);
            Things.Add(new Ch1Thing { Kind = "pedestal", Where = where, Pos = W(0f, 1.2f, 5.1f), Stand = W(0f, 1.3f, 5.6f) });
            Model("greek_altar", 0f, 14f, 1.3f, 0f);
            // (the altar keeps its own offerings: the bowl and the fruit)
            for (int k = 0; k < 8; k++) { float lx = -7f + k * 2f; Box(plaster, lx, 0.44f, 7.1f, 0.18f, 0.08f, 0.12f, J(new Color(0.7f, 0.4f, 0.24f)), 0f, false); }
            for (int k = 0; k < 9; k++) { float x = R(-10f, 10f), z = R(8f, 18f); Box(plaster, x, G(x, z) + 0.07f, z, R(0.2f, 0.45f), 0.09f, R(0.18f, 0.35f), J(new Color(0.72f, 0.42f, 0.26f), 0.1f), R(0f, 180f), false, R(-20f, 20f)); }
            Box(wood, 6.5f, G(6.5f, 17f) + 0.2f, 17f, 1.4f, 0.1f, 0.8f, J(Timber), 30f, false, 0f, 75f); // an offering table thrown down
            // the braziers (their fire lit for the rite) and the people of the sanctuary
            SanctuaryFlames.Clear();
            foreach (float s in new[] { -1f, 1f })
            {
                Model("bronze_brazier", s * 5f, 12f, 1.4f);
                var fl = ModelProps.Spawn(models, "campfire", W(s * 5f, 1.28f, 12f), 0.45f, R(0f, 360f));
                var l = new GameObject("SanctuaryFire").AddComponent<Light>();
                l.transform.SetParent(fl != null ? fl.transform : models, true); l.transform.position = W(s * 5f, 2.2f, 12f);
                l.type = LightType.Point; l.range = 12f; l.intensity = 1.8f; l.color = new Color(1f, 0.62f, 0.3f); l.shadows = LightShadows.None;
                l.gameObject.AddComponent<TorchFlicker>().Light = l; l.GetComponent<TorchFlicker>().BaseIntensity = 1.8f;
                var go = fl != null ? fl : l.gameObject; go.SetActive(false); SanctuaryFlames.Add(go);
            }
            Person(2.4f, 12.2f, 0f, 1f, false, "priestess", "Calirroe, sacerdotisa de Artemisa");
            Person(-6.5f, 10.5f, 0.4f, 1f, false, "acolyte", "Febe, acolita");
            Person(6.6f, 9.8f, -0.4f, 1f, false, "acolyte", "Doris, acolita");
            Mark("priestess", 2.4f, 0f, 12.2f);
            Mark("sanctuary", 0f, 0f, 9f);
            foreach (float s in new[] { -1f, 1f }) { Model("cypress_tree", s * 16f, 9f, 8f, R(0f, 90f)); Model("cypress_tree", s * 16f, -9f, 7.5f, R(0f, 90f)); }
            for (int k = 0; k < 3; k++) Model("broken_column", -18f + R(-2f, 2f), -6f + k * 7f, R(1.2f, 2.2f), R(0f, 360f));
            Box(stone, 19f, 0.5f, 0f, 1.4f, 1f, 26f, J(Grey)); Box(stone, -22f, 0.5f, 0f, 1.4f, 1f, 26f, J(Grey));
        }

        static void Ruins()
        {
            // a fort of giants' stones, half fallen: the ring of its wall, the lion gate to the east, the hall's columns
            for (int i = 0; i < 46; i++)
            {
                float a = i * 360f / 46f;
                if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 9f) continue;
                float rad = 54f, x = Mathf.Sin(a * Mathf.Deg2Rad) * rad, z = Mathf.Cos(a * Mathf.Deg2Rad) * rad, y = G(x, z);
                float tall = Mathf.Max(0f, 4.6f * Chapter1Gen.Noise(i * 0.45f, 3f, 5) + R(-0.8f, 1.2f));
                if (tall < 1f) { if (R(0f, 1f) < 0.5f) Box(stone, x + R(-2f, 2f), y + 0.4f, z + R(-2f, 2f), R(1.2f, 2.2f), R(0.9f, 1.5f), R(1.1f, 1.9f), J(Grey, 0.12f), R(0f, 360f), true, R(-12f, 12f), R(-12f, 12f)); continue; }
                for (float h = 0f; h < tall; h += 1.5f) Box(stone, x + R(-0.2f, 0.2f), y + h + 0.5f, z, R(6.6f, 7.6f), 1.6f, R(2.2f, 2.9f), J(Grey, 0.1f), a + R(-3f, 3f));
            }
            // the gate
            { float a = 0f, rad = 54f, x = Mathf.Sin(a * Mathf.Deg2Rad) * rad, z = Mathf.Cos(a * Mathf.Deg2Rad) * rad, y = G(x, z); Vector3 r = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), 0f, -Mathf.Sin(a * Mathf.Deg2Rad));
              foreach (float s in new[] { -1f, 1f }) Box(stone, x + r.x * s * 3.6f, y + 2.6f, z + r.z * s * 3.6f, 2.2f, 5.8f, 2.6f, J(Grey), a);
              Box(stone, x, y + 6f, z, 10.4f, 1.5f, 2.8f, J(Grey), a); Box(stone, x, y + 7.6f, z, 4.4f, 2f, 1.4f, J(Grey * 1.08f), a, false); }
            // the hall: a platform, columns of which some still stand
            Box(stone, 0f, 0.3f, 4f, 30f, 0.6f, 22f, J(Grey * 1.05f));
            for (int i = 0; i < 5; i++) foreach (float s in new[] { -1f, 1f })
            {
                float tall = i == 2 && s > 0f ? 9.5f : i == 0 && s < 0f ? 7.5f : i == 4 ? 8.2f : R(1f, 4.5f);
                Column(-11f + i * 5.5f, 0.6f, 4f + s * 7f, 0.62f, tall, J(Marble * 0.9f));
            }
            Box(stone, 8.4f, 9.3f, 11f, 13f, 0.9f, 1.4f, J(Marble * 0.88f), 0f, false);
            Box(stone, -7.5f, 1.2f, 4f, 6.4f, 1f, 1.2f, J(Marble * 0.88f), 24f); Box(stone, 7.5f, 1.1f, -1f, 1.3f, 1.2f, 7f, J(Marble * 0.85f), -35f);
            // in the middle of the hall, the way down into the fort under the ground: a doorway of great stones over a dark stair
            {
                const float y = 0.6f;
                Color black = new Color(0.03f, 0.028f, 0.026f);
                foreach (float s in new[] { -1f, 1f }) Box(stone, s * 2.4f, y + 1.6f, 4.6f, 1.2f, 3.2f, 3.6f, J(Grey));
                Box(stone, 0f, y + 3.65f, 4.6f, 6.2f, 0.9f, 3.9f, J(Grey * 1.05f));
                Box(stone, 0f, y + 1.6f, 6.7f, 6f, 3.2f, 0.6f, J(Grey));
                Box(dark, 0f, y + 1.5f, 5.2f, 3.6f, 3f, 2.4f, black, 0f, false);
                Mark("ruins", 0f, 0f, 0f);
                Mark("crypt_door", 0f, y, 3.4f);
                CryptRubbleOut = Rubble("CryptRubbleOut", new Vector3(0f, y, 3.8f), 3.6f, 3.2f, 2.6f, 16);
                Mark("crypt_out", 0f, y + 0.2f, 0.8f);
                for (int k = 0; k < 7; k++) { float a = k * 51f + 20f, d = k % 2 == 0 ? 15f : 30f; float gx = Mathf.Sin(a * Mathf.Deg2Rad) * d, gz = Mathf.Cos(a * Mathf.Deg2Rad) * d; Mark("ghost" + k, gx, G(gx, gz) + 0.9f, gz); }
            }
            for (int k = 0; k < 9; k++) { float a = R(0f, 6.28f), d = R(16f, 46f); Model("broken_column", Mathf.Cos(a) * d, Mathf.Sin(a) * d, R(1.2f, 2.8f), R(0f, 360f), null, G(Mathf.Cos(a) * d, Mathf.Sin(a) * d)); }
            for (int k = 0; k < 22; k++) { float a = R(0f, 6.28f), d = R(14f, 48f), x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d; if (Mathf.Abs(x) < 7f && z < -10f) continue; float s = R(0.7f, 1.7f); Box(stone, x, G(x, z) + s * 0.35f, z, s * 1.4f, s, s * 1.1f, J(Grey, 0.12f), R(0f, 360f), true, R(-15f, 15f), R(-15f, 15f)); }
        }

        static void Caves()
        {
            // the mouth at the foot of the mountain, in the middle of its south side: a black gap between jaws of rock.
            // The cave itself is under the ground (CaveInside), one goes in through the gap.
            const float mz = 20f;
            float y = G(0f, mz);
            Color black = new Color(0.03f, 0.028f, 0.026f);
            Box(dark, 0f, y + 2.5f, mz + 2f, 6.4f, 5.4f, 3.6f, black, 0f, false);
            PS2Spawn.BoxCollider(cols, W(0f, y + 2.5f, mz + 4.2f), new Vector3(7f, 6f, 1.2f), Q());
            foreach (float s in new[] { -1f, 1f })
            {
                Chapter1Land.RockInto(rocks, W(s * 6.6f, y - 0.6f, mz + 1.8f), 3.1f, 8.5f, R(0f, 360f), rng.Next(), 0.8f);
                Chapter1Land.RockInto(rocks, W(s * 9.5f, G(s * 9.5f, mz + 4f) - 0.6f, mz + 4f), 5f, 12f, R(0f, 360f), rng.Next(), 0.86f);
                PS2Spawn.BoxCollider(cols, W(s * 6.8f, y + 3f, mz + 1.8f), new Vector3(4.4f, 6f, 5f), Q());
            }
            MeshRoof(0f, y + 5.3f, mz + 2.2f, 4.8f, 3.4f);
            Chapter1Land.RockInto(rocks, W(0f, y + 5f, mz + 10f), 6f, 11f, R(0f, 360f), rng.Next(), 0.82f);
            // bones and torches with skulls before it: a warning
            foreach (float s in new[] { -1f, 1f }) { float ty = G(s * 4.6f, mz - 3f); Box(wood, s * 4.6f, ty + 1.2f, mz - 3f, 0.16f, 2.6f, 0.16f, J(Timber), 0f, false, 0f, s * 6f); Box(plaster, s * 4.6f, ty + 2.7f, mz - 3f, 0.34f, 0.36f, 0.38f, new Color(0.88f, 0.85f, 0.76f), R(-20f, 20f), false); }
            for (int k = 0; k < 10; k++) { float x = R(-7f, 7f), z = R(4f, mz - 1.5f); Box(plaster, x, G(x, z) + 0.06f, z, R(0.3f, 0.7f), 0.09f, 0.09f, new Color(0.86f, 0.83f, 0.74f), R(0f, 180f), false); }
            Mark("caves", 0f, 0f, 0f);
            Mark("cave_door", 0f, y, mz + 0.2f);
            Mark("cave_out", 0f, y + 0.2f, mz - 4.5f);
        }

        /// <summary>The cave under the mountain: a passage from the way out, a great chamber, a smaller one at the back.</summary>
        static void CaveInside()
        {
            Color inr = new Color(0.2f, 0.19f, 0.19f);
            void Slab(float x, float y, float z, float sx, float sy, float sz) => Box(dark, x, y, z, sx, sy, sz, J(inr, 0.18f));
            Box(dark, 0f, -0.5f, 36f, 32f, 1f, 54f, inr * 1.5f);
            // walls and roofs (the way out at z 12, the passage to 24, the chamber 24..46, the far one 46..60)
            foreach (float s in new[] { -1f, 1f }) { Slab(s * 6.5f, 3.4f, 18f, 4f, 8f, 13f); Slab(s * 13.5f, 4f, 35f, 4f, 10f, 24f); Slab(s * 9.2f, 3.6f, 24.2f, 5.4f, 9f, 2f); Slab(s * 8.4f, 3.6f, 47f, 8f, 9f, 2.4f); Slab(s * 7f, 3.2f, 54f, 3f, 8f, 14f); }
            Slab(0f, 7.2f, 18f, 17f, 2.4f, 13f); Slab(0f, 9f, 35f, 31f, 2.6f, 25f); Slab(0f, 7.4f, 54f, 17f, 2.4f, 15f); Slab(0f, 3f, 61.5f, 22f, 12f, 3f); Slab(0f, 8f, 47f, 10f, 3f, 2.4f); Slab(0f, 8.3f, 24.2f, 14f, 3f, 2f);
            Slab(0f, 4f, 11.2f, 14f, 9f, 1.6f);
            for (int k = 0; k < 26; k++) { float z = R(15f, 58f), w = z > 25f && z < 46f ? 10f : 4f, x = R(-w, w), s = R(0.5f, 1.4f); Box(dark, x, (z > 25f && z < 46f ? 7.8f : 6.1f) - s * 0.7f, z, s * 0.6f, s * 1.6f, s * 0.6f, J(inr * 1.2f, 0.2f), R(0f, 90f), false); if (Mathf.Abs(x) > 2.2f) Box(dark, x, s * 0.4f, z, s, s * 0.9f, s, J(inr * 1.3f, 0.2f), R(0f, 90f)); }
            // the gnawed bones of the wolves' den
            for (int k = 0; k < 18; k++) Box(plaster, R(-8f, 8f), 0.06f, R(28f, 58f), R(0.3f, 0.8f), 0.09f, 0.09f, new Color(0.86f, 0.83f, 0.74f), R(0f, 180f), false);
            Lamp(0f, 3f, 13.5f, new Color(0.6f, 0.7f, 0.9f), 9f, 1.1f); // the daylight of the way out
            FireAt(0f, 0f, 36f, 0.7f);
            FireAt(-3f, 0f, 53f, 0.6f);
            Chest(-5.5f, 0f, 58.2f, 170f); Things[Things.Count - 1].Boss = true; // the alpha's
            Mark("cave_exit", 0f, 0f, 13.2f);
            Mark("cave_in", 0f, 0.2f, 17.5f);
            Mark("wolf0", -5f, 0.2f, 30f); Mark("wolf1", 5f, 0.2f, 31.5f); Mark("wolf2", -5f, 0.2f, 41f); Mark("wolf3", 5.5f, 0.2f, 40f); Mark("wolf4", 0f, 0.2f, 43.5f);
            Mark("pack", 0f, 0.2f, 36f);
            Mark("alpha", 3f, 0.2f, 56f);
            Mark("hunter_body", -3.2f, 0.15f, 51f);
            Things.Add(new Ch1Thing { Kind = "body", Where = where, Pos = W(-3.2f, 0f, 51f) });
        }

        // ------------------------------------------------------------------ the old silver mine
        /// <summary>The mine's mouth at the foot of the western hills: a gallery shored with timber, boarded up and half
        /// torn open, the rails coming out of it, an overturned cart. Built facing north (one comes to it from the north).</summary>
        static void MineMouth()
        {
            float y = G(0f, 0f);
            Color black = new Color(0.03f, 0.028f, 0.026f), rail = new Color(0.3f, 0.25f, 0.2f);
            // the black of the gallery between two posts and a beam
            Box(dark, 0f, y + 1.6f, 2f, 3.4f, 3.2f, 2.2f, black, 0f, false);
            PS2Spawn.BoxCollider(cols, W(0f, y + 2f, 3.8f), new Vector3(4.6f, 4.4f, 1.2f), Q());
            foreach (float s in new[] { -1f, 1f })
            {
                Box(wood, s * 1.85f, y + 1.65f, 0.9f, 0.34f, 3.5f, 0.34f, J(Timber * 0.8f));
                Chapter1Land.RockInto(rocks, W(s * 4.1f, y - 0.8f, 2.6f), 2.4f, 6f, R(0f, 360f), rng.Next(), 0.8f);
                Chapter1Land.RockInto(rocks, W(s * 8f, G(s * 8f, 5f) - 1f, 5f), 4.6f, 8.5f, R(0f, 360f), rng.Next(), 0.86f);
                Chapter1Land.RockInto(rocks, W(s * 13f, G(s * 13f, 9f) - 1.2f, 9f), 5.5f, 7f, R(0f, 360f), rng.Next(), 0.9f);
                PS2Spawn.BoxCollider(cols, W(s * 4.6f, y + 2.5f, 3f), new Vector3(4f, 5f, 4.4f), Q());
                PS2Spawn.BoxCollider(cols, W(s * 9.5f, y + 3f, 7f), new Vector3(7f, 6f, 8f), Q());
            }
            Box(wood, 0f, y + 3.5f, 0.9f, 4.6f, 0.38f, 0.42f, J(Timber * 0.75f));
            // the hill the gallery goes into: rock over the mouth and behind it
            Chapter1Land.RockInto(rocks, W(0f, y + 2.2f, 7.5f), 4.6f, 7f, R(0f, 360f), rng.Next(), 0.82f);
            Chapter1Land.RockInto(rocks, W(0f, y - 1f, 13f), 9f, 10f, R(0f, 360f), rng.Next(), 0.88f);
            PS2Spawn.BoxCollider(cols, W(0f, y + 3f, 11f), new Vector3(14f, 6f, 10f), Q());
            // rotten boards across it, half torn away
            Box(wood, -0.7f, y + 1.1f, 0.72f, 1.7f, 0.24f, 0.07f, J(Timber * 0.6f), 0f, false, 0f, 24f);
            Box(wood, 0.9f, y + 2.4f, 0.72f, 1.5f, 0.22f, 0.07f, J(Timber * 0.6f), 0f, false, 0f, -17f);
            Box(wood, 1.4f, G(1.4f, -0.8f) + 0.05f, -0.8f, 1.6f, 0.07f, 0.24f, J(Timber * 0.6f), 30f, false);
            // the rails coming out of it, their sleepers, an overturned cart, the spoil heap
            foreach (float s in new[] { -1f, 1f }) Box(stone, s * 0.55f, G(s * 0.55f, -2.5f) + 0.06f, -2.5f, 0.09f, 0.09f, 7f, rail, 0f, false);
            for (int k = 0; k < 7; k++) Box(wood, 0f, G(0f, 0.5f - k) + 0.03f, 0.5f - k, 1.5f, 0.07f, 0.2f, J(Timber * 0.7f), 0f, false);
            Box(wood, 3.7f, G(3.7f, -3.4f) + 0.5f, -3.4f, 1.3f, 0.8f, 1.9f, J(Timber * 0.7f), 30f, true, 0f, 80f);
            Chapter1Land.RockInto(rocks, W(-5.5f, G(-5.5f, -4f) - 0.4f, -4f), 2.4f, 1.6f, R(0f, 360f), rng.Next(), 0.7f);
            Mark("mine", 0f, 0f, 0f);
            Mark("mine_door", 0f, y, 1.6f);
            Mark("mine_out", 0f, y + 0.2f, -3.4f);
        }

        public const int MineN = 7;
        public const float MineCell = 6.5f;
        /// <summary>How many ghosts' places the galleries have (the tests).</summary>
        public static int MineGhosts { get; private set; }
        /// <summary>The galleries' maze: open[i, j, 0] east of cell (i, j), open[i, j, 1] north of it.</summary>
        public static bool[,,] MineOpen;
        static float MineX(int i) => (i - (MineN - 1) * 0.5f) * MineCell;
        static float MineZ(int j) => 6f + (j + 0.5f) * MineCell;
        /// <summary>The middle of a gallery cell, in the world (the tests walk it).</summary>
        public static Vector3 MineCellAt(int i, int j) => Marks.TryGetValue("mine_origin", out var m) ? m + new Vector3(MineX(i), 0.2f, MineZ(j)) : Vector3.zero;

        /// <summary>The galleries under the ground: a maze of shored tunnels, seven by seven, from the way in (south west)
        /// to a crack up to the open air at the far end (north east), past the wall; dead ends with the miners' ghosts,
        /// their lost lamps, two chests.</summary>
        static void MineInside()
        {
            int N = MineN; float S = MineCell, T = 1.2f, H = 4.2f;
            Color rk = new Color(0.34f, 0.29f, 0.24f), fl = new Color(0.26f, 0.22f, 0.18f), bone = new Color(0.86f, 0.83f, 0.74f);
            float X(int i) => MineX(i); float Z(int j) => MineZ(j);
            // the maze: a walk that turns back on itself (always the same), and a few walls more knocked through
            var mr = new System.Random(7101);
            var open = new bool[N, N, 2];
            var seen = new bool[N, N];
            var stack = new Stack<(int, int)>();
            stack.Push((0, 0)); seen[0, 0] = true;
            while (stack.Count > 0)
            {
                var (ci, cj) = stack.Peek();
                var next = new List<(int, int)>();
                if (ci + 1 < N && !seen[ci + 1, cj]) next.Add((ci + 1, cj));
                if (ci - 1 >= 0 && !seen[ci - 1, cj]) next.Add((ci - 1, cj));
                if (cj + 1 < N && !seen[ci, cj + 1]) next.Add((ci, cj + 1));
                if (cj - 1 >= 0 && !seen[ci, cj - 1]) next.Add((ci, cj - 1));
                if (next.Count == 0) { stack.Pop(); continue; }
                var (ni, nj) = next[mr.Next(next.Count)];
                if (ni != ci) open[Mathf.Min(ci, ni), cj, 0] = true; else open[ci, Mathf.Min(cj, nj), 1] = true;
                seen[ni, nj] = true;
                stack.Push((ni, nj));
            }
            for (int k = 0; k < 5; k++) { int i = mr.Next(N - 1), j = mr.Next(N - 1); open[i, j, mr.Next(2)] = true; }
            MineOpen = open;
            // how far each cell is from the way in, by the galleries
            var dist = new int[N, N];
            for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) dist[i, j] = -1;
            var q = new Queue<(int, int)>(); q.Enqueue((0, 0)); dist[0, 0] = 0;
            while (q.Count > 0)
            {
                var (ci, cj) = q.Dequeue();
                void Try(int ni, int nj, bool ok) { if (ok && ni >= 0 && nj >= 0 && ni < N && nj < N && dist[ni, nj] < 0) { dist[ni, nj] = dist[ci, cj] + 1; q.Enqueue((ni, nj)); } }
                Try(ci + 1, cj, ci + 1 < N && open[ci, cj, 0]); Try(ci - 1, cj, ci > 0 && open[ci - 1, cj, 0]);
                Try(ci, cj + 1, cj + 1 < N && open[ci, cj, 1]); Try(ci, cj - 1, cj > 0 && open[ci, cj - 1, 1]);
            }
            int Ways(int i, int j) => (i + 1 < N && open[i, j, 0] ? 1 : 0) + (i > 0 && open[i - 1, j, 0] ? 1 : 0) + (j + 1 < N && open[i, j, 1] ? 1 : 0) + (j > 0 && open[i, j - 1, 1] ? 1 : 0);
            // floor and roof over all of it (the way in and the way out too)
            Box(dark, 0f, -0.5f, 31f, N * S + 6f, 1f, 70f, J(fl));
            Box(dark, 0f, H + 0.5f, 31f, N * S + 6f, 1f, 70f, J(fl * 0.8f));
            void Rock(float x, float z, float sx, float sz) { Box(rocks, x, H * 0.5f, z, sx, H, sz, J(rk, 0.14f)); if (sx * sz > 6f) for (int b = 0; b < 2; b++) Box(rocks, x + R(-sx * 0.4f, sx * 0.4f), R(0.6f, H - 0.6f), z + R(-sz * 0.4f, sz * 0.4f), Mathf.Min(sx, 1.6f) + 0.5f, R(0.8f, 1.6f), Mathf.Min(sz, 1.6f) + 0.5f, J(rk * 0.9f, 0.15f), R(0f, 90f), false, R(-15f, 15f), R(-15f, 15f)); }
            // the walls between the cells, and round them all (the way in south of the first, the way out north of the last)
            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                {
                    if (i + 1 < N && !open[i, j, 0]) Rock(X(i) + S * 0.5f, Z(j), T, S + T);
                    if (j + 1 < N && !open[i, j, 1]) Rock(X(i), Z(j) + S * 0.5f, S + T, T);
                }
            for (int j = 0; j < N; j++) { Rock(X(0) - S * 0.5f, Z(j), T, S + T); Rock(X(N - 1) + S * 0.5f, Z(j), T, S + T); }
            for (int i = 0; i < N; i++) { if (i != 0) Rock(X(i), Z(0) - S * 0.5f, S + T, T); if (i != N - 1) Rock(X(i), Z(N - 1) + S * 0.5f, S + T, T); }
            // the way in: a short gallery from the stair up to the light
            float zi = Z(0) - S * 0.5f, xa = X(0);
            Rock(xa - 2.4f, zi * 0.5f, T, zi + T); Rock(xa + 2.4f, zi * 0.5f, T, zi + T); Rock(xa, -0.6f, 6f, T);
            for (int k = 0; k < 4; k++) { float h = (k + 1) * 0.25f; Box(stone, xa, h * 0.5f, 0.35f + k * 0.4f, 3.4f, h, 0.4f, J(rk * 1.1f)); }
            Lamp(xa, 2.6f, 1.2f, new Color(0.65f, 0.72f, 0.9f), 8f, 1f); // the day at the top of the stair
            Torch(xa - 1.75f, 2.2f, 4.2f, 90f);
            // the way out: a gallery north from the last cell, and the crack up to the open air (the moon through it)
            float zo = Z(N - 1) + S * 0.5f, xb = X(N - 1);
            Rock(xb - 2.4f, zo + 4.5f, T, 9f + T); Rock(xb + 2.4f, zo + 4.5f, T, 9f + T); Rock(xb, zo + 9.6f, 6f, T);
            for (int k = 0; k < 6; k++) Box(stone, xb + (k % 2 == 0 ? -0.8f : 0.7f), 0.3f + k * 0.55f, zo + 8.2f - k * 0.15f, 1.6f, 0.6f, 1.2f, J(rk * 1.25f), k * 23f, false, -10f, 0f);
            Box(dark, xb, H + 0.2f, zo + 7.8f, 1.6f, 0.6f, 2.4f, new Color(0.55f, 0.62f, 0.8f), 0f, false); // the crack: night sky
            Lamp(xb, H - 0.4f, zo + 7.4f, new Color(0.55f, 0.65f, 1f), 11f, 1.5f);
            Mark("mine_end", xb, 0.2f, zo + 6f);
            // the timber that shores it up: a frame at every opening between two cells
            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                {
                    if (i + 1 < N && open[i, j, 0] && (i + j) % 2 == 0)
                    {
                        float x = X(i) + S * 0.5f;
                        foreach (float s in new[] { -1f, 1f }) Box(wood, x, H * 0.5f, Z(j) + s * (S - T) * 0.5f, 0.3f, H, 0.3f, J(Timber * 0.7f), 0f, false);
                        Box(wood, x, H - 0.25f, Z(j), 0.32f, 0.32f, S - T + 0.4f, J(Timber * 0.65f), 0f, false);
                    }
                    if (j + 1 < N && open[i, j, 1] && (i + j) % 2 == 1)
                    {
                        float z = Z(j) + S * 0.5f;
                        foreach (float s in new[] { -1f, 1f }) Box(wood, X(i) + s * (S - T) * 0.5f, H * 0.5f, z, 0.3f, H, 0.3f, J(Timber * 0.7f), 0f, false);
                        Box(wood, X(i), H - 0.25f, z, S - T + 0.4f, 0.32f, 0.32f, J(Timber * 0.65f), 0f, false);
                    }
                }
            // the dead ends and the far cells: who died there, and what they left
            var ends = new List<(int i, int j)>();
            for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) if (dist[i, j] >= 3 && !(i == N - 1 && j == N - 1)) ends.Add((i, j));
            ends.Sort((a, b) => { int ka = (Ways(a.i, a.j) == 1 ? 100 : 0) + dist[a.i, a.j], kb = (Ways(b.i, b.j) == 1 ? 100 : 0) + dist[b.i, b.j]; return kb.CompareTo(ka); });
            var ghosts = new List<(int i, int j)>();
            foreach (var c in ends)
            {
                bool near = false;
                foreach (var g in ghosts) if (Mathf.Abs(g.i - c.i) + Mathf.Abs(g.j - c.j) < 2) near = true;
                if (near) continue;
                ghosts.Add(c);
                if (ghosts.Count >= 9) break;
            }
            MineGhosts = ghosts.Count;
            int chests = 0, lamps = 0;
            for (int k = 0; k < ghosts.Count; k++)
            {
                var (gi, gj) = ghosts[k];
                Mark("mghost" + k, X(gi), 0.2f, Z(gj));
                bool deadEnd = Ways(gi, gj) == 1;
                // the miners' bones, their picks, the rubble of the fall
                for (int b = 0; b < 4; b++) Box(plaster, X(gi) + R(-2f, 2f), 0.06f, Z(gj) + R(-2f, 2f), R(0.3f, 0.7f), 0.09f, 0.09f, bone, R(0f, 180f), false);
                Box(wood, X(gi) + R(-1.5f, 1.5f), 0.08f, Z(gj) + R(-1.5f, 1.5f), 0.08f, 0.08f, 1.1f, J(Timber), R(0f, 180f), false);
                if (deadEnd && chests < 2 && k % 2 == 0) { Chest(X(gi) + 1.6f, 0f, Z(gj) + 1.6f, R(0f, 360f)); chests++; }
                if (lamps < 6 && k % 3 != 2) { Lamp(X(gi), 2.4f, Z(gj), new Color(0.5f, 0.72f, 1f), 9f, 1.1f, true); Box(plaster, X(gi), 2.5f, Z(gj), 0.2f, 0.25f, 0.2f, new Color(0.6f, 0.8f, 1f), 0f, false); lamps++; }
            }
            for (int k = 0; k < 18; k++) { int i = mr.Next(N), j = mr.Next(N); float s = R(0.4f, 1.1f); Box(stone, X(i) + R(-2.2f, 2.2f), s * 0.3f, Z(j) + R(-2.2f, 2.2f), s * 1.2f, s * 0.6f, s, J(rk * 1.2f, 0.15f), R(0f, 360f), false, R(-12f, 12f), R(-12f, 12f)); }
            // a broken cart on the rails of the first galleries
            Box(wood, X(1), 0.45f, Z(0) + 0.6f, 1.2f, 0.75f, 1.7f, J(Timber * 0.7f), 90f, true, 0f, 12f);
            Mark("mine_exit", xa, 0.9f, 0.9f);
            Mark("mine_in", xa, 0.2f, 3.6f);
            Mark("mine_origin", 0f, 0f, 0f);
        }

        /// <summary>The fort's crypt under the ruins: a first room (the stair), a passage, a second room with the tomb.</summary>
        static void Crypt()
        {
            Color st = new Color(0.4f, 0.38f, 0.34f), dk = new Color(0.26f, 0.25f, 0.23f), black = new Color(0.03f, 0.028f, 0.026f);
            void Wall(float x, float z, float sx, float sz, float h) => Box(stone, x, h * 0.5f, z, sx, h, sz, J(st, 0.12f));
            Box(stone, 0f, -0.5f, 26f, 26f, 1f, 60f, J(dk));
            Box(stone, 0f, 5.5f, 7f, 16f, 1f, 16f, J(dk));   // the first room's ceiling
            Box(stone, 0f, 4.5f, 24f, 6f, 1f, 20f, J(dk));   // the passage's
            Box(stone, 0f, 6.5f, 44f, 22f, 1f, 22f, J(dk));  // the tomb's
            // the first room: x -7..7, z 0..14, the way on to the north
            Wall(-7.5f, 7f, 1f, 16f, 5f); Wall(7.5f, 7f, 1f, 16f, 5f); Wall(0f, -0.5f, 16f, 1f, 5f);
            Wall(-4.75f, 14.5f, 5.5f, 1f, 5f); Wall(4.75f, 14.5f, 5.5f, 1f, 5f); Box(stone, 0f, 4.5f, 14.5f, 4f, 1f, 1f, J(st));
            // the passage: x -2..2, z 15..33
            Wall(-2.5f, 24.5f, 1f, 19f, 4f); Wall(2.5f, 24.5f, 1f, 19f, 4f);
            // the tomb: x -10..10, z 34..54
            Wall(-10.5f, 44f, 1f, 22f, 6f); Wall(10.5f, 44f, 1f, 22f, 6f); Wall(-6.25f, 54.5f, 9.5f, 1f, 6f); Wall(6.25f, 54.5f, 9.5f, 1f, 6f); Box(stone, 0f, 5.5f, 54.5f, 3f, 1f, 1f, J(st));
            {
                // the slab behind the tomb: it sinks into the floor when the lord of the fort falls
                var go = new GameObject("CryptSlab"); go.transform.SetParent(models, false); go.transform.SetPositionAndRotation(W(0f, 2.5f, 54.5f), Q());
                var m = PS2Materials.Get("crypt_slab", PS2Textures.Stone, new Color(0.5f, 0.47f, 0.42f));
                PS2Spawn.Box(go.transform, "Slab", new Vector3(3f, 5f, 0.7f), Vector3.zero, m);
                PS2Spawn.Box(go.transform, "Carving", new Vector3(1.4f, 1.4f, 0.1f), new Vector3(0f, 0.6f, -0.38f), PS2Materials.Get("crypt_carving", PS2Textures.Stone, new Color(0.62f, 0.56f, 0.45f)), Quaternion.Euler(0f, 0f, 45f));
                var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(3f, 5f, 0.8f);
                CryptSlab = go.transform; CryptSlabCol = bc;
            }
            Wall(-6.25f, 33.5f, 8.5f, 1f, 6f); Wall(6.25f, 33.5f, 8.5f, 1f, 6f); Box(stone, 0f, 5f, 33.5f, 4f, 2f, 1f, J(st));
            // the stair up to the light, against the south wall
            for (int k = 0; k < 6; k++) { float h = (k + 1) * 0.3f; Box(stone, 0f, h * 0.5f, 2.75f - k * 0.5f, 4f, h, 0.5f, J(st * 1.1f)); }
            Box(dark, 0f, 3.1f, 0.05f, 3f, 2.4f, 0.2f, black, 0f, false);
            // what is left of the fort: fallen columns, stones, the tomb of its lord
            foreach (float s in new[] { -1f, 1f }) for (int k = 0; k < 3; k++) Column(s * 6.5f, 0f, 38f + k * 6f, 0.45f, k == 1 && s < 0f ? 2.2f : 6f, J(Marble * 0.62f));
            for (int k = 0; k < 14; k++) { float x = R(-6f, 6f), z = R(2f, 52f); if (Mathf.Abs(x) < 2.5f && (z < 6f || z > 13f && z < 35f)) continue; float s = R(0.4f, 1f); Box(stone, x, s * 0.35f, z, s * 1.3f, s * 0.7f, s, J(st, 0.14f), R(0f, 360f), s > 0.7f, R(-10f, 10f), R(-10f, 10f)); }
            Box(stone, 0f, 0.55f, 50.5f, 2.4f, 1.1f, 1.5f, J(Marble * 0.55f));
            Chest(3.8f, 0f, 52.7f, 180f); Things[Things.Count - 1].Boss = true; // the lord of the fort's Box(stone, 0f, 1.2f, 50.5f, 2.6f, 0.2f, 1.7f, J(Marble * 0.6f), 6f, false);
            for (int k = 0; k < 8; k++) Box(plaster, R(-8f, 8f), 0.06f, R(36f, 53f), R(0.3f, 0.7f), 0.09f, 0.09f, new Color(0.86f, 0.83f, 0.74f), R(0f, 180f), false);
            // torches on the walls
            Torch(-6.8f, 2.6f, 7f, 90f); Torch(6.8f, 2.6f, 7f, -90f); Torch(-1.9f, 2.4f, 24f, 90f);
            Torch(-9.8f, 3f, 40f, 90f); Torch(9.8f, 3f, 40f, -90f); Torch(-9.8f, 3f, 49f, 90f); Torch(9.8f, 3f, 49f, -90f);
            Mark("crypt_exit", 0f, 1.8f, 0.7f);
            Mark("crypt_in", 0f, 0.2f, 6.5f);
            Mark("guard0", 0f, 0.2f, 24f); Mark("guard1", -4.5f, 0.2f, 42f); Mark("guard2", 4.5f, 0.2f, 42f); Mark("guard3", 0f, 0.2f, 47.5f);
            Mark("tomb", 0f, 0.2f, 44f);
            Mark("lord", 0f, 0.3f, 48.5f);
            Mark("crypt_origin", 0f, 0f, 0f);
            // what falls when the way in breaks: stones over the passage from the first room
            CryptRubbleIn = Rubble("CryptRubbleIn", new Vector3(0f, 0f, 15f), 4.6f, 4.2f, 3.2f, 22);
            for (int k = 0; k < 10; k++) { var s = PS2Spawn.Box(CryptRubbleIn.transform, "Fallen", new Vector3(R(0.4f, 1.2f), R(0.3f, 0.8f), R(0.4f, 1.1f)), W(R(-6f, 6f), 0.3f, R(2f, 12f)), Chapter1Land.Painted("ch1_stone", Chapter1Land.Grey(PS2Textures.Stone)), Q(R(0f, 360f), R(-15f, 15f), R(-15f, 15f))); }
            CryptDeep();
        }

        public static GameObject CryptRubbleIn, CryptRubbleOut;
        public static Transform CryptSlab;
        public static Collider CryptSlabCol;

        /// <summary>A heap of fallen blocks (hidden until the way in breaks) and the wall of it one cannot pass.</summary>
        static GameObject Rubble(string name, Vector3 at, float w, float h, float d, int n)
        {
            var g = new GameObject(name); g.transform.SetParent(models, false);
            var m = Chapter1Land.Painted("ch1_stone", Chapter1Land.Grey(PS2Textures.Stone));
            for (int k = 0; k < n; k++)
            {
                float u = R(-0.5f, 0.5f), v = R(0f, 1f), s = R(0.5f, 1.3f) * (1.2f - v * 0.5f);
                PS2Spawn.Box(g.transform, "Block", new Vector3(s * 1.3f, s * 0.8f, s), W(at.x + u * w, at.y + v * h * 0.85f + s * 0.3f, at.z + R(-0.5f, 0.5f) * d), m, Q(R(0f, 360f), R(-25f, 25f), R(-25f, 25f)));
            }
            var col = new GameObject("Wall"); col.transform.SetParent(g.transform, false); col.transform.SetPositionAndRotation(W(at.x, at.y + h * 0.5f, at.z), Q());
            col.AddComponent<BoxCollider>().size = new Vector3(w + 0.4f, h + 0.4f, d);
            g.SetActive(false);
            return g;
        }

        /// <summary>The deep fort behind the tomb: a corridor of niches, the hall of pillars, the old barracks of the
        /// garrison, and a cave of the mountain itself whose stair comes out on its slope.</summary>
        static void CryptDeep()
        {
            Color st = new Color(0.4f, 0.38f, 0.34f), dk = new Color(0.26f, 0.25f, 0.23f), black = new Color(0.02f, 0.02f, 0.02f), bone = new Color(0.86f, 0.83f, 0.74f), rk = new Color(0.36f, 0.34f, 0.31f);
            const float Hc = 5f;
            Box(stone, 24f, -0.5f, 107f, 84f, 1f, 108f, J(dk));
            Box(stone, 24f, Hc + 0.5f, 108.5f, 84f, 1f, 107f, J(dk));
            void Wall(float x0, float z0, float x1, float z1) { float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f; Box(stone, cx, Hc * 0.5f, cz, Mathf.Max(1f, Mathf.Abs(x1 - x0)), Hc, Mathf.Max(1f, Mathf.Abs(z1 - z0)), J(st, 0.1f)); }
            void Room(float x0, float x1, float z0, float z1, params (char side, float at, float w)[] gaps)
            {
                foreach (char side in new[] { 'N', 'S', 'E', 'W' })
                {
                    bool ns = side == 'N' || side == 'S';
                    float line = side == 'N' ? z1 + 0.5f : side == 'S' ? z0 - 0.5f : side == 'E' ? x1 + 0.5f : x0 - 0.5f;
                    float from = (ns ? x0 : z0) - 1f, to = (ns ? x1 : z1) + 1f;
                    var g = new List<(float, float)>(); foreach (var q in gaps) if (q.side == side) g.Add((q.at - q.w * 0.5f, q.at + q.w * 0.5f));
                    g.Sort((p, q) => p.Item1.CompareTo(q.Item1));
                    float cur = from;
                    foreach (var (g0, g1) in g) { if (g0 - cur > 0.05f) { if (ns) Wall(cur, line, g0, line); else Wall(line, cur, line, g0); } cur = g1; }
                    if (to - cur > 0.05f) { if (ns) Wall(cur, line, to, line); else Wall(line, cur, line, to); }
                }
            }
            void Corr(float x0, float x1, float z0, float z1, bool alongZ)
            {
                if (alongZ) { Wall(x0 - 0.5f, z0, x0 - 0.5f, z1); Wall(x1 + 0.5f, z0, x1 + 0.5f, z1); }
                else { Wall(x0, z0 - 0.5f, x1, z0 - 0.5f); Wall(x0, z1 + 0.5f, x1, z1 + 0.5f); }
            }
            void Niches(float x0, float z0, float x1, float z1, float face)
            {
                Vector3 d = new Vector3(x1 - x0, 0f, z1 - z0); float len = d.magnitude; d /= len;
                for (float u = 1.5f; u < len - 1f; u += 2.2f) for (int r = 0; r < 2; r++)
                {
                    Vector3 p = new Vector3(x0, 0f, z0) + d * u;
                    Box(dark, p.x, 0.9f + r * 1.3f, p.z, Mathf.Abs(d.x) > 0.5f ? 1.5f : 0.08f, 0.8f, Mathf.Abs(d.x) > 0.5f ? 0.08f : 1.5f, black, 0f, false);
                    if (R(0f, 1f) < 0.45f) { Vector3 n = Quaternion.Euler(0f, face, 0f) * Vector3.forward; Vector3 s = p + n * 0.15f; Box(plaster, s.x, 0.68f + r * 1.3f, s.z, 0.24f, 0.24f, 0.26f, J(bone, 0.05f), R(-20f, 20f), false); }
                }
            }
            // the corridor north from behind the tomb
            Corr(-1.5f, 1.5f, 55f, 70f, true);
            Niches(-1.47f, 55f, -1.47f, 70f, 90f); Niches(1.47f, 55f, 1.47f, 70f, -90f);
            Torch(-1.4f, 2.6f, 62f, 90f);
            // the hall of pillars: three rows of four, two of them fallen; old statues along the walls
            Room(-14f, 14f, 70f, 96f, ('S', 0f, 3f), ('E', 90f, 3f));
            for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++)
            {
                float x = -9f + i * 6f, z = 76f + j * 7f;
                if ((i == 1 && j == 2) || (i == 3 && j == 0)) { Box(stone, x + 1.5f, 0.55f, z + 0.5f, 1.1f, 1.1f, 4.6f, J(Marble * 0.6f), 70f, true, 0f, 8f); Box(stone, x, 0.4f, z, 1.6f, 0.8f, 1.6f, J(Marble * 0.6f)); continue; }
                Column(x, 0f, z, 0.55f, Hc, J(Marble * 0.6f));
            }
            for (int k = 0; k < 4; k++) Model("hoplite_statue", -13.2f, 74f + k * 6.5f, 3.2f, 90f, new Color(0.75f, 0.72f, 0.66f));
            for (int k = 0; k < 16; k++) { float x = R(-13f, 13f), z = R(71f, 95f); float s = R(0.3f, 0.9f); Box(stone, x, s * 0.3f, z, s * 1.3f, s * 0.6f, s, J(st, 0.14f), R(0f, 360f), s > 0.7f, R(-10f, 10f), R(-10f, 10f)); }
            for (int k = 0; k < 10; k++) Box(plaster, R(-12f, 12f), 0.06f, R(72f, 94f), R(0.3f, 0.7f), 0.09f, 0.09f, bone, R(0f, 180f), false);
            Torch(-13.8f, 2.8f, 80f, 90f); Torch(13.8f, 2.8f, 78f, -90f); Torch(-13.8f, 2.8f, 92f, 90f); Torch(0f, 2.8f, 95.8f, 180f);
            Mark("crypt_hall2", 0f, 0f, 84f); Mark("cg0", -6f, 0.2f, 79f); Mark("cg1", 6f, 0.2f, 86f); Mark("cg2", -2f, 0.2f, 92f);
            // the corridor east to the barracks
            Corr(14f, 40f, 88.5f, 91.5f, false);
            Niches(14f, 88.53f, 40f, 88.53f, 0f); Niches(14f, 91.47f, 40f, 91.47f, 180f);
            Torch(27f, 2.6f, 91.4f, 180f);
            // the barracks: stone bunks, racks of rotten spears, shields on the walls
            Room(40f, 56f, 80f, 100f, ('W', 90f, 3f), ('N', 48f, 3f));
            for (int k = 0; k < 4; k++) { Box(stone, 54.5f, 0.45f, 82.5f + k * 3.2f, 2f, 0.9f, 2.4f, J(st * 1.05f)); Box(cloth, 54.5f, 0.95f, 82.5f + k * 3.2f, 1.7f, 0.08f, 2f, J(new Color(0.4f, 0.35f, 0.28f), 0.15f), 0f, false); }
            Model("weapon_rack", 41f, 84f, 1.6f, 90f); Model("weapon_rack", 41f, 96f, 1.6f, 90f);
            for (int k = 0; k < 5; k++) { float sx = 42f + k * 2.8f; if (Mathf.Abs(sx - 48f) < 2.6f) continue; Box(dark, sx, 2.6f, 99.45f, 1f, 1f, 0.1f, J(new Color(0.42f, 0.32f, 0.2f), 0.12f), 0f, false, 0f, 45f); } // (not over the doorway to the corridor)
            Box(wood, 48f, 0.78f, 88f, 2.6f, 0.12f, 1.2f, J(Timber * 0.7f)); for (int k = 0; k < 4; k++) Box(plaster, 47f + k * 0.7f, 0.9f, 88f, 0.14f, 0.12f, 0.14f, J(new Color(0.55f, 0.35f, 0.25f)), 0f, false);
            foreach (float lx in new[] { -1.15f, 1.15f }) foreach (float lz in new[] { -0.48f, 0.48f }) Box(wood, 48f + lx, 0.36f, 88f + lz, 0.12f, 0.72f, 0.12f, J(Timber * 0.6f), 0f, false); // its legs
            Torch(55.8f, 2.8f, 92f, -90f); Torch(40.2f, 2.8f, 92f, 90f);
            Mark("crypt_deep_in", 48f, 0f, 90f); Mark("cg3", 45f, 0.2f, 85f); Mark("cg4", 51f, 0.2f, 95f);
            // the corridor north into the mountain
            Corr(46.5f, 49.5f, 100f, 120f, true);
            Niches(46.53f, 100f, 46.53f, 120f, 90f); Niches(49.47f, 100f, 49.47f, 120f, -90f);
            Torch(46.6f, 2.6f, 110f, 90f);
            // the cave: rough rock, stones grown up from the floor and down from the roof, a pool; the stair up to the light
            Room(36f, 62f, 120f, 148f, ('S', 48f, 3f), ('N', 50f, 2.4f));
            for (int k = 0; k < 40; k++)
            {
                bool ew = k % 2 == 0; float s = R(1.2f, 3f);
                float x = ew ? (k % 4 == 0 ? 36.4f : 61.6f) : R(37f, 61f), z = ew ? R(121f, 147f) : (k % 4 == 1 ? 120.4f : 147.6f);
                if (!ew && Mathf.Abs(x - (z < 130f ? 48f : 50f)) < 2.6f) continue;
                Box(rocks, x, R(0.5f, 3.5f), z, s, s * R(0.8f, 1.6f), s, J(rk, 0.15f), R(0f, 90f), false, R(-20f, 20f), R(-20f, 20f));
            }
            for (int k = 0; k < 14; k++) { float x = R(38f, 60f), z = R(123f, 145f); if (Mathf.Abs(x - 48f) < 3f || Mathf.Abs(x - 50f) < 3f) continue; float h = R(0.6f, 2.2f); Box(rocks, x, h * 0.5f, z, h * 0.45f, h, h * 0.45f, J(rk, 0.12f), R(0f, 90f)); Box(rocks, x + R(-1f, 1f), Hc - h * 0.4f, z + R(-1f, 1f), h * 0.3f, h * 0.8f, h * 0.3f, J(rk, 0.12f), R(0f, 90f), false); }
            Box(dark, 41f, 0.02f, 138f, 5f, 0.04f, 3.5f, new Color(0.1f, 0.16f, 0.2f), 20f, false);
            Wall(48.3f, 148.5f, 48.3f, 154.5f); Wall(51.7f, 148.5f, 51.7f, 154.5f); Wall(47.8f, 154.5f, 52.2f, 154.5f);
            for (int k = 0; k < 6; k++) Box(stone, 50f, (k + 1) * 0.35f * 0.5f, 148.85f + k * 0.7f, 2.4f, (k + 1) * 0.35f, 0.7f, J(rk * 1.1f));
            Lamp(50f, 3.2f, 151f, new Color(0.6f, 0.7f, 0.9f), 12f, 1.3f); // the daylight from the way out
            Lamp(44f, 3f, 134f, new Color(0.45f, 0.55f, 0.7f), 14f, 0.8f);
            Mark("crypt_exit2", 50f, 0f, 149.1f); Mark("crypt_in2", 50f, 0.2f, 144f);
        }

        /// <summary>Where the deep fort comes out on the mountain: a spot of the slope higher than the ruins, not too steep,
        /// away from the roads, the streams and the places; and which way is uphill there (the mouth looks downhill).</summary>
        static (Vector3, float) CryptMouthSpot(Vector3 ruins)
        {
            var L = Chapter1Land.Land;
            Vector3 best = ruins + new Vector3(180f, 0f, 0f); float bestScore = -1e9f, bestYaw = 0f;
            for (float d = 160f; d <= 320f; d += 20f)
                for (float a = 0f; a < 360f; a += 7.5f)
                {
                    float x = ruins.x + Mathf.Sin(a * Mathf.Deg2Rad) * d, z = ruins.z + Mathf.Cos(a * Mathf.Deg2Rad) * d;
                    float h = Chapter1Land.HeightAt(x, z);
                    if (h < 10f) continue;
                    float gx = (Chapter1Land.HeightAt(x + 4f, z) - Chapter1Land.HeightAt(x - 4f, z)) / 8f, gz = (Chapter1Land.HeightAt(x, z + 4f) - Chapter1Land.HeightAt(x, z - 4f)) / 8f;
                    float slope = Mathf.Sqrt(gx * gx + gz * gz);
                    if (slope < 0.12f || slope > 0.6f) continue;
                    float px = Chapter1Gen.PixelX(x), py = Chapter1Gen.PixelY(z);
                    if (L != null && (L.Sample(L.RoadDist, px, py) < 9f || L.Sample(L.StreamDist, px, py) < 6f)) continue;
                    bool near = false;
                    foreach (var p in Chapter1Gen.Places) { float dx = Chapter1Gen.WorldX(p.X) - x, dz = Chapter1Gen.WorldZ(p.Y) - z; if (dx * dx + dz * dz < (p.R * 4f + 50f) * (p.R * 4f + 50f)) near = true; }
                    if (near) continue;
                    // in front of it (downhill) the ground must let one stand
                    Vector3 down = new Vector3(-gx, 0f, -gz).normalized;
                    float hf = Chapter1Land.HeightAt(x + down.x * 6f, z + down.z * 6f);
                    if (h - hf > 4.5f) continue;
                    float score = (h - ruins.y) - slope * 30f - Mathf.Abs(d - 220f) * 0.05f;
                    if (score > bestScore) { bestScore = score; best = new Vector3(x, h, z); bestYaw = Mathf.Atan2(gx, gz) * Mathf.Rad2Deg; }
                }
            Debug.Log($"[CH1] the deep fort comes out on the mountain at {best} ({(best - ruins).magnitude:0} m from the ruins, {best.y - ruins.y:0} m higher), facing {bestYaw + 180f:0}");
            return (best, bestYaw);
        }

        /// <summary>The way out of the deep fort on the mountain's slope: a black gap between jaws of rock, an old lintel.</summary>
        static void CryptMouth()
        {
            const float mz = 1.5f;
            float y = G(0f, 0f);
            Color black = new Color(0.03f, 0.028f, 0.026f);
            Box(dark, 0f, y + 1.6f, mz + 1.6f, 3.4f, 3.4f, 3.2f, black, 0f, false);
            PS2Spawn.BoxCollider(cols, W(0f, y + 2f, mz + 3.4f), new Vector3(4.6f, 5f, 1.2f), Q());
            foreach (float s in new[] { -1f, 1f })
            {
                Chapter1Land.RockInto(rocks, W(s * 3.8f, y - 0.6f, mz + 1.2f), 2.2f, 6.5f, R(0f, 360f), rng.Next(), 0.8f);
                Chapter1Land.RockInto(rocks, W(s * 6f, G(s * 6f, mz + 3f) - 0.6f, mz + 3f), 3.5f, 9f, R(0f, 360f), rng.Next(), 0.86f);
                PS2Spawn.BoxCollider(cols, W(s * 3.9f, y + 2f, mz + 1.4f), new Vector3(2.6f, 5f, 3.5f), Q());
                Box(stone, s * 1.9f, y + 1.6f, mz - 0.1f, 0.6f, 3.4f, 0.7f, J(Grey * 0.9f), 0f, false);
            }
            Box(stone, 0f, y + 3.5f, mz - 0.1f, 4.6f, 0.7f, 0.9f, J(Grey * 0.85f), 0f, false);
            MeshRoof(0f, y + 3.6f, mz + 1.6f, 3.4f, 2.4f);
            Chapter1Land.RockInto(rocks, W(0f, y + 3f, mz + 6f), 4.5f, 8f, R(0f, 360f), rng.Next(), 0.82f);
            Mark("crypt2_door", 0f, y, mz + 0.2f);
            Mark("crypt2_out", 0f, y + 0.2f, mz - 4.2f);
            Mark("ruins_exit", 0f, y, 0f);
        }

        // ------------------------------------------------------------------ things one uses
        /// <summary>A chest with iron bands; its lid opens on its back edge (E).</summary>
        static void Chest(float x, float y, float z, float yaw)
        {
            var go = new GameObject("Chest");
            go.transform.SetParent(models, false);
            go.transform.SetPositionAndRotation(W(x, y, z), Q(yaw));
            var wd = PS2Materials.Get("chest_wood", PS2Textures.Wood, new Color(0.45f, 0.27f, 0.13f));
            var iron = PS2Materials.Get("chest_iron", PS2Textures.Metal, new Color(0.35f, 0.33f, 0.3f));
            var brass = PS2Materials.Get("chest_brass", PS2Textures.Metal, new Color(0.85f, 0.65f, 0.25f));
            PS2Spawn.Box(go.transform, "Body", new Vector3(1f, 0.5f, 0.58f), new Vector3(0f, 0.25f, 0f), wd);
            foreach (float bx in new[] { -0.36f, 0.36f }) PS2Spawn.Box(go.transform, "Band", new Vector3(0.07f, 0.52f, 0.6f), new Vector3(bx, 0.26f, 0f), iron);
            var hinge = new GameObject("Lid").transform;
            hinge.SetParent(go.transform, false);
            hinge.localPosition = new Vector3(0f, 0.5f, -0.29f);
            PS2Spawn.Box(hinge, "Top", new Vector3(1.02f, 0.13f, 0.6f), new Vector3(0f, 0.065f, 0.3f), wd);
            foreach (float bx in new[] { -0.36f, 0.36f }) PS2Spawn.Box(hinge, "Band", new Vector3(0.07f, 0.14f, 0.62f), new Vector3(bx, 0.065f, 0.3f), iron);
            PS2Spawn.Box(go.transform, "Lock", new Vector3(0.13f, 0.13f, 0.04f), new Vector3(0f, 0.43f, 0.3f), brass);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.3f, 0f); col.size = new Vector3(1.02f, 0.6f, 0.6f);
            int nth = 0; foreach (var t in Things) if (t.Kind == "chest" && t.Where == where) nth++;
            Things.Add(new Ch1Thing { Kind = "chest", Where = where, Pos = W(x, y, z), Lid = hinge, Stand = W(x, y, z), Key = where + "#" + nth, Front = Q(yaw) * Vector3.forward });
        }

        /// <summary>A bed on the floor: a mat, a blanket, a rolled cloak for the head. One lies down to sleep (E).</summary>
        static void Bed(float x, float y, float z, float yaw)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 L(float a, float b) => new Vector3(x, 0f, z) + q * new Vector3(a, 0f, b);
            Vector3 m = L(0f, 0f), head = L(0f, -0.85f), foot = L(0f, 0.25f);
            Box(cloth, m.x, y + 0.05f, m.z, 0.95f, 0.1f, 2.05f, new Color(0.78f, 0.72f, 0.6f), yaw, false);
            Box(cloth, foot.x, y + 0.12f, foot.z, 0.98f, 0.06f, 1.4f, new Color(0.62f, 0.12f, 0.1f), yaw, false);
            Box(cloth, head.x, y + 0.16f, head.z, 0.6f, 0.14f, 0.3f, new Color(0.85f, 0.8f, 0.7f), yaw, false);
            Vector3 hips = L(0f, -0.15f), side = L(1f, -0.15f);
            Things.Add(new Ch1Thing { Kind = "bed", Where = where, Pos = W(m.x, y, m.z), Seat = new Pose(W(hips.x, y + 0.12f, hips.z), Q(yaw)), Stand = W(side.x, y + 0.1f, side.z) });
        }

        /// <summary>A plain wooden bench (E: sit on it).</summary>
        static void Bench(float x, float y, float z, float yaw, float len = 1.6f)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 L(float a, float b) => new Vector3(x, 0f, z) + q * new Vector3(a, 0f, b);
            Box(wood, x, y + 0.44f, z, len, 0.08f, 0.38f, J(Timber), yaw, false);
            foreach (float s in new[] { -1f, 1f }) { var l = L(s * (len * 0.5f - 0.15f), 0f); Box(wood, l.x, y + 0.2f, l.z, 0.1f, 0.4f, 0.32f, J(Timber * 0.9f), yaw, false); }
            Vector3 front = L(0f, 0.75f);
            Things.Add(new Ch1Thing { Kind = "bench", Where = where, Pos = W(x, y, z), Seat = new Pose(W(x, y + 0.02f, z), Q(yaw)), Stand = W(front.x, y + 0.1f, front.z) });
        }

        /// <summary>The inside of a tent of the camp: a bed on the floor along one side, a chest and a bench along the other
        /// (the way through, door to door, stays free).</summary>
        static void Furnish(float x, float z, float yaw, float tall, bool big)
        {
            var s = ModelProps.SizeOf("canvas_tent", tall);
            float y = G(x, z);
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 L(float a, float b) => new Vector3(x, 0f, z) + q * new Vector3(a, 0f, b);
            float sideZ = Mathf.Min(s.z * 0.27f, big ? 2.5f : 1.35f);
            var b0 = L(big ? -0.6f : 0f, sideZ); Bed(b0.x, y, b0.z, yaw + 90f);
            if (big) { var b1 = L(1.6f, sideZ); Bed(b1.x, y, b1.z, yaw + 90f); }
            var c = L(s.x * (big ? 0.22f : 0.18f), -sideZ); Chest(c.x, y, c.z, yaw);
            var bn = L(-s.x * (big ? 0.18f : 0.16f), -sideZ); Bench(bn.x, y, bn.z, yaw + 180f, big ? 1.8f : 1.2f);
        }

        static void Torch(float x, float y, float z, float yaw)
        {
            Box(wood, x, y, z, 0.12f, 0.7f, 0.12f, J(Timber), yaw, false, 0f, 20f);
            Box(plaster, x + Mathf.Sin((turn + yaw) * Mathf.Deg2Rad) * 0.15f, y + 0.45f, z, 0.22f, 0.26f, 0.22f, new Color(1f, 0.66f, 0.25f), yaw, false);
            Lamp(x, y + 0.6f, z, new Color(1f, 0.6f, 0.28f), 11f, 1.6f, true);
        }

        static void Lamp(float x, float y, float z, Color c, float range, float power, bool flicker = false)
        {
            var l = new GameObject("Lamp").AddComponent<Light>();
            l.transform.SetParent(models, false); l.transform.position = W(x, y, z);
            l.type = LightType.Point; l.range = range; l.intensity = power; l.color = c; l.shadows = LightShadows.None;
            if (flicker) { var t = l.gameObject.AddComponent<TorchFlicker>(); t.Light = l; t.BaseIntensity = power; }
        }

        static void PersianCamp(string id)
        {
            Fire(0f, 0f, 0.9f);
            Color tint = J(new Color(1f, 0.92f, 0.9f), 0.06f); // the red round tents of the Persians
            float a0 = R(0f, 360f);
            for (int k = 0; k < 3; k++) { float a = (a0 + k * 120f + R(-12f, 12f)) * Mathf.Deg2Rad; Tent(Mathf.Sin(a) * 8.5f, Mathf.Cos(a) * 8.5f, a * Mathf.Rad2Deg + 180f, R(3f, 3.5f), tint, true); }
            { float a = (a0 + 60f) * Mathf.Deg2Rad; Model("crates_sacks", Mathf.Sin(a) * 7f, Mathf.Cos(a) * 7f, 1.2f, R(0f, 360f), null, G(Mathf.Sin(a) * 7f, Mathf.Cos(a) * 7f));
              float cx = Mathf.Sin(a) * 4.6f, cz = Mathf.Cos(a) * 4.6f; Chest(cx, G(cx, cz), cz, a0 + 60f + 180f); }
            if (id == "pcampbig")
            {
                // the bigger camp in the hills: more tents, a second fire, a captain's tent and his jars (the naphtha is in the great camp now)
                Fire(10f, -6f, 0.8f);
                for (int k = 0; k < 3; k++) { float a = (a0 + 60f + k * 120f) * Mathf.Deg2Rad; Tent(Mathf.Sin(a) * 15f, Mathf.Cos(a) * 15f, a * Mathf.Rad2Deg + 180f, R(3.2f, 3.8f), tint, true); }
                Tent(-12f, 10f, 140f, 5f, J(new Color(1f, 0.85f, 0.7f), 0.04f), true);
                for (int k = 0; k < 5; k++) Model("greek_amphora", -8.5f + (k % 3) * 0.7f, 6f + (k / 3) * 0.7f, 0.95f, R(0f, 360f), new Color(0.35f, 0.3f, 0.28f), G(-8f, 6.3f));
            }
            if (id == "pcamp3")
            {
                // the plunder of the sanctuary: the goddess' statue lying on a cloth by a cart, ready to be taken away
                float a = (a0 + 180f) * Mathf.Deg2Rad, sx = Mathf.Sin(a) * 5.2f, sz = Mathf.Cos(a) * 5.2f;
                Box(cloth, sx, G(sx, sz) + 0.03f, sz, 1.6f, 0.04f, 3f, J(new Color(0.55f, 0.2f, 0.16f)), a * Mathf.Rad2Deg, false);
                Model("supply_cart", sx + Mathf.Cos(a) * 2.6f, sz - Mathf.Sin(a) * 2.6f, 2f, a * Mathf.Rad2Deg, null, G(sx, sz));
                Mark("statue_loot", sx, G(sx, sz), sz);
                Mark("statue_loot_dir", sx + Mathf.Sin(a), G(sx, sz), sz + Mathf.Cos(a));
                Things.Add(new Ch1Thing { Kind = "statue", Where = where, Pos = W(sx, G(sx, sz), sz), Stand = W(sx, G(sx, sz), sz) });
            }
            Mark(id, 0f, 0f, 0f);
        }

        /// <summary>A small camp of bandits by the mountain road: a fire, two patched tents, their spoils and a chest.</summary>
        /// <summary>The great camp's way round: its main gate looks to the watchtower (north-west), its back gate to the
        /// river's grate (south-west), the breach in its stakes to the cliffs (east).</summary>
        public const float FortTurn = -40f, FortRad = 44f;

        /// <summary>A ring of stakes with several openings (angle, width), solid stake by stake near them.</summary>
        static void Stockade(float rad, float tall, float[] gaps)
        {
            int n = Mathf.RoundToInt(rad * 2f * Mathf.PI / 1.05f);
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / n, edge = 1e9f; bool open = false;
                for (int k = 0; k + 1 < gaps.Length; k += 2)
                {
                    float off = Mathf.Abs(Mathf.DeltaAngle(a, gaps[k])) * Mathf.Deg2Rad * rad - gaps[k + 1] * 0.5f;
                    if (off < 0f) open = true; edge = Mathf.Min(edge, off);
                }
                if (open) continue;
                float x = Mathf.Sin(a * Mathf.Deg2Rad) * rad, z = Mathf.Cos(a * Mathf.Deg2Rad) * rad, y = G(x, z), t = tall * R(0.9f, 1.1f);
                wood.AddBox(W(x, y + t * 0.5f - 0.4f, z), new Vector3(0.95f, t + 0.8f, 0.6f), Q(a, R(-2f, 2f), R(-2f, 2f)), J(Timber, 0.14f));
                wood.AddBox(W(x, y + t + 0.1f, z), new Vector3(0.5f, 0.6f, 0.5f), Q(a + 45f), J(Timber * 1.1f, 0.1f));
                if (edge < 3f) PS2Spawn.BoxCollider(cols, W(x, y + 2f, z), new Vector3(1.1f, 5f, 0.8f), Q(a));
                else if (i % 4 == 0) PS2Spawn.BoxCollider(cols, W(x, y + 2f, z), new Vector3(4.6f, 5f, 0.8f), Q(a));
            }
        }

        /// <summary>A watch post of timber: a platform 3.8 m up on four posts under a cloth roof, a stack of crates on
        /// the inner side to climb it by. Returns where one stands on it.</summary>
        static Vector3 WatchPost(float x, float z)
        {
            float y = G(x, z);
            const float H = 3.8f, S = 3.2f;
            foreach (float a in new[] { -1.45f, 1.45f }) foreach (float b in new[] { -1.45f, 1.45f }) Box(wood, x + a, y + 3.1f, z + b, 0.3f, 6.2f, 0.3f, J(Timber));
            Box(wood, x, y + H, z, S, 0.25f, S, J(Timber * 1.1f));
            Box(cloth, x, y + 6.25f, z, S + 0.6f, 0.12f, S + 0.6f, new Color(0.62f, 0.14f, 0.1f), 0f, false);
            Box(cloth, x, y + 5.6f, z - S * 0.5f - 0.02f, S - 0.6f, 1.1f, 0.05f, new Color(0.42f, 0.12f, 0.5f), 0f, false);
            // the crates, on the side towards the middle of the camp
            Vector3 d = new Vector3(-x, 0f, -z).normalized;
            float cx = x + d.x * 2.35f, cz = z + d.z * 2.35f, yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            Box(wood, cx, G(cx, cz) + 0.6f, cz, 1.4f, 1.2f, 1.3f, J(new Color(0.55f, 0.42f, 0.28f)), yaw);
            return W(x, y + H + 0.13f, z);
        }

        /// <summary>The Persians' great camp: a stockade with two gates and a breach, four watch posts with archers, tents
        /// in a ring, their horses penned, the captain's great tent with his banners and his chest, and the store of
        /// naphtha under its lean-to (what the grate under the wall wants).</summary>
        static void PersianFort()
        {
            Mark("pfort", 0f, 0f, 0f);
            Color tint = J(new Color(1f, 0.92f, 0.9f), 0.06f);
            Color purple = new Color(0.42f, 0.12f, 0.5f), gold = new Color(0.85f, 0.65f, 0.2f);
            // the stakes: the main gate (north), the back gate (west), the breach (towards the cliffs)
            Stockade(FortRad, 4.6f, new[] { 0f, 11f, 270f, 6f, 128f, 2.4f });
            {
                // the breach: two stakes fallen outwards
                float a = 128f * Mathf.Deg2Rad, bx = Mathf.Sin(a) * (FortRad + 1.6f), bz = Mathf.Cos(a) * (FortRad + 1.6f);
                Box(wood, bx, G(bx, bz) + 0.3f, bz, 0.6f, 0.6f, 4.6f, J(Timber, 0.14f), 128f + 20f, false, 0f, 8f);
                Box(wood, bx + 0.9f, G(bx + 0.9f, bz) + 0.3f, bz - 0.5f, 0.6f, 0.6f, 4.2f, J(Timber, 0.14f), 128f - 15f, false, 0f, -6f);
                Mark("pfort_breach", Mathf.Sin(a) * (FortRad + 4f), G(Mathf.Sin(a) * (FortRad + 4f), Mathf.Cos(a) * (FortRad + 4f)), Mathf.Cos(a) * (FortRad + 4f));
            }
            // the gates' marks: out in front of them
            Mark("pfort_gate", 0f, G(0f, FortRad + 6f), FortRad + 6f);
            Mark("pfort_wgate", -FortRad - 6f, G(-FortRad - 6f, 0f), 0f);
            for (int k = 0; k < 4; k++) { float x = (k % 2 == 0 ? -1f : 1f) * (k < 2 ? 3f : 6.5f), z = FortRad + (k < 2 ? 4.5f : 3.5f); Mark("pfort_g" + k, x, G(x, z) + 0.6f, z); }
            // the watch posts: both sides of the main gate, by the back gate, and the one over the wall to the south
            Vector3[] posts = { WatchPost(-8.5f, FortRad - 3.5f), WatchPost(8.5f, FortRad - 3.5f), WatchPost(-FortRad + 3.5f, 8.5f), WatchPost(0f, -FortRad + 3.5f) };
            for (int k = 0; k < posts.Length; k++) Marks["pfort_a" + k] = posts[k];
            foreach (float s in new[] { -1f, 1f })
            {
                Model("bronze_brazier", s * 4.2f, FortRad - 6f, 1.5f, 0f, null, G(s * 4.2f, FortRad - 6f));
                // the King's banners at the gate: purple and gold
                Box(wood, s * 6f, G(s * 6f, FortRad + 1.5f) + 2.8f, FortRad + 1.5f, 0.14f, 5.6f, 0.14f, J(Timber), 0f, false);
                Box(cloth, s * 6f + s * 0.6f, G(s * 6f, FortRad + 1.5f) + 4.4f, FortRad + 1.5f, 1.1f, 2.2f, 0.05f, s < 0f ? purple : gold, 0f, false);
            }
            // the tents: a ring round the yard, clear of the gates, the captain's place and the store
            for (float a = 14f; a < 360f; a += 24f)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 20f || Mathf.Abs(Mathf.DeltaAngle(a, 270f)) < 18f || Mathf.Abs(Mathf.DeltaAngle(a, 128f)) < 22f || Mathf.Abs(Mathf.DeltaAngle(a, 180f)) < 32f) continue;
                float r = 31f + (Mathf.RoundToInt(a / 24f) % 2) * 3f, x = Mathf.Sin(a * Mathf.Deg2Rad) * r, z = Mathf.Cos(a * Mathf.Deg2Rad) * r;
                Tent(x, z, a + 180f, R(3.2f, 3.9f), tint, true);
            }
            foreach (float a in new[] { 55f, 305f, 235f }) { float x = Mathf.Sin(a * Mathf.Deg2Rad) * 18f, z = Mathf.Cos(a * Mathf.Deg2Rad) * 18f; Tent(x, z, a + 180f, R(3f, 3.5f), tint, true); }
            // the fires of the yard
            Fire(0f, 6f, 1.1f); Fire(-16f, 13f); Fire(17f, 11f);
            Mark("pfort_f0", 0f, G(0f, 6f), 6f); Mark("pfort_f1", -16f, G(-16f, 13f), 13f); Mark("pfort_f2", 17f, G(17f, 11f), 11f);
            // the guards standing about the yard
            Mark("pfort_s0", 0f, G(0f, 31f), 31f); Mark("pfort_s1", -31f, G(-31f, 0f), 0f); Mark("pfort_s2", 12f, G(12f, -10f), -10f);
            // the captain's great tent at the back, its door to the yard, his banners and his chest inside the door
            Tent(0f, -22f, 180f, 6.8f, J(new Color(0.95f, 0.8f, 0.95f), 0.03f), true);
            foreach (float s in new[] { -1f, 1f })
            {
                float bx = s * 5.5f, bz = -15f, by = G(bx, bz);
                Box(wood, bx, by + 3.2f, bz, 0.16f, 6.4f, 0.16f, J(Timber), 0f, false);
                Box(cloth, bx + s * 0.65f, by + 5f, bz, 1.2f, 2.6f, 0.05f, purple, 0f, false);
                Box(cloth, bx + s * 0.65f, by + 3.55f, bz, 1.2f, 0.3f, 0.06f, gold, 0f, false);
                Model("bronze_brazier", s * 3f, -16f, 1.4f, 0f, null, G(s * 3f, -16f));
            }
            Chest(0f, G(0f, -19.6f), -19.6f, 0f); Things[Things.Count - 1].Boss = true; // Arsames'
            Mark("pfort_lord", 0f, G(0f, -14f) + 0.6f, -14f);
            Mark("pfort_door", 0f, G(0f, -17.5f) + 0.6f, -17.5f);
            Mark("pfort_i0", -3.5f, G(-3.5f, -13f) + 0.6f, -13f); Mark("pfort_i1", 3.5f, G(3.5f, -13f) + 0.6f, -13f); Mark("pfort_i2", 0f, G(0f, -10.5f) + 0.6f, -10.5f);
            // the store of naphtha: a lean-to of timber and hides, the jars black with pitch under it
            {
                float sx = 19f, sz = -21f, sy = G(sx, sz);
                foreach (float a in new[] { -2.4f, 2.4f }) foreach (float b in new[] { -1.6f, 1.6f }) Box(wood, sx + a, sy + (b > 0f ? 1.5f : 1.1f), sz + b, 0.2f, b > 0f ? 3f : 2.2f, 0.2f, J(Timber));
                Box(cloth, sx, sy + 2.45f, sz, 5.4f, 0.08f, 3.8f, J(new Color(0.45f, 0.33f, 0.22f)), 0f, false, -12f);
                for (int k = 0; k < 12; k++) Model("greek_amphora", sx - 1.8f + (k % 4) * 1.1f, sz - 0.9f + (k / 4) * 0.9f, 0.95f, R(0f, 360f), new Color(0.22f, 0.19f, 0.17f), G(sx - 1.8f + (k % 4) * 1.1f, sz - 0.9f + (k / 4) * 0.9f));
                Model("supply_cart", sx + 5f, sz + 1f, 2.1f, 100f, null, G(sx + 5f, sz + 1f));
                Things.Add(new Ch1Thing { Kind = "naphtha", Where = where, Pos = W(sx, sy, sz + 2.2f), Stand = W(sx, sy, sz + 2.4f) });
                Mark("naphtha", sx, sy, sz + 2.2f);
            }
            // the horses' pen by the back gate
            {
                float px = -24f, pz = -16f;
                foreach (float s in new[] { -1f, 1f })
                {
                    Box(wood, px + s * 4f, G(px + s * 4f, pz) + 0.75f, pz, 0.12f, 0.12f, 7f, J(Timber), 0f);
                    Box(wood, px + s * 4f, G(px + s * 4f, pz) + 0.35f, pz, 0.12f, 0.12f, 7f, J(Timber), 0f, false);
                }
                Box(wood, px, G(px, pz - 3.5f) + 0.75f, pz - 3.5f, 8f, 0.12f, 0.12f, J(Timber), 0f);
                Model("haystack", px + 2f, pz - 2f, 1.6f, R(0f, 360f), null, G(px + 2f, pz - 2f));
                Horse(px - 1.5f, pz, 90f); Horse(px + 1.5f, pz + 1f, 260f);
            }
            // supplies about the yard
            Model("weapon_rack", -6f, 20f, 1.9f, 180f, null, G(-6f, 20f)); Model("weapon_rack", 6f, 20f, 1.9f, 180f, null, G(6f, 20f));
            Model("crates_sacks", 24f, 2f, 1.4f, 40f, null, G(24f, 2f)); Model("crates_sacks", -22f, 4f, 1.3f, 70f, null, G(-22f, 4f)); Model("crates_sacks", 9f, -28f, 1.3f, 10f, null, G(9f, -28f));
            Model("supply_cart", -14f, -30f, 2.1f, 60f, null, G(-14f, -30f)); Model("supply_cart", 27f, 18f, 2.1f, 200f, null, G(27f, 18f));
            { float cx = -20f, cz = 22f; Chest(cx, G(cx, cz), cz, 120f); }
        }

        static void BanditCamp()
        {
            Fire(0f, 0f, 0.8f);
            float a0 = R(0f, 360f);
            for (int k = 0; k < 2; k++) { float a = (a0 + k * 150f + R(-15f, 15f)) * Mathf.Deg2Rad; Tent(Mathf.Sin(a) * 8f, Mathf.Cos(a) * 8f, a * Mathf.Rad2Deg + 180f, R(2.6f, 3.2f), J(new Color(0.72f, 0.62f, 0.5f), 0.1f)); }
            { float a = (a0 + 255f) * Mathf.Deg2Rad; Model("crates_sacks", Mathf.Sin(a) * 6.5f, Mathf.Cos(a) * 6.5f, 1.1f, R(0f, 360f), null, G(Mathf.Sin(a) * 6.5f, Mathf.Cos(a) * 6.5f));
              float cx = Mathf.Sin(a) * 4.4f, cz = Mathf.Cos(a) * 4.4f; Chest(cx, G(cx, cz), cz, a0 + 255f + 180f); }
            Mark(where, 0f, 0f, 0f);
        }

        /// <summary>A boulder resting on the cave's roof: a crag without the part that goes into the ground.</summary>
        static void MeshRoof(float x, float y, float z, float w, float t)
        {
            int n = 7; var a = new Vector3[n]; var b = new Vector3[n];
            float yaw = R(0f, 6.28f); Vector3 top = W(x + R(-1f, 1f), y + t, z + R(-1f, 1f));
            for (int s = 0; s < n; s++) { float g = yaw + s * 6.2832f / n; a[s] = W(x + Mathf.Cos(g) * w * R(0.95f, 1.2f), y, z + Mathf.Sin(g) * w * R(0.95f, 1.2f)); b[s] = W(x + Mathf.Cos(g) * w * R(0.55f, 0.75f), y + t * R(0.5f, 0.75f), z + Mathf.Sin(g) * w * R(0.55f, 0.75f)); }
            void T(Vector3 p, Vector3 q, Vector3 r, float k) { Vector3 nn = Vector3.Cross(q - p, r - p).normalized; Color c = new Color(0.5f, 0.49f, 0.47f) * k; c.a = 1f; int i = rocks.Add(p, nn, new Vector2(p.x, p.z) * 0.25f, c); rocks.Add(q, nn, new Vector2(q.x, q.z) * 0.25f, c); rocks.Add(r, nn, new Vector2(r.x, r.z) * 0.25f, c); rocks.Tri(i, i + 1, i + 2); }
            for (int s = 0; s < n; s++) { int m = (s + 1) % n; float k = R(0.85f, 1.12f); T(a[s], b[s], b[m], k); T(a[s], b[m], a[m], k); T(b[s], top, b[m], k * 1.08f); }
        }

        static void Bandits()
        {
            Mark("bandits", 0f, 0f, 0f);
            Palisade(42f, 60f, 10f, 3.4f);
            for (int k = 0; k < 5; k++) { float a = (150f + k * 45f) * Mathf.Deg2Rad; Tent(Mathf.Sin(a) * 27f, Mathf.Cos(a) * 27f, a * Mathf.Rad2Deg + 180f, R(3.2f, 4.6f), J(new Color(0.75f, 0.66f, 0.55f), 0.1f)); }
            Fire(0f, 0f, 1f); Fire(-14f, -10f);
            Chest(5.5f, G(5.5f, 3f), 3f, 210f); Things[Things.Count - 1].Boss = true; // Lykos'
            Model("crates_sacks", 12f, -16f, 1.4f, 30f); Model("supply_cart", -16f, 14f, 2.1f, 70f); Model("weapon_rack", 8f, 14f, 1.8f, 10f); Model("crates_sacks", -20f, -2f, 1.2f, 80f);
            // the watch post by the gate, stakes with skulls
            Box(wood, 30f, 2.4f, 10f, 0.3f, 5f, 0.3f, J(Timber)); Box(wood, 32.4f, 2.4f, 10f, 0.3f, 5f, 0.3f, J(Timber)); Box(wood, 30f, 2.4f, 12.4f, 0.3f, 5f, 0.3f, J(Timber)); Box(wood, 32.4f, 2.4f, 12.4f, 0.3f, 5f, 0.3f, J(Timber)); Box(wood, 31.2f, 4.8f, 11.2f, 3.4f, 0.2f, 3.4f, J(Timber));
            for (int k = -1; k <= 1; k += 2) { float a = (60f + k * 9f) * Mathf.Deg2Rad, x = Mathf.Sin(a) * 45f, z = Mathf.Cos(a) * 45f; Box(wood, x, G(x, z) + 1.2f, z, 0.14f, 2.6f, 0.14f, J(Timber), 0f, false); Box(plaster, x, G(x, z) + 2.6f, z, 0.3f, 0.34f, 0.34f, new Color(0.88f, 0.85f, 0.76f), 0f, false); }
        }

        static void Refugees()
        {
            Color[] tints = { new Color(0.45f, 0.62f, 0.95f), new Color(1f, 0.97f, 0.9f), new Color(0.92f, 0.85f, 0.72f), new Color(1f, 0.97f, 0.9f), new Color(0.6f, 0.72f, 0.95f), new Color(0.85f, 0.76f, 0.62f), new Color(1f, 0.95f, 0.85f) };
            for (int k = 0; k < tints.Length; k++) { float a = (k * 360f / tints.Length + (k == 3 ? 28f : 0f)) * Mathf.Deg2Rad, d = 23f + (k % 2) * 6f; if (k == 2) continue; /* (the gaps: the two footpaths out of the camp, east and south-east) */ Tent(Mathf.Sin(a) * d, Mathf.Cos(a) * d, a * Mathf.Rad2Deg + 180f, R(2.4f, 3.4f), tints[k]); }
            Fire(8f, 6f, 0.9f); Fire(14f, -13f, 0.6f);
            Model("supply_cart", -12f, 9f, 2f, 25f, null, G(-12f, 9f)); Model("supply_cart", 16f, 12f, 2f, 130f, null, G(16f, 12f)); Model("crates_sacks", 7f, 12f, 1.1f, 60f); Model("crates_sacks", -9f, -12f, 1.1f, 10f); Model("haystack", -17f, -4f, 1.8f);
            for (int k = 0; k < 7; k++) Model("greek_amphora", R(-14f, 14f), R(-14f, 14f), 0.8f, R(0f, 360f));
            // the ones who fled from their farms: round the fire, and the elder of the village standing
            for (int k = 0; k < 4; k++) { float a = (k * 90f + 20f) * Mathf.Deg2Rad; Person(8f + Mathf.Sin(a) * 2.5f, 6f + Mathf.Cos(a) * 2.5f, -Mathf.Sin(a), -Mathf.Cos(a), true, "refugee", k % 2 == 0 ? "Refugiado" : "Refugiada"); }
            Person(14f + 2.4f, -13f, -1f, 0f, true, "refugee", "Refugiada");
            Person(3f, 2f, 0f, -1f, false, "refugee", "Nicias, anciano de la aldea");
            Mark("refugees", 0f, 0f, 0f);
            // washing on lines between poles
            foreach (float z in new[] { -20f, 18f }) { Box(wood, -6f, 1.1f, z, 0.1f, 2.2f, 0.1f, J(Timber), 0f, false); Box(wood, 2f, 1.1f, z, 0.1f, 2.2f, 0.1f, J(Timber), 0f, false); Box(wood, -2f, 2.1f, z, 8f, 0.04f, 0.04f, J(Timber), 0f, false); for (int k = 0; k < 4; k++) Box(cloth, -5f + k * 2f, 1.6f, z, 1.3f, 0.9f, 0.03f, J(tints[k]), 0f, false); }
        }

        // ------------------------------------------------------------------ the side quests' places
        /// <summary>Somebody living in a place (not a foe): where, which way, sitting or not, what kind and his name.</summary>
        static void Person(float x, float z, float fx, float fz, bool sit, string kind, string name) =>
            Folk.Add(new Ch1Folk { At = W(x, G(x, z) + 0.15f, z), Face = Quaternion.Euler(0f, turn, 0f) * new Vector3(fx, 0f, fz), Sit = sit, Ally = false, Name = name, Kind = kind });

        /// <summary>The smith's yard by the road, as the armourer's of Thebes: his house behind; the forge under a roof of
        /// tiles on posts, its back wall of stone (the hearth with its hood and chimney, the bellows, the anvil before it, the
        /// trough, the tools hung on the wall, the bench with the work in hand, the charcoal and the iron bars); the arms for
        /// sale before it (armour on its stands, a rail of shields, a barrel of spears, racks), the grindstone, a post to try
        /// a blade on; and Brontes.</summary>
        static void Forge()
        {
            Color soot = new Color(0.3f, 0.28f, 0.26f), iron = new Color(0.22f, 0.22f, 0.24f), bronze = new Color(0.72f, 0.5f, 0.24f), coal = new Color(0.12f, 0.11f, 0.1f);
            House(0f, -10f, 0f, 9f, 6f, 3.4f);
            float fy = G(0f, 0f);
            // the floor of beaten earth and slabs under the roof
            Box(stone, 0f, fy - 0.02f, 0f, 10.6f, 0.12f, 7.4f, J(new Color(0.42f, 0.37f, 0.32f), 0.04f), 0f, false);
            // the back wall of stone, a low wall on the west side
            Box(stone, 0f, fy + 1.6f, -3.6f, 10.6f, 3.3f, 0.55f, J(WallStone * 0.85f, 0.05f));
            Box(stone, -5.1f, fy + 0.65f, -1.6f, 0.5f, 1.3f, 3.6f, J(WallStone * 0.85f, 0.05f));
            // the posts in front and their beams
            foreach (float x in new[] { -5f, 0f, 5f }) Box(wood, x, fy + 1.6f, 3.3f, 0.24f, 3.2f, 0.24f, J(Timber * 0.85f));
            Box(wood, 0f, fy + 3.25f, 3.3f, 10.4f, 0.22f, 0.22f, J(Timber * 0.8f), 0f, false);
            Box(wood, 0f, fy + 3.25f, -3.3f, 10.4f, 0.22f, 0.22f, J(Timber * 0.8f), 0f, false);
            for (int i = -2; i <= 2; i++) Box(wood, i * 2.5f, fy + 3.3f, 0f, 0.14f, 0.14f, 6.8f, J(Timber * 0.75f), 0f, false);
            Gable(0f, fy + 3.36f, 0f, 10.4f, 7f, 1.7f, J(Tile * 0.9f, 0.04f));
            // the hearth, the coals and the fire, the hood and the chimney through the roof
            float hx = -2.5f, hz = -2.6f;
            Box(stone, hx, fy + 0.5f, hz, 2.4f, 1f, 1.6f, J(WallStone * 0.7f, 0.05f));
            Box(dark, hx, fy + 1.03f, hz + 0.1f, 1.5f, 0.06f, 0.9f, new Color(1f, 0.45f, 0.12f), 0f, false);
            for (int i = 0; i < 6; i++) Box(dark, hx - 0.6f + i * 0.25f, fy + 1.07f, hz + 0.35f - (i % 2) * 0.25f, 0.16f, 0.08f, 0.16f, coal, i * 23f, false);
            FireAt(hx, fy + 1.04f, hz + 0.1f, 0.4f);
            Box(stone, hx, fy + 2.35f, hz - 0.3f, 2.2f, 0.9f, 1.2f, J(WallStone * 0.6f, 0.05f), 0f, false);
            Box(stone, hx, fy + 3.9f, hz - 0.5f, 0.9f, 2.6f, 0.9f, J(WallStone * 0.6f, 0.05f), 0f, false);
            Box(dark, hx, fy + 5.22f, hz - 0.5f, 0.6f, 0.06f, 0.6f, coal, 0f, false);
            // the bellows beside it, its pole
            Box(wood, -4.4f, fy + 0.35f, -2.5f, 0.7f, 0.7f, 1.1f, J(Timber * 0.9f));
            Box(cloth, -4.4f, fy + 0.82f, -2.5f, 0.64f, 0.3f, 1f, J(new Color(0.34f, 0.24f, 0.17f)), 0f, false, -8f);
            Box(wood, -4.4f, fy + 1f, -1.7f, 0.07f, 0.07f, 1.6f, J(Timber), 0f, false, 15f);
            // the anvil on its stump before the hearth, a hot bar on it
            float ax = -2.5f, az = -0.5f;
            Box(wood, ax, fy + 0.25f, az, 0.6f, 0.5f, 0.6f, J(Timber * 0.7f));
            Box(dark, ax, fy + 0.62f, az, 0.3f, 0.24f, 0.55f, iron * 1.7f, 0f, false);
            Box(dark, ax, fy + 0.77f, az, 0.36f, 0.07f, 0.7f, iron * 1.9f, 0f, false);
            Box(dark, ax, fy + 0.75f, az + 0.48f, 0.18f, 0.12f, 0.3f, iron * 1.7f, 0f, false, -12f);
            Box(dark, ax - 0.05f, fy + 0.825f, az + 0.05f, 0.04f, 0.025f, 0.3f, new Color(1f, 0.45f, 0.12f), 0f, false);
            // the trough to quench in
            Box(stone, 0.4f, fy + 0.3f, -2.9f, 1.6f, 0.6f, 0.7f, J(WallStone * 0.8f, 0.05f));
            Box(dark, 0.4f, fy + 0.58f, -2.9f, 1.4f, 0.03f, 0.5f, new Color(0.16f, 0.22f, 0.24f), 0f, false);
            // the tools hung on the back wall: tongs, hammers, files
            for (int i = 0; i < 6; i++)
            {
                Box(dark, 1.4f + i * 0.45f, fy + 1.9f, -3.28f, 0.05f, 0.7f, 0.04f, iron * 1.6f, 0f, false);
                if (i % 2 == 0) Box(dark, 1.4f + i * 0.45f, fy + 1.54f, -3.28f, 0.16f, 0.1f, 0.08f, iron * 1.4f, 0f, false);
            }
            // the bench with the work in hand: blades, a helmet being beaten out
            Box(wood, 2.8f, fy + 0.42f, -2.8f, 2.4f, 0.84f, 0.9f, J(Timber * 1.1f));
            for (int i = 0; i < 3; i++) Box(dark, 2f + i * 0.55f, fy + 0.86f, -2.8f, 0.08f, 0.03f, 0.75f, new Color(0.6f, 0.6f, 0.62f), R(-8f, 8f), false);
            Box(dark, 3.6f, fy + 1f, -2.8f, 0.34f, 0.3f, 0.38f, J(bronze), 0f, false);
            // the charcoal in the corner, iron bars by the wall
            for (int i = 0; i < 9; i++) Box(dark, 4.3f + R(-0.5f, 0.5f), fy + 0.1f + (i / 4) * 0.16f, -2.7f + R(-0.5f, 0.4f), 0.3f, 0.2f, 0.3f, coal, R(0f, 90f), false);
            for (int i = 0; i < 4; i++) Box(dark, 4.6f, fy + 0.06f + i * 0.08f, -0.6f + (i % 2) * 0.08f, 0.08f, 0.07f, 1.6f, iron * 1.5f, 0f, false);
            // the grindstone under the eave
            Grindstone(3.6f, 1.8f, 0f);
            // the arms for sale in front: armour on its stands, a rail of shields, a barrel of spears, the racks
            ArmorStand(-3.6f, 5.4f, 0f, bronze); ArmorStand(-1.6f, 5.4f, 0f, bronze);
            ShieldRail(2.2f, 5.8f, bronze);
            SpearBarrel(5.4f, 4.6f, iron);
            Model("weapon_rack", 6.6f, 1f, 1.9f, 90f, null, G(6.6f, 1f));
            Model("weapon_rack", -6.6f, 4.2f, 1.9f, -90f, null, G(-6.6f, 4.2f));
            // a post to try a blade on, hacked
            { float py = G(-6.2f, 7.4f); Box(wood, -6.2f, py + 0.95f, 7.4f, 0.22f, 1.9f, 0.22f, J(Timber * 0.9f)); Box(wood, -6.2f, py + 1.35f, 7.4f, 1.1f, 0.12f, 0.12f, J(Timber * 0.85f), 0f, false); Disc(-6.2f, py + 1f, 7.55f, 0f, 0.4f, 0.05f, J(new Color(0.5f, 0.4f, 0.3f))); }
            Model("crates_sacks", 6.4f, -2.6f, 1.1f, R(0f, 360f), null, G(6.4f, -2.6f));
            Model("greek_amphora", -6.4f, -3f, 0.8f, R(0f, 360f), null, G(-6.4f, -3f));
            Things.Add(new Ch1Thing { Kind = "bench", Where = where, Pos = W(-4.4f, G(-4.4f, -6.6f), -6.6f), Seat = new Pose(W(-4.4f, G(-4.4f, -6.6f) + 0.02f, -6.6f), Q(90f)), Stand = W(-3.6f, G(-3.6f, -6.6f) + 0.1f, -6.6f) });
            Box(wood, -4.4f, G(-4.4f, -6.6f) + 0.22f, -6.6f, 0.45f, 0.44f, 1.6f, J(Timber), 0f);
            Person(-1.5f, 0.6f, 0f, 1f, false, "smith", "Brontes el herrero");
            Mark("forge", 0f, 0f, 0f);
            Mark("forge_anvil", ax, fy, az);
        }

        /// <summary>A roof of two slopes (its ridge along local x), double-faced, its eaves at y.</summary>
        static void Gable(float x, float y, float z, float w, float d, float rise, Color c, float over = 0.45f)
        {
            float W2 = w * 0.5f + over, D2 = d * 0.5f + over;
            Vector3 P(float a, float b, float e) => W(x + a, y + b, z + e);
            Vector3 fl = P(-W2, 0f, D2), fr = P(W2, 0f, D2), bl = P(-W2, 0f, -D2), br = P(W2, 0f, -D2), rl = P(-W2, rise, 0f), rr = P(W2, rise, 0f);
            Face2(roof, c, fl, fr, rr, rl); Face2(roof, c * 0.92f, br, bl, rl, rr);
            Face2(stone, J(WallStone * 0.8f), fr, br, rr); Face2(stone, J(WallStone * 0.8f), bl, fl, rl);
            // the slopes solid: a thin slab under each
            float len = Mathf.Sqrt(D2 * D2 + rise * rise), a = Mathf.Atan2(rise, D2) * Mathf.Rad2Deg;
            foreach (float s in new[] { 1f, -1f })
                PS2Spawn.BoxCollider(cols, W(x, y + rise * 0.5f - 0.15f, z + s * D2 * 0.5f), new Vector3(W2 * 2f, 0.3f, len), Q(0f, s * a));
        }

        /// <summary>A flat polygon seen from both sides.</summary>
        static void Face2(MeshBuilder b, Color c, params Vector3[] p)
        {
            c.a = 1f;
            Vector3 n = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized;
            foreach (float s in new[] { 1f, -1f })
            {
                int i0 = -1;
                for (int i = 0; i < p.Length; i++) { int k = b.Add(p[i], n * s, new Vector2(p[i].x, p[i].z) * 0.3f, c); if (i0 < 0) i0 = k; }
                for (int i = 1; i + 1 < p.Length; i++) { if (s > 0f) b.Tri(i0, i0 + i, i0 + i + 1); else b.Tri(i0, i0 + i + 1, i0 + i); }
            }
        }

        /// <summary>A round slab facing local +z turned by yaw (a shield, a millstone): t thick.</summary>
        static void Disc(float x, float y, float z, float yaw, float r, float t, Color col, float tilt = 0f, int seg = 14)
        {
            var q = Q(yaw, tilt);
            Vector3 c = W(x, y, z), n = q * Vector3.forward, u = q * Vector3.right, v = q * Vector3.up;
            col.a = 1f;
            foreach (float side in new[] { 1f, -1f })
            {
                var cc = c + n * (side * t * 0.5f);
                int m = dark.Add(cc, n * side, new Vector2(0.5f, 0.5f), col);
                for (int i = 0; i < seg; i++) { float a = i * Mathf.PI * 2f / seg; dark.Add(cc + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * r, n * side, new Vector2(0.5f, 0.5f), col); }
                for (int i = 0; i < seg; i++) { int a0 = m + 1 + i, a1 = m + 1 + (i + 1) % seg; if (side > 0f) dark.Tri(m, a0, a1); else dark.Tri(m, a1, a0); }
            }
            Color rim = col * 0.8f; rim.a = 1f;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                Vector3 d0 = u * Mathf.Cos(a0) + v * Mathf.Sin(a0), d1 = u * Mathf.Cos(a1) + v * Mathf.Sin(a1), dn = (d0 + d1).normalized;
                int s0 = dark.Add(c + d0 * r + n * t * 0.5f, dn, Vector2.zero, rim); dark.Add(c + d1 * r + n * t * 0.5f, dn, Vector2.zero, rim);
                dark.Add(c + d1 * r - n * t * 0.5f, dn, Vector2.zero, rim); dark.Add(c + d0 * r - n * t * 0.5f, dn, Vector2.zero, rim);
                dark.Quad(s0, s0 + 1, s0 + 2, s0 + 3); dark.Quad(s0, s0 + 3, s0 + 2, s0 + 1);
            }
        }

        static void Grindstone(float x, float z, float yaw)
        {
            float y = G(x, z);
            foreach (float s in new[] { -0.32f, 0.32f }) Box(wood, x + s, y + 0.5f, z, 0.09f, 1f, 0.09f, J(Timber), yaw, false);
            Box(wood, x, y + 0.05f, z, 0.9f, 0.1f, 0.5f, J(Timber * 0.8f), yaw, false);
            Disc(x, y + 0.75f, z, yaw + 90f, 0.42f, 0.16f, J(new Color(0.62f, 0.58f, 0.5f)), 0f, 16);
            Box(dark, x, y + 0.75f, z, 0.9f, 0.05f, 0.05f, new Color(0.3f, 0.3f, 0.3f), yaw, false);
            Box(wood, x + 0.48f, y + 0.63f, z, 0.05f, 0.3f, 0.05f, J(Timber), yaw, false);
            PS2Spawn.BoxCollider(cols, W(x, y + 0.6f, z), new Vector3(0.8f, 1.2f, 0.9f), Q(yaw));
        }

        /// <summary>A suit of armour on its stand: the cuirass, the crested helmet, a shield leant at its foot.</summary>
        static void ArmorStand(float x, float z, float yaw, Color bronze)
        {
            float y = G(x, z);
            Box(wood, x, y + 0.04f, z, 0.7f, 0.08f, 0.12f, J(Timber * 0.8f), yaw, false);
            Box(wood, x, y + 0.04f, z, 0.12f, 0.08f, 0.7f, J(Timber * 0.8f), yaw, false);
            Box(wood, x, y + 0.8f, z, 0.08f, 1.6f, 0.08f, J(Timber), yaw, false);
            Box(wood, x, y + 1.45f, z, 0.55f, 0.06f, 0.06f, J(Timber), yaw, false);
            Box(dark, x, y + 1.15f, z, 0.5f, 0.6f, 0.3f, J(bronze), yaw, false);             // the cuirass
            Box(dark, x, y + 0.8f, z, 0.46f, 0.14f, 0.27f, J(bronze * 0.9f), yaw, false);    // its skirt of bronze
            Box(dark, x, y + 1.66f, z, 0.28f, 0.32f, 0.3f, J(bronze * 1.05f), yaw, false);   // the helmet
            Box(cloth, x, y + 1.92f, z, 0.05f, 0.18f, 0.38f, J(new Color(0.62f, 0.14f, 0.12f)), yaw, false);
            Disc(x, y + 0.42f, z + 0.3f, yaw, 0.42f, 0.05f, J(R(0f, 1f) < 0.5f ? bronze : new Color(0.55f, 0.16f, 0.12f)), -14f);
            PS2Spawn.BoxCollider(cols, W(x, y + 0.95f, z), new Vector3(0.6f, 1.9f, 0.6f), Q(yaw));
        }

        /// <summary>A rail with shields leant against it, painted.</summary>
        static void ShieldRail(float x, float z, Color bronze)
        {
            float y = G(x, z);
            foreach (float s in new[] { -1.6f, 1.6f }) Box(wood, x + s, y + 0.45f, z, 0.1f, 0.9f, 0.1f, J(Timber));
            Box(wood, x, y + 0.85f, z, 3.4f, 0.08f, 0.08f, J(Timber), 0f, false);
            Color[] paint = { bronze, new Color(0.62f, 0.14f, 0.12f), new Color(0.2f, 0.28f, 0.5f), new Color(0.86f, 0.8f, 0.66f), bronze };
            for (int i = 0; i < 5; i++) { Disc(x - 1.2f + i * 0.6f, y + 0.46f, z + 0.12f + i * 0.09f, 0f, 0.44f, 0.05f, J(paint[i]), -14f + i * 2f); Disc(x - 1.2f + i * 0.6f, y + 0.46f, z + 0.15f + i * 0.09f, 0f, 0.09f, 0.05f, J(bronze * 1.15f), -14f + i * 2f, 8); }
        }

        /// <summary>A barrel with spears stood in it.</summary>
        static void SpearBarrel(float x, float z, Color iron)
        {
            float y = G(x, z);
            Box(wood, x, y + 0.45f, z, 0.6f, 0.9f, 0.6f, J(Timber * 0.85f));
            Box(wood, x, y + 0.45f, z, 0.66f, 0.9f, 0.5f, J(Timber * 0.85f), 45f, false);
            for (int i = 0; i < 7; i++)
            {
                float sa = i * 360f / 7f + R(-15f, 15f), lean = R(5f, 11f);
                float dx = Mathf.Sin(sa * Mathf.Deg2Rad), dz = Mathf.Cos(sa * Mathf.Deg2Rad), tl = Mathf.Sin(lean * Mathf.Deg2Rad);
                Box(wood, x + dx * (0.12f + 1.4f * tl), y + 0.3f + 1.4f, z + dz * (0.12f + 1.4f * tl), 0.05f, 2.8f, 0.05f, J(Timber), sa, false, lean);
                Box(dark, x + dx * (0.12f + 2.95f * tl), y + 0.3f + 2.95f, z + dz * (0.12f + 2.95f * tl), 0.1f, 0.34f, 0.025f, iron * 1.8f, sa, false, lean);
            }
        }

        /// <summary>The philosopher's house above the east lookout: a house with a porch of columns, a stone table under an
        /// olive tree with his scrolls and an instrument for the stars, a sundial, a bench, his goat; and himself.</summary>
        static void SageHouse()
        {
            House(0f, 3.5f, 0f, 8f, 6f, 3.2f);
            // the porch: four columns and a roof over the door
            float py = G(0f, -0.4f);
            for (int i = 0; i < 4; i++) Column(-3f + i * 2f, G(-3f + i * 2f, -0.6f), -0.6f, 0.17f, 2.7f, J(Marble * 0.95f, 0.04f));
            Box(stone, 0f, py + 2.95f, 0.3f, 7.4f, 0.3f, 2.4f, J(Marble * 0.9f, 0.04f), 0f, false);
            Box(roof, 0f, py + 3.2f, 0.3f, 7.8f, 0.18f, 2.8f, J(Tile), 0f, false);
            // the stone table and its scrolls, the armillary (rings of bronze) and the sundial
            float ty = G(3.2f, -4f);
            Box(stone, 3.2f, ty + 0.4f, -4f, 1.6f, 0.12f, 0.9f, J(Marble * 0.85f));
            Box(stone, 3.2f, ty + 0.17f, -4f, 0.3f, 0.34f, 0.3f, J(Grey), 0f, false);
            for (int k = 0; k < 4; k++) Box(cloth, 2.7f + k * 0.3f, ty + 0.5f, -4f + R(-0.25f, 0.25f), 0.09f, 0.09f, 0.42f, J(new Color(0.9f, 0.85f, 0.7f), 0.04f), R(-30f, 30f), false);
            Box(dark, 3.75f, ty + 0.7f, -4f, 0.04f, 0.5f, 0.5f, new Color(0.7f, 0.5f, 0.2f), 30f, false);
            Box(dark, 3.75f, ty + 0.7f, -4f, 0.5f, 0.5f, 0.04f, new Color(0.7f, 0.5f, 0.2f), 30f, false);
            float sy = G(-3.4f, -4.4f);
            Box(stone, -3.4f, sy + 0.5f, -4.4f, 0.4f, 1f, 0.4f, J(Marble * 0.9f));
            Box(stone, -3.4f, sy + 1.03f, -4.4f, 0.8f, 0.06f, 0.8f, J(Marble), 0f, false);
            Box(dark, -3.4f, sy + 1.2f, -4.4f, 0.04f, 0.3f, 0.3f, new Color(0.55f, 0.45f, 0.3f), 45f, false);
            Model("olive_tree", 5.4f, -2.4f, 4.2f, R(0f, 360f), null, G(5.4f, -2.4f));
            Model("greek_amphora", -4.4f, 0.4f, 0.8f, R(0f, 360f), null, G(-4.4f, 0.4f));
            Model("goat", -5.5f, -3f, 0.9f, 120f, null, G(-5.5f, -3f));
            Box(wood, 1.2f, G(1.2f, -5.2f) + 0.22f, -5.2f, 1.6f, 0.44f, 0.45f, J(Timber), 0f);
            Things.Add(new Ch1Thing { Kind = "bench", Where = where, Pos = W(1.2f, G(1.2f, -5.2f), -5.2f), Seat = new Pose(W(1.2f, G(1.2f, -5.2f) + 0.02f, -5.2f), Q(180f)), Stand = W(1.2f, G(1.2f, -6f) + 0.1f, -6f) });
            Person(2.4f, -3.2f, 0f, -1f, false, "sage", "Eudoro el filosofo");
            Mark("sage", 0f, 0f, 0f);
        }

        // ------------------------------------------------------------------ the camps of the Greek allies
        /// <summary>A camp of allied Greeks (Phocians, Corinthians, Locrians): their tents round the fire, the city's
        /// standard, their arms on a rack, crates; a barrel to arm-wrestle on; the captain who has work for the Spartan, the
        /// strong man who takes on whoever sits at his barrel, and the men.</summary>
        static void AllyCamp(string camp, Color tint, Color flag, string captain, string wrestler, string[] men)
        {
            string kind = "ally_" + camp;
            Fire(0f, 0f, 0.85f);
            for (int k = 0; k < 4; k++) { float a = (20f + k * 90f + R(-12f, 12f)) * Mathf.Deg2Rad; Tent(Mathf.Sin(a) * 9.5f, Mathf.Cos(a) * 9.5f, a * Mathf.Rad2Deg + 180f, R(2.9f, 3.3f), J(tint, 0.06f)); }
            // the standard by the captain's tent
            { float x = -4.2f, z = 4.6f, y = G(x, z); Box(wood, x, y + 2.4f, z, 0.12f, 4.8f, 0.12f, J(Timber), 0f, false); Box(wood, x + 0.6f, y + 4.6f, z, 1.3f, 0.07f, 0.07f, J(Timber), 0f, false); Box(cloth, x + 0.6f, y + 3.9f, z, 1.1f, 1.3f, 0.05f, flag, 0f, false); }
            if (Model("weapon_rack", 6.8f, -4.5f, 1.8f, 30f, null, G(6.8f, -4.5f))) PS2Spawn.BoxCollider(cols, W(6.8f, G(6.8f, -4.5f) + 0.9f, -4.5f), new Vector3(1.2f, 1.8f, 1.2f));
            Model("crates_sacks", -7f, -4f, 1.1f, R(0f, 360f), null, G(-7f, -4f));
            Model("greek_amphora", -6.2f, -5.2f, 0.8f, R(0f, 360f), null, G(-6.2f, -5.2f));
            // the arm-wrestling barrel, a crate to sit on at each side
            float tx = 5.2f, tz = 3.2f, ty = G(tx, tz);
            Box(wood, tx, ty + 0.51f, tz, 0.42f, 1.02f, 0.42f, J(Timber * 0.85f)); // (narrow: the two stand close, their hands meet over it)
            Box(wood, tx, ty + 0.51f, tz, 0.46f, 1.02f, 0.34f, J(Timber * 0.85f), 45f, false);
            Box(dark, tx, ty + 0.28f, tz, 0.48f, 0.06f, 0.48f, Iron, 0f, false); Box(dark, tx, ty + 0.79f, tz, 0.48f, 0.06f, 0.48f, Iron, 0f, false);
            Box(wood, tx, ty + 1.05f, tz, 0.56f, 0.06f, 0.56f, J(Timber * 1.05f), 0f, false);
            Mark(camp + "_table", tx, ty + 1.08f, tz);
            Marks[camp + "_table_dir"] = Quaternion.Euler(0f, turn, 0f) * Vector3.right; // (the two face each other along it)
            Person(tx + 1.1f, tz, -1f, 0f, false, kind, wrestler);
            Person(-2.4f, 4.8f, 0.3f, -1f, false, kind, captain);
            Mark(camp + "_captain", -2.4f, G(-2.4f, 4.8f), 4.8f);
            // the men: two at the fire, one on guard toward the road, one by the rack
            Person(1.6f, -1.2f, -0.8f, 0.6f, true, kind, men[0]);
            Person(-1.7f, -1.1f, 0.8f, 0.6f, true, kind, men[1]);
            Person(0.5f, -12.5f, 0f, -1f, false, kind, men[2]);
            Things.Add(new Ch1Thing { Kind = "bench", Where = where, Pos = W(-3.2f, G(-3.2f, -7.5f), -7.5f), Seat = new Pose(W(-3.2f, G(-3.2f, -7.5f) + 0.02f, -7.5f), Q(0f)), Stand = W(-3.2f, G(-3.2f, -6.7f) + 0.1f, -6.7f) });
            Box(wood, -3.2f, G(-3.2f, -7.5f) + 0.22f, -7.5f, 1.6f, 0.44f, 0.45f, J(Timber), 0f);
            Mark(camp, 0f, 0f, 0f);
        }

        /// <summary>Kleandros's camp: the barrel where Bulis the Thracian takes everybody's drachmas at arm-wrestling.</summary>
        static void MercWrestle()
        {
            float tx = -5.5f, tz = -3.5f, ty = G(tx, tz);
            Box(wood, tx, ty + 0.51f, tz, 0.42f, 1.02f, 0.42f, J(Timber * 0.7f)); // (narrow: the two stand close, their hands meet over it)
            Box(wood, tx, ty + 1.05f, tz, 0.56f, 0.06f, 0.56f, J(Timber * 0.9f), 0f, false);
            Mark("mercs_table", tx, ty + 1.08f, tz);
            Marks["mercs_table_dir"] = Quaternion.Euler(0f, turn, 0f) * Vector3.right;
            Person(tx + 1.1f, tz, -1f, 0f, false, "ally_mercs", "Bulis el tracio");
        }

        /// <summary>Three hunters by a fire, under a lean-to of hides, their catch drying on a rack: one of them is missing.</summary>
        static void Hunters()
        {
            Fire(0f, 0f, 0.8f);
            Tent(-6.5f, 4f, 120f, 3.3f, new Color(0.62f, 0.5f, 0.36f));
            // the rack with the hides
            float ry = G(4.5f, 4.5f);
            // the posts at the two ends of the crossbar (which runs at 30 degrees)
            Vector3 rackDir = Quaternion.Euler(0f, 30f, 0f) * Vector3.right;
            foreach (float s in new[] { -1.4f, 1.4f }) Box(wood, 4.5f + rackDir.x * s, G(4.5f + rackDir.x * s, 4.5f + rackDir.z * s) + 1.1f, 4.5f + rackDir.z * s, 0.12f, 2.2f, 0.12f, J(Timber), 30f, false);
            Box(wood, 4.5f, ry + 2.1f, 4.5f, 3f, 0.1f, 0.1f, J(Timber), 30f, false);
            for (int k = 0; k < 3; k++) { float u = (k - 1) * 0.85f; Box(cloth, 4.5f + rackDir.x * u, ry + 1.5f, 4.5f + rackDir.z * u, 0.7f, 1.1f, 0.05f, J(new Color(0.48f, 0.34f, 0.22f), 0.15f), 30f, false); } // the hides hung from it
            for (int k = 0; k < 3; k++) { float x = R(-4f, 4f), z = R(-5f, -2f); Box(cloth, x, G(x, z) + 0.03f, z, R(0.9f, 1.3f), 0.05f, R(0.6f, 0.9f), J(new Color(0.5f, 0.38f, 0.26f), 0.15f), R(0f, 180f), false); }
            Model("crates_sacks", -3f, -4.5f, 1f, R(0f, 360f), null, G(-3f, -4.5f));
            // the three of them: two at the fire, Alkimos standing, looking up the road
            Person(-1.9f, 1.2f, 1.9f, -1.2f, true, "hunter", "Cazador");
            Person(1.7f, 1.6f, -1.7f, -1.6f, true, "hunter", "Cazador");
            Person(0.5f, 4.2f, 0f, 1f, false, "hunter", "Alkimos el cazador");
            Mark("hunters", 0f, 0f, 0f);
        }

        /// <summary>The altar of Hermes by the mountain road, where Lysias was seen last: the trail of blood starts here.</summary>
        static void Altar()
        {
            Model("greek_altar", 0f, 0f, 1.1f, 20f, null, G(0f, 0f));
            // the herm: a square pillar with a bearded head
            float y = G(-1.9f, 0.6f);
            Box(stone, -1.9f, y + 0.85f, 0.6f, 0.42f, 1.7f, 0.42f, J(Marble * 0.9f), 20f);
            Box(stone, -1.9f, y + 1.9f, 0.6f, 0.34f, 0.42f, 0.36f, J(Marble * 0.95f), 20f, false);
            Box(stone, -1.9f, y + 1.72f, 0.75f, 0.24f, 0.2f, 0.12f, J(Marble * 0.85f), 20f, false);
            Model("greek_amphora", 1.2f, -1f, 0.7f, R(0f, 360f), null, G(1.2f, -1f));
            for (int k = 0; k < 7; k++) { float a = k * 0.9f, x = Mathf.Cos(a) * 2.6f, z = Mathf.Sin(a) * 2.6f; Box(stone, x, G(x, z) + 0.15f, z, 0.5f, 0.3f, 0.4f, J(Grey, 0.12f), R(0f, 90f)); }
            Mark("altar", 0f, 0f, 0f);
        }

        // ------------------------------------------------------------------ the blood trail
        static MeshBuilder blood;
        /// <summary>The bits of blood laid along the trail (for the tests).</summary>
        public static int TrailBits { get; private set; }
        static readonly Color Fresh = new Color(0.5f, 0.035f, 0.025f), Dried = new Color(0.3f, 0.025f, 0.02f);

        /// <summary>A blot of blood on the ground at <paramref name="c"/> (world): an uneven oval laid on the land (or, under it,
        /// on the cave's flat floor).</summary>
        static void Blot(Vector3 c, float rx, float rz, float yaw, Color col, bool land, float jag = 0.35f)
        {
            int seg = rx + rz > 0.6f ? 10 : 6;
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            float Y(Vector3 v) => land ? Chapter1Land.HeightAt(v.x, v.z) + 0.05f : c.y + 0.03f;
            Vector3 mid = new Vector3(c.x, 0f, c.z); mid.y = Y(mid);
            Color k = J(col, 0.12f);
            int i0 = blood.Add(mid, Vector3.up, Vector2.zero, k);
            for (int s = 0; s < seg; s++)
            {
                float a = s * Mathf.PI * 2f / seg, j = 1f + R(-jag, jag);
                Vector3 v = c + q * new Vector3(Mathf.Cos(a) * rx * j, 0f, Mathf.Sin(a) * rz * j); v.y = Y(v);
                blood.Add(v, Vector3.up, Vector2.zero, k * 0.92f);
            }
            for (int s = 0; s < seg; s++) { int a = i0 + 1 + s, b = i0 + 1 + (s + 1) % seg; blood.Tri(i0, a, b); blood.Tri(i0, b, a); }
            TrailBits++;
        }

        /// <summary>Lays a trail of blood along a line of world points, a sparse one: a blot every 10 to 20 metres (a
        /// smear with drops round it where he stopped), and between them only now and then a drop, a boot's print or
        /// (from <paramref name="wolvesFrom"/> of the way on, where he was dragged) the print of a wolf's paw.</summary>
        static void Trail(List<Vector3> pts, bool land, float wolvesFrom)
        {
            float total = 0f;
            for (int i = 1; i < pts.Count; i++) total += Vector3.Distance(new Vector3(pts[i].x, 0f, pts[i].z), new Vector3(pts[i - 1].x, 0f, pts[i - 1].z));
            float run = 0f, nextBlot = R(3f, 8f), nextBit = R(5f, 12f); bool left = false;
            for (int i = 1; i < pts.Count; i++)
            {
                Vector3 a = pts[i - 1], b = pts[i]; Vector3 d = b - a; d.y = 0f; float len = d.magnitude; if (len < 0.01f) continue;
                Vector3 dir = d / len, side = new Vector3(dir.z, 0f, -dir.x);
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                for (float s = 0f; s < len; s += 0.5f)
                {
                    float at = run + s, k = at / Mathf.Max(1f, total);
                    float wob = (Mathf.Sin(at / 6.5f) * 0.7f + Mathf.Sin(at / 2.3f) * 0.2f) * (land ? 1f : 0.4f);
                    Vector3 c = Vector3.Lerp(a, b, s / len) + side * wob;
                    Color col = Color.Lerp(Dried, Fresh, k * 0.8f + R(0f, 0.2f));
                    bool dragged = k >= wolvesFrom;
                    if (at >= nextBlot)
                    {
                        // a blot: where he stopped, or where the body lay a moment
                        nextBlot = at + R(10f, 20f);
                        float r = R(0.25f, 0.5f);
                        if (dragged) Blot(c, 0.2f, R(0.5f, 0.9f), yaw + R(-12f, 12f), col, land, 0.3f);
                        else Blot(c, r, r * R(0.7f, 1.1f), R(0f, 360f), col * 0.9f, land, 0.3f);
                        int n = 2 + (R(0f, 1f) < 0.5f ? 1 : 0);
                        for (int q = 0; q < n; q++) { float rr = R(0.04f, 0.1f); Blot(c + Quaternion.Euler(0f, R(0f, 360f), 0f) * Vector3.forward * (r + R(0.15f, 0.5f)), rr, rr, 0f, col, land); }
                    }
                    else if (at >= nextBit)
                    {
                        // between the blots: only a drop, or a print, now and then
                        nextBit = at + R(6f, 14f);
                        float pick = R(0f, 1f);
                        if (pick < 0.55f) { float r = R(0.04f, 0.09f); Blot(c + side * R(-0.4f, 0.4f), r, r * R(0.8f, 1.3f), R(0f, 360f), col, land); }
                        else if (!dragged) { left = !left; Blot(c + side * (left ? -0.16f : 0.16f), 0.075f, 0.15f, yaw + R(-8f, 8f), col * 0.85f, land, 0.12f); }
                        else
                        {
                            Vector3 pp = c + side * (R(0f, 1f) < 0.5f ? -0.75f : 0.85f) + dir * R(-0.3f, 0.3f);
                            Blot(pp, 0.06f, 0.07f, yaw, col * 0.8f, land, 0.15f);
                            for (int t = 0; t < 4; t++) Blot(pp + Quaternion.Euler(0f, yaw + (t - 1.5f) * 22f, 0f) * Vector3.forward * 0.1f, 0.022f, 0.026f, 0f, col * 0.8f, land, 0.1f);
                        }
                    }
                }
                run += len;
            }
        }

        /// <summary>From the altar of Hermes to the cave's mouth (no path any more: only the blood leads there), and inside
        /// the cave on to the back chamber, where Lysias lies.</summary>
        static void BloodTrail()
        {
            blood = new MeshBuilder(); TrailBits = 0;
            var pts = new List<Vector3>();
            foreach (var r in Chapter1Gen.Roads)
                if (r.Id == "caveway")
                    foreach (var q in Chapter1Gen.Line(r.Pts)) pts.Add(new Vector3(Chapter1Gen.WorldX(q[0]), 0f, Chapter1Gen.WorldZ(q[1])));
            if (pts.Count > 1)
            {
                pts[0] += (pts[1] - pts[0]).normalized * 3.5f; // from beside the altar
                if (Marks.TryGetValue("cave_out", out var mouth)) { pts.Add(mouth); if (Marks.TryGetValue("cave_door", out var door)) pts.Add(Vector3.Lerp(mouth, door, 0.8f)); }
                Trail(pts, true, 0.72f);
            }
            int outside = TrailBits;
            // inside: from the way in on to the back chamber
            if (Marks.TryGetValue("cave_in", out var cin) && Marks.TryGetValue("hunter_body", out var body) && Marks.TryGetValue("pack", out var pack))
            {
                var inner = new List<Vector3> { cin, cin + new Vector3(1.2f, 0f, 8f), pack + new Vector3(-2f, 0f, 2f), body };
                for (int i = 0; i < inner.Count; i++) inner[i] = new Vector3(inner[i].x, Under, inner[i].z);
                Trail(inner, false, 0f);
                Blot(new Vector3(body.x + 0.3f, Under, body.z - 0.4f), 1.1f, 0.9f, R(0f, 360f), Fresh * 0.8f, false, 0.25f);
            }
            if (blood.VertexCount > 0) PS2Spawn.Mesh(root, "blood_trail", blood.Build("blood_trail"), Vector3.zero, Chapter1Land.Painted("ch1_blood", Chapter1Land.Grey(PS2Textures.Sand), 0.9f));
            Debug.Log($"[CH1] the blood trail: {outside} bits from the altar to the cave, {TrailBits - outside} inside it");
            blood = null;
        }

        /// <summary>The people of the village (living in the refugees' camp until it is rebuilt): the elder, the woman
        /// who keeps the market, and the others by their doors.</summary>
        static readonly string[] Villagers = { "Nicias, anciano de la aldea", "Dorcas la mercader", "Teopompo", "Eunice", "Cleon", "Filis", "Aristeo", "Mirta" };

        static void Village()
        {
            // the houses round the square, their doors looking at the well: the port's homes, on terraces of stone
            float[] h = { -24,18, -9,26, 9,28, 27,24, 42,14, 28,-20, 11,-28, -20,-27, -38,-24, -40,10 };
            Vector3 square = new Vector3(2f, 0f, 4f);
            var doorAt = new List<Vector3>(); var doorOut = new List<Vector3>();
            for (int k = 0; k < h.Length; k += 2)
            {
                int i = k / 2;
                Vector3 to = square - new Vector3(h[k], 0f, h[k + 1]);
                float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + R(-5f, 5f);
                var (door, outward) = Home(i, h[k], h[k + 1], yaw, i == 4 || i == 8, i == 2 || i == 6, villageLots, VillageDoors, 2000);
                doorAt.Add(door); doorOut.Add(outward);
            }
            VillageHomes = doorAt.Count;
            {
                var homes = Gladiator.Town.TownBuilder.BuildHomesAt(models, villageLots);
                PortHomes.AddRange(homes); // (the roof over whoever is inside is hidden, as in the port)
                int g = 0;
                foreach (var hm in homes)
                    if (hm.Floor == 0 && hm.Door != null && g < villageLots.Count) { VillageDoors[villageLots[g].Id - 2000] = hm.Door.transform; g++; }
                foreach (var hm in homes)
                    foreach (var f in hm.Furniture)
                    {
                        bool bed = f.Kind == Gladiator.Combat.Fighter.ActLie;
                        if (!bed && f.Kind != Gladiator.Combat.Fighter.ActChair) continue;
                        Vector3 stand = f.Stand ?? (f.At.position + f.At.rotation * Vector3.forward * 0.8f);
                        Things.Add(new Ch1Thing { Kind = bed ? "bed" : "bench", Where = "village", Pos = f.At.position, Seat = f.At, Stand = stand });
                    }
                Debug.Log($"[CH1] the village: {g} homes ({homes.Count} storeys)");
            }
            // the well in the middle, an oak, the threshing floor
            for (int k = 0; k < 8; k++) Box(stone, 2f + Mathf.Sin(k * 0.785f) * 1.5f, 0.5f, 11f + Mathf.Cos(k * 0.785f) * 1.5f, 1.25f, 1f, 0.4f, J(Grey), k * 45f);
            foreach (float s in new[] { -1f, 1f }) Box(wood, 2f + s * 1.5f, 1.6f, 11f, 0.18f, 3.2f, 0.18f, J(Timber), 0f, false);
            Box(wood, 2f, 3.1f, 11f, 3.6f, 0.18f, 0.18f, J(Timber), 0f, false);
            if (Model("oak_tree", 16f, 10f, 8.5f, 30f)) PS2Spawn.BoxCollider(cols, W(16f, 1.5f, 10f), new Vector3(0.9f, 3f, 0.9f));
            // fields with their walls of loose stone
            for (int f = 0; f < 3; f++)
            {
                float fx = f == 0 ? -64f : f == 1 ? -46f : 62f, fz = f == 0 ? 42f : f == 1 ? 80f : 56f, a = 8f * (f - 1);
                for (int i = 0; i < 12; i++) foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 q = Quaternion.Euler(0f, a, 0f) * new Vector3(-16f + i * 2.9f, 0f, s * 13f); float x = fx + q.x, z = fz + q.z;
                    Box(stone, x, G(x, z) + 0.35f, z, 2.8f, 0.9f, 0.7f, J(Grey, 0.12f), a + R(-4f, 4f));
                    Vector3 w = Quaternion.Euler(0f, a, 0f) * new Vector3(s * 17f, 0f, -13f + i * 2.3f); x = fx + w.x; z = fz + w.z;
                    if (s < 0f || i > 2) Box(stone, x, G(x, z) + 0.35f, z, 0.7f, 0.9f, 2.3f, J(Grey, 0.12f), a + R(-4f, 4f));
                }
                for (int i = 0; i < 9; i++) for (int j = 0; j < 5; j++) { Vector3 q = Quaternion.Euler(0f, a, 0f) * new Vector3(-13f + i * 3.2f, 0f, -9f + j * 4.4f); Model("dry_grass_patch", fx + q.x, fz + q.z, R(0.7f, 1f), R(0f, 360f), new Color(1f, 0.9f, 0.6f), G(fx + q.x, fz + q.z)); }
            }
            Mark("village", 0f, 0f, 0f);

            // its people, by their doors (they come back once the village is rebuilt; the elder by the well, Dorcas at her stall)
            for (int i = 0; i < Villagers.Length; i++)
            {
                Vector3 at, face;
                if (i == 0) { at = new Vector3(5.5f, 0f, 6.5f); face = new Vector3(-1f, 0f, -0.4f); }
                else if (i == 1) { at = new Vector3(-9f, 0f, -9.6f); face = Vector3.forward; }
                else { int d = (i * 3) % doorAt.Count; at = doorAt[d] + doorOut[d] * R(3.4f, 4.6f); face = doorOut[d]; }
                Folk.Add(new Ch1Folk { At = W(at.x, G(at.x, at.z) + 0.15f, at.z), Face = Quaternion.Euler(0f, turn, 0f) * face, Name = Villagers[i], Kind = "villager", Door = -1 });
            }
            Mark("village_elder", 5.5f, G(5.5f, 6.5f), 6.5f);
            // where the Persians stand at their work: five pairs, hacking at five doors
            for (int k = 0; k < 5; k++)
            {
                int d = k * 2;
                Vector3 f = -doorOut[d], sd = Vector3.Cross(Vector3.up, f), c = doorAt[d] - f * 1.1f;
                for (int j = 0; j < 2; j++) { Vector3 a = c + sd * (j == 0 ? -0.95f : 0.95f); Mark("vp" + (k * 2 + j), a.x, G(a.x, a.z) + 0.6f, a.z); }
                Vector3 look = c + f * 3f;
                Mark("vpf" + k, look.x, G(look.x, look.z), look.z);
                Mark("vpa" + k, c.x, G(c.x, c.z), c.z);
            }

            // over it, the two states of the village: each its own meshes, models and colliders (one shown at a time)
            var keep = (stone, wood, plaster, roof, cloth, dark, rocks);
            var keepModels = models; var keepCols = cols;
            Transform Layer(string name)
            {
                var go = new GameObject(name); go.transform.SetParent(root, false);
                models = go.transform; cols = new GameObject("Colliders").transform; cols.SetParent(go.transform, false);
                stone = new MeshBuilder(); wood = new MeshBuilder(); plaster = new MeshBuilder(); roof = new MeshBuilder(); cloth = new MeshBuilder(); dark = new MeshBuilder(); rocks = new MeshBuilder();
                return go.transform;
            }
            // --- burning: the roofs ablaze, smoke, soot, a cart overturned, the market smashed
            var ruin = Layer("VillageRuin");
            Color soot = new Color(0.09f, 0.08f, 0.07f), ash = new Color(0.32f, 0.3f, 0.28f);
            for (int i = 0; i < villageLots.Count; i++)
            {
                var lot = villageLots[i];
                float up = 3.1f * lot.Floors + 0.9f;
                Vector3 c = lot.Center + Vector3.up * up + Vector3.Cross(Vector3.up, lot.Front).normalized * R(-1.5f, 1.5f);
                Ch1Blaze.Make(models, c, i % 3 == 1 ? 1.1f : 1.6f, i % 2 == 0);
                if (i % 2 == 0) Ch1Blaze.Make(models, lot.Center + lot.Front.normalized * (lot.Depth * 0.5f - 0.6f) + Vector3.up * 0.4f, 0.75f, false);
                // soot on the ground before it, and charred beams fallen from the roof
                Vector3 fr = doorAt[i] + doorOut[i] * R(1.5f, 3f);
                Box(dark, fr.x, G(fr.x, fr.z) + 0.03f, fr.z, R(2.5f, 4f), 0.04f, R(2f, 3f), soot, R(0f, 180f), false);
                for (int b = 0; b < 2; b++) { Vector3 bp = doorAt[i] + doorOut[i] * R(1f, 4f) + Vector3.Cross(Vector3.up, doorOut[i]) * R(-3f, 3f); Box(dark, bp.x, G(bp.x, bp.z) + 0.12f, bp.z, R(1.6f, 2.6f), 0.22f, 0.22f, J(soot * 2.2f, 0.2f), R(0f, 180f), false, 0f, R(-8f, 8f)); }
            }
            for (int k = 0; k < 14; k++) { float x = R(-30f, 30f), z = R(-22f, 22f); Box(dark, x, G(x, z) + 0.025f, z, R(1f, 2.6f), 0.03f, R(0.8f, 2f), J(ash, 0.15f), R(0f, 180f), false); }
            for (int k = 0; k < 10; k++) { float x = R(-26f, 22f), z = R(-20f, 20f); Box(wood, x, G(x, z) + 0.06f, z, R(0.5f, 1.1f), 0.06f, R(0.12f, 0.25f), J(Timber * 0.6f, 0.15f), R(0f, 180f), false); }
            for (int k = 0; k < 8; k++) { float x = R(-26f, 22f), z = R(-20f, 20f); Box(plaster, x, G(x, z) + 0.08f, z, R(0.25f, 0.45f), 0.1f, R(0.2f, 0.35f), J(new Color(0.72f, 0.42f, 0.26f), 0.1f), R(0f, 180f), false, R(-20f, 20f)); }
            { var cart = ModelProps.Spawn(models, "supply_cart", W(-6f, G(-6f, 8f) + 0.5f, 8f), 2f, turn + 40f); if (cart != null) cart.transform.rotation *= Quaternion.Euler(0f, 0f, 78f); }
            Ch1Blaze.Make(models, W(-5.5f, G(-6f, 8f) + 0.6f, 8.5f), 0.9f, false);
            Box(cloth, -9f, G(-9f, -7f) + 0.35f, -7f, 4.4f, 0.08f, 3.2f, J(new Color(0.7f, 0.25f, 0.18f)), 25f, false, 0f, 68f); // the market's awning on the ground
            // the Persians' own fire in the square, a standard planted by the well
            FireAt(-3f, G(-3f, 2f), 2f, 0.9f);
            Box(wood, 6f, G(6f, 12f) + 2.4f, 12f, 0.14f, 4.8f, 0.14f, J(Timber), 0f, false);
            Box(cloth, 6.6f, G(6f, 12f) + 4.1f, 12f, 1.1f, 1.4f, 0.05f, new Color(0.62f, 0.12f, 0.1f), 0f, false);
            FlushTo(ruin, "village_ruin");
            // --- rebuilt: the market, its goods, a cart, flowers by the doors, the hay stacked again
            var fixd = Layer("VillageFixed");
            for (int k = 0; k < 2; k++)
            {
                float x = -9f + k * 7f, z = -7.5f;
                foreach (float s in new[] { -1f, 1f }) Box(wood, x + s * 2f, 1.2f, z, 0.14f, 2.4f, 0.14f, J(Timber), 0f, false);
                Box(cloth, x, 2.4f, z, 4.6f, 0.08f, 3.4f, J(k == 0 ? new Color(0.7f, 0.25f, 0.18f) : new Color(0.88f, 0.83f, 0.7f)), 0f, false, -8f);
                Box(wood, x, 0.8f, z, 3.6f, 0.16f, 1.6f, J(Timber));
                for (int j = 0; j < 4; j++) Box(cloth, x - 1.3f + j * 0.85f, 0.98f, z + R(-0.3f, 0.3f), 0.5f, 0.2f, 0.4f, J(j % 2 == 0 ? new Color(0.75f, 0.55f, 0.2f) : Vine * 1.3f, 0.12f), R(0f, 90f), false);
            }
            Mark("village_market", -9f, G(-9f, -9.6f), -9.6f);
            Model("supply_cart", -18f, 3f, 2f, 40f); Model("crates_sacks", 18f, -10f, 1.1f, 20f); Model("crates_sacks", -24f, 6f, 1.1f, 70f);
            for (int k = 0; k < 8; k++) Model("greek_amphora", R(-26f, 26f), R(-18f, 18f), 0.85f, R(0f, 360f));
            for (int k = 0; k < 5; k++) Model("haystack", 46f + R(-3f, 3f), -14f + k * 6f, R(1.8f, 2.6f), R(0f, 360f), null, G(46f, -14f + k * 6f));
            for (int i = 0; i < doorAt.Count; i++)
            {
                Vector3 p = doorAt[i] + doorOut[i] * 0.9f + Vector3.Cross(Vector3.up, doorOut[i]) * 1.4f;
                Box(plaster, p.x, G(p.x, p.z) + 0.22f, p.z, 0.42f, 0.44f, 0.42f, J(new Color(0.7f, 0.38f, 0.22f)), 0f, false);
                Box(cloth, p.x, G(p.x, p.z) + 0.55f, p.z, 0.5f, 0.3f, 0.5f, J(i % 2 == 0 ? Vine * 1.2f : new Color(0.8f, 0.3f, 0.45f), 0.1f), 45f, false);
            }
            FireAt(-3f, G(-3f, 2f), 2f, 0.8f); // the village's own fire, in the square
            FlushTo(fixd, "village_fixed");
            VillageRuin = ruin.gameObject; VillageFixed = fixd.gameObject;
            VillageFixed.SetActive(false);
            (stone, wood, plaster, roof, cloth, dark, rocks) = keep;
            models = keepModels; cols = keepCols;
        }


        /// <summary>Pantites the messenger's camp, before the gates of Boeotia: a red tent, a fire, the hoplites' spears
        /// stacked, the lambda's banner. Its men come once he has met the Spartan on the road.</summary>
        public static readonly string[] Messengers = { "Pantites, el mensajero", "Maron", "Alfeo", "Eurito" };
        static void MsgCamp()
        {
            Fire(0f, 0f, 0.8f);
            Tent(-6f, 4f, 120f, 3.6f, new Color(0.95f, 0.55f, 0.48f));
            Tent(5.5f, 5f, 230f, 3.2f, J(new Color(1f, 0.95f, 0.85f), 0.05f));
            Box(wood, 4f, G(4f, -4f) + 2.2f, -4f, 0.12f, 4.4f, 0.12f, J(Timber), 0f, false);
            Box(cloth, 4.6f, G(4f, -4f) + 3.8f, -4f, 1.1f, 1.4f, 0.05f, new Color(0.62f, 0.1f, 0.08f), 0f, false);
            if (Model("weapon_rack", -4f, -3f, 1.8f, 60f, null, G(-4f, -3f))) PS2Spawn.BoxCollider(cols, W(-4f, G(-4f, -3f) + 0.9f, -3f), new Vector3(1.2f, 1.8f, 1.2f));
            Model("crates_sacks", 2f, 6.5f, 1f, 30f, null, G(2f, 6.5f));
            for (int k = 0; k < Messengers.Length; k++)
            {
                float a = (k * 90f + 45f) * Mathf.Deg2Rad, x = Mathf.Sin(a) * (k == 0 ? 2.8f : 2.6f), z = Mathf.Cos(a) * (k == 0 ? 2.8f : 2.6f);
                Folk.Add(new Ch1Folk { At = W(x, G(x, z) + 0.15f, z), Face = Quaternion.Euler(0f, turn, 0f) * new Vector3(-x, 0f, -z), Sit = k > 0, Name = Messengers[k], Kind = k == 0 ? "messenger" : "escort", Door = -1 });
            }
            Mark("msgcamp", 0f, 0f, 0f);
        }
        /// <summary>A small camp of sellswords (neutral: they leave alone who leaves them alone): a fire, two grey
        /// tents, their arms on a rack and a black standard.</summary>
        static void MercCamp()
        {
            Fire(0f, 0f, 0.85f);
            float a0 = R(0f, 360f);
            for (int k = 0; k < 2; k++) { float a = (a0 + k * 140f + R(-15f, 15f)) * Mathf.Deg2Rad; Tent(Mathf.Sin(a) * 8.5f, Mathf.Cos(a) * 8.5f, a * Mathf.Rad2Deg + 180f, R(2.8f, 3.3f), J(new Color(0.58f, 0.56f, 0.52f), 0.08f)); }
            { float a = (a0 + 250f) * Mathf.Deg2Rad, x = Mathf.Sin(a) * 6f, z = Mathf.Cos(a) * 6f; if (Model("weapon_rack", x, z, 1.8f, a * Mathf.Rad2Deg, null, G(x, z))) PS2Spawn.BoxCollider(cols, W(x, G(x, z) + 0.9f, z), new Vector3(1.2f, 1.8f, 1.2f)); }
            { float a = (a0 + 305f) * Mathf.Deg2Rad, x = Mathf.Sin(a) * 6.5f, z = Mathf.Cos(a) * 6.5f; Model("crates_sacks", x, z, 1.1f, R(0f, 360f), null, G(x, z)); }
            { float a = (a0 + 70f) * Mathf.Deg2Rad, x = Mathf.Sin(a) * 4.8f, z = Mathf.Cos(a) * 4.8f; Box(wood, x, G(x, z) + 2.2f, z, 0.12f, 4.4f, 0.12f, J(Timber), 0f, false); Box(cloth, x + 0.55f, G(x, z) + 3.8f, z, 1f, 1.3f, 0.05f, new Color(0.08f, 0.08f, 0.09f), 0f, false); }
            Mark(where, 0f, 0f, 0f);
            if (where == "mcamp2") MercWrestle(); // (Kleandros's own camp)
        }

        static readonly string[] FisherMen = { "Teon", "Damon", "Glauco", "Filon", "Hipias", "Calias", "Dorion" };
        static readonly string[] FisherWomen = { "Melita", "Lisandra", "Aspasia", "Teodora", "Calista", "Nerea", "Talia" };

        static void Port()
        {
            // the fishermen's houses round the little square (their doors look at it), the quay, three piers and the boats.
            // x, z, how many live in it (1 or 2), big
            float[] h = { -58,8,2,0, -58,-12,1,0, -54,-32,2,0, -30,46,2,1, -8,50,1,0, 12,42,2,0, 4,-44,1,0, 22,-40,2,0, -34,-46,1,0, -64,26,1,0 }; // (the last one clear of the coast road, which comes in from the north-west)
            Vector3 square = new Vector3(-10f, 0f, 0f);
            var doorOut = new List<Vector3>(); var doorAt = new List<Vector3>();
            int men = 0, women = 0;
            for (int k = 0; k < h.Length; k += 4)
            {
                int i = k / 4;
                float hx = h[k], hz = h[k + 1];
                Vector3 to = square - new Vector3(hx, 0f, hz);
                float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + R(-6f, 6f);
                bool big = h[k + 3] > 0f;
                var (door, outward) = FisherHome(i, hx, hz, yaw, big, !big && i % 3 == 1);
                doorAt.Add(door); doorOut.Add(outward);
                // who lives in it: they hide inside while the Persians are in the port
                int n = (int)h[k + 2];
                Vector3 side = Vector3.Cross(Vector3.up, outward);
                for (int j = 0; j < n; j++)
                {
                    bool woman = j == 1 || (n == 1 && i % 3 == 1);
                    string name = i == 3 && j == 0 ? "Eumeo, anciano del puerto" : woman ? FisherWomen[women++ % FisherWomen.Length] : FisherMen[men++ % FisherMen.Length];
                    Vector3 at = door + outward * R(3.6f, 5.2f) + side * (n == 1 ? R(-0.8f, 0.8f) : j == 0 ? -1.3f : 1.3f);
                    Vector3 from = door + outward * -0.3f + side * (j == 0 ? -0.15f : 0.15f);
                    Folk.Add(new Ch1Folk { At = W(at.x, G(at.x, at.z) + 0.15f, at.z), From = W(from.x, G(from.x, from.z) + 0.15f, from.z), Face = Quaternion.Euler(0f, turn, 0f) * outward, Sit = false, Ally = false, Name = name, Kind = "fisher", Door = PortDoors.Count - 1 });
                    if (i == 3 && j == 0) Mark("port_elder", at.x, G(at.x, at.z), at.z);
                }
            }
            PortHouses = doorAt.Count;
            // the homes themselves: the coliseum town's houses, built together; their doors are the ones the people come out of
            {
                var homes = Gladiator.Town.TownBuilder.BuildHomesAt(models, portLots);
                PortHomes.AddRange(homes);
                int g = 0;
                foreach (var hm in homes)
                    if (hm.Floor == 0 && hm.Door != null && g < portLots.Count) { PortDoors[portLots[g].Id - 1000] = hm.Door.transform; g++; }
                // their beds and chairs: to lie down and sleep, to sit
                int beds = 0, seats = 0;
                foreach (var hm in homes)
                    foreach (var f in hm.Furniture)
                    {
                        bool bed = f.Kind == Gladiator.Combat.Fighter.ActLie;
                        if (!bed && f.Kind != Gladiator.Combat.Fighter.ActChair) continue;
                        Vector3 stand = f.Stand ?? (f.At.position + f.At.rotation * Vector3.forward * 0.8f);
                        Things.Add(new Ch1Thing { Kind = bed ? "bed" : "bench", Where = "port", Pos = f.At.position, Seat = f.At, Stand = stand });
                        if (bed) beds++; else seats++;
                    }
                Debug.Log($"[CH1] the port's homes: {beds} places to sleep, {seats} to sit");
                Debug.Log($"[CH1] the port: {g} homes ({homes.Count} storeys), {portLots.FindAll(l => l.Floors > 1).Count} of two floors, {portLots.FindAll(l => l.Large).Count} large");
            }
            float shore = Chapter1Gen.WorldX(Chapter1Gen.CoastX(Chapter1Gen.PixelY(o.z))) - o.x; // where the land ends, from the middle
            Box(stone, shore - 14f, 0.2f, 0f, 8f, 1.5f, 70f, J(Grey * 1.05f));
            float deck = 1.25f;
            foreach (float z in new[] { -26f, 0f, 26f })
            {
                float len = z == 0f ? 64f : 46f, x0 = shore - 12f;
                for (float x = x0; x < x0 + len; x += 1.6f) wood.AddBox(W(x, deck - o.y + 0.02f, z), new Vector3(1.5f, 0.18f, 4.4f), Q(0f, 0f, R(-0.6f, 0.6f)), J(Timber * 1.15f, 0.12f));
                PS2Spawn.BoxCollider(cols, W(x0 + len * 0.5f, deck - o.y - 0.1f, z), new Vector3(len, 0.4f, 4.4f), Q());
                PS2Spawn.BoxCollider(cols, W(x0 - 3f, deck - o.y - 0.1f, z), new Vector3(8f, 0.4f, 4.4f), Q(0f, 0f, 9f));
                for (float x = x0 + 3f; x < x0 + len; x += 6f) foreach (float s in new[] { -1f, 1f }) Box(wood, x, deck - o.y - 2.4f, z + s * 2.2f, 0.4f, 7f, 0.4f, J(Timber * 0.8f), 0f, false);
                for (int k = 0; k < 3; k++) Model("crates_sacks", x0 + 8f + k * 14f, z + R(-1f, 1f), 0.95f, R(0f, 360f), null, deck - o.y + 0.1f);
                Boat(x0 + len * 0.55f, z + 5.6f, 90f); Boat(x0 + len * 0.8f, z - 5.4f, 94f);
            }
            Model("trireme", shore + 92f, 46f, 11f, 20f, null, -o.y - 0.9f);
            Model("trireme", shore + 150f, -64f, 11f, 160f, null, -o.y - 0.9f);
            // nets drying, amphorae, the fish market's awnings
            for (int k = 0; k < 4; k++) { float x = -14f + k * 7f; foreach (float s in new[] { -1f, 1f }) Box(wood, x + s * 2f, 1.2f, 12f, 0.14f, 2.4f, 0.14f, J(Timber), 0f, false); Box(cloth, x, 2.4f, 12f, 4.6f, 0.08f, 3.4f, J(k % 2 == 0 ? new Color(0.7f, 0.25f, 0.18f) : new Color(0.88f, 0.83f, 0.7f)), 0f, false, 8f); Box(wood, x, 0.8f, 12f, 3.6f, 0.16f, 1.6f, J(Timber)); }
            for (int k = 0; k < 10; k++) Model("greek_amphora", R(-20f, 22f), R(-24f, 24f), 0.9f, R(0f, 360f));
            Fire(-12f, -8f, 0.7f);
            // a well in the square, and the fish laid out to dry
            for (int k = 0; k < 8; k++) Box(stone, -26f + Mathf.Sin(k * 0.785f) * 1.4f, G(-26f, -4f) + 0.45f, -4f + Mathf.Cos(k * 0.785f) * 1.4f, 1.2f, 0.9f, 0.4f, J(Grey), k * 45f);
            foreach (float s in new[] { -1f, 1f }) Box(wood, -26f + s * 1.4f, G(-26f, -4f) + 1.5f, -4f, 0.16f, 3f, 0.16f, J(Timber), 0f, false);
            Box(wood, -26f, G(-26f, -4f) + 2.9f, -4f, 3.4f, 0.16f, 0.16f, J(Timber), 0f, false);
            Mark("port", 0f, 0f, 0f);
            // the little shrine of Poseidon in the square: a stone table, two posts with a rest of bronze (empty: its trident was stolen)
            {
                float sx = -20f, sz = 13f, sy = G(sx, sz);
                Box(stone, sx, sy + 0.1f, sz, 3.2f, 0.4f, 2.2f, J(Grey * 1.05f));
                Box(stone, sx, sy + 0.75f, sz, 1.8f, 0.9f, 0.9f, J(Marble * 0.95f));
                foreach (float s in new[] { -1f, 1f }) Box(wood, sx + s * 0.75f, sy + 1.9f, sz, 0.14f, 1.4f, 0.14f, J(Timber * 0.9f), 0f, false);
                Box(wood, sx, sy + 2.55f, sz, 1.8f, 0.1f, 0.12f, new Color(0.75f, 0.55f, 0.25f), 0f, false);
                for (int k = 0; k < 6; k++) Box(plaster, sx - 0.7f + k * 0.28f, sy + 1.25f, sz + 0.3f, 0.12f, 0.06f, 0.2f, J(new Color(0.85f, 0.8f, 0.7f), 0.1f), R(0f, 90f), false); // shells
                for (int k = 0; k < 3; k++) Box(stone, sx - 0.5f + k * 0.5f, sy + 1.27f, sz - 0.25f, 0.14f, 0.1f, 0.3f, J(new Color(0.75f, 0.78f, 0.8f)), 20f, false); // little fish of tin
                Mark("poseidon_shrine", sx, sy + 1.25f, sz);
            }

            // the Persians at it: six pairs, apart from each other: at three doors, at a fourth one, at the market, on the quay
            Vector3[] posts = { doorAt[0], doorAt[4], doorAt[7], doorAt[2], new Vector3(-4f, 0f, 9.5f), new Vector3(shore - 20f, 0f, -13f) };
            Vector3[] faces = { -doorOut[0], -doorOut[4], -doorOut[7], -doorOut[2], Vector3.forward, Vector3.right };
            for (int k = 0; k < posts.Length; k++)
            {
                Vector3 f = faces[k], sd = Vector3.Cross(Vector3.up, f), c = posts[k] - f * (k < 4 ? 1f : 0f);
                for (int j = 0; j < 2; j++) { Vector3 a = c + sd * (j == 0 ? -0.95f : 0.95f); Mark("pp" + (k * 2 + j), a.x, G(a.x, a.z) + 0.6f, a.z); }
                Vector3 look = c + f * 3f;
                Mark("ppf" + k, look.x, G(look.x, look.z), look.z);
                Mark("ppa" + k, c.x, G(c.x, c.z), c.z);
            }
            // what they did already: a market stall knocked over, broken crates and jars about
            Box(cloth, -1.5f, G(-1.5f, 13f) + 0.35f, 13f, 4.4f, 0.08f, 3.2f, J(new Color(0.7f, 0.25f, 0.18f)), 25f, false, 0f, 68f);
            for (int k = 0; k < 9; k++) { float x = R(-30f, 18f), z = R(-30f, 30f); Box(wood, x, G(x, z) + 0.06f, z, R(0.5f, 1.1f), 0.06f, R(0.12f, 0.25f), J(Timber, 0.15f), R(0f, 180f), false); }
            for (int k = 0; k < 7; k++) { float x = R(-30f, 18f), z = R(-30f, 30f); Box(plaster, x, G(x, z) + 0.08f, z, R(0.25f, 0.45f), 0.1f, R(0.2f, 0.35f), J(new Color(0.72f, 0.42f, 0.26f), 0.1f), R(0f, 180f), false, R(-20f, 20f)); }
        }

        static readonly Color Blue = new Color(0.22f, 0.4f, 0.6f), NetC = new Color(0.32f, 0.28f, 0.2f), Vine = new Color(0.3f, 0.45f, 0.18f);

        /// <summary>A fisherman's house: a stone base, whitewashed walls, a tiled roof on two slopes with its gables, a
        /// door (on a hinge: it opens) and windows with painted shutters, and round it what fishing people have: a
        /// pergola with a vine, a bench, nets hung on the wall, oars, jars, fish drying. Its front (the door) looks along
        /// <paramref name="yaw"/>. Returns the door's foot (on the ground, outside) and the way out of it.</summary>
        /// <summary>A fisherman's home: one of the coliseum town's houses (built with the others at the end), on a terrace
        /// of stone that takes up the slope, with steps down from its door. <paramref name="big"/>: the large home (two
        /// bedrooms, two bathrooms); <paramref name="two"/>: two storeys (the outside stair up the side).</summary>
        static (Vector3 door, Vector3 outward) FisherHome(int i, float hx, float hz, float yaw, bool big, bool two) => Home(i, hx, hz, yaw, big, two, portLots, PortDoors, 1000);
        static (Vector3 door, Vector3 outward) Home(int i, float hx, float hz, float yaw, bool big, bool two, List<Gladiator.Town.TownLot> lots, List<Transform> doors, int idBase)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            float w = big ? 10.4f : 9.2f, d = big ? 10f : 8.6f, hxw = w * 0.5f, hzd = d * 0.5f;
            int stairSide = i % 2 == 0 ? 1 : -1;
            float doorOff = big ? 0f : (i % 2 == 0 ? -0.18f : 0.18f);
            Vector3 L(float a, float b) => new Vector3(hx, 0f, hz) + q * new Vector3(a, 0f, b);
            // the terrace: as wide as the house and its stair, out in front for the doorstep; level with the highest ground under it
            float tx = hxw + 1.7f, tz0 = -hzd - 0.6f, tz1 = hzd + 1.4f;
            float lo = 1e9f, hi = -1e9f;
            for (int a = 0; a <= 4; a++) for (int b = 0; b <= 4; b++) { var p = L(-tx + 2f * tx * a / 4f, tz0 + (tz1 - tz0) * b / 4f); float gg = G(p.x, p.z); lo = Mathf.Min(lo, gg); hi = Mathf.Max(hi, gg); }
            float floor = hi + 0.2f;
            { var c = L(0f, (tz0 + tz1) * 0.5f); Box(stone, c.x, (lo - 0.8f + floor) * 0.5f, c.z, 2f * tx, floor - lo + 0.8f, tz1 - tz0, J(Grey * 0.95f, 0.05f), yaw); }
            // steps down from the doorstep to the ground in front
            float dx = doorOff * w;
            {
                var front = L(dx, tz1 + 0.4f);
                float drop = floor - G(front.x, front.z);
                int n = Mathf.Clamp(Mathf.CeilToInt(drop / 0.25f), 0, 12);
                for (int s = 0; s < n; s++)
                {
                    float hgt = floor - (s + 1) * drop / (n + 1);
                    var p = L(dx, tz1 + 0.2f + s * 0.4f);
                    Box(stone, p.x, (hgt + G(p.x, p.z) - 0.5f) * 0.5f, p.z, 1.8f, hgt - G(p.x, p.z) + 0.5f, 0.42f, J(Grey * 1.05f, 0.05f), yaw);
                }
            }
            var center = W(hx, floor, hz);
            var front3 = Quaternion.Euler(0f, turn, 0f) * (q * Vector3.forward);
            lots.Add(new Gladiator.Town.TownLot
            {
                Id = idBase + i, Kind = Gladiator.Town.BuildingKind.Domus, Center = center, Front = front3, Width = w, Depth = d,
                Floors = two ? 2 : 1, Tint = i % 6, RoofTint = i % 4, DoorOffset = doorOff, StairSide = stairSide, Large = big,
            });
            doors.Add(null); // its door, once the houses are built
            // a bench on the terrace beside the door, to sit in the sun
            { float bx = dx + (dx <= 0f ? 2.4f : -2.4f); var b = L(bx, hzd + 0.75f); Bench(b.x, floor, b.z, yaw, 1.5f); }
            if (Chapter3.Active) Chapter3Land.Instance?.ClearTrees(center, tx + 3f);
            else if (Chapter1Land.Instance != null) Chapter1Land.Instance.ClearTrees(center, tx + 3f);
            return (L(dx, hzd), q * Vector3.forward);
        }

        static (Vector3 door, Vector3 outward) FisherHouse(int i, float hx, float hz, float yaw, float w, float d, float h, bool big)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            float y0 = G(hx, hz);
            {
                // the lowest of the corners: the base reaches down to it
                for (int c = 0; c < 4; c++) { Vector3 cc = new Vector3(hx, 0f, hz) + q * new Vector3((c & 1) == 0 ? -w * 0.5f : w * 0.5f, 0f, c < 2 ? -d * 0.5f : d * 0.5f); y0 = Mathf.Min(y0, G(cc.x, cc.z)); }
            }
            float top = Mathf.Max(G(hx, hz), y0) + 0.25f; // the floor
            Vector3 L(float a, float b) => new Vector3(hx, 0f, hz) + q * new Vector3(a, 0f, b);
            void B(MeshBuilder m, float a, float yy, float b, float sx, float sy, float sz, Color c, bool solid = false, float pitch = 0f, float roll = 0f, float dyaw = 0f) { var p = L(a, b); Box(m, p.x, yy, p.z, sx, sy, sz, c, yaw + dyaw, solid, pitch, roll); }
            Color wall = J(Walls[i % Walls.Length] * 1.04f, 0.03f), tile = J(Tile, 0.08f);
            // the base, the walls
            B(stone, 0f, (y0 - 0.8f + top) * 0.5f, 0f, w + 0.35f, top - y0 + 0.8f, d + 0.35f, J(Grey * 0.95f, 0.05f), true);
            B(plaster, 0f, top + h * 0.5f, 0f, w, h, d, wall, true);
            // the roof: two slopes over the long side, the gables under them
            float pitch = 24f, rise = d * 0.5f * Mathf.Tan(pitch * Mathf.Deg2Rad), slope = d * 0.5f / Mathf.Cos(pitch * Mathf.Deg2Rad) + 0.55f;
            foreach (float s in new[] { -1f, 1f })
                B(roof, 0f, top + h + rise * 0.5f + 0.12f - 0.12f, s * (d * 0.25f + 0.1f), w + 0.9f, 0.24f, slope, tile, false, s * pitch);
            B(roof, 0f, top + h + rise + 0.1f, 0f, w + 1f, 0.26f, 0.42f, tile * 0.85f);
            for (int g = 0; g < 4; g++)
                foreach (float s in new[] { -1f, 1f })
                    B(plaster, s * (w * 0.5f - 0.15f), top + h + rise * (g + 0.5f) / 4f, 0f, 0.3f, rise / 4f + 0.02f, d * (1f - (g + 0.5f) / 4f), wall);
            // a band of paint under the eaves, the corners of stone
            foreach (float s in new[] { -1f, 1f }) B(plaster, 0f, top + h - 0.12f, s * (d * 0.5f + 0.02f), w + 0.02f, 0.24f, 0.04f, Blue);
            foreach (float a in new[] { -1f, 1f }) foreach (float b in new[] { -1f, 1f }) B(stone, a * (w * 0.5f - 0.15f), top + h * 0.5f, b * (d * 0.5f - 0.15f), 0.42f, h, 0.42f, J(Grey * 1.08f, 0.05f));
            // the chimney
            B(stone, w * 0.25f, top + h + rise * 0.6f + 0.6f, -d * 0.18f, 0.6f, rise + 0.9f, 0.6f, J(Grey * 0.9f));
            B(dark, w * 0.25f, top + h + rise * 1.1f + 0.62f, -d * 0.18f, 0.42f, 0.04f, 0.42f, new Color(0.12f, 0.1f, 0.09f));

            // the door: a frame of timber, a step, and the leaf on its hinge
            float dx = big ? 0f : (i % 2 == 0 ? -w * 0.18f : w * 0.18f), fz = d * 0.5f;
            B(wood, dx, top + 2.25f, fz + 0.06f, 1.6f, 0.22f, 0.16f, J(Timber * 0.8f));
            foreach (float s in new[] { -1f, 1f }) B(wood, dx + s * 0.7f, top + 1.08f, fz + 0.06f, 0.16f, 2.2f, 0.16f, J(Timber * 0.8f));
            B(dark, dx, top + 1.06f, fz + 0.01f, 1.24f, 2.12f, 0.04f, new Color(0.08f, 0.07f, 0.06f));
            B(stone, dx, top - 0.12f, fz + 0.45f, 1.7f, 0.3f, 0.7f, J(Grey * 1.1f), true);
            {
                var hinge = new GameObject("PortDoor").transform;
                hinge.SetParent(models, false);
                hinge.SetPositionAndRotation(W(L(dx - 0.6f, fz + 0.04f).x, top + 0.02f, L(dx - 0.6f, fz + 0.04f).z), Q(yaw));
                var mat = PS2Materials.Get("port_door_" + (i % 3), PS2Textures.Wood, i % 3 == 0 ? Blue * 1.1f : J(Timber * 0.95f, 0.04f));
                PS2Spawn.Box(hinge, "Leaf", new Vector3(1.2f, 2.08f, 0.07f), new Vector3(0.6f, 1.04f, 0.04f), mat);
                var iron = PS2Materials.Get("chest_iron", PS2Textures.Metal, new Color(0.35f, 0.33f, 0.3f));
                foreach (float by in new[] { 0.45f, 1.6f }) PS2Spawn.Box(hinge, "Band", new Vector3(1.1f, 0.07f, 0.03f), new Vector3(0.6f, by, 0.09f), iron);
                PS2Spawn.Box(hinge, "Ring", new Vector3(0.1f, 0.1f, 0.06f), new Vector3(1.02f, 1.05f, 0.1f), iron);
                PortDoors.Add(hinge);
            }
            // the windows: a dark opening, a sill, painted shutters half open; on the front and on each side
            void Window(float a, float yy, float b, float face, float size)
            {
                Quaternion f = Quaternion.Euler(0f, face, 0f);
                Vector3 n = f * Vector3.forward, r = f * Vector3.right, p = new Vector3(a, 0f, b);
                Vector3 c0 = p + n * 0.02f;
                B(dark, c0.x, yy, c0.z, 0.0f + (Mathf.Abs(n.x) > 0.5f ? 0.04f : size), size * 1.1f, Mathf.Abs(n.x) > 0.5f ? size : 0.04f, new Color(0.1f, 0.08f, 0.07f));
                Vector3 sill = p + n * 0.12f; B(stone, sill.x, yy - size * 0.6f, sill.z, Mathf.Abs(n.x) > 0.5f ? 0.26f : size + 0.25f, 0.1f, Mathf.Abs(n.x) > 0.5f ? size + 0.25f : 0.26f, J(Grey * 1.15f));
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 sh = p + r * s * (size * 0.5f + 0.2f) + n * 0.18f;
                    B(wood, sh.x, yy, sh.z, 0.05f, size * 1.08f, size * 0.5f, J(Blue, 0.05f), false, 0f, 0f, face + s * 62f + 90f);
                }
                Vector3 lint = p + n * 0.05f; B(wood, lint.x, yy + size * 0.62f, lint.z, Mathf.Abs(n.x) > 0.5f ? 0.14f : size + 0.3f, 0.14f, Mathf.Abs(n.x) > 0.5f ? size + 0.3f : 0.14f, J(Timber * 0.8f));
            }
            float wy = top + 1.55f;
            foreach (float s in new[] { -1f, 1f }) if (Mathf.Abs(s * w * 0.3f - dx) > 1.4f) Window(s * w * 0.3f, wy, fz, 0f, 0.85f);
            if (big) { foreach (float s in new[] { -1f, 0f, 1f }) Window(s * w * 0.32f, top + 4.05f, fz, 0f, 0.8f); }
            Window(w * 0.5f, wy, -d * 0.1f, 90f, 0.75f);
            Window(-w * 0.5f, wy, d * 0.1f, -90f, 0.75f);

            // round it: a pergola with a vine (one house in two), a bench by the door, nets, oars, jars, fish drying
            float px = dx + (dx > 0f ? -1.9f : 1.9f) * (big ? 1.4f : 1f);
            if (i % 2 == 0 || big)
            {
                float pw = big ? 5.2f : 3.6f, pd = 2.8f, ph = 2.6f;
                foreach (float s in new[] { -1f, 1f }) { var p = L(px + s * pw * 0.5f, fz + pd); Box(wood, p.x, G(p.x, p.z) + ph * 0.5f, p.z, 0.18f, ph, 0.18f, J(Timber), yaw, false); }
                foreach (float s in new[] { -1f, 1f }) B(wood, px + s * pw * 0.5f, top + ph, fz + pd * 0.5f, 0.14f, 0.14f, pd + 0.4f, J(Timber));
                for (int k = 0; k < 4; k++) B(wood, px, top + ph + 0.1f, fz + 0.3f + k * pd / 3.4f, pw + 0.5f, 0.1f, 0.1f, J(Timber * 1.1f));
                for (int k = 0; k < 6; k++) B(cloth, px + R(-pw, pw) * 0.4f, top + ph + 0.22f, fz + R(0.3f, pd), R(1f, 1.8f), 0.1f, R(0.8f, 1.4f), J(Vine, 0.18f), false, 0f, 0f, R(0f, 90f));
B(cloth, px + pw * 0.5f, top + ph * 0.5f, fz + pd + 0.12f, 0.12f, ph * 0.95f, 0.12f, J(Vine * 0.8f, 0.1f), false, 0f, 6f); B(cloth, px + pw * 0.5f, top + ph * 0.8f, fz + pd + 0.1f, 0.5f, 0.6f, 0.3f, J(Vine, 0.12f));
            }
            {
                var b = L(px, fz + 0.45f);
                Bench(b.x, Mathf.Max(G(b.x, b.z), top - 0.25f), b.z, yaw, 1.5f);
            }
            {
                // a net hung on a side wall, its corks, two oars leaning by it
                float s = i % 2 == 0 ? 1f : -1f;
                B(cloth, s * (w * 0.5f + 0.05f), top + 1.4f, -d * 0.22f, 0.04f, 1.9f, 2.6f, J(NetC, 0.1f));
                for (int k = 0; k < 5; k++) B(wood, s * (w * 0.5f + 0.08f), top + 2.32f, -d * 0.22f - 1.1f + k * 0.55f, 0.08f, 0.1f, 0.14f, new Color(0.75f, 0.62f, 0.4f));
                foreach (float o2 in new[] { 0.9f, 1.25f }) B(wood, s * (w * 0.5f + 0.25f), top + 1.25f, d * 0.12f + o2, 0.08f, 2.7f, 0.08f, J(Timber * 1.1f), false, 0f, s * 12f);
                foreach (float o2 in new[] { 0.9f, 1.25f }) B(wood, s * (w * 0.5f + 0.13f), top + 0.25f, d * 0.12f + o2, 0.06f, 0.5f, 0.2f, J(Timber * 1.1f), false, 0f, s * 12f);
            }
            {
                // jars and a pot of herbs by the door
                var a = L(dx + (dx > 0f ? 1.3f : -1.3f), fz + 0.55f); Model("greek_amphora", a.x, a.z, 0.85f, R(0f, 360f), null, G(a.x, a.z));
                var p = L(dx + (dx > 0f ? 1.05f : -1.05f), fz + 1.25f); Box(plaster, p.x, G(p.x, p.z) + 0.22f, p.z, 0.42f, 0.44f, 0.42f, J(new Color(0.7f, 0.38f, 0.22f)), yaw, false); Box(cloth, p.x, G(p.x, p.z) + 0.55f, p.z, 0.5f, 0.3f, 0.5f, J(Vine * 1.2f, 0.1f), yaw + 45f, false);
            }
            if (i % 3 != 2)
            {
                // fish drying on a line
                float s = i % 2 == 0 ? -1f : 1f;
                var r0 = L(s * (w * 0.5f + 1.6f), d * 0.35f); var r1 = L(s * (w * 0.5f + 1.6f), -d * 0.35f);
                foreach (var rp in new[] { r0, r1 }) Box(wood, rp.x, G(rp.x, rp.z) + 0.9f, rp.z, 0.12f, 1.8f, 0.12f, J(Timber), yaw, false);
                var mid = (r0 + r1) * 0.5f; float gy = Mathf.Max(G(r0.x, r0.z), G(r1.x, r1.z));
                Box(wood, mid.x, gy + 1.75f, mid.z, 0.06f, 0.06f, d * 0.7f + 0.2f, J(Timber), yaw, false);
                for (int k = 0; k < 7; k++) { var fp = Vector3.Lerp(r0, r1, (k + 0.7f) / 7.4f); Box(stone, fp.x, gy + 1.45f, fp.z, 0.06f, 0.48f, 0.14f, J(new Color(0.75f, 0.78f, 0.8f), 0.1f), yaw + R(-10f, 10f), false); }
            }
            Vector3 door = L(dx, fz + 1.05f); door.y = 0f;
            return (door, q * Vector3.forward);
        }

        static void Boat(float x, float z, float yaw)
        {
            float y = -o.y + 0.1f;
            Vector3 c = W(x, y, z);
            var q = Q(yaw);
            void B(Vector3 p, Vector3 s, float ry, float rx, Color k) => wood.AddBox(c + q * p, s, q * Quaternion.Euler(rx, ry, 0f), k);
            Color w = J(Timber * 0.95f, 0.15f);
            B(new Vector3(0f, 0.05f, 0f), new Vector3(1.5f, 0.16f, 5f), 0f, 0f, w * 0.8f);
            foreach (float s in new[] { -1f, 1f }) { B(new Vector3(s * 0.85f, 0.4f, 0f), new Vector3(0.12f, 0.8f, 4.6f), 0f, 0f, w); B(new Vector3(s * 0.5f, 0.45f, 2.9f), new Vector3(0.12f, 0.9f, 1.7f), -s * 34f, 0f, w); B(new Vector3(s * 0.5f, 0.45f, -2.9f), new Vector3(0.12f, 0.9f, 1.7f), s * 34f, 0f, w); }
            B(new Vector3(0f, 0.55f, 0.6f), new Vector3(1.7f, 0.1f, 0.4f), 0f, 0f, w * 1.1f); B(new Vector3(0f, 0.55f, -1.2f), new Vector3(1.7f, 0.1f, 0.4f), 0f, 0f, w * 1.1f);
            B(new Vector3(0f, 2f, 0.4f), new Vector3(0.14f, 4f, 0.14f), 0f, 0f, w);
        }

        /// <summary>The cliff tower's door (barred from inside until someone lifts the bar), its collider and the bar.</summary>
        public static Transform CliffDoor, CliffBar;
        public static Collider CliffDoorCol;
        public const float TowerA = 4.5f, TowerH = 3.4f;

        /// <summary>A watchtower one goes into and up: four floors joined by stairs of stone in the shape of an L,
        /// each turned half round from the one below (a railing by each opening), the battlements on top under a red roof on posts; slits, bands of stone, the
        /// quoins; torches, beds, a table, crates and arms inside. Its door looks south. The watchtower stands open (and
        /// a stair in it goes down to the catacombs); the cliff tower is barred from inside, and its way down comes up
        /// from the catacombs' other end. On top of it, wrapped in a rag, the goddess' head.</summary>
        static void Tower(string id)
        {
            bool cliff = id == "tower2";
            const float a = TowerA, t = 0.5f, H = TowerH, i = a - t, Lw = 1.4f;
            Color st = cliff ? new Color(0.6f, 0.57f, 0.52f) : new Color(0.68f, 0.58f, 0.46f), dk = new Color(0.1f, 0.08f, 0.07f);
            float b = -1e9f, low = 1e9f;
            foreach (float x in new[] { -a, a, 0f }) foreach (float z in new[] { -a, a, 0f }) { b = Mathf.Max(b, G(x, z)); low = Mathf.Min(low, G(x, z)); }
            b += 0.4f;
            float top = b + 4f * H, wallH = 4f * H;
            Vector3 F(int f, float x, float z) => Quaternion.Euler(0f, 90f * f, 0f) * new Vector3(x, 0f, z);
            // the base and the walls (a door in the south one)
            Box(stone, 0f, (low - 1.2f + b) * 0.5f, 0f, 2f * a + 0.8f, b - low + 1.2f, 2f * a + 0.8f, J(st * 0.88f, 0.04f));
            Box(stone, 0f, b + wallH * 0.5f, a - t * 0.5f, 2f * a, wallH, t, J(st, 0.04f));
            foreach (float s in new[] { -1f, 1f }) Box(stone, s * (a - t * 0.5f), b + wallH * 0.5f, 0f, t, wallH, 2f * a - 2f * t, J(st, 0.04f));
            foreach (float s in new[] { -1f, 1f }) Box(stone, s * (a + 0.9f) * 0.5f, b + wallH * 0.5f, -a + t * 0.5f, a - 0.9f, wallH, t, J(st, 0.04f));
            Box(stone, 0f, b + 2.7f + (wallH - 2.7f) * 0.5f, -a + t * 0.5f, 1.8f, wallH - 2.7f, t, J(st, 0.04f));
            // outside: bands at each floor, quoins, slits, the door's frame and steps up to it
            for (int k = 1; k <= 4; k++)
            {
                float y = b + k * H - 0.1f;
                foreach (float s in new[] { -1f, 1f }) { Box(stone, 0f, y, s * (a + 0.1f), 2f * a + 0.4f, 0.26f, 0.22f, J(st * 1.08f), 0f, false); Box(stone, s * (a + 0.1f), y, 0f, 0.22f, 0.26f, 2f * a + 0.4f, J(st * 1.08f), 0f, false); }
            }
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) for (int k = 0; k < 9; k++) { bool big = k % 2 == 0; Box(stone, sx * (a + 0.03f) - sx * (big ? 0f : 0.15f), b + 0.75f + k * 1.5f, sz * (a + 0.03f) - sz * (big ? 0.15f : 0f), big ? 0.75f : 0.5f, 1.4f, big ? 0.5f : 0.75f, J(st * 1.12f, 0.04f), 0f, false); }
            for (int k = 0; k < 4; k++) for (int f = 0; f < 4; f++)
            {
                if (k == 0 && f == 2) continue; // the door
                Vector3 n = F(f, 0f, 1f), p = n * (a + 0.02f);
                for (int s2 = -1; s2 <= 1; s2 += 2) { var q = p + Vector3.Cross(Vector3.up, n) * s2 * 1.8f; Box(dark, q.x, b + k * H + 1.8f, q.z, Mathf.Abs(n.x) > 0.5f ? 0.06f : 0.22f, 1.1f, Mathf.Abs(n.x) > 0.5f ? 0.22f : 0.06f, dk, 0f, false); }
            }
            Box(wood, 0f, b + 2.82f, -a - 0.05f, 2.2f, 0.26f, 0.3f, J(Timber * 0.8f), 0f, false);
            foreach (float s in new[] { -1f, 1f }) Box(stone, s * 1.02f, b + 1.35f, -a - 0.05f, 0.26f, 2.7f, 0.3f, J(st * 1.12f), 0f, false);
            {
                float gy = G(0f, -a - 1.6f);
                int n = Mathf.Max(1, Mathf.CeilToInt((b - gy) / 0.3f));
                for (int k = 0; k < n; k++) { float h = (b - gy) * (k + 1) / n; Box(stone, 0f, gy - 0.4f + (h + 0.4f) * 0.5f, -a - 0.3f - (n - 1 - k) * 0.45f, 2.4f, h + 0.4f, 0.5f, J(st * 1.02f, 0.04f)); }
            }
            // the floors: each has its way up, a stair in the shape of an L (a flight along one wall, a landing in the
            // corner, a flight along the next wall), and each floor's stair is turned half round from the one below, so
            // one comes off it onto the floor and walks across a corner to the next (the opening above it has a railing)
            const float e = 1.6f; // where the second flight ends (and the next floor's stair starts, on the far side)
            void BY(MeshBuilder m, float yaw, float x, float y, float z, float sx, float sy, float sz, Color c, bool solid = true, float pitch = 0f) { var p = Quaternion.Euler(0f, yaw, 0f) * new Vector3(x, 0f, z); Box(m, p.x, y, p.z, sx, sy, sz, c, yaw, solid, pitch); }
            void Flight(float yaw, float zs, float ze, float y)
            {
                float rn = ze - zs, rise = H * 0.5f, len = Mathf.Sqrt(rn * rn + rise * rise), ang = Mathf.Atan2(rise, rn) * Mathf.Rad2Deg;
                BY(stone, yaw, -i + Lw * 0.5f, y + rise * 0.5f - 0.12f, (zs + ze) * 0.5f, Lw, 0.25f, len + 0.15f, J(st * 0.95f, 0.05f), true, -ang);
                for (int k = 0; k < 7; k++) BY(stone, yaw, -i + Lw * 0.5f, y + (k + 0.5f) / 7f * rise + 0.02f, zs + (k + 0.5f) / 7f * rn, Lw - 0.05f, 0.06f, 0.16f, J(st * 1.1f), false);
            }
            for (int f = 0; f < 4; f++)
            {
                float y0 = b + f * H, Y = 180f * f;
                Flight(Y, -e, i - Lw, y0);
                BY(stone, Y, -i + Lw * 0.5f, y0 + H * 0.5f - 0.15f, i - Lw * 0.5f, Lw, 0.3f, Lw, J(st * 0.95f, 0.05f)); // the landing
                Flight(Y + 90f, -(i - Lw), e, y0 + H * 0.5f);
                // the floor it reaches (k = f + 1), with the L-shaped opening over this stair
                float yk = y0 + H;
                BY(wood, Y, Lw * 0.5f, yk - 0.15f, -Lw * 0.5f, 2f * i - Lw, 0.3f, 2f * i - Lw, J(cliff ? Timber * 0.85f : Timber, 0.08f));
                BY(wood, Y, (e + i) * 0.5f, yk - 0.15f, i - Lw * 0.5f, i - e, 0.3f, Lw, J(Timber, 0.08f));
                BY(wood, Y, -i + Lw * 0.5f, yk - 0.15f, -(e + i) * 0.5f, Lw, 0.3f, i - e, J(Timber, 0.08f));
                for (int k = 0; k < 7; k++) BY(wood, Y, -i + Lw + 0.05f + k * 0.93f, yk + 0.01f, -Lw * 0.5f, 0.05f, 0.02f, 2f * i - Lw, J(Timber * 0.7f), false);
                // the railing round the opening (open only where the stair comes up)
                BY(wood, Y, -i + Lw + 0.07f, yk + 0.5f, (i - Lw - e) * 0.5f, 0.14f, 1f, i - Lw + e, J(Timber * 0.9f));
                BY(wood, Y, (-i + Lw + e) * 0.5f, yk + 0.5f, i - Lw - 0.07f, i - Lw + e, 1f, 0.14f, J(Timber * 0.9f));
                BY(wood, Y, -i + Lw * 0.5f, yk + 0.5f, -e + 0.07f, Lw, 1f, 0.14f, J(Timber * 0.9f));
                for (int k = 0; k < 4; k++) { BY(wood, Y, -i + Lw + 0.07f, yk + 0.5f, -e + 0.1f + k * (i - Lw + e - 0.2f) / 3f, 0.12f, 1f, 0.12f, J(Timber * 0.8f), false); BY(wood, Y, -i + Lw + 0.1f + k * (i - Lw + e - 0.2f) / 3f, yk + 0.5f, i - Lw - 0.07f, 0.12f, 1f, 0.12f, J(Timber * 0.8f), false); }
                // a torch on each floor
                var tp = Quaternion.Euler(0f, Y, 0f) * new Vector3(i - 0.12f, 0f, -1.5f); Torch(tp.x, y0 + 2.2f, tp.z, Y - 90f);
            }
            // inside: the ground floor (crates, jars, a rack of spears, the way down), the floors (beds, a table, arms)
            {
                float y = b;
                Model("crates_sacks", 2.6f, 2.8f, 1.1f, 20f, null, y); Model("greek_amphora", 3.3f, -1.5f, 0.85f, 0f, null, y); Model("greek_amphora", 3.4f, -0.7f, 0.8f, 40f, null, y);
                Model("weapon_rack", 2.6f, -3.6f, 1.6f, 0f, null, y);
                // the stairwell: a low wall round three sides of a dark opening (the stair goes down under the tower)
                float wx = 1.3f, wz = 0.6f;
                Box(dark, wx, y + 0.02f, wz, 1.6f, 0.04f, 2f, new Color(0.02f, 0.02f, 0.02f), 0f, false);
                for (int k = 0; k < 3; k++) Box(stone, wx, y - 0.1f - k * 0.3f, wz - 0.6f + k * 0.5f, 1.5f, 0.12f, 0.45f, J(st * 0.8f), 0f, false);
                Box(stone, wx, y + 0.45f, wz + 1.1f, 2f, 0.9f, 0.25f, J(st * 1.05f)); foreach (float s in new[] { -1f, 1f }) Box(stone, wx + s * 0.92f, y + 0.45f, wz, 0.25f, 0.9f, 2.2f, J(st * 1.05f));
                string w = cliff ? "cataB" : "cataA";
                Mark(w + "_door", wx, y, wz - 0.2f);
                Mark(w + "_out", wx, y + 0.2f, wz - 2.6f);
            }
            for (int k = 1; k <= 3; k++)
            {
                float y = b + k * H; int f = k - 1;
                Vector3 P(float x, float z) => Quaternion.Euler(0f, 180f * f, 0f) * new Vector3(x, 0f, z);
                float Y = 180f * f;
                // (the stair below opens on the west and north here, this floor's own stair climbs the east and south)
                if (k == 1) { for (int s = 0; s < 3; s++) { var p = P(-1.6f + s * 1.6f, -1f); Box(cloth, p.x, y + 0.12f, p.z, 0.9f, 0.22f, 1.9f, J(new Color(0.62f, 0.55f, 0.4f), 0.1f), Y, false); } var c = P(-3f, -3f); Chest(c.x, y, c.z, Y); }
                if (k == 2) { var p = P(0.8f, -0.8f); Box(wood, p.x, y + 0.78f, p.z, 1.8f, 0.1f, 1f, J(Timber), Y); foreach (float s in new[] { -1f, 1f }) { var l = P(0.8f + s * 0.75f, -0.8f); Box(wood, l.x, y + 0.38f, l.z, 0.12f, 0.76f, 0.8f, J(Timber * 0.9f), Y, false); } var b2 = P(0.8f, -1.75f); Bench(b2.x, y, b2.z, Y, 1.6f); var am = P(-3.2f, -3.2f); Model("greek_amphora", am.x, am.z, 0.85f, 0f, null, y); }
                if (k == 3) { var r = P(-2.9f, -3.6f); Model("weapon_rack", r.x, r.z, 1.6f, Y, null, y); var cr = P(-1.8f, 1.6f); Model("crates_sacks", cr.x, cr.z, 1f, 0f, null, y); }
            }
            // the top: the floor (an opening over the last ramp), the parapet with its merlons, the roof on posts
            foreach (float s in new[] { -1f, 1f })
            {
                Box(stone, 0f, top + 0.55f, s * (a - t * 0.5f), 2f * a, 1.1f, t, J(st, 0.04f)); Box(stone, s * (a - t * 0.5f), top + 0.55f, 0f, t, 1.1f, 2f * a, J(st, 0.04f));
                for (int k = 0; k < 4; k++) { float u = -a + 0.6f + k * (2f * a - 1.2f) / 3f; Box(stone, u, top + 1.4f, s * (a - t * 0.5f), 0.9f, 0.6f, t, J(st * 1.04f), 0f, false); Box(stone, s * (a - t * 0.5f), top + 1.4f, u, t, 0.6f, 0.9f, J(st * 1.04f), 0f, false); }
            }
            foreach (float x in new[] { -i + 0.3f, i - 0.3f }) foreach (float z in new[] { -i + 0.3f, i - 0.3f }) Box(wood, x, top + 1.6f, z, 0.32f, 3.2f, 0.32f, J(Timber), 0f, false);
            for (int k = 0; k < 4; k++) Box(roof, 0f, top + 3.4f + k * 0.55f, 0f, 2f * a + 1f - k * 2.3f, 0.6f, 2f * a + 1f - k * 2.3f, J(new Color(0.66f, 0.26f, 0.18f)), 0f, false);
            if (!cliff)
            {
                Model("bronze_brazier", 1.2f, 1.2f, 1.4f, 0f, null, top);
                Box(cloth, 0f, b + wallH - 2.2f, -a - 0.08f, 1.6f, 3.6f, 0.05f, new Color(0.62f, 0.12f, 0.08f), 0f, false);
                Model("boulder_rock", 7f, 3f, 1.8f, 40f, null, G(7f, 3f)); Model("crates_sacks", 6.2f, -3.5f, 1.1f, 30f, null, G(6.2f, -3.5f));
            }
            else
            {
                // ivy on the old stones, the door barred from inside, the head on top
                for (int k = 0; k < 14; k++) { float u = R(-a, a), h = R(0.5f, 8f); bool ew = k % 2 == 0; float s = k % 4 < 2 ? 1f : -1f; Box(cloth, ew ? s * (a + 0.06f) : u, b + h * 0.5f, ew ? u : s * (a + 0.06f), ew ? 0.05f : R(0.8f, 1.8f), h, ew ? R(0.8f, 1.8f) : 0.05f, J(new Color(0.24f, 0.36f, 0.14f), 0.15f), 0f, false); }
                CliffDoor = new GameObject("CliffDoor").transform;
                CliffDoor.SetParent(models, false);
                CliffDoor.SetPositionAndRotation(W(-0.9f, b + 0.02f, -a + t), Q());
                var wd = PS2Materials.Get("cliff_door", PS2Textures.Wood, new Color(0.4f, 0.27f, 0.16f));
                var iron = PS2Materials.Get("chest_iron", PS2Textures.Metal, new Color(0.35f, 0.33f, 0.3f));
                PS2Spawn.Box(CliffDoor, "Leaf", new Vector3(1.8f, 2.68f, 0.12f), new Vector3(0.9f, 1.34f, -0.06f), wd);
                foreach (float by in new[] { 0.5f, 1.4f, 2.3f }) PS2Spawn.Box(CliffDoor, "Band", new Vector3(1.7f, 0.08f, 0.04f), new Vector3(0.9f, by, -0.14f), iron);
                var cgo = new GameObject("CliffDoorCol"); cgo.transform.SetParent(cols, false); cgo.transform.SetPositionAndRotation(W(0f, b + 1.35f, -a + t * 0.5f), Q());
                var bc = cgo.AddComponent<BoxCollider>(); bc.size = new Vector3(1.8f, 2.7f, 0.6f); CliffDoorCol = bc;
                CliffBar = new GameObject("CliffBar").transform; CliffBar.SetParent(models, false); CliffBar.SetPositionAndRotation(W(0f, b + 1.3f, -a + t + 0.12f), Q());
                PS2Spawn.Box(CliffBar, "Bar", new Vector3(2.3f, 0.2f, 0.16f), Vector3.zero, wd);
                foreach (float s in new[] { -1f, 1f }) Box(wood, s * 1.1f, b + 1.3f, -a + t + 0.12f, 0.16f, 0.34f, 0.24f, J(Timber * 0.7f), 0f, false);
                Things.Add(new Ch1Thing { Kind = "bar", Where = "tower2", Pos = W(0f, b, -a + t + 0.9f), Stand = W(0f, b, -a + t + 0.9f) });
                Things.Add(new Ch1Thing { Kind = "barred", Where = "tower2", Pos = W(0f, b, -a - 0.7f), Stand = W(0f, b, -a - 0.7f) });
                // the head: on a crate by the parapet, wrapped in a rag
                Box(wood, 1.8f, top + 0.4f, 2.2f, 0.9f, 0.8f, 0.7f, J(Timber * 0.9f));
                Box(cloth, 1.8f, top + 0.83f, 2.2f, 0.95f, 0.06f, 0.75f, J(new Color(0.55f, 0.5f, 0.42f)), 15f, false);
                Mark("head_spot", 1.8f, top + 0.86f, 2.2f);
                Things.Add(new Ch1Thing { Kind = "head", Where = "tower2", Pos = W(1.8f, top, 1.4f), Stand = W(1.8f, top, 1.4f) });
                Model("boulder_rock", -6.5f, 4f, 1.6f, 120f, null, G(-6.5f, 4f));
            }
            Mark(id, 0f, 0f, 0f);
            Mark(id + "_top", 0f, top + 0.2f, 0.5f);
            Mark(id + "_floor", 0f, b + 0.2f, -1.5f);
        }

        /// <summary>The catacombs between the two towers (built under the watchtower, at the depth of the cave): a hall
        /// at the foot of the stair, a corridor with niches to the ossuary (skulls on shelves, two sarcophagi), the
        /// dungeon with its cells behind bars, the bandits' den by their fire, and a last room whose stair goes up into
        /// the cliff tower.</summary>
        static void Catacombs()
        {
            Color st = new Color(0.42f, 0.39f, 0.35f), dk = new Color(0.27f, 0.25f, 0.23f), bone = new Color(0.86f, 0.83f, 0.74f), black = new Color(0.02f, 0.02f, 0.02f), iron = new Color(0.22f, 0.21f, 0.2f);
            const float Hc = 4.2f;
            Box(stone, 14f, -0.5f, 29f, 52f, 1f, 80f, J(dk));
            Box(stone, 14f, Hc + 0.5f, 29f, 52f, 1f, 80f, J(dk));
            void Wall(float x0, float z0, float x1, float z1) { float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f; Box(stone, cx, Hc * 0.5f, cz, Mathf.Max(1f, Mathf.Abs(x1 - x0)), Hc, Mathf.Max(1f, Mathf.Abs(z1 - z0)), J(st, 0.1f)); }
            void Room(float x0, float x1, float z0, float z1, params (char side, float at, float w)[] gaps)
            {
                foreach (char side in new[] { 'N', 'S', 'E', 'W' })
                {
                    bool ns = side == 'N' || side == 'S';
                    float line = side == 'N' ? z1 + 0.5f : side == 'S' ? z0 - 0.5f : side == 'E' ? x1 + 0.5f : x0 - 0.5f;
                    float from = (ns ? x0 : z0) - 1f, to = (ns ? x1 : z1) + 1f;
                    var g = new List<(float, float)>(); foreach (var q in gaps) if (q.side == side) g.Add((q.at - q.w * 0.5f, q.at + q.w * 0.5f));
                    g.Sort((p, q) => p.Item1.CompareTo(q.Item1));
                    float cur = from;
                    foreach (var (g0, g1) in g) { if (g0 - cur > 0.05f) { if (ns) Wall(cur, line, g0, line); else Wall(line, cur, line, g0); } cur = g1; }
                    if (to - cur > 0.05f) { if (ns) Wall(cur, line, to, line); else Wall(line, cur, line, to); }
                }
            }
            void Corr(float x0, float x1, float z0, float z1, bool alongZ)
            {
                if (alongZ) { Wall(x0 - 0.5f, z0, x0 - 0.5f, z1); Wall(x1 + 0.5f, z0, x1 + 0.5f, z1); }
                else { Wall(x0, z0 - 0.5f, x1, z0 - 0.5f); Wall(x0, z1 + 0.5f, x1, z1 + 0.5f); }
            }
            void Niches(float x0, float z0, float x1, float z1, float face)
            {
                // burial niches in a corridor's wall: dark hollows, a skull in some
                Vector3 d = new Vector3(x1 - x0, 0f, z1 - z0); float len = d.magnitude; d /= len;
                for (float u = 1.5f; u < len - 1f; u += 2.2f) for (int r = 0; r < 2; r++)
                {
                    Vector3 p = new Vector3(x0, 0f, z0) + d * u;
                    Box(dark, p.x, 0.9f + r * 1.3f, p.z, Mathf.Abs(d.x) > 0.5f ? 1.5f : 0.08f, 0.8f, Mathf.Abs(d.x) > 0.5f ? 0.08f : 1.5f, black, 0f, false);
                    if (R(0f, 1f) < 0.45f) { Vector3 n = Quaternion.Euler(0f, face, 0f) * Vector3.forward; Vector3 s = p + n * 0.15f; Box(plaster, s.x, 0.68f + r * 1.3f, s.z, 0.24f, 0.24f, 0.26f, J(bone, 0.05f), R(-20f, 20f), false); }
                }
            }
            // A: the hall at the foot of the watchtower's stair (the stair goes up to the south)
            Room(-5f, 5f, -1f, 9f, ('N', 0f, 3f), ('S', 0f, 2.4f));
            Wall(-1.7f, -1.5f, -1.7f, -6.5f); Wall(1.7f, -1.5f, 1.7f, -6.5f); Wall(-2.2f, -6.5f, 2.2f, -6.5f);
            Box(stone, 0f, -0.5f, -4f, 4f, 1f, 6f, J(dk));
            for (int k = 0; k < 6; k++) Box(stone, 0f, (k + 1) * 0.35f * 0.5f, -1.85f - k * 0.7f, 2.4f, (k + 1) * 0.35f, 0.7f, J(st * 1.05f));
            Mark("cataA_exit", 0f, 0f, -2.3f); Mark("cataA_in", 0f, 0.2f, 2.5f); Mark("cata_in", 0f, 0.2f, 2.5f);
            Torch(-4.85f, 2.4f, 4f, 90f); Torch(4.85f, 2.4f, 4f, -90f);
            for (int k = 0; k < 6; k++) Box(stone, R(-4f, 4f), 0.2f, R(1f, 8f), R(0.3f, 0.8f), 0.4f, R(0.3f, 0.7f), J(st * 0.9f, 0.1f), R(0f, 90f), false);
            // the corridor to the ossuary
            Corr(-1.5f, 1.5f, 9f, 23f, true);
            Niches(-1.47f, 9f, -1.47f, 23f, 90f); Niches(1.47f, 9f, 1.47f, 23f, -90f);
            Torch(-1.85f, 2.4f, 16f, 90f);
            // B: the ossuary: skulls on shelves all round, two sarcophagi
            Room(-7f, 7f, 23f, 35f, ('S', 0f, 3f), ('E', 29f, 3f));
            for (int r = 0; r < 3; r++)
            {
                float y = 0.7f + r * 0.95f;
                Box(stone, 0f, y, 34.75f, 14f, 0.12f, 0.5f, J(st * 1.1f), 0f, false); Box(stone, -6.75f, y, 29f, 0.5f, 0.12f, 12f, J(st * 1.1f), 0f, false);
                for (int k = 0; k < 24; k++) Box(plaster, -6.6f + k * 0.56f, y + 0.18f, 34.7f, 0.26f, 0.24f, 0.28f, J(bone, 0.06f), R(-15f, 15f), false);
                for (int k = 0; k < 20; k++) Box(plaster, -6.7f, y + 0.18f, 23.5f + k * 0.56f, 0.28f, 0.24f, 0.26f, J(bone, 0.06f), R(-15f, 15f), false);
                for (int k = 0; k < 10; k++) Box(plaster, -6.6f + k * 1.3f, y + 0.08f, 34.5f, 0.9f, 0.08f, 0.1f, J(bone, 0.06f), R(-5f, 5f), false);
            }
            foreach (float s in new[] { -1f, 1f }) { Box(stone, s * 3f, 0.5f, 29f, 1.3f, 1f, 2.6f, J(Grey * 0.85f)); Box(stone, s * 3f, 1.07f, 29f, 1.45f, 0.16f, 2.75f, J(Grey * 0.95f), s * 4f, false); }
            Torch(6.85f, 2.4f, 25f, -90f); Torch(-6.85f, 2.4f, 33f, 90f);
            // the corridor east to the dungeon
            Corr(7f, 21f, 27.5f, 30.5f, false);
            Niches(7f, 27.53f, 21f, 27.53f, 0f); Niches(7f, 30.47f, 21f, 30.47f, 180f);
            Torch(14f, 2.4f, 30.85f, 180f);
            // C: the dungeon: three cells behind bars along the south wall, the guards' table, chains
            Room(21f, 35f, 22f, 36f, ('W', 29f, 3f), ('N', 28f, 3f));
            foreach (float x in new[] { 26f, 30f }) Wall(x, 22f, x, 26f);
            for (float x = 21.2f; x < 34.9f; x += 0.32f)
            {
                bool door = (x > 22.6f && x < 23.8f) || (x > 30.6f && x < 31.8f);
                if (door) continue;
                Box(dark, x, Hc * 0.5f, 26.1f, 0.07f, Hc, 0.07f, iron, 0f, false);
            }
            foreach (float y in new[] { 0.15f, 2.2f, 4.1f }) Box(dark, 28f, y, 26.1f, 14f, 0.08f, 0.08f, iron, 0f, false);
            PS2Spawn.BoxCollider(cols, W(24.9f, Hc * 0.5f, 26.1f), new Vector3(2.2f, Hc, 0.2f), Q()); PS2Spawn.BoxCollider(cols, W(28f, Hc * 0.5f, 26.1f), new Vector3(4f, Hc, 0.2f), Q()); PS2Spawn.BoxCollider(cols, W(33.4f, Hc * 0.5f, 26.1f), new Vector3(3.2f, Hc, 0.2f), Q()); PS2Spawn.BoxCollider(cols, W(21.8f, Hc * 0.5f, 26.1f), new Vector3(1.6f, Hc, 0.2f), Q());
            Box(dark, 24.4f, Hc * 0.5f, 26.7f, 0.07f, Hc, 1.2f, iron, 0f, false); // a cell's door of bars, open
            foreach (float cx in new[] { 23.5f, 28f, 32.5f })
            {
                Box(cloth, cx + R(-0.8f, 0.8f), 0.05f, 23.6f, 1.6f, 0.1f, 1.1f, J(new Color(0.6f, 0.52f, 0.3f), 0.1f), R(-10f, 10f), false);
                foreach (float s in new[] { -0.7f, 0.7f }) { Box(dark, cx + s, 2.4f, 22.15f, 0.12f, 0.12f, 0.2f, iron, 0f, false); for (int k = 0; k < 5; k++) Box(dark, cx + s, 2.25f - k * 0.17f, 22.2f, 0.06f, 0.12f, 0.06f, iron, 0f, false, 0f, k * 30f); }
            }
            for (int k = 0; k < 7; k++) Box(plaster, 32.5f + R(-1.2f, 1.2f), 0.06f, 23.2f + R(0f, 1.6f), R(0.25f, 0.6f), 0.08f, 0.08f, J(bone), R(0f, 180f), false);
            Box(plaster, 32.2f, 0.15f, 23f, 0.26f, 0.24f, 0.28f, J(bone), 30f, false);
            Box(wood, 28.2f, 0.78f, 32.5f, 1.8f, 0.1f, 1f, J(Timber)); foreach (float s in new[] { -1f, 1f }) Box(wood, 28.2f + s * 0.75f, 0.38f, 32.5f, 0.12f, 0.76f, 0.8f, J(Timber * 0.9f), 0f, false);
            Model("greek_amphora", 34f, 35f, 0.85f, 0f); Model("weapon_rack", 34.3f, 30f, 1.6f, -90f);
            Box(wood, 28.5f, 0.86f, 32.3f, 0.3f, 0.06f, 0.2f, J(new Color(0.75f, 0.7f, 0.55f)), 20f, false); // dice and a cup
            Torch(21.15f, 2.4f, 33f, 90f); Torch(34.85f, 2.4f, 33f, -90f);
            Mark("cata_c", 28f, 0f, 30f);
            Mark("cb2", 27.6f, 0.2f, 31.6f); Mark("cb3", 28.8f, 0.2f, 33.4f); Mark("cb4", 24.5f, 0.2f, 29.5f);
            // the corridor north to the den
            Corr(26.5f, 29.5f, 36f, 50f, true);
            Niches(26.53f, 36f, 26.53f, 50f, 90f); Niches(29.47f, 36f, 29.47f, 50f, -90f);
            Torch(29.85f, 2.4f, 43f, -90f);
            // D: the bandits' den: their fire, bedrolls, the loot in crates and a chest
            Room(21f, 35f, 50f, 62f, ('S', 28f, 3f), ('W', 56f, 3f));
            FireAt(28f, 0f, 56f, 0.7f);
            for (int k = 0; k < 5; k++) { float an = (k * 72f + 30f) * Mathf.Deg2Rad; Box(cloth, 28f + Mathf.Sin(an) * 4.4f, 0.08f, 56f + Mathf.Cos(an) * 4.4f, 0.9f, 0.16f, 1.9f, J(new Color(0.5f, 0.4f, 0.3f), 0.15f), an * Mathf.Rad2Deg, false); }
            Model("crates_sacks", 33.5f, 60.5f, 1.1f, 20f); Model("crates_sacks", 22.6f, 60.6f, 1.1f, 70f); Model("greek_amphora", 34.2f, 52f, 0.85f, 0f); Model("greek_amphora", 33.6f, 51.4f, 0.8f, 0f);
            Chest(31f, 0f, 61.3f, 180f);
            Torch(34.85f, 2.4f, 56f, -90f); Torch(21.15f, 2.4f, 52.5f, 90f);
            Mark("cata_d", 28f, 0f, 56f);
            for (int k = 0; k < 3; k++) { float an = (k * 120f + 15f) * Mathf.Deg2Rad; Mark("cb" + (5 + k), 28f + Mathf.Sin(an) * 2.5f, 0.2f, 56f + Mathf.Cos(an) * 2.5f); }
            Mark("cb8", 32.5f, 0.2f, 59f);
            // the corridor west to the last room
            Corr(9f, 21f, 54.5f, 57.5f, false);
            Niches(9f, 54.53f, 21f, 54.53f, 0f); Niches(9f, 57.47f, 21f, 57.47f, 180f);
            // E: the last room, its stair up to the north (into the cliff tower)
            Room(-1f, 9f, 51f, 61f, ('E', 56f, 3f), ('N', 4f, 2.4f));
            Wall(2.3f, 61.5f, 2.3f, 66.5f); Wall(5.7f, 61.5f, 5.7f, 66.5f); Wall(1.8f, 66.5f, 6.2f, 66.5f);
            Box(stone, 4f, -0.5f, 64f, 4f, 1f, 6f, J(dk));
            for (int k = 0; k < 6; k++) Box(stone, 4f, (k + 1) * 0.35f * 0.5f, 61.85f + k * 0.7f, 2.4f, (k + 1) * 0.35f, 0.7f, J(st * 1.05f));
            Mark("cataB_exit", 4f, 0f, 62.3f); Mark("cataB_in", 4f, 0.2f, 58f);
            // the temple robber waits here, by the stair up to the cliff tower, with what he stole
            Mark("cata_e", 4f, 0f, 55f); Mark("cb_boss", 4f, 0.2f, 54.5f);
            Model("crates_sacks", 7.6f, 59.8f, 1.1f, 15f); Box(cloth, 6.8f, 0.05f, 58.6f, 1.4f, 0.08f, 2f, J(new Color(0.3f, 0.36f, 0.5f)), 10f, false);
            Torch(-0.85f, 2.4f, 56f, 90f); Torch(8.85f, 2.4f, 59f, -90f);
            for (int k = 0; k < 4; k++) Model("greek_amphora", R(0f, 2f), R(52f, 54f), 0.8f, R(0f, 360f));
            Box(plaster, 7f, 0.06f, 52.5f, 0.6f, 0.08f, 0.08f, J(bone), 20f, false); Box(plaster, 7.3f, 0.15f, 52.2f, 0.26f, 0.24f, 0.28f, J(bone), 60f, false);
            // the bandits of the ossuary
            Mark("cata_b", 0f, 0f, 29f);
            Mark("cb0", -3f, 0.2f, 27f); Mark("cb1", 3.5f, 0.2f, 31.5f);
        }

        static void Gates()
        {
            // a great propylon over the road, where the three roads meet; the frontier wall runs off to both sides, broken
            foreach (float s in new[] { -1f, 1f })
            {
                Box(stone, s * 11f, 5f, 0f, 7f, 11f, 9f, J(Grey * 1.12f, 0.03f)); Box(stone, s * 11f, 10.9f, 0f, 8f, 0.9f, 10f, J(Grey * 1.2f, 0.03f), 0f, false);
                foreach (float z in new[] { -4.2f, 4.2f }) Column(s * 5.6f, 0f, z, 0.75f, 9f, Marble);
                Model("hoplite_statue", s * 17.5f, 8f, 5f, -90f, null, G(s * 17.5f, 8f)); // (looking north, at whoever comes down the roads)
                Model("bronze_brazier", s * 7.8f, 9f, 1.6f, 0f, null, G(s * 7.8f, 9f));
                Box(cloth, s * 11f, 6.2f, 4.6f, 2.4f, 5f, 0.06f, new Color(0.16f, 0.22f, 0.5f), 0f, false);
            }
            Box(stone, 0f, 9.9f, 0f, 16f, 1.4f, 9.6f, J(Marble * 0.95f), 0f, false);
            foreach (float s in new[] { -1f, 1f }) Box(roof, 0f, 11.6f, s * 2.6f, 17f, 0.3f, 5.6f, J(Tile), 0f, false, s * 16f);
            foreach (float s in new[] { -1f, 1f }) for (int k = 0; k < 3; k++) Box(stone, 0f, 10.9f + k * 0.5f, s * 4.6f, 14f * (1f - k * 0.3f), 0.5f, 0.4f, Marble, 0f, false);
            // the gates themselves, shut: two leaves of timber banded with bronze between the towers
            Box(wood, 0f, 4.6f, 0f, 15f, 9.2f, 0.9f, J(Timber * 0.7f));
            for (int k = 0; k < 4; k++) Box(dark, 0f, 1.2f + k * 2.3f, 0.5f, 14.6f, 0.3f, 0.12f, new Color(0.45f, 0.33f, 0.18f), 0f, false);
            Box(dark, 0f, 4.6f, 0.5f, 0.2f, 9f, 0.14f, new Color(0.12f, 0.1f, 0.08f), 0f, false);
            // its guards, before it on the side the roads come from
            Mark("tgate", 0f, G(0f, 10f), 10f);
            for (int k = 0; k < 4; k++) { float x = -6f + k * 4f; Mark("tgate_" + k, x, G(x, 7f) + 0.6f, 7f); }
            Marks["tgate_face"] = Vector3.forward;
        }



        // ------------------------------------------------------------------ the grotto behind the waterfall
        /// <summary>A few metres of cave behind the falling water: one walks round the pool along a ledge, through the spray,
        /// into the rock; a chest at the back, the light green and blue through the water. The rock over it carries the
        /// river to the lip.</summary>
        static void FallsCave()
        {
            float F = Chapter1Gen.GrottoFloor;
            Vector3 back = new Vector3(Chapter1Gen.FallsUX, 0f, -Chapter1Gen.FallsUY).normalized;
            o = new Vector3(Chapter1Gen.WorldX(Chapter1Gen.FallsX), F, Chapter1Gen.WorldZ(Chapter1Gen.FallsY));
            turn = Mathf.Atan2(back.x, back.z) * Mathf.Rad2Deg; // local +z: into the cliff
            where = "falls_cave";
            float river = F + 14f;
            foreach (var s in Chapter1Gen.Streams) if (s.Upper && s.Level != null) river = s.Level[s.Level.Length - 1] - 0.22f;
            float top = river - 0.4f - F; // the rock's top, under the river's last run
            Color rk = new Color(0.4f, 0.39f, 0.37f), wet = new Color(0.3f, 0.33f, 0.34f);
            const float Front = 11.6f, Deep = 7f, Half = 2.9f, Tall = 3.3f;
            float zc = Front + Deep * 0.5f;
            // the floor, the walls, the back, the roof
            Box(rocks, 0f, -0.3f, zc + 0.3f, Half * 2f + 1f, 0.6f, Deep + 1.2f, J(wet, 0.05f));
            foreach (float s in new[] { -1f, 1f }) Box(rocks, s * (Half + 2.1f), Tall * 0.5f + 0.2f, zc + 0.4f, 4.2f, Tall + 1.6f, Deep + 1.4f, J(rk, 0.06f));
            Box(rocks, 0f, Tall * 0.5f + 0.2f, Front + Deep + 0.6f, Half * 2f + 8.4f, Tall + 1.6f, 1.2f, J(rk, 0.06f));
            Box(rocks, 0f, Tall + 0.4f, zc + 0.4f, Half * 2f + 8.4f, 0.8f, Deep + 1.4f, J(wet, 0.05f));
            // the rock over it, up to the river (from the lip back over the slope of the cut)
            if (top > Tall + 0.9f) Box(rocks, 0f, (Tall + 0.8f + top) * 0.5f, 18.5f, 14.4f, top - Tall - 0.8f, 13.6f, J(rk, 0.05f)); // (its face just behind the top of the falling water)
            // jagged edges round the mouth, drips hanging from the roof, stones on the floor
            foreach (float s in new[] { -1f, 1f }) for (int k = 0; k < 3; k++) Box(rocks, s * (Half - 0.2f + R(-0.2f, 0.2f)), 0.6f + k * 1f, Front + 0.2f, R(0.5f, 0.9f), R(0.8f, 1.3f), 0.7f, J(rk, 0.1f), R(-20f, 20f), false, R(-10f, 10f), R(-10f, 10f));
            for (int k = 0; k < 7; k++) Box(rocks, R(-Half + 0.5f, Half - 0.5f), Tall - R(0.2f, 0.45f), Front + R(0.8f, Deep - 0.6f), R(0.12f, 0.25f), R(0.3f, 0.8f), R(0.12f, 0.25f), J(wet, 0.1f), R(0f, 90f), false);
            for (int k = 0; k < 6; k++) Box(rocks, R(-Half + 0.4f, Half - 0.4f) * (k % 2 == 0 ? 1f : 0.6f), 0.15f, Front + R(0.6f, Deep - 1.5f), R(0.3f, 0.6f), R(0.2f, 0.4f), R(0.3f, 0.6f), J(rk, 0.12f), R(0f, 90f), false);
            // a ramp of rock from the ledge up onto the floor (the ground before the mouth is lower)
            Box(rocks, 0f, -0.5f, Front - 1.4f, Half * 2f + 0.6f, 0.6f, 3.2f, J(wet, 0.05f), 0f, true, -16f);
            // the light through the water, and the chest at the back
            Lamp(0f, Tall - 0.6f, Front + 1.6f, new Color(0.45f, 0.75f, 0.85f), 9f, 1.4f, true);
            Lamp(0f, 1.4f, Front + Deep - 1.4f, new Color(0.95f, 0.75f, 0.45f), 4f, 0.6f);
            Chest(0f, 0f, Front + Deep - 3.4f, 180f);
            Model("greek_amphora", -1.9f, Front + Deep - 3.5f, 0.85f, R(0f, 360f), null, 0f);
            Model("greek_amphora", 1.8f, Front + Deep - 3.1f, 0.7f, R(0f, 360f), null, 0f);
            Mark("falls_cave", 0f, 0f, Front + Deep * 0.5f);
            Mark("falls_cave_way", 0f, 0f, Front - 2.5f);
        }
        // ------------------------------------------------------------------ the frontier wall of Boeotia
        static readonly Color WallStone = new Color(0.66f, 0.6f, 0.5f), Iron = new Color(0.2f, 0.19f, 0.18f);
        /// <summary>The stretches of wall built (for the tests) and where the river goes through it.</summary>
        public static int WallPieces { get; private set; }
        public static int Culverts { get; private set; }
        /// <summary>The river's iron grate under the wall (its bars and what stops a man): burnt with the Persians' naphtha, gone.</summary>
        public static GameObject Grate;
        public static readonly List<Collider> GrateCols = new List<Collider>();
        static MeshBuilder bars;

        /// <summary>From the mountains to the sea, shutting Thebes' plain off: stone on the lie of the land, battlements on
        /// both faces, six watchtowers on it; where the river goes under it, a culvert barred with iron.</summary>
        static void Wall()
        {
            o = Vector3.zero; turn = 0f; where = "wall";
            WallPieces = 0; Culverts = 0; GrateCols.Clear(); bars = new MeshBuilder();
            var P = Chapter1Gen.WallPts;
            int chunk = 0;
            for (int k = 2; k < P.Length; k += 2)
            {
                float ax = P[k - 2], ay = P[k - 1], bx = P[k], by = P[k + 1];
                if (ax > 584f && bx < 592f) continue; // the gates' own towers stand there
                float len = Mathf.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
                int m = Mathf.Max(1, Mathf.CeilToInt(len / 2f)); // pieces of some 8 m
                for (int i = 0; i < m; i++)
                {
                    float t0 = i / (float)m, t1 = (i + 1) / (float)m;
                    var a = new Vector3(Chapter1Gen.WorldX(ax + (bx - ax) * t0), 0f, Chapter1Gen.WorldZ(ay + (by - ay) * t0));
                    var b = new Vector3(Chapter1Gen.WorldX(ax + (bx - ax) * t1), 0f, Chapter1Gen.WorldZ(ay + (by - ay) * t1));
                    WallPiece(a, b);
                    if (++WallPieces % 60 == 0) { FlushTo(root, "wall" + chunk++); stone = new MeshBuilder(); wood = new MeshBuilder(); plaster = new MeshBuilder(); roof = new MeshBuilder(); cloth = new MeshBuilder(); dark = new MeshBuilder(); rocks = new MeshBuilder(); }
                }
            }
            for (int i = 0; i < Chapter1Gen.WallTowers.Length / 2; i++) WallTower(i);
            FlushTo(root, "wall" + chunk);
            if (bars.VertexCount > 0) Grate = PS2Spawn.Mesh(root, "wall_grate", bars.Build("wall_grate"), Vector3.zero, Chapter1Land.Painted("ch1_dark", Chapter1Land.Grey(PS2Textures.Sand)));
            // the grate's side the Persians' fire would be set at (north), and the ground past it (south)
            if (Marks.TryGetValue("wall_grate0", out var g0)) { Vector3 n = new Vector3(g0.x, Chapter1Land.HeightAt(g0.x, g0.z + 7f), g0.z + 7f); Things.Add(new Ch1Thing { Kind = "grate", Where = "wall", Pos = n, Stand = n }); Marks["grate_south"] = new Vector3(g0.x, Chapter1Land.HeightAt(g0.x, g0.z - 12f), g0.z - 12f); }
            Debug.Log($"[CH1] the wall of Boeotia: {WallPieces} stretches, {Chapter1Gen.WallTowers.Length / 2} towers, {Culverts} barred culverts over the river");
        }

        /// <summary>The level of the water under a point, when a stream runs there (else null).</summary>
        static float? StreamUnder(Vector3 w, float reach)
        {
            if (Chapter3.Active) return null;
            float px = Chapter1Gen.PixelX(w.x), py = Chapter1Gen.PixelY(w.z);
            float best = reach * reach; float? level = null;
            foreach (var s in Chapter1Gen.Streams)
            {
                if (s.Line == null || s.Level == null) continue;
                for (int q = 0; q < s.Line.Count; q++)
                {
                    float d = (s.Line[q][0] - px) * (s.Line[q][0] - px) + (s.Line[q][1] - py) * (s.Line[q][1] - py);
                    if (d < best) { best = d; level = s.Level[q]; }
                }
            }
            return level;
        }

        static void WallPiece(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a; float len = d.magnitude; Vector3 dir = d / len, side = new Vector3(dir.z, 0f, -dir.x), mid = (a + b) * 0.5f;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float ga = G(a.x, a.z), gb = G(b.x, b.z), gm = G(mid.x, mid.z);
            float lo = Mathf.Min(ga, Mathf.Min(gb, gm)) - 1.8f, top = Mathf.Max(ga, Mathf.Max(gb, gm)) + 7f;
            float? water = StreamUnder(mid, 1.7f);
            if (water.HasValue && water.Value > -2f)
            {
                // the culvert: the wall carried over the water on an arch, an iron grate across the opening
                float arch = Mathf.Max(water.Value + 3f, lo + 3.5f);
                top = Mathf.Max(top, arch + 4.5f);
                Box(stone, mid.x, (arch + top) * 0.5f, mid.z, 3.4f, top - arch, len + 0.4f, J(WallStone, 0.04f), yaw);
                Box(stone, mid.x, arch + 0.3f, mid.z, 3.8f, 0.6f, len + 0.4f, J(WallStone * 0.85f, 0.04f), yaw, false); // the arch's ring
                for (float u = -len * 0.5f + 0.35f; u < len * 0.5f; u += 0.5f) { Vector3 p = mid + dir * u; Box(bars, p.x, (lo + arch) * 0.5f, p.z, 0.12f, arch - lo, 0.12f, Iron, yaw, false); }
                foreach (float h in new[] { 0.35f, 0.7f }) { float y = lo + (arch - lo) * h; Box(bars, mid.x, y, mid.z, 0.14f, 0.14f, len + 0.2f, Iron, yaw, false); }
                GrateCols.Add(PS2Spawn.BoxCollider(cols, new Vector3(mid.x, (lo + arch) * 0.5f, mid.z), new Vector3(0.5f, arch - lo, len + 0.4f), Q(yaw)));
                Mark("wall_grate" + Culverts, mid.x, water.Value, mid.z);
                Culverts++;
            }
            else Box(stone, mid.x, (lo + top) * 0.5f, mid.z, 3.4f, top - lo, len + 0.4f, J(WallStone, 0.04f), yaw);
            // the walk along the top, the battlements on both faces
            Box(stone, mid.x, top + 0.12f, mid.z, 3.9f, 0.24f, len + 0.45f, J(WallStone * 1.06f, 0.03f), yaw, false);
            foreach (float s in new[] { -1f, 1f })
                for (float u = -len * 0.5f + 1f; u < len * 0.5f - 0.2f; u += 2.2f)
                {
                    Vector3 p = mid + dir * u + side * s * 1.65f;
                    Box(stone, p.x, top + 0.85f, p.z, 0.5f, 1.25f, 1.1f, J(WallStone, 0.06f), yaw, false);
                }
            PS2Spawn.BoxCollider(cols, new Vector3(mid.x, top + 0.8f, mid.z), new Vector3(3.6f, 1.6f, len + 0.4f), Q(yaw)); // nobody climbs over
        }

        static void WallTower(int i)
        {
            float px = Chapter1Gen.WallTowers[i * 2], py = Chapter1Gen.WallTowers[i * 2 + 1];
            Vector3 c = new Vector3(Chapter1Gen.WorldX(px), 0f, Chapter1Gen.WorldZ(py));
            float g = 1e9f;
            foreach (var q in new[] { new Vector2(-4f, -4f), new Vector2(4f, -4f), new Vector2(-4f, 4f), new Vector2(4f, 4f), Vector2.zero }) g = Mathf.Min(g, G(c.x + q.x, c.z + q.y));
            float top = G(c.x, c.z) + 16f;
            Box(stone, c.x, (g - 1.5f + top) * 0.5f, c.z, 7.6f, top - g + 1.5f, 7.6f, J(WallStone * 1.04f, 0.03f));
            Box(stone, c.x, top + 0.3f, c.z, 8.8f, 0.6f, 8.8f, J(WallStone * 1.12f, 0.03f), 0f, false);
            for (int s = 0; s < 4; s++)
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 p = c + Quaternion.Euler(0f, s * 90f, 0f) * new Vector3(k * 2.8f, 0f, 4.1f);
                    Box(stone, p.x, top + 1.25f, p.z, 1.2f, 1.3f, 0.6f, J(WallStone, 0.05f), s * 90f, false);
                }
            // slits up its faces, a brazier on top (no door on the side of the land: it opens on the far side)
            for (int s = 0; s < 4; s++) for (int k = 0; k < 2; k++) { Vector3 p = c + Quaternion.Euler(0f, s * 90f, 0f) * new Vector3(0f, 0f, 3.83f); Box(dark, p.x, g + 7f + k * 4.5f, p.z, 0.3f, 1.2f, 0.06f, new Color(0.08f, 0.07f, 0.06f), s * 90f, false); }
            Model("bronze_brazier", c.x, c.z, 1.3f, 0f, null, top + 0.6f);
            // its guards: two at its foot, looking north
            Mark("wtower" + i, c.x, G(c.x, c.z + 8f), c.z + 8f);
            for (int k = 0; k < 2; k++) { float x = c.x + (k == 0 ? -2f : 2f), z = c.z + 6.5f; Mark("wtower" + i + "_" + k, x, G(x, z) + 0.6f, z); }
            Marks["wtower" + i + "_face"] = Vector3.forward;
        }
        /// <summary>Thebes' ring of walls: its half axes (metres) and where its gate stands (north).</summary>
        public const float ThebesA = 178f, ThebesB = 104f;
        public static Vector3 ThebesGate { get { var c = Spot("thebes"); return new Vector3(c.x, Chapter1Land.HeightAt(c.x, c.z + ThebesB), c.z + ThebesB); } }
        /// <summary>Before the shut gates of Boeotia, in the frontier wall (the way to Thebes, for now the chapter's end).</summary>
        public static Vector3 BoeotiaGate { get { var c = Spot("gates"); return new Vector3(c.x, Chapter1Land.HeightAt(c.x, c.z + 6f), c.z + 6f); } }

        static void Thebes()
        {
            Color st = new Color(0.72f, 0.62f, 0.48f);
            Vector2 E(float a) => new Vector2(Mathf.Sin(a) * ThebesA, Mathf.Cos(a) * ThebesB);
            const int N = 44;
            for (int i = 0; i < N; i++)
            {
                float a0 = (i + 0.5f) * Mathf.PI * 2f / N, a1 = (i + 1.5f) * Mathf.PI * 2f / N;
                Vector2 p = E(a0), q = E(a1), m = (p + q) * 0.5f, d = q - p;
                float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg - 90f, y = Mathf.Min(G(p.x, p.y), G(q.x, q.y)), len = d.magnitude;
                bool gate = i == N - 1; // the stretch over the north
                if (!gate)
                {
                    Box(stone, m.x, y + 4f - 1f, m.y, len + 1f, 10f, 4f, J(st, 0.04f), yaw);
                    for (float k = -len * 0.5f + 1f; k < len * 0.5f; k += 2.4f) { Vector2 w = m + d.normalized * k; stone.AddBox(W(w.x, y + 8.6f, w.y), new Vector3(1.3f, 1.3f, 4.2f), Q(yaw), st * 0.97f); }
                }
                // a tower at every corner (two by the gate)
                Box(stone, p.x, y + 4.8f, p.y, 8f, 13.6f, 8f, J(st * 1.04f, 0.04f), yaw);
                Box(stone, p.x, y + 12f, p.y, 9f, 1.4f, 9f, J(st * 1.08f, 0.03f), yaw, false);
            }
            // the gate, shut
            {
                float gz = ThebesB, gy = G(0f, gz);
                foreach (float s in new[] { -1f, 1f }) { Box(stone, s * 8.2f, gy + 6f, gz, 7f, 14f, 9f, J(st * 1.06f)); Box(cloth, s * 8.2f, gy + 7.5f, gz + 4.6f, 2.2f, 5.6f, 0.08f, new Color(0.16f, 0.22f, 0.5f), 0f, false); Model("bronze_brazier", s * 6f, gz + 8f, 1.6f, 0f, null, G(s * 6f, gz + 8f)); }
                Box(stone, 0f, gy + 10.4f, gz, 10f, 5f, 6f, J(st)); Box(wood, 0f, gy + 4f, gz + 0.6f, 9.6f, 8.2f, 0.8f, J(Timber * 0.75f));
                for (int k = 0; k < 4; k++) Box(dark, 0f, gy + 1.2f + k * 2f, gz + 1.1f, 9.4f, 0.3f, 0.14f, new Color(0.3f, 0.28f, 0.26f), 0f, false);
                foreach (float s in new[] { -1f, 1f }) Box(stone, s * 18f, gy + 3f, gz - 0.4f, 14f, 10f, 4f, J(st, 0.04f), s * 4f);
            }
            // the houses: packed, flat roofed, higher towards the Cadmea
            for (int i = 0; i < 420; i++)
            {
                float a = R(0f, 6.283f), d = Mathf.Sqrt(R(0.02f, 0.82f));
                float x = Mathf.Sin(a) * ThebesA * d, z = Mathf.Cos(a) * ThebesB * d;
                if (Mathf.Abs(x) < 6f && z > 24f) continue;                       // the street from the gate
                if ((x * x) / 900f + ((z + 6f) * (z + 6f)) / 500f < 1f) continue;  // the citadel's rock
                float w = R(7f, 12f), dd = R(7f, 11f), h = R(4f, 8f) + (1f - d) * 4f, y = G(x, z), yaw = Mathf.Round(R(0f, 3f)) * 30f;
                var c = J(Walls[rng.Next(Walls.Length)], 0.06f);
                plaster.AddBox(W(x, y + h * 0.5f - 0.5f, z), new Vector3(w, h + 1f, dd), Q(yaw), c, 0.25f);
                if (R(0f, 1f) < 0.3f) roof.AddBox(W(x, y + h + 0.15f, z), new Vector3(w + 0.6f, 0.4f, dd + 0.6f), Q(yaw), J(Tile, 0.08f));
                else plaster.AddBox(W(x, y + h + 0.25f, z), new Vector3(w + 0.2f, 0.5f, dd + 0.2f), Q(yaw), c * 0.92f);
                if (R(0f, 1f) < 0.35f) plaster.AddBox(W(x + R(-2f, 2f), y + h + 1.7f, z + R(-2f, 2f)), new Vector3(w * 0.45f, 3.2f, dd * 0.45f), Q(yaw), c * 1.04f, 0.25f);
                for (int k = 0; k < 2; k++) dark.AddBox(W(x, y + h * 0.6f, z) + Q(yaw + k * 90f) * new Vector3(R(-w, w) * 0.25f, 0f, (k == 0 ? dd : w) * 0.5f + 0.02f), new Vector3(0.9f, 1.2f, 0.06f), Q(yaw + k * 90f), new Color(0.18f, 0.15f, 0.12f));
            }
            // the Cadmea: a rock in the middle, its own wall, the palace tower
            for (int k = 0; k < 14; k++) { float a = k * 25.7f * Mathf.Deg2Rad, x = Mathf.Sin(a) * 27f, z = -6f + Mathf.Cos(a) * 19f; stone.AddBox(W(x, 6f, z), new Vector3(R(12f, 16f), 15f, R(11f, 15f)), Q(R(0f, 90f), R(-5f, 5f), R(-5f, 5f)), J(Grey * 0.95f, 0.08f), 0.2f); }
            stone.AddBox(W(0f, 6.5f, -6f), new Vector3(52f, 14f, 36f), Q(), J(Grey), 0.2f);
            stone.AddBox(W(0f, 16f, -6f), new Vector3(46f, 6f, 30f), Q(), J(st * 1.03f), 0.25f);
            foreach (float s in new[] { -1f, 1f }) foreach (float z in new[] { -19f, 7f }) stone.AddBox(W(s * 22f, 18f, z), new Vector3(7f, 11f, 7f), Q(), J(st * 1.06f), 0.25f);
            plaster.AddBox(W(-6f, 22f, -8f), new Vector3(20f, 8f, 14f), Q(), J(Walls[2]), 0.25f); roof.AddBox(W(-6f, 26.3f, -8f), new Vector3(21f, 0.7f, 15f), Q(), J(Tile));
            stone.AddBox(W(11f, 25f, -10f), new Vector3(10f, 22f, 10f), Q(), J(st * 1.1f), 0.25f); stone.AddBox(W(11f, 36.6f, -10f), new Vector3(11.4f, 1.6f, 11.4f), Q(), J(st * 1.14f), 0.25f);
            // where a rope can be thrown over the wall at night: west of the gate, out of its guards' sight; the field before it
            { float rx = -46f, rz = Mathf.Sqrt(Mathf.Max(0f, 1f - rx * rx / (ThebesA * ThebesA))) * ThebesB + 6f; Mark("rope_spot", rx, G(rx, rz), rz); Things.Add(new Ch1Thing { Kind = "rope", Where = "thebes", Pos = W(rx, G(rx, rz), rz), Stand = W(rx, G(rx, rz), rz) }); Mark("thebes_gather", rx + 8f, G(rx + 8f, rz + 30f), rz + 30f); }
        }

        static void Lookout()
        {
            // a ledge with a low wall, a cairn, a log to sit on: the whole land to the east
            for (int k = 0; k < 5; k++) { float x = -6f + k * 3f; Box(stone, x, G(x, 11f) + 0.35f, 11f, 2.9f, 0.9f, 0.7f, J(Grey, 0.1f), R(-4f, 4f)); }
            for (int k = 0; k < 5; k++) Box(stone, -8f, G(-8f, 6f) + 0.3f + k * 0.42f, 6f, 1.6f - k * 0.27f, 0.46f, 1.5f - k * 0.26f, J(Grey, 0.1f), k * 37f);
            Box(wood, 2f, G(2f, 5f) + 0.25f, 5f, 2.6f, 0.35f, 0.4f, J(Timber), 6f);
            Box(wood, 5f, G(5f, 8f) + 1.8f, 8f, 0.12f, 3.8f, 0.12f, J(Timber), 0f, false); Box(cloth, 5.5f, G(5f, 8f) + 3.2f, 8f, 1f, 0.7f, 0.04f, new Color(0.62f, 0.1f, 0.08f), 0f, false);
        }

        /// <summary>Moves a point (pixels) off every road and footpath: out of its width plus <paramref name="clear"/> (pixels),
        /// away from the nearest one; a few passes, for where two roads meet.</summary>
        public static int SignsMoved;
        static void OffRoad(ref float px, ref float py, float clear)
        {
            bool moved = false;
            for (int pass = 0; pass < 6; pass++)
            {
                bool any = false;
                foreach (var r in Chapter1Gen.Roads)
                {
                    if (r.Hidden) continue;
                    float need = (r.Main ? 1.7f : 1.15f) + clear;
                    var line = Chapter1Gen.Line(r.Pts);
                    float best = 1e9f, bx = 0f, by = 0f;
                    for (int i = 1; i < line.Count; i++)
                    {
                        float ax = line[i - 1][0], ay = line[i - 1][1], ex = line[i][0] - ax, ey = line[i][1] - ay;
                        float t = Mathf.Clamp01(((px - ax) * ex + (py - ay) * ey) / Mathf.Max(1e-4f, ex * ex + ey * ey));
                        float qx = ax + ex * t, qy = ay + ey * t, dd = (px - qx) * (px - qx) + (py - qy) * (py - qy);
                        if (dd < best) { best = dd; bx = qx; by = qy; }
                    }
                    float dist = Mathf.Sqrt(best);
                    if (dist >= need) continue;
                    float ux = px - bx, uy = py - by;
                    if (dist < 1e-3f) { ux = 1f; uy = 0f; dist = 1f; }
                    px = bx + ux / dist * (need + 0.05f); py = by + uy / dist * (need + 0.05f);
                    any = moved = true;
                }
                if (!any) break;
            }
            if (moved) SignsMoved++;
        }

        /// <summary>Signposts where the roads part, milestones along them.</summary>
        static void Signs()
        {
            turn = 0f; SignsMoved = 0;
            float[] at = { 579,246, 566,250, 596,226, 587,596, 350,372, 798,424, 872,352, 958,236, 600,486, 577,390, 806,476, 400,400, 569,286 };
            for (int k = 0; k < at.Length; k += 2)
            {
                float px = at[k] + 2.2f, py = at[k + 1] + 1.4f;
                OffRoad(ref px, ref py, 1.6f);
                float x = Chapter1Gen.WorldX(px), z = Chapter1Gen.WorldZ(py);
                o = new Vector3(x, Chapter1Land.HeightAt(x, z), z);
                Box(wood, 0f, 1.3f, 0f, 0.18f, 3f, 0.18f, J(Timber));
                for (int b = 0; b < 2; b++) Box(wood, 0.35f, 2.2f - b * 0.5f, 0f, 1.3f, 0.36f, 0.08f, J(Timber * 1.25f), 40f + b * 105f, false);
            }
            foreach (var r in Chapter1Gen.Roads)
            {
                if (!r.Main || r.Id == "thebes") continue;
                var line = Chapter1Gen.Line(r.Pts); float run = 0f;
                for (int i = 1; i < line.Count; i++)
                {
                    float dx = line[i][0] - line[i - 1][0], dy = line[i][1] - line[i - 1][1], d = Mathf.Sqrt(dx * dx + dy * dy);
                    run += d * Chapter1Gen.Cell;
                    if (run < 185f) continue; // a stadion
                    run = 0f;
                    float px = line[i][0] - dy / Mathf.Max(0.01f, d) * 2.6f, py = line[i][1] + dx / Mathf.Max(0.01f, d) * 2.6f;
                    OffRoad(ref px, ref py, 0.8f);
                    float x = Chapter1Gen.WorldX(px), z = Chapter1Gen.WorldZ(py);
                    o = new Vector3(x, Chapter1Land.HeightAt(x, z), z);
                    Box(stone, 0f, 0.45f, 0f, 0.5f, 1.3f, 0.4f, J(Marble * 0.92f), R(-20f, 20f), true, R(-5f, 5f), R(-5f, 5f));
                }
            }
        }
    }
}
