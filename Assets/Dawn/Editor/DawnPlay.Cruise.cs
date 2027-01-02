using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using VRC.Udon;

// A director's camera over the rebuilt scene. The simulated visitor enters
// the lake, selects its camera mode and stays in the ClientSim copy. No
// scene, progress or server entities are created on the live account.
public static partial class DawnPlay
{
    public static void Cruise()
    {
        SessionState.SetBool(Key+".lakeCamera",true);Run();
    }
    static int take,exposed,wishCount;
    const int RuntimeFrames=1080;
    static Vector3 deltaAt;
    static Material[] lightSet;
    static Transform[] wildForms;
    static void BeginCruise(UdonBehaviour[] all)
    {
        SessionState.EraseBool(Key+".lakeCamera");
        lake=all.Single(b=>b.name.Contains("Ramble"));
        deltaAt=lake.GetProgramVariable<GameObject>("land").transform.position;
        wildForms=lake.GetProgramVariable<Transform[]>("actors");
        lightSet=lake.GetProgramVariable<Material[]>("pigments");
        take=0;wishCount=0;exposed=-1;
        step=109;deadline=EditorApplication.timeSinceStartup+720;
        Port(5.77f,-2.07f);take=-1;wait=Time.time+.48f;
    }
    static void ShootLake()
    {
        if(take<0){Use(74);take=0;wait=Time.time+.82f;return;}
        if(take==0)
        {
            Assert(AtLake(),"cruise arrival");
            lake.SendCustomEvent("Camera");take++;return;
        }
        if(take==1)
        {
            Assert(lake.GetProgramVariable<bool>("photo"),"cruise photo");
            SessionState.SetBool(Key+".reel",true);
            Time.captureFramerate=30;OpenReel();take++;
        }
        if(serialNumber>=RuntimeFrames)
        {
            Time.captureFramerate=0;
            foreach(var m in lightSet)m.SetFloat("_Hour",0);
            CloseReel();
            Assert(wishCount==16 && readErrors==0,"flight rehearsal "+wishCount+" drops="+readErrors);
            Debug.Log("CLOUDSEA REEL PASS actors=2 simulatedSenders="+wishCount+" frames="+serialNumber);
            End(true,"CRUISE");return;
        }
        wait=Time.time;
    }
    static void PlaceLight(float x,float z,float age)
    {
        // Use the cosmetic receiver on a disposable, offline test copy.
        // Space the flights out so the three nearby lanterns can be seen.
        Args(lake,"pid",++wishCount);
        Args(lake,"origin",deltaAt+new Vector3(x,Places.Floor(x,z),z));
        Args(lake,"delay",age);
        lake.RunProgram("__0_LightSky");
        Assert(LakeInt("inSky")==wishCount,$"invalid flight {wishCount} at {x:F2},{z:F2} from y={Places.Floor(x,z):F3}");
    }
    static void LakeCamera(Camera c,int frame)
    {
        float time=frame/30f;
        Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
        float Blend(float start,float seconds)=>Mathf.Clamp01((time-start)/seconds);
        void View(Vector3 from,Vector3 target,float fov)
        {
            c.transform.SetPositionAndRotation(from+deltaAt,Quaternion.LookRotation(target-from,Vector3.up));c.fieldOfView=fov;
        }
        void Beasts(int k,float fraction)
        {
            var body=wildForms[k];
            Assert(body.gameObject.activeInHierarchy,"missing field actor "+k);
            Vector3 p=body.position-deltaAt;
            Vector3 gaze=p+Vector3.up*(k==3?1.59f:1.045f);
            float pan=Mathf.Lerp(-.316f,.336f,fraction);
            View(gaze+body.forward*(k==3?3.838f:2.68f)+body.right*pan+Vector3.up*Mathf.Lerp(.54f,.39f,fraction),gaze,k==3?50:48);
        }
        if(frame==211 || frame==480)
        {
            Vector3 f=lake.GetProgramVariable<Vector3[]>("meadows")[frame==211?1:3];
            Port(f.x,f.z-2.1f,f.y);
        }
        if(frame==614)Port(1800,-45.21f,5.18f);
        float hour=Mathf.SmoothStep(0,1,Blend(20.5f,3.89f))+Mathf.SmoothStep(0,1,Blend(24.71f,3.41f));
        foreach(var m in lightSet)m.SetFloat("_Hour",hour);
        if(frame>=622 && frame<=818 && (frame-622)%14==0)
        {
            int i=(frame-622)/14;
            PlaceLight(((i*7)%15-7)*1.86f,-29.62f-(i%5)*.54f,.03f+((i*7)%11)*.294f);
        }
        if(frame==887)PlaceLight(.41f,-43.32f,.16f);
        if(time<4)
        {
            float u=Blend(0,4);
            View(P(0,6.62f,-51.46f+u*7.99f),P(-1.87f,6.38f+u*1.3f,1),55);
        }
        else if(time<7.6f)
        {
            float u=Blend(4,3.6f);
            View(P(4.65f-u*1.3f,1.37f+u*.27f,-25.91f),P(3.84f-u*.41f,-.05f,-21.91f),41);
        }
        else if(time<10.32f)Beasts(1,Blend(7.6f,2.72f));
        else if(time<13.25f)
        {
            float u=Blend(10.32f,2.93f);
            View(P(26.1f-7.11f*u,5.71f,11.97f-u*.81f),P(-9,8.91f,6),56);
        }
        else if(time<16.63f)
        {
            float u=Blend(13.25f,3.38f);
            View(P(-3.17f+3.22f*u,4.27f+u*1.14f,40.13f+3.26f*u),P(2.61f,9.86f+u*2.27f,55),67);
        }
        else if(time<19.6f)Beasts(3,Blend(16.63f,2.97f));
        else if(time<24.56f)
        {
            float u=Blend(19.6f,4.96f);
            View(P(59.92f-3.73f*u,24.75f+1.07f*u,13.79f-u*3.22f),P(-7.1f,4+u*3,0),58);
        }
        else if(time<29.59f)
        {
            float u=Blend(24.56f,5.03f);
            View(P(4-u*2.84f,2.53f+u*1.53f,-29.91f-u*3.79f),P(-3.57f-u*.98f,5.67f+u*2.01f,8),55);
        }
        else
        {
            float u=Blend(29.59f,6.41f);
            View(P(0,6.67f+u*.23f,-45.21f),P(0,9.2f+u*5.18f,0),54);
        }
    }
}
