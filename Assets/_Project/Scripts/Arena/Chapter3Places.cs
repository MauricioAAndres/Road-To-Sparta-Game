using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;
using G3 = Gladiator.Arena.Chapter3Gen;

namespace Gladiator.Arena
{
    /// <summary>
    /// The places of chapter III, built with chapter I's pieces (<see cref="Chapter1Places"/>): Thebes' Electra gate
    /// behind, the Persians' horses, the bridge of the Asopos, Plataea in its walls, Hysiae, the places of the mountain's
    /// three ways, the pass, the fort of Eleutherae and Megara's gates. Bare: nobody lives in them yet.
    /// </summary>
    public static partial class Chapter1Places
    {
        static readonly List<Transform> homeDoors3 = new List<Transform>();
        static readonly List<Gladiator.Town.TownLot> lots3 = new List<Gladiator.Town.TownLot>();
        public static int Homes3, Houses3;

        static void Fresh3() { stone = new MeshBuilder(); wood = new MeshBuilder(); plaster = new MeshBuilder(); roof = new MeshBuilder(); cloth = new MeshBuilder(); dark = new MeshBuilder(); rocks = new MeshBuilder(); }
        static Vector3 Spot3(string id) { var p = G3.Of(id); return Chapter3Land.At(p.X, p.Y); }
        /// <summary>Builds something round a point of the place, turned by itself.</summary>
        static void There(float x, float z, float yaw, System.Action build)
        {
            var (oo, tt) = (o, turn); float y = G(x, z); o = W(x, y, z); turn += yaw; build(); o = oo; turn = tt;
        }
        static float Road3(Vector3 w) => Chapter3Land.Land.Sample(Chapter3Land.Land.RoadDist, G3.PixelX(w.x), G3.PixelY(w.z));

        public static void Build3(Transform parent)
        {
            rng = new System.Random(479);
            Marks.Clear(); Things.Clear(); Folk.Clear(); PortHomes.Clear(); homeDoors3.Clear(); lots3.Clear(); Homes3 = Houses3 = 0;
            root = new GameObject("Chapter3Places").transform; root.SetParent(parent, false);
            models = new GameObject("Models").transform; models.SetParent(root, false);
            cols = new GameObject("Colliders").transform; cols.SetParent(root, false);
            foreach (var p in G3.Places)
            {
                Fresh3(); o = Spot3(p.Id); turn = 0f; where = p.Id;
                switch (p.Id)
                {
                    case "electra": CityGate3(20f, 300f, true); break;
                    case "farm": Farm3(); break;
                    case "horsecamp": HorseCamp3(); break;
                    case "bridge": Bridge3(); break;
                    case "spring": Spring3(); break;
                    case "demeter": turn = 200f; Temple3(16f, 9f, 6, 4, 5.2f, new Color(0.84f, 0.78f, 0.66f)); foreach (float s in new[] { -1f, 1f }) { Model("cypress_tree", s * 13f, 9f, 8f, R(0f, 90f)); Model("cypress_tree", s * 13f, -7f, 7f, R(0f, 90f)); } Model("greek_altar", 0f, 13f, 1.3f, 0f, null, G(0f, 13f)); break;
                    case "plataea": Plataea3(); break;
                    case "hysiae": Hysiae3(); break;
                    case "actaeon": Actaeon3(); break;
                    case "halt": Halt3(); break;
                    case "charcoal": Charcoal3(); break;
                    case "den": BanditCamp(); break;
                    case "folds": Folds3(); break;
                    case "nymphs": Nymphs3(); break;
                    case "zeus": Zeus3(); break;
                    case "meadow": Meadow3(); break;
                    case "heads": Heads3(); break;
                    case "eleutherae": Eleutherae3(); break;
                    case "megara": turn = 180f; CityGate3(20f, 230f, false); break;
                }
                Flush(p.Id);
            }
            Fresh3(); Signs3(); Flush("signs");
            var homes = Gladiator.Town.TownBuilder.BuildHomesAt(models, lots3); PortHomes.AddRange(homes);
            foreach (var h in homes) if (h.Floor == 0) Homes3++;
            Debug.Log($"[CH3] places: {G3.Places.Length}, {Homes3} homes one can go into, {Houses3} closed houses, {cols.childCount} colliders, {models.childCount} models");
        }

