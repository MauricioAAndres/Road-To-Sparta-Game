using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.PS2Style;
using Gladiator.Progression;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Town
{
    /// <summary>
    /// Offerings to the gods: at the altar of the temple (or the altar by the fountain) E opens the offerings — Ares,
    /// Athena, Hermes or Apollo — each for a few coins; the god's favour lasts some minutes of play
    /// (<see cref="Blessings"/>). The altar's fire flares up when a god accepts.
    /// </summary>
    public class TempleOfferings : MonoBehaviour
    {
        public const float Reach = 2.4f;
        TownBootstrap town;
        TownManager manager;
        readonly List<Vector3> altars = new List<Vector3>();
        GameObject flare;
        float flareT;
        public int Offerings { get; private set; }

        static string Coin => Gladiator.Arena.Corinth.Active ? "DRACMAS" : "DENARIOS";

        public void Init(TownBootstrap t, TownManager m)
        {
            town = t; manager = m;
            foreach (var h in t.Houses) if (h.AltarSpot.HasValue) altars.Add(h.AltarSpot.Value.position + h.AltarSpot.Value.rotation * Vector3.forward * 0.9f);
            altars.AddRange(TownBuilder.OutdoorAltars);
            Debug.Log($"[ALTAR] {altars.Count} altars for offerings");
        }

        /// <summary>The altar nearest the player within reach (null: none).</summary>
        public Vector3? Near(Vector3 p)
        {
            Vector3? best = null; float bd = Reach;
            foreach (var a in altars) { float d = Flat(a - p); if (d < bd) { bd = d; best = a; } }
            return best;
        }

        /// <summary>The prompt and E at an altar (called by the town's E handler). True if it took the moment.</summary>
        public bool Handle(Vector3 p, string key)
        {
            if (town == null || town.Player == null || town.Player.State != FighterState.Idle) return false;
            var a = Near(p);
            if (!a.HasValue) return false;
            string bless = Blessings.Line();
            town.Hud.SetPrompt(key + "HACER UNA OFRENDA A LOS DIOSES" + (bless.Length > 0 ? "   (" + bless + ")" : ""));
            if (GameInput.InteractPressed) Open(a.Value);
            return true;
        }

        void Open(Vector3 altar)
        {
            var gm = GameManager.Instance;
            int money = gm != null ? gm.Profile.Denarii : 0;
            var opts = new List<ChoiceMenu.Option>();
            foreach (var o in Blessings.Offers)
            {
                var offer = o;
                opts.Add(new ChoiceMenu.Option
                {
                    Label = offer.name + ":  " + offer.what + "   (" + offer.price + ")",
                    Blurb = "Ofrenda de " + offer.price + " " + Coin.ToLowerInvariant() + ". El favor dura " + Mathf.RoundToInt(Blessings.Minutes) + " minutos y sustituye a cualquier otro. Tienes " + money + ".",
                    Enabled = money >= offer.price,
                    OnChoose = () => Offer(offer.god, offer.price, altar),
                });
            }
            opts.Add(new ChoiceMenu.Option { Label = "AHORA NO", Blurb = "", OnChoose = () => { } });
            ChoiceMenu.Ensure().Open("OFRENDAS A LOS DIOSES", opts);
            manager.MenuOpenedByService();
        }

        /// <summary>Makes the offering (public for tests): pays, the god's favour, the fire flares.</summary>
        public bool Offer(God god, int price, Vector3 altar)
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.Profile.Spend(price)) { town.Hud.ShowMessage("NO TE ALCANZA PARA LA OFRENDA", 3f); return false; }
            Blessings.Grant(god);
            Offerings++;
            var pl = town.Player;
            if (god == God.Apollo && pl != null) pl.Health.Heal(pl.Health.Max);
            if (pl != null) StatEffects.Refresh(pl, gm.Profile);
            string what = "";
            foreach (var o in Blessings.Offers) if (o.god == god) what = o.what;
            town.Hud.ShowMessage(Blessings.Name(god) + " ACEPTA TU OFRENDA:  " + what + " DURANTE " + Mathf.RoundToInt(Blessings.Minutes) + " MINUTOS", 5f);
            Gladiator.Audio.AudioManager.Flat2D("horn_win", 0.35f);
            Gladiator.Progression.Experience.Gain(5, "ofrenda");
            Flare(altar);
            Debug.Log($"[ALTAR] offering to {Blessings.Name(god)} for {price}");
            return true;
        }

        void Flare(Vector3 at)
        {
            if (flare != null) Destroy(flare);
            flare = new GameObject("OfferingFlare");
            flare.transform.position = at + Vector3.up * 1.2f;
            var mat = PS2Materials.Flat(new Color(1f, 0.7f, 0.2f), 0f);
            PS2Spawn.Box(flare.transform, "Flame", new Vector3(0.45f, 0.9f, 0.45f), Vector3.zero, mat, Quaternion.Euler(0f, 45f, 0f));
            var li = flare.AddComponent<Light>();
            li.type = LightType.Point; li.range = 9f; li.intensity = 3f; li.color = new Color(1f, 0.7f, 0.3f);
            flareT = 2.5f;
        }

        void Update()
        {
            if (flare == null) return;
            flareT -= Time.deltaTime;
            float k = Mathf.Clamp01(flareT / 2.5f);
            flare.transform.localScale = new Vector3(1f, 0.4f + k * 1.2f, 1f);
            flare.transform.Rotate(0f, 200f * Time.deltaTime, 0f);
            var li = flare.GetComponent<Light>(); if (li != null) li.intensity = 3f * k;
            if (flareT <= 0f) { Destroy(flare); flare = null; }
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }
    }
}

