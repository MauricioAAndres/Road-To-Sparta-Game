using System.Collections;
using System.Collections.Generic;
using Gladiator.Character;
using Gladiator.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gladiator.Arena
{
    /// <summary>
    /// The Persian host that fills the pass behind its front: the same men as the ones who fight (a real Persian of
    /// each colour, with his spear and wicker shield, built once, posed, and frozen into one mesh per material), drawn
    /// hundreds of times with GPU instancing. Nobody of them moves on his own: the whole host sways a little, the ranks
    /// in turn, as men standing in the sun.
    /// </summary>
    public class PersianHostCrowd : MonoBehaviour
    {
        public struct Man { public Vector3 Pos; public float Yaw; public int Robe; }

        /// <summary>The robe colours (as <see cref="Prologue.PersianLook"/> gives them for seeds 0..3).</summary>
        public const int Variants = 4;

        class Part { public Mesh Mesh; public Material Mat; }
        readonly List<Part>[] parts = new List<Part>[Variants];
        readonly List<Matrix4x4>[] baseM = new List<Matrix4x4>[Variants];
        readonly List<float>[] phase = new List<float>[Variants];
        Matrix4x4[] buf = new Matrix4x4[512];
        Bounds bounds;
        bool ready;
        /// <summary>How many men the host shows (for the logs and the tests).</summary>
        public int Count { get; private set; }
        public static PersianHostCrowd Instance { get; private set; }

        public void Init(List<Man> men)
        {
            Instance = this;
            for (int v = 0; v < Variants; v++) { baseM[v] = new List<Matrix4x4>(); phase[v] = new List<float>(); }
            Vector3 lo = Vector3.one * 1e6f, hi = -lo;
            foreach (var m in men)
            {
                int v = Mathf.Clamp(m.Robe, 0, Variants - 1);
                baseM[v].Add(Matrix4x4.TRS(m.Pos, Quaternion.Euler(0f, m.Yaw, 0f), Vector3.one));
                phase[v].Add(Mathf.Floor(m.Pos.x / 1.3f) % 2f == 0f ? 0f : Mathf.PI * 0.5f);
                lo = Vector3.Min(lo, m.Pos); hi = Vector3.Max(hi, m.Pos);
            }
            Count = men.Count;
            bounds = new Bounds((lo + hi) * 0.5f + Vector3.up * 1.5f, hi - lo + new Vector3(4f, 6f, 4f));
            StartCoroutine(Bake());
        }

        IEnumerator Bake()
        {
            // one man of each colour, far below the pass, posed by his own poser a few frames
            var men = new Fighter[Variants];
            for (int v = 0; v < Variants; v++)
            {
                var look = Prologue.PersianLook("Persa", v); // the robe is seed & 3
                var f = CharacterFactory.Create("Persa", look, new Vector3(v * 4f, -400f, 0f), Quaternion.identity, 1, ArmorSet.Empty);
                f.Spectator = true; f.Harmless = true;
                if (f.Controller != null) f.Controller.enabled = false;
                f.Equip(WeaponFactory.Create(WeaponLibrary.Spear));
                var wicker = ShieldLibrary.ById("parma");
                if (wicker != null) Shield.Attach(f, wicker, new Color(0.62f, 0.5f, 0.3f), 1.1f);
                men[v] = f;
            }
            for (int i = 0; i < 4; i++) yield return null;
            for (int v = 0; v < Variants; v++)
            {
                var f = men[v];
                parts[v] = new List<Part>();
                if (f == null) continue;
                Matrix4x4 toLocal = f.transform.worldToLocalMatrix;
                var byMat = new Dictionary<Material, List<CombineInstance>>();
                var baked = new List<Mesh>();
                foreach (var r in f.GetComponentsInChildren<Renderer>())
                {
                    if (r == null || !r.enabled || r.forceRenderingOff) continue;
                    Mesh mesh;
                    if (r is SkinnedMeshRenderer sk) { mesh = new Mesh(); sk.BakeMesh(mesh, false); baked.Add(mesh); }
                    else { var mf = r.GetComponent<MeshFilter>(); mesh = mf != null ? mf.sharedMesh : null; }
                    if (mesh == null) continue;
                    var mats = r.sharedMaterials;
                    Matrix4x4 m2l = toLocal * r.transform.localToWorldMatrix;
                    for (int s = 0; s < mats.Length && s < mesh.subMeshCount; s++)
                    {
                        var mat = mats[s];
                        if (mat == null || mat.shader == null || mat.shader.name.Contains("PlanarShadow")) continue;
                        if (!byMat.TryGetValue(mat, out var list)) byMat[mat] = list = new List<CombineInstance>();
                        list.Add(new CombineInstance { mesh = mesh, subMeshIndex = s, transform = m2l });
                    }
                }
                foreach (var kv in byMat)
                {
                    var m = new Mesh { name = "HostMan" + v + "_" + kv.Key.name, indexFormat = IndexFormat.UInt32 };
                    m.CombineMeshes(kv.Value.ToArray(), true, true);
                    m.RecalculateBounds();
                    var mat = new Material(kv.Key) { enableInstancing = true, name = kv.Key.name + "_host" };
                    parts[v].Add(new Part { Mesh = m, Mat = mat });
                }
                foreach (var m in baked) Destroy(m);
                Destroy(f.gameObject);
            }
            ready = true;
            int pieces = 0; foreach (var p in parts) if (p != null) pieces += p.Count;
            Debug.Log($"[PROLOGUE] Persian host: {Count} men drawn from {Variants} posed Persians ({pieces} instanced pieces)");
        }

        void LateUpdate()
        {
            if (!ready) return;
            float t = Time.time;
            for (int v = 0; v < Variants; v++)
            {
                var list = baseM[v];
                if (list.Count == 0 || parts[v] == null) continue;
                if (buf.Length < list.Count) buf = new Matrix4x4[list.Count];
                // standing in the heat: the ranks shift their weight in turn
                for (int i = 0; i < list.Count; i++)
                {
                    var m = list[i];
                    m.m13 += Mathf.Abs(Mathf.Sin(t * 1.6f + phase[v][i])) * 0.03f;
                    buf[i] = m;
                }
                foreach (var p in parts[v])
                {
                    var rp = new RenderParams(p.Mat) { worldBounds = bounds, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, layer = gameObject.layer };
                    for (int start = 0; start < list.Count; start += 500)
                        Graphics.RenderMeshInstanced(rp, p.Mesh, 0, buf, Mathf.Min(500, list.Count - start), start);
                }
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var l in parts)
                if (l != null) foreach (var p in l) { if (p.Mesh != null) Destroy(p.Mesh); if (p.Mat != null) Destroy(p.Mat); }
        }
    }
}
