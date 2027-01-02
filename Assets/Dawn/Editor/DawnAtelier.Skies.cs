using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;

// Bake the upper hemispheres only. Each channel holds a different radiance
// distribution, so all five skies share a single compressed player texture.
internal static partial class DawnAtelier
{
    const int Angle=2048,Altitude=512;
    const string HighAir=Art+"HighAir.asset";
    static void Skies(Quest q)
    {
        var layers=new[]{"kloofendal_48d_partly_cloudy","qwantani_dusk_2","qwantani_night","qwantani_sunrise"};
        var paths=layers.Select(l=>"Assets/Dawn/Editor/CloudSource/"+l+"_puresky_2k.hdr").ToArray();
        string version=Hash128.Compute("vault-2"+string.Join(" ",paths.Select(p=>AssetDatabase.GetAssetDependencyHash(p).ToString()))).ToString();
        var vault=AssetDatabase.LoadAssetAtPath<Texture2D>(HighAir);
        if(!vault||AssetImporter.GetAtPath(HighAir).userData!=version)
        {
            var bytes=new Color32[Angle*Altitude];
            for(int n=0;n<layers.Length;n++)
            {
                var map=DawnSurfaces.Need<Texture2D>(paths[n]);
                if(!map.isReadable||map.width!=Angle||map.height!=Altitude*2)
                    throw new InvalidDataException("Sky source "+map.name+" needs a reimport");
                var pixels=map.GetPixels(0,Altitude,Angle,Altitude);
                int offset=new[]{100,93,0,111}[n];
                for(int y=0;y<Altitude;y++)
                for(int x=0;x<Angle;x++)
                {
                    int k=y*Angle+x;
                    var c=pixels[y*Angle+((x+offset)%Angle)];
                    float y0=Mathf.Clamp01((c.r/(c.b+.004f)-.3f)/.53f);
                    float z=c.g;
                    float strength;
                    if(n==0)strength=.68f*y0+.32f*z/(.427f+z);
                    else if(n==1)strength=.4f*y0+.6f*(1.28f-1.47f/(1.02f+Math.Max(0,z-.53f)));
                    else if(n==2)strength=Mathf.Clamp01(1.26f-.85f/(.68f+Math.Max(0,z-.4f)));
                    else strength=Mathf.Clamp01(.48f*y0+.64f*(1.37f-1f/(.54f+Math.Max(0,z-.585f))));
                    bytes[k][n]=(byte)Mathf.Clamp(Mathf.RoundToInt(strength*255),0,255);
                }
            }
            vault=new Texture2D(Angle,Altitude,TextureFormat.RGBA32,true,true)
                {name="HighAir",wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            vault.SetPixels32(bytes);vault.Apply(true,false);
            EditorUtility.CompressTexture(vault,TextureFormat.BC7,TextureCompressionQuality.Normal);
            vault.Apply(false,true);AssetDatabase.CreateAsset(vault,HighAir);
            AssetImporter.GetAtPath(HighAir).userData=version;AssetDatabase.WriteImportSettingsIfDirty(HighAir);
        }
        foreach(var m in q.watch.view.nights.Concat(new[]{q.v.dusk,q.v.dawn}))
        {
            if(!m.HasProperty("_HighAir"))throw new InvalidDataException(m.name+" sky shader");
            m.SetTexture("_HighAir",vault);
            if(m.GetTexture("_HighAir")!=vault)throw new InvalidDataException(m.name+" sky texture");
            EditorUtility.SetDirty(m);
        }
        Debug.Log("WEAVE SKY 4 HDR hemispheres, 5 sky materials, 1 texture "+vault.format);
    }
}
