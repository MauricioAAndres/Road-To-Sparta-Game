using System.Diagnostics;
using Unity.Profiling;
using UnityEngine.LowLevel;

namespace Gladiator.Core
{
    /// <summary>
    /// Tiny CPU timer for the tests: how many milliseconds a frame spends in each big system (the AI, the posing of the
    /// bodies, the fighters, the prologue's director), and in each phase of Unity's player loop (physics, Update,
    /// LateUpdate, rendering). Off unless a test turns it on; then each Begin/End pair costs a couple of Stopwatch reads.
    /// </summary>
    public static class FramePerf
    {
        public enum Slot { EnemyAI, Poser, Fighter, Director, Phalanx, Fixed, Update, PreLate, PostLate, PClips, PHead, PProps, PReset, FMove, FHits, Count }
        public static bool On;
        static readonly Stopwatch clock = Stopwatch.StartNew();
        static readonly long[] total = new long[(int)Slot.Count];
        static readonly long[] phaseStart = new long[(int)Slot.Count];

        public static long Begin() => On ? clock.ElapsedTicks : 0L;
        public static void End(Slot s, long t0) { if (On) total[(int)s] += clock.ElapsedTicks - t0; }

        public static void Reset() { for (int i = 0; i < total.Length; i++) total[i] = 0; }
        /// <summary>Milliseconds spent in <paramref name="s"/> since the last reset.</summary>
        public static double Ms(Slot s) => total[(int)s] * 1000.0 / Stopwatch.Frequency;

        // ---- render counters (available in release players)
        static ProfilerRecorder batches, setPass, tris, gcAlloc;
        public static long Batches => batches.Valid ? batches.LastValue : -1;
        public static long SetPass => setPass.Valid ? setPass.LastValue : -1;
        public static long Tris => tris.Valid ? tris.LastValue : -1;
        public static long GcBytes => gcAlloc.Valid ? gcAlloc.LastValue : -1;

        static bool hooked;
        /// <summary>Wraps the big player-loop phases with timers and starts the render counters. Test-only.</summary>
        public static void HookPlayerLoop()
        {
            if (hooked) return;
            hooked = true;
            batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            var loop = PlayerLoop.GetCurrentPlayerLoop();
            for (int i = 0; i < loop.subSystemList.Length; i++)
            {
                var sys = loop.subSystemList[i];
                int s = sys.type == typeof(UnityEngine.PlayerLoop.FixedUpdate) ? (int)Slot.Fixed
                    : sys.type == typeof(UnityEngine.PlayerLoop.Update) ? (int)Slot.Update
                    : sys.type == typeof(UnityEngine.PlayerLoop.PreLateUpdate) ? (int)Slot.PreLate
                    : sys.type == typeof(UnityEngine.PlayerLoop.PostLateUpdate) ? (int)Slot.PostLate
                    : -1;
                if (s < 0 || sys.subSystemList == null) continue;
                var list = new System.Collections.Generic.List<PlayerLoopSystem>(sys.subSystemList);
                list.Insert(0, new PlayerLoopSystem { type = typeof(FramePerf), updateDelegate = () => { if (On) phaseStart[s] = clock.ElapsedTicks; } });
                list.Add(new PlayerLoopSystem { type = typeof(FramePerf), updateDelegate = () => { if (On) total[s] += clock.ElapsedTicks - phaseStart[s]; } });
                sys.subSystemList = list.ToArray();
                loop.subSystemList[i] = sys;
            }
            PlayerLoop.SetPlayerLoop(loop);
        }
    }
}
