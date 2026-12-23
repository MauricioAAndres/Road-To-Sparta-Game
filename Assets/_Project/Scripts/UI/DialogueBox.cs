using System.Collections.Generic;
using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using SK = Gladiator.Character.SomaSkeleton;

namespace Gladiator.UI
{
    /// <summary>
    /// The talking box: a yellow-orange frame at the foot of the screen with the speaker's portrait on the left, the name
    /// above the text, and the text written letter by letter. E / Enter (Interact) shows the whole line at once, and when
    /// it is all shown, goes on to the next one (in a conversation).
    ///
    /// The portrait is a painted picture in Resources/Portraits named after the speaker ("Leonidas.png"), large, standing
    /// out above the box, and drawn at the window's own resolution (over the PS2 frame, not through it): the people who
    /// speak look far finer than their low-poly bodies. Without a picture, the speaker's own face is photographed in 3D.
    /// </summary>
    public class DialogueBox : MonoBehaviour
    {
        public const float Height = 84f;
        const int PortraitPx = 96;
        const float Width = 640f, PortraitSize = 120f;
        const float CharsPerSecond = 55f;
        static readonly Color Orange = new Color(0.95f, 0.55f, 0.12f);
        static readonly Color Gold = new Color(1f, 0.82f, 0.3f);
        static readonly Color Fill = new Color(0.09f, 0.055f, 0.03f, 0.9f);
        static readonly Color Cream = new Color(1f, 0.95f, 0.85f);

        /// <summary>Who speaks with a box (besides anyone whose name is a fighter's on the field).</summary>
        static readonly HashSet<string> Speakers = new HashSet<string> { "LEONIDAS", "ARISTODEMO", "DIENEKES", "EFORO", "NISO", "LISANDRO", "PASTOR", "MERCADER", "CABECILLA", "TEBANO" };

        RectTransform panel;
        RawImage portrait;
        RectTransform portraitArea;
        // the painted portrait, over the PS2 frame at the window's resolution
        Canvas hdCanvas;
        RawImage hd;
        readonly Vector3[] corners = new Vector3[4];
        /// <summary>A painted portrait is on the screen now (for the tests).</summary>
        public static bool PortraitShown { get; private set; }
        Text nameText, bodyText, nextMark;
        string full = "";
        float shown, timer, age;
        bool conversation;

        /// <summary>The box is on the screen.</summary>
        public bool Visible => panel != null && panel.gameObject.activeSelf;
        /// <summary>In a conversation, the player asked for the next line (read once by whoever waits).</summary>
        public bool Skipped { get; private set; }
        public string Speaker { get; private set; }
        public string Text => full;

        public static DialogueBox Create(RectTransform root, Font font, float y = 22f)
        {
            var go = new GameObject("DialogueBox", typeof(RectTransform));
            go.transform.SetParent(root, false);
            var box = go.AddComponent<DialogueBox>();
            box.Build((RectTransform)go.transform, font);
            box.panel.anchoredPosition = new Vector2(0, y);
            return box;
        }

        void Build(RectTransform rt, Font font)
        {
            panel = rt;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0, 22);
            rt.sizeDelta = new Vector2(Width, Height);
            // the frame: orange outside, a thin gold line inside, a dark warm fill
            Rect(rt, Orange, 0f);
            Rect(rt, Fill, 3f);
            var line = Rect(rt, Gold, 5f);
            line.GetComponent<Image>().color = new Color(Gold.r, Gold.g, Gold.b, 0.5f);
            Rect(rt, Fill, 6f);

            // the portrait, in its own frame on the left, standing up out of the box
            var pf = Rect(rt, Orange, 0f);
            pf.anchorMin = pf.anchorMax = pf.pivot = new Vector2(0, 0f);
            pf.anchoredPosition = new Vector2(8, 7); pf.sizeDelta = new Vector2(PortraitSize, PortraitSize);
            var pbg = Rect(pf, new Color(0.18f, 0.1f, 0.05f), 2f);
            portraitArea = pbg;
            var pgo = new GameObject("Portrait", typeof(RectTransform));
            pgo.transform.SetParent(pbg, false);
            var prt = (RectTransform)pgo.transform;
            prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one; prt.offsetMin = prt.offsetMax = Vector2.zero;
            portrait = pgo.AddComponent<RawImage>();
            portrait.raycastTarget = false;

