using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gladiator.PS2Style
{
    /// <summary>
    /// Props made from the generated 3D models in Resources/Models/&lt;name&gt;/&lt;name&gt;.fbx (+ _BaseColor texture).
    /// Each model is merged once into a single mesh standing on y = 0, centred, one metre tall, and drawn with the
    /// PS2 material; every prop is that mesh scaled to the height asked for. A model that is missing simply returns
    /// null, so the callers keep their old box-built stand-in.
    /// </summary>
    public static class ModelProps
    {
        public const string Folder = "Models/";

        class Template
        {
            public Mesh Mesh;
            public Texture2D Tex;
            public Vector3 Size; // at one metre tall
        }

        static readonly Dictionary<string, Template> cache = new Dictionary<string, Template>();
        /// <summary>How many props were placed (for the logs and the tests).</summary>
        public static int Placed;
        /// <summary>Turns the models off (the old boxes are built instead): -nomodels on the command line.</summary>
        public static bool Off = System.Environment.CommandLine.Contains("-nomodels");

        public static bool Has(string name) => Get(name) != null;

        static readonly Dictionary<string, Mesh> solids = new Dictionary<string, Mesh>();
        /// <summary>The model's own shape to bump into, from both sides (a tent one can walk into); null when it is missing.</summary>
        public static Mesh SolidMesh(string name)
        {
            if (solids.TryGetValue(name, out var s) && s != null) return s;
            var t = Get(name);
            if (t == null || !t.Mesh.isReadable) return null;
            var tr = t.Mesh.triangles;
            var two = new int[tr.Length * 2];
            for (int i = 0; i < tr.Length; i += 3)
            {
                two[i * 2] = tr[i]; two[i * 2 + 1] = tr[i + 1]; two[i * 2 + 2] = tr[i + 2];
                two[i * 2 + 3] = tr[i]; two[i * 2 + 4] = tr[i + 2]; two[i * 2 + 5] = tr[i + 1];
            }
            s = new Mesh { name = "solid_" + name, indexFormat = IndexFormat.UInt32 };
            s.vertices = t.Mesh.vertices; s.triangles = two;
            solids[name] = s;
            return s;
        }

        /// <summary>The size of the model when it is <paramref name="height"/> metres tall.</summary>
        public static Vector3 SizeOf(string name, float height)
        {
            var t = Get(name);
            return t == null ? Vector3.one * height : t.Size * height;
        }

        static Template Get(string name)
        {
            if (Off) return null;
            if (cache.TryGetValue(name, out var t)) return t;
            cache[name] = null;
            var src = Resources.Load<GameObject>(Folder + name + "/" + name);
            if (src == null) { Debug.LogWarning("[MODELS] missing " + name); return null; }

            // merge every mesh of the model (in the model's own space)
            var parts = new List<CombineInstance>();
            // the generator's models stand on z (z up): turned a quarter about x so they stand on y
            Matrix4x4 toRoot = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f)) * src.transform.worldToLocalMatrix;
            foreach (var mf in src.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null)
                    for (int s = 0; s < mf.sharedMesh.subMeshCount; s++)
                        parts.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = s, transform = toRoot * mf.transform.localToWorldMatrix });
            foreach (var sk in src.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (sk.sharedMesh != null)
                    for (int s = 0; s < sk.sharedMesh.subMeshCount; s++)
                        parts.Add(new CombineInstance { mesh = sk.sharedMesh, subMeshIndex = s, transform = toRoot * sk.transform.localToWorldMatrix });
            if (parts.Count == 0) { Debug.LogWarning("[MODELS] no mesh in " + name); return null; }

            var mesh = new Mesh { name = "mdl_" + name, indexFormat = IndexFormat.UInt32 };
            try { mesh.CombineMeshes(parts.ToArray(), true, true); }
            catch (System.Exception e) { Debug.LogWarning("[MODELS] " + name + ": " + e.Message); return null; }

            // stand it on the ground, centred, one metre tall
            var b = mesh.bounds;
            float h = Mathf.Max(0.001f, b.size.y);
            var v = mesh.vertices;
            for (int i = 0; i < v.Length; i++)
                v[i] = new Vector3(v[i].x - b.center.x, v[i].y - b.min.y, v[i].z - b.center.z) / h;
            mesh.vertices = v;
            var c = new Color[v.Length];
            for (int i = 0; i < c.Length; i++) c[i] = Color.white;
            mesh.colors = c;
            if (mesh.normals == null || mesh.normals.Length != v.Length) mesh.RecalculateNormals();
            ModelFixes.Apply(name, mesh); // (a few models mended: Athena's spear and shield)
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);

            t = new Template
            {
                Mesh = mesh,
                Tex = Resources.Load<Texture2D>(Folder + name + "/" + name + "_BaseColor"),
                Size = b.size / h,
            };
            cache[name] = t;
            Debug.Log($"[MODELS] {name}: {mesh.vertexCount} verts, {mesh.triangles.Length / 3} tris, size {t.Size}");
            return t;
        }

        /// <summary>Places the model <paramref name="name"/> standing at <paramref name="pos"/>, <paramref name="height"/>
        /// metres tall, turned <paramref name="yaw"/> degrees. It fades out beyond a little of the screen (the fog has it
        /// by then). Null when the model is not there.</summary>
        /// <summary>Like <see cref="Spawn"/>, stretched to a footprint of <paramref name="width"/> (local x) by
        /// <paramref name="depth"/> (local z), each kept within a third of the height's proportions.</summary>
        public static GameObject SpawnBox(Transform parent, string name, Vector3 pos, float width, float height, float depth, float yaw = 0f, Color? tint = null)
        {
            var go = Spawn(parent, name, pos, height, yaw, tint);
            if (go == null) return null;
            var t = Get(name);
            float sx = Mathf.Clamp(width / Mathf.Max(0.05f, t.Size.x), height * 0.75f, height * 1.35f);
            float sz = Mathf.Clamp(depth / Mathf.Max(0.05f, t.Size.z), height * 0.75f, height * 1.35f);
            go.transform.localScale = new Vector3(sx, height, sz);
            return go;
        }

        // how far the top of each model moves in the wind, in metres (PS2_Lit's _Sway): the grass most, then the leaves
        static readonly Dictionary<string, float> Sway = new Dictionary<string, float>
        {
            { "grass_tuft", 0.07f }, { "dry_grass_patch", 0.1f }, { "greek_bush", 0.035f },
            { "cypress_tree", 0.12f }, { "olive_tree", 0.06f }, { "oak_tree", 0.07f }, { "pine_tree", 0.06f },
        };
        static readonly int SwayId = Shader.PropertyToID("_Sway");

        // the solid models: a box inside each (a fraction of its footprint, a fraction of its height) that men,
        // horses and the flocks walk round instead of through. x: of the footprint; y: of the height.
        static readonly Dictionary<string, Vector2> Solid = new Dictionary<string, Vector2>
        {
            { "crates_sacks", new Vector2(0.85f, 0.95f) }, { "greek_amphora", new Vector2(0.62f, 1f) },
            { "supply_cart", new Vector2(0.85f, 0.75f) }, { "weapon_rack", new Vector2(0.75f, 1f) },
            { "bronze_brazier", new Vector2(0.45f, 1f) }, { "broken_column", new Vector2(0.6f, 1f) },
            { "hoplite_statue", new Vector2(0.45f, 1f) }, { "boulder_rock", new Vector2(0.8f, 0.9f) },
            { "haystack", new Vector2(0.85f, 0.9f) }, { "xerxes_throne", new Vector2(0.8f, 1f) },
            { "greek_altar", new Vector2(0.9f, 1f) }, { "statue_ares", new Vector2(0.45f, 1f) },
            { "statue_athena", new Vector2(0.45f, 1f) }, { "statue_apollo", new Vector2(0.45f, 1f) },
        };
        // the trees: only the trunk (its width as a share of the height)
        static readonly Dictionary<string, float> Trunk = new Dictionary<string, float>
        {
            { "olive_tree", 0.08f }, { "oak_tree", 0.07f }, { "pine_tree", 0.05f }, { "cypress_tree", 0.07f },
        };

        static void AddCollider(GameObject go, string name, Template t)
        {
            if (Solid.TryGetValue(name, out var k))
            {
                var c = go.AddComponent<BoxCollider>();
                c.center = new Vector3(0f, k.y * 0.5f, 0f);
                c.size = new Vector3(t.Size.x * k.x, k.y, t.Size.z * k.x);
            }
            else if (Trunk.TryGetValue(name, out float w))
            {
                var c = go.AddComponent<BoxCollider>();
                c.center = new Vector3(0f, 0.2f, 0f);
                c.size = new Vector3(w, 0.4f, w);
            }
        }

        public static GameObject Spawn(Transform parent, string name, Vector3 pos, float height, float yaw = 0f, Color? tint = null,
                                       bool shadows = true, float cullScreen = 0.012f)
        {
            // the weapon rack is built in boxes (the generated one left its spears standing in the air)
            if (name == "weapon_rack" && !Off) { Placed++; return WeaponRackProp.Build(parent, pos, height, yaw, shadows, cullScreen); }
            var t = Get(name);
            if (t == null) return null;
            Color col = tint ?? Color.white;
            var mat = PS2Materials.Get("mdl_" + name + "_" + ColorUtility.ToHtmlStringRGB(col), t.Tex, col);
            mat.enableInstancing = true;
            if (Sway.TryGetValue(name, out float sway)) mat.SetFloat(SwayId, sway);
            if (name == "canvas_tent" || name == "persian_tent") mat.SetFloat("_Cull", 0f); // their cloth is seen from inside too
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * height;
            go.AddComponent<MeshFilter>().sharedMesh = t.Mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            AddCollider(go, name, t);
            if (cullScreen > 0f)
            {
                var lod = go.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(cullScreen, new Renderer[] { r }) });
                lod.RecalculateBounds();
            }
            Placed++;
            return go;
        }
    }
}
