using System;
using System.Collections.Generic;

namespace Gladiator.Arena
{
    /// <summary>
    /// Chapter I's land, worked out from the drawn map ("The road to Thebes"): every place, road and coast point below is
    /// in the drawing's own pixels, one pixel is four metres. Plain C# (no Unity), so it can be run and looked at on its
    /// own. Deterministic: every player's game makes the same land.
    ///
    /// Heights, north to south: Leonidas' terrace high in the pass, a steep way down, then the land opens: mountains to
    /// the west (80-150 m over the sea), rolling hills in the middle (20-60 m), a low coast with cliffs to the east, and
    /// the flat plain of Boeotia before Thebes.
    /// </summary>
    public static class Chapter1Gen
    {
        /// <summary>The grid: one height per pixel of the drawing, from pixel (PX0, PY0).</summary>
        public const int W = 1153, H = 705, PX0 = 8, PY0 = 68;
        /// <summary>Metres per pixel (and between two heights).</summary>
        public const float Cell = 4f;
        /// <summary>The pixel that stands at the world's origin (x east, z north).</summary>
        public const float OX = 588f, OY = 420f;

        public static float WorldX(float px) => (px - OX) * Cell;
        public static float WorldZ(float py) => (OY - py) * Cell;
        public static float PixelX(float x) => x / Cell + OX;
        public static float PixelY(float z) => OY - z / Cell;

        // ------------------------------------------------------------------ the drawing
        public class Place
        {
            public string Id, Name;
            public float X, Y, R;   // pixels
            public float Height;    // NaN: the land's own
            public bool Shown = true;
        }

        static Place P(string id, string name, float x, float y, float r, float h = float.NaN, bool shown = true) =>
            new Place { Id = id, Name = name, X = x, Y = y, R = r, Height = h, Shown = shown };

        public static readonly Place[] Places =
        {
            P("camp", "CAMPAMENTO DE LEONIDAS", 588, 168, 20, 74),
            P("sanctuary", "SANTUARIO DE ARTEMISA", 648, 286, 10, 36),
            P("ruins", "RUINAS DE LA FORTALEZA MICENICA", 236, 262, 17, 118),
            P("caves", "LAS CUEVAS", 222, 446, 7, 96),
            P("bandits", "CAMPAMENTO DE BANDIDOS", 262, 556, 14, 82),
            P("refugees", "CAMPO DE REFUGIADOS", 492, 486, 12, 33),
            P("village", "LA ALDEA", 672, 474, 17, 22),
            P("port", "EL PUERTO PESQUERO", 968, 222, 17, 2.4f),
            P("tower1", "LA TORRE VIGIA", 899, 486, 5, 27),
            P("tower2", "LA TORRE DEL ACANTILADO", 990, 416, 5, 30),
            P("gates", "LAS PUERTAS DE BEOCIA", 588, 616, 9, 12),
            P("thebes", "TEBAS", 588, 702, 46, 15),
            // lookouts: level ledges with a view (the mountain path), a flat hill top in the middle
            P("look1", "MIRADOR DEL ESTE", 351, 373, 3, float.NaN),
            P("look2", "MIRADOR DE LA CORNISA", 379, 436, 3, float.NaN),
            P("mesa1", "", 640, 372, 6, 66, false),
            // the Persians' camps beside the mountain road (levelled ground for a fire and three tents)
            P("pcamp1", "", 289, 246, 6, float.NaN, false),
            P("pcamp2", "", 319, 357, 6, float.NaN, false),
            P("pcamp3", "", 356, 537, 6, float.NaN, false),
            // more along the mountain road (the left way): two more of the Persians, two small ones of bandits (3 or 4 men each)
            P("pcamp4", "", 350, 452, 6, float.NaN, false),
            P("pcamp5", "", 480, 612, 6, float.NaN, false),
            P("bcamp1", "", 297, 302, 6, float.NaN, false),
            P("bcamp2", "", 425, 596, 6, float.NaN, false),
            // the small camps of the drawn plan: neutral mercenaries (black), more bandits (orange), more Persians (red)
            P("mcamp1", "", 738, 257, 6, float.NaN, false),
            P("mcamp2", "", 559, 369, 6, float.NaN, false),
            P("mcamp3", "", 916, 298, 6, float.NaN, false),
            P("mcamp4", "", 814, 428, 6, float.NaN, false),
            P("bcamp3", "", 735, 330, 6, float.NaN, false),
            P("bcamp4", "", 694, 378, 6, float.NaN, false),
            P("bcamp5", "", 431, 439, 6, float.NaN, false),
            P("bcamp6", "", 878, 505, 6, float.NaN, false),
            P("pcamp6", "", 848, 343, 6, float.NaN, false),
            P("pcamp7", "", 965, 402, 6, float.NaN, false),
            P("pcamp8", "", 786, 464, 6, float.NaN, false),
            // the messenger's camp before the gates of Boeotia (between the wall and the village), and the Persians' big camp (their naphtha)
            P("msgcamp", "", 628, 575, 5, float.NaN, false),
            P("pcampbig", "", 712, 428, 9, float.NaN, false),
            // the Persians' great camp: a stockade between the watchtowers and the wall, their naphtha in it
            P("pfort", "EL GRAN CAMPAMENTO PERSA", FortX, FortY, 13, float.NaN),
            P("mesa2", "", 505, 352, 6, 74, false),
            // the hunters' camp by the mountain road, under the pass; and the altar of Hermes where the old cave path began
            P("hunters", "CAMPAMENTO DE CAZADORES", HuntersX, HuntersY, 5, float.NaN),
            P("altar", "ALTAR DE HERMES", AltarX, AltarY, 2.5f, float.NaN),
            // the old silver mine at the foot of the western hills, by the wall: its galleries pass under it (a secret way over)
            P("mine", "LA MINA ABANDONADA", MineX, MineY, 4, float.NaN, false),
            // the smithy by the middle road (west of it, where the village's path leaves), and the philosopher's house above
            // the east lookout of the mountain road
            P("forge", "LA HERRERIA", ForgeX, ForgeY, 4, float.NaN),
            P("sage", "LA CASA DEL FILOSOFO", SageX, SageY, 3.5f, float.NaN),
            // the camps of the Greek allies who did not stay at the pass: the Phocians by the mountain path, the
            // Corinthians on the coast road, the Locrians in the south-east, near the wall
            P("focios", "CAMPAMENTO FOCIO", 426, 352, 4.5f, float.NaN),
            P("corintios", "CAMPAMENTO CORINTIO", 816, 236, 4.5f, float.NaN),
            P("locrios", "CAMPAMENTO LOCRIO", 718, 582, 4.5f, float.NaN),
        };
        public const float ForgeX = 571f, ForgeY = 474f, SageX = 356f, SageY = 366f;

        /// <summary>The Persians' great camp (pixels): between the watchtower, the cliff tower and the wall, by the river's grate.</summary>
        public const float FortX = 950f, FortY = 552f;

        /// <summary>The frontier wall of Boeotia (pixels): from the mountains in the west, through the gates, down to
        /// the sea. The gates' own towers close the gap between 584 and 592.</summary>
        public static readonly float[] WallPts = { 8,630, 120,629, 231,628, 330,629, 431,628, 500,622, 559,617, 584.3f,616, 591.7f,616, 609,617, 680,618, 738,619, 820,616, 889,614, 960,612, 1086,610 };
        /// <summary>The watchtowers on it: two west, two by the gates, two east.</summary>
        public static readonly float[] WallTowers = { 231,628, 431,628, 559,617, 609,617, 738,619, 1052,610 };
        /// <summary>Wolves about the land, two or three in a pack (pixels).</summary>
        /// <summary>Bears (one each) in the high woods of the west, boars (one or two) in the woods about the land (pixels).</summary>
        /// <summary>Where mercenaries and Persians fight it out (pixels): a skirmish that hurts nobody till a player steps in.</summary>
        public static readonly float[] Skirmishes = { 566,452, 790,300 };
        public static readonly float[] BearDens = { 165,345, 240,392, 150,520 };
        public static readonly float[] BoarSpots = { 420,282, 470,330, 625,468, 760,520, 545,598, 905,560, 330,462 };
        public static readonly float[] WolfPacks =
        {
            264,187, 326,200, 190,225, 404,237, 499,214, 681,209, 763,195, 852,197, 217,314, 263,354, 513,324, 814,282, 196,409,
            300,423, 513,436, 640,427, 752,476, 872,416, 284,471, 202,516, 700,519, 182,591, 493,560, 659,577, 874,553,
        };

