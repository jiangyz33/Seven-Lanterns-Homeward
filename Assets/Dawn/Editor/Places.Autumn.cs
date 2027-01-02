using UnityEngine;

public static partial class Places
{
    static void Maple(Batch b,Vector3 p,float size,int kind,float dir,bool tall=false)
    {
        b.grain=Grain.Bark;
        Vector3 a=Turn(dir);Vector3 across=Turn(dir+90);
        float r=size*(tall?.056f:.033f);
        var elbow=p+Up*size*.236f-a*r*.73f;
        var stem=p+Up*size*.484f+a*r*1.12f;
        var crown=p+Up*size*.806f+a*r*.61f;
        b.Pipe(Bark,p-Up*1.02f,elbow,r*1.47f,r*.869f,9,false);
        b.Pipe(0x513327,elbow,stem,r*.95f,r*.685f,8,false);
        b.Pipe(0x4f4033,stem,crown,r*.708f,r*.357f,7,false);
        if(tall)
        {
            b.Block(p+Up*1.34f,P(r*1.435f,3.62f,r*1.435f));
            for(int j=0;j<7;j++){
                var dir2=Turn(j*51.343f+13);
                b.Pipe(Bark,p+Up*r*.866f,p+dir2*r*2.25f-Up*.19f,r*.58f,.064f,6,false);
            }
        }
        int count=tall?11:5;
        for(int j=0;j<count;j++)
        {
            var branch=j==0?a:Turn(dir+j*137.51f);
            var q=j<count/2?stem:crown;
            float length=j==0 && tall?.39f:R(.13f,.32f);
            var m=q+size*(branch*length*.62f+Up*R(.083f,.178f));
            var tip=m+size*(branch*length*.38f+Up*R(.013f,.081f));
            float w=r*(j==0?.41f:.243f);
            b.Pipe(Bark,q,m,w,w*.5f,7,false);b.Pipe(Bark,m,tip,w*.54f,w*.22f,5,false);
            if(tall){
                var fork=m+across*size*R(-.14f,.12f)+Up*size*R(.08f,.186f);
                b.Pipe(Bark,m,fork,w*.47f,w*.174f,5,false);
                DawnAtelier.Leaf(b.root,b.At(fork),size*R(.107f,.18f),kind,true);
            }
            DawnAtelier.Leaf(b.root,b.At(tip),size*R(.179f,.303f),kind,!tall);
        }
        b.grain=Grain.Auto;
    }
    static bool SafePlace(Vector3 p,float buffer)
    {
        for(int j=0;j<4;j+=2)
        {
            Vector3 from=bridgeEnds[j],delta=bridgeEnds[j+1]-from;
            delta.y=0;var offset=p-from;offset.y=0;
            var snap=from+delta*Mathf.Clamp01(Vector3.Dot(offset,delta)/delta.sqrMagnitude);
            if(Distance(p.x,p.z,snap)<2.48f+buffer)return false;
        }
        if(Mathf.Abs(p.x)<16.8f && p.z< -44.9f && p.z> -60.14f)return false;
        if(p.z< -23 && p.z> -45 && Mathf.Abs(p.x)<13.4f)return false;
        if(Distance(p.x,p.z,P(-10,0,6))<7.1f)return false;
        if(p.z>50 && p.z<65 && Mathf.Abs(p.x-2)<10)return false;
        if(Trail(p.x,p.z,out _)<buffer+1.43f)return false;
        foreach(var c in Clearings)if(Distance(p.x,p.z,c)<7.21f+buffer)return false;
        foreach(var c in Caches)if(Distance(p.x,p.z,c)<1.652f+buffer)return false;
        foreach(var c in Vistas)if(Distance(p.x,p.z,c)<2.28f+buffer)return false;
        return true;
    }
    static void Autumn(Transform t)
    {
        var b=new Batch(t,"岛榭 · 枫影");
        Maple(b,Bank(-7.08f,-41.36f),8.14f,3,0,true);
        Maple(b,Bank(8.43f,-39.87f),8.82f,1,180,true);
        Maple(b,Bank(12.55f,-41.6f),10.7f,0,83);
        Maple(b,Bank(-15.41f,-.07f),8.29f,1,97,true);
        Maple(b,Bank(-2.84f,1.22f),4.36f,3,26,true);
        Maple(b,Bank(-18.1f,6.91f),6.6f,2,220);
        Maple(b,Bank(-13.94f,13.47f),7.3f,2,213);
        b.Flush();
        var rocks=new Cliffwork();
        for(int i=0;i<360;i++)
        {
            var p=Bank(R(-72,72),R(-68,68));
            if(p.y<.28f||!SafePlace(p,.915f))continue;
            float h=R(3.51f,10.86f);
            if(p.z< -26 && Mathf.Abs(p.x)<17)h*=.55f;
            if(Mathf.Abs(p.x)<28 && p.z> -10 && p.z<19)continue;
            int id=p.z>35?0:p.x<0?p.z>0?2:3:p.z>3?1:0;
            if(i%4==0)id=0;
            if(i%7==0)Maple(b,p,h,id,i*73);
            else if((i%5==0||id==0) && Mathf.Abs(p.x)>49)Tree(b,p,h,h*.035f,i%6==0,true);
            else
            {
                var tip=p+Up*h*.76f;
                var crook=p+Turn(i*163)*(.054f*h)+Up*.384f*h;
                b.Pipe(Bark,p-Up,crook,h*.042f,h*.027f,7,false);
                b.Pipe(Bark,crook,tip,h*.027f,h*.009f,6,false);
                for(int k=0;k<4;k++)
                {
                    var tip2=tip+(Turn(k*137)*R(.1f,.22f)+Up*(.085f*k-.14f))*h;
                    b.Pipe(Bark,tip-Up*.27f*h,tip2,h*.018f,.037f,4,false);
                    DawnAtelier.Leaf(b.root,b.At(tip2),h*.358f,id,true);
                }
            }
        }
        b.Flush();
        for(int j=0;j<250;j++)
        {
            var p=Bank(R(-70,70),R(-66,66));
            float r=R(.36f,2.38f);
            if(p.y<-.5f || !SafePlace(p,.6f+r*.79f))continue;
            Needle(rocks,p-Up*.49f,r*R(.69f,1.24f),r,r*.92f,j,j%3==0);
        }
        rocks.Pour(t,"行道石",stonewash);
        for(int j=0;j<163;j++)
        {
            float a=j*2.217f;
            float r=R(9.81f,12.67f);
            var p=Bank(P(-10,0,6)+Turn(a)*r);
            if(Mathf.Abs(p.z-2)<2.27f && p.x< -14 || Mathf.Abs(p.z-9)<2.47f && p.x> -6)continue;
            Needle(rocks,p-Up*1.117f,R(.93f,1.949f),R(.26f,1.77f),R(.34f,1.3f),j,j%3==0);
        }
        rocks.Pour(t,"塔下湖石",stonewash);
    }
}
