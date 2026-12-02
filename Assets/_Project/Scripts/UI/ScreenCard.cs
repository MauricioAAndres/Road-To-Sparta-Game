using System.Collections;
using System.Collections.Generic;
using Gladiator.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gladiator.UI
{
    /// <summary>
    /// The painted screens between the parts of the game (Resources/Art): a loading screen while a scene loads, a
    /// chapter's opening card (held until the player presses Enter, the first time), a short interlude inside a scene
    /// (the siege of Megara), and the end of a chapter. Drawn over everything at the window's own resolution (not
    /// through the PS2 frame): the paintings stay sharp. The picture drifts slowly closer while it is shown.
    /// </summary>
    public class ScreenCard : MonoBehaviour
    {
        public static ScreenCard Instance { get; private set; }
        /// <summary>A card covers the screen (the game under it waits).</summary>
        public static bool Showing => Instance != null && Instance.group != null && Instance.group.alpha > 0.01f;
        /// <summary>The art on the screen now, for the tests.</summary>
        public static string ArtName => Showing ? Instance.artName : null;
        /// <summary>How many cards have been shown (for the tests).</summary>
        public static int Shown { get; private set; }
        /// <summary>Cards never wait for a key (the scripted tests).</summary>
        public static bool NoWait;
        static bool Quick => NoWait || ScriptedTest;
        static int scripted = -1;
        /// <summary>The game runs a scripted test (-autotest, -prologuetest, -roadtest...): nothing waits for a key.</summary>
        public static bool ScriptedTest
        {
            get
            {
                if (scripted < 0)
                {
                    scripted = 0;
                    foreach (var a in System.Environment.GetCommandLineArgs())
                        if (a == "-autotest" || (a.StartsWith("-") && a.EndsWith("test") && a != "-titletest")) scripted = 1;
                }
                return scripted == 1;
            }
        }

        static readonly Dictionary<string, Texture2D> art = new Dictionary<string, Texture2D>();
        static readonly HashSet<string> chaptersSeen = new HashSet<string>();

        CanvasGroup group;
        RawImage picture;
        AspectRatioFitter fitter;
        RectTransform pictureRt;
        Image shade;
        Text title, subtitle, hint, tip;
        string artName;
        float zoomT;
        bool still;

        static readonly string[] Tips =
        {
            "EN LA FALANGE, CUBRIRTE CON EL ESCUDO NO TE CANSA: AGUANTA LA LINEA CON TUS COMPAÑEROS.",
            "SI ARISTODEMO CAE, LA CARTA DE LEONIDAS SE PIERDE. NO TE ALEJES DE EL.",
            "EN MEGARA, DERRIBA LAS ESCALERAS DESDE DENTRO DE LA MURALLA ANTES DE QUE SUBAN LOS PERSAS.",
            "LOS LOBOS SE LLEVAN LAS OVEJAS DEL PASTOR: AYUDALE Y TE LO AGRADECERA.",
            "UN MERCADER CON EL CARRO VOLCADO PAGA BIEN A QUIEN LE AYUDA.",
            "SI CAES HERIDO, LA ESCOLTA TE CUBRE MIENTRAS TE LEVANTAS.",
            "MANTEN PULSADO TAB PARA VER TU ESTADO Y LO QUE LLEVAS.",
            "AL CAER LA NOCHE, ACAMPAD: EL FUEGO DEVUELVE LAS FUERZAS.",
            "UN GOLPE FUERTE ROMPE LA GUARDIA DEL QUE SOLO SE CUBRE.",
            "LOS PERSAS DISPARAN NUBES DE FLECHAS: LEVANTA EL ESCUDO A TIEMPO.",
        };

        /// <summary>A painting from Resources/Art (cover, title, load_road, ch_one...), or null.</summary>
        public static Texture2D Art(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (art.TryGetValue(name, out var t) && t != null) return t;
            t = Resources.Load<Texture2D>("Art/" + name);
            if (t != null) art[name] = t;
            return t;
        }

        static ScreenCard Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("ScreenCard");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<ScreenCard>();
            Instance.Build();
            return Instance;
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            var sc = gameObject.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 1f;
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false;
            var root = (RectTransform)transform;

            var black = PS2UI.Rect(root, "Black", Color.black); PS2UI.Stretch(black);
            // the painting fills the window (cut at the sides or top, never stretched)
            var holder = new GameObject("Picture", typeof(RectTransform));
            holder.transform.SetParent(root, false);
            pictureRt = (RectTransform)holder.transform;
            pictureRt.anchorMin = pictureRt.anchorMax = pictureRt.pivot = new Vector2(0.5f, 0.5f);
            picture = holder.AddComponent<RawImage>();
            picture.raycastTarget = false;
            fitter = holder.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 1.5f;
            // the dark band under the words
            shade = PS2UI.Rect(root, "Shade", Color.white).GetComponent<Image>();
            var srt = (RectTransform)shade.transform;
            srt.anchorMin = new Vector2(0f, 0f); srt.anchorMax = new Vector2(1f, 0f); srt.pivot = new Vector2(0.5f, 0f);
            srt.sizeDelta = new Vector2(0f, 330f); srt.anchoredPosition = Vector2.zero;
            shade.sprite = Gradient();
            shade.color = new Color(0f, 0f, 0f, 0.88f);

            title = Words(root, 64, new Vector2(0, 205), new Color(1f, 0.82f, 0.36f), FontStyle.Bold);
            subtitle = Words(root, 30, new Vector2(0, 140), new Color(0.96f, 0.91f, 0.8f), FontStyle.Normal);
            tip = Words(root, 24, new Vector2(0, 70), new Color(0.85f, 0.8f, 0.7f), FontStyle.Italic);
            hint = Words(root, 24, new Vector2(0, 26), new Color(1f, 0.82f, 0.36f), FontStyle.Bold);
            hint.alignment = TextAnchor.LowerRight;
            var hrt = (RectTransform)hint.transform;
            hrt.anchorMin = hrt.anchorMax = hrt.pivot = new Vector2(1f, 0f);
            hrt.anchoredPosition = new Vector2(-48, 26);
        }

        static Text Words(RectTransform root, int size, Vector2 pos, Color c, FontStyle style)
        {
            var t = PS2UI.Text(root, "", size, TextAnchor.LowerCenter, new Vector2(0.5f, 0f), pos, new Vector2(1700, size * 2.6f), c);
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            var sh = t.GetComponent<Shadow>(); sh.effectDistance = new Vector2(2, -2);
            var ol = t.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0, 0, 0, 0.7f); ol.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        static Sprite gradient;
        /// <summary>A vertical fade, opaque at the foot and clear at the top.</summary>
        internal static Sprite Gradient()
        {
            if (gradient != null) return gradient;
            var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 64; y++) { float a = 1f - y / 63f; tex.SetPixel(0, y, new Color(1, 1, 1, a * a * (3f - 2f * a))); }
            tex.Apply();
            gradient = Sprite.Create(tex, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f));
            return gradient;
        }

        void Set(string artKey, string head, string sub, string tipLine, string hintLine)
        {
            artName = artKey;
            var t = Art(artKey);
            picture.texture = t;
            picture.color = t != null ? Color.white : Color.black;
            if (t != null) fitter.aspectRatio = t.width / (float)t.height;
            title.text = head ?? "";
            subtitle.text = sub ?? "";
            tip.text = tipLine ?? "";
            hint.text = hintLine ?? "";
            zoomT = 0f;
            Shown++;
            Debug.Log($"[ART] card {artKey}: {head} / {sub}");
        }

        void Update()
        {
            // the slow drift closer
            zoomT += Time.unscaledDeltaTime;
            float s = 1.02f + Mathf.Min(zoomT, 40f) * 0.0022f;
            pictureRt.localScale = new Vector3(s, s, 1f);
        }

        static bool AnyKey()
        {
            if (GameInput.ConfirmPressed) return true;
            var k = UnityEngine.InputSystem.Keyboard.current;
            return k != null && k.spaceKey.wasPressedThisFrame;
        }

        IEnumerator Fade(float to, float seconds)
        {
            float from = group.alpha;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            group.alpha = to;
        }

        // ------------------------------------------------------------------ loading a scene
        /// <summary>
        /// Loads <paramref name="scene"/> behind a painted card chosen for where the story goes (the pass, the road,
        /// Corinth, the town, the arena...). A chapter's first card waits for Enter.
        /// </summary>
        public static void LoadScene(string scene)
        {
            var c = Ensure();
            c.StopAllCoroutines();
            c.StartCoroutine(c.Loading(scene, -1));
        }

        /// <summary>Reloads the scene by build index (a retry: the card does not wait).</summary>
        public static void LoadScene(int buildIndex)
        {
            var c = Ensure();
            c.StopAllCoroutines();
            c.StartCoroutine(c.Loading(null, buildIndex));
        }

        /// <summary>What the next scene is, in the story: (art, title, subtitle, chapter key or null).</summary>
        static (string art, string head, string sub, string chapter) Pick(string scene)
        {
            if (scene == "Arena")
            {
                if (Gladiator.Arena.Prologue.Active)
                    return ("ch_prologue", "PROLOGO:  LAS TERMOPILAS", "AGOSTO DEL 480 A.C.  TRESCIENTOS ESPARTANOS CIERRAN EL PASO AL REY JERJES", "prologue");
                if (Gladiator.Arena.Thebes.Active)
                    return ("ch_one", "CAPITULO II:  TEBAS", "DE NOCHE, POR LA MURALLA DE BEOCIA: DOS DIAS PARA ENTRAR Y SALIR DE LA CIUDAD DE CADMO", "two");
                if (Gladiator.Arena.Chapter1.Active)
                    return ("ch_one", "CAPITULO I:  EL CAMINO A TEBAS", "DE LAS TERMOPILAS A LAS PUERTAS DE TEBAS, POR LA MONTAÑA, LAS COLINAS O LA COSTA", "one");
                if (Gladiator.Arena.Journey.Active)
                {
                    if (Gladiator.Arena.Journey.Checkpoint == 0)
                        return ("ch_one", "CAPITULO I:  EL CAMINO A ESPARTA", "LEONIDAS CONFIA SU ULTIMA CARTA A ARISTODEMO. TIENE QUE LLEGAR A ESPARTA", "one");
                    return ("load_road", "EL CAMINO A ESPARTA", "LA ESCOLTA SIGUE SU MARCHA HACIA EL SUR", null);
                }
                return ("load_arena", "LA ARENA", "EL PUBLICO ESPERA SANGRE", null);
            }
            if (scene == "Town")
            {
                if (Gladiator.Arena.Corinth.Active)
                {
                    var ci = Gladiator.Arena.Corinth.Info;
                    return (ci.Card, ci.CardTitle, ci.CardSub, ci.Name.ToLowerInvariant());
                }
                return ("load_city", "LA CIUDAD", "EL AGORA, EL LUDUS Y LAS TABERNAS", null);
            }
            if (scene == "Training") return ("load_ludus", "EL LUDUS", "SUDOR HOY, GLORIA MAÑANA", null);
            if (scene == "Creator") return ("title", "ROAD TO SPARTA", "", null);
            return ("load_road", "", "", null);
        }

        IEnumerator Loading(string scene, int buildIndex)
        {
            still = false;
            if (scene == null) scene = System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(buildIndex));
            var p = Pick(scene);
            bool hold = p.chapter != null && !chaptersSeen.Contains(p.chapter) && !Quick;
            if (p.chapter != null) chaptersSeen.Add(p.chapter);
            bool retry = buildIndex >= 0;
            if (retry && p.chapter != null) { p.head = p.head.Contains(":") ? p.head.Substring(p.head.IndexOf(':') + 1).Trim() : p.head; }
            Set(p.art, p.head, p.sub, p.chapter != null ? "" : Tips[Random.Range(0, Tips.Length)], "CARGANDO"); // a chapter tells its story; a loading screen gives a tip
            if (group.alpha < 0.99f) yield return Fade(1f, Quick ? 0.05f : 0.35f);
            yield return null; // drawn once before the loading starts

            float t0 = Time.unscaledTime;
            var op = buildIndex >= 0 ? SceneManager.LoadSceneAsync(buildIndex) : SceneManager.LoadSceneAsync(scene);
            if (op == null) { yield return Fade(0f, 0.2f); yield break; }
            op.allowSceneActivation = false;
            float minTime = Quick ? 0.3f : 1.6f;
            int dots = 0; float dotT = 0f;
            while (op.progress < 0.9f || Time.unscaledTime - t0 < minTime)
            {
                if ((dotT += Time.unscaledDeltaTime) > 0.35f) { dotT = 0f; dots = (dots + 1) % 4; hint.text = "CARGANDO" + new string('.', dots); }
                yield return null;
            }
            if (hold)
            {
                // the chapter's card waits for the player (the new scene is not running yet)
                float waited = 0f;
                hint.text = GameInput.UsingGamepad ? "(A)  CONTINUAR" : "ENTER  CONTINUAR";
                while (waited < 30f && !(waited > 0.4f && AnyKey()))
                {
                    waited += Time.unscaledDeltaTime;
                    hint.color = new Color(1f, 0.82f, 0.36f, 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(waited * 2.4f)));
                    yield return null;
                }
                hint.color = new Color(1f, 0.82f, 0.36f);
            }
            hint.text = "";
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
            yield return null; yield return null; // the new scene builds itself under the card
            yield return Fade(0f, Quick ? 0.1f : 0.7f);
            Debug.Log($"[ART] card down after {Time.unscaledTime - t0:0.0} s (held for a key: {hold})");
        }

        // ------------------------------------------------------------------ inside a scene
        /// <summary>
        /// A painted card inside the running scene (the siege begins, the night camp): the game stops under it for
        /// <paramref name="seconds"/> or until Enter, then it fades away.
        /// </summary>
        public static IEnumerator Interlude(string artKey, string head, string sub, float seconds)
        {
            var c = Ensure();
            c.StopAllCoroutines();
            c.still = false;
            c.Set(artKey, head, sub, "", "");
            var net = Gladiator.Net.NetSession.Instance;
            bool online = net != null && net.InGame; // online the game never stops: the card only passes by
            bool auto = Quick || online;
            float was = Time.timeScale;
            if (!auto) Time.timeScale = 0f;
            yield return c.Fade(1f, auto ? 0.05f : 0.5f);
            float t = 0f, hold = online ? 2.5f : auto ? 0.6f : seconds;
            while (t < hold)
            {
                t += Time.unscaledDeltaTime;
                if (t > 1f && !auto) c.hint.text = GameInput.UsingGamepad ? "(A)  CONTINUAR" : "ENTER  CONTINUAR";
                if (t > 1f && AnyKey()) break;
                yield return null;
            }
            c.hint.text = "";
            if (!auto && Time.timeScale == 0f) Time.timeScale = was > 0f ? was : 1f;
            yield return c.Fade(0f, auto ? 0.05f : 0.6f);
        }

        /// <summary>A card that stays until the next scene loads (the end of a chapter); the scene keeps its own input.</summary>
        public static void Still(string artKey, string head, string sub, string hintLine)
        {
            var c = Ensure();
            c.StopAllCoroutines();
            c.Set(artKey, head, sub, "", hintLine);
            c.still = true;
            c.StartCoroutine(c.Fade(1f, 1.2f));
        }

        void OnEnable() { SceneManager.sceneLoaded += OnLoaded; }
        void OnDisable() { SceneManager.sceneLoaded -= OnLoaded; }

        void OnLoaded(Scene s, LoadSceneMode m)
        {
            // a still card left up by a scene that was replaced without us (online): take it down
            if (still) { still = false; StopAllCoroutines(); StartCoroutine(Fade(0f, 0.6f)); }
        }
    }
}