        public class Road
        {
            public string Id;
            public bool Main;          // a road; else a footpath (the dotted short cuts)
            public float[] Pts;        // x, y, x, y... pixels
            public float Blend = 8f;   // how far its cut reaches into the slope (pixels)
            public bool Hidden;        // no path at all: only the trees keep out of its way (the blood trail to the cave)
        }

        public static readonly Road[] Roads =
        {
            // the way down from the pass and the hills' road to the gates of Boeotia
            new Road { Id = "center", Main = true, Blend = 8f, Pts = new float[] { 588,168, 588,190, 587,206, 590,224, 583,240, 572,254, 561,270, 560,282, 573,302, 579,330, 577,360, 579,385, 580,410, 592,433, 584,446, 573,458, 582,474, 593,490, 584,505, 575,520, 584,534, 593,548, 590,566, 587,582, 588,600, 588,616 } },
            new Road { Id = "thebes", Main = true, Blend = 10f, Pts = new float[] { 588,616, 586,632, 588,648, 588,660 } },
            // the mountain path: from the foot of the pass up to the ruins' road, along the ledges and down to the gates
            new Road { Id = "westlink", Main = true, Blend = 7f, Pts = new float[] { 572,254, 558,252, 543,252, 520,258, 500,267, 480,276, 460,287, 433,313, 420,330, 410,347, 402,364, 396,380, 395,396, 396,408 } },
            new Road { Id = "west", Main = true, Blend = 6f, Pts = new float[] { 236,250, 253,212, 268,221, 287,231, 303,241, 318,252, 330,264, 340,278, 327,286, 317,295, 308,308, 302,322, 301,332, 316,342, 334,354, 343,366, 347,378, 338,388, 333,398, 347,406, 363,414, 370,427, 373,441, 366,453, 357,464, 340,477, 323,492, 330,503, 341,514, 356,523, 370,534, 374,543, 378,552, 396,563, 414,574, 434,581, 454,586, 470,592, 487,598, 504,603, 522,605, 545,604, 566,602, 588,600 } },
            // the coast road: the pass to the port, and from the port south along the shore plain
            new Road { Id = "eastlink", Main = true, Blend = 9f, Pts = new float[] { 590,224, 606,232, 626,240, 650,246, 680,247, 712,243, 744,240, 776,243, 808,248, 836,252, 862,253, 876,246, 885,234, 898,223, 916,211, 934,206, 952,212, 964,220 } },
            new Road { Id = "east", Main = true, Blend = 9f, Pts = new float[] { 964,226, 958,243, 942,259, 930,270, 917,281, 903,293, 891,305, 882,325, 876,342, 868,358, 852,371, 836,384, 819,398, 806,412, 799,421, 797,431, 803,444, 812,457, 814,470, 811,484, 810,497, 814,510, 815,523, 808,535, 797,546, 779,557, 760,566, 746,579, 732,593, 715,601, 697,607, 680,610, 662,611, 640,608, 615,603, 588,600 } },
            // the footpaths
            new Road { Id = "ruinsway", Blend = 4f, Pts = new float[] { 236,250, 236,255 } },
            new Road { Id = "cut1", Blend = 5f, Pts = new float[] { 350,378, 362,379, 375,382, 388,381, 396,384 } },
            new Road { Id = "cut2", Blend = 5f, Pts = new float[] { 373,448, 388,450, 400,449, 411,441, 415,428, 408,416, 396,408 } },
            new Road { Id = "cut2b", Blend = 6f, Pts = new float[] { 411,441, 430,452, 450,464, 470,476, 492,486 } },
            new Road { Id = "caveway", Hidden = true, Pts = new float[] { AltarX,AltarY, 305,494, 288,492, 270,488, 254,480, 240,467, 230,456, 222,448 } },
            new Road { Id = "banditway", Blend = 5f, Pts = new float[] { 341,514, 325,522, 308,530, 292,540, 276,549, 262,556 } },
            new Road { Id = "sanctway", Blend = 6f, Pts = new float[] { 565,290, 585,296, 605,297, 625,294, 648,292.5f } },
            new Road { Id = "cut3", Blend = 6f, Pts = new float[] { 648,292.5f, 668,291, 685,294, 702,303, 720,311, 742,318, 766,327, 780,337, 793,348, 815,358, 840,364, 868,358 } },
            new Road { Id = "cut4", Blend = 6f, Pts = new float[] { 579,385, 604,384, 630,378, 655,372, 682,368, 708,368, 731,372, 750,379, 774,390, 794,392, 813,393, 825,393 } },
            new Road { Id = "villageway", Blend = 7f, Pts = new float[] { 593,490, 610,490, 628,487, 648,480, 672,474, 695,474, 720,474, 740,484, 759,492, 780,487, 799,483, 811,484 } },
            new Road { Id = "village2", Blend = 7f, Pts = new float[] { 672,474, 668,492, 662,508, 666,520 } },
            new Road { Id = "refway", Blend = 6f, Pts = new float[] { 492,486, 510,492, 530,498, 545,505, 560,514, 575,520 } },
            new Road { Id = "refway2", Blend = 6f, Pts = new float[] { 492,486, 506,510, 522,532, 543,552, 560,565, 577,577, 587,582 } },
            new Road { Id = "towerway", Blend = 7f, Pts = new float[] { 812,470, 840,474, 868,480, 897,491, 925,472, 950,446, 972,428, 986,419 } },
            // from the watchtower down to the great camp's gate, and from its back gate to the river's grate
            new Road { Id = "fortway", Blend = 6f, Pts = new float[] { 897,491, 908,505, 920,519, 930,531, 936,538 } },
            new Road { Id = "fortback", Blend = 5f, Pts = new float[] { 932,567, 920,580, 908,594, 898,606 } },
            // to the smithy and to the philosopher's house
            new Road { Id = "forgeway", Blend = 4f, Pts = new float[] { 574.5f,473, 577,471.2f, 579.4f,469.3f } },
            new Road { Id = "sageway", Blend = 4f, Pts = new float[] { 353,367, 349,368.4f, 345,369.5f } },
        };

        // the land's heights (x, y, metres)
        static readonly float[] Control =
        {
            // the north: the mountains of the pass
            60,80,150, 110,110,165, 190,75,190, 260,85,170, 320,110,140, 380,90,130, 430,120,128, 455,170,122, 470,215,92, 500,90,140, 540,75,150, 588,90,148,
            640,75,150, 690,95,140, 730,130,118, 712,185,96, 690,215,62, 540,160,110, 640,160,108, 780,90,90, 800,160,52, 850,110,44, 900,90,40, 950,120,30, 1010,110,24, 1060,110,18,
            // the way down
            588,206,66, 587,232,50, 572,254,36, 561,275,27, 576,310,24, 620,240,42, 660,250,40, 500,262,52, 455,292,60,
            // the west: the mountain path's shelf and the high ground behind it
            40,200,165, 40,350,160, 40,500,135, 40,640,105, 40,750,90, 120,190,160, 110,300,155, 100,420,152, 120,520,128, 180,160,150, 200,320,142, 180,400,150, 250,340,138, 290,390,126, 275,430,112,
            253,212,116, 318,252,112, 300,325,114, 347,378,108, 373,441,98, 323,492,88, 340,514,74, 378,552,52, 420,576,32, 470,599,20, 522,622,14,
            400,250,88, 385,300,84, 420,350,70, 400,400,70, 430,430,52, 440,480,44, 420,520,44,
            180,600,108, 260,620,96, 330,620,66, 380,650,42, 180,700,96, 280,720,70, 360,740,44, 430,700,20,
            // the middle: the hills
            480,320,48, 520,300,34, 540,340,32, 500,400,36, 540,430,26, 600,350,30, 620,330,30, 680,310,34, 640,400,34, 700,350,34, 720,400,30, 660,440,28, 740,450,26, 580,410,27, 590,450,25, 575,520,20, 590,560,14,
            500,550,24, 540,580,16, 640,520,22, 700,540,18, 640,580,14, 740,300,30, 790,300,26, 760,360,24, 780,420,20,
            // the east: the shore plain and its cliffs
            850,250,16, 900,223,9, 940,205,5, 930,270,7, 890,305,9, 870,358,11, 806,412,16, 812,457,14, 815,523,10, 760,566,10, 697,612,10, 850,420,16, 880,460,18, 940,360,14, 1000,330,15, 1040,400,22, 960,440,20, 1080,480,24, 930,540,12, 1030,560,17,
            1050,610,22, 980,600,12, 900,600,8, 970,650,5, 990,690,14, 930,700,10, 940,750,12, 1010,300,14, 990,180,7, 1030,160,12,
            // the plain of Boeotia
            588,616,12, 588,660,14, 500,660,15, 450,640,16, 680,660,12, 760,640,9, 820,620,8, 860,680,8, 760,740,12, 590,755,15, 480,755,18, 840,750,11,
        };

