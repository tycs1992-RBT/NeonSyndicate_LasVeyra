using UnityEditor;
using UnityEngine;

namespace NeonSyndicate.EditorTools
{
    /// <summary>
    /// Import settings of the Look Revamp maps (Resources/Look): colour maps stay sRGB, _N files are normal maps, _M files
    /// are plain numbers (occlusion, roughness, height or metal), everything repeats, has mip maps and sharp grazing angles.
    /// </summary>
    public sealed class LookSurfaceImport : AssetPostprocessor
    {
        private const string Folder = "Assets/NeonSyndicate/Resources/Look/";

        public override uint GetVersion() { return 3; }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder, System.StringComparison.Ordinal)) return;
            TextureImporter t = (TextureImporter)assetImporter;
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool normal = name.EndsWith("_N", System.StringComparison.Ordinal), mask = name.EndsWith("_M", System.StringComparison.Ordinal);
            bool cutout = name.EndsWith("_A", System.StringComparison.Ordinal);
            t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = !normal && !mask;
            t.mipmapEnabled = true;
            t.wrapMode = cutout ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = mask ? 4 : 8;
            t.maxTextureSize = name.StartsWith("Sprays", System.StringComparison.Ordinal) ? 4096 : 2048;
            t.alphaIsTransparency = cutout;
            t.mipMapsPreserveCoverage = cutout;
            if (cutout) t.alphaTestReferenceValue = 0.4f;
            t.textureCompression = mask ? TextureImporterCompression.Compressed : TextureImporterCompression.CompressedHQ;
        }
    }
}
