using System.Collections.Generic;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// Thebes' map as a file the editor writes (mapas/tebas.json, by the game's exe; in the Unity editor by the project):
    /// its roads and streets. With no file the city is as the code draws it (<see cref="ThebesGen.Original"/>).
    /// </summary>
    public static class ThebesMapFile
    {
        [System.Serializable]
        public class Road
        {
            public string id;
            /// <summary>"principal", "calle", "callejon" (paved, of rank 0, 1, 2) or "tierra" (a dirt road).</summary>
            public string kind;
            public float width;
            public List<Vector2> pts = new List<Vector2>();
        }

        /// <summary>A house of the city, once they are fixed (plan X/Y of its centre, yaw where its door looks, 0 north).</summary>
        [System.Serializable]
        public class House
        {
            public float x, y, yaw, w, d, h;
            /// <summary>"chica", "comun", "noble" or "entrable" (a home you walk into).</summary>
            public string kind;
            /// <summary>How far before its door the flagstones run (to the street).</summary>
            public float walk;
            public House Copy() => (House)MemberwiseClone();
        }

        [System.Serializable]
        public class Map
        {
            public int version = 1;
            public List<Road> roads = new List<Road>();
            /// <summary>Whether the houses are the list's (each placed by hand); else the city raises them along its streets.</summary>
            public bool fixedHouses;
            public List<House> houses = new List<House>();
            /// <summary>Trees and things put by hand (over what the land and the city raise themselves).</summary>
            public List<Prop> props = new List<Prop>();
            /// <summary>The floors painted by hand (brush strokes, in order: a later one over an earlier).</summary>
            public List<Stroke> floors = new List<Stroke>();
        }

        /// <summary>A tree or a thing put by hand: its model (or "brasero" / "fogata", a fire with its light), plan X/Y, yaw, height.</summary>
        [System.Serializable]
        public class Prop
        {
            public string kind;
            public float x, y, yaw, tall;
            public Prop Copy() => (Prop)MemberwiseClone();
        }

        /// <summary>A stroke of the floor brush: its floor ("lajas", "empedrado", "tierra" or "borrar"), its radius, the
        /// points the brush went through (plan X/Y).</summary>
        [System.Serializable]
        public class Stroke
        {
            public string kind;
            public float r;
            public List<Vector2> pts = new List<Vector2>();
        }

        public static readonly string[] FloorKinds = { "lajas", "empedrado", "tierra", "pasto" };
        public static readonly string[] FloorNames = { "LAJAS", "EMPEDRADO", "TIERRA", "PASTO" };
        /// <summary>The painted floors of the standing city's map (null: none).</summary>
        public static List<Stroke> Strokes => Current != null ? Current.floors : null;

        public static readonly string[] TreeKinds = { "olive_tree", "oak_tree", "cypress_tree", "pine_tree", "greek_bush" };
        public static readonly string[] TreeNames = { "OLIVO", "ROBLE", "CIPRES", "PINO", "ARBUSTO" };
        public static readonly string[] ThingKinds = { "greek_amphora", "jar_small", "jar_big", "crates_sacks", "supply_cart", "haystack", "weapon_rack", "canvas_tent", "greek_altar", "broken_column", "boulder_rock", "statue_athena", "statue_apollo", "statue_ares", "hoplite_statue", "goat", "sheep", "door_wall" };
        public static readonly string[] ThingNames = { "ANFORA", "JARRON CHICO", "JARRON GRANDE", "CAJAS", "CARRO", "PARVA", "ARMAS", "TIENDA", "ALTAR", "COLUMNA", "ROCA", "ATENEA", "APOLO", "ARES", "HOPLITA", "CABRA", "OVEJA", "PUERTA" };
        public static readonly string[] LightKinds = { "torch_ground", "torch_wall", "lamp_post", "lamp_bronze", "brasero", "fogata" };
        public static readonly string[] LightNames = { "ANTORCHA PISO", "ANTORCHA PARED", "FAROL", "LAMPARA BRONCE", "BRASERO", "FOGATA" };
        public static bool IsLight(string kind) => System.Array.IndexOf(LightKinds, kind) >= 0;
        public static readonly string[] WaterKinds = { "fountain_big", "fountain_mid", "fountain_small", "well_small", "well_big", "well_roof", "bucket" };
        public static readonly string[] WaterNames = { "FUENTE GRANDE", "FUENTE MEDIANA", "FUENTE CHICA", "POZO CHICO", "POZO GRANDE", "POZO TECHO", "BALDE" };
        public static readonly string[] GardenKinds = { "hedge", "flowerbed", "flowers", "grass_tuft", "planter_round", "planter_square", "pot_plant", "pot_flowers", "pot_big", "tree_ring", "paving_round", "paving_square" };
        public static readonly string[] GardenNames = { "SETO", "CANTERO FLORES", "FLORES", "PASTO", "CANTERO REDONDO", "CANTERO CUADRADO", "MACETA", "MACETA FLORES", "MACETON", "ANILLO ARBOL", "EMPEDRADO REDONDO", "EMPEDRADO CUADRADO" };
        public static readonly string[] FenceKinds = { "fence_stone", "fence_wood", "fence_iron", "bench_stone", "bench_wood", "bench_mix" };
        public static readonly string[] FenceNames = { "CERCA PIEDRA", "CERCA MADERA", "REJA", "BANCO PIEDRA", "BANCO MADERA", "BANCO MIXTO" };
        public static readonly string[] StallKinds = { "stall_greens", "stall_potter", "stall_bread", "stall_cloth", "stall_fish", "stall_oil", "stall_smith" };
        public static readonly string[] StallNames = { "VERDURAS", "ALFARERO", "PAN", "TELAS", "PESCADO", "ACEITE", "HERRERO" };
        public static bool IsStall(string kind) => kind.StartsWith("stall_");

        /// <summary>Groups put at once (each piece then a prop of its own): a whole square.</summary>
        public static readonly string[] SetKinds = { "set_plazuela", "set_plazuela_fuente" };
        public static readonly string[] SetNames = { "PLAZUELA OLIVO", "PLAZUELA FUENTE" };
        public static bool IsSet(string kind) => kind.StartsWith("set_");

        /// <summary>A group's pieces round its centre: plan X/Y offsets (north is -Y), yaw, height (0: the kind's own).</summary>
        public static List<Prop> SetPieces(string set)
        {
            var l = new List<Prop>();
            void P(string kind, float x, float y, float yaw = 0f, float tall = 0f) => l.Add(new Prop { kind = kind, x = x, y = y, yaw = yaw, tall = tall > 0f ? tall : PropTall(kind) });
            bool olive = set == "set_plazuela";
            // the flagstones, and in the middle the old olive in its ring of stones (or a fountain)
            P("paving_round", 0f, 0f, 0f, 22f);
            if (olive)
            {
                P("olive_tree", 0f, 0f, 30f, 6.5f);
                P("tree_ring", 0f, 0f, 0f, 0.35f * 2.4f / 1.5f);
                foreach (var (gx, gy) in new[] { (1.2f, 0.6f), (-1.1f, 0.5f), (0.2f, -1.3f), (-0.6f, 1.4f), (1.3f, -0.9f) }) P("grass_tuft", gx, gy, gx * 90f);
            }
            else
            {
                P("fountain_mid", 0f, 0f, 0f, 1.5f * 1.25f);
                foreach (float a in new[] { 45f, 135f, 225f, 315f }) { float r = a * Mathf.Deg2Rad; P("pot_flowers", Mathf.Sin(r) * 3.6f, -Mathf.Cos(r) * 3.6f, a); }
            }
            // a curved stone bench on the north side, looking in; the little shrine by it, jars on its other side
            foreach (float f in new[] { -27f, -13.5f, 0f, 13.5f, 27f })
            {
                float r = f * Mathf.Deg2Rad;
                P("bench_stone", Mathf.Sin(r) * 8.2f, -Mathf.Cos(r) * 8.2f, 180f + f);
            }
            P("greek_altar", 6.6f, -6.8f, 225f);
            P("pot_big", 8.3f, -5.3f); P("pot_plant", -8.7f, -4.4f);
            P("jar_big", -5.8f, -7.5f, 20f); P("greek_amphora", -6.7f, -6.7f, 60f); P("jar_small", -5.0f, -8.2f, 10f);
            // the well on the east side, with its bucket and a jar
            P("well_big", 8.4f, 1.6f, 90f);
            P("bucket", 7.0f, 3.4f); P("jar_small", 9.7f, 3.4f, 40f); P("pot_plant", 9.5f, -1.4f);
            // a greengrocer's stall on the west side looking in, boxes and sacks by it; a cart at the south-west
            P("stall_greens", -8.4f, -0.6f, 90f);
            P("crates_sacks", -8.8f, 3.6f, 80f); P("jar_small", -6.9f, 3.1f);
            P("supply_cart", -6.4f, 7.2f, 40f);
            // flowers and grass round the edge
            P("flowers", -2.6f, 9.6f); P("flowers", 2.9f, 9.8f, 40f); P("pot_flowers", 5.6f, 8.9f);
            foreach (var (gx, gy) in new[] { (9.9f, 6.4f), (-10.2f, 5.0f), (4.4f, -10.0f), (-3.2f, -10.3f), (10.4f, -3.4f) }) P("grass_tuft", gx, gy, gy * 50f);
            return l;
        }

        public static bool IsTree(string kind) => System.Array.IndexOf(TreeKinds, kind) >= 0;
        public static float PropTall(string kind) => ThebesProps.Has(kind) || kind == "grass_tuft" ? ThebesProps.Tall(kind) : ModelTall(kind);
        static float ModelTall(string kind)
        {
            switch (kind)
            {
                case "olive_tree": return 5f; case "oak_tree": return 7.5f; case "cypress_tree": return 11f; case "pine_tree": return 9f; case "greek_bush": return 1.4f;
                case "greek_amphora": return 1.1f; case "crates_sacks": return 1.1f; case "supply_cart": return 2.2f; case "haystack": return 2.8f;
                case "weapon_rack": return 2f; case "canvas_tent": return 2.6f; case "greek_altar": return 1.2f; case "broken_column": return 2.4f;
                case "boulder_rock": return 1.6f; case "stall_greens": case "stall_potter": case "stall_bread": case "stall_cloth": case "stall_fish": case "stall_oil": case "stall_smith": return 2.7f; case "goat": return 0.8f; case "sheep": return 0.9f; case "brasero": return 1.3f; case "fogata": return 0.8f;
                default: return 3.2f; // the statues
            }
        }
        /// <summary>How far round a prop reaches on the ground (for picking it in the editor and drawing it).</summary>
        public static float PropRadius(Prop p) => ThebesProps.Has(p.kind) || p.kind == "grass_tuft" ? ThebesProps.Reach(p.kind) * p.tall / ThebesProps.Tall(p.kind) : IsTree(p.kind) ? (p.kind == "cypress_tree" ? 0.14f : p.kind == "greek_bush" ? 0.6f : 0.4f) * p.tall : IsStall(p.kind) ? 2.4f : p.kind == "supply_cart" || p.kind == "canvas_tent" || p.kind == "haystack" ? p.tall * 0.8f : Mathf.Max(0.6f, p.tall * 0.35f);

        /// <summary>The props of the standing city's map (null: none).</summary>
        public static List<Prop> Props => Current != null ? Current.props : null;

        public static readonly string[] HouseKinds = { "chica", "comun", "noble", "entrable" };
        public static readonly string[] HouseKindNames = { "CHICA", "COMUN", "NOBLE", "ENTRABLE" };
        public static void HouseSize(string kind, out float w, out float d, out float h)
        {
            if (kind == "chica") { w = 7.5f; d = 7f; h = 3.9f; }
            else if (kind == "noble") { w = 21f; d = 19f; h = 5.5f; }
            else if (kind == "entrable") { w = 10.6f; d = 10.2f; h = 5f; }
            else { w = 11f; d = 9.8f; h = 5.2f; }
        }

        /// <summary>The map the standing city was built from (null: the code's).</summary>
        public static Map Current { get; private set; }
        /// <summary>The fixed houses of the standing city's map (null: the city raises its own).</summary>
        public static List<House> FixedHouses => Current != null && Current.fixedHouses && Current.houses != null ? Current.houses : null;

        public static readonly string[] Kinds = { "principal", "calle", "callejon", "tierra" };
        public static readonly string[] KindNames = { "PRINCIPAL", "CALLE", "CALLEJON", "TIERRA" };
        public static float DefaultWidth(string kind) => kind == "principal" ? 7f : kind == "calle" ? 5f : kind == "callejon" ? 4f : 6f;

        /// <summary>Tests: another file instead of the map's own (so a test does not touch it).</summary>
        public static string PathOverride;
        /// <summary>The game's own map, shipped with it (Resources/Mapas/tebas.json).</summary>
        public const string DefaultResource = "Mapas/tebas";
        /// <summary>Where the editor saves: in Unity, the game's own map in the project (so it goes into git); in a build, a
        /// file by the exe that stands over the game's own.</summary>
        public static string FilePath => PathOverride ?? (Application.isEditor
            ? System.IO.Path.Combine(Application.dataPath, "_Project", "Resources", "Mapas", "tebas.json")
            : System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "mapas", "tebas.json"));
        public static bool Exists => System.IO.File.Exists(FilePath);
        /// <summary>Whether a file of the player's own stands over the game's map (a build's mapas/tebas.json, or a test's).</summary>
        public static bool OwnFile => (PathOverride != null || !Application.isEditor) && Exists;
        /// <summary>Whether the city now standing came from a map file (the player's own or the game's), not from the code.</summary>
        public static bool FromFile { get; private set; }
        /// <summary>Where the standing city's map came from, for the editor's panel.</summary>
        public static string Source { get; private set; } = "";

        public static string KindOf(ThebesGen.Line l) => !l.Paved ? "tierra" : l.Rank == 0 ? "principal" : l.Rank == 1 ? "calle" : "callejon";

        public static Map FromLines(IList<ThebesGen.Line> lines)
        {
            var m = new Map();
            foreach (var l in lines) m.roads.Add(new Road { id = l.Id, kind = KindOf(l), width = l.Width, pts = new List<Vector2>(l.Pts) });
            return m;
        }

        public static ThebesGen.Line[] ToLines(Map m)
        {
            var r = new List<ThebesGen.Line>();
            foreach (var d in m.roads)
            {
                if (d.pts == null || d.pts.Count < 2) continue;
                int k = System.Array.IndexOf(Kinds, d.kind); if (k < 0) k = 1;
                r.Add(new ThebesGen.Line { Id = d.id, Width = d.width > 0.5f ? d.width : DefaultWidth(d.kind), Pts = d.pts.ToArray(), Paved = k < 3, Rank = k < 3 ? k : 0 });
            }
            return r.ToArray();
        }

        /// <summary>Before the city is built: its roads from the file, if there is one (else the code's own).</summary>
        public static void Load()
        {
            FromFile = false; Source = "el codigo"; Current = null;
            ThebesGen.SetRoads(null);
            // the player's own file (or, in Unity, the project's map read fresh from disk); else the game's own map
            if (Exists && Use(System.IO.File.ReadAllText(FilePath), FilePath)) { Source = OwnFile ? "archivo propio (mapas/tebas.json)" : "mapa del juego"; Floors(); return; }
            var ta = Resources.Load<TextAsset>(DefaultResource);
            if (ta != null && Use(ta.text, "Resources/" + DefaultResource)) Source = "mapa del juego";
            Floors();
        }

        /// <summary>The ground made flat under each paving put by hand.</summary>
        static void Floors()
        {
            var f = new List<Vector4>();
            if (Current != null && Current.props != null)
                foreach (var p in Current.props) if (ThebesProps.Paving(p.kind)) f.Add(new Vector4(p.x, p.y, p.tall * 0.5f, p.yaw));
            ThebesGen.SetFloors(f);
        }

        static bool Use(string json, string from)
        {
            try
            {
                var m = JsonUtility.FromJson<Map>(json);
                var lines = m != null ? ToLines(m) : null;
                if (lines == null || lines.Length == 0) { Debug.LogWarning("[TEB] map: " + from + " has no roads"); return false; }
                ThebesGen.SetRoads(lines);
                FromFile = true; Current = m;
                Debug.Log($"[TEB] map: {lines.Length} roads" + (m.fixedHouses ? $", {m.houses.Count} houses fixed" : "") + " from " + from);
                return true;
            }
            catch (System.Exception e) { Debug.LogWarning("[TEB] map: could not read " + from + ": " + e.Message); return false; }
        }

        public static void Save(Map m)
        {
            string dir = System.IO.Path.GetDirectoryName(FilePath);
            if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllText(FilePath, JsonUtility.ToJson(m, true));
            Debug.Log($"[TEB] map: {m.roads.Count} roads saved to {FilePath}");
        }

        /// <summary>Back to the game's own map: the player's own file goes (kept aside as .bak). The game's map itself is
        /// never put aside.</summary>
        public static void Forget()
        {
            if (!OwnFile) return;
            string bak = FilePath + ".bak";
            if (System.IO.File.Exists(bak)) System.IO.File.Delete(bak);
            System.IO.File.Move(FilePath, bak);
            Debug.Log("[TEB] map: " + FilePath + " put aside as .bak; the city as drawn in the code");
        }
    }
}