        // rounded hills on top (x, y, radius, metres)
        static readonly float[] Hills =
        {
            486,330,24,20, 505,352,22,24, 540,352,16,12, 520,410,22,16, 455,380,20,14, 640,372,24,22, 620,420,18,10, 690,330,22,18, 720,376,20,14, 700,428,20,12, 745,430,18,9,
            470,540,20,12, 545,470,14,8, 640,545,20,10, 700,515,18,8, 760,330,24,14, 740,270,22,12, 805,200,24,14, 620,320,14,8, 780,520,18,5, 720,650,26,6, 850,640,24,5, 930,470,26,6, 470,680,22,5,
        };

        // the shore: for each line of the drawing, where the land ends (y, x)
        static readonly float[] Coast =
        {
            60,1150, 95,1118, 112,1086, 130,1062, 150,1046, 168,1036, 185,1020, 200,1004, 212,992, 224,988, 238,988, 250,992, 262,1002, 284,1008, 300,1016, 322,1022, 336,1036, 350,1050, 366,1054, 384,1050, 400,1046, 415,1050, 432,1074, 446,1086, 462,1090, 481,1094, 494,1106, 506,1108,
            518,1080, 531,1058, 545,1040, 556,1032, 570,1046, 582,1058, 596,1072, 610,1078, 624,1060, 636,1040, 645,1006, 653,982, 664,976, 676,994, 689,1000, 697,950, 710,944, 728,956, 748,962, 765,938, 790,930,
        };
        // beaches: between these lines the land comes down to the water, elsewhere it ends in a cliff
        static readonly float[] Beach = { 190, 268, 638, 668, 722, 742, 150, 168 };

        public class Stream { public float[] Pts; public float[] Level; public List<float[]> Line; public bool Upper; } // Upper: the river above the falls (cut after them)
        // from the mountains to the sea, through the side valleys
        public static readonly Stream[] Streams =
        {
            new Stream { Pts = new float[] { FallsX,FallsY, 404,317, 418,323, 432,330, 458,346, 474,366, 500,380, 530,390, 556,388, 585,372, 606,350, 640,340, 668,346, 704,352, 740,348, 772,342, 806,330, 840,322, 870,318, 900,322, 930,318, 960,308, 990,300, 1030,296 } },
            new Stream { Pts = new float[] { 388,470, 404,488, 424,506, 446,516, 470,522, 500,524, 528,528, 556,536, 590,536, 620,534, 652,540, 690,556, 724,556, 760,546, 800,560, 840,580, 880,604, 920,630, 950,648, 980,660, 1010,664 } },
            // the river above the falls: out of the mountains past the western edge, down its valley to the lip of the fall
            new Stream { Upper = true, Pts = new float[] { 9,278, 40,280, 70,283, 100,286, 130,289, 160,293, 190,299, 215,304, 240,301, 262,293, 282,282, 300,279, 318,282, 336,290, 352,298, 366,303, 378,308, FallsX + FallsUX0 * LipPx, FallsY + FallsUY0 * LipPx } },
        };

        /// <summary>The waterfall the north stream is born from: the pool at its foot (pixels), how far the water falls (metres).
        /// The cliff stands behind it, up the stream (to the west-north-west), a horseshoe of rock round the pool.</summary>
        public const float FallsX = 392f, FallsY = 313f, FallsDrop = 17f;
        /// <summary>The way up the stream from the pool, as drawn (before it is normalised), and how far up it the lip is (pixels).</summary>
        const float FallsUX0 = -0.95f, FallsUY0 = -0.31f, LipPx = 2.875f;
        /// <summary>The grotto behind the fall: its floor (set when the land is made).</summary>
        public static float GrottoFloor;
        public static float FallsUX = -0.95f, FallsUY = -0.31f;
        /// <summary>The pool's water level (set when the stream is cut).</summary>
        public static float FallsLevel;

        /// <summary>Crags: clusters of grey rock (x, y, radius in pixels, height of the biggest in metres, how many).</summary>
        public static readonly float[] Crags =
        {
            // round Leonidas' terrace
            558,150,10,46,9, 548,172,9,40,8, 560,196,8,30,7, 618,150,10,46,9, 628,172,9,40,8, 616,196,8,30,7, 588,138,14,52,10, 534,130,16,50,9, 644,130,16,50,9, 512,170,14,40,7, 664,176,14,38,7, 570,212,5,16,4, 606,214,5,16,4,
            // the north-west
            190,78,22,60,12, 140,108,20,55,10, 250,96,20,52,9, 90,140,20,50,8, 310,130,18,40,7, 180,170,18,40,8, 120,220,18,44,8, 380,130,16,38,6, 430,140,16,40,7,
            // the ruins and the ledges of the mountain path
            200,290,14,34,8, 270,300,14,30,7, 190,240,14,36,8, 352,250,12,44,8, 358,305,12,40,8, 330,310,8,26,5, 285,350,12,28,6, 240,330,16,34,7,
            // the cave's hill
            196,424,14,46,12, 222,414,14,52,12, 250,424,14,44,11, 176,446,12,40,9, 266,444,10,30,7, 206,400,18,56,10, 250,396,16,44,8,
            // the bandits' spur
            240,586,12,24,7, 280,588,12,24,7, 300,570,10,20,5, 232,566,8,22,5, 320,600,12,22,5, 200,620,16,26,6, 150,560,16,34,7, 120,460,18,42,8, 80,600,18,36,6,
            // loose rocks in the plain and along the shore
            905,622,9,12,5, 828,692,9,10,5, 750,626,7,8,4, 930,686,10,12,5, 940,652,8,10,4, 1010,344,6,12,4, 1042,452,7,14,4, 1050,590,10,18,6, 1020,630,9,16,5, 985,684,9,14,5, 872,150,9,10,4, 930,150,8,9,4, 980,130,8,10,4,
            // the stacks in the sea
            1072,352,4,14,3, 1082,384,4,12,3, 1086,420,4,14,3, 1112,470,5,12,3, 1126,504,5,14,4, 1096,528,4,12,3, 1084,556,5,14,3, 1100,620,6,20,5, 1094,650,6,18,4, 1060,664,5,12,3, 1030,700,6,14,4, 1016,724,5,12,3, 980,748,6,14,4, 1010,756,5,10,3,
        };

        // ------------------------------------------------------------------ the result
        public class Land
        {
            public float[] Height = new float[W * H];
            /// <summary>Distance to the nearest road / footpath, in metres (capped).</summary>
            public float[] RoadDist = new float[W * H], TrailDist = new float[W * H], StreamDist = new float[W * H];
            /// <summary>Distance to the hidden ways (no path on the ground: the trees only keep out of them).</summary>
            public float[] HiddenDist = new float[W * H];
            public byte[] Rgb;             // the land's colours, two per cell each way
            public int TW, TH;
            public List<Tree> Trees = new List<Tree>();
            public List<Rock> Rocks = new List<Rock>();

