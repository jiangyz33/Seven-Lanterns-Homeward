using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Read-only verification. Neither the proxy nor a renderer is toggled, and
// no network calls are made. This can run against a reopened generated scene.
public static class ArmProof
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.DeclaredOnly;
    public static void Check(Quest q)
    {
        int checks=0;
        void Require(bool ok,string what)
        {
            if (!ok)throw new InvalidOperationException("Armory check: "+what);
            checks++;
        }
        Blade b=q.blade;
        Require(b && b.q==q,"controller linkage");
        T Read<T>(string name) => (T)typeof(Blade).GetField(name,Flags).GetValue(b);
        int Test(string name,params object[] args) => (int)typeof(Blade).GetMethod(name,Flags).Invoke(b,args);
        float Sample(string name,params object[] args) => (float)typeof(Blade).GetMethod(name,Flags).Invoke(b,args);
        Mesh VerifyMesh(Transform t,string what)
        {
            Require(t && t.GetComponent<MeshFilter>() && t.GetComponent<MeshRenderer>(),what+" renderer");
            var m=t.GetComponent<MeshFilter>().sharedMesh;
            Require(m && m.vertexCount>=12 && m.bounds.size.sqrMagnitude>.001f &&
                AssetDatabase.Contains(m),what+" persisted geometry");
            Require(t.GetComponent<MeshRenderer>().sharedMaterial && m.colors32.Length==m.vertexCount,what+" colours");
            return m;
        }
        Require(b.weapon==0 && !b.drawn && !b.selecting,"default stance");
        Require(b.kit.Length==7 && b.starterBow && b.starterStaff && b.shortSword,"initial kit");
        Require(b.hand!=b.buckler && !b.hand.gameObject.activeSelf && !b.buckler.gameObject.activeSelf,"weapons hidden before entry");
        var geometry=new HashSet<Mesh>();
        var ranges=Read<float[]>("reach");
        var charged=Read<float[]>("highReach");
        var holds=Read<float[]>("charges");
        var waits=Read<float[]>("recovery");
        var price=Read<int[]>("costs");
        var stagger=Read<int[]>("crush");
        var names=Read<string[]>("names");
        var arts=Read<string[]>("arts");
        var paths=Read<string[]>("paths");
        var uniqueNames=new HashSet<string>();
        var uniqueArts=new HashSet<string>();
        int[] normal={16,11,14,32,20,18,16};
        int[] burst={42,18,30,64,36,32,0};
        int[] costs={25,25,30,40,20,30,40};
        for(int id=0; id<7;id++)
        {
            Require(uniqueNames.Add(names[id]) && uniqueArts.Add(arts[id]) && !string.IsNullOrEmpty(paths[id]),"identity "+id);
            var t=b.kit[id].transform;
            Require(t.parent==b.hand && geometry.Add(VerifyMesh(t,names[id])),"unique model "+id);
            Require(Test("Damage",id,0,true)==normal[id] &&
                Test("Damage",id,5,true)==burst[id],"damage profile "+id);
            Require(Test("Damage",id,3,true)>Test("Damage",id,4,true) &&
                Test("Damage",id,4,true)>normal[id],"parry and dodge conversion "+id);
            Require(price[id]==costs[id] && holds[id]>=.4f && waits[id]>=.47f,"casting cost and interval "+id);
        }
        foreach(var obj in new[]{b.shortSword,b.starterBow,b.starterStaff})
        {
            Require(obj.transform.parent==b.hand && geometry.Add(VerifyMesh(obj.transform,obj.name)),obj.name+" base form");
        }
        Require(ranges[4]>=20f && charged[4]>=24f && ranges[4]>ranges[2] && ranges[2]>=16f,"bow and spell range");
        Require(ranges[1]>=16f && charged[1]>=18f && waits[1]>.8f,"wind return travel");
        Require(waits[3]>=1.9f*waits[0] && stagger[3]>stagger[0] && charged[3]>ranges[3],"heavy attack");
        Require(ranges[5]>ranges[0] && charged[5]>=10f,"polearm reach and arc");
        Require(b.bowLine.Length==2 && b.bowLine[0]!=b.bowLine[1],"bowstring draw halves");
        foreach(Transform t in b.bowLine)VerifyMesh(t,"string");
        VerifyMesh(b.aimPoint,"VR aiming bead");VerifyMesh(b.attune,"charge seal");
        VerifyMesh(b.wardRing,"lantern field");
        Require(!b.wardRing.gameObject.activeSelf && !b.aimPoint.gameObject.activeSelf,"no startup effects");
        Require(b.shots.Length==24 && b.bursts.Length==24,"four non-melee effect channels");
        var shotMeshes=new HashSet<Mesh>();
        var impactMeshes=new HashSet<Mesh>();
        var sounds=new HashSet<AudioClip>();
        for(int type=0;type<6;type++)
        {
            var shot=VerifyMesh(b.shots[type],"shot "+type);
            var impact=VerifyMesh(b.bursts[type],"impact "+type);
            Require(shotMeshes.Add(shot) && impactMeshes.Add(impact) && shot!=impact,"unique projectile and burst");
            Require(sounds.Add(b.tones[14+type]) && b.tones[14+type].samples>2000,"unique weapon sound");
            for(int channel=0;channel<4;channel++)
            {
                int n=channel*6+type;
                Require(b.shots[n].GetComponent<MeshFilter>().sharedMesh==shot &&
                        b.bursts[n].GetComponent<MeshFilter>().sharedMesh==impact,"shared baked mesh "+n);
                Require(!b.shots[n].gameObject.activeSelf && !b.bursts[n].gameObject.activeSelf,"idle channel "+n);
            }
        }
        Require(b.forms.Length==8 && b.wakes.Length==6 && b.petals.Length==8,"charge, wake and impact mesh libraries");
        Require(b.impacts.Length==4 && b.pathsFX.Length==4,"four shared impact and trail renderers");
        var fxSet=new HashSet<Mesh>();
        foreach(var list in new[]{b.forms,b.wakes,b.petals})
        {
            foreach(var mesh in list)
            {
                Require(mesh && AssetDatabase.Contains(mesh) && fxSet.Add(mesh),"distinct baked combat mesh");
                Require(mesh.vertexCount>=24 && mesh.vertexCount<=5000 && mesh.colors32.Length==mesh.vertexCount,"compact mesh "+mesh.name);
                Require(mesh.bounds.size.z>.003f,"3D depth "+mesh.name);
            }
        }
        foreach(var list in new[]{b.impacts,b.pathsFX,new[]{b.bloom,b.orbit,b.ripple}})
        {
            foreach(var filter in list)
            {
                Require(filter && !filter.gameObject.activeSelf && fxSet.Contains(filter.sharedMesh),"pooled FX starts hidden");
                Require(filter.GetComponent<MeshRenderer>().sharedMaterial==b.attune.GetComponent<MeshRenderer>().sharedMaterial,
                    "FX shares unlit material");
            }
        }
        Require(b.bloom.transform.parent==b.hand,"charge follows tracked weapon");
        Require(b.tones.Length==35,"charge and confirmation audio");
        for(int id=20;id<35;id++)
            Require(b.tones[id] && b.tones[id].samples>2000 && sounds.Add(b.tones[id]),"unique attack cue "+id);
        for(int id=0;id<7;id++)
        {
            foreach(bool high in new[]{false,true})
            {
                float onset=Sample("Flight",id,4f,high);
                float first=Sample("HeldFrame",id,high,true,onset);
                float second=Sample("HeldFrame",id,high,true,onset+.03f);
                float miss=Sample("HeldFrame",id,high,false,onset+.03f);
                Require(onset>0 && onset<=.361f && Mathf.Abs(first-onset)<.0001f,"contact timing "+id);
                Require(Mathf.Abs(miss-(onset+.03f))<.0001f,"miss carries through "+id);
                if(id==0 || id==3 || id==5)
                    Require(Mathf.Abs(first-second)<.0001f,"melee contact catches "+id);
                else Require(Mathf.Abs(second-miss)<.0001f,"ranged motion keeps moving "+id);
                Require(Sample("HeldFrame",id,high,true,onset+.19f)>first+.06f,"recovery follows contact "+id);
            }
        }
        Require(Sample("Kick",.032f,.16f)>0 && Sample("Kick",.108f,.16f)<0 &&
            Sample("Kick",.18f,.16f)==0,"damped recoil settles");
        Require(b.dial && !b.dial.gameObject.activeSelf &&
                b.dial.GetComponent<Canvas>().renderMode==RenderMode.WorldSpace,"world-space selection overlay");
        Require(b.dialTiles.Length==8 && b.dialNames.Length==8 && b.dialHints.Length==8 &&
            b.dialRims.Length==8 && b.dialTitle && b.dialNote && b.dialKey && b.dialCursor,"all wheel labels");
        var bindings=Read<string[]>("keys");
        var uniqueKeys=new HashSet<string>();
        for(int i=0;i<8;i++)
        {
            var tile=b.dialTiles[i];Vector2 pos=tile.anchoredPosition;
            Require(pos.magnitude>300 && pos.magnitude<370 && tile.parent==b.dial,"slot radius "+i);
            Require(b.dialNames[i].font && b.dialHints[i].font && b.dialRims[i].material && uniqueKeys.Add(bindings[i]),"visible slot "+i);
            for(int j=0;j<i;j++)
                Require(Vector2.Distance(pos,b.dialTiles[j].anchoredPosition)>232,"non-overlap "+j+"/"+i);
            foreach(int angle in new[]{-19,0,19})
            {
                var point=Quaternion.Euler(0,0,angle)*new Vector3(pos.x,pos.y,0);
                Require(Test("Sector",point.x,point.y)==i,"selection tolerance "+i+"/"+angle);
            }
        }
        Require(Test("Sector",0f,0f)==-1 && Test("Sector",116f,0f)==-1,"centre release dead zone");
        int entry=Array.IndexOf(q.codes,88);
        Require(entry>=0 && q.targets[entry] && q.targets[entry].isTrigger &&
            q.targets[entry].transform.IsChildOf(q.camp),"camp weapon stand");
        Debug.Log("[ArmProof] PASS "+checks+" checks · seven weapon families, three starters, wheel and four FX channels");
    }
}
