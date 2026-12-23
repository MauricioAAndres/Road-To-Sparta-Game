using System;
using System.Collections.Generic;
using G1 = Gladiator.Arena.Chapter1Gen;

namespace Gladiator.Arena
{
    /// <summary>
    /// Chapter III's land: from Thebes' Electra gate over the plain of the Asopos to Plataea, up Mount Cithaeron by three
    /// ways (the pass, the woods, the shepherds' path) that meet in a high meadow, through the pass of the Oak Heads and
    /// down to the gates of Megara. In a drawing of its own: a pixel is four metres, north at the top, (0, 0) the
    /// north-west corner. Plain C#, deterministic: every player's game makes the same land.
    /// </summary>
    public static class Chapter3Gen
    {
        public const int W = 577, H = 801;
        public const float Cell = 4f, OX = 288f, OY = 400f;
        public static float WorldX(float px) => (px - OX) * Cell;
        public static float WorldZ(float py) => (OY - py) * Cell;
        public static float PixelX(float x) => x / Cell + OX;
        public static float PixelY(float z) => OY - z / Cell;

        public class Place { public string Id, Name; public float X, Y, R, Height = float.NaN; public bool Level = true; public float Clear = 1.5f; }
        static Place P(string id, string name, float x, float y, float r, bool level = true) => new Place { Id = id, Name = name, X = x, Y = y, R = r, Level = level };

        public static readonly Place[] Places =
        {
            P("electra", "LA PUERTA ELECTRA", 330, 16, 11),
            P("fields", "LOS TRIGALES", 330, 98, 24, false),
            P("farm", "LA GRANJA ABANDONADA", 396, 118, 8),
            P("horsecamp", "LA CABALLERIA PERSA", 474, 166, 12),
            P("bridge", "EL PUENTE DEL ASOPO", 287, 201, 7, false),
            P("spring", "LA FUENTE GARGAFIA", 234, 280, 4),
            P("demeter", "EL TEMPLO DE DEMETER", 368, 326, 7),
            P("plataea", "PLATEA", 185, 350, 34),
            P("hysiae", "HISIAS", 345, 382, 12),
            P("actaeon", "LA PEÑA DE ACTEON", 276, 436, 4),
            P("halt", "EL RELLANO", 340, 446, 5),
            P("charcoal", "LOS CARBONEROS", 474, 454, 6),
            P("den", "LA GUARIDA", 512, 500, 6),
            P("folds", "LAS MAJADAS", 120, 452, 7),
            P("nymphs", "LA CUEVA DE LAS NINFAS", 192, 532, 4),
            P("zeus", "EL ALTAR DE ZEUS CITERONIO", 132, 580, 6),
            P("meadow", "EL PRADO ALTO", 332, 530, 13),
            P("heads", "LAS CABEZAS DE ROBLE", 334, 577, 6, false),
            P("eleutherae", "LA FORTALEZA DE ELEUTERAS", 378, 648, 11),
            P("megara", "LAS PUERTAS DE MEGARA", 294, 778, 11),
        };
        public static Place Of(string id) { foreach (var p in Places) if (p.Id == id) return p; return null; }

