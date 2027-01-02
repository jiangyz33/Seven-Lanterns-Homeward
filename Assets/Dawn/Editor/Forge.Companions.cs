using TMPro;
using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public static partial class Forge
{
    // A single renderer per item. Models, shield, string, font and materials
    // reference existing assets; no copied rigs, combat scripts or hit volumes.
    static MeshFilter CompanionProp(Transform parent,string name,MeshFilter source)
    {
        var t=Node(name,parent);
        var mesh=t.gameObject.AddComponent<MeshFilter>();
        mesh.sharedMesh=source.sharedMesh;
        var renderer=t.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=source.GetComponent<MeshRenderer>().sharedMaterial;
        renderer.receiveShadows=false;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.lightProbeUsage=LightProbeUsage.Off;
        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        return mesh;
    }

    static void BuildCompanions(Blade b)
    {
        var root=Node("同行 · 兵装与生命",b.hand.parent);
        b.companionModels=new Mesh[31];
        for(int i=0;i<31;i++)
        {
            GameObject source=i<7?b.kit[i]:i<28?b.styles[i-7]:
                i==28?b.shortSword:i==29?b.starterStaff:b.starterBow;
            b.companionModels[i]=source.GetComponent<MeshFilter>().sharedMesh;
        }
        b.companionArms=new MeshFilter[3];b.companionGuards=new Transform[3];
        b.companionStrings=new GameObject[3];b.companionBars=new Transform[3];
        b.companionFill=new Image[3];b.companionStatus=new TextMeshProUGUI[3];
        for(int i=0;i<3;i++)
        {
            var slot=Node("同行 "+(i+1),root);
            var arm=CompanionProp(slot,"持械",b.sprout.GetComponent<MeshFilter>());
            var guard=CompanionProp(slot,"持盾",b.buckler.GetComponent<MeshFilter>());
            var cord=CompanionProp(arm.transform,"弓弦",b.bowLine[0].GetComponent<MeshFilter>());
            cord.transform.localPosition=new Vector3(-.052f,-.615f,-.207f);
            cord.transform.localRotation=Quaternion.Euler(-90,0,0);
            cord.transform.localScale=new Vector3(1,1,1.23f);
            cord.gameObject.SetActive(false);
            arm.gameObject.SetActive(false);guard.gameObject.SetActive(false);
            b.companionArms[i]=arm;b.companionGuards[i]=guard.transform;
            b.companionStrings[i]=cord.gameObject;

            // Depth-tested, so allies are not labelled through walls.
            var bar=Sheet(slot,"同行 · 状态",366,80,.0013f,false);
            Image Strip(float x,float y,float width,float height,string hex)
            {
                var band=Band(bar,x,y,width,height,hex).GetComponent<Image>();
                band.material=ink;
                return band;
            }
            Strip(0,0,334,68,"091F29DB");
            Strip(0,32,314,2,"C89A56E0");
            Strip(0,-21,304,13,"070F16");
            for(int sign=-1;sign<=1;sign+=2){
                Strip(167*sign,0,17,17,"F0C978").transform.localRotation=Quaternion.Euler(0,0,45);
            }
            var fill=Strip(0,-21,300,9,"66E2C6");
            fill.rectTransform.pivot=new Vector2(0,.5f);
            fill.rectTransform.anchoredPosition=new Vector2(-150,-21);
            b.companionStatus[i]=Words(bar,"同行  100 / 100",0,10,320,43,31,"FFF3DA",false);
            b.companionFill[i]=fill;b.companionBars[i]=bar;
            bar.gameObject.SetActive(false);
        }
        CheckCompanions(b);
    }

    public static void CheckCompanions(Blade b)
    {
        void Verify(bool test,string label)
        {
            if(!test)throw new InvalidOperationException("Companion check failed: "+label);
        }
        Verify(b.companionModels.Length==31 && b.companionArms.Length==3,"bank sizes");
        for(int i=0;i<31;i++)Verify(b.companionModels[i],"mesh "+i);
        for(int i=0;i<3;i++)
        {
            var arm=b.companionArms[i];
            Verify(!arm.gameObject.activeSelf && !b.companionGuards[i].gameObject.activeSelf &&
                !b.companionBars[i].gameObject.activeSelf,"hidden on load");
            Verify(b.companionStrings[i].transform.parent==arm.transform &&
                arm.transform.parent.GetComponentsInChildren<Collider>(true).Length==0,"cosmetic rig");
            Verify(!b.companionFill[i].raycastTarget && !b.companionStatus[i].raycastTarget,"input pass through");
        }
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        object Call(string name,params object[] args)=>typeof(Blade).GetMethod(name,flags).Invoke(b,args);
        var wrist=Quaternion.Euler(-67f,117f,22f);
        var body=Quaternion.Euler(0,32f,0);
        var reverse=Quaternion.Euler(0,25f,180f);
        foreach(bool left in new[]{true,false})
        {
            var turn=(Quaternion)Call("PeerTurn",wrist,body,left,true,5,reverse);
            Verify(Quaternion.Angle(turn,wrist*reverse)<.1f,"reverse grip on either hand");
            var fallback=(Quaternion)Call("PeerTurn",new Quaternion(),body,left,true,4,reverse);
            var desktop=(Quaternion)Call("PeerTurn",wrist,body,left,false,4,reverse);
            Verify(Quaternion.Angle(fallback,desktop)<.1f &&
                Vector3.Dot(desktop*Vector3.forward,body*Vector3.forward)>.95f,"missing wrist / desktop bow");
        }
        Vector3 Move(float x,float z,float yaw,bool fight)=>(Vector3)Call("StepOffset",x,z,yaw,fight);
        Verify(Move(0,0,0,false)==Vector3.zero && Move(.1f,0,0,false)==Vector3.zero,"neutral stick");
        Verify(Move(0,0,0,true)==Vector3.back*.54f,"boss backstep");
        Verify(Vector3.Distance(Move(0,1,90,true),Vector3.right*.92f)<.001f &&
            Mathf.Abs(Move(1,1,0,true).magnitude-.92f)<.001f,"direction and distance");

        var test=new GameObject("Temporary step clearance test");
        try
        {
            var origin=new Vector3(-100,18,-100);
            Call("MountShield",test.transform,origin,wrist,body,1f);
            Verify(test.transform.position.y>origin.y+.08f &&
                Quaternion.Angle(test.transform.rotation,body)<Quaternion.Angle(wrist,body),"raise guard");
            test.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            bool Clear()=>(bool)Call("StepPath",origin,Vector3.forward,.92f);
            var floor=test.AddComponent<BoxCollider>();
            floor.size=new Vector3(4,.2f,4);
            floor.center=origin-Vector3.up*.1f;
            Physics.SyncTransforms();
            Verify(Clear(),"open floor");
            var wall=test.AddComponent<BoxCollider>();
            wall.size=new Vector3(1,1,.08f);
            wall.center=origin+new Vector3(0,.5f,.51f);
            Physics.SyncTransforms();
            Verify(!Clear(),"thin wall");
            wall.enabled=false;
            floor.size=new Vector3(4,.2f,2);
            Physics.SyncTransforms();
            Verify(!Clear(),"ledge beyond landing point");
        }
        finally { UnityEngine.Object.DestroyImmediate(test); }
        Debug.Log("[Companions] PASS three visual slots, 31 shared meshes, step direction, wall and ledge");
    }
}
