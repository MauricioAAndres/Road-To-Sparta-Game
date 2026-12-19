using UnityEngine;
using UnityEngine.UI;

namespace Gladiator.UI
{
    /// <summary>
    /// A compass along the top of the screen: the cardinal points slide by as the camera turns (north is +z in the
    /// world), and a gold diamond with a name marks where the objective is. When the objective is behind, the diamond
    /// waits at the edge on the side to turn to. No distances: the player looks for the way himself.
    /// </summary>
    public class CompassBar : MonoBehaviour
    {
        const float Width = 300f, Half = Width * 0.5f, Height = 18f, Fov = 100f; // degrees from one edge to the middle
        static readonly string[] Names = { "N", "NE", "E", "SE", "S", "SO", "O", "NO" };

        /// <summary>Where the objective is (null: no objective marker).</summary>
        public Vector3? Target;
        public string TargetName = "";
        /// <summary>Enemies to kill for the objective: red diamonds (only the ones in front, no names).</summary>
        public readonly System.Collections.Generic.List<Vector3> Foes = new System.Collections.Generic.List<Vector3>();
        const int MaxFoes = 16;
        readonly RectTransform[] foeMarks = new RectTransform[MaxFoes];
        /// <summary>The direction the compass looks along (the camera).</summary>
        public Transform Viewer;
        /// <summary>Whose compass it is (the other players are shown on it as blue diamonds with their names); null: the
        /// player nearest the viewer.</summary>
        public Gladiator.Combat.Fighter Owner;
        /// <summary>The other players (split screen, online): where they are, found by the compass itself.</summary>
        public readonly System.Collections.Generic.List<Gladiator.Combat.Fighter> Mates = new System.Collections.Generic.List<Gladiator.Combat.Fighter>();
        const int MaxMates = 4;
        readonly RectTransform[] mateMarks = new RectTransform[MaxMates];
        readonly Text[] mateLabels = new Text[MaxMates];
        float matesT;
        static readonly Color MateColor = new Color(0.35f, 0.8f, 1f);

        RectTransform strip, marker;
        Text markerLabel;
        readonly Text[] points = new Text[8];

        /// <summary>The objective's place on the bar: -1 (left edge) .. 1 (right edge); beyond 1 it is behind.</summary>
        public float TargetAt { get; private set; }

        public static CompassBar Create(RectTransform root, Font font, float y)
        {
            var go = new GameObject("Compass", typeof(RectTransform));
            go.transform.SetParent(root, false);
            var c = go.AddComponent<CompassBar>();
            c.Build((RectTransform)go.transform, font, y);
            return c;
        }