            public float At(float px, float py)
            {
                float fx = Clamp(px - PX0, 0f, W - 1.001f), fy = Clamp(py - PY0, 0f, H - 1.001f);
                int i = (int)fx, j = (int)fy; float u = fx - i, v = fy - j;
                int k = j * W + i;
                // the triangle the ground mesh has there (its diagonal runs from (i,j) to (i+1,j+1))
                float a = Height[k], b = Height[k + 1], c = Height[k + W], d = Height[k + W + 1];
                return u >= v ? a + (b - a) * u + (d - b) * v : a + (d - c) * u + (c - a) * v;
            }
            public float AtWorld(float x, float z) => At(PixelX(x), PixelY(z));
            public float Slope(float px, float py)
            {
                float dx = (At(px + 1f, py) - At(px - 1f, py)) / (2f * Cell), dy = (At(px, py + 1f) - At(px, py - 1f)) / (2f * Cell);
                return (float)Math.Sqrt(dx * dx + dy * dy);
            }
            public float Sample(float[] f, float px, float py)
            {
                int i = (int)Clamp(px - PX0 + 0.5f, 0, W - 1), j = (int)Clamp(py - PY0 + 0.5f, 0, H - 1);
                return f[j * W + i];
            }
        }

        public struct Tree { public byte Kind; public float X, Z, Y, Size, Yaw; } // 0 pine, 1 oak, 2 olive, 3 bush, 4 cypress
        public struct Rock { public float X, Z, Y, R, Tall, Yaw; public int Seed; }

        // ------------------------------------------------------------------ small maths
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp(t, 0f, 1f);
        public static float Smooth(float a, float b, float v) { float t = Clamp((v - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }
        static float Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + s * 974711);
                h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }
        public static float Noise(float x, float y, int seed)
        {
            int i = (int)Math.Floor(x), j = (int)Math.Floor(y); float u = x - i, v = y - j;
            u = u * u * (3f - 2f * u); v = v * v * (3f - 2f * v);
            float a = Hash(i, j, seed), b = Hash(i + 1, j, seed), c = Hash(i, j + 1, seed), d = Hash(i + 1, j + 1, seed);
            return (a + (b - a) * u) * (1f - v) + (c + (d - c) * u) * v;
        }
        internal static float Fbm(float x, float y, int seed, int oct) { float s = 0f, a = 0.5f, t = 0f; for (int k = 0; k < oct; k++) { s += a * Noise(x, y, seed + k); t += a; a *= 0.5f; x *= 2.03f; y *= 2.03f; } return s / t; }
        internal static float Ridge(float x, float y, int seed) { float n = 1f - Math.Abs(Noise(x, y, seed) * 2f - 1f); float m = 1f - Math.Abs(Noise(x * 2.1f, y * 2.1f, seed + 9) * 2f - 1f); return n * 0.7f + m * 0.3f; }

        public static float CoastX(float py)
        {
            for (int k = 0; k + 3 < Coast.Length; k += 2)
                if (py <= Coast[k + 2]) { float t = Clamp((py - Coast[k]) / (Coast[k + 2] - Coast[k]), 0f, 1f); return Coast[k + 1] + (Coast[k + 3] - Coast[k + 1]) * t; }
            return Coast[Coast.Length - 1];
        }
        static float BeachAt(float py)
        {
            float b = 0f;
            for (int k = 0; k < Beach.Length; k += 2) b = Math.Max(b, Smooth(Beach[k] - 8f, Beach[k] + 4f, py) * (1f - Smooth(Beach[k + 1] - 4f, Beach[k + 1] + 8f, py)));
            return b;
        }

        /// <summary>How wild the ground is: 1 the mountains, 0.35 the hills, 0.1 the plain and the shore.</summary>
        public static float Wild(float px, float py)
        {
            float west = 1f - Smooth(330f, 470f, px + Math.Max(0f, py - 480f) * 0.75f);
            float north = (1f - Smooth(190f, 240f, py)) * (1f - Smooth(690f, 800f, px)) * 0.85f;
            float hills = 0.32f * Smooth(240f, 300f, py) * (1f - Smooth(540f, 610f, py)) * (1f - Smooth(760f, 830f, px));
            return Math.Max(0.1f, Math.Max(west, Math.Max(north, hills)));
        }

        /// <summary>A smooth line through the points (Catmull-Rom), about a point per pixel: x, y.</summary>
        /// <summary>The same smooth line as <see cref="Line"/>, each point with the drawn point it is nearest (its index).</summary>
        public static List<(float x, float y, int i)> LineIdx(float[] p)
        {
            var o = new List<(float, float, int)>();
            var l = Line(p);
            int n = p.Length / 2, at = 0;
            for (int k = 0; k < n - 1; k++)
            {
                float len = (float)Math.Sqrt(Sq(p[(k + 1) * 2] - p[k * 2]) + Sq(p[(k + 1) * 2 + 1] - p[k * 2 + 1]));
                int s = Math.Max(1, (int)Math.Ceiling(len));
                for (int j = 0; j < s && at < l.Count; j++, at++) o.Add((l[at][0], l[at][1], j < s * 0.5f ? k : k + 1));
            }
            if (at < l.Count) o.Add((l[at][0], l[at][1], n - 1));
            return o;
        }

        public static List<float[]> Line(float[] p)
        {
            var o = new List<float[]>();
            int n = p.Length / 2;
            for (int k = 0; k < n - 1; k++)
            {
                int a = Math.Max(0, k - 1), b = k, c = k + 1, d = Math.Min(n - 1, k + 2);
                float len = (float)Math.Sqrt(Sq(p[c * 2] - p[b * 2]) + Sq(p[c * 2 + 1] - p[b * 2 + 1]));
                int s = Math.Max(1, (int)Math.Ceiling(len));
                for (int i = 0; i < s; i++)
                {
                    float t = i / (float)s, t2 = t * t, t3 = t2 * t;
                    float Cr(int q) => 0.5f * (2f * p[b * 2 + q] + (p[c * 2 + q] - p[a * 2 + q]) * t + (2f * p[a * 2 + q] - 5f * p[b * 2 + q] + 4f * p[c * 2 + q] - p[d * 2 + q]) * t2 + (3f * p[b * 2 + q] - p[a * 2 + q] - 3f * p[c * 2 + q] + p[d * 2 + q]) * t3);
                    o.Add(new[] { Cr(0), Cr(1) });
                }
            }
            o.Add(new[] { p[(n - 1) * 2], p[(n - 1) * 2 + 1] });
            return o;
        }
        static float Sq(float v) => v * v;

        /// <summary>How far a point is from the frontier wall (pixels).</summary>
        public static float WallDist(float px, float py)
        {
            float best = 1e9f;
            for (int k = 2; k < WallPts.Length; k += 2)
            {
                float ax = WallPts[k - 2], ay = WallPts[k - 1], bx = WallPts[k], by = WallPts[k + 1], dx = bx - ax, dy = by - ay;
                float t = Math.Max(0f, Math.Min(1f, ((px - ax) * dx + (py - ay) * dy) / Math.Max(1e-4f, dx * dx + dy * dy)));
                best = Math.Min(best, (float)Math.Sqrt(Sq(px - ax - dx * t) + Sq(py - ay - dy * t)));
            }
            return best;
        }

