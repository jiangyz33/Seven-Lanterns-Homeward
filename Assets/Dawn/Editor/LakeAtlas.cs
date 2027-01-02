using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Author once from the same meshes the player will walk. No in-world camera.
internal static class LakeAtlas
{
    public const int Page=1024;
    public const float Extent=84;
    public const string PathName="Assets/Dawn/World/CloudmereMap.png";
    public static void Draft()
    {
        EditorSceneManager.OpenScene(Forge.Scene);
        var q=Object.FindObjectOfType<Quest>();
        Render(q.ramble,false);
    }
    static int Tone(string name)
    {
        switch(name){
            case "Cloud Banks":return 1;
            case "Lotus Pool":return 2;
            case "Boughs":return 3;
            case "Ink Spires":return 4;
            case "Pearl Falls":return 5;
            default:return 0;
        }
    }
    internal static Texture2D Render(Ramble r,bool bake)
    {
        var original=r.land.activeSelf;
        var rendering=SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null;
        if(!rendering)
        {
            var prior=AssetDatabase.LoadAssetAtPath<Texture2D>(PathName);
            if(!prior)throw new Exception("CLOUDSEA atlas needs one graphics-enabled bake");
            return prior;
        }
        var sh=Shader.Find("Hidden/Dawn/Atlas ink");
        if(!sh)throw new Exception("Atlas ink shader missing");
        if(ShaderUtil.ShaderHasError(sh))throw new Exception(string.Join(" ",ShaderUtil.GetShaderMessages(sh).Select(m=>m.line+" "+m.message)));
        var cam=new GameObject("绘图架").AddComponent<Camera>();
        cam.enabled=false;cam.orthographic=true;cam.orthographicSize=Extent;cam.aspect=1;
        cam.nearClipPlane=.3f;cam.farClipPlane=114;cam.backgroundColor=new Color(.049f,.087f,.12f);
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.transform.SetPositionAndRotation(r.land.transform.position+Vector3.up*106,Quaternion.LookRotation(Vector3.down,Vector3.forward));
        var rt=new RenderTexture(Page,Page,24){antiAliasing=4};cam.targetTexture=rt;
        var previous=RenderTexture.active;
        var readout=new Texture2D(Page,Page,TextureFormat.RGB24,false);
        r.land.SetActive(true);
        var visible=r.land.GetComponentsInChildren<Renderer>().Where(m=>m.enabled).ToArray();
        var canvases=r.land.GetComponentsInChildren<Canvas>().Where(c=>c.enabled).ToArray();
        var sources=visible.Select(m=>m.sharedMaterial).ToArray();
        var palette=sources.Where(m=>m).Distinct().ToDictionary(m=>m,m=>{
            var mat=new Material(sh);mat.SetFloat("_AtlasKind",Tone(m.name));
            if(m.name=="Boughs")mat.SetTexture("_Alpha",m.mainTexture);
            return mat;
        });
        byte[] image;
        try
        {
            foreach(var c in canvases)c.enabled=false;
            for(int j=0;j<visible.Length;j++)
            {
                var m=sources[j];var item=visible[j];
                if(!m || !(item is MeshRenderer) || m.name=="Drift grass" || m.name=="Lake silhouettes" ||
                    r.chests.Any(t=>item.transform.IsChildOf(t)) || r.actors.Any(t=>item.transform.IsChildOf(t)))
                    item.enabled=false;
                else item.sharedMaterial=palette[m];
            }
            cam.Render();RenderTexture.active=rt;
            readout.ReadPixels(new Rect(0,0,Page,Page),0,0);
            readout.Apply();
            image=readout.EncodeToPNG();
            Directory.CreateDirectory("Docs/Preview");
            File.WriteAllBytes("Docs/Preview/LakeMap.png",image);
        }
        finally
        {
            RenderTexture.active=previous;cam.targetTexture=null;rt.Release();
            Object.DestroyImmediate(rt);Object.DestroyImmediate(cam.gameObject);Object.DestroyImmediate(readout);
            foreach(var c in canvases)c.enabled=true;
            for(int j=0;j<visible.Length;j++){
                if(visible[j].enabled)visible[j].sharedMaterial=sources[j];
                visible[j].enabled=true;
            }
            foreach(var m in palette.Values)Object.DestroyImmediate(m);
            r.land.SetActive(original);
        }
        Debug.Log($"CLOUDSEA ATLAS size={Page} bytes={image.Length} models={visible.Length}");
        if(!bake)return null;
        if(!File.Exists(PathName) || !image.SequenceEqual(File.ReadAllBytes(PathName))){
            File.WriteAllBytes(PathName,image);
            AssetDatabase.ImportAsset(PathName,ImportAssetOptions.ForceSynchronousImport);
        }
        var ti=(TextureImporter)AssetImporter.GetAtPath(PathName);
        ti.sRGBTexture=true;ti.wrapMode=TextureWrapMode.Clamp;ti.filterMode=FilterMode.Trilinear;
        ti.mipmapEnabled=true;ti.streamingMipmaps=false;ti.isReadable=false;
        ti.textureCompression=TextureImporterCompression.CompressedHQ;
        ti.maxTextureSize=Page;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(PathName);
    }
}
