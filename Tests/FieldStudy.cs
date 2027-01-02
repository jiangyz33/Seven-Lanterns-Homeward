// Optional editor-only experiment. Install this file beside LanternStudio.cs in
// a disposable project. Restore the comparison records with PackBestiary.py.
// It only reads the saved scene. Run with a real Direct3D 11 device in batch mode.
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Globalization;
using UnityEngine;
using UnityEditor;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;
using Watch=System.Diagnostics.Stopwatch;

internal static partial class LanternStudio
{
    sealed partial class Comparison
    {
        readonly List<Transform> contact=new List<Transform>();
        public void Foot(string key,V at,float yaw)
        {
            if(key=="B1"||key[0]=='F')return;
            var parent=new GameObject("Subject origin").transform;
            parent.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
            LanternShade.Quad(key,parent,true);
            contact.Add(parent);
        }
        public void Strip()
        {
            foreach(var t in contact)Object.DestroyImmediate(t.gameObject);
            contact.Clear();
        }
        public int Contacts=>contact.Count;
        public void WorldCamera(V eye,V aim,float fov)
        {
            camera.cullingMask=~0;
            camera.clearFlags=CameraClearFlags.Skybox;
            camera.nearClipPlane=.05f;camera.fieldOfView=fov;
            camera.transform.position=eye;camera.transform.LookAt(aim);
            leftEye=eye-camera.transform.right*.032f;
            rightEye=eye+camera.transform.right*.032f;
        }
        public void State(int state,float seconds)
        {
            Choose(state>0);
            foreach(var t in contact)t.gameObject.SetActive(state==3);
            Shader.SetGlobalFloat(AirTime,state==1 ? -1 : 1+seconds);
        }
        public void Frame(string path,int variant)
        {
            State(variant,1.28f);
            Write(path);
        }
        public int VisiblePieces()
        {
            var planes=GeometryUtility.CalculateFrustumPlanes(camera);
            // Count actor components with bounds inside the camera frustum.
            return filters.Count(f=>f.sharedMesh && f.gameObject.activeInHierarchy &&
                GeometryUtility.TestPlanesAABB(planes,f.GetComponent<MeshRenderer>().bounds));
        }
    }

    public static void Scenery()=>Fields(false);
    public static void InWorld()=>Fields(true);
    static void Fields(bool timing)
    {
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)
            throw new InvalidDataException("Graphics device missing");
        var q=Open();LanternSculpt.Verify(q);
        bool previousAsync=ShaderUtil.allowAsyncCompilation;
        float study=Shader.GetGlobalFloat(AirTime);
        string path=Home+(timing?"Range/":"Backdrop/");
        Directory.CreateDirectory(path);
        const int n=32, reps=3;
        var order=new int[,]{{0,1,3,2},{1,2,0,3},{2,3,1,0},{3,0,2,1}};
        var labels=new[]{"Earlier","Sculpted","Moving","Living"};
        var clock=new Watch();
        var csv=new StringBuilder("View,Variant,Actors,Triangles,Slots,Contacts,Particles,MedianMs,P95Ms");
        for(int k=0;k<n;k++)csv.Append(",Pass"+(k+1));
        csv.AppendLine();
        int locations=0;
        using var stage=new Comparison(q,timing?1920:1500,4);
        V P(float x,float y,float z)=>new V(x,y,z);
        int placed=0;
        void Clear(){stage.Strip();stage.Reset();placed=0;}
        void Cast(string key,V at,float yaw)
        {
            stage.Place(key,at,yaw);if(key[0]=='N')at.y=q.watch.pier.y;
            stage.Foot(key,at,yaw);placed++;
        }
        void Survey(string view,V eye,V aim,float cover)
        {
            Canvas.ForceUpdateCanvases();
            foreach(var particle in Object.FindObjectsOfType<ParticleSystem>())
            {
                if(!particle.main.loop || !particle.main.playOnAwake || particle.isPaused)continue;
                particle.Simulate(8.271f,false,true,true);
                particle.Pause(false);
            }
            int weather=Object.FindObjectsOfType<ParticleSystem>().Sum(x=>x.particleCount);
            var env=Object.FindObjectsOfType<MeshRenderer>().Count(x=>x.gameObject.layer!=31&&x.enabled);
            stage.WorldCamera(eye,aim,90);
            stage.State(2,.8f);
            int visible=stage.VisiblePieces();
            if(visible<placed || env<10)throw new InvalidDataException("Missing subject or environment "+view);
            locations++;
            Debug.Log($"SCULPT FIELD VIEW {view} actors={placed} environment={env} pieces={visible} weather={weather} at={aim}");
            if(!timing)
            {
                stage.WorldCamera(eye,aim,cover);
                stage.Frame(path+view+"_old.jpg",0);
                stage.Frame(path+view+"_bare.jpg",2);
                stage.Frame(path+view+"_new.jpg",3);
                return;
            }
            for(int k=0;k<16;k++){stage.State(k%4,.4f);stage.DrawPair();}
            var times=new[]{new double[n],new double[n],new double[n],new double[n]};
            GC.Collect();
            for(int pass=0;pass<n;pass++)
            {
                // Four counterbalanced orders at eight camera angles. Camera changes and
                // mesh selection are excluded. The two synchronous readbacks are included.
                float angle=((pass/4)-3.5f)*2f;
                stage.WorldCamera(aim+Quaternion.Euler(0,angle,0)*(eye-aim),aim,90);
                for(int j=0;j<4;j++)
                {
                    int state=order[pass%4,j];
                    stage.State(state,.17f+pass*.109f);
                    stage.DrawPair();
                    clock.Restart();
                    for(int r=0;r<reps;r++)stage.DrawPair();
                    clock.Stop();
                    times[state][pass]=clock.Elapsed.TotalMilliseconds/reps;
                }
            }
            for(int k=0;k<4;k++)
            {
                var sorted=times[k].OrderBy(x=>x).ToArray();
                double median=(sorted[15]+sorted[16])*.5;
                int shadows=k==3?stage.Contacts:0;
                int tris=(k==0?stage.sourceTris:stage.freshTris)+shadows*2;
                string row=FormattableString.Invariant($"{view},{labels[k]},{placed},{tris},{stage.batches+shadows},{shadows},{weather},{median:F5},{sorted[30]:F5}");
                csv.Append(row);
                foreach(double val in times[k])csv.Append(',').Append(val.ToString("F5",CultureInfo.InvariantCulture));
                csv.AppendLine();Debug.Log("SCULPT FIELD RESULT "+row);
            }
        }

