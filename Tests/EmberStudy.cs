// Optional comparison. Use a disposable copy with EarlierLamp.asset and
// EarlierSun.asset from the study archive in Assets/Dawn/Editor.
using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Text;
using System.Linq;
using V3=UnityEngine.Vector3;
using Obj=UnityEngine.Object;

internal static partial class LanternStudio
{
    public static void EmberStudy()
    {
        var q=Open();
        var bank=q.v.foes[3].finale;
        bool prior=ShaderUtil.allowAsyncCompilation;
        string dir=Home+"Embers/";
        Directory.CreateDirectory(dir);
        var camera=new GameObject("Filigree").AddComponent<Camera>();
        camera.enabled=false;camera.fieldOfView=42;
        camera.nearClipPlane=.04f;camera.farClipPlane=25;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color(.058f,.091f,.14f,1);
        camera.cullingMask=1<<30;
        const int w=800;
        var oldRT=RenderTexture.active;
        var target=new RenderTexture(w,w,24,RenderTextureFormat.ARGB32){antiAliasing=4};
        var image=new Texture2D(w,w,TextureFormat.RGB24,false);
        camera.targetTexture=target;
        var board=new GameObject("Rehearsal");
        board.layer=30;
        var filter=board.AddComponent<MeshFilter>();
        var mr=board.AddComponent<MeshRenderer>();
        var rows=new StringBuilder("Label,Variant,Yaw,Elevation,Pixels,Bright,Center,BrightCenter,CenterMean,VertexCount,Triangles,Slots,Colors\n");
        var place=new V3(1080,4,91);
        board.transform.position=place;
        var source=new Mesh[2];
        var proposed=new Mesh[2];
        string[] types={"Lamp","Sun"};
        try
        {
            ShaderUtil.allowAsyncCompilation=false;
            for(int kind=0;kind<2;kind++)
            {
                bool sun=kind!=0;
                var t=bank[sun?35:27];
                mr.sharedMaterials=t.GetComponent<MeshRenderer>().sharedMaterials;
                var prev=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Dawn/Editor/Earlier"+types[kind]+".asset");
                source[kind]=prev?prev:t.GetComponent<MeshFilter>().sharedMesh;
                if(source[kind].vertexCount!=(sun?7704:3264))
                    throw new InvalidDataException("Provide original mesh from the study archive");
                proposed[kind]=FoeArt.FinaleLayer(sun);
                CheckObject(proposed[kind],sun);
                for(int yaw=0;yaw<360;yaw+=15)
                foreach(int elevation in new[]{-42,-18,0,24})
                {
                    camera.transform.position=place+Quaternion.Euler(elevation,yaw,0)*V3.back*(sun?7.85f:3.27f);
                    camera.transform.LookAt(place);
                    for(int pass=0;pass<2;pass++)
                    {
                        string label=types[kind];
                        string variant=pass==0?"Before":"After";
                        Mesh m=filter.sharedMesh=pass==0?source[kind]:proposed[kind];
                        camera.Render();
                        RenderTexture.active=target;
                        image.ReadPixels(new Rect(0,0,w,w),0,0);
                        image.Apply(false);
                        RenderTexture.active=oldRT;
                        if(yaw%45==0 && (elevation==0 || elevation==-42))
                            File.WriteAllBytes(dir+label+variant+"_"+yaw+"_"+elevation+".jpg",image.EncodeToJPG(96));
                        var colors=image.GetPixels32();
                        var bg=colors[0];
                        int solid=0,bright=0,center=0,peak=0,lum=0;
                        for(int n=0;n<w*w;n++)
                        {
                            var p=colors[n];
                            if(Math.Abs(p.r-bg.r)+Math.Abs(p.g-bg.g)+Math.Abs(p.b-bg.b)<20)continue;
                            int y=(p.r*54+p.g*183+p.b*19)/256;
                            solid++;
                            if(y>=220)bright++;
                            if(n%w>=280 && n%w<520 && n/w>=280 && n/w<520)
                            {
                                center++;lum+=y;
                                if(y>=220)peak++;
                            }
                        }
                        if(solid<2600)throw new InvalidDataException("Invisible "+label);
                        rows.AppendLine(FormattableString.Invariant($"{label},{variant},{yaw},{elevation},{solid},{bright},{center},{peak},{lum/(float)Math.Max(center,1):F2},{m.vertexCount},{m.triangles.Length/3},{m.subMeshCount},{m.colors32.Distinct().Count()}"));
                    }
                }
            }
            File.WriteAllText(dir+"Relics.csv",rows.ToString(),new UTF8Encoding(false));
            Debug.Log("SCULPT GILDED PASS pairs=192 steps=24 pitch=4");
        }
        finally
        {
            camera.targetTexture=null;
            RenderTexture.active=oldRT;
            ShaderUtil.allowAsyncCompilation=prior;
            Obj.DestroyImmediate(camera.gameObject);
            Obj.DestroyImmediate(board);
            foreach(var mesh in proposed)if(mesh)Obj.DestroyImmediate(mesh);
            Obj.DestroyImmediate(target);Obj.DestroyImmediate(image);
        }
    }
}