            float textX = PortraitSize + 20f;
            nameText = MakeText(rt, font, 14, Gold, new Vector2(textX, -9), new Vector2(Width - textX - 12, 16), TextAnchor.UpperLeft, FontStyle.Bold);
            bodyText = MakeText(rt, font, 13, Cream, new Vector2(textX, -28), new Vector2(Width - textX - 14, Height - 34), TextAnchor.UpperLeft, FontStyle.Normal);
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            nextMark = MakeText(rt, font, 11, Gold, new Vector2(Width - 64, -(Height - 18)), new Vector2(56, 12), TextAnchor.UpperRight, FontStyle.Bold);

            var hgo = new GameObject("DialoguePortraitHD");
            hdCanvas = hgo.AddComponent<Canvas>();
            hdCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hdCanvas.sortingOrder = 500;
            var hrt = new GameObject("Portrait", typeof(RectTransform));
            hrt.transform.SetParent(hgo.transform, false);
            hd = hrt.AddComponent<RawImage>();
            hd.raycastTarget = false;
            hd.uvRect = new Rect(0.1f, 0.17f, 0.8f, 0.8f); // closer on the face and shoulders
            var hr = (RectTransform)hrt.transform;
            hr.anchorMin = hr.anchorMax = hr.pivot = Vector2.zero;
            hgo.AddComponent<PortraitGuard>().Box = this;
            hgo.SetActive(false);
            nextMark.text = "E  >";
            panel.gameObject.SetActive(false);
        }

        static RectTransform Rect(RectTransform parent, Color c, float inset)
        {
            var go = new GameObject("Frame", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(inset, inset); r.offsetMax = new Vector2(-inset, -inset);
            var img = go.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            return r;
        }

        static Text MakeText(RectTransform parent, Font font, int size, Color c, Vector2 pos, Vector2 sizeDelta, TextAnchor align, FontStyle style)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            var t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = c; t.alignment = align; t.fontStyle = style;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = Color.black; sh.effectDistance = new Vector2(1, -1);
            return t;
        }

        /// <summary>"NAME: text" with a known speaker: splits it (false for any other line).</summary>
        public static bool Split(string line, out string speaker, out string text)
        {
            speaker = text = null;
            if (string.IsNullOrEmpty(line)) return false;
            int c = line.IndexOf(": ");
            if (c < 3 || c > 16) return false;
            string who = line.Substring(0, c);
            for (int i = 0; i < who.Length; i++) if (!char.IsLetter(who[i]) || char.IsLower(who[i])) return false;
            if (!Speakers.Contains(who) && FindFighter(who, false) == null) return false;
            speaker = who;
            text = line.Substring(c + 2);
            return true;
        }

        /// <summary>Shows a line. <paramref name="inConversation"/>: E goes on to the next line (see <see cref="Skipped"/>).</summary>
        public void Say(string speaker, string text, float duration, bool inConversation = false)
        {
            Speaker = speaker;
            full = Gladiator.Character.PlayerVoice.Adapt(text ?? "");
            shown = 0f;
            age = 0f;
            timer = Mathf.Max(duration, full.Length / CharsPerSecond + 0.8f);
            conversation = inConversation;
            Skipped = false;
            nameText.text = speaker;
            bodyText.text = "";
            portrait.texture = Portraits.Get(speaker);
            portrait.color = portrait.texture != null ? Color.white : new Color(0, 0, 0, 0);
            // nobody's words (a stone, a place): no empty frame, the text over the whole box
            bool face = portrait.texture != null; portraitArea.parent.gameObject.SetActive(face); float tx = face ? PortraitSize + 20f : 20f;
            nameText.rectTransform.anchoredPosition = new Vector2(tx, -9); nameText.rectTransform.sizeDelta = new Vector2(Width - tx - 12, 16);
            bodyText.rectTransform.anchoredPosition = new Vector2(tx, -28); bodyText.rectTransform.sizeDelta = new Vector2(Width - tx - 14, Height - 34);
            if (hd != null) hd.texture = portrait.texture as Texture2D; // a painting (a face photographed in 3D stays in the frame)
            nextMark.enabled = false;
            panel.gameObject.SetActive(true);
            if (Echo != null && Echo != this) Echo.Say(speaker, text, timer); // split screen: the story on both halves
        }

