using UnityEngine;

public static partial class Places
{
    // Walkable rectangles have explicit openings. Matching two openings
    // joins rooms without creating duplicate colliders across a threshold.
    struct Opening {
        public readonly int edge;
        public readonly float lo,hi;
        public Opening(int edge,float lo,float hi) { this.edge=edge;this.lo=lo;this.hi=hi; }
    }
    static Opening South(float west,float east)=>new Opening(0,west,east);
    static Opening East(float south,float north)=>new Opening(1,south,north);
    static Opening North(float west,float east)=>new Opening(2,west,east);
    static Opening West(float south,float north)=>new Opening(3,south,north);

    static void Deck(Batch b,float west,float east,float south,float north,float y,params Opening[] mouths){
        float w=east-west,d=north-south;
        bool timber=chap==2||chap==7;
        var center=P((west+east)/2,y,(south+north)/2);
        b.Box(black,center-Up*.263f,w,.457f,d);
        b.Block(center-Up*.25f,P(w,.5f,d));
        int n=Mathf.CeilToInt(d/(timber?.507f:1.54f)),m=Mathf.CeilToInt(w/(timber?3.71f:1.94f));
        for(int j=0;j<n;j++)for(int k=0;k<m;k++){
            var point=P(west+(k+.5f)*w/m,y-.044f,south+(j+.5f)*d/n);
            b.grain=Paving(timber);
            b.Box(bedrock+seed.Next(13)*0x010101,point,w/m-.016f,.086f,d/n-.014f);
            b.grain=Grain.Auto;
            if(chap==4||chap==6)for(int s=-1;s<=1;s+=2)
                b.Box(ore,point+P((w/m*.5f-.117f)*s,.045f,(d/n*.5f-.104f)*s),.073f,.019f,.073f,45);
        }
        for(int edge=0;edge<4;edge++){
            bool horizontal=edge%2==0;
            float fixedAt=edge==0?south:edge==1?east:edge==2?north:west;
            float at=horizontal?west:south,until=horizontal?east:north;
            for(int j=0;j<=mouths.Length;j++){
                if(j<mouths.Length && mouths[j].edge!=edge)continue;
                float stop=j==mouths.Length?until:mouths[j].lo;
                if(at>stop+.002f || stop>until+.002f)
                    throw new System.InvalidOperationException($"Bad walkway in chapter {chap} at {center}, edge {edge}");
                if(stop-at>.018f){
                    var a=horizontal?P(at,y,fixedAt):P(fixedAt,y,at);
                    var z=horizontal?P(stop,y,fixedAt):P(fixedAt,y,stop);
                    Rail(b,a,z,true,black);
                    b.Bar(ore,a+Up*.013f,z+Up*.013f,.075f);
                }
                if(j<mouths.Length)at=mouths[j].hi;
            }
        }
    }

