using System.Collections.Generic;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The squares' life, where it goes: round each fountain of the map (the big and the middle ones), seats on the benches
    /// nearest it for a few neighbours, a ring about the basin where children run after each other (where nothing stands
    /// on it), and a spot a little off for two children squatting at knucklebones (the bones on the ground between them).
    /// The people themselves are <see cref="ThebesPlazaLife"/>'s.
    /// </summary>
    public static partial class ThebesCity
    {
        public class Square
        {
            public int Id; public Vector3 At; public float Ring; public bool Chase;
            public readonly List<string> Seats = new List<string>(), Squat = new List<string>();
        }
        public static readonly List<Square> Plazas = new List<Square>();

        static void PlazaSpots()
        {
            Plazas.Clear();
            var ps = ThebesMapFile.Props;
            if (ps == null) return;
            var benches = ps.FindAll(p => p.kind != null && p.kind.StartsWith("bench_"));
            var used = new HashSet<ThebesMapFile.Prop>();
            int seats = 0, kids = 0, chases = 0;
            foreach (var fp in ps)
            {
                if (fp.kind != "fountain_big" && fp.kind != "fountain_mid") continue;
                var dice = HouseDice(fp.x + 0.37f, fp.y - 0.61f);
                float H() => (float)dice.NextDouble();
                float R0 = ThebesMapFile.PropRadius(fp);
                var pl = new Square { Id = Plazas.Count, At = W(fp.x, G(fp.x, fp.y), fp.y) };
                // what stands about it (the fountain itself aside)
                var near = ps.FindAll(p => p != fp && Mathf.Abs(p.x - fp.x) < R0 + 12f && Mathf.Abs(p.y - fp.y) < R0 + 12f);
                bool Free(float X, float Y, float r)
                {
                    foreach (var p in near)
                    {
                        if (p.kind == "flowers" || p.kind == "grass_tuft") continue;
                        float pr = p.kind.StartsWith("bench_") ? 0.3f : p.kind == "torch_ground" ? 0.2f : ThebesMapFile.PropRadius(p); // (a bench is long but narrow, a torch a pole)
                        if ((new Vector2(p.x - X, p.y - Y)).magnitude < r + pr) return false;
                    }
                    return !OtherHouse(X, Y, -1e5f, -1e5f) && ThebesGen.CityDepth(X, Y) > 3f;
                }

                // the neighbours on the benches nearest it (three at the most)
                var bs = benches.FindAll(b => !used.Contains(b) && (new Vector2(b.x - fp.x, b.y - fp.y)).magnitude < R0 + 9f);
                bs.Sort((a, b) => (new Vector2(a.x - fp.x, a.y - fp.y)).sqrMagnitude.CompareTo((new Vector2(b.x - fp.x, b.y - fp.y)).sqrMagnitude));
                foreach (var b in bs)
                {
                    if (pl.Seats.Count >= 3) break;
                    used.Add(b);
                    float sc = b.tall / ThebesProps.Tall(b.kind);
                    var q = Quaternion.Euler(0f, b.yaw, 0f);
                    Vector3 c = W(b.x, 0f, b.y), face = q * Vector3.forward, toF = pl.At - c; toF.y = 0f;
                    if (b.kind != "bench_wood" && Vector3.Dot(face, toF) < 0f) face = -face; // (no back: they sit looking at the fountain)
                    int n = H() < 0.4f ? 2 : 1;
                    for (int i = 0; i < n && pl.Seats.Count < 3; i++)
                    {
                        float x = n == 1 ? (H() - 0.5f) * 0.6f : (i == 0 ? -0.48f : 0.48f);
                        Vector3 at = c + q * new Vector3(x * sc, 0f, 0f);
                        at.y = ThebesGen.HeightAt(at.x, at.z) + 0.02f;
                        string id = "plaza_seat" + seats++;
                        Marks[id] = at; Faces[id] = face;
                        pl.Seats.Add(id);
                    }
                }

                // the ring the children run round on: a little out from the basin, the first one with nothing on it
                if (fp.kind == "fountain_big" || H() < 0.4f)
                    foreach (float extra in new[] { 0.7f, 1.1f, 1.8f, 2.6f })
                    {
                        float ring = R0 + extra; int blocked = 0; bool ok = true; // (a point or two held up: they turn back there)
                        for (int i = 0; i < 24 && ok; i++)
                        {
                            float a = i * Mathf.PI * 2f / 24f;
                            if (!Free(fp.x + Mathf.Cos(a) * ring, fp.y + Mathf.Sin(a) * ring, 0.35f) && ++blocked > 2) ok = false;
                        }
                        if (!ok) continue;
                        pl.Ring = ring; pl.Chase = true; chases++;
                        break;
                    }
                // two at knucklebones, off the ring
                if (H() < 0.55f)
                {
                    float a0 = H() * Mathf.PI * 2f, rr = Mathf.Max(R0 + 2.2f, pl.Ring + 1.6f);
                    for (int i = 0; i < 12; i++)
                    {
                        float a = a0 + i * Mathf.PI * 2f / 12f, X = fp.x + Mathf.Cos(a) * rr, Y = fp.y + Mathf.Sin(a) * rr;
                        if (!Free(X, Y, 1.1f) || ThebesGen.RoadDist(X, Y, out _) < 0.4f) continue;
                        // facing each other across the bones, along the ring
                        Vector3 mid = W(X, G(X, Y), Y), along = new Vector3(-Mathf.Sin(a), 0f, -Mathf.Cos(a)); // (the plan's Y runs south: world z the other way)
                        foreach (float s in new[] { -1f, 1f })
                        {
                            Vector3 at = mid + along * (s * 0.5f); at.y = ThebesGen.HeightAt(at.x, at.z) + 0.02f;
                            string id = "plaza_kid" + kids++;
                            Marks[id] = at; Faces[id] = -along * s;
                            pl.Squat.Add(id);
                        }
                        // the bones: a few pale knuckles scattered, one up in the air (thrown)
                        var kit = Chunk(X, Y);
                        for (int j = 0; j < 5; j++)
                        {
                            Vector3 bp = mid + new Vector3(H() - 0.5f, 0f, H() - 0.5f) * 0.35f;
                            bp.y = ThebesGen.HeightAt(bp.x, bp.z) + 0.03f;
                            Box(kit.Stone, bp, new Vector3(0.05f, 0.04f, 0.035f), H() * 360f, J(new Color(0.88f, 0.84f, 0.74f), 0.05f));
                        }
                        break;
                    }
                }
                if (pl.Seats.Count > 0 || pl.Chase || pl.Squat.Count > 0) Plazas.Add(pl);
            }
            // the tables and the fire outside Ismenias' tavern: neighbours there too (by night as well)
            if (YardSeats.Count > 0) { var ty = new Square { Id = 999, At = TavernFire }; ty.Seats.AddRange(YardSeats); Plazas.Add(ty); }
            Debug.Log($"[TEB] the squares: {Plazas.Count} round a fountain, {seats} seats on the benches, {chases} rings to run round, {kids / 2} games of knucklebones");
        }
    }
}
