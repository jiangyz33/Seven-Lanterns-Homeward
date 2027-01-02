using UnityEngine;
using static UnityEngine.Mathf;

public static partial class FoeArt
{
    static void GuardLegs(GroveFoe f,Carving coat,bool heavy)
    {
        f.shins=new Transform[2];
        for(int j=0;j<2;j++)
        {
            int s=j==0?-1:1;
            var knee=f.shins[j]=Pivot(f.trunk,"踏步",V(.163f*s,-.268f,0));
            var leg=new Carving();
            Vector3 top=Vector3.zero,k=V(s*.078f,-.367f,.073f),foot=V(.061f*s,-.681f,-.03f);
            leg.Sleeve(1,2,Ink,top,k,.126f,.093f,10);
            leg.Gem(Bark,k,.112f,.129f,.122f);
            leg.Bar(Bronze,k,foot,.124f,.076f,10);
            leg.Bar(Gold,k+V(0,-.08f,-.031f),k+V(0,-.107f,-.036f),.122f,.123f,10);
            leg.Gem(Ink,foot+V(0,.008f,.055f),.142f,.099f,.209f,default,11);
            leg.Bar(Bark,foot+V(0,-.037f,0),foot+V(0,-.068f,0),.138f,.146f,10);
            leg.BladeLeaf(heavy?Bronze:Jade,k+V(0,.103f,.121f),foot+V(0,.033f,.123f),V(0,0,.041f),.128f,.04f);
            leg.Point(Gold,k+V(0,-.014f,.176f),.045f,.092f,.027f);
            leg.Hang(knee);
            // Lamellar tassets curl around each hip and clear the thighs.
            for(int strip=0;strip<3;strip++)
            {
                Vector3 Plate(float x,float y)
                {
                    float a=.098f+x*1.533f;
                    float r=.33f+.039f*strip+.056f*(1-y);
                    return V(s*Sin(a)*r,-.308f-strip*.102f+y*.176f+.044f*Sin(a*3),Cos(a)*r*.92f);
                }
                coat.Skin(2,12,4,Plate,(x,y)=>new Vector2(x,.78f-.243f*strip+.222f*y));
                coat.Cane(Gold,.011f,.009f,8,t=>Plate(t,0));
            }
            coat.BladeLeaf(Jade,V(.16f*s,.253f,-.114f),V(.44f*s,.469f,-.378f),V(0,.038f,0),.106f,.042f);
            coat.Cord(V(.336f*s,-.219f,.171f),.7f);
        }
        coat.Armour(2,2,Pine,V(0,-.218f,0),24,default,V(.325f,-.034f,.282f),V(.336f,.05f,.293f));
        // Criss-cross woven straps fasten to the four points of the lamp.
        for(int i=0;i<4;i++)
        {
            var a=V((i%2==0?-1:1)*.297f,i<2?.246f:-.194f,.194f);
            var b=V((i%2==0?-1:1)*.073f,i<2?.084f:-.077f,.293f);
            coat.Bar(Bark,a,b,.041f,.025f);
            coat.Bar(Gold,Vector3.Lerp(a,b,.72f),Vector3.Lerp(a,b,.82f),.038f);
            coat.Gem(BrassTone,a,.045f,.049f,.045f);
        }
    }
    const int BrassTone=0xcd8c3a;
    static void Bracer(Carving hand,int side,bool heavy)
    {
        int s=side;
        var grip=V(.181f*s,-.504f,.093f);
        hand.Sleeve(0,2,Pine,V(.021f*s,-.061f,0),grip,.123f,.076f,12);
        hand.Gem(Bark,Vector3.zero,.162f,.168f,.168f);
        hand.Gem(Oak,grip,.103f,.121f,.125f);
        for(int n=0;n<3;n++)
        {
            Vector3 BandPoint(float x,float y)
            {
                float a=-.74f+3.36f*x,r=.218f+n*.039f+.031f*(1-y);
                return V(s*(.049f*n+r*Sin(a)),.051f-n*.098f+y*.142f+.036f*Cos(6.28f*x),r*Cos(a));
            }
            hand.Skin(2,14,3,BandPoint,(x,y)=>new Vector2(x,.778f-.247f*n+y*.219f));
            hand.Cane(BrassTone,.011f,.013f,10,t=>BandPoint(t,0),5);
        }
        hand.Gem(Gold,V(s*.186f,.119f,.048f),.063f,.079f,.079f);
        hand.BladeLeaf(heavy?Gold:Jade,V(s*.191f,.082f,.038f),V(s*(heavy?.48f:.37f),.274f,-.108f),V(0,-.036f,.035f),.084f,.034f);
        hand.Bar(Bronze,V(s*.094f,-.292f,.049f),V(s*.153f,-.448f,.08f),.151f,.118f,10);
        for(int i=0;i<4;i++)
        {
            float t=.646f+.056f*i;
            hand.Bar(i==0||i==3?Gold:Red,grip*t,grip*(t+.038f),.153f-i*.008f,.152f-i*.008f,9);
            var v=grip+V(.021f*s,.073f-.041f*i,.078f);
            hand.Bar(i==0?BrassTone:Bark,v,v+V(-s*.097f,-.015f,.017f),.031f,.022f,6);
        }
        if(side<0)
        {
            Vector3 end=grip+V(-.061f,.073f,.477f);
            hand.Bar(Bark,grip+V(0,-.046f,-.293f),end,.039f,.035f,10);
            for(int j=-2;j<=2;j++)
            {
                var p=end+V(0,.008f*j,.054f*j);
                hand.Bar(j%2==0?Gold:Red,p,p+V(0,.004f,.029f),.061f,.059f,10);
            }
            hand.Cord(grip+V(0,-.045f,-.259f),.82f);
            // Swept hook rather than an assembly of straight bars.
            Vector3 Blade(float u,float v)
            {
                float s=2*u-1;
                float w=(heavy?.193f:.121f)*(.92f-.78f*v+.46f*Sin(PI*v));
                return end+V(-.068f*Sin(PI*v)+.034f*(1-Abs(s)),.043f+.08f*v+.451f*v*v+s*w,.68f*v-.08f*s*v);
            }
            for(int i=0;i<15;i++)for(int j=0;j<4;j++)
            {
                float a=i/15f,b=(i+1)/15f,l=j==0?0:j==1?.11f:j==2?.5f:.89f,h=j==0?.11f:j==1?.5f:j==2?.89f:1;
                hand.Quad(j==0?Light:j==1?Patina:j==2?Pine:Gold,Blade(l,a),Blade(h,a),Blade(h,b),Blade(l,b));
            }
            hand.BladeLeaf(Gold,end+V(0,-.177f,0),end+V(0,.212f,-.072f),V(-.033f,0,.062f),.081f,.029f);
        }
        else if(heavy)
        {
            var pivot=V(.142f,-.326f,.32f);
            hand.Bar(Bark,grip,pivot,.086f,.071f);
            hand.Gem(Pine,pivot,.496f,.631f,.148f,default,18);
            Vector3 Shield(float a,float t)=>pivot+V(.502f*t*Sin(2*PI*a),.529f*t*Cos(2*PI*a),.19f-.092f*t*t);
            hand.Skin(1,40,6,Shield,(x,y)=>new Vector2(.5f+.5f*y*Sin(2*PI*x),.5f+.5f*y*Cos(2*PI*x)));
            hand.Cane(Gold,.024f,.024f,40,t=>Shield(t,1));
            for(int j=0;j<12;j++)
            {
                Vector3 a=Shield(j/12f,.977f);
                hand.Gem(j%3==0?Spirit:Gold,a,.035f,.043f,.031f);
                if(j==0 || j==1 || j==11 || j==6)
                    hand.BladeLeaf(Bronze,a-V(0,0,.06f),a+(a-pivot)*.52f,V(0,0,.017f),.083f,.042f);
            }
        }
        else
        {
            hand.Bar(Bronze,grip,grip+V(0,-.15f,.076f),.026f);
            var bell=grip+V(0,-.212f,.074f);
            hand.Lathe(Gold,bell,12,default,V(.102f,-.079f,.103f),V(.067f,.039f,.067f),V(0,.084f,0));
            hand.Gem(Ember,bell+V(0,-.098f,0),.036f,.041f,.036f);
        }
    }
}
