using System.Collections.Generic;
using UnityEngine;

namespace Gladiator.PS2Style
{
    /// <summary>
    /// Mends for generated models that came out a little wrong, done on the merged mesh (standing on y = 0, one metre
    /// tall, in the model's own space) once, when it is first loaded.
    /// Athena: her spear was only its upper half, from her hand slanting forward and up; it goes, and a whole spear stands
    /// in its place, straight up through her right hand from the plinth to over her helmet. Her shield (a piece of its
    /// own) stood a little off her side with nothing holding it: it comes against her left arm, its top leaning out a
    /// little, as one carries a shield hanging from the hand.
    /// </summary>
    public static class ModelFixes
    {
        public static void Apply(string name, Mesh mesh)
        {
            if (name == "statue_athena") Athena(mesh);
        }

        static void Athena(Mesh mesh)
        {
            var v = new List<Vector3>(mesh.vertices);
            var n = new List<Vector3>(mesh.normals);
            var uv = new List<Vector2>(mesh.uv);
            var col = new List<Color>(mesh.colors);
            var tri = new List<int>(mesh.triangles);
            if (uv.Count != v.Count || n.Count != v.Count) return;

            // the pieces: vertices welded where they meet, joined along the triangles
            var key = new Dictionary<Vector3Int, int>();
            var id = new int[v.Count];
            for (int i = 0; i < v.Count; i++)
            {
                var k = Vector3Int.RoundToInt(v[i] * 20000f);
                if (!key.TryGetValue(k, out int j)) { j = key.Count; key[k] = j; }
                id[i] = j;
            }
            var par = new int[key.Count];
            for (int i = 0; i < par.Length; i++) par[i] = i;
            int F(int a) { while (par[a] != a) { par[a] = par[par[a]]; a = par[a]; } return a; }
            for (int i = 0; i < tri.Count; i += 3) { int a = F(id[tri[i]]); par[F(id[tri[i + 1]])] = a; par[F(id[tri[i + 2]])] = a; }
            var bounds = new Dictionary<int, Bounds>();
            for (int i = 0; i < v.Count; i++)
            {
                int r = F(id[i]);
                if (bounds.TryGetValue(r, out var b)) { b.Encapsulate(v[i]); bounds[r] = b; } else bounds[r] = new Bounds(v[i], Vector3.zero);
            }

            // the shield: the thin piece standing off her left side (+z)
            int shield = -1;
            foreach (var kv in bounds)
                if (kv.Value.size.z < 0.09f && kv.Value.size.y > 0.2f && kv.Value.center.z > 0.12f) shield = kv.Key;
            if (shield >= 0)
            {
                var sb = bounds[shield];
                Vector3 pivot = new Vector3(sb.center.x, sb.center.y, sb.min.z); // (its inside, where the hand holds it)
                var tilt = Quaternion.Euler(-7f, 0f, 0f); // (the top leaning out from her)
                Vector3 to = new Vector3(-0.125f, 0.49f, 0.098f); // (against the arm hanging at her side, the hand at its middle)
                for (int i = 0; i < v.Count; i++)
                {
                    if (F(id[i]) != shield) continue;
                    v[i] = to + tilt * (v[i] - pivot);
                    n[i] = tilt * n[i];
                }
            }

            // the old spear: what stands out before her over her right hand
            Vector2 spearUv = Vector2.zero; int spearN = 0;
            var keep = new List<int>(tri.Count);
            for (int i = 0; i < tri.Count; i += 3)
            {
                bool spear = false;
                for (int c = 0; c < 3; c++) { var p = v[tri[i + c]]; if (p.x > 0.15f && p.y > 0.66f) spear = true; }
                if (spear)
                {
                    for (int c = 0; c < 3; c++) { spearUv += uv[tri[i + c]]; spearN++; }
                    continue;
                }
                keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]);
            }
            if (spearN == 0) return; // (not the model this was made for)
            spearUv /= spearN;

            // the new spear, straight up through her right hand: the shaft (eight sides), the butt's spike, the leaf blade
            Vector3 hand = new Vector3(0.082f, 0f, -0.112f);
            void Ring(float y, float r, List<int> into)
            {
                for (int s = 0; s <= 8; s++)
                {
                    float a = s / 8f * Mathf.PI * 2f;
                    var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    into.Add(v.Count);
                    v.Add(hand + d * r + Vector3.up * y); n.Add(d); uv.Add(spearUv); if (col.Count > 0) col.Add(Color.white);
                }
            }
            void Tube(float y0, float r0, float y1, float r1)
            {
                var lo = new List<int>(); var hi = new List<int>();
                Ring(y0, r0, lo); Ring(y1, r1, hi);
                for (int s = 0; s < 8; s++) { keep.Add(lo[s]); keep.Add(hi[s]); keep.Add(hi[s + 1]); keep.Add(lo[s]); keep.Add(hi[s + 1]); keep.Add(lo[s + 1]); }
            }
            Tube(0f, 0.004f, 0.035f, 0.0085f);      // the butt's spike
            Tube(0.035f, 0.0085f, 0.93f, 0.0075f);  // the shaft
            Tube(0.93f, 0.0075f, 0.955f, 0.022f);   // the blade widening
            Tube(0.955f, 0.022f, 1.0f, 0.0015f);    // to its point

            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv);
            if (col.Count == v.Count) mesh.SetColors(col);
            mesh.SetTriangles(keep, 0);
            mesh.RecalculateBounds();
            Debug.Log($"[MODELS] statue_athena mended: the spear whole and upright, the shield {(shield >= 0 ? "on her arm" : "not found")}");
        }
    }
}
