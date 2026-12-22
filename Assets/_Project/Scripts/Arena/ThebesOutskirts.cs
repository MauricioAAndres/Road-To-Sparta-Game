using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The outskirts of Thebes, each with its own dice (the city's throws untouched):
    /// the Persian camp grown into a fort (a palisade with gates and towers, more tents, the satrap's pavilion, the horse
    /// lines, the smithy, the stores, the prisoners' cage, the archery butts outside); the quarry cut into the southern hills
    /// (three steps of white stone, the crane, the blocks, the drums, the huts); the old citadel of the Minyans on its hill
    /// (the cyclopean ring, the lion gate, the grave circle, the palace's megaron in ruins) and its domed tomb at the foot of
    /// the hill; the woodcutters in the western wood; four farms with their fields; the houses outside the Proitide gate;
    /// the tombs along the road from the Electra gate; the potters by the Ismenos.
    /// </summary>
    public static partial class ThebesCity
    {
        static readonly Color Limestone = new Color(0.84f, 0.8f, 0.7f), Cyclop = new Color(0.6f, 0.57f, 0.5f), Mudbrick = new Color(0.7f, 0.58f, 0.44f),
                              ThatchC = new Color(0.62f, 0.54f, 0.34f), PersRed = new Color(0.62f, 0.16f, 0.12f), PersPurple = new Color(0.45f, 0.2f, 0.48f),
                              EarthC = new Color(0.45f, 0.4f, 0.28f), Gold = new Color(0.85f, 0.66f, 0.25f);

        /// <summary>The quarry's floor height, the tomb's floor (for the life and the tests).</summary>
        public static float QuarryFloor, TholosFloor;

        static void Outskirts()
        {
            var keep = rng;
            rng = new System.Random(651); CampMore(); Flush("pcamp2");
            rng = new System.Random(652); Quarry(); Flush("quarry");
            rng = new System.Random(653); Citadel(); Flush("citadel");
            rng = new System.Random(654); Tholos(); Flush("tholos");
            rng = new System.Random(655); Woodcutters(); Flush("woodcut");
            rng = new System.Random(656); Farmsteads(); Flush("farms");
            rng = new System.Random(657); Suburb(); Flush("suburb");
            rng = new System.Random(658); Necropolis(); Flush("tombs");
            rng = new System.Random(659); Potters(); Flush("potters");
            rng = keep;
        }

        // ================================================================== small pieces
        /// <summary>A beam from a to b (world points), square.</summary>
        static void Beam(MeshBuilder b, Vector3 a, Vector3 c, float t, Color col, bool solid = false)
        {
            Vector3 d = c - a; if (d.sqrMagnitude < 0.0001f) return;
            var q = Quaternion.LookRotation(d.normalized, Mathf.Abs(d.normalized.y) > 0.95f ? Vector3.forward : Vector3.up);
            BoxP(b, (a + c) * 0.5f, new Vector3(t, t, d.magnitude), q, col);
            if (solid) PS2Spawn.BoxCollider(cols, (a + c) * 0.5f, new Vector3(t, t, d.magnitude), q);
        }

        /// <summary>A plan direction (dX, dY) as a yaw.</summary>
        static float YawOf(float dX, float dY) => Mathf.Atan2(dX, -dY) * Mathf.Rad2Deg;

        static GameObject Prop(string name, float X, float Y, float tall, float yaw, Color? tint = null, bool collide = true)
            => ModelProps.Spawn(models, name, W(X, G(X, Y) - 0.05f, Y), tall, yaw, tint, collide, 0.012f);

        static void TreeAt(string kind, float X, float Y, float tall)
            => ModelProps.Spawn(models, kind, ThebesGen.At(X, Y, -0.15f), tall, R(0f, 360f), null, true, 0.006f);

        /// <summary>A plain country house: a stone footing, mudbrick or plaster walls, a tiled (or thatched) roof, the door
        /// on <paramref name="yaw"/>'s side, two small windows. Not one of the city's houses (no one lives in it for the crowd).</summary>
        static void Cottage(float X, float Y, float yaw, float w, float d, float h, bool thatch = false)
        {
            var sp = Span(X, Y, w * 0.5f, d * 0.5f, yaw);
            float lo = sp.x - 0.6f, foot = sp.y + 0.15f;
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = W(X, 0f, Y);
            Vector3 L(float x, float y, float z) { var v = c + q * new Vector3(x, 0f, z); v.y = y; return v; }
            Color wall = J(rng.NextDouble() < 0.5 ? Mudbrick : Plasters[rng.Next(Plasters.Length)], 0.06f);
            Box(k.Stone, L(0f, (lo + foot) * 0.5f, 0f), new Vector3(w + 0.3f, foot - lo, d + 0.3f), yaw, J(WallStone * 0.8f));
            Box(k.Plaster, L(0f, foot + h * 0.5f, 0f), new Vector3(w, h, d), yaw, wall);
            Col(L(0f, (lo + foot + h) * 0.5f, 0f), new Vector3(w + 0.3f, foot + h - lo, d + 0.3f), yaw);
            Gable(k.Roof, L(0f, foot + h, 0f), w, d, d * (thatch ? 0.38f : 0.24f), yaw, thatch ? J(ThatchC, 0.08f) : Weathered(J(Tile, 0.08f), R(0f, 1f)));
            Box(k.Dark, L(R(-w * 0.2f, w * 0.2f), foot + 1.05f, d * 0.5f + 0.04f), new Vector3(1.2f, 2.1f, 0.1f), yaw, J(Door, 0.1f));
            foreach (float s in new[] { -1f, 1f }) Box(k.Dark, L(s * w * 0.32f, foot + 2.1f, d * 0.5f + 0.03f), new Vector3(0.55f, 0.5f, 0.08f), yaw, Hole);
            Box(k.Dark, L(0f, foot + 2.1f, -d * 0.5f - 0.03f), new Vector3(0.55f, 0.5f, 0.08f), yaw, Hole);
        }

        /// <summary>A roof of planks or cloth on four posts (a shed open on all sides).</summary>
        static void Shed(float X, float Y, float yaw, float w, float d, float h, Color roof, bool cloth = false)
        {
            float f = Span(X, Y, w * 0.5f, d * 0.5f, yaw).x;
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = W(X, f, Y);
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
                {
                    Vector3 p = c + q * new Vector3(sx * (w * 0.5f - 0.2f), 0f, sz * (d * 0.5f - 0.2f));
                    float ph = h - (sz < 0 ? 0.5f : 0f);
                    Solid(k.Wood, p + Vector3.up * ph * 0.5f, new Vector3(0.18f, ph, 0.18f), yaw, J(Timber));
                }
            BoxP(cloth ? k.Cloth : k.Wood, c + Vector3.up * (h - 0.2f), new Vector3(w + 0.4f, 0.1f, d + 0.4f), q * Quaternion.Euler(-4f, 0f, 0f), roof);
        }

        /// <summary>A low wall of field stones (a yard's, a terrace's) from a to b (plan).</summary>
        static void FieldWall(float X0, float Y0, float X1, float Y1, float h = 0.9f)
        {
            float len = Vector2.Distance(new Vector2(X0, Y0), new Vector2(X1, Y1));
            int n = Mathf.Max(1, Mathf.CeilToInt(len / 3f));
            float yaw = YawOf(X1 - X0, Y1 - Y0);
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n, t1 = (i + 1) / (float)n, X = Mathf.Lerp(X0, X1, (t0 + t1) * 0.5f), Y = Mathf.Lerp(Y0, Y1, (t0 + t1) * 0.5f);
                float g = G(X, Y), hh = h * R(0.8f, 1.1f);
                Solid(k.Stone, W(X, g + hh * 0.5f - 0.2f, Y), new Vector3(0.7f, hh + 0.4f, len / n + 0.05f), yaw, J(new Color(0.58f, 0.55f, 0.48f), 0.08f));
            }
        }

        /// <summary>A pole with a cloth hanging from it (a standard).</summary>
        static void Standard(float X, float Y, float tall, Color cloth, bool gold = false)
        {
            float g = G(X, Y);
            Solid(k.Wood, W(X, g + tall * 0.5f, Y), new Vector3(0.14f, tall, 0.14f), 0f, J(Timber));
            Box(k.Cloth, W(X + 0.65f, g + tall - 1.1f, Y), new Vector3(1.2f, 1.6f, 0.05f), 0f, cloth);
            if (gold) Box(k.Iron, W(X, g + tall + 0.15f, Y), new Vector3(0.35f, 0.35f, 0.35f), 45f, J(Gold));
        }

        /// <summary>A rug on the ground (its border another colour).</summary>
        static void Rug(float X, float Y, float yaw, float w, float d, Color c, Color border, float? y = null)
        {
            float g = y ?? G(X, Y);
            Box(k.Cloth, W(X, g + 0.05f, Y), new Vector3(w, 0.04f, d), yaw, border);
            Box(k.Cloth, W(X, g + 0.06f, Y), new Vector3(w - 0.4f, 0.04f, d - 0.4f), yaw, c);
        }

        /// <summary>Beehives: a row of clay hives on a bench of stones.</summary>
        static void Hives(float X, float Y, float yaw, int n)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = W(X, 0f, Y) + q * new Vector3((i - (n - 1) * 0.5f) * 1.1f, 0f, 0f);
                float g = ThebesGen.HeightAt(p.x, p.z);
                Box(k.Stone, new Vector3(p.x, g + 0.2f, p.z), new Vector3(0.9f, 0.4f, 0.9f), yaw, J(WallStone * 0.8f));
                Lathe(k.Plaster, new Vector3(p.x, g + 0.4f, p.z), 0.7f, new[] { 0.55f, 0f, 0.6f, 0.4f, 0.45f, 0.8f, 0f, 1f }, J(new Color(0.78f, 0.66f, 0.5f)), 8);
                Box(k.Dark, new Vector3(p.x, g + 0.5f, p.z) + q * new Vector3(0f, 0f, 0.42f), new Vector3(0.12f, 0.08f, 0.05f), yaw, Hole);
            }
        }

        /// <summary>A threshing floor: a round of flat stones with a low kerb.</summary>
        static void ThreshingFloor(float X, float Y, float r)
        {
            float g = Span(X, Y, r, r).y + 0.06f;
            var rings = new List<MeshBuilder.Ring> { new MeshBuilder.Ring(r, 0f, 0f, 1f), new MeshBuilder.Ring(r, 0.08f, 0f, 1f), new MeshBuilder.Ring(0f, 0.08f, 0f, 1f) };
            k.Stone.AddLathe(rings, 18, W(X, g - 0.06f, Y), J(new Color(0.7f, 0.66f, 0.56f)));
            int n = Mathf.CeilToInt(Mathf.PI * 2f * r / 1.1f);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                Box(k.Stone, W(X + Mathf.Cos(a) * r, g + 0.12f, Y + Mathf.Sin(a) * r), new Vector3(0.45f, 0.3f, 1.05f), YawOf(-Mathf.Sin(a), Mathf.Cos(a)), J(WallStone * 0.85f));
            }
            Col(W(X, g - 0.1f, Y), new Vector3(r * 1.8f, 0.3f, r * 1.8f));
        }

        /// <summary>Sheep or goats grazing round a point.</summary>
        static void Flock(string kind, float X, float Y, int n, float spread)
        {
            for (int i = 0; i < n; i++)
            {
                float x = X + R(-spread, spread), y = Y + R(-spread, spread);
                var go = ModelProps.Spawn(models, kind, ThebesGen.At(x, y, 0f), kind == "goat" ? R(0.85f, 1f) : R(0.9f, 1.05f), R(0f, 360f));
                if (go != null) AnimalLife.Add(go, kind, AnimalLife.Kind.Grazer, spread * 0.8f);
            }
        }

        // ================================================================== the Persian camp, grown into a fort
        const float PcX = 140f, PcY = 845f, PcRX = 108f, PcRY = 120f;

        static void CampMore()
        {
            // the palisade: stakes in panels round the camp, its gates east (the road), west, north (the butts); a tower at each corner
            var gates = new[] { new Vector3(248f, 858f, 7f), new Vector3(32f, 845f, 4.5f), new Vector3(140f, 725f, 4.5f) };
            float per = 0f; Vector2 prev = new Vector2(PcX + PcRX, PcY);
            for (int i = 1; i <= 720; i++) { float a = i * Mathf.PI * 2f / 720f; var p = new Vector2(PcX + Mathf.Cos(a) * PcRX, PcY + Mathf.Sin(a) * PcRY); per += Vector2.Distance(p, prev); prev = p; }
            int panels = Mathf.RoundToInt(per / 2.4f);
            for (int i = 0; i < panels; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / panels;
                float X = PcX + Mathf.Cos(a) * PcRX, Y = PcY + Mathf.Sin(a) * PcRY;
                bool gap = false; foreach (var g in gates) if (Vector2.Distance(new Vector2(X, Y), new Vector2(g.x, g.y)) < g.z) gap = true;
                if (gap) continue;
                float dX = -Mathf.Sin(a) * PcRX, dY = Mathf.Cos(a) * PcRY, yaw = YawOf(dX, dY);
                float len = per / panels + 0.1f, gy = G(X, Y), h = R(2.9f, 3.3f);
                var q = Quaternion.Euler(0f, yaw, 0f);
                Color wood = J(Timber * 0.95f, 0.08f);
                Box(k.Wood, W(X, gy + h * 0.5f - 0.3f, Y), new Vector3(0.3f, h + 0.6f, len), yaw, wood);
                for (int s = 0; s < 4; s++)
                {
                    Vector3 tip = W(X, gy + h + 0.12f, Y) + q * new Vector3(0f, 0f, (s - 1.5f) * len / 4f);
                    BoxP(k.Wood, tip, new Vector3(0.28f, 0.3f, 0.3f), q * Quaternion.Euler(45f, 0f, 0f), wood * 0.9f);
                }
                Box(k.Wood, W(X, gy + h * 0.7f, Y) + q * new Vector3(-0.22f, 0f, 0f), new Vector3(0.12f, 0.16f, len), yaw, J(Timber * 0.75f));
                Col(W(X, gy + h * 0.5f, Y), new Vector3(0.45f, h, len), yaw);
            }
            // the gates' posts and their standards
            foreach (var g in gates)
            {
                float a = Mathf.Atan2((g.y - PcY) / PcRY, (g.x - PcX) / PcRX);
                Vector2 t = new Vector2(-Mathf.Sin(a) * PcRX, Mathf.Cos(a) * PcRY).normalized;
                foreach (float s in new[] { -1f, 1f })
                {
                    float X = g.x + t.x * s * g.z, Y = g.y + t.y * s * g.z;
                    float gy = G(X, Y);
                    Solid(k.Wood, W(X, gy + 2.6f, Y), new Vector3(0.5f, 5.2f, 0.5f), 0f, J(Timber * 0.8f));
                    Standard(X + t.x * s * 1.2f, Y + t.y * s * 1.2f, 6.5f, s > 0 ? PersRed : PersPurple, true);
                }
            }
            // the four towers, archers' platforms over the stakes
            foreach (float deg in new[] { 40f, 140f, 220f, 320f })
            {
                float a = deg * Mathf.Deg2Rad;
                WatchTower(PcX + Mathf.Cos(a) * (PcRX - 5f), PcY + Mathf.Sin(a) * (PcRY - 5f), deg + 90f);
            }
            // more tents: a row along the north, two along the south, a few by the west gate (red, a few white and blue)
            var tents = new List<Vector2>();
            for (int i = 0; i < 5; i++) tents.Add(new Vector2(90f + i * 24f, 748f));
            for (int i = 0; i < 6; i++) tents.Add(new Vector2(66f + i * 24f, 918f));
            tents.Add(new Vector2(118f, 946f)); tents.Add(new Vector2(142f, 946f));
            tents.Add(new Vector2(60f, 792f)); tents.Add(new Vector2(58f, 815f));
            foreach (var t in tents)
            {
                double c = rng.NextDouble();
                Color tint = c < 0.65 ? PersRed : c < 0.85 ? new Color(0.82f, 0.78f, 0.68f) : new Color(0.28f, 0.3f, 0.52f);
                Model("persian_tent", t.x + R(-1.5f, 1.5f), t.y + R(-1f, 1f), R(3f, 3.4f), 90f + R(-10f, 10f), tint);
                if (rng.NextDouble() < 0.6) Rug(t.x + R(-1f, 1f), t.y - 4.2f, R(-15f, 15f), 2.2f, 1.4f, J(PersRed * 0.8f), J(Gold * 0.7f));
                if (rng.NextDouble() < 0.4) LeanStack(t.x + 3.2f, t.y - 2.5f);
            }
            // the satrap's pavilion by the west gate: a purple roof on poles, rugs, the throne, braziers, standards
            Pavilion(74f, 868f);
            // the cooking: pots over the fires along the road, two more fires between the southern tents
            Cauldron(122f, 868f); Cauldron(186f, 865f);
            Brazier(105f, 932f, true); Cauldron(105f, 932f);
            Brazier(172f, 932f, true);
            for (int i = 0; i < 4; i++) Rug(160f + (i % 2) * 6f, 941f + (i / 2) * 5f, R(-8f, 8f), 3.2f, 2.2f, J(new Color(0.5f, 0.2f, 0.15f)), J(new Color(0.75f, 0.6f, 0.3f)));
            for (int i = 0; i < 5; i++) Amphora(W(178f + i * 0.8f, G(178f + i * 0.8f, 952f), 952f), 1f, J(new Color(0.72f, 0.4f, 0.24f)));
            // the horse lines by the east gate: a rail, six horses, their trough and their hay
            {
                float y0 = 797f;
                for (float X = 206f; X <= 236f; X += 3f) { float g = G(X, y0); Solid(k.Wood, W(X, g + 0.7f, y0), new Vector3(0.16f, 1.4f, 0.16f), 0f, J(Timber)); }
                for (float X = 207.5f; X < 236f; X += 3f) { float g = G(X, y0); Box(k.Wood, W(X, g + 1.2f, y0), new Vector3(3f, 0.12f, 0.12f), 0f, J(Timber * 0.9f)); }
                Color[] coats = { new Color(0.45f, 0.32f, 0.2f), new Color(0.25f, 0.2f, 0.16f), new Color(0.62f, 0.55f, 0.45f), new Color(0.35f, 0.25f, 0.18f) };
                for (int i = 0; i < 6; i++) { float X = 208.5f + i * 4.8f; StableHorse(W(X, G(X, y0 + 2.2f), y0 + 2.2f), Vector3.forward, coats[i % coats.Length]); }
                Trough(221f, 793.5f, false);
                Model("haystack", 244f, 806f, 2.4f, 30f); Model("haystack", 200f, 792f, 2f, 70f);
            }
            // the smithy: a cloth roof, the forge, the anvil, the grindstone, racks of arms
            {
                const float X = 92f, Y = 946f;
                Shed(X, Y, 0f, 7f, 5f, 3.2f, J(PersRed * 0.7f), true);
                float g = G(X, Y);
                Solid(k.Stone, W(X - 2f, g + 0.45f, Y - 1f), new Vector3(1.6f, 0.9f, 1.4f), 0f, J(WallStone * 0.6f));
                Mound(W(X - 2f, g + 0.9f, Y - 1f), 0.6f, 0.25f, new Color(0.12f, 0.11f, 0.1f));
                Flame(W(X - 2f, g + 1f, Y - 1f), 0.45f, 7f, 1.2f);
                Anvil(W(X + 0.5f, g, Y + 0.2f), 90f);
                Grindstone(W(X + 2.4f, g, Y + 1.2f), 0f);
                Prop("weapon_rack", X + 2.5f, Y - 1.6f, 1.6f, 180f);
                Mark("pc_smith", X + 0.5f, Y + 1.1f, 0.1f, Vector3.forward);
            }
            // the stores by the north-east: heaps, a cart, sacks of barley, amphorae of wine
            Heap(206f, 760f); Heap(214f, 768f);
            Model("supply_cart", 196f, 768f, 2.2f, 10f);
            for (int i = 0; i < 6; i++) Sack(W(220f + (i % 3) * 0.9f, G(220f, 758f), 758f + (i / 3) * 0.9f), 0.85f);
            // the cage of the prisoners (Thebans who would not bow)
            Cage(207f, 928f);
            // goats for the cooking pot
            Pen(58f, 832f);
            Flock("goat", 58f, 832f, 3, 2.5f);
            // the archers' butts outside the north gate, the line they shoot from
            for (int i = 0; i < 4; i++) Butt(116f + i * 16f, 684f, 0f, 1f);
            for (float X = 112f; X < 172f; X += 2f) Box(k.Plaster, W(X, G(X, 712f) + 0.03f, 712f), new Vector3(1.8f, 0.04f, 0.18f), 0f, new Color(0.86f, 0.84f, 0.76f));
            Prop("weapon_rack", 108f, 716f, 1.6f, 0f);
            // the rest of the ground inside the stakes: tents in clusters, a fire among them now and then
            {
                var taken = new List<Vector3>(); // (plan x, y, radius)
                for (int row = 0; row < 4; row++) for (int i = 0; i < 5; i++) taken.Add(new Vector3(92f + i * 24f + (row % 2) * 10f, 780f + row * 34f, 8f));
                foreach (var t in tents) taken.Add(new Vector3(t.x, t.y, 8f));
                foreach (var g in gates) taken.Add(new Vector3(g.x, g.y, 14f));
                foreach (var v in new[] { new Vector3(74f, 868f, 15f), new Vector3(223f, 800f, 16f), new Vector3(92f, 946f, 8f), new Vector3(210f, 764f, 14f), new Vector3(207f, 928f, 8f), new Vector3(58f, 832f, 8f),
                                          new Vector3(198f, 826f, 9f), new Vector3(122f, 868f, 5f), new Vector3(186f, 865f, 5f), new Vector3(150f, 832f, 5f), new Vector3(105f, 932f, 6f), new Vector3(172f, 932f, 6f),
                                          new Vector3(168f, 946f, 9f), new Vector3(232f, 851f, 10f), new Vector3(225f, 842f, 8f), new Vector3(140f, 742f, 10f) })
                    taken.Add(v);
                foreach (float deg in new[] { 40f, 140f, 220f, 320f }) { float a = deg * Mathf.Deg2Rad; taken.Add(new Vector3(PcX + Mathf.Cos(a) * (PcRX - 5f), PcY + Mathf.Sin(a) * (PcRY - 5f), 7f)); }
                int added = 0, fires = 0;
                for (float Y = 735f; Y < 960f; Y += 17f)
                    for (float X = 40f; X < 245f; X += 17f)
                    {
                        float x = X + R(-3f, 3f), y = Y + R(-3f, 3f);
                        float ex = (x - PcX) / PcRX, ey = (y - PcY) / PcRY;
                        if (ex * ex + ey * ey > 0.8f) continue;
                        if (Mathf.Abs(y - 858f) < 9f && x > 105f) continue; // (the road through the camp)
                        bool free = true; foreach (var t in taken) if (Vector2.Distance(new Vector2(x, y), new Vector2(t.x, t.y)) < t.z + 4f) { free = false; break; }
                        if (!free) continue;
                        taken.Add(new Vector3(x, y, 7f));
                        if (added % 6 == 5) { Brazier(x, y, true); Rug(x + 2.5f, y + 1.5f, R(0f, 90f), 2f, 1.4f, J(PersRed * 0.8f), J(Gold * 0.7f)); fires++; }
                        else
                        {
                            double c = rng.NextDouble();
                            Model("persian_tent", x, y, R(3f, 3.4f), R(0f, 360f), c < 0.65 ? PersRed : c < 0.85 ? new Color(0.82f, 0.78f, 0.68f) : new Color(0.28f, 0.3f, 0.52f));
                            if (rng.NextDouble() < 0.3) LeanStack(x + 3.2f, y - 1.5f);
                        }
                        added++;
                    }
                Debug.Log($"[TEB] the Persian camp filled: {added - fires} more tents, {fires} more fires");
            }
            // the guards at the pavilion and the north gate
            Mark("g_pcamp4", 84f, 860f, 0.1f, Vector3.right); Mark("g_pcamp5", 84f, 876f, 0.1f, Vector3.right);
            Mark("g_pcamp6", 134f, 731f, 0.1f, Vector3.forward); Mark("g_pcamp7", 146f, 731f, 0.1f, Vector3.forward);
        }

        /// <summary>A watch tower of timber: four legs, a platform with its rail, a cloth roof, a ladder.</summary>
        static void WatchTower(float X, float Y, float yaw)
        {
            float g = Span(X, Y, 1.8f, 1.8f, yaw).x, top = g + 6f;
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = W(X, 0f, Y);
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
                {
                    Vector3 p = c + q * new Vector3(sx * 1.5f, 0f, sz * 1.5f);
                    Solid(k.Wood, new Vector3(p.x, (g + top + 1.2f) * 0.5f - 0.3f, p.z), new Vector3(0.28f, top + 1.2f - g + 0.6f, 0.28f), yaw, J(Timber * 0.85f));
                    Beam(k.Wood, new Vector3(p.x, g + 0.5f, p.z), c + q * new Vector3(-sx * 1.5f, 0f, sz * 1.5f) + Vector3.up * (g + 3.5f), 0.12f, J(Timber * 0.7f));
                }
            Solid(k.Wood, c + Vector3.up * top, new Vector3(3.6f, 0.2f, 3.6f), yaw, J(Timber));
            foreach (float s in new[] { -1f, 1f })
            {
                Box(k.Wood, c + q * new Vector3(s * 1.75f, 0f, 0f) + Vector3.up * (top + 0.6f), new Vector3(0.1f, 0.12f, 3.5f), yaw, J(Timber * 0.8f));
                Box(k.Wood, c + q * new Vector3(0f, 0f, s * 1.75f) + Vector3.up * (top + 0.6f), new Vector3(3.5f, 0.12f, 0.1f), yaw, J(Timber * 0.8f));
                Box(k.Cloth, c + q * new Vector3(0f, 0f, s * 1.75f) + Vector3.up * (top + 0.35f), new Vector3(3.4f, 0.5f, 0.04f), yaw, PersRed);
            }
            Gable(k.Cloth, c + Vector3.up * (top + 2.2f), 3.8f, 3.8f, 1.1f, yaw, J(PersRed * 0.9f), 0.2f);
            // the ladder up its outer side
            Vector3 l0 = c + q * new Vector3(0f, 0f, 2.3f), l1 = c + q * new Vector3(0f, 0f, 1.85f);
            foreach (float s in new[] { -0.3f, 0.3f }) Beam(k.Wood, l0 + q * new Vector3(s, 0f, 0f) + Vector3.up * g, l1 + q * new Vector3(s, 0f, 0f) + Vector3.up * (top + 0.2f), 0.07f, J(Timber));
            for (float y = g + 0.4f; y < top; y += 0.4f) { float u = (y - g) / (top - g); Box(k.Wood, Vector3.Lerp(l0, l1, u) + Vector3.up * y, new Vector3(0.6f, 0.05f, 0.05f), yaw, J(Timber)); }
        }

        /// <summary>Spears and shields leant against a tent's pole.</summary>
        static void LeanStack(float X, float Y)
        {
            float g = G(X, Y);
            for (int i = 0; i < 3; i++)
            {
                Vector3 foot = W(X + i * 0.25f, g, Y);
                BoxP(k.Wood, foot + new Vector3(0f, 1.2f, 0.25f), new Vector3(0.05f, 2.5f, 0.05f), Quaternion.Euler(-12f, R(-10f, 10f), 0f), J(Timber));
            }
            Octo(k.Wood, W(X + 0.9f, g + 0.45f, Y + 0.2f), Quaternion.Euler(-15f, 0f, 0f), 0.9f, 0.06f, J(new Color(0.55f, 0.4f, 0.25f)));
        }

        /// <summary>A pot hung over a fire on three sticks.</summary>
        static void Cauldron(float X, float Y)
        {
            float g = G(X, Y);
            Vector3 top = W(X, g + 2.1f, Y);
            for (int i = 0; i < 3; i++) { float a = i * 120f * Mathf.Deg2Rad; Beam(k.Wood, W(X + Mathf.Cos(a) * 1.1f, g, Y + Mathf.Sin(a) * 1.1f), top, 0.08f, J(Timber * 0.7f)); }
            Box(k.Iron, top - Vector3.up * 0.45f, new Vector3(0.03f, 0.8f, 0.03f), 0f, Iron);
            Lathe(k.Iron, W(X, g + 0.85f, Y), 0.5f, new[] { 0.6f, 0f, 1f, 0.35f, 0.95f, 0.8f, 0.8f, 1f }, J(Iron * 1.4f), 9);
        }

        /// <summary>A cage of stout bars: where the Persians keep the Thebans who would not bow.</summary>
        static void Cage(float X, float Y)
        {
            const float hw = 3.5f, hd = 2.5f, h = 2.6f;
            float g = Span(X, Y, hw, hd).x;
            Box(k.Wood, W(X, g + 0.05f, Y), new Vector3(hw * 2f, 0.1f, hd * 2f), 0f, J(Timber * 0.7f));
            Box(k.Wood, W(X, g + h, Y), new Vector3(hw * 2f + 0.2f, 0.15f, hd * 2f + 0.2f), 0f, J(Timber * 0.8f));
            for (float x = -hw; x <= hw + 0.01f; x += 0.55f) foreach (float s in new[] { -1f, 1f }) Box(k.Wood, W(X + x, g + h * 0.5f, Y + s * hd), new Vector3(0.12f, h, 0.12f), 0f, J(Timber * 0.75f));
            for (float z = -hd; z <= hd + 0.01f; z += 0.55f) foreach (float s in new[] { -1f, 1f }) Box(k.Wood, W(X + s * hw, g + h * 0.5f, Y + z), new Vector3(0.12f, h, 0.12f), 0f, J(Timber * 0.75f));
            foreach (float s in new[] { -1f, 1f }) { Col(W(X, g + h * 0.5f, Y + s * hd), new Vector3(hw * 2f, h, 0.2f)); Col(W(X + s * hw, g + h * 0.5f, Y), new Vector3(0.2f, h, hd * 2f)); }
            Box(k.Cloth, W(X - 1.5f, g + 0.15f, Y + 1f), new Vector3(1.8f, 0.12f, 0.8f), 10f, new Color(0.5f, 0.46f, 0.38f));
            Box(k.Cloth, W(X + 1.2f, g + 0.15f, Y - 0.8f), new Vector3(1.6f, 0.12f, 0.8f), -20f, new Color(0.45f, 0.42f, 0.36f));
            Mark("pc_cage0", X - 1.5f, Y + 1f, 0.1f, Vector3.back); Mark("pc_cage1", X + 1.4f, Y - 0.6f, 0.1f, Vector3.forward);
        }

        /// <summary>The satrap's pavilion: a purple roof on eight poles over rugs, the throne at the back, braziers, standards.</summary>
        static void Pavilion(float X, float Y)
        {
            const float w = 10f, d = 14f, h = 4.2f;
            float g = Span(X, Y, w * 0.5f, d * 0.5f).x + 0.1f;
            for (int i = 0; i < 4; i++) foreach (float s in new[] { -1f, 1f })
                {
                    float px = X + s * w * 0.5f, py = Y - d * 0.5f + i * d / 3f;
                    Solid(k.Wood, W(px, g + h * 0.5f, py), new Vector3(0.22f, h, 0.22f), 0f, J(new Color(0.5f, 0.3f, 0.15f)));
                    Box(k.Iron, W(px, g + h + 0.1f, py), new Vector3(0.3f, 0.3f, 0.3f), 45f, J(Gold));
                }
            Gable(k.Cloth, W(X, g + h, Y), d, w, 2.2f, 90f, J(PersPurple), 0.4f);
            foreach (float s in new[] { -1f, 1f }) Box(k.Cloth, W(X + s * w * 0.5f, g + h - 0.35f, Y), new Vector3(0.05f, 0.7f, d), 0f, J(Gold));
            // the back hanging, the rugs, the throne looking east to the road
            Box(k.Cloth, W(X - w * 0.5f + 0.1f, g + h * 0.5f, Y), new Vector3(0.06f, h, d), 0f, J(PersPurple * 0.8f));
            Rug(X, Y, 0f, w - 1f, d - 1f, J(new Color(0.55f, 0.15f, 0.12f)), J(Gold * 0.8f), g - 0.02f);
            Rug(X + 1f, Y, 0f, 3f, 6f, J(new Color(0.25f, 0.2f, 0.45f)), J(Gold), g + 0.02f);
            Box(k.Stone, W(X - 3.2f, g + 0.2f, Y), new Vector3(2.4f, 0.4f, 3f), 0f, J(Marble));
            Model("xerxes_throne", X - 3.2f, Y, 2.3f, 90f, null, g + 0.4f);
            foreach (float s in new[] { -1f, 1f }) { Model("bronze_brazier", X - 1.5f, Y + s * 3f, 1.3f, 0f, null, g); Flame(W(X - 1.5f, g + 1.3f, Y + s * 3f), 0.4f, 8f, 1.3f); }
            foreach (float s in new[] { -1f, 1f }) Standard(X + w * 0.5f + 1.5f, Y + s * 4.5f, 7f, s > 0 ? PersPurple : PersRed, true);
            for (int i = 0; i < 4; i++) Box(k.Cloth, W(X + 2f, g + 0.25f, Y - 3f + i * 2f), new Vector3(0.9f, 0.35f, 0.9f), R(-10f, 10f), J(i % 2 == 0 ? Gold : PersRed));
            Mark("pc_pavilion", X + 3f, Y, 0.1f, Vector3.left);
        }

        // ================================================================== the quarry
        static void Quarry()
        {
            const float X0 = 524f, X1 = 606f, Yf = 1478f, Yback = 1522f;
            float floor = ThebesGen.HeightAt(ThebesGen.WX(ThebesGen.QuarryX), ThebesGen.WZ(ThebesGen.QuarryY));
            QuarryFloor = floor;
            // the hill behind: the cut rises in three steps to meet it
            float back = 0f; for (float X = X0; X <= X1; X += 8f) back = Mathf.Max(back, G(X, Yback + 4f));
            float climb = Mathf.Max(back - floor, 12f);
            float[] tops = new float[3], fronts = { Yf, Yf + 13f, Yf + 26f };
            for (int t = 0; t < 3; t++) tops[t] = floor + climb * (t + 1) / 3f;
            for (int t = 0; t < 3; t++)
            {
                float xa = X0 + t * 6f, xb = X1 - t * 6f;
                for (float X = xa; X < xb - 0.1f; X += 9f)
                {
                    float wdt = Mathf.Min(9f, xb - X), cx = X + wdt * 0.5f, top = tops[t] + R(-0.35f, 0.35f);
                    float depth = Yback - fronts[t];
                    float lo = floor - 1.5f;
                    Color face = J(Limestone, 0.05f);
                    Solid(k.Plaster, W(cx, (lo + top) * 0.5f, fronts[t] + depth * 0.5f), new Vector3(wdt + 0.05f, top - lo, depth), 0f, face);
                    // the marks of the picks and wedges: grooves down the face, the courses across
                    float fh = top - (t == 0 ? floor : tops[t - 1]);
                    for (float gx = X + 0.8f; gx < X + wdt - 0.4f; gx += R(1.3f, 1.9f))
                        Box(k.Dark, W(gx, top - fh * 0.5f, fronts[t] - 0.02f), new Vector3(0.06f, fh - 0.1f, 0.05f), 0f, new Color(0.55f, 0.52f, 0.46f));
                    for (float gy = top - 1.2f; gy > top - fh + 0.3f; gy -= 1.2f)
                        Box(k.Dark, W(cx, gy, fronts[t] - 0.02f), new Vector3(wdt - 0.1f, 0.05f, 0.05f), 0f, new Color(0.6f, 0.57f, 0.5f));
                }
            }
            // the cut's two sides, up to the hill
            foreach (float sx in new[] { X0 - 2f, X1 + 2f })
                for (float Y = 1436f; Y < Yback; Y += 6f)
                {
                    float top = Mathf.Max(G(sx, Y + 3f), Y + 3f >= fronts[2] ? tops[2] : Y + 3f >= fronts[1] ? tops[1] : Y + 3f >= fronts[0] ? tops[0] : floor + 2f) + R(0.2f, 1f);
                    Solid(k.Plaster, W(sx, (floor - 1.5f + top) * 0.5f, Y + 3f), new Vector3(4f, top - floor + 1.5f, 6.05f), 0f, J(Limestone * 0.95f, 0.06f));
                }
            // blocks cut and lying, half cut still in the face, the drums of a column
            for (int i = 0; i < 3; i++) { float X = 540f + i * 17f; Box(k.Plaster, W(X, floor + 0.7f, Yf - 0.75f), new Vector3(2.2f, 1.4f, 1.5f), 0f, J(Limestone)); Box(k.Dark, W(X, floor + 0.7f, Yf - 1.52f), new Vector3(2.25f, 0.05f, 0.05f), 0f, new Color(0.4f, 0.38f, 0.34f)); Col(W(X, floor + 0.7f, Yf - 0.75f), new Vector3(2.2f, 1.4f, 1.5f)); }
            var placed = new List<Vector2>();
            for (int i = 0; i < 40 && placed.Count < 20; i++)
            {
                float X = R(530f, 600f), Y = R(1440f, 1470f);
                if (X > 568f && X < 584f && Y > 1462f) continue; // (the crane)
                if (X < 534f && Y > 1462f) continue;           // (the ramp)
                bool near = false; foreach (var p in placed) if (Vector2.Distance(p, new Vector2(X, Y)) < 3f) near = true;
                if (near) continue;
                placed.Add(new Vector2(X, Y));
                float s = R(1f, 1.7f), yaw = R(-20f, 20f);
                Solid(k.Plaster, W(X, floor + s * 0.5f, Y), new Vector3(s * R(1f, 1.5f), s, s), yaw, J(Limestone, 0.06f));
                if (rng.NextDouble() < 0.3) Solid(k.Plaster, W(X + R(-0.2f, 0.2f), floor + s + s * 0.4f, Y), new Vector3(s * 0.9f, s * 0.8f, s * 0.8f), yaw + R(-10f, 10f), J(Limestone, 0.06f));
            }
            for (int i = 0; i < 70; i++) { float X = R(526f, 604f), Y = R(1438f, 1477f), s = R(0.15f, 0.45f); Box(k.Stone, W(X, floor + s * 0.3f, Y), new Vector3(s, s * 0.6f, s * 0.8f), R(0f, 360f), J(Limestone * 0.95f, 0.08f)); }
            foreach (var (dx, dy) in new[] { (590f, 1449f), (593.5f, 1451.5f), (588f, 1453.5f) })
            {
                Lathe(k.Stone, W(dx, floor, dy), 1.1f, new[] { 0.7f, 0f, 0.7f, 1f, 0f, 1f }, J(Limestone * 1.03f), 12);
                Col(W(dx, floor + 0.55f, dy), new Vector3(1.3f, 1.1f, 1.3f));
            }
            Octo(k.Stone, W(596f, floor + 0.7f, 1458f), Quaternion.Euler(0f, 70f, 0f), 1.45f, 1.2f, J(Limestone));
            // the crane: two legs leaning together, the rope, the windlass, a block hanging
            {
                Vector3 a = W(571f, floor, 1468f), b = W(581f, floor, 1468f), apex = W(576f, floor + 9.5f, 1472f), stake = W(576f, floor, 1458f);
                Beam(k.Wood, a, apex, 0.3f, J(Timber), true); Beam(k.Wood, b, apex, 0.3f, J(Timber), true);
                Beam(k.Wood, apex, stake, 0.05f, new Color(0.5f, 0.44f, 0.32f));
                Box(k.Wood, apex, new Vector3(0.12f, 0.6f, 0.12f), 0f, J(Timber));
                Vector3 hang = W(576f, floor + 3.2f, 1472f);
                Box(k.Wood, (apex + hang) * 0.5f, new Vector3(0.05f, apex.y - hang.y, 0.05f), 0f, new Color(0.5f, 0.44f, 0.32f));
                Box(k.Plaster, hang - Vector3.up * 0.7f, new Vector3(1.6f, 1.2f, 1.2f), 15f, J(Limestone));
                Vector3 drum = W(576f, floor + 0.8f, 1466f);
                Octo(k.Wood, drum, Quaternion.Euler(0f, 90f, 0f), 0.6f, 2.4f, J(Timber));
                foreach (float s in new[] { -1f, 1f }) { Solid(k.Wood, drum + new Vector3(s * 1.3f, -0.4f, 0f), new Vector3(0.2f, 1f, 0.6f), 0f, J(Timber * 0.8f)); Box(k.Wood, drum + new Vector3(s * 1.5f, 0.3f, 0f), new Vector3(0.08f, 0.8f, 0.08f), 0f, J(Timber)); }
            }
            // a block on its sledge, on rollers, ready to go down to the city
            {
                Vector3 s = W(552f, floor, 1446f);
                foreach (float z in new[] { -1.4f, 0f, 1.4f }) LogP(s + new Vector3(0f, 0.16f, z), 90f, 2.2f, 0.16f);
                foreach (float x in new[] { -0.6f, 0.6f }) Box(k.Wood, s + new Vector3(x, 0.4f, 0f), new Vector3(0.2f, 0.18f, 4f), 0f, J(Timber));
                Solid(k.Plaster, s + new Vector3(0f, 1.25f, 0f), new Vector3(1.6f, 1.5f, 2.6f), 0f, J(Limestone));
            }
            // the ramps up the steps (the cut's west side, then its east)
            Ramp(W(529f, floor, 1466f), W(529f, tops[0], Yf + 4f), 3f, k.Stone, J(Limestone * 0.9f));
            Ramp(W(597f, tops[0], Yf + 5f), W(597f, tops[1], Yf + 17f), 3f, k.Stone, J(Limestone * 0.9f));
            // the workers' huts, their water, the tools, a cart loaded with a block on the track
            Cottage(516f, 1428f, 90f, 6f, 4.5f, 2.8f, true);
            Shed(536f, 1430f, 0f, 5f, 3.5f, 2.6f, J(ThatchC));
            for (int i = 0; i < 3; i++) Amphora(W(533f + i * 0.8f, floor, 1431f), 1f, J(new Color(0.72f, 0.4f, 0.24f)));
            Trough(541f, 1433f, false);
            for (int i = 0; i < 5; i++) { Vector3 f = W(547f + i * 0.5f, floor, Yf - 0.25f); BoxP(k.Wood, f + new Vector3(0f, 0.6f, -0.1f), new Vector3(0.05f, 1.3f, 0.05f), Quaternion.Euler(-12f, 0f, 0f), J(Timber)); Box(k.Iron, f + new Vector3(0f, 1.2f, -0.22f), new Vector3(0.45f, 0.08f, 0.07f), 0f, Iron * 1.5f); }
            Model("supply_cart", 604f, 1432f, 2.2f, 300f);
            Box(k.Stone, W(604f, G(604f, 1432f) + 1.5f, 1432f), new Vector3(1.4f, 0.9f, 1.3f), 300f, J(Limestone));
            // the workers: at the face, on the first step, at the blocks
            for (int i = 0; i < 3; i++) Marks["q_work" + i] = W(545f + i * 17f, floor + 0.1f, Yf - 1.9f);
            for (int i = 0; i < 3; i++) Faces["q_work" + i] = Vector3.back;
            Marks["q_work3"] = W(560f, tops[0] + 0.15f, Yf + 2.2f); Faces["q_work3"] = Vector3.back;
            Marks["q_work4"] = W(589.5f, floor + 0.1f, 1446.5f); Faces["q_work4"] = (W(590f, 0f, 1449f) - W(589.5f, 0f, 1446.5f)).normalized;
            Marks["quarry"] = W(565f, floor + 0.1f, 1452f);
        }

        // ================================================================== the citadel of the Minyans
        static void Citadel()
        {
            const float CX = ThebesGen.CitadelX, CY = ThebesGen.CitadelY, RX = 38f, RY = 33f;
            Vector2 gate = new Vector2(CX + RX, CY), postern = new Vector2(CX, CY - RY);
            // the ring of cyclopean blocks: two courses, gaps at the lion gate and the postern, three stretches fallen
            float[] fallen = { 150f, 215f, 300f };
            int n = 76;
            for (int i = 0; i < n; i++)
            {
                float deg = (i + 0.5f) * 360f / n, a = deg * Mathf.Deg2Rad;
                float X = CX + Mathf.Cos(a) * RX, Y = CY + Mathf.Sin(a) * RY;
                if (Vector2.Distance(new Vector2(X, Y), gate) < 3.6f || Vector2.Distance(new Vector2(X, Y), postern) < 1.8f) continue;
                bool down = false; foreach (float f in fallen) if (Mathf.Abs(Mathf.DeltaAngle(deg, f)) < 11f) down = true;
                float yaw = YawOf(-Mathf.Sin(a) * RX, Mathf.Cos(a) * RY) + R(-5f, 5f);
                float len = 2f * Mathf.PI * Mathf.Sqrt((RX * RX + RY * RY) * 0.5f) / n + 0.35f;
                float g = Span(X, Y, 2f, 1.8f, yaw).x;
                float h1 = down ? R(0.8f, 1.4f) : R(2.6f, 3.2f);
                Solid(k.Plaster, W(X, g + h1 * 0.5f - 0.6f, Y), new Vector3(3.8f, h1 + 1.2f, len), yaw, J(Cyclop, 0.1f));
                if (!down)
                {
                    float h2 = R(1.6f, 3f);
                    Solid(k.Plaster, W(X, g + h1 + h2 * 0.5f - 0.2f, Y), new Vector3(R(3f, 3.5f), h2, len * R(0.7f, 1f)), yaw + R(-6f, 6f), J(Cyclop * 1.05f, 0.1f));
                    if (rng.NextDouble() < 0.35) Box(k.Plaster, W(X, g + h1 + h2 + 0.3f, Y), new Vector3(2.4f, 0.9f, len * 0.6f), yaw + R(-10f, 10f), J(Cyclop, 0.1f));
                }
                else
                    for (int r = 0; r < 4; r++)
                    {
                        float ox = Mathf.Cos(a) * R(2f, 7f), oy = Mathf.Sin(a) * R(2f, 7f), s = R(1f, 2f);
                        Solid(k.Plaster, W(X + ox + R(-1.5f, 1.5f), G(X + ox, Y + oy) + s * 0.3f, Y + oy + R(-1.5f, 1.5f)), new Vector3(s * 1.4f, s, s * 1.2f), R(0f, 90f), J(Cyclop, 0.1f));
                    }
            }
            LionGate(gate.x, gate.y);
            Postern(postern.x, postern.y);
            // the grave circle inside the gate: two rings of upright slabs capped, the shafts of the kings' graves, their stelae
            {
                const float GX = 72f, GYc = 442f, r = 7f;
                float g = Span(GX, GYc, r, r).x;
                float toGate = Mathf.Atan2(gate.y - GYc, gate.x - GX) * Mathf.Rad2Deg;
                int m = 44;
                for (int i = 0; i < m; i++)
                {
                    float deg = i * 360f / m; if (Mathf.Abs(Mathf.DeltaAngle(deg, toGate)) < 11f) continue;
                    float a = deg * Mathf.Deg2Rad, yaw = YawOf(-Mathf.Sin(a), Mathf.Cos(a));
                    foreach (float rr in new[] { r - 0.5f, r + 0.5f })
                    {
                        float X = GX + Mathf.Cos(a) * rr, Y = GYc + Mathf.Sin(a) * rr;
                        Solid(k.Stone, W(X, g + 0.45f, Y), new Vector3(0.22f, 1.1f, 0.95f), yaw, J(Limestone * 0.92f, 0.05f));
                    }
                    if (i % 2 == 0) Box(k.Stone, W(GX + Mathf.Cos(a) * r, g + 1.05f, GYc + Mathf.Sin(a) * r), new Vector3(1.3f, 0.12f, 1.6f), yaw, J(Limestone * 0.9f));
                }
                foreach (var (dx, dy, yaw) in new[] { (-3f, -2f, 10f), (2f, -3f, 80f), (-2f, 2.5f, 0f), (3f, 2f, 95f), (0f, 0f, 45f) })
                {
                    Box(k.Dark, W(GX + dx, g + 0.02f, GYc + dy), new Vector3(2.4f, 0.05f, 1.3f), yaw, new Color(0.14f, 0.12f, 0.1f));
                    Box(k.Stone, W(GX + dx, g + 0.1f, GYc + dy), new Vector3(2.8f, 0.15f, 1.7f), yaw, J(Cyclop * 0.9f));
                }
                for (int i = 0; i < 3; i++)
                {
                    float X = GX - 3f + i * 3f, Y = GYc - 4.6f;
                    Solid(k.Stone, W(X, g + 0.9f, Y), new Vector3(0.75f, 1.8f, 0.2f), R(-8f, 8f), J(Limestone * 0.95f));
                    for (int s = 0; s < 3; s++) Box(k.Stone, W(X, g + 0.6f + s * 0.4f, Y + 0.11f), new Vector3(0.5f, 0.05f, 0.03f), 0f, J(Limestone * 0.8f));
                }
                Marks["c_stele"] = W(GX, g + 0.1f, GYc - 3.4f); Faces["c_stele"] = Vector3.forward;
            }
            // the palace on the top: the court, the porch with its two columns, the vestibule, the hall round the hearth
            {
                const float PX = 44f, PY = 422f;
                float g = Span(PX, PY, 14f, 7f).x;
                Pave(PX + 14f, PY - 6f, PX + 26f, PY + 6f, J(new Color(0.72f, 0.68f, 0.6f)), 0.08f);
                void Low(float x0, float y0, float x1, float y1)
                {
                    float len = Vector2.Distance(new Vector2(x0, y0), new Vector2(x1, y1)), yaw = YawOf(x1 - x0, y1 - y0);
                    int segs = Mathf.Max(1, Mathf.CeilToInt(len / 2.5f));
                    for (int i = 0; i < segs; i++)
                    {
                        float t = (i + 0.5f) / segs, X = Mathf.Lerp(x0, x1, t), Y = Mathf.Lerp(y0, y1, t), hh = R(0.5f, 1.9f), gg = G(X, Y);
                        Solid(k.Stone, W(X, gg + hh * 0.5f - 0.3f, Y), new Vector3(0.9f, hh + 0.6f, len / segs + 0.04f), yaw, J(Cyclop * 1.1f, 0.06f));
                    }
                }
                Low(PX - 14f, PY - 6f, PX + 12f, PY - 6f); Low(PX - 14f, PY + 6f, PX + 12f, PY + 6f); Low(PX - 14f, PY - 6f, PX - 14f, PY + 6f);
                Low(PX, PY - 6f, PX, PY - 1.6f); Low(PX, PY + 1.6f, PX, PY + 6f);
                Low(PX + 6f, PY - 6f, PX + 6f, PY - 2f); Low(PX + 6f, PY + 2f, PX + 6f, PY + 6f);
                // the rooms round it, only their footings left
                Low(PX - 14f, PY - 16f, PX + 8f, PY - 16f); Low(PX - 14f, PY - 16f, PX - 14f, PY - 6f); Low(PX - 4f, PY - 16f, PX - 4f, PY - 10f); Low(PX + 8f, PY - 16f, PX + 8f, PY - 9f);
                Low(PX - 14f, PY + 16f, PX + 6f, PY + 16f); Low(PX - 14f, PY + 6f, PX - 14f, PY + 16f); Low(PX - 3f, PY + 10f, PX - 3f, PY + 16f);
                // the hearth, the four column bases round it, the throne's place, the porch's columns (one standing broken)
                Vector3 hearth = W(PX - 7f, g + 0.05f, PY);
                Lathe(k.Stone, hearth, 0.3f, new[] { 6.6f, 0f, 6.6f, 1f, 5.6f, 1f, 5.6f, 0.6f, 0f, 0.6f }, J(Limestone * 0.9f), 16);
                Disc(k.Plaster, hearth + Vector3.up * 0.19f, Quaternion.Euler(90f, 0f, 0f), 1.6f, 0.02f, new Color(0.55f, 0.2f, 0.14f));
                foreach (float sx in new[] { -1f, 1f }) foreach (float sy in new[] { -1f, 1f }) Lathe(k.Stone, W(PX - 7f + sx * 3.5f, G(PX - 7f + sx * 3.5f, PY + sy * 3.5f), PY + sy * 3.5f), 0.3f, new[] { 1.6f, 0f, 1.6f, 1f, 0f, 1f }, J(Limestone), 10);
                Solid(k.Stone, W(PX - 7f, g + 0.25f, PY + 5f), new Vector3(1.6f, 0.5f, 1f), 0f, J(Limestone));
                Model("broken_column", PX + 9f, PY - 2.2f, 2.4f, 30f, new Color(0.62f, 0.58f, 0.52f));
                Lathe(k.Stone, W(PX + 9f, G(PX + 9f, PY + 2.2f), PY + 2.2f), 0.3f, new[] { 1.6f, 0f, 1.6f, 1f, 0f, 1f }, J(Limestone), 10);
                Octo(k.Stone, W(PX + 15f, G(PX + 15f, PY + 3f) + 0.4f, PY + 3f), Quaternion.Euler(0f, 30f, 0f), 0.85f, 1.1f, J(Limestone * 0.95f));
                Octo(k.Stone, W(PX + 17f, G(PX + 17f, PY + 4.5f) + 0.4f, PY + 4.5f), Quaternion.Euler(0f, 50f, 0f), 0.85f, 1f, J(Limestone * 0.95f));
                Marks["c_hearth"] = hearth + Vector3.up * 0.3f;
            }
            // the broken columns, the scattered blocks, the wild olives and bushes, goats among the stones
            for (int i = 0; i < 4; i++) Model("broken_column", CX + R(-25f, 15f), CY + R(-22f, 22f), R(1.2f, 2.4f), R(0f, 360f), new Color(0.6f, 0.56f, 0.5f));
            for (int i = 0; i < 14; i++)
            {
                float a = R(0f, Mathf.PI * 2f), rr = R(0.4f, 1.3f), X = CX + Mathf.Cos(a) * RX * rr, Y = CY + Mathf.Sin(a) * RY * rr, s = R(0.8f, 1.8f);
                if (Vector2.Distance(new Vector2(X, Y), gate) < 8f) continue;
                Solid(k.Plaster, W(X, G(X, Y) + s * 0.3f, Y), new Vector3(s * 1.3f, s * 0.9f, s), R(0f, 90f), J(Cyclop, 0.1f));
            }
            foreach (var (x, y) in new[] { (30f, 445f), (70f, 405f), (58f, 450f) }) TreeAt("olive_tree", x, y, R(3.5f, 5f));
            for (int i = 0; i < 10; i++) { float a = R(0f, 6.28f), rr = R(0.2f, 1.6f); Prop("greek_bush", CX + Mathf.Cos(a) * RX * rr, CY + Mathf.Sin(a) * RY * rr, R(0.9f, 1.5f), R(0f, 360f), null, false); }
            Flock("goat", CX - 10f, CY + 24f, 4, 6f);
            Marks["citadel"] = W(CX + 20f, G(CX + 20f, CY) + 0.1f, CY);
        }

        /// <summary>The lion gate: two great jambs, the lintel, the triangle over it with the two lions at their column, the
        /// court before it between the wall and its bastion. Faces east (+X).</summary>
        static void LionGate(float X, float Y)
        {
            float g = Span(X, Y, 4f, 3f, 90f).x;
            var q = Quaternion.Euler(0f, 90f, 0f);
            Vector3 c = W(X, 0f, Y);
            Vector3 L(float x, float y, float z) { var v = c + q * new Vector3(x, 0f, z); v.y = g + y; return v; }
            Color big = J(Cyclop * 1.08f, 0.05f), slab = J(Limestone * 0.86f, 0.04f);
            Box(k.Stone, L(0f, 0.05f, 0f), new Vector3(3.4f, 0.3f, 3.2f), 90f, J(Cyclop * 0.95f));
            foreach (float s in new[] { -1f, 1f })
            {
                Solid(k.Stone, L(s * 1.95f, 1.75f, 0f), new Vector3(1.3f, 3.5f, 3.1f), 90f, big);
                Solid(k.Plaster, L(s * 3.9f, 3.4f, -0.2f), new Vector3(2.6f, 7.4f, 3.6f), 90f, J(Cyclop, 0.08f)); // (the wall's ends against it)
            }
            Solid(k.Stone, L(0f, 4f, 0f), new Vector3(5.4f, 1f, 3.3f), 90f, big);
            // the relieving triangle filled with its slab; the lions rampant, their forepaws on the altar, the column between
            float t0 = 4.5f, t1 = 7.3f;
            for (int i = 0; i < 6; i++)
            {
                float u0 = i / 6f, u1 = (i + 1) / 6f, wv = Mathf.Lerp(4.4f, 0.4f, (u0 + u1) * 0.5f);
                Box(k.Stone, L(0f, Mathf.Lerp(t0, t1, (u0 + u1) * 0.5f), 1.45f), new Vector3(wv, (t1 - t0) / 6f + 0.02f, 0.4f), 90f, slab);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                Box(k.Stone, L(s * 2.2f, (t0 + t1) * 0.5f + 0.3f, 1.2f), new Vector3(1.1f, t1 - t0 + 0.6f, 0.6f), 90f, J(Cyclop, 0.06f));
                // a lion: hind legs, the body rising to the altar, the forelegs, the head turned out
                var lq = q * Quaternion.Euler(0f, 0f, s * 28f);
                BoxP(k.Stone, L(s * 1.05f, t0 + 1.05f, 1.72f), new Vector3(0.5f, 1.5f, 0.16f), lq, slab * 1.08f);
                BoxP(k.Stone, L(s * 1.35f, t0 + 0.25f, 1.72f), new Vector3(0.16f, 0.55f, 0.16f), q, slab * 1.08f);
                BoxP(k.Stone, L(s * 0.95f, t0 + 0.25f, 1.72f), new Vector3(0.16f, 0.55f, 0.16f), q, slab * 1.08f);
                BoxP(k.Stone, L(s * 0.5f, t0 + 1.55f, 1.72f), new Vector3(0.5f, 0.13f, 0.16f), q * Quaternion.Euler(0f, 0f, -s * 25f), slab * 1.08f);
                BoxP(k.Stone, L(s * 0.68f, t0 + 2.05f, 1.75f), new Vector3(0.34f, 0.32f, 0.22f), q, slab * 1.1f);
            }
            Box(k.Stone, L(0f, t0 + 0.6f, 1.72f), new Vector3(0.9f, 0.35f, 0.16f), 90f, slab * 1.05f);
            Box(k.Stone, L(0f, t0 + 1.3f, 1.72f), new Vector3(0.3f, 1.1f, 0.16f), 90f, slab * 1.1f);
            Box(k.Stone, L(0f, t0 + 1.95f, 1.72f), new Vector3(0.55f, 0.2f, 0.16f), 90f, slab * 1.1f);
            // the court before the gate: the wall on the left, the bastion on the right
            for (int i = 0; i < 4; i++)
            {
                float z = 2.5f + i * 3f;
                Solid(k.Plaster, L(-4.7f, 2.6f + R(-0.4f, 0.4f) - 0.6f, z), new Vector3(2.8f, 5.2f, 3.05f), 90f + R(-3f, 3f), J(Cyclop, 0.1f));
                Solid(k.Plaster, L(5.8f, 3.2f + R(-0.4f, 0.4f) - 0.6f, z + 1f), new Vector3(4.2f, 6.4f, 3.05f), 90f + R(-3f, 3f), J(Cyclop, 0.1f));
            }
            Marks["c_gate"] = L(0f, 0.25f, 6f); Faces["c_gate"] = q * Vector3.back;
        }

        static void Postern(float X, float Y)
        {
            float g = Span(X, Y, 2f, 2f).x;
            foreach (float s in new[] { -1f, 1f }) Solid(k.Stone, W(X + s * 1.4f, g + 1.3f, Y), new Vector3(1f, 2.6f, 2.6f), 0f, J(Cyclop * 1.05f));
            Solid(k.Stone, W(X, g + 2.9f, Y), new Vector3(3.6f, 0.7f, 2.7f), 0f, J(Cyclop * 1.08f));
        }

        // ================================================================== the tomb under its mound (the "treasury")
        static void Tholos()
        {
            const float X = ThebesGen.TholosX, Y = ThebesGen.TholosY, Rin = 7f, Hin = 10f, Ro = 16.5f;
            float fy = -1e9f;
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f; fy = Mathf.Max(fy, G(X + Mathf.Cos(a) * Rin, Y + Mathf.Sin(a) * Rin)); }
            fy = Mathf.Max(fy, G(X, Y)) + 0.15f;
            TholosFloor = fy;
            float top = fy + Hin + 2.5f, doorH = 5.4f;
            Vector3 C = W(X, 0f, Y);
            const int S = 24, N = 14;
            bool Door(int i) { float mid = (i + 0.5f) * 360f / S; return Mathf.Abs(Mathf.DeltaAngle(mid, 0f)) < 14f; } // (the door to the east, +x)
            Vector3 P(float r, float a, float y) => new Vector3(C.x + Mathf.Cos(a) * r, y, C.z + Mathf.Sin(a) * r);
            // the corbelled dome inside, course over course closing to the capstone
            for (int j = 0; j < N; j++)
            {
                float y0 = fy + Hin * j / N, y1 = fy + Hin * (j + 1) / N;
                float r0 = Rin * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(j / (float)N, 1.7f))), r1 = Rin * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((j + 1) / (float)N, 1.7f)));
                for (int i = 0; i < S; i++)
                {
                    if (Door(i) && y1 <= fy + doorH + 0.01f) continue;
                    float a0 = i * Mathf.PI * 2f / S, a1 = (i + 1) * Mathf.PI * 2f / S, am = (a0 + a1) * 0.5f;
                    Color cc = J(new Color(0.62f, 0.58f, 0.5f), 0.07f);
                    Face(k.Stone, cc, new Vector3(-Mathf.Cos(am), 0.3f * j / N, -Mathf.Sin(am)), P(r0, a0, y0), P(r0, a1, y0), P(r1, a1, y1), P(r1, a0, y1));
                }
            }
            // the floor, the walls one bumps into, the mound of earth over it all
            Box(k.Stone, new Vector3(C.x, fy - 0.6f, C.z), new Vector3(Rin * 2f, 1.2f, Rin * 2f), 0f, J(new Color(0.55f, 0.5f, 0.42f)));
            Col(new Vector3(C.x, fy - 0.6f, C.z), new Vector3(Rin * 2.1f, 1.2f, Rin * 2.1f));
            for (int i = 0; i < S; i++)
            {
                if (Door(i)) continue;
                float am = (i + 0.5f) * Mathf.PI * 2f / S;
                PS2Spawn.BoxCollider(cols, P(Rin + 0.6f, am, fy + 3f), new Vector3(1.2f, 6f, Rin * 2f * Mathf.PI / S + 0.3f), Quaternion.Euler(0f, -am * Mathf.Rad2Deg, 0f));
            }
            const int M = 9;
            float Hm(float r) => fy - 1f + (top - fy + 1f) * (1f - Mathf.Pow(r / Ro, 2.2f));
            for (int j = 0; j < M; j++)
            {
                float r0 = Ro * (1f - j / (float)M), r1 = Ro * (1f - (j + 1) / (float)M);
                float y0 = Hm(r0), y1 = Hm(r1);
                for (int i = 0; i < S; i++)
                {
                    if (Door(i) && y1 <= fy + doorH + 1.2f) continue;
                    float a0 = i * Mathf.PI * 2f / S, a1 = (i + 1) * Mathf.PI * 2f / S, am = (a0 + a1) * 0.5f;
                    Color grass = J(Color.Lerp(EarthC, new Color(0.46f, 0.48f, 0.3f), 0.5f + 0.4f * Mathf.Sin(i * 1.7f + j)), 0.06f);
                    Face(k.Plaster, grass, new Vector3(Mathf.Cos(am), 0.6f, Mathf.Sin(am)), P(r0, a0, y0), P(r0, a1, y0), P(r1, a1, y1), P(r1, a0, y1));
                }
                // the mound one walks on: a ring of slopes (not at the door)
                for (int i = 0; i < S; i++)
                {
                    if (Door(i)) continue;
                    float am = (i + 0.5f) * Mathf.PI * 2f / S, rm = (r0 + r1) * 0.5f;
                    if (rm < Rin + 1.2f) continue;
                    float ym = (y0 + y1) * 0.5f;
                    PS2Spawn.BoxCollider(cols, P(rm, am, (ym + fy - 2f) * 0.5f), new Vector3(r0 - r1 + 0.3f, ym - fy + 2f, rm * 2f * Mathf.PI / S + 0.3f), Quaternion.Euler(0f, -am * Mathf.Rad2Deg, 0f));
                }
            }
            // the doorway through the mound (the stomion), its lintel, the dark triangle over it, the facade of dressed stone
            {
                var q = Quaternion.Euler(0f, 90f, 0f);
                Vector3 L(float x, float y, float z) { var v = C + q * new Vector3(x, 0f, z); v.y = fy + y; return v; }
                float zin = Rin - 0.3f, zout = Ro - 0.5f, zm = (zin + zout) * 0.5f, zl = zout - zin;
                Color ash = J(new Color(0.7f, 0.66f, 0.58f), 0.04f);
                foreach (float s in new[] { -1f, 1f }) Solid(k.Stone, L(s * 1.8f, doorH * 0.5f, zm), new Vector3(1f, doorH, zl), 90f, ash);
                Solid(k.Stone, L(0f, doorH + 0.5f, zm), new Vector3(4.6f, 1f, zl), 90f, ash);
                Box(k.Stone, L(0f, doorH + 1.5f, zm), new Vector3(6f, 1f, zl), 90f, ash * 0.97f);
                // the facade, the void over the lintel
                Color fac = J(new Color(0.72f, 0.68f, 0.6f));
                foreach (float s in new[] { -1f, 1f }) Solid(k.Stone, L(s * 3.15f, (doorH + 4f) * 0.5f, zout + 0.4f), new Vector3(3.7f, doorH + 4f, 0.8f), 90f, fac);
                Solid(k.Stone, L(0f, doorH + 2f, zout + 0.4f), new Vector3(2.62f, 4f, 0.8f), 90f, fac);
                for (int i = 0; i < 4; i++) { float wv = Mathf.Lerp(2.6f, 0.4f, i / 4f); Box(k.Dark, L(0f, doorH + 1.3f + i * 0.5f, zout + 0.82f), new Vector3(wv, 0.5f, 0.05f), 90f, Hole); }
                foreach (float s in new[] { -1f, 1f }) Box(k.Stone, L(s * 2.1f, doorH * 0.5f, zout + 0.85f), new Vector3(0.5f, doorH, 0.1f), 90f, J(new Color(0.42f, 0.5f, 0.38f))); // (half columns, green stone)
                // the dromos: two walls of dressed stone running out east, lower as the ground falls
                for (int i = 0; i < 5; i++)
                {
                    float z = zout + 1f + i * 3.2f + 1.6f, hh = Mathf.Lerp(doorH + 3f, 1.4f, i / 4f);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Vector3 p = L(s * 3.4f, 0f, z); float gg = ThebesGen.HeightAt(p.x, p.z);
                        Solid(k.Stone, new Vector3(p.x, (gg - 0.5f + fy + hh) * 0.5f, p.z), new Vector3(1.2f, fy + hh - gg + 0.5f, 3.25f), 90f, J(new Color(0.68f, 0.64f, 0.56f), 0.05f));
                    }
                }
                Marks["tholos_door"] = L(0f, 0.15f, zout + 4f); Faces["tholos_door"] = q * Vector3.back;
            }
            // inside: the robbers' fire, their bedrolls and spades, the larnax at the back (closed), bones
            Brazier(X - 1f, Y + 1.5f, true, fy);
            Box(k.Cloth, new Vector3(C.x + 2f, fy + 0.07f, C.z + 3f), new Vector3(0.9f, 0.12f, 2f), 20f, new Color(0.45f, 0.38f, 0.28f));
            Box(k.Cloth, new Vector3(C.x + 3f, fy + 0.07f, C.z - 2.5f), new Vector3(0.9f, 0.12f, 2f), -30f, new Color(0.38f, 0.33f, 0.26f));
            BoxP(k.Wood, new Vector3(C.x - 2f, fy + 0.8f, C.z - 5.6f), new Vector3(0.05f, 1.6f, 0.05f), Quaternion.Euler(14f, 0f, 0f), J(Timber));
            Box(k.Iron, new Vector3(C.x - 2f, fy + 0.1f, C.z - 5.4f), new Vector3(0.3f, 0.05f, 0.35f), 0f, Iron * 1.4f);
            {
                Vector3 lx = new Vector3(C.x - 5.2f, fy, C.z);
                Solid(k.Plaster, lx + Vector3.up * 0.45f, new Vector3(1f, 0.9f, 2f), 0f, J(new Color(0.76f, 0.56f, 0.4f)));
                Box(k.Plaster, lx + Vector3.up * 0.95f, new Vector3(1.1f, 0.18f, 2.1f), 0f, J(new Color(0.7f, 0.5f, 0.35f)));
                foreach (float s in new[] { -0.5f, 0f, 0.5f }) Box(k.Dark, lx + new Vector3(0.51f, 0.5f, s * 1.6f), new Vector3(0.02f, 0.5f, 0.08f), 0f, new Color(0.3f, 0.12f, 0.08f));
                Box(k.Dark, lx + new Vector3(0.51f, 0.75f, 0f), new Vector3(0.02f, 0.06f, 1.9f), 0f, new Color(0.3f, 0.12f, 0.08f));
                Marks["tholos_chest"] = lx + new Vector3(1.6f, 0.15f, 0f); Faces["tholos_chest"] = Vector3.left;
            }
            for (int i = 0; i < 6; i++) Box(k.Plaster, new Vector3(C.x + R(-5f, 3f), fy + 0.05f, C.z + R(-5f, 5f)), new Vector3(R(0.1f, 0.4f), 0.06f, 0.07f), R(0f, 180f), new Color(0.85f, 0.82f, 0.74f));
            for (int i = 0; i < 3; i++) Marks["tholos_robber" + i] = new Vector3(C.x + 1f + i * 1.5f, fy + 0.15f, C.z - 1.5f + i * 1.5f);
            Marks["tholos"] = new Vector3(C.x, fy + 0.15f, C.z);
        }

        // ================================================================== the woodcutters
        static void Woodcutters()
        {
            const float X = 25f, Y = 1055f;
            // the wood round the clearing: pines and a few oaks, thick to the west
            int trees = 0;
            for (int i = 0; i < 400 && trees < 130; i++)
            {
                float a = R(0f, Mathf.PI * 2f), r = R(24f, 90f);
                float x = X + Mathf.Cos(a) * r * (Mathf.Cos(a) < 0f ? 1.2f : 0.85f), y = Y + Mathf.Sin(a) * r;
                if (ThebesGen.TrackDist(x, y) < 5f || ThebesGen.InField(x, y, 4f) || ThebesGen.RiverDist(x, y) < 8f) continue;
                if (Vector2.Distance(new Vector2(x, y), new Vector2(PcX, PcY)) < PcRY + 12f) continue;
                TreeAt(rng.NextDouble() < 0.8 ? "pine_tree" : "oak_tree", x, y, R(8f, 13f)); trees++;
            }
            // the stumps of what they have cut
            for (int i = 0; i < 16; i++)
            {
                float a = R(0f, Mathf.PI * 2f), r = R(6f, 23f), x = X + Mathf.Cos(a) * r, y = Y + Mathf.Sin(a) * r;
                if (ThebesGen.TrackDist(x, y) < 3f) continue;
                float h = R(0.35f, 0.7f), g = G(x, y);
                Lathe(k.Wood, W(x, g - 0.05f, y), h, new[] { 0.9f / h * 0.5f, 0f, 0.75f / h * 0.5f, 1f, 0f, 1f }, J(new Color(0.36f, 0.27f, 0.19f)), 8);
                Octo(k.Wood, W(x, g + h - 0.03f, y), Quaternion.Euler(90f, 0f, 0f), 0.75f, 0.03f, J(new Color(0.78f, 0.62f, 0.4f)));
                Col(W(x, g + h * 0.5f, y), new Vector3(0.6f, h, 0.6f));
            }
            // trunks felled and lying, a pile of logs, cords of firewood
            foreach (var (x, y, yaw, len) in new[] { (12f, 1048f, 30f, 10f), (32f, 1066f, 110f, 9f), (18f, 1070f, 70f, 8f) })
            {
                Vector3 c = W(x, G(x, y) + 0.32f, y);
                Log(c, Quaternion.Euler(0f, yaw, 0f), len, 0.32f);
                Col(c, new Vector3(0.55f, 0.55f, len), yaw);
            }
            {
                const float px = 38f, py = 1042f;
                float g = G(px, py);
                for (int row = 0; row < 4; row++)
                    for (int i = 0; i < 4 - row; i++)
                        Log(W(px + (i - (3 - row) * 0.5f) * 0.6f, g + 0.28f + row * 0.5f, py), Quaternion.Euler(0f, 0f, 0f), 5f, 0.28f);
                Col(W(px, g + 1f, py), new Vector3(2.6f, 2f, 5f));
            }
            Cord(8f, 1062f, 0f, 4f, 1.3f); Cord(8f, 1063.2f, 0f, 3.2f, 1f);
            // the saw pit: the pit, a log over it on its trestles, the long saw
            {
                const float sx = 28f, sy = 1052f;
                float g = G(sx, sy);
                Box(k.Dark, W(sx, g + 0.02f, sy), new Vector3(1.4f, 0.05f, 6f), 0f, new Color(0.1f, 0.08f, 0.06f));
                foreach (float s in new[] { -1f, 1f }) Box(k.Wood, W(sx + s * 0.85f, g + 0.12f, sy), new Vector3(0.3f, 0.25f, 6.4f), 0f, J(Timber));
                Sawhorse(W(sx, g, sy - 2.2f), 90f); Sawhorse(W(sx, g, sy + 2.2f), 90f);
                LogP(W(sx, g + 0.95f, sy), 0f, 6.5f, 0.3f);
                Box(k.Iron, W(sx + 0.2f, g + 1.2f, sy + 1f), new Vector3(0.02f, 1.6f, 0.18f), 0f, Iron * 1.6f);
            }
            // the chopping block and its axe; the hut, the charcoal kiln smoking, the mule and the cart of logs
            {
                float g = G(20f, 1058f);
                Lathe(k.Wood, W(20f, g, 1058f), 0.6f, new[] { 0.65f, 0f, 0.6f, 1f, 0f, 1f }, J(new Color(0.4f, 0.3f, 0.2f)), 8);
                BoxP(k.Wood, W(20.1f, g + 0.95f, 1058f), new Vector3(0.05f, 0.75f, 0.05f), Quaternion.Euler(0f, 0f, 20f), J(Timber));
                Box(k.Iron, W(20f, g + 0.62f, 1058f), new Vector3(0.05f, 0.14f, 0.22f), 0f, Iron * 1.6f);
            }
            Cottage(2f, 1040f, 90f, 6.5f, 5f, 2.8f, true);
            Shed(4f, 1052f, 90f, 4f, 3f, 2.4f, J(ThatchC));
            Mound(W(52f, G(52f, 1066f), 1066f), 3f, 2.3f, new Color(0.22f, 0.2f, 0.17f));
            Brazier(48f, 1070f, true);
            Model("supply_cart", 48f, 1049f, 2.2f, 75f);
            for (int i = 0; i < 3; i++) Log(W(48f, G(48f, 1049f) + 1.35f + (i == 2 ? 0.45f : 0f), 1049f) + Quaternion.Euler(0f, 75f, 0f) * new Vector3(i == 2 ? 0f : (i - 0.5f) * 0.55f, 0f, 0f), Quaternion.Euler(0f, 75f, 0f), 3.6f, 0.24f);
            StableHorse(W(53f, G(53f, 1045f), 1045f), Vector3.left, new Color(0.4f, 0.33f, 0.26f));
            // where they work
            foreach (var (id, x, y, tx, ty) in new[] { ("w_cut0", 14f, 1046.5f, 12f, 1048f), ("w_cut1", 31f, 1064.5f, 32f, 1066f), ("w_cut2", 20.9f, 1057.5f, 20f, 1058f), ("w_cut3", 27f, 1050f, 28f, 1052f) })
            {
                Marks[id] = W(x, G(x, y) + 0.1f, y);
                Faces[id] = (W(tx, 0f, ty) - W(x, 0f, y)).normalized;
            }
            Marks["woodcut"] = W(X, G(X, Y) + 0.1f, Y);
        }

        // ================================================================== the farms
        static void Farmsteads()
        {
            Farm2("farm_ismenos", 1335f, 770f, 270f);
            Farm2("farm_dirce", 205f, 1180f, 90f);
            Farm2("farm_south", 815f, 1320f, 270f);
            Farm2("farm_postern", 1010f, 440f, 180f);
        }

        /// <summary>A farm: the house and the barn round a yard walled with field stones, the threshing floor, the hives,
        /// the haystacks, the well, the oven, a pen of sheep, the olives behind; <paramref name="yaw"/> where the yard opens.</summary>
        static void Farm2(string id, float X, float Y, float yaw)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector2 P(float x, float z) { var v = q * new Vector3(x, 0f, z); return new Vector2(X + v.x, Y - v.z); }
            var h = P(0f, -7f); Cottage(h.x, h.y, yaw, 11f, 7f, 3.8f);
            var b = P(-8f, 1f); Cottage(b.x, b.y, yaw + 90f, 9f, 6f, 3.2f, true);
            // the yard's wall, its opening on the front
            var c0 = P(-12f, -11f); var c1 = P(12f, -11f); var c2 = P(12f, 10f); var c3 = P(-12f, 10f); var o0 = P(-3f, 10f); var o1 = P(3f, 10f);
            FieldWall(c0.x, c0.y, c1.x, c1.y); FieldWall(c1.x, c1.y, c2.x, c2.y); FieldWall(c3.x, c3.y, c0.x, c0.y);
            FieldWall(c2.x, c2.y, o1.x, o1.y); FieldWall(o0.x, o0.y, c3.x, c3.y);
            var w = P(5f, 2f); ThebesProps.Build(models, "well_small", W(w.x, G(w.x, w.y) - 0.03f, w.y), ThebesProps.Tall("well_small"), yaw);
            var ov = P(8.5f, -3f); Oven(W(ov.x, G(ov.x, ov.y), ov.y));
            var pi = P(9f, 5f); for (int i = 0; i < 3; i++) Pithos(W(pi.x + i * 0.9f, G(pi.x, pi.y), pi.y), 1.2f);
            var cart = P(-2f, 5f); Model("supply_cart", cart.x, cart.y, 2.2f, yaw + R(60f, 120f));
            // outside: the threshing floor, the haystacks, the hives, the sheep, an olive grove
            var tf = P(-6f, 22f); ThreshingFloor(tf.x, tf.y, 4.5f);
            var hs = P(8f, 18f); Model("haystack", hs.x, hs.y, 3f, R(0f, 90f)); var hs2 = P(11f, 22f); Model("haystack", hs2.x, hs2.y, 2.4f, R(0f, 90f));
            var hv = P(17f, -4f); Hives(hv.x, hv.y, yaw + 90f, 5);
            var pen = P(-20f, -2f); Pen(pen.x, pen.y); Flock(rng.NextDouble() < 0.5 ? "sheep" : "goat", pen.x, pen.y, 3, 2.5f);
            var fl = P(20f, 26f); Flock("sheep", fl.x, fl.y, 5, 7f);
            for (int i = 0; i < 12; i++) { var t = P(-16f - (i % 4) * 7f, -16f - (i / 4) * 7f); if (!ThebesGen.InField(t.x, t.y, 2f) && ThebesGen.RiverDist(t.x, t.y) > 6f) TreeAt("olive_tree", t.x + R(-1f, 1f), t.y + R(-1f, 1f), R(4f, 5.5f)); }
            // the farmers: at the threshing floor, at the oven
            var m0 = P(-6f, 18f); Marks[id + "_work0"] = W(m0.x, G(m0.x, m0.y) + 0.15f, m0.y); Faces[id + "_work0"] = q * Vector3.back;
            var m1 = P(8.5f, -1.4f); Marks[id + "_work1"] = W(m1.x, G(m1.x, m1.y) + 0.1f, m1.y); Faces[id + "_work1"] = q * Vector3.back;
            Marks[id] = W(X, G(X, Y) + 0.1f, Y);
        }

        // ================================================================== the houses outside the Proitide gate
        static void Suburb()
        {
            // along the north road, both sides, looking at it; a well, a herm at the way in, their gardens behind
            var road = new[] { new Vector2(712f, 420f), new Vector2(734f, 500f), new Vector2(745f, 546f) };
            Vector2 At(float t, out Vector2 dir)
            {
                float s = t * 2f; int i = Mathf.Min(1, Mathf.FloorToInt(s)); float u = s - i;
                dir = (road[i + 1] - road[i]).normalized; return Vector2.Lerp(road[i], road[i + 1], u);
            }
            var spots = new[] { (0.22f, -1f), (0.38f, -1f), (0.55f, -1f), (0.7f, -1f), (0.3f, 1f), (0.47f, 1f), (0.62f, 1f), (0.78f, 1f) };
            foreach (var (t, side) in spots)
            {
                var p = At(t, out var d); var n = new Vector2(-d.y, d.x) * side;
                float off = R(11f, 14f); var h = p + n * off;
                float w = R(7f, 9.5f), dd = R(6f, 7.5f);
                Cottage(h.x, h.y, YawOf(-n.x, -n.y), w, dd, R(3.2f, 3.8f), rng.NextDouble() < 0.3);
                // the garden behind: rows of greens, a fence of sticks
                var g = p + n * (off + dd * 0.5f + 5f);
                for (int r = -2; r <= 2; r++)
                {
                    var rp = g + d * r * 1.2f; float gy = G(rp.x, rp.y);
                    Box(k.Plaster, W(rp.x, gy + 0.18f, rp.y), new Vector3(0.6f, 0.35f, 5f), YawOf(n.x, n.y), J(new Color(0.34f, 0.46f, 0.2f), 0.1f));
                }
                if (rng.NextDouble() < 0.5) Amphora(W(h.x + d.x * (w * 0.5f + 0.8f), G(h.x, h.y), h.y + d.y * (w * 0.5f + 0.8f)), 1f, J(new Color(0.72f, 0.4f, 0.24f)));
            }
            { var p = At(0.5f, out var d); var n = new Vector2(-d.y, d.x); var w = p + n * 6.5f; ThebesProps.Build(models, "well_roof", W(w.x, G(w.x, w.y) - 0.03f, w.y), ThebesProps.Tall("well_roof"), YawOf(d.x, d.y)); }
            { var p = At(0.12f, out var d); var n = new Vector2(-d.y, d.x); var hp = p + n * 5f; Herm(hp.x, hp.y); }
            { var p = At(0.9f, out var d); var n = new Vector2(-d.y, d.x); var bp = p - n * 6f; ThebesProps.Build(models, "bench_stone", W(bp.x, G(bp.x, bp.y) - 0.03f, bp.y), ThebesProps.Tall("bench_stone"), YawOf(n.x, n.y)); }
            Flock("goat", 690f, 470f, 3, 5f);
        }

        // ================================================================== the tombs by the Electra gate
        static void Necropolis()
        {
            var road = new[] { new Vector2(745f, 1176f), new Vector2(722f, 1240f), new Vector2(700f, 1300f) };
            for (int i = 0; i < 14; i++)
            {
                float t = 0.12f + i * 0.055f, s = t * 2f; int seg = Mathf.Min(1, Mathf.FloorToInt(s)); float u = s - seg;
                var p = Vector2.Lerp(road[seg], road[seg + 1], u); var d = (road[seg + 1] - road[seg]).normalized; var n = new Vector2(-d.y, d.x) * (i % 2 == 0 ? 1f : -1f);
                var at = p + n * R(7f, 12f);
                float yaw = YawOf(-n.x, -n.y);
                switch (i % 4)
                {
                    case 0: Stele(at.x, at.y, yaw, R(1.3f, 1.8f)); break;
                    case 1: // a family's plot: a low wall round it, a stele and a lekythos of marble
                    {
                        var q = Quaternion.Euler(0f, yaw, 0f);
                        Vector2 L(float x, float z) { var v = q * new Vector3(x, 0f, z); return new Vector2(at.x + v.x, at.y - v.z); }
                        var a0 = L(-3f, -2.5f); var a1 = L(3f, -2.5f); var a2 = L(3f, 2.5f); var a3 = L(-3f, 2.5f);
                        FieldWall(a0.x, a0.y, a1.x, a1.y, 1.1f); FieldWall(a1.x, a1.y, a2.x, a2.y, 1.1f); FieldWall(a3.x, a3.y, a0.x, a0.y, 1.1f);
                        Stele(at.x, at.y, yaw, 1.6f);
                        var lk = L(1.6f, -1f); Amphora(W(lk.x, G(lk.x, lk.y) + 0.1f, lk.y), 1.1f, new Color(0.9f, 0.88f, 0.82f));
                        break;
                    }
                    case 2: Mound(W(at.x, G(at.x, at.y) - 0.1f, at.y), 3f, 1.3f, Color.Lerp(EarthC, new Color(0.45f, 0.47f, 0.3f), 0.5f)); Stele(at.x - n.x * 2.4f, at.y - n.y * 2.4f, yaw, 1f); break;
                    default: // a youth in marble on his base, over his grave
                    {
                        float g = G(at.x, at.y);
                        Solid(k.Stone, W(at.x, g + 0.5f, at.y), new Vector3(1.3f, 1f, 1.3f), yaw, J(WallStone));
                        Model("hoplite_statue", at.x, at.y, 2.1f, yaw + 180f, new Color(0.9f, 0.88f, 0.82f), g + 1f);
                        break;
                    }
                }
                if (i % 3 == 0) TreeAt("cypress_tree", at.x + n.x * 4f, at.y + n.y * 4f, R(8f, 11f));
            }
        }

        // ================================================================== the potters by the Ismenos
        static void Potters()
        {
            const float X = 1228f, Y = 895f;
            Shed(X, Y, 90f, 8f, 5f, 3f, J(ThatchC));
            Cottage(X - 9f, Y - 6f, 90f, 7f, 5f, 3.2f);
            // two kilns (round, their fire mouths glowing), the clay pit, the sherds, pots drying in rows
            foreach (var (kx, ky) in new[] { (X + 9f, Y - 4f), (X + 9f, Y + 4f) })
            {
                float g = G(kx, ky);
                Lathe(k.Plaster, W(kx, g, ky), 2.4f, new[] { 0.72f, 0f, 0.75f, 0.45f, 0.6f, 0.85f, 0.32f, 1f, 0f, 1f }, J(new Color(0.66f, 0.42f, 0.28f)), 12);
                Box(k.Dark, W(kx - 1.75f, g + 0.4f, ky), new Vector3(0.1f, 0.6f, 0.7f), 0f, Hole);
                Flame(W(kx - 1.9f, g + 0.15f, ky), 0.35f, 6f, 1.1f);
                Col(W(kx, g + 1.2f, ky), new Vector3(3.2f, 2.4f, 3.2f));
            }
            Box(k.Dark, W(X - 2f, G(X - 2f, Y + 10f) + 0.02f, Y + 10f), new Vector3(5f, 0.05f, 3.5f), 10f, new Color(0.42f, 0.28f, 0.2f));
            Mound(W(X + 14f, G(X + 14f, Y + 9f), Y + 9f), 2f, 0.8f, new Color(0.6f, 0.34f, 0.22f));
            for (int r = 0; r < 2; r++)
            {
                float py = Y - 7f + r * 1.6f, g = G(X + 2f, py);
                Box(k.Wood, W(X + 2f, g + 0.6f, py), new Vector3(6f, 0.08f, 0.9f), 0f, J(Timber));
                foreach (float s in new[] { -2.8f, 2.8f }) Box(k.Wood, W(X + 2f + s, g + 0.3f, py), new Vector3(0.1f, 0.6f, 0.8f), 0f, J(Timber));
                for (int i = 0; i < 6; i++) Amphora(W(X - 0.5f + i * 1f, g + 0.64f, py), R(0.7f, 1f), J(new Color(0.74f, 0.44f, 0.28f)));
            }
            for (int i = 0; i < 6; i++) Model("greek_amphora", X - 4f + (i % 3) * 0.9f, Y + 3f + (i / 3) * 0.9f, 1f, R(0f, 360f));
            // the wheel under the shed
            {
                float g = G(X, Y);
                Lathe(k.Wood, W(X - 1f, g, Y), 0.6f, new[] { 0.15f, 0f, 0.15f, 0.9f, 0.6f, 0.9f, 0.6f, 1f, 0f, 1f }, J(Timber), 10);
                Lathe(k.Plaster, W(X - 1f, g + 0.6f, Y), 0.3f, new[] { 0.5f, 0f, 0.7f, 0.5f, 0.4f, 1f, 0f, 1f }, J(new Color(0.6f, 0.4f, 0.3f)), 8);
            }
            Marks["p_work0"] = W(X - 1.9f, G(X, Y) + 0.1f, Y); Faces["p_work0"] = Vector3.right;
            Marks["p_work1"] = W(X - 2f, G(X - 2f, Y + 8f) + 0.1f, Y + 8f); Faces["p_work1"] = Vector3.back;
            Marks["potters"] = W(X, G(X, Y) + 0.1f, Y + 5f);
        }
    }
}
