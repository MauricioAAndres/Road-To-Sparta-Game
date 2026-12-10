using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gladiator.Arena
{
    /// <summary>
    /// The map editor's own things, built of turned stone and boxes in the city's style (no model files): fountains,
    /// wells, fences, benches, garden plants and beds, pots, buckets, jars and planters. Each is built once at its own
    /// size (its "tall", metres) and then scaled; faces +z (a bench's front, a fence's side).
    /// </summary>
    public static class ThebesProps
    {
        public static readonly string[] Kinds =
        {
            "fountain_big", "fountain_mid", "fountain_small", "well_small", "well_big", "well_roof", "bucket",
            "fence_stone", "fence_wood", "fence_iron", "bench_stone", "bench_wood", "bench_mix",
            "hedge", "flowerbed", "flowers", "grass_tuft", "planter_round", "planter_square", "pot_plant", "pot_flowers", "pot_big",
            "jar_small", "jar_big", "paving_round", "paving_square", "tree_ring",
            "torch_ground", "torch_wall", "lamp_post", "lamp_bronze", "door_wall",
        };

        public static bool Has(string kind) => System.Array.IndexOf(Kinds, kind) >= 0 && kind != "grass_tuft";
        /// <summary>The ones laid in a row along the mouse (each piece this long at its own size).</summary>
        public static bool Linear(string kind) => kind.StartsWith("fence") || kind == "hedge";
        public const float PieceLength = 2f;
        /// <summary>A floor of flagstones (its "tall" is its width).</summary>
        public static bool Paving(string kind) => kind.StartsWith("paving");

        /// <summary>Its own height (what the editor's "alto" starts at).</summary>
        public static float Tall(string kind)
        {
            switch (kind)
            {
                case "fountain_big": return 2.4f; case "fountain_mid": return 1.5f; case "fountain_small": return 1.6f;
                case "well_small": return 0.8f; case "well_big": return 2.2f; case "well_roof": return 2.9f; case "bucket": return 0.4f;
                case "fence_stone": return 1f; case "fence_wood": return 1f; case "fence_iron": return 1.1f;
                case "bench_stone": return 0.5f; case "bench_wood": return 0.85f; case "bench_mix": return 0.5f;
                case "hedge": return 0.9f; case "flowerbed": return 0.45f; case "flowers": return 0.5f; case "grass_tuft": return 0.5f;
                case "planter_round": case "planter_square": case "oak_planter": case "tree_ring": return 0.35f;
                case "paving_round": case "paving_square": return 12f; // (its width: it is scaled flat)
                case "pot_plant": return 0.9f; case "pot_flowers": return 0.7f; case "pot_big": return 1.7f;
                case "jar_small": return 0.6f; case "jar_big": return 1.3f;
                case "door_wall": return 2.3f; case "torch_ground": return 2f; case "torch_wall": return 2.35f; case "lamp_post": return 2.7f; case "lamp_bronze": return 1.75f;
            }
            return 1f;
        }

        /// <summary>How far round it reaches at its own size (the editor's square, picking it).</summary>
        public static float Reach(string kind)
        {
            switch (kind)
            {
                case "fountain_big": return 3.3f; case "fountain_mid": return 1.9f; case "fountain_small": return 0.8f;
                case "well_small": return 0.8f; case "well_big": case "well_roof": return 1.3f; case "bucket": return 0.2f;
                case "fence_stone": case "fence_wood": case "fence_iron": case "hedge": return 1f;
                case "bench_stone": case "bench_wood": case "bench_mix": return 0.9f;
                case "flowerbed": return 1.1f; case "flowers": return 0.35f; case "planter_round": case "oak_planter": case "tree_ring": return 1.5f; case "paving_round": case "paving_square": return 6f; case "planter_square": return 1.4f;
                case "pot_plant": case "pot_flowers": return 0.3f; case "pot_big": return 0.5f; case "jar_small": return 0.2f; case "jar_big": return 0.45f;
                case "door_wall": return 0.65f; case "torch_ground": return 0.25f; case "torch_wall": return 0.3f; case "lamp_post": return 0.5f; case "lamp_bronze": return 0.35f;
            }
            return 0.5f;
        }

        // ------------------------------------------------------------------ colours
        static readonly Color Stone = new Color(0.78f, 0.74f, 0.66f), StoneDark = new Color(0.6f, 0.56f, 0.5f), Marble = new Color(0.9f, 0.88f, 0.82f),
            Water = new Color(0.3f, 0.5f, 0.58f), WaterDeep = new Color(0.12f, 0.2f, 0.24f), Wood = new Color(0.56f, 0.41f, 0.27f), WoodDark = new Color(0.4f, 0.29f, 0.19f),
            Iron = new Color(0.24f, 0.24f, 0.26f), Clay = new Color(0.74f, 0.42f, 0.26f), ClayDark = new Color(0.22f, 0.15f, 0.12f), Soil = new Color(0.34f, 0.25f, 0.17f),
            Leaf = new Color(0.3f, 0.5f, 0.21f), LeafDark = new Color(0.21f, 0.38f, 0.16f), Tile = new Color(0.66f, 0.33f, 0.22f), Rope = new Color(0.7f, 0.62f, 0.45f);
        static readonly Color[] Blooms = { new Color(0.86f, 0.18f, 0.2f), new Color(0.96f, 0.82f, 0.25f), new Color(0.96f, 0.95f, 0.9f), new Color(0.62f, 0.36f, 0.78f), new Color(0.95f, 0.55f, 0.7f) };

        // the builders: one per material
        class Kit { public MeshBuilder Stone = new MeshBuilder(), Wood = new MeshBuilder(), Iron = new MeshBuilder(), Flat = new MeshBuilder(), Leaf = new MeshBuilder(), Clay = new MeshBuilder(); }
        class Built { public readonly List<(Mesh mesh, string mat)> Parts = new List<(Mesh, string)>(); public Vector3 Solid; public float SolidH; }
        static readonly Dictionary<string, Built> cache = new Dictionary<string, Built>();

        static Material Mat(string key)
        {
            switch (key)
            {
                case "stone": return Chapter1Land.Painted("tp_stone", Chapter1Land.Grey(PS2Textures.Stone));
                case "wood": return Chapter1Land.Painted("tp_wood", Chapter1Land.Grey(PS2Textures.Wood));
                case "iron": return Chapter1Land.Painted("tp_iron", Chapter1Land.Grey(PS2Textures.Metal));
                case "leaf": return Chapter1Land.Painted("tp_leaf", Chapter1Land.Grey(PS2Textures.Cloth));
                case "clay": return Chapter1Land.Painted("tp_clay", Chapter1Land.Grey(PS2Textures.Sand));
                default: return Chapter1Land.Painted("tp_flat", PS2Textures.White);
            }
        }

        /// <summary>One of them, standing on <paramref name="pos"/>, <paramref name="tall"/> high, turned <paramref name="yaw"/>.</summary>
        public static GameObject Build(Transform parent, string kind, Vector3 pos, float tall, float yaw)
        {
            if (!cache.TryGetValue(kind, out var b) || b == null) cache[kind] = b = Make(kind);
            var go = new GameObject(kind);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            float sc = tall / Tall(kind);
            go.transform.localScale = Paving(kind) ? new Vector3(sc, 1f, sc) : Vector3.one * sc; // a paving grows wide, not thick
            foreach (var (mesh, mat) in b.Parts)
            {
                var m = PS2Spawn.Mesh(go.transform, kind + "_" + mat, mesh, Vector3.zero, Mat(mat));
                var r = m.GetComponent<MeshRenderer>(); r.receiveShadows = true;
                r.shadowCastingMode = kind == "flowers" || kind == "bucket" ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
            if (b.SolidH > 0f)
            {
                var c = go.AddComponent<BoxCollider>();
                c.center = new Vector3(0f, b.SolidH * 0.5f, 0f); c.size = new Vector3(b.Solid.x, b.SolidH, b.Solid.z);
            }
            Footing(go, kind, pos, sc, yaw);
            var lod = go.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.008f, go.GetComponentsInChildren<Renderer>()) });
            lod.RecalculateBounds();
            return go;
        }

        /// <summary>The stone foot of a fountain, a well, a planter or a bed standing on sloping ground: its base carried down
        /// (the same shape, round or square) to below the lowest ground under it, so its underside never shows downhill.
        /// Only for one standing on the ground itself (not on a floor or a terrace).</summary>
        static void Footing(GameObject go, string kind, Vector3 pos, float sc, float yaw)
        {
            float r = 0f; int seg = 0; Vector2 half = Vector2.zero; float cz = 0f;
            switch (kind)
            {
                case "fountain_big": r = 3.25f; seg = 24; break;
                case "fountain_mid": r = 1.75f; seg = 8; break;
                case "well_small": r = 0.75f; seg = 16; break;
                case "well_big": case "well_roof": r = 1.2f; seg = 16; break;
                case "planter_round": case "oak_planter": case "tree_ring": r = 1.5f; seg = 20; break;
                case "fountain_small": half = new Vector2(0.62f, 0.45f); cz = -0.05f; break;
                case "planter_square": half = new Vector2(1f, 1f); break;
                case "flowerbed": half = new Vector2(1.06f, 0.58f); break;
                default: return;
            }
            float here = ThebesGen.HeightAt(pos.x, pos.z);
            if (Mathf.Abs(pos.y - here) > 0.3f) return; // on a floor or a terrace: nothing to carry down
            var q = Quaternion.Euler(0f, yaw, 0f);
            float low = here;
            if (r > 0f)
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI / 8f; var p = pos + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * sc;
                    low = Mathf.Min(low, ThebesGen.HeightAt(p.x, p.z));
                }
            else
                for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
                    {
                        var p = pos + q * new Vector3(i * half.x, 0f, cz + j * half.y) * sc;
                        low = Mathf.Min(low, ThebesGen.HeightAt(p.x, p.z));
                    }
            float drop = pos.y - low;
            if (drop < 0.04f) return;
            float bottom = -(drop + 0.15f) / sc; // (its own size: the child is scaled with it)
            var m = new MeshBuilder();
            Color c = StoneDark * 1.05f; c.a = 1f;
            if (r > 0f) Lathe(m, Vector3.zero, new[] { r, r }, new[] { bottom, 0.01f }, c, seg);
            else Box(m, new Vector3(0f, (bottom + 0.01f) * 0.5f, cz), new Vector3(half.x * 2f, 0.01f - bottom, half.y * 2f), c);
            var f = PS2Spawn.Mesh(go.transform, kind + "_foot", m.Build("tp_" + kind + "_foot"), Vector3.zero, Mat("stone"));
            var fr = f.GetComponent<MeshRenderer>(); fr.receiveShadows = true; fr.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>A round stone planter under a tree: a low ring and the soil in it (the grass of the tree's foot under it).</summary>
        public static GameObject Planter(Transform parent, Vector3 pos, float radius)
            => Build(parent, "oak_planter", pos, Tall("oak_planter") * radius / 1.5f, 0f);

        // ------------------------------------------------------------------ the shapes
        static Built Make(string kind)
        {
            var k = new Kit(); var b = new Built();
            switch (kind)
            {
                case "fountain_big": FountainBig(k); b.Solid = new Vector3(6.2f, 0, 6.2f); b.SolidH = 0.6f; break;
                case "fountain_mid": FountainMid(k); b.Solid = new Vector3(3.5f, 0, 3.5f); b.SolidH = 0.55f; break;
                case "fountain_small": FountainSmall(k); b.Solid = new Vector3(1.3f, 0, 1.1f); b.SolidH = 1.6f; break;
                case "well_small": Well(k, 0.75f, 0.75f, false, false); b.Solid = new Vector3(1.4f, 0, 1.4f); b.SolidH = 0.75f; break;
                case "well_big": Well(k, 1.2f, 0.9f, true, false); b.Solid = new Vector3(2.3f, 0, 2.3f); b.SolidH = 0.9f; break;
                case "well_roof": Well(k, 1.2f, 0.9f, true, true); b.Solid = new Vector3(2.3f, 0, 2.3f); b.SolidH = 0.9f; break;
                case "bucket": Bucket(k, Vector3.zero, 1f); break;
                case "fence_stone": FenceStone(k); b.Solid = new Vector3(2f, 0, 0.45f); b.SolidH = 1f; break;
                case "fence_wood": FenceWood(k); b.Solid = new Vector3(2f, 0, 0.12f); b.SolidH = 1f; break;
                case "fence_iron": FenceIron(k); b.Solid = new Vector3(2f, 0, 0.3f); b.SolidH = 1.1f; break;
                case "bench_stone": Bench(k, true, false, false); b.Solid = new Vector3(1.8f, 0, 0.45f); b.SolidH = 0.5f; break;
                case "bench_wood": Bench(k, false, true, true); b.Solid = new Vector3(1.8f, 0, 0.5f); b.SolidH = 0.5f; break;
                case "bench_mix": Bench(k, true, true, false); b.Solid = new Vector3(1.8f, 0, 0.45f); b.SolidH = 0.5f; break;
                case "hedge": Hedge(k); b.Solid = new Vector3(2f, 0, 0.7f); b.SolidH = 0.9f; break;
                case "flowerbed": FlowerBed(k); b.Solid = new Vector3(2.1f, 0, 1.1f); b.SolidH = 0.3f; break;
                case "flowers": Flowers(k, Vector3.zero, 1f, 0); break;
                case "planter_round": PlanterRound(k, true); break;
                case "oak_planter": case "tree_ring": PlanterRound(k, false); break;
                case "paving_round": PavingRound(k); break;
                case "paving_square": PavingSquare(k); break;
                case "planter_square": PlanterSquare(k, true); break;
                case "pot_plant": Pot(k, 0.26f, 0.45f, 1); b.Solid = new Vector3(0.5f, 0, 0.5f); b.SolidH = 0.45f; break;
                case "pot_flowers": Pot(k, 0.24f, 0.4f, 2); b.Solid = new Vector3(0.45f, 0, 0.45f); b.SolidH = 0.4f; break;
                case "pot_big": Pot(k, 0.45f, 0.8f, 3); b.Solid = new Vector3(0.85f, 0, 0.85f); b.SolidH = 0.8f; break;
                case "jar_small": JarSmall(k); b.Solid = new Vector3(0.36f, 0, 0.36f); b.SolidH = 0.6f; break;
                case "jar_big": JarBig(k); b.Solid = new Vector3(0.85f, 0, 0.85f); b.SolidH = 1.3f; break;
                case "torch_ground": TorchGround(k); b.Solid = new Vector3(0.2f, 0, 0.2f); b.SolidH = 1.8f; break;
                case "torch_wall": TorchWall(k); break;
                case "door_wall": DoorWall(k); break;
                case "lamp_post": LampPost(k); b.Solid = new Vector3(0.25f, 0, 0.25f); b.SolidH = 2.6f; break;
                case "lamp_bronze": LampBronze(k); b.Solid = new Vector3(0.3f, 0, 0.3f); b.SolidH = 1.6f; break;
            }
            void P(MeshBuilder m, string mat) { if (m.VertexCount > 0) b.Parts.Add((m.Build("tp_" + kind + "_" + mat), mat)); }
            P(k.Stone, "stone"); P(k.Wood, "wood"); P(k.Iron, "iron"); P(k.Flat, "flat"); P(k.Leaf, "leaf"); P(k.Clay, "clay");
            return b;
        }

        static void Box(MeshBuilder m, Vector3 c, Vector3 s, Color col, float yaw = 0f, float uv = 0.5f) => m.AddBox(c, s, Quaternion.Euler(0f, yaw, 0f), col, uv);
        static void BoxQ(MeshBuilder m, Vector3 c, Vector3 s, Quaternion q, Color col) => m.AddBox(c, s, q, col, 0.5f);

        /// <summary>A turned shape: radii up a list of heights, round <paramref name="at"/> (normals from the profile).</summary>
        static void Lathe(MeshBuilder m, Vector3 at, float[] r, float[] y, Color c, int seg = 14, bool inward = false)
        {
            var rings = new List<MeshBuilder.Ring>();
            for (int i = 0; i < r.Length; i++)
            {
                int a = Mathf.Max(0, i - 1), z = Mathf.Min(r.Length - 1, i + 1);
                float dr = r[z] - r[a], dy = y[z] - y[a];
                var n = new Vector2(dy, -dr).normalized; // outward and up from the profile's slope
                rings.Add(new MeshBuilder.Ring(r[i], y[i], n.x, n.y));
            }
            m.AddLathe(rings, seg, at, c, inward);
            if (!inward) ThebesCity.LatheInsidePublic(m, rings, seg, at, c);
        }

        static void Disc(MeshBuilder m, Vector3 at, float r, Color c, int seg = 14, bool up = true)
        {
            Vector3 n = up ? Vector3.up : Vector3.down;
            int ce = m.Add(at, n, Vector2.zero, c), s = m.VertexCount;
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                var p = at + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                m.Add(p, n, new Vector2(p.x, p.z) * 0.5f, c);
            }
            for (int i = 0; i < seg; i++) { int a0 = s + i, a1 = s + (i + 1) % seg; if (up) m.Tri(ce, a1, a0); else m.Tri(ce, a0, a1); }
        }

        static void Ring(MeshBuilder m, Vector3 at, float rIn, float rOut, Color c, int seg = 14)
        {
            int s = m.VertexCount;
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                m.Add(at + d * rIn, Vector3.up, new Vector2(d.x, d.z) * rIn * 0.5f, c); m.Add(at + d * rOut, Vector3.up, new Vector2(d.x, d.z) * rOut * 0.5f, c);
            }
            for (int i = 0; i < seg; i++) { int i0 = s + i * 2, o0 = i0 + 1, i1 = s + ((i + 1) % seg) * 2, o1 = i1 + 1; m.Quad(i0, i1, o1, o0); }
        }

        /// <summary>A round basin: its wall out and in, its rim, the water (or soil) at <paramref name="fill"/>.</summary>
        static void Basin(MeshBuilder wall, MeshBuilder fillB, Vector3 at, float rOut, float rIn, float h, float fill, Color c, Color fc, int seg = 18)
        {
            Lathe(wall, at, new[] { rOut, rOut }, new[] { 0f, h }, c, seg);
            Lathe(wall, at, new[] { rIn, rIn }, new[] { 0f, h }, c * 0.9f, seg, true);
            Ring(wall, at + Vector3.up * h, rIn, rOut, c * 1.05f, seg);
            Disc(fillB, at + Vector3.up * fill, rIn, fc, seg);
        }

        static void LeafBall(MeshBuilder m, Vector3 c, float r, int n, int seed)
        {
            var rng = new System.Random(seed);
            float R() => (float)rng.NextDouble();
            for (int i = 0; i < n; i++)
            {
                var o = new Vector3((R() - 0.5f) * r, (R() - 0.3f) * r * 0.7f, (R() - 0.5f) * r);
                float s = r * (0.55f + R() * 0.4f);
                Box(m, c + o, new Vector3(s, s * 0.8f, s), i % 3 == 0 ? LeafDark : Leaf, R() * 90f);
            }
        }

        // ------------------------------------------------------------------ water
        static void FountainBig(Kit k)
        {
            Basin(k.Stone, k.Flat, Vector3.zero, 3.1f, 2.8f, 0.6f, 0.45f, Stone, Water, 24);
            Lathe(k.Stone, Vector3.zero, new[] { 3.25f, 3.25f, 3.1f }, new[] { 0f, 0.12f, 0.12f }, StoneDark, 24); // the plinth step
            // the column, the upper bowl with its water, the spout on top
            Lathe(k.Stone, Vector3.zero, new[] { 0.5f, 0.38f, 0.32f, 0.32f, 0.45f }, new[] { 0.45f, 0.6f, 0.8f, 1.45f, 1.6f }, Marble, 12);
            Lathe(k.Stone, Vector3.zero, new[] { 0.45f, 1.0f, 1.15f, 1.15f }, new[] { 1.6f, 1.72f, 1.85f, 1.95f }, Marble, 16);
            Ring(k.Stone, Vector3.up * 1.95f, 1.0f, 1.15f, Marble, 16);
            Disc(k.Flat, Vector3.up * 1.9f, 1.0f, Water, 16);
            Lathe(k.Stone, Vector3.zero, new[] { 0.22f, 0.15f, 0.18f, 0.08f, 0f }, new[] { 1.9f, 2.05f, 2.25f, 2.38f, 2.4f }, Marble, 10);
            // four thin falls from the bowl's lip into the basin
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 45f) * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Box(k.Flat, d * 1.2f + Vector3.up * 1.2f, new Vector3(0.08f, 1.5f, 0.08f), new Color(0.6f, 0.75f, 0.82f), -i * 90f);
            }
        }

        static void FountainMid(Kit k)
        {
            Basin(k.Stone, k.Flat, Vector3.zero, 1.75f, 1.5f, 0.55f, 0.42f, Stone, Water, 8);
            Lathe(k.Stone, Vector3.zero, new[] { 0.3f, 0.22f, 0.22f, 0.3f }, new[] { 0.42f, 0.55f, 1.05f, 1.15f }, Marble, 8);
            Lathe(k.Stone, Vector3.zero, new[] { 0.3f, 0.6f, 0.65f, 0.65f }, new[] { 1.15f, 1.25f, 1.32f, 1.38f }, Marble, 12);
            Disc(k.Flat, Vector3.up * 1.34f, 0.58f, Water, 12);
            Lathe(k.Stone, Vector3.zero, new[] { 0.12f, 0.06f, 0f }, new[] { 1.34f, 1.45f, 1.5f }, Marble, 8);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Box(k.Flat, d * 0.7f + Vector3.up * 0.9f, new Vector3(0.06f, 0.9f, 0.06f), new Color(0.6f, 0.75f, 0.82f));
            }
        }

        static void FountainSmall(Kit k)
        {
            // a stone slab against which the water runs from a bronze spout into a trough
            Box(k.Stone, new Vector3(0f, 0.8f, -0.35f), new Vector3(1.2f, 1.6f, 0.3f), Stone);
            Box(k.Stone, new Vector3(0f, 1.62f, -0.35f), new Vector3(1.3f, 0.1f, 0.36f), Marble);
            Box(k.Iron, new Vector3(0f, 1.05f, -0.12f), new Vector3(0.1f, 0.1f, 0.2f), new Color(0.55f, 0.42f, 0.2f));
            Box(k.Flat, new Vector3(0f, 0.75f, 0f), new Vector3(0.06f, 0.6f, 0.06f), new Color(0.6f, 0.75f, 0.82f));
            // the trough
            Box(k.Stone, new Vector3(0f, 0.04f, 0.1f), new Vector3(1.2f, 0.08f, 0.6f), StoneDark);
            Box(k.Stone, new Vector3(0f, 0.25f, 0.38f), new Vector3(1.2f, 0.42f, 0.08f), Stone);
            Box(k.Stone, new Vector3(0f, 0.25f, -0.17f), new Vector3(1.2f, 0.42f, 0.08f), Stone);
            Box(k.Stone, new Vector3(-0.56f, 0.25f, 0.1f), new Vector3(0.08f, 0.42f, 0.5f), Stone);
            Box(k.Stone, new Vector3(0.56f, 0.25f, 0.1f), new Vector3(0.08f, 0.42f, 0.5f), Stone);
            Box(k.Flat, new Vector3(0f, 0.38f, 0.1f), new Vector3(1.05f, 0.02f, 0.48f), Water);
        }

        static void Well(Kit k, float r, float h, bool frame, bool roof)
        {
            Basin(k.Stone, k.Flat, Vector3.zero, r, r - 0.2f, h, h - 0.55f, Stone, WaterDeep, 16);
            if (!frame) { Bucket(k, new Vector3(r - 0.1f, h, 0f), 0.75f); return; }
            // two posts, the windlass with its rope and the bucket hanging
            foreach (float x in new[] { -r - 0.05f, r + 0.05f })
                Box(k.Wood, new Vector3(x, 1.0f, 0f), new Vector3(0.16f, 2.0f, 0.16f), Wood);
            Box(k.Wood, new Vector3(0f, 1.65f, 0f), new Vector3(2f * r + 0.3f, 0.16f, 0.16f), WoodDark); // the roller
            Box(k.Wood, new Vector3(r + 0.2f, 1.55f, 0.18f), new Vector3(0.06f, 0.06f, 0.35f), WoodDark); // the crank
            Box(k.Wood, new Vector3(0f, 1.62f, 0f), new Vector3(0.4f, 0.2f, 0.2f), Rope);
            Box(k.Wood, new Vector3(0f, 1.25f, 0f), new Vector3(0.025f, 0.75f, 0.025f), Rope);
            Bucket(k, new Vector3(0f, 0.65f, 0f), 0.9f);
            if (!roof) return;
            // a small tiled roof on the posts
            float w = 2f * r + 0.9f, rise = 0.55f, top = 2.0f;
            foreach (float s in new[] { -1f, 1f })
            {
                var q = Quaternion.Euler(s * 32f, 0f, 0f);
                BoxQ(k.Clay, new Vector3(0f, top + rise * 0.5f, s * 0.42f), new Vector3(w, 0.07f, 1.0f), q, Tile);
            }
            Box(k.Wood, new Vector3(0f, top + 0.02f, 0f), new Vector3(w - 0.2f, 0.12f, 0.12f), WoodDark);
            Box(k.Wood, new Vector3(0f, top + rise + 0.03f, 0f), new Vector3(w, 0.1f, 0.12f), WoodDark);
        }

        static void Bucket(Kit k, Vector3 at, float s)
        {
            Lathe(k.Wood, at, new[] { 0.13f * s, 0.16f * s, 0.16f * s }, new[] { 0f, 0.3f * s, 0.32f * s }, Wood, 10);
            Disc(k.Wood, at + Vector3.up * 0.02f * s, 0.13f * s, WoodDark, 10);
            Lathe(k.Iron, at, new[] { 0.14f * s, 0.143f * s }, new[] { 0.06f * s, 0.09f * s }, Iron, 10);
            Lathe(k.Iron, at, new[] { 0.157f * s, 0.16f * s }, new[] { 0.24f * s, 0.27f * s }, Iron, 10);
            Disc(k.Flat, at + Vector3.up * 0.26f * s, 0.15f * s, Water, 10);
            // the handle: an arch of three bars
            Box(k.Iron, at + new Vector3(-0.15f * s, 0.38f * s, 0f), new Vector3(0.02f * s, 0.14f * s, 0.02f * s), Iron);
            Box(k.Iron, at + new Vector3(0.15f * s, 0.38f * s, 0f), new Vector3(0.02f * s, 0.14f * s, 0.02f * s), Iron);
            Box(k.Iron, at + new Vector3(0f, 0.45f * s, 0f), new Vector3(0.32f * s, 0.02f * s, 0.02f * s), Iron);
        }

        // ------------------------------------------------------------------ fences, benches
        static void FenceStone(Kit k)
        {
            Box(k.Stone, new Vector3(0f, 0.44f, 0f), new Vector3(2f, 0.88f, 0.42f), Stone);
            Box(k.Stone, new Vector3(0f, 0.93f, 0f), new Vector3(2.02f, 0.12f, 0.5f), StoneDark * 1.15f);
            // the courses: a few stones standing out
            Box(k.Stone, new Vector3(-0.55f, 0.25f, 0f), new Vector3(0.7f, 0.3f, 0.45f), Stone * 0.95f);
            Box(k.Stone, new Vector3(0.45f, 0.62f, 0f), new Vector3(0.8f, 0.28f, 0.45f), Stone * 1.04f);
        }

        static void FenceWood(Kit k)
        {
            foreach (float x in new[] { -0.94f, 0.94f }) Box(k.Wood, new Vector3(x, 0.5f, 0f), new Vector3(0.12f, 1f, 0.12f), WoodDark);
            foreach (float y in new[] { 0.35f, 0.75f }) Box(k.Wood, new Vector3(0f, y, 0.06f), new Vector3(2f, 0.09f, 0.05f), Wood);
            Box(k.Wood, new Vector3(0f, 0.55f, 0.09f), new Vector3(1.95f, 0.06f, 0.04f), Wood * 0.95f, 0f);
        }

        static void FenceIron(Kit k)
        {
            Box(k.Stone, new Vector3(0f, 0.13f, 0f), new Vector3(2f, 0.26f, 0.3f), Stone);
            foreach (float x in new[] { -0.92f, 0.92f }) Box(k.Stone, new Vector3(x, 0.55f, 0f), new Vector3(0.18f, 1.1f, 0.3f), StoneDark * 1.1f);
            for (int i = 0; i < 9; i++)
            {
                float x = -0.72f + i * 0.18f;
                Box(k.Iron, new Vector3(x, 0.62f, 0f), new Vector3(0.03f, 0.74f, 0.03f), Iron);
                Box(k.Iron, new Vector3(x, 1.01f, 0f), new Vector3(0.06f, 0.06f, 0.06f), Iron, 45f); // a point on each bar
            }
            foreach (float y in new[] { 0.32f, 0.92f }) Box(k.Iron, new Vector3(0f, y, 0f), new Vector3(1.66f, 0.04f, 0.04f), Iron);
        }

        static void Bench(Kit k, bool stoneLegs, bool woodSeat, bool back)
        {
            if (stoneLegs) foreach (float x in new[] { -0.65f, 0.65f }) Box(k.Stone, new Vector3(x, 0.21f, 0f), new Vector3(0.28f, 0.42f, 0.4f), Stone);
            else foreach (float x in new[] { -0.75f, 0.75f }) foreach (float z in new[] { -0.15f, 0.15f }) Box(k.Wood, new Vector3(x, 0.21f, z), new Vector3(0.08f, 0.42f, 0.08f), WoodDark);
            if (!woodSeat) Box(k.Stone, new Vector3(0f, 0.47f, 0f), new Vector3(1.8f, 0.1f, 0.45f), Marble);
            else
            {
                for (int i = 0; i < 3; i++) Box(k.Wood, new Vector3(0f, 0.46f, -0.15f + i * 0.15f), new Vector3(1.8f, 0.06f, 0.13f), i == 1 ? Wood * 0.95f : Wood);
                if (!stoneLegs) foreach (float x in new[] { -0.75f, 0.75f }) Box(k.Wood, new Vector3(x, 0.41f, 0f), new Vector3(0.1f, 0.05f, 0.42f), WoodDark);
            }
            if (back)
            {
                foreach (float x in new[] { -0.75f, 0.75f }) BoxQ(k.Wood, new Vector3(x, 0.66f, -0.21f), new Vector3(0.08f, 0.45f, 0.06f), Quaternion.Euler(-10f, 0f, 0f), WoodDark);
                foreach (float y in new[] { 0.65f, 0.82f }) BoxQ(k.Wood, new Vector3(0f, y, -0.22f - (y - 0.5f) * 0.17f), new Vector3(1.75f, 0.1f, 0.04f), Quaternion.Euler(-10f, 0f, 0f), Wood);
            }
        }

        // ------------------------------------------------------------------ the garden
        static void Hedge(Kit k)
        {
            Box(k.Leaf, new Vector3(0f, 0.42f, 0f), new Vector3(2f, 0.84f, 0.62f), LeafDark);
            var rng = new System.Random(5);
            for (int i = 0; i < 9; i++)
            {
                float x = -0.85f + i * 0.21f, s = 0.4f + (float)rng.NextDouble() * 0.18f;
                Box(k.Leaf, new Vector3(x, 0.72f + (float)rng.NextDouble() * 0.1f, ((float)rng.NextDouble() - 0.5f) * 0.2f), new Vector3(s, s * 0.6f, 0.6f), Leaf, (float)rng.NextDouble() * 20f);
            }
        }

        static void Flowers(Kit k, Vector3 at, float s, int seed)
        {
            var rng = new System.Random(11 + seed);
            float R() => (float)rng.NextDouble();
            Color bloom = Blooms[seed % Blooms.Length];
            for (int i = 0; i < 7; i++)
            {
                var o = at + new Vector3((R() - 0.5f) * 0.55f * s, 0f, (R() - 0.5f) * 0.55f * s);
                float h = (0.25f + R() * 0.2f) * s;
                Box(k.Leaf, o + Vector3.up * h * 0.5f, new Vector3(0.12f * s, h, 0.12f * s), i % 2 == 0 ? Leaf : LeafDark, R() * 90f);
                Box(k.Flat, o + Vector3.up * (h + 0.04f * s), new Vector3(0.11f * s, 0.07f * s, 0.11f * s), i % 3 == 2 ? Blooms[(seed + 2) % Blooms.Length] : bloom, R() * 90f);
            }
        }

        static void FlowerBed(Kit k)
        {
            // a low stone border, the soil, rows of flowers
            Box(k.Stone, new Vector3(0f, 0.12f, 0.52f), new Vector3(2.1f, 0.24f, 0.12f), Stone);
            Box(k.Stone, new Vector3(0f, 0.12f, -0.52f), new Vector3(2.1f, 0.24f, 0.12f), Stone);
            Box(k.Stone, new Vector3(1.0f, 0.12f, 0f), new Vector3(0.12f, 0.24f, 0.94f), Stone);
            Box(k.Stone, new Vector3(-1.0f, 0.12f, 0f), new Vector3(0.12f, 0.24f, 0.94f), Stone);
            Box(k.Clay, new Vector3(0f, 0.1f, 0f), new Vector3(1.9f, 0.18f, 0.94f), Soil);
            for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) Flowers(k, new Vector3(-0.7f + i * 0.47f, 0.19f, -0.22f + j * 0.44f), 0.6f, i + j * 2);
        }

        // a floor of flagstones for a square: the mortar under, the slabs (each a little different), a kerb round it;
        // its sides go down into the ground so a slope does not show under it
        static Color Slab(System.Random rng) { float v = 0.88f + (float)rng.NextDouble() * 0.2f; var c = Stone * v; c.r *= 1f + ((float)rng.NextDouble() - 0.5f) * 0.06f; c.a = 1f; return c; }

        static void PavingRound(Kit k)
        {
            var rng = new System.Random(21);
            Disc(k.Stone, Vector3.up * 0.04f, 5.9f, StoneDark * 0.8f, 40);
            Box(k.Stone, new Vector3(0f, 0.06f, 0f), new Vector3(1.2f, 0.06f, 1.2f), Slab(rng), 45f);
            for (float r = 1.15f; r < 5.4f; r += 0.8f)
            {
                int n = Mathf.Max(6, Mathf.RoundToInt(2f * Mathf.PI * r / 0.95f));
                float off = (float)rng.NextDouble() * 360f;
                for (int i = 0; i < n; i++)
                {
                    float a = off + i * 360f / n, ar = a * Mathf.Deg2Rad;
                    float w = 2f * Mathf.PI * r / n - 0.07f;
                    Box(k.Stone, new Vector3(Mathf.Sin(ar) * r, 0.06f, Mathf.Cos(ar) * r), new Vector3(w, 0.06f, 0.72f), Slab(rng), a);
                }
            }
            // the kerb, and the sides down into the ground
            Lathe(k.Stone, Vector3.zero, new[] { 5.55f, 5.6f, 6f, 6f }, new[] { 0.1f, 0.12f, 0.12f, -0.4f }, StoneDark * 1.1f, 40);
            Ring(k.Stone, Vector3.up * 0.04f, 5.4f, 5.6f, StoneDark, 40);
        }

        static void PavingSquare(Kit k)
        {
            var rng = new System.Random(22);
            Box(k.Stone, new Vector3(0f, -0.18f, 0f), new Vector3(11.6f, 0.44f, 11.6f), StoneDark * 0.8f);
            const int n = 8; float s = 11.6f / n;
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
                Box(k.Stone, new Vector3(-5.8f + (i + 0.5f) * s, 0.06f, -5.8f + (j + 0.5f) * s), new Vector3(s - 0.07f, 0.06f, s - 0.07f), Slab(rng));
            foreach (float sd in new[] { -1f, 1f })
            {
                Box(k.Stone, new Vector3(0f, -0.14f, sd * 5.9f), new Vector3(12f, 0.52f, 0.2f), StoneDark * 1.1f);
                Box(k.Stone, new Vector3(sd * 5.9f, -0.14f, 0f), new Vector3(0.2f, 0.52f, 11.6f), StoneDark * 1.1f);
            }
        }

        static void PlanterRound(Kit k, bool plants)
        {
            Basin(k.Stone, k.Clay, Vector3.zero, 1.5f, 1.3f, 0.35f, 0.26f, Stone, Soil, 20);
            if (!plants) return; // the oak's: only the soil, the tree stands in it
            // a shrub in the middle, a ring of flowers round it
            LeafBall(k.Leaf, new Vector3(0f, 0.75f, 0f), 0.55f, 7, 4);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f;
                Flowers(k, new Vector3(Mathf.Cos(a) * 0.92f, 0.26f, Mathf.Sin(a) * 0.92f), 0.7f, i);
            }
        }

        static void PlanterSquare(Kit k, bool plants)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                Box(k.Stone, new Vector3(0f, 0.175f, s * 0.92f), new Vector3(2f, 0.35f, 0.16f), Stone);
                Box(k.Stone, new Vector3(s * 0.92f, 0.175f, 0f), new Vector3(0.16f, 0.35f, 1.68f), Stone);
            }
            Box(k.Clay, new Vector3(0f, 0.13f, 0f), new Vector3(1.7f, 0.26f, 1.7f), Soil);
            if (!plants) return;
            // a shrub in the middle, flowers in the corners and along the sides
            LeafBall(k.Leaf, new Vector3(0f, 0.72f, 0f), 0.5f, 6, 9);
            int n = 0;
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
                if (i != 0 || j != 0) Flowers(k, new Vector3(i * 0.58f, 0.26f, j * 0.58f), 0.65f, n++);
        }

        static void Pot(Kit k, float r, float h, int plant)
        {
            Lathe(k.Clay, Vector3.zero, new[] { r * 0.65f, r, r * 1.05f, r * 1.12f, r * 1.12f }, new[] { 0f, h * 0.55f, h * 0.88f, h * 0.9f, h }, Clay, 12);
            Ring(k.Clay, Vector3.up * h, r * 0.98f, r * 1.12f, Clay * 0.95f, 12);
            Disc(k.Clay, Vector3.up * (h - 0.04f), r * 0.98f, Soil, 12);
            Lathe(k.Clay, Vector3.zero, new[] { r * 0.86f, r * 0.89f }, new[] { h * 0.3f, h * 0.36f }, ClayDark, 12); // a dark band
            if (plant == 1) LeafBall(k.Leaf, Vector3.up * (h + r * 0.8f), r * 1.6f, 7, 3);
            else if (plant == 2) Flowers(k, Vector3.up * (h - 0.04f), r * 2.4f, 1);
            else
            {
                // a little tree: a trunk and a round crown
                Box(k.Wood, Vector3.up * (h + 0.3f), new Vector3(0.07f, 0.6f, 0.07f), WoodDark);
                LeafBall(k.Leaf, Vector3.up * (h + 0.65f), 0.55f, 10, 8);
            }
        }

        // ------------------------------------------------------------------ jars
        static void JarSmall(Kit k)
        {
            // a water jar (hydria): narrow foot, round belly, neck and lip; a black band with handles
            Lathe(k.Clay, Vector3.zero, new[] { 0.08f, 0.1f, 0.16f, 0.18f, 0.15f, 0.07f, 0.06f, 0.09f, 0.09f }, new[] { 0f, 0.04f, 0.2f, 0.3f, 0.4f, 0.48f, 0.54f, 0.58f, 0.6f }, Clay, 12);
            Lathe(k.Clay, Vector3.zero, new[] { 0.181f, 0.182f, 0.17f }, new[] { 0.26f, 0.32f, 0.37f }, ClayDark, 12);
            foreach (float s in new[] { -1f, 1f }) Box(k.Clay, new Vector3(s * 0.19f, 0.36f, 0f), new Vector3(0.03f, 0.08f, 0.06f), Clay * 0.9f);
            Box(k.Clay, new Vector3(0f, 0.47f, -0.12f), new Vector3(0.05f, 0.14f, 0.04f), Clay * 0.9f);
        }

        static void JarBig(Kit k)
        {
            // a storage jar (pithos): wide shoulders, a thick rim, rope bands moulded on it
            Lathe(k.Clay, Vector3.zero, new[] { 0.2f, 0.3f, 0.42f, 0.45f, 0.4f, 0.26f, 0.22f, 0.26f, 0.26f }, new[] { 0f, 0.1f, 0.45f, 0.75f, 0.98f, 1.16f, 1.2f, 1.24f, 1.3f }, Clay * 0.92f, 14);
            foreach (float y in new[] { 0.5f, 0.82f }) Lathe(k.Clay, Vector3.zero, new[] { 0.445f, 0.455f, 0.445f }, new[] { y - 0.03f, y, y + 0.03f }, Clay * 0.8f, 14);
            Ring(k.Clay, Vector3.up * 1.3f, 0.2f, 0.26f, Clay, 14);
            Disc(k.Flat, Vector3.up * 1.2f, 0.2f, ClayDark, 12);
        }

        // ------------------------------------------------------------------ lights
        static readonly Color Bronze = new Color(0.66f, 0.47f, 0.24f), Pitch = new Color(0.16f, 0.12f, 0.1f);

        /// <summary>The ones that burn: where the flame is at their own size (their +z out), how big, how far its light reaches.</summary>
        public static bool Lit(string kind, out Vector3 flame, out float size, out float range, out float intensity)
        {
            switch (kind)
            {
                case "torch_ground": flame = new Vector3(0f, 2.02f, 0f); size = 0.42f; range = 10f; intensity = 1.8f; return true;
                case "torch_wall": flame = new Vector3(0f, 2.3f, 0.45f); size = 0.36f; range = 9f; intensity = 1.6f; return true;
                case "lamp_post": flame = new Vector3(0f, 2.02f, 0.66f); size = 0.18f; range = 8f; intensity = 1.4f; return true;
                case "lamp_bronze": flame = new Vector3(0f, 1.76f, 0f); size = 0.26f; range = 8f; intensity = 1.5f; return true;
            }
            flame = Vector3.zero; size = range = intensity = 0f; return false;
        }

        /// <summary>A torch stuck in the ground: a pole, a stone at its foot, an iron basket of pitch at the top.</summary>
        static void TorchGround(Kit k)
        {
            Lathe(k.Stone, Vector3.zero, new[] { 0.2f, 0.17f, 0.08f }, new[] { 0f, 0.12f, 0.2f }, StoneDark, 8);
            Box(k.Wood, new Vector3(0f, 0.92f, 0f), new Vector3(0.08f, 1.75f, 0.08f), WoodDark);
            Box(k.Iron, new Vector3(0f, 1.55f, 0f), new Vector3(0.1f, 0.05f, 0.1f), Iron);
            Lathe(k.Iron, Vector3.up * 1.76f, new[] { 0.05f, 0.12f, 0.13f }, new[] { 0f, 0.18f, 0.22f }, Iron, 8);
            Disc(k.Flat, Vector3.up * 1.95f, 0.11f, Pitch, 8);
        }

        /// <summary>A torch on a wall: an iron plate on it (z 0), an arm out, the torch leaning out in a ring.</summary>
        static void TorchWall(Kit k)
        {
            Box(k.Iron, new Vector3(0f, 1.85f, 0.02f), new Vector3(0.16f, 0.4f, 0.03f), Iron);
            Box(k.Iron, new Vector3(0f, 1.78f, 0.14f), new Vector3(0.04f, 0.04f, 0.26f), Iron);
            Box(k.Iron, new Vector3(0f, 2.0f, 0.1f), new Vector3(0.03f, 0.03f, 0.2f), Iron, 0f);
            var lean = Quaternion.Euler(22f, 0f, 0f);
            BoxQ(k.Wood, new Vector3(0f, 1.95f, 0.32f), new Vector3(0.07f, 0.62f, 0.07f), lean, WoodDark);
            Lathe(k.Iron, new Vector3(0f, 1.76f, 0.27f), new[] { 0.06f, 0.065f }, new[] { 0f, 0.05f }, Iron, 8);
            Lathe(k.Iron, new Vector3(0f, 2.16f, 0.42f), new[] { 0.05f, 0.1f, 0.11f }, new[] { 0f, 0.1f, 0.13f }, Iron, 8);
            Disc(k.Flat, new Vector3(0f, 2.28f, 0.42f), 0.09f, Pitch, 8);
        }

        /// <summary>A door for the look only, against a wall (its +z out of the wall, which is 0.07 m behind): a stone sill,
        /// a wooden frame and a door of planks with two battens, a ring for a handle and a stone lintel over it.</summary>
        static void DoorWall(Kit k)
        {
            // (it stands out of the wall: the leaf 0.15 m before its face, the frame and the lintel going back into it)
            const float W = 1f, H = 2.05f, back = 0.13f;
            Box(k.Stone, new Vector3(0f, 0.06f, back + 0.2f), new Vector3(W + 0.5f, 0.12f, 0.6f), Stone * 0.95f);              // the sill, a step out
            Box(k.Stone, new Vector3(0f, H + 0.24f, back - 0.12f), new Vector3(W + 0.6f, 0.2f, 0.56f), Stone);          // the lintel
            Box(k.Wood, new Vector3(0f, H + 0.08f, back - 0.1f), new Vector3(W + 0.26f, 0.14f, 0.52f), WoodDark);       // the frame
            foreach (float s in new[] { -1f, 1f })
                Box(k.Wood, new Vector3(s * (W * 0.5f + 0.07f), 0.12f + (H - 0.04f) * 0.5f, back - 0.1f), new Vector3(0.14f, H - 0.04f, 0.52f), WoodDark);
            // the leaf: five planks, a shade apart
            for (int i = 0; i < 5; i++)
            {
                float x = -W * 0.4f + i * W * 0.2f;
                Box(k.Wood, new Vector3(x, 0.12f + (H - 0.12f) * 0.5f, back + 0.04f), new Vector3(W * 0.2f - 0.012f, H - 0.12f, 0.05f), Wood * (i % 2 == 0 ? 0.9f : 0.98f) * (i == 2 ? 1.04f : 1f));
            }
            foreach (float y in new[] { 0.55f, 1.65f }) Box(k.Wood, new Vector3(0f, y, back + 0.08f), new Vector3(W - 0.08f, 0.12f, 0.04f), Wood * 0.78f);
            Box(k.Wood, new Vector3(0f, 1.1f, back + 0.08f), new Vector3(0.1f, 1.0f, 0.03f), Wood * 0.78f, 0f);       // a brace between them
            // the ring and its plate
            Box(k.Iron, new Vector3(W * 0.3f, 1.08f, back + 0.1f), new Vector3(0.1f, 0.1f, 0.02f), Iron);
            Lathe(k.Iron, new Vector3(W * 0.3f, 0.98f, back + 0.13f), new[] { 0.06f, 0.06f }, new[] { 0f, 0.025f }, Iron, 8);
        }

        /// <summary>A post with an arm, a clay lamp hanging from it by three chains.</summary>
        static void LampPost(Kit k)
        {
            Box(k.Stone, new Vector3(0f, 0.1f, 0f), new Vector3(0.36f, 0.2f, 0.36f), StoneDark);
            Box(k.Wood, new Vector3(0f, 1.35f, 0f), new Vector3(0.14f, 2.5f, 0.14f), WoodDark);
            Box(k.Wood, new Vector3(0f, 2.55f, 0.36f), new Vector3(0.1f, 0.1f, 0.86f), WoodDark);
            BoxQ(k.Wood, new Vector3(0f, 2.33f, 0.2f), new Vector3(0.06f, 0.5f, 0.06f), Quaternion.Euler(45f, 0f, 0f), WoodDark);
            Box(k.Iron, new Vector3(0f, 2.66f, 0f), new Vector3(0.18f, 0.06f, 0.18f), Iron);
            // the chains, the lamp: a closed clay bowl with its spout, a plate under it
            foreach (float a in new[] { 0f, 120f, 240f })
            {
                float r = a * Mathf.Deg2Rad;
                var foot = new Vector3(Mathf.Sin(r) * 0.11f, 2.0f, 0.66f + Mathf.Cos(r) * 0.11f);
                var top = new Vector3(0f, 2.5f, 0.66f);
                var mid = (foot + top) * 0.5f; var d = top - foot;
                BoxQ(k.Iron, mid, new Vector3(0.015f, d.magnitude, 0.015f), Quaternion.FromToRotation(Vector3.up, d), Iron);
            }
            Lathe(k.Clay, new Vector3(0f, 1.88f, 0.66f), new[] { 0.05f, 0.12f, 0.13f, 0.08f, 0.05f }, new[] { 0f, 0.03f, 0.07f, 0.12f, 0.13f }, Clay, 10);
            Box(k.Clay, new Vector3(0f, 1.97f, 0.66f + 0.12f), new Vector3(0.05f, 0.04f, 0.1f), Clay * 0.9f);
            Lathe(k.Iron, new Vector3(0f, 1.86f, 0.66f), new[] { 0.15f, 0.16f }, new[] { 0f, 0.02f }, Iron, 10);
        }

        /// <summary>A bronze lampstand: three lion's feet, a slim stem with rings, an oil dish on top.</summary>
        static void LampBronze(Kit k)
        {
            foreach (float a in new[] { 0f, 120f, 240f })
                BoxQ(k.Iron, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.08f, 0.13f), new Vector3(0.05f, 0.05f, 0.3f), Quaternion.Euler(-25f, a, 0f), Bronze * 0.9f);
            Lathe(k.Iron, Vector3.zero, new[] { 0.07f, 0.05f, 0.025f, 0.025f }, new[] { 0.1f, 0.2f, 0.28f, 1.55f }, Bronze, 8);
            foreach (float y in new[] { 0.6f, 1.05f, 1.45f }) Lathe(k.Iron, Vector3.up * y, new[] { 0.025f, 0.045f, 0.025f }, new[] { 0f, 0.03f, 0.06f }, Bronze * 1.1f, 8);
            Lathe(k.Iron, Vector3.up * 1.55f, new[] { 0.03f, 0.16f, 0.18f }, new[] { 0f, 0.1f, 0.13f }, Bronze, 12);
            Disc(k.Flat, Vector3.up * 1.67f, 0.15f, Pitch * 1.6f, 12);
        }
    }
}
