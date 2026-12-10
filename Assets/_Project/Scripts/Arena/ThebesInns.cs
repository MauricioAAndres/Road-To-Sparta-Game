using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// Two more taverns of Thebes (the Vine's, big, with a yard under a pergola; the One-Eyed's, a room of the poor
    /// quarter) and the pit where men fight with their fists and the city bets on them. The buildings; their people
    /// and what one does there are <see cref="ThebesInnLife"/>'s.
    /// </summary>
    public static partial class ThebesCity
    {
        /// <summary>A building's own axes: x to its right, z out of its front (its door), y up from its floor.</summary>
        struct Frame
        {
            public float X, Y, Yaw, Floor; public Quaternion Q;
            public Frame(float X, float Y, float yaw, float floor) { this.X = X; this.Y = Y; Yaw = yaw; Floor = floor; Q = Quaternion.Euler(0f, yaw, 0f); }
            public Vector3 At(float x, float y, float z) { var v = W(X, 0f, Y) + Q * new Vector3(x, 0f, z); v.y = Floor + y; return v; }
            /// <summary>On the ground (not the floor) at a point of the building's axes.</summary>
            public Vector3 Ground(float x, float z, float up = 0f) { var p = Plan(x, z); return W(p.x, G(p.x, p.y) + up, p.y); }
            public Vector2 Plan(float x, float z) { var v = Q * new Vector3(x, 0f, z); return new Vector2(X + v.x, Y - v.z); }
            public Vector3 Dir(float x, float z) => Q * new Vector3(x, 0f, z);
        }

        /// <summary>A low wall that follows the ground in steps of about a metre, <paramref name="h"/> above it all along.</summary>
        static void FLowWall(Frame f, float x0, float z0, float x1, float z1, float h, float t, Color c)
        {
            float len = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(z1 - z0));
            int n = Mathf.Max(1, Mathf.CeilToInt(len / 1f));
            for (int i = 0; i < n; i++)
            {
                float a = (float)i / n, b = (float)(i + 1) / n;
                float xa = Mathf.Lerp(x0, x1, a), za = Mathf.Lerp(z0, z1, a), xb = Mathf.Lerp(x0, x1, b), zb = Mathf.Lerp(z0, z1, b);
                var pa = f.Plan(xa, za); var pb = f.Plan(xb, zb); var pm = f.Plan((xa + xb) * 0.5f, (za + zb) * 0.5f);
                float g = Mathf.Max(G(pa.x, pa.y), G(pb.x, pb.y), G(pm.x, pm.y)), gl = Mathf.Min(G(pa.x, pa.y), G(pb.x, pb.y), G(pm.x, pm.y));
                FWall(k.Stone, f, xa, za, xb, zb, gl - 0.3f - f.Floor, g + h - gl + 0.3f, t, c);
            }
        }

        /// <summary>A wall (or any block) between two points of the building's axes, <paramref name="h"/> high from y0.</summary>
        static void FWall(MeshBuilder b, Frame f, float x0, float z0, float x1, float z1, float y0, float h, float t, Color c, bool solid = true)
        {
            float sx = Mathf.Max(Mathf.Abs(x1 - x0), t), sz = Mathf.Max(Mathf.Abs(z1 - z0), t);
            var at = f.At((x0 + x1) * 0.5f, y0 + h * 0.5f, (z0 + z1) * 0.5f);
            if (solid) Solid(b, at, new Vector3(sx, h, sz), f.Yaw, c); else Box(b, at, new Vector3(sx, h, sz), f.Yaw, c);
        }
        static void FMark(Frame f, string id, float x, float z, float fx, float fz, float up = 0.05f)
        {
            Marks[id] = f.At(x, up, z);
            Faces[id] = f.Dir(fx, fz).normalized;
        }
        static void FModel(Frame f, string name, float x, float z, float tall, float yaw, bool onFloor = true)
        {
            var p = f.Plan(x, z);
            Model(name, p.x, p.y, tall, f.Yaw + yaw, null, onFloor ? f.Floor : (float?)null);
        }
        static void FProp(Frame f, string kind, float x, float z, float yaw, bool onFloor = true, float tall = 0f)
        {
            var p = f.Plan(x, z);
            ThebesProps.Build(models, kind, onFloor ? f.At(x, 0f, z) : W(p.x, G(p.x, p.y) - 0.03f, p.y), tall > 0f ? tall : ThebesProps.Tall(kind), f.Yaw + yaw);
        }
        static void FFire(Frame f, float x, float z, float y, float range) { var p = f.Plan(x, z); Brazier(p.x, p.y, true, y, range); }

        /// <summary>A table with a bench on each long side; a seat mark on each bench (id + n, facing the table).</summary>
        static void FTable(Frame f, float x, float z, string id, ref int seat, float w = 2.4f)
        {
            Solid(k.Wood, f.At(x, 0.38f, z), new Vector3(w, 0.76f, 1.1f), f.Yaw, J(Timber * 1.2f));
            foreach (float s in new[] { -1f, 1f })
            {
                Solid(k.Wood, f.At(x, 0.22f, z + s * 1f), new Vector3(w - 0.2f, 0.44f, 0.4f), f.Yaw, J(Timber));
                FMark(f, id + seat, x + s * 0.45f, z + s * 1f, 0f, -s, 0.02f);
                seat++;
            }
            // a jug and cups on it
            // (turned: a jug and black cups; the same throws of the dice as the blocks they were)
            Lathe(k.Plaster, f.At(x - 0.4f, 0.76f, z), 0.36f, JugShape, J(new Color(0.62f, 0.34f, 0.2f)));
            Lathe(k.Plaster, f.At(x + 0.3f, 0.76f, z + 0.2f), 0.11f, CupShape, J(new Color(0.2f, 0.15f, 0.12f)));
            Lathe(k.Plaster, f.At(x + 0.55f, 0.76f, z - 0.25f), 0.11f, CupShape, J(new Color(0.2f, 0.15f, 0.12f)));
        }

        /// <summary>The counter: the board, the jugs on it, a shelf of cups on the wall behind, amphorae.</summary>
        static void FCounter(Frame f, float x, float z, float w, float wallZ, int amphorae)
        {
            Solid(k.Wood, f.At(x, 0.55f, z), new Vector3(w, 1.1f, 0.9f), f.Yaw, J(Timber * 1.15f));
            Box(k.Wood, f.At(x, 1.13f, z), new Vector3(w + 0.2f, 0.06f, 1.05f), f.Yaw, J(Timber * 1.4f));
            for (int i = 0; i < 3; i++) Lathe(k.Plaster, f.At(x - w * 0.3f + i * w * 0.3f, 1.16f, z), 0.4f, JugShape, J(new Color(0.66f, 0.38f, 0.22f)));
            Box(k.Wood, f.At(x, 1.85f, wallZ + 0.3f), new Vector3(w, 0.07f, 0.36f), f.Yaw, J(Timber));
            for (int i = 0; i < 6; i++) Lathe(k.Plaster, f.At(x - w * 0.4f + i * w * 0.16f, 1.885f, wallZ + 0.3f), i % 2 == 0 ? 0.3f : 0.16f, i % 2 == 0 ? JugShape : BowlShape, J(i % 2 == 0 ? new Color(0.62f, 0.36f, 0.2f) : new Color(0.2f, 0.15f, 0.12f)));
            for (int i = 0; i < amphorae; i++) FModel(f, "greek_amphora", x - w * 0.4f + i * (w * 0.8f / Mathf.Max(1, amphorae - 1)), wallZ + 0.75f, 1.05f, R(0f, 360f));
        }

        /// <summary>A board hanging by the door with the tavern's sign: a jug painted on it.</summary>
        static void FSign(Frame f, float x, float z, float y, Color paint)
        {
            Box(k.Wood, f.At(x, y + 0.55f, z + 0.25f), new Vector3(0.08f, 0.08f, 0.6f), f.Yaw, J(Timber));
            Box(k.Wood, f.At(x, y, z + 0.5f), new Vector3(0.08f, 0.8f, 1.1f), f.Yaw + 90f, J(Timber * 1.3f));
            Box(k.Dark, f.At(x, y, z + 0.55f), new Vector3(0.05f, 0.5f, 0.35f), f.Yaw + 90f, paint);
        }

        static void Inns()
        {
            InnParra();
            InnTuerto();
            InnLechuza();
            FightPit();
        }

        // ------------------------------------------------------------------ the Vine: a hall, a yard under a pergola
        /// <summary>Where the Vine stands (it faces north). It is on the Cadmea's slope: <see cref="ThebesGen.Terraces"/> makes the
        /// ground under it, the hall and the yard, one flat terrace.</summary>
        public const float ParraX = 728f, ParraY = 941f;
        static void InnParra()
        {
            const float X = ParraX, Y = ParraY, Yaw = 0f, H = 4.2f, T = 0.5f;
            var f0 = new Frame(X, Y, Yaw, 0f);
            var bc = f0.Plan(0f, -4f);
            var sp = Span(bc.x, bc.y, 8.3f, 5.8f, Yaw);
            float floor = sp.y + 0.22f, lo = sp.x - 1f;
            var f = new Frame(X, Y, Yaw, floor);
            ParraFloor = floor;
            Color wall = J(Plasters[1], 0.03f);
            // the footing and the floor of boards
            Solid(k.Stone, f.At(0f, (lo - floor) * 0.5f, -4f), new Vector3(16.4f, floor - lo, 11.4f), Yaw, J(WallStone * 0.8f));
            Box(k.Wood, f.At(0f, 0.02f, -4f), new Vector3(15.4f, 0.06f, 10.4f), Yaw, J(Timber * 0.9f), 0.5f);
            // the walls, the door in the middle of the front
            FWall(k.Plaster, f, -8f, -9.5f, 8f, -9.5f, 0f, H, T, wall);
            FWall(k.Plaster, f, -8f, -9.5f, -8f, 1.5f, 0f, H, T, wall);
            FWall(k.Plaster, f, 8f, -9.5f, 8f, 1.5f, 0f, H, T, wall);
            FWall(k.Plaster, f, -8f, 1.5f, -1.3f, 1.5f, 0f, H, T, wall);
            FWall(k.Plaster, f, 1.3f, 1.5f, 8f, 1.5f, 0f, H, T, wall);
            FWall(k.Plaster, f, -1.3f, 1.5f, 1.3f, 1.5f, 2.4f, H - 2.4f, T, wall);
            Box(k.Wood, f.At(0f, 2.35f, 1.8f), new Vector3(3f, 0.2f, 0.2f), Yaw, J(Timber));
            // windows: dark holes with a wooden grille
            foreach (float x in new[] { -5f, 5f }) { Box(k.Dark, f.At(x, 2.4f, 1.77f), new Vector3(1f, 0.8f, 0.06f), Yaw, Hole); for (int i = 0; i < 3; i++) Box(k.Wood, f.At(x - 0.3f + i * 0.3f, 2.4f, 1.8f), new Vector3(0.05f, 0.8f, 0.05f), Yaw, J(Timber)); }
            foreach (float s in new[] { -1f, 1f }) foreach (float z in new[] { -7f, -2f }) Box(k.Dark, f.At(s * 8.27f, 2.6f, z), new Vector3(0.06f, 0.7f, 0.9f), Yaw, Hole);
            // the roof on its beams
            Gable(k.Roof, f.At(0f, H, -4f), 16f, 11f, 3f, Yaw, J(Tile));
            for (float x = -6f; x <= 6.1f; x += 3f) Box(k.Wood, f.At(x, H - 0.15f, -4f), new Vector3(0.25f, 0.25f, 10.6f), Yaw, J(Timber * 0.8f));
            // inside: the counter at the back, the hearth in a corner, four tables
            FCounter(f, 1f, -7.3f, 6.5f, -9.25f, 4);
            Solid(k.Stone, f.At(-6.2f, 0.25f, -7.6f), new Vector3(2f, 0.5f, 2f), Yaw, J(WallStone * 0.8f));
            FFire(f, -6.2f, -7.6f, floor + 0.5f, 11f);
            InnChimney(f, -6.2f, -7.6f, H - 0.2f, H + 2.5f, Yaw);
            int seat = 0;
            foreach (var (tx, tz) in new[] { (-4.6f, -4.4f), (4.6f, -4.4f), (-4.6f, -0.9f), (4.6f, -0.9f) }) FTable(f, tx, tz, "inn_parra_seat", ref seat);
            FMark(f, "inn_parra_keeper", 1f, -8.4f, 0f, 1f);
            FMark(f, "inn_parra_in", 0f, -2.6f, 0f, -1f);
            // a step up to the door
            var dp = f.Plan(0f, 3.2f); float dg = G(dp.x, dp.y);
            if (floor - dg > 0.15f) Ramp(W(dp.x, dg, dp.y), f.At(0f, 0f, 1.6f), 2.6f, k.Stone, J(WallStone));

            // the yard before it: a low wall with its gate, flagstones, a pergola under the vine, two tables in the shade
            var ysp = Span(f.Plan(0f, 6f).x, f.Plan(0f, 6f).y, 8f, 4.5f, Yaw);
            var fy = new Frame(X, Y, Yaw, ysp.x);
            float wallH = G(fy.Plan(2.1f, 10.5f).x, fy.Plan(2.1f, 10.5f).y) - ysp.x + 1.1f; // (at the gate, for the sign)
            Color stone = J(WallStone, 0.03f);
            FLowWall(fy, -8f, 1.5f, -8f, 10.5f, 1.1f, 0.45f, stone);
            FLowWall(fy, 8f, 1.5f, 8f, 10.5f, 1.1f, 0.45f, stone);
            FLowWall(fy, -8f, 10.5f, -1.7f, 10.5f, 1.1f, 0.45f, stone);
            FLowWall(fy, 1.7f, 10.5f, 8f, 10.5f, 1.1f, 0.45f, stone);
            foreach (float s in new[] { -1f, 1f }) FLowWall(fy, s * 1.85f, 10.5f, s * 1.85f, 10.5f, 1.7f, 0.6f, J(WallStone * 0.9f));
            { var a = f.Plan(-7.8f, 1.6f); var b = f.Plan(7.8f, 10.3f); Pave(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y), new Color(0.8f, 0.74f, 0.64f), 0.06f); }
            Color vine = new Color(0.3f, 0.48f, 0.2f);
            foreach (float x in new[] { -5.8f, 5.8f })
            {
                foreach (float z in new[] { 2.6f, 6f, 9.4f }) Solid(k.Wood, fy.At(x, (ysp.y - ysp.x + 2.8f) * 0.5f - 0.2f, z), new Vector3(0.2f, ysp.y - ysp.x + 2.8f + 0.4f, 0.2f), Yaw, J(Timber));
                Box(k.Wood, fy.At(x, ysp.y - ysp.x + 2.75f, 6f), new Vector3(0.18f, 0.18f, 7.4f), Yaw, J(Timber));
            }
            float top = ysp.y - ysp.x + 2.9f;
            for (float z = 2.4f; z <= 9.7f; z += 0.9f) Box(k.Wood, fy.At(0f, top, z), new Vector3(12.4f, 0.1f, 0.12f), Yaw, J(Timber * 1.1f));
            for (int i = 0; i < 34; i++) Box(k.Cloth, fy.At(R(-6.2f, 6.2f), top + 0.12f + R(0f, 0.15f), R(2.3f, 9.8f)), new Vector3(R(0.8f, 1.6f), 0.22f, R(0.8f, 1.5f)), Yaw + R(0f, 90f), J(vine, 0.15f));
            // grapes hanging here and there, vine leaves down the posts
            for (int i = 0; i < 10; i++) Box(k.Cloth, fy.At(R(-5f, 5f), top - 0.25f, R(3f, 9f)), new Vector3(0.18f, 0.3f, 0.18f), Yaw, J(new Color(0.32f, 0.16f, 0.3f), 0.1f));
            var fyard = new Frame(X, Y, Yaw, G(f.Plan(0f, 6f).x, f.Plan(0f, 6f).y) + 0.06f);
            foreach (var (tx, tz) in new[] { (-4f, 6f), (4f, 6f) }) FTable(fyard, tx, tz, "inn_parra_seat", ref seat, 2.2f);
            FProp(f, "pot_big", 7.1f, 2.4f, 0f, false); FProp(f, "pot_plant", -7.1f, 2.4f, 0f, false);
            FProp(f, "jar_big", 7.1f, 9.7f, 30f, false); FProp(f, "greek_amphora", -7.1f, 9.6f, 0f, false, 1.1f); FProp(f, "jar_small", -6.4f, 9.8f, 0f, false);
            FSign(fy, 2.1f, 10.5f, wallH + 0.4f, new Color(0.36f, 0.16f, 0.32f));
            FMark(f, "inn_parra_door", 0f, 12f, 0f, -1f, 0f);
            Marks["inn_parra_door"] = f.Ground(0f, 12f, 0.1f);
        }

        // ------------------------------------------------------------------ the One-Eyed's: one room of the poor quarter
        static void InnTuerto()
        {
            const float X = 984f, Y = 918f, Yaw = 270f, H = 3.8f, T = 0.45f;
            var sp = Span(X, Y, 5.3f, 4.3f, Yaw);
            float floor = sp.y + 0.2f, lo = sp.x - 1f;
            var f = new Frame(X, Y, Yaw, floor);
            TuertoFloor = floor;
            Color wall = J(Plasters[3], 0.04f);
            Solid(k.Stone, f.At(0f, (lo - floor) * 0.5f, 0f), new Vector3(10.4f, floor - lo, 8.4f), Yaw, J(WallStone * 0.75f));
            Box(k.Stone, f.At(0f, 0.02f, 0f), new Vector3(9.4f, 0.05f, 7.4f), Yaw, J(new Color(0.55f, 0.48f, 0.4f)), 0.5f);
            FWall(k.Plaster, f, -5f, -4f, 5f, -4f, 0f, H, T, wall);
            FWall(k.Plaster, f, -5f, -4f, -5f, 4f, 0f, H, T, wall);
            FWall(k.Plaster, f, 5f, -4f, 5f, 4f, 0f, H, T, wall);
            FWall(k.Plaster, f, -5f, 4f, -1.1f, 4f, 0f, H, T, wall);
            FWall(k.Plaster, f, 1.1f, 4f, 5f, 4f, 0f, H, T, wall);
            FWall(k.Plaster, f, -1.1f, 4f, 1.1f, 4f, 2.3f, H - 2.3f, T, wall);
            Box(k.Wood, f.At(0f, 2.25f, 4.25f), new Vector3(2.6f, 0.18f, 0.18f), Yaw, J(Timber));
            foreach (float s in new[] { -1f, 1f }) Box(k.Dark, f.At(s * 5.24f, 2.4f, 0.5f), new Vector3(0.06f, 0.6f, 0.8f), Yaw, Hole);
            Box(k.Dark, f.At(-3.2f, 2.3f, 4.24f), new Vector3(0.8f, 0.6f, 0.06f), Yaw, Hole);
            Gable(k.Roof, f.At(0f, H, 0f), 10f, 8f, 2.4f, Yaw, J(Tile * 0.9f));
            for (float x = -3.5f; x <= 3.6f; x += 2.3f) Box(k.Wood, f.At(x, H - 0.13f, 0f), new Vector3(0.22f, 0.22f, 7.6f), Yaw, J(Timber * 0.7f));
            // the counter at the back, amphorae along the side, the hearth in the corner, two tables
            FCounter(f, 1.4f, -2.5f, 4.4f, -3.78f, 0);
            for (int i = 0; i < 4; i++) FModel(f, "greek_amphora", 4.3f, -3f + i * 1.1f, 1f, R(0f, 360f));
            Solid(k.Stone, f.At(-3.9f, 0.22f, -2.9f), new Vector3(1.5f, 0.44f, 1.5f), Yaw, J(WallStone * 0.7f));
            FFire(f, -3.9f, -2.9f, floor + 0.44f, 9f);
            InnChimney(f, -3.9f, -2.9f, H - 0.2f, H + 2.1f, Yaw);
            int seat = 0;
            FTable(f, -3.1f, 1.2f, "inn_tuerto_seat", ref seat, 2f);
            FTable(f, 3.1f, 1.2f, "inn_tuerto_seat", ref seat, 2f);
            FMark(f, "inn_tuerto_keeper", 1.4f, -3.3f, 0f, 1f);
            FMark(f, "inn_tuerto_in", 0f, 1f, 0f, -1f);
            var dp = f.Plan(0f, 5.4f); float dg = G(dp.x, dp.y);
            if (floor - dg > 0.15f) Ramp(W(dp.x, dg, dp.y), f.At(0f, 0f, 4.2f), 2.2f, k.Stone, J(WallStone));
            // outside: a bench by the door, sacks and a cart's worth of crates, the sign
            FProp(f, "bench_wood", 3.3f, 5f, 0f, false);
            FModel(f, "crates_sacks", -3.6f, 5.4f, 1.1f, 20f, false);
            FSign(f, -1.5f, 4.2f, 2.9f, new Color(0.62f, 0.34f, 0.2f));
            Marks["inn_tuerto_door"] = f.Ground(0f, 6f, 0.1f);
        }

        // ------------------------------------------------------------------ the Owl's: two floors on the agora
        /// <summary>Where the Owl stands: on the east side of the agora, its porch to the square (it faces west).</summary>
        public const float LechuzaX = 818f, LechuzaY = 838f;
        /// <summary>The Owl: a hall below (the counter, the hearth, four tables), a stair along the wall up to the room above
        /// where they lie on couches to drink (a krater in the middle), and a balcony over the porch, on its columns, looking
        /// over the square; two tables under the porch.</summary>
        static void InnLechuza()
        {
            const float X = LechuzaX, Y = LechuzaY, Yaw = 270f, H1 = 3.6f, U = 3.9f, H2 = 3.0f, T = 0.5f;
            var f0 = new Frame(X, Y, Yaw, 0f);
            var bc = f0.Plan(0f, 1.9f);
            var sp = Span(bc.x, bc.y, 7.6f, 7f, Yaw);
            float floor = sp.y + 0.25f, lo = sp.x - 0.8f;
            var f = new Frame(X, Y, Yaw, floor);
            LechuzaFloor = floor;
            var fu = new Frame(X, Y, Yaw, floor + U);
            Color wall = J(Plasters[1], 0.03f), wall2 = J(Plasters[4], 0.03f), beam = J(Timber * 0.8f);
            // the footing under the hall and the porch, the floors (boards inside, flags under the porch)
            Solid(k.Stone, f.At(0f, (lo - floor) * 0.5f, 1.9f), new Vector3(15f, floor - lo, 13.8f), Yaw, J(WallStone * 0.85f));
            Box(k.Wood, f.At(0f, 0.02f, 0f), new Vector3(13.6f, 0.06f, 9.6f), Yaw, J(Timber * 0.9f), 0.5f);
            Box(k.Stone, f.At(0f, 0.02f, 6.95f), new Vector3(14.6f, 0.05f, 3.7f), Yaw, J(PathStone));
            // the walls below: the door in the middle of the front, windows
            FWall(k.Plaster, f, -7.25f, -5f, 7.25f, -5f, 0f, U, T, wall);
            FWall(k.Plaster, f, -7f, -5f, -7f, 5f, 0f, U, T, wall);
            FWall(k.Plaster, f, 7f, -5f, 7f, 5f, 0f, U, T, wall);
            FWall(k.Plaster, f, -7.25f, 5f, -1.2f, 5f, 0f, U, T, wall);
            FWall(k.Plaster, f, 1.2f, 5f, 7.25f, 5f, 0f, U, T, wall);
            FWall(k.Plaster, f, -1.2f, 5f, 1.2f, 5f, 2.5f, U - 2.5f, T, wall);
            Box(k.Wood, f.At(0f, 2.45f, 5.3f), new Vector3(2.9f, 0.2f, 0.2f), Yaw, J(Timber));
            foreach (float x in new[] { -4.5f, 4.5f }) { Box(k.Dark, f.At(x, 2.1f, 5.27f), new Vector3(1f, 0.8f, 0.06f), Yaw, Hole); for (int i = 0; i < 3; i++) Box(k.Wood, f.At(x - 0.3f + i * 0.3f, 2.1f, 5.3f), new Vector3(0.05f, 0.8f, 0.05f), Yaw, J(Timber)); }
            foreach (float s in new[] { -1f, 1f }) foreach (float z in new[] { -2.2f, 2.2f }) Box(k.Dark, f.At(s * 7.27f, 2.3f, z), new Vector3(0.06f, 0.7f, 0.9f), Yaw, Hole);
            // the walls above (whiter), the door out to the balcony, windows with their shutters
            FWall(k.Plaster, fu, -7.25f, -5f, 7.25f, -5f, 0f, H2, T, wall2);
            FWall(k.Plaster, fu, -7f, -5f, -7f, 5f, 0f, H2, T, wall2);
            FWall(k.Plaster, fu, 7f, -5f, 7f, 5f, 0f, H2, T, wall2);
            FWall(k.Plaster, fu, -7.25f, 5f, -1f, 5f, 0f, H2, T, wall2);
            FWall(k.Plaster, fu, 1f, 5f, 7.25f, 5f, 0f, H2, T, wall2);
            FWall(k.Plaster, fu, -1f, 5f, 1f, 5f, 2.3f, H2 - 2.3f, T, wall2);
            foreach (var (x, z, side) in new[] { (-4f, 5.27f, false), (4f, 5.27f, false), (-3f, -5.27f, false), (3f, -5.27f, false), (-7.27f, -2.4f, true), (-7.27f, 1.6f, true), (7.27f, -2.4f, true), (7.27f, 1.6f, true) })
            {
                var size = side ? new Vector3(0.06f, 0.9f, 0.8f) : new Vector3(0.8f, 0.9f, 0.06f);
                Box(k.Dark, fu.At(x, 1.6f, z), size, Yaw, Hole);
                foreach (float q in new[] { -1f, 1f })
                {
                    var o = side ? new Vector3(0f, 0f, q * 0.62f) : new Vector3(q * 0.62f, 0f, 0f);
                    Box(k.Wood, fu.At(x + o.x, 1.6f, z + o.z), side ? new Vector3(0.05f, 0.92f, 0.42f) : new Vector3(0.42f, 0.92f, 0.05f), Yaw, J(new Color(0.36f, 0.42f, 0.3f), 0.05f));
                }
            }
            // the beam between the floors all round, the roof
            Box(k.Wood, f.At(0f, H1 + 0.15f, 5.3f), new Vector3(14.6f, 0.3f, 0.12f), Yaw, beam);
            Box(k.Wood, f.At(0f, H1 + 0.15f, -5.3f), new Vector3(14.6f, 0.3f, 0.12f), Yaw, beam);
            foreach (float s in new[] { -1f, 1f }) Box(k.Wood, f.At(s * 7.3f, H1 + 0.15f, 0f), new Vector3(0.12f, 0.3f, 10.6f), Yaw, beam);
            Gable(k.Roof, fu.At(0f, H2, 0f), 14.5f, 10.5f, 2.6f, Yaw, J(Tile));
            for (float x = -5.5f; x <= 5.6f; x += 2.75f) Box(k.Wood, fu.At(x, H2 - 0.15f, 0f), new Vector3(0.22f, 0.22f, 9.6f), Yaw, beam);

            // the upper floor (its underside the hall's ceiling), open over the stair along the left wall
            Color boards = J(Timber * 0.95f);
            Solid(k.Wood, f.At(0.65f, H1 + 0.15f, 0f), new Vector3(12.2f, 0.3f, 9.5f), Yaw, boards);
            Solid(k.Wood, f.At(-6.1f, H1 + 0.15f, -3.325f), new Vector3(1.3f, 0.3f, 2.85f), Yaw, boards);
            Solid(k.Wood, f.At(-6.1f, H1 + 0.15f, 4.275f), new Vector3(1.3f, 0.3f, 0.95f), Yaw, boards);
            for (float z = -4f; z <= 4.1f; z += 2f) Box(k.Wood, f.At(0.65f, H1 - 0.1f, z), new Vector3(12.2f, 0.2f, 0.2f), Yaw, beam);
            // the stair: from the front (below) up to the back, its steps on a sloping board; a rail beside it
            {
                Vector3 s0 = f.At(-6.1f, 0f, 3.6f), s1 = f.At(-6.1f, U, -1.9f), d = s1 - s0;
                float len = d.magnitude; var rot = Quaternion.LookRotation(d / len, Vector3.up);
                Vector3 mid = (s0 + s1) * 0.5f + rot * Vector3.down * 0.14f;
                BoxP(k.Wood, mid, new Vector3(1.3f, 0.28f, len + 0.2f), rot, J(Timber * 0.75f));
                PS2Spawn.BoxCollider(cols, mid, new Vector3(1.3f, 0.28f, len + 0.2f), rot);
                BoxP(k.Wood, mid + rot * Vector3.down * 0.4f + f.Dir(0.62f, 0f), new Vector3(0.08f, 0.8f, len), rot, J(Timber * 0.7f));
                const int ns = 16;
                float flat = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                for (int s = 0; s < ns; s++) Box(k.Wood, Vector3.Lerp(s0, s1, (s + 0.5f) / ns), new Vector3(1.26f, U / ns + 0.02f, 5.5f / ns), flat, J(Timber * 1.15f, 0.04f));
                for (int i = 0; i <= 4; i++) { var p = Vector3.Lerp(s0, s1, i / 4.5f) + f.Dir(0.66f, 0f); Box(k.Wood, p + Vector3.up * 0.5f, new Vector3(0.07f, 1f, 0.07f), Yaw, J(Timber)); }
                BoxP(k.Wood, mid + Vector3.up * 1.12f + f.Dir(0.66f, 0f), new Vector3(0.07f, 0.07f, len * 0.85f), rot, J(Timber * 1.1f));
            }
            // the rail round the stairwell above (open where one steps off at the back)
            Solid(k.Wood, fu.At(-5.4f, 0.5f, 0.95f), new Vector3(0.1f, 1f, 5.7f), Yaw, J(Timber * 0.9f));
            Solid(k.Wood, fu.At(-6.08f, 0.5f, 3.8f), new Vector3(1.36f, 1f, 0.1f), Yaw, J(Timber * 0.9f));
            Box(k.Wood, fu.At(-5.4f, 1.02f, 0.95f), new Vector3(0.16f, 0.06f, 5.8f), Yaw, J(Timber * 1.2f));

            // the hall: the counter at the back, the hearth in the corner, four tables; stores under the landing
            FCounter(f, 2f, -3.3f, 5f, -4.75f, 3);
            Solid(k.Stone, f.At(5.7f, 0.25f, -3.9f), new Vector3(1.6f, 0.5f, 1.5f), Yaw, J(WallStone * 0.8f));
            FFire(f, 5.7f, -3.9f, floor + 0.5f, 11f);
            for (int i = 0; i < 4; i++) FModel(f, "greek_amphora", 6.3f, -1.2f + i * 1.15f, 1.05f, R(0f, 360f));
            Crate(f.At(-6.2f, 0f, -4.2f), 0.85f, Yaw + 8f); Crate(f.At(-6.2f, 0.85f, -4.2f), 0.7f, Yaw - 12f);
            Amphora(f.At(-6.3f, 0f, -3.1f), 1f, J(Clay)); Sack(f.At(-6.2f, 0f, -2.3f), 0.85f);
            int seat = 0;
            foreach (var (tx, tz) in new[] { (-2.6f, -0.4f), (3.6f, 0.2f), (-2.6f, 3f), (3.6f, 3.2f) }) FTable(f, tx, tz, "inn_lechuza_seat", ref seat, 2.2f);
            FMark(f, "inn_lechuza_keeper", 2f, -4.15f, 0f, 1f);
            FMark(f, "inn_lechuza_in", 0.5f, 1.6f, 0f, -1f);

            // the porch: its columns carry the balcony; two tables under it, barrels at its ends
            foreach (float x in new[] { -5.9f, -2f, 2f, 5.9f }) Column(k.Stone, f.At(x, 0f, 8.2f), 0.25f, H1, J(Marble, 0.02f));
            Solid(k.Wood, f.At(0f, H1 + 0.15f, 6.93f), new Vector3(12.6f, 0.3f, 3.36f), Yaw, boards);
            Box(k.Wood, f.At(0f, H1 + 0.15f, 8.62f), new Vector3(12.8f, 0.34f, 0.14f), Yaw, beam);
            foreach (float x in new[] { -3.8f, 3.8f }) FTable(f, x, 6.75f, "inn_lechuza_seat", ref seat, 2.2f);
            foreach (float s in new[] { -1f, 1f }) { Barrel(f.At(s * 6.85f, 0f, 7.5f), 1f); Barrel(f.At(s * 6.9f, 0f, 6.6f), 0.95f); }
            FSign(f, -2.4f, 5f, 2.8f, new Color(0.3f, 0.3f, 0.33f));
            foreach (float s in new[] { -1f, 1f }) WallTorch(k, f.At(s * 1.9f, 2.3f, 5.26f), Yaw);
            var dp = f.Plan(0f, 10.4f); float dg = G(dp.x, dp.y);
            if (floor - dg > 0.15f) Ramp(W(dp.x, dg, dp.y), f.At(0f, 0f, 8.8f), 3.2f, k.Stone, J(WallStone));

            // the balcony: its rail, flowers, a bench to look at the square; torches on the wall
            Color rail = J(Timber * 1.05f);
            Solid(k.Wood, fu.At(0f, 0.5f, 8.5f), new Vector3(12.6f, 1f, 0.1f), Yaw, J(Timber * 0.85f));
            foreach (float s in new[] { -1f, 1f }) Solid(k.Wood, fu.At(s * 6.25f, 0.5f, 6.88f), new Vector3(0.1f, 1f, 3.3f), Yaw, J(Timber * 0.85f));
            Box(k.Wood, fu.At(0f, 1.03f, 8.5f), new Vector3(12.8f, 0.08f, 0.18f), Yaw, rail);
            foreach (float s in new[] { -1f, 1f }) Box(k.Wood, fu.At(s * 6.25f, 1.03f, 6.88f), new Vector3(0.18f, 0.08f, 3.4f), Yaw, rail);
            foreach (float x in new[] { -5.6f, -2.2f, 2.2f, 5.6f }) FProp(fu, "pot_flowers", x, 8.1f, 0f);
            FProp(fu, "bench_wood", -3.6f, 6.2f, 0f); FProp(fu, "bench_wood", 3.6f, 6.2f, 0f);
            foreach (float s in new[] { -1f, 1f }) WallTorch(k, fu.At(s * 3.1f, 2f, 5.26f), Yaw);

            // the room above: couches along the back and the right wall, a low table before each, the krater in the middle
            void Kline(float x, float z, bool alongZ)
            {
                Vector3 sz(float a, float b, float c) => alongZ ? new Vector3(c, b, a) : new Vector3(a, b, c);
                Solid(k.Wood, fu.At(x, 0.24f, z), sz(2f, 0.48f, 0.85f), Yaw, J(Timber * 1.1f));
                Box(k.Cloth, fu.At(x, 0.53f, z), sz(1.9f, 0.12f, 0.78f), Yaw, J(new Color(0.62f, 0.24f, 0.2f), 0.1f));
                Box(k.Cloth, alongZ ? fu.At(x, 0.68f, z - 0.8f) : fu.At(x - 0.8f, 0.68f, z), sz(0.3f, 0.24f, 0.7f), Yaw, J(new Color(0.82f, 0.74f, 0.5f), 0.06f));
                var tp = alongZ ? fu.At(x - 1.05f, 0f, z) : fu.At(x, 0f, z + 1.05f);
                Solid(k.Wood, tp + Vector3.up * 0.25f, sz(0.9f, 0.5f, 0.5f), Yaw, J(Timber * 1.25f));
                Cup(tp + Vector3.up * 0.5f, J(Black));
                if (alongZ) FMark(fu, "inn_lechuza_seat" + seat, x, z, -1f, 0f, 0.05f); else FMark(fu, "inn_lechuza_seat" + seat, x, z, 0f, 1f, 0.05f);
                seat++;
            }
            foreach (float x in new[] { -3.1f, -0.8f, 1.5f }) Kline(x, -4.3f, false);
            foreach (float z in new[] { -2.3f, 0f, 2.3f }) Kline(6.3f, z, true);
            Solid(k.Stone, fu.At(1.2f, 0.3f, 1f), new Vector3(0.5f, 0.6f, 0.5f), Yaw, J(Marble));
            Krater(fu.At(1.2f, 0.6f, 1f), 0.55f, J(Black));
            FFire(fu, -3.8f, 3.6f, floor + U, 9f);
            InnChimney(fu, -3.8f, 3.6f, H2 - 0.2f, H2 + 2.3f, Yaw);
            Amphora(fu.At(-6.3f, 0f, -4.3f), 1f, J(ClayDark));
            Marks["inn_lechuza_door"] = f.Ground(0f, 11.2f, 0.1f);
            Faces["inn_lechuza_door"] = f.Dir(0f, -1f);
            Marks["inn_lechuza_up"] = fu.At(1f, 0.05f, 2.5f);
            Marks["inn_lechuza_aisle0"] = f.At(-4.6f, 0.05f, 1.2f);
            Marks["inn_lechuza_aisle1"] = f.At(-4.6f, 0.05f, 4.3f);
            Marks["inn_lechuza_stair0"] = f.At(-6.1f, 0.05f, 4.3f);
            Marks["inn_lechuza_stair1"] = fu.At(-6.1f, 0.05f, -3f);
            Marks["inn_lechuza_landing"] = fu.At(-4.2f, 0.05f, -2.8f);
            Marks["inn_lechuza_balcony"] = fu.At(0f, 0.05f, 7.2f);
        }

        // ------------------------------------------------------------------ the pit of the boxers
        static void FightPit()
        {
            const float X = 570f, Y = 920f, Yaw = 270f;
            var sp = Span(X, Y, 5.6f, 5.6f, Yaw);
            float floor = sp.y + 0.1f, lo = sp.x - 0.4f;
            var f = new Frame(X, Y, Yaw, floor);
            // the pit: dug sand in a frame of stone
            Solid(k.Stone, f.At(0f, (lo - floor) * 0.5f, 0f), new Vector3(11.2f, floor - lo, 11.2f), Yaw, J(WallStone * 0.85f));
            Box(k.Plaster, f.At(0f, 0.01f, 0f), new Vector3(10.2f, 0.04f, 10.2f), Yaw, new Color(0.9f, 0.8f, 0.6f));
            // the fence: posts and two rails, the way in at the front
            Color post = J(Timber), rail = J(Timber * 1.2f);
            const float E = 5.35f;
            for (int i = 0; i <= 4; i++)
            {
                float a = -E + i * E * 0.5f;
                foreach (var (x, z) in new[] { (a, -E), (a, E), (-E, a), (E, a) })
                {
                    if (Mathf.Abs(z - E) < 0.01f && Mathf.Abs(x) < 1.3f) continue;
                    Solid(k.Wood, f.At(x, 0.6f, z), new Vector3(0.2f, 1.2f, 0.2f), Yaw, post);
                }
            }
            foreach (float h in new[] { 0.55f, 1.05f })
            {
                FWall(k.Wood, f, -E, -E, E, -E, h - 0.05f, 0.1f, 0.1f, rail);
                FWall(k.Wood, f, -E, -E, -E, E, h - 0.05f, 0.1f, 0.1f, rail);
                FWall(k.Wood, f, E, -E, E, E, h - 0.05f, 0.1f, 0.1f, rail);
                FWall(k.Wood, f, -E, E, -1.35f, E, h - 0.05f, 0.1f, 0.1f, rail);
                FWall(k.Wood, f, 1.35f, E, E, E, h - 0.05f, 0.1f, 0.1f, rail);
            }
            // fires at the corners (they fight into the night)
            foreach (var (x, z) in new[] { (-6.4f, -6.4f), (6.4f, -6.4f), (-6.4f, 6.4f), (6.4f, 6.4f) }) { var p = f.Plan(x, z); Brazier(p.x, p.y); }
            // benches round three sides, looking in; a seat on each
            int seat = 0;
            foreach (var (x, z, yaw) in new[] { (-7.6f, -3f, 90f), (-7.6f, 0f, 90f), (-7.6f, 3f, 90f), (7.6f, -3f, 270f), (7.6f, 0f, 270f), (7.6f, 3f, 270f), (-3f, -7.6f, 0f), (0f, -7.6f, 0f), (3f, -7.6f, 0f) })
            {
                FProp(f, "bench_wood", x, z, yaw, false);
                var d = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                Marks["ring_seat" + seat] = f.Ground(x, z, 0.02f); Faces["ring_seat" + seat] = f.Dir(d.x, d.z);
                seat++;
            }
            // the bookmaker's table by the way in: a jug, the coins
            Solid(k.Wood, f.At(-3.6f, 0.4f - floor + G(f.Plan(-3.6f, 7.2f).x, f.Plan(-3.6f, 7.2f).y), 7.2f), new Vector3(1.8f, 0.8f, 0.8f), Yaw, J(Timber * 1.2f));
            float tt = G(f.Plan(-3.6f, 7.2f).x, f.Plan(-3.6f, 7.2f).y) + 0.8f;
            Box(k.Dark, W(f.Plan(-3.2f, 7.2f).x, tt + 0.14f, f.Plan(-3.2f, 7.2f).y), new Vector3(0.2f, 0.28f, 0.2f), Yaw, J(new Color(0.62f, 0.36f, 0.2f)));
            for (int i = 0; i < 5; i++) { var c = f.Plan(-4.2f + i * 0.12f, 7.1f + (i % 2) * 0.12f); Box(k.Iron, W(c.x, tt + 0.02f + (i % 3) * 0.02f, c.y), new Vector3(0.07f, 0.02f, 0.07f), 0f, new Color(0.92f, 0.74f, 0.3f)); }
            Marks["ring_boss"] = f.Ground(-3.6f, 6.4f, 0.05f); Faces["ring_boss"] = f.Dir(0f, 1f);
            // a sack to hit, hanging from a frame
            {
                float g = G(f.Plan(4.6f, 7.6f).x, f.Plan(4.6f, 7.6f).y);
                var fb = new Frame(X, Y, Yaw, g);
                foreach (float x in new[] { 3.6f, 5.6f }) Solid(k.Wood, fb.At(x, 1.25f, 7.6f), new Vector3(0.18f, 2.5f, 0.18f), Yaw, post);
                Box(k.Wood, fb.At(4.6f, 2.45f, 7.6f), new Vector3(2.3f, 0.16f, 0.16f), Yaw, post);
                Box(k.Dark, fb.At(4.6f, 2.05f, 7.6f), new Vector3(0.04f, 0.7f, 0.04f), Yaw, new Color(0.6f, 0.52f, 0.36f));
                Solid(k.Cloth, fb.At(4.6f, 1.3f, 7.6f), new Vector3(0.5f, 0.9f, 0.5f), Yaw, J(new Color(0.62f, 0.52f, 0.36f)));
            }
            // where they stand: the two in the pit, those waiting their turn at the back, the crowd round the fence, the one who watches
            FMark(f, "ring_center", 0f, 0f, 0f, 1f);
            FMark(f, "ring_a", 2.8f, 0f, -1f, 0f);
            FMark(f, "ring_b", -2.8f, 0f, 1f, 0f);
            for (int i = 0; i < 4; i++) { Marks["ring_wait" + i] = f.Ground(-2.4f + i * 1.6f, -6.3f, 0.05f); Faces["ring_wait" + i] = f.Dir(0f, 1f); }
            int n = 0;
            foreach (var (x, z) in new[] { (-6.3f, -4.6f), (-6.3f, -1.5f), (-6.3f, 1.6f), (-6.3f, 4.6f), (6.3f, -4.4f), (6.3f, -1.4f), (6.3f, 1.5f), (6.3f, 4.5f), (-1.9f, 6.4f), (1.9f, 6.3f), (3.2f, 6.2f) })
            {
                Marks["ring_crowd" + n] = f.Ground(x, z, 0.05f);
                Faces["ring_crowd" + n] = (f.At(0f, 0f, 0f) - f.At(x, 0f, z)).normalized;
                n++;
            }
            Marks["ring_watch"] = f.Ground(0.4f, 6.6f, 0.05f); Faces["ring_watch"] = f.Dir(0f, -1f);
            Marks["ring_out"] = f.Ground(0f, 9.5f, 0.1f); Faces["ring_out"] = f.Dir(0f, -1f);
            RingFloor = floor;
        }

        public static float RingFloor { get; private set; }
    }
}