        public class Road { public string Id; public bool Main, Bridge; public float Blend = 7f, Steep; public float[] Pts; }
        public static readonly Road[] Roads =
        {
            // the plain: from Thebes over the bridge to Hysiae at the mountain's foot; and off to Plataea
            new Road { Id = "plain", Main = true, Bridge = true, Blend = 9f, Pts = new float[] { 330,18, 329,40, 324,64, 313,100, 301,138, 290,172, 287,201, 289,232, 300,268, 314,306, 328,342, 345,382 } },
            new Road { Id = "plataea", Main = true, Blend = 9f, Pts = new float[] { 289,232, 276,262, 258,288, 236,306, 212,322, 200,336, 185,350 } },
            new Road { Id = "oldroad", Main = true, Blend = 8f, Pts = new float[] { 185,350, 206,356, 232,364, 262,368, 300,372, 325,376, 345,382 } },
            // the pass: a cart road in long bends
            new Road { Id = "pass", Main = true, Blend = 6f, Pts = new float[] { 345,382, 356,400, 342,416, 320,422, 309,434, 318,446, 340,446, 362,454, 368,468, 350,480, 326,485, 311,498, 316,514, 332,530, 335,552, 334,577, 336,600 } },
            new Road { Id = "down", Main = true, Blend = 6f, Pts = new float[] { 336,600, 346,620, 350,642, 338,660, 318,672, 309,690, 324,706, 338,722, 326,740, 306,752, 296,766, 294,778 } },
            // the woods: longer, gentler, under the trees
            new Road { Id = "woods", Main = true, Blend = 6f, Pts = new float[] { 345,382, 374,385, 408,392, 436,404, 454,420, 448,438, 462,452, 484,468, 494,488, 476,504, 454,512, 444,528, 422,537, 398,531, 374,526, 352,528, 332,530 } },
            // the shepherds' path: from Plataea's south gate up the ledges
            new Road { Id = "shepherds", Blend = 4.5f, Pts = new float[] { 185,350, 184,385, 168,402, 146,416, 127,434, 122,452, 138,468, 160,474, 173,490, 158,506, 150,522, 166,535, 188,541, 212,536, 236,529, 258,534, 284,532, 310,527, 332,530 } },
            new Road { Id = "summit", Steep = 0.42f, Blend = 4f, Pts = new float[] { 166,535, 176,552, 164,566, 148,572, 134,580 } },
            // by the farm and the Persians' horses to the eastern ford
            new Road { Id = "farmway", Blend = 6f, Pts = new float[] { 313,100, 350,110, 394,120, 426,144, 452,158, 472,166 } },
            new Road { Id = "eastford", Blend = 6f, Pts = new float[] { 426,144, 434,176, 431,207, 420,240, 402,280, 384,310, 366,330, 354,356, 345,382 } },
            new Road { Id = "westford", Blend = 6f, Pts = new float[] { 301,138, 262,150, 220,168, 182,188, 164,205, 168,240, 178,280, 185,316, 185,350 } },
            new Road { Id = "springway", Blend = 4f, Pts = new float[] { 246,298, 238,290, 234,282 } },
            new Road { Id = "actaeonway", Blend = 4f, Pts = new float[] { 309,434, 294,432, 278,436 } },
            new Road { Id = "denway", Blend = 4f, Pts = new float[] { 494,488, 503,493, 512,499 } },
            new Road { Id = "fortway", Blend = 4f, Pts = new float[] { 350,642, 362,646, 376,648 } },
        };

        // the broad heights: rows from north to south, seven columns from west to east (metres)
        static readonly float[] RowY = { 0, 60, 120, 190, 250, 310, 360, 410, 460, 510, 550, 580, 620, 670, 720, 770, 800 };
        const float ColStep = 96f;
        static readonly float[][] Rows =
        {
            new float[] { 60, 46, 36, 32, 33, 42, 58 }, new float[] { 44, 35, 29, 27, 28, 33, 46 }, new float[] { 37, 29, 24, 22, 22, 26, 38 },
            new float[] { 27, 22, 19, 17, 15, 14, 13 }, new float[] { 42, 31, 25, 21, 20, 23, 32 }, new float[] { 64, 47, 37, 31, 29, 36, 52 },
            new float[] { 94, 66, 51, 45, 43, 55, 84 }, new float[] { 142, 106, 84, 71, 73, 95, 134 }, new float[] { 208, 166, 132, 111, 111, 142, 188 },
            new float[] { 268, 236, 194, 157, 155, 194, 238 }, new float[] { 304, 300, 252, 197, 190, 240, 280 }, new float[] { 306, 334, 284, 213, 204, 262, 296 },
            new float[] { 280, 292, 240, 180, 172, 226, 266 }, new float[] { 218, 214, 174, 134, 130, 166, 208 }, new float[] { 152, 140, 110, 84, 82, 106, 144 },
            new float[] { 102, 84, 60, 43, 44, 63, 97 }, new float[] { 86, 70, 48, 34, 35, 52, 82 },
        };
        // knolls and peaks on top (x, y, radius, metres): the pass lies between two of them
        static readonly float[] Hills =
        {
            288,580,20,62, 380,582,20,66, 315,569,9,24, 353,570,9,24, 316,585,9,28, 353,586,9,28, 300,556,10,20, 368,556,10,22, 134,580,18,26, 236,566,16,30, 450,590,22,30, 520,566,22,28, 60,560,24,24,
            378,648,16,20, 250,470,16,14, 400,460,16,16, 70,440,20,18, 210,500,14,16, 540,440,20,18,
            70,120,24,12, 150,110,18,7, 520,90,24,12, 90,270,20,9, 470,290,18,7, 400,300,14,5, 150,300,12,5, 250,90,14,4,
        };

        public class Stream { public float Half; public float[] Pts; public float[] Level; public List<float[]> Line; }
        public static readonly Stream[] Streams =
        {
            new Stream { Half = 2.3f, Pts = new float[] { 0,180, 50,187, 100,197, 150,203, 200,206, 250,203, 287,201, 330,203, 380,208, 430,207, 480,203, 530,206, 576,210 } }, // the Asopos
            new Stream { Half = 1f, Pts = new float[] { 270,432, 264,422, 256,396, 257,368, 262,335, 254,305, 262,272, 266,236, 262,204 } },  // the Oeroe, from Actaeon's spring
            new Stream { Half = 1f, Pts = new float[] { 492,440, 476,410, 464,372, 450,335, 440,300, 446,260, 454,228, 458,205 } },
            new Stream { Half = 1f, Pts = new float[] { 392,672, 390,692, 374,716, 380,745, 374,774, 382,800 } },
        };

