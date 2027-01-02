using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.Udon;
using VRC.SDKBase;

public static partial class DawnPlay
{
    // Disposable ClientSim map. Grant only the local weapon unlock bitmask,
    // then issue the real Pick / Use / Drop / Jump inputs at the camp post.
    // No effect method or Emit call is invoked by the test.
    public static void Palette()
    {
        SessionState.SetBool(Key+".palette",true);Run();
    }
    static int brush,artStep;
    static float artStart;
    static int beatBefore,interrupted;
    static bool chargedStroke;
    static ParticleSystem[] castGroup,scatterGroup,sealGroup;
    static ParticleSystem glowWard;
    static int Count(ParticleSystem[] systems)=>systems.Sum(p=>p.particleCount);
    static void PauseArt(int next,float seconds)
    {
        artStep=next;wait=Time.time+seconds;
    }
    // Sample a narrow cone at the very position the charge just crossed,
    // before moving the player to the attack stance. The cosmetic shoulder
    // is not a collider, so use its triangles, with the same winding rules
    // as Courtyard's double-sided pass.
    static void ExamineShoulder(UdonBehaviour stag)
    {
        var body=stag.GetProgramVariable<Transform>("trunk");
        var mesh=body.GetComponent<MeshFilter>().sharedMesh;
        var points=mesh.vertices;
        var index=mesh.triangles;
        var view=player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        int total=0,blocked=0;
        float nearest=10f;
        foreach(float side in new[]{-.032f,.032f})
        {
            var origin=body.InverseTransformPoint(view.position+view.rotation*(Vector3.right*side));
            for(int y=-2;y<=2;y++)
            for(int x=-3;x<=3;x++)
            {
                var dir=body.InverseTransformVector(view.rotation*new Vector3(.128f*x,.123f*y,1).normalized);
                float d=TriangleDistance(points,index,origin,dir);
                nearest=Mathf.Min(nearest,d);
                if(d<.26f)blocked++;
                total++;
            }
        }
        Debug.Log("WEAVE FLANK samples="+total+" nearerThan26cm="+blocked+" nearest="+nearest.ToString("F3")+" eye="+view.position);
        Assert(total==70 && blocked==0,"shoulder against eyes in stag recovery");
    }