        try
        {
            ShaderUtil.allowAsyncCompilation=false;
            q.hud.gameObject.SetActive(false);
            q.camp.gameObject.SetActive(false);
            var v=q.watch.view;v.arena.SetActive(false);
            var lake=q.ramble;lake.land.SetActive(false);
            foreach(var island in q.v.roots)island.gameObject.SetActive(false);
            foreach(var f in q.v.foes)f.DisplayForm(0);
            RenderSettings.skybox=q.v.dusk;
            q.grove.gameObject.SetActive(true);
            foreach(var f in q.foes)f.rig.SetActive(false);
            var hart=q.foes[6].home;
            Debug.Log("SCULPT FIELD HART "+hart);
            Clear();Cast("B1",hart,180);
            Survey("B1",hart+P(-3.2f,1.62f,-6.6f),hart+P(0,2.36f,0),53);
            q.grove.gameObject.SetActive(false);
            var eyeX=new float[]{0,0,-2.1f,1.82f,-3.33f,2.4f,-2.3f,-3.11f};
            var eyeZ=new float[]{0,0,-7.72f,-5.73f,-6.36f,-4.45f,-6.93f,-5.73f};
            var center=new float[]{0,0,2.01f,2.26f,2.34f,1.56f,2.37f,1.92f};
            var angles=new float[]{0,0,66,54,51,57,60,64};
            for(int c=2;c<=7;c++)
            {
                Clear();
                var island=q.v.roots[c-2].gameObject;
                island.SetActive(true);
                var actor=q.v.foes[3];
                actor.DisplayForm(c);
                V anchor=actor.models[c-2].position;
                actor.DisplayForm(0);
                Cast("B"+c,anchor,180);
                Survey("B"+c,anchor+P(eyeX[c],1.62f,eyeZ[c]),anchor+P(0,center[c],0),angles[c]);
                if(c==5 && timing)
                {
                    // Cast one complete actor plus two full-size copies. Only the
                    // real body has a contact shadow. As in the single-body
                    // tests the targeting rings, telegraphs and HUD are absent.
                    foreach(int seat in new[]{2,3})
                    {
                        Clear();
                        var face=q.v.foes[seat];
                        face.DisplayForm(c);
                        V point=face.models[3].position;
                        face.DisplayForm(0);
                        string key=seat==2?"S52":"B5";
                        float radius=seat==2 ? 2.9f : 4.3f;
                        Cast(key,point,180);
                        for(int i=0;i<2;i++)
                        {
                            float direction=(i==0 ? 1.64f : -1.64f);
                            V echo=point+P(Mathf.Sin(direction),0,Mathf.Cos(direction))*radius;
                            stage.Place(key,echo,180);
                            placed++;
                        }
                        Survey(seat==2 ? "Fencer3":"Dancer3",
                            point+P(0,1.62f,seat==2 ? -7.4f : -9.7f),point+P(0,1.51f,0),80);
                    }
                }
                if(c==6)
                {
                    Clear();var road=island.transform.position+P(0,0,14);
                    Cast("S60",road+P(-2.4f,0,.56f),160);
                    Cast("S62",road,180);
                    Cast("S61",road+P(2.4f,0,.56f),200);
                    Survey("Pass3",road+P(.32f,1.62f,-5.22f),road+P(0,1.43f,0),72);
                }
                island.SetActive(false);
            }
            Clear();lake.land.SetActive(true);
            foreach(var m in lake.pigments)m.SetFloat("_Hour",0);
            V land=lake.land.transform.position;
            V Bank(float x,float z)=>land+P(x,Places.Floor(x,z),z);
            Cast("F1",Bank(-3.67f,-33.6f),151);
            Cast("F3",Bank(-1.2f,-32.77f),171);
            Cast("F2",Bank(1.42f,-33.23f),186);
            Cast("F5",Bank(3.65f,-33.72f),207);
            Survey("Lake4",Bank(0,-40.3f)+V.up*1.62f,Bank(0,-33.2f)+V.up*1.42f,77);
            lake.land.SetActive(false);
            Clear();v.arena.SetActive(true);
            for(int j=0;j<3;j++)v.shores[j].SetActive(j==0);
            v.boats[0].localRotation=Quaternion.identity;
            RenderSettings.skybox=v.nights[0];
            var pier=q.watch.pier;
            var heights=new float[]{.8f,1.52f,1.27f,.98f,1.42f,1.05f,1.48f};
            void Mask(int k,float x,float z)=>Cast("N"+k,pier+P(x,heights[k],z),180+5*x);
            Mask(0,-3.94f,.48f);Mask(1,-2.12f,1.01f);Mask(3,0,0);Mask(2,2.14f,.85f);Mask(4,4,.29f);
            Survey("Night5",pier+P(.31f,1.62f,-6.39f),pier+P(0,1.13f,0),82);
            Clear();
            for(int j=0;j<4;j++)Mask(new[]{0,3,5,0}[j],(j-1.5f)*2.24f,-.58f);
            for(int j=0;j<5;j++)Mask(new[]{4,1,2,1,4}[j],(j-2)*2.46f,2.51f);
            for(int j=0;j<5;j++)Mask(new[]{6,2,3,1,6}[j],(j-2)*2.63f,5.78f);
            Survey("Night14",pier+P(.2f,1.62f,-6.35f),pier+P(0,1.2f,1.1f),79);
            if(locations!=(timing?13:11))throw new InvalidDataException("Scene sample count");
            if(timing)File.WriteAllText(path+"Field.csv",csv.ToString(),new UTF8Encoding(false));
            Debug.Log($"SCULPT FIELD PASS scenes={locations} timing={timing} pairs={n} reps={reps} msaa=4 device={SystemInfo.graphicsDeviceName}");
        }
        finally
        {
            stage.Strip();Shader.SetGlobalFloat(AirTime,study);
            ShaderUtil.allowAsyncCompilation=previousAsync;
        }
    }

    sealed partial class Comparison
    {
        public void PortraitView(float yaw,float pitch,float fov,float fill)
        {
            camera.cullingMask=~0;
            camera.clearFlags=CameraClearFlags.Skybox;
            camera.nearClipPlane=.05f;camera.fieldOfView=fov;
            Focus(yaw,pitch,fill);
        }
        public string Lens(string key,V at)
        {
            V eye=camera.transform.position,dir=camera.transform.forward;
            return FormattableString.Invariant($"{key},{at.x:F4},{at.y:F4},{at.z:F4},{eye.x:F4},{eye.y:F4},{eye.z:F4},{dir.x:F5},{dir.y:F5},{dir.z:F5},{camera.fieldOfView:F2}");
        }
    }

    // The same meshes used for the benchmark, presented in their own world.
    // Align each pair to the union of the two silhouettes. All camera and
    // environment settings, including the particle snapshot, remain fixed.
    public static void Portraits()
    {
        var q=Open();LanternSculpt.Verify(q);
        var lake=q.ramble;
        var night=q.watch.view;
        string gallery=Home+"Portraits/";
        Directory.CreateDirectory(gallery);
        var lenses=new StringBuilder("Key,X,Y,Z,CameraX,CameraY,CameraZ,FwdX,FwdY,FwdZ,Fov\n");
        int count=0;
        float phase=Shader.GetGlobalFloat(AirTime);
        bool previousAsync=ShaderUtil.allowAsyncCompilation;
        using var stage=new Comparison(q,1080,4);
        void Sample(string key,V at,float yaw,float pitch,float fov,float fill=.805f)
        {
            stage.Strip();stage.Reset();
            stage.Place(key,at,180);
            var ground=at;if(key[0]=='N')ground.y=q.watch.pier.y;
            stage.Foot(key,ground,180);
            stage.PortraitView(yaw+180,pitch,fov,fill);
            Canvas.ForceUpdateCanvases();
            foreach(var particle in Object.FindObjectsOfType<ParticleSystem>())
            {
                if(!particle.main.loop||!particle.main.playOnAwake||particle.isPaused)continue;
                particle.Simulate(8.271f,false,true,true);particle.Pause(false);
            }
            stage.Frame(gallery+key+"_scene_old.jpg",0);
            stage.Frame(gallery+key+"_scene_new.jpg",3);
            lenses.AppendLine(stage.Lens(key,at));
            count++;
        }
        V P(float x,float y,float z)=>new V(x,y,z);
        try
        {
            ShaderUtil.allowAsyncCompilation=false;
            q.hud.gameObject.SetActive(false);q.camp.gameObject.SetActive(false);
            lake.land.SetActive(false);night.arena.SetActive(false);
            foreach(var island in q.v.roots)island.gameObject.SetActive(false);
            foreach(var f in q.v.foes)f.DisplayForm(0);
            RenderSettings.skybox=q.v.dusk;
            q.grove.gameObject.SetActive(true);
            foreach(var f in q.foes)f.rig.SetActive(false);
            Sample("B1",q.foes[6].home,26,-4,51,.837f);
            float[] forestYaw={0,39,-32,14,-9,24,0,-29};
            for(int i=1;i<8;i++)
            {
                if(i==6)continue;
                // Two mobile fighters stand a step along their patrol path,
                // clearing a tall column and the gate rail. Same marks for both versions.
                var walk=i==1?P(-.53f,0,-1.3f):i==5?V.forward*.84f:V.zero;
                int elevation=i==4?10:i==1||i==5?7:4;
                Sample("F"+i,q.foes[i].home+walk,forestYaw[i],elevation,47,elevation==4 ? .802f : .808f);
            }
            q.grove.gameObject.SetActive(false);
            var titleYaw=new float[]{0,0,24,-29,31,-28,19,24};
            var shoulder=new float[,]{{25,23,-22},{-29,37,28},{28,13,-22},
                {-22,-36,33},{24,32,-21},{29,29,-28}};
            for(int c=2;c<=7;c++)
            {
                var island=q.v.roots[c-2].gameObject;
                island.SetActive(true);
                for(int j=0;j<4;j++)
                {
                    var foe=q.v.foes[j];
                    foe.DisplayForm(c);
                    var stand=foe.models[c-2].position;
                    foe.DisplayForm(0);
                    if(j==3)Sample("B"+c,stand,titleYaw[c],c==3?-6:-3,48,.827f);
                    else Sample("S"+c+j,stand,shoulder[c-2,j],j==1?2:5,49);
                }
                island.SetActive(false);
            }
            night.arena.SetActive(true);
            float[] lift={.8f,1.52f,1.27f,.98f,1.42f,1.05f,1.48f};
            float[] yaw={35,-34,29,-23,14,-33,38};
            for(int k=0;k<7;k++)
            {
                int region=k%3;
                for(int j=0;j<3;j++)night.shores[j].SetActive(j==region);
                night.boats[region].localRotation=Quaternion.identity;
                RenderSettings.skybox=night.nights[region];
                Sample("N"+k,q.watch.pier+P(0,lift[k],0),yaw[k],k==6?0:3,48,.791f);
            }
            if(count!=38)throw new InvalidDataException("Missing world portrait");
            File.WriteAllText(gallery+"Cameras.csv",lenses.ToString(),new UTF8Encoding(false));
            Debug.Log($"SCULPT PORTRAITS PASS pairs={count} sources=76 pixels=1080");
        }
        finally
        {
            stage.Strip();
            Shader.SetGlobalFloat(AirTime,phase);ShaderUtil.allowAsyncCompilation=previousAsync;
        }
    }
}
