using System;
using UnityEditor;
using UnityEngine;

// Keep the source maps out of the player. Only two packed arrays and the
// named art actually referenced in the saved scene belong to the build.
internal sealed class DawnWeaveImport : AssetPostprocessor
{
    internal const string Sources = "Assets/Dawn/Editor/SurfaceSource/";
    internal const string Art = "Assets/Dawn/Atelier/";
    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Art+"Objects/",StringComparison.Ordinal)) return;
        var m=(ModelImporter)assetImporter;
        m.importAnimation=false;
        m.animationType=ModelImporterAnimationType.None;
        m.importCameras=false;
        m.importLights=false;
        m.addCollider=false;
        m.materialImportMode=ModelImporterMaterialImportMode.None;
        m.importNormals=ModelImporterNormals.Import;
        m.importTangents=ModelImporterTangents.CalculateMikk;
        m.isReadable=true;
    }
    void OnPreprocessTexture()
    {
        if(assetPath.StartsWith("Assets/Dawn/Editor/CloudSource/",StringComparison.Ordinal))
        {
            var sky=(TextureImporter)assetImporter;
            sky.textureShape=TextureImporterShape.Texture2D;
            sky.textureType=TextureImporterType.Default;
            sky.sRGBTexture=false;
            sky.maxTextureSize=2048;
            sky.isReadable=true;
            sky.mipmapEnabled=false;
            sky.textureCompression=TextureImporterCompression.Uncompressed;
            return;
        }
        var data=assetPath.StartsWith(Sources,StringComparison.Ordinal);
        if(!data && !assetPath.StartsWith(Art,StringComparison.Ordinal))return;
        bool sprite=assetPath.Contains("/Sparks/");
        bool card=assetPath.Contains("/Painting/");
        bool mask=assetPath.Contains("_alpha_");
        bool set=assetPath.Contains("/Objects/");
        var ti=(TextureImporter)assetImporter;
        ti.textureType=TextureImporterType.Default;
        ti.sRGBTexture=false; // Built-in shaders use a display-space palette.
        ti.streamingMipmaps=false;
        ti.mipmapEnabled=!data;
        if(ti.mipmapEnabled)ti.mipmapFilter=TextureImporterMipFilter.KaiserFilter;
        ti.isReadable=data;
        ti.npotScale=TextureImporterNPOTScale.ToNearest;
        ti.anisoLevel=sprite?1:4;
        ti.wrapMode=(sprite||card)?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
        ti.maxTextureSize=data ? 512 : sprite ? 256 : set && !assetPath.Contains("chinese_screen") ? 512 : card ? 2048 : 1024;
        ti.textureCompression=data?TextureImporterCompression.Uncompressed:TextureImporterCompression.CompressedHQ;
        ti.alphaIsTransparency=(sprite||card) && !mask;
        ti.alphaSource=data||set?TextureImporterAlphaSource.None:TextureImporterAlphaSource.FromInput;
        ti.mipMapsPreserveCoverage=mask;
    }
}
