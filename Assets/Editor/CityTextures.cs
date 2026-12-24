using UnityEditor;
using UnityEngine;

namespace HoverRacer
{
    /// Gives the city textures the right import settings, by file name.
    public class CityTextures : AssetPostprocessor
    {
        public const string Folder = "Assets/Resources/City/";

        public override uint GetVersion() { return 1; }

        /// Music stays compressed in memory, which keeps scheduled starts exact.
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Resources/Music/")) return;
            var a = (AudioImporter)assetImporter;
            AudioImporterSampleSettings s = a.defaultSampleSettings;
            s.loadType = assetPath.Contains("Intro") ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.8f;
            a.defaultSampleSettings = s;
        }

        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith("Assets/Resources/UI/"))
            {
                var ui = (TextureImporter)assetImporter;
                ui.npotScale = TextureImporterNPOTScale.None;
                ui.alphaIsTransparency = true;
                ui.mipmapEnabled = false;
                ui.wrapMode = TextureWrapMode.Clamp;
                ui.textureCompression = TextureImporterCompression.CompressedHQ;
                return;
            }
            if (!assetPath.StartsWith(Folder) && !assetPath.StartsWith("Assets/Resources/Car/")) return;
            var t = (TextureImporter)assetImporter;
            bool normal = assetPath.EndsWith("_Normal.png"), mask = assetPath.EndsWith("_Mask.png");
            t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = !normal && !mask;
            t.wrapMode = assetPath.EndsWith("Signs.png") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            t.mipmapEnabled = true;
            t.anisoLevel = 8;
            t.maxTextureSize = 2048;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
