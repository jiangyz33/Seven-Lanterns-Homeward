using UnityEngine;
using static UnityEngine.Mathf;
public static partial class FoeArt
{
    static void Blossom(GroveFoe f)
    {
        bool cave=f.id==4;
        Body(f,V(0,.78f,0),V(0,.307f,0),V(0,.018f,.306f),0);
        var stem=new Carving();
        stem.Armour(2,3,Pine,Vector3.zero,24,default,
            V(0,-.779f,0),V(.263f,-.759f,.216f),V(.168f,-.46f,.148f),
            V(.312f,-.122f,.277f),V(.284f,.082f,.26f),V(.167f,.31f,.169f),V(0,.39f,0));
        for(int n=0;n<12;n++)
        {
            float angle=n*30,shape=.66f+.09f*Sin(n*21.78f);
            var r=Quaternion.Euler(0,angle,0);
            var a=r*V(0,-.681f,.115f);
            var b=r*V(.098f,-.452f+.16f*Cos(n*2.9f),shape);
            var v=r*V(.062f,.169f,.044f);
            Vector3 At(float t,float s)
            {
                float u=Sin(PI*t);
                return Vector3.Lerp(a,b,t)+v*u+r*V(s*(.195f*u+.001f),-.118f*Abs(s)*u,0);
            }
            for(int j=0;j<7;j++)
            {
                float k=j/7f,l=(j+1)/7f;
                foreach(int sign in new[]{-1,1})
                    stem.Quad((n+sign)%3==0?Jade:cave?Patina:Moss,At(k,0),At(k,sign),At(l,sign),At(l,0));
                stem.Bar(n%2==0?Gold:Pine,At(k,0),At(l,0),.009f,.005f,4);
            }
            if(n%3==1)
            {
                var bud=b+Vector3.up*.16f;
                stem.Bar(Pine,a,bud,.014f,.008f,5);
                stem.Gem(cave?Spirit:Light,bud,.029f,.052f,.029f);
            }
        }
        stem.Hang(f.trunk);
        var cap=new Carving();
        // Hand-profiled brim with fluted gills underneath and a radial inlay.
        Vector3 Top(float u,float v)
        {
            float a=u*360f,flute=Sin(PI*u*18f);
            float rad=v*(cave?.612f:.699f)*(1+.038f*flute*v);
            float h=.517f-.472f*Pow(v,1.63f)+.032f*v*flute+.063f*v*Sin(PI*u*2f);
            return Polar(a,rad)+V(-.056f*(1-v),h,0);
        }
        cap.Skin(cave?1:3,54,10,Top,(a,t)=>new Vector2(.5f+.487f*t*Sin(a*2*PI),.5f+.487f*t*Cos(a*2*PI)));
        for(int n=0;n<54;n++)
        {
            float u=n/54f,v=(n+1)/54f;
            var a=Top(u,1);var b=Top(v,1);
            var lip=V(0,-.041f,0);
            cap.Quad(Gold,a,b,b+lip,a+lip);
            cap.Quad(cave?Pine:0x94432a,a+lip,b+lip,Polar(v*360,.135f),Polar(u*360,.135f));
            var mid=Polar(u*360,.422f)+V(0,-.113f+.015f*Sin(18*PI*u),0);
            cap.Tri(n%2==0?Bone:cave?Jade:Bronze,a+lip,mid,Polar(u*360,.135f));
            if(n%6==0)
            {
                var p=Top(u,.839f);
                cap.Gem(Gold,p,.046f,.045f,.046f);
                cap.Point(cave?Spirit:Light,p+V(0,.036f,0),.021f,.04f,.021f);
            }
            if(n%6==3)
            {
                cap.Bar(Bronze,a+lip,a+lip*2.8f,.011f,.008f,4);
                cap.Point(cave?0x16eeeff:Light,a+lip*3.4f,.036f,.075f,.036f);
            }
        }
        cap.Hang(f.head);
        f.tuft=Pivot(f.head,"吐蕊",Top(0,0));
        var crown=new Carving();
        for(int k=0;k<7;k++)
        {
            float a=k*360f/7;
            crown.BladeLeaf(cave?Patina:Red,Vector3.zero,Polar(a,.152f)+V(0,.132f,0),V(0,-.033f,0),.061f,.022f);
        }
        crown.Gem(cave?Spirit:Light,V(0,.08f,0),.066f,.127f,.068f);
        crown.Hang(f.tuft);
    }
    static void ShellPlates(GroveFoe f,Carving shell)
    {
        for(int k=0;k<5;k++)
        {
            float z=-.66f+.277f*k, r=.658f-.041f*Abs(2-k);
            Vector3 At(float u,float t)
            {
                float a=(u-.5f)*PI*1.17f;
                float fold=.146f*Sin(PI*u),jag=Cos(PI*10*u);
                float rad=r+.066f*Sin(t*2.57f)+.017f*jag;
                return V(rad*Sin(a),.149f+rad*.875f*Cos(a),z+.26f-.382f*t-fold+.016f*jag);
            }
            shell.Skin(2,24,5,At,(u,v)=>new Vector2(u,.78f-.239f*(k%4)+v*.236f));
            shell.Cane(BrassTone,.019f,.019f,20,u=>At(u,1));
            shell.Cane(Gold,.008f,.008f,18,u=>At(u,.86f));
            shell.BladeLeaf(Jade,At(.5f,.52f),At(.5f,.62f)+V(0,.193f,-.193f),V(0,.036f,.016f),.093f,.04f);
            foreach(float s in new[]{.143f,.857f})shell.Gem(Light,At(s,.52f),.018f,.038f,.027f);
        }
        f.tuft=Pivot(f.trunk,"尾槌",V(0,.064f,-.757f));
        var tail=new Carving();
        tail.Cane(Bark,.134f,.064f,6,t=>V(.192f*t,-.29f*t,-.64f*t));
        tail.Gem(Gold,V(.192f,-.29f,-.64f),.131f,.126f,.165f);
        tail.Hang(f.tuft);
    }
    static void Helmet(Carving head)
    {
        Vector3 Mask(float u,float t)
        {
            float a=(u-.5f)*PI, r=.443f-.104f*Abs(t-.59f);
            return V(Sin(a)*r,.052f+t*.354f-.17f*Abs(u-.5f),Cos(a)*(.414f-.175f*t*t));
        }
        head.Skin(0,18,8,Mask);
        head.Cane(Bronze,.02f,.019f,18,u=>Mask(u,0));
        foreach(int s in new[]{-1,1})
        {
            head.BladeLeaf(Pine,V(s*.313f,0,.142f),V(s*.541f,.223f,-.084f),V(0,.058f,.052f),.116f,.044f);
            head.Cane(Bone,.09f,.006f,8,t=>V(s*(.214f+.229f*t),-.156f-.079f*Sin(PI*t)+.359f*t*t,.19f+.29f*Sin(t*PI*.61f)));
            head.Gem(Ember,V(.226f*s,-.025f,.309f),.076f,.033f,.031f,V(0,0,19*s));
        }
    }
}
