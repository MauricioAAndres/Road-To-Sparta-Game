using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Net;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// Where an online versus is fought and where each one stands: the arena's sand, or the pass of Thermopylae
    /// closed at both ends by fallen rock (the Phocian wall in the middle, its gap the way through). By teams,
    /// team A starts on one side and team B on the other; everybody for himself, spread around. After a fall in a
    /// match by kills one comes back on his feet at the place farthest from his foes.
    /// </summary>
    public static class VersusField
    {
        /// <summary>The pass, closed: from the rockfall in the west to the one in the east (long towards the Persian
        /// host, whose front stands a few steps beyond the eastern rockfall).</summary>
        public const float PassWest = -14f, PassEast = 44f, PassHalfZ = 7.6f;
        const float ArenaSide = 8f, ArenaRing = 9f;

        public static bool PassMap(NetSession s) => s != null && s.Room.Map == RoomSettings.MapPass &&
                                                    (s.ArenaMode == NetSession.ModePvP || (s.ArenaMode == NetSession.ModeWaves && s.Room.Mode == RoomSettings.Waves));

        /// <summary>The room's OLEADAS: endless waves (the old fixed six are the other ways into ModeWaves).</summary>
        public static bool Endless(NetSession s) => s != null && s.ArenaMode == NetSession.ModeWaves && s.Room.Mode == RoomSettings.Waves;

        // ------------------------------------------------------------------ the endless waves
        /// <summary>Waves 1-8 as the room promised: soldiers, archers, champions.</summary>
        static readonly int[,] FirstWaves =
        {
            { 1, 0, 0 }, { 2, 0, 0 }, { 4, 0, 0 }, { 6, 0, 0 },
            { 7, 3, 0 }, { 0, 0, 1 }, { 6, 4, 0 }, { 6, 4, 2 },
        };
        public const int MaxSoldiers = 16, MaxArchers = 8, MaxBosses = 4;

        /// <summary>Wave n (1..): soldiers, archers, champions. After the eighth, waves 5-8 again, each round of them
        /// two soldiers, an archer and a champion more (up to a limit); more players, more soldiers and archers.</summary>
        public static (int soldiers, int archers, int bosses) WavePlan(int n, int players = 1)
        {
            n = Mathf.Max(1, n);
            int row = n <= 8 ? n - 1 : 4 + (n - 5) % 4;
            int cycle = n <= 8 ? 0 : (n - 5) / 4;
            int s = FirstWaves[row, 0] + 2 * cycle, a = FirstWaves[row, 1] + cycle, b = FirstWaves[row, 2] + cycle;
            float more = 1f + 0.5f * (Mathf.Max(1, players) - 1);
            s = Mathf.CeilToInt(s * more); a = Mathf.CeilToInt(a * more);
            return (Mathf.Min(s, MaxSoldiers), Mathf.Min(a, MaxArchers), Mathf.Min(b, MaxBosses));
        }

        /// <summary>Where wave rivals come in: the far end of the pass, or the side of the sand away from the players.</summary>
        public static Vector3 WaveSpot(NetSession s, int k, int count, float awayAngle)
        {
            if (PassMap(s))
            {
                float z = count <= 1 ? 0f : Mathf.Lerp(-PassHalfZ + 1.2f, PassHalfZ - 1.2f, (k % 7) / 6f);
                return new Vector3(PassEast - 2.5f - (k / 7) * 1.6f, 0.05f, z);
            }
            float spread = count <= 1 ? 0f : Mathf.Lerp(-1.5f, 1.5f, k / (float)(count - 1));
            float r = 9.5f + (k % 2) * 1.5f;
            return new Vector3(Mathf.Cos(awayAngle + spread), 0f, Mathf.Sin(awayAngle + spread)) * r + Vector3.up * 0.05f;
        }

        /// <summary>The pass of the prologue with its back closed: rockfalls across it, the field between them.</summary>
        public static void BuildPass(Transform parent)
        {
            PassBuilder.Build(parent);
            var root = new GameObject("VersusRockfalls").transform;
            root.SetParent(parent, false);
            var rng = new System.Random(77);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            Material rock = PS2Materials.Get("pass_rock", PS2Textures.Sand, new Color(0.58f, 0.55f, 0.52f));
            Material rockDark = PS2Materials.Get("pass_rock_dark", PS2Textures.Sand, new Color(0.42f, 0.4f, 0.38f));
            float south = Prologue.CliffZ - 0.5f, north = Prologue.HalfWidth + 1.5f;
            foreach (float x in new[] { PassWest, PassEast })
            {
                for (float z = south; z < north; z += R(1.4f, 2.4f))
                {
                    float h = R(2.6f, 4.8f), w = R(2f, 3.4f);
                    PS2Spawn.Box(root, "Rockfall", new Vector3(w, h, R(1.8f, 2.8f)), new Vector3(x + R(-0.6f, 0.6f), h * 0.5f - 0.3f, z),
                        rng.NextDouble() < 0.5 ? rock : rockDark, Quaternion.Euler(R(-8f, 8f), R(0f, 360f), R(-8f, 8f)), 0.2f);
                }
                PS2Spawn.BoxCollider(root, new Vector3(x, 3f, (north + south) * 0.5f), new Vector3(1.6f, 6f, north - south));
            }
            // the long stretch towards the Persians: fallen boulders and Persian wreckage to fight round, off the road
            var cover = new System.Random(91);
            float C(float a, float b) => a + (float)cover.NextDouble() * (b - a);
            Material wood = PS2Materials.Get("wood", PS2Textures.Wood, Color.white);
            for (int k = 0; k < 9; k++)
            {
                float x = Mathf.Lerp(Prologue.WallX + 8f, PassEast - 5f, (k + C(0.1f, 0.9f)) / 9f);
                float z = (k % 2 == 0 ? 1f : -1f) * C(2.6f, PassHalfZ - 1.2f);
                float s = C(0.9f, 1.6f);
                if (k % 3 == 2)
                {
                    // a broken Persian cart on its side
                    var rot = Quaternion.Euler(0f, C(0f, 360f), 0f);
                    PS2Spawn.Box(root, "WreckBed", new Vector3(2.2f, 0.5f, 1.2f), new Vector3(x, 0.45f, z), wood, rot * Quaternion.Euler(0f, 0f, 70f));
                    PS2Spawn.Box(root, "WreckWheel", new Vector3(1f, 1f, 0.15f), new Vector3(x + 1.1f, 0.12f, z + 0.6f), wood, Quaternion.Euler(90f, C(0f, 90f), 0f));
                    PS2Spawn.BoxCollider(root, new Vector3(x, 0.8f, z), new Vector3(1.8f, 1.6f, 1.8f));
                    continue;
                }
                var yaw = C(0f, 360f);
                if (ModelProps.Spawn(root, "boulder_rock", new Vector3(x, -0.1f, z), s * 1.1f, yaw) == null)
                    PS2Spawn.Box(root, "Boulder", new Vector3(s * 1.3f, s, s * 1.1f), new Vector3(x, s * 0.45f, z), rock, Quaternion.Euler(0f, yaw, 0f));
                PS2Spawn.BoxCollider(root, new Vector3(x, 0.8f, z), new Vector3(s * 1.2f, 1.6f, s));
            }
            Debug.Log("[VERSUS] the pass, closed between x=" + PassWest + " and x=" + PassEast);
        }

        /// <summary>Where a player starts the round.</summary>
        public static Vector3 StartSpot(NetSession s, NetPlayer me)
        {
            bool pass = PassMap(s);
            if (me == null) return pass ? new Vector3(PassWest + 4f, 0.05f, 0f) : Vector3.up * 0.05f;
            if (s.ArenaCoop)
            {
                // together against the waves: side by side at the closed west end, the rivals come from the east
                int sl = s.SlotOf(me.Id), nn = s.Players.Count;
                if (pass) return new Vector3(PassWest + 4f, 0.05f, (sl - (nn - 1) * 0.5f) * 1.8f);
                return NetArena.SpawnFor(sl, nn, true);
            }
            if (s.Room.ByTeams && me.Team >= 0)
            {
                var mates = s.Players.FindAll(p => p.Team == me.Team);
                int i = Mathf.Max(0, mates.IndexOf(me)), n = mates.Count;
                float across = (i - (n - 1) * 0.5f) * 2.2f;
                if (pass) return new Vector3(me.Team == 0 ? PassWest + 4f : PassEast - 4f, 0.05f, Mathf.Clamp(across, -PassHalfZ + 1f, PassHalfZ - 1f));
                return new Vector3(me.Team == 0 ? -ArenaSide : ArenaSide, 0.05f, across);
            }
            int slot = s.SlotOf(me.Id), count = Mathf.Max(2, s.Players.Count);
            if (pass)
            {
                float t = slot / (float)(count - 1);
                return new Vector3(Mathf.Lerp(PassWest + 4f, PassEast - 4f, t), 0.05f, slot % 2 == 0 ? -3.5f : 3.5f);
            }
            return NetArena.SpawnFor(slot, count);
        }

        /// <summary>The way a player faces at the start: towards the other side (the pass), the centre (the arena).</summary>
        public static Quaternion StartFacing(NetSession s, Vector3 at)
        {
            Vector3 centre = PassMap(s) ? new Vector3((PassWest + PassEast) * 0.5f, 0f, 0f) : Vector3.zero;
            Vector3 d = centre - at; d.y = 0f;
            if (PassMap(s)) d = new Vector3(Mathf.Sign(d.x == 0f ? 1f : d.x), 0f, 0f);
            return Quaternion.LookRotation(d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward);
        }

        /// <summary>A match by kills: the place, among a few at random, farthest from the nearest foe.</summary>
        public static Vector3 RespawnSpot(NetSession s, Fighter me)
        {
            bool pass = PassMap(s);
            Vector3 best = me.transform.position; float bestD = -1f;
            for (int k = 0; k < 10; k++)
            {
                Vector3 c;
                if (pass)
                {
                    float x = Random.Range(PassWest + 2.5f, PassEast - 2.5f);
                    if (Mathf.Abs(x - Prologue.WallX) < 1.6f) continue; // not inside the Phocian wall
                    c = new Vector3(x, 0.05f, Random.Range(-PassHalfZ + 1.5f, PassHalfZ - 1.5f));
                }
                else
                {
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    c = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * ArenaRing + Vector3.up * 0.05f;
                }
                float near = 999f;
                foreach (var f in Fighter.All)
                    if (f != null && f != me && f.IsAlive && me.IsFoe(f)) near = Mathf.Min(near, (f.transform.position - c).magnitude);
                if (near > bestD) { bestD = near; best = c; }
            }
            return best;
        }
    }
}
