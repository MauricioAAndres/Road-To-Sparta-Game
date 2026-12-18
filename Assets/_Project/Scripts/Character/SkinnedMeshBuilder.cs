using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gladiator.Character
{
    /// <summary>Up to two bone influences per vertex (all we need for a low-poly PS2 body).</summary>
    public struct BW
    {
        public int A, B;
        public float WB;
        public BW(int a) { A = a; B = a; WB = 0f; }
        public BW(int a, int b, float wb) { A = a; B = b; WB = wb; }
        public static implicit operator BW(int bone) => new BW(bone);
    }

    /// <summary>
    /// Builds a multi-material skinned mesh out of lofts (rings along a limb), parametric grids (head, hair)
    /// and boxes. Normals are computed per "smooth group" so UV seams don't show, and the PS2 hemispheric
    /// ambient is baked into vertex colours like every other mesh in the prototype.
    /// </summary>
    public class SkinnedMeshBuilder
    {
        public const int SubCount = 15;

        readonly List<Vector3> verts = new List<Vector3>();
        public int VertexCount => verts.Count;
        /// <summary>New UVs for the vertices [from, to), from each one's place and its old UV.</summary>
        public void SetUVs(int from, int to, System.Func<Vector3, Vector2, Vector2> f)
        {
            for (int i = from; i < to; i++) uvs[i] = f(verts[i], uvs[i]);
        }
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<BoneWeight> weights = new List<BoneWeight>();
        readonly List<int> groups = new List<int>();
        readonly List<int>[] tris = new List<int>[SubCount];
        int nextGroup;

        public SkinnedMeshBuilder()
        {
            for (int i = 0; i < SubCount; i++) tris[i] = new List<int>();
        }

        public int TriangleCount
        {
            get { int n = 0; foreach (var t in tris) n += t.Count / 3; return n; }
        }

        public struct Ring
        {
            public Vector3 C, U, V;
            public float RU, RVPos, RVNeg;
            /// <summary>How far the front of the ring drops (a scoop neckline): most at the front, none at the sides and behind.</summary>
            public float Dip;
            /// <summary>How far the ring's sides drop (cloth lying over the round of a shoulder): most at the sides.</summary>
            public float SideDrop;
            /// <summary>How far the back of the ring drops (cloth lying on the upper back behind the neck): most at the back.</summary>
            public float BackDip;
            /// <summary>Two rounds in front, one each side of the middle (a bust): how far they stand out past the ellipse.</summary>
            public float Lobes;
            /// <summary>Where across the front each round is fullest (|cos| of the angle: 0 = the middle, 1 = the side).</summary>
            public float LobeX;
            /// <summary>One side of the ring (AltSide: +1 = +U, -1 = -U) moves to another ellipse (AltC/AltRU/AltRV*),
            /// fully past the side's middle, none on the other side: a cloth cut on a diagonal (an exomis).</summary>
            public float AltK, AltSide;
            public Vector3 AltC;
            public float AltRU, AltRVPos, AltRVNeg;
            public BW W;
            public Ring(Vector3 c, Vector3 u, Vector3 v, float ru, float rvPos, float rvNeg, BW w)
            {
                C = c; U = u; V = v; RU = ru; RVPos = rvPos; RVNeg = rvNeg; W = w; Dip = 0f; SideDrop = 0f; BackDip = 0f; Lobes = 0f; LobeX = 0.48f;
                AltK = 0f; AltSide = 1f; AltC = c; AltRU = ru; AltRVPos = rvPos; AltRVNeg = rvNeg;
            }

            /// <summary>Sets the other side's ellipse to another ring's (see AltK).</summary>
            public Ring WithAlt(Ring o, float side, float k = 1f)
            {
                var r = this;
                r.AltK = k; r.AltSide = side; r.AltC = o.C; r.AltRU = o.RU; r.AltRVPos = o.RVPos; r.AltRVNeg = o.RVNeg;
                return r;
            }

            public Ring Inflated(float mul, float add)
            {
                var r = this;
                r.RU = RU * mul + add; r.RVPos = RVPos * mul + add; r.RVNeg = RVNeg * mul + add; r.Lobes = Lobes * mul;
                return r;
            }

            public Vector3 Point(float a)
            {
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                var p = C + U * (c * RU) + V * (s * (s >= 0f ? RVPos : RVNeg));
                if (Lobes != 0f && s > 0f)
                {
                    // each round fullest a little off the middle, the cleft between them shallower
                    // a round top (flat for a little, then falling smoothly), not a peak
                    float d = Mathf.Max(0f, Mathf.Abs(Mathf.Abs(c) - LobeX) - 0.12f) / 0.5f;
                    float l = d >= 1f ? 0f : 1f - d * d * (3f - 2f * d);
                    l = Mathf.Sqrt(l);
                    p += V * (Lobes * s * l) + U * (Lobes * 0.4f * Mathf.Sign(c) * s * l);
                }
                if (Dip != 0f && s > 0f) p.y -= Dip * s;
                if (BackDip != 0f && s < 0f) p.y += BackDip * s;
                if (SideDrop != 0f) p.y -= SideDrop * c * c;
                if (AltK > 0f)
                {
                    float w = AltK * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.35f, 0.55f, c * AltSide));
                    if (w > 0f)
                        p = Vector3.Lerp(p, AltC + U * (c * AltRU) + V * (s * (s >= 0f ? AltRVPos : AltRVNeg)), w);
                }
                return p;
            }
        }

        /// <summary>Optional: every vertex's weights from its position and the weights it was built with. Applied to
        /// everything (skin, clothes, armour), so pieces lying on each other at a point move alike there.</summary>
        public System.Func<Vector3, BW, BW> WeightRemap;
        int Add(Vector3 p, Vector2 uv, BW w, int group)
        {
            if (WeightRemap != null) w = WeightRemap(p, w);
            verts.Add(p);
            uvs.Add(uv);
            groups.Add(group);
            var bw = new BoneWeight { boneIndex0 = w.A, weight0 = 1f - w.WB, boneIndex1 = w.B, weight1 = w.WB };
            if (w.A == w.B) { bw.weight0 = 1f; bw.weight1 = 0f; bw.boneIndex1 = 0; }
            weights.Add(bw);
            return verts.Count - 1;
        }

        /// <summary>The triangles of <paramref name="sub"/> built from vertices [from, to) go over to
        /// <paramref name="cover"/> where <paramref name="f"/> is above 0, cut along where it is 0: skin under a cloth
        /// made of that cloth, so that wherever the two touch or cross nothing shows.</summary>
        public void Cover(int from, int to, int sub, int cover, System.Func<Vector3, float> f)
        {
            if (to <= from) return;
            var val = new float[to - from];
            for (int i = from; i < to; i++) val[i - from] = f(verts[i]);
            var keep = new List<int>(); var old = tris[sub];
            var mids = new Dictionary<(int, int), int>();
            var pos = new List<int>(4); var neg = new List<int>(4);
            for (int t = 0; t < old.Count; t += 3)
            {
                if (old[t] < from || old[t] >= to) { keep.Add(old[t]); keep.Add(old[t + 1]); keep.Add(old[t + 2]); continue; }
                pos.Clear(); neg.Clear();
                for (int q = 0; q < 3; q++)
                {
                    int a = old[t + q], b = old[t + (q + 1) % 3]; float fa = val[a - from], fb = val[b - from];
                    (fa > 0f ? pos : neg).Add(a);
                    if (fa > 0f == fb > 0f) continue;
                    var key = a < b ? (a, b) : (b, a);
                    if (!mids.TryGetValue(key, out int m))
                    {
                        float k = fa / (fa - fb);
                        m = verts.Count; mids[key] = m;
                        verts.Add(Vector3.Lerp(verts[a], verts[b], k)); uvs.Add(Vector2.Lerp(uvs[a], uvs[b], k)); groups.Add(groups[a]);
                        weights.Add(Blend(weights[a], weights[b], k));
                    }
                    pos.Add(m); neg.Add(m);
                }
                for (int q = 1; q < pos.Count - 1; q++) { tris[cover].Add(pos[0]); tris[cover].Add(pos[q]); tris[cover].Add(pos[q + 1]); }
                for (int q = 1; q < neg.Count - 1; q++) { keep.Add(neg[0]); keep.Add(neg[q]); keep.Add(neg[q + 1]); }
            }
            tris[sub].Clear(); tris[sub].AddRange(keep);
        }

        /// <summary>Two points' weights part way between them: their bones together, the four heaviest.</summary>
        static BoneWeight Blend(BoneWeight a, BoneWeight b, float k)
        {
            var l = new List<(int bone, float w)>(8);
            void Put(int bone, float w)
            {
                if (w <= 0f) return;
                for (int i = 0; i < l.Count; i++) if (l[i].bone == bone) { l[i] = (bone, l[i].w + w); return; }
                l.Add((bone, w));
            }
            Put(a.boneIndex0, a.weight0 * (1f - k)); Put(a.boneIndex1, a.weight1 * (1f - k)); Put(a.boneIndex2, a.weight2 * (1f - k)); Put(a.boneIndex3, a.weight3 * (1f - k));
            Put(b.boneIndex0, b.weight0 * k); Put(b.boneIndex1, b.weight1 * k); Put(b.boneIndex2, b.weight2 * k); Put(b.boneIndex3, b.weight3 * k);
            l.Sort((x, y) => y.w.CompareTo(x.w));
            while (l.Count < 4) l.Add((0, 0f));
            float s = l[0].w + l[1].w + l[2].w + l[3].w;
            return new BoneWeight { boneIndex0 = l[0].bone, weight0 = l[0].w / s, boneIndex1 = l[1].bone, weight1 = l[1].w / s, boneIndex2 = l[2].bone, weight2 = l[2].w / s, boneIndex3 = l[3].bone, weight3 = l[3].w / s };
        }

        /// <summary>Adds a triangle and flips it if needed so its front face points along <paramref name="outward"/>.</summary>
        void TriFacing(int sub, int a, int b, int c, Vector3 outward)
        {
            Vector3 n = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
            if (Vector3.Dot(n, outward) < 0f) { int t = b; b = c; c = t; }
            tris[sub].Add(a); tris[sub].Add(b); tris[sub].Add(c);
        }

        /// <summary>Loft through rings (all with the same segment count). Caps close the first/last ring.</summary>
        public void Loft(IList<Ring> rings, int segments, int sub, bool capStart, bool capEnd, float uvV = 2f)
        {
            int group = nextGroup++;
            int stride = segments + 1;
            int start = verts.Count;
            float v = 0f;
            for (int j = 0; j < rings.Count; j++)
            {
                if (j > 0) v += Vector3.Distance(rings[j].C, rings[j - 1].C) * uvV;
                for (int i = 0; i <= segments; i++)
                {
                    float a = i / (float)segments * Mathf.PI * 2f;
                    Add(rings[j].Point(a), new Vector2(i / (float)segments, v), rings[j].W, group);
                }
            }
            for (int j = 0; j < rings.Count - 1; j++)
            {
                Vector3 mid = (rings[j].C + rings[j + 1].C) * 0.5f;
                for (int i = 0; i < segments; i++)
                {
                    int a = start + j * stride + i, b = a + 1, c = a + stride, d = c + 1;
                    Vector3 qc = (verts[a] + verts[b] + verts[c] + verts[d]) * 0.25f;
                    Vector3 outward = qc - mid;
                    TriFacing(sub, a, c, d, outward);
                    TriFacing(sub, a, d, b, outward);
                }
            }
            if (capStart) Cap(rings[0], rings.Count > 1 ? rings[0].C - rings[1].C : -rings[0].V, start, segments, sub);
            if (capEnd)
            {
                int last = rings.Count - 1;
                Cap(rings[last], rings.Count > 1 ? rings[last].C - rings[last - 1].C : rings[last].V, start + last * stride, segments, sub);
            }
        }

        void Cap(Ring r, Vector3 outward, int ringStart, int segments, int sub)
        {
            int group = nextGroup++;
            int c = Add(r.C, new Vector2(0.5f, 0.5f), r.W, group);
            var idx = new int[segments];
            for (int i = 0; i < segments; i++)
            {
                Vector3 p = verts[ringStart + i];
                idx[i] = Add(p, uvs[ringStart + i], r.W, group);
            }
            for (int i = 0; i < segments; i++)
                TriFacing(sub, c, idx[i], idx[(i + 1) % segments], outward);
        }

        /// <summary>Parametric patch: point(u, v) for u in [0..cols], v in [0..rows]; front faces point away from <paramref name="inside"/>.</summary>
        public void Grid(int cols, int rows, System.Func<int, int, Vector3> point, System.Func<int, int, BW> weight,
                         Vector3 inside, int sub, float vSpan = 1f)
        {
            int group = nextGroup++;
            int start = verts.Count;
            // vSpan: how far v runs from the first row to the last (a border band: one row of its pattern)
            for (int r = 0; r <= rows; r++)
                for (int c = 0; c <= cols; c++)
                    Add(point(c, r), new Vector2(c / (float)cols, r / (float)rows * vSpan), weight(c, r), group);
            int stride = cols + 1;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int a = start + r * stride + c, b = a + 1, d = a + stride, e = d + 1;
                    Vector3 qc = (verts[a] + verts[b] + verts[d] + verts[e]) * 0.25f;
                    Vector3 outward = qc - inside;
                    TriFacing(sub, a, d, e, outward);
                    TriFacing(sub, a, e, b, outward);
                }
        }

        /// <summary>Hard-edged box (each face its own smooth group).</summary>
        public void Box(Vector3 center, Vector3 size, Quaternion rot, int sub, BW w)
        {
            Vector3 h = size * 0.5f;
            Vector3[] n = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var fn in n)
            {
                Vector3 up = Mathf.Abs(fn.y) > 0.5f ? Vector3.forward : Vector3.up;
                Vector3 rt = Vector3.Cross(up, fn);
                Vector3 c0 = Vector3.Scale(fn, h);
                Vector3 ru = Vector3.Scale(rt, h), uu = Vector3.Scale(up, h);
                int group = nextGroup++;
                int a = Add(center + rot * (c0 - ru - uu), new Vector2(0, 0), w, group);
                int b = Add(center + rot * (c0 - ru + uu), new Vector2(0, 1), w, group);
                int c = Add(center + rot * (c0 + ru + uu), new Vector2(1, 1), w, group);
                int d = Add(center + rot * (c0 + ru - uu), new Vector2(1, 0), w, group);
                Vector3 outward = rot * fn;
                TriFacing(sub, a, b, c, outward);
                TriFacing(sub, a, c, d, outward);
            }
        }

        /// <summary>Triangle fan closing a loop of points (bottom of the head, etc.).</summary>
        public void Fan(Vector3 center, IList<Vector3> pts, Vector3 outward, int sub, BW w)
        {
            int group = nextGroup++;
            int c = Add(center, new Vector2(0.5f, 0.5f), w, group);
            int s = verts.Count;
            for (int i = 0; i < pts.Count; i++) Add(pts[i], new Vector2(i / (float)pts.Count, 0f), w, group);
            for (int i = 0; i < pts.Count; i++)
                TriFacing(sub, c, s + i, s + (i + 1) % pts.Count, outward);
        }

        /// <summary>Small pyramid (nose): base quad + apex.</summary>
        public void Pyramid(Vector3 b0, Vector3 b1, Vector3 b2, Vector3 b3, Vector3 apex, int sub, BW w)
        {
            Vector3 center = (b0 + b1 + b2 + b3) * 0.25f;
            Vector3[] bs = { b0, b1, b2, b3 };
            for (int i = 0; i < 4; i++)
            {
                int group = nextGroup++;
                Vector3 p0 = bs[i], p1 = bs[(i + 1) % 4];
                int a = Add(p0, new Vector2(0, 0), w, group);
                int b = Add(p1, new Vector2(1, 0), w, group);
                int c = Add(apex, new Vector2(0.5f, 1), w, group);
                Vector3 outward = (p0 + p1 + apex) / 3f - center;
                TriFacing(sub, a, b, c, outward);
            }
        }

        /// <summary>Builds the mesh: welded smooth normals per group, ambient in vertex colours, only non-empty submeshes.</summary>
        /// <summary>How shut-in a point is (1 open, lower in the folds); goes into the vertex alpha, the shader darkens by it.</summary>
        public System.Func<Vector3, float> Occlusion;

        public Mesh Build(string name, Color sky, Color ground, out int[] usedSubmeshes)
        {
            int n = verts.Count;
            var normals = new Vector3[n];
            for (int s = 0; s < SubCount; s++)
            {
                var t = tris[s];
                for (int i = 0; i < t.Count; i += 3)
                {
                    Vector3 fn = Vector3.Cross(verts[t[i + 1]] - verts[t[i]], verts[t[i + 2]] - verts[t[i]]);
                    normals[t[i]] += fn; normals[t[i + 1]] += fn; normals[t[i + 2]] += fn;
                }
            }
            // Weld normals of coincident vertices of the same group (UV seams, ring wrap).
            var sum = new Dictionary<(int, int, int, int), Vector3>();
            var keys = new (int, int, int, int)[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 p = verts[i] * 2000f;
                var k = (Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z), groups[i]);
                keys[i] = k;
                sum.TryGetValue(k, out var acc);
                sum[k] = acc + normals[i];
            }
            var colors = new Color[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 nn = sum[keys[i]];
                nn = nn.sqrMagnitude > 1e-12f ? nn.normalized : Vector3.up;
                normals[i] = nn;
                colors[i] = Color.Lerp(ground, sky, nn.y * 0.5f + 0.5f);
                if (Occlusion != null) colors[i].a = Mathf.Clamp01(Occlusion(verts[i]));
            }

            var m = new Mesh { name = name };
            if (n > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(verts);
            m.SetNormals(normals);
            m.SetUVs(0, uvs);
            m.colors = colors;
            m.boneWeights = weights.ToArray();
            var used = new List<int>();
            for (int s = 0; s < SubCount; s++) if (tris[s].Count > 0) used.Add(s);
            m.subMeshCount = used.Count;
            for (int i = 0; i < used.Count; i++) m.SetTriangles(tris[used[i]], i);
            m.RecalculateBounds();
            usedSubmeshes = used.ToArray();
            return m;
        }
    }
}
