using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.PS2Style;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The village of chapter I. The Persians hold it and burn it; its people wait in the refugees' camp. Once the
    /// Persians are gone and the elder (Nicias) has been told, the Spartan goes back with them: a cut, and the fires are
    /// out, the houses put right, the market up again, the people at their doors. The refugees' camp is left to a band of
    /// sellswords (neutral: they leave alone who leaves them alone).
    /// </summary>
    public class Chapter1Village : MonoBehaviour
    {
        public static Chapter1Village Instance { get; private set; }
        /// <summary>The village rebuilt (its people at home, the refugees' camp the mercenaries').</summary>
        public static bool Rebuilt => Chapter1Quests.Instance != null && Chapter1Quests.Instance.Has("village_rebuilt");
        public const int Reward = 60;
        public const string MercCampName = "CAMPAMENTO DE MERCENARIOS";
        Fighter player; GameHUD hud;
        bool applied;
        public bool InScene { get; private set; }
        public int Shots { get; private set; }

        public static Chapter1Village Attach(GameObject host, Fighter p, GameHUD h)
        {
            var c = host.AddComponent<Chapter1Village>();
            c.player = p; c.hud = h;
            Instance = c;
            return c;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        float checkT;
        void Update()
        {
            if ((checkT -= Time.deltaTime) > 0f) return;
            checkT = 0.4f;
            if (!applied && Rebuilt && !InScene) StartCoroutine(Apply(true));
        }

        /// <summary>The village as its people left it again: the fires out, the market up (a fade when the player is
        /// near enough to see it change).</summary>
        IEnumerator Apply(bool fade)
        {
            applied = true;
            var foes = Chapter1Foes.Instance;
            bool near = fade && player != null && (player.transform.position - Chapter1Places.Spot("village")).magnitude < 170f;
            if (near && foes != null) yield return foes.FadeTo(1f, 0.5f);
            Show(true);
            if (near && foes != null) yield return foes.FadeTo(0f, 0.7f);
        }

        /// <summary>Which of the two states shows (and the refugees' camp's name on the map).</summary>
        public void Show(bool rebuilt)
        {
            if (Chapter1Places.VillageRuin != null) Chapter1Places.VillageRuin.SetActive(!rebuilt);
            if (Chapter1Places.VillageFixed != null) Chapter1Places.VillageFixed.SetActive(rebuilt);
            foreach (var p in Chapter1Gen.Places) if (p.Id == "refugees") p.Name = rebuilt ? MercCampName : "CAMPO DE REFUGIADOS";
            Chapter1Map.Instance?.Rebuild();
            Debug.Log($"[CH1] the village {(rebuilt ? "rebuilt: its people at home, the refugees' camp left to the mercenaries" : "burning")}");
        }

        // ------------------------------------------------------------------ going back with them (the cut)
        /// <summary>The Spartan goes back to the village with its people: a fade, the village still smoking as they come;
        /// another, and it is put right (the hours go by alone); the elder thanks him there.</summary>
        public IEnumerator GoHome()
        {
            if (InScene) yield break;
            InScene = true;
            var foes = Chapter1Foes.Instance;
            var pc = player.GetComponent<PlayerController>();
            var cam = Camera.main != null ? Camera.main.GetComponent<ArenaCamera>() : null;
            var land = Chapter1Land.Instance;
            bool online = Chapter1Foes.Online;
            Vector3 c = Chapter1Places.Spot("village");
            bool pcWas = pc != null && pc.enabled;
            if (pc != null) pc.enabled = false;
            player.Move(Vector3.zero);
            if (foes != null) yield return foes.FadeTo(1f, 0.8f);
            hud?.ShowBanner("DE VUELTA A LA ALDEA", "ACOMPAÑAS A LOS ALDEANOS HASTA SUS CASAS", new Color(0.95f, 0.85f, 0.55f));
            if (!online) Chapter1.Advance(2);
            // the Spartan with them at the edge of the village, on the road from the west
            Vector3 edge = c + new Vector3(-34f, 0f, -14f);
            edge.y = Chapter1Land.HeightAt(edge.x, edge.z) + 0.2f;
            Chapter1Director.Put(player, edge);
            player.SetFacing(c - edge);
            // first: the village as they find it, still burning
            if (cam != null && land != null)
            {
                cam.enabled = false;
                land.Viewer = cam.transform;
                Shot(cam.transform, c + new Vector3(-46f, 16f, -38f), c + new Vector3(0f, 3f, 4f));
                land.Prepare(cam.transform.position);
            }
            yield return new WaitForSeconds(1.2f);
            if (foes != null) yield return foes.FadeTo(0f, 0.8f);
            yield return Pan(cam, c + new Vector3(-46f, 16f, -38f), c + new Vector3(-40f, 12f, -26f), c + new Vector3(0f, 3f, 4f), 3.2f);
            if (foes != null) yield return foes.FadeTo(1f, 0.8f);
            hud?.HideBanner();
            // the cut: the fires out, the houses put right
            Chapter1Quests.Instance?.Set("village_rebuilt");
            applied = true;
            Show(true);
            if (!online) Chapter1.Advance(5);
            hud?.ShowBanner("LA ALDEA RENACE", "LOS ALDEANOS APAGAN LOS FUEGOS Y RECONSTRUYEN SUS CASAS", new Color(1f, 0.8f, 0.25f));
            Things?.VillageHome();
            yield return new WaitForSeconds(1.4f);
            if (cam != null) Shot(cam.transform, c + new Vector3(34f, 14f, -34f), c + new Vector3(-2f, 2f, 0f));
            if (foes != null) yield return foes.FadeTo(0f, 0.8f);
            yield return Pan(cam, c + new Vector3(34f, 14f, -34f), c + new Vector3(16f, 9f, -40f), c + new Vector3(-6f, 2f, -4f), 4.5f);
            if (foes != null) yield return foes.FadeTo(1f, 0.6f);
            hud?.HideBanner();
            // back to the Spartan, before the elder by the well
            Vector3 elder = Chapter1Places.Marks.TryGetValue("village_elder", out var e) ? e : c;
            Vector3 stand = elder + new Vector3(-2.6f, 0f, -1.2f);
            stand.y = Chapter1Land.HeightAt(stand.x, stand.z) + 0.2f;
            Chapter1Director.Put(player, stand);
            player.SetFacing(elder - stand);
            if (cam != null) { cam.enabled = true; if (land != null) land.Viewer = player.transform; }
            yield return new WaitForSeconds(0.4f);
            if (foes != null) yield return foes.FadeTo(0f, 0.8f);
            if (pc != null) pc.enabled = pcWas;
            InScene = false;
            Debug.Log($"[CH1] the village rebuilt ({Shots} shots), the hour now {Journey.Clock(Chapter1.Hour)}");
        }

        static Chapter1Things Things => Chapter1Things.Instance;

        void Shot(Transform t, Vector3 at, Vector3 look)
        {
            t.position = at; t.rotation = Quaternion.LookRotation(look - at);
            Shots++;
        }

        IEnumerator Pan(ArenaCamera cam, Vector3 a, Vector3 b, Vector3 look, float secs)
        {
            if (cam == null) { yield return new WaitForSeconds(secs); yield break; }
            for (float k = 0f; k < 1f; k += Time.deltaTime / secs)
            {
                Vector3 p = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, k));
                cam.transform.position = p; cam.transform.rotation = Quaternion.LookRotation(look - p);
                yield return null;
            }
        }
    }

    /// <summary>A fire on a roof (or in a doorway, or a cart): tongues of flame that flicker, a column of smoke going
    /// up and spreading, and (some of them) a light. Still when nobody is near enough to see it move.</summary>
    public class Ch1Blaze : MonoBehaviour
    {
        public float Size = 1f;
        public bool Lit;
        public static readonly List<Ch1Blaze> All = new List<Ch1Blaze>();
        Transform[] tongues; Vector3[] scale0; Transform[] smoke; float[] phase;
        Light lamp; float seed;
        static Vector3 wind = new Vector3(0.55f, 0f, 0.3f);

        public static Ch1Blaze Make(Transform parent, Vector3 at, float size, bool light)
        {
            var go = new GameObject("Blaze");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var b = go.AddComponent<Ch1Blaze>();
            b.Size = size; b.Lit = light;
            b.Build();
            return b;
        }

        void Awake() { All.Add(this); seed = Random.value * 100f; }
        void OnDestroy() { All.Remove(this); }

        void Build()
        {
            var rng = new System.Random((int)(transform.position.x * 13f + transform.position.z * 7f));
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            Material[] fl = { PS2Materials.Flat(new Color(1f, 0.42f, 0.06f), 0.3f), PS2Materials.Flat(new Color(1f, 0.66f, 0.16f), 0.3f), PS2Materials.Flat(new Color(1f, 0.9f, 0.5f), 0.3f) };
            int n = 7;
            tongues = new Transform[n]; scale0 = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, 6.28f), d = R(0f, 0.65f) * Size, w = R(0.3f, 0.55f) * Size, h = R(0.8f, 1.9f) * Size * (i < 3 ? 1f : 0.7f);
                var go = PS2Spawn.Box(transform, "Flame", new Vector3(w, h, w), new Vector3(Mathf.Cos(a) * d, h * 0.5f, Mathf.Sin(a) * d), fl[i % 3], Quaternion.Euler(0f, R(0f, 90f), 0f));
                tongues[i] = go.transform; scale0[i] = Vector3.one;
            }
            var sm = PS2Materials.Flat(new Color(0.42f, 0.4f, 0.38f), 1f);
            int m = 5;
            smoke = new Transform[m]; phase = new float[m];
            for (int i = 0; i < m; i++)
            {
                var go = PS2Spawn.Box(transform, "Smoke", Vector3.one, Vector3.zero, sm, Quaternion.Euler(R(0f, 40f), R(0f, 90f), R(0f, 40f)));
                smoke[i] = go.transform; phase[i] = i / (float)m;
            }
            if (Lit)
            {
                lamp = new GameObject("BlazeLight").AddComponent<Light>();
                lamp.transform.SetParent(transform, false);
                lamp.transform.localPosition = Vector3.up * 1.2f * Size;
                lamp.type = LightType.Point; lamp.range = 11f * Size; lamp.intensity = 2f; lamp.color = new Color(1f, 0.55f, 0.22f); lamp.shadows = LightShadows.None;
            }
            Animate(0f);
        }

        float farT;
        bool far;
        void Update()
        {
            if ((farT -= Time.deltaTime) <= 0f)
            {
                farT = 0.5f;
                var cam = Camera.main;
                far = cam == null || (cam.transform.position - transform.position).sqrMagnitude > 260f * 260f;
                if (lamp != null) lamp.enabled = !far;
            }
            if (!far) Animate(Time.time);
        }

        void Animate(float t)
        {
            for (int i = 0; i < tongues.Length; i++)
            {
                float k = Mathf.PerlinNoise(seed + i * 3.1f, t * 5.5f);
                tongues[i].localScale = new Vector3(0.85f + 0.3f * k, 0.6f + 0.8f * k, 0.85f + 0.3f * k);
            }
            for (int i = 0; i < smoke.Length; i++)
            {
                float u = Mathf.Repeat(t / 7f + phase[i], 1f);
                float s = Mathf.Lerp(0.35f, 1.5f, u) * Size * (u > 0.7f ? (1f - u) / 0.3f : 1f);
                smoke[i].localPosition = wind * (u * 5f * Size) + Vector3.up * (1.4f + u * 7f) * Size;
                smoke[i].localScale = Vector3.one * Mathf.Max(0.01f, s);
            }
            if (lamp != null) lamp.intensity = 2f * (0.7f + 0.6f * Mathf.PerlinNoise(seed, t * 6f));
        }
    }
}
