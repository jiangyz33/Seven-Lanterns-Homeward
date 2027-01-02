using UnityEngine;

public static partial class Places
{
    static void Field(Cliffwork w,Vector3 p,float h,float angle,bool head,bool straw)
    {
        var u=Turn(angle);var side=Turn(angle+90);
        Color down=Tint(straw?0x756138:Pick(0x385527,0x405623,0x12664b));
        Color top=Tint(straw?0xf7cd77:Pick(0xa2bf42,0xb6d65f,0xdbcb55,0x6da43c));
        down.a=.03f;top.a=h*.95f;
        Color mid=Color.Lerp(down,top,.552f);
        var q=p+Up*h*.55f+u*h*R(.096f,.294f);
        var tip=q+u*h*R(.2f,.58f)+Up*h*.39f;
        float rad=Mathf.Clamp(.183f*h,.015f,.065f);
        int start=w.Point(p-side*rad,down);
        w.Point(p+side*rad,down);w.Point(q+side*rad*.49f,mid);w.Point(q-side*rad*.49f,mid);
        w.Quad(start,start+1,start+2,start+3);
        w.Face(start+2,w.Point(tip,top),start+3);
        if(!head)return;
        if(straw)
        {
            Color plume=Tint(Pick(0xffe6a4,0xf5dfa7,0xf0aa57));plume.a=top.a;
            var knot=tip+Up*h*.1f;
            w.Face(w.Point(q,mid),w.Point(tip+side*.049f,plume),w.Point(knot,plume));
            w.Face(w.Point(q,mid),w.Point(tip-side*.049f,plume),w.Point(knot,plume));
        }
        else
        {
            Color petal=Tint(Pick(0xffebbe,0xf4bb4d,0xfff9ea,0xf79657,0xe984af));petal.a=top.a;
            int center=w.Point(tip,top);
            for(int j=0;j<5;j++){
                var outwards=Turn(j*72+angle)*.059f;
                var d=Turn(j*72+angle+90)*.028f;
                var edge=tip+outwards+Up*.034f;
                w.Face(center,w.Point(edge-d,petal),w.Point(edge+d,petal));
            }
        }
    }
    static void Lilies(Cliffwork w,Vector3 p,float size,bool blooming)
    {
        var color=Tint(Pick(0x19786c,0x549846,0x809437,0x176555));
        color.a=0;var stem=w.Point(p,color);
        for(int i=0;i<=14;i++){
            float a=i*23.4f+p.z*281;
            Color edge=Color.Lerp(color,Tint(0x94c564),.457f);edge.a=0;
            var end=w.Point(p+Turn(a)*size*R(.953f,1.049f)+Up*R(.011f,.032f),edge);
            if(i>0)w.Face(stem,end-1,end);
        }
        if(!blooming)return;
        var heart=p+Up*.096f;
        Color cream=Tint(0xffe887);cream.a=.22f;
        Color rose=Tint(Pick(0xff5596,0xff8eb1,0xffdaf1));rose.a=.24f;
        int c=w.Point(heart,cream);
        for(int k=0;k<16;k++)
        {
            var ray=Turn(k*137);var side=Turn(k*137+90)*size*.204f;
            float h=k*.052f;var end=heart+(ray*(.763f-h*.63f)+Up*(.41f+h*.58f))*size;
            var middle=(heart+end)*.5f-Up*.047f;
            int a=w.Point(middle+side,rose);int b=w.Point(end,Color.Lerp(rose,Color.white,.79f));
            int d=w.Point(middle-side,rose);
            w.Quad(c,a,b,d);
        }
    }
    static void Rushes(Transform t)
    {
        var w=new Cliffwork();
        for(int i=0;i<4820;i++)
        {
            float x=R(-65,65),z=R(-62,62);
            if(i<1103){x=R(-29,29);z=R(-45.32f,-27);}
            float y=Basin(x,z,out var gap);
            if(y<.036f){
                if(y<-.487f && i%8==0)Lilies(w,P(x,.044f,z),R(.135f,.47f),i%24==0);
                continue;
            }
            if(gap<1.07f || Mathf.Abs(x)<16 && z<-45.43f)continue;
            if(gap>4 && i%2!=0)continue;
            if(Mathf.Abs(x)<3.64f && z<-30 && z> -45.41f && i%4!=0)continue;
            double d=15;
            foreach(var c in Clearings)d=System.Math.Min(d,Distance(x,z,c));
            if(d<6.8f)continue;
            bool straw=y<.722f || i%9==0;
            float h=R(.14f,.647f)*(straw?1.48f:1);
            for(int j=0;j<6;j++)
            {
                var dist=Turn(j*135+i)*R(.023f,.368f);
                var p=Bank(x+dist.x,z+dist.z)-Up*.054f;
                Field(w,p,h*R(.54f,1.17f),R(0,360),j==0 || straw&&j<4,straw);
            }
        }
        w.Pour(t,"秋芒 · 花岸",meadow);
        for(int i=0;i<24;i++)
        {
            Vector3 p=P(R(-27,30),.034f,R(-28,-7));
            for(int j=0;j<11;j++){
                var q=p+Turn(j*131)*R(.53f,2.12f);
                if(Floor(q.x,q.z)<-.285f)Lilies(w,q+Up*R(0,.016f),R(.134f,.42f),j%5==0);
            }
        }
        w.Pour(t,"秋芙蓉",meadow);
    }
}
