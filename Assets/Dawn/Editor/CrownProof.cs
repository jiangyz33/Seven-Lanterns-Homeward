using System;
using System.Reflection;
using UnityEngine;

public static class CrownProof
{
    const BindingFlags Local=BindingFlags.NonPublic|BindingFlags.Instance;
    static void Require(bool value,string label)
    {
        if(!value) throw new InvalidOperationException("六岸敌人验收失败 · "+label);
    }
    static object Call(Crown f,string name,params object[] args)
    {
        return typeof(Crown).GetMethod(name,Local).Invoke(f,args);
    }
    static bool In(Crown f,float x,float z,float y=0)
    {
        return (bool)Call(f,"InZone",new Vector3(x,y,z));
    }
    public static void Check(Quest q)
    {
        Require(q.v && q.v.foes.Length==4,"四席");
        int shapes=0;
        for(int seat=0;seat<4;seat++)
        {
            var f=q.v.foes[seat];
            Require(f && f.q==q && f.id==seat,"席位 "+seat);
            Require(f.notes.Length==9 && f.voice,"音源");
            foreach(var a in f.notes)Require(a && a.samples>100,"音效");
            for(int k=0;k<6;k++)
            {
                Require(f.models[k] && f.heads[k] && f.left[k] && f.right[k] &&
                    f.torso[k] && f.emblems[k] && f.skirts[k] && f.halos[k],"骨架 "+f.titles[k]);
                int vertices=0;
                foreach(var part in f.models[k].GetComponentsInChildren<MeshFilter>(true))
                {
                    Require(part.sharedMesh && part.sharedMesh.vertexCount>0,f.titles[k]);
                    vertices+=part.sharedMesh.vertexCount;
                }
                Require(vertices>220,"外观 "+f.titles[k]);
                int solo=(int)Call(f,"HealthFor",f.hpTable[k],1);
                int full=(int)Call(f,"HealthFor",f.hpTable[k],4);
                Require(solo==f.hpTable[k] && full>solo,"血量 "+f.titles[k]);
                for(int b=0;b<10;b++)
                {
                    int m=(int)Call(f,"Pattern",k+2,seat,b,false);
                    int n=(int)Call(f,"Pattern",k+2,seat,b,true);
                    Require((m>=0&&m<10||m>=15&&m<=19)&&(n>=0&&n<10||n>=15&&n<=19),"招式 "+f.titles[k]);
                    shapes|=(1<<m)|(1<<n);
                }
            }
            for(int j=0;j<9;j++)
            {
                Require(f.surfaces[j] && f.ticks[j].parent==f.surfaces[j],"边界 "+j);
                Require(f.surfaces[j].GetComponentsInChildren<MeshFilter>(true).Length>=2,"收线 "+j);
            }
            Contact(f);
        }
        Require((shapes&1023)==1023,"十种基础招式覆盖率");
        var keeper=q.v.foes[3];
        Require(keeper.hpTable[4]==1904 && keeper.stanceTable[4]==200,"雷使保留");
        Require(keeper.hpTable[5]==2800 && keeper.stanceTable[5]==248,"守灯人");
        Require(keeper.finalNotes.Length==6 && keeper.finale.Length==56,"终章绑定");
        foreach(var clip in keeper.finalNotes)Require(clip && clip.samples>20000,"编钟");
        for(int i=0;i<keeper.finale.Length;i++)Require(keeper.finale[i],"招式对象 "+i);
        int[] signatures={18,15,16,17,19};
        for(int a=0;a<5;a++)
        {
            Require(q.v.eclipseActs[a] && q.v.eclipseMotion[a] && !q.v.eclipseActs[a].activeSelf,"天幕 "+a);
            Require((int)Call(keeper,"Passage",a,0)==signatures[a],"首招 "+a);
            for(int t=0;t<6;t++)
            {
                int attack=(int)Call(keeper,"Passage",a,t);
                Require(attack<9||attack>=15&&attack<=19,"阶段招式");
                Require((float)Call(keeper,"KeeperWind",attack)>=.9f,"预警");
                shapes|=1<<attack;
            }
        }
        Require((shapes&(31<<15))==(31<<15),"五式");
        int before=q.chapter,phase=q.phase;
        try{
            q.chapter=7;
            for(int f=0;f<5;f++)
            {
                q.phase=f;
                Require(q.v.GuardedThreshold()==(f<2?60:f<4?20:0),"灯阵血线");
                Require(q.v.Ward(3)==(f==1||f==3),"开阵时机");
            }
            q.phase=3;
            Require(!(bool)typeof(Voyage).GetMethod("BrightEnough",Local).Invoke(q.v,new object[]{1}),"单灯不能跳过");
        }finally{q.chapter=before;q.phase=phase;}
        Debug.Log("DAWN FINAL PASS 5 acts / 5 new attacks / 2 light gates / 6 cues / 56 effect layers / tower intact");
        Debug.Log("六岸敌人验收通过 · 24 种形态，15 种起手，五段终章，四席接触判定与终章血线");
    }

