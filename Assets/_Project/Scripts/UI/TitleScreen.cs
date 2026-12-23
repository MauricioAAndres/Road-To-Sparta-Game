using System.Collections;
using System.Collections.Generic;
using Gladiator.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Gladiator.UI
{
    /// <summary>
    /// The game's front: the cover (the messenger running from the pass, the name of the game, "PULSA ENTER"), then
    /// the title screen (the phalanx over the sea at dusk) with the menu: continue with the saved hoplite, the two
    /// campaigns, make a new character, quit. Shown once when the game opens, over the creator's room.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        /// <summary>The title is on the screen (the creator waits under it).</summary>
        public static bool Open { get; private set; }
        static bool shownThisRun;

        public enum Stage { Cover, Menu, Leaving }
        public Stage Now { get; private set; }

        public class Entry { public string Label; public System.Action Act; public int Slot = -1; }
        readonly List<Entry> entries = new List<Entry>();
        readonly List<Text> rows = new List<Text>();
        int sel;

        CanvasGroup group, coverGroup, menuGroup;
        RawImage coverPic, menuPic;
        RectTransform coverRt, menuRt;
        Text press, logoA, logoB, help;
        float t, menuT;

        System.Action onContinue, onCreate, onPrologue, onRoad, onOptions, onOnline;
        bool hasSave, confirmNew, confirmNew2, confirmNew3;

        /// <summary>Puts the title up (once per run; never in the scripted tests unless asked with -titletest).
        /// <paramref name="onRoad"/> starts or continues chapter I (its save decides); <paramref name="onOptions"/>: OPCIONES.</summary>
        public static TitleScreen Show(bool hasSave, System.Action onContinue, System.Action onCreate, System.Action onPrologue, System.Action onRoad, System.Action onOptions = null, System.Action onOnline = null)
        {
            bool test = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-titletest") >= 0;
            bool slotTest = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-slottest") >= 0;
            if (shownThisRun || (ScreenCard.ScriptedTest && !test && !slotTest)) return null;
            shownThisRun = true;
            Gladiator.Arena.SplitScreen.Stop(); // the title is back: one player again
            var go = new GameObject("TitleScreen");
            var ts = go.AddComponent<TitleScreen>();
            ts.hasSave = hasSave;
            ts.onContinue = onContinue; ts.onCreate = onCreate; ts.onPrologue = onPrologue; ts.onRoad = onRoad; ts.onOptions = onOptions; ts.onOnline = onOnline;
            ts.Build();
            if (slotTest && FindAnyObjectByType<SlotAutoTest>() == null)
            {
                var sg = new GameObject("SlotAutoTest");
                DontDestroyOnLoad(sg);
                sg.AddComponent<SlotAutoTest>();
            }
            if (test)
            {
                ScreenCard.NoWait = true;
                var tg = new GameObject("TitleAutoTest");
                DontDestroyOnLoad(tg);
                tg.AddComponent<TitleAutoTest>().Init(ts);
            }
            return ts;
        }

        /// <summary>Lets the title come up again in this run (the creator finished, a campaign ended, "main menu").</summary>
        public static void AllowAgain() => shownThisRun = false;

        /// <summary>Back to the title from anywhere: the first scene, with the title over it.</summary>
        public static void BackToTitle()
        {
            AllowAgain();
            Time.timeScale = 1f;
            ScreenCard.LoadScene(TitleScene);
        }
        public const string TitleScene = "Creator";
        const string SplitDuel = "VERSUS", SplitCoop = "OLEADAS";

        void Build()
        {
            Open = true;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 800;
            var sc = gameObject.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 1f;
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            var root = (RectTransform)transform;
            var black = PS2UI.Rect(root, "Black", Color.black); PS2UI.Stretch(black);

            // the menu's painting under the cover's: the cover fades away to show it
            menuGroup = Layer(root, "Menu", "title", out menuPic, out menuRt);
            coverGroup = Layer(root, "Cover", "cover", out coverPic, out coverRt);

            // the cover: a dark veil at the top for the name, "PULSA ENTER" at the foot
            var veil = PS2UI.Rect(coverGroup.transform, "Veil", new Color(0, 0, 0, 0.75f)).GetComponent<Image>();
            veil.sprite = ScreenCard.Gradient();
            var vrt = (RectTransform)veil.transform;
            vrt.anchorMin = new Vector2(0, 1); vrt.anchorMax = new Vector2(1, 1); vrt.pivot = new Vector2(0.5f, 1f);
            vrt.sizeDelta = new Vector2(0, 420); vrt.anchoredPosition = Vector2.zero; vrt.localScale = new Vector3(1, -1, 1);
            var foot = PS2UI.Rect(coverGroup.transform, "Foot", new Color(0, 0, 0, 0.7f)).GetComponent<Image>();
            foot.sprite = ScreenCard.Gradient();
            var frt = (RectTransform)foot.transform;
            frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(1, 0); frt.pivot = new Vector2(0.5f, 0f);
            frt.sizeDelta = new Vector2(0, 220); frt.anchoredPosition = Vector2.zero;

            logoA = Words(coverGroup.transform, "ROAD TO SPARTA", 104, new Vector2(0.5f, 1f), new Vector2(0, -70), new Color(1f, 0.8f, 0.32f), FontStyle.Bold);
            logoB = Words(coverGroup.transform, "LAS TERMOPILAS  ·  480 A.C.", 34, new Vector2(0.5f, 1f), new Vector2(0, -205), new Color(0.97f, 0.9f, 0.78f), FontStyle.Normal);
            press = Words(coverGroup.transform, "", 34, new Vector2(0.5f, 0f), new Vector2(0, 70), new Color(1f, 0.88f, 0.55f), FontStyle.Bold);

            // the menu: the name small at the top, the choices in the calm sky and sea
            var mveil = PS2UI.Rect(menuGroup.transform, "Veil", new Color(0, 0, 0, 0.7f)).GetComponent<Image>();
            mveil.sprite = ScreenCard.Gradient();
            var mvrt = (RectTransform)mveil.transform;
            mvrt.anchorMin = new Vector2(0, 1); mvrt.anchorMax = new Vector2(1, 1); mvrt.pivot = new Vector2(0.5f, 1f);
            mvrt.sizeDelta = new Vector2(0, 300); mvrt.anchoredPosition = Vector2.zero; mvrt.localScale = new Vector3(1, -1, 1);
            Words(menuGroup.transform, "ROAD TO SPARTA", 72, new Vector2(0.5f, 1f), new Vector2(0, -50), new Color(1f, 0.8f, 0.32f), FontStyle.Bold);
            panel = PS2UI.Rect(menuGroup.transform, "Panel", new Color(0.05f, 0.03f, 0.02f, 0.62f));
            PS2UI.Anchored(panel, new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(620, 0));
            var gold = PS2UI.Rect(panel, "Line", new Color(1f, 0.8f, 0.32f, 0.8f)); PS2UI.Anchored(gold, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(620, 3));
            var gold2 = PS2UI.Rect(panel, "Line", new Color(1f, 0.8f, 0.32f, 0.8f)); PS2UI.Anchored(gold2, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(620, 3));
            help = Words(menuGroup.transform, "", 24, new Vector2(0.5f, 0f), new Vector2(0, 75), new Color(0.9f, 0.85f, 0.72f), FontStyle.Normal);
            ShowPage(MenuPage.Main);
            menuGroup.alpha = 0f;
            Now = Stage.Cover;
            Debug.Log($"[TITLE] cover up ({entries.Count} choices, save={hasSave})");
        }

        /// <summary>The menu's pages: the main one (CAMPAÑA, MULTIJUGADOR, PERSONAJES, OPCIONES, SALIR) and those under it:
        /// CAMPAÑA > SOLITARIO or PANTALLA DIVIDIDA > CONTINUAR, CAPITULOS (> PROLOGO, CAPITULO I, CAPITULO II), TUTORIAL;
        /// MULTIJUGADOR > ONLINE, PANTALLA DIVIDIDA (> VERSUS, OLEADAS).</summary>
        public enum MenuPage { Main, Campaign, Solo, SplitCampaign, Chapters, Multi, Split, Characters, SplitChapters }
        public MenuPage Page { get; private set; }
        RectTransform panel;

        /// <summary>Each page's parent, and the choice on it that opens the page (VOLVER / ESC / (B) goes there).</summary>
        static (MenuPage page, int choice) Parent(MenuPage p) =>
            p == MenuPage.Chapters ? (MenuPage.Solo, 1) :
            p == MenuPage.SplitChapters ? (MenuPage.SplitCampaign, 1) :
            p == MenuPage.Solo ? (MenuPage.Campaign, 0) :
            p == MenuPage.SplitCampaign ? (MenuPage.Campaign, 1) :
            p == MenuPage.Split ? (MenuPage.Multi, 1) :
            p == MenuPage.Multi ? (MenuPage.Main, 1) :
            p == MenuPage.Characters ? (MenuPage.Main, 2) : (MenuPage.Main, 0);

        /// <summary>Puts a page's choices in the panel (the first one chosen, or <paramref name="select"/>).</summary>
        public void ShowPage(MenuPage p, int select = 0)
        {
            Page = p;
            foreach (var r in rows) if (r != null) Destroy(r.gameObject);
            rows.Clear();
            entries.Clear();
            switch (p)
            {
                case MenuPage.Main:
                    entries.Add(new Entry { Label = "CAMPAÑA", Act = () => ShowPage(MenuPage.Campaign) });
                    entries.Add(new Entry { Label = "MULTIJUGADOR", Act = () => ShowPage(MenuPage.Multi) });
                    entries.Add(new Entry { Label = "PERSONAJES", Act = () => ShowPage(MenuPage.Characters, Gladiator.Character.CharacterSlots.Active) });
                    if (onOptions != null) entries.Add(new Entry { Label = "OPCIONES", Act = () => Leave(onOptions) });
                    entries.Add(new Entry { Label = "SALIR", Act = () => { Debug.Log("[TITLE] quit"); Application.Quit(); } });
                    break;
                case MenuPage.Campaign:
                    // the story alone, or two on one screen
                    entries.Add(new Entry { Label = "SOLITARIO", Act = () => ShowPage(MenuPage.Solo) });
                    entries.Add(new Entry { Label = "PANTALLA DIVIDIDA", Act = () => ShowPage(MenuPage.SplitCampaign) });
                    break;
                case MenuPage.SplitCampaign:
                    // the campaign for two on one screen (chapter I for now): player 1 on the keyboard and mouse, player 2 on a gamepad
                    entries.Add(new Entry { Label = "CONTINUAR", Act = () =>
                    {
                        if (Gladiator.Progression.ChapterSave.HasChapter1) Leave(() => Gladiator.Arena.SplitScreen.StartChapter1(onRoad));
                        else help.text = "TODAVIA NO HAY PARTIDA DEL CAPITULO I: EMPIEZALO DESDE CAPITULOS";
                    } });
                    entries.Add(new Entry { Label = "CAPITULOS", Act = () => ShowPage(MenuPage.SplitChapters) });
                    entries.Add(new Entry { Label = "TUTORIAL", Act = () => help.text = "EL TUTORIAL LLEGA PRONTO" });
                    break;
                case MenuPage.SplitChapters:
                    // two on one screen: chapter I; the others still to come
                    entries.Add(new Entry { Label = "PROLOGO", Act = () => help.text = "EL PROLOGO EN PANTALLA DIVIDIDA LLEGA PRONTO" });
                    entries.Add(new Entry { Label = "CAPITULO I", Act = () =>
                    {
                        if (Gladiator.Progression.ChapterSave.HasChapter1 && !confirmNew)
                        {
                            confirmNew = true;
                            help.text = "YA TIENES UNA PARTIDA: PULSA OTRA VEZ PARA EMPEZAR DE CERO (O VUELVE Y ELIGE CONTINUAR)";
                            return;
                        }
                        if (Gladiator.Progression.ChapterSave.HasChapter1)
                        {
                            Gladiator.Progression.ChapterSave.ClearChapter1();
                            Gladiator.Progression.Blessings.ForgetArtemis();
                        }
                        Leave(() => Gladiator.Arena.SplitScreen.StartChapter1(onRoad));
                    } });
                    entries.Add(new Entry { Label = "CAPITULO II", Act = () => help.text = "EL CAPITULO II EN PANTALLA DIVIDIDA LLEGA PRONTO" });
                    break;
                case MenuPage.Solo:
                    entries.Add(new Entry { Label = "CONTINUAR", Act = () =>
                    {
                        int last = Gladiator.Progression.ChapterSave.Last; // (the chapter saved last)
                        if (last == 3) Leave(() => Gladiator.Arena.Chapter3.Continue());
                        else if (last == 2) Leave(() => Gladiator.Arena.Thebes.Continue());
                        else if (last == 1) Leave(onRoad);
                        else help.text = "TODAVIA NO HAY PARTIDA GUARDADA: EMPIEZA EL CAPITULO I";
                    } });
                    entries.Add(new Entry { Label = "CAPITULOS", Act = () => ShowPage(MenuPage.Chapters) });
                    entries.Add(new Entry { Label = "TUTORIAL", Act = () => help.text = "EL TUTORIAL LLEGA PRONTO" });
                    break;
                case MenuPage.Chapters:
                    AddChapters();
                    break;
                case MenuPage.Multi:
                    // the room on the net (the host chooses a chapter or the arena there)
                    entries.Add(new Entry { Label = "ONLINE", Act = () =>
                    {
                        if (onOnline != null) Leave(onOnline);
                        else help.text = "EL MULTIJUGADOR ONLINE NO ESTA DISPONIBLE DESDE AQUI";
                    } });
                    entries.Add(new Entry { Label = "PANTALLA DIVIDIDA", Act = () => ShowPage(MenuPage.Split) });
                    break;
                case MenuPage.Characters:
                    // up to four characters: an empty slot is PERSONAJE N, a made one shows his name
                    for (int i = 0; i < Gladiator.Character.CharacterSlots.Count; i++)
                    {
                        int slot = i;
                        entries.Add(new Entry { Label = Gladiator.Character.CharacterSlots.Label(slot), Slot = slot, Act = () =>
                        {
                            Gladiator.Character.CharacterSlots.Editing = slot;
                            Leave(onCreate);
                        } });
                    }
                    break;
                case MenuPage.Split:
                    // two players on one screen, split down the middle: keyboard and mouse on the left, a gamepad on the right
                    entries.Add(new Entry { Label = SplitDuel, Act = () => Leave(() => Gladiator.Arena.SplitScreen.Start(false)) });
                    entries.Add(new Entry { Label = SplitCoop, Act = () => Leave(() => Gladiator.Arena.SplitScreen.Start(true)) });
                    break;
            }
            if (p != MenuPage.Main) entries.Add(new Entry { Label = BackLabel, Act = Back });
            const float rowH = 62f;
            panel.sizeDelta = new Vector2(620, entries.Count * rowH + 40f);
            for (int i = 0; i < entries.Count; i++)
                rows.Add(Words(panel, entries[i].Label, 38, new Vector2(0.5f, 1f), new Vector2(0, -20 - rowH * 0.5f - i * rowH + 22f), Color.white, FontStyle.Bold));
            sel = Mathf.Clamp(select, 0, entries.Count - 1);
            Refresh();
            if (Now == Stage.Menu) Debug.Log($"[TITLE] page {p}: {string.Join(" | ", System.Linq.Enumerable.Select(entries, e => e.Label))}");
        }

        /// <summary>Straight to the list of characters (back from the creator), on <paramref name="slot"/>.</summary>
        public void ShowCharacters(int slot)
        {
            ToMenu();
            ShowPage(MenuPage.Characters, slot);
        }

        /// <summary>From a page under the main one, back to it (on the choice that opened it).</summary>
        public void Back()
        {
            if (Page == MenuPage.Main) return;
            var up = Parent(Page);
            ShowPage(up.page, up.choice);
        }

        const string BackLabel = "VOLVER";

        /// <summary>CAPITULOS: PROLOGO, CAPITULO I, CAPITULO II, CAPITULO III (CONTINUAR is on the page above).</summary>
        void AddChapters()
        {
            entries.Add(new Entry { Label = "PROLOGO", Act = () => Leave(onPrologue) });
            entries.Add(new Entry { Label = "CAPITULO I", Act = () =>
            {
                // a chapter I under way: the first press warns, the second starts it from the beginning
                if (Gladiator.Progression.ChapterSave.HasChapter1 && !confirmNew)
                {
                    confirmNew = true;
                    help.text = "YA TIENES UNA PARTIDA: PULSA OTRA VEZ PARA EMPEZAR DE CERO (O VUELVE Y ELIGE CONTINUAR)";
                    return;
                }
                if (Gladiator.Progression.ChapterSave.HasChapter1)
                {
                    Gladiator.Progression.ChapterSave.ClearChapter1();
                    Gladiator.Progression.Blessings.ForgetArtemis();
                }
                Leave(onRoad);
            } });
            // chapter II, always: a new one from the wall, Pantites and his three below the rope (a game of it under way:
            // the first press warns, the second starts it again; CONTINUAR goes on with it)
            entries.Add(new Entry { Label = "CAPITULO II", Act = () =>
            {
                if (Gladiator.Progression.ChapterSave.HasChapter2 && !confirmNew2)
                {
                    confirmNew2 = true;
                    help.text = "YA TIENES UNA PARTIDA EN TEBAS: PULSA OTRA VEZ PARA EMPEZAR DESDE LA MURALLA (O VUELVE Y ELIGE CONTINUAR)";
                    return;
                }
                Leave(() => Gladiator.Arena.Thebes.FromMenu());
            } });
            // chapter III: from the Electra gate (a game of it under way: the first press warns)
            entries.Add(new Entry { Label = "CAPITULO III", Act = () =>
            {
                if (Gladiator.Progression.ChapterSave.HasChapter3 && !confirmNew3)
                {
                    confirmNew3 = true;
                    help.text = "YA TIENES UNA PARTIDA EN EL CITERON: PULSA OTRA VEZ PARA EMPEZAR DE CERO (O VUELVE Y ELIGE CONTINUAR)";
                    return;
                }
                Leave(() => Gladiator.Arena.Chapter3.FromMenu());
            } });
        }

        static CanvasGroup Layer(RectTransform root, string name, string artKey, out RawImage pic, out RectTransform picRt)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(root, false);
            PS2UI.Stretch((RectTransform)go.transform);
            var g = go.AddComponent<CanvasGroup>();
            var holder = new GameObject("Picture", typeof(RectTransform));
            holder.transform.SetParent(go.transform, false);
            picRt = (RectTransform)holder.transform;
            picRt.anchorMin = picRt.anchorMax = picRt.pivot = new Vector2(0.5f, 0.5f);
            pic = holder.AddComponent<RawImage>();
            pic.raycastTarget = false;
            var tex = ScreenCard.Art(artKey);
            pic.texture = tex;
            pic.color = tex != null ? Color.white : Color.black;
            var fit = holder.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = tex != null ? tex.width / (float)tex.height : 1.5f;
            return g;
        }

        static Text Words(Transform parent, string s, int size, Vector2 anchor, Vector2 pos, Color c, FontStyle style)
        {
            var t = PS2UI.Text(parent, s, size, TextAnchor.MiddleCenter, anchor, pos, new Vector2(1800, size * 1.6f), c);
            ((RectTransform)t.transform).pivot = new Vector2(0.5f, 1f);
            t.fontStyle = style;
            t.GetComponent<Shadow>().effectDistance = new Vector2(3, -3);
            var ol = t.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0, 0, 0, 0.8f); ol.effectDistance = new Vector2(2, -2);
            return t;
        }

        void Refresh()
        {
            for (int i = 0; i < rows.Count; i++)
            {
                bool on = i == sel;
                rows[i].text = on ? "›  " + entries[i].Label + "  ‹" : entries[i].Label;
                rows[i].color = on ? new Color(1f, 0.82f, 0.32f) : new Color(0.93f, 0.88f, 0.78f, 0.85f);
                rows[i].fontSize = on ? 40 : 36;
            }
            confirmNew = false; confirmNew2 = false; confirmNew3 = false;
            help.text = GameInput.UsingGamepad ? "(CRUCETA) ELEGIR      (A) ACEPTAR" + (Page != MenuPage.Main ? "      (B) VOLVER" : "") : "W / S  ELEGIR      ENTER  ACEPTAR" + (Page != MenuPage.Main ? "      ESC  VOLVER" : "");
            if (sel < entries.Count && entries[sel].Slot >= 0)
            {
                int s = entries[sel].Slot;
                help.text = Gladiator.Character.CharacterSlots.Has(s)
                    ? "ENTER  CAMBIAR A " + entries[sel].Label.Split(new[] { "   NV " }, System.StringSplitOptions.None)[0] + (s == Gladiator.Character.CharacterSlots.Active ? "   (EL QUE JUEGAS AHORA)" : "") + "      ESC  VOLVER"
                    : "ENTER  CREAR UN PERSONAJE NUEVO      ESC  VOLVER";
            }
            if (sel < entries.Count && (entries[sel].Label == SplitDuel || entries[sel].Label == SplitCoop))
                help.text = (entries[sel].Label == SplitDuel ? "2 JUGADORES, UNO CONTRA OTRO" : "2 JUGADORES CONTRA LAS OLEADAS") + ":  JUGADOR 1 TECLADO Y RATON (IZQUIERDA),  JUGADOR 2 MANDO (DERECHA)";
        }

        /// <summary>The cover gives way to the menu.</summary>
        public void ToMenu()
        {
            if (Now != Stage.Cover) return;
            Now = Stage.Menu;
            menuT = 0f;
            Debug.Log("[TITLE] menu");
        }

        public IReadOnlyList<Entry> Entries => entries;
        public int Selected => sel;
        public void Select(int i) { sel = Mathf.Clamp(i, 0, entries.Count - 1); Refresh(); }
        public void Accept()
        {
            if (Now != Stage.Menu) return;
            Debug.Log("[TITLE] chose " + entries[sel].Label);
            entries[sel].Act?.Invoke();
        }

        void Leave(System.Action then)
        {
            if (Now == Stage.Leaving) return;
            Now = Stage.Leaving;
            StartCoroutine(LeaveRoutine(then));
        }

        IEnumerator LeaveRoutine(System.Action then)
        {
            bool toCreator = then == onCreate || then == onOnline; // these stay in this scene: fade out first
            if (!toCreator)
            {
                // a scene is coming: its card takes over from here
                then?.Invoke();
                for (float k = 0f; k < 0.5f; k += Time.unscaledDeltaTime) yield return null;
                Close();
                yield break;
            }
            for (float k = 0f; k < 0.6f; k += Time.unscaledDeltaTime) { group.alpha = 1f - k / 0.6f; yield return null; }
            Close();
            then?.Invoke();
        }

        void Close()
        {
            Open = false;
            Destroy(gameObject);
        }

        void OnDestroy() { if (Open) Open = false; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;
            if (Now != Stage.Leaving) group.alpha = Mathf.Min(1f, t / 1.2f); // up out of the black
            float s1 = 1.03f + Mathf.Min(t, 60f) * 0.0018f;
            coverRt.localScale = new Vector3(s1, s1, 1f);
            menuRt.localScale = new Vector3(1.03f + Mathf.Min(menuT, 60f) * 0.0015f, 1.03f + Mathf.Min(menuT, 60f) * 0.0015f, 1f);

            if (Now == Stage.Cover)
            {
                press.text = t > 1.2f ? (GameInput.UsingGamepad ? "PULSA  START" : "PULSA  ENTER") : "";
                press.color = new Color(1f, 0.88f, 0.55f, 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t * 2.2f)));
                if (t > 0.6f && (GameInput.ConfirmPressed || Any())) ToMenu();
                return;
            }
            menuT += dt;
            coverGroup.alpha = Mathf.Max(0f, 1f - menuT / 0.8f);
            menuGroup.alpha = Mathf.Min(1f, menuT / 0.8f);
            if (Now != Stage.Menu || menuT < 0.3f) return;
            if (GameInput.MenuUpPressed) { sel = (sel + entries.Count - 1) % entries.Count; Refresh(); Audio.AudioManager.Flat2D("ui_move", 0.5f); }
            if (GameInput.MenuDownPressed) { sel = (sel + 1) % entries.Count; Refresh(); Audio.AudioManager.Flat2D("ui_move", 0.5f); }
            if (GameInput.ConfirmPressed) { Audio.AudioManager.Flat2D("ui_select", 0.7f); Accept(); }
            else if (Page != MenuPage.Main && GameInput.BackPressed) { Audio.AudioManager.Flat2D("ui_move", 0.5f); Back(); }
        }

        static bool Any()
        {
            var k = UnityEngine.InputSystem.Keyboard.current;
            var g = UnityEngine.InputSystem.Gamepad.current;
            return (k != null && k.spaceKey.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame);
        }
    }

    /// <summary>-titletest: photographs the cover, the menu and the first chapter card, then quits.</summary>
    public class TitleAutoTest : MonoBehaviour
    {
        TitleScreen ts;
        public void Init(TitleScreen t) { ts = t; StartCoroutine(Run()); }

        static void Log(string s) => Debug.Log("[TITLETEST] " + s);

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string dir = System.IO.Path.GetDirectoryName(Application.dataPath);
            string path = System.IO.Path.Combine(dir, "autotest_title_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        int Pick(string label)
        {
            for (int i = 0; i < ts.Entries.Count; i++) if (ts.Entries[i].Label.Contains(label)) return i;
            Log("FAIL no choice " + label);
            return 0;
        }

        /// <summary>Chooses <paramref name="label"/> (a page under it opens) and photographs the page.</summary>
        IEnumerator Open(string label, string shot)
        {
            ts.Select(Pick(label));
            ts.Accept();
            yield return Wait(0.3f);
            Log($"{label} > page {ts.Page}: {string.Join(" | ", System.Linq.Enumerable.Select(ts.Entries, e => e.Label))}");
            yield return Shot(shot);
        }

        IEnumerator Run()
        {
            yield return Wait(2.5f);
            Log($"cover open={TitleScreen.Open} stage={ts.Now}");
            yield return Shot("01_portada");
            ts.ToMenu();
            yield return Wait(1.5f);
            Log($"menu: {string.Join(" | ", System.Linq.Enumerable.Select(ts.Entries, e => e.Label))}");
            yield return Shot("02_titulo");
            // MULTIJUGADOR > PANTALLA DIVIDIDA, then back twice
            yield return Open("MULTIJUGADOR", "02b_multijugador");
            yield return Open("PANTALLA DIVIDIDA", "02c_pantalla_dividida");
            ts.Back();
            yield return null;
            Log($"back: page={ts.Page} selected={ts.Entries[ts.Selected].Label}");
            ts.Back();
            yield return null;
            Log($"back: page={ts.Page} selected={ts.Entries[ts.Selected].Label}");
            // CAMPAÑA > SOLITARIO > CAPITULOS > PROLOGO
            yield return Open("CAMPAÑA", "02d_campana");
            yield return Open("PANTALLA DIVIDIDA", "02d_campana_dividida");
            ts.Back();
            yield return null;
            Log($"back: page={ts.Page} selected={ts.Entries[ts.Selected].Label}");
            yield return Open("SOLITARIO", "02d_solitario");
            yield return Open("CAPITULOS", "02e_capitulos");
            // loading cards with a saying and a tip
            foreach (var sc in new[] { "Town", "Training" })
            {
                ScreenCard.TestCard(sc);
                yield return Wait(0.4f);
                yield return Shot("02f_carga_" + sc.ToLowerInvariant());
            }
            ScreenCard.TestCard(null);
            ts.Select(Pick("PROLOGO"));
            ts.Accept();
            // the prologue's card (in the tests it does not wait for Enter)
            yield return Wait(0.5f);
            Log($"card up={ScreenCard.Showing} art={ScreenCard.ArtName}");
            yield return Shot("03_capitulo");
            yield return Wait(6f);
            Log($"scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} card={ScreenCard.Showing} title={TitleScreen.Open}");
            // a speaker with a painted portrait
            var hud = FindAnyObjectByType<GameHUD>();
            if (hud != null) hud.ShowMessage("LEONIDAS: ESPARTANOS, ESTA NOCHE CENAREMOS EN EL HADES.", 6f);
            yield return Wait(1.5f);
            Log($"dialogue speaker={(hud != null && hud.Dialogue != null ? hud.Dialogue.Speaker : "-")} portrait={DialogueBox.PortraitShown}");
            yield return Shot("04_retrato");
            {
                // turn the camera hard while the line is up: the portrait stays in its frame
                var hdObj = GameObject.Find("DialoguePortraitHD");
                var hdRt = hdObj != null ? hdObj.transform.GetChild(0) as RectTransform : null;
                Vector2 before = hdRt != null ? hdRt.anchoredPosition : Vector2.zero;
                var cam = FindAnyObjectByType<Gladiator.Arena.ArenaCamera>();
                float maxMove = 0f;
                for (int i = 0; i < 30 && cam != null; i++)
                {
                    cam.Yaw += 6f;
                    yield return null;
                    if (hdRt != null) maxMove = Mathf.Max(maxMove, (hdRt.anchoredPosition - before).magnitude);
                }
                Log($"camera turned 180 deg: portrait moved at most {maxMove:0.0} px (expected 0)");
            }
            yield return Wait(9f); // the line is over: the box and its portrait are gone
            var hd = GameObject.Find("DialoguePortraitHD");
            Log($"after the line: box visible={(hud != null && hud.Dialogue != null && hud.Dialogue.Visible)} (expected False) portrait shown={DialogueBox.PortraitShown} (expected False) portrait object active={(hd != null && hd.activeInHierarchy)} (expected False)");
            yield return Shot("05_sin_retrato");
            Log("DONE");
            Application.Quit(0);
        }
    }

    /// <summary>
    /// "-slottest": TITLE > PERSONAJES: the four slots; an empty one opened in the creator and left with Esc (nothing
    /// kept), then made with a name: the list shows it. Uses slots of its own (the player's are not touched).
    /// Lines start with "[SLOTTEST]".
    /// </summary>
    public class SlotAutoTest : MonoBehaviour
    {
        static void Log(string s) => Debug.Log("[SLOTTEST] " + s);
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }
        int fails;
        void Check(bool ok, string what) { if (!ok) fails++; Log((ok ? "ok   " : "FAIL ") + what); }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_slots_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        static string List(TitleScreen ts) => string.Join(" | ", System.Linq.Enumerable.Select(ts.Entries, e => e.Label));

        IEnumerator Start()
        {
            Gladiator.Character.CharacterSlots.ClearTestSlots();
            yield return Wait(2.5f);
            var ts = FindAnyObjectByType<TitleScreen>();
            if (ts == null) { Log("FAIL no title"); Application.Quit(1); yield break; }
            ts.ToMenu();
            yield return Wait(1.5f);
            for (int i = 0; i < ts.Entries.Count; i++) if (ts.Entries[i].Label == "PERSONAJES") ts.Select(i);
            ts.Accept();
            yield return Wait(0.4f);
            Log("list: " + List(ts));
            Check(ts.Page == TitleScreen.MenuPage.Characters && ts.Entries.Count == 5 && ts.Entries[1].Label == "PERSONAJE 2", "four empty slots and VOLVER");
            yield return Shot("01_lista");

            // PERSONAJE 2: into the creator, then Esc (nothing kept)
            ts.Select(1);
            ts.Accept();
            yield return Wait(1.5f);
            var creator = FindAnyObjectByType<Gladiator.Character.CreatorBootstrap>();
            Check(creator != null && !TitleScreen.Open && Gladiator.Character.CharacterSlots.Editing == 1, "slot 2 open in the creator");
            yield return Shot("02_creador");
            creator.SendMessage("CancelEdit");
            yield return Wait(1.5f);
            ts = FindAnyObjectByType<TitleScreen>();
            Check(ts != null && ts.Page == TitleScreen.MenuPage.Characters && !Gladiator.Character.CharacterSlots.Has(1), "Esc: back to the list, slot 2 still empty");
            Check(PauseMenu.Instance == null || !PauseMenu.Instance.IsOpen, "no pause menu over the creator");

            // again, and this time made with a name
            ts.Select(1);
            ts.Accept();
            yield return Wait(1.5f);
            creator.Look.Name = "Leonidas";
            creator.Finish();
            yield return Wait(1.5f);
            ts = FindAnyObjectByType<TitleScreen>();
            Log("list: " + (ts != null ? List(ts) : "-"));
            int lvl = Gladiator.Progression.Experience.Level; // (the gathered experience goes with the first one made)
            Check(ts != null && ts.Page == TitleScreen.MenuPage.Characters && ts.Entries[1].Label == "LEONIDAS   NV " + lvl && ts.Selected == 1, $"slot 2 now says LEONIDAS   NV {lvl}");
            Check(Gladiator.Character.CharacterSlots.Active == 1, "LEONIDAS is the one played");
            yield return Shot("03_lista_con_nombre");

            // a second character: he starts at level 1, and Leonidas keeps his
            ts.Select(2);
            ts.Accept();
            yield return Wait(1.5f);
            creator.Look.Name = "Gorgo";
            creator.Finish();
            yield return Wait(1.5f);
            ts = FindAnyObjectByType<TitleScreen>();
            Log("list: " + (ts != null ? List(ts) : "-"));
            Check(ts != null && ts.Entries[2].Label == "GORGO   NV 1" && ts.Entries[1].Label == "LEONIDAS   NV " + lvl, "GORGO at level 1, LEONIDAS keeps his level");
            Check(Gladiator.Progression.Experience.Level == 1, "the level in play is Gorgo's");
            yield return Shot("04_dos_personajes");

            Gladiator.Character.CharacterSlots.ClearTestSlots();
            Log(fails == 0 ? "DONE PASS" : "DONE FAIL " + fails);
            Application.Quit(fails == 0 ? 0 : 1);
        }
    }
}