        // ------------------------------------------------------------------ pieces
        /// <summary>A free-standing stretch of wall between two points of the place.</summary>
        static void Wall3(Vector3 a, Vector3 b)
        {
            var (oo, tt) = (o, turn); a = W(a.x, 0f, a.z); b = W(b.x, 0f, b.z); o = Vector3.zero; turn = 0f;
            WallPiece(new Vector3(a.x, 0f, a.z), new Vector3(b.x, 0f, b.z)); o = oo; turn = tt;
        }
        static void Tower3(float x, float z, float wide, float tall, float yaw = 0f, bool fire = false)
        {
            There(x, z, yaw, () =>
            {
                float g = 1e9f; foreach (float a in new[] { -0.5f, 0.5f }) foreach (float b in new[] { -0.5f, 0.5f }) g = Mathf.Min(g, G(a * wide, b * wide));
                Box(stone, 0f, (g - 1.5f + tall) * 0.5f, 0f, wide, tall - g + 1.5f, wide, J(WallStone * 1.04f, 0.03f));
                Box(stone, 0f, tall + 0.3f, 0f, wide + 1.1f, 0.6f, wide + 1.1f, J(WallStone * 1.12f, 0.03f), 0f, false);
                for (int s = 0; s < 4; s++) for (int k = -1; k <= 1; k++) { Vector3 p = Quaternion.Euler(0f, s * 90f, 0f) * new Vector3(k * wide * 0.36f, 0f, wide * 0.52f); Box(stone, p.x, tall + 1.2f, p.z, 1.2f, 1.3f, 0.6f, J(WallStone, 0.05f), s * 90f, false); }
                for (int s = 0; s < 4; s++) { Vector3 p = Quaternion.Euler(0f, s * 90f, 0f) * new Vector3(0f, 0f, wide * 0.5f + 0.03f); Box(dark, p.x, tall * 0.65f, p.z, 0.3f, 1.2f, 0.06f, new Color(0.08f, 0.07f, 0.06f), s * 90f, false); }
                if (fire) Model("bronze_brazier", 0f, 0f, 1.3f, 0f, null, tall + 0.6f);
            });
        }
        /// <summary>A ring of walls (or a square of them) with open gates at the angles given (degrees, 0 north), a tower at
        /// each side of a gate and one every so often.</summary>
        static float Ring3(float rad, float a, bool square)
        {
            float s = Mathf.Sin(a * Mathf.Deg2Rad), c = Mathf.Cos(a * Mathf.Deg2Rad);
            return square ? rad / Mathf.Max(Mathf.Abs(s), Mathf.Abs(c)) : rad * (1f + 0.05f * Mathf.Sin(a * 3f * Mathf.Deg2Rad + 1f) + 0.035f * Mathf.Sin(a * 5f * Mathf.Deg2Rad)); // a town's wall is no circle
        }
        /// <summary>Where the roads go through a town's wall: the angles for its gates.</summary>
        static float[] Gates3(float rad)
        {
            var at = new List<float>();
            foreach (var r in G3.Roads)
            {
                bool was = false, first = true;
                foreach (var q in Chapter1Gen.Line(r.Pts))
                {
                    Vector3 d = new Vector3(G3.WorldX(q[0]) - o.x, 0f, G3.WorldZ(q[1]) - o.z); float a = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; bool inside = d.magnitude < Ring3(rad, a, false);
                    if (!first && inside != was && !at.Exists(g => Mathf.Abs(Mathf.DeltaAngle(g, a)) < 8f)) at.Add((a + 360f) % 360f);
                    was = inside; first = false;
                }
            }
            return at.ToArray();
        }
        static void Walls3(float rad, float[] gates, bool square, int every)
        {
            const float Half = 6.2f; System.Array.Sort(gates);
            Vector3 P(float a) => new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), 0f, Mathf.Cos(a * Mathf.Deg2Rad)) * Ring3(rad, a, square);
            float gap = Half / rad * Mathf.Rad2Deg;
            for (int g = 0; g < gates.Length; g++)
            {
                float a = gates[g] + gap, b = (g + 1 < gates.Length ? gates[g + 1] : gates[0] + 360f) - gap;
                int n = Mathf.Max(1, Mathf.CeilToInt((b - a) * Mathf.Deg2Rad * rad / 8f));
                var pts = new List<float>(); for (int i = 0; i <= n; i++) pts.Add(a + (b - a) * i / n);
                if (square) { for (float c = 45f; c < 800f; c += 90f) if (c > a + 2f && c < b - 2f) pts.Add(c); pts.Sort(); }
                for (int i = 1; i < pts.Count; i++) Wall3(P(pts[i - 1]), P(pts[i]));
                for (int i = 1; i < pts.Count - 1; i++) if (square ? Mathf.Abs(Mathf.DeltaAngle(pts[i], Mathf.Round((pts[i] - 45f) / 90f) * 90f + 45f)) < 0.01f : i % every == 0) { var t = P(pts[i]); Tower3(t.x, t.z, 7f, 11.5f, pts[i], i % (every * 2) == 0); }
                // the gate: its two towers, the passage carried over it
                Vector3 m = P(gates[g]);
                foreach (float s in new[] { -1f, 1f }) { Vector3 t = m + Quaternion.Euler(0f, gates[g], 0f) * new Vector3(s * (Half + 1.2f), 0f, 0f); Tower3(t.x, t.z, 6f, 12f, gates[g], true); }
                There(m.x, m.z, gates[g], () =>
                {
                    Box(stone, 0f, 8.4f, 0f, Half * 2f - 2f, 3f, 4.4f, J(WallStone, 0.03f)); Box(stone, 0f, 10.1f, 0f, Half * 2f - 2f, 0.5f, 5f, J(WallStone * 1.1f, 0.03f), 0f, false);
                    foreach (float s in new[] { -1f, 1f }) { Box(wood, s * 4.1f, 3.4f, -3.6f, 0.25f, 6.8f, 3.4f, J(Timber * 0.75f)); for (int k = 0; k < 3; k++) Box(dark, s * 3.95f, 1.4f + k * 2f, -3.6f, 0.08f, 0.25f, 3.3f, new Color(0.45f, 0.33f, 0.18f), 0f, false); }
                });
            }
        }
        /// <summary>A temple with its columns all round, its front to +z.</summary>
        static void Temple3(float len, float wid, int nLen, int nWid, float tall, Color c)
        {
            float lo = 0f; foreach (float a in new[] { -0.5f, 0.5f }) foreach (float b in new[] { -0.5f, 0.5f }) lo = Mathf.Min(lo, G(a * wid, b * len));
            Box(stone, 0f, lo * 0.5f - 0.5f, 0f, wid + 5f, 1f - lo, len + 5f, J(Grey, 0.04f));
            for (int k = 0; k < 3; k++) Box(stone, 0f, 0.2f + k * 0.35f, 0f, wid + 4f - k, 0.4f, len + 4f - k, J(c, 0.03f));
            float y = 1.1f;
            for (int i = 0; i < nLen; i++) foreach (float s in new[] { -1f, 1f }) Column(s * wid * 0.5f, y, -len * 0.5f + len * i / (nLen - 1f), 0.4f, tall, c);
            for (int i = 1; i < nWid - 1; i++) foreach (float s in new[] { -1f, 1f }) Column(-wid * 0.5f + wid * i / (nWid - 1f), y, s * len * 0.5f, 0.4f, tall, c);
            Box(stone, 0f, y + tall * 0.5f, -len * 0.06f, wid * 0.62f, tall, len * 0.62f, J(c * 0.93f, 0.03f));
            Box(dark, 0f, y + tall * 0.38f, len * 0.25f + 0.02f, 1.6f, tall * 0.76f, 0.1f, new Color(0.12f, 0.09f, 0.07f), 0f, false);
            Box(stone, 0f, y + tall + 0.45f, 0f, wid + 1.4f, 0.8f, len + 1.4f, J(c, 0.03f), 0f, false);
            float W2 = wid * 0.5f + 1f, L2 = len * 0.5f + 1f, h0 = y + tall + 0.85f, rise = wid * 0.24f;
            foreach (float s in new[] { -1f, 1f })
            {
                Face2(roof, J(Tile, 0.05f), W(s * W2, h0, L2), W(0f, h0 + rise, L2), W(0f, h0 + rise, -L2), W(s * W2, h0, -L2));
                Face2(stone, J(c * 0.97f, 0.02f), W(-W2, h0, s * (L2 - 0.3f)), W(W2, h0, s * (L2 - 0.3f)), W(0f, h0 + rise, s * (L2 - 0.3f)));
            }
        }
        /// <summary>Houses in rings round the middle, off the roads and off what is kept free (x, z, radius): the first ones
        /// can be gone into, the rest are shut.</summary>
        static void Streets3(float from, float to, float step, int open, float[] free)
        {
            var at = new List<Vector2>(); int made = 0;
            for (float r = from; r <= to; r += step)
            {
                int n = Mathf.FloorToInt(2f * Mathf.PI * r / 17.5f); float a0 = R(0f, 360f);
                for (int i = 0; i < n; i++)
                {
                    float a = a0 + i * 360f / n; Vector2 p = new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)) * (r + R(-1f, 1f));
                    bool ok = Road3(W(p.x, 0f, p.y)) > 11.5f; foreach (var q in at) if ((q - p).magnitude < 15.5f) ok = false;
                    for (int k = 0; k < free.Length; k += 3) if ((new Vector2(free[k], free[k + 1]) - p).magnitude < free[k + 2] + 8f) ok = false;
                    if (!ok) continue; at.Add(p);
                    float yaw = a + 180f + R(-4f, 4f); bool in1 = made % 3 != 2 && lots3.Count < open; made++;
                    if (in1) Home(lots3.Count, p.x, p.y, yaw, made % 7 == 3, made % 5 == 1, lots3, homeDoors3, 3000);
                    else { House(p.x, p.y, yaw, R(8.5f, 11f), R(8f, 10f), R(4.2f, 6.5f), made % 4 == 0); Chapter3Land.Instance?.ClearTrees(W(p.x, 0f, p.y), 8f); Houses3++; }
                }
            }
        }
        static void Well3(float x, float z)
        {
            There(x, z, 0f, () =>
            {
                for (int k = 0; k < 8; k++) Box(stone, Mathf.Sin(k * 0.785f) * 1.5f, 0.5f, Mathf.Cos(k * 0.785f) * 1.5f, 1.25f, 1f, 0.4f, J(Grey), k * 45f);
                Box(dark, 0f, 0.55f, 0f, 2.4f, 0.06f, 2.4f, new Color(0.08f, 0.12f, 0.15f), 0f, false);
                foreach (float s in new[] { -1f, 1f }) Box(wood, s * 1.5f, 1.6f, 0f, 0.18f, 3.2f, 0.18f, J(Timber), 0f, false);
                Box(wood, 0f, 3.1f, 0f, 3.6f, 0.18f, 0.18f, J(Timber), 0f, false);
            });
        }
        static void Pool3(float x, float z, float w, float d)
        {
            float y = G(x, z);
            foreach (float s in new[] { -1f, 1f }) { Box(stone, x + s * w * 0.5f, y + 0.2f, z, 0.45f, 0.9f, d + 0.45f, J(Grey * 1.1f)); Box(stone, x, y + 0.2f, z + s * d * 0.5f, w + 0.45f, 0.9f, 0.45f, J(Grey * 1.1f)); }
            Box(dark, x, y + 0.42f, z, w, 0.06f, d, new Color(0.2f, 0.42f, 0.5f), 0f, false);
        }
        static void Loose3(float x, float z, float rad, int n, float tall) { for (int k = 0; k < n; k++) { float a = R(0f, 6.283f), d = R(0.2f, 1f) * rad, px = x + Mathf.Sin(a) * d, pz = z + Mathf.Cos(a) * d; Chapter1Land.RockInto(rocks, W(px, G(px, pz), pz), R(0.3f, 0.6f) * tall, R(0.4f, 1f) * tall, R(0f, 360f), rng.Next()); } }

        // ------------------------------------------------------------------ the places
        /// <summary>A city's gate, shut, in its wall, the roofs behind it. The road comes to it from -z.</summary>
        static void CityGate3(float z, float reach, bool thebes)
        {
            Color st = thebes ? new Color(0.72f, 0.62f, 0.48f) : new Color(0.78f, 0.74f, 0.64f), flag = thebes ? new Color(0.16f, 0.22f, 0.5f) : new Color(0.75f, 0.72f, 0.6f);
            foreach (float s in new[] { -1f, 1f })
            {
                for (float x = 11f; x < reach; x += 8f) Wall3(new Vector3(s * x, 0f, z), new Vector3(s * (x + 8f), 0f, z));
                for (float x = 60f; x < reach; x += 56f) Tower3(s * x, z, 7.6f, 14f, 0f, x < 130f);
                Tower3(s * 9.4f, z, 8f, 15f, 0f, true);
                Box(cloth, s * 9.4f, 8f, z - 4.1f, 2.2f, 5.6f, 0.08f, flag, 0f, false);
                Model("bronze_brazier", s * 6.4f, z - 7f, 1.6f, 0f, null, G(s * 6.4f, z - 7f));
            }
            Box(stone, 0f, 10.6f, z, 11f, 4.4f, 6f, J(st)); Box(wood, 0f, 4f, z, 11f, 8.6f, 0.8f, J(Timber * 0.75f));
            for (int k = 0; k < 4; k++) Box(dark, 0f, 1.2f + k * 2f, z - 0.5f, 10.6f, 0.3f, 0.14f, new Color(0.3f, 0.28f, 0.26f), 0f, false);
            for (int i = 0; i < 150; i++)
            {
                float x = R(-reach + 8f, reach - 8f), zz = z + R(9f, 36f), w = R(7f, 12f), d = R(7f, 11f), h = R(5f, 9f) + (zz - z) * 0.12f, y = G(x, zz), yaw = Mathf.Round(R(0f, 3f)) * 30f; var c = J(Walls[rng.Next(Walls.Length)], 0.06f);
                plaster.AddBox(W(x, y + h * 0.5f - 0.5f, zz), new Vector3(w, h + 1f, d), Q(yaw), c, 0.25f); roof.AddBox(W(x, y + h + 0.15f, zz), new Vector3(w + 0.6f, 0.4f, d + 0.6f), Q(yaw), J(Tile, 0.08f));
            }
            if (thebes) // the Cadmea over the roofs
            { stone.AddBox(W(60f, 12f, z + 34f), new Vector3(60f, 24f, 18f), Q(), J(st), 0.2f); stone.AddBox(W(78f, 28f, z + 34f), new Vector3(10f, 14f, 10f), Q(), J(st * 1.1f), 0.25f); plaster.AddBox(W(50f, 27f, z + 34f), new Vector3(20f, 7f, 12f), Q(), J(Walls[2]), 0.25f); roof.AddBox(W(50f, 30.9f, z + 34f), new Vector3(21f, 0.7f, 13f), Q(), J(Tile)); }
        }

        static void Farm3()
        {
            House(-10f, 8f, 160f, 11f, 9f, 5f, true); House(12f, 11f, 200f, 8f, 7f, 4f); Houses3 += 2;
            Well3(2f, -4f);
            foreach (var h in new[] { new Vector2(17f, -5f), new Vector2(20f, 0f), new Vector2(15f, -11f) }) Model("haystack", h.x, h.y, R(1.8f, 2.4f), R(0f, 360f), null, G(h.x, h.y));
            Model("supply_cart", -14f, -8f, 2.1f, 65f, null, G(-14f, -8f));
            for (int i = 0; i < 14; i++) { float a = 40f + i * 20f, x = Mathf.Sin(a * Mathf.Deg2Rad) * 27f, z = Mathf.Cos(a * Mathf.Deg2Rad) * 27f; if (Road3(W(x, 0f, z)) < 8f) continue; Box(stone, x, G(x, z) + 0.35f, z, 9f, 0.95f, 0.7f, J(Grey, 0.12f), a); }
            HorseSomewhere(-4f, -14f, 30f); Chest(-15.5f, G(-15.5f, 2f), 2f, -90f);
        }

        static void HorseCamp3()
        {
            Color tint = new Color(1f, 0.9f, 0.86f);
            Fire(0f, 0f, 1.1f); Fire(-20f, 12f, 0.8f); Fire(20f, 12f, 0.8f);
            for (int k = 0; k < 9; k++) { float a = (-100f + k * 25f) * Mathf.Deg2Rad, r = k % 2 == 0 ? 33f : 24f; if (Road3(W(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r)) > 9f) Tent(Mathf.Sin(a) * r, Mathf.Cos(a) * r, a * Mathf.Rad2Deg + 180f, R(3.2f, 4f), J(tint, 0.05f), true); }
            Tent(0f, 38f, 180f, 6f, new Color(1f, 0.8f, 0.55f), true); Chest(5.5f, G(5.5f, 31f), 31f, 180f);
            for (int k = 0; k < 8; k++) Horse(-26f + k * 7.4f, -20f - (k % 2) * 9f, 20f);
            foreach (float s in new[] { -1f, 1f }) { Model("weapon_rack", s * 9f, 8f, 1.9f, s * 40f, null, G(s * 9f, 8f)); Model("haystack", s * 14f, -10f, 2.2f, R(0f, 360f), null, G(s * 14f, -10f)); Model("crates_sacks", s * 12f, 20f, 1.3f, R(0f, 90f), null, G(s * 12f, 20f)); }
        }

        static void Bridge3()
        {
            // the road's own line over the river: the deck from bank to bank
            float level = G3.BridgeY(G3.Streams[0]); Vector3 a = Chapter3Land.At(287.6f, 196.4f), b = Chapter3Land.At(287.4f, 205.6f); a.y = b.y = 0f;
            Vector3 mid = (a + b) * 0.5f, d = b - a; o = new Vector3(mid.x, level, mid.z); turn = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; float len = d.magnitude + 7f;
            Box(stone, 0f, -0.42f, 0f, 6.4f, 0.9f, len, J(Grey * 1.12f, 0.03f));
            foreach (float s in new[] { -1f, 1f })
            {
                Box(stone, s * 3f, 0.5f, 0f, 0.5f, 1f, len, J(Grey * 1.05f, 0.04f));
                foreach (float e in new[] { -1f, 1f }) { Box(stone, s * 3f, 0.7f, e * len * 0.5f, 0.9f, 1.9f, 0.9f, J(Grey * 1.2f)); }
            }
            foreach (float z in new[] { -6.2f, 0f, 6.2f }) { Box(stone, 0f, -3f, z, 6.8f, 5f, 1.8f, J(Grey, 0.05f)); foreach (float s in new[] { -1f, 1f }) Box(stone, 0f, -1.1f, z + s * 1.3f, 6.4f, 0.8f, 1.2f, J(Grey * 0.95f), 0f, false, s * 32f); }
        }

        static void Spring3()
        {
            Pool3(0f, 0f, 5f, 3.4f); Loose3(0f, 5f, 3.5f, 7, 2.4f);
            Box(stone, 0f, G(0f, 3f) + 0.9f, 3f, 2.6f, 2.2f, 0.7f, J(Marble * 0.95f)); Box(dark, 0f, G(0f, 3f) + 1.2f, 2.6f, 0.5f, 0.5f, 0.1f, new Color(0.1f, 0.14f, 0.15f), 0f, false);
            Bench(-5f, G(-5f, 0f), 0f, 90f, 2f); Model("greek_amphora", 3.4f, -2.2f, 0.9f, 20f, null, G(3.4f, -2.2f)); Model("greek_amphora", 4.1f, -1.6f, 0.8f, 80f, null, G(4.1f, -1.6f));
            Mark("spring", 0f, 0f, -3f);
        }

        static void Plataea3()
        {
            // the walls with their four gates, where the roads come in
            Walls3(122f, Gates3(122f), false, 5);
            // the middle: the agora, its well, the altar of Zeus the Liberator, a long porch; the temple of Hera to the west
            Well3(-11f, 9f); Model("greek_altar", 13f, -14f, 1.5f, 0f, null, G(13f, -14f)); Model("hoplite_statue", -15f, -13f, 3.6f, 45f, null, G(-15f, -13f));
            There(-64f, 4f, 90f, () => Temple3(26f, 13f, 8, 5, 6.8f, Marble));
            There(-26f, 40f, 160f, () =>
            {
                Box(stone, 0f, -0.4f, 0f, 27f, 1.4f, 8f, J(Marble * 0.92f, 0.03f)); Box(plaster, 0f, 2.7f, -3.6f, 27f, 5f, 0.6f, J(Walls[2]));
                for (int k = 0; k < 8; k++) Column(-12f + k * 3.43f, 0.3f, 3.2f, 0.3f, 4f, Marble);
                Box(roof, 0f, 5f, 0f, 28.4f, 0.4f, 9.4f, J(Tile), 0f, false, 7f);
            });
            Streets3(31f, 97f, 16.5f, 16, new[] { -64f, 4f, 21f, -26f, 40f, 15f, 0f, 0f, 22f });
            // they are leaving: carts loaded in the square and by the gates, things dropped in the street
            foreach (var c in new[] { new Vector3(8f, 14f, 30f), new Vector3(16f, 6f, 80f), new Vector3(-6f, -16f, 200f), new Vector3(4f, -40f, 185f), new Vector3(70f, 56f, 55f) }) if (Road3(W(c.x, 0f, c.y)) > 3.6f) Model("supply_cart", c.x, c.y, 2.1f, c.z, null, G(c.x, c.y));
            for (int k = 0; k < 14; k++) { float x = R(-24f, 24f), z = R(-24f, 24f); if (Road3(W(x, 0f, z)) < 3.5f) continue; Model(k % 3 == 0 ? "crates_sacks" : "greek_amphora", x, z, k % 3 == 0 ? 1.1f : 0.85f, R(0f, 360f), null, G(x, z)); }
            HorseSomewhere(22f, -20f, 180f); HorseSomewhere(20f, 24f, 90f);
            Mark("plataea", 0f, 0f, 0f);
        }

        static void Hysiae3()
        {
            Streets3(26f, 48f, 19f, 4, new[] { 0f, 0f, 14f });
            Well3(9f, 7f); if (Model("oak_tree", -10f, 8f, 9f, 30f, null, G(-10f, 8f))) PS2Spawn.BoxCollider(cols, W(-10f, 1.5f + G(-10f, 8f), 8f), new Vector3(0.9f, 3f, 0.9f));
            Bench(-10f, G(-10f, 11f), 11f, 0f, 2f); Model("supply_cart", 14f, -9f, 2.1f, 140f, null, G(14f, -9f)); Model("haystack", 18f, 3f, 1.9f, 0f, null, G(18f, 3f));
            HorseSomewhere(-14f, -12f, 60f); HorseSomewhere(16f, 14f, 60f); Chest(-13f, G(-13f, 12f), 12f, 150f);
        }

        /// <summary>The rock Actaeon slept on, over the spring where he saw what he should not.</summary>
        static void Actaeon3()
        {
            Chapter1Land.RockInto(rocks, W(-7f, G(-7f, 5f), 5f), 4.6f, 5.5f, 20f, 311); PS2Spawn.BoxCollider(cols, W(-7f, G(-7f, 5f) + 2f, 5f), new Vector3(6f, 5f, 6f), Q(20f));
            Pool3(0f, 5f, 4.4f, 3.4f); Loose3(3f, 8f, 3f, 5, 1.8f);
            Box(stone, 5.4f, G(5.4f, 0f) + 0.5f, 0f, 0.8f, 2.2f, 0.5f, J(Marble * 0.9f), 20f); Bench(-1f, G(-1f, -2f), -2f, 180f, 2f);
        }

        /// <summary>A level place on the bends, half way up: where carts let the beasts breathe.</summary>
        static void Halt3()
        {
            Fire(0f, 8f, 0.8f); Box(wood, -3f, G(-3f, 8f) + 0.25f, 8f, 0.5f, 0.45f, 3f, J(Timber), 8f); Box(wood, 3f, G(3f, 9f) + 0.25f, 9f, 0.5f, 0.45f, 2.6f, J(Timber), -14f);
            Box(wood, 9f, G(9f, 9f) + 0.35f, 9f, 3.2f, 0.7f, 1f, J(Timber * 0.9f), 10f); Box(dark, 9f, G(9f, 9f) + 0.71f, 9f, 2.8f, 0.04f, 0.7f, new Color(0.2f, 0.42f, 0.5f), 10f, false);
            for (int k = 0; k < 5; k++) Box(stone, -10f, G(-10f, 8f) + 0.3f + k * 0.42f, 8f, 1.6f - k * 0.27f, 0.46f, 1.5f - k * 0.26f, J(Grey, 0.1f), k * 37f);
        }

        static void Charcoal3()
        {
            foreach (var m in new[] { new Vector3(-10f, 9f, 3.4f), new Vector3(2f, 13f, 2.8f), new Vector3(12f, 6f, 3f) })
            {
                Chapter1Land.RockInto(dark, W(m.x, G(m.x, m.y), m.y), m.z, m.z * 0.85f, 10f, 41 + (int)m.x, 0.36f); PS2Spawn.BoxCollider(cols, W(m.x, G(m.x, m.y) + 1f, m.y), new Vector3(m.z * 1.5f, 2.4f, m.z * 1.5f));
                for (int k = 0; k < 7; k++) Box(wood, m.x + Mathf.Sin(k * 0.9f) * m.z * 0.9f, G(m.x, m.y) + 0.8f, m.y + Mathf.Cos(k * 0.9f) * m.z * 0.9f, 0.16f, 2.2f, 0.16f, J(Timber * 0.5f), k * 51f, false, -28f);
            }
            House(-9f, -11f, 40f, 6.5f, 5.5f, 3.2f); Houses3++; Fire(3f, -4f, 0.8f);
            for (int r = 0; r < 3; r++) for (int k = 0; k < 5 - r; k++) Box(wood, 12f + (k + r * 0.5f) * 0.55f, G(13f, -8f) + 0.27f + r * 0.48f, -8f, 0.5f, 0.5f, 4.4f, J(Timber * 0.85f, 0.12f), 0f, r == 0);
            HorseSomewhere(6f, -14f, 0f);
        }

        static void Folds3()
        {
            foreach (var f in new[] { new Vector3(-12f, 8f, 8f), new Vector3(11f, 12f, 6.5f) })
            {
                for (int k = 0; k < 14; k++) { if (k == 7) continue; float a = k * 360f / 14f, x = f.x + Mathf.Sin(a * Mathf.Deg2Rad) * f.z, z = f.y + Mathf.Cos(a * Mathf.Deg2Rad) * f.z; Box(stone, x, G(x, z) + 0.45f, z, f.z * 0.47f, 1.4f, 0.7f, J(Grey, 0.12f), a); }
                for (int k = 0; k < 4; k++) { float x = f.x + R(-0.5f, 0.5f) * f.z, z = f.y + R(-0.5f, 0.5f) * f.z; var g = ModelProps.Spawn(models, "goat", W(x, G(x, z), z), 0.85f, R(0f, 360f)); if (g != null) AnimalLife.Add(g, "goat", AnimalLife.Kind.Tethered); }
            }
            House(0f, -12f, 0f, 7f, 6f, 3.4f); Houses3++; Fire(8f, -5f, 0.7f); Bench(10.5f, G(10.5f, -5f), -5f, -90f, 1.8f); Model("haystack", -10f, -9f, 1.7f, 0f, null, G(-10f, -9f));
        }

        /// <summary>The nymphs' cave: a hollow under a great rock on the ledge, an altar and offerings in its mouth.</summary>
        static void Nymphs3()
        {
            // the hollow opens to the south-east, on the path's side; great rocks round it and over it
            turn = 150f; float y = 0f;
            foreach (var r in new[] { new Vector4(-6.5f, -5f, 4.4f, 9f), new Vector4(6.5f, -5f, 4.4f, 9f), new Vector4(-4f, -10f, 5f, 12f), new Vector4(4f, -10.5f, 5f, 13f), new Vector4(0f, -13f, 5.5f, 14f) })
            { Chapter1Land.RockInto(rocks, W(r.x, G(r.x, r.y), r.y), r.z, r.w, r.x * 30f, 500 + (int)(r.x * 3f + r.y)); PS2Spawn.BoxCollider(cols, W(r.x, G(r.x, r.y) + r.w * 0.4f, r.y), new Vector3(r.z * 1.5f, r.w * 0.9f, r.z * 1.5f), Q(r.x * 8f)); }
            MeshRoof(0f, 4.4f, -4.6f, 6.6f, 4.5f); PS2Spawn.BoxCollider(cols, W(0f, 5.6f, -4.6f), new Vector3(9f, 2f, 8f), Q());
            Box(dark, 0f, y + 2.2f, -7.2f, 7f, 5f, 0.2f, new Color(0.07f, 0.07f, 0.07f), 0f, false);
            Model("greek_altar", 0f, -4.8f, 1.1f, 0f, null, 0.05f); for (int k = 0; k < 5; k++) Model("greek_amphora", -2.6f + k * 0.55f, -6f + (k % 2) * 0.5f, 0.55f + 0.1f * (k % 3), k * 70f, null, 0.05f);
            Lamp(0f, 1.8f, -4.4f, new Color(1f, 0.66f, 0.36f), 9f, 1.4f, true); Mark("nymphs", 0f, 0f, 2f);
        }

        /// <summary>The altar on the top, where every sixty years Boeotia burns fourteen oaken brides for Zeus and Hera.</summary>
        static void Zeus3()
        {
            for (int k = 0; k < 4; k++) Box(stone, 0f, 0.2f + k * 0.4f, 0f, 13f - k * 2.2f, 0.45f, 13f - k * 2.2f, J(Grey * 1.12f, 0.05f));
            for (int r = 0; r < 4; r++) for (int k = 0; k < 5; k++) Box(wood, r % 2 == 0 ? -1.6f + k * 0.8f : 0f, 1.95f + r * 0.42f, r % 2 == 0 ? 0f : -1.6f + k * 0.8f, r % 2 == 0 ? 0.42f : 4.2f, 0.42f, r % 2 == 0 ? 4.2f : 0.42f, J(Timber * 0.7f, 0.1f), 0f, r == 0);
            for (int k = 0; k < 7; k++) { float a = (k * 36f - 108f) * Mathf.Deg2Rad, x = Mathf.Sin(a) * 10f, z = Mathf.Cos(a) * 10f; Oak3(x, z, a * Mathf.Rad2Deg + 180f, 2.6f, true); }
            foreach (float s in new[] { -1f, 1f }) Model("bronze_brazier", s * 6.5f, -7.5f, 1.5f, 0f, null, G(s * 6.5f, -7.5f));
            Mark("zeus", 0f, 0f, -9f); Chest(0f, G(0f, 8.6f), 8.6f, 0f);
        }
        /// <summary>A post of oak with a face cut in it (a bride of the Daedala: with a veil).</summary>
        static void Oak3(float x, float z, float yaw, float tall, bool bride)
        {
            There(x, z, yaw, () =>
            {
                Color c = J(Timber * 0.8f, 0.1f); Box(wood, 0f, tall * 0.5f - 0.4f, 0f, 0.62f, tall + 0.8f, 0.62f, c); Box(wood, 0f, tall + 0.32f, 0f, 0.78f, 0.95f, 0.74f, c * 1.12f, 0f, false);
                foreach (float s in new[] { -1f, 1f }) Box(dark, s * 0.17f, tall + 0.46f, 0.38f, 0.14f, 0.1f, 0.05f, new Color(0.1f, 0.07f, 0.05f), 0f, false);
                Box(wood, 0f, tall + 0.32f, 0.4f, 0.12f, 0.28f, 0.14f, c * 1.2f, 0f, false); Box(dark, 0f, tall + 0.08f, 0.38f, 0.3f, 0.06f, 0.05f, new Color(0.1f, 0.07f, 0.05f), 0f, false);
                if (bride) { Box(cloth, 0f, tall + 0.4f, -0.12f, 0.95f, 1.2f, 0.72f, J(new Color(0.85f, 0.8f, 0.68f)), 0f, false); Box(cloth, 0f, tall * 0.45f, -0.05f, 0.85f, tall * 0.8f, 0.72f, J(new Color(0.8f, 0.72f, 0.55f)), 0f, false); }
                else for (int k = 0; k < 3; k++) Box(wood, -0.24f + k * 0.24f, tall - 0.42f, 0.36f, 0.2f, 0.6f - (k % 2) * 0.12f, 0.12f, c * 0.8f, 0f, false); // his beard
            });
        }

        static void Meadow3()
        {
            Fire(-14f, 14f, 1f); foreach (float a in new[] { 0f, 120f, 240f }) { float x = -14f + Mathf.Sin(a * Mathf.Deg2Rad) * 3f, z = 14f + Mathf.Cos(a * Mathf.Deg2Rad) * 3f; Box(wood, x, G(x, z) + 0.22f, z, 2.2f, 0.42f, 0.42f, J(Timber), a); }
            Pool3(22f, 12f, 3.4f, 2.6f); Loose3(25f, 15f, 4f, 6, 2f);
            for (int k = 0; k < 5; k++) Box(stone, 12f, G(12f, -18f) + 0.3f + k * 0.42f, -18f, 1.6f - k * 0.27f, 0.46f, 1.5f - k * 0.26f, J(Grey, 0.1f), k * 37f);
            HorseSomewhere(-22f, -12f, 0f); Mark("meadow", 0f, 0f, 0f);
        }

        /// <summary>The pass: carved heads of oak at both sides of the road where it goes between the rocks.</summary>
        static void Heads3()
        {
            foreach (float s in new[] { -1f, 1f }) for (int k = 0; k < 3; k++) { float z = 14f - k * 14f; Oak3(s * (6.6f + (k == 1 ? -0.4f : 0.6f)), z, s * -90f, 3.2f + (k == 1 ? 0.5f : 0f), false); }
            Loose3(13f, 6f, 5f, 8, 2.6f); Loose3(-13f, -4f, 5f, 8, 2.6f); Mark("heads", 0f, 0f, 0f);
        }

        static void Eleutherae3()
        {
            Walls3(36f, new[] { 270f }, true, 99);
            House(14f, 16f, 180f, 14f, 9f, 5f, true); House(16f, -14f, 0f, 11f, 8f, 4.6f); Houses3 += 2; Well3(-6f, 12f); Fire(-4f, -8f, 1f);
            Model("weapon_rack", 4f, 4f, 1.9f, 90f, null, G(4f, 4f)); Model("supply_cart", -16f, -20f, 2.1f, 20f, null, G(-16f, -20f)); Model("crates_sacks", -22f, 18f, 1.3f, 60f, null, G(-22f, 18f));
            HorseSomewhere(-10f, 22f, 90f); Mark("eleutherae", 0f, 0f, 0f); Chest(9f, G(9f, 6f), 6f, -90f);
        }

        static void Signs3()
        {
            void At(float px, float py, float side)
            {
                // beside the road, out of its width
                for (float d = 0f; d < 8f; d += 0.5f) { Vector3 w = Chapter3Land.At(px + side * d, py + 0.6f * d); if (Road3(w) > 5f) { o = w; return; } }
                o = Chapter3Land.At(px + side * 4f, py);
            }
            turn = 0f;
            foreach (var s in new[] { new Vector3(289, 232, 1), new Vector3(313, 100, 1), new Vector3(301, 138, -1), new Vector3(345, 384, 1), new Vector3(309, 434, 1), new Vector3(350, 642, -1), new Vector3(166, 535, -1), new Vector3(336, 528, 1), new Vector3(494, 488, 1), new Vector3(426, 144, 1) })
            { At(s.x, s.y, s.z); Box(wood, 0f, 1.3f, 0f, 0.18f, 3f, 0.18f, J(Timber)); for (int b = 0; b < 2; b++) Box(wood, 0.35f, 2.2f - b * 0.5f, 0f, 1.3f, 0.36f, 0.08f, J(Timber * 1.25f), 40f + b * 105f, false); }
        }
    }
}