    // A flight uses one exact tilted BoxCollider. Timber treads and inlay
    // follow that plane. The handrails have solid sides even on a long slope.
    static void Flight(Batch b,Vector3 a,Vector3 z,float width,int trim=0){
        var vec=z-a;
        float rise=vec.y;
        var run=vec-Up*rise;
        var u=Vector3.Cross(Up,run.normalized);
        var normal=Vector3.Cross(vec.normalized,u);
        float tilt=-Mathf.Atan2(rise,run.magnitude)*Mathf.Rad2Deg;
        float yaw=Mathf.Atan2(run.x,run.z)*Mathf.Rad2Deg;
        float length=vec.magnitude;
        var middle=(a+z)*.5f;
        b.Block(middle-normal*.141f,P(width,.282f,length+.035f),yaw,tilt);
        b.Beam(black,middle-normal*.219f,u*width*.5f,normal*.166f,vec*.5f);
        int n=Mathf.CeilToInt(length/.459f);
        for(int k=0;k<n;k++){
            Vector3 step=a+vec*((k+.5f)/n)-normal*.039f;
            b.Beam(bedrock+seed.Next(12)*0x010101,step,u*(width*.5f-.037f),normal*.038f,vec*.494f/n);
            if(k%3==1){
                var front=step+normal*.052f+vec*.321f/n;
                b.Bar(trim==0?ore:trim,front,front+u*.236f-vec*.372f/n,.044f);
                b.Bar(trim==0?ore:trim,front,front-u*.236f-vec*.372f/n,.044f);
            }
        }
        for(int s=-1;s<=1;s+=2){
            Vector3 side=u*s*width*.5f;
            Rail(b,a+side,z+side,false,black);
            b.Block(middle+side+Up*1.347f,P(.193f,3.014f+Mathf.Abs(rise),run.magnitude+.076f),yaw);
            var pin=side-u*s*.31f+Up*.014f;
            b.Bar(trim==0?ore:trim,a+pin,z+pin,.069f);
            b.Bar(black,a+side-Up*.34f,z+side-Up*.34f,.44f);
        }
    }
    static void Grille(Batch b,Vector3 p,float width,float yaw=0,int color=0){
        b.Push(p,yaw);
        b.Block(Up*1.707f,P(width,3.414f,.193f));
        int n=Mathf.CeilToInt(width/.417f);
        for(int j=0;j<n;j++)
            b.Box(black,P(width*((j+.5f)/n-.5f),1.731f),.145f,3.462f,.165f);
        for(int s=-1;s<=1;s+=2){
            b.Box(color==0?ore:color,Up*(1.51f+1.089f*s),width,.142f,.214f);
            b.Bar(dye,P(-width*.458f,1.497f+s*.951f,-.142f),P(width*.458f,1.497f-s*.951f,-.142f),.112f);
        }
        b.Pop();
    }
    static void Board(Batch b,Vector3 p,string text,float yaw=0,float w=2.46f){
        // Informational plaques used to state the solution, including
        // which side of the wheel to visit. Keep a local landmark instead.
        string clue=text.Contains("西井")?"西井":text.Contains("月")?"月影":
            text.Contains("红旗")?"西台":text.Contains("东廊")?"东廊":text.Contains("西廊")?"西廊":
            text.Contains("齿")?"潮痕":text.Contains("风")?"风口":text.Contains("电")?"断路":"";
        if(clue!="")Forge.TraceAt(b.root,b.root.TransformPoint(b.At(p+Up*1.52f)),chap,clue);
    }
    static void Partition(Batch b,Vector3 p,float w,float h,float yaw=0,int color=0){
        b.Push(p,yaw);
        b.Box(color==0?bedrock:color,Up*h*.5f,w,h,.291f,0,true);
        for(int j=-1;j<=1;j+=2){
            b.Box(black,P(j*(w*.5f-.118f),h*.5f),.246f,h+.38f,.396f);
            b.Box(black,Up*(h*.5f+j*(h*.5f-.09f)),w+.132f,.231f,.456f);
            b.Box(ore,Up*(h*.5f+j*(h*.5f-.254f)),w,.049f,.345f);
        }
        b.Pop();
    }
    static void Traces(Batch g,int color,Vector3 a,Vector3 z,float dash=.47f){
        var vec=z-a;
        int n=Mathf.Max(1,Mathf.RoundToInt(vec.magnitude/dash));
        for(int i=0;i<n;i++)g.Bar(color,a+vec*((i+.173f)/n),a+vec*((i+.827f)/n),.05f);
    }
    static void TailGate(Batch b,Batch g,Vector3 basePoint,float width,string text,float yaw=0){
        b.Push(basePoint,yaw);g.Push(basePoint,yaw);
        for(int s=-1;s<=1;s+=2){
            Pillar(b,g,X*(s*width*.5f),3.847f,.179f);
            b.Bar(ore,P(s*width*.5f,2.89f),P(s*(width*.5f-.72f),3.771f),.144f);
        }
        b.Box(black,Up*3.81f,width+.873f,.329f,.581f);
        b.Box(ore,Up*3.982f,width+.955f,.078f,.647f);
        b.Pop();g.Pop();
        Label(b,basePoint+Up*3.248f-Quaternion.Euler(0,yaw,0)*Z*.305f,text,Mathf.Min(width-.18f,2.724f),yaw);
    }

