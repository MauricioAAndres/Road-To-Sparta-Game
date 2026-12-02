using Gladiator.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Gladiator.UI
{
    /// <summary>
    /// The frames a second, small in the bottom right corner of the screen, everywhere (the menus too). Counted over half
    /// a second; green at 55 and up, yellow from 30, red below. OPCIONES > GRAFICOS > CONTADOR DE FPS turns it off.
    /// </summary>
    public class FpsCounter : MonoBehaviour
    {
        public static FpsCounter Instance { get; private set; }
        public static float Fps { get; private set; }
        Text text;
        Canvas canvas;
        int frames;
        float time;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("FpsCounter");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<FpsCounter>();
        }

        void Awake()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            var t = new GameObject("Fps", typeof(RectTransform));
            t.transform.SetParent(transform, false);
            var rt = (RectTransform)t.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-8f, 4f);
            rt.sizeDelta = new Vector2(120f, 18f);
            text = t.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 13; text.alignment = TextAnchor.LowerRight; text.raycastTarget = false;
            var sh = t.AddComponent<Shadow>(); sh.effectColor = Color.black; sh.effectDistance = new Vector2(1f, -1f);
        }

        void Update()
        {
            bool on = GameSettings.ShowFps;
            if (canvas.enabled != on) canvas.enabled = on;
            frames++;
            time += Time.unscaledDeltaTime;
            if (time < 0.5f) return;
            Fps = frames / time;
            frames = 0; time = 0f;
            if (!on) return;
            text.text = Mathf.RoundToInt(Fps) + " FPS";
            text.color = Fps >= 55f ? new Color(0.55f, 1f, 0.55f) : Fps >= 30f ? new Color(1f, 0.9f, 0.4f) : new Color(1f, 0.45f, 0.4f);
        }
    }
}
