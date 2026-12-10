using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The small things that make the city lived in: chimneys on a share of the roofs (smoke from most of them, from the
    /// forge and the taverns too: <see cref="ThebesSmoke"/>), and round the houses' doors - awnings of striped cloth on two
    /// poles, carts left standing (now and then a horse tied to one), hens scratching before the door
    /// (<see cref="ThebesHens"/>), a few goats grazing on a tether, washing on a line between two posts; dogs wandering
    /// about the squares; at the wells, women with their jars (<see cref="ThebesWellLife"/>). All with its own dice: the
    /// rest of the city is as it was.
    /// </summary>
    public static partial class ThebesCity
    {
        /// <summary>Where smoke rises (a chimney's top) and how big its plume.</summary>
        public static readonly List<(Vector3 at, float size)> Smokes = new List<(Vector3, float)>();
        /// <summary>The hens: where each flock scratches about (its home), how many, its dice.</summary>
        public static readonly List<(Vector3 home, int n, int seed)> Flocks = new List<(Vector3, int, int)>();
        /// <summary>The wells with women at them: the well, the marks where they stand.</summary>
        public static readonly List<(Vector3 at, List<string> marks)> WellSpots = new List<(Vector3, List<string>)>();
        /// <summary>Where the dogs and the goats are (for their barks and bleats).</summary>
        public static readonly List<Vector3> DogSpots = new List<Vector3>(), GoatSpots = new List<Vector3>();
        public static int Chimneys, Awnings, ParkedCarts, Goats, Dogs, YardLines;

        static void ClearLife() { DogSpots.Clear(); GoatSpots.Clear(); Smokes.Clear(); Flocks.Clear(); WellSpots.Clear(); Chimneys = Awnings = ParkedCarts = Goats = Dogs = YardLines = 0; }

        /// <summary>A chimney on a gabled roof, on the back slope (about a third of the houses; smoke from most). Its own
        /// dice (a hash of the place): nothing drawn from the city's.</summary>
        static void Chimney(Kit kit, float X, float Y, float yaw, float w, float d, float h, float foot, Color wall)
        {
            if (ThebesGen.Hash(X, Y, 77) > 0.36f) return;
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = W(X, 0f, Y);
            float side = ThebesGen.Hash(X, Y, 79) < 0.5f ? -1f : 1f;
            float lx = side * w * (0.18f + 0.15f * ThebesGen.Hash(X, Y, 80)), lz = -d * 0.2f;
            float rise = d * 0.22f, D2 = d * 0.5f + 0.5f, roof = foot + h + rise * (1f - (d * 0.2f) / D2);
            float bot = foot + h - 0.2f, top = roof + 0.95f;
            Vector3 L(float y) { var v = c + q * new Vector3(lx, 0f, lz); v.y = y; return v; }
            Box(kit.Plaster, L((bot + top) * 0.5f), new Vector3(0.7f, top - bot, 0.7f), yaw, wall * 0.93f);
            Box(kit.Stone, L(top + 0.07f), new Vector3(0.9f, 0.14f, 0.9f), yaw, WallStone * 0.9f);
            Box(kit.Dark, L(top + 0.145f), new Vector3(0.42f, 0.02f, 0.42f), yaw, new Color(0.08f, 0.07f, 0.06f));
            Chimneys++;
            if (ThebesGen.Hash(X, Y, 78) < 0.62f) Smokes.Add((L(top + 0.25f), 0.8f + 0.5f * ThebesGen.Hash(X, Y, 81)));
        }

        /// <summary>A chimney of stone through a tavern's roof over its hearth, its smoke (fixed colours: the city's dice untouched).</summary>
        static void InnChimney(Frame f, float x, float z, float yBot, float yTop, float yaw)
        {
            Solid(k.Stone, f.At(x, (yBot + yTop) * 0.5f, z), new Vector3(0.85f, yTop - yBot, 0.85f), yaw, WallStone * 0.75f);
            Box(k.Stone, f.At(x, yTop + 0.08f, z), new Vector3(1.05f, 0.16f, 1.05f), yaw, WallStone * 0.85f);
            Box(k.Dark, f.At(x, yTop + 0.17f, z), new Vector3(0.5f, 0.02f, 0.5f), yaw, new Color(0.08f, 0.07f, 0.06f));
            Smokes.Add((f.At(x, yTop + 0.3f, z), 1.3f));
        }

        /// <summary>Round the doors, the squares and the wells, once the bare ground is laid (its questions lent).</summary>
        static void CityDetails(System.Func<float, float, float> houseGap, System.Func<float, float, float> roadGap, System.Func<float, float, float, bool> propNear,
                                System.Func<float, float, float, bool> inLot, System.Func<float, float, float, bool> blocked, System.Func<float, float, bool> painted)
        {
            var dice = new System.Random(619);
            float D() => (float)dice.NextDouble();
            float Rn(float a, float b) => a + (b - a) * D();
            var why = new int[8]; var awNo = new int[6];
            bool Open(float X, float Y, float r, float toHouse, float toRoad)
            {
                int w = ThebesGen.CityDepth(X, Y) <= 5f ? 0 : inLot(X, Y, 1f) ? 1 : Paved(X, Y) ? 2 : houseGap(X, Y) <= toHouse ? 3 : roadGap(X, Y) <= toRoad ? 4 : propNear(X, Y, r) ? 5 : blocked(X, Y, r) ? 6 : 7;
                why[w]++;
                return w == 7;
            }
            // (on the map's earth or grass all right; not on its slabs nor its cobbles)
            bool Paved(float X, float Y) => mapCells.TryGetValue(((long)Mathf.FloorToInt(X / FloorCell) << 32) | (uint)Mathf.FloorToInt(Y / FloorCell), out byte kk) && (kk == 1 || kk == 2);
            // a place by the house: out from the wall of the door and along it to one side or the other, the first that will do
            float[] outs = { 0f, 0.9f }, alongs = { 0f, 1.5f, 3f };
            bool Pick(Vector2 at, Vector2 dir, Vector2 perp, ref float side, System.Func<Vector2, float, bool> ok, out Vector2 p)
            {
                foreach (float a in alongs)
                    foreach (float o in outs)
                        foreach (float sg in new[] { side, -side })
                        {
                            p = at + dir * o + perp * sg * a;
                            if (ok(p, sg)) { side = sg; return true; }
                        }
                p = at; return false;
            }
            float PYawOf(Vector2 v) => Mathf.Atan2(v.x, -v.y) * Mathf.Rad2Deg; // (a plan direction as a yaw)
            Color[] stripes = { new Color(0.75f, 0.3f, 0.22f), new Color(0.3f, 0.38f, 0.58f), new Color(0.82f, 0.66f, 0.3f), new Color(0.45f, 0.52f, 0.36f) };
            Color cream = new Color(0.9f, 0.86f, 0.74f);
            Color[] cloth = { new Color(0.92f, 0.9f, 0.84f), new Color(0.86f, 0.82f, 0.7f), new Color(0.75f, 0.3f, 0.22f), new Color(0.3f, 0.38f, 0.58f), new Color(0.82f, 0.66f, 0.3f), new Color(0.5f, 0.56f, 0.4f) };
            int flocks = 0;
            // the yards: bare earth by the houses (a few metres from a wall, off the streets), every 9 m at most
            var yards = new List<(Vector2 at, Vector2 dir)>();
            {
                float X0 = 1e9f, Y0 = 1e9f, X1 = -1e9f, Y1 = -1e9f;
                foreach (var c in ThebesGen.CityWall) { X0 = Mathf.Min(X0, c.x); Y0 = Mathf.Min(Y0, c.y); X1 = Mathf.Max(X1, c.x); Y1 = Mathf.Max(Y1, c.y); }
                var taken = new HashSet<long>();
                for (float y = Y0; y < Y1; y += 4f)
                    for (float x = X0; x < X1; x += 4f)
                    {
                        float X = x + Rn(-1.5f, 1.5f), Y = y + Rn(-1.5f, 1.5f);
                        float hg = houseGap(X, Y);
                        if (hg < 1.4f || hg > 5f || roadGap(X, Y) < 1.6f || ThebesGen.CityDepth(X, Y) < 6f || inLot(X, Y, 1f) || Paved(X, Y)) continue;
                        long kk = ((long)Mathf.FloorToInt(X / 9f) << 32) | (uint)Mathf.FloorToInt(Y / 9f);
                        if (taken.Contains(kk) || propNear(X, Y, 1f)) continue;
                        // away from the nearest wall
                        Vector2 g = new Vector2(houseGap(X + 0.5f, Y) - houseGap(X - 0.5f, Y), houseGap(X, Y + 0.5f) - houseGap(X, Y - 0.5f));
                        if (g.sqrMagnitude < 1e-4f) continue;
                        taken.Add(kk);
                        yards.Add((new Vector2(X, Y), g.normalized));
                    }
                for (int i = yards.Count - 1; i > 0; i--) { int j = dice.Next(i + 1); (yards[i], yards[j]) = (yards[j], yards[i]); }
            }
            var anchors = new List<(Vector2 at, Vector2 dir, bool door)>();
            foreach (var d0 in HouseDoors) anchors.Add((d0.at, d0.dir, true));
            foreach (var y0 in yards) anchors.Add((y0.at, y0.dir, false));
            foreach (var door in anchors)
            {
                Vector2 at = door.at, dir = door.dir, perp = new Vector2(-dir.y, dir.x);
                if (ThebesGen.CityDepth(at.x, at.y) < 6f || inLot(at.x, at.y, 1f)) continue;
                float roll = door.door ? D() * 0.09f / 0.12f : 0.09f + D() * 0.36f; // (the doors: awnings; the yards: the rest)
                if (door.door && roll >= 0.09f) continue;
                if (roll < 0.09f && Awnings < 160)
                {
                    // an awning over the door: two poles out before it, the cloth sloping down to them in stripes
                    Vector2 pa = at + dir * 1.6f + perp * 1.35f, pb = at + dir * 1.6f - perp * 1.35f;
                    bool ok = true; int no = 0;
                    foreach (var p in new[] { pa, pb })
                        if (roadGap(p.x, p.y) < -0.2f) { ok = false; no = 1; } else if (houseGap(p.x, p.y) < 1.1f) { ok = false; no = 2; } else if (blocked(p.x, p.y, 0.12f)) { ok = false; no = 3; } else if (propNear(p.x, p.y, 0.35f)) { ok = false; no = 4; }
                    // (not where steps go up to the door)
                    Vector2 st = at + dir * 0.6f; float sg = G(st.x, st.y);
                    if (Physics.Raycast(W(st.x, sg + 4f, st.y), Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore) && hit.point.y > sg + 0.3f) { ok = false; no = 5; }
                    awNo[no]++;
                    if (ok)
                    {
                        var kit = Chunk(at.x, at.y);
                        float g0 = G(at.x, at.y), yaw = PYawOf(perp);
                        foreach (var p in new[] { pa, pb })
                        {
                            float pg = G(p.x, p.y);
                            Solid(kit.Wood, W(p.x, pg + 1.25f, p.y), new Vector3(0.1f, 2.5f, 0.1f), 0f, J(Timber * 0.85f));
                        }
                        Vector2 fm = (pa + pb) * 0.5f; float fg = Mathf.Max(G(pa.x, pa.y), G(pb.x, pb.y));
                        Box(kit.Wood, W(fm.x, fg + 2.5f, fm.y), new Vector3(2.9f, 0.08f, 0.08f), yaw, J(Timber * 0.8f));
                        Vector3 wallTop = W(at.x + dir.x * 0.05f, g0 + 2.95f, at.y + dir.y * 0.05f), front = W(fm.x, fg + 2.52f, fm.y);
                        Vector3 mid = (wallTop + front) * 0.5f, run = front - wallTop;
                        int ns = 5; Color a = stripes[dice.Next(stripes.Length)];
                        Vector3 across = (W(pa.x, 0f, pa.y) - W(pb.x, 0f, pb.y)).normalized;
                        for (int s = 0; s < ns; s++)
                        {
                            Vector3 o = across * ((s - (ns - 1) * 0.5f) * 0.6f);
                            BoxP(kit.Cloth, mid + o, new Vector3(0.6f, 0.03f, run.magnitude + 0.1f), Quaternion.LookRotation(run.normalized, Vector3.Cross(run.normalized, across)), s % 2 == 0 ? J(a, 0.04f) : J(cream, 0.04f));
                        }
                        // the fringe hanging at the front
                        for (int s = 0; s < 9; s++)
                            Box(kit.Cloth, front + across * ((s - 4f) * 0.33f) + Vector3.down * 0.12f, new Vector3(0.28f, 0.22f, 0.02f), yaw, s % 2 == 0 ? J(a, 0.04f) : J(cream, 0.04f));
                        Awnings++;
                    }
                }
                else if (roll < 0.15f && ParkedCarts < 40)
                {
                    // a cart left standing beside the house, along its front, now and then its horse tied to it
                    float s = D() < 0.5f ? -1f : 1f;
                    if (Pick(at, dir, perp, ref s, (c, sg) => Open(c.x, c.y, 1.3f, 1.2f, 1.2f) && !blocked(c.x + perp.x * 1.4f, c.y + perp.y * 1.4f, 0.7f) && !blocked(c.x - perp.x * 1.4f, c.y - perp.y * 1.4f, 0.7f), out Vector2 c))
                    {
                        float yaw = PYawOf(perp) + Rn(-8f, 8f);
                        Model("supply_cart", c.x, c.y, 2.1f, yaw);
                        Col(W(c.x, G(c.x, c.y) + 0.7f, c.y), new Vector3(1.5f, 1.4f, 3.2f), PYawOf(perp));
                        if (ParkedCarts < 3) Debug.Log($"[TEB] a cart standing at {c.x:0} {c.y:0}");
                        ParkedCarts++;
                        if (D() < 0.35f)
                        {
                            Vector2 hp = c + perp * s * 3.4f;
                            if (Open(hp.x, hp.y, 1.1f, 1.2f, 1.6f))
                            {
                                var horse = Model("horse", hp.x, hp.y, 1.65f, PYawOf(-perp * s) + 180f, J(new Color(0.62f, 0.48f, 0.36f), 0.15f));
                                if (horse != null) AnimalLife.Add(horse, "horse", AnimalLife.Kind.Tethered);
                            }
                        }
                    }
                }
                else if (roll < 0.25f && flocks < 80)
                {
                    // hens scratching before the door
                    float s = D() < 0.5f ? -1f : 1f;
                    if (Pick(at, dir, perp, ref s, (c, sg) => Open(c.x, c.y, 1.1f, 1.2f, 0.8f), out Vector2 h))
                    {
                        if (Flocks.Count < 3) Debug.Log($"[TEB] hens at {h.x:0} {h.y:0}");
                        Flocks.Add((W(h.x, G(h.x, h.y), h.y), 3 + dice.Next(4), dice.Next(100000)));
                        flocks++;
                    }
                }
                else if (roll < 0.29f && Goats < 70)
                {
                    // a few goats on a tether, beside the house
                    float s = D() < 0.5f ? -1f : 1f;
                    if (Pick(at, dir, perp, ref s, (c, sg) => Open(c.x, c.y, 1.9f, 2f, 1.6f), out Vector2 h))
                    {
                        var kit = Chunk(h.x, h.y);
                        float g = G(h.x, h.y);
                        Solid(kit.Wood, W(h.x, g + 0.4f, h.y), new Vector3(0.1f, 0.8f, 0.1f), 0f, J(Timber * 0.8f));
                        int n = 2 + dice.Next(2);
                        for (int i = 0; i < n; i++)
                        {
                            float a = Rn(0f, Mathf.PI * 2f), r = Rn(0.8f, 1.6f);
                            var goat = Model("goat", h.x + Mathf.Cos(a) * r, h.y + Mathf.Sin(a) * r, Rn(0.72f, 0.88f), Rn(0f, 360f));
                            if (goat != null) { AnimalLife.Add(goat, "goat", AnimalLife.Kind.Grazer, 1.6f); Goats++; if (i == 0) GoatSpots.Add(goat.transform.position); }
                        }
                    }
                }
                else if (roll < 0.4f && YardLines < 130)
                {
                    // washing on a line between two posts beside the house
                    float s = D() < 0.5f ? -1f : 1f;
                    float len0 = Rn(3.2f, 4.4f);
                    if (Pick(at, dir, perp, ref s, (c, sg) => { Vector2 e = c + perp * sg * len0, m = (c + e) * 0.5f; return Open(c.x, c.y, 0.4f, 0.9f, 1f) && Open(e.x, e.y, 0.4f, 0.9f, 1f) && Open(m.x, m.y, 0.6f, 0.9f, 1f); }, out Vector2 a0))
                    {
                        Vector2 b0 = a0 + perp * s * len0, m0 = (a0 + b0) * 0.5f;
                        var kit = Chunk(m0.x, m0.y);
                        float ga = G(a0.x, a0.y), gb = G(b0.x, b0.y);
                        foreach (var (p, g) in new[] { (a0, ga), (b0, gb) })
                        {
                            Solid(kit.Wood, W(p.x, g + 1.05f, p.y), new Vector3(0.09f, 2.1f, 0.09f), 0f, J(Timber * 0.85f));
                            Box(kit.Wood, W(p.x, g + 2.05f, p.y), new Vector3(0.5f, 0.07f, 0.07f), PYawOf(dir), J(Timber * 0.8f));
                        }
                        Vector3 pa = W(a0.x, ga + 2.0f, a0.y), pb = W(b0.x, gb + 2.0f, b0.y);
                        float len = (pb - pa).magnitude, sag = 0.1f + len * 0.04f;
                        Vector3 P(float u) => Vector3.Lerp(pa, pb, u) + Vector3.down * (sag * 4f * u * (1f - u));
                        for (int i = 0; i < 4; i++)
                        {
                            Vector3 u0 = P(i / 4f), u1 = P((i + 1) / 4f), dd = u1 - u0;
                            BoxP(kit.Dark, (u0 + u1) * 0.5f, new Vector3(0.025f, 0.025f, dd.magnitude + 0.02f), Quaternion.LookRotation(dd), new Color(0.55f, 0.48f, 0.38f));
                        }
                        Vector3 al = (pb - pa); al.y = 0f; al.Normalize();
                        float yawL = Mathf.Atan2(al.x, al.z) * Mathf.Rad2Deg;
                        float u = Rn(0.1f, 0.18f);
                        while (u < 0.88f)
                        {
                            float cw = Rn(0.35f, 0.9f) / len, ch = Rn(0.45f, 0.95f);
                            if (u + cw > 0.92f) break;
                            Vector3 top = P(u + cw * 0.5f);
                            Box(kit.Cloth, top + Vector3.down * ch * 0.5f, new Vector3(0.02f, ch, cw * len), yawL + 90f + Rn(-4f, 4f), J(cloth[dice.Next(cloth.Length)], 0.06f));
                            u += cw + Rn(0.04f, 0.14f);
                        }
                        if (YardLines < 3) Debug.Log($"[TEB] a washing line in a yard at {a0.x:0} {a0.y:0}");
                        YardLines++;
                    }
                }
            }

            // dogs about the squares
            foreach (var sq in Plazas)
            {
                if (D() > 0.45f) continue;
                for (int tries = 0; tries < 6; tries++)
                {
                    float a = Rn(0f, Mathf.PI * 2f), r = sq.Ring + Rn(3f, 8f);
                    float X = ThebesGen.PX(sq.At.x) + Mathf.Cos(a) * r, Y = ThebesGen.PY(sq.At.z) + Mathf.Sin(a) * r;
                    if (houseGap(X, Y) < 1.5f || blocked(X, Y, 0.6f) || inLot(X, Y, 0f)) continue;
                    var tint = D() < 0.5f ? new Color(0.8f, 0.62f, 0.4f) : D() < 0.5f ? new Color(0.45f, 0.36f, 0.28f) : new Color(0.92f, 0.86f, 0.72f);
                    var dog = Model("wolf", X, Y, Rn(0.5f, 0.62f), Rn(0f, 360f), J(tint, 0.08f));
                    if (dog != null) { AnimalLife.Add(dog, "wolf", AnimalLife.Kind.Grazer, 4f); Dogs++; DogSpots.Add(dog.transform.position); }
                    break;
                }
            }

            // the wells: two women at most of them, a jar by each
            int nw = 0;
            if (ThebesMapFile.Props != null)
                foreach (var p in ThebesMapFile.Props)
                {
                    if (p.kind == null || !p.kind.StartsWith("well_")) continue;
                    if (ThebesGen.CityDepth(p.x, p.y) < 5f || D() > 0.75f) continue;
                    float rad = p.kind == "well_small" ? 0.75f : 1.2f;
                    var marks = new List<string>();
                    float a0 = Rn(0f, Mathf.PI * 2f);
                    foreach (float da in new[] { 0f, 1.15f })
                    {
                        float a = a0 + da, X = p.x + Mathf.Cos(a) * (rad + 0.75f), Y = p.y + Mathf.Sin(a) * (rad + 0.75f);
                        if (houseGap(X, Y) < 0.6f || blocked(X, Y, 0.3f)) continue;
                        string id = "wl" + nw + "_" + marks.Count;
                        Vector3 face = new Vector3(-Mathf.Cos(a), 0f, Mathf.Sin(a)); // (toward the well: plan Y runs south)
                        Mark(id, X, Y, 0.1f, face);
                        marks.Add(id);
                        // her jar on the ground beside her
                        float jx = X + Mathf.Cos(a + 1.4f) * 0.55f, jy = Y + Mathf.Sin(a + 1.4f) * 0.55f;
                        Amphora(W(jx, G(jx, jy), jy), Rn(0.45f, 0.6f), J(JugClay, 0.06f));
                    }
                    if (marks.Count == 0) continue;
                    WellSpots.Add((W(p.x, G(p.x, p.y), p.y), marks));
                    nw++;
                }
            Debug.Log($"[TEB] the city's life, {yards.Count} yards; why not: depth {why[0]}, lot {why[1]}, paved {why[2]}, house {why[3]}, road {why[4]}, prop {why[5]}, blocked {why[6]}, open {why[7]}; awnings: road {awNo[1]}, house {awNo[2]}, blocked {awNo[3]}, prop {awNo[4]}, steps {awNo[5]}, ok {awNo[0]}; doors {HouseDoors.Count}");
            Debug.Log($"[TEB] the city's life: {Chimneys} chimneys ({Smokes.Count} smoking), {Awnings} awnings, {ParkedCarts} carts standing, {Flocks.Count} flocks of hens, {Goats} goats, {YardLines} washing lines in the yards, {Dogs} dogs, {WellSpots.Count} wells with women");
        }
    }
}