namespace Gladiator.Town
{
    /// <summary>-altartest: the temple's god and altar, offerings to Ares, Athena and Apollo, the altar by the fountain.</summary>
    public class AltarAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-altartest") < 0) return;
            if (FindAnyObjectByType<AltarAutoTest>() != null) return;
            var go = new GameObject("AltarAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<AltarAutoTest>();
        }

        static void Log(string s) => Debug.Log("[ALTARTEST] " + s);
        static System.Collections.IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        System.Collections.IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_altar_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        static void Put(Fighter f, Vector3 at, Vector3 face)
        {
            var cc = f.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            face.y = 0f;
            f.transform.SetPositionAndRotation(at, face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face) : f.transform.rotation);
            if (cc != null) cc.enabled = true;
            var t = TownBootstrap.Instance;
            if (t != null && t.Cam != null) t.Cam.SnapToTarget();
        }

        System.Collections.IEnumerator Start()
        {
            Gladiator.Progression.Experience.ResetForTest();
            yield return Wait(1.5f);
            ScreenCard.LoadScene("Town");
            yield return Wait(12f);
            var town = TownBootstrap.Instance;
            var off = town != null ? town.Offerings : null;
            if (off == null) { Log("FAIL no town"); Application.Quit(1); yield break; }
            var gm = GameManager.Instance;
            gm.Profile.AddDenarii(200);
            var pl = town.Player;
            var temple = town.Houses.Find(h => h.AltarSpot.HasValue);
            var god = GameObject.Find(TownBuilder.TempleGod(town.Layout.Seed));
            Log($"temple={(temple != null)} god statue '{TownBuilder.TempleGod(town.Layout.Seed)}' placed={(god != null)} outdoor altars={TownBuilder.OutdoorAltars.Count} (expected 1)");
            if (temple != null)
            {
                var spot = temple.AltarSpot.Value;
                Put(pl, spot.position, spot.rotation * Vector3.forward);
                yield return Wait(2f);
                Log($"at the altar: near={off.Near(pl.transform.position).HasValue} (expected True)");
                yield return Shot("01_templo");
            }
            float d0 = pl.DamageMultiplier, h0 = pl.Health.Max;
            off.Offer(Gladiator.Progression.God.Ares, 30, pl.transform.position);
            yield return Wait(1f);
            Log($"ares: blessing='{Gladiator.Progression.Blessings.Line()}' damage x{d0:0.00} -> x{pl.DamageMultiplier:0.00} (expected x1.2)");
            yield return Shot("02_ofrenda");
            off.Offer(Gladiator.Progression.God.Athena, 30, pl.transform.position);
            yield return Wait(1f);
            Log($"athena: damage x{pl.DamageMultiplier:0.00} (expected back to x{d0:0.00}) health max {h0:0} -> {pl.Health.Max:0} (expected x1.25)");
            off.Offer(Gladiator.Progression.God.Apollo, 25, pl.transform.position);
            int xp0 = Gladiator.Progression.Experience.Xp;
            Gladiator.Progression.Experience.Gain(20, "prueba");
            Log($"apollo: health max {pl.Health.Max:0} (expected {h0:0}) xp +{Gladiator.Progression.Experience.Xp - xp0} for 20 (expected 30) coins left {gm.Profile.Denarii} (expected 115)");
            if (TownBuilder.OutdoorAltars.Count > 0)
            {
                Vector3 a = TownBuilder.OutdoorAltars[0];
                Vector3 back = (a - town.Layout.Fountain); back.y = 0f; back = back.normalized;
                Put(pl, a + back * 2.2f, -back);
                yield return Wait(2f);
                Log($"by the fountain's altar: near={off.Near(pl.transform.position).HasValue} (expected True)");
                yield return Shot("03_altar_plaza");
            }
            Log("DONE");
            Application.Quit(0);
        }
    }
}
