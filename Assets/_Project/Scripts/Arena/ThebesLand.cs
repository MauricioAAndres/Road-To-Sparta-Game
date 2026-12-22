using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gladiator.Arena
{
    /// <summary>
    /// Chapter II's ground: the plain south of the frontier wall and the ground of Thebes in tiles (5 m cells, each tile
    /// its own collider), a coarse apron of hills out to the horizon, the roads and the city's paved streets laid over it,
    /// the sea and the three waters, the olive groves, the vineyards, trees along the roads.
    /// </summary>
    public static class ThebesLand
    {
        const int TileCells = 40;
        public static Transform Root { get; private set; }
        public static int Trees { get; private set; }
        public static int VineRows { get; private set; }
        static System.Random rng;

        public static void Build(Transform parent)
        {
            float t0 = Time.realtimeSinceStartup;
            var go = new GameObject("ThebesLand");
            go.transform.SetParent(parent, false);
            Root = go.transform;
            rng = new System.Random(4802);
            Trees = 0; VineRows = 0;
            Ground();
            Apron();
            Roads();
            Water();
            Plants();
            Debug.Log($"[TEB] the land built in {(Time.realtimeSinceStartup - t0):0.00} s: {Trees} trees, {VineRows} rows of vines");
        }

        static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        // ------------------------------------------------------------------ the ground
        static Vector3 P(int i, int j)
        {
            float X = ThebesGen.GX0 + i * ThebesGen.Cell, Y = ThebesGen.GY0 + j * ThebesGen.Cell;
            return new Vector3(ThebesGen.WX(X), ThebesGen.Grid[j * ThebesGen.NX + i], ThebesGen.WZ(Y));
        }

        static Vector3 Normal(int i, int j)
        {
            int nx = ThebesGen.NX, ny = ThebesGen.NY;
            var g = ThebesGen.Grid;
            float l = g[j * nx + Mathf.Max(0, i - 1)], r = g[j * nx + Mathf.Min(nx - 1, i + 1)];
            float u = g[Mathf.Max(0, j - 1) * nx + i], d = g[Mathf.Min(ny - 1, j + 1) * nx + i];
            // x grows with i; z falls as j grows
            return new Vector3(l - r, 2f * ThebesGen.Cell, d - u).normalized;
        }

        static void Ground()
        {
            var mat = Chapter1Land.Painted("teb_ground", Chapter1Land.Grey(PS2Textures.Sand));
            int tiles = 0;
            for (int tj = 0; tj < ThebesGen.NY - 1; tj += TileCells)
                for (int ti = 0; ti < ThebesGen.NX - 1; ti += TileCells)
                {
                    int i1 = Mathf.Min(ti + TileCells, ThebesGen.NX - 1), j1 = Mathf.Min(tj + TileCells, ThebesGen.NY - 1);
                    var b = new MeshBuilder();
                    int w = i1 - ti + 1;
                    for (int j = tj; j <= j1; j++)
                        for (int i = ti; i <= i1; i++)
                        {
                            Vector3 p = P(i, j);
                            float X = ThebesGen.GX0 + i * ThebesGen.Cell, Y = ThebesGen.GY0 + j * ThebesGen.Cell;
                            Vector3 n = Normal(i, j);
                            Color c = ThebesGen.GroundColor(X, Y, p.y);
                            // steep banks: bare earth
                            c = Color.Lerp(c, new Color(0.47f, 0.4f, 0.3f), Mathf.InverseLerp(0.93f, 0.8f, n.y));
                            b.Add(p, n, new Vector2(p.x / 6f, p.z / 6f), c);
                        }
                    for (int j = 0; j < j1 - tj; j++)
                        for (int i = 0; i < i1 - ti; i++)
                        {
                            int a = j * w + i, bb = (j + 1) * w + i, c = (j + 1) * w + i + 1, d = j * w + i + 1;
                            b.Quad(a, d, c, bb);
                        }
                    var mesh = b.Build("teb_ground");
                    var t = PS2Spawn.Mesh(Root, "Ground", mesh, Vector3.zero, mat);
                    t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                    t.GetComponent<MeshRenderer>().receiveShadows = true;
                    t.AddComponent<MeshCollider>().sharedMesh = mesh;
                    tiles++;
                }
            Debug.Log($"[TEB] ground tiles: {tiles}");
        }

        /// <summary>Out to the horizon: the same land in coarse cells (no colliders), under the fine ground where they meet.</summary>
        static void Apron()
        {
            var mat = Chapter1Land.Painted("teb_ground", Chapter1Land.Grey(PS2Textures.Sand));
            const float step = 60f, X0 = -2700f, X1 = 3300f, Y0 = -2400f, Y1 = 3800f;
            int nx = Mathf.RoundToInt((X1 - X0) / step) + 1, ny = Mathf.RoundToInt((Y1 - Y0) / step) + 1;
            float ix0 = ThebesGen.GX0 + 30f, ix1 = ThebesGen.GX0 + (ThebesGen.NX - 1) * ThebesGen.Cell - 30f;
            float iy0 = ThebesGen.GY0 + 30f, iy1 = ThebesGen.GY0 + (ThebesGen.NY - 1) * ThebesGen.Cell - 30f;
            var b = new MeshBuilder();
            var idx = new int[nx * ny];
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    float X = X0 + i * step, Y = Y0 + j * step;
                    bool inner = X > ix0 - step && X < ix1 + step && Y > iy0 - step && Y < iy1 + step;
                    float h = ThebesGen.Base(X, Y) - (inner ? 4f : 0f);
                    // far off, more hills (Cithaeron to the south, Parnes...)
                    float far = Mathf.Max(Mathf.InverseLerp(2200f, 3400f, Y), Mathf.InverseLerp(-500f, -2400f, X));
                    if (X < ThebesGen.CoastX(Y) - 200f) h += far * 160f * Mathf.PerlinNoise(X / 700f, Y / 700f);
                    Color c = ThebesGen.GroundColor(X, Y, h) * 0.95f;
                    idx[j * nx + i] = b.Add(new Vector3(ThebesGen.WX(X), h, ThebesGen.WZ(Y)), Vector3.up, new Vector2(X / 6f, Y / 6f), c);
                }
            for (int j = 0; j + 1 < ny; j++)
                for (int i = 0; i + 1 < nx; i++)
                {
                    float X = X0 + i * step, Y = Y0 + j * step;
                    if (X > ix0 && X + step < ix1 && Y > iy0 && Y + step < iy1) continue; // the fine ground is there
                    int a = idx[j * nx + i], bb = idx[(j + 1) * nx + i], c = idx[(j + 1) * nx + i + 1], d = idx[j * nx + i + 1];
                    b.Quad(a, d, c, bb);
                }
            var mesh = b.Build("teb_apron");
            mesh.RecalculateNormals();
            var go = PS2Spawn.Mesh(Root, "Apron", mesh, Vector3.zero, mat);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------------ the roads and streets
        static void Roads()
        {
            var dirt = new MeshBuilder(); var paved = new[] { new MeshBuilder(), new MeshBuilder(), new MeshBuilder() }; // (by rank: flagstones, cobbles, bricks)
            var lines = new List<ThebesGen.Line>(ThebesGen.Roads); lines.AddRange(ThebesGen.Tracks);
            foreach (var r in lines)
            {
                int rank = Mathf.Clamp(r.Rank, 0, 2);
                var m = r.Paved ? paved[rank] : dirt;
                float tile = r.Paved ? ThebesCity.StreetTile(rank) : 3f, up = r.Paved ? (2 - rank) * 0.012f : 0f; // (the higher streets over the lower where they cross)
                var pts = Sample(r.Pts, 2.5f);
                int pl = -1, pm = -1, pr = -1;
                float run = 0f;
                for (int k = 0; k < pts.Count; k++)
                {
                    Vector2 q = pts[k], nq = pts[Mathf.Min(k + 1, pts.Count - 1)], oq = pts[Mathf.Max(0, k - 1)];
                    if (k > 0) run += Vector2.Distance(q, oq);
                    // over the water the bridge carries it
                    if (ThebesGen.RiverDist(q.x, q.y) < 6f) { pl = pm = pr = -1; continue; }
                    Vector2 dir = (nq - oq).normalized, side = new Vector2(-dir.y, dir.x);
                    float half = r.Width * 0.5f;
                    Vector2 L = q + side * half, M = q, Rr = q - side * half;
                    Color edge = !r.Paved ? new Color(0.56f, 0.47f, 0.34f) : r.Rank == 2 ? new Color(0.58f, 0.44f, 0.35f) : r.Rank == 1 ? new Color(0.6f, 0.56f, 0.48f) : new Color(0.62f, 0.58f, 0.5f);
                    Color mid = !r.Paved ? new Color(0.66f, 0.56f, 0.4f) : r.Rank == 2 ? new Color(0.66f, 0.5f, 0.39f) : r.Rank == 1 ? new Color(0.7f, 0.66f, 0.58f) : new Color(0.76f, 0.72f, 0.64f);
                    float n = Mathf.PerlinNoise(q.x / 9f, q.y / 9f) * 0.12f + 0.94f;
                    int l = m.Add(Lift(L, 0.07f + up), Vector3.up, new Vector2(0f, run / tile), edge * n);
                    int c = m.Add(Lift(M, 0.09f + up), Vector3.up, new Vector2(half / tile, run / tile), mid * n);
                    int rr = m.Add(Lift(Rr, 0.07f + up), Vector3.up, new Vector2(half * 2f / tile, run / tile), edge * n);
                    if (pl >= 0) { m.Quad(pl, pm, c, l); m.Quad(pm, pr, rr, c); }
                    pl = l; pm = c; pr = rr;
                }
            }
            void Put(MeshBuilder m, string key, Texture2D tex)
            {
                if (m.VertexCount == 0) return;
                var mesh = m.Build("teb_" + key);
                // the right face up whichever way the line was drawn: both sides
                var mat = Chapter1Land.Painted("teb_" + key, Chapter1Land.Grey(tex));
                mat.SetFloat("_Cull", 0f);
                var go = PS2Spawn.Mesh(Root, key, mesh, Vector3.zero, mat);
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            Put(dirt, "roads", PS2Textures.Sand);
            for (int i = 0; i < 3; i++) Put(paved[i], "streets_" + i, ThebesCity.StreetTexture(i));
        }

        static Vector3 Lift(Vector2 q, float up)
        {
            float x = ThebesGen.WX(q.x), z = ThebesGen.WZ(q.y);
            return new Vector3(x, ThebesGen.HeightAt(x, z) + up, z);
        }

        public static List<Vector2> Sample(Vector2[] pts, float step)
        {
            var l = new List<Vector2>();
            for (int k = 0; k + 1 < pts.Length; k++)
            {
                Vector2 a = pts[k], b = pts[k + 1];
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / step));
                for (int s = 0; s < n; s++) l.Add(Vector2.Lerp(a, b, s / (float)n));
            }
            l.Add(pts[pts.Length - 1]);
            return l;
        }

        // ------------------------------------------------------------------ the waters
        public static Material WaterMat()
        {
            var sh = Shader.Find("Gladiator/PS2_Water") ?? Shader.Find("Gladiator/PS2_Glass");
            if (sh == null) return PS2Materials.Get("teb_water", PS2Textures.White, new Color(0.18f, 0.42f, 0.6f));
            var m = new Material(sh) { name = "PS2_teb_water" };
            m.SetColor("_BaseColor", new Color(0.13f, 0.36f, 0.56f, 0.86f));
            return m;
        }

        static void Water()
        {
            var mat = WaterMat();
            // the sea: fine near the shore (its foam follows the depth), coarse far out
            var xs = new List<float>(); var ys = new List<float>();
            for (float X = 1340f; X < 1900f; X += 12f) xs.Add(X);
            for (float X = 1900f; X <= 6000f; X += 120f) xs.Add(X);
            for (float Y = -3000f; Y < -300f; Y += 150f) ys.Add(Y);
            for (float Y = -300f; Y < 1750f; Y += 12f) ys.Add(Y);
            for (float Y = 1750f; Y <= 4500f; Y += 150f) ys.Add(Y);
            var b = new MeshBuilder();
            foreach (float Y in ys)
                foreach (float X in xs)
                {
                    float x = ThebesGen.WX(X), z = ThebesGen.WZ(Y);
                    bool fine = X < 1900f && Y > -250f && Y < 1700f;
                    float ground = fine ? ThebesGen.HeightAt(x, z) : ThebesGen.Base(X, Y);
                    float depth = -ground;
                    float foam = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 6.5f, depth));
                    if (ground > 0.4f) foam = 1f;
                    b.Add(new Vector3(x, 0f, z), Vector3.up, new Vector2(x, z), new Color(foam, 0f, 0f, 1f));
                }
            int nx = xs.Count;
            for (int j = 0; j + 1 < ys.Count; j++)
                for (int i = 0; i + 1 < nx; i++)
                {
                    int a = j * nx + i;
                    b.Quad(a, a + 1, a + nx + 1, a + nx);
                }
            var sea = PS2Spawn.Mesh(Root, "Sea", b.Build("teb_sea"), Vector3.zero, mat);
            sea.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            foreach (var r in ThebesGen.Rivers)
            {
                var m = new MeshBuilder();
                var pts = Sample(r.Pts, 4f);
                int pl = -1, pr = -1;
                float run = 0f;
                for (int k = 0; k < pts.Count; k++)
                {
                    Vector2 q = pts[k], nq = pts[Mathf.Min(k + 1, pts.Count - 1)], oq = pts[Mathf.Max(0, k - 1)];
                    if (k > 0) run += Vector2.Distance(q, oq);
                    // downstream it never climbs: each point no higher than the one before
                    float y = ThebesGen.WaterAt(q.x, q.y);
                    Vector2 dir = (nq - oq).normalized, side = new Vector2(-dir.y, dir.x);
                    float half = r.Width * 0.5f + 3.5f;
                    Vector3 el = new Vector3(ThebesGen.WX(q.x + side.x * half), y, ThebesGen.WZ(q.y + side.y * half));
                    Vector3 er = new Vector3(ThebesGen.WX(q.x - side.x * half), y, ThebesGen.WZ(q.y - side.y * half));
                    el.y = Mathf.Min(el.y, ThebesGen.HeightAt(el.x, el.z) - 0.1f);
                    er.y = Mathf.Min(er.y, ThebesGen.HeightAt(er.x, er.z) - 0.1f);
                    float alpha = Mathf.InverseLerp(0.05f, 0.5f, y) * 0.7f + 0.3f;
                    var col = new Color(0f, 1f, 0f, alpha);
                    int l = m.Add(el, Vector3.up, new Vector2(run, 0f), col), rr = m.Add(er, Vector3.up, new Vector2(run, 1f), col);
                    if (pl >= 0) m.Quad(pl, l, rr, pr);
                    pl = l; pr = rr;
                }
                var go = PS2Spawn.Mesh(Root, "River_" + r.Id, m.Build("teb_river"), Vector3.zero, mat);
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ------------------------------------------------------------------ what grows
        static bool Clear(float X, float Y, float pad)
        {
            if (ThebesGen.RiverDist(X, Y) < pad + 4f) return false;
            if (ThebesGen.RoadDist(X, Y, out _) < pad + 2f) return false;
            if (ThebesGen.TrackDist(X, Y) < pad + 2f || ThebesGen.InField(X, Y, pad + 2f)) return false;
            if (ThebesGen.CityDepth(X, Y) > -18f - pad) return false;
            if (X > ThebesGen.CoastX(Y) - 70f) return false;
            if (Y < ThebesGen.BoeotiaY + 14f && Y > ThebesGen.BoeotiaY - 14f) return false;
            foreach (var p in ThebesGen.Places) if (p.R > 0f && p.Id != "vines" && p.Id != "farm" && Vector2.Distance(new Vector2(X, Y), new Vector2(p.X, p.Y)) < p.R * 0.6f + pad) return false;
            if (X > 780f && X < 950f && Y > 140f && Y < 390f) return false; // the vineyards
            if (X > 180f && X < 520f && Y > 140f && Y < 330f) return false; // the farm's fields and grove
            return true;
        }

        public static void Tree(string kind, float X, float Y, float tall)
        {
            Vector3 at = ThebesGen.At(X, Y, -0.15f);
            if (ModelProps.Spawn(Root, kind, at, tall, R(0f, 360f), null, true, 0.006f) != null) Trees++;
        }

        static void Plants()
        {
            // the farm's olive grove, in rows
            for (float X = 206f; X < 330f; X += 10f)
                for (float Y = 168f; Y < 302f; Y += 10f)
                    if (ThebesGen.Hash(X, Y, 1) > 0.08f) Tree("olive_tree", X + R(-1.5f, 1.5f), Y + R(-1.5f, 1.5f), R(4.2f, 5.6f));
            // the plain: scattered olives and oaks, thicker towards the hills
            for (float X = -120f; X < 1500f; X += 22f)
                for (float Y = 95f; Y < 1550f; Y += 22f)
                {
                    float jx = X + (ThebesGen.Hash(X, Y, 2) - 0.5f) * 18f, jy = Y + (ThebesGen.Hash(X, Y, 3) - 0.5f) * 18f;
                    float hills = Mathf.Max(Mathf.InverseLerp(60f, -150f, jx), Mathf.InverseLerp(1300f, 1500f, jy));
                    float chance = 0.035f + hills * 0.35f + (ThebesGen.CityDepth(jx, jy) > -70f ? -0.03f : 0f);
                    if (ThebesGen.Hash(X, Y, 4) > chance || !Clear(jx, jy, 3f)) continue;
                    bool oak = ThebesGen.Hash(X, Y, 5) < 0.35f;
                    Tree(oak ? "oak_tree" : "olive_tree", jx, jy, oak ? R(6f, 9f) : R(4f, 6f));
                }
            // cypresses along the roads near the city, and round the sanctuaries
            foreach (var r in ThebesGen.Roads)
            {
                if (r.Paved || r.Id == "coast" || r.Id == "farm") continue;
                var pts = Sample(r.Pts, 26f);
                for (int k = 1; k + 1 < pts.Count; k++)
                {
                    Vector2 q = pts[k], d = (pts[k + 1] - pts[k - 1]).normalized, side = new Vector2(-d.y, d.x);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Vector2 at = q + side * s * (r.Width * 0.5f + 4f);
                        if (ThebesGen.CityDepth(at.x, at.y) > -14f || ThebesGen.RiverDist(at.x, at.y) < 5f || ThebesGen.Hash(at.x, at.y, 6) < 0.35f) continue;
                        { float ex = (at.x - 140f) / 118f, ey = (at.y - 845f) / 130f; if (ex * ex + ey * ey < 1f) continue; } // (not inside the Persians' stakes)
                        Tree("cypress_tree", at.x, at.y, R(9f, 13f));
                    }
                }
            }
            for (int k = 0; k < 8; k++) { float a = k * 45f * Mathf.Deg2Rad; Tree("cypress_tree", 490f + Mathf.Cos(a) * 22f, 336f + Mathf.Sin(a) * 18f, R(9f, 12f)); }
            for (int k = 0; k < 10; k++) { float a = k * 36f * Mathf.Deg2Rad; Tree("cypress_tree", 1285f + Mathf.Cos(a) * 30f, 1135f + Mathf.Sin(a) * 26f, R(10f, 13f)); }
            // the bushes, rocks on the hills
            for (int k = 0; k < 260; k++)
            {
                float X = R(-150f, 1450f), Y = R(100f, 1600f);
                if (!Clear(X, Y, 1f)) continue;
                float hills = Mathf.Max(Mathf.InverseLerp(40f, -150f, X), Mathf.InverseLerp(1350f, 1550f, Y));
                if (hills > 0.3f && k % 2 == 0) ModelProps.Spawn(Root, "boulder_rock", ThebesGen.At(X, Y, -0.4f), R(1.2f, 3.2f), R(0f, 360f), null, true, 0.008f);
                else ModelProps.Spawn(Root, "greek_bush", ThebesGen.At(X, Y, -0.1f), R(0.8f, 1.6f), R(0f, 360f), null, false, 0.012f);
            }
            Vines();
        }

        /// <summary>The vineyards north of the city: low rows on their stakes, the earth between them (cover for whoever crouches).</summary>
        static void Vines()
        {
            var b = new MeshBuilder();
            var wood = new MeshBuilder();
            for (float X = 800f; X < 930f; X += 2.6f)
            {
                VineRows++;
                for (float Y = 158f; Y < 372f; Y += 7f)
                {
                    if (ThebesGen.RoadDist(X, Y + 3f, out _) < 2f || ThebesGen.Hash(X, Y, 7) < 0.06f) continue;
                    float len = 6f;
                    Vector3 a = ThebesGen.At(X, Y + len * 0.5f);
                    Color leaf = Color.Lerp(new Color(0.3f, 0.42f, 0.16f), new Color(0.42f, 0.48f, 0.2f), ThebesGen.Hash(X, Y, 8));
                    b.AddBox(a + Vector3.up * 0.55f, new Vector3(0.75f, 0.9f, len - 0.4f), Quaternion.identity, leaf);
                    b.AddBox(a + Vector3.up * 1.0f, new Vector3(0.95f, 0.35f, len - 0.8f), Quaternion.identity, leaf * 1.1f);
                    wood.AddBox(ThebesGen.At(X, Y, 0.65f), new Vector3(0.1f, 1.3f, 0.1f), Quaternion.identity, new Color(0.4f, 0.3f, 0.2f));
                }
            }
            var go = PS2Spawn.Mesh(Root, "Vines", b.Build("teb_vines"), Vector3.zero, Chapter1Land.Painted("teb_leaf", PS2Textures.White));
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            PS2Spawn.Mesh(Root, "VineStakes", wood.Build("teb_stakes"), Vector3.zero, Chapter1Land.Painted("teb_wood", Chapter1Land.Grey(PS2Textures.Wood)));
        }

        /// <summary>Crouching among the vines: half hidden (the watch sees less of him).</summary>
        public static bool InVines(Vector3 w) { float X = ThebesGen.PX(w.x), Y = ThebesGen.PY(w.z); return X > 798f && X < 932f && Y > 156f && Y < 374f; }
    }
}
