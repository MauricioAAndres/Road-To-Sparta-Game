using System.Collections.Generic;
using Gladiator.Audio;
using Gladiator.Core;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// What Thebes sounds like, by places that swell and fade as one comes and goes (all synthesized at the start, no files):
    /// a low hum over the city by day; the crowd's talk in the agora and the market; talk, cups and laughter at the taverns
    /// (more in the evening); water at the fountains; crickets by night. And sounds here and there, each where it happens:
    /// the barracks' orders, wooden swords clacking and shields struck while the soldiers train; the hammer on the anvil
    /// at the armourer's forge; the saw and the mallet at the carpenter's; children shouting at play in the squares; dogs
    /// barking, hens clucking, goats bleating; birds by day, an owl by night.
    /// </summary>
    public class ThebesAmbience : MonoBehaviour
    {
        const int R = SoundSynth.Rate;
        static System.Random rng = new System.Random(4242);
        static float U() => (float)rng.NextDouble();
        static float Rn(float a, float b) => a + (b - a) * U();

        // the beds (2D, their volume by place) and the water (3D, lent to the nearest fountains)
        AudioSource hum, crowd, tavern, crickets;
        readonly AudioSource[] water = new AudioSource[3];
        readonly AudioSource[] shots = new AudioSource[12];
        int shotNext;
        // the sounds here and there
        AudioClip[] orders, chant, clack, shield, hammer, bellows, saw, mallet, kids, bark, cluck, chirp, owl;
        AudioClip bleat;
        readonly List<Vector3> fountains = new List<Vector3>();
        float tBarracks, tForge, tCarp, tKids, tDog, tHen, tGoat, tBird, tOwl, tFar;
        int forgeBurst; float forgeGap;
        public static readonly SortedDictionary<string, int> Played = new SortedDictionary<string, int>();
        public static int WaterNear;
        public static float HumVol, CrowdVol, TavernVol, CricketVol;
        public static ThebesAmbience Instance { get; private set; }

        public static ThebesAmbience Attach(GameObject host)
        {
            var a = host.AddComponent<ThebesAmbience>();
            Instance = a;
            Played.Clear();
            float t0 = Time.realtimeSinceStartup;
            a.Make();
            Debug.Log($"[TEB] the city's sounds made in {(Time.realtimeSinceStartup - t0) * 1000f:0} ms; {a.fountains.Count} fountains");
            return a;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ------------------------------------------------------------------ the sounds
        static float[] Buf(float s) => SoundSynth.Buf(s);
        static float[] NoiseBuf(float s) { var d = Buf(s); for (int i = 0; i < d.Length; i++) d[i] = SoundSynth.Noise(); return d; }
        static void Mix(float[] dst, float[] src, float gain, float at)
        {
            int o = (int)(at * R);
            for (int i = 0; i < src.Length; i++) dst[(o + i) % dst.Length] += src[i] * gain; // (wrapped: the loops are seamless)
        }
        static float[] Shape(float[] d, float attack, float release)
        {
            float dur = d.Length / (float)R;
            for (int i = 0; i < d.Length; i++) { float t = i / (float)R; d[i] *= Mathf.Clamp01(t / attack) * Mathf.Clamp01((dur - t) / release); }
            return d;
        }
        static AudioClip Loop(string name, float[] d, float peak) => SoundSynth.Clip(name, d, peak);

        /// <summary>Talk: many voices, men's and women's, coming and going over a soft bed of murmur; cups and laughter if asked.</summary>
        static float[] Talk(float dur, int voices, float cups, float laughs, float bed)
        {
            var d = Buf(dur);
            var b = NoiseBuf(dur);
            SoundSynth.BandPass(b, t => 500f + 120f * Mathf.Sin(t * 0.8f), 0.8f);
            for (int i = 0; i < d.Length; i++) d[i] = b[i] * bed;
            for (int v = 0; v < voices; v++)
            {
                bool woman = U() < 0.4f;
                var vo = SoundSynth.Voice(Rn(0.5f, 1.6f), woman ? Rn(190f, 250f) : Rn(95f, 150f), 2 + rng.Next(5), woman ? 650f : 520f, woman ? 1700f : 1300f, 0.3f);
                Mix(d, vo, Rn(0.12f, 0.35f), Rn(0f, dur));
            }
            for (int c = 0; c < cups; c++)
            {
                var k = SoundSynth.Clang(0.25f, Rn(1700f, 2600f), 0.04f);
                Mix(d, k, Rn(0.04f, 0.1f), Rn(0f, dur));
            }
            for (int l = 0; l < laughs; l++)
            {
                var la = SoundSynth.Voice(Rn(0.6f, 1f), Rn(150f, 260f), 4 + rng.Next(3), 800f, 1600f, 0.15f);
                Mix(d, la, Rn(0.2f, 0.35f), Rn(0f, dur));
            }
            SoundSynth.LowPass(d, 2600f);
            return d;
        }

        static float[] Water(float dur)
        {
            var d = NoiseBuf(dur);
            SoundSynth.BandPass(d, t => 900f + 500f * Mathf.Sin(t * 3.1f) * Mathf.Sin(t * 1.3f), 0.7f);
            for (int i = 0; i < d.Length; i++) { float t = i / (float)R; d[i] *= 0.7f + 0.3f * Mathf.Sin(t * 7.3f) * Mathf.Sin(t * 2.9f); }
            // droplets: little rising blips
            for (int k = 0; k < dur * 14f; k++)
            {
                float at = Rn(0f, dur), f0 = Rn(700f, 1800f), len = Rn(0.03f, 0.07f);
                var bl = Buf(len); float ph = 0f;
                for (int i = 0; i < bl.Length; i++) { float t = i / (float)R; ph += 2f * Mathf.PI * f0 * (1f + t * 12f) / R; bl[i] = Mathf.Sin(ph) * Mathf.Exp(-t / (len * 0.35f)); }
                Mix(d, bl, Rn(0.1f, 0.35f), at);
            }
            return d;
        }

        static float[] Crickets(float dur)
        {
            var d = Buf(dur);
            for (int c = 0; c < 7; c++)
            {
                float f = Rn(3800f, 5200f), rate = Rn(1.2f, 2.6f), pulses = 2 + rng.Next(3), gain = Rn(0.15f, 0.5f), ph0 = Rn(0f, 1f);
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)R, cyc = (t * rate + ph0) % 1f;
                    float chirp = cyc < pulses * 0.05f ? Mathf.Sin(Mathf.PI * ((cyc / 0.05f) % 1f)) : 0f;
                    d[i] += Mathf.Sin(2f * Mathf.PI * f * t) * chirp * gain;
                }
            }
            var n = NoiseBuf(dur); SoundSynth.HighPass(n, 2000f);
            for (int i = 0; i < d.Length; i++) d[i] += n[i] * 0.02f;
            return d;
        }

        static float[] Hum(float dur)
        {
            var d = NoiseBuf(dur);
            SoundSynth.LowPass(d, 380f); SoundSynth.LowPass(d, 380f);
            SoundSynth.HighPass(d, 60f);
            for (int i = 0; i < d.Length; i++) { float t = i / (float)R; d[i] *= 0.8f + 0.2f * Mathf.Sin(t * 0.7f); }
            for (int v = 0; v < dur * 3f; v++) Mix(d, SoundSynth.Voice(Rn(0.5f, 1.2f), Rn(100f, 220f), 2 + rng.Next(3), 500f, 1200f, 0.3f), Rn(0.05f, 0.12f), Rn(0f, dur));
            SoundSynth.LowPass(d, 900f);
            return d;
        }

        static AudioClip Shot(string name, float[] d, float peak = 0.8f) => SoundSynth.Clip(name, d, peak);

        void Make()
        {
            // the beds
            hum = Bed("teb_hum", SoundSynth.Seamless(Hum(14f), 1.5f), 0.5f);
            crowd = Bed("teb_crowd", SoundSynth.Seamless(Talk(13f, 70, 0, 4, 0.25f), 1.5f), 0.7f);
            tavern = Bed("teb_tavern", SoundSynth.Seamless(Talk(12f, 45, 26, 9, 0.2f), 1.5f), 0.7f);
            crickets = Bed("teb_crickets", SoundSynth.Seamless(Crickets(9f), 1f), 0.5f);
            var wc = SoundSynth.Clip("teb_water", SoundSynth.Seamless(Water(6f), 0.8f), 0.6f);
            for (int i = 0; i < water.Length; i++)
            {
                var s = Source("water" + i, true, 1f, 2f, 24f);
                s.clip = wc; s.volume = 0f; water[i] = s;
            }
            for (int i = 0; i < shots.Length; i++) shots[i] = Source("shot" + i, false, 1f, 4f, 70f);

            // the barracks: orders shouted, a chant of the drill, wooden blades, shields
            orders = new AudioClip[4];
            for (int i = 0; i < 4; i++) orders[i] = Shot("teb_order" + i, Shape(SoundSynth.Voice(Rn(0.45f, 0.9f), Rn(115f, 150f), 2 + i % 3, 760f, 1250f, 0.25f), 0.01f, 0.1f), 0.9f);
            chant = new AudioClip[2];
            for (int i = 0; i < 2; i++)
            {
                var d = Buf(0.6f);
                for (int v = 0; v < 14; v++) Mix(d, SoundSynth.Voice(Rn(0.28f, 0.36f), Rn(105f, 160f), 1, 720f, 1200f, 0.1f), 0.2f, Rn(0f, 0.05f));
                chant[i] = Shot("teb_chant" + i, d, 0.9f);
            }
            clack = new AudioClip[3];
            for (int i = 0; i < 3; i++)
            {
                var d = SoundSynth.Thump(0.14f, Rn(900f, 1300f), Rn(600f, 800f), 0.03f, 3500f, 0.9f);
                SoundSynth.HighPass(d, 300f);
                if (i == 2) { var d2 = SoundSynth.Thump(0.14f, 1100f, 700f, 0.03f, 3500f, 0.8f); SoundSynth.HighPass(d2, 300f); var dd = Buf(0.35f); Mix(dd, d, 1f, 0f); Mix(dd, d2, 0.8f, 0.18f); d = dd; }
                clack[i] = Shot("teb_clack" + i, d, 0.85f);
            }
            shield = new AudioClip[2];
            for (int i = 0; i < 2; i++) shield[i] = Shot("teb_shield" + i, SoundSynth.Thump(0.35f, Rn(220f, 260f), 90f, 0.1f, 1200f, 0.7f), 0.9f);

            // the forge: the hammer on hot iron, ringing on the anvil; the bellows breathing
            hammer = new AudioClip[3];
            for (int i = 0; i < 3; i++)
            {
                var d = SoundSynth.Clang(0.8f, Rn(1150f, 1450f), Rn(0.12f, 0.25f));
                Mix(d, SoundSynth.Thump(0.1f, 400f, 200f, 0.03f, 2500f, 0.5f), 0.5f, 0f);
                hammer[i] = Shot("teb_hammer" + i, d, 0.8f);
            }
            bellows = new[] { Shot("teb_bellows", SoundSynth.Whoosh(1.1f, 150f, 600f, 0.8f), 0.6f) };

            // the carpenter: the saw (strokes to and fro), the mallet on wood
            saw = new AudioClip[2];
            for (int i = 0; i < 2; i++)
            {
                float stroke = Rn(0.38f, 0.48f); int n = 6 + i * 2;
                var d = Buf(stroke * n + 0.2f);
                for (int s = 0; s < n; s++)
                {
                    var st = NoiseBuf(stroke);
                    float fc = s % 2 == 0 ? 2600f : 2100f;
                    SoundSynth.BandPass(st, t => fc + 600f * Mathf.Sin(t * 60f), 2.2f);
                    for (int j = 0; j < st.Length; j++) { float u = j / (float)st.Length; st[j] *= Mathf.Sin(Mathf.PI * u) * (0.8f + 0.2f * Mathf.Sin(j * 0.03f)); }
                    Mix(d, st, 1f, s * stroke);
                }
                saw[i] = Shot("teb_saw" + i, d, 0.7f);
            }
            mallet = new AudioClip[2];
            for (int i = 0; i < 2; i++) mallet[i] = Shot("teb_mallet" + i, SoundSynth.Thump(0.18f, Rn(420f, 520f), 230f, 0.05f, 2200f, 0.6f), 0.85f);

            // children at play: high quick shouts and laughter
            kids = new AudioClip[5];
            for (int i = 0; i < 5; i++) kids[i] = Shot("teb_kid" + i, Shape(SoundSynth.Voice(Rn(0.35f, 0.9f), Rn(290f, 380f), 2 + rng.Next(4), 950f, 2300f, 0.45f), 0.01f, 0.08f), 0.8f);

            // dogs: barks of one to three
            bark = new AudioClip[3];
            for (int i = 0; i < 3; i++)
            {
                int n = 1 + i; var d = Buf(n * 0.32f + 0.2f);
                for (int b = 0; b < n; b++)
                {
                    var one = Buf(0.17f); float ph = 0f, p0 = Rn(330f, 420f);
                    for (int j = 0; j < one.Length; j++)
                    {
                        float t = j / (float)R, f = p0 * (1.25f - t * 2.2f);
                        ph += 2f * Mathf.PI * f / R;
                        float saw = (ph / Mathf.PI) % 2f - 1f;
                        one[j] = (saw * 0.7f + SoundSynth.Noise() * 0.5f) * Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-t / 0.06f);
                    }
                    SoundSynth.BandPass(one, t => 900f, 1.4f);
                    Mix(d, one, 1f, b * Rn(0.26f, 0.34f));
                }
                bark[i] = Shot("teb_bark" + i, d, 0.85f);
            }
            // hens: "bok bok bok... bogaak"
            cluck = new AudioClip[3];
            for (int i = 0; i < 3; i++)
            {
                int n = 2 + i; var d = Buf(n * 0.22f + 0.5f);
                for (int b = 0; b < n; b++) Mix(d, Shape(SoundSynth.Voice(0.08f, Rn(420f, 520f), 1, 1100f, 2600f, 0.1f), 0.005f, 0.03f), 0.9f, b * Rn(0.17f, 0.24f));
                if (i == 2) Mix(d, Shape(SoundSynth.Voice(0.38f, 560f, 2, 1200f, 2700f, 0.3f), 0.01f, 0.1f), 0.9f, n * 0.22f);
                cluck[i] = Shot("teb_cluck" + i, d, 0.7f);
            }
            bleat = AudioManager.ClipOf("sheep");
            // birds: little songs of quick whistled notes
            chirp = new AudioClip[5];
            for (int i = 0; i < 5; i++)
            {
                int n = 3 + rng.Next(6); var d = Buf(n * 0.13f + 0.2f);
                float baseF = Rn(2600f, 4800f);
                for (int b = 0; b < n; b++)
                {
                    float len = Rn(0.04f, 0.1f), f0 = baseF * Rn(0.85f, 1.2f), f1 = f0 * Rn(0.7f, 1.4f);
                    var one = Buf(len); float ph = 0f;
                    for (int j = 0; j < one.Length; j++) { float u = j / (float)one.Length; ph += 2f * Mathf.PI * Mathf.Lerp(f0, f1, u) / R; one[j] = Mathf.Sin(ph) * Mathf.Sin(Mathf.PI * u); }
                    Mix(d, one, 1f, b * Rn(0.09f, 0.15f));
                }
                chirp[i] = Shot("teb_bird" + i, d, 0.5f);
            }
            // the owl: hoo... hoo-hoo
            {
                var d = Buf(1.6f);
                foreach (var (at, len) in new[] { (0f, 0.45f), (0.75f, 0.2f), (1.0f, 0.4f) })
                {
                    var one = Buf(len); float ph = 0f;
                    for (int j = 0; j < one.Length; j++) { float u = j / (float)one.Length; ph += 2f * Mathf.PI * (390f - 30f * u) / R; one[j] = Mathf.Sin(ph) * Mathf.Sin(Mathf.PI * u); }
                    Mix(d, one, 1f, at);
                }
                owl = new[] { Shot("teb_owl", d, 0.5f) };
            }
            // the fountains of the map (and the agora's fountain house)
            if (ThebesMapFile.Props != null)
                foreach (var p in ThebesMapFile.Props)
                    if (p.kind != null && p.kind.StartsWith("fountain")) fountains.Add(ThebesGen.At(p.x, p.y, 0.8f));
            foreach (var id in new[] { "krene", "baths_pool", "baths_basin" }) if (ThebesCity.Marks.TryGetValue(id, out var kr)) fountains.Add(kr + Vector3.up * 0.5f);
        }

        AudioSource Bed(string name, float[] d, float peak)
        {
            var s = Source(name, true, 0f, 1f, 10f);
            s.clip = SoundSynth.Clip(name, d, peak);
            s.volume = 0f;
            s.time = Random.Range(0f, s.clip.length * 0.9f);
            s.Play();
            return s;
        }

        AudioSource Source(string name, bool loop, float blend, float min, float max)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop; s.spatialBlend = blend; s.dopplerLevel = 0f;
            s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = min; s.maxDistance = max;
            return s;
        }

        void Play(string what, AudioClip[] set, Vector3 at, float vol, float pitch = 1f)
        {
            if (set == null || set.Length == 0) return;
            Play(what, set[rng.Next(set.Length)], at, vol, pitch);
        }

        void Play(string what, AudioClip c, Vector3 at, float vol, float pitch = 1f)
        {
            if (c == null) return;
            var s = shots[shotNext]; shotNext = (shotNext + 1) % shots.Length;
            s.transform.position = at;
            s.clip = c; s.pitch = pitch * Rn(0.94f, 1.06f);
            s.volume = Mathf.Clamp01(vol * GameSettings.SfxVolume);
            s.Play();
            Played[what] = Played.TryGetValue(what, out int n) ? n + 1 : 1;
        }

        // ------------------------------------------------------------------ the places
        /// <summary>1 inside a lot, down to 0 at <paramref name="fade"/> metres out of it.</summary>
        static float In(string lot, float X, float Y, float fade)
        {
            var l = ThebesGen.LotOf(lot);
            return l == null ? 0f : InRect(l.C.x, l.C.y, l.Half.x, l.Half.y, X, Y, fade);
        }
        static float InRect(float cx, float cy, float hx, float hy, float X, float Y, float fade)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(X - cx) - hx), dy = Mathf.Max(0f, Mathf.Abs(Y - cy) - hy);
            return Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / fade);
        }
        static float Window(float h, float a, float b, float ramp) => Mathf.Clamp01(Mathf.Min((h - a) / ramp, (b - h) / ramp));
        static Vector3 PlanAt(float X, float Y, float up) => ThebesGen.At(X, Y, up);

        void Update()
        {
            var cam = Camera.main; if (cam == null) return;
            Vector3 eye = cam.transform.position;
            float X = ThebesGen.PX(eye.x), Y = ThebesGen.PY(eye.z), h = Thebes.Hour, dt = Time.deltaTime;
            float depth = ThebesGen.CityDepth(X, Y), city = Mathf.Clamp01((depth + 40f) / 60f);
            float day = Window(h, 6f, 20f, 1.2f), busy = Window(h, 7.5f, 19f, 1f), night = 1f - Window(h, 5.5f, 20.5f, 1f);
            float sfx = GameSettings.SfxVolume;

            // the beds: their volumes by place and hour, smoothed
            float market = Mathf.Max(In("agora", X, Y, 45f), In("market", X, Y, 40f));
            float inns = Mathf.Max(Mathf.Max(In("tavern", X, Y, 22f), In("inn_parra", X, Y, 20f)), Mathf.Max(In("inn_tuerto", X, Y, 18f), InRect(ThebesCity.LechuzaX, ThebesCity.LechuzaY, 8f, 8f, X, Y, 20f)));
            float innHours = Mathf.Max(Window(h, 11f, 25f, 1.5f), h < 1.5f ? 1f - h / 1.5f : 0f);
            HumVol = city * day * 0.16f * (1f - market * 0.6f);
            CrowdVol = market * busy * 0.55f;
            TavernVol = inns * innHours * (0.35f + 0.25f * night);
            CricketVol = night * (0.24f - 0.08f * city) * (1f - inns * 0.6f);
            Fade(hum, HumVol * sfx, dt); Fade(crowd, CrowdVol * sfx, dt); Fade(tavern, TavernVol * sfx, dt); Fade(crickets, CricketVol * sfx, dt);

            // the water: lent to the nearest fountains
            {
                var near = new List<(Vector3 p, float d)>();
                foreach (var f in fountains) { float d = (f - eye).sqrMagnitude; if (d < 40f * 40f) near.Add((f, d)); }
                near.Sort((a, b) => a.d.CompareTo(b.d));
                WaterNear = near.Count;
                for (int i = 0; i < water.Length; i++)
                {
                    var s = water[i];
                    if (i < near.Count)
                    {
                        if (!s.isPlaying || (s.transform.position - near[i].p).sqrMagnitude > 1f) { s.transform.position = near[i].p; if (!s.isPlaying) { s.time = Random.Range(0f, s.clip.length); s.Play(); } }
                        s.volume = Mathf.MoveTowards(s.volume, 0.55f * sfx, dt);
                    }
                    else { s.volume = Mathf.MoveTowards(s.volume, 0f, dt); if (s.volume <= 0f && s.isPlaying) s.Stop(); }
                }
            }

            // the barracks: while the soldiers train
            float bk = In("barracks", X, Y, 70f);
            if (bk > 0f && Window(h, 7f, 19.5f, 0.3f) > 0f && (tBarracks -= dt) <= 0f)
            {
                var l = ThebesGen.LotOf("barracks");
                Vector3 at = PlanAt(l.C.x + Rn(-40f, 50f), l.C.y + Rn(-25f, 25f), 1.6f);
                float r = U();
                if (r < 0.45f) Play("clack", clack, at, 0.7f);
                else if (r < 0.62f) Play("shield", shield, at, 0.75f);
                else if (r < 0.85f) Play("order", orders, at, 0.95f, Rn(0.95f, 1.05f));
                else Play("chant", chant, PlanAt(l.C.x + Rn(-5f, 30f), l.C.y + Rn(-15f, 15f), 1.6f), 0.95f);
                tBarracks = Rn(0.35f, 1.6f);
            }
            // the forge: bursts of strokes, a pause, the bellows now and then
            var al = ThebesGen.LotOf("armorer"); Vector3 forge = PlanAt(al.C.x, al.C.y, 1.2f);
            if ((forge - eye).sqrMagnitude < 75f * 75f && Window(h, 7f, 18.5f, 0.3f) > 0f && (tForge -= dt) <= 0f)
            {
                if (forgeBurst <= 0) { forgeBurst = 3 + rng.Next(7); forgeGap = Rn(0.42f, 0.6f); if (U() < 0.3f) Play("bellows", bellows, forge, 0.6f); }
                Play("hammer", hammer, forge, 0.8f, Rn(0.97f, 1.03f));
                forgeBurst--;
                tForge = forgeBurst > 0 ? forgeGap * Rn(0.92f, 1.08f) : Rn(2f, 6f);
            }
            // the carpenter: the saw, or the mallet a few times
            var cl = ThebesGen.LotOf("carpenter");
            Vector3 carp = PlanAt(cl.C.x, cl.C.y, 1f);
            if ((carp - eye).sqrMagnitude < 75f * 75f && Window(h, 7f, 18.5f, 0.3f) > 0f && (tCarp -= dt) <= 0f)
            {
                if (U() < 0.55f) { Play("saw", saw, carp + new Vector3(Rn(-6f, 6f), 0f, Rn(-6f, 6f)), 0.6f); tCarp = Rn(4f, 8f); }
                else { Play("mallet", mallet, carp + new Vector3(Rn(-6f, 6f), 0f, Rn(-6f, 6f)), 0.75f); tCarp = Rn(0.35f, 2.5f); }
            }
            // children at play in the nearest square
            if (day > 0f && Window(h, 8.5f, 18.5f, 0.5f) > 0f && (tKids -= dt) <= 0f)
            {
                tKids = Rn(2.5f, 7f);
                ThebesCity.Square best = null; float bd = 60f * 60f;
                foreach (var sq in ThebesCity.Plazas) { float d = (sq.At - eye).sqrMagnitude; if (d < bd) { bd = d; best = sq; } }
                if (best != null) Play("kids", kids, best.At + new Vector3(Rn(-8f, 8f), 1.2f, Rn(-8f, 8f)), 0.55f);
            }
            // dogs: one near barks; by night, a far one now and then
            if ((tDog -= dt) <= 0f)
            {
                tDog = Rn(7f, 20f);
                Vector3? dog = Nearest(ThebesCity.DogSpots, eye, 55f);
                if (dog.HasValue) Play("bark", bark, dog.Value + Vector3.up * 0.5f, 0.6f, Rn(0.85f, 1.15f));
                else if (night > 0.5f && city > 0.5f) Play("bark", bark, eye + Quaternion.Euler(0f, Rn(0f, 360f), 0f) * Vector3.forward * 45f, 0.5f, Rn(0.8f, 1.1f));
            }
            // hens and goats near by day
            if (day > 0f && (tHen -= dt) <= 0f)
            {
                tHen = Rn(2.5f, 7f);
                Vector3 best = Vector3.zero; float bd = 30f * 30f; bool any = false;
                foreach (var f in ThebesCity.Flocks) { float d = (f.home - eye).sqrMagnitude; if (d < bd) { bd = d; best = f.home; any = true; } }
                if (any) Play("cluck", cluck, best + Vector3.up * 0.3f, 0.5f, Rn(0.9f, 1.15f));
            }
            if (day > 0f && (tGoat -= dt) <= 0f)
            {
                tGoat = Rn(8f, 20f);
                Vector3? g = Nearest(ThebesCity.GoatSpots, eye, 35f);
                if (g.HasValue) Play("bleat", bleat, g.Value + Vector3.up * 0.5f, 0.45f, Rn(1.15f, 1.35f));
            }
            // birds by day (more out of the crowded middle), the owl by night
            if (day > 0.3f && (tBird -= dt) <= 0f)
            {
                tBird = Rn(1.8f, 6f) * (1f + market * 2f);
                Play("bird", chirp, eye + Quaternion.Euler(0f, Rn(0f, 360f), 0f) * Vector3.forward * Rn(8f, 25f) + Vector3.up * Rn(4f, 10f), 0.35f, Rn(0.9f, 1.15f));
            }
            if (night > 0.7f && (tOwl -= dt) <= 0f)
            {
                tOwl = Rn(25f, 60f);
                Play("owl", owl, eye + Quaternion.Euler(0f, Rn(0f, 360f), 0f) * Vector3.forward * Rn(25f, 45f) + Vector3.up * 8f, 0.45f);
            }
        }

        static void Fade(AudioSource s, float target, float dt) => s.volume = Mathf.MoveTowards(s.volume, target, dt * 0.35f);

        static Vector3? Nearest(List<Vector3> l, Vector3 eye, float r)
        {
            Vector3? best = null; float bd = r * r;
            foreach (var p in l) { float d = (p - eye).sqrMagnitude; if (d < bd) { bd = d; best = p; } }
            return best;
        }

        /// <summary>For the tests: every sound made, written out as WAV files to listen to.</summary>
        public void SaveAll(string dir)
        {
            System.IO.Directory.CreateDirectory(dir);
            var all = new List<AudioClip> { hum.clip, crowd.clip, tavern.clip, crickets.clip, water[0].clip };
            foreach (var set in new[] { orders, chant, clack, shield, hammer, bellows, saw, mallet, kids, bark, cluck, chirp, owl }) all.AddRange(set);
            foreach (var c in all) if (c != null) SoundSynth.SaveWav(c, System.IO.Path.Combine(dir, c.name + ".wav"));
        }
    }
}