        /// <summary>Takes the "next line" request (true once per press).</summary>
        public bool TakeSkip()
        {
            if (!Skipped) return false;
            Skipped = false;
            return true;
        }

        /// <summary>A conversation waits for its line: <paramref name="seconds"/>, or less if the player asks for the next one.</summary>
        public static System.Collections.IEnumerator Wait(DialogueBox box, float seconds)
        {
            float until = Time.time + seconds;
            if (box != null) box.TakeSkip();
            while (Time.time < until)
            {
                if (box != null && box.TakeSkip()) yield break;
                yield return null;
            }
        }

        /// <summary>Split screen (chapter I): the second player's box says the same lines (only to be read; the first
        /// box carries the conversation).</summary>
        [System.NonSerialized] public DialogueBox Echo;

        public void Hide()
        {
            if (Echo != null && Echo != this) Echo.Hide();
            if (panel != null) panel.gameObject.SetActive(false);
            conversation = false;
            // the box's own object goes inactive with it (its LateUpdate stops): the painted portrait goes now
            if (hdCanvas != null) hdCanvas.gameObject.SetActive(false);
            PortraitShown = false;
        }

        void OnDisable()
        {
            if (hdCanvas != null) hdCanvas.gameObject.SetActive(false);
            PortraitShown = false;
        }

        void LateUpdate()
        {
            bool on = Visible && hd != null && hd.texture != null && !GameInput.Paused && portraitArea != null;
            if (on)
            {
                // the frame's place on the window, as a share of the HUD's own rectangle (the HUD fills the window):
                // nothing to do with where the game camera is looking, so turning the camera never moves it
                var canvas = panel.GetComponentInParent<Canvas>();
                var rootRt = canvas != null ? (RectTransform)canvas.rootCanvas.transform : null;
                portraitArea.GetWorldCorners(corners);
                Vector2 a = ToScreen(rootRt, corners[0]), b = ToScreen(rootRt, corners[2]);
                var r = (RectTransform)hd.transform;
                r.anchoredPosition = a;
                r.sizeDelta = b - a;
                on = r.sizeDelta.x > 4f;
            }
            if (hdCanvas != null && hdCanvas.gameObject.activeSelf != on) hdCanvas.gameObject.SetActive(on);
            PortraitShown = on;
        }

        static Vector2 ToScreen(RectTransform root, Vector3 world)
        {
            if (root == null) return RectTransformUtility.WorldToScreenPoint(null, world);
            Vector3 l = root.InverseTransformPoint(world);
            Rect r = root.rect;
            return new Vector2((l.x - r.xMin) / r.width * Screen.width, (l.y - r.yMin) / r.height * Screen.height);
        }

        void OnDestroy()
        {
            if (hdCanvas != null) Destroy(hdCanvas.gameObject);
            PortraitShown = false;
        }

