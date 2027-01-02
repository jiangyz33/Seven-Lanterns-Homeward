using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

// Editor-only comparison of the SAME static views in two revisions.
// Samples include camera submission, raster and a small synchronized readback.
// They exclude Udon, simulation, stereo rendering and the VRChat client.
public static class DawnViewCost
{
    const int Count=20, Repeats=7, Batch=16;
    static string Num(double t)=>t.ToString("F3",CultureInfo.InvariantCulture);
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    public static void Inspect()=>Measure(false);
    public static void NoWeather()=>Measure(true);
    public static void FullQuay()=>Measure(false,true);
    // The same two views with increasing, then decreasing numbers of
    // occupied seats and lanterns. Only world geometry is represented.
    // There are no avatars, Udon, voice, networking or headset costs here.
    static void QuayViews(Quest q,Action<string,Vector3,Vector3,float> sample)
    {
        var lake=q.ramble;
        q.camp.gameObject.SetActive(false);
        q.grove.gameObject.SetActive(false);
        lake.land.SetActive(true);
        RenderSettings.skybox=q.v.dusk;
        var home=lake.land.transform.position;
        var flights=lake.lanterns;
        if(flights.Length!=24 || lake.fires.Length!=16 || lake.flotilla.Length!=6)
            throw new InvalidDataException("Quay benchmark requires a 24-seat hall");
        var old=flights.Select(renderer=>renderer.sharedMaterial).ToArray();
        var temporary=new List<Material>();
        try
        {
            foreach(var m in lake.pigments)m.SetFloat("_Hour",2);
            for(int i=0;i<flights.Length;i++)
            {
                // The game changes one material per flight. Hold the shader
                // clock still for repeatable amounts of transparent overlap.
                var copy=new Material(old[i]);
                temporary.Add(copy);
                copy.SetFloat("_Study",2.04f+(i*13%24)*.31f);
                copy.SetFloat("_Jade",i%5);
                flights[i].sharedMaterial=copy;
                float x=((i*7)%6-2.5f)*2.38f;
                float z=-40.65f+(i/6)*2.46f;
                flights[i].transform.SetPositionAndRotation(home+P(x,6.96f,z),Quaternion.Euler(0,-x*1.24f,0));
            }
            void Frame(int count,string pass)
            {
                for(int i=0;i<6;i++)
                {
                    int filled=Mathf.Clamp(count-4*i,0,4);
                    lake.flotilla[i].sharedMesh=lake.fires[(1<<filled)-1];
                    lake.clasps[i].SetActive(filled==4);
                    lake.burgees[i].SetActive(i==0 && count>0);
                    lake.tables[i].gameObject.SetActive(true);
                    lake.tables[i].text=(i==0 && count>0?"◆ ":"")+(i+1)+" · "+filled+"/4"+(filled==4?" ×":"");
                }
                for(int i=0;i<flights.Length;i++)flights[i].gameObject.SetActive(i<count);
                if(flights.Count(f=>f.gameObject.activeInHierarchy)!=count)
                    throw new InvalidDataException("Sky lamp count");
                string suffix=count.ToString("00",CultureInfo.InvariantCulture)+pass;
                sample("Seats"+suffix,home+P(.5f,6.67f,-54.5f),home+P(-7.4f,6,-50),70);
                sample("Sky"+suffix,home+P(0,6.67f,-46.18f),home+P(0,16.16f,-12),68);
            }
            foreach(int k in new[]{0,1,4,12,24})Frame(k,"A");
            foreach(int k in new[]{24,12,4,1,0})Frame(k,"B");
        }
        finally
        {
            for(int i=0;i<flights.Length;i++)
            {
                flights[i].sharedMaterial=old[i];flights[i].gameObject.SetActive(false);
            }
            foreach(var m in temporary)Object.DestroyImmediate(m);
            foreach(var m in lake.pigments)m.SetFloat("_Hour",0);
        }
    }
    static void Measure(bool noWeather,bool quayOnly=false)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Run in a closed project's batch editor only");
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)
            throw new InvalidOperationException("This test requires a real graphics device.");
        var scene=EditorSceneManager.OpenScene(Forge.Scene);
        var q=Object.FindObjectOfType<Quest>();
        var cam=new GameObject("Lighting review").AddComponent<Camera>();
        cam.enabled=false;cam.nearClipPlane=.045f;cam.farClipPlane=180;
        var rt=new RenderTexture(1920,1080,24){antiAliasing=4};
        rt.Create();cam.targetTexture=rt;
        var patch=new Texture2D(2,2,TextureFormat.RGB24,false);
        var sampled=new List<string>();
        var reserve=RenderTexture.active;
        bool oldAsync=ShaderUtil.allowAsyncCompilation;
        string folder="Logs/Atelier";
        Directory.CreateDirectory(folder);
        try
        {
            ShaderUtil.allowAsyncCompilation=false;
            q.hud.gameObject.SetActive(false);
            if(noWeather)
            {
                // Do not edit the saved scene or settings. Only the ambient
                // families are different here. The player and Udon are idle.
                var field=typeof(Quest).GetField("weather");
                if(field==null)throw new InvalidOperationException("No weather roots in this revision");
                foreach(var group in (GameObject[])field.GetValue(q))group.SetActive(false);
            }
            void Flush()
            {
                RenderTexture.active=rt;
                patch.ReadPixels(new Rect(958,538,2,2),0,0,false);
                RenderTexture.active=reserve;
            }
            void Sample(string key,Vector3 eye,Vector3 aim,float fov)
            {
                cam.transform.position=eye;
                cam.transform.LookAt(aim);
                cam.fieldOfView=fov;
                Canvas.ForceUpdateCanvases();
                foreach(var p in Object.FindObjectsOfType<ParticleSystem>())
                {
                    if(!p.main.loop || !p.main.playOnAwake || p.isPaused)continue;
                    p.Simulate(8.271f,false,true,true);p.Pause(false);
                }
                for(int i=0;i<8;i++)cam.Render();
                Flush();
                var planes=GeometryUtility.CalculateFrustumPlanes(cam);
                var candidates=Object.FindObjectsOfType<MeshFilter>().Where(f=>{
                    var r=f.GetComponent<MeshRenderer>();
                    return f.sharedMesh && r && r.enabled && GeometryUtility.TestPlanesAABB(planes,r.bounds);
                }).ToArray();
                long tris=0;
                foreach(var f in candidates)
                {
                    var m=f.sharedMesh;
                    for(int j=0;j<m.subMeshCount;j++)
                        if(m.GetTopology(j)==MeshTopology.Triangles)tris+=m.GetIndexCount(j)/3;
                }
                int num=Object.FindObjectsOfType<ParticleSystem>().Sum(p=>p.particleCount);
                var timer=new System.Diagnostics.Stopwatch();
                var timings=new double[Repeats];
                for(int k=0;k<Repeats;k++)
                {
                    timer.Restart();
                    for(int i=0;i<Batch;i++)cam.Render();
                    Flush();
                    timer.Stop();
                    timings[k]=timer.Elapsed.TotalMilliseconds/Batch;
                }
                var sorted=timings.OrderBy(x=>x).ToArray();
                sampled.Add(key+","+candidates.Length+","+tris+","+num+","+Num(sorted[Repeats/2])+","+string.Join(",",timings.Select(Num)));
                Debug.Log("VIEW "+key+" candidates="+candidates.Length+" tris="+tris+" particles="+num+" editorMs="+Num(sorted[Repeats/2]));
            }
            if(quayOnly)QuayViews(q,Sample);
            else
            {
                Sample("Camp",P(-2.5f,1.77f,-5),P(0,2.6f,5.9f),57);
                Sample("Foyer",P(0,1.7f,0),P(0,1.83f,7),62);
                q.camp.gameObject.SetActive(false);q.grove.gameObject.SetActive(true);
                foreach(var f in q.foes)f.rig.SetActive(true);
                Sample("Arrival",P(0,1.7f,60),P(0,2.3f,69),62);
                Sample("Hart",P(13,1.53f,107),P(14,2.36f,114),50);
                q.grove.gameObject.SetActive(false);
                for(int c=2;c<=7;c++)
                {
                    var island=q.v.roots[c-2];
                    island.gameObject.SetActive(true);
                    Vector3 o=island.position;
                    foreach(var f in q.v.foes)f.DisplayForm(c);
                    Sample("Land"+c,o+P(-1.4f,1.77f,1),o+P(.5f,2.4f,15),63);
                    if(c==2 || c==4 || c==7)Sample("Boss"+c,o+P(-1.65f,1.62f,83.9f),o+P(0,2.05f,90),52);
                    island.gameObject.SetActive(false);
                }
                var v=q.watch.view;
                v.arena.SetActive(true);
                for(int j=0;j<3;j++)
                {
                    foreach(var s in v.shores)s.SetActive(false);
                    v.shores[j].SetActive(true);v.boats[j].localRotation=Quaternion.identity;
                    RenderSettings.skybox=v.nights[j];
                    Vector3 o=q.watch.pier;
                    Sample("Dock"+(j+1),o+P(-1.17f,1.68f,-5.7f),o+P(0,3.24f,6.54f),64);
                }
                v.arena.SetActive(false);
                var lake=q.ramble;
                lake.land.SetActive(true);
                if(noWeather)lake.flurry.SetActive(false);
                RenderSettings.skybox=q.v.dusk;
                var home=lake.land.transform.position;
                foreach(var m in lake.pigments)m.SetFloat("_Hour",0);
                Vector3 Eye(float x,float z)=>home+P(x,Places.Floor(x,z)+1.67f,z);
                Sample("LakeDoor",Eye(0,-45.21f),home+P(0,7,0),56);
                Sample("LakePeak",Eye(58.14f,11.92f),home+P(-7.1f,4,0),58);
                Sample("LakeFalls",Eye(-2,44),home+P(1.87f,10,53),74);
                foreach(var m in lake.pigments)m.SetFloat("_Hour",2);
                Sample("LakeMoon",Eye(4,-29.91f),home+P(-3.57f,5.67f,8),55);
                foreach(var m in lake.pigments)m.SetFloat("_Hour",0);
            }
            if(sampled.Count!=Count)throw new InvalidDataException("Missing a benchmark camera.");
            sampled.Insert(0,"View,MeshCandidates,TriangleCandidates,ActiveParticles,EditorMedianMs,Pass1,Pass2,Pass3,Pass4,Pass5,Pass6,Pass7");
            File.WriteAllLines(folder+(quayOnly?"/Quay.csv":noWeather?"/NoWeather.csv":"/Views.csv"),sampled);
            Debug.Log("VIEW PASS count="+Count+" samples="+Repeats+" batch="+Batch+" size="+rt.width+"x"+rt.height+" MSAA="+rt.antiAliasing+" quay="+quayOnly+" noWeather="+noWeather+" GPU="+SystemInfo.graphicsDeviceName);
        }
        finally
        {
            ShaderUtil.allowAsyncCompilation=oldAsync;
            RenderTexture.active=reserve;
            cam.targetTexture=null;rt.Release();
            Object.DestroyImmediate(rt);Object.DestroyImmediate(patch);Object.DestroyImmediate(cam.gameObject);
        }
    }
}