    static float TriangleDistance(Vector3[] verts,int[] indices,Vector3 a,Vector3 dir)
    {
        float closest=float.PositiveInfinity;
        for(int i=0;i<indices.Length;i+=3)
        {
            var corner=verts[indices[i]];
            var x=verts[indices[i+1]]-corner;
            var y=verts[indices[i+2]]-corner;
            var p=Vector3.Cross(dir,y);
            float det=Vector3.Dot(x,p);
            if(Mathf.Abs(det)<.000001f)continue;
            var offset=a-corner;
            float u=Vector3.Dot(offset,p)/det;
            if(u<0 || u>1)continue;
            var q=Vector3.Cross(offset,x);
            float v=Vector3.Dot(dir,q)/det;
            float along=Vector3.Dot(y,q)/det;
            if(v>=0 && u+v<=1 && along>0)closest=Mathf.Min(closest,along);
        }
        return closest;
    }
    // These are mesh tests on both sides of the mask. Raycasts cannot see
    // cosmetic geometry, which deliberately has no physics colliders.
    static void ExamineHeart(UdonBehaviour stag)
    {
        var mask=stag.GetProgramVariable<Transform>("head");
        var heart=stag.GetProgramVariable<Transform>("heart");
        var filter=mask.GetComponent<MeshFilter>();
        var verts=filter.sharedMesh.vertices;
        var indices=filter.sharedMesh.triangles;
        var target=heart.TransformPoint(new Vector3(0,0,.12f));
        var view=player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        Vector3 offsetEye=Quaternion.Inverse(view.rotation)*(target-view.position);
        float screenY=.5f+.5f*offsetEye.y/(offsetEye.z*Mathf.Tan(33.5f*Mathf.Deg2Rad));
        Debug.Log($"WEAVE SIGHT chestY={screenY:F3} eye={view.position} target={target}");
        Assert(offsetEye.z>.65f && screenY>.32f && screenY<.68f,"chest outside main view");
        int trials=0,hidden=0;
        foreach(float h in new[]{1.28f,1.55f,1.76f,1.97f})
        foreach(float side in new[]{-.032f,.032f})
        {
            trials++;
            var eye=player.GetPosition()+new Vector3(side,h,0);
            var a=mask.InverseTransformPoint(eye);
            var dir=mask.InverseTransformPoint(target)-a;
            if(TriangleDistance(verts,indices,a,dir)<1f)hidden++;
        }
        Debug.Log("WEAVE STAG chest through mask blocked="+hidden+"/"+trials+" distance="+
            Vector3.Distance(target,player.GetTrackingData(VRC.SDKBase.VRCPlayerApi.TrackingDataType.Head).position).ToString("F2"));
        Assert(trials==8 && hidden==0,"mask occludes exposed lamp at melee range");
    }
    static void StartArt(UdonBehaviour[] all)
    {
        var keyring=all.First(o=>o.name.Contains("Voyage"));
        keyring.SetProgramVariable("arms",127);
        castGroup=blade.GetProgramVariable<ParticleSystem[]>("kindling");
        scatterGroup=blade.GetProgramVariable<ParticleSystem[]>("scatter");
        sealGroup=blade.GetProgramVariable<ParticleSystem[]>("imprint");
        glowWard=blade.GetProgramVariable<ParticleSystem>("wardStars");
        Assert(blade.GetProgramVariable<ParticleSystem[]>("motes").Length==3,"wake binding");
        Assert(castGroup.Length==7&&scatterGroup.Length==8&&sealGroup.Length==8&&glowWard,"particle bindings");
        var weather=quest.GetProgramVariable<GameObject[]>("weather");
        Assert(weather.Length==11&&weather.Count(o=>o.activeInHierarchy)==1,"only camp weather");
        int count=weather[0].GetComponentsInChildren<ParticleSystem>().Sum(p=>p.particleCount);
        Assert(count>15,"empty camp particles");
        Debug.Log("WEAVE LIVE CAMP "+count);
        Photo("AtelierStart");
        if(snapshots!=null){PauseArt(13,19.11f);return;}
        Port(-6,1);PauseArt(1,.48f);
    }
    // A few seconds of camera travel inside the live camp before recording
    // first-person inputs. No camera or capture object is saved in the world.
    static void FilmInn(Camera lens,float clock)
    {
        Vector3 from,target;
        float across=(clock%3.8f)/3.8f;
        float u=Mathf.SmoothStep(0,1,across);
        switch(Mathf.FloorToInt(clock/3.8f))
        {
            case 0:
                from=Vector3.Lerp(new Vector3(-2.51f,1.744f,-4.93f),new Vector3(-1.16f,1.659f,-3.176f),u);
                target=new Vector3(0,2.64f,5.97f);lens.fieldOfView=57;break;
            case 1:
                from=Vector3.Lerp(new Vector3(-.55f,1.78f,-.28f),new Vector3(.31f,1.686f,1.02f),u);
                target=new Vector3(0,1.832f,7);lens.fieldOfView=61;break;
            case 2:
                from=Vector3.Lerp(new Vector3(1.049f,1.226f,3.595f),new Vector3(-.452f,1.131f,3.907f),u);
                target=Vector3.Lerp(new Vector3(0,.943f,6.17f),new Vector3(0,1.467f,6.17f),u);lens.fieldOfView=54;break;
            case 3:
                from=Vector3.Lerp(new Vector3(3.04f,1.601f,9.12f),new Vector3(3.899f,1.416f,9.341f),u);
                target=new Vector3(3.609f,1.26f,10.62f);lens.fieldOfView=43;break;
            default:
                from=Vector3.Lerp(new Vector3(.79f,1.41f,5.75f),new Vector3(1.233f,1.249f,6.566f),u);
                target=new Vector3(3.598f,1.201f,7.229f);lens.fieldOfView=56;break;
        }
        lens.transform.SetPositionAndRotation(from,Quaternion.LookRotation(target-from));
    }
    static void BrushStep()
    {
        var now=Time.time;
        var minimal=quest.GetProgramVariable<bool>("lightFX");
        switch(artStep)
        {
            case 13:Port(-6,1);PauseArt(1,.48f);return;
            case 1:
                Use(10);PauseArt(2,1.26f);return;
            case 2:
                Assert(quest.GetProgramVariable<bool>("training"),"not in practice");
                var spot=dummy.transform.position;
                Debug.Log("WEAVE POST "+spot+" facing "+player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).rotation);
                Port(spot.x,spot.z-2.711f);PauseArt(3,.45f);return;
            case 3:
                if(now<HeroFloat("nextAttack")+.09f){wait=now;return;}
                PickWeapon(80+brush);
                Assert(HeroInt("weapon")==brush,"test weapon "+brush);
                PauseArt(4,.472f);return;
            case 4:
                if(now<HeroFloat("nextAttack")+.04f){wait=now;return;}
                artStart=now;
                beatBefore=dummy.GetProgramVariable<int>("touched");
                Button("_inputUse",true);
                Assert(blade.GetProgramVariable<bool>("pressing"),"attack press "+brush);
                PauseArt(5,chargedStroke?.86f:.059f);return;
            case 5:
                Button("_inputUse",false);
                // A live dummy can cancel the wind-up. Retry only that
                // interrupted input, never a released attack or a missed hit.
                if(HeroFloat("attackAt")<artStart-.02f && beatBefore!=dummy.GetProgramVariable<int>("touched") && ++interrupted<=2)
                {
                    Debug.Log("WEAVE INTERRUPTED "+brush);
                    PauseArt(4,.142f);return;
                }
                interrupted=0;
                Assert(HeroFloat("attackAt")>=artStart-.02f,"no usable stroke "+brush+" / "+quest.GetProgramVariable<TMPro.TextMeshProUGUI>("note").text);
                Assert((HeroInt("move")==5)==chargedStroke,"skill mismatch "+brush);
                artStart=now;
                bool zone=brush==6&&chargedStroke;
                if(zone)Assert(glowWard.particleCount>0,"ward missing");
                else if(!minimal)Assert(castGroup[brush].particleCount>0,"no cast w="+brush);
                else Assert(Count(castGroup)==0,"muzzle in reduced effects");
                Debug.Log("WEAVE STROKE family="+brush+" charged="+chargedStroke+" light="+minimal+
                    " cast="+Count(castGroup)+" ward="+glowWard.particleCount+" hit="+quest.GetProgramVariable<Vector3>("impact"));
                PauseArt(6,.012f);return;
            case 6:
                bool field=brush==6&&chargedStroke;
                bool arrived=field?glowWard.particleCount>0:
                    scatterGroup[brush].particleCount>0 && sealGroup[brush].particleCount>0;
                if(brush==1 && !minimal && now-artStart>.144f && now-artStart<.245f)
                    Assert(blade.GetProgramVariable<ParticleSystem[]>("motes")[0].particleCount>0,"air trail");
                if(minimal)
                {
                    Assert(Count(castGroup)+Count(scatterGroup)+Count(sealGroup)==0,"extra particles in reduced effects");
                    if(now-artStart<.69f){wait=now;return;}
                    End(true,"WEAVE seven Udon weapons, 14 normal/charged actions, hit and field, no optional effects in light mode");
                    return;
                }
                if(!arrived || field && now-artStart<.18f)
                {
                    Assert(now-artStart<1.71f,"no contact "+brush+" high="+chargedStroke+" hit="+quest.GetProgramVariable<Vector3>("impact"));
                    wait=now;return;
                }
                Debug.Log("WEAVE LIVE "+brush+" high="+chargedStroke+" after="+(now-artStart).ToString("F3")+
                    " sparks="+scatterGroup[brush].particleCount+" prints="+sealGroup[brush].particleCount+" ward="+glowWard.particleCount);
                PauseArt(7,field?.451f:.061f);return;
            case 7:
                Photo("Atelier"+(chargedStroke?"Skill":"Hit")+brush,brush==6 && chargedStroke?42f:0f);
                // Keep the field visible for the film camera before the player
                // leaves practice. Neither aiming nor controller input is changed.
                if(brush==6 && chargedStroke && snapshots!=null){PauseArt(14,2.279f);return;}
                if(chargedStroke)brush++;
                chargedStroke=!chargedStroke;
                if(brush==7){Port(0,2);PauseArt(8,1.83f);}
                else PauseArt(3,brush==1?1.48f:.91f);
                return;
            case 14:
                brush++;chargedStroke=false;Port(0,2);PauseArt(8,1.83f);return;
            case 8:
                Assert(!quest.GetProgramVariable<bool>("training"),"did not leave post");
                Port(1.98f,3.17f);PauseArt(9,.47f);return;
            case 9:Use(13);PauseArt(10,.54f);return;
            case 10:Use(51);PauseArt(11,.47f);return;
            case 11:
                Assert(minimal && !quest.GetProgramVariable<GameObject[]>("weather").Any(o=>o.activeSelf),"weather in light mode");
                Use(50);PauseArt(12,.37f);return;
            case 12:
                if(quest.GetProgramVariable<GameObject>("menu").activeSelf){Use(66);wait=now+.46f;return;}
                Port(-6,1);brush=0;PauseArt(1,.47f);return;
        }
    }
}
