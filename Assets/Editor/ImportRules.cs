using UnityEditor;
using UnityEngine;

namespace HoverRacer
{
    /// Import settings for the car textures and the menu pictures.
    class ImportRules : AssetPostprocessor
    {
        public override uint GetVersion() { return 8; }

        /// Blue in a mask map lets the detail noise through. The city and car masks were made with it at zero.
        void OnPostprocessTexture(Texture2D t)
        {
            if (!assetPath.EndsWith("_Mask.png") || !(assetPath.StartsWith("Assets/Resources/City/") || assetPath.StartsWith("Assets/Resources/Car/"))) return;
            Color32[] c = t.GetPixels32();
            for (int i = 0; i < c.Length; i++) c[i].b = 255;
            t.SetPixels32(c);
            t.Apply(true);
        }

        void OnPreprocessTexture()
        {
            var t = (TextureImporter)assetImporter;
            string p = assetPath;
            if (p.StartsWith("Assets/Resources/Car/") && !p.Contains("/Car_"))
            {
                bool data = p.EndsWith("_Mask.png") || p.EndsWith("_Zones.png") || p.EndsWith("_Coat.png");
                t.sRGBTexture = !data;
                if (p.EndsWith("_Normal.png")) t.textureType = TextureImporterType.NormalMap;
                t.alphaIsTransparency = false;
                t.maxTextureSize = p.EndsWith("_Emissive.png") || (data && p.Contains("/Skins/")) ? 1024 : 2048;
                if (p.Contains("/Car/Show/") && !p.Contains("/Skins/")) t.maxTextureSize = p.EndsWith("_Emissive.png") ? 2048 : p.EndsWith("_Coat.png") ? 1024 : 4096; // the car selection screen
                t.textureCompression = TextureImporterCompression.CompressedHQ;
                t.anisoLevel = 4;
            }
            else if (p.StartsWith("Assets/Resources/Sakura/") || p.StartsWith("Assets/Resources/Scenery/"))
            {
                bool cutout = p.EndsWith("Blossom.png") || p.EndsWith("Tree.png") || p.EndsWith("/Bamboo.png") || p.EndsWith("/BambooLeaf.png") || p.EndsWith("/TuftBlue.png") || p.EndsWith("/TuftYellow.png") || p.EndsWith("/Sunflower.png") || p.EndsWith("Bush.png") || p.EndsWith("Petals.png") || p.EndsWith("Cedar.png") || p.EndsWith("Kelp.png") || p.EndsWith("Fish.png") || p.EndsWith("Reef.png");
                bool sky = p.EndsWith("/Sky.png") || p.EndsWith("/Fuji.png");
                if (p.EndsWith("_Mask.png")) t.sRGBTexture = false;
                if (p.EndsWith("_Normal.png")) t.textureType = TextureImporterType.NormalMap;
                t.npotScale = TextureImporterNPOTScale.None;
                t.wrapMode = sky || cutout && !p.EndsWith("Petals.png") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                if (p.EndsWith("/Sunset.jpg")) { t.maxTextureSize = 8192; t.wrapModeU = TextureWrapMode.Repeat; t.wrapModeV = TextureWrapMode.Clamp; }
                t.mipMapsPreserveCoverage = cutout; // or the blossom thins out in the distance
                t.alphaTestReferenceValue = 0.42f;
                t.textureCompression = TextureImporterCompression.CompressedHQ;
                t.anisoLevel = 8;
            }
            else if (p.StartsWith("Assets/Resources/Noise/"))
            {
                if (p.EndsWith("_Normal.png")) t.textureType = TextureImporterType.NormalMap; else t.sRGBTexture = false;
                t.alphaIsTransparency = false;
                t.wrapMode = TextureWrapMode.Repeat;
                t.textureCompression = TextureImporterCompression.CompressedHQ;
                t.anisoLevel = 8;
            }
            else if (p.StartsWith("Assets/Resources/UI/"))
            {
                bool photo = p.EndsWith(".jpg") || p.Contains("/Cars/") || p.Contains("/Tape/") && !p.EndsWith("/tape.png") && !p.EndsWith("/reel.png");
                t.sRGBTexture = true;
                t.mipmapEnabled = p.Contains("/Cars/") || p.EndsWith("Dials.png");
                t.npotScale = TextureImporterNPOTScale.None;
                t.wrapMode = TextureWrapMode.Clamp;
                t.alphaIsTransparency = !photo;
                t.textureCompression = photo ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            }
        }
    }
}
