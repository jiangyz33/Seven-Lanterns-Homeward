using UnityEngine;
using UdonSharpEditor;

public static partial class CrownArt
{
    public static void Build(Quest q) { FoeArt.InstallCrowns(q); }
}

public static partial class FoeArt
{
    const int Smoke=0x3e3646, Coal=0x242033, Pearl=0xe1eafa, Silver=0xa4bccb,
              Azure=0x1a5685, Cobalt=0x262c58, Amethyst=0x614cab, Mauve=0xac78bb,
              Rust=0xbd5423, Coral=0xe65245, Silk=0x841b35, Slate=0x344958,
              Aqua=0x158edff, Plum=0x1ff99f1, Violet=0x1c7aeff, Flame=0x1ff922e;
    static int Thread(int c)
    {
        return c==2?Light:c==3?Spirit:c==4?Flame:c==5?Plum:c==6?Violet:White;
    }

    public static void InstallCrowns(Quest q)
    {
        var root=Pivot(null,"归航 · 六岸守护者",Vector3.zero);
        var notes=VoiceBank();
        string[][] names={
            new[]{"碎石矿偶","潮壳蟹","炉渣团","面具剑客","带电守卫","失色铆甲兵"},
            new[]{"风翼哨鸟","雾泡灵","炉口机关","影犬","导电珠","失色导电珠"},
            new[]{"巡矿卫长","潮闸守卫","熔铠监工","镜中剑客","追雷骑士","守灯残像"},
            new[]{"裂翼石鹫","深铃水母","废炉巨匠","无面舞者","断翼雷使","最后的守灯人"}
        };
        float[][] layers={
            new[]{1.01f,.65f,.69f,1.03f,1.11f,1.12f},
            new[]{1.47f,1.32f,1.05f,.75f,1.46f,1.46f},
            new[]{1.38f,1.38f,1.46f,1.28f,1.4f,1.38f},
            new[]{1.76f,1.94f,1.91f,1.53f,1.79f,1.61f}
        };
        for(int seat=0;seat<4;seat++)
        {
            Transform actor=Pivot(root,"岸防 "+seat,Vector3.zero);
            var f=actor.gameObject.AddUdonSharpComponent<Crown>();
            q.v.foes[seat]=f; f.id=seat; f.q=q;
            f.titles=names[seat]; f.heights=layers[seat];
            f.hpTable=new int[6]; f.stanceTable=new int[6];
            f.models=new Transform[6]; f.heads=new Transform[6]; f.torso=new Transform[6];
            f.left=new Transform[6];f.right=new Transform[6];f.halos=new Transform[6];
            f.emblems=new Transform[6];f.skirts=new Transform[6];f.echoes=new Transform[2];
            for(int k=0;k<6;k++)
            {
                f.hpTable[k]=seat==3 ? (k==5?2800:1320+146*k) : seat==2?372+42*k:74+8*k;
                f.stanceTable[k]=seat==3?(k==5?248:164+9*k):seat==2?125+5*k:56+3*k;
                f.models[k]=Pivot(actor,names[seat][k],Vector3.zero);
                f.torso[k]=Pivot(f.models[k],"中枢",Vector3.up*f.heights[k]);
                var d=new Doll(f,k);
                switch(seat)
                {
                    case 0:
                        if(k==1)Crab(d);
                        else if(k==2)Slag(d);
                        else Knight(d);
                        break;
                    case 1:
                        if(k==0)Scout(d);
                        else if(k==1)Bubble(d);
                        else if(k==2)Oven(d);
                        else if(k==3)Hound(d);
                        else Orb(d);
                        break;
                    case 2:
                        Knight(d); break;
                    case 3:
                        switch(k)
                        {
                            case 0:Gryphon(d);break;
                            case 1:Medusa(d);break;
                            case 2:Smith(d);break;
                            case 3:Dancer(d);break;
                            case 4:Herald(d);break;
                            case 5:Ferryman(d);break;
                        }
                        break;
                }
                d.Finish();
                f.models[k].gameObject.SetActive(false);
            }
            f.voice=actor.gameObject.AddComponent<AudioSource>();
            f.voice.playOnAwake=false;f.voice.spatialBlend=1;f.voice.dopplerLevel=0;
            f.voice.minDistance=3f;f.voice.maxDistance=24f;f.voice.rolloffMode=AudioRolloffMode.Linear;
            f.voice.volume=.57f;f.notes=notes;
            Theatre(f);
            if(seat==3){CrownArt.BuildFinale(f); f.finalNotes=LastChimes();}
        }
    }

