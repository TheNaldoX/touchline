using UnityEditor;
using UnityEngine;

namespace Touchline.Editor
{
    public sealed class PlayerTextureImport : AssetPostprocessor
    {
        public static bool ConfigureBadge(TextureImporter importer)
        {
            var android=importer.GetPlatformTextureSettings("Android");
            bool changed=importer.mipmapEnabled||importer.isReadable||importer.maxTextureSize!=512||importer.npotScale!=TextureImporterNPOTScale.None||importer.wrapMode!=TextureWrapMode.Clamp||!importer.alphaIsTransparency||!android.overridden||android.format!=TextureImporterFormat.ASTC_6x6||android.maxTextureSize!=512;
            importer.textureType=TextureImporterType.Default;importer.sRGBTexture=true;importer.mipmapEnabled=false;importer.isReadable=false;
            importer.maxTextureSize=512;importer.npotScale=TextureImporterNPOTScale.None;importer.wrapMode=TextureWrapMode.Clamp;importer.anisoLevel=0;
            importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Compressed;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings{name="Android",overridden=true,maxTextureSize=512,format=TextureImporterFormat.ASTC_6x6,compressionQuality=80});
            return changed;
        }
        void OnPreprocessTexture()
        {
            if(assetPath.StartsWith("Assets/Touchline/Resources/Logos/")){ConfigureBadge((TextureImporter)assetImporter);return;}
            if(!assetPath.StartsWith("Assets/Touchline/Resources/Models/skin-")&&!assetPath.EndsWith("Models/eyes-brown.png")&&!assetPath.EndsWith("Models/hair-short.png")&&!assetPath.StartsWith("Assets/Touchline/Resources/Models/hair-style-"))return;
            var importer=(TextureImporter)assetImporter;bool hair=assetPath.EndsWith("hair-short.png")||assetPath.Contains("Models/hair-style-");int size=assetPath.Contains("eyes-brown")||assetPath.Contains("Models/hair-style-")?512:1024;
            importer.textureType=TextureImporterType.Default;importer.sRGBTexture=true;importer.mipmapEnabled=true;importer.isReadable=false;
            importer.maxTextureSize=size;importer.anisoLevel=2;importer.alphaSource=hair?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;
            importer.alphaIsTransparency=hair;
            importer.textureCompression=TextureImporterCompression.Compressed;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings{name="Android",overridden=true,maxTextureSize=size,format=TextureImporterFormat.ASTC_6x6,compressionQuality=70});
        }
    }
}
