using System.Collections.Generic;
using UnityEngine;

namespace Gladiator.PS2Style
{
    /// <summary>
    /// Character shadow: a second SkinnedMeshRenderer sharing the character's mesh and bones, drawn with
    /// PS2_PlanarShadow (the silhouette flattened on the ground along the light). The ground height under the
    /// character is found by a raycast every frame, so the shadow lands on blocks and platforms too.
    /// Falls back to the old blob if the shader is missing.
    /// </summary>
    public class PlanarShadow : MonoBehaviour
    {
        static Shader shader;
        static Material material;
        static readonly int GroundId = Shader.PropertyToID("_GroundY");

        /// <summary>Light direction used by every planar shadow (world, pointing down).</summary>
        public static Vector3 LightDirection = new Vector3(0.35f, -1f, 0.25f);

        SkinnedMeshRenderer source, shadow;
        Transform root;
        MaterialPropertyBlock mpb;
        readonly List<Collider> own = new List<Collider>();

        public static bool Available
        {
            get
            {
                if (shader == null) shader = Resources.Load<Shader>("Shaders/PS2_PlanarShadow");
                return shader != null && shader.isSupported;
            }
        }

        /// <summary>Adds (or rebinds) the planar shadow of a skinned character. Returns false if unavailable.</summary>
        public static bool Attach(Transform characterRoot, SkinnedMeshRenderer smr)
        {
            if (smr == null || !Available) return false;
            if (material == null)
            {
                material = new Material(shader) { name = "PS2_PlanarShadow (runtime)" };
                material.SetVector("_LightDir", LightDirection);
            }
            var ps = smr.gameObject.GetComponent<PlanarShadow>();
            if (ps == null) ps = smr.gameObject.AddComponent<PlanarShadow>();
            ps.Bind(characterRoot, smr);
            return true;
        }

        void Bind(Transform characterRoot, SkinnedMeshRenderer smr)
        {
            root = characterRoot;
            source = smr;
            mpb = new MaterialPropertyBlock();
            if (shadow == null)
            {
                var go = new GameObject("PlanarShadow");
                go.transform.SetParent(smr.transform.parent, false);
                go.transform.localPosition = smr.transform.localPosition;
                go.transform.localRotation = smr.transform.localRotation;
                shadow = go.AddComponent<SkinnedMeshRenderer>();
            }
            shadow.sharedMesh = smr.sharedMesh;
            shadow.bones = smr.bones;
            shadow.rootBone = smr.rootBone;
            shadow.updateWhenOffscreen = true;
            shadow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shadow.receiveShadows = false;
            shadow.skinnedMotionVectors = false;
            var mats = new Material[smr.sharedMesh.subMeshCount];
            for (int i = 0; i < mats.Length; i++) mats[i] = material;
            shadow.sharedMaterials = mats;
            own.Clear();
            if (root != null) own.AddRange(root.GetComponentsInChildren<Collider>(true));
        }

        void LateUpdate()
        {
            if (shadow == null || source == null) return;
            bool want = !Gladiator.Core.GameSettings.PS3; // PS3: the sun casts real shadows
            if (!want || !Crowd) { if (shadow.forceRenderingOff == want) shadow.forceRenderingOff = !want; }
            if (shadow.enabled != source.enabled || shadow.gameObject.activeSelf != source.gameObject.activeSelf)
            {
                shadow.enabled = source.enabled;
                shadow.gameObject.SetActive(source.gameObject.activeSelf);
            }
            Vector3 pos = root != null ? root.position : transform.position;
            // the crowd (big battles): a body far from the camera casts no shadow (its skinning is saved too)
            if (Crowd && !crowdBounds)
            {
                crowdBounds = true; // fixed bounds: culled with its body instead of measured from the bones each frame
                shadow.updateWhenOffscreen = false;
                shadow.localBounds = new Bounds(Vector3.zero, new Vector3(4.5f, 3.6f, 4.5f));
            }
            if (Crowd && want)
            {
                if (camFrame != Time.frameCount) { camFrame = Time.frameCount; var cam = Camera.main; camPos = cam != null ? cam.transform.position : Vector3.zero; }
                bool far = (pos - camPos).sqrMagnitude > CrowdShadowDistance * CrowdShadowDistance;
                if (shadow.forceRenderingOff != far) shadow.forceRenderingOff = far;
                if (far) return;
            }
            // the ground under the feet: looked for again every few frames (and at once after a big move)
            if (--groundIn > 0 && Mathf.Abs(pos.y - lastY) < 0.3f) return;
            groundIn = 5 + (phase++ & 3);
            lastY = pos.y;
            Vector3 from = pos + Vector3.up * 0.6f;
            float ground = from.y - 0.6f;
            int n = Physics.RaycastNonAlloc(from, Vector3.down, hitBuffer, 30f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var h = hitBuffer[i];
                if (own.Contains(h.collider) || h.collider.attachedRigidbody != null) continue;
                if (h.distance < best) { best = h.distance; ground = h.point.y; }
            }
            mpb.SetFloat(GroundId, ground);
            shadow.SetPropertyBlock(mpb);
        }

        /// <summary>Big battles: the shadows of the bodies farther than <see cref="CrowdShadowDistance"/> from the camera are left out.</summary>
        public static bool Crowd;
        public const float CrowdShadowDistance = 22f;
        static int camFrame = -1, phase;
        static Vector3 camPos;
        static readonly RaycastHit[] hitBuffer = new RaycastHit[32];
        int groundIn;
        bool crowdBounds;
        float lastY = float.MinValue;

        void OnDestroy()
        {
            if (shadow != null) Destroy(shadow.gameObject);
        }
    }
}
