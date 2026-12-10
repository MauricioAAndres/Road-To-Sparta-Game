using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.PS2Style;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gladiator.Audio
{
    /// <summary>
    /// Plays every sound of the game from the combat/movement events (no scene wiring needed):
    /// swings, hits, blocks, guard breaks, kicks, steps, jumps, landings, rolls, climbs, stun, deaths, pickups;
    /// the arena crowd (murmur loop + cheers) and horns; one music loop per scene with a crossfade.
    /// Volumes come from GameSettings (master = AudioListener, music, effects). The listener follows the game
    /// camera. While the pause menu is open the effects pause; music and menu clicks keep playing.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }
        /// <summary>How many times each sound played (for the autotest).</summary>
        public static readonly SortedDictionary<string, int> Counts = new SortedDictionary<string, int>();

        readonly Dictionary<string, AudioClip[]> sfx = new Dictionary<string, AudioClip[]>();
        readonly Dictionary<MusicSynth.Piece, AudioClip> music = new Dictionary<MusicSynth.Piece, AudioClip>();
        AudioSource[] pool;
        int poolNext;
        AudioSource musicA, musicB, ambience, ui;
        float musicFade = 1f, musicTarget = 0.5f;
        bool musicOnA = true;
        AudioListener listener;
        Transform listenerT;

        // per-scene state
        bool inArena;
        Arena.ArenaManager arenaManager;
        bool endPlayed, startHornPlayed;
        float sceneTime, nextCheer;
        readonly Dictionary<Fighter, (Vector3 pos, float dist)> steps = new Dictionary<Fighter, (Vector3, float)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("AudioManager");
            DontDestroyOnLoad(go);
            go.AddComponent<AudioManager>();
        }

        void Awake()
        {
            Instance = this;
            listener = new GameObject("Listener").AddComponent<AudioListener>();
            listener.transform.SetParent(transform, false);
            listenerT = listener.transform;

            pool = new AudioSource[20];
            for (int i = 0; i < pool.Length; i++)
            {
                var s = new GameObject("Sfx" + i).AddComponent<AudioSource>();
                s.transform.SetParent(transform, false);
                s.playOnAwake = false;
                s.spatialBlend = 0.7f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 5f;
                s.maxDistance = 45f;
                s.dopplerLevel = 0f;
                pool[i] = s;
            }
            AudioSource Flat(string n, bool loop)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = loop;
                s.spatialBlend = 0f;
                s.ignoreListenerPause = n != "ambience";
                return s;
            }
            musicA = Flat("musicA", true);
            musicB = Flat("musicB", true);
            ambience = Flat("ambience", true);
            ui = Flat("ui", false);

            float t0 = Time.realtimeSinceStartup;
            Register("swing_light", SoundSynth.SwingLight());
            Register("swing_heavy", SoundSynth.SwingHeavy());
            Register("swing_fist", SoundSynth.SwingFist());
            Register("swing_kick", SoundSynth.SwingKick());
            Register("whiff", SoundSynth.Whiff());
            Register("hit", SoundSynth.HitFlesh(0), SoundSynth.HitFlesh(1), SoundSynth.HitFlesh(2));
            Register("hit_heavy", SoundSynth.HitHeavy());
            Register("kick_hit", SoundSynth.KickHit());
            Register("block", SoundSynth.Block(0), SoundSynth.Block(1), SoundSynth.Block(2));
            Register("guard_break", SoundSynth.GuardBreak());
            Register("step", SoundSynth.Step(0), SoundSynth.Step(1), SoundSynth.Step(2), SoundSynth.Step(3));
            Register("step_soft", SoundSynth.SoftStep(0), SoundSynth.SoftStep(1), SoundSynth.SoftStep(2), SoundSynth.SoftStep(3));
            Register("hoof", SoundSynth.Hoof(0), SoundSynth.Hoof(1), SoundSynth.Hoof(2), SoundSynth.Hoof(3));
            // our own ambiences: the recorded wind and fire loops had crickets chirping all the time
            Register("amb_wind", SoundSynth.WindLoop());
            Register("amb_fire", SoundSynth.FireLoop());
            Register("jump", SoundSynth.Jump());
            Register("land", SoundSynth.Land(false));
            Register("land_hard", SoundSynth.Land(true));
            Register("roll", SoundSynth.Roll());
            Register("climb", SoundSynth.Climb());
            Register("stun", SoundSynth.Stun());
            Register("death", SoundSynth.Death());
            Register("pickup", SoundSynth.Pickup());
            Register("ui_move", SoundSynth.UiMove());
            Register("ui_select", SoundSynth.UiTwoTone("ui_select", 660f, 990f));
            Register("ui_back", SoundSynth.UiTwoTone("ui_back", 990f, 620f));
            Register("crowd_loop", SoundSynth.CrowdLoop());
            Register("cheer", SoundSynth.Cheer(3.2f, "cheer"));
            Register("cheer_small", SoundSynth.Cheer(1.6f, "cheer_small"));
            Register("horn_start", SoundSynth.HornStart());
            Register("horn_win", SoundSynth.HornVictory());
            Register("horn_lose", SoundSynth.HornDefeat());
            Register("murmur", SoundSynth.Murmur(0), SoundSynth.Murmur(1), SoundSynth.Murmur(2));
            Register("complain", SoundSynth.Complain());
            Register("taunt_shout", SoundSynth.TauntShout());
            Register("power_ready", SoundSynth.PowerReady());
            Register("drip", SoundSynth.Drip(0), SoundSynth.Drip(1), SoundSynth.Drip(2));
            Debug.Log($"[AUDIO] {sfx.Count} sounds synthesized in {(Time.realtimeSinceStartup - t0) * 1000f:0} ms");
            LoadRecorded();

            Fighter.AnyAttackSwing += OnSwing;
            Fighter.AnyHitResolved += OnHit;
            Fighter.AnyAttackEvaded += OnEvaded;
            Fighter.AnyMove += OnMove;
            Fighter.AnyWeaponChanged += OnWeapon;
            Fighter.AnyDied += OnDied;
            SceneManager.activeSceneChanged += (a, b) => OnScene(b);
            GameSettings.Changed += ApplyVolumes;
            OnScene(SceneManager.GetActiveScene());
        }

        void OnDestroy()
        {
            Fighter.AnyAttackSwing -= OnSwing;
            Fighter.AnyHitResolved -= OnHit;
            Fighter.AnyAttackEvaded -= OnEvaded;
            Fighter.AnyMove -= OnMove;
            Fighter.AnyWeaponChanged -= OnWeapon;
            Fighter.AnyDied -= OnDied;
            GameSettings.Changed -= ApplyVolumes;
        }

        void Register(string key, params AudioClip[] clips) => sfx[key] = clips;

        /// <summary>How many sounds come from recordings (Resources/Audio/Sfx) instead of the synthesizer.</summary>
        public static int Recorded { get; private set; }
        /// <summary>Everyone's steps: off (they rang like iron pipes knocked together); only the player's feet are heard, soft.</summary>
        public static bool FeetHeard = false;

        /// <summary>The recorded sounds (Resources/Audio/Sfx/&lt;key&gt;_NN): each key's takes replace the synthesized
        /// ones (hits, blocks, swings, horns...) or add new sounds (wolves, sheep, the gate, the arrows, the ambiences).</summary>
        void LoadRecorded()
        {
            var byKey = new Dictionary<string, List<AudioClip>>();
            foreach (var c in Resources.LoadAll<AudioClip>("Audio/Sfx"))
            {
                string n = c.name;
                int u = n.LastIndexOf('_');
                string key = u > 0 && int.TryParse(n.Substring(u + 1), out _) ? n.Substring(0, u) : n;
                if (!byKey.TryGetValue(key, out var l)) byKey[key] = l = new List<AudioClip>();
                l.Add(c);
            }
            foreach (var kv in byKey) sfx[kv.Key] = kv.Value.ToArray();
            Recorded = byKey.Count;
            Debug.Log($"[AUDIO] {byKey.Count} recorded sounds: {string.Join(", ", byKey.Keys)}");
        }

        /// <summary>A recorded or synthesized sound by name, flat (2D: the arrows' volley, a horn over the whole field).</summary>
        public static void Flat2D(string key, float volume = 1f)
        {
            if (Instance != null) Instance.Play2D(key, volume);
        }

        /// <summary>Is there a sound by this name (for the tests).</summary>
        public static bool Has(string key) => Instance != null && Instance.sfx.ContainsKey(key);
        /// <summary>The first take of a sound (for the tests).</summary>
        public static AudioClip ClipOf(string key) => Instance != null && Instance.sfx.TryGetValue(key, out var c) && c.Length > 0 ? c[0] : null;

        /// <summary>Peak and RMS of every synthesized sound (autotest sanity check: nothing silent or clipping).</summary>
        public string LevelReport()
        {
            var parts = new List<string>();
            foreach (var kv in sfx)
            {
                var c = kv.Value[0];
                var data = new float[c.samples];
                c.GetData(data, 0);
                float peak = 0f, sum = 0f;
                foreach (var v in data) { peak = Mathf.Max(peak, Mathf.Abs(v)); sum += v * v; }
                parts.Add($"{kv.Key}:{c.length:0.00}s/pk{peak:0.00}/rms{Mathf.Sqrt(sum / data.Length):0.000}");
            }
            foreach (var kv in music) parts.Add($"music_{kv.Key}:{kv.Value.length:0.0}s");
            return string.Join(" ", parts);
        }

        // ------------------------------------------------------------------ playback
        static void Count(string key) => Counts[key] = Counts.TryGetValue(key, out int c) ? c + 1 : 1;

        public void Play(string key, Vector3 pos, float volume = 1f, float pitchVar = 0.06f, float pitch = 1f)
        {
            if (!sfx.TryGetValue(key, out var clips) || clips.Length == 0) return;
            var s = pool[poolNext];
            poolNext = (poolNext + 1) % pool.Length;
            s.transform.position = pos;
            s.clip = clips[Random.Range(0, clips.Length)];
            s.pitch = pitch * (1f + Random.Range(-pitchVar, pitchVar));
            s.volume = Mathf.Clamp01(volume * GameSettings.SfxVolume);
            s.Play();
            Count(key);
        }

        /// <summary>A 3D one-shot by name at a position (training partners' murmurs and complaints).</summary>
        public static void At3D(string key, Vector3 pos, float volume = 1f)
        {
            if (Instance != null) Instance.Play(key, pos, volume, 0.08f);
        }

        /// <summary>Menu clicks (2D, keep playing while paused): "ui_move", "ui_select", "ui_back".</summary>
        public static void UI(string key)
        {
            if (Instance == null || !Instance.sfx.TryGetValue(key, out var clips)) return;
            Instance.ui.PlayOneShot(clips[0], 0.8f * GameSettings.SfxVolume);
            Count(key);
        }

        void Play2D(string key, float volume)
        {
            if (!sfx.TryGetValue(key, out var clips)) return;
            ui.PlayOneShot(clips[Random.Range(0, clips.Length)], volume * GameSettings.SfxVolume);
            Count(key);
        }

        static Vector3 At(Fighter f) => f.transform.position + Vector3.up;

        // ------------------------------------------------------------------ events
        void OnSwing(Fighter f, AttackType type)
        {
            string k = type == AttackType.Kick ? "swing_kick" : f.CurrentWeapon == null ? "swing_fist"
                     : type == AttackType.Heavy ? "swing_heavy" : "swing_light";
            Play(k, At(f), 0.75f, 0.08f);
        }

        void OnHit(HitResult r)
        {
            Vector3 p = r.Point;
            switch (r.Outcome)
            {
                case HitOutcome.Hit:
                    if (r.Type == AttackType.Kick) Play("kick_hit", p, 1f);
                    else if (r.Type == AttackType.Heavy) Play("hit_heavy", p, 1f);
                    else Play("hit", p, 0.9f, 0.1f);
                    if (inArena && (r.Type != AttackType.Light) && Random.value < 0.45f) Cheer(false);
                    break;
                case HitOutcome.Blocked:
                    Play("block", p, 0.85f, 0.08f);
                    break;
                case HitOutcome.GuardBreak:
                    Play("guard_break", p, 1f, 0.05f);
                    if (inArena) Cheer(false);
                    break;
            }
            if (r.Disarmed) { Play("pickup", p, 0.8f, 0.1f, 0.8f); if (inArena && r.Power) Cheer(true); }
            if (r.Outcome == HitOutcome.Hit && r.ArmorAbsorbed >= 0.25f) Play("block", p, 0.45f, 0.1f, 0.75f); // the blow rings on armour
        }

        void OnEvaded(Fighter attacker, Fighter target) => Play("whiff", At(target), 0.6f, 0.1f);

        void OnMove(Fighter f, string what)
        {
            if (f != null && f.Spectator) return; // the stands: the crowd loop covers them
            switch (what)
            {
                case "jump": case "dodge_back": Play("jump", At(f), 0.7f); break;
                case "land": Play("land", f.transform.position, 0.7f); break;
                case "land_hard": Play("land_hard", f.transform.position, 1f); break;
                case "dodge": Play("roll", f.transform.position, 0.85f); break;
                case "vault": case "climb": Play("climb", At(f), 0.8f, 0.08f, what == "vault" ? 1.15f : 1f); break;
                case "stunned": Play("stun", At(f) + Vector3.up, 0.7f, 0.03f); break;
                case "power_ready": Play("power_ready", At(f), 0.8f, 0.02f); break;
                case "power_combo": Play("power_ready", At(f), 0.45f, 0.02f, 1.3f); break;
                case "throw": Play("swing_heavy", At(f), 0.9f, 0.05f, 0.85f); break;
                case "drop": Play("pickup", f.transform.position, 0.6f, 0.1f, 0.7f); break;
                case "draw": Play("pickup", At(f), 0.55f, 0.06f, 1.3f); break;
                case "sheathe": Play("pickup", At(f), 0.45f, 0.06f, 0.85f); break;
                case "taunt":
                case "cheer":
                    Play("taunt_shout", At(f) + Vector3.up * 0.5f, 0.8f, 0.12f, what == "cheer" ? 1.15f : 1f);
                    if (inArena && what == "cheer") Cheer(false);
                    break;
            }
        }

        void OnWeapon(Fighter f, Weapon w)
        {
            if (w != null && sceneTime > 1.5f) Play("pickup", At(f), 0.7f, 0.08f);
        }

        void OnDied(Fighter f)
        {
            // a beast does not cry out like a man: a wolf yelps, a bear or a boar groans low
            bool wolf = f.GetComponent<Gladiator.Arena.WolfBody>() != null, beast = f.GetComponent<Gladiator.Arena.BeastBody>() != null;
            if (wolf) Play("wolf_growl", f.transform.position, 0.9f, 0.05f, 1.45f);
            else if (beast) Play("wolf_growl", f.transform.position, 1f, 0.05f, 0.6f);
            else Play("death", f.transform.position, 1f, 0.05f);
            if (inArena) Cheer(true);
        }

        void Cheer(bool big)
        {
            if (!big && Time.unscaledTime < nextCheer) return;
            nextCheer = Time.unscaledTime + (big ? 1.5f : 3.5f);
            Play2D(big ? "cheer" : "cheer_small", big ? 0.75f : 0.4f);
        }

        // ------------------------------------------------------------------ scenes, music, steps
        void OnScene(Scene scene)
        {
            sceneTime = 0f;
            steps.Clear();
            endPlayed = false;
            startHornPlayed = false;
            arenaManager = null;
            inArena = scene.name == "Arena";
            mood = null; moodT = 0f; player = null; storyHorn = false;
            var piece = scene.name == "Arena" ? MusicSynth.Piece.Arena : scene.name == "Training" ? MusicSynth.Piece.Ludus : MusicSynth.Piece.Menu;
            // the menu and the town have their own recorded music; the arena waits for the story's mood (or keeps the synthesizer's)
            AudioClip clip = scene.name == "Town" ? MoodMusic("city") : scene.name != "Arena" && scene.name != "Training" ? MoodMusic("menu") : null;
            if (clip == null && !music.TryGetValue(piece, out clip))
            {
                float t0 = Time.realtimeSinceStartup;
                clip = music[piece] = MusicSynth.Render(piece);
                Debug.Log($"[AUDIO] music {piece} {clip.length:0.0}s rendered in {(Time.realtimeSinceStartup - t0) * 1000f:0} ms");
            }
            PlayMusic(clip);
            musicTarget = inArena ? 0.32f : 0.5f;
            if (inArena)
            {
                ambience.clip = sfx["crowd_loop"][0];
                if (!ambience.isPlaying) ambience.Play();
            }
            else ambience.Stop();
            ApplyVolumes();
        }

        /// <summary>Crossfades to <paramref name="clip"/> (the same piece already playing goes on).</summary>
        void PlayMusic(AudioClip clip)
        {
            if (clip == null) return;
            var next = musicOnA ? musicB : musicA;
            if (next.clip != clip || !next.isPlaying)
            {
                var cur = musicOnA ? musicA : musicB;
                if (cur.clip == clip && cur.isPlaying) { /* same piece: keep it */ }
                else
                {
                    next.clip = clip;
                    next.volume = 0f;
                    next.Play();
                    musicOnA = !musicOnA;
                    musicFade = 0f;
                }
            }
        }

        // ------------------------------------------------------------------ the story's moods
        // the prologue's battle, the road, a fight on the road, the siege, a city, the camp by the fire: each its own
        // recorded music (Resources/Audio/Music/music_<mood>) and its own ambience under it
        readonly Dictionary<string, AudioClip> moodMusic = new Dictionary<string, AudioClip>();
        string mood;
        float moodT, fightUntil, ambienceVol = 0.14f;
        bool storyHorn;
        Fighter player;
        /// <summary>The mood the music follows now (for the tests): battle, road, fight, siege, city, camp.</summary>
        public static string Mood => Instance != null ? Instance.mood : null;
        /// <summary>The music playing now (for the tests).</summary>
        public static string MusicName { get { if (Instance == null) return null; var c = (Instance.musicOnA ? Instance.musicA : Instance.musicB).clip; return c != null ? c.name : null; } }
        /// <summary>The ambience loop playing now (for the tests).</summary>
        public static string AmbienceName => Instance != null && Instance.ambience.isPlaying && Instance.ambience.clip != null ? Instance.ambience.clip.name : null;

        AudioClip MoodMusic(string m)
        {
            if (m == null) return null;
            if (moodMusic.TryGetValue(m, out var c)) return c;
            c = moodMusic[m] = Resources.Load<AudioClip>("Audio/Music/music_" + m);
            return c;
        }

        float dripT = 2f;
        /// <summary>Drops heard under the ground (for the tests).</summary>
        public static int Drips;

        string StoryMood()
        {
            var pd = Arena.PrologueDirector.Instance;
            if (pd != null) return pd.Now == Arena.PrologueDirector.Stage.Battle ? "battle" : "camp";
            if (Arena.Chapter1Director.Instance != null)
            {
                if (FoesNear()) fightUntil = Time.time + 8f;
                return Time.time < fightUntil ? "fight" : Arena.Chapter1Foes.Inside != null ? "under" : "road";
            }
            var jd = Arena.JourneyDirector.Instance;
            if (jd != null)
            {
                var siege = FindAnyObjectByType<Arena.MegaraSiege>();
                if (siege != null && siege.Running) return "siege";
                if (jd.Camping) return "camp";
                if (FoesNear()) fightUntil = Time.time + 8f;
                return Time.time < fightUntil ? "fight" : "road";
            }
            if (Town.CorinthStay.Instance != null) return "city";
            return null;
        }

        /// <summary>Rivals fighting within reach of the player: a skirmish on the road.</summary>
        bool FoesNear()
        {
            if (player == null) { var pc = FindAnyObjectByType<PlayerController>(); player = pc != null ? pc.GetComponent<Fighter>() : null; }
            if (player == null) return false;
            Vector3 p = player.transform.position;
            foreach (var f in Fighter.All)
            {
                if (f == null || !f.IsAlive || f.TeamId == player.TeamId || f.Spectator || f.Harmless) continue;
                if ((f.transform.position - p).sqrMagnitude > 22f * 22f) continue;
                var ai = f.GetComponent<EnemyAI>();
                var rider = f.GetComponent<RiderAI>();
                if ((ai != null && ai.enabled) || (rider != null && rider.enabled && rider.Active)) return true;
            }
            return false;
        }

        void UpdateMood()
        {
            if ((moodT -= Time.unscaledDeltaTime) > 0f) return;
            moodT = 0.5f;
            string m = StoryMood();
            if (m == null || m == mood) return;
            // a story: no arena crowd, no arena horns
            inArena = false;
            string was = mood;
            mood = m;
            var clip = MoodMusic(m);
            if (clip != null) PlayMusic(clip);
            musicTarget = m == "battle" || m == "siege" || m == "fight" ? 0.42f : 0.5f;
            string amb = m == "battle" || m == "siege" ? "battle_loop" : m == "camp" ? "amb_fire" : m == "road" || m == "fight" || m == "under" ? "amb_wind" : null;
            // the camp's fire and the road's wind sit low under everything: they play all the time
            ambienceVol = m == "battle" ? 0.4f : m == "siege" ? 0.28f : m == "camp" ? 0.28f : m == "under" ? 0.3f : 0.2f;
            // under the ground: the wind is a low hollow moan through the passages, the music almost gone
            ambience.pitch = m == "under" ? 0.5f : 1f;
            if (m == "under") musicTarget = 0.18f;
            if (amb != null && sfx.TryGetValue(amb, out var a) && a.Length > 0) { if (ambience.clip != a[0] || !ambience.isPlaying) { ambience.clip = a[0]; ambience.Play(); } }
            else ambience.Stop();
            // the battle begins: the horn and the army's roar
            if ((m == "battle" || m == "siege") && !storyHorn) { storyHorn = true; Play2D("horn_start", 0.6f); if (m == "battle") Play2D("war_cry_army", 0.7f); }
            Debug.Log($"[AUDIO] mood {was ?? "-"} -> {m}: music {(clip != null ? clip.name : "(none)")}, ambience {amb ?? "-"}");
        }

        void ApplyVolumes()
        {
            var cur = musicOnA ? musicA : musicB;
            var old = musicOnA ? musicB : musicA;
            float m = musicTarget * GameSettings.MusicVolume;
            cur.volume = m * musicFade;
            old.volume = m * (1f - musicFade);
            ambience.volume = (mood != null ? ambienceVol : 0.14f) * GameSettings.SfxVolume;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            sceneTime += Time.deltaTime;
            AudioListener.pause = GameInput.Paused;

            if (musicFade < 1f)
            {
                musicFade = Mathf.Min(1f, musicFade + dt / 1.5f);
                if (musicFade >= 1f) (musicOnA ? musicB : musicA).Stop();
            }
            UpdateMood();
            ApplyVolumes();
            // under the ground: drops of water fall now and then somewhere near, in the dark
            if (mood == "under" && !GameInput.Paused && player != null && (dripT -= dt) <= 0f)
            {
                dripT = Random.Range(1.2f, 4.5f);
                Vector2 r = Random.insideUnitCircle.normalized * Random.Range(3f, 11f);
                Play("drip", player.transform.position + new Vector3(r.x, Random.Range(1.5f, 3.5f), r.y), Random.Range(0.35f, 0.7f), 0.12f);
                Drips++;
            }

            if (inArena)
            {
                if (arenaManager == null) arenaManager = FindAnyObjectByType<Arena.ArenaManager>();
                if (!startHornPlayed && sceneTime > 0.4f) { startHornPlayed = true; Play2D("horn_start", 0.6f); }
                if (arenaManager != null && arenaManager.MatchOver && !endPlayed)
                {
                    endPlayed = true;
                    Play2D(arenaManager.PlayerWon ? "horn_win" : "horn_lose", 0.7f);
                    if (arenaManager.PlayerWon) Play2D("cheer", 0.7f);
                }
            }
            Footsteps();
        }

        void LateUpdate()
        {
            Camera cam = PS2RenderSetup.Instance != null ? PS2RenderSetup.Instance.GameCamera : Camera.main;
            if (cam != null) listenerT.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);
        }

        readonly Dictionary<Fighter, float> hoofPhase = new Dictionary<Fighter, float>();
        /// <summary>Hoofbeats heard so far (for the tests).</summary>
        public static int Hoofbeats { get; private set; }

        /// <summary>A horse's hooves in their own rhythm: at a walk four even beats a stride; at a gallop three close
        /// ones and a pause (ta-ca-TUM ...), the strides longer the faster it goes (about two a second flat out).</summary>
        void Hooves(Fighter rider, Gladiator.Combat.HorseRide h)
        {
            float sp = h.Speed;
            if (sp < 0.4f) { hoofPhase[rider] = 0.95f; return; }
            bool gallop = sp > 3.2f;
            float stride = gallop ? Mathf.Lerp(4.2f, 6.2f, Mathf.Clamp01((sp - 3.2f) / 10f)) : 2.3f;
            hoofPhase.TryGetValue(rider, out float was);
            float now = was + sp * Time.deltaTime / stride;
            float[] beats = gallop ? GallopBeats : WalkBeats;
            Vector3 at = h.transform.position + Vector3.up * 0.2f;
            for (int i = 0; i < beats.Length; i++)
            {
                float b = beats[i];
                if (!(was < b && now >= b) && !(was < b + 1f && now >= b + 1f)) continue;
                bool last = gallop && i == beats.Length - 1; // the leading foreleg lands hardest
                float vol = gallop ? (last ? 0.42f : 0.3f) : 0.2f;
                Play("hoof", at, vol, 0.05f, last ? 0.88f : 1f);
                Hoofbeats++;
            }
            hoofPhase[rider] = now % 1f;
        }
        static readonly float[] WalkBeats = { 0f, 0.25f, 0.5f, 0.75f }, GallopBeats = { 0f, 0.11f, 0.22f };

        /// <summary>One step sound per stride of ground actually covered (quieter when crouching).</summary>
        void Footsteps()
        {
            if (Time.deltaTime <= 0f) return;
            foreach (var f in Fighter.All)
            {
                if (f == null) continue;
                Vector3 p = f.transform.position;
                if (f.Mounted != null)
                {
                    // on horseback: the horse's hooves, not the rider's feet (the one on the croup makes none)
                    steps[f] = (p, 0f);
                    if (!f.Pillion) Hooves(f, f.Mounted);
                    continue;
                }
                hoofPhase.Remove(f);
                if (!steps.TryGetValue(f, out var st)) { steps[f] = (p, 0f); continue; }
                Vector3 d = p - st.pos; d.y = 0f;
                float dist = st.dist;
                var s = f.State;
                bool walking = f.IsAlive && f.IsGrounded && f.Controller != null && f.Controller.enabled &&
                               s != FighterState.Dodge && s != FighterState.Airborne && s != FighterState.Traverse && s != FighterState.Stunned;
                float speed = d.magnitude / Time.deltaTime;
                if (!walking || speed < 0.4f || speed > 15f) dist = 0f;
                else
                {
                    dist += d.magnitude;
                    float h = f.Controller.height;
                    float stride = 0.42f * h * (speed > 3.5f ? 1.25f : 1f);
                    if (dist >= stride)
                    {
                        dist = 0f;
                        float vol = Mathf.Lerp(0.25f, 0.5f, Mathf.Clamp01(speed / 5f)) * (f.Crouching ? 0.5f : 1f);
                        if (FeetHeard) Play("step", p, vol, 0.12f);
                        else if (f.GetComponent<PlayerController>() != null) Play("step_soft", p, vol * 0.55f, 0.1f); // (only the player's own feet, quiet)
                    }
                }
                steps[f] = (p, dist);
            }
        }
    }
}
