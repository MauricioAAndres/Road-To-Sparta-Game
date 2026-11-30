using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>
    /// The fallen stay on the sand until the fight is over (the scene is only left at the end): a dark pool spreads
    /// under each body over a couple of seconds and follows it while it settles.
    /// </summary>
    public class BloodPool : MonoBehaviour
    {
        static Mesh disc;
        Fighter body;
        /// <summary>Whose blood it is.</summary>
        public Fighter Body => body;
        public static System.Collections.Generic.IEnumerable<BloodPool> Live => live;
        float t;
        float fadeT = -1f;
        Vector3 fullScale;

        /// <summary>Most pools on the ground at once (0 = no limit). The big battle sets it: hundreds of pools, each
        /// one more thing to draw, made the frame slower and slower; past the limit the oldest one dries away.</summary>
        public static int MaxPools;
        static readonly System.Collections.Generic.LinkedList<BloodPool> live = new System.Collections.Generic.LinkedList<BloodPool>();
        System.Collections.Generic.LinkedListNode<BloodPool> node;

        public static void Spawn(Fighter f)
        {
            if (disc == null) disc = LowPolyMesh.Disc(1f, 12);
            var go = new GameObject("BloodPool");
            go.transform.position = f.transform.position + Vector3.up * 0.025f;
            go.transform.localScale = Vector3.one * 0.05f;
            go.AddComponent<MeshFilter>().sharedMesh = disc;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = PS2Materials.Flat(f.BloodColor.HasValue ? f.BloodColor.Value * 0.6f : new Color(0.32f, 0.03f, 0.02f));
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var bp = go.AddComponent<BloodPool>();
            bp.body = f;
            bp.node = live.AddLast(bp);
            if (MaxPools > 0)
            {
                // the oldest pools that are not already drying start to dry
                int over = live.Count - MaxPools;
                for (var n = live.First; n != null && over > 0; n = n.Next)
                {
                    if (n.Value.fadeT < 0f) { n.Value.StartFade(); }
                    over--;
                }
            }
        }

        void StartFade()
        {
            fadeT = 0f;
            fullScale = transform.localScale;
            enabled = true;
        }

        void OnDestroy() { if (node != null && node.List != null) live.Remove(node); }

        void Update()
        {
            if (fadeT >= 0f)
            {
                fadeT += Time.deltaTime;
                float f = 1f - fadeT / 1.5f;
                if (f <= 0f) { Destroy(gameObject); return; }
                transform.localScale = fullScale * f;
                return;
            }
            if (t >= 3f) { enabled = false; return; } // spread out and settled: nothing more to do each frame
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 3f));
            transform.localScale = new Vector3(0.95f, 1f, 0.75f) * Mathf.Lerp(0.05f, 1f, k);
            if (body != null)
            {
                // Centre it under the torso (the body lies along its facing, roughly).
                Vector3 p = body.Ragdolled ? body.Rag.Center : body.transform.position - body.transform.forward * 0.55f;
                // on the ground itself, never on top of a body it fell over (the bodies are skipped)
                if (--groundIn <= 0 || Mathf.Abs(p.x - lastX) + Mathf.Abs(p.z - lastZ) > 0.3f)
                {
                    groundIn = 6; lastX = p.x; lastZ = p.z;
                    groundY = Ground(p, body.transform.position.y);
                }
                p.y = groundY + 0.025f;
                transform.SetPositionAndRotation(p, Quaternion.Euler(0, body.transform.eulerAngles.y, 0));
            }
        }

        int groundIn;
        float lastX = float.MaxValue, lastZ, groundY;
        static readonly RaycastHit[] hits = new RaycastHit[32];

        /// <summary>Height of the floor under <paramref name="p"/>: the highest surface below the body that is not a fighter, a rag doll or a loose thing.</summary>
        static float Ground(Vector3 p, float bodyY)
        {
            Vector3 from = new Vector3(p.x, bodyY + 0.5f, p.z);
            int n = Physics.RaycastNonAlloc(from, Vector3.down, hits, 30f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue, y = bodyY;
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (c.attachedRigidbody != null || c is CharacterController || c.GetComponentInParent<Fighter>() != null) continue;
                if (hits[i].distance < best) { best = hits[i].distance; y = hits[i].point.y; }
            }
            return best < float.MaxValue ? y : Mathf.Min(bodyY, 0f);
        }
    }
}
