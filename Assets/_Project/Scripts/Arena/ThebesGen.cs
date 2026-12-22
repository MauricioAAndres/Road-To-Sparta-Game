using System.Collections.Generic;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// Chapter II's land, as drawn on the plan: the strip south of the frontier wall of Boeotia, the fields and the
    /// Persian posts, and Thebes in its ring of walls between the spring of Dirce (west) and the Ismenos (east), the
    /// Cadmea on its hill to the south. The plan's metres: X to the east (0..1600), Y to the south (0..1400). The world:
    /// x = X - 800, z = 700 - Y (north is +z).
    /// </summary>
    public static class ThebesGen
    {
        public const float MapW = 1600f, MapH = 1400f;
        public static float WX(float X) => X - 800f;
        public static float WZ(float Y) => 700f - Y;
        public static float PX(float x) => x + 800f;
        public static float PY(float z) => 700f - z;
        public static Vector3 Flat(float X, float Y) => new Vector3(X - 800f, 0f, 700f - Y);
        /// <summary>On the ground at the plan's point (+ up).</summary>
        public static Vector3 At(float X, float Y, float up = 0f) { var p = Flat(X, Y); p.y = HeightAt(p.x, p.z) + up; return p; }

        // ------------------------------------------------------------------ the shapes on the plan
        /// <summary>The frontier wall's line (Y) and its ends; its gate and the culvert over the river.</summary>
        public const float BoeotiaY = 80f, BoeotiaX0 = -160f, BoeotiaX1 = 1452f, BoeotiaGateX = 700f, CulvertX = 1250f;
        public static readonly float[] BoeotiaTowers = { 120f, 420f, 676f, 724f, 1020f, 1360f };
        /// <summary>The wall's walk: up at <see cref="StairTopX"/> (the steps rise from <see cref="StairFootX"/>), the rope at <see cref="RopeX"/>.</summary>
        public const float StairFootX = 976f, StairTopX = 1004f, RopeX = 888f, BoeotiaTop = 8f;

        /// <summary>The ring of Thebes' walls (plan points, clockwise from the north-west).</summary>
        public static readonly Vector2[] CityWall =
        {
            new Vector2(360, 600), new Vector2(560, 545), new Vector2(960, 555), new Vector2(1120, 620), new Vector2(1150, 820),
            new Vector2(1130, 1050), new Vector2(1000, 1170), new Vector2(500, 1170), new Vector2(370, 1060), new Vector2(345, 840),
        };
        public class Gate { public string Id, Name; public Vector2 At; public float Width; public bool Postern; }
        public static readonly Gate[] Gates =
        {
            new Gate { Id = "proitide", Name = "PUERTA PROITIDE", At = new Vector2(745, 549.6f), Width = 6f },
            new Gate { Id = "electra", Name = "PUERTA ELECTRA", At = new Vector2(745, 1170f), Width = 6f },
            new Gate { Id = "neita", Name = "PUERTA NEITA", At = new Vector2(347.3f, 860f), Width = 6f },
            new Gate { Id = "homoloide", Name = "PUERTA HOMOLOIDE", At = new Vector2(1148.1f, 842f), Width = 6f },
            new Gate { Id = "poterna", Name = "LA POTERNA", At = new Vector2(1030f, 583.4f), Width = 2.4f, Postern = true },
        };
        public static Gate GateOf(string id) { foreach (var g in Gates) if (g.Id == id) return g; return null; }

        /// <summary>A road or street; in the city its rank: 0 a main street (the gates, the agora), 1 a street through the blocks, 2 an alley.</summary>
        public class Line { public string Id; public float Width; public Vector2[] Pts; public bool Paved; public int Rank; }
        static Vector2[] V(params float[] a) { var r = new Vector2[a.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new Vector2(a[i * 2], a[i * 2 + 1]); return r; }

        /// <summary>The street that runs round inside the walls, <paramref name="inset"/> metres in (a closed loop).</summary>
        static Vector2[] Ring(float inset)
        {
            int n = CityWall.Length;
            var r = new Vector2[n + 1];
            Vector2 In(Vector2 a, Vector2 b)
            {
                Vector2 d = (b - a).normalized, nrm = new Vector2(-d.y, d.x), mid = (a + b) * 0.5f;
                return Inside(CityWall, mid.x + nrm.x, mid.y + nrm.y) ? nrm : -nrm;
            }
            for (int i = 0; i < n; i++)
            {
                Vector2 p = CityWall[i], a = In(CityWall[(i + n - 1) % n], p), b = In(p, CityWall[(i + 1) % n]);
                Vector2 bis = (a + b).normalized;
                r[i] = p + bis * (inset / Mathf.Max(0.3f, Vector2.Dot(bis, a)));
            }
            r[n] = r[0];
            return r;
        }

        /// <summary>The waters: the river through the frontier wall's grate to the sea, the Ismenos joining it, Dirce's stream.</summary>
        public static readonly Line[] Rivers =
        {
            new Line { Id = "grate", Width = 14f, Pts = V(1250,-260, 1250,-80, 1250,40, 1252,130, 1268,250, 1300,320, 1340,380, 1400,440, 1460,470, 1530,470, 1620,468) },
            new Line { Id = "ismenos", Width = 11f, Pts = V(1205,1720, 1200,1520, 1196,1400, 1192,1250, 1188,1050, 1186,900, 1188,760, 1210,640, 1250,540, 1300,450, 1340,392) },
            new Line { Id = "dirce", Width = 9f, Pts = V(292,1720, 290,1520, 292,1400, 300,1200, 278,1000, 290,800, 296,650, 268,500, 236,392, 222,350) },
        };

        /// <summary>The roads (dirt) and the streets of the city (paved).</summary>
        /// <summary>The roads the city stands on now: the code's own (<see cref="Original"/>) or the map file's.</summary>
        public static Line[] Roads => roads ?? Original;
        static Line[] roads;
        public static void SetRoads(Line[] r) { roads = r; }
        public static readonly Line[] Original =
        {
            new Line { Id = "north", Width = 7f, Pts = V(700,88, 704,200, 692,320, 712,420, 734,500, 745,546) },
            new Line { Id = "south", Width = 7f, Pts = V(745,1176, 722,1240, 700,1300, 692,1420, 690,1700) },
            new Line { Id = "west", Width = 6f, Pts = V(350,860, 300,860, 250,860, 200,858, 120,858) },
            new Line { Id = "east", Width = 6f, Pts = V(1146,842, 1190,843, 1250,852, 1290,900, 1295,1000, 1288,1110) },
            new Line { Id = "farm", Width = 4f, Pts = V(703,205, 600,222, 470,238, 345,240) },
            new Line { Id = "hermes", Width = 3.5f, Pts = V(694,318, 600,330, 505,336) },
            new Line { Id = "coast", Width = 4f, Pts = V(704,170, 860,168, 1000,175, 1060,240, 1130,320, 1195,392) },
            // the city: the main streets (gates, agora, market), then the streets that cut the blocks, then the alleys (4 m)
            new Line { Id = "s_main", Width = 9f, Paved = true, Pts = V(745,552, 742,640, 738,700, 732,740) },
            new Line { Id = "s_cadmea", Width = 7f, Paved = true, Pts = V(700,872, 692,930, 668,965, 659,978, 659,996) },
            new Line { Id = "s_electra", Width = 7f, Paved = true, Pts = V(800,872, 838,940, 845,1020, 820,1110, 792,1140, 762,1150, 745,1157, 745,1176) },
            new Line { Id = "s_west", Width = 7f, Paved = true, Pts = V(352,860, 450,856, 540,840, 630,812) },
            new Line { Id = "s_east", Width = 7f, Paved = true, Pts = V(830,808, 920,820, 1040,834, 1144,842) },
            new Line { Id = "s_north", Width = 6f, Paved = true, Pts = V(745,566, 830,572, 900,575, 1000,585, 1030,590) },
            new Line { Id = "s_agora_n", Width = 6f, Paved = true, Pts = V(622,729, 920,729, 1036,734) },
            new Line { Id = "s_agora_w", Width = 6f, Paved = true, Pts = V(625,726, 625,884) },
            new Line { Id = "s_agora_s", Width = 6f, Paved = true, Pts = V(622,881, 920,881) },
            new Line { Id = "s_agora_e", Width = 6f, Paved = true, Pts = V(917,726, 917,884) },
            // the streets
            new Line { Id = "s_ring", Width = 5f, Paved = true, Rank = 1, Pts = Ring(7f) },
            new Line { Id = "s_mid", Width = 6f, Paved = true, Rank = 1, Pts = V(362,664, 546,664, 742,664, 900,664, 1010,662) },
            new Line { Id = "s_tavern", Width = 4f, Paved = true, Rank = 1, Pts = V(1028,590, 1000,606, 970,612, 953,614) },
            new Line { Id = "s_temple", Width = 4.5f, Paved = true, Rank = 1, Pts = V(742,600, 640,604, 560,616, 505,640) },
            new Line { Id = "s_barracks", Width = 5f, Paved = true, Rank = 1, Pts = V(540,840, 520,780, 470,770) },
            new Line { Id = "s_noble", Width = 5f, Paved = true, Rank = 1, Pts = V(900,822, 940,900, 980,980, 1010,1060) },
            new Line { Id = "s_popular", Width = 4.5f, Paved = true, Rank = 1, Pts = V(1000,585, 1010,660, 1040,740, 1050,834) },
            new Line { Id = "s_armorer", Width = 5f, Paved = true, Rank = 1, Pts = V(546,664, 546,752, 546,842) },
            new Line { Id = "s_barracks_s", Width = 5f, Paved = true, Rank = 1, Pts = V(362,786, 546,786) },
            new Line { Id = "s_armorer_e", Width = 5f, Paved = true, Rank = 1, Pts = V(665,603, 665,729) },
            new Line { Id = "s_armorer_s", Width = 5f, Paved = true, Rank = 1, Pts = V(546,752, 625,752) },
            new Line { Id = "s_carpenter", Width = 5f, Paved = true, Rank = 1, Pts = V(362,950, 520,950, 686,950) },
            new Line { Id = "s_jail_e", Width = 5f, Paved = true, Rank = 1, Pts = V(520,850, 520,950, 520,982) },
            new Line { Id = "s_jail_s", Width = 5f, Paved = true, Rank = 1, Pts = V(440,878, 440,950, 440,1104) },
            new Line { Id = "s_tavern_w", Width = 5f, Paved = true, Rank = 1, Pts = V(842,572, 842,664, 842,729) },
            new Line { Id = "s_baths_e", Width = 5f, Paved = true, Rank = 1, Pts = V(960,822, 960,890, 960,966, 960,1035, 960,1128, 960,1162) },
            new Line { Id = "s_baths_s", Width = 5f, Paved = true, Rank = 1, Pts = V(843,966, 960,966, 1128,966) },
            new Line { Id = "s_noble_mid", Width = 5f, Paved = true, Rank = 1, Pts = V(846,1035, 960,1035, 1065,1035, 1122,1035) },
            new Line { Id = "s_noble_s", Width = 5f, Paved = true, Rank = 1, Pts = V(828,1130, 960,1130, 1032,1130) },
            new Line { Id = "s_atagino_n", Width = 5f, Paved = true, Rank = 1, Pts = V(1065,838, 1065,890, 1065,966, 1065,1035) },
            new Line { Id = "s_baths_n", Width = 5f, Paved = true, Rank = 1, Pts = V(920,890, 1065,890, 1136,890) },
            // the alleys
            new Line { Id = "a_north", Width = 4f, Paved = true, Rank = 2, Pts = V(745,698, 842,698, 917,698, 1025,700, 1114,700) },
            new Line { Id = "a_popular", Width = 4f, Paved = true, Rank = 2, Pts = V(965,772, 1043,772, 1121,772) },
            new Line { Id = "a_popular_e", Width = 4f, Paved = true, Rank = 2, Pts = V(1075,612, 1075,700, 1075,772, 1075,838) },
            new Line { Id = "a_popular_w", Width = 4f, Paved = true, Rank = 2, Pts = V(966,590, 966,664, 966,729) },
            new Line { Id = "a_north_w", Width = 4f, Paved = true, Rank = 2, Pts = V(792,569, 792,664) },
            new Line { Id = "a_carpenter", Width = 4f, Paved = true, Rank = 2, Pts = V(663,881, 663,950) },
            new Line { Id = "a_southwest", Width = 4f, Paved = true, Rank = 2, Pts = V(366,1030, 440,1030) },
            new Line { Id = "a_temple_w", Width = 4f, Paved = true, Rank = 2, Pts = V(410,596, 410,664) },
            new Line { Id = "a_noble", Width = 4f, Paved = true, Rank = 2, Pts = V(1100,966, 1100,1035) },
            new Line { Id = "a_baths", Width = 4f, Paved = true, Rank = 2, Pts = V(843,1080, 960,1080) },
        };

        /// <summary>The ground the houses keep off: name, centre, half size (a box on the plan).</summary>
        public class Lot { public string Id, Name; public Vector2 C, Half; public bool Round; }
        public static readonly Lot[] Lots =
        {
            new Lot { Id = "agora", Name = "EL AGORA", C = new Vector2(730, 805), Half = new Vector2(98, 70) },
            new Lot { Id = "market", Name = "EL MERCADO", C = new Vector2(872, 800), Half = new Vector2(38, 62) },
            new Lot { Id = "tavern", Name = "LA TABERNA DE ISMENIAS", C = new Vector2(915, 612), Half = new Vector2(40, 28) },
            new Lot { Id = "armorer", Name = "EL ARMERO", C = new Vector2(605, 707), Half = new Vector2(30, 22) },
            new Lot { Id = "carpenter", Name = "EL CARPINTERO", C = new Vector2(605, 908), Half = new Vector2(30, 22) },
            new Lot { Id = "baths", Name = "LOS BAÑOS", C = new Vector2(895, 922), Half = new Vector2(44, 30) },
            new Lot { Id = "artemis", Name = "EL TEMPLO DE ARTEMIS EUCLEIA", C = new Vector2(505, 618), Half = new Vector2(46, 32) },
            new Lot { Id = "barracks", Name = "EL CUARTEL", C = new Vector2(455, 730), Half = new Vector2(62, 46) },
            new Lot { Id = "jail", Name = "LA CARCEL", C = new Vector2(450, 835), Half = new Vector2(54, 38) },
            new Lot { Id = "cadmea", Name = "LA CADMEA", C = new Vector2(640, 1065), Half = new Vector2(190, 92), Round = true },
            new Lot { Id = "atagino", Name = "LA CASA DE ATAGINO", C = new Vector2(1045, 1088), Half = new Vector2(38, 30) },
            // two more taverns and the pit where men fight with their fists (and the city bets on them)
            new Lot { Id = "inn_parra", Name = "LA TABERNA DE LA PARRA", C = new Vector2(728, 941), Half = new Vector2(10, 12) },
            new Lot { Id = "inn_tuerto", Name = "LA TABERNA DEL TUERTO", C = new Vector2(984, 918), Half = new Vector2(6, 7) },
            new Lot { Id = "ring", Name = "EL FOSO DE LOS PUGILES", C = new Vector2(570, 920), Half = new Vector2(12, 12) },
        };
        public static Lot LotOf(string id) { foreach (var l in Lots) if (l.Id == id) return l; return null; }

        /// <summary>The quarters (their houses' kind): the people's (packed and small), the nobles' (big, with gardens).</summary>
        public static readonly Vector2[] Popular = V(930,640, 1100,650, 1125,820, 990,830, 960,720);
        public static readonly Vector2[] Noble = V(900,975, 1112,958, 1105,1060, 990,1152, 880,1132);

        /// <summary>Out in the fields: the places named when first reached.</summary>
        public class Place { public string Id, Name; public float X, Y, R; }
        public static readonly Place[] Places =
        {
            new Place { Id = "farm", Name = "LA GRANJA DE OLIVOS", X = 335, Y = 240, R = 80 },
            new Place { Id = "hermes", Name = "EL SANTUARIO DE HERMES", X = 490, Y = 336, R = 34 },
            new Place { Id = "ruins", Name = "LAS RUINAS QUEMADAS", X = 175, Y = 435, R = 70 },
            new Place { Id = "vines", Name = "LOS VIÑEDOS", X = 865, Y = 265, R = 90 },
            new Place { Id = "post1", Name = "PUESTO PERSA", X = 1090, Y = 245, R = 40 },
            new Place { Id = "post2", Name = "PUESTO PERSA DEL RIO", X = 1210, Y = 405, R = 40 },
            new Place { Id = "pcamp", Name = "EL CAMPAMENTO PERSA", X = 140, Y = 845, R = 125 },
            // the outskirts: the quarry in the southern hills, the old citadel and its tomb, the woodcutters, the farms,
            // the houses outside the Proitide gate, the tombs by the Electra gate, the potters by the Ismenos
            new Place { Id = "quarry", Name = "LA CANTERA", X = 565, Y = 1468, R = 55 },
            new Place { Id = "citadel", Name = "LA CIUDADELA DE LOS MINIAS", X = CitadelX, Y = CitadelY, R = 60 },
            new Place { Id = "tholos", Name = "EL TESORO DE MINIAS", X = TholosX, Y = TholosY, R = 22 },
            new Place { Id = "woodcut", Name = "EL CAMPO DE LOS LEÑADORES", X = 25, Y = 1055, R = 38 },
            new Place { Id = "farm_ismenos", Name = "LA GRANJA DEL ISMENO", X = 1335, Y = 770, R = 45 },
            new Place { Id = "farm_dirce", Name = "LA GRANJA DE DIRCE", X = 205, Y = 1180, R = 45 },
            new Place { Id = "farm_south", Name = "LA GRANJA DEL CAMINO DEL SUR", X = 815, Y = 1320, R = 45 },
            new Place { Id = "farm_postern", Name = "LA GRANJA DE LA POTERNA", X = 1010, Y = 440, R = 40 },
            new Place { Id = "suburb", Name = "EL ARRABAL DE LA PROITIDE", X = 735, Y = 485, R = 42 },
            new Place { Id = "tombs", Name = "LAS TUMBAS DE LA PUERTA ELECTRA", X = 733, Y = 1228, R = 35 },
            new Place { Id = "potters", Name = "LOS ALFAREROS DEL ISMENO", X = 1228, Y = 895, R = 28 },
            new Place { Id = "apollo", Name = "EL TEMPLO DE APOLO ISMENIO", X = 1285, Y = 1135, R = 40 },
            new Place { Id = "city", Name = "TEBAS", X = 745, Y = 860, R = 0 },
        };

        /// <summary>The old citadel on its hill west of the burnt ruins, and its domed tomb at the hill's foot.</summary>
        public const float CitadelX = 60f, CitadelY = 430f, TholosX = 38f, TholosY = 506f;

        /// <summary>The tracks out to the outskirts (dirt, drawn and kept clear of trees; not the map file's roads).</summary>
        public static readonly Line[] Tracks =
        {
            new Line { Id = "x_quarry", Width = 4f, Pts = V(697,1345, 650,1385, 605,1420, 575,1442) },
            new Line { Id = "x_citadel", Width = 3.5f, Pts = V(345,240, 280,290, 215,330, 160,390, 125,425, 104,430) },
            new Line { Id = "x_wood", Width = 3.5f, Pts = V(262,862, 262,925, 232,985, 150,1030, 60,1052) },
            new Line { Id = "x_ismenos", Width = 3f, Pts = V(1290,900, 1300,840, 1322,782) },
            new Line { Id = "x_south", Width = 3f, Pts = V(700,1300, 760,1312, 803,1318) },
            new Line { Id = "x_dirce", Width = 3f, Pts = V(232,985, 222,1080, 212,1166) },
        };
        public static float TrackDist(float X, float Y) { float best = 1e9f; foreach (var t in Tracks) best = Mathf.Min(best, DistTo(t.Pts, X, Y, out _) - t.Width * 0.5f); return best; }

        /// <summary>The farms' fields (plan boxes x0, y0, x1, y1; ploughed when the last is 1, stubble when 0).</summary>
        public static readonly Vector4[] Fields =
        {
            new Vector4(1290, 690, 1420, 745), new Vector4(1360, 795, 1430, 850),
            new Vector4(130, 1105, 190, 1160), new Vector4(130, 1205, 262, 1252),
            new Vector4(840, 1250, 930, 1300), new Vector4(840, 1340, 930, 1390),
            new Vector4(960, 395, 1060, 425),
        };
        public static bool InField(float X, float Y, float pad = 0f) { foreach (var f in Fields) if (X > f.x - pad && X < f.z + pad && Y > f.y - pad && Y < f.w + pad) return true; return false; }

        // ------------------------------------------------------------------ the ground
        public const float Cell = 5f, GX0 = -300f, GY0 = -260f;
        public const int NX = 441, NY = 393; // X -300..1900, Y -260..1700
        static float[] grid;
        public static float[] Grid { get { if (grid == null) Make(); return grid; } }

        static void Make()
        {
            float t0 = Time.realtimeSinceStartup;
            grid = new float[NX * NY];
            for (int j = 0; j < NY; j++)
                for (int i = 0; i < NX; i++)
                    grid[j * NX + i] = Raw(GX0 + i * Cell, GY0 + j * Cell);
            Debug.Log($"[TEB] the ground: {NX}x{NY} points in {(Time.realtimeSinceStartup - t0) * 1000f:0} ms");
        }

        /// <summary>The ground's height under a world point (as the ground's own triangles have it).</summary>
        public static float HeightAt(float x, float z)
        {
            var g = Grid;
            float fx = (PX(x) - GX0) / Cell, fy = (PY(z) - GY0) / Cell;
            int i = Mathf.Clamp(Mathf.FloorToInt(fx), 0, NX - 2), j = Mathf.Clamp(Mathf.FloorToInt(fy), 0, NY - 2);
            fx = Mathf.Clamp01(fx - i); fy = Mathf.Clamp01(fy - j);
            float h00 = g[j * NX + i], h10 = g[j * NX + i + 1], h01 = g[(j + 1) * NX + i], h11 = g[(j + 1) * NX + i + 1];
            return fy >= fx ? h00 + fy * (h01 - h00) + fx * (h11 - h01) : h00 + fx * (h10 - h00) + fy * (h11 - h10);
        }

        public static float CoastX(float Y)
        {
            float[] c = { -300, 1430, 0, 1440, 200, 1458, 330, 1470, 480, 1520, 620, 1548, 900, 1560, 1100, 1600, 1700, 1640 };
            for (int k = 0; k + 3 < c.Length; k += 2) if (Y <= c[k + 2]) return Mathf.Lerp(c[k + 1], c[k + 3], Mathf.InverseLerp(c[k], c[k + 2], Y));
            return c[c.Length - 1];
        }

        static float N(float x, float y, float s, int seed) => Mathf.PerlinNoise(x / s + seed * 13.17f, y / s + seed * 7.31f);

        /// <summary>The plain's height before the rivers (they run at this less their banks).</summary>
        public static float Base(float X, float Y)
        {
            float n = (N(X, Y, 330f, 1) - 0.5f) * 9f + (N(X, Y, 95f, 2) - 0.5f) * 2.6f;
            float h = 9f + n;
            // the edges rise into hills: west, south, and beyond the frontier the land of the first chapter
            float west = Mathf.InverseLerp(10f, -280f, X), south = Mathf.InverseLerp(1390f, 1690f, Y), north = Mathf.InverseLerp(-40f, -250f, Y);
            float hills = Mathf.SmoothStep(0f, 1f, Mathf.Max(west, Mathf.Max(south, north * 0.55f)));
            h += hills * (55f + 45f * N(X, Y, 160f, 3));
            // inside the walls: calm ground
            float inCity = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-40f, 10f, CityDepth(X, Y)));
            h = Mathf.Lerp(h, 9f + n * 0.18f, inCity);
            // the Cadmea's hill
            float dx = (X - 640f) / 260f, dy = (Y - 1065f) / 150f, d = Mathf.Sqrt(dx * dx + dy * dy);
            h += 12f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 0.62f, d));
            // the old citadel's hill
            float ex = (X - CitadelX) / 80f, ey = (Y - CitadelY) / 70f, de = Mathf.Sqrt(ex * ex + ey * ey);
            h += 13f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 0.5f, de));
            // the shore, down into the sea
            float s = X - CoastX(Y);
            if (s > -110f) h = Mathf.Lerp(h, -5f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-110f, 35f, s)));
            return h;
        }

        /// <summary>A gate's floor: flat ground through the wall and a few metres out on each side, the streets coming up to it.
        /// At = the middle of the passage, Along = the wall's way there, HU/HV half its length along the wall and across it.</summary>
        public struct Pad { public Vector2 At, Along; public float HU, HV, Level, Ease; }
        /// <summary>A gate's floor at the middle height between the ground inside and outside it; the ground eases into it over
        /// at least 14 m, longer where the gate stands on a slope (no steeper than 1 in 5).</summary>
        static Pad MakePad(Vector2 at, Vector2 along, float hu, float hv)
        {
            Vector2 n = new Vector2(-along.y, along.x);
            float h1 = Base(at.x + n.x * (hv + 20f), at.y + n.y * (hv + 20f)), h2 = Base(at.x - n.x * (hv + 20f), at.y - n.y * (hv + 20f));
            float level = (h1 + h2) * 0.5f;
            return new Pad { At = at, Along = along, HU = hu, HV = hv, Level = level, Ease = Mathf.Clamp(5f * Mathf.Abs(h1 - h2) * 0.5f + 6f, 14f, 50f) };
        }
        static List<Pad> pads;
        /// <summary>The Cadmea's gate (its ring is an ellipse: the gate in the stretch from 0 to 360/28 degrees).</summary>
        public static Vector2 CadmeaGateP => new Vector2(640f, 1065f - 78f);
        public static Vector2 CadmeaGateQ => new Vector2(640f + Mathf.Sin(Mathf.PI * 2f / 28f) * 168f, 1065f - Mathf.Cos(Mathf.PI * 2f / 28f) * 78f);
        public static List<Pad> Pads
        {
            get
            {
                if (pads != null) return pads;
                pads = new List<Pad>();
                foreach (var g in Gates)
                {
                    if (g.Postern) continue;
                    for (int i = 0; i < CityWall.Length; i++)
                    {
                        Vector2 a = CityWall[i], b = CityWall[(i + 1) % CityWall.Length];
                        if (DistTo(new[] { a, b }, g.At.x, g.At.y, out _) > 3f) continue;
                        pads.Add(MakePad(g.At, (b - a).normalized, 9f, 8.6f));
                        break;
                    }
                }
                Vector2 m = (CadmeaGateP + CadmeaGateQ) * 0.5f;
                pads.Add(MakePad(m, (CadmeaGateQ - CadmeaGateP).normalized, 7.5f, 7.2f));
                return pads;
            }
        }

        static List<Pad> terraces;
        /// <summary>Ground made flat for a building that stands on a slope (no stone floor is laid on it, as on the gates').</summary>
        public static List<Pad> Terraces
        {
            get
            {
                if (terraces != null) return terraces;
                terraces = new List<Pad>();
                // the Vine's terrace: the hall and its yard (21 m from the back wall to the gate) on one level, at the middle
                // height of the slope it stands on, the ground easing back into the hill no steeper than 1 in 5
                {
                    var at = new Vector2(ThebesCity.ParraX, ThebesCity.ParraY - 0.5f);
                    float lo = float.MaxValue, hi = float.MinValue;
                    for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++)
                    {
                        float b = Base(at.x + i * 4.3f, at.y + j * 5.4f);
                        lo = Mathf.Min(lo, b); hi = Mathf.Max(hi, b);
                    }
                    terraces.Add(new Pad { At = at, Along = Vector2.right, HU = 9f, HV = 11.5f, Level = (lo + hi) * 0.5f, Ease = Mathf.Clamp(5f * (hi - lo) * 0.5f + 5f, 8f, 30f) });
                }
                // the quarry's floor: one level at the foot of the cut, easing into the hill behind it
                {
                    var at = new Vector2(QuarryX, QuarryY);
                    terraces.Add(new Pad { At = at, Along = Vector2.right, HU = 42f, HV = 20f, Level = Base(at.x, at.y - 18f), Ease = 18f });
                }
                return terraces;
            }
        }
        /// <summary>The quarry's floor (its middle) in the southern hills; the cut rises south of it.</summary>
        public const float QuarryX = 565f, QuarryY = 1458f;

        static float Raw(float X, float Y)
        {
            float h = Base(X, Y);
            foreach (var r in Rivers)
            {
                float d = DistTo(r.Pts, X, Y, out _);
                float half = r.Width * 0.5f;
                if (d < half + 9f) h -= 3.4f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(half + 9f, half * 0.45f, d));
            }
            // the gates: their floor flat, the ground easing into it over 14 m around (and the squares paved by hand)
            foreach (var p in floors) Flat(p);
            foreach (var p in Pads) Flat(p);
            foreach (var p in Terraces) Flat(p);
            return h;
            void Flat(Pad p)
            {
                Vector2 o = new Vector2(X, Y) - p.At;
                float u = Mathf.Abs(Vector2.Dot(o, p.Along)), v = Mathf.Abs(Vector2.Dot(o, new Vector2(-p.Along.y, p.Along.x)));
                float eu = Mathf.Max(0f, u - p.HU), ev = Mathf.Max(0f, v - p.HV), e = Mathf.Sqrt(eu * eu + ev * ev);
                if (e < p.Ease) h = Mathf.Lerp(h, p.Level, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.Ease, 0f, e)));
            }
        }

        static List<Pad> floors = new List<Pad>();
        static string floorsKey = "";
        /// <summary>The pavings put by hand (plan X, Y, half their width, yaw): the ground under each made flat, at the
        /// middle height of what was there, easing into the land round it. The ground is made again when they change.</summary>
        public static void SetFloors(List<Vector4> f)
        {
            var key = new System.Text.StringBuilder();
            foreach (var v in f) key.Append(v.ToString("0.0")).Append(';');
            if (key.ToString() == floorsKey) return;
            floorsKey = key.ToString(); grid = null;
            floors = new List<Pad>();
            foreach (var v in f)
            {
                float lo = float.MaxValue, hi = float.MinValue;
                for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++)
                {
                    float b = Base(v.x + i * v.z * 0.5f, v.y + j * v.z * 0.5f);
                    lo = Mathf.Min(lo, b); hi = Mathf.Max(hi, b);
                }
                float a = v.w * Mathf.Deg2Rad;
                floors.Add(new Pad { At = new Vector2(v.x, v.y), Along = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), HU = v.z + 0.3f, HV = v.z + 0.3f, Level = (lo + hi) * 0.5f, Ease = Mathf.Clamp(5f * (hi - lo) * 0.5f + 5f, 6f, 30f) });
            }
        }

        /// <summary>A river's water at a point of its line: under the plain's height there, never under the sea.</summary>
        public static float WaterAt(float X, float Y) => Mathf.Max(0.05f, Base(X, Y) - 1.75f);

        // ------------------------------------------------------------------ geometry on the plan
        public static float DistTo(Vector2[] pts, float X, float Y, out float along)
        {
            float best = 1e9f; along = 0f; float run = 0f;
            var p = new Vector2(X, Y);
            for (int k = 0; k + 1 < pts.Length; k++)
            {
                Vector2 a = pts[k], b = pts[k + 1], ab = b - a;
                float len = ab.magnitude, t = len > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / (len * len)) : 0f;
                float d = Vector2.Distance(p, a + ab * t);
                if (d < best) { best = d; along = run + t * len; }
                run += len;
            }
            return best;
        }

        public static bool Inside(Vector2[] poly, float X, float Y)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if (((poly[i].y > Y) != (poly[j].y > Y)) && (X < (poly[j].x - poly[i].x) * (Y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)) c = !c;
            return c;
        }

        static float EdgeDist(Vector2[] poly, float X, float Y)
        {
            float best = 1e9f; var p = new Vector2(X, Y);
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[j], b = poly[i], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        /// <summary>How deep inside the city's walls a point is (metres; less than 0 outside).</summary>
        public static float CityDepth(float X, float Y) { float d = EdgeDist(CityWall, X, Y); return Inside(CityWall, X, Y) ? d : -d; }
        public static bool InCity(Vector3 w) => CityDepth(PX(w.x), PY(w.z)) > 0f;

        public static bool InLot(float X, float Y, float pad, out Lot hit)
        {
            foreach (var l in Lots)
            {
                if (l.Round)
                {
                    float dx = (X - l.C.x) / (l.Half.x + pad), dy = (Y - l.C.y) / (l.Half.y + pad);
                    if (dx * dx + dy * dy < 1f) { hit = l; return true; }
                }
                else if (Mathf.Abs(X - l.C.x) < l.Half.x + pad && Mathf.Abs(Y - l.C.y) < l.Half.y + pad) { hit = l; return true; }
            }
            hit = null; return false;
        }

        public static float RoadDist(float X, float Y, out Line nearest, bool pavedOnly = false)
        {
            float best = 1e9f; nearest = null;
            foreach (var r in Roads)
            {
                if (pavedOnly && !r.Paved) continue;
                float d = DistTo(r.Pts, X, Y, out _) - r.Width * 0.5f;
                if (d < best) { best = d; nearest = r; }
            }
            return best;
        }

        public static float RiverDist(float X, float Y)
        {
            float best = 1e9f;
            foreach (var r in Rivers) best = Mathf.Min(best, DistTo(r.Pts, X, Y, out _) - r.Width * 0.5f);
            return best;
        }

        /// <summary>The colour of the bare ground at a plan point (the roads are drawn over it).</summary>
        public static Color GroundColor(float X, float Y, float h)
        {
            float n = N(X, Y, 60f, 5), n2 = N(X, Y, 14f, 6);
            // the dry Boeotian plain in late summer: straw and dull green
            Color grass = Color.Lerp(new Color(0.55f, 0.52f, 0.3f), new Color(0.42f, 0.46f, 0.26f), n);
            grass *= 0.9f + 0.2f * n2;
            Color c = grass;
            // the hills: stony
            float rock = Mathf.InverseLerp(30f, 60f, h);
            c = Color.Lerp(c, new Color(0.52f, 0.48f, 0.42f) * (0.85f + 0.2f * n2), rock);
            // fields round the farm: wheat stubble, ploughed earth
            if (X > 180f && X < 520f && Y > 150f && Y < 330f) c = Color.Lerp(c, (Mathf.Repeat(X * 0.021f + Y * 0.013f, 1f) < 0.5f ? new Color(0.72f, 0.62f, 0.36f) : new Color(0.5f, 0.38f, 0.24f)), 0.65f);
            // the outskirts' fields: stubble and ploughed earth in strips
            foreach (var f in Fields)
                if (X > f.x && X < f.z && Y > f.y && Y < f.w)
                {
                    bool ew = (f.z - f.x) > (f.w - f.y);
                    float stripe = Mathf.Repeat((ew ? Y : X) * 0.11f, 1f);
                    c = Color.Lerp(c, stripe < 0.5f ? new Color(0.74f, 0.64f, 0.38f) : new Color(0.52f, 0.4f, 0.25f), 0.7f);
                }
            // the quarry's white dust, the woodcutters' chips, the old citadel's grey stones
            { float q = 1f - Mathf.InverseLerp(30f, 60f, Vector2.Distance(new Vector2(X, Y), new Vector2(QuarryX, QuarryY + 12f))); c = Color.Lerp(c, new Color(0.8f, 0.77f, 0.68f) * (0.92f + 0.12f * n2), q * 0.85f); }
            { float w = 1f - Mathf.InverseLerp(14f, 30f, Vector2.Distance(new Vector2(X, Y), new Vector2(25f, 1055f))); c = Color.Lerp(c, new Color(0.56f, 0.45f, 0.3f), w * 0.6f); }
            { float ci = 1f - Mathf.InverseLerp(30f, 50f, Vector2.Distance(new Vector2(X, Y), new Vector2(CitadelX, CitadelY))); c = Color.Lerp(c, new Color(0.56f, 0.53f, 0.46f) * (0.9f + 0.15f * n2), ci * 0.6f); }
            // the vineyards' earth
            if (X > 790f && X < 940f && Y > 150f && Y < 380f) c = Color.Lerp(c, new Color(0.5f, 0.4f, 0.27f), 0.7f);
            // the burnt ruins
            float burnt = 1f - Mathf.InverseLerp(40f, 95f, Vector2.Distance(new Vector2(X, Y), new Vector2(175f, 435f)));
            c = Color.Lerp(c, new Color(0.2f, 0.18f, 0.16f), burnt * 0.85f);
            // the river banks: damp and green
            float rb = RiverDist(X, Y);
            c = Color.Lerp(c, new Color(0.3f, 0.36f, 0.22f), 1f - Mathf.InverseLerp(2f, 14f, rb));
            // the beach
            float sea = X - CoastX(Y);
            c = Color.Lerp(c, new Color(0.78f, 0.72f, 0.56f), Mathf.InverseLerp(-60f, -20f, sea));
            // in the city: beaten earth between the houses
            float cd = CityDepth(X, Y);
            if (cd > -6f) c = Color.Lerp(c, new Color(0.6f, 0.53f, 0.42f) * (0.92f + 0.12f * n2), Mathf.InverseLerp(-6f, 4f, cd));
            // the Persians' camp: trampled
            float pc = 1f - Mathf.InverseLerp(95f, 135f, Vector2.Distance(new Vector2(X, Y), new Vector2(140f, 845f)));
            c = Color.Lerp(c, new Color(0.55f, 0.47f, 0.36f), pc * 0.7f);
            return c;
        }

        /// <summary>A plain's random number for a plan cell (the same every game).</summary>
        public static float Hash(float X, float Y, int seed)
        {
            uint h = (uint)(Mathf.RoundToInt(X * 7.1f) * 73856093) ^ (uint)(Mathf.RoundToInt(Y * 5.3f) * 19349663) ^ (uint)(seed * 83492791);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }
}