        /// <summary>The wheat (centre, half sizes in pixels, degrees): tall enough to hide a man who crouches.</summary>
        public static readonly float[] Wheat = { 349,84,13,9,8, 293,102,12,10,-14, 340,128,14,8,6, 276,128,11,9,-20, 352,160,14,9,4, 318,174,12,8,-6, 370,92,8,10,12, 258,252,9,10,18, 322,248,14,10,-14, 222,262,8,9,-30 };

        /// <summary>Clusters of grey rock (x, y, radius, height of the biggest in metres, how many).</summary>
        static readonly float[] Crags =
        {
            // the pass between its rocks
            322,563,4,20,8, 346,564,4,20,8, 324,576,4,26,9, 344,578,4,26,9, 325,590,4,22,8, 346,591,4,22,8, 316,566,7,26,8, 352,566,7,26,8, 316,584,8,34,10, 354,586,8,34,10,
            // the ledges of the shepherds' path and the summit
            140,500,8,26,8, 176,506,8,24,7, 138,536,8,26,7, 176,522,6,18,5, 192,524,6,20,8, 206,524,6,16,5, 110,470,8,20,6, 150,456,7,18,5, 118,586,9,18,6, 146,592,9,20,6, 128,566,6,12,4, 230,514,9,22,7, 262,518,9,20,6,
            // the bends of the pass
            334,430,6,16,6, 330,466,8,20,7, 378,480,9,24,8, 296,480,10,26,8, 348,504,8,20,7, 300,516,7,16,5, 268,428,5,14,6, 282,428,4,12,4,
            // the woods' side
            506,470,8,18,6, 470,520,9,22,7, 520,512,6,16,6, 502,508,5,14,5, 420,516,8,18,6, 400,480,10,20,6,
            // the high ground all along
            60,520,16,40,12, 90,600,18,42,13, 200,590,14,36,10, 250,592,14,38,10, 420,590,14,38,10, 480,580,16,40,12, 545,590,16,40,10, 30,590,14,40,9, 560,520,12,30,7,
            // the south side
            366,664,8,18,7, 300,660,9,22,7, 330,690,7,16,5, 280,700,10,20,6, 360,740,9,14,5, 200,690,14,26,8, 450,690,14,26,8,
            // a few in the plain
            96,140,8,10,4, 520,140,8,10,4, 60,330,10,14,5, 500,330,9,12,4,
        };

        public class Land
        {
            public float[] Height = new float[W * H], RoadDist = new float[W * H], StreamDist = new float[W * H];
            public byte[] Rgb; public int TW, TH;
            public List<G1.Tree> Trees = new List<G1.Tree>();
            public List<G1.Rock> Rocks = new List<G1.Rock>();
            public float At(float px, float py)
            {
                float fx = G1.Clamp(px, 0f, W - 1.001f), fy = G1.Clamp(py, 0f, H - 1.001f);
                int i = (int)fx, j = (int)fy; float u = fx - i, v = fy - j; int k = j * W + i;
                float a = Height[k], b = Height[k + 1], c = Height[k + W], d = Height[k + W + 1];
                return u >= v ? a + (b - a) * u + (d - b) * v : a + (d - c) * u + (c - a) * v;
            }
            public float AtWorld(float x, float z) => At(PixelX(x), PixelY(z));
            public float Slope(float px, float py)
            {
                float dx = (At(px + 1f, py) - At(px - 1f, py)) / (2f * Cell), dy = (At(px, py + 1f) - At(px, py - 1f)) / (2f * Cell);
                return (float)Math.Sqrt(dx * dx + dy * dy);
            }
            public float Sample(float[] f, float px, float py) => f[(int)G1.Clamp(py + 0.5f, 0, H - 1) * W + (int)G1.Clamp(px + 0.5f, 0, W - 1)];
        }

        static float Sq(float v) => v * v;
        static float Cr(float a, float b, float c, float d, float t) => 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
        static float Broad(float px, float py)
        {
            int r = 0; while (r < RowY.Length - 2 && py > RowY[r + 1]) r++;
            float t = (py - RowY[r]) / (RowY[r + 1] - RowY[r]), fx = G1.Clamp(px / ColStep, 0f, 5.999f); int c = (int)fx; float u = fx - c;
            float Row(int q) { var w = Rows[Math.Max(0, Math.Min(Rows.Length - 1, q))]; return Cr(w[Math.Max(0, c - 1)], w[c], w[c + 1], w[Math.Min(6, c + 2)], u); }
            return Cr(Row(r - 1), Row(r), Row(r + 1), Row(r + 2), t);
        }

