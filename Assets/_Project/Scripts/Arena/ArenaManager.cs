using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.Progression;
using Gladiator.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gladiator.Arena
{
    /// <summary>Runs one arena encounter: win/lose rules, hit feedback, restart.</summary>
    public class ArenaManager : MonoBehaviour
    {
        public EncounterType Encounter { get; private set; }
        public Fighter Player { get; private set; }
        public readonly List<Fighter> Enemies = new List<Fighter>();
        public bool MatchOver { get; private set; }
        public bool PlayerWon { get; private set; }
        public int PlayerKills { get; private set; }
        public int Reward { get; private set; }
        /// <summary>Wave mode: current wave (1..6) and waves fully cleared.</summary>
        public int Wave { get; private set; }
        public int WavesCleared { get; private set; }
        /// <summary>Opponents brought down (any killer): the wave mode pays per head.</summary>
        public int EnemiesDown { get; private set; }

        ArenaBootstrap boot;
        readonly List<Fighter> waveEnemies = new List<Fighter>();
        float nextWaveAt = -1f;

        GameHUD hud;
        float endTime;
        bool continuing;

        static readonly Color Blood = new Color(0.55f, 0.03f, 0.02f);
        static readonly Color Spark = new Color(1f, 0.85f, 0.35f);

        /// <summary>Online arena (MP2): NetArena decides the end; no rewards, the campaign day does not change.</summary>
        public bool Online;

        public void Begin(EncounterType encounter, Fighter player, IEnumerable<Fighter> enemies, GameHUD gameHud, ArenaBootstrap bootstrap = null)
        {
            boot = bootstrap;
            Encounter = encounter;
            Player = player;
            Enemies.Clear();
            Enemies.AddRange(enemies);
            hud = gameHud;
            Fighter.AnyDied += OnDied;
            Fighter.AnyHitResolved += OnHit;
            if (Online || Journey.Active || Chapter1.Active || Thebes.Active || Chapter3.Active) return; // NetArena / the road director show their own messages
            if (Prologue.Active) { Wave = 1; waveEnemies.AddRange(Enemies); UpdateWaveStatus(); return; } // the director tells the story
            string day = GameManager.Instance != null && !SplitScreen.Active ? "DIA " + GameManager.Instance.DayCycle.Day + "  -  " : "";
            string title = encounter == EncounterType.Duel ? "DUELO  -  ¡LUCHA!" : encounter == EncounterType.Champion ? "¡EL CAMPEON TE ESPERA!" :
                           encounter == EncounterType.Waves ? "OLEADAS  -  OLEADA 1" : Encounters.Title(encounter);
            if (hud != null) hud.ShowMessage(day + title, 2.5f);
            if (encounter == EncounterType.Waves)
            {
                Wave = 1;
                waveEnemies.AddRange(Enemies);
                UpdateWaveStatus();
            }
        }

        void OnDestroy()
        {
            Fighter.AnyDied -= OnDied;
            Fighter.AnyHitResolved -= OnHit;
            Time.timeScale = 1f;
        }

        void OnHit(HitResult r)
        {
            bool heavy = r.Type == AttackType.Heavy;
            // only the player's own blows shake the screen and freeze time: in a big battle the bots
            // trade hits every frame, and a hit-stop for each one kept the whole game in slow motion
            bool mine = Player != null && (r.Attacker == Player || (SplitScreen.Active && r.Attacker != null && r.Attacker == SplitScreen.Second));
            bool near = Player != null && (r.Attacker == Player || r.Target == Player);
            System.Action<Vector3, Color, int, float> sparks = near ? HitFeedback.Sparks : HitFeedback.SparksFar;
            switch (r.Outcome)
            {
                case HitOutcome.Hit:
                    sparks(r.Point, r.Target != null && r.Target.BloodColor.HasValue ? r.Target.BloodColor.Value : Blood, heavy ? 14 : 8, heavy ? 5f : 3.5f);
                    if (mine) { HitFeedback.HitStop(heavy ? 0.09f : 0.045f); ArenaCamera.Shake(heavy ? 0.35f : 0.15f); }
                    break;
                case HitOutcome.Blocked:
                    sparks(r.Point, Spark, 6, 3f);
                    if (mine) { HitFeedback.HitStop(0.03f); ArenaCamera.Shake(0.08f); }
                    break;
                case HitOutcome.GuardBreak:
                    sparks(r.Point, Spark, 10, 4f);
                    sparks(r.Point, r.Target != null && r.Target.BloodColor.HasValue ? r.Target.BloodColor.Value : Blood, 4, 3f);
                    if (mine) { HitFeedback.HitStop(0.07f); ArenaCamera.Shake(0.25f); }
                    if (hud != null) hud.ShowMessage(r.Target == Player ? "¡TU GUARDIA SE ROMPE!" : "¡GUARDIA ROTA!", 1.2f);
                    break;
            }

            if (r.Killed && hud != null && Encounter != EncounterType.Duel && Encounter != EncounterType.Waves && r.Target != Player)
                hud.ShowMessage("¡" + r.Target.DisplayName.ToUpper() + " CAE!" + (r.Attacker == Player ? "  +15" : ""), 1.6f);
            else if (r.Disarmed && hud != null)
                hud.ShowOwn(r.Target == Player ? "¡TE HAN DESARMADO!" : "¡" + r.Target.DisplayName.ToUpper() + " PIERDE SU ARMA!", 1.6f);
        }

        void OnDied(Fighter f)
        {
            if (MatchOver || Online) return;
            if (f != Player && f.LastAttacker == Player) PlayerKills++;
            // two together on one screen: the match is lost when both have fallen
            if (SplitScreen.Active && SplitScreen.Coop && !SplitScreen.Campaign && (f == Player || f == SplitScreen.Second)) { if (!SplitScreen.OtherStands(f, Player)) End(false); return; }
            if (Journey.Active || Chapter1.Active || Thebes.Active || Chapter3.Active) { if (f != Player && f.TeamId != Player.TeamId) EnemiesDown++; return; } // the road has no match to win
            if (f != Player && f.TeamId == Player.TeamId) return; // a Spartan of the line fell: not an enemy down
            if (f != Player) EnemiesDown++;
            if (f == Player) { End(false); return; }
            if (Encounter == EncounterType.Waves)
            {
                UpdateWaveStatus();
                foreach (var e in waveEnemies) if (e != null && e.IsAlive) return;
                if (Prologue.Active && Prologue.LeftInHost > 0) return; // the host still sends rows
                WavesCleared = Wave;
                if (Wave >= ArenaBootstrap.WaveSizesNow.Length) { End(true); return; }
                nextWaveAt = Time.time + (Prologue.Active ? Prologue.WavePause : 3.5f); // the pass: a breather between the assaults
                if (Prologue.Active && boot != null) boot.RestAllies();
                if (hud != null) hud.ShowMessage(Prologue.Active ? $"¡LA OLEADA {Wave} RETROCEDE!  ¡VUELVEN!" : $"¡OLEADA {Wave} SUPERADA!  +{25 * EnemiesDown} denarios hasta ahora", 3f);
                return;
            }
            foreach (var e in Enemies) if (e != null && e.IsAlive) return;
            End(true);
        }

        void End(bool won)
        {
            MatchOver = true;
            PlayerWon = won;
            endTime = Time.unscaledTime;
            if (SplitScreen.Active) { SplitScreen.ShowEnd(won, this); return; } // two players on one screen: nothing for the saved game
            if (Prologue.Active)
            {
                // the prologue: no purse; won, the story goes on (Leonidas); fallen, the battle starts again
                Debug.Log($"[ARENA] prologue end won={won} down={EnemiesDown} wave={Wave}");
                if (won) { if (PrologueDirector.Instance != null) PrologueDirector.Instance.AfterBattle(); }
                else if (hud != null) hud.ShowBanner("HAS CAIDO EN LAS TERMOPILAS", "E / ENTER  -  (A) / START:  volver a la linea", new Color(0.85f, 0.15f, 0.1f));
                return;
            }
            var gm = GameManager.Instance;
            string next = "manana";
            if (gm != null)
            {
                int kills = Encounter == EncounterType.Waves ? EnemiesDown : PlayerKills;
                Reward = StatEffects.Reward(Encounter, won, gm.DayCycle.Day, kills, WavesCleared);
                gm.Profile.AddDenarii(Reward);
                gm.Profile.RecordFight(won);
                if (!Prologue.Active) Gladiator.Progression.Experience.Gain(won ? 50 + 10 * gm.DayCycle.Day : 10, won ? "victoria en la arena" : "combate en la arena");
                gm.DayCycle.LastReward = Reward;
                next = "DIA " + (gm.DayCycle.Day + 1);
            }
            Debug.Log($"[ARENA] end won={won} encounter={Encounter} kills={PlayerKills} down={EnemiesDown} wave={Wave} cleared={WavesCleared} reward={Reward}");
            if (hud != null)
                hud.ShowBanner(won ? "VICTORIA" : "DERROTA",
                               "+" + Reward + " DENARIOS" + (PlayerKills > 0 ? " (" + PlayerKills + (PlayerKills == 1 ? " baja)" : " bajas)") : "") +
                               "      E / ENTER  -  (A) / START:  volver al pueblo",
                               won ? new Color(1f, 0.8f, 0.25f) : new Color(0.85f, 0.15f, 0.1f));
        }

        /// <summary>Leave the arena: next day starts in the ludus.</summary>
        public void Continue()
        {
            if (continuing || !MatchOver) return;
            continuing = true;
            Time.timeScale = 1f;
            if (SplitScreen.Active) { Gladiator.UI.ScreenCard.LoadScene(SceneManager.GetActiveScene().buildIndex); return; } // the split screen: another round
            if (Prologue.Active) { Gladiator.UI.ScreenCard.LoadScene(SceneManager.GetActiveScene().buildIndex); return; } // back into the line
            var gm = GameManager.Instance;
            if (gm != null) gm.DayCycle.CompleteArena(PlayerWon);
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>The pass: a new row came out of the Persian host; it belongs to the (single, long) wave.</summary>
        public void AddWaveEnemies(List<Fighter> fresh)
        {
            foreach (var e in fresh)
            {
                if (e == null) continue;
                waveEnemies.Add(e);
                if (!Enemies.Contains(e)) Enemies.Add(e);
            }
            UpdateWaveStatus();
        }

        void UpdateWaveStatus()
        {
            if (hud == null || Encounter != EncounterType.Waves) return;
            int alive = 0;
            foreach (var e in waveEnemies) if (e != null && e.IsAlive) alive++;
            if (Prologue.Active) { if (!MatchOver) hud.SetStatus($"PERSAS EN EL PASO {alive - Prologue.Waiting.Count}    EN EL EJERCITO {Prologue.LeftInHost + Prologue.Waiting.Count}    CAIDOS {EnemiesDown}"); return; }
            hud.SetStatus($"OLEADA {Wave}/{ArenaBootstrap.WaveSizes.Length}    RIVALES {alive}/{waveEnemies.Count}    BAJAS {EnemiesDown} (+{25 * EnemiesDown} den.)");
        }

        void Update()
        {
            if (!MatchOver && Encounter == EncounterType.Waves && nextWaveAt > 0f && Time.time >= nextWaveAt && boot != null)
            {
                // Next wave: the fallen stay on the sand.
                nextWaveAt = -1f;
                Wave++;
                waveEnemies.Clear();
                waveEnemies.AddRange(boot.SpawnWave(Wave));
                foreach (var e in waveEnemies) if (!Enemies.Contains(e)) Enemies.Add(e);
                if (hud != null)
                {
                    hud.ResetEnemies(waveEnemies);
                    hud.ShowMessage(Prologue.Active ? $"¡OTRA OLEADA PERSA!  ({waveEnemies.Count})" : $"OLEADA {Wave}  -  {waveEnemies.Count} RIVALES", 2.5f);
                }
                UpdateWaveStatus();
            }
            if (MatchOver && !(Prologue.Active && PlayerWon) && Time.unscaledTime - endTime > 1f && (GameInput.ConfirmPressed || GameInput.RestartPressed))
                Continue();
        }
    }
}