        void Build(RectTransform rt, Font font, float y)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0, y);
            rt.sizeDelta = new Vector2(Width, Height);
            strip = rt;
            var bg = Img(rt, "Bg", new Color(0f, 0f, 0f, 0.5f));
            bg.anchorMin = Vector2.zero; bg.anchorMax = Vector2.one; bg.offsetMin = bg.offsetMax = Vector2.zero;
            var mid = Img(rt, "Mid", new Color(1f, 0.92f, 0.7f, 0.8f));
            mid.anchorMin = mid.anchorMax = new Vector2(0.5f, 0f); mid.pivot = new Vector2(0.5f, 0f);
            mid.sizeDelta = new Vector2(2f, 5f); mid.anchoredPosition = Vector2.zero;
            for (int i = 0; i < 8; i++)
            {
                var t = Label(rt, font, Names[i], i % 2 == 0 ? 13 : 10, i % 2 == 0 ? new Color(1f, 0.95f, 0.85f) : new Color(0.8f, 0.75f, 0.65f));
                points[i] = t;
            }
            for (int i = 0; i < MaxFoes; i++)
            {
                var m = Img(rt, "Foe", new Color(0.92f, 0.12f, 0.08f));
                m.anchorMin = m.anchorMax = new Vector2(0.5f, 0.5f);
                m.sizeDelta = new Vector2(7f, 7f);
                m.localRotation = Quaternion.Euler(0, 0, 45f);
                m.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
                m.gameObject.SetActive(false);
                foeMarks[i] = m;
            }
            for (int i = 0; i < MaxMates; i++)
            {
                var m = Img(rt, "Mate", MateColor);
                m.anchorMin = m.anchorMax = new Vector2(0.5f, 0.5f);
                m.sizeDelta = new Vector2(8f, 8f);
                m.localRotation = Quaternion.Euler(0, 0, 45f);
                m.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);
                m.gameObject.SetActive(false);
                mateMarks[i] = m;
                var l = Label(rt, font, "", 9, MateColor);
                l.rectTransform.anchorMin = l.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                l.rectTransform.pivot = new Vector2(0.5f, 0f);
                l.gameObject.SetActive(false);
                mateLabels[i] = l;
            }
            marker = Img(rt, "Objective", new Color(1f, 0.78f, 0.2f));
            marker.anchorMin = marker.anchorMax = new Vector2(0.5f, 0.5f);
            marker.sizeDelta = new Vector2(9f, 9f);
            marker.localRotation = Quaternion.Euler(0, 0, 45f);
            markerLabel = Label(rt, font, "", 10, new Color(1f, 0.8f, 0.3f));
            markerLabel.rectTransform.anchorMin = markerLabel.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            markerLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
        }

        static string Short(string n)
        {
            if (string.IsNullOrEmpty(n)) return "ALIADO";
            int sp = n.IndexOf(' '); if (sp > 0 && n.Length > 12) n = n.Substring(0, sp);
            if (n.Length > 10) n = n.Substring(0, 10);
            return n.ToUpperInvariant();
        }

        /// <summary>The other players: the local ones (split screen) and the remote ones (online), not the owner.</summary>
        void FindMates(Vector3 from)
        {
            Mates.Clear();
            var all = new System.Collections.Generic.List<Gladiator.Combat.Fighter>();
            foreach (var f in Gladiator.Combat.Fighter.All)
                if (f != null && f.GetComponent<Gladiator.Combat.PlayerController>() != null && f.GetComponent<Gladiator.Combat.PlayerController>().enabled) all.Add(f);
            var av = Gladiator.Net.NetAvatars.Instance;
            if (av != null) foreach (var r in av.Remotes) if (r != null && r.Fighter != null && !all.Contains(r.Fighter)) all.Add(r.Fighter);
            if (Owner == null || !Owner)
            {
                float best = 1e9f;
                foreach (var f in all) { if (f.GetComponent<Gladiator.Combat.PlayerController>() == null) continue; float d = (f.transform.position - from).sqrMagnitude; if (d < best) { best = d; Owner = f; } }
            }
            foreach (var f in all) if (f != Owner && Mates.Count < MaxMates) Mates.Add(f);
        }

        static RectTransform Img(RectTransform parent, string name, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            return (RectTransform)go.transform;
        }

        static Text Label(RectTransform parent, Font font, string s, int size, Color c)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(120f, 16f);
            var t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = c; t.text = s;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = Color.black; sh.effectDistance = new Vector2(1, -1);
            return t;
        }

        void LateUpdate()
        {
            var v = Viewer != null ? Viewer : (Camera.main != null ? Camera.main.transform : null);
            if (v == null) return;
            Vector3 f = v.forward; f.y = 0f;
            if (f.sqrMagnitude < 0.0001f) f = v.up;
            float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            for (int i = 0; i < 8; i++)
            {
                float d = Mathf.DeltaAngle(yaw, i * 45f);
                bool on = Mathf.Abs(d) < Fov;
                if (points[i].enabled != on) points[i].enabled = on;
                if (on) points[i].rectTransform.anchoredPosition = new Vector2(d / Fov * Half, 0f);
            }
            for (int i = 0; i < MaxFoes; i++)
            {
                bool on = i < Foes.Count;
                float fd = 0f;
                if (on) { Vector3 tf = Foes[i] - v.position; tf.y = 0f; fd = Mathf.DeltaAngle(yaw, Mathf.Atan2(tf.x, tf.z) * Mathf.Rad2Deg); on = Mathf.Abs(fd) < Fov; }
                if (foeMarks[i].gameObject.activeSelf != on) foeMarks[i].gameObject.SetActive(on);
                if (on) foeMarks[i].anchoredPosition = new Vector2(fd / Fov * (Half - 5f), 0f);
            }
            if ((matesT -= Time.unscaledDeltaTime) <= 0f) { matesT = 0.3f; FindMates(v.position); }
            for (int i = 0; i < MaxMates; i++)
            {
                var m = i < Mates.Count ? Mates[i] : null;
                bool on = m != null && m.gameObject.activeInHierarchy;
                float md = 0f;
                if (on)
                {
                    Vector3 tm = m.transform.position - v.position; tm.y = 0f;
                    Vector3 own = Owner != null ? m.transform.position - Owner.transform.position : tm; own.y = 0f;
                    on = own.magnitude > 5f; // (beside him: no need)
                    md = Mathf.DeltaAngle(yaw, Mathf.Atan2(tm.x, tm.z) * Mathf.Rad2Deg);
                }
                if (mateMarks[i].gameObject.activeSelf != on) { mateMarks[i].gameObject.SetActive(on); mateLabels[i].gameObject.SetActive(on); }
                if (!on) continue;
                bool back = Mathf.Abs(md) > Fov;
                float mx = Mathf.Clamp(md / Fov, -1f, 1f) * (Half - 5f);
                mateMarks[i].anchoredPosition = new Vector2(mx, 0f);
                string nm = Short(m.DisplayName);
                if (!m.IsAlive) nm += " (CAIDO)";
                mateLabels[i].text = back ? (md < 0f ? "< " + nm : nm + " >") : nm;
                mateLabels[i].rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(mx, -Half + 30f, Half - 30f), 0f);
            }
            bool has = Target.HasValue;
            if (marker.gameObject.activeSelf != has) { marker.gameObject.SetActive(has); markerLabel.gameObject.SetActive(has); }
            if (!has) return;
            Vector3 to = Target.Value - v.position; to.y = 0f;
            float bearing = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float dt = Mathf.DeltaAngle(yaw, bearing);
            TargetAt = dt / Fov;
            float x = Mathf.Clamp(dt / Fov, -1f, 1f) * (Half - 6f);
            marker.anchoredPosition = new Vector2(x, 0f);
            bool behind = Mathf.Abs(dt) > Fov;
            markerLabel.text = behind ? (dt < 0f ? "< " + TargetName : TargetName + " >") : TargetName;
            markerLabel.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(x, -Half + 50f, Half - 50f), -1f);
        }
    }
}