        /// <summary>How wild the ground is: 0.08 the plain, 1 the mountain.</summary>
        public static float Wild(float px, float py) => Math.Max(0.08f, G1.Smooth(385f, 455f, py) * (1f - 0.75f * G1.Smooth(690f, 770f, py)));

        public static Land Make()
        {
            var L = new Land(); var h = L.Height;
            System.Threading.Tasks.Parallel.For(0, H, py =>
            {
                for (int px = 0; px < W; px++)
                {
                    float y = Broad(px, py), wild = Wild(px, py);
                    for (int k = 0; k < Hills.Length; k += 4) { float d2 = Sq(px - Hills[k]) + Sq(py - Hills[k + 1]), r = Hills[k + 2]; if (d2 < r * r * 9f) y += Hills[k + 3] * (float)Math.Exp(-d2 / (2f * r * r * 0.4f)); }
                    float wx = px * 0.83f + py * 0.56f + (G1.Fbm(px / 33f, py / 33f, 1091, 2) - 0.5f) * 34f, wy = py * 0.83f - px * 0.56f + (G1.Fbm(px / 33f, py / 33f, 1097, 2) - 0.5f) * 34f;
                    y += (G1.Ridge(wx / 70f, wy / 70f, 1011) - 0.5f) * 52f * wild * wild;
                    y += (G1.Ridge(wy / 26f, wx / 26f, 1019) - 0.5f) * 15f * wild * wild;
                    y += (G1.Fbm(wx / 24f, wy / 24f, 1031, 2) - 0.5f) * (5f + 13f * wild);
                    y += (G1.Noise(wx / 6f, wy / 6f, 1047) - 0.5f) * (0.6f + 2.4f * wild);
                    // the sides of the map rise
                    float rim = Math.Max(1f - G1.Smooth(4f, 40f, px), 1f - G1.Smooth(4f, 40f, W - 1 - px));
                    y += rim * (16f + 40f * G1.Ridge(px / 30f, py / 30f, 1071)) * (0.35f + 0.65f * G1.Smooth(330f, 420f, py));
                    h[py * W + px] = Math.Max(4f, y);
                }
            });
            for (int k = 0; k < h.Length; k++) { L.RoadDist[k] = 400f; L.StreamDist[k] = 400f; }
            foreach (var s in Streams) CutStream(L, s);
            foreach (var p in Places) if (p.Level) Level(L, p);
            foreach (var r in Roads) CutRoad(L, r);
            foreach (var s in Streams) Ford(L, s);
            foreach (var p in Places) if (p.Level && p.Id != "nymphs") Level(L, p, 0.55f); // level again where a road's cut reached in
            Plant(L);
            Paint(L);
            return L;
        }

        static void Splat(List<float[]> line, float reach, Action<int, float, int> cell)
        {
            var best = new Dictionary<int, (float d, int n)>(); int r = (int)Math.Ceiling(reach);
            for (int n = 0; n < line.Count; n++)
            {
                int ci = (int)Math.Round(line[n][0]), cj = (int)Math.Round(line[n][1]);
                for (int j = Math.Max(0, cj - r); j <= Math.Min(H - 1, cj + r); j++)
                    for (int i = Math.Max(0, ci - r); i <= Math.Min(W - 1, ci + r); i++)
                    {
                        float d = (float)Math.Sqrt(Sq(i - line[n][0]) + Sq(j - line[n][1]));
                        if (d > reach) continue;
                        if (!best.TryGetValue(j * W + i, out var b) || d < b.d) best[j * W + i] = (d, n);
                    }
            }
            foreach (var kv in best) cell(kv.Key, kv.Value.d, kv.Value.n);
        }

        static void Level(Land L, Place p, float share = 1f)
        {
            float y = float.IsNaN(p.Height) ? L.At(p.X, p.Y) : p.Height; p.Height = y;
            // a town keeps some of its hill: only half levelled
            float keep = p.Id == "plataea" ? 0.22f : 0f, reach = Math.Max(7f, p.R * 0.6f) * share, r = p.R * (share < 1f ? 0.8f : 1f);
            for (int j = Math.Max(0, (int)(p.Y - r - reach - 1)); j <= Math.Min(H - 1, p.Y + r + reach + 1); j++)
                for (int i = Math.Max(0, (int)(p.X - r - reach - 1)); i <= Math.Min(W - 1, p.X + r + reach + 1); i++)
                {
                    float e = (float)Math.Sqrt(Sq(i - p.X) + Sq(j - p.Y)) - r; if (e > reach) continue;
                    int k = j * W + i;
                    if (share < 1f && (keep > 0f || e > 0f && L.RoadDist[k] < 11f)) continue;
                    L.Height[k] = G1.Lerp(y + (L.Height[k] - y) * keep, L.Height[k], G1.Smooth(0f, reach, e));
                }
        }

