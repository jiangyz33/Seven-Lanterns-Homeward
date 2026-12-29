using System;
using System.Reflection;
using System.Linq;
using UnityEngine;
using UnityEditor;

// Uses the same pure packing and bonus functions as the Udon local controller.
// No PlayerData writes, no changes to the loaded scene.
public static class LockerProof
{
    static int Count;
    static void Expect(bool condition,string hint)
    {
        if(!condition)throw new InvalidOperationException("Locker test failed at "+hint);
        Count++;
    }
    static int Value(object target,string name,params object[] args)
    {
        return (int)target.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic)
            .Invoke(target,args);
    }
    public static void Check(Quest q)
    {
        Count=0;
        var v=q.v;
        var b=q.blade;
        Expect(q.difficulty==1 && !q.assist && q.smithTab && q.menuTitle && q.codes.Contains(67),"entry");
        Expect(v.locker.Length==7 && v.locker.All(n=>n==0),"new game");
        Expect(b.styles.Length==21 && b.crests.Length==35,"meshes");
        Expect(b.styles.Concat(b.crests).All(go=>go && !go.activeSelf && go.transform.parent==b.hand &&
            go.GetComponent<MeshRenderer>().sharedMaterial && AssetDatabase.Contains(go.GetComponent<MeshFilter>().sharedMesh)),"persisted");
        for(int w=0;w<7;w++)
        {
            Expect(v.Style(w)==0 && v.Crest(w)==-1 && v.Drafts(w)==0 && v.Owns(w,0),"prototype");
            for(int t=0;t<5;t++)
            {
                int fresh=Value(v,"Grant",0,t);
                Expect((fresh&96)==32 && (fresh&(128<<t))!=0 && (fresh>>12)==t+1,"first crest");
                Expect(Value(v,"Dress",fresh,1,(t+1)%5)==-1,"unearned crest");
                for(int j=1;j<=3;j++)
                {
                    Expect(b.styles[w*3+j-1].name.Contains(v.Model(w,j)),"name");
                    int take=Value(v,"Dress",fresh,j,t);
                    Expect(take>0 && (take&7)==1<<(j-1) && (take&96)==0 && ((take>>3)&3)==j,"one choice");
                    Expect(Value(v,"Dress",take,1+j%3,t)==-1,"second choice denied");
                    Expect(Value(v,"Dress",take,j,t)==take,"reequip");
                    int plain=Value(v,"Dress",take,0,-1);
                    Expect(Value(v,"Dress",plain,j,t)==take && Value(v,"CheckCase",take)==take,"round trip");
                }
            }
            Expect(Value(b,"Temper",w,0,1)==(w==3?4:2) && Value(b,"Temper",w,5,2)==8 &&
                   Value(b,"Temper",w,3,3)==7 && Value(b,"Temper",w,4,3)==7 &&
                   Value(b,"Temper",w,0,0)==0,"style passive");
        }
        int bank=0;
        for(int t=0;t<5;t++)bank=Value(v,"Grant",bank,t);
        Expect(((bank>>5)&3)==3 && ((bank>>7)&31)==31,"deferred picks capped independently of stamps");
        for(int j=1;j<=3;j++)bank=Value(v,"Dress",bank,j,4);
        Expect((bank&7)==7 && bank==Value(v,"Grant",bank,4),"full collection");
        Expect(Value(v,"Dress",0,1,-1)==-1 && Value(v,"Dress",bank,4,1)==-1,"bad requests");
        Debug.Log("DAWN LOCKER PASS "+Count+" checks · 21 models, five marks, ticket cap, deferred claims, duplicate and prototype");
    }
}
