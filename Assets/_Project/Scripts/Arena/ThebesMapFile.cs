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
        }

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
            if (Exists && Use(System.IO.File.ReadAllText(FilePath), FilePath)) { Source = OwnFile ? "archivo propio (mapas/tebas.json)" : "mapa del juego"; return; }
            var ta = Resources.Load<TextAsset>(DefaultResource);
            if (ta != null && Use(ta.text, "Resources/" + DefaultResource)) Source = "mapa del juego";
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