        static float Step(List<float[]> l, int i) => (float)Math.Sqrt(Sq(l[i][0] - l[i - 1][0]) + Sq(l[i][1] - l[i - 1][1]));
        static void CutRoad(Land L, Road r)
        {
            var line = G1.Line(r.Pts); int n = line.Count; var y = new float[n];
            for (int i = 0; i < n; i++) y[i] = L.At(line[i][0], line[i][1]);
            // held where it goes through a level place or over a road made before; between those as even as it can be
            var pin = new bool[n]; pin[0] = pin[n - 1] = true; float most = r.Steep > 0f ? r.Steep : r.Main ? 0.2f : 0.32f;
            for (int i = 0; i < n; i++)
            {
                foreach (var p in Places) if (p.Level && p.Id != "plataea" && Sq(line[i][0] - p.X) + Sq(line[i][1] - p.Y) < Sq(p.R * 0.9f)) { pin[i] = true; y[i] = p.Height; }
                if (L.Sample(L.RoadDist, line[i][0], line[i][1]) < 7f) pin[i] = true;
                if (r.Bridge && Math.Abs(line[i][1] - 201f) < 7f) { pin[i] = true; y[i] = BridgeY(Streams[0]); }
            }
            var way = new float[n]; for (int i = 1; i < n; i++) way[i] = way[i - 1] + Cell * Step(line, i);
            for (int pass = 0; pass < (r.Main ? 60 : 25); pass++) { var o = (float[])y.Clone(); for (int i = 1; i < n - 1; i++) if (!pin[i]) y[i] = (o[i - 1] + 2f * o[i] + o[i + 1]) * 0.25f; }
            for (int i = 0; i < n; i++)
            {
                if (pin[i]) continue;
                float lo = -1e9f, hi = 1e9f; for (int q = 0; q < n; q++) if (pin[q]) { float m = most * 0.9f * Math.Abs(way[q] - way[i]); lo = Math.Max(lo, y[q] - m); hi = Math.Min(hi, y[q] + m); }
                y[i] = lo > hi ? (lo + hi) * 0.5f : G1.Clamp(y[i], lo, hi);
            }
            for (int pass = 0; pass < 12; pass++)
            {
                for (int i = 1; i < n; i++) if (!pin[i]) { float m = most * (way[i] - way[i - 1]); y[i] = G1.Clamp(y[i], y[i - 1] - m, y[i - 1] + m); }
                for (int i = n - 2; i >= 0; i--) if (!pin[i]) { float m = most * (way[i + 1] - way[i]); y[i] = G1.Clamp(y[i], y[i + 1] - m, y[i + 1] + m); }
            }
            for (int pass = 0; pass < 6; pass++) { var o = (float[])y.Clone(); for (int i = 1; i < n - 1; i++) if (!pin[i]) y[i] = (o[i - 1] + 2f * o[i] + o[i + 1]) * 0.25f; }
            foreach (var st in Streams)
            {
                if (r.Bridge && st.Half > 2f) continue;
                for (int i = 0; i < n; i++) for (int q = 0; q < st.Line.Count; q++) if (Sq(st.Line[q][0] - line[i][0]) + Sq(st.Line[q][1] - line[i][1]) < Sq(st.Half + 1.2f)) y[i] = Math.Min(y[i], st.Level[q] - 0.35f);
            }
            for (int i = 1; i < n; i++) y[i] = Math.Min(y[i], y[i - 1] + most * Cell * Step(line, i));
            for (int i = n - 2; i >= 0; i--) y[i] = Math.Min(y[i], y[i + 1] + most * Cell * Step(line, i + 1));
            float half = r.Main ? 1.7f : 1.15f;
            Splat(line, 13f, (k, d, who) =>
            {
                float old = L.RoadDist[k] / Cell, yield = 1f - G1.Smooth(1.6f, 5f, old);
                float cut = G1.Lerp(y[who], L.Height[k], G1.Smooth(half, half + r.Blend, d));
                L.Height[k] = G1.Lerp(cut, L.Height[k], yield);
            });
            Splat(line, 14f, (k, d, who) => { if (d * Cell < L.RoadDist[k]) L.RoadDist[k] = d * Cell; });
        }
        /// <summary>How high the road goes over the Asopos (the deck of the bridge).</summary>
        public static float BridgeY(Stream s) { float b = 1e9f, y = 0f; for (int q = 0; q < s.Line.Count; q++) { float d = Sq(s.Line[q][0] - 287f) + Sq(s.Line[q][1] - 201f); if (d < b) { b = d; y = s.Level[q]; } } return y + 2.2f; }