    // Each puppet has seven authored pivots. Pivots are not skinned or copied
    // over the network. Only the telegraph id and timing cross the wire.
    sealed class Doll
    {
        public Crown f; public int k,c,id,tint; public float h;
        public Carving body=new Carving(),face=new Carving(),a=new Carving(),b=new Carving();
        public Carving halo=new Carving(),trail=new Carving(),core=new Carving();
        public Doll(Crown owner,int index)
        {
            f=owner; k=index; c=k+2; id=f.id; h=f.heights[k]; tint=Thread(c);
        }
        public void Rig(Vector3 skull,Vector3 left,Vector3 right,Vector3 lamp,Vector3 ring,Vector3 skirt,float r)
        {
            Transform p=f.torso[k];
            f.heads[k]=Pivot(p,"首",skull);
            f.left[k]=Pivot(p,"左",left);
            f.right[k]=Pivot(p,"右",right);
            f.emblems[k]=Pivot(p,"灯芯",lamp);
            f.halos[k]=Pivot(p,"冠",ring);
            f.skirts[k]=Pivot(p,"穗",skirt);
            core.Rim(Bronze,Vector3.zero,r,r*.114f,14);
            core.Rim(tint,V(0,0,r*.095f),r*.845f,.039f*r,14);
            core.Point(tint,V(0,0,r*.195f),r*.51f,r*.841f,r*.53f);
            core.Point(White,V(0,0,r*.44f),r*.221f,r*.493f,r*.325f);
        }
        public void Finish()
        {
            body.Hang(f.torso[k]); face.Hang(f.heads[k]); a.Hang(f.left[k]); b.Hang(f.right[k]);
            core.Hang(f.emblems[k]); halo.Hang(f.halos[k]); trail.Hang(f.skirts[k]);
        }
    }

    static void Tooth(Carving shape, int fill, int outline, Vector3 start, Vector3 end, float width,float ridge)
    {
        // Split bevel, sharp point and one bright leading edge. The local
        // forward axis faces the camera at the standard battle entrance.
        Vector3 direction=(end-start).normalized;
        Vector3 normal=Vector3.Cross(direction,Vector3.forward).normalized;
        if(normal.sqrMagnitude<.001f)normal=Vector3.right;
        Vector3 mid=Vector3.Lerp(start,end,.37f), l=mid-normal*width, r=mid+normal*width;
        Vector3 top=mid+Vector3.forward*ridge, rear=mid-Vector3.forward*ridge;
        shape.Tri(fill,start,r,top); shape.Tri(fill,r,end,top);
        shape.Tri(outline,end,l,top); shape.Tri(outline,l,start,top);
        shape.Tri(fill,start,rear,r); shape.Tri(fill,r,rear,end);
        shape.Tri(outline,end,rear,l);shape.Tri(outline,l,rear,start);
    }

    static void Medallion(Carving c,int tone,float r,int n,int field)
    {
        c.Rim(field,Vector3.zero,r,.021f*r,30);
        for(int k=0;k<n;k++)
        {
            float a=2*Mathf.PI*k/n;
            Vector3 v=V(Mathf.Cos(a),Mathf.Sin(a),0);
            c.Point(tone,v*r,r*.032f,r*(k%2==0?.142f:.072f),.049f,V(0,0,a*Mathf.Rad2Deg-90));
        }
    }

    static void Fray(Carving c,int cloth,Vector3 start,Vector3 end,float wide,int piping)
    {
        // A rigid silk streamer with two creases and a cut-out swallowtail.
        var v=end-start;Vector3 across=Vector3.Cross(v,Vector3.forward).normalized*wide;
        var p=start-across;var r=start+across;
        for(int i=1;i<=5;i++)
        {
            float t=i/5f;
            var m=start+t*v+Mathf.Sin(4.6f*t)*across*.67f+Vector3.forward*Mathf.Sin(6*t)*wide;
            var left=m-across*(1-.4f*t);var right=m+across*(1-.4f*t);
            c.Quad(cloth,p,r,right,left); c.Quad(cloth,p,left,right,r);
            c.Bar(piping,r,right,wide*.078f,-1,4);
            p=left;r=right;
        }
        var cut=.5f*(p+r);
        c.Tri(cloth,p,cut,p+v*.17f);c.Tri(cloth,r,r+v*.17f,cut);
        c.Point(piping,(p+r)*.5f,wide*.32f,wide*.69f,.018f);
    }
}