    static void Contact(Crown f)
    {
        string[] fields={"cap","origin","target","heading","move","region"};
        object[] values={2001,Vector3.zero,Vector3.forward*6,Vector3.forward,0,7};
        var data=new FieldInfo[fields.Length];var backup=new object[fields.Length];
        for(int j=0;j<fields.Length;j++)
        {
            data[j]=typeof(Crown).GetField(fields[j],Local);
            backup[j]=data[j].GetValue(f);
        }
        try
        {
            for(int j=0;j<data.Length;j++)data[j].SetValue(f,values[j]);
            Require((int)Call(f,"DamageFloor",60)==1200 && (int)Call(f,"DamageFloor",20)==400 &&
                    (int)Call(f,"DamageFloor",0)==0,"阶段锁");
            for(int k=0;k<10;k++)
            {
                data[4].SetValue(f,k);
                Require(!In(f,0,6,5),"高度 "+k);
                if(k==0)Require(In(f,0,2) && !In(f,0,-1),"横扫");
                if(k==1 || k==7)Require(In(f,0,3) && !In(f,2,3) && !In(f,0,7),"直线");
                if(k==2 || k==6 || k==8)Require(In(f,0,6) && !In(f,0,0),"落点");
                if(k==3)Require(In(f,0,-4) && !In(f,0,4) && !In(f,0,0),"浪缺口");
                if(k==4)Require(In(f,0,7) && !In(f,5,0),"热扇区");
                if(k==5)Require(In(f,0,6) && In(f,5,0) && !In(f,2,2),"十字");
                if(k==9)Require(!In(f,0,2) && !In(f,0,6),"佯攻");
            }
            if(f.id==3)
            {
                Vector3 deck=new Vector3(1080,0,90);
                data[1].SetValue(f,deck);data[3].SetValue(f,Vector3.back);
                foreach(float gap in new[]{2.6f,3.9f,6.2f,9.7f}){
                    var player=deck+Vector3.back*gap;
                    data[2].SetValue(f,player+Vector3.back*1.7f);
                    data[4].SetValue(f,1);
                    var stop=(Vector3)Call(f,"ChargeStop");
                    Require(Vector3.Distance(stop,player)>=2.54f && In(f,player.x,player.z),"突进落脚与剑气 "+gap);
                    data[5].SetValue(f,6);
                    Require((Vector3)Call(f,"ChargeStop")==player+Vector3.back*1.7f,"第六关突进保持");
                    data[5].SetValue(f,7);
                }
                data[1].SetValue(f,values[1]);data[2].SetValue(f,values[2]);data[3].SetValue(f,values[3]);
            }
            for(int k=15;k<=19;k++){
                data[4].SetValue(f,k);
                Require(!In(f,0,5,4) && (bool)Call(f,"Parryable",k)==(k==19),"高度及弹反 "+k);
                if(k==15)Require(!In(f,0,2.64f)&&In(f,0,2.66f)&&In(f,-6.59f,0)&&!In(f,6.61f,0),"逆潮环");
                if(k==16)Require(In(f,0,-10)&&In(f,3.61f,10)&&In(f,-3,6)&&!In(f,1.8f,0)&&!In(f,0,-12.1f),"千帆斩");
                if(k==17){
                    for(int s=0;s<360;s+=30){
                        var ray=Quaternion.Euler(0,s,0)*Vector3.forward*6;
                        Require(In(f,ray.x,ray.z)==(s%60==0),"六道日轮 "+s);
                    }
                    Require(!In(f,0,11.1f),"日轮半径");
                }
                if(k==18)Require(In(f,0,6)&&In(f,-3.6f,6)&&In(f,3.6f,6)&&!In(f,0,7.8f)&&!In(f,1.8f,6),"群灯坠");
                if(k==19)Require(In(f,0,-14)&&!In(f,0,-14.1f),"归昼");
            }
        }
        finally
        {
            for(int j=0;j<data.Length;j++)data[j].SetValue(f,backup[j]);
        }
    }
}