        static void CutStream(Land L, Stream s)
        {
            var line = s.Line = G1.Line(s.Pts); int n = line.Count; var y = s.Level = new float[n];
            for (int i = 0; i < n; i++) y[i] = L.At(line[i][0], line[i][1]) - 2.5f;
            for (int pass = 0; pass < 80; pass++) { var o = (float[])y.Clone(); for (int i = 1; i < n - 1; i++) y[i] = (o[i - 1] + 2f * o[i] + o[i + 1]) * 0.25f; }
            for (int i = 1; i < n; i++) y[i] = Math.Min(y[i], y[i - 1] - 0.008f);
            if (s != Streams[0] && s != Streams[3]) // into the Asopos at its level
            {
                float end = 0f, b = 1e9f; var A = Streams[0];
                for (int q = 0; q < A.Line.Count; q++) { float d = Sq(A.Line[q][0] - line[n - 1][0]) + Sq(A.Line[q][1] - line[n - 1][1]); if (d < b) { b = d; end = A.Level[q]; } }
                for (int i = 0; i < n; i++) y[i] = Math.Max(y[i], end + (n - 1 - i) * 0.004f);
                for (int i = Math.Max(0, n - 26); i < n; i++) y[i] = G1.Lerp(y[i], end, (i - (n - 26)) / 25f);
            }
            Splat(line, 18f, (k, d, who) =>
            {
                float bed = y[who] - (s.Half > 2f ? 1.1f : 0.7f), H0 = s.Half + 0.2f;
                float bank = bed + (s.Half > 2f ? 2.1f : 1.5f) * G1.Smooth(H0, H0 + 1.8f, d);
                L.Height[k] = G1.Lerp(bank, Math.Max(L.Height[k], bank), d < H0 ? 0f : G1.Smooth(H0, 15f, d));
                if (d * Cell < L.StreamDist[k]) L.StreamDist[k] = d * Cell;
            });
        }
        static void Ford(Land L, Stream s)
        {
            Splat(s.Line, s.Half + 1f, (k, d, who) =>
            {
                float px = k % W, py = k / W;
                bool bridge = s.Half > 2f && Math.Abs(px - 287f) < 12f, road = !bridge && L.RoadDist[k] < 12f;
                float bed = s.Level[who] - (road ? 0.45f : s.Half > 2f ? 1.1f : 0.7f);
                if (d < s.Half + 0.3f) L.Height[k] = road ? Math.Max(Math.Min(L.Height[k], bed + 0.1f), bed) : Math.Min(L.Height[k], bed);
            });
        }

        // ------------------------------------------------------------------ trees, rocks
        static bool NearPlace(float px, float py, float margin)
        {
            foreach (var p in Places) { if (p.Id == "fields" || p.Id == "heads") continue; if (Sq(px - p.X) + Sq(py - p.Y) < Sq(p.R + margin)) return true; }
            return false;
        }
        public static bool InWheat(float px, float py, float margin = 0f)
        {
            for (int k = 0; k < Wheat.Length; k += 5)
            {
                float a = Wheat[k + 4] * 0.0174533f, dx = px - Wheat[k], dy = py - Wheat[k + 1], c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                if (Math.Abs(dx * c + dy * s) < Wheat[k + 2] + margin && Math.Abs(-dx * s + dy * c) < Wheat[k + 3] + margin) return true;
            }
            return false;
        }