        // ------------------------------------------------------------------ the land
        public static Land Make()
        {
            var L = new Land();
            var h = L.Height;
            // the broad shape, on a coarse grid
            const int C = 8;
            int cw = W / C + 3, ch = H / C + 3;
            var coarse = new float[cw * ch];
            for (int j = 0; j < ch; j++)
                for (int i = 0; i < cw; i++)
                {
                    float px = PX0 + (i - 1) * C, py = PY0 + (j - 1) * C, sw = 0f, sh = 0f;
                    for (int k = 0; k < Control.Length; k += 3)
                    {
                        float d2 = Sq(px - Control[k]) + Sq(py - Control[k + 1]);
                        float w = (float)Math.Exp(-d2 / (2f * 26f * 26f)) + 0.004f * (float)Math.Exp(-d2 / (2f * 80f * 80f)) + 1e-7f;
                        sw += w; sh += w * Control[k + 2];
                    }
                    coarse[j * cw + i] = sh / sw;
                }
            for (int pass = 0; pass < 2; pass++)
            {
                var o = (float[])coarse.Clone();
                for (int j = 1; j < ch - 1; j++)
                    for (int i = 1; i < cw - 1; i++)
                    {
                        int k = j * cw + i;
                        coarse[k] = o[k] * 0.4f + (o[k - 1] + o[k + 1] + o[k - cw] + o[k + cw]) * 0.15f;
                    }
            }
            System.Threading.Tasks.Parallel.For(0, H, j =>
            {
                float py = PY0 + j;
                float coast = CoastX(py), beach = BeachAt(py);
                for (int i = 0; i < W; i++)
                {
                    float px = PX0 + i;
                    float fx = i / (float)C + 1f, fy = j / (float)C + 1f; int a = (int)fx, b = (int)fy; float u = fx - a, v = fy - b;
                    float y = (coarse[b * cw + a] * (1f - u) + coarse[b * cw + a + 1] * u) * (1f - v) + (coarse[(b + 1) * cw + a] * (1f - u) + coarse[(b + 1) * cw + a + 1] * u) * v;
                    for (int k = 0; k < Hills.Length; k += 4) { float d2 = Sq(px - Hills[k]) + Sq(py - Hills[k + 1]); float r = Hills[k + 2]; if (d2 < r * r * 9f) y += Hills[k + 3] * 1.75f * (float)Math.Exp(-d2 / (2f * r * r * 0.33f)); }
                    float wild = Wild(px, py);
                    // turned and bent, so nothing lines up with the grid
                    float wx = px * 0.83f + py * 0.56f + (Fbm(px / 33f, py / 33f, 91, 2) - 0.5f) * 34f, wy = py * 0.83f - px * 0.56f + (Fbm(px / 33f, py / 33f, 97, 2) - 0.5f) * 34f;
                    y += (Ridge(wx / 74f, wy / 74f, 11) - 0.5f) * 62f * wild * wild;
                    y += (Ridge(wy / 27f, wx / 27f, 19) - 0.5f) * 15f * wild * wild;
                    y += (Fbm(wx / 24f, wy / 24f, 31, 2) - 0.5f) * (6f + 12f * wild);
                    y += (Noise(wx / 6f, wy / 6f, 47) - 0.5f) * (0.8f + 2.2f * wild);
                    // the edges of the map: the land rises (the sea closes the east)
                    float rim = Math.Max(1f - Smooth(8f, 46f, px - PX0), Math.Max(1f - Smooth(4f, 34f, py - PY0), 0.75f * (1f - Smooth(2f, 26f, PY0 + H - 1 - py)) * (1f - Smooth(840f, 930f, px))));
                    y += rim * (46f + 44f * Ridge(px / 30f, py / 30f, 71));
                    y = Math.Max(y, 2.2f + 1.6f * Noise(px / 14f, py / 14f, 5));
                    // the shore
                    float jag = ((Noise(px / 11f, py / 7f, 83) - 0.5f) * 13f + (Noise(px / 4f, py / 3f, 89) - 0.5f) * 5f) * (1f - beach * 0.75f);
                    float inl = coast + jag - px;
                    float wide = Lerp(3.2f, 24f, beach);
                    float t = Smooth(-wide * 0.35f, wide, inl);
                    y = Lerp(-7f, y, t);
                    h[j * W + i] = y;
                }
            });

            for (int k = 0; k < L.RoadDist.Length; k++) { L.RoadDist[k] = 400f; L.TrailDist[k] = 400f; L.StreamDist[k] = 400f; L.HiddenDist[k] = 400f; }

            // the streams: their valleys first, their beds
            foreach (var s in Streams) if (!s.Upper) CutStream(L, s);
            Falls(L);
            // the river above the falls: down its valley to the lip (the cliff and the pool below left as the falls made them)
            foreach (var s in Streams) if (s.Upper) CutStream(L, s, k => { float px = PX0 + k % W, py = PY0 + k / W, dx = px - FallsX, dy = py - FallsY; return dx * dx + dy * dy < 30f * 30f && dx * FallsUX + dy * FallsUY < 2.5f; });
            Grotto(L);
            // the level places
            foreach (var p in Places) Flatten(L, p);
            // the caves' mountain over them
            Mountain(L);
            // the roads, in order (each one meets the ones before it at their height)
            foreach (var r in Roads) CutRoad(L, r);
            // the fords and the beds again where a road filled them
            foreach (var s in Streams) Ford(L, s);
            // the camps level again where a road's cut reached into them (their tents stand on flat ground)
            foreach (var p in Places) if (p.Id.StartsWith("pcamp") || p.Id.StartsWith("bcamp") || p.Id.StartsWith("mcamp") || p.Id == "msgcamp" || p.Id == "hunters" || p.Id == "altar") Flatten(L, p);
            Plant(L);
            FallsRocks(L);
            Paint(L);
            return L;
        }

        /// <summary>The waterfall: a horseshoe of cliff round the pool at the head of the north stream, the lip above it.</summary>
        static void Falls(Land L)
        {
            var s = Streams[0];
            float b = s.Level[0];
            FallsLevel = b;
            float ux = FallsUX, uy = FallsUY, n = (float)Math.Sqrt(ux * ux + uy * uy); ux /= n; uy /= n; FallsUX = ux; FallsUY = uy;
            float top = b + FallsDrop;
            for (int j = -26; j <= 26; j++)
                for (int i = -26; i <= 26; i++)
                {
                    float px = FallsX + i, py = FallsY + j;
                    int gi = (int)(px - PX0), gj = (int)(py - PY0);
                    if (gi < 0 || gj < 0 || gi >= W || gj >= H) continue;
                    int k = gj * W + gi;
                    float along = i * ux + j * uy, across = Math.Abs(-i * uy + j * ux), d = (float)Math.Sqrt(i * i + j * j);
                    float y = L.Height[k];
                    // the pool, round and a little deep
                    if (d < 2.1f) { L.Height[k] = Math.Min(y, b - 1.6f + 1.9f * Smooth(1.0f, 2.1f, d)); continue; } // (its rim over the water, but where the stream runs out)
                    // behind the pool: the cliff and the high ground it falls from (a notch where the water comes over)
                    float back = Smooth(1.7f, 2.6f, along) * (1f - Smooth(18f, 26f, d));
                    // the sides: the horseshoe reaching round the pool
                    float side = Smooth(4.2f, 6.2f, across) * Smooth(-9f, -2f, along) * (1f - Smooth(10f, 16f, d));
                    float rise = Math.Max(back, side * 0.8f);
                    if (rise <= 0f) continue;
                    float lip = top + (Noise(px / 3f, py / 3f, 211) - 0.5f) * 2.5f;
                    if (across < 2.2f && along > 1f) lip = top - 0.6f + Math.Max(0f, along - 3f) * 0.5f; // the notch, rising gently upstream
                    float want = Lerp(b + 0.6f, lip, rise);
                    L.Height[k] = Math.Max(y, want);
                }
        }

        /// <summary>The grotto behind the fall: a ledge from the pool round behind the falling water, and a floor some metres
        /// into the cliff (the rock over it is built by the places).</summary>
        static void Grotto(Land L)
        {
            float F = FallsLevel + 0.3f;
            GrottoFloor = F;
            for (int j = -8; j <= 8; j++)
                for (int i = -8; i <= 8; i++)
                {
                    int gi = (int)(FallsX + i - PX0), gj = (int)(FallsY + j - PY0);
                    if (gi < 0 || gj < 0 || gi >= W || gj >= H) continue;
                    float along = i * FallsUX + j * FallsUY, across = Math.Abs(-i * FallsUY + j * FallsUX);
                    if (across > 1.6f || along < 1.5f || along > 4.8f) continue;
                    int k = gj * W + gi;
                    L.Height[k] = Math.Min(L.Height[k], along < 2.85f ? F : F - 0.5f);
                }
        }

