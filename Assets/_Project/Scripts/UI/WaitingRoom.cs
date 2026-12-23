using System;
using System.Collections.Generic;
using Gladiator.Core;
using Gladiator.Net;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Gladiator.UI
{
    /// <summary>
    /// The online waiting room (MULTIJUGADOR > ONLINE, once in a room that has not started): on the left the room's
    /// choices (the leader changes them, the others see them) and each one's own (his team or his colour, LISTO);
    /// on the right the players: by teams in three columns, EQUIPO A | SIN ASIGNAR | EQUIPO B, otherwise eight places.
    /// The leader's LISTO starts 30 seconds; when everybody is ready, or the time is up, the game starts.
    /// Keyboard (W/S, A/D, Enter, Esc) or gamepad (cross / stick, A, B).
    /// </summary>
    public class WaitingRoom : MonoBehaviour
    {
        public static WaitingRoom Instance { get; private set; }
        public static bool Open => Instance != null && Instance.root != null && Instance.root.activeSelf;

        class Row
        {
            public string Label;
            public Func<string> Value;
            public Action<int> Change;   // A / D: -1 / +1 (null: not changed here)
            public Action Activate;      // Enter
            public bool Interactive => Change != null || Activate != null;
        }

        readonly List<Row> rows = new List<Row>();
        readonly List<Text> rowTexts = new List<Text>();
        readonly List<RectTransform> rowBgs = new List<RectTransform>();
        readonly List<Text> playerTexts = new List<Text>();
        readonly List<Image> playerSwatches = new List<Image>();
        readonly Text[] columnTitles = new Text[3];
        GameObject root;
        RectTransform left, right;
        Text title, subtitle, note;
        int selected;
        int confirmKick = -1;
        int editingTeam = -1;
        string editText = "";
        float navRepeat;
        float stickY, stickX;

        const int MaxRows = 22;
        static readonly Color RowBg = new Color(0.16f, 0.11f, 0.07f, 0.85f);
        static readonly Color RowSel = new Color(0.55f, 0.36f, 0.12f, 0.95f);

        /// <summary>Puts the room up (made the first time).</summary>
        public static void Show()
        {
            if (Instance == null)
            {
                var go = new GameObject("WaitingRoom");
                DontDestroyOnLoad(go);
                Instance = go.AddComponent<WaitingRoom>();
                Instance.Build();
            }
            Instance.root.SetActive(true);
            Instance.selected = 0;
            Instance.confirmKick = -1;
            GameInput.Paused = true;
            Debug.Log("[ROOM] waiting room up");
        }

        public void Close(bool toMulti)
        {
            EndEdit(false);
            if (root != null) root.SetActive(false);
            if (PauseMenu.Instance == null || !PauseMenu.Instance.IsOpen) { GameInput.Paused = false; GameInput.SuppressFrame = Time.frameCount; }
            if (toMulti && !LobbyYard.Here && !LobbyYard.Loading && PauseMenu.Instance != null) PauseMenu.Instance.OpenMultiplayer();
            Debug.Log("[ROOM] waiting room closed");
        }

        // ------------------------------------------------------------------ UI
        void Build()
        {
            var canvasGo = new GameObject("RoomCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 520;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 896);
            scaler.matchWidthOrHeight = 1f;
            root = canvasGo;

            var dim = PS2UI.Rect(canvasGo.transform, "Dim", new Color(0.02f, 0.015f, 0.01f, 0.94f));
            PS2UI.Stretch(dim);
            title = PS2UI.Text(canvasGo.transform, "SALA DE ESPERA", 38, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -42), new Vector2(1000, 48), PS2UI.Gold);
            subtitle = PS2UI.Text(canvasGo.transform, "", 16, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -78), new Vector2(1100, 22), PS2UI.Parchment);
            var line = PS2UI.Rect(canvasGo.transform, "Line", PS2UI.Gold);
            PS2UI.Anchored(line, new Vector2(0.5f, 1f), new Vector2(0, -94), new Vector2(1160, 2));

            left = PS2UI.Anchored(PS2UI.Rect(canvasGo.transform, "Choices", PS2UI.PanelBg), new Vector2(0.5f, 1f), new Vector2(-305, -108), new Vector2(590, 644));
            right = PS2UI.Anchored(PS2UI.Rect(canvasGo.transform, "Players", PS2UI.PanelBg), new Vector2(0.5f, 1f), new Vector2(305, -108), new Vector2(590, 644));
            for (int i = 0; i < MaxRows; i++)
            {
                var bg = PS2UI.Rect(left, "Row" + i, RowBg);
                PS2UI.Anchored(bg, new Vector2(0.5f, 1f), new Vector2(0, -10 - i * 28.4f), new Vector2(566, 26));
                var t = PS2UI.Text(bg, "", 16, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(546, 26), Color.white);
                rowBgs.Add(bg);
                rowTexts.Add(t);
            }
            for (int c = 0; c < 3; c++)
                columnTitles[c] = PS2UI.Text(right, "", 17, TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(4 + c * 194, -12), new Vector2(194, 24), PS2UI.Gold);
            for (int i = 0; i < 24; i++)
            {
                var sw = PS2UI.Rect(right, "Swatch" + i, Color.white);
                PS2UI.Anchored(sw, new Vector2(0f, 1f), Vector2.zero, new Vector2(12, 12));
                playerSwatches.Add(sw.GetComponent<Image>());
                var t = PS2UI.Text(right, "", 15, TextAnchor.MiddleLeft, new Vector2(0f, 1f), Vector2.zero, new Vector2(170, 22), Color.white);
                t.horizontalOverflow = HorizontalWrapMode.Wrap; t.resizeTextForBestFit = true; t.resizeTextMinSize = 10; t.resizeTextMaxSize = 15;
                playerTexts.Add(t);
            }
            note = PS2UI.Text(canvasGo.transform, "", 15, TextAnchor.UpperCenter, new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(1180, 96), PS2UI.Parchment);
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
            note.verticalOverflow = VerticalWrapMode.Overflow;
        }

        // ------------------------------------------------------------------ the rows
        static string Arrows(string v) => "<  " + v + "  >";
        static string YesNo(bool b) => b ? "SI" : "NO";

        void BuildRows(NetSession ns)
        {
            rows.Clear();
            var r = ns.Room;
            bool host = ns.IsHost;
            bool counting = ns.CountingDown;
            Action<Action<RoomSettings>> set = host ? (Action<Action<RoomSettings>>)(f => ns.SetRoom(f)) : null;
            Action<int> Ch(Action<RoomSettings, int> f) => host ? d => set(x => f(x, d)) : (Action<int>)null;
            Func<string, string> V = s => host ? Arrows(s) : s;

            rows.Add(new Row { Label = "MODO", Value = () => V(RoomSettings.ModeNames[r.Mode]), Change = Ch((x, d) => { x.Mode = Wrap(x.Mode + d, RoomSettings.ModeNames.Length); }) });
            if (r.Mode == RoomSettings.Versus)
            {
                rows.Add(new Row { Label = "TIPO", Value = () => V(RoomSettings.KindNames[r.Kind]), Change = Ch((x, d) =>
                {
                    x.Kind = Wrap(x.Kind + d, RoomSettings.KindNames.Length);
                    x.Target = x.Kind == RoomSettings.Rounds ? 3 : 10;
                }) });
                rows.Add(new Row { Label = r.TargetLabel, Value = () => V(r.Target.ToString()), Change = Ch((x, d) => x.Target += d) });
            }
            if (r.Mode != RoomSettings.Campaign)
            {
                rows.Add(new Row { Label = "MAPA", Value = () => V(RoomSettings.MapNames[r.Map]), Change = Ch((x, d) => x.Map = Wrap(x.Map + d, RoomSettings.MapNames.Length)) });
                rows.Add(new Row { Label = "MEJORAS", Value = () => V(r.Upgrades ? "CON (EL NIVEL DE CADA UNO)" : "SIN (TODOS NIVEL 1)"), Change = Ch((x, d) => x.Upgrades = !x.Upgrades) });
            }
            else rows.Add(new Row { Label = "CAMPAÑA", Value = () => V(r.ChapterLabel), Change = Ch((x, d) => x.Chapter = Wrap(x.Chapter + d, RoomSettings.ChapterNames.Length)) });
            if (r.Mode == RoomSettings.Waves || r.ByTeams)
            {
                var duel = NetDuel.Instance;
                rows.Add(new Row { Label = "FUEGO AMIGO", Value = () => V(YesNo(NetDuel.FriendlyFire)),
                                   Change = host && duel != null ? (Action<int>)(d => duel.SetFriendlyFire(!NetDuel.FriendlyFire)) : null });
            }
            if (r.ByTeams)
            {
                for (int t = 0; t < 2; t++)
                {
                    int team = t;
                    string letter = t == 0 ? "A" : "B";
                    rows.Add(new Row
                    {
                        Label = "NOMBRE EQUIPO " + letter,
                        Value = () => editingTeam == team ? editText + ((Time.unscaledTime % 1f) < 0.55f ? "_" : " ") : r.TeamNames[team],
                        Activate = host ? (Action)(() => BeginEdit(team, r.TeamNames[team])) : null,
                    });
                    rows.Add(new Row { Label = "COLOR EQUIPO " + letter, Value = () => V(NetSession.ColorNames[r.TeamColors[team]]),
                                       Change = Ch((x, d) =>
                                       {
                                           int c = x.TeamColors[team];
                                           do c = Wrap(c + d, NetSession.ColorNames.Length); while (c == x.TeamColors[1 - team]);
                                           x.TeamColors[team] = c;
                                       }) });
                }
                rows.Add(new Row { Label = "MI LUGAR", Value = () => Arrows(TeamName(ns, ns.Local != null ? ns.Local.Team : -1)),
                                   Change = d => { var me = ns.Local; if (me != null) ns.SetTeam(me.Id, Mathf.Clamp(me.Team + d, -1, 1)); } });
            }
            else if (r.Mode != RoomSettings.Campaign)
                rows.Add(new Row { Label = "MI COLOR", Value = () => Arrows(ns.Local != null ? NetSession.ColorNames[ns.Local.Color] : "-"),
                                   Change = d => { var me = ns.Local; if (me != null) ns.SetColor(Wrap(me.Color + d, NetSession.ColorNames.Length)); } });

            // the leader: each of the others (A / D changes his team, Enter twice sends him away)
            if (host)
            {
                foreach (var p in ns.Players)
                {
                    if (p.Id == ns.LocalId) continue;
                    var pl = p;
                    rows.Add(new Row
                    {
                        Label = pl.G.Name.ToUpperInvariant(),
                        Value = () => confirmKick == pl.Id ? "ENTER OTRA VEZ: EXPULSAR" : (r.ByTeams ? Arrows(TeamName(ns, pl.Team)) + "   " : "") + "ENTER: EXPULSAR",
                        Change = r.ByTeams ? (Action<int>)(d => ns.SetTeam(pl.Id, Mathf.Clamp(pl.Team + d, -1, 1))) : null,
                        Activate = () =>
                        {
                            if (confirmKick != pl.Id) { confirmKick = pl.Id; return; }
                            confirmKick = -1;
                            ns.Kick(pl.Id);
                        },
                    });
                }
            }

            var meP = ns.Local;
            if (host)
                rows.Add(new Row { Label = counting ? "CANCELAR LA CUENTA ATRAS" : "LISTO: EMPEZAR", Value = () => counting ? Mathf.CeilToInt(ns.CountdownLeft) + " s" : "",
                                   Activate = () => ns.SetReady(!ns.CountingDown) });
            else
                rows.Add(new Row { Label = meP != null && meP.Ready ? "ESTAS LISTO (ENTER: QUITAR)" : "LISTO", Value = () => counting ? Mathf.CeilToInt(ns.CountdownLeft) + " s" : "",
                                   Activate = () => { var me = ns.Local; if (me != null) ns.SetReady(!me.Ready); } });
            rows.Add(new Row { Label = LobbyYard.Here ? "VOLVER AL PATIO" : "VOLVER AL MENU", Value = () => "", Activate = () => Close(false) });
            rows.Add(new Row { Label = host ? "CERRAR LA SALA" : "SALIR DE LA SALA", Value = () => "", Activate = () => { ns.Leave(); Close(true); } });
        }

        static int Wrap(int v, int n) => (v % n + n) % n;

        static string TeamName(NetSession ns, int team) =>
            team < 0 ? "SIN ASIGNAR" : "EQUIPO " + (team == 0 ? "A" : "B") + ": " + ns.Room.TeamNames[team].ToUpperInvariant();

        // ------------------------------------------------------------------ team names
        void BeginEdit(int team, string current)
        {
            if (editingTeam >= 0) { EndEdit(true); return; }
            editingTeam = team;
            editText = current ?? "";
            var k = Keyboard.current;
            if (k != null) k.onTextInput += OnChar;
        }

        void EndEdit(bool keep)
        {
            if (editingTeam < 0) return;
            int team = editingTeam;
            string text = editText.Trim().ToUpperInvariant();
            editingTeam = -1;
            var k = Keyboard.current;
            if (k != null) k.onTextInput -= OnChar;
            var ns = NetSession.Instance;
            if (keep && ns != null && text.Length > 0) ns.SetRoom(x => x.TeamNames[team] = text);
        }

        void OnChar(char c)
        {
            if (editingTeam < 0 || char.IsControl(c)) return;
            if (editText.Length < 16) editText += char.ToUpperInvariant(c);
        }

        // ------------------------------------------------------------------ update
        void Update()
        {
            if (!Open) return;
            var ns = NetSession.Instance;
            if (ns == null || !ns.Active) { Close(true); return; }   // the room closed under us, or we were sent away
            if (ns.Phase != NetSession.PhaseLobby) { Close(false); return; } // the game is starting
            GameInput.Paused = true;
            BuildRows(ns);
            HandleInput(ns);
            Draw(ns);
        }

        void HandleInput(NetSession ns)
        {
            var k = Keyboard.current; var g = Gamepad.current;
            if (editingTeam >= 0)
            {
                if (k != null)
                {
                    if (k.backspaceKey.wasPressedThisFrame && editText.Length > 0) editText = editText.Substring(0, editText.Length - 1);
                    if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) EndEdit(true);
                    else if (k.escapeKey.wasPressedThisFrame) EndEdit(false);
                }
                return;
            }
            float sy = g != null ? g.leftStick.ReadValue().y : 0f, sx = g != null ? g.leftStick.ReadValue().x : 0f;
            bool up = (k != null && (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame)) || (g != null && g.dpad.up.wasPressedThisFrame) || (sy > 0.6f && stickY <= 0.6f);
            bool down = (k != null && (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame)) || (g != null && g.dpad.down.wasPressedThisFrame) || (sy < -0.6f && stickY >= -0.6f);
            bool leftK = (k != null && (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame)) || (g != null && g.dpad.left.wasPressedThisFrame) || (sx < -0.6f && stickX >= -0.6f);
            bool rightK = (k != null && (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame)) || (g != null && g.dpad.right.wasPressedThisFrame) || (sx > 0.6f && stickX <= 0.6f);
            bool ok = (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) || (g != null && g.buttonSouth.wasPressedThisFrame);
            bool back = (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame);
            stickY = sy; stickX = sx;

            if (rows.Count == 0) return;
            selected = Mathf.Clamp(selected, 0, rows.Count - 1);
            if (!rows[selected].Interactive) selected = NextInteractive(selected, 1);
            if (up) { selected = NextInteractive(selected, -1); confirmKick = -1; Gladiator.Audio.AudioManager.UI("ui_move"); }
            if (down) { selected = NextInteractive(selected, 1); confirmKick = -1; Gladiator.Audio.AudioManager.UI("ui_move"); }
            var row = rows[selected];
            if ((leftK || rightK) && row.Change != null) { row.Change(leftK ? -1 : 1); Gladiator.Audio.AudioManager.UI("ui_move"); }
            if (ok && row.Activate != null) { row.Activate(); Gladiator.Audio.AudioManager.UI("ui_select"); }
            else if (ok && row.Change != null) row.Change(1);
            if (back) { Gladiator.Audio.AudioManager.UI("ui_back"); Close(false); }
        }

        int NextInteractive(int from, int dir)
        {
            for (int n = 1; n <= rows.Count; n++)
            {
                int i = Wrap(from + dir * n, rows.Count);
                if (rows[i].Interactive) return i;
            }
            return from;
        }

        void Draw(NetSession ns)
        {
            var r = ns.Room;
            var leader = ns.Players.Count > 0 ? ns.Players[0] : null;
            title.text = "SALA DE ESPERA   " + ns.Players.Count + "/" + NetSession.MaxPlayers;
            subtitle.text = (leader != null ? "LIDER (*): " + leader.G.Name.ToUpperInvariant() + "     " : "") + RoomSettings.ModeNames[r.Mode] +
                            (r.Mode == RoomSettings.Versus ? "  -  " + RoomSettings.KindNames[r.Kind] + "  -  " + r.TargetLabel + " " + r.Target : "") +
                            (r.Mode != RoomSettings.Campaign ? "  -  " + RoomSettings.MapNames[r.Map] : "  -  " + r.ChapterLabel);

            for (int i = 0; i < MaxRows; i++)
            {
                bool on = i < rows.Count;
                rowBgs[i].gameObject.SetActive(on);
                if (!on) continue;
                var row = rows[i];
                string v = row.Value != null ? row.Value() : "";
                rowTexts[i].text = row.Label + (v.Length > 0 ? ":   " + v : "");
                rowTexts[i].color = row.Interactive ? Color.white : new Color(0.75f, 0.7f, 0.6f);
                rowBgs[i].GetComponent<Image>().color = i == selected ? RowSel : RowBg;
            }

            DrawPlayers(ns);

            string why = ns.IsHost ? ns.StartBlocker() : null;
            string help = editingTeam >= 0 ? "ESCRIBE EL NOMBRE Y PULSA ENTER (ESC: DEJARLO COMO ESTABA)"
                        : "W / S  ELEGIR     A / D  CAMBIAR     ENTER  ACEPTAR     ESC  VOLVER" + (LobbyYard.Here ? " AL PATIO" : " AL MENU (SIGUES EN LA SALA)");
            string state = ns.CountingDown
                ? "EMPIEZA EN " + Mathf.CeilToInt(ns.CountdownLeft) + " s, O ANTES SI TODOS ESTAN LISTOS  (" + ns.Players.FindAll(p => p.Ready).Count + "/" + ns.Players.Count + " LISTOS)"
                : ns.IsHost ? (why ?? (r.Mode == RoomSettings.Campaign && r.Chapter != RoomSettings.Continue && r.Chapter != RoomSettings.ChapterPrologue && !string.IsNullOrEmpty(r.Saved) ? "DE CERO: TU PARTIDA GUARDADA SOLO SE REEMPLAZA SI GUARDAS.  " : "") + "CUANDO QUIERAS: LISTO, Y LOS DEMAS TIENEN 30 s PARA PONERSE LISTOS")
                            : "ESPERANDO A QUE EL LIDER PULSE LISTO";
            string ips = "";
            if (ns.IsHost)
            {
                var lines = NetSession.AddressLines();
                ips = "\nPARA UNIRSE: " + (lines.Count > 0 ? string.Join("   ", lines) : "?");
            }
            note.text = state + "\n" + help + ips;
        }

        void DrawPlayers(NetSession ns)
        {
            var r = ns.Room;
            int line = 0;
            void Put(int col, int rowIdx, NetPlayer p, string empty)
            {
                if (line >= playerTexts.Count) return;
                var t = playerTexts[line]; var sw = playerSwatches[line];
                line++;
                float x = r.ByTeams ? 10 + col * 194 : 24, y = -50 - rowIdx * 30f;
                ((RectTransform)t.transform).anchoredPosition = new Vector2(x + 20, y);
                ((RectTransform)sw.transform).anchoredPosition = new Vector2(x + 2, y - 5);
                ((RectTransform)t.transform).sizeDelta = new Vector2(r.ByTeams ? 172 : 520, 22);
                t.gameObject.SetActive(true);
                if (p == null)
                {
                    t.text = empty;
                    t.color = new Color(0.55f, 0.5f, 0.42f);
                    sw.gameObject.SetActive(false);
                    return;
                }
                t.text = p.G.Name.ToUpperInvariant() + (p.Host ? " *" : "") + (p.Id == ns.LocalId ? " (TU)" : "") + (p.Ready ? "  LISTO" : "") +
                         (!r.ByTeams && r.Mode != RoomSettings.Campaign ? "   " + NetSession.ColorNames[p.Color] : "");
                t.color = p.Ready ? PS2UI.Green : Color.white;
                sw.gameObject.SetActive(true);
                sw.color = NetSession.TeamColors[ns.ClothColorOf(p)];
            }

            if (r.ByTeams)
            {
                for (int c = 0; c < 3; c++)
                {
                    int team = c == 0 ? 0 : c == 2 ? 1 : -1;
                    columnTitles[c].gameObject.SetActive(true);
                    columnTitles[c].text = team < 0 ? "SIN ASIGNAR" : r.TeamNames[team].ToUpperInvariant();
                    columnTitles[c].color = team < 0 ? PS2UI.Parchment : NetSession.TeamColors[r.TeamColors[team]] == NetSession.TeamColors[4] ? PS2UI.Parchment : NetSession.TeamColors[r.TeamColors[team]];
                    var members = ns.Players.FindAll(p => p.Team == team);
                    int slots = team < 0 ? members.Count : Mathf.Max(4, members.Count);
                    for (int i = 0; i < slots; i++) Put(c, i, i < members.Count ? members[i] : null, "· libre ·");
                }
            }
            else
            {
                columnTitles[0].gameObject.SetActive(true);
                columnTitles[0].text = "JUGADORES";
                columnTitles[0].color = PS2UI.Gold;
                columnTitles[1].gameObject.SetActive(false);
                columnTitles[2].gameObject.SetActive(false);
                for (int i = 0; i < NetSession.MaxPlayers; i++) Put(0, i, i < ns.Players.Count ? ns.Players[i] : null, (i + 1) + ".  · libre ·");
            }
            for (int i = line; i < playerTexts.Count; i++) { playerTexts[i].gameObject.SetActive(false); playerSwatches[i].gameObject.SetActive(false); }
        }

        void OnDestroy() { if (Instance == this) Instance = null; var k = Keyboard.current; if (k != null) k.onTextInput -= OnChar; }
    }
}