        static void Plant(Land L)
        {
            var rng = new Random(479);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            void Stone(float px, float py, float t, float w)
            {
                if (px < 3 || py < 3 || px > W - 4 || py > H - 4) return;
                float clear = L.Sample(L.RoadDist, px, py);
                if (clear < w + 7f) { float s = Math.Max(0f, clear - 7f) / w; if (s < 0.35f) return; t *= s; w *= s; }
                if (NearPlace(px, py, w / Cell) || L.Sample(L.StreamDist, px, py) < w + 9f || InWheat(px, py, 2f)) return;
                L.Rocks.Add(new G1.Rock { X = WorldX(px), Z = WorldZ(py), Y = L.At(px, py), R = w, Tall = t, Yaw = R(0f, 360f), Seed = rng.Next() });
            }
            for (int k = 0; k < Crags.Length; k += 5)
                for (int i = 0; i < Crags[k + 4]; i++)
                {
                    float a = R(0f, 6.283f), q = (float)Math.Sqrt(R(0f, 1f)), d = Crags[k + 2] * q, t = Crags[k + 3] * R(0.35f, 1f) * (1f - 0.45f * q);
                    Stone(Crags[k] + (float)Math.Cos(a) * d, Crags[k + 1] + (float)Math.Sin(a) * d, t, t * R(0.32f, 0.5f));
                }
            for (int i = 0; i < 1900; i++) { float px = R(5, W - 6), py = R(5, H - 6); if (R(0f, 1f) > 0.08f + Wild(px, py) * 0.9f) continue; float t = R(1.2f, 4.2f); Stone(px, py, t, t * R(0.6f, 0.9f)); }

            void Put(byte kind, float px, float py, float size)
            {
                if (px < 2 || px > W - 3 || py < 2 || py > H - 3 || L.Slope(px, py) > (kind == 0 ? 0.95f : 0.75f)) return;
                if (L.Sample(L.RoadDist, px, py) < (kind == 3 ? 5f : 8f) || L.Sample(L.StreamDist, px, py) < (kind == 3 ? 12f : 15f) || NearPlace(px, py, kind == 3 ? 0.5f : 1.5f) || InWheat(px, py, 1f)) return;
                L.Trees.Add(new G1.Tree { Kind = kind, X = WorldX(px), Z = WorldZ(py), Y = L.At(px, py), Size = size, Yaw = R(0f, 360f) });
            }
            // the firs of Cithaeron: thick in the east (the woods' way), thinner on the bends of the pass, bare at the top in the west
            for (int i = 0; i < 74000; i++)
            {
                float px = R(0, W), py = R(0, H), y = L.At(px, py);
                float up = G1.Smooth(392f, 440f, py) * (1f - G1.Smooth(668f, 740f, py));
                float east = 0.35f + 0.65f * G1.Smooth(385f, 430f, px), west = 1f - 0.35f * (1f - G1.Smooth(200f, 290f, px));
                float bare = 1f - 0.92f * G1.Smooth(275f, 318f, y);
                if (R(0f, 1f) > up * east * west * bare * G1.Smooth(0.28f, 0.52f, G1.Fbm(px / 26f, py / 26f, 1301, 2))) continue;
                Put(0, px, py, R(7f, 14f));
            }
            // the oaks: a belt at the mountain's foot, and the great ones of the pass that gave it its name
            for (int i = 0; i < 9000; i++)
            {
                float px = R(0, W), py = R(0, H), belt = G1.Smooth(362f, 392f, py) * (1f - G1.Smooth(430f, 470f, py)), south = G1.Smooth(690f, 730f, py) * 0.5f;
                if (R(0f, 1f) > Math.Max(0.02f, Math.Max(belt, south)) * G1.Smooth(0.35f, 0.6f, G1.Fbm(px / 22f, py / 22f, 1303, 2))) continue;
                Put(1, px, py, R(5.5f, 9f));
            }
            foreach (var g in new[] { new[] { 334f, 556f, 13f }, new[] { 334f, 598f, 14f }, new[] { 332f, 530f, 22f } })
                for (int i = 0; i < 70; i++) { float a = R(0f, 6.283f), d = g[2] * R(0.35f, 1f); Put(1, g[0] + (float)Math.Cos(a) * d, g[1] + (float)Math.Sin(a) * d, R(8f, 12.5f)); }
            // olives in rows round Plataea, Hysiae and Megara; poplars (cypresses) along the river
            float[] olives = { 150,312,9,6, 224,342,7,5, 222,386,8,6, 146,384,7,6, 370,372,7,6, 320,396,6,5, 262,772,8,6, 326,776,7,6, 390,90,6,4, 130,340,6,8 };
            for (int g = 0; g < olives.Length; g += 4) for (int a = 0; a < olives[g + 2]; a++) for (int b = 0; b < olives[g + 3]; b++)
                Put(2, olives[g] + (a - olives[g + 2] * 0.5f) * 2.2f + R(-0.2f, 0.2f), olives[g + 1] + (b - olives[g + 3] * 0.5f) * 2.2f + R(-0.2f, 0.2f), R(3.6f, 5f));
            foreach (var s in Streams) foreach (var q in s.Line) if (R(0f, 1f) < (s.Half > 2f ? 0.34f : 0.16f) && q[1] < 420f) { float side = R(0f, 1f) < 0.5f ? -1f : 1f; Put((byte)(R(0f, 1f) < 0.4f ? 4 : 1), q[0] + R(-1f, 1f), q[1] + side * (s.Half + R(3f, 5.5f)), R(5.5f, 9f)); }
            // some alone in the plain, more at its edges
            for (int i = 0; i < 2600; i++) { float px = R(0, W), py = R(20, 390), edge = Math.Max(1f - G1.Smooth(10f, 110f, px), 1f - G1.Smooth(10f, 110f, W - px)); if (R(0f, 1f) > 0.07f + edge * 0.7f) continue; Put((byte)(R(0f, 1f) < 0.6f ? 1 : 2), px, py, R(5f, 8f)); }
            for (int i = 0; i < 13000; i++) { float px = R(0, W), py = R(0, H); if (G1.Noise(px / 18f, py / 18f, 1401) < 0.45f) continue; Put(3, px, py, R(0.8f, 2.1f)); }
        }