    static void EntryWork(Batch b,Batch g){
        // Each approach gives a low-risk preview of the tool encountered
        // after the fight. Combat rings and the checkpoint past the narrow
        // crossing are left clear.
        switch(chap){
            case 2:
                for(int j=0;j<4;j++){
                    var rock=P(-3.477f+j*1.311f,0,21.29f);
                    var h=R(1.53f,3.83f);
                    b.Drum(j%2==0?0x975436:0x864528,rock,1.232f,.88f,h,6);
                    b.Drum(0xd69453,rock+Up*h,1.026f,1.12f,.241f,6);
                    Pennant(b,rock+Up*h,1.661f,dye,22);
                }
                b.Block(P(-1.46f,1.481f,21.29f),P(5.729f,2.962f,1.733f));
                Traces(g,Cream,P(2,.064f,20.3f),P(4.891f,.064f,21.261f));
                RopeCord(b,P(-1,5.13f,21),P(8.611f,4.799f,22.84f),1.126f);
                break;
            case 3:
                for(int j=-1;j<=1;j+=2){
                    var bank=P(2.56f*j,0,21.08f);
                    Pillar(b,g,bank,5.883f,.752f);
                    b.Block(bank+Up*2.31f,P(1.346f,4.62f,1.347f));
                    b.Bar(ore,bank+Up*5.608f,P(0,6.814f,21.08f),.298f);
                    b.Drum(Blue,bank+Up*2.283f,.808f,.798f,.42f);
                }
                b.Pipe(Brass,P(-3,5.921f,21.11f),P(7.665f,5.921f,21.11f),.389f);
                b.Pipe(Brass,P(7.665f,5.921f,21.11f),P(7.665f,4.245f,21.11f),.23f);
                for(int k=0;k<8;k++)g.Stone(Turquoise,P(7.67f,3.131f+.135f*k,21.1f),.029f,.052f,.027f);
                break;
            case 4:
                Partition(b,P(-.19f,0,20.06f),7.638f,3.741f,0,black);
                for(int j=-2;j<=2;j++){
                    var p=P(j*1.421f,1.621f,19.827f);
                    b.Box(Brass,p,1.167f,2.262f,.162f);
                    g.Box(0xed4d1b,p-Z*.093f,1.008f,1.994f,.043f);
                    for(int k=-1;k<=1;k++)b.Box(black,p+P(.32f*k,0,-.152f),.121f,2.066f,.12f);
                }
                b.Bar(black,P(-3.79f,4.366f,20),P(10.778f,4.366f,20),.461f);
                for(int j=0;j<3;j++){
                    var gear=P(4+3*j,4.282f,19.621f);
                    Cog(b,g,gear,.566f);
                    b.Bar(Brass,gear,gear+P(0,-1.203f,2.39f),.089f);
                }
                break;
            case 5:
                for(int s=-1;s<=1;s+=2){
                    var wing=P(4.982f*s,0,5.616f);
                    Partition(b,wing,5.581f,4.228f,0,0x451933);
                    MoonPane(b,g,wing+P(0,2.382f,-.182f),0,1.114f);
                }
                Partition(b,P(-1.953f,0,21.332f),7.156f,3.764f,0,black);
                for(int j=0;j<3;j++)
                    MoonPane(b,g,P(-4.285f+j*2.32f,2.018f,21.132f),0,.691f);
                break;
            case 6:
                b.Drum(black,P(0,0,21.111f),1.916f,1.729f,.613f);
                SparkRod(b,g,P(0,.574f,21.111f),3.329f);
                b.Block(P(0,1.738f,21.111f),P(3.287f,3.476f,3.287f));
                b.Ring(ore,P(0,4.321f,21.111f),2.095f,.068f,20);
                Bolt(g,shine,P(.402f,4.932f,21.111f),P(7,3.834f,22),.05f);
                b.Bar(ore,P(7,3.834f,22),P(7,4.776f,25),.247f);
                b.Bar(ore,P(7,4.776f,25),P(9.628f,.118f,24),.291f);
                break;
            case 7:
                for(int s=-1;s<=1;s+=2){
                    var u=P(s*4.447f,0,5.551f);
                    Partition(b,u,3.716f,4.337f,90,Beam);
                    for(int i=-2;i<=2;i++){
                        var t=u+P(-.194f*s,2.223f,i*.529f);
                        b.Box(Cedar,t,.167f,3.796f,.453f);
                        g.Stone(shine,t-X*s*.102f,.053f,.057f,.055f);
                    }
                }
                Label(b,P(0,3.085f,6.746f),"六张票，沿两舷找",2.731f);
                b.Bar(ore,P(-.93f,3.087f,6.773f),P(-.93f,4.611f,6.773f),.051f);
                b.Bar(ore,P(.93f,3.087f,6.773f),P(.93f,4.611f,6.773f),.051f);
                break;
        }
    }
}
