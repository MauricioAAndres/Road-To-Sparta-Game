using System.Collections;
using System.Collections.Generic;
using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.PS2Style;
using Gladiator.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Gladiator.Arena
{
    /// <summary>
    /// Chapter I: the road to Sparta. One long linear map (about two kilometres) from the pass of Thermopylae to Sparta,
    /// through Thebes, Megara and Corinth. The messenger travels with an escort of hoplites Leonidas gave him; along the
    /// road come encounters (Persian scouts and patrols, Immortals, Thebans who went over to the Persians, bandits) at
    /// places that change from one journey to the next. Every city is a resting place and a checkpoint. In Sparta the
    /// letter goes to the ephors and the chapter ends. Online the host's game runs the escort and the enemies (co-op).
    /// </summary>
    public static class Journey
    {
        public static bool Active;
        /// <summary>The stop the journey (re)starts from: 0 = the pass, 1.. = the cities.</summary>
        public static int Checkpoint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Active = false; Checkpoint = 0; Hour = SetOutHour; NoNight = false; NoSiege = false; SiegeWon = false; }

        /// <summary>Megara, the second city: the hoplites sleep there and at dawn the Persians lay siege to it.</summary>
        public const int SiegeStop = 2;
        /// <summary>Megara held this journey (the siege does not come again).</summary>
        public static bool SiegeWon;
        /// <summary>Tests that ride the whole road: no siege.</summary>
        public static bool NoSiege;

        /// <summary>The road's clock (game hours). The hoplites set out at 8:00; it runs <see cref="MinutesPerSecond"/>.</summary>
        public static float Hour = SetOutHour;
        /// <summary>0.8 game minutes a second: a whole day (24 hours) lasts 30 minutes of play.</summary>
        public const float SetOutHour = 8f, MinutesPerSecond = 0.8f;
        /// <summary>The messenger only travels by day: from 8:00 to 20:00.</summary>
        public const float DayFrom = 8f, DayTo = 20f;
        public static bool IsNight(float h) => h >= DayTo || h < DayFrom;
        /// <summary>Tests that ride the whole road: no night (the messenger never stops for it).</summary>
        public static bool NoNight;
        public static string Clock(float h) { int m = Mathf.FloorToInt(h * 60f) % 1440; return (m / 60).ToString("00") + ":" + (m % 60).ToString("00"); }

        public const string SaveKey = "mde.journey.checkpoint";
        public static int SavedCheckpoint => Mathf.Clamp(PlayerPrefs.GetInt(SaveKey, 0), 0, Stops.Length - 1);
        public static void Save(int cp) { PlayerPrefs.SetInt(SaveKey, cp); PlayerPrefs.Save(); }

        public static void StartOffline(int checkpoint)
        {
            Prologue.Active = false;
            Chapter1.Active = false; Thebes.Active = false; Chapter3.Active = false;
            Active = true;
            Checkpoint = Mathf.Clamp(checkpoint, 0, Stops.Length - 1);
            if (Checkpoint < Corinth.StopIndex) Corinth.Stayed = false; // a new way through the isthmus: Corinth waits again
            Hour = SetOutHour; // every start (the pass, a city, a retry) is a morning
            if (Checkpoint < SiegeStop) { SiegeWon = false; Corinth.Visited.Remove(GreekCity.Megara); } // a new way to Megara: the siege (and the city) wait again
            GameManager.Ensure().DayCycle.GoToArena(Progression.EncounterType.Waves);
        }

        public class Stop
        {
            public string Name;
            public float X, HalfLen;
            public bool Walls = true, Hostile;
            /// <summary>The land between this stop and the next one.</summary>
            public string Region;
            public string[] Intro;
        }

        public static readonly Stop[] Stops =
        {
            new Stop { Name = "LAS TERMOPILAS", X = 0f, HalfLen = 0f, Walls = false, Region = "FOCIDE Y BEOCIA",
                       Intro = new string[0] },
            new Stop { Name = "TEBAS", X = 420f, HalfLen = 55f, Hostile = true, Region = "EL ATICA",
                       Intro = new[] { "TEBAS", "LOS TEBANOS SE HAN PASADO A LOS PERSAS", "¡NO OS DETENGAIS EN SUS CALLES!" } },
            new Stop { Name = "MEGARA", X = 900f, HalfLen = 45f, Region = "EL ISTMO DE CORINTO",
                       Intro = new[] { "MEGARA", "LOS MEGARENSES OS DAN AGUA Y PAN", "DESCANSAD: EL CAMINO SIGUE POR LA COSTA" } },
            new Stop { Name = "CORINTO", X = 1380f, HalfLen = 60f, Region = "ARCADIA Y LACONIA",
                       Intro = new[] { "CORINTO", "LOS GRIEGOS LEVANTAN UN MURO EN EL ISTMO", "ESPARTA ESTA AL SUR, TRAS LAS MONTAÑAS" } },
            new Stop { Name = "ESPARTA", X = 1870f, HalfLen = 70f, Walls = false, Region = "LACONIA",
                       Intro = new[] { "ESPARTA", "LA CIUDAD SIN MURALLAS: SUS MURALLAS SON SUS HOMBRES", "ACOMPAÑA A ARISTODEMO HASTA LOS EFOROS, EN EL AGORA" } },
        };

        public const float MapWest = -25f, MapEast = 1955f, RoadHalf = 19f, CityHalfWidth = 30f;
        /// <summary>The Eurotas, crossed by a bridge before Sparta.</summary>
        public const float RiverX = 1765f, RiverHalf = 6f;
        /// <summary>The coast of the Isthmus (sea to the south of the road).</summary>
        public const float CoastFrom = 960f, CoastTo = 1305f;

        /// <summary>0 inside a city, 1 out in the country (the road straightens through the cities).</summary>
        public static float Countryness(float x)
        {
            float c = 1f;
            foreach (var s in Stops) c = Mathf.Min(c, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(s.HalfLen + 8f, s.HalfLen + 45f, Mathf.Abs(x - s.X))));
            return c;
        }

        /// <summary>The middle of the road at <paramref name="x"/>: it winds through the country, straight through the cities.</summary>
        public static float CenterZ(float x) => (16f * Mathf.Sin(x / 115f) + 7f * Mathf.Sin(x / 41f + 1.3f)) * Countryness(x);
        public static float HalfWidth(float x) => Mathf.Lerp(CityHalfWidth, RoadHalf, Countryness(x));
        public static Vector3 Tangent(float x) => new Vector3(2f, 0f, CenterZ(x + 1f) - CenterZ(x - 1f)).normalized;
        public static Vector3 OnRoad(float x, float side = 0f) => new Vector3(x, 0.05f, CenterZ(x) + side);

        public static Vector3 StartPos(int cp)
        {
            if (cp <= 0) return OnRoad(8f);
            var s = Stops[Mathf.Clamp(cp, 0, Stops.Length - 1)];
            return OnRoad(s.X + 6f);
        }

        /// <summary>Index of the stop the land at <paramref name="x"/> leads away from.</summary>
        public static int SegmentAt(float x)
        {
            int k = 0;
            for (int i = 0; i < Stops.Length; i++) if (x >= Stops[i].X) k = i;
            return k;
        }

        /// <summary>The city at <paramref name="x"/>, or -1 out in the country.</summary>
        public static int CityAt(float x)
        {
            for (int i = 1; i < Stops.Length; i++) if (Mathf.Abs(x - Stops[i].X) <= Stops[i].HalfLen) return i;
            return -1;
        }

        public static Vector3 EphorsSpot => new Vector3(Stops[Stops.Length - 1].X + 8f, 0.05f, 9.5f);
    }

    // =====================================================================================================================
    /// <summary>Builds the road: ground, the winding road, hills and mountains, fields, olive groves, the sea of the
    /// Isthmus, the Eurotas and its bridge, the four cities, and the invisible edges of the way. Deterministic (every
    /// player's game builds the same road).</summary>
    public static class RoadBuilder
    {
        static readonly Color AmbientSky = new Color(0.52f, 0.52f, 0.58f);
        static readonly Color AmbientGround = new Color(0.34f, 0.28f, 0.2f);

        class Batch
        {
            public MeshBuilder B = new MeshBuilder();
            public Material M;
            public string Name;
            public Transform Parent;
            public bool Shadows = true;
            int n;
            public void Flush(bool force = false)
            {
                if (B.VertexCount == 0 || (!force && B.VertexCount < 48000)) return;
                var go = PS2Spawn.Mesh(Parent, Name + (n++), B.Build(Name + n), Vector3.zero, M);
                if (!Shadows) go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                B = new MeshBuilder();
            }
        }

        static System.Random rng;
        static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        static Transform models;
        /// <summary>A generated model (ModelProps) under the road's models; false when it is not there (build the boxes).</summary>
        static bool Model(string name, Vector3 p, float height, float yaw, Color? tint = null, bool shadows = true) =>
            ModelProps.Spawn(models, name, p, height, yaw, tint, shadows) != null;
        static Color J(Color c, float j = 0.08f) { float k = 1f + R(-j, j); return new Color(c.r * k, c.g * k, c.b * k, 1f); }
        static Batch ground, rock, cliff, mount, leaf, wood, plaster, roof, paving, metal, cloth, water;
        static Transform cols;

        static readonly Color[] RegionGround =
        {
            new Color(0.66f, 0.6f, 0.43f),  // Phocis and Boeotia: dry fields
            new Color(0.7f, 0.63f, 0.47f),  // Attica: olive country
            new Color(0.76f, 0.69f, 0.53f), // the Isthmus: sandy coast
            new Color(0.5f, 0.56f, 0.37f),  // Arcadia and Laconia: green valleys
            new Color(0.52f, 0.56f, 0.38f),
        };
        static readonly Color[] RegionRock =
        {
            new Color(0.6f, 0.56f, 0.5f), new Color(0.66f, 0.62f, 0.55f), new Color(0.7f, 0.66f, 0.58f), new Color(0.5f, 0.52f, 0.46f), new Color(0.48f, 0.5f, 0.45f),
        };

        public static void Build(Transform parent)
        {
            rng = new System.Random(4801);
            var root = new GameObject("RoadToSparta").transform;
            root.SetParent(parent, false);
            cols = new GameObject("Colliders").transform;
            models = new GameObject("Models").transform;
            models.SetParent(root, false);
            InnerRails.Clear();
            cols.SetParent(root, false);
            Batch Make(string name, Material m, bool shadows = true) => new Batch { Name = name, M = m, Parent = root, Shadows = shadows };
            ground = Make("Ground", PS2Materials.Get("rd_ground", PS2Textures.Sand, Color.white), false);
            rock = Make("Rock", PS2Materials.Get("rd_rock", PS2Textures.Sand, Color.white));
            // the hills and rocks beside the way, and the mountains behind: the generated rock textures (Resources/Textures)
            cliff = Make("Cliff", PS2Materials.Get("rd_cliff", RockTex("rock_cliff"), Color.white));
            mount = Make("Mountain", PS2Materials.Get("rd_mountain", RockTex("rock_strata"), Color.white));
            leaf = Make("Leaf", PS2Materials.Get("rd_leaf", PS2Textures.Cloth, Color.white));
            wood = Make("Wood", PS2Materials.Get("rd_wood", PS2Textures.Wood, Color.white));
            plaster = Make("Plaster", PS2Materials.Get("rd_plaster", PS2Textures.Sand, Color.white));
            roof = Make("Roof", PS2Materials.Get("rd_roof", PS2Textures.Cloth, Color.white));
            paving = Make("Paving", PS2Materials.Get("rd_paving", PS2Textures.Stone, Color.white), false);
            metal = Make("Bronze", PS2Materials.Get("rd_bronze", PS2Textures.Metal, Color.white));
            cloth = Make("Cloth", PS2Materials.Get("rd_cloth", PS2Textures.Cloth, Color.white));
            water = Make("Water", WaterMaterial(), false);

            Ground();
            Road();
            Edges();
            Country();
            Coast();
            River();
            StartOfTheRoad();
            for (int i = 1; i < Journey.Stops.Length; i++) City(Journey.Stops[i], i);

            foreach (var b in new[] { ground, rock, cliff, mount, leaf, wood, plaster, roof, paving, metal, cloth }) b.Flush(true);
            water.Flush(true);
            LowPolyMesh.BakeAmbient(root.gameObject, AmbientSky, AmbientGround);
            Debug.Log($"[ROAD] built: {root.childCount} pieces, {cols.childCount} colliders, {Journey.Stops.Length - 1} cities, length {Journey.MapEast - Journey.MapWest:0} m");
        }

        static Texture2D RockTex(string name)
        {
            var t = ModelProps.Off ? null : Resources.Load<Texture2D>("Textures/" + name);
            return t != null ? t : PS2Textures.Sand;
        }

        static Material WaterMaterial()
        {
            var sh = Shader.Find("Gladiator/PS2_Glass");
            if (sh == null) return PS2Materials.Get("rd_water", PS2Textures.White, new Color(0.18f, 0.4f, 0.55f));
            var m = new Material(sh) { name = "PS2_rd_water" };
            m.SetColor("_BaseColor", new Color(0.14f, 0.36f, 0.5f, 0.92f));
            return m;
        }

        static Color GroundAt(float x, float z)
        {
            int s = Mathf.Clamp(Journey.SegmentAt(x), 0, RegionGround.Length - 1);
            Color c = RegionGround[s];
            // blend into the next land over the last 60 m
            if (s + 1 < Journey.Stops.Length)
            {
                float to = Journey.Stops[s + 1].X, t = Mathf.InverseLerp(to - 60f, to, x);
                c = Color.Lerp(c, RegionGround[Mathf.Min(s + 1, RegionGround.Length - 1)], t * 0.5f);
            }
            float n = Mathf.PerlinNoise(x * 0.035f + 13f, z * 0.035f + 7f);
            float far = Mathf.InverseLerp(Journey.HalfWidth(x) + 5f, Journey.HalfWidth(x) + 60f, Mathf.Abs(z - Journey.CenterZ(x)));
            c *= Mathf.Lerp(0.85f, 1.08f, n) * Mathf.Lerp(1f, 0.82f, far);
            c.a = 1f;
            return c;
        }

        static void Ground()
        {
            // one collider for the whole land, the drawn ground in 100 m pieces coloured by region
            float len = Journey.MapEast - Journey.MapWest + 80f, mid = (Journey.MapEast + Journey.MapWest) * 0.5f;
            PS2Spawn.BoxCollider(cols, new Vector3(mid, -0.1f, 0f), new Vector3(len, 0.2f, 420f));
            for (float x0 = Journey.MapWest - 40f; x0 < Journey.MapEast + 40f; x0 += 100f)
            {
                var b = new MeshBuilder();
                b.AddGrid(100f, 340f, 10, 20, 0f, Color.white, 0.25f);
                var m = b.Build("GroundGrid");
                var v = m.vertices; var c = new Color[v.Length];
                for (int i = 0; i < v.Length; i++) c[i] = GroundAt(x0 + 50f + v[i].x, v[i].z);
                m.colors = c;
                var go = PS2Spawn.Mesh(ground.Parent, "Land", m, new Vector3(x0 + 50f, 0f, 0f), ground.M);
                go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static void Road()
        {
            var b = new MeshBuilder();
            int prevL = -1, prevR = -1;
            for (float x = Journey.MapWest; x <= Journey.MapEast + 0.1f; x += 3f)
            {
                float cz = Journey.CenterZ(x), cn = Journey.Countryness(x);
                float w = Mathf.Lerp(3.6f, 2.3f, cn);
                Vector3 t = Journey.Tangent(x), side = Vector3.Cross(Vector3.up, t) * w; // side points to +z... (left of the way)
                Color c = Color.Lerp(new Color(0.66f, 0.64f, 0.6f), new Color(0.55f, 0.47f, 0.37f), cn);
                Vector3 mid = new Vector3(x, 0.025f, cz);
                int l = b.Add(mid + side, Vector3.up, new Vector2(x * 0.3f, 0f), c);
                int r = b.Add(mid - side, Vector3.up, new Vector2(x * 0.3f, 1.2f), c);
                if (prevL >= 0) b.Quad(prevR, r, l, prevL);
                prevL = l; prevR = r;
            }
            var go = PS2Spawn.Mesh(ground.Parent, "Road", b.Build("Road"), Vector3.zero, PS2Materials.Get("rd_road", PS2Textures.Sand, Color.white));
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            // milestones every 100 m (the stadia to Sparta)
            for (float x = 100f; x < Journey.MapEast - 60f; x += 100f)
            {
                if (Journey.Countryness(x) < 0.9f || Mathf.Abs(x - Journey.RiverX) < 15f) continue;
                Vector3 p = Journey.OnRoad(x, 3.4f);
                rock.B.AddBox(p + Vector3.up * 0.55f, new Vector3(0.45f, 1.1f, 0.35f), Quaternion.Euler(0, R(-8f, 8f), 0), new Color(0.85f, 0.82f, 0.76f));
                PS2Spawn.BoxCollider(cols, p + Vector3.up * 0.55f, new Vector3(0.45f, 1.1f, 0.35f));
            }
        }

        /// <summary>The invisible edges of the way (the hills and the walls of the cities stand on them).</summary>
        static void Edges()
        {
            const float step = 6f;
            for (float x = Journey.MapWest; x < Journey.MapEast; x += step)
            {
                float xm = x + step * 0.5f, cz = Journey.CenterZ(xm), hw = Journey.HalfWidth(xm);
                Vector3 t = Journey.Tangent(xm);
                var rot = Quaternion.LookRotation(t); // the box's length runs along the way
                foreach (float s in new[] { -1f, 1f })
                    PS2Spawn.BoxCollider(cols, new Vector3(xm, 2.5f, cz + s * (hw + 0.3f)), new Vector3(0.6f, 5f, step + 1.2f), rot);
            }
            float span = 2f * (Journey.CityHalfWidth + 40f);
            PS2Spawn.BoxCollider(cols, new Vector3(Journey.MapWest - 0.5f, 3f, Journey.CenterZ(Journey.MapWest)), new Vector3(1f, 6f, span));
            PS2Spawn.BoxCollider(cols, new Vector3(Journey.MapEast + 0.5f, 3f, Journey.CenterZ(Journey.MapEast)), new Vector3(1f, 6f, span));
        }

        static bool InCity(float x, float margin = 0f) { int c = Journey.CityAt(x); return c > 0 || Journey.CityAt(x - margin) > 0 || Journey.CityAt(x + margin) > 0; }
        static bool OnCoast(float x) => x > Journey.CoastFrom && x < Journey.CoastTo;

        /// <summary>Hills and mountains along both sides, and the life of the country inside the way.</summary>
        static void Country()
        {
            for (float x = Journey.MapWest - 30f; x < Journey.MapEast + 40f; x += R(9f, 15f))
            {
                int seg = Mathf.Clamp(Journey.SegmentAt(x), 0, RegionRock.Length - 1);
                float cz = Journey.CenterZ(x), hw = Journey.HalfWidth(x);
                Color rc = RegionRock[seg];
                bool sparta = x > Journey.Stops[4].X - 200f;
                foreach (float s in new[] { -1f, 1f })
                {
                    if (s < 0f && OnCoast(x)) continue; // the sea
                    // near hills on the edge of the way (not where a city's walls stand)
                    if (!InCity(x, 6f))
                    {
                        float h = R(3f, 9f), w = R(7f, 13f), d = R(6f, 11f);
                        Vector3 cc = new Vector3(x, h * 0.5f - 0.6f, cz + s * (hw + d * 0.5f + R(-0.5f, 1.5f)));
                        var crot = Quaternion.Euler(R(-5f, 5f), R(-20f, 20f), R(-5f, 5f));
                        cliff.B.AddBox(cc, new Vector3(w, h, d), crot, J(rc), 0.2f);
                        PS2Spawn.BoxCollider(cols, cc, new Vector3(w, h, d), crot); // no walking (or riding, or grazing) into the hill
                        if (rng.NextDouble() < 0.5)
                        {
                            float g = R(1f, 2.5f);
                            Vector3 gc = new Vector3(x + R(-4f, 4f), g * 0.4f, cz + s * (hw - g * 0.4f));
                            var grot = Quaternion.Euler(R(-12f, 12f), R(0f, 360f), R(-12f, 12f));
                            cliff.B.AddBox(gc, new Vector3(g * 1.3f, g, g), grot, J(rc * 0.85f), 0.3f);
                            PS2Spawn.BoxCollider(cols, gc, new Vector3(g * 1.3f, g, g), grot); // a block fallen from the hill: solid
                        }
                    }
                    // mountains behind (taller towards Sparta: the Taygetus)
                    float mh = R(14f, 38f) * (seg >= 3 ? 1.5f : 1f) * (sparta && s < 0f ? 1.6f : 1f);
                    float mw = R(25f, 45f), md = R(20f, 40f), off = hw + R(28f, 70f) + (InCity(x, 30f) ? 25f : 0f);
                    Color mc = seg >= 3 ? Color.Lerp(rc, new Color(0.34f, 0.42f, 0.28f), 0.5f) : rc * 0.92f;
                    Vector3 mc0 = new Vector3(x + R(-5f, 5f), mh * 0.5f - 1f, cz + s * off);
                    var mrot = Quaternion.Euler(R(-3f, 3f), R(-25f, 25f), R(-3f, 3f));
                    mount.B.AddBox(mc0, new Vector3(mw, mh, md), mrot, J(mc), 0.08f);
                    PS2Spawn.BoxCollider(cols, mc0, new Vector3(mw, mh, md), mrot);
                    if (rng.NextDouble() < 0.6)
                        mount.B.AddBox(new Vector3(x + R(-10f, 10f), mh * 0.35f, cz + s * (off + R(25f, 45f))), new Vector3(mw * 1.3f, mh * 0.75f, md),
                                      Quaternion.Euler(0, R(-30f, 30f), 0), J(mc * 0.9f), 0.08f);
                }
                if (InCity(x, 12f)) continue;
                // the life along the road
                for (int k = 0; k < 4; k++)
                {
                    float xi = x + R(-5f, 5f), czi = Journey.CenterZ(xi), hwi = Journey.HalfWidth(xi);
                    float s = rng.NextDouble() < 0.5 ? -1f : 1f;
                    if (s < 0f && OnCoast(xi)) s = 1f;
                    if (Mathf.Abs(xi - Journey.RiverX) < Journey.RiverHalf + 4f) continue;
                    float z = czi + s * R(5f, hwi + 14f);
                    bool inside = Mathf.Abs(z - czi) < hwi - 1f;
                    Prop(seg, new Vector3(xi, 0f, z), inside);
                }
                Grass(x, seg);
                if (seg == 0 && rng.NextDouble() < 0.5) Field(x, new Color(0.82f, 0.7f, 0.32f));
                if (seg == 3 && rng.NextDouble() < 0.25) Field(x, new Color(0.46f, 0.58f, 0.3f));
                if ((seg == 0 || seg == 1) && rng.NextDouble() < 0.12) Shrine(x);
                if (rng.NextDouble() < 0.07) Ruin(x);
                else if (seg <= 1 && rng.NextDouble() < 0.05) Cart(x);
                else if (rng.NextDouble() < 0.09) Flock(x, seg);
                foreach (var b in new[] { rock, cliff, mount, leaf, wood, plaster, roof, metal, cloth }) b.Flush();
            }
        }

        static void Prop(int seg, Vector3 p, bool inside)
        {
            double r = rng.NextDouble();
            switch (seg)
            {
                case 0: if (r < 0.35) Olive(p, inside); else if (r < 0.65) Bush(p); else if (r < 0.85) Boulder(p, inside); else StoneWall(p); break;
                case 1: if (r < 0.65) Olive(p, inside); else if (r < 0.8) Bush(p); else if (r < 0.92) Boulder(p, inside); else StoneWall(p); break;
                case 2: if (r < 0.45) Pine(p, inside); else if (r < 0.7) Bush(p); else Boulder(p, inside); break;
                default: if (r < 0.4) Cypress(p, inside); else if (r < 0.62) Oak(p, inside); else if (r < 0.82) Bush(p); else Boulder(p, inside); break;
            }
        }

        static void Trunk(Vector3 p, float h, float w, bool collide)
        {
            wood.B.AddBox(p + Vector3.up * h * 0.5f, new Vector3(w, h, w), Quaternion.Euler(R(-6f, 6f), R(0f, 90f), R(-6f, 6f)), new Color(0.5f, 0.42f, 0.34f));
            if (collide) PS2Spawn.BoxCollider(cols, p + Vector3.up * 1f, new Vector3(w + 0.2f, 2f, w + 0.2f));
        }

        static void Olive(Vector3 p, bool inside)
        {
            float h = R(1.4f, 2.2f);
            if (Model("olive_tree", p, h + R(1.6f, 2.4f), R(0f, 360f), J(Color.white, 0.1f)))
            {
                if (inside) PS2Spawn.BoxCollider(cols, p + Vector3.up * 1f, new Vector3(0.6f, 2f, 0.6f));
                return;
            }
            Trunk(p, h, 0.3f, inside);
            Color g = J(new Color(0.48f, 0.55f, 0.4f), 0.1f);
            for (int i = 0; i < 3; i++)
                leaf.B.AddBox(p + new Vector3(R(-0.7f, 0.7f), h + R(0.1f, 0.7f), R(-0.7f, 0.7f)), new Vector3(R(1.4f, 2.2f), R(0.8f, 1.2f), R(1.4f, 2.2f)),
                              Quaternion.Euler(R(-10f, 10f), R(0f, 90f), R(-10f, 10f)), g);
        }

        static void Pine(Vector3 p, bool inside)
        {
            float h = R(3f, 5f);
            if (Model("pine_tree", p, h + R(2f, 3f), R(0f, 360f), J(Color.white, 0.1f)))
            {
                if (inside) PS2Spawn.BoxCollider(cols, p + Vector3.up * 1f, new Vector3(0.6f, 2f, 0.6f));
                return;
            }
            Trunk(p, h, 0.3f, inside);
            Color g = J(new Color(0.28f, 0.4f, 0.24f), 0.1f);
            leaf.B.AddBox(p + Vector3.up * (h + 0.3f), new Vector3(R(3f, 4.5f), 0.9f, R(3f, 4.5f)), Quaternion.Euler(0, R(0f, 90f), 0), g);
            leaf.B.AddBox(p + Vector3.up * (h + 0.9f), new Vector3(R(2f, 3f), 0.6f, R(2f, 3f)), Quaternion.Euler(0, R(0f, 90f), 0), g * 1.08f);
        }

        static void Cypress(Vector3 p, bool inside)
        {
            float h = R(5f, 9f);
            if (Model("cypress_tree", p, h + 1f, R(0f, 360f), J(Color.white, 0.1f)))
            {
                if (inside) PS2Spawn.BoxCollider(cols, p + Vector3.up * 1f, new Vector3(0.7f, 2f, 0.7f));
                return;
            }
            Trunk(p, 0.8f, 0.25f, inside);
            Color g = J(new Color(0.18f, 0.3f, 0.17f), 0.1f);
            leaf.B.AddBox(p + Vector3.up * (h * 0.5f + 0.5f), new Vector3(1.1f, h, 1.1f), Quaternion.Euler(0, R(0f, 90f), 0), g);
            leaf.B.AddBox(p + Vector3.up * (h + 0.6f), new Vector3(0.6f, 1.2f, 0.6f), Quaternion.Euler(0, 45f, 0), g);
        }

        static void Oak(Vector3 p, bool inside)
        {
            float h = R(2.2f, 3.2f);
            if (Model("oak_tree", p - Vector3.up * 0.06f, h + R(2f, 2.8f), R(0f, 360f), J(new Color(0.44f, 0.5f, 0.38f), 0.08f)))
            {
                if (inside) PS2Spawn.BoxCollider(cols, p + Vector3.up * 1f, new Vector3(0.8f, 2f, 0.8f));
                return;
            }
            Trunk(p, h, 0.45f, inside);
            Color g = J(new Color(0.3f, 0.45f, 0.22f), 0.1f);
            for (int i = 0; i < 3; i++)
                leaf.B.AddBox(p + new Vector3(R(-1f, 1f), h + R(0.3f, 1.4f), R(-1f, 1f)), new Vector3(R(2.4f, 3.4f), R(1.4f, 2f), R(2.4f, 3.4f)),
                              Quaternion.Euler(R(-8f, 8f), R(0f, 90f), R(-8f, 8f)), g);
        }

        static void Bush(Vector3 p)
        {
            Color g = J(new Color(0.4f, 0.46f, 0.28f), 0.12f);
            if (Model("greek_bush", p, R(0.6f, 1.1f), R(0f, 360f), J(Color.white, 0.1f), false)) return;
            leaf.B.AddBox(p + Vector3.up * 0.3f, new Vector3(R(0.8f, 1.6f), R(0.5f, 0.9f), R(0.8f, 1.4f)), Quaternion.Euler(0, R(0f, 90f), 0), g);
        }

        static void Boulder(Vector3 p, bool inside)
        {
            float s = R(0.7f, 1.8f);
            var rot = Quaternion.Euler(R(-12f, 12f), R(0f, 360f), R(-12f, 12f));
            if (Model("boulder_rock", p - Vector3.up * 0.1f, s * 0.9f, rot.eulerAngles.y, J(Color.white, 0.1f)))
            {
                if (inside) { var sz = ModelProps.SizeOf("boulder_rock", s * 0.9f); PS2Spawn.BoxCollider(cols, p + Vector3.up * sz.y * 0.5f, new Vector3(sz.x * 0.8f, sz.y, sz.z * 0.8f), rot); }
                return;
            }
            cliff.B.AddBox(p + Vector3.up * s * 0.35f, new Vector3(s * 1.3f, s, s * 1.1f), rot, J(new Color(0.6f, 0.57f, 0.52f)), 0.3f);
            if (inside) PS2Spawn.BoxCollider(cols, p + Vector3.up * s * 0.35f, new Vector3(s * 1.2f, s, s), rot);
        }

        static void StoneWall(Vector3 p)
        {
            float len = R(6f, 14f);
            var rot = Quaternion.Euler(0, R(-20f, 20f) + (rng.NextDouble() < 0.5 ? 0f : 90f), 0);
            rock.B.AddBox(p + Vector3.up * 0.4f, new Vector3(len, 0.8f, 0.6f), rot, J(new Color(0.66f, 0.62f, 0.55f)), 0.4f);
            PS2Spawn.BoxCollider(cols, p + Vector3.up * 0.4f, new Vector3(len, 0.8f, 0.6f), rot);
        }

        static void Field(float x, Color c)
        {
            float cz = Journey.CenterZ(x), hw = Journey.HalfWidth(x);
            float s = rng.NextDouble() < 0.5 ? -1f : 1f;
            if (s < 0f && OnCoast(x)) s = 1f;
            float z = cz + s * R(hw * 0.45f, hw + 10f);
            var rot = Quaternion.Euler(0, R(-15f, 15f), 0);
            ground.B.AddBox(new Vector3(x, 0.02f, z), new Vector3(R(9f, 16f), 0.04f, R(7f, 12f)), rot, J(c, 0.1f), 0.3f);
            if (c.r > 0.7f) // the wheat, mown: two or three stacks on it
                for (int k = 0, n = 2 + rng.Next(2); k < n; k++)
                    Model("haystack", new Vector3(x + R(-4f, 4f), 0f, z + R(-3f, 3f)), R(1.8f, 2.4f), R(0f, 360f));
        }

        static void Shrine(float x)
        {
            // a small roadside shrine: a step, two columns, a little roof, a herm
            float cz = Journey.CenterZ(x);
            Vector3 p = new Vector3(x, 0f, cz + (rng.NextDouble() < 0.5 ? -1f : 1f) * R(6f, 9f));
            Color st = new Color(0.86f, 0.83f, 0.76f);
            plaster.B.AddBox(p + Vector3.up * 0.15f, new Vector3(3.2f, 0.3f, 2.4f), Quaternion.identity, st);
            foreach (float dx in new[] { -1.2f, 1.2f }) Column(plaster.B, p + new Vector3(dx, 0.3f, 0.8f), 0.16f, 2.2f, st);
            plaster.B.AddBox(p + new Vector3(0f, 1.4f, -0.6f), new Vector3(2.8f, 2.2f, 0.4f), Quaternion.identity, st * 0.95f);
            roof.B.AddBox(p + new Vector3(0f, 2.65f, 0.1f), new Vector3(3.2f, 0.25f, 2.2f), Quaternion.identity, new Color(0.62f, 0.3f, 0.2f));
            metal.B.AddBox(p + new Vector3(0f, 0.9f, -0.1f), new Vector3(0.3f, 1.2f, 0.3f), Quaternion.identity, new Color(0.72f, 0.55f, 0.3f));
            PS2Spawn.BoxCollider(cols, p + Vector3.up * 1.3f, new Vector3(3.2f, 2.6f, 2.4f));
        }

        /// <summary>A broken column of some older shrine, off the side of the way.</summary>
        static void Ruin(float x)
        {
            float cz = Journey.CenterZ(x), hw = Journey.HalfWidth(x);
            float s = rng.NextDouble() < 0.5 ? -1f : 1f;
            if (s < 0f && OnCoast(x)) s = 1f;
            Vector3 p = new Vector3(x, 0f, cz + s * R(hw - 6f, hw - 2.5f));
            float h = R(2.6f, 3.6f);
            if (Model("broken_column", p, h, R(0f, 360f), J(Color.white, 0.06f)))
                PS2Spawn.BoxCollider(cols, p + Vector3.up * h * 0.5f, new Vector3(1f, h, 1f));
        }

        /// <summary>Grass beside the way (not on the trodden road in the middle): tufts everywhere, and in the dry north
        /// patches of tall golden pasture; in the green south the tufts are thicker and greener.</summary>
        static void Grass(float x, int seg)
        {
            if (!ModelProps.Has("grass_tuft")) return;
            float cz = Journey.CenterZ(x), hw = Journey.HalfWidth(x);
            if (Mathf.Abs(x - Journey.RiverX) < Journey.RiverHalf + 3f) return;
            bool green = seg >= 3;
            int n = green ? 12 : 9;
            for (int k = 0; k < n; k++)
            {
                float xi = x + R(-6f, 6f);
                float s = rng.NextDouble() < 0.5 ? -1f : 1f;
                if (s < 0f && OnCoast(xi)) s = 1f;
                Vector3 p = new Vector3(xi, 0f, Journey.CenterZ(xi) + s * R(4f, Journey.HalfWidth(xi) - 0.3f));
                bool patch = !green && seg != 2 && rng.NextDouble() < 0.35 && ModelProps.Has("dry_grass_patch");
                Color tint = green ? J(new Color(0.8f, 1f, 0.72f), 0.1f) : seg == 2 ? J(new Color(1f, 0.95f, 0.78f), 0.08f) : J(Color.white, 0.1f);
                if (patch)
                    ModelProps.Spawn(models, "dry_grass_patch", p, R(0.7f, 1f), R(0f, 360f), J(Color.white, 0.08f), false, 0.03f);
                else
                    ModelProps.Spawn(models, "grass_tuft", p, R(0.45f, 0.75f) * (green ? 1.2f : 1f), R(0f, 360f), tint, false, 0.03f);
            }
        }

        /// <summary>A flock grazing beside the way: goats on the rocky hills, sheep on the plains and the green south;
        /// now and then a horse at pasture.</summary>
        static void Flock(float x, int seg)
        {
            float cz = Journey.CenterZ(x), hw = Journey.HalfWidth(x);
            float s = rng.NextDouble() < 0.5 ? -1f : 1f;
            if (s < 0f && OnCoast(x)) s = 1f;
            if (Mathf.Abs(x - Journey.RiverX) < Journey.RiverHalf + 8f) return;
            Vector3 c = new Vector3(x, 0f, cz + s * R(hw * 0.5f, Mathf.Max(hw * 0.5f + 1f, hw - 4f)));
            if (rng.NextDouble() < 0.15)
            {
                Horse(c, R(0f, 360f));
                if (rng.NextDouble() < 0.5) Horse(c + new Vector3(R(-3f, 3f), 0f, R(-2f, 2f)), R(0f, 360f));
                return;
            }
            bool goats = seg == 1 || seg == 2 || (seg == 0 && rng.NextDouble() < 0.3);
            float yaw0 = R(0f, 360f); // they graze roughly the same way
            for (int k = 0, n = 4 + rng.Next(5); k < n; k++)
            {
                Vector3 p = c + new Vector3(R(-4.5f, 4.5f), 0f, R(-3f, 3f));
                if (goats)
                {
                    Color t = rng.NextDouble() < 0.3 ? J(new Color(0.5f, 0.45f, 0.42f), 0.08f) : J(new Color(0.88f, 0.8f, 0.74f), 0.08f);
                    AnimalLife.Add(ModelProps.Spawn(models, "goat", p, R(0.75f, 0.95f), yaw0 + R(-60f, 60f), t, false), "goat", AnimalLife.Kind.Grazer);
                }
                else
                {
                    Color t = rng.NextDouble() < 0.12 ? new Color(0.45f, 0.4f, 0.36f) : J(Color.white, 0.06f); // a black sheep or so
                    AnimalLife.Add(ModelProps.Spawn(models, "sheep", p, R(0.8f, 1f), yaw0 + R(-50f, 50f), t, false), "sheep", AnimalLife.Kind.Grazer);
                }
            }
        }

        /// <summary>A horse standing at <paramref name="p"/> (with a collider: it does not let the player through).</summary>
        static void Horse(Vector3 p, float yaw, Color? tint = null)
        {
            Color t = tint ?? (rng.NextDouble() < 0.3 ? new Color(0.42f, 0.38f, 0.36f) : J(new Color(0.62f, 0.5f, 0.44f), 0.08f));
            var hg = ModelProps.Spawn(models, "horse", p, R(1.95f, 2.15f), yaw, t);
            if (hg != null)
            {
                AnimalLife.Add(hg, "horse", AnimalLife.Kind.Tethered);
                var sz = ModelProps.SizeOf("horse", 2f);
                var col = PS2Spawn.BoxCollider(cols, p + Vector3.up * 0.8f, new Vector3(sz.x * 0.6f, 1.6f, sz.z * 0.7f), Quaternion.Euler(0f, yaw, 0f));
                HorseRide.Make(hg, col); // [E] beside it: up into the saddle
            }
        }

        /// <summary>A farmer's cart left at the edge of the road.</summary>
        static void Cart(float x)
        {
            float cz = Journey.CenterZ(x), hw = Journey.HalfWidth(x);
            float s = rng.NextDouble() < 0.5 ? -1f : 1f;
            if (s < 0f && OnCoast(x)) s = 1f;
            Vector3 p = new Vector3(x, 0f, cz + s * R(hw - 5f, hw - 3f));
            float yaw = R(-25f, 25f) + (rng.NextDouble() < 0.5 ? 0f : 180f);
            if (Model("supply_cart", p, 1.9f, yaw))
            {
                var sz = ModelProps.SizeOf("supply_cart", 1.9f);
                PS2Spawn.BoxCollider(cols, p + Vector3.up * 0.9f, new Vector3(sz.x * 0.85f, 1.8f, sz.z * 0.85f), Quaternion.Euler(0f, yaw, 0f));
                if (rng.NextDouble() < 0.6) // the cart's horse, unhitched, grazing beside it
                    Horse(p + Quaternion.Euler(0f, yaw, 0f) * new Vector3(sz.x * 0.5f + 1.4f, 0f, 0f) - new Vector3(0f, 0f, s * 1.2f), yaw + R(60f, 120f));
            }
        }

        static void Column(MeshBuilder b, Vector3 at, float r, float h, Color c) =>
            b.AddLathe(new[] { new MeshBuilder.Ring(r * 1.1f, 0f, 1, 0), new MeshBuilder.Ring(r, h, 1, 0) }, 8, at, c);

        /// <summary>The Isthmus: the road runs along the shore, the sea to the south.</summary>
        static void Coast()
        {
            float minEdge = float.MaxValue;
            for (float x = Journey.CoastFrom; x <= Journey.CoastTo; x += 5f) minEdge = Mathf.Min(minEdge, Journey.CenterZ(x) - Journey.HalfWidth(x));
            float len = Journey.CoastTo - Journey.CoastFrom, mid = (Journey.CoastFrom + Journey.CoastTo) * 0.5f;
            float shore = minEdge - 7f;
            water.B.AddBox(new Vector3(mid, 0.06f, shore - 130f), new Vector3(len + 60f, 0.05f, 260f), Quaternion.identity, Color.white);
            // ships off the shore: a few triremes riding at anchor
            for (float x = Journey.CoastFrom + 40f; x < Journey.CoastTo - 30f; x += R(70f, 110f))
                Model("trireme", new Vector3(x, -0.6f, shore - R(25f, 55f)), R(5.5f, 6.5f), R(-20f, 20f) + (rng.NextDouble() < 0.5 ? 0f : 180f), null, false);
            // the beach between the way and the water, rocks in the surf
            for (float x = Journey.CoastFrom; x < Journey.CoastTo; x += R(4f, 9f))
            {
                float e = Journey.CenterZ(x) - Journey.HalfWidth(x);
                ground.B.AddBox(new Vector3(x, 0.03f, (e + shore) * 0.5f), new Vector3(10f, 0.03f, e - shore + 2f), Quaternion.identity, J(new Color(0.86f, 0.8f, 0.64f), 0.05f), 0.3f);
                cliff.B.AddBox(new Vector3(x + R(-2f, 2f), 0.2f, e - R(0.5f, 2f)), new Vector3(R(1f, 2.4f), R(0.5f, 1.4f), R(1f, 2f)), Quaternion.Euler(R(-10f, 10f), R(0f, 360f), R(-10f, 10f)), J(new Color(0.55f, 0.52f, 0.48f)), 0.3f);
                if (rng.NextDouble() < 0.4)
                    cliff.B.AddBox(new Vector3(x, 0f, shore - R(3f, 25f)), new Vector3(R(1.5f, 4f), R(1f, 3f), R(1.5f, 3f)), Quaternion.Euler(R(-15f, 15f), R(0f, 360f), R(-15f, 15f)), J(new Color(0.45f, 0.44f, 0.42f)), 0.3f);
            }
        }

        /// <summary>The Eurotas: a river across the way with a stone bridge over it (the water itself cannot be walked).</summary>
        static void River()
        {
            float x = Journey.RiverX, cz = Journey.CenterZ(x), h = Journey.RiverHalf;
            water.B.AddBox(new Vector3(x, 0.05f, cz), new Vector3(h * 2f, 0.05f, 400f), Quaternion.identity, Color.white);
            // the banks: reeds and stones
            for (float z = cz - 60f; z < cz + 60f; z += R(1.5f, 3.5f))
                foreach (float s in new[] { -1f, 1f })
                {
                    if (Mathf.Abs(z - cz) < 3.4f) continue;
                    if (rng.NextDouble() < 0.6) leaf.B.AddBox(new Vector3(x + s * (h + R(-0.3f, 0.6f)), 0.5f, z), new Vector3(0.4f, R(0.8f, 1.4f), 0.5f), Quaternion.Euler(0, R(0f, 90f), R(-10f, 10f)), J(new Color(0.42f, 0.52f, 0.26f)));
                    else cliff.B.AddBox(new Vector3(x + s * (h + R(-0.4f, 0.4f)), 0.15f, z), new Vector3(R(0.6f, 1.2f), 0.4f, R(0.6f, 1.2f)), Quaternion.Euler(0, R(0f, 90f), 0), J(new Color(0.55f, 0.53f, 0.5f)));
                }
            // the bridge: a deck, parapets, and the water closed on both sides of it
            Color st = new Color(0.72f, 0.68f, 0.6f);
            paving.B.AddBox(new Vector3(x, 0.08f, cz), new Vector3(h * 2f + 4f, 0.16f, 5f), Quaternion.identity, st, 0.4f);
            foreach (float s in new[] { -1f, 1f })
            {
                rock.B.AddBox(new Vector3(x, 0.55f, cz + s * 2.7f), new Vector3(h * 2f + 4f, 0.9f, 0.4f), Quaternion.identity, st * 0.92f, 0.4f);
                PS2Spawn.BoxCollider(cols, new Vector3(x, 1f, cz + s * 2.7f), new Vector3(h * 2f + 4f, 2f, 0.4f));
                PS2Spawn.BoxCollider(cols, new Vector3(x, 1.5f, cz + s * (2.9f + 100f)), new Vector3(h * 2f, 3f, 200f));
            }
        }

        static void StartOfTheRoad()
        {
            // the mouth of the pass behind: a wall of cliff to the east... west of the start; two stones and a pole
            for (float z = -60f; z < 60f; z += R(5f, 9f))
            {
                float h = R(12f, 26f);
                cliff.B.AddBox(new Vector3(Journey.MapWest - R(4f, 12f), h * 0.5f - 0.5f, z), new Vector3(R(8f, 14f), h, R(6f, 10f)), Quaternion.Euler(0, R(-20f, 20f), 0), J(new Color(0.55f, 0.52f, 0.48f)), 0.15f);
            }
            Vector3 p = Journey.OnRoad(14f);
            foreach (float s in new[] { -3.4f, 3.4f })
            {
                rock.B.AddBox(p + new Vector3(0f, 0.7f, s), new Vector3(0.6f, 1.4f, 0.6f), Quaternion.identity, new Color(0.8f, 0.76f, 0.68f));
                PS2Spawn.BoxCollider(cols, p + new Vector3(0f, 0.7f, s), new Vector3(0.6f, 1.4f, 0.6f));
            }
            wood.B.AddBox(p + new Vector3(0.5f, 1.6f, 3.4f), new Vector3(0.1f, 3.2f, 0.1f), Quaternion.identity, Color.white);
            cloth.B.AddBox(p + new Vector3(0.55f, 2.8f, 3.8f), new Vector3(0.05f, 0.6f, 0.8f), Quaternion.identity, new Color(0.6f, 0.1f, 0.08f));
        }

        // ------------------------------------------------------------------ the cities
        static readonly Color[] Whitewash = { new Color(0.92f, 0.9f, 0.84f), new Color(0.88f, 0.82f, 0.7f), new Color(0.84f, 0.74f, 0.58f), new Color(0.9f, 0.86f, 0.78f) };
        static readonly Color Terracotta = new Color(0.66f, 0.32f, 0.2f);
        static readonly Color Marble = new Color(0.9f, 0.88f, 0.82f);

        static void City(Journey.Stop s, int index)
        {
            float cx = s.X, hl = s.HalfLen, hw = Journey.CityHalfWidth;
            bool sparta = index == Journey.Stops.Length - 1;
            // the street paved through the whole city, the agora's square in the middle
            paving.B.AddBox(new Vector3(cx, 0.03f, 0f), new Vector3(hl * 2f, 0.04f, 7.5f), Quaternion.identity, new Color(0.72f, 0.7f, 0.66f), 0.35f);
            paving.B.AddBox(new Vector3(cx, 0.035f, 0f), new Vector3(40f, 0.04f, 26f), Quaternion.identity, new Color(0.8f, 0.77f, 0.7f), 0.35f);
            if (s.Walls) CityWalls(cx, hl, hw, index == 1 ? new Color(0.15f, 0.2f, 0.45f) : index == 3 ? new Color(0.55f, 0.12f, 0.1f) : new Color(0.75f, 0.62f, 0.2f));
            // houses on both sides of the street, two rows deep, the agora left free
            foreach (float side in new[] { -1f, 1f })
                for (int row = 0; row < 2; row++)
                    for (float x = cx - hl + (s.Walls ? 19f : 2f); x < cx + hl - (s.Walls ? 19f : 6f); x += R(9f, 13f)) // clear of the walls' ramps
                    {
                        if (Mathf.Abs(x - cx) < 22f) continue;
                        if (sparta && rng.NextDouble() < 0.35) continue; // Sparta is villages, not a packed town
                        float z = side * (row == 0 ? R(9.5f, 11.5f) : R(19f, 23f));
                        House(new Vector3(x, 0f, z), side);
                    }
            Stoa(new Vector3(cx, 0f, 17f), sparta ? 30f : 24f);
            Temple(new Vector3(cx, 0f, -18f), index == 3 ? 1.25f : 1f, index == 3 ? new Color(0.62f, 0.56f, 0.48f) : Marble);
            // before the temple: the altar of the city's god and his statue (generated models)
            Model("greek_altar", new Vector3(cx, 0f, -10.4f), 1.15f, 0f);
            Model(index == 2 ? "statue_athena" : index == 4 ? "statue_ares" : "statue_apollo", new Vector3(cx - 5.5f, 0f, -10.8f), 3.4f, 0f);
            Fountain(new Vector3(cx - 9f, 0f, 8f), index == 2 ? 1.5f : 1f);
            Statue(new Vector3(cx + 12f, 0f, 8.5f));
            CityDressing(s, index, cx, hl);
            for (int k = 0; k < 4; k++) Stall(new Vector3(cx - 15f + k * 10f, 0f, -7.5f), k);
            if (sparta)
            {
                // the ephors' hall on the agora, and the sanctuary of Athena on the hill behind
                plaster.B.AddBox(new Vector3(cx + 8f, 0.25f, 11.5f), new Vector3(14f, 0.5f, 3f), Quaternion.identity, Marble, 0.3f);
                cliff.B.AddBox(new Vector3(cx + 20f, 6f, 75f), new Vector3(60f, 12f, 40f), Quaternion.Euler(0, 8f, 0), new Color(0.5f, 0.54f, 0.42f), 0.08f);
                Temple(new Vector3(cx + 20f, 12f, 75f), 0.8f, Marble, false);
            }
            if (index == 3)
            {
                // Acrocorinth: the citadel on its rock above the city
                cliff.B.AddBox(new Vector3(cx - 10f, 14f, 95f), new Vector3(90f, 30f, 60f), Quaternion.Euler(0, -10f, 0), new Color(0.56f, 0.52f, 0.46f), 0.06f);
                for (float x = cx - 45f; x < cx + 25f; x += 7f)
                    rock.B.AddBox(new Vector3(x, 31f, 70f), new Vector3(7f, 3f, 1.5f), Quaternion.Euler(0, -10f, 0), new Color(0.7f, 0.66f, 0.58f), 0.2f);
                // the allies' camp outside the east gate
                for (int k = 0; k < 5; k++) Tent(new Vector3(cx + hl + 14f + k * 6f, 0f, (k % 2 == 0 ? 1f : -1f) * R(9f, 14f)));
            }
            if (index == 1)
            {
                // Thebes: the Cadmea, and Persian banners on the walls
                cliff.B.AddBox(new Vector3(cx + 10f, 5f, 60f), new Vector3(50f, 10f, 30f), Quaternion.Euler(0, 12f, 0), new Color(0.6f, 0.56f, 0.48f), 0.08f);
            }
        }

        /// <summary>The walls across the road at each end of a city: thick enough to fight on. A walkway runs along the
        /// top (on over the gate), a parapet guards its outer edge, and a ramp near each corner climbs up from the city.</summary>
        public const float WallT = 5f, WallH = 5.5f, GateH = 4.8f, GateHalf = 5f, RampLen = 11f;
        /// <summary>The invisible rail along the walkway's inner edge (the allies do not fall off the wall; the player
        /// and the Persians who climbed in are let through it: they may jump down into the city).</summary>
        public static readonly System.Collections.Generic.List<Collider> InnerRails = new System.Collections.Generic.List<Collider>();

        /// <summary>Lets <paramref name="c"/> through the walkways' inner rails.</summary>
        public static void PassRails(Collider c)
        {
            if (c == null) return;
            foreach (var r in InnerRails) if (r != null) Physics.IgnoreCollision(r, c, true);
        }

        /// <summary>Where the ramp up to the walkway starts (on the ground, inside the city) for the wall at <paramref name="ex"/>.</summary>
        public static Vector3 RampFoot(float ex, float cx, float side) { float inS = ex < cx ? 1f : -1f; return new Vector3(ex + inS * (WallT * 0.5f + RampLen), 0.05f, side * (Journey.CityHalfWidth - 3.5f)); }
        public static Vector3 RampTop(float ex, float cx, float side) { float inS = ex < cx ? 1f : -1f; return new Vector3(ex + inS * (WallT * 0.5f - 0.6f), WallH + 0.05f, side * (Journey.CityHalfWidth - 3.5f)); }

        static void CityWalls(float cx, float hl, float hw, Color banner)
        {
            Color st = new Color(0.7f, 0.66f, 0.58f);
            const float gate = GateHalf, h = WallH, t = WallT;
            foreach (float ex in new[] { cx - hl, cx + hl })
            {
                float outS = ex < cx ? -1f : 1f; // towards the country
                float px = ex + outS * (t * 0.5f - 0.3f); // the parapet, on the outer edge of the walkway
                foreach (float s in new[] { -1f, 1f })
                {
                    float z0 = s * gate, z1 = s * (hw + 1.5f), zc = (z0 + z1) * 0.5f, zl = Mathf.Abs(z1 - z0);
                    rock.B.AddBox(new Vector3(ex, h * 0.5f, zc), new Vector3(t, h, zl), Quaternion.identity, st, 0.25f);
                    PS2Spawn.BoxCollider(cols, new Vector3(ex, h * 0.5f, zc), new Vector3(t, h, zl));
                    PS2Spawn.BoxCollider(cols, new Vector3(px, h + 1.7f, zc), new Vector3(0.6f, 3.4f, zl)); // no jumping over it (nor climbing: above the 2.9 m a fighter climbs)
                    // the walkway's end at the corner: closed (the side walls are not to be walked)
                    PS2Spawn.BoxCollider(cols, new Vector3(ex, h + 1.7f, s * (hw + 1.2f)), new Vector3(t, 3.4f, 0.6f));
                    // the inner rail, open where the ramp comes up
                    float ix = ex - outS * (t * 0.5f - 0.15f), rz = s * (hw - 3.5f);
                    float a0 = Mathf.Min(z0, z1), a1 = Mathf.Max(z0, z1);
                    float g0 = Mathf.Min(rz - 1.8f, rz + 1.8f), g1 = Mathf.Max(rz - 1.8f, rz + 1.8f);
                    foreach (var seg in new[] { new Vector2(a0, Mathf.Min(a1, g0)), new Vector2(Mathf.Max(a0, g1), a1) })
                        if (seg.y - seg.x > 0.2f)
                            InnerRails.Add(PS2Spawn.BoxCollider(cols, new Vector3(ix + outS * 0.15f, h + 1.7f, (seg.x + seg.y) * 0.5f), new Vector3(0.6f, 3.4f, seg.y - seg.x)));
                    for (float z = Mathf.Min(z0, z1) + 0.6f; z < Mathf.Max(z0, z1); z += 1.6f)
                        rock.B.AddBox(new Vector3(px, h + 0.45f, z), new Vector3(0.6f, 0.9f, 0.8f), Quaternion.identity, st * 0.95f);
                    // the bastions beside the gate: broad, at the walkway's height, standing out into the country
                    var bc = new Vector3(ex + outS * 0.8f, h * 0.5f, s * (gate + 1.8f));
                    rock.B.AddBox(bc, new Vector3(t + 1.6f, h, 3.6f), Quaternion.identity, st * 1.04f, 0.25f);
                    PS2Spawn.BoxCollider(cols, bc, new Vector3(t + 1.6f, h, 3.6f));
                    for (int k = -1; k <= 1; k++)
                        rock.B.AddBox(new Vector3(ex + outS * (t * 0.5f + 1.3f), h + 0.45f, s * (gate + 1.8f) + k * 1.2f), new Vector3(0.6f, 0.9f, 0.8f), Quaternion.identity, st * 0.95f);
                    PS2Spawn.BoxCollider(cols, new Vector3(ex + outS * (t * 0.5f + 1.3f), h + 1.7f, s * (gate + 1.8f)), new Vector3(0.6f, 3.4f, 3.6f));
                    foreach (float e in new[] { -1f, 1f }) // the bastion's sides
                        PS2Spawn.BoxCollider(cols, new Vector3(ex + outS * (t * 0.5f + 0.5f), h + 1.7f, s * (gate + 1.8f) + e * 1.75f), new Vector3(1.6f, 3.4f, 0.3f));
                    cloth.B.AddBox(new Vector3(ex + outS * (t * 0.5f + 1.65f), 3.6f, s * (gate + 1.8f)), new Vector3(0.05f, 2.6f, 1.3f), Quaternion.identity, banner);
                    // the ramp up from the city, near the corner
                    Vector3 foot = RampFoot(ex, cx, s), top = RampTop(ex, cx, s);
                    top.x = ex - outS * t * 0.5f; top.y = h;
                    Vector3 mid = (foot + top) * 0.5f; mid.y = h * 0.5f;
                    float len = Mathf.Sqrt(RampLen * RampLen + h * h) + 0.4f;
                    var rot = Quaternion.Euler(0f, 0f, outS * Mathf.Atan2(h, RampLen) * Mathf.Rad2Deg);
                    rock.B.AddBox(mid, new Vector3(len, 0.5f, 3f), rot, st * 0.9f, 0.25f);
                    PS2Spawn.BoxCollider(cols, mid, new Vector3(len, 0.5f, 3f), rot);
                }
                // over the gate the walkway goes on (the gate is lower than the wall), with its parapet
                rock.B.AddBox(new Vector3(ex, (GateH + h) * 0.5f, 0f), new Vector3(t, h - GateH, gate * 2f + 0.2f), Quaternion.identity, st, 0.25f);
                PS2Spawn.BoxCollider(cols, new Vector3(ex, (GateH + h) * 0.5f, 0f), new Vector3(t, h - GateH, gate * 2f + 0.2f));
                PS2Spawn.BoxCollider(cols, new Vector3(px, h + 1.7f, 0f), new Vector3(0.6f, 3.4f, gate * 2f));
                InnerRails.Add(PS2Spawn.BoxCollider(cols, new Vector3(ex - outS * (t * 0.5f - 0.3f), h + 1.7f, 0f), new Vector3(0.6f, 3.4f, gate * 2f + 0.2f)));
                for (float z = -gate + 0.6f; z < gate; z += 1.6f)
                    rock.B.AddBox(new Vector3(px, h + 0.45f, z), new Vector3(0.6f, 0.9f, 0.8f), Quaternion.identity, st * 0.95f);
            }
            // the long sides
            foreach (float s in new[] { -1f, 1f })
            {
                rock.B.AddBox(new Vector3(cx, h * 0.5f, s * (hw + 1.5f)), new Vector3(hl * 2f, h, t), Quaternion.identity, st, 0.25f);
                PS2Spawn.BoxCollider(cols, new Vector3(cx, h * 0.5f, s * (hw + 1.5f)), new Vector3(hl * 2f, h, t));
                for (float x = cx - hl + 15f; x < cx + hl - 5f; x += 28f)
                    rock.B.AddBox(new Vector3(x, 4f, s * (hw + 1.5f)), new Vector3(4f, 8f, 4f), Quaternion.identity, st * 1.03f, 0.25f);
            }
        }

        static void House(Vector3 p, float side)
        {
            float w = R(6f, 9f), d = R(5f, 7f), h = R(3f, 4.4f);
            Color c = J(Whitewash[rng.Next(Whitewash.Length)], 0.04f);
            // the generated houses, their door to the street (the model's door is on its -z side)
            bool big = h > 3.9f;
            if (ModelProps.SpawnBox(models, big ? "greek_house_big" : "greek_house", p, w, h + (big ? 2f : 1.4f), d, side > 0f ? 0f : 180f, J(Color.white, 0.05f)) != null)
            {
                PS2Spawn.BoxCollider(cols, p + Vector3.up * h * 0.5f, new Vector3(w * 0.92f, h, d * 0.92f));
                return;
            }
            plaster.B.AddBox(p + Vector3.up * h * 0.5f, new Vector3(w, h, d), Quaternion.identity, c, 0.3f);
            // the tiled roof: two slopes along the street
            float pitch = 24f, half = d * 0.5f + 0.4f, rise = Mathf.Tan(pitch * Mathf.Deg2Rad) * half * 0.5f;
            Color rc = J(Terracotta, 0.07f);
            foreach (float s in new[] { -1f, 1f })
                roof.B.AddBox(p + new Vector3(0f, h + rise, s * half * 0.5f), new Vector3(w + 0.6f, 0.18f, half / Mathf.Cos(pitch * Mathf.Deg2Rad)), Quaternion.Euler(s * pitch, 0f, 0f), rc);
            plaster.B.AddBox(p + new Vector3(0f, h + rise * 0.9f, 0f), new Vector3(w - 0.1f, rise * 1.8f, d * 0.55f), Quaternion.identity, c * 0.96f); // the gables
            // door and windows on the street side
            float face = p.z - side * (d * 0.5f + 0.02f);
            wood.B.AddBox(new Vector3(p.x + R(-1f, 1f), 1f, face), new Vector3(1.1f, 2f, 0.08f), Quaternion.identity, new Color(0.42f, 0.3f, 0.2f));
            if (h > 3.4f) plaster.B.AddBox(new Vector3(p.x + w * 0.3f, h - 1f, face), new Vector3(0.6f, 0.6f, 0.08f), Quaternion.identity, new Color(0.2f, 0.17f, 0.14f));
            PS2Spawn.BoxCollider(cols, p + Vector3.up * h * 0.5f, new Vector3(w, h, d));
        }

        static void Stoa(Vector3 p, float len)
        {
            // a long colonnade on the north side of the agora
            plaster.B.AddBox(p + new Vector3(0f, 0.2f, 0f), new Vector3(len + 1f, 0.4f, 6f), Quaternion.identity, Marble, 0.3f);
            plaster.B.AddBox(p + new Vector3(0f, 2.4f, 2.6f), new Vector3(len, 4.4f, 0.6f), Quaternion.identity, Marble * 0.93f, 0.3f);
            for (float x = -len * 0.5f + 1f; x <= len * 0.5f - 0.9f; x += 2.6f) Column(plaster.B, p + new Vector3(x, 0.4f, -2.4f), 0.24f, 3.8f, Marble);
            plaster.B.AddBox(p + new Vector3(0f, 4.4f, -0.1f), new Vector3(len + 0.6f, 0.5f, 5.8f), Quaternion.identity, Marble, 0.3f);
            roof.B.AddBox(p + new Vector3(0f, 4.95f, 0.2f), new Vector3(len + 1f, 0.25f, 6.4f), Quaternion.Euler(-6f, 0f, 0f), J(Terracotta));
            PS2Spawn.BoxCollider(cols, p + new Vector3(0f, 2.4f, 2.6f), new Vector3(len, 4.8f, 0.8f));
            for (float x = -len * 0.5f + 1f; x <= len * 0.5f - 0.9f; x += 2.6f) PS2Spawn.BoxCollider(cols, p + new Vector3(x, 2.2f, -2.4f), new Vector3(0.5f, 4.4f, 0.5f));
        }

        static void Temple(Vector3 p, float scale, Color stone, bool collide = true)
        {
            float L = 18f * scale, W = 11f * scale, ch = 5.5f * scale, cr = 0.38f * scale;
            for (int k = 0; k < 3; k++)
                plaster.B.AddBox(p + Vector3.up * (0.2f + k * 0.4f), new Vector3(L + 1.6f - k * 0.8f, 0.4f, W + 1.6f - k * 0.8f), Quaternion.identity, stone, 0.3f);
            Vector3 b = p + Vector3.up * 1.2f;
            int nx = 8, nz = 5;
            for (int i = 0; i < nx; i++)
                foreach (float s in new[] { -1f, 1f })
                    Column(plaster.B, b + new Vector3(-L * 0.5f + 0.6f + i * (L - 1.2f) / (nx - 1), 0f, s * (W * 0.5f - 0.6f)), cr, ch, stone);
            for (int i = 1; i < nz - 1; i++)
                foreach (float s in new[] { -1f, 1f })
                    Column(plaster.B, b + new Vector3(s * (L * 0.5f - 0.6f), 0f, -W * 0.5f + 0.6f + i * (W - 1.2f) / (nz - 1)), cr, ch, stone);
            plaster.B.AddBox(b + new Vector3(0f, ch * 0.5f, 0f), new Vector3(L * 0.6f, ch, W * 0.55f), Quaternion.identity, stone * 0.92f, 0.3f); // the cella
            plaster.B.AddBox(b + new Vector3(0f, ch + 0.4f, 0f), new Vector3(L, 0.8f, W), Quaternion.identity, stone, 0.3f); // entablature
            float half = W * 0.5f + 0.3f, pitch = 16f;
            foreach (float s in new[] { -1f, 1f })
                roof.B.AddBox(b + new Vector3(0f, ch + 0.8f + Mathf.Tan(pitch * Mathf.Deg2Rad) * half * 0.5f, s * half * 0.5f), new Vector3(L + 0.6f, 0.2f, half / Mathf.Cos(pitch * Mathf.Deg2Rad)),
                              Quaternion.Euler(s * pitch, 0f, 0f), J(Terracotta));
            foreach (float s in new[] { -1f, 1f }) // the pediments, stepped
                for (int k = 0; k < 4; k++)
                    plaster.B.AddBox(b + new Vector3(s * (L * 0.5f - 0.1f), ch + 1f + k * 0.38f, 0f), new Vector3(0.3f, 0.38f, W * (1f - k * 0.24f)), Quaternion.identity, stone);
            if (collide) PS2Spawn.BoxCollider(cols, p + Vector3.up * (ch * 0.5f + 0.6f), new Vector3(L + 1.6f, ch + 1.2f, W + 1.6f));
        }

        static void Fountain(Vector3 p, float scale)
        {
            Color st = new Color(0.78f, 0.75f, 0.68f);
            float r = 1.6f * scale;
            rock.B.AddBox(p + Vector3.up * 0.35f, new Vector3(r * 2f, 0.7f, r * 2f), Quaternion.identity, st, 0.4f);
            water.B.AddBox(p + Vector3.up * 0.72f, new Vector3(r * 2f - 0.4f, 0.04f, r * 2f - 0.4f), Quaternion.identity, Color.white);
            rock.B.AddBox(p + Vector3.up * 1.3f, new Vector3(0.5f, 1.8f, 0.5f), Quaternion.identity, st * 1.05f);
            metal.B.AddBox(p + Vector3.up * 2.3f, new Vector3(0.35f, 0.3f, 0.35f), Quaternion.Euler(0, 45f, 0), new Color(0.55f, 0.6f, 0.45f));
            PS2Spawn.BoxCollider(cols, p + Vector3.up * 0.6f, new Vector3(r * 2f, 1.2f, r * 2f));
        }

        static void Statue(Vector3 p)
        {
            // a hoplite on a pedestal
            if (Model("hoplite_statue", p, 4.2f, 180f + R(-15f, 15f)))
            {
                PS2Spawn.BoxCollider(cols, p + Vector3.up * 1.2f, new Vector3(1.6f, 2.4f, 1.6f));
                return;
            }
            Color br = new Color(0.55f, 0.42f, 0.24f);
            plaster.B.AddBox(p + Vector3.up * 0.9f, new Vector3(1.4f, 1.8f, 1.4f), Quaternion.identity, Marble, 0.3f);
            metal.B.AddBox(p + new Vector3(0f, 2.55f, 0f), new Vector3(0.5f, 1.5f, 0.35f), Quaternion.identity, br);
            metal.B.AddBox(p + new Vector3(0f, 3.45f, 0f), new Vector3(0.3f, 0.36f, 0.3f), Quaternion.identity, br);
            metal.B.AddBox(p + new Vector3(-0.45f, 2.75f, 0.1f), new Vector3(0.12f, 1f, 0.9f), Quaternion.identity, br * 1.1f);
            metal.B.AddBox(p + new Vector3(0.4f, 3.1f, 0f), new Vector3(0.05f, 2.6f, 0.05f), Quaternion.identity, br * 0.8f);
            PS2Spawn.BoxCollider(cols, p + Vector3.up * 1.2f, new Vector3(1.4f, 2.4f, 1.4f));
        }

        /// <summary>The generated props of a city: braziers before the temple, jars by the doors, a cart at the agora,
        /// spear racks inside the gates.</summary>
        static void CityDressing(Journey.Stop s, int index, float cx, float hl)
        {
            float ts = index == 3 ? 1.25f : 1f;
            foreach (float dx in new[] { -10f, 10f }) // between the stalls
                if (Model("bronze_brazier", new Vector3(cx + dx * ts, 0f, -18f + 6.8f * ts + 1.2f), 1.6f, R(0f, 360f)))
                    PS2Spawn.BoxCollider(cols, new Vector3(cx + dx * ts, 0.8f, -18f + 6.8f * ts + 1.2f), new Vector3(0.7f, 1.6f, 0.7f));
            if (Model("supply_cart", new Vector3(cx - 19f, 0f, -11f), 1.9f, 20f))
            {
                PS2Spawn.BoxCollider(cols, new Vector3(cx - 19f, 0.9f, -11f), new Vector3(2.6f, 1.8f, 1.6f), Quaternion.Euler(0f, 20f, 0f));
                Horse(new Vector3(cx - 22.5f, 0f, -12.5f), 110f);
            }
            for (float x = cx - hl + 22f; x < cx + hl - 22f; x += R(7f, 14f))
            {
                if (Mathf.Abs(x - cx) < 22f) continue;
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                Model("greek_amphora", new Vector3(x, 0f, side * R(5.2f, 5.8f)), R(0.6f, 0.8f), R(0f, 360f), null, false);
            }
            if (s.Walls)
                foreach (float ex in new[] { cx - hl, cx + hl })
                {
                    float inS = ex < cx ? 1f : -1f;
                    foreach (float z in new[] { -7.5f, 7.5f })
                        if (Model("weapon_rack", new Vector3(ex + inS * (WallT * 0.5f + 2.5f), 0f, z), 1.9f, ex < cx ? 90f : -90f))
                            PS2Spawn.BoxCollider(cols, new Vector3(ex + inS * (WallT * 0.5f + 2.5f), 0.9f, z), new Vector3(1.2f, 1.8f, 1.2f));
                }
        }

        static readonly Color[] Awnings = { new Color(0.75f, 0.2f, 0.12f), new Color(0.85f, 0.78f, 0.6f), new Color(0.2f, 0.35f, 0.6f), new Color(0.8f, 0.6f, 0.15f) };

        static void Stall(Vector3 p, int k)
        {
            foreach (float dx in new[] { -1.3f, 1.3f })
                foreach (float dz in new[] { -0.9f, 0.9f })
                    wood.B.AddBox(p + new Vector3(dx, 1.1f, dz), new Vector3(0.1f, 2.2f, 0.1f), Quaternion.identity, Color.white);
            cloth.B.AddBox(p + new Vector3(0f, 2.25f, 0f), new Vector3(3f, 0.06f, 2.2f), Quaternion.Euler(6f, 0f, 0f), Awnings[k % Awnings.Length]);
            wood.B.AddBox(p + new Vector3(0f, 0.8f, -0.3f), new Vector3(2.6f, 0.1f, 1f), Quaternion.identity, Color.white);
            bool goods = Model("crates_sacks", p + new Vector3(R(-0.6f, 0.6f), 0f, 1.6f), R(1f, 1.3f), R(0f, 360f));
            if (goods)
                for (int i = 0; i < 2; i++) Model("greek_amphora", p + new Vector3(-0.6f + i * 1.2f, 0.85f, -0.3f), R(0.55f, 0.7f), R(0f, 360f));
            else for (int i = 0; i < 3; i++) // amphorae and baskets
                plaster.B.AddLathe(new[] { new MeshBuilder.Ring(0.12f, 0f, 1, 0), new MeshBuilder.Ring(0.24f, 0.3f, 1, 0), new MeshBuilder.Ring(0.1f, 0.62f, 1, 0) }, 6,
                                   p + new Vector3(-0.8f + i * 0.8f, 0.85f, -0.3f), new Color(0.72f, 0.42f, 0.26f));
            PS2Spawn.BoxCollider(cols, p + new Vector3(0f, 0.5f, -0.3f), new Vector3(2.8f, 1f, 1.2f));
        }

        static void Tent(Vector3 p)
        {
            Color c = new Color(0.82f, 0.76f, 0.62f);
            if (Model("canvas_tent", p, 2.1f, R(-10f, 10f) + 90f))
            {
                PS2Spawn.BoxCollider(cols, p + Vector3.up * 0.9f, new Vector3(3.2f, 1.8f, 2.6f));
                return;
            }
            foreach (float s in new[] { -1f, 1f })
                cloth.B.AddBox(p + new Vector3(0f, 1.05f, s * 0.75f), new Vector3(3.2f, 0.06f, 2.3f), Quaternion.Euler(s * 48f, 0f, 0f), c);
            wood.B.AddBox(p + new Vector3(0f, 1.9f, 0f), new Vector3(3.4f, 0.08f, 0.08f), Quaternion.identity, Color.white);
            PS2Spawn.BoxCollider(cols, p + Vector3.up * 0.9f, new Vector3(3.2f, 1.8f, 2.2f));
        }
    }

    // =====================================================================================================================
    /// <summary>A townsman walking about the agora and the street (local to each game, nobody fights him).</summary>
    public class Wanderer : MonoBehaviour
    {
        public Vector3 Center;
        public float HalfX = 18f, HalfZ = 9f;
        Fighter f;
        Vector3 goal;
        float waitUntil;

        void Start() { f = GetComponent<Fighter>(); Pick(); f.WalkMode = true; }

        void Pick() => goal = Center + new Vector3(Random.Range(-HalfX, HalfX), 0f, Random.Range(-HalfZ, HalfZ));

        void Update()
        {
            if (f == null) return;
            if (Time.time < waitUntil) { f.Move(Vector3.zero); return; }
            Vector3 to = goal - transform.position; to.y = 0f;
            if (to.magnitude < 0.8f) { waitUntil = Time.time + Random.Range(2f, 6f); Pick(); f.Move(Vector3.zero); return; }
            f.Move(to.normalized * 0.6f);
            f.SetFacing(to);
        }
    }

    // =====================================================================================================================
    /// <summary>
    /// Runs the road: the escort follows the player (or forms the phalanx), the encounters wake up as the players come
    /// near them, the cities welcome the travellers and keep their progress, and in Sparta the letter reaches the
    /// ephors. A fallen player is not killed on the road: he goes down hurt and gets up again while the others cover him.
    /// </summary>
    public class JourneyDirector : MonoBehaviour
    {
        public static JourneyDirector Instance { get; private set; }
        public enum Stage { Travel, Delivering, Done, Failed }
        public Stage Now { get; private set; } = Stage.Travel;
        /// <summary>The farthest stop the local player has reached.</summary>
        public int Reached { get; private set; }
        public int Downs { get; private set; }

        public class Encounter
        {
            public int Index, Kind, Segment, Count;
            public float X;
            public bool Ambush, InCity, Started, Cleared;
            /// <summary>An ambush: a camp by the road (a fire, two tents) where they sit until the hoplites come near.</summary>
            public bool Camp, Awake;
            public Vector3 Fire, Back;
            public Transform Props;
            public string Name;
            public readonly List<Fighter> Foes = new List<Fighter>();
        }
        public readonly List<Encounter> Encounters = new List<Encounter>();
        public readonly List<Fighter> Ephors = new List<Fighter>();

        public static readonly string[] KindNames = { "EXPLORADORES PERSAS", "UNA PATRULLA PERSA", "LOS INMORTALES", "TEBANOS AL SERVICIO DE PERSIA", "BANDIDOS", "LA GUARDIA DE TEBAS" };
        static readonly int[][] Pools = { new[] { 0, 4, 1, 0 }, new[] { 3, 1, 4, 0 }, new[] { 1, 3, 0, 2 }, new[] { 2, 1, 4, 3 } };

        Fighter player;
        GameHUD hud;
        ArenaBootstrap boot;
        Gladiator.Net.NetSession hooked;
        Transform beacon;
        float statusTimer, barsTimer, cleanTimer, doneAt = -1f, downCooldown;
        readonly HashSet<Fighter> shownBars = new HashSet<Fighter>();
        readonly Dictionary<int, List<Fighter>> citizens = new Dictionary<int, List<Fighter>>();
        readonly Queue<string> lines = new Queue<string>();
        float lineAt;

        static Gladiator.Net.NetSession Net { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame ? n : null; } }
        bool Host => Net == null || Net.IsHost;

        public static readonly string[] EphorSpeech =
        {
            "EFORO: ¿UN MENSAJERO DE LAS TERMOPILAS? HABLA, ARISTODEMO.",
            "ARISTODEMO: LA CARTA DE LEONIDAS. EL PASO HA CAIDO. LOS PERSAS BAJAN AL SUR.",
            "EFORO: ENTONCES TODA GRECIA DEBE UNIRSE. EL ISTMO SERA NUESTRA MURALLA.",
            "HABEIS CUMPLIDO, HOPLITAS. ESPARTA NO OLVIDARA A LOS TRESCIENTOS.",
        };

        // ------------------------------------------------------------------ the messenger
        /// <summary>Aristodemus: the real one on the host (offline too), the host's copy on the others' games.</summary>
        public Fighter Messenger
        {
            get
            {
                if (boot != null && boot.Messenger != null) return boot.Messenger;
                if (msgCopy == null || !msgCopy)
                {
                    msgCopy = null;
                    foreach (var f in Fighter.All)
                        if (f != null && f != player && f.DisplayName == ArenaBootstrap.MessengerName && f.TeamId == player.TeamId) { msgCopy = f; break; }
                }
                return msgCopy;
            }
        }
        Fighter msgCopy, marked;
        Transform marker;
        bool msgSent;
        float msgBlockT, msgStrikeAt, msgCallAt, failAt = -1f;
        int msgWarn; // 0 none, 1 told at half, 2 told at a quarter
        public float MessengerLowest { get; private set; } = 1f;
        public bool MessengerWaiting { get; private set; }
        /// <summary>He has stopped for the night (out in the country after 20:00).</summary>
        public bool NightHalt { get; private set; }
        float msgNightAt;
        bool nightTold;

        float boundsT;
        /// <summary>Fell under the map, or out past the edge of the road into the hills: put back on the road (public for tests).</summary>
        public bool KeepOnMap(Fighter f)
        {
            if (f == null || !f.IsAlive || f.Controller == null || !f.Controller.enabled) return false; // a climber on a ladder is placed by hand
            Vector3 p = f.transform.position;
            float x = Mathf.Clamp(p.x, Journey.MapWest + 2f, Journey.MapEast - 2f);
            float cz = Journey.CenterZ(x), hw = Journey.HalfWidth(x);
            bool lost = p.y < -2f || Mathf.Abs(p.z - cz) > hw + 2f || p.x < Journey.MapWest - 1f || p.x > Journey.MapEast + 1f;
            if (!lost) return false;
            Vector3 back = Journey.OnRoad(x, Mathf.Clamp(p.z - cz, -(hw - 4f), hw - 4f));
            if (f.InActivity) f.StopActivity();
            f.Controller.enabled = false;
            f.transform.position = back + Vector3.up * 0.3f;
            f.Controller.enabled = true;
            if (f == player) hud?.ShowMessage("VUELVES AL CAMINO", 2f);
            Debug.Log($"[JOURNEY] {f.DisplayName} was off the map at {p}: back on the road at {back}");
            return true;
        }

        // ------------------------------------------------------------------ Megara: the night, then the siege
        public MegaraSiege Siege { get; private set; }
        /// <summary>The hoplites are in Megara and the siege has not been fought yet (alone; online the road goes on).</summary>
        public bool SiegePending => Net == null && !Journey.NoSiege && !Journey.SiegeWon && Reached == Journey.SiegeStop && Siege == null;
        bool megaraTold;

        IEnumerator SiegeSoon()
        {
            yield return new WaitForSeconds(4f);
            if (SiegePending) StartSiege();
        }

        /// <summary>Dawn in Megara: the gates shut and the Persian army comes up the road (public for tests).</summary>
        public void StartSiege()
        {
            if (Siege != null || boot == null) return;
            Journey.Hour = Journey.DayFrom;
            Siege = gameObject.AddComponent<MegaraSiege>();
            Siege.Init(this, boot, player, hud);
        }

        /// <summary>Where to go now, for the compass: the walls in the siege, the messenger, the next city, the ephors.</summary>
        void Objective()
        {
            var c = hud != null ? hud.Compass : null;
            if (c == null) return;
            var m = Messenger;
            float dm = m != null && player != null ? Flat(m.transform.position - player.transform.position) : 0f;
            if (Siege != null && Siege.Running) { c.Target = Siege.Objective; c.TargetName = "LA MURALLA"; }
            else if (m != null && m.IsAlive && (dm > 25f || SiegePending || NightHalt)) { c.Target = m.transform.position; c.TargetName = "ARISTODEMO"; }
            else if (Reached >= Journey.Stops.Length - 1) { c.Target = Journey.EphorsSpot; c.TargetName = "LOS EFOROS"; }
            else
            {
                var next = Journey.Stops[Mathf.Min(Reached + 1, Journey.Stops.Length - 1)];
                c.Target = Journey.OnRoad(next.X - next.HalfLen); c.TargetName = next.Name;
            }
        }

        // ------------------------------------------------------------------ camping (the I panel)
        /// <summary>The hoplites are camped (the clock runs on fast, everybody heals).</summary>
        public bool Camping { get; private set; }
        public int Camps { get; private set; }

        /// <summary>Why the hoplites cannot camp here and now (null: they can).</summary>
        public string CampBlock()
        {
            if (Net != null) return "SOLO EN LA PARTIDA SIN CONEXION";
            if (Now != Stage.Travel) return "AHORA NO";
            if (Camping) return "YA ESTAIS ACAMPADOS";
            if (player == null || !player.IsAlive || player.KnockedOut) return "AHORA NO";
            Vector3 p = player.transform.position;
            foreach (var f in Fighter.All)
                if (f != null && f.IsAlive && !f.KnockedOut && !f.Spectator && !f.Harmless && f.TeamId != player.TeamId && Flat(f.transform.position - p) < 40f) return "HAY ENEMIGOS CERCA";
            var m = boot != null ? boot.Messenger : null;
            if (m != null && Flat(m.transform.position - p) > 20f) return "REUNETE ANTES CON ARISTODEMO";
            return null;
        }

        string CampLine()
        {
            string key = GameInput.UsingGamepad ? "(A)" : "[" + InputBindings.Short(GameAction.Interact) + "]";
            bool night = Journey.IsNight(Journey.Hour);
            string clock = "HORA " + Journey.Clock(Journey.Hour) + (night ? "  (NOCHE)" : "");
            string why = CampBlock();
            string what = SiegePending ? "DORMIR EN MEGARA HASTA EL ALBA" : night ? "ACAMPAR HASTA LAS 8:00" : "ACAMPAR 2 HORAS";
            return clock + "      " + (why == null ? key + " " + what + ": TODOS RECUPERAN LA VIDA" : "ACAMPAR: " + why);
        }

        /// <summary>E in the I panel: camp here, if nothing stops it (public for tests).</summary>
        public void TryCamp()
        {
            string why = CampBlock();
            if (why != null) { hud?.ShowMessage("NO PODEIS ACAMPAR: " + why, 2.5f); return; }
            StartCoroutine(Camp());
        }

        IEnumerator Camp()
        {
            Camping = true;
            Camps++;
            if (hud != null) hud.InfoOpen = false;
            var m = boot != null ? boot.Messenger : null;
            Vector3 c = m != null ? m.transform.position : player.transform.position;
            bool city = Journey.CityAt(c.x) > 0;
            if (!city) yield return Gladiator.UI.ScreenCard.Interlude("load_camp", "LA NOCHE EN EL CAMINO", "LA ESCOLTA ACAMPA JUNTO AL FUEGO. MAÑANA, MAS CAMINO", 3.5f);
            // the fire just off the middle of the road, the tents beyond it (in a city: they sleep under a roof)
            float zc = Journey.CenterZ(c.x);
            float side = c.z >= zc ? 1f : -1f;
            Vector3 fire = new Vector3(c.x, 0.05f, zc + side * Mathf.Min(6f, Journey.HalfWidth(c.x) - 8f));
            Transform props = city ? null : RoadCamp.Build(fire, new Vector3(0f, 0f, side), false);
            // round the fire, sitting
            var party = new List<Fighter> { player };
            if (m != null && m.IsAlive) party.Add(m);
            if (boot != null) foreach (var a in boot.Allies) if (a != null && a.IsAlive) party.Add(a);
            for (int i = 0; i < party.Count; i++)
            {
                var f = party[i];
                float ang = (i + 0.5f) / party.Count * Mathf.PI * 2f;
                Vector3 at = fire + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 2.4f;
                if (f.Controller != null) f.Controller.enabled = false;
                f.transform.position = at;
                if (f.Controller != null) f.Controller.enabled = true;
                Vector3 look = fire - at; look.y = 0f;
                f.SetFacing(look);
                f.Move(Vector3.zero);
            }
            yield return null;
            yield return null;
            foreach (var f in party) if (f != null && f.IsAlive && !f.InActivity) f.TryActivity(Fighter.ActSitGround);

            bool megara = SiegePending;
            bool night = Journey.IsNight(Journey.Hour) || megara;
            float from = Journey.Hour;
            float hours = night ? (from >= Journey.DayFrom ? 24f - from + Journey.DayFrom : Journey.DayFrom - from) : 2f;
            hud?.ShowBanner(megara ? "NOCHE EN MEGARA" : night ? "NOCHE EN EL CAMINO" : "UN DESCANSO",
                            megara ? "DORMIS TRAS LAS MURALLAS HASTA EL ALBA" : night ? "ACAMPAIS JUNTO AL FUEGO HASTA EL AMANECER" : "DESCANSAIS DOS HORAS JUNTO AL FUEGO", new Color(1f, 0.8f, 0.25f));
            Debug.Log($"[JOURNEY] camp {Camps} at x={fire.x:0} from {Journey.Clock(from)} for {hours:0.0} h (night={night}, city={city})");
            // the hours go by in a few seconds (the sky turns over the camp)
            const float span = 4.5f;
            for (float t = 0f; t < span; t += Time.deltaTime)
            {
                Journey.Hour = (from + hours * Mathf.Clamp01(t / span)) % 24f;
                DayNightCycle.ForcedHour = Journey.Hour;
                yield return null;
            }
            Journey.Hour = (from + hours) % 24f;
            foreach (var f in party) if (f != null && f.IsAlive) f.Health.Heal(f.Health.Max);
            hud?.HideBanner();
            foreach (var f in party) if (f != null && f.InActivity) f.StopActivity();
            msgWarn = 0;
            Camping = false;
            nightTold = false;
            if (megara) StartSiege();
            else Say(night ? "ARISTODEMO: AMANECE. ¡EN MARCHA, HOPLITAS!" : "ARISTODEMO: BASTA DE DESCANSO. SIGAMOS.");
            Debug.Log($"[JOURNEY] camp over: {Journey.Clock(Journey.Hour)}, everybody healed");
            if (props != null) Destroy(props.gameObject, 60f); // the ashes stay a while behind them
        }

        /// <summary>Where the journey is: the messenger (the letter goes where he goes), or the player when he is not here.</summary>
        Vector3 TrackPos { get { var m = Messenger; return m != null ? m.transform.position : player.transform.position; } }

        public void Init(Fighter p, GameHUD h)
        {
            Instance = this;
            player = p;
            hud = h;
            boot = GetComponent<ArenaBootstrap>();
            player.Health.Unkillable = true; // on the road a fallen hoplite goes down hurt, he is not killed
            Reached = Journey.Checkpoint;
            Fighter.AnyHitResolved += OnKillPay;
            DayNightCycle.ForcedHour = Journey.Hour; // the sky follows the road's own clock
            RoadBuilder.PassRails(player.Controller); // the walkways' inner rails hold back the escort, not the player
            if (hud != null) { hud.InfoExtra = CampLine; hud.InfoAction = TryCamp; if (hud.Compass != null) hud.Compass.gameObject.SetActive(true); }
            if (SiegePending && Journey.Checkpoint == Journey.SiegeStop) StartCoroutine(SiegeSoon());
            int seed = Net != null ? Net.ArenaSeed : Random.Range(1, 1000000);
            if (Host) Plan(seed);
            if (Net == null && !RoadEvents.Off) gameObject.AddComponent<RoadEvents>().Init(this, boot, player, hud, seed); // the shepherd, the cart, the bandits behind the rocks
            // the ephors wait on the agora of Sparta
            var last = Journey.Stops[Journey.Stops.Length - 1];
            for (int i = 0; i < 5; i++)
            {
                var look = Prologue.SpartanLook("Eforo", 900 + i * 13);
                look.Helmet = false; look.HairColor = 4 + (i & 1); look.Beard = 3; look.Muscle = 0.4f;
                Vector3 at = Journey.EphorsSpot + new Vector3((i - 2) * 1.3f, 0f, (i == 2 ? 0.4f : 0f));
                var e = CharacterFactory.Create("Eforo", look, at, Quaternion.LookRotation(Vector3.back), 50);
                e.Harmless = true; e.Spectator = true; e.Health.Unkillable = true;
                Ephors.Add(e);
            }
            string from = Journey.Checkpoint == 0 ? "DESDE LAS TERMOPILAS" : "DESDE " + Journey.Stops[Journey.Checkpoint].Name;
            Say("CAPITULO I: EL CAMINO A ESPARTA", "ARISTODEMO LLEVA LA CARTA DE LEONIDAS " + from + " HASTA ESPARTA",
                "ESCOLTALO CON TUS COMPAÑEROS: SI ARISTODEMO CAE, LA CARTA SE PIERDE",
                "V / LT: FORMAR LA FALANGE  -  EL MENSAJERO MARCHA DETRAS DE LOS ESCUDOS");
            Debug.Log($"[JOURNEY] start checkpoint={Journey.Checkpoint} host={Host} encounters={Encounters.Count} escort={(boot != null ? boot.Allies.Count : 0)}");
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (hooked != null) hooked.GameMessage -= OnNet;
            Fighter.AnyHitResolved -= OnKillPay;
            DayNightCycle.ForcedHour = null;
        }

        /// <summary>Every enemy the player brings down on the road: a few drachmas for the kit (spent in Corinth).</summary>
        void OnKillPay(HitResult r)
        {
            if (Net != null || !r.Killed || r.Attacker != player || r.Target == null || r.Target.TeamId == player.TeamId) return;
            Corinth.Kit.AddDenarii(Corinth.DrachmasPerKill);
        }

        /// <summary>The host plans the encounters of this journey: three in every stretch, kinds and places by chance.</summary>
        void Plan(int seed)
        {
            var r = new System.Random(seed);
            int idx = 0;
            float startX = Journey.StartPos(Journey.Checkpoint).x;
            for (int seg = 0; seg < Journey.Stops.Length - 1; seg++)
            {
                var a = Journey.Stops[seg]; var b = Journey.Stops[seg + 1];
                float from = a.X + a.HalfLen + 45f, to = b.X - b.HalfLen - 45f;
                var pool = new List<int>(Pools[seg]);
                for (int i = pool.Count - 1; i > 0; i--) { int j = r.Next(i + 1); (pool[i], pool[j]) = (pool[j], pool[i]); }
                for (int k = 0; k < 3; k++)
                {
                    float x = Mathf.Lerp(from, to, (k + 0.5f) / 3f) + (float)(r.NextDouble() * 30.0 - 15.0);
                    if (Mathf.Abs(x - Journey.RiverX) < 25f) x = Journey.RiverX - 30f;
                    var e = new Encounter { Index = idx++, Kind = pool[k], Segment = seg, X = x, Ambush = r.NextDouble() < 0.3, Name = KindNames[pool[k]] };
                    e.Count = Size(e.Kind, seg);
                    if (e.Ambush) MakeCamp(e, r.NextDouble() < 0.5 ? -1f : 1f);
                    if (x < startX + 25f) e.Cleared = true; // behind us already
                    Encounters.Add(e);
                }
                if (seg + 1 == 1) // Thebes went over to the Persians: its guard waits on the agora
                {
                    var g = new Encounter { Index = idx++, Kind = 5, Segment = seg, X = b.X - 12f, InCity = true, Name = KindNames[5] };
                    g.Count = Size(5, seg);
                    if (g.X < startX + 25f) g.Cleared = true;
                    Encounters.Add(g);
                }
            }
        }

        /// <summary>The ambush waits in a camp beside the road: a fire, two tents, six men sitting round it (public for tests).</summary>
        public void MakeCamp(Encounter e, float side)
        {
            e.Ambush = true;
            e.Camp = true;
            e.Count = 6;
            float hwc = Journey.HalfWidth(e.X);
            e.Fire = new Vector3(e.X, 0.05f, Journey.CenterZ(e.X) + side * Mathf.Clamp(hwc - 7.5f, 4f, 10f)); // in sight of the road
            e.Back = new Vector3(0f, 0f, side);
        }

        int Size(int kind, int seg)
        {
            float scale = boot != null ? boot.WaveScale : 1f;
            int n = kind == 0 ? 4 + seg : kind == 1 ? 6 + seg : kind == 2 ? 4 + seg / 2 : kind == 3 ? 4 + seg : kind == 4 ? 5 + seg : 6;
            return Mathf.Min(16, Mathf.CeilToInt(n * scale));
        }

        void Say(params string[] msgs) { foreach (var m in msgs) lines.Enqueue(m); }

        // ------------------------------------------------------------------ encounters (the host)
        void StartEncounter(Encounter e)
        {
            e.Started = true;
            float hw = Journey.HalfWidth(e.X) - 4f;
            if (e.Camp) { e.Props = RoadCamp.Build(e.Fire, e.Back, true); Net?.Send("JCA", e.Fire.x.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + e.Fire.z.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + e.Back.z.ToString(System.Globalization.CultureInfo.InvariantCulture)); }
            for (int j = 0; j < e.Count; j++)
            {
                Vector3 pos;
                // every third one is after the letter (he comes with the others: nobody springs up beside the road)
                bool hunter = j % 3 == 2 && Messenger != null;
                if (e.Camp)
                {
                    // round the fire, on the logs and the ground, facing it
                    float a = (j + 0.5f) / e.Count * Mathf.PI * 2f;
                    pos = e.Fire + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2.3f;
                }
                else if (e.InCity)
                {
                    float cx = Journey.Stops[1].X;
                    pos = new Vector3(cx + Random.Range(-14f, 14f), 0.05f, (j % 2 == 0 ? 1f : -1f) * Random.Range(3f, 6f));
                }
                else
                {
                    float x = e.X + 24f + (j / 5) * 2.2f + Random.Range(0f, 2f);
                    float z = Journey.CenterZ(x) + Mathf.Lerp(-hw, hw, ((j % 5) + 0.5f) / 5f) + Random.Range(-1f, 1f);
                    pos = new Vector3(x, 0.05f, z);
                }
                Fighter f;
                switch (e.Kind)
                {
                    case 0: f = boot.SpawnPersian(pos, 1 + e.Segment / 2, j); break;
                    case 1: f = boot.SpawnPersian(pos, 2 + e.Segment / 2, j); break;
                    case 2: f = boot.SpawnPersian(pos, 4, j, true); break;
                    case 3: case 5: f = boot.SpawnGreekFoe(pos, j, 2 + e.Segment); break;
                    default: f = boot.SpawnBandit(pos, j, 1 + e.Segment); break;
                }
                Vector3 face = (e.Camp ? e.Fire : TrackPos) - pos; face.y = 0f;
                if (face.sqrMagnitude > 0.01f) f.transform.rotation = Quaternion.LookRotation(face);
                // every third one is after the letter: he goes for the messenger and nobody else
                if (hunter) { var ai = f.GetComponent<EnemyAI>(); if (ai != null) ai.OnlyTarget = Messenger; }
                if (e.Camp) { var ai = f.GetComponent<EnemyAI>(); if (ai != null) ai.enabled = false; } // asleep by the fire till the hoplites come
                e.Foes.Add(f);
            }
            if (e.Camp)
            {
                if (Net != null && Gladiator.Net.NetArena.Instance != null) Gladiator.Net.NetArena.Instance.AddBots(e.Foes);
                StartCoroutine(SitDown(e));
                Debug.Log($"[JOURNEY] encounter {e.Index} {e.Name}: a camp at x={e.Fire.x:0} z={e.Fire.z:0}, {e.Count} by the fire");
                return; // they are only there: the fight starts when they wake (WatchCamp)
            }
            if (Net != null && Gladiator.Net.NetArena.Instance != null) Gladiator.Net.NetArena.Instance.AddBots(e.Foes);
            Net?.Send("JEN", e.Index + "|" + (e.Ambush ? 1 : 0) + "|" + e.Name);
            Announce(e.Name, e.Ambush, e.InCity);
            if (!e.InCity && Messenger != null && e.Count >= 3) Say("¡VAN A POR ARISTODEMO!  ¡CUBRID AL MENSAJERO!");
            Debug.Log($"[JOURNEY] encounter {e.Index} {e.Name} x={e.X:0} count={e.Count} ambush={e.Ambush}");
        }

        /// <summary>The camp's men sit down round the fire (once they stand on the ground).</summary>
        IEnumerator SitDown(Encounter e)
        {
            for (int tries = 0; tries < 40 && !e.Awake; tries++)
            {
                bool all = true;
                foreach (var f in e.Foes)
                    if (f != null && f.IsAlive && !f.InActivity) { if (!f.TryActivity(Fighter.ActSitGround)) all = false; }
                if (all) yield break;
                yield return new WaitForSeconds(0.1f);
            }
        }

        /// <summary>A camp wakes when a hoplite (or the messenger) comes within <see cref="CampWakeRange"/> of the fire, or one of its men is hit.</summary>
        public const float CampWakeRange = 18f;
        void WatchCamp(Encounter e)
        {
            bool wake = false;
            foreach (var f in Players()) if (f != null && Flat(f.transform.position - e.Fire) < CampWakeRange) wake = true;
            var m = boot != null ? boot.Messenger : null;
            if (m != null && Flat(m.transform.position - e.Fire) < CampWakeRange) wake = true;
            // the letter goes by level with the camp: they have seen it
            if (m != null && Mathf.Abs(m.transform.position.x - e.Fire.x) < 28f) wake = true;
            foreach (var f in e.Foes) if (f != null && (!f.IsAlive || f.Health.Current < f.Health.Max - 0.01f)) wake = true;
            if (wake) WakeCamp(e);
        }

        /// <summary>The camp is up: to arms against the hoplites (public for tests).</summary>
        public void WakeCamp(Encounter e)
        {
            if (e.Awake) return;
            e.Awake = true;
            foreach (var f in e.Foes)
            {
                if (f == null || !f.IsAlive) continue;
                if (f.InActivity) f.StopActivity();
                var ai = f.GetComponent<EnemyAI>();
                if (ai != null) ai.enabled = true;
            }
            Net?.Send("JEN", e.Index + "|1|" + e.Name);
            Announce(e.Name, true, false);
            if (Messenger != null) Say("¡VAN A POR ARISTODEMO!  ¡CUBRID AL MENSAJERO!");
            Debug.Log($"[JOURNEY] encounter {e.Index} {e.Name}: the camp wakes");
        }

        void Announce(string name, bool ambush, bool city)
        {
            if (city) Say("¡" + name + " OS CIERRA EL PASO!");
            else hud?.ShowMessage(ambush ? "¡EMBOSCADA!  ¡" + name + " SALEN DE SU CAMPAMENTO!" : "¡" + name + " EN EL CAMINO!", 3f);
            lineAt = Time.time + 3f;
        }

        void ClearEncounter(Encounter e, bool tell = true)
        {
            e.Cleared = true;
            if (tell) Net?.Send("JCL", e.Index.ToString());
            hud?.ShowMessage(e.InCity ? "¡LA GUARDIA TEBANA HUYE!  SEGUID AL SUR" : "¡CAMINO DESPEJADO!", 2.5f);
            lineAt = Time.time + 2.5f;
            if (player != null) player.Health.Heal(player.Health.Max * 0.4f); // a breath after the fight
            if (Host && boot != null) foreach (var a in boot.Allies) if (a != null && a.IsAlive) a.Health.Heal(a.Health.Max);
            if (Host && boot != null && boot.Messenger != null && boot.Messenger.IsAlive) boot.Messenger.Health.Heal(boot.Messenger.Health.Max * 0.35f);
            msgWarn = 0;
            Debug.Log($"[JOURNEY] encounter {e.Index} cleared");
        }

        /// <summary>The players' positions (for the encounters to wake up): the local one and the others' hoplites.</summary>
        float LeadX()
        {
            float x = Mathf.Max(player.transform.position.x, TrackPos.x);
            var av = Net != null ? GetComponent<Gladiator.Net.NetAvatars>() : null;
            if (av != null) foreach (var r in av.Remotes) if (r != null && r.Fighter != null) x = Mathf.Max(x, r.Fighter.transform.position.x);
            return x;
        }

        // ------------------------------------------------------------------ the end
        public void Deliver(bool tell = true)
        {
            if (Now != Stage.Travel) return;
            Now = Stage.Delivering;
            if (tell) Net?.Send("JDL", "1");
            StartCoroutine(Speak());
        }

        IEnumerator Speak()
        {
            lines.Clear();
            string who = null;
            for (int li = 0; li < EphorSpeech.Length; li++)
            {
                string line = EphorSpeech[li], said = line;
                if (DialogueBox.Split(line, out var sp, out var tx)) { who = sp; said = tx; }
                if (hud != null && hud.Dialogue != null && who != null) hud.Dialogue.Say(who, said, 3.4f, li < EphorSpeech.Length - 1);
                else hud?.ShowMessage(line, 3.4f);
                foreach (var e in Ephors) if (e != null && player != null) { Vector3 to = TrackPos - e.transform.position; to.y = 0f; if (to.sqrMagnitude > 0.01f) e.SetFacing(to); }
                yield return DialogueBox.Wait(hud != null ? hud.Dialogue : null, 3.5f);
            }
            Now = Stage.Done;
            doneAt = Time.unscaledTime;
            Journey.Save(0); // the next journey starts again from the pass
            hud?.SetStatus("");
            hud?.ShowBanner("FIN DEL CAPITULO I", "ARISTODEMO HA LLEVADO LA CARTA A ESPARTA        E / ENTER  -  (A): volver", new Color(1f, 0.8f, 0.25f));
            Gladiator.UI.ScreenCard.Still("ch_end", "FIN DEL CAPITULO I", "ARISTODEMO HA LLEVADO LA CARTA DE LEONIDAS A ESPARTA", Net == null && !Corinth.SkipStay ? (GameInput.UsingGamepad ? "(A)  ENTRAR EN ESPARTA" : "E / ENTER  ENTRAR EN ESPARTA") : (GameInput.UsingGamepad ? "(A)  VOLVER" : "E / ENTER  VOLVER"));
            Debug.Log("[JOURNEY] the letter reached the ephors: end of chapter I");
            Gladiator.Progression.Experience.Gain(300, "la carta llega a Esparta");
        }

        /// <summary>Aristodemus fell: the letter is lost. Back to the last city a moment later (online: everybody).</summary>
        public void Fail(bool tell = true) => Fail("¡ARISTODEMO HA CAIDO!", "LA CARTA DE LEONIDAS SE HA PERDIDO", tell);

        public void Fail(string title, string why, bool tell = true)
        {
            if (Now != Stage.Travel) return;
            Now = Stage.Failed;
            failAt = Time.unscaledTime;
            if (tell) Net?.Send("JFL", "1");
            lines.Clear();
            if (Phalanx.Instance != null) Phalanx.Instance.Break(title);
            string back = Journey.Checkpoint == 0 ? "LAS TERMOPILAS" : Journey.Stops[Journey.Checkpoint].Name;
            hud?.SetStatus("");
            hud?.ShowBanner(title, why + ".  VOLVEIS A " + back, new Color(0.9f, 0.2f, 0.15f));
            Debug.Log("[JOURNEY] " + title + " " + why + ": back to checkpoint " + Journey.Checkpoint);
        }

        /// <summary>After a fall: the road again from the last city (online the host starts it for everybody).</summary>
        void Retry()
        {
            if (leaving) return;
            var net = Net;
            if (net != null) { if (net.IsHost) { leaving = true; net.StartArena(false, false, Gladiator.Net.NetSession.ModeRoad, Journey.Checkpoint); } return; }
            leaving = true;
            Journey.StartOffline(Journey.Checkpoint);
        }

        /// <summary>A line of the story for everybody (the host's game decides what the messenger says).</summary>
        void Shout(string line)
        {
            hud?.ShowMessage(line, 3f);
            lineAt = Time.time + 3f;
            Net?.Send("JSY", line);
        }

        /// <summary>Corinth: the isthmus is shut until the escort from Sparta comes; the hoplites wait in the city.</summary>
        IEnumerator IntoCorinth()
        {
            Say("ARISTODEMO: EL ISTMO ESTA CERRADO. NADIE PASA HASTA QUE LLEGUE LA ESCOLTA DE ESPARTA.",
                "ARISTODEMO: LLEGARA AL AMANECER. ESPERAREMOS EN CORINTO, EN EL GIMNASIO.",
                "ARISTODEMO: COMPRA EQUIPO, DESCANSA, AYUDA A LA CIUDAD. CUANDO QUIERAS PARTIR, BUSCAME ALLI.");
            Debug.Log("[JOURNEY] Corinth: the hoplites stay in the city");
            while (lines.Count > 0) yield return null;
            yield return new WaitForSeconds(3.6f);
            if (leaving) yield break;
            leaving = true;
            hud?.ShowBanner("CORINTO", "LA CIUDAD DEL ISTMO.  TIENES " + Corinth.Kit.Denarii + " DRACMAS", new Color(1f, 0.8f, 0.25f));
            yield return new WaitForSeconds(2.2f);
            Corinth.Enter();
        }

        bool leaving;
        void Leave()
        {
            if (leaving) return;
            leaving = true;
            Journey.Active = false;
            var net = Net;
            if (net != null) { if (net.IsHost) net.BackToLobby(); return; } // together: back to the room
            // the letter delivered: into Sparta (a living city), the ephors' guests until the player goes home
            if (Now == Stage.Done && !Corinth.SkipStay) { Corinth.Enter(GreekCity.Sparta); return; }
            Gladiator.UI.TitleScreen.BackToTitle(); // no ludus in Road to Sparta: back to the title
        }

        void OnNet(int from, string type, string payload)
        {
            var a = payload.Split(new[] { '|' }, 3);
            switch (type)
            {
                case "JEN":
                    if (Host || a.Length < 3) return;
                    Announce(a[2], a[1] == "1", a[2] == KindNames[5]);
                    break;
                case "JCA":
                    if (Host) return;
                    {
                        var c = payload.Split('|');
                        var ic = System.Globalization.CultureInfo.InvariantCulture;
                        if (c.Length >= 3 && float.TryParse(c[0], System.Globalization.NumberStyles.Float, ic, out float fx) && float.TryParse(c[1], System.Globalization.NumberStyles.Float, ic, out float fz)
                            && float.TryParse(c[2], System.Globalization.NumberStyles.Float, ic, out float bz))
                            RoadCamp.Build(new Vector3(fx, 0.05f, fz), new Vector3(0f, 0f, bz), true);
                    }
                    break;
                case "JCL":
                    if (Host) return;
                    ClearEncounter(new Encounter { InCity = false }, false);
                    break;
                case "JDL":
                    Deliver(false);
                    break;
                case "JFL":
                    Fail(false);
                    break;
                case "JSY":
                    if (Host) return;
                    hud?.ShowMessage(payload, 3f);
                    lineAt = Time.time + 3f;
                    break;
            }
        }

        // ------------------------------------------------------------------ every frame
        void Update()
        {
            var n = Gladiator.Net.NetSession.Instance;
            if (n != hooked) { if (hooked != null) hooked.GameMessage -= OnNet; hooked = n; if (n != null) n.GameMessage += OnNet; }
            if (player == null) return;
            Vector3 p = player.transform.position;
            float dt = Time.deltaTime;

            // the lines of the story, one after the other
            if (lines.Count > 0 && Time.time >= lineAt) { hud?.ShowMessage(lines.Dequeue(), 3.2f); lineAt = Time.time + 3.3f; }

            // hurt to the ground, not killed: up again a moment later with some strength back
            downCooldown -= dt;
            if (player.IsAlive && player.Health.Current <= 1.01f && !player.KnockedOut && downCooldown <= 0f && !Gladiator.Net.NetDuel.InDuel)
            {
                Vector3 back = -player.transform.forward;
                if (player.KnockDown(back, 5f))
                {
                    player.Health.Heal(player.Health.Max * 0.45f);
                    Downs++;
                    downCooldown = 6f;
                    // Dienekes, at the head of the escort, shouts it (his portrait in the talking box)
                    Fighter lead = null;
                    if (boot != null) foreach (var a in boot.Allies) if (a != null && a.IsAlive && a.DisplayName == "Dienekes") { lead = a; break; }
                    hud?.ShowMessage(lead != null ? "DIENEKES: ¡AGUANTA, ESPARTANO! LA ESCOLTA TE CUBRE." : "¡CAES HERIDO!  TUS COMPAÑEROS TE CUBREN", 3f);
                    Debug.Log("[JOURNEY] player down " + Downs);
                }
            }

            if (!Camping && Now == Stage.Travel)
            {
                Journey.Hour = (Journey.Hour + dt * Journey.MinutesPerSecond / 60f) % 24f;
                if (!nightTold && Net == null && !Journey.NoNight && Journey.IsNight(Journey.Hour)) { nightTold = true; Say("CAE LA NOCHE.  ABRE EL PANEL (" + InputBindings.Short(GameAction.Info) + ") PARA ACAMPAR"); }
                if (!Journey.IsNight(Journey.Hour)) nightTold = false;
            }
            DayNightCycle.ForcedHour = Journey.Hour;
            // nobody is lost under the map or inside a mountain: back onto the road
            if ((boundsT -= dt) <= 0f)
            {
                boundsT = 0.5f;
                KeepOnMap(player);
                if (Host && boot != null) { foreach (var a in boot.Allies) KeepOnMap(a); KeepOnMap(boot.Messenger); }
            }
            if (Now == Stage.Failed) { if (Time.unscaledTime - failAt > 5f) Retry(); return; }
            if (Host) HostUpdate(dt);
            Mark();
            Cities(p);
            if ((statusTimer -= dt) <= 0f) { statusTimer = 0.5f; Status(p); }
            if ((barsTimer -= dt) <= 0f) { barsTimer = 1f; Bars(p); }
            if ((cleanTimer -= dt) <= 0f) { cleanTimer = 3f; Clean(p); }
            if (Now == Stage.Done && Time.unscaledTime - doneAt > 1.5f && (GameInput.ConfirmPressed || GameInput.InteractPressed)) Leave();
        }

        void HostUpdate(float dt)
        {
            if (Camping) { var cm = boot != null ? boot.Messenger : null; if (cm != null) cm.Move(Vector3.zero); return; }
            float lead = LeadX();
            foreach (var e in Encounters)
            {
                if (e.Cleared) continue;
                // a camp is there already when it comes into sight; the others come down the road
                if (!e.Started) { if (lead > e.X - (e.Camp ? 85f : e.InCity ? 20f : 32f) && lead < e.X + 60f) StartEncounter(e); continue; }
                if (e.Camp && !e.Awake) WatchCamp(e);
                bool any = false;
                foreach (var f in e.Foes) if (f != null && f.IsAlive) { any = true; break; }
                if (!any) ClearEncounter(e);
            }
            MessengerMarch(dt);
            if (Now == Stage.Failed) return;
            if (Siege != null && Siege.Running) return; // the siege places the hoplites on the walls
            Escort(dt);
        }

        /// <summary>The players' hoplites (the local one and the others').</summary>
        List<Fighter> Players()
        {
            var l = new List<Fighter> { player };
            var av = Net != null ? GetComponent<Gladiator.Net.NetAvatars>() : null;
            if (av != null) foreach (var r in av.Remotes) if (r != null && r.Fighter != null) l.Add(r.Fighter);
            return l;
        }

        /// <summary>
        /// The host's Aristodemus: he marches along the road at a walk, behind the shields when the phalanx is formed,
        /// waits for the hoplites when they fall behind and while a fight is on, keeps his shield up and hits back when a
        /// Persian reaches him, and gives the letter to the ephors himself. If he falls, the letter is lost.
        /// </summary>
        void MessengerMarch(float dt)
        {
            var m = boot != null ? boot.Messenger : null;
            if (m == null) return;
            if (Net != null && !msgSent && Gladiator.Net.NetArena.Instance != null) { msgSent = true; Gladiator.Net.NetArena.Instance.AddBots(new[] { m }); }
            if (!m.IsAlive) { Fail(); return; }
            MessengerLowest = Mathf.Min(MessengerLowest, m.Health.Current / m.Health.Max);
            Vector3 mp = m.transform.position;
            MessengerWaiting = false;

            float frac = m.Health.Current / m.Health.Max;
            if (msgWarn < 1 && frac < 0.5f) { msgWarn = 1; Shout("¡ARISTODEMO ESTA HERIDO!  ¡PROTEGED AL MENSAJERO!"); }
            else if (msgWarn < 2 && frac < 0.25f) { msgWarn = 2; Shout("ARISTODEMO: ¡NO AGUANTO MAS!  ¡A MI, HOPLITAS!"); }

            if (Now != Stage.Travel)
            {
                m.Move(Vector3.zero); m.SetBlock(false);
                Vector3 toE = Journey.EphorsSpot - mp; toE.y = 0f;
                if (toE.sqrMagnitude > 0.01f) m.SetFacing(toE);
                return;
            }

            // a Persian at him: shield up (with a breath now and then), back off, and the sword when he is close
            Fighter foe = null; float fd = 999f;
            foreach (var f in Fighter.All)
            {
                if (f == null || !f.IsAlive || f.TeamId == m.TeamId || f.Spectator || f.Harmless || f.KnockedOut) continue;
                float d = Flat(f.transform.position - mp);
                if (d < fd) { fd = d; foe = f; }
            }
            if (foe != null && fd < 7f)
            {
                MessengerWaiting = true;
                Vector3 to = foe.transform.position - mp; to.y = 0f;
                m.SetFacing(to);
                msgBlockT += dt;
                bool guard = fd < 4.5f && (msgBlockT % 2.6f) < 1.3f;
                if (fd < 2.3f && !guard && Time.time >= msgStrikeAt && m.State == FighterState.Idle)
                {
                    msgStrikeAt = Time.time + Random.Range(1.2f, 2f);
                    m.TryAttack(AttackType.Light);
                }
                else m.SetBlock(guard);
                // back towards the nearest friend
                Vector3 back = -to.normalized;
                Fighter friend = null; float best = 999f;
                foreach (var f in Players()) if (f != null && f.IsAlive && !f.KnockedOut) { float d = Flat(f.transform.position - mp); if (d < best) { best = d; friend = f; } }
                if (friend != null && best > 2f) { Vector3 tf = friend.transform.position - mp; tf.y = 0f; back = (back + tf.normalized).normalized; }
                m.Move(fd < 4f ? back * 0.5f : Vector3.zero);
                return;
            }
            m.SetBlock(false);
            msgBlockT = 0f;

            // night: he will not go on in the dark out in the country (in a city he walks on); camp, and on at 8:00
            if (Net == null && !Journey.NoNight && Journey.IsNight(Journey.Hour) && Journey.CityAt(mp.x) <= 0 && Reached < Journey.Stops.Length - 1)
            {
                MessengerWaiting = true;
                NightHalt = true;
                m.Move(Vector3.zero);
                Vector3 tw = player.transform.position - mp; tw.y = 0f;
                if (tw.sqrMagnitude > 0.01f) m.SetFacing(tw);
                if (Time.time >= msgNightAt)
                {
                    msgNightAt = Time.time + 18f;
                    Shout("ARISTODEMO: ES DE NOCHE. NO SEGUIRE A OSCURAS: ACAMPEMOS  (" + InputBindings.Short(GameAction.Info) + ": ACAMPAR)");
                }
                return;
            }
            NightHalt = false;

            // Megara: they sleep here; at dawn the Persians come (then he keeps to the agora while the walls hold)
            if (SiegePending || Siege != null && Siege.Running)
            {
                Vector3 agora = Journey.OnRoad(Journey.Stops[Journey.SiegeStop].X + 8f);
                if (!megaraTold && Siege == null)
                {
                    megaraTold = true;
                    Shout("ARISTODEMO: PASAREMOS LA NOCHE EN MEGARA. DESCANSA  (" + InputBindings.Short(GameAction.Info) + ": DORMIR)  Y PARTIREMOS AL ALBA.");
                }
                MessengerWaiting = true;
                Vector3 ga = agora - mp; ga.y = 0f;
                if (ga.magnitude > 1.5f) { m.Move(ga.normalized * 0.62f); m.SetFacing(ga); }
                else m.Move(Vector3.zero);
                return;
            }

            // a fight on the road: he waits where he is until it is over (a camp still asleep is no fight yet)
            foreach (var e in Encounters)
            {
                if (!e.Started || e.Cleared || e.Camp && !e.Awake) continue;
                foreach (var f in e.Foes)
                    if (f != null && f.IsAlive && Flat(f.transform.position - mp) < 45f) { MessengerWaiting = true; m.Move(Vector3.zero); return; }
            }

            // the wolves, the bandits sprung from the rocks: the same
            if (RoadEvents.Instance != null && RoadEvents.Instance.FightNear(mp, 40f)) { MessengerWaiting = true; m.Move(Vector3.zero); return; }

            // the hoplites: are they with him?
            float nearest = 999f, ahead = -999f;
            foreach (var f in Players())
            {
                if (f == null) continue;
                nearest = Mathf.Min(nearest, Flat(f.transform.position - mp));
                ahead = Mathf.Max(ahead, f.transform.position.x - mp.x);
            }

            Vector3 goal; float pace = 0.62f;
            var ph = Phalanx.Instance;
            if (ph != null && ph.Active && ph.Leader != null)
            {
                // behind the two ranks of shields; if he is in front of them, round the flank first (not through the men)
                Vector3 L = ph.Leader.transform.position, fr = ph.Front, rt = Vector3.Cross(Vector3.up, fr);
                float halfW = 1.2f;
                foreach (var mem in ph.Members) { var sl = ph.SlotOf(mem); if (sl != null) halfW = Mathf.Max(halfW, Mathf.Abs(Vector3.Dot(sl.Value - L, rt))); }
                halfW += 1.7f;
                Vector3 rel = mp - L; rel.y = 0f;
                float along = Vector3.Dot(rel, fr), side = Vector3.Dot(rel, rt);
                float rear = -(Phalanx.RankGap * 2f + 1.8f);
                if (along > rear + 1.2f)
                {
                    float sgn = side >= 0f ? 1f : -1f;
                    goal = Mathf.Abs(side) < halfW - 0.4f
                        ? L + rt * sgn * halfW + fr * Mathf.Max(along, 0f)   // out to the side
                        : L + rt * sgn * halfW + fr * rear;                   // down the flank
                }
                else goal = L + fr * rear;
                pace = 1f;
            }
            else if (Reached >= Journey.Stops.Length - 1 && mp.x > Journey.Stops[Journey.Stops.Length - 1].X - 20f)
                goal = Journey.EphorsSpot + Vector3.back * 2.2f;
            else
            {
                if (nearest > 16f && ahead < 0f)
                {
                    // left alone: he waits for them
                    MessengerWaiting = true;
                    m.Move(Vector3.zero);
                    Vector3 tw = Vector3.left; foreach (var f in Players()) if (f != null) { tw = f.transform.position - mp; tw.y = 0f; break; }
                    if (tw.sqrMagnitude > 0.01f) m.SetFacing(tw);
                    if (Time.time >= msgCallAt) { msgCallAt = Time.time + 14f; Shout("ARISTODEMO: ¡HOPLITAS, NO OS QUEDEIS ATRAS!"); }
                    return;
                }
                goal = Journey.OnRoad(mp.x + 6f);
                if (ahead > 10f) pace = 0.85f; // they went on: he hurries after them
            }
            Vector3 g = goal - mp; g.y = 0f;
            float dist = g.magnitude;
            if (dist > 0.8f)
            {
                m.Move(g / dist * (ph != null && ph.Active ? Mathf.Clamp(dist / 3f, 0.35f, 1f) : pace));
                m.SetFacing(g);
            }
            else m.Move(Vector3.zero);

            // the ephors: he hands them the letter himself
            if (Reached >= Journey.Stops.Length - 1 && Flat(Journey.EphorsSpot + Vector3.back * 2.2f - mp) < 2.5f) Deliver();
        }

        /// <summary>A gold mark over the messenger, so the hoplites always find him.</summary>
        void Mark()
        {
            var m = Messenger;
            if (m == marked && marker != null) { if (m != null && !m.IsAlive) marker.gameObject.SetActive(false); else if (marker != null) marker.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World); return; }
            if (marker != null) Destroy(marker.gameObject);
            marked = m;
            if (m == null) return;
            marker = new GameObject("MessengerMark").transform;
            marker.SetParent(m.transform, false);
            marker.localPosition = new Vector3(0f, 2.55f, 0f);
            var go = PS2Spawn.Box(marker, "Gem", new Vector3(0.22f, 0.22f, 0.22f), Vector3.zero, PS2Materials.Flat(new Color(1f, 0.82f, 0.25f), 0f), Quaternion.Euler(45f, 0f, 45f));
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>The escort: around the messenger (two before him, two beside, two behind), into the fight when enemies come near, catching up if left behind.</summary>
        void Escort(float dt)
        {
            if (boot == null) return;
            var ph = Phalanx.Instance;
            Vector3 lp = TrackPos;
            Vector3 fwd = Journey.Tangent(lp.x), right = Vector3.Cross(Vector3.up, fwd);
            for (int i = 0; i < boot.Allies.Count; i++)
            {
                var a = boot.Allies[i];
                if (a == null || !a.IsAlive) continue;
                a.Health.Heal(1f * dt);
                if (ph != null && ph.Has(a)) continue; // the phalanx moves him
                var ai = a.GetComponent<EnemyAI>();
                Vector3 ap = a.transform.position;
                float near = 999f;
                foreach (var f in Fighter.All)
                {
                    if (f == null || !f.IsAlive || f.TeamId == a.TeamId || f.Spectator || f.KnockedOut) continue;
                    near = Mathf.Min(near, Mathf.Min(Flat(f.transform.position - ap), Flat(f.transform.position - lp) + 2f));
                }
                if (near < 13f) { if (ai != null && !ai.enabled) ai.enabled = true; continue; }
                if (ai != null && ai.enabled) { ai.enabled = false; a.SetBlock(false); a.SetCharge(false); }
                Vector3 slot = lp + ArenaBootstrap.EscortSlot(i, fwd, right);
                Vector3 to = slot - ap; to.y = 0f;
                float d = to.magnitude;
                if (d > 45f)
                {
                    // left far behind (or stuck): he catches up
                    a.Controller.enabled = false; a.transform.position = slot + Vector3.up * 0.05f; a.Controller.enabled = true;
                    continue;
                }
                if (d > 0.7f)
                {
                    Vector3 way = to / d;
                    // a low wall, a rock or a cart in the way: over it, or round it
                    if (d > 1.5f && Physics.Raycast(ap + Vector3.up * 0.3f, way, out RaycastHit wall, a.Radius + 0.6f, Ragdoll.WorldMask, QueryTriggerInteraction.Ignore)
                        && wall.normal.y < 0.6f && wall.collider.GetComponentInParent<Fighter>() == null && !a.TryTraverse(way))
                    {
                        Vector3 along = Vector3.Cross(Vector3.up, wall.normal); along.y = 0f;
                        if (Vector3.Dot(along, way) < 0f) along = -along;
                        way = (along.normalized + way * 0.15f).normalized;
                    }
                    a.Move(way * (d > 5f ? 1f : 0.65f)); a.SetFacing(way);
                    // not getting any nearer for a while (walled in): he finds his way round out of sight
                    if (!stuckAt.TryGetValue(a, out var st) || Flat(ap - st.p) > 0.8f || d < 2.5f) stuckAt[a] = (ap, Time.time);
                    else if (Time.time - st.t > 3.5f && d > 2.5f && !Physics.CheckCapsule(slot + Vector3.up * 0.5f, slot + Vector3.up * 1.5f, 0.35f, Ragdoll.WorldMask, QueryTriggerInteraction.Ignore))
                    {
                        a.Controller.enabled = false; a.transform.position = slot + Vector3.up * 0.05f; a.Controller.enabled = true;
                        stuckAt.Remove(a);
                    }
                }
                else { a.Move(Vector3.zero); a.SetFacing(fwd); stuckAt.Remove(a); }
            }
        }

        readonly Dictionary<Fighter, (Vector3 p, float t)> stuckAt = new Dictionary<Fighter, (Vector3 p, float t)>();

        void Cities(Vector3 p)
        {
            float mx = TrackPos.x; // the city is reached when the letter is in it
            for (int i = Reached + 1; i < Journey.Stops.Length; i++)
            {
                var s = Journey.Stops[i];
                if (mx < s.X - s.HalfLen + 2f) break;
                Reached = i;
                PurgeDead();
                if (i < Journey.Stops.Length - 1) { Journey.Checkpoint = Mathf.Max(Journey.Checkpoint, i); Journey.Save(i); }
                Say(s.Intro);
                if (i == Corinth.StopIndex && Net == null && !Corinth.SkipStay && !Corinth.Stayed) StartCoroutine(IntoCorinth());
                if (!s.Hostile)
                {
                    player.Health.Heal(player.Health.Max);
                    if (Host && boot != null) foreach (var a in boot.Allies) if (a != null && a.IsAlive) a.Health.Heal(a.Health.Max);
                    if (Host && boot != null && boot.Messenger != null && boot.Messenger.IsAlive) boot.Messenger.Health.Heal(boot.Messenger.Health.Max);
                    msgWarn = 0;
                }
                if (i == Journey.Stops.Length - 1) Beacon(Journey.EphorsSpot);
                Debug.Log($"[JOURNEY] reached {s.Name} (checkpoint {Journey.Checkpoint})");
            }
            // the townsfolk come out when the travellers are near, and go in when they are far
            for (int i = 1; i < Journey.Stops.Length; i++)
            {
                var s = Journey.Stops[i];
                float d = Mathf.Abs(p.x - s.X);
                bool have = citizens.ContainsKey(i);
                if (!have && d < 160f) citizens[i] = SpawnCitizens(i);
                else if (have && d > 240f) { foreach (var c in citizens[i]) if (c != null) Destroy(c.gameObject); citizens.Remove(i); }
            }
        }

        static readonly Color[] Chitons = { new Color(0.9f, 0.88f, 0.8f), new Color(0.8f, 0.62f, 0.3f), new Color(0.62f, 0.3f, 0.22f), new Color(0.45f, 0.5f, 0.6f), new Color(0.55f, 0.6f, 0.4f) };

        List<Fighter> SpawnCitizens(int city)
        {
            var list = new List<Fighter>();
            var s = Journey.Stops[city];
            var r = new System.Random(city * 97);
            int n = city == 1 ? 5 : 9; // Thebes keeps its people indoors
            for (int i = 0; i < n; i++)
            {
                var look = CharacterAppearance.Random(r, true);
                look.Name = "Ciudadano";
                look.Helmet = false;
                look.Outfit = 1 + (i % 2);
                look.ClothOverride = Chitons[r.Next(Chitons.Length)];
                if (i % 4 == 0) { look.HairColor = 4 + (i & 1); look.Beard = look.Femininity > 0.5f ? 0 : 3; }
                Vector3 at = new Vector3(s.X + (float)(r.NextDouble() * 30.0 - 15.0), 0.05f, (float)(r.NextDouble() * 10.0 - 5.0));
                var c = CharacterFactory.Create(look.Femininity > 0.5f ? "Ciudadana" : "Ciudadano", look, at, Quaternion.Euler(0f, r.Next(360), 0f), 50);
                c.Harmless = true; c.Spectator = true; c.Health.Unkillable = true;
                var w = c.gameObject.AddComponent<Wanderer>();
                w.Center = new Vector3(s.X, 0f, 1f); w.HalfX = Mathf.Min(s.HalfLen - 8f, 26f); w.HalfZ = 4f;
                list.Add(c);
            }
            return list;
        }

        void Beacon(Vector3 at)
        {
            if (beacon != null) return;
            beacon = new GameObject("EphorsBeacon").transform;
            beacon.position = at + Vector3.forward * 2.5f;
            var go = PS2Spawn.Box(beacon, "Light", new Vector3(0.5f, 12f, 0.5f), new Vector3(0, 6f, 0), PS2Materials.Flat(new Color(1f, 0.85f, 0.3f), 0f));
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>The rivals as this game has them: the real ones (host, offline) or the host's copies.</summary>
        List<Fighter> Rivals()
        {
            var l = new List<Fighter>();
            if (Net != null && !Net.IsHost && Gladiator.Net.NetArena.Instance != null) return Gladiator.Net.NetArena.Instance.Rivals;
            if (boot != null) foreach (var e in boot.Enemies) if (e != null) l.Add(e);
            return l;
        }

        void Status(Vector3 p)
        {
            if (hud == null || Now == Stage.Done) return;
            Objective();
            if (Siege != null && Siege.Running) return; // the siege writes its own line
            if (Now == Stage.Delivering) { hud.SetStatus("LOS EFOROS LEEN LA CARTA"); return; }
            int alive = 0, total = 0;
            foreach (var f in Rivals()) { if (f == null || Flat(f.transform.position - p) > 45f) continue; total++; if (f.IsAlive) alive++; }
            string ph = Phalanx.Instance != null && (Phalanx.Instance.Active && Phalanx.Instance.Leader == player || Phalanx.Instance.LocalLeads) ? "   [FALANGE]" : "";
            var m = Messenger;
            string ms = m == null ? "" : !m.IsAlive ? "   ARISTODEMO HA CAIDO" :
                $"   ARISTODEMO {Mathf.CeilToInt(100f * m.Health.Current / Mathf.Max(1f, m.Health.Max))}%" + (Flat(m.transform.position - p) > 25f ? $" (A {Flat(m.transform.position - p):0} M)" : "");
            if (alive > 0) { hud.SetStatus($"¡LUCHA!   ENEMIGOS {alive}/{total}{ms}{ph}"); return; }
            if (Reached >= Journey.Stops.Length - 1) { hud.SetStatus("ESPARTA:  ACOMPAÑA A ARISTODEMO HASTA LOS EFOROS" + ms + ph); return; }
            Vector3 tp = TrackPos;
            int city = Journey.CityAt(tp.x);
            var next = Journey.Stops[Mathf.Min(Reached + 1, Journey.Stops.Length - 1)];
            float d = Mathf.Max(0f, next.X - next.HalfLen - tp.x);
            string where = city > 0 ? Journey.Stops[city].Name : Journey.Stops[Mathf.Clamp(Journey.SegmentAt(tp.x), 0, Journey.Stops.Length - 1)].Region;
            string night = NightHalt ? "   ACAMPAD (" + InputBindings.Short(GameAction.Info) + ")" : "";
            hud.SetStatus($"{Journey.Clock(Journey.Hour)}   {where}{ms}{ph}{night}");
        }

        void Bars(Vector3 p)
        {
            if (hud == null) return;
            var now = new List<Fighter>();
            foreach (var f in Rivals()) if (f != null && f.IsAlive && Flat(f.transform.position - p) < 35f) now.Add(f);
            if (now.Count > 10) now.RemoveRange(10, now.Count - 10);
            bool same = now.Count == shownBars.Count;
            if (same) foreach (var f in now) if (!shownBars.Contains(f)) { same = false; break; }
            if (same) return;
            shownBars.Clear();
            foreach (var f in now) shownBars.Add(f);
            hud.ResetEnemies(now);
        }

        /// <summary>The fallen far behind are cleared away (a long road would fill up with them).</summary>
        /// <summary>The fallen stay where they fell along the road; they are cleared away when a new city is reached.</summary>
        void Clean(Vector3 p) { }

        void PurgeDead()
        {
            var gone = new List<Fighter>();
            foreach (var f in Fighter.All)
                if (f != null && !f.IsAlive && f != player && f != Messenger) gone.Add(f);
            if (gone.Count > 0) Debug.Log($"[JOURNEY] a new city: {gone.Count} bodies left behind on the road are cleared");
            foreach (var f in gone)
            {
                if (boot != null) boot.Enemies.Remove(f);
                Destroy(f.gameObject);
            }
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }
    }

    // =====================================================================================================================
    /// <summary>"-roadtest": travels the road with bot input: the phalanx, every encounter, every city, the ephors.</summary>
    public class RoadAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-roadtest") < 0) return;
            if (FindAnyObjectByType<RoadAutoTest>() != null) return;
            Corinth.SkipStay = true; // this test rides the whole road in one go
            Journey.NoNight = true;
            Journey.NoSiege = true;
            var go = new GameObject("RoadAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<RoadAutoTest>();
        }

        static void Log(string s) { Debug.Log("[ROADTEST] " + s); }
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_road_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        ArenaBootstrap boot;
        Fighter pl;
        ArenaCamera cam;
        JourneyDirector dir;

        static void Put(Fighter f, Vector3 at) { if (f == null) return; f.Controller.enabled = false; f.transform.position = at; f.Controller.enabled = true; }

        /// <summary>The messenger to <paramref name="at"/>, the escort around him, the player just before him.</summary>
        void Teleport(Vector3 at)
        {
            Vector3 fwd = Journey.Tangent(at.x), right = Vector3.Cross(Vector3.up, fwd);
            Put(boot.Messenger, at);
            Put(pl, at + fwd * 4f + right * 0.5f);
            for (int i = 0; i < boot.Allies.Count; i++) Put(boot.Allies[i], at + ArenaBootstrap.EscortSlot(i, fwd, right));
            cam.SnapToTarget();
        }

        Fighter M => boot != null ? boot.Messenger : null;
        int saves, huntAttacks;
        float huntClose;

        /// <summary>The test watches the road, it does not lose it: the messenger is held up when he is about to fall (and counted).</summary>
        IEnumerator Guard()
        {
            while (true)
            {
                var m = M;
                if (m != null && m.IsAlive && m.Health.Current < m.Health.Max * 0.15f)
                {
                    saves++;
                    Log($"MESSENGER nearly fell (save {saves}) at x={m.transform.position.x:0}");
                    m.Health.Heal(m.Health.Max * 0.5f);
                }
                yield return null;
            }
        }

        /// <summary>Walk with the messenger: just before him on the road, fighting whoever comes near.</summary>
        bool Escort()
        {
            var m = M;
            float x = m != null ? m.transform.position.x : pl.transform.position.x;
            return Step(Journey.OnRoad(x + 3.5f));
        }

        IEnumerator Acquire()
        {
            boot = null;
            for (float t = 0f; t < 20f && boot == null; t += 0.1f) { boot = FindAnyObjectByType<ArenaBootstrap>(); yield return Wait(0.1f); }
            yield return Wait(1.5f);
            if (boot == null || !boot.Road) yield break;
            pl = boot.Player;
            cam = Camera.main.GetComponent<ArenaCamera>();
            dir = JourneyDirector.Instance;
            pl.GetComponent<PlayerController>().enabled = false;
        }

        /// <summary>One step of the bot: fight whoever is near, else walk towards <paramref name="goal"/>.</summary>
        bool Step(Vector3 goal)
        {
            pl.Health.Heal(pl.Health.Max); // the test watches the road, it does not lose it
            Fighter near = null; float nd = 14f;
            foreach (var e in boot.Enemies) if (e != null && e.IsAlive) { float d = Vector3.Distance(e.transform.position, pl.transform.position); if (d < nd) { nd = d; near = e; } }
            if (near != null)
            {
                Vector3 to = near.transform.position - pl.transform.position; to.y = 0f;
                pl.SetFacing(to);
                pl.Move(nd > 2.2f ? to.normalized * 0.8f : Vector3.zero);
                if (nd < 2.6f && pl.State == FighterState.Idle) pl.TryAttack(Random.value < 0.7f ? AttackType.Light : AttackType.Heavy);
                return true;
            }
            Vector3 g = goal - pl.transform.position; g.y = 0f;
            if (g.magnitude > 1f) { pl.SetFacing(g); pl.Move(g.normalized); } else pl.Move(Vector3.zero);
            return false;
        }

        IEnumerator Start()
        {
            UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            GameSettings.CameraMode = 0;
            GameSettings.GraphicsPreset = 0;
            yield return Wait(0.5f);
            Journey.StartOffline(0);
            yield return Acquire();
            if (boot == null || !boot.Road) { Log("FAIL the road did not load: boot=" + (boot != null)); Application.Quit(1); yield break; }
            Log($"START road={boot.Road} escort={boot.Allies.Count} unkillable={boot.Allies.TrueForAll(a => a.Health.Unkillable)} encounters={dir.Encounters.Count} " +
                $"player at {pl.transform.position} weapon={pl.CurrentWeapon?.Stats.Name} fighters={Fighter.All.Count}");
            Log($"MESSENGER {(M != null ? M.DisplayName : "none")} at {(M != null ? M.transform.position.ToString() : "-")} hp={(M != null ? M.Health.Max : 0):0} unkillable={(M != null && M.Health.Unkillable)} " +
                $"(player hp {pl.Health.Max:0}) seen by director={dir.Messenger == M}");

            // ---- the messenger falls: the letter is lost, back to the last city
            var firstBoot = boot;
            M.Health.TakeDamage(M.Health.Max * 5f);
            yield return Wait(0.5f);
            Log($"FALL alive={M != null && M.IsAlive} stage={dir.Now} (expected Failed)");
            yield return Wait(1f);
            yield return Shot("00_aristodemo_cae");
            for (float t = 0f; t < 15f && (FindAnyObjectByType<ArenaBootstrap>() == firstBoot); t += 0.1f) yield return Wait(0.1f);
            yield return Acquire();
            if (boot == null || !boot.Road || M == null) { Log("FAIL the road did not come back after the fall"); Application.Quit(1); yield break; }
            Log($"RETRY road back={boot != firstBoot} checkpoint={Journey.Checkpoint} messenger alive={M.IsAlive} hp={M.Health.Current:0} stage={dir.Now} (expected Travel)");
            // ---- can he be hurt? alone with one Persian who wants the letter, far from the escort
            {
                Vector3 home = M.transform.position;
                Vector3 lone = Journey.OnRoad(-14f); // behind the start: no encounter wakes up
                Put(M, lone);
                var hunter = boot.SpawnPersian(lone + Journey.Tangent(-14f) * 2.5f, 2, 0);
                var hai = hunter.GetComponent<EnemyAI>(); if (hai != null) hai.OnlyTarget = M;
                float hp0 = M.Health.Current;
                float t1 = Time.time; int swings = 0; FighterState last = FighterState.Idle;
                while (Time.time - t1 < 8f && M.IsAlive)
                {
                    if (hunter.State != last) { last = hunter.State; if (last == FighterState.Windup) swings++; }
                    yield return null;
                }
                Log($"DUEL messenger hp {hp0:0} -> {M.Health.Current:0} in 8 s, hunter swings {swings} dist {Vector3.Distance(hunter.transform.position, M.transform.position):0.0} state {hunter.State} messenger state {M.State}");
                hunter.Health.TakeDamage(9999f);
                M.Health.Heal(M.Health.Max);
                yield return Wait(0.5f);
                Teleport(home);
                yield return Wait(1f);
            }
            StartCoroutine(Guard());

            yield return Wait(1f);
            cam.FocusOverride = M.transform.position + Vector3.up * 1.4f; cam.Distance = 5f; cam.Pitch = 12f; cam.Yaw = Quaternion.LookRotation(-Journey.Tangent(M.transform.position.x)).eulerAngles.y;
            yield return Wait(0.5f);
            yield return Shot("00b_aristodemo");
            cam.FocusOverride = null; cam.Distance = 7f; cam.Pitch = 30f;
            yield return Shot("01_salida");
            cam.FocusOverride = new Vector3(60f, 2f, Journey.CenterZ(60f)); cam.Distance = 45f; cam.Pitch = 25f; cam.Yaw = -90f;
            yield return Wait(0.6f);
            yield return Shot("02_el_camino");
            cam.FocusOverride = null; cam.Distance = 7f; cam.Pitch = 30f;

            // ---- the weapons carried: Q puts the spear across the back and draws the sword; Tab shows the state
            {
                var sw = pl.GetComponent<WeaponSwap>();
                string w0 = pl.CurrentWeapon?.Stats.Name;
                bool ok = sw != null && sw.Swap();
                yield return Wait(0.9f);
                var sp = sw != null ? sw.Spare : null;
                Log($"SWAP {w0} -> {pl.CurrentWeapon?.Stats.Name} ok={ok} inHand={pl.WeaponInHand}; spare {sp?.Stats.Name} shown={(sp != null && sp.gameObject.activeInHierarchy)} on {(sp != null && sp.transform.parent != null ? sp.transform.parent.name : "-")} " +
                    $"{(sp != null ? Vector3.Distance(sp.transform.position, pl.transform.position + Vector3.up * 1.2f) : -1f):0.00} m from the chest");
                cam.FocusOverride = pl.transform.position + Vector3.up * 1.3f; cam.Distance = 3.6f; cam.Pitch = 10f;
                cam.Yaw = pl.transform.eulerAngles.y + 160f;
                yield return Wait(0.5f);
                yield return Shot("01b_lanza_a_la_espalda");
                Gladiator.UI.GameHUD.ForceInfo = true;
                yield return Wait(0.3f);
                var hud = FindAnyObjectByType<Gladiator.UI.GameHUD>();
                Log($"TAB panel shown={(hud != null && hud.InfoShown)} rival bars={(hud != null ? hud.EnemyBarCount : -1)} (expected 0)");
                yield return Shot("01c_panel_tab");
                Gladiator.UI.GameHUD.ForceInfo = false;
                bool back = sw != null && sw.Swap();
                yield return Wait(0.9f);
                sp = sw != null ? sw.Spare : null;
                Log($"SWAP back ok={back} hand={pl.CurrentWeapon?.Stats.Name} inHand={pl.WeaponInHand}; spare {sp?.Stats.Name} on {(sp != null && sp.transform.parent != null ? sp.transform.parent.name : "-")}");
                yield return Shot("01d_espada_en_la_cintura");
                cam.FocusOverride = null; cam.Distance = 7f; cam.Pitch = 30f;
            }

            // ---- the phalanx: form, march 8 s along the road, turn, check the places, break
            var ph = Phalanx.Instance;
            pl.SetFacing(Journey.Tangent(pl.transform.position.x));
            yield return Wait(0.3f);
            ph.Request(pl);
            Log($"PHALANX formed={ph.Active} members={ph.Members.Count}");
            float t0 = Time.time, speedIn = pl.MoveSpeed;
            while (Time.time - t0 < 8f)
            {
                Vector3 g = Journey.OnRoad(pl.transform.position.x + 8f) - pl.transform.position; g.y = 0f;
                pl.SetFacing(g); pl.Move(g.normalized);
                yield return null;
            }
            pl.Move(Vector3.zero);
            yield return Wait(1.2f);
            float worst = 0f, sum = 0f; int cnt = 0;
            foreach (var m in ph.Members) { var s = ph.SlotOf(m); if (s == null) continue; float d = Vector3.Distance(Flat(s.Value), Flat(m.transform.position)); worst = Mathf.Max(worst, d); sum += d; cnt++; }
            cam.FocusOverride = pl.transform.position + Vector3.up; cam.Distance = 9f; cam.Pitch = 35f; cam.Yaw = Quaternion.LookRotation(Journey.Tangent(pl.transform.position.x)).eulerAngles.y + 150f;
            yield return Wait(0.5f);
            yield return Shot("03_falange");
            cam.FocusOverride = null; cam.Distance = 7f; cam.Pitch = 30f;
            Log($"PHALANX marched to x={pl.transform.position.x:0}: places off mean {sum / Mathf.Max(1, cnt):0.00} m worst {worst:0.00} m (expected < 1.5); leader speed {speedIn:0.0} vs base {pl.MoveSpeed:0.0}");
            Vector3 behind = Flat(M.transform.position - pl.transform.position);
            Log($"PHALANX messenger {behind.magnitude:0.0} m from the leader, {-Vector3.Dot(behind, ph.Front):0.0} m behind the front (expected ~4.7)");
            {
                // the front rank copies the leader: he covers -> they cover
                int front = 0, rear = 0;
                foreach (var m in ph.Members) if (ph.InFront(m)) front++; else rear++;
                pl.SetBlock(true);
                yield return Wait(0.7f);
                int covered = 0, rearCovered = 0;
                foreach (var m in ph.Members) if (m.State == FighterState.Blocking) { if (ph.InFront(m)) covered++; else rearCovered++; }
                Log($"LINE leader covers: front rank covered {covered}/{front} (expected all), second rank covered {rearCovered}/{rear}");
                cam.FocusOverride = pl.transform.position + Vector3.up * 1.4f; cam.Distance = 4.2f; cam.Pitch = 8f;
                cam.Yaw = Quaternion.LookRotation(ph.Front).eulerAngles.y + 120f;
                yield return Wait(0.5f);
                yield return Shot("03b_guardia_lanza_sobre_escudo");
                // he strikes over the shield -> they strike over the shield
                int before = ph.LineStrikes;
                bool th = pl.TryShieldThrust();
                yield return Wait(0.22f);
                foreach (var m in ph.Members) if (ph.InFront(m)) Log($"  front {m.DisplayName} state={m.State} thrust={m.ShieldThrust} attackType={m.CurrentAttackType}");
                int thrusting = 0;
                foreach (var m in ph.Members) if (ph.InFront(m) && m.ShieldThrust && m.IsAttacking) thrusting++;
                yield return Shot("03c_golpe_sobre_escudo");
                yield return Wait(0.6f);
                Log($"LINE leader thrust over the shield started={th} shieldThrust={pl.ShieldThrust}: front rank copied {ph.LineStrikes - before}/{front}, thrusting over the shield at the time {thrusting} (expected {front})");
                // a Persian in front of the shields: the second rank reaches him over the front men
                Vector3 fp = pl.transform.position + ph.Front * 2.3f;
                var dummy = boot.SpawnPersian(fp, 2, 0);
                var dai = dummy.GetComponent<EnemyAI>(); if (dai != null) dai.enabled = false;
                dummy.SetFacing(-ph.Front);
                float dhp = dummy.Health.Current; int rs = ph.RearStrikes, ls = ph.LineStrikes;
                foreach (var m in ph.Members)
                    Log($"  member {m.DisplayName} front={ph.InFront(m)} state={m.State} inHand={m.WeaponInHand} weapon={m.ActiveStats.Name} reach={m.ActiveStats.Reach:0.00}+{m.ReachBonus:0.00} grounded={m.IsGrounded} sheath={m.SheathPhase:0.00} " +
                        $"dist to persian {Vector3.Distance(Flat(m.transform.position), Flat(dummy.transform.position)):0.00} angle {Vector3.Angle(m.transform.forward, Flat(dummy.transform.position - m.transform.position)):0} harmless={m.Harmless}");
                Log($"  persian team={dummy.TeamId} unkillable={dummy.Health.Unkillable} min={dummy.MinHealth} harmless={dummy.Harmless} alive={dummy.IsAlive} spartan team={pl.TeamId}");
                int hits = 0, swings = 0; string outs = "";
                System.Action<HitResult> onHit = r => { if (r.Target == dummy) { hits++; outs += r.Outcome + " " + r.Attacker?.DisplayName + " " + r.Damage.ToString("0.0") + "; "; } };
                System.Action<Fighter, AttackType> onSwing = (f, t) => { if (ph.Has(f)) swings++; };
                Fighter.AnyHitResolved += onHit; Fighter.AnyAttackSwing += onSwing;
                yield return Wait(3f);
                Fighter.AnyHitResolved -= onHit; Fighter.AnyAttackSwing -= onSwing;
                Log($"  hits on the persian {hits} swings {swings}: {outs}");
                Log($"LINE second rank strikes {ph.RearStrikes - rs} in 3 s (expected > 0), front rank strikes on its own {ph.LineStrikes - ls} (expected 0), persian hp {dhp:0} -> {dummy.Health.Current:0}");
                dummy.Health.TakeDamage(9999f);
                pl.SetBlock(false);
                cam.FocusOverride = null; cam.Distance = 7f; cam.Pitch = 30f;
                yield return Wait(0.5f);
            }
            ph.Request(pl);
            Log($"PHALANX broken={!ph.Active} speed back={pl.MoveSpeed:0.0}");
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-roadquick") >= 0) { Log("DONE (quick)"); Application.Quit(0); yield break; }

            // ---- down, not dead
            pl.Health.TakeDamage(pl.Health.Max * 2f);
            yield return Wait(0.3f);
            Log($"DOWN hp={pl.Health.Current:0} alive={pl.IsAlive} knocked={pl.KnockedOut} downs={dir.Downs} (expected alive, knocked, 1)");
            yield return Wait(5.5f);
            Log($"UP knocked={pl.KnockedOut} hp={pl.Health.Current:0}/{pl.Health.Max:0}");

            // ---- along the road: each encounter, then each city
            float tStart = Time.time;
            int stopsShot = 0;
            var order = new List<(float x, int enc, int city)>();
            foreach (var e in dir.Encounters) if (!e.Cleared) order.Add((e.X, e.Index, -1));
            for (int i = 1; i < Journey.Stops.Length; i++) order.Add((Journey.Stops[i].X - Journey.Stops[i].HalfLen + 3f, -1, i));
            order.Sort((a, b) => a.x.CompareTo(b.x));
            foreach (var step in order)
            {
                if (Time.time - tStart > 900f) { Log("FAIL out of time"); break; }
                if (step.enc >= 0)
                {
                    var e = dir.Encounters.Find(q => q.Index == step.enc);
                    if (e.Cleared) continue;
                    if (M.transform.position.x < e.X - 45f) Teleport(Journey.OnRoad(e.X - 42f));
                    float te = Time.time; bool shot = false;
                    int savesIn = saves; float lowIn = 1f; huntClose = 999f; huntAttacks = 0;
                    while (!e.Cleared && Time.time - te < 120f)
                    {
                        Escort();
                        lowIn = Mathf.Min(lowIn, M.Health.Current / M.Health.Max);
                        foreach (var f in e.Foes) { if (f == null || !f.IsAlive) continue; var ai = f.GetComponent<EnemyAI>(); if (ai != null && ai.OnlyTarget == M) { huntClose = Mathf.Min(huntClose, Vector3.Distance(f.transform.position, M.transform.position)); huntAttacks += f.State != FighterState.Idle && Vector3.Distance(f.transform.position, M.transform.position) < 3f ? 1 : 0; } }
                        if (e.Started && !shot && Time.time - te > 6f && e.Index % 3 == 0) { shot = true; yield return Shot($"04_encuentro_{e.Index:00}"); }
                        yield return null;
                    }
                    int dead = e.Foes.FindAll(f => f == null || !f.IsAlive).Count;
                    int hunters = 0; foreach (var f in e.Foes) { var ai = f != null ? f.GetComponent<EnemyAI>() : null; if (ai != null && ai.OnlyTarget == M) hunters++; }
                    Log($"ENCOUNTER {e.Index} {e.Name} seg={e.Segment} ambush={e.Ambush} started={e.Started} cleared={e.Cleared} after {Time.time - te:0} s, down {dead}/{e.Foes.Count}, " +
                        $"hunters {hunters} (closest {huntClose:0.0} m, busy-near frames {huntAttacks}), messenger lowest {lowIn * 100f:0}% now {100f * M.Health.Current / M.Health.Max:0}% saves {saves - savesIn}, escort alive {boot.Allies.FindAll(a => a.IsAlive).Count}");
                }
                else
                {
                    var s = Journey.Stops[step.city];
                    if (M.transform.position.x < step.x - 40f) Teleport(Journey.OnRoad(step.x - 35f));
                    float tc = Time.time;
                    // with the messenger into the city and on to its agora (fighting whoever stands in the way: the Theban guard)
                    while (Time.time - tc < 90f)
                    {
                        Escort();
                        if (M.transform.position.x >= s.X) break;
                        yield return null;
                    }
                    pl.Move(Vector3.zero);
                    yield return Wait(1f);
                    cam.FocusOverride = new Vector3(s.X, 3f, 0f); cam.Distance = 34f; cam.Pitch = 28f; cam.Yaw = 200f;
                    yield return Wait(0.6f);
                    yield return Shot($"05_{++stopsShot}_{s.Name.ToLower()}");
                    cam.FocusOverride = null; cam.Distance = 7f; cam.Pitch = 30f;
                    Log($"CITY {s.Name} reached={dir.Reached >= step.city} checkpoint={Journey.Checkpoint} saved={Journey.SavedCheckpoint} after {Time.time - tc:0} s, player at x={pl.transform.position.x:0}, fighters={Fighter.All.Count}");
                    if (step.city == 3)
                    {
                        // the river and its bridge come after Corinth: a look at them
                        cam.FocusOverride = Journey.OnRoad(Journey.RiverX); cam.Distance = 30f; cam.Pitch = 30f; cam.Yaw = -60f;
                        yield return Wait(0.6f);
                        yield return Shot("06_eurotas");
                        cam.FocusOverride = new Vector3(1150f, 2f, Journey.CenterZ(1150f)); cam.Distance = 40f; cam.Pitch = 22f; cam.Yaw = 20f;
                        yield return Wait(0.6f);
                        yield return Shot("06b_istmo");
                        cam.FocusOverride = null; cam.Distance = 7f; cam.Pitch = 30f;
                    }
                }
            }

            // ---- the ephors
            float tk = Time.time;
            Vector3 eph = Journey.EphorsSpot + Vector3.back * 2.2f;
            while (Time.time - tk < 60f && dir.Now == JourneyDirector.Stage.Travel) { Step(eph + Vector3.left * 2.5f); yield return null; }
            pl.Move(Vector3.zero);
            Log($"EPHORS delivered by the messenger={dir.Now != JourneyDirector.Stage.Travel} messenger {Vector3.Distance(Flat(M.transform.position), Flat(eph)):0.0} m from the ephors after {Time.time - tk:0} s");
            cam.FocusOverride = Journey.EphorsSpot + Vector3.up * 1.5f; cam.Distance = 6f; cam.Pitch = 12f; cam.Yaw = 0f;
            yield return Wait(2f);
            yield return Shot("07_los_eforos");
            for (float t = 0f; t < 25f && dir.Now != JourneyDirector.Stage.Done; t += Time.deltaTime) yield return null;
            yield return Wait(1f);
            yield return Shot("08_fin_del_capitulo");
            Log($"END stage={dir.Now} (expected Done) downs={dir.Downs} messenger lowest {dir.MessengerLowest * 100f:0}% saves {saves} total {Time.time - tStart:0} s");
            Log("DONE");
            yield return Wait(0.5f);
            Application.Quit(0);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
