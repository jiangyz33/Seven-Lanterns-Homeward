using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEditor;
using V=UnityEngine.Vector3;
using O=UnityEngine.Object;

// Optional editor study. Run LanternStudio.GlassSight on an isolated copy.
// Compare the old full-sized ghost, actual reflection and a control image
// without the test shell. All other positions, particles and floor marks stay.
internal static partial class LanternStudio
{
    public static void GlassSight()
    {
        Quest q=Open();
        LanternSculpt.Verify(q);
        string dir=Home+"Glass/";
        Directory.CreateDirectory(dir);
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var arrange=typeof(Crown).GetMethod("ArrangeMirrors",flags);
        var table=new StringBuilder("Key,Copy,Eye,Distance,Side,Scale,SceneBefore,SceneAfter,CenterBefore,CenterAfter,TrueDrift,FakeDrift\n");
        q.hud.gameObject.SetActive(false);
        q.camp.gameObject.SetActive(false);
        q.ramble.land.SetActive(false);
        q.watch.view.arena.SetActive(false);
        q.grove.gameObject.SetActive(false);
        foreach(var island in q.v.roots)island.gameObject.SetActive(island==q.v.roots[3]);
        foreach(var f in q.v.foes)f.DisplayForm(0);
        foreach(var particle in O.FindObjectsOfType<ParticleSystem>())
        {
            if(!particle.main.loop||!particle.main.playOnAwake||particle.isPaused)continue;
            particle.Simulate(8.271f,false,true,true);
            particle.Pause(false);
        }
        RenderSettings.skybox=q.v.dusk;
        var cam=new GameObject("Glass sight").AddComponent<Camera>();
        cam.enabled=false;
        cam.clearFlags=CameraClearFlags.Skybox;
        cam.fieldOfView=67;
        cam.nearClipPlane=.05f;
        cam.farClipPlane=150;
        cam.cullingMask=~0;
        const int width=640,height=360;
        const int midX=width/4, midY=height/4;
        var screen=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32){antiAliasing=4};
        var shot=new Texture2D(width,height,TextureFormat.RGB24,false);
        var hi=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32){antiAliasing=4};
        var press=new Texture2D(1920,1080,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        bool priorAsync=ShaderUtil.allowAsyncCompilation;
        float original=Shader.GetGlobalFloat("_DawnStudyPhase");
        int count=0,folded=0,rest=0;
        Color32[] Frame(string path=null)
        {
            var target=path==null?screen:hi;
            var tex=path==null?shot:press;
            cam.targetTexture=target;
            cam.Render();
            RenderTexture.active=target;
            tex.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
            tex.Apply();
            RenderTexture.active=previous;
            if(path!=null){File.WriteAllBytes(path,tex.EncodeToJPG(95));return null;}
            return tex.GetPixels32();
        }
        int Delta(Color32[] a,Color32[] b,out int center)
        {
            int n=0;
            center=0;
            for(int y=0;y<height;y++)
            for(int x=0;x<width;x++)
            {
                int i=y*width+x;
                Color32 o=a[i],p=b[i];
                if(Math.Abs(o.r-p.r)+Math.Abs(o.g-p.g)+Math.Abs(o.b-p.b)<=30)continue;
                n++;
                if(x>=midX && x<width-midX && y>=midY && y<height-midY)center++;
            }
            return n;
        }
        try
        {
            ShaderUtil.allowAsyncCompilation=false;
            Shader.SetGlobalFloat("_DawnStudyPhase",2.271f);
            foreach(int seat in new[]{2,3})
            {
                var unit=q.v.foes[seat];
                string key=seat==2?"S52":"B5";
                void Set(string name,object v)=>typeof(Crown).GetField(name,flags).SetValue(unit,v);
                void Show(bool on,V pos)=>arrange.Invoke(unit,new object[]{true,on,pos});
                Set("region",5);Set("beat",1);
                unit.DisplayForm(5);
                for(int which=0;which<2;which++)
                {
                    Show(false,V.zero);
                    var root=unit.echoes[which];
                    var ring=root.GetChild(0);
                    var shell=root.GetChild(1);
                    V at=root.position,defender=unit.transform.position;
                    V across=(at-defender).normalized;
                    V lateral=V.Cross(V.up,across);
                    unit.transform.rotation=Quaternion.LookRotation(across);
                    Show(false,V.zero);
                    V position=ring.position;
                    V clue=unit.mirrorRing.position;
                    V aim=unit.emblems[3].position;
                    foreach(float h in new[]{.72f,1.05f,1.60f,1.755f,2.05f,2.45f})
                    foreach(float d in new[]{.38f,.72f,1.08f,1.35f,1.90f,4.30f})
                    {
                        V eye=at+V.up*h+across*d+lateral*.15f;
                        foreach(int side in new[]{-1,1})
                        {
                            V lens=eye+lateral*(side*.032f);
                            cam.transform.SetPositionAndRotation(lens,Quaternion.LookRotation(aim-eye));
                            Show(false,eye);
                            var old=Frame();
                            shell.gameObject.SetActive(false);
                            var empty=Frame();
                            Show(true,eye);
                            var updated=Frame();
                            float ratio=shell.gameObject.activeSelf?shell.localScale.x:0;
                            int before=Delta(old,empty,out int oldCenter);
                            int after=Delta(updated,empty,out int newCenter);
                            float trueShift=V.Distance(unit.mirrorRing.position,clue);
                            float shift=V.Distance(ring.position,position);
                            if(trueShift>.0003f||shift>.0003f||V.Distance(aim,unit.emblems[3].position)>.0003f)
                                throw new InvalidDataException(key+" moved clue");
                            if(d<.9f)
                            {
                                if(ratio!=0 || after!=0)throw new InvalidDataException(key+" residual view "+after);
                                folded++;
                            }
                            if(d>4)
                            {
                                if(ratio!=1 || Delta(old,updated,out int _)!=0)throw new InvalidDataException(key+" distant image");
                                rest++;
                            }
                            table.AppendLine(FormattableString.Invariant($"{key},{which},{h:F3},{d:F2},{side},{ratio:F6},{before},{after},{oldCenter},{newCenter},{trueShift:F7},{shift:F7}"));
                            count++;
                        }
                        if(which==0 && h==1.755f)
                        {
                            string name=dir+key+"_"+Mathf.RoundToInt(d*100);
                            cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
                            Show(false,eye);Frame(name+"Old.jpg");
                            Show(true,eye);Frame(name+"New.jpg");
                        }
                    }
                }
                unit.DisplayForm(0);
            }
            File.WriteAllText(dir+"Stereo.csv",table.ToString());
            Debug.Log($"SCULPT STEREO PASS samples={count} folded={folded} distant={rest} view={width}x{height} separation=64mm");
        }
        finally
        {
            RenderTexture.active=previous;
            ShaderUtil.allowAsyncCompilation=priorAsync;
            Shader.SetGlobalFloat("_DawnStudyPhase",original);
            cam.targetTexture=null;
            O.DestroyImmediate(screen);O.DestroyImmediate(hi);
            O.DestroyImmediate(press);O.DestroyImmediate(shot);
            O.DestroyImmediate(cam.gameObject);
        }
    }
}
