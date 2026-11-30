using System.Collections;
using Gladiator.Core;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>Hit-stop and cheap cube "particles" (blood / sparks), PS2 style.</summary>
    public class HitFeedback : MonoBehaviour
    {
        static HitFeedback inst;
        static Mesh cubeMesh;

        static HitFeedback Inst
        {
            get
            {
                if (inst == null) inst = new GameObject("HitFeedback").AddComponent<HitFeedback>();
                return inst;
            }
        }

        public static void HitStop(float duration)
        {
            Inst.StopAllCoroutines();
            Inst.StartCoroutine(Inst.DoHitStop(duration));
        }

        IEnumerator DoHitStop(float d)
        {
            if (GameInput.Paused) yield break;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(d);
            if (!GameInput.Paused) Time.timeScale = 1f; // the pause menu restores time itself
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            if (inst == this) inst = null;
        }

        static readonly System.Collections.Generic.Stack<SparkParticle> pool = new System.Collections.Generic.Stack<SparkParticle>();
        /// <summary>Most sparks flying at once; past it new ones are skipped (a battle of hundreds made thousands).</summary>
        public const int MaxSparks = 220;
        internal static int Alive;

        public static void Sparks(Vector3 pos, Color color, int count, float speed)
        {
            if (cubeMesh == null) cubeMesh = LowPolyMesh.Box(Vector3.one);
            Material mat = PS2Materials.Flat(color);
            for (int i = 0; i < count && Alive < MaxSparks; i++)
            {
                SparkParticle sp = null;
                while (pool.Count > 0 && sp == null) sp = pool.Pop(); // a destroyed one (scene change) comes back null
                if (sp == null)
                {
                    var go = new GameObject("Spark");
                    go.AddComponent<MeshFilter>().sharedMesh = cubeMesh;
                    var r = go.AddComponent<MeshRenderer>();
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    sp = go.AddComponent<SparkParticle>();
                    sp.Renderer = r;
                }
                var t = sp.transform;
                t.SetPositionAndRotation(pos + Random.insideUnitSphere * 0.1f, Random.rotation);
                sp.StartScale = Vector3.one * Random.Range(0.05f, 0.11f);
                t.localScale = sp.StartScale;
                sp.Renderer.sharedMaterial = mat;
                sp.Velocity = (Random.onUnitSphere + Vector3.up * 0.8f).normalized * speed * Random.Range(0.4f, 1f);
                sp.Life = sp.StartLife = Random.Range(0.35f, 0.7f);
                sp.gameObject.SetActive(true);
                Alive++;
            }
        }

        internal static void Recycle(SparkParticle sp)
        {
            Alive = Mathf.Max(0, Alive - 1);
            sp.gameObject.SetActive(false);
            pool.Push(sp);
        }

        /// <summary>
        /// Sparks for a blow between two others (not the player): half as many, and none at all far from the camera,
        /// where they are a pixel or two that still cost as much as near ones.
        /// </summary>
        public static void SparksFar(Vector3 pos, Color color, int count, float speed)
        {
            var cam = Camera.main;
            if (cam != null && (cam.transform.position - pos).sqrMagnitude > 28f * 28f) return;
            Sparks(pos, color, Mathf.Max(2, count / 2), speed);
        }
    }

    public class SparkParticle : MonoBehaviour
    {
        public Vector3 Velocity;
        public float Life = 0.5f;
        internal float StartLife = 0.5f;
        internal Vector3 StartScale = Vector3.one * 0.08f;
        internal MeshRenderer Renderer;

        void Update()
        {
            float dt = Time.deltaTime;
            Velocity += Physics.gravity * dt;
            Vector3 p = transform.position + Velocity * dt;
            if (p.y < 0.03f) { p.y = 0.03f; Velocity *= 0.3f; Velocity.y = 0f; }
            transform.position = p;
            Life -= dt;
            transform.localScale = StartScale * Mathf.Clamp01(Life / Mathf.Max(0.01f, StartLife) + 0.3f);
            if (Life <= 0f) HitFeedback.Recycle(this);
        }

        void OnDestroy() { if (gameObject.activeSelf) HitFeedback.Alive = Mathf.Max(0, HitFeedback.Alive - 1); }
    }
}
