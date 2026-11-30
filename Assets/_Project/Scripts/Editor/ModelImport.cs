using UnityEditor;
using UnityEngine;

namespace Gladiator.EditorTools
{
    /// <summary>
    /// Import settings for the generated models (Assets/Resources/Models): readable meshes (merged at run time by
    /// ModelProps), no materials, animations, cameras or lights of their own, and small textures for the PS2 look.
    /// </summary>
    public class ModelImport : AssetPostprocessor
    {
        const string Path = "Assets/Resources/Models/";
        const string TexPath = "Assets/Resources/Textures/";
        public override uint GetVersion() => 3; // bumped: the models' assets are imported again

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Path)) return;
            var mi = (ModelImporter)assetImporter;
            mi.isReadable = true;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importBlendShapes = false;
            mi.bakeAxisConversion = true;
            mi.meshCompression = ModelImporterMeshCompression.Medium;
            mi.meshOptimizationFlags = MeshOptimizationFlags.Everything;
            mi.addCollider = false;
        }

        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith(TexPath))
            {
                var tt = (TextureImporter)assetImporter;
                tt.maxTextureSize = 512;
                tt.mipmapEnabled = true;
                tt.wrapMode = TextureWrapMode.Repeat;
                tt.filterMode = FilterMode.Bilinear;
                tt.textureCompression = TextureImporterCompression.Compressed;
                tt.sRGBTexture = true;
                tt.isReadable = false;
                return;
            }
            if (!assetPath.StartsWith(Path)) return;
            var ti = (TextureImporter)assetImporter;
            ti.maxTextureSize = 512;
            ti.mipmapEnabled = true;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.sRGBTexture = true;
        }

        /// <summary>The generator painted the olive's bark and the campfire's stones purple: brown bark, grey stone.</summary>
        void OnPostprocessTexture(Texture2D tex)
        {
            if (assetPath.StartsWith(TexPath)) { Tileable(tex); return; }
            if (!assetPath.StartsWith(Path)) return;
            bool bark = assetPath.Contains("olive_tree"), stone = assetPath.Contains("campfire");
            if (!bark && !stone) return;
            var px = tex.GetPixels32();
            int n = 0;
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                int mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), mn = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                if (!(c.b > c.g + 8 && c.r >= c.g && mx - mn > 10)) continue; // purple: red and blue over green
                float v = mx;
                px[i] = bark ? new Color32((byte)(v * 0.95f), (byte)(v * 0.78f), (byte)(v * 0.6f), c.a)
                             : new Color32((byte)(v * 0.86f), (byte)(v * 0.83f), (byte)(v * 0.8f), c.a);
                n++;
            }
            tex.SetPixels32(px);
            tex.Apply(true);
            Debug.Log($"[MODELS] {assetPath}: {n} purple texels recoloured");
        }

        /// <summary>The generated ground textures: their seams hidden (each axis blended with itself turned half round),
        /// most of their own colour taken out and their brightness evened to about 0.8, so the vertex colours of each
        /// region still tint them.</summary>
        static void Tileable(Texture2D tex)
        {
            int w = tex.width, h = tex.height;
            var a = tex.GetPixels();
            var b = new Color[a.Length];
            for (int pass = 0; pass < 2; pass++)
            {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x;
                        float d = pass == 0 ? Mathf.Min(x, w - 1 - x) / (float)w : Mathf.Min(y, h - 1 - y) / (float)h;
                        float m = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(d / 0.22f));
                        int j = pass == 0 ? y * w + (x + w / 2) % w : ((y + h / 2) % h) * w + x;
                        b[i] = Color.Lerp(a[j], a[i], m);
                    }
                var t = a; a = b; b = t;
            }
            float mean = 0f;
            for (int i = 0; i < a.Length; i++) mean += a[i].grayscale;
            mean = Mathf.Max(0.05f, mean / a.Length);
            float k = 0.8f / mean;
            for (int i = 0; i < a.Length; i++)
            {
                Color c = a[i];
                float g = c.grayscale;
                c = Color.Lerp(new Color(g, g, g), c, 0.35f) * k;
                c.a = 1f;
                a[i] = c;
            }
            tex.SetPixels(a);
            tex.Apply(true);
            Debug.Log($"[MODELS] {tex.name}: made tileable (mean {mean:0.00})");
        }
    }
}
