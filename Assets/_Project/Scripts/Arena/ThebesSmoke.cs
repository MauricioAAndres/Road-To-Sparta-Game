using System.Collections.Generic;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The smoke of the city (<see cref="ThebesCity.Smokes"/>: the houses' chimneys, the forge's, the taverns'): a small pool
    /// of particle systems lent to the sources nearest the eye (some hundred chimneys, a score of plumes at a time), the
    /// puffs rising and drifting east with the wind, growing and fading; their grey darker by night.
    /// </summary>
    public class ThebesSmoke : MonoBehaviour
    {
        const int Pool = 20;
        const float Far = 150f;
        class Plume { public ParticleSystem Ps; public int Src = -1; }
        readonly List<Plume> plumes = new List<Plume>();
        Material mat;
        float checkT;
        public static int Lit { get; private set; }
        static ThebesSmoke me;
        /// <summary>For the tests: the puffs in the air now.</summary>
        public static int Puffs { get { int n = 0; if (me != null) foreach (var p in me.plumes) n += p.Ps.particleCount; return n; } }

        public static ThebesSmoke Attach(GameObject host)
        {
            var s = host.AddComponent<ThebesSmoke>();
            s.Make(); me = s;
            return s;
        }

        void Make()
        {
            var sh = Shader.Find("Gladiator/PS2_Smoke");
            if (sh == null) { Debug.LogWarning("[TEB] smoke: no shader"); enabled = false; return; }
            mat = new Material(sh) { name = "teb_smoke" };
            var root = new GameObject("smoke").transform;
            root.SetParent(transform, false);
            for (int i = 0; i < Pool; i++)
            {
                var go = new GameObject("plume" + i);
                go.transform.SetParent(root, false);
                go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // (the cone up)
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var m = ps.main;
                m.loop = true; m.playOnAwake = false; m.prewarm = true; // (a plume lent to a chimney is there at once, full grown)
                m.duration = 5f;
                m.startLifetime = new ParticleSystem.MinMaxCurve(5f, 7.5f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
                m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.74f, 0.72f, 0.69f), new Color(0.88f, 0.86f, 0.82f));
                m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.maxParticles = 40;
                var e = ps.emission; e.rateOverTime = 3.2f;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 7f; s.radius = 0.15f;
                var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
                v.x = new ParticleSystem.MinMaxCurve(0.25f, 0.5f); v.y = new ParticleSystem.MinMaxCurve(0.25f, 0.45f); v.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.15f);
                var sz = ps.sizeOverLifetime; sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 3.4f)));
                var col = ps.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.9f, 0.9f, 0.9f), 1f) },
                          new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.1f), new GradientAlphaKey(0.5f, 0.5f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = mat; r.renderMode = ParticleSystemRenderMode.Billboard;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                r.sortMode = ParticleSystemSortMode.Distance; r.maxParticleSize = 0.6f;
                plumes.Add(new Plume { Ps = ps });
            }
        }

        void Update()
        {
            if (mat == null) return;
            // the hour's light: grey by day, dark by night
            float h = Thebes.Hour, day = Mathf.Clamp01(Mathf.Min((h - 5.5f) / 2.5f, (20.5f - h) / 2.5f));
            float l = Mathf.Lerp(0.18f, 1f, day);
            mat.SetColor("_BaseColor", new Color(l, l, l * 1.02f, Mathf.Lerp(0.7f, 1f, day)));
            if ((checkT -= Time.deltaTime) > 0f) return;
            checkT = 1f;
            var cam = Camera.main; if (cam == null) return;
            Vector3 eye = cam.transform.position;
            var src = ThebesCity.Smokes;
            // the nearest sources, up to the pool's size
            var near = new List<(int i, float d)>();
            for (int i = 0; i < src.Count; i++)
            {
                float d = (src[i].at - eye).sqrMagnitude;
                if (d < Far * Far) near.Add((i, d));
            }
            near.Sort((a, b) => a.d.CompareTo(b.d));
            var want = new HashSet<int>();
            for (int i = 0; i < near.Count && i < Pool; i++) want.Add(near[i].i);
            var free = new List<Plume>();
            foreach (var p in plumes) { if (p.Src >= 0 && want.Contains(p.Src)) want.Remove(p.Src); else free.Add(p); }
            int f = 0;
            foreach (int i in want)
            {
                if (f >= free.Count) break;
                var p = free[f++];
                p.Src = i;
                p.Ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                p.Ps.transform.position = src[i].at;
                var m = p.Ps.main; m.startSizeMultiplier = 0.7f * src[i].size;
                var e = p.Ps.emission; e.rateOverTimeMultiplier = 3f + 1.5f * src[i].size;
                p.Ps.Play(true);
            }
            for (; f < free.Count; f++) { var p = free[f]; if (p.Src >= 0) { p.Src = -1; p.Ps.Stop(true, ParticleSystemStopBehavior.StopEmitting); } }
            int n = 0; foreach (var p in plumes) if (p.Src >= 0) n++;
            Lit = n;
        }
    }
}