        /// <summary>Rocks along the cliff either side of the fall (none in the water's way).</summary>
        static void FallsRocks(Land L)
        {
            var rng = new Random(77);
            float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);
            float ux = FallsUX, uy = FallsUY;
            float baseAng = (float)Math.Atan2(uy, ux);
            for (int q = 0; q < 26; q++)
            {
                float ang = baseAng + R(-2.1f, 2.1f);
                if (Math.Abs(ang - baseAng) < 0.42f) continue; // the fall
                float rad = R(3.2f, 5.6f);
                float px = FallsX + (float)Math.Cos(ang) * rad, py = FallsY + (float)Math.Sin(ang) * rad;
                float t = FallsDrop * R(0.55f, 1.05f) * (1f - 0.4f * Math.Abs(ang - baseAng) / 2.1f), w = R(3.5f, 6f);
                if (rad * Cell * Math.Abs(Math.Sin(ang - baseAng)) - w < 7.5f && Math.Cos(ang - baseAng) > 0f) continue; // none before the broad sheet of the fall
                L.Rocks.Add(new Rock { X = WorldX(px), Z = WorldZ(py), Y = FallsLevel - 1f, R = w, Tall = t + 1f, Yaw = R(0f, 360f), Seed = rng.Next() });
            }
            // two big ones framing the lip
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                float px = FallsX + FallsUX * 3.2f - FallsUY * 4.6f * sgn, py = FallsY + FallsUY * 3.2f + FallsUX * 4.6f * sgn; // (out past the sheet's edges)
                L.Rocks.Add(new Rock { X = WorldX(px), Z = WorldZ(py), Y = FallsLevel - 1f, R = 5.5f, Tall = FallsDrop + 3f, Yaw = R(0f, 360f), Seed = rng.Next() });
            }
        }

        /// <summary>Where the cave opens, at the foot of its mountain (pixels).</summary>
        public const float CaveMouthX = 222f, CaveMouthY = 441f;
        /// <summary>The hunters' camp and the altar of Hermes (pixels).</summary>
        public const float HuntersX = 532f, HuntersY = 270f, AltarX = 316f, AltarY = 490f;
        public const float MineX = 170f, MineY = 600f;

        /// <summary>The caves' mountain: all of it rises over the caves, the mouth at its foot in the middle of the south side.</summary>
        static void Mountain(Land L)
        {
            const float cx = 222f, cy = 410f, rad = 48f, tall = 100f;
            System.Threading.Tasks.Parallel.For(0, H, j =>
            {
                float py = PY0 + j;
                for (int i = 0; i < W; i++)
                {
                    float px = PX0 + i;
                    float d = (float)Math.Sqrt(Sq(px - cx) + Sq(py - cy)) / rad;
                    if (d >= 1f) continue;
                    float bump = (float)Math.Pow(1f - d, 1.5f) * (0.75f + 0.5f * Ridge(px / 22f, py / 22f, 133));
                    float front = Smooth(1.5f, 9f, (float)Math.Sqrt(Sq(px - CaveMouthX) + Sq(py - CaveMouthY)));
                    L.Height[j * W + i] += tall * bump * front;
                }
            });
        }

        static void Splat(List<float[]> line, float reach, Action<int, float, int> cell)
        {
            // nearest sample of the line for every grid cell within reach
            var best = new Dictionary<int, float>(); var who = new Dictionary<int, int>();
            int r = (int)Math.Ceiling(reach);
            for (int n = 0; n < line.Count; n++)
            {
                int ci = (int)Math.Round(line[n][0] - PX0), cj = (int)Math.Round(line[n][1] - PY0);
                for (int j = Math.Max(0, cj - r); j <= Math.Min(H - 1, cj + r); j++)
                    for (int i = Math.Max(0, ci - r); i <= Math.Min(W - 1, ci + r); i++)
                    {
                        float d = (float)Math.Sqrt(Sq(PX0 + i - line[n][0]) + Sq(PY0 + j - line[n][1]));
                        if (d > reach) continue;
                        int k = j * W + i;
                        if (!best.TryGetValue(k, out float b) || d < b) { best[k] = d; who[k] = n; }
                    }
            }
            foreach (var kv in best) cell(kv.Key, kv.Value, who[kv.Key]);
        }

        static void Flatten(Land L, Place p)
        {
            float y = float.IsNaN(p.Height) ? L.At(p.X, p.Y) : p.Height;
            p.Height = y;
            float rx = p.R, ry = p.Id == "thebes" ? p.R * 0.62f : p.R, reach = p.Id == "thebes" ? 26f : Math.Max(7f, p.R * 0.7f);
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    float dx = PX0 + i - p.X, dy = PY0 + j - p.Y;
                    float e = (float)Math.Sqrt(dx * dx + dy * dy * (rx / ry) * (rx / ry)) - rx;
                    if (e > reach) continue;
                    int k = j * W + i;
                    if (L.Height[k] < 0f && p.Id == "port") continue;
                    L.Height[k] = Lerp(y, L.Height[k], Smooth(0f, reach, e));
                }
        }

        static void CutRoad(Land L, Road r)
        {
            var line = Line(r.Pts);
            if (r.Hidden) { Splat(line, 6f, (k, d, who) => { if (d * Cell < L.HiddenDist[k]) L.HiddenDist[k] = d * Cell; }); return; }
            int n = line.Count;
            var y = new float[n];
            for (int i = 0; i < n; i++) y[i] = Math.Max(1.6f, L.At(line[i][0], line[i][1]));
            float first = y[0], last = y[n - 1];
            // smooth the profile, then no slope steeper than a man can run up
            for (int pass = 0; pass < (r.Main ? 60 : 25); pass++)
            {
                var o = (float[])y.Clone();
                for (int i = 1; i < n - 1; i++) y[i] = (o[i - 1] + 2f * o[i] + o[i + 1]) * 0.25f;
            }
            float most = (r.Main ? 0.21f : 0.3f);
            for (int pass = 0; pass < 12; pass++)
            {
                y[0] = first; y[n - 1] = last;
                for (int i = 1; i < n; i++) { float m = most * Cell * Step(line, i); y[i] = Clamp(y[i], y[i - 1] - m, y[i - 1] + m); }
                y[n - 1] = last;
                for (int i = n - 2; i >= 0; i--) { float m = most * Cell * Step(line, i + 1); y[i] = Clamp(y[i], y[i + 1] - m, y[i + 1] + m); }
            }
            // at a stream it comes down to the ford, gently on both sides
            for (int i = 0; i < n; i++)
                foreach (var st in Streams)
                    for (int q = 0; q < st.Line.Count; q++)
                        if (Sq(st.Line[q][0] - line[i][0]) + Sq(st.Line[q][1] - line[i][1]) < 2.4f * 2.4f) y[i] = Math.Min(y[i], st.Level[q] - 0.25f);
            for (int i = 1; i < n; i++) y[i] = Math.Min(y[i], y[i - 1] + most * Cell * Step(line, i));
            for (int i = n - 2; i >= 0; i--) y[i] = Math.Min(y[i], y[i + 1] + most * Cell * Step(line, i + 1));
            float half = r.Main ? 1.7f : 1.15f;
            var dist = r.Main ? L.RoadDist : L.TrailDist;
            Splat(line, 14f, (k, d, who) =>
            {
                float w = Smooth(half, half + r.Blend, d);
                // where an older road already lies, the new one only meets it
                float old = Math.Min(L.RoadDist[k], L.TrailDist[k]) / Cell;
                float yield = r.Id == "center" ? 0f : 1f - Smooth(1.6f, 5f, old);
                L.Height[k] = Lerp(Lerp(y[who], L.Height[k], w), L.Height[k], yield);
            });
            Splat(line, 14f, (k, d, who) => { if (d * Cell < dist[k]) dist[k] = d * Cell; });
        }
        static float Step(List<float[]> l, int i) => (float)Math.Sqrt(Sq(l[i][0] - l[i - 1][0]) + Sq(l[i][1] - l[i - 1][1]));

        static void CutStream(Land L, Stream s, Func<int, bool> skip = null)
        {
            var line = s.Line = Line(s.Pts);
            int n = line.Count;
            var y = s.Level = new float[n];
            for (int i = 0; i < n; i++) y[i] = L.At(line[i][0], line[i][1]) - 2.5f;
            for (int pass = 0; pass < 80; pass++) { var o = (float[])y.Clone(); for (int i = 1; i < n - 1; i++) y[i] = (o[i - 1] + 2f * o[i] + o[i + 1]) * 0.25f; }
            for (int i = 1; i < n; i++) y[i] = Math.Min(y[i], y[i - 1] - 0.01f); // water only runs down
            for (int i = 0; i < n; i++) y[i] = Math.Max(y[i], 0.05f - i * 0.0001f);
            Splat(line, 18f, (k, d, who) =>
            {
                if (skip != null && skip(k)) return;
                if (L.Height[k] < 0f) return;
                float bed = y[who] - 0.7f;
                float w = d < 1.2f ? 0f : Smooth(1.2f, 15f, d);
                float bank = Math.Max(bed + 1.5f * Smooth(1.2f, 3f, d), bed);
                L.Height[k] = Lerp(bank, Math.Max(L.Height[k], bank), w);
                if (d * Cell < L.StreamDist[k]) L.StreamDist[k] = d * Cell;
            });
        }

        static void Ford(Land L, Stream s)
        {
            var line = s.Line; var y = s.Level;
            Splat(line, 4f, (k, d, who) =>
            {
                if (L.Height[k] < 0f) return;
                bool road = Math.Min(L.RoadDist[k], L.TrailDist[k]) < 14f;
                float bed = y[who] - (road ? 0.35f : 0.7f);
                if (d < 1.3f) L.Height[k] = road ? Math.Max(Math.Min(L.Height[k], bed + 0.1f), bed) : Math.Min(L.Height[k], bed);
            });
        }

        // ------------------------------------------------------------------ trees and rocks
        static bool NearPlace(float px, float py, float margin)
        {
            foreach (var p in Places)
            {
                if (p.Id.StartsWith("look") || p.Id.StartsWith("mesa")) { if (Sq(px - p.X) + Sq(py - p.Y) < Sq(p.R)) return true; continue; }
                float dy = (py - p.Y) * (p.Id == "thebes" ? 1.6f : 1f);
                if (Sq(px - p.X) + dy * dy < Sq(p.R + margin)) return true;
            }
            return false;
        }

        static void Plant(Land L)
        {
            var rng = new Random(1480);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            // the crags first
            for (int k = 0; k < Crags.Length; k += 5)
            {
                float cx = Crags[k], cy = Crags[k + 1], r = Crags[k + 2], tall = Crags[k + 3]; int n = (int)Crags[k + 4];
                for (int i = 0; i < n; i++)
                {
                    float a = R(0f, 6.283f), d = r * (float)Math.Sqrt(R(0f, 1f)), px = cx + (float)Math.Cos(a) * d, py = cy + (float)Math.Sin(a) * d;
                    float t = tall * R(0.35f, 1f) * (1f - 0.45f * d / r), w = t * R(0.32f, 0.5f);
                    float clear = Math.Min(Math.Min(L.Sample(L.RoadDist, px, py), L.Sample(L.TrailDist, px, py)), L.Sample(L.HiddenDist, px, py) + 4f);
                    if (clear < w + 8f) { float s = Math.Max(0f, clear - 8f) / w; if (s < 0.35f) continue; t *= s; w *= s; }
                    bool camp = false;
                    foreach (var p in Places) if (!p.Id.StartsWith("look") && !p.Id.StartsWith("mesa") && Math.Sqrt(Sq(px - p.X) + Sq(py - p.Y)) * Cell < p.R * Cell * (p.Id == "thebes" ? 1f : 0.86f) + w) camp = true;
                    if (camp || WallDist(px, py) < w / Cell + 3f || L.Sample(L.StreamDist, px, py) < w + 4f) continue; // (none in a stream)
                    L.Rocks.Add(new Rock { X = WorldX(px), Z = WorldZ(py), Y = L.At(px, py), R = w, Tall = t, Yaw = R(0f, 360f), Seed = rng.Next() });
                }
            }
            // small loose rocks everywhere, more where the ground is wild
            for (int i = 0; i < 1500; i++)
            {
                float px = R(PX0 + 6, PX0 + W - 6), py = R(PY0 + 6, PY0 + H - 6);
                if (R(0f, 1f) > 0.15f + Wild(px, py)) continue;
                if (CoastX(py) - px < 4f || L.At(px, py) < 1f || NearPlace(px, py, 1f) || WallDist(px, py) < 4f || L.Sample(L.StreamDist, px, py) < 6f) continue;
                float t = R(1.2f, 4f), w = t * R(0.6f, 0.9f);
                if (Math.Min(L.Sample(L.RoadDist, px, py), L.Sample(L.TrailDist, px, py)) < w + 5f || L.Sample(L.HiddenDist, px, py) < w + 2f) continue;
                L.Rocks.Add(new Rock { X = WorldX(px), Z = WorldZ(py), Y = L.At(px, py), R = w, Tall = t, Yaw = R(0f, 360f), Seed = rng.Next() });
            }

            void Put(byte kind, float px, float py, float size)
            {
                if (px < PX0 + 2 || px > PX0 + W - 3 || py < PY0 + 2 || py > PY0 + H - 3) return;
                if (CoastX(py) - px < 5f) return;
                float y = L.At(px, py); if (y < 1.2f) return;
                if (L.Slope(px, py) > (kind == 0 ? 0.95f : 0.7f)) return;
                float road = Math.Min(L.Sample(L.RoadDist, px, py), L.Sample(L.TrailDist, px, py));
                if (Sq(px - FallsX) + Sq(py - FallsY) < 7.5f * 7.5f) return; // the cliff of the fall is bare
                if (WallDist(px, py) < 3.5f) return; // the wall stands in the open
                if (road < (kind == 3 ? 5f : 8f) || L.Sample(L.HiddenDist, px, py) < (kind == 3 ? 1.5f : 3.5f) || L.Sample(L.StreamDist, px, py) < 7f || NearPlace(px, py, kind == 3 ? 0.5f : 1.5f)) return;
                L.Trees.Add(new Tree { Kind = kind, X = WorldX(px), Z = WorldZ(py), Y = y, Size = size, Yaw = R(0f, 360f) });
            }

            // the pine woods of the mountains
            for (int i = 0; i < 82000; i++)
            {
                float px = R(PX0, PX0 + W), py = R(PY0, PY0 + H);
                float west = 1f - Smooth(300f, 455f, px + Math.Max(0f, py - 560f) * 0.1f);
                float south = Smooth(590f, 650f, py) * (1f - Smooth(370f, 440f, px));
                float north = (1f - Smooth(215f, 262f, py)) * (1f - Smooth(700f, 800f, px)) * 0.4f;
                float d = Math.Max(west, Math.Max(south, north));
                float cl = Fbm(px / 26f, py / 26f, 301, 2);
                if (R(0f, 1f) > d * Smooth(0.28f, 0.52f, cl)) continue;
                Put(0, px, py, R(7f, 13f));
            }
            // the oaks of the hills: groves where the drawing has them, and some alone
            float[] groves = { 470,320,16, 455,345,14, 520,292,14, 500,300,12, 705,282,16, 740,345,16, 735,400,14, 800,262,16, 780,255,12, 838,262,10, 640,430,18, 700,410,16, 712,440,14, 725,472,14, 620,520,14, 690,498,14, 672,545,16, 735,500,12, 480,560,16, 535,400,14, 500,395,14, 470,500,12, 440,470,12,
                               515,425,14, 560,350,10, 610,340,12, 790,652,10, 855,112,16, 820,130,14, 835,182,14, 800,150,14, 880,180,12, 520,520,12, 540,560,12, 455,420,14, 610,445,12, 640,460,10, 770,430,10, 660,400,14, 600,560,10, 760,290,12 };
            for (int g = 0; g < groves.Length; g += 3)
                for (int i = 0; i < groves[g + 2] * 5f; i++)
                {
                    float a = R(0f, 6.283f), d = groves[g + 2] * (float)Math.Sqrt(R(0f, 1f));
                    Put(1, groves[g] + (float)Math.Cos(a) * d, groves[g + 1] + (float)Math.Sin(a) * d, R(5.5f, 9f));
                }
            for (int i = 0; i < 7500; i++) { float px = R(400f, 1060f), py = R(90f, 760f); if (R(0f, 1f) < 0.5f * (1f - Smooth(760f, 960f, px)) + 0.1f) Put((byte)(R(0f, 1f) < 0.75f ? 1 : 4), px, py, R(5f, 8f)); }
            // olive groves in rows on the hillsides by the village, the refugees and the plain
            float[] olives = { 700,458,9,7, 640,492,8,6, 660,500,7,5, 520,470,7,5, 612,600,9,5, 560,596,7,5, 690,580,9,6, 500,590,8,5, 450,612,8,5 };
            for (int g = 0; g < olives.Length; g += 4)
                for (int a = 0; a < olives[g + 2]; a++) for (int b = 0; b < olives[g + 3]; b++)
                    Put(2, olives[g] + (a - olives[g + 2] * 0.5f) * 2.1f + R(-0.2f, 0.2f), olives[g + 1] + (b - olives[g + 3] * 0.5f) * 2.1f + R(-0.2f, 0.2f), R(3.6f, 5f));
            // the woods along the edges of the map: the land ends in mountains and forest
            for (int i = 0; i < 45000; i++)
            {
                float px = R(PX0, PX0 + W), py = R(PY0, PY0 + H);
                float rim = Math.Max(1f - Smooth(10f, 70f, px - PX0), Math.Max(1f - Smooth(6f, 60f, py - PY0), (1f - Smooth(4f, 55f, PY0 + H - 1 - py)) * (1f - Smooth(820f, 900f, px))));
                if (rim <= 0f || R(0f, 1f) > rim * (0.55f + 0.45f * Smooth(0.3f, 0.6f, Fbm(px / 20f, py / 20f, 307, 2)))) continue;
                Put(0, px, py, R(7f, 14f));
            }
            // bushes
            for (int i = 0; i < 15000; i++) { float px = R(PX0, PX0 + W), py = R(PY0, PY0 + H); if (Noise(px / 18f, py / 18f, 401) < 0.42f) continue; Put(3, px, py, R(0.9f, 2.2f)); }
        }

        // ------------------------------------------------------------------ the colours
        static void Paint(Land L)
        {
            L.TW = (W - 1) * 2; L.TH = (H - 1) * 2;
            var c = L.Rgb = new byte[L.TW * L.TH * 3];
            System.Threading.Tasks.Parallel.For(0, L.TH, j =>
            {
                float py = PY0 + (j + 0.5f) * 0.5f;
                for (int i = 0; i < L.TW; i++)
                {
                    float px = PX0 + (i + 0.5f) * 0.5f;
                    float y = L.At(px, py), slope = L.Slope(px, py);
                    float wild = Wild(px, py);
                    float n = Fbm(px / 11f, py / 11f, 501, 3), n2 = Noise(px / 3f, py / 3f, 511);
                    // low: light green and sand; middle: green and earth; high: dark green and grey rock
                    float r = 0.60f, g = 0.63f, b = 0.37f;
                    void Mix(float rr, float gg, float bb, float t) { t = Clamp(t, 0f, 1f); r += (rr - r) * t; g += (gg - g) * t; b += (bb - b) * t; }
                    float hills = Smooth(14f, 30f, y);
                    Mix(0.47f, 0.55f, 0.29f, hills);
                    Mix(0.66f, 0.57f, 0.38f, Smooth(0.5f, 0.68f, n) * 0.75f * (1f - wild));                                  // bare earth, dry grass
                    Mix(0.70f, 0.61f, 0.42f, Smooth(830f, 930f, px) * Smooth(330f, 400f, py) * (1f - Smooth(640f, 700f, py)) * Smooth(0.35f, 0.6f, n) * 0.8f); // the dry shore plain
                    Mix(0.27f, 0.36f, 0.21f, Smooth(50f, 100f, y) * Math.Max(wild, 0.4f));
                    Mix(0.46f, 0.46f, 0.44f, Smooth(150f, 190f, y) * 0.7f);
                    Mix(0.52f, 0.50f, 0.47f, Smooth(0.62f, 0.95f, slope));                                                    // bare rock
                    float coast = CoastX(py) - px;
                    Mix(0.79f, 0.72f, 0.53f, (1f - Smooth(2.2f, 5f, y)) * (1f - Smooth(20f, 46f, coast)));                    // the beach
                    Mix(0.30f, 0.40f, 0.38f, 1f - Smooth(-3f, -0.2f, y));                                                     // under the sea
                    float stream = L.Sample(L.StreamDist, px, py);
                    Mix(0.36f, 0.47f, 0.24f, (1f - Smooth(8f, 26f, stream)) * 0.7f);
                    Mix(0.50f, 0.45f, 0.35f, 1f - Smooth(5f, 9f, stream));
                    Mix(0.20f, 0.36f, 0.46f, 1f - Smooth(3f, 5.5f, stream));
                    // the waterfall's cliff: wet grey rock, moss in its cracks
                    float fd = (float)Math.Sqrt(Sq(px - FallsX) + Sq(py - FallsY));
                    float cliff = (1f - Smooth(6f, 10f, fd)) * Smooth(0.2f, 0.55f, slope);
                    Mix(0.38f, 0.38f, 0.36f, cliff);
                    Mix(0.25f, 0.33f, 0.22f, cliff * Smooth(0.55f, 0.75f, n2) * 0.6f);
                    float k = 0.9f + 0.2f * n2 + 0.16f * (n - 0.5f);
                    r *= k; g *= k; b *= k;
                    int o = (j * L.TW + i) * 3;
                    c[o] = (byte)Clamp(r * 255f, 0, 255); c[o + 1] = (byte)Clamp(g * 255f, 0, 255); c[o + 2] = (byte)Clamp(b * 255f, 0, 255);
                }
            });
            void Blot(float px, float py, float rad, float rr, float gg, float bb, float edge, float amount)
            {
                int i0 = (int)((px - PX0 - rad - edge) * 2), i1 = (int)((px - PX0 + rad + edge) * 2), j0 = (int)((py - PY0 - rad - edge) * 2), j1 = (int)((py - PY0 + rad + edge) * 2);
                for (int j = Math.Max(0, j0); j <= Math.Min(L.TH - 1, j1); j++)
                    for (int i = Math.Max(0, i0); i <= Math.Min(L.TW - 1, i1); i++)
                    {
                        float qx = PX0 + (i + 0.5f) * 0.5f, qy = PY0 + (j + 0.5f) * 0.5f;
                        float d = (float)Math.Sqrt(Sq(qx - px) + Sq(qy - py)) + (Noise(qx * 1.3f, qy * 1.3f, 601) - 0.5f) * edge;
                        float t = amount * (1f - Smooth(rad, rad + edge, d)); if (t <= 0f) continue;
                        int o = (j * L.TW + i) * 3;
                        c[o] = (byte)Lerp(c[o], rr * 255f, t); c[o + 1] = (byte)Lerp(c[o + 1], gg * 255f, t); c[o + 2] = (byte)Lerp(c[o + 2], bb * 255f, t);
                    }
            }
            // trodden ground at the places
            foreach (var p in Places)
                if (p.Id == "thebes") for (float a = -0.8f; a <= 0.81f; a += 0.2f) Blot(p.X + a * p.R, p.Y, p.R * 0.42f, 0.67f, 0.58f, 0.43f, 6f, 0.5f);
                else if (p.Shown && !p.Id.StartsWith("look")) Blot(p.X, p.Y, p.R * 0.78f, 0.70f, 0.60f, 0.42f, p.R * 0.4f, 0.75f);
            // the roads, over everything
            for (int pass = 0; pass < 2; pass++)
                foreach (var r in Roads)
                {
                    if (r.Main != (pass == 1) || r.Hidden) continue;
                    foreach (var q in Line(r.Pts))
                        if (r.Main) Blot(q[0], q[1], 0.62f, 0.82f, 0.68f, 0.48f, 0.65f, 0.6f);
                        else Blot(q[0], q[1], 0.28f, 0.74f, 0.66f, 0.48f, 0.5f, 0.45f);
                }
        }
    }
}
