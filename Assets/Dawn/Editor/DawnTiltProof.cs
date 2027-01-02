using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Obj=UnityEngine.Object;

// A round spark conceals roll. Use the actual renderer settings and a single
// elongated calibration particle, then measure its principal axis in pixels.
public static class DawnTiltProof
{
    const int Size=160;
    public static void Inspect() { Measure(true); }
    public static void Survey() { Measure(false); }

    static void Measure(bool requireStable)
    {
        if(!Application.isBatchMode || SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
            throw new InvalidOperationException("Run the tilt proof in a batch editor with graphics.");
        var scene=EditorSceneManager.OpenScene(Forge.Scene);
        var sources=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ParticleSystemRenderer>(true)).ToArray();
        var rig=new GameObject("Tilt probe");
        var eye=new GameObject("Tilt camera").AddComponent<Camera>();
        var sheet=new RenderTexture(Size,Size,24);
        var pixels=new Texture2D(Size,Size,TextureFormat.RGBA32,false);
        var active=RenderTexture.active;
        var white=new Material(Shader.Find("Dawn/Embers"));
        var wasAsync=ShaderUtil.allowAsyncCompilation;
        try
        {
            ShaderUtil.allowAsyncCompilation=false;
            var position=new Vector3(3000,110,1180);
            var pose=Quaternion.Euler(14,31,0);
            rig.transform.position=position;rig.layer=30;
            eye.enabled=false;eye.nearClipPlane=.02f;eye.farClipPlane=6;
            eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=Color.black;
            eye.cullingMask=1<<30;eye.fieldOfView=38;eye.targetTexture=sheet;eye.allowHDR=false;
            eye.transform.position=position-pose*Vector3.forward*2.6f;
            var ps=rig.AddComponent<ParticleSystem>();
            var r=rig.GetComponent<ParticleSystemRenderer>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.playOnAwake=false;main.loop=false;
            main.startLifetime=12;main.startSpeed=0;main.startSize3D=true;
            main.startSizeX=1.12f;main.startSizeY=.234f;main.startSizeZ=.234f;
            main.startRotation=.233f;main.simulationSpace=ParticleSystemSimulationSpace.World;
            var shape=ps.shape;shape.enabled=false;
            var emission=ps.emission;emission.enabled=false;
            ps.Emit(1);
            ps.Simulate(.02f,false,false,false);ps.Pause(false);
            if(ps.particleCount!=1)throw new Exception("Probe did not spawn");
            float Axis(float roll,float stereo)
            {
                eye.transform.SetPositionAndRotation(position+pose*new Vector3(stereo,0,-2.6f),pose*Quaternion.Euler(0,0,roll));
                eye.Render();
                RenderTexture.active=sheet;
                pixels.ReadPixels(new Rect(0,0,Size,Size),0,0,false);
                var pix=pixels.GetRawTextureData<Color32>();
                double x=0,y=0,xx=0,xy=0,yy=0,count=0;
                for(int i=0;i<pix.Length;i++)
                {
                    if(pix[i].r<90)continue;
                    double u=i%Size,v=i/Size;
                    x+=u;y+=v;xx+=u*u;yy+=v*v;xy+=u*v;count++;
                }
                if(count<40 || count>Size*Size*.6)throw new Exception("Probe pixels "+count);
                var a=xx-x*x/count;var b=yy-y*y/count;var c=xy-x*y/count;
                if(Math.Sqrt((a-b)*(a-b)+4*c*c)<.42*(a+b))throw new Exception("Probe not directional");
                return (float)(Math.Atan2(2*c,a-b)*.5*180.0/Math.PI);
            }
            float Test(float stereo)
            {
                var upright=Axis(0,stereo);
                var left=Axis(-37,stereo)-upright-37;
                var right=Axis(37,stereo)-upright+37;
                return Mathf.Max(Mathf.Abs(Mathf.DeltaAngle(0,left*2)),Mathf.Abs(Mathf.DeltaAngle(0,right*2)))*.5f;
            }
            r.sharedMaterial=white;r.maxParticleSize=1;r.allowRoll=true;
            float positive=Test(0);
            r.allowRoll=false;
            float negative=Test(0);
            Debug.Log($"HARBOR TILT controls rollOn={positive:F3} rollOff={negative:F3}");
            if(positive<34 || negative>1)throw new Exception("Tilt controls did not separate");
            int failed=0,checkedCount=0;
            float worst=0,goodWorst=0;
            foreach(var original in sources)
            {
                if(original.renderMode!=ParticleSystemRenderMode.Billboard)continue;
                EditorUtility.CopySerialized(original,r);
                r.enabled=true;r.sharedMaterial=white;
                r.minParticleSize=0;r.maxParticleSize=1;
                var error=Mathf.Max(Test(-.032f),Test(.032f));
                worst=Mathf.Max(worst,error);
                if(error>1)failed++;else goodWorst=Mathf.Max(goodWorst,error);
                checkedCount++;
            }
            Debug.Log($"HARBOR TILT systems={checkedCount} views={checkedCount*6} headRoll=+/-37 nonstable={failed} maxError={worst:F3} stableMax={goodWorst:F3}");
            if(checkedCount==0 || (requireStable && failed>0))throw new Exception("Billboard follows head tilt");
        }
        finally
        {
            ShaderUtil.allowAsyncCompilation=wasAsync;
            RenderTexture.active=active;eye.targetTexture=null;sheet.Release();
            Obj.DestroyImmediate(eye.gameObject);Obj.DestroyImmediate(rig);Obj.DestroyImmediate(pixels);
            Obj.DestroyImmediate(sheet);Obj.DestroyImmediate(white);
        }
    }
}