        void Update()
        {
            if (!Visible) return;
            float dt = Time.unscaledDeltaTime;
            age += dt;
            if (portrait.texture == null) { portrait.texture = Portraits.Get(Speaker); if (portrait.texture != null) portrait.color = Color.white; }
            bool all = shown >= full.Length;
            // E / Enter: the whole line at once, then (in a conversation) the next line; online the lines keep
            // their time on every screen (the conversation must end together), so there it only shows the line whole
            if (age > 0.3f && !GameInput.Paused && (InputBindings.Pressed(GameAction.Interact) || EnterPressed()))
            {
                if (!all) { shown = full.Length; all = true; }
                else if (conversation && !Online) Skipped = true;
            }
            if (!all)
            {
                shown = Mathf.Min(full.Length, shown + dt * CharsPerSecond);
                bodyText.text = full.Substring(0, (int)shown);
            }
            else if (bodyText.text.Length != full.Length) bodyText.text = full;
            nextMark.enabled = all && conversation && !Online && ((int)(age * 2.5f) & 1) == 0;
            timer -= dt;
            if (timer <= 0f && !conversation) Hide();
            if (timer <= -0.5f && conversation) Hide(); // the conversation went on without us (or ended)
        }

        static bool Online { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame; } }

        static bool EnterPressed()
        {
            var k = UnityEngine.InputSystem.Keyboard.current;
            return k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame);
        }

        internal static Fighter FindFighter(string upperName, bool calmToo = true)
        {
            Fighter best = null;
            foreach (var f in Fighter.All)
                if (f != null && f.DisplayName != null && string.Equals(f.DisplayName, upperName, System.StringComparison.OrdinalIgnoreCase))
                {
                    best = f;
                    if (f.IsAlive) break;
                }
            if (best == null) foreach (var f in Fighter.All) if (Called(f, upperName)) { best = f; if (f.IsAlive) break; }
            return best != null || !calmToo ? best : FindCalm(upperName);
        }
        /// <summary>Called by what comes before the comma ("PANTITES": Pantites, el mensajero).</summary>
        static bool Called(Fighter f, string upperName)
        {
            if (f == null || f.DisplayName == null) return false; int c = f.DisplayName.IndexOf(',');
            return c > 0 && c == upperName.Length && string.Compare(f.DisplayName, 0, upperName, 0, c, System.StringComparison.OrdinalIgnoreCase) == 0;
        }

        static string missed;
        static float missedAt = -1f;
        /// <summary>Those who take no part in fights (a companion at rest, a neighbour) are not in <see cref="Fighter.All"/>:
        /// looked for among everybody, and one not found not again before a second.</summary>
        static Fighter FindCalm(string upperName)
        {
            float now = Time.realtimeSinceStartup;
            if (missed == upperName && now - missedAt < 1f) return null;
            Fighter called = null;
            foreach (var f in FindObjectsByType<Fighter>())
            {
                if (f.DisplayName != null && string.Equals(f.DisplayName, upperName, System.StringComparison.OrdinalIgnoreCase)) return f;
                if (called == null && Called(f, upperName)) called = f;
            }
            if (called != null) return called;
            missed = upperName; missedAt = now;
            return null;
        }
    }

    /// <summary>The painted portrait looks after itself: gone the moment its talking box is not on the screen.</summary>
    public class PortraitGuard : MonoBehaviour
    {
        public DialogueBox Box;
        void LateUpdate()
        {
            if (Box == null) { Destroy(gameObject); return; }
            var c = Box.GetComponentInParent<Canvas>();
            if (!Box.isActiveAndEnabled || !Box.Visible || c == null || !c.isActiveAndEnabled) gameObject.SetActive(false);
        }
    }

    /// <summary>Portraits for the talking box: a picture from Resources/Portraits, or the speaker's face in 3D.</summary>
    public static class Portraits
    {
        const int Px = 96;
        static readonly Dictionary<string, Texture> cache = new Dictionary<string, Texture>();

        /// <summary>The portrait of <paramref name="speaker"/> (any case), or null if there is none yet.</summary>
        public static Texture Get(string speaker)
        {
            if (string.IsNullOrEmpty(speaker)) return null;
            string key = speaker.ToUpperInvariant();
            if (cache.TryGetValue(key, out var t) && t != null) return t;
            var src = File(key);
            // "PANTITES, EL MENSAJERO", "BRONTES EL HERRERO": the man's own name first
            if (src == null) { string first = key.Split(' ', ',')[0]; if (first.Length > 1 && first != key && !IsKind(first)) src = File(first); }
            // then the picture of his kind (one Persian for all the Persians, one fisherman for the port...)
            if (src == null) { string role = RoleOf(key); if (role != null) src = File(role.ToUpperInvariant()); }
            // a painting is shown whole (sharp, over the frame); only the 3D face is a low-res picture
            Texture result = src != null ? (Texture)src : Face(key);
            if (result != null) cache[key] = result;
            return result;
        }

        static Texture2D File(string key)
        {
            string nice = key.Substring(0, 1) + key.Substring(1).ToLowerInvariant();
            return Resources.Load<Texture2D>("Portraits/" + nice) ?? Resources.Load<Texture2D>("Portraits/" + key) ?? Resources.Load<Texture2D>("Portraits/" + key.ToLowerInvariant());
        }

        // ------------------------------------------------------------------ kinds of people
        static readonly Dictionary<Fighter, string> roles = new Dictionary<Fighter, string>();
        /// <summary>The kinds of people one picture serves (Resources/Portraits/&lt;Kind&gt;.png): the people of no
        /// picture of their own show their kind's.</summary>
        public static readonly string[] Kinds = { "Persa", "Inmortal", "Tebano", "Bandido", "Mercenario", "Espartano", "Hoplita",
            "Aldeano", "Aldeana", "Pescador", "Cazador", "Sacerdotisa", "Herrero", "Sabio", "Buhonero" };
        /// <summary>A kind's name ("CAZADOR persa" is a Persian, not one of the wolf hunters).</summary>
        static bool IsKind(string upper) { foreach (var k in Kinds) if (string.Equals(k, upper, System.StringComparison.OrdinalIgnoreCase)) return true; return false; }
        /// <summary>This fighter is of that kind (his portrait, without one of his own).</summary>
        public static void Tag(Fighter f, string kind) { if (f != null && !string.IsNullOrEmpty(kind)) roles[f] = kind; }
        public static string KindOf(Fighter f) => f != null && roles.TryGetValue(f, out var r) ? r : null;
        /// <summary>Which picture this one shows (tests): his own, his kind's, or null.</summary>
        public static string SourceOf(Fighter f)
        {
            string key = f.DisplayName.ToUpperInvariant();
            if (File(key) != null) return key;
            string first = key.Split(' ', ',')[0];
            if (first.Length > 1 && !IsKind(first) && File(first) != null) return first;
            string role = KindOf(f);
            return role != null && File(role.ToUpperInvariant()) != null ? role : null;
        }
        public static string RoleOf(string upperName)
        {
            var f = DialogueBox.FindFighter(upperName);
            return f != null && roles.TryGetValue(f, out var r) ? r : null;
        }
        /// <summary>Which picture a speaker shows: his own file, his kind's file, or null (his face in 3D). Tests.</summary>
        public static string Source(string speaker)
        {
            string key = speaker.ToUpperInvariant();
            if (File(key) != null) return key;
            string first = key.Split(' ', ',')[0];
            if (first.Length > 1 && !IsKind(first) && File(first) != null) return first;
            string role = RoleOf(key);
            return role != null && File(role.ToUpperInvariant()) != null ? role : null;
        }

        /// <summary>The picture shrunk to 96x96 with 5 bits a channel: it reads like the rest of the PS2 screen.</summary>
        internal static Texture2D Crunch(Texture2D src)
        {
            var rt = RenderTexture.GetTemporary(Px, Px, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            // a square crop from the middle (a picture that is not square keeps its proportions)
            float w = src.width, h = src.height, s = Mathf.Min(w, h);
            Graphics.Blit(src, rt, new Vector2(s / w, s / h), new Vector2((1f - s / w) * 0.5f, (1f - s / h) * 0.5f));
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(Px, Px, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Portrait_" + src.name };
            tex.ReadPixels(new Rect(0, 0, Px, Px), 0, 0);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = tex.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                px[i] = new Color32((byte)(c.r & 0xF8), (byte)(c.g & 0xF8), (byte)(c.b & 0xF8), c.a);
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        static readonly int DimId = Shader.PropertyToID("_PS2_AmbientDim"), SunAtId = Shader.PropertyToID("_MainLightPosition"), SunColId = Shader.PropertyToID("_MainLightColor");
        /// <summary>No picture: the speaker's face, photographed from the front with only his body in the shot.</summary>
        static Texture Face(string upperName)
        {
            var f = DialogueBox.FindFighter(upperName);
            if (f == null) return null;
            var rig = f.GetComponentInChildren<HumanoidRig>();
            if (rig == null || rig.Bones == null || rig.Bones.Length <= SK.Head) return null;
            Transform head = rig.Bones[SK.Head];
            var rt = new RenderTexture(Px, Px, 16, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, name = "Face_" + upperName };
            rt.Create();
            // drawn straight into the picture (no camera): the speaker's own renderers, seen from the front
            Vector3 fwd = head.forward; fwd.y = 0f; // (where he looks: his head may be turned from his body)
            if (fwd.sqrMagnitude < 0.05f) { fwd = f.transform.forward; fwd.y = 0f; } fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 face = head.position + Vector3.up * 0.02f;
            Vector3 eye = face + fwd * 1.35f + right * 0.35f + Vector3.up * 0.02f;
            Quaternion look = Quaternion.LookRotation((face - Vector3.up * 0.14f) - eye, Vector3.up);
            var view = Matrix4x4.TRS(eye, look, new Vector3(1f, 1f, -1f)).inverse;
            var proj = Matrix4x4.Perspective(32f, 1f, 0.05f, 5f); // (as a camera gives it: the command buffer turns it into the graphics card's own)
            var cb = new CommandBuffer { name = "Portrait" };
            cb.SetRenderTarget(rt);
            cb.ClearRenderTarget(true, true, new Color(0.2f, 0.11f, 0.05f, 1f));
            cb.SetViewProjectionMatrices(view, proj);
            // by day or by night the picture has its own light, over the shoulder of who takes it
            Vector4 dim = Shader.GetGlobalVector(DimId), sunAt = Shader.GetGlobalVector(SunAtId), sunCol = Shader.GetGlobalVector(SunColId);
            Vector3 lamp = (fwd + right * 0.7f + Vector3.up * 0.8f).normalized;
            cb.SetGlobalVector(DimId, new Vector4(-1.1f, -1.0f, -0.9f, 0f)); // (less than none: brighter than the day)
            cb.SetGlobalVector(SunAtId, new Vector4(lamp.x, lamp.y, lamp.z, 0f));
            cb.SetGlobalVector(SunColId, new Vector4(1.5f, 1.35f, 1.1f, 1f));
            var baked = new List<Mesh>();
            foreach (var r in f.GetComponentsInChildren<Renderer>())
            {
                if (r == null || !r.enabled) continue;
                Mesh mesh; Matrix4x4 m2w = r.transform.localToWorldMatrix;
                if (r is SkinnedMeshRenderer sk)
                {
                    // the pose of this moment, frozen into a plain mesh (drawing the skinned one here gave the wrong place)
                    mesh = new Mesh();
                    sk.BakeMesh(mesh, false);
                    baked.Add(mesh);
                }
                else
                {
                    var mf = r.GetComponent<MeshFilter>();
                    mesh = mf != null ? mf.sharedMesh : null;
                }
                if (mesh == null) continue;
                var mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length && m < mesh.subMeshCount; m++)
                {
                    var mat = mats[m];
                    if (mat == null || mat.shader == null || mat.shader.name.Contains("PlanarShadow")) continue;
                    cb.DrawMesh(mesh, m2w, mat, m, 0);
                }
            }
            cb.SetGlobalVector(DimId, dim); cb.SetGlobalVector(SunAtId, sunAt); cb.SetGlobalVector(SunColId, sunCol);
            Graphics.ExecuteCommandBuffer(cb);
            cb.Release();
            foreach (var m in baked) Object.Destroy(m);
            return rt;
        }
    }
}
