using UnityEditor;

namespace CuuCung.EditorTools
{
    /// <summary>Mọi ảnh trong Assets/_Game/Resources và Assets/_Game/Art tự import thành Sprite (UI), không nén mạnh.</summary>
    public class SpriteImportRules : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/_Game/Resources/") && !assetPath.StartsWith("Assets/_Game/Art/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.filterMode = UnityEngine.FilterMode.Bilinear;
        }
    }
}