        // ------------------------------------------------------------------ the colours
        static void Paint(Land L)
        {
            L.TW = (W - 1) * 2; L.TH = (H - 1) * 2; var c = L.Rgb = new byte[L.TW * L.TH * 3];
            System.Threading.Tasks.Parallel.For(0, L.TH, j =>
            {
                float py = (j + 0.5f) * 0.5f;
                for (int i = 0; i < L.TW; i++)
                {
                    float px = (i + 0.5f) * 0.5f, y = L.At(px, py), slope = L.Slope(px, py), wild = Wild(px, py);
                    float n = G1.Fbm(px / 11f, py / 11f, 1501, 3), n2 = G1.Noise(px / 3f, py / 3f, 1511), f = G1.Noise(px / 21f, py / 15f, 1521);
                    float r = 0.60f, g = 0.61f, b = 0.35f; // the plain in late summer: dry grass and stubble
                    void Mix(float rr, float gg, float bb, float t) { t = G1.Clamp(t, 0f, 1f); r += (rr - r) * t; g += (gg - g) * t; b += (bb - b) * t; }
                    Mix(0.74f, 0.65f, 0.38f, G1.Smooth(0.52f, 0.66f, f) * 0.8f * (1f - wild));
                    Mix(0.48f, 0.55f, 0.30f, G1.Smooth(0.58f, 0.7f, 1f - f) * 0.7f * (1f - wild));
                    Mix(0.40f, 0.49f, 0.27f, G1.Smooth(55f, 100f, y));
                    Mix(0.29f, 0.38f, 0.22f, G1.Smooth(100f, 170f, y));
                    Mix(0.60f, 0.55f, 0.38f, G1.Smooth(0.55f, 0.7f, n) * 0.6f);
                    Mix(0.56f, 0.56f, 0.44f, G1.Smooth(262f, 312f, y) * 0.85f); // the bald top: thin grass and stone
                    Mix(0.55f, 0.53f, 0.49f, G1.Smooth(0.6f, 0.95f, slope));
                    if (InWheat(px, py, 0.3f)) Mix(0.82f, 0.68f, 0.32f, 0.9f);
                    float s = L.Sample(L.StreamDist, px, py);
                    Mix(0.36f, 0.48f, 0.24f, (1f - G1.Smooth(14f, 34f, s)) * 0.75f);
                    Mix(0.52f, 0.47f, 0.36f, 1f - G1.Smooth(7f, 12f, s));
                    float k = 0.9f + 0.2f * n2 + 0.16f * (n - 0.5f); int o = (j * L.TW + i) * 3;
                    c[o] = (byte)G1.Clamp(r * k * 255f, 0, 255); c[o + 1] = (byte)G1.Clamp(g * k * 255f, 0, 255); c[o + 2] = (byte)G1.Clamp(b * k * 255f, 0, 255);
                }
            });
            void Blot(float px, float py, float rad, float rr, float gg, float bb, float edge, float amount)
            {
                for (int j = Math.Max(0, (int)((py - rad - edge) * 2)); j <= Math.Min(L.TH - 1, (py + rad + edge) * 2); j++)
                    for (int i = Math.Max(0, (int)((px - rad - edge) * 2)); i <= Math.Min(L.TW - 1, (px + rad + edge) * 2); i++)
                    {
                        float qx = (i + 0.5f) * 0.5f, qy = (j + 0.5f) * 0.5f, d = (float)Math.Sqrt(Sq(qx - px) + Sq(qy - py)) + (G1.Noise(qx * 1.3f, qy * 1.3f, 1601) - 0.5f) * edge;
                        float t = amount * (1f - G1.Smooth(rad, rad + edge, d)); if (t <= 0f) continue;
                        int o = (j * L.TW + i) * 3; c[o] = (byte)G1.Lerp(c[o], rr * 255f, t); c[o + 1] = (byte)G1.Lerp(c[o + 1], gg * 255f, t); c[o + 2] = (byte)G1.Lerp(c[o + 2], bb * 255f, t);
                    }
            }
            foreach (var p in Places) if (p.Level && p.Id != "meadow") Blot(p.X, p.Y, p.R * 0.78f, 0.70f, 0.61f, 0.44f, p.R * 0.4f, 0.72f);
            { var m = Of("meadow"); Blot(m.X, m.Y, m.R * 0.9f, 0.47f, 0.58f, 0.28f, 6f, 0.8f); }
            for (int pass = 0; pass < 2; pass++) foreach (var r in Roads) if (r.Main == (pass == 1)) foreach (var q in G1.Line(r.Pts))
                if (r.Main) Blot(q[0], q[1], 0.62f, 0.82f, 0.69f, 0.49f, 0.65f, 0.6f); else Blot(q[0], q[1], 0.28f, 0.74f, 0.66f, 0.48f, 0.5f, 0.45f);
        }
    }
}
