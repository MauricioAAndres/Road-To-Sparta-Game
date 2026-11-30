using UnityEditor;

namespace Gladiator.EditorTools
{
    /// <summary>
    /// Import settings for the painted art (Resources/Art: cover, title, loading and chapter screens) and the speakers'
    /// portraits (Resources/Portraits): full resolution, no power-of-two rescale, high quality compression. They are
    /// shown at the screen's own resolution, not through the PS2 frame, so they must stay sharp.
    /// </summary>
    public class ArtImport : AssetPostprocessor
    {
        const string Art = "Assets/Resources/Art/";
        const string Portraits = "Assets/Resources/Portraits/";
        public override uint GetVersion() => 1;

        void OnPreprocessTexture()
        {
            bool art = assetPath.StartsWith(Art), portrait = assetPath.StartsWith(Portraits);
            if (!art && !portrait) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = portrait; // the portraits are drawn small; the screens fill the window
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.sRGBTexture = true;
            ti.isReadable = false;
            ti.filterMode = UnityEngine.FilterMode.Trilinear;
            ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            ti.maxTextureSize = art ? 2048 : 512;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
