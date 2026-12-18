using UnityEditor;
using UnityEngine;

namespace CuuCung.EditorTools
{
    /// <summary>
    /// Mọi ảnh trong Assets/_Game/Resources và Assets/_Game/Art tự import thành Sprite cho UI:
    /// không nén (tránh vệt nén, viền răng cưa), có mipmap để ảnh thu nhỏ vẫn mịn, lọc Trilinear.
    /// Tăng Version khi đổi quy tắc để Unity tự import lại toàn bộ ảnh.
    /// </summary>
    public class SpriteImportRules : AssetPostprocessor
    {
        const uint Version = 2;
        public override uint GetVersion() => Version;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/_Game/Resources/") && !assetPath.StartsWith("Assets/_Game/Art/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = true;
            ti.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
            ti.filterMode = FilterMode.Trilinear;
            ti.anisoLevel = 1;
            ti.maxTextureSize = 4096;
            ti.wrapMode = TextureWrapMode.Clamp;
        }
    }
}
