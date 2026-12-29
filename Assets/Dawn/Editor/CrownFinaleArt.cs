using UnityEngine;

// The last keeper has one bank of seven baked layers per move. Only the two
// side lanterns are duplicates and they share every mesh with the centre one.
public static partial class CrownArt
{
    public static void BuildFinale(Crown b)
    {
        if(b && b.id==3)FoeArt.InstallSunset(b);
    }
}

public static partial class FoeArt
{
    public static void InstallSunset(Crown b)
    {
        if(b.id!=3)return;
        b.finale=new Transform[56];
        string[] marks={"逆潮环","千帆斩","六道日轮","群灯坠","归昼"};
        string[] names={"界线","倒数","蓄势","回旋","落击","余火","回声"};
        for(int i=0;i<5;i++)
        {
            var bank=new Carving[7];
            for(int j=0;j<7;j++)bank[j]=new Carving();
            switch(i)
            {
                case 0:Sunset.Surge(bank);break;
                case 1:Sunset.Fleet(bank);break;
                case 2:Sunset.Spokes(bank);break;
                case 3:Sunset.Lantern(bank);break;
                case 4:Sunset.Sun(bank);break;
            }
            int k=i*8;
            Transform root=Pivot(b.transform,marks[i],Vector3.zero);
            b.finale[k]=root;
            for(int j=0;j<7;j++)
            {
                var t=Pivot(root,names[j],Vector3.zero);
                bank[j].Hang(t);
                var m=t.GetComponent<MeshFilter>().sharedMesh;
                if(m.vertexCount<6 || m.vertexCount>24000)
                    throw new System.InvalidOperationException("末灯阵绘制异常 "+marks[i]+names[j]);
                b.finale[k+j+1]=t;
                t.gameObject.SetActive(false);
            }
            root.gameObject.SetActive(false);
        }
        for(int side=0;side<2;side++)
        {
            var twin=UnityEngine.Object.Instantiate(b.finale[24],b.transform,false);
            twin.name=side==0?"坠灯 · 左":"坠灯 · 右";
            int k=40+side*8;
            b.finale[k]=twin;
            for(int j=0;j<7;j++)b.finale[k+j+1]=twin.GetChild(j);
        }
    }

    static class Sunset
    {
        const int CoalRed=0x18f2032,Hot=0x1ff4225,Scorch=0x1ff8943,SunGold=0x1ffca48,
            Cream=0x1fffee6,Brass=0x1d88524,Turquoise=0x132d9dc,BlueInk=0x1276197,
            Rose=0x1ff8b9f, Dawn=0x1fff6a4, Lavender=0x1cab8ff;
        static Vector3 P(float a,float r,float y=0) => Polar(a,r)+Vector3.up*y;
        static Vector3 U(float y)=>Vector3.up*y;

        // Single-sided ground inlay. All padded borders remain INSIDE the
        // collision shape, and the moving timer is on a separate layer.
        static void InkLine(Carving m,int c,Vector3 a,Vector3 b,float width)
        {
            var e=Vector3.Cross(Vector3.up,b-a).normalized*(width*.5f);
            m.Quad(c,a-e,b-e,b+e,a+e);
        }
        static void Oval(Carving m,int c,float inner,float outer,int count,float a=0,float sweep=360,float y=0)
        {
            for(int i=0;i<count;i++){
                float u=a+sweep*i/count,v=a+sweep*(i+1)/count;
                m.Quad(c,P(u,inner,y),P(u,outer,y),P(v,outer,y),P(v,inner,y));
            }
        }
        static void Closed(Carving m,float r,int n)
        {
            Oval(m,Hot,r-.084f,r,n);
            Oval(m,CoalRed,r-.174f,r-.084f,n);
            Oval(m,Dawn,r-.194f,r-.174f,n);
        }
        static void Diamond(Carving m,int c,float a,float r,float length,float width,float y=.008f)
        {
            var p=P(a,r,y);var d=Polar(a,length);var e=Polar(a+90,width);
            m.Quad(c,p-d,p-e,p+d,p+e);
            m.Quad(c,p+e,p+d,p-e,p-d);
        }
        static void LightStar(Carving m,Vector3 center,float r,int color)
        {
            m.Point(color,center,r*.11f,r,r*.11f);
            m.Point(Cream,center,r*.12f,r*.77f,r*.12f,V(0,0,90));
            m.Point(color,center,r*.08f,r*.77f,r*.08f,V(90,0,0));
        }
        static void SilkBand(Carving m,int tint,int edge,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            var h=Vector3.Lerp(a,d,.23f);var k=Vector3.Lerp(b,c,.23f);
            m.Quad(edge,a,b,k,h);m.Quad(edge,h,k,b,a);
            m.Quad(tint,h,k,c,d);m.Quad(tint,d,c,k,h);
        }
        // Raised crests have a concave luminous rim, a darker folded body
        // and open ends, so a player at eye level can see between the waves.
        static void Plume(Carving m,float start,float turn,float inner,float outer,float top,
            float height,int face,int edge,int count=12)
        {
            Vector3 a=default,d=default;
            for(int i=0;i<=count;i++){
                float t=(float)i/count,h=Mathf.Sin(t*Mathf.PI);
                float r=Mathf.Lerp(inner,outer,t), u=start+turn*t;
                Vector3 b=P(u,r,h*top),c=P(u+1.9f*h,r-.13f*h,h*(top-height));
                if(i>0)SilkBand(m,face,edge,a,b,c,d);
                a=b;d=c;
            }
        }
        static void Sparks(Carving m,int count,float inner,float outer,float lift,int tint)
        {
            for(int j=0;j<count;j++){
                float u=j*137.51f, k=((j*31)%59)/59f;
                float r=Mathf.Lerp(inner,outer,k);
                var p=P(u,r,lift*(.16f+.77f*Mathf.Abs(Mathf.Sin(j*9.2f))));
                if(j%7==0)LightStar(m,p,.081f+.091f*k,tint);
                else m.Point(j%2==0?tint:Cream,p,.022f,.05f+.119f*k,.026f,V(35,u,12));
            }
        }
        // 15. Two independent rims, no filling or scaling across the safe hole.
        public static void Surge(Carving[] b)
        {
            var floor=b[0];Closed(floor,6.6f,160);
            Oval(floor,Hot,2.65f,2.738f,112);Oval(floor,CoalRed,2.738f,2.83f,112);
            Oval(floor,Dawn,2.83f,2.849f,112);
            for(int j=0;j<40;j++)
            {
                float a=j*9;
                InkLine(floor,CoalRed,P(a,2.91f),P(a+6,6.34f),.12f);
                InkLine(floor,Scorch,P(a+.84f,3.17f,.01f),P(a+5.5f,5.99f,.01f),.027f);
                Diamond(floor,Hot,a+3,4.61f,.47f,.127f);
                Diamond(b[1],Cream,a,1,.018f,.014f);
            }
            Oval(b[1],Cream,.983f,1,108);
            for(int j=0;j<9;j++){
                float a=j*40;
                Plume(b[2],a,33,5.85f,4.37f,.93f,.178f,Turquoise,Cream);
                Plume(b[2],a+3,27,5.91f,4.71f,.66f,.097f,BlueInk,Spirit);
                Plume(b[3],a,-27,3.18f,4.41f,.54f,.073f,Cream,Turquoise);
                LightStar(b[3],P(a,3.31f,.23f),.16f,Spirit);
                Plume(b[4],a,42,3.19f,6.1f,1.94f,.45f,BlueInk,Turquoise);
                Plume(b[4],a+4,29,3.09f,5.81f,1.86f,.12f,Spirit,Cream);
                Plume(b[4],a+6,34,4.49f,6.19f,.97f,.24f,Turquoise,White);
                for(int j2=0;j2<4;j2++){
                    float u=a+j2*8;
                    b[4].Point(j2%2==0?Spirit:Cream,P(u,3.17f,.42f),.068f,.43f+.17f*j2,.067f,V(-21,u,0));
                }
            }
            Sparks(b[5],67,3.1f,6.22f,2.16f,Turquoise);
            Oval(b[6],Turquoise,.93f,1f,112);Oval(b[6],White,.901f,.911f,112);
        }

        // 16. Repeated mast and blade silhouettes with negative space between
        // canvas strips. The three x offsets never scale with the animation.
        static void Sail(Carving m,float x,float z,float h,int face,int hem)
        {
            var basePos=V(x,0,z);
            m.Bar(hem,basePos,basePos+U(h*1.13f),.035f,.009f,5);
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 a=basePos+U(h*(side<0?.94f:1.05f)),d=a;
                for(int i=1;i<=7;i++){
                    float t=i/7f;
                    var b=basePos+V(side*(.031f+.632f*t),h*(1f-.39f*t-.112f*Mathf.Sin(t*3.14f)),
                        -.63f*t+.193f*Mathf.Sin(3.14f*t));
                    var c=b+V(0,-h*(.51f*Mathf.Sin(3.14f*t)+.045f),0);
                    SilkBand(m,face,hem,a,b,c,d);a=b;d=c;
                }
            }
            m.Point(White,basePos+U(h*1.05f),.072f,.19f,.069f);
        }
        public static void Fleet(Carving[] b)
        {
            var floor=b[0];
            for(int lane=-1;lane<=1;lane++){
                float x=lane*3.6f;
                for(int side=-1;side<=1;side+=2){
                    float l=x+side*.888f;
                    InkLine(floor,Hot,V(l,0,-12),V(l,0,12),.104f);
                    l=x+side*.803f;
                    InkLine(floor,Dawn,V(l,0,-12),V(l,0,12),.028f);
                    InkLine(floor,Hot,V(x-.832f,0,side*11.95f),V(x+.832f,0,side*11.95f),.1f);
                    for(int step=-10;step<=10;step++){
                        InkLine(floor,step%3==0?Hot:CoalRed,V(x+.766f*side,0,step-.33f),V(x,0,step+.22f),.102f);
                    }
                    for(int row=-2;row<=2;row++)
                        InkLine(b[1],Cream,V(x+.762f*side,0,row*3-.31f),V(x,0,row*3+.18f),.071f);
                }
                InkLine(floor,Scorch,V(x,.009f,-11.85f),V(x,.009f,11.85f),.042f);
                Sail(b[2],x,-3,lane==0?2.45f:1.86f,Lavender,White);
                Sail(b[2],x,2,1.46f,Azure,Spirit);
                Sail(b[3],x,0,1.83f,BlueInk,Turquoise);
                for(int j=0;j<24;j++){
                    float z=-12+j, y=.25f+2.08f*Mathf.Sin((j+.5f)*Mathf.PI/24);
                    var a=V(x-.08f,y,z);var c=V(x+.08f,y+.17f,z+1);
                    SilkBand(b[4],Lavender,Cream,a,c,c-U(.26f),a-U(.23f));
                    if(j%3==1)b[4].Point(Spirit,V(x,.47f,z),.091f,1.07f,.37f,V(-34,0,0));
                    var p=V(x+.58f*Mathf.Sin(j*1.9f),.32f+.95f*Mathf.Cos(j*4.2f)*Mathf.Cos(j*4.2f),z+.5f);
                    b[5].Point(j%2==0?Cream:Lavender,p,.032f,.38f,.051f,V(58,0,0));
                }
                InkLine(b[6],Spirit,V(x,0,-12),V(x,0,12),.28f);
                for(int i=0;i<9;i++)
                    LightStar(b[6],V(x,.22f,-10+i*2.5f),.208f,White);
            }
        }

        // 17. Six continuous sectors centred every 60 degrees. The outer edge
        // of each rail sits on exactly ±14 degrees around the spoke axis.
        public static void Spokes(Carving[] b)
        {
            for(int i=0;i<6;i++){
                float a=i*60;
                Oval(b[0],Hot,10.89f,11,24,a-14,28);
                Oval(b[0],Dawn,10.77f,10.804f,24,a-14,28);
                for(int side=-1;side<=1;side+=2){
                    float l=a+14*side;
                    var n=Polar(l-90*side,.1f);
                    b[0].Quad(Hot,Vector3.zero,P(l,10.91f),P(l,10.91f)+n,n);
                    b[0].Quad(Hot,n,P(l,10.91f)+n,P(l,10.91f),Vector3.zero);
                }
                for(int row=1;row<=10;row++)
                    Oval(b[0],row%3==0?Hot:CoalRed,row-.083f,row,10,a-12,24);
                InkLine(b[0],Scorch,P(a,.15f,.009f),P(a,10.68f,.009f),.059f);
                Oval(b[1],Cream,10.81f,10.985f,23,a-13,26);
                Diamond(b[1],Light,a,10.33f,.36f,.13f);
                b[2].Point(SunGold,P(a,7.2f,.33f),.149f,2.4f,.157f,V(83,a,0));
                b[2].Point(Cream,P(a,7.2f,.46f),.038f,2.85f,.05f,V(83,a,0));
                LightStar(b[2],P(a,5.04f,.54f),.246f,Dawn);
                Plume(b[3],a,51,1.67f,2.83f,.6f,.23f,Scorch,Light);
                for(int j=-2;j<=2;j++){
                    float angle=a+j*5.26f;
                    float height=1.84f-.27f*Mathf.Abs(j);
                    var tip=P(angle,10.71f,height);
                    b[4].Bar(j==0?Cream:SunGold,P(angle,1.24f),tip,j==0?.127f:.063f,.003f,5);
                    b[4].Point(Scorch,P(angle,7.4f,.21f),.102f,.65f,.108f,V(48,angle,0));
                    for(int n=0;n<3;n++)
                        b[5].Point(n%2==0?SunGold:White,P(angle,3.44f+n*2.35f,.39f+.47f*n),.061f,.26f,.063f,V(54,angle,0));
                }
                Plume(b[6],a-12,24,10.51f,10.51f,.46f,.17f,Dawn,White);
                Oval(b[6],Scorch,10.37f,10.52f,21,a-11,22);
            }
        }

        // 18. One jade-capped bridal lamp. All three copies have their own
        // pivot so their circles can contract without shifting the centres.
        public static void Lantern(Carving[] b)
        {
            Closed(b[0],1.75f,96);
            for(int i=0;i<12;i++){
                float a=i*30;
                InkLine(b[0],CoalRed,P(a,.11f),P(a,1.511f),.077f);
                Diamond(b[0],Hot,a+15,1.176f,.233f,.115f);
                Diamond(b[1],White,a,1.66f,.078f,.062f);
            }
            Oval(b[1],Cream,1.626f,1.67f,64);
            var lamp=b[2];
            lamp.Lathe(Dawn,Vector3.zero,12,Vector3.zero,V(0,-.71f,0),
                V(.335f,-.57f,.335f),V(.56f,0,.56f),V(.343f,.535f,.343f),V(0,.566f,0));
            for(int i=0;i<12;i++){
                float a=i*30;
                lamp.Bar(Brass,P(a,.337f,-.57f),P(a,.563f),.023f,.037f,4);
                lamp.Bar(Brass,P(a,.563f),P(a,.347f,.542f),.037f,.022f,4);
                lamp.Point(i%2==0?Rose:Hot,P(a,.564f),.085f,.227f,.041f,V(0,a,0));
                if(i%2!=0)continue;
                lamp.Bar(Silk,P(a,.33f,-.54f),P(a,.393f,-.94f),.031f,.012f,4);
                lamp.Point(SunGold,P(a,.393f,-.957f),.048f,.122f,.048f);
                Plume(b[3],a,48,.964f,.642f,.51f,.096f,Rose,White);
                LightStar(b[3],P(a,.847f,.158f),.117f,Light);
                Plume(b[4],a,41,.161f,1.53f,1.398f,.354f,Hot,SunGold);
                b[4].Point(SunGold,P(a,.69f,.514f),.124f,.83f,.076f,V(34,a,0));
                b[4].Point(Cream,P(a,.61f,.827f),.067f,.99f,.067f,V(24,a,0));
                Plume(b[6],a,-48,1.53f,1.61f,.31f,.159f,Rose,White);
            }
            lamp.Bar(Gold,U(.523f),U(.596f),.409f,.462f,12);
            lamp.Bar(0x1454754,U(.596f),U(.77f),.572f,.167f,12);
            lamp.Bar(Brass,U(-.61f),U(-.55f),.3f,.413f,12);
            lamp.Rim(SunGold,U(.817f),.16f,.029f,12);
            lamp.Point(Scorch,U(-.84f),.112f,.284f,.112f);
            Sparks(b[5],33,.34f,1.59f,2.02f,Rose);
            Oval(b[6],Rose,1.67f,1.75f,72);
        }

        // 19. A three-dimensional, rotating solar armillary. The seven hanging
        // stars repeat the keeper's crown colours and stay legible from behind.
        public static void Sun(Carving[] b)
        {
            Closed(b[0],14,192);
            for(int i=0;i<56;i++){
                float a=i*360f/56;
                InkLine(b[0],CoalRed,P(a,.76f),P(a,13.618f),i%2==0?.087f:.049f);
                for(int j=0;j<3;j++)
                    Diamond(b[0],j==0?Scorch:Hot,a+3.21f,4.02f+j*4.3f,.52f,.102f);
                Diamond(b[1],Cream,a,13.51f,.35f,.19f);
            }
            for(int j=1;j<=6;j++)Oval(b[0],j==6?Scorch:Hot,2*j-.059f,2*j,120,0,360,.006f);
            Oval(b[1],Cream,13.808f,14,144);
            Oval(b[1],SunGold,13.05f,13.115f,144);
            var sun=b[2];
            sun.Gem(Dawn,Vector3.zero,1.086f,1.08f,1.086f,default,24);
            sun.Rim(SunGold,Vector3.zero,1.346f,.054f,48);
            sun.Rim(Cream,Vector3.zero,1.522f,.023f,48);
            int[] seven={Spirit,Light,Aqua,Flame,Plum,Violet,Cream};
            for(int j=0;j<28;j++)
            {
                float a=j*360f/28;
                Vector3 d=V(Mathf.Sin(a*Mathf.Deg2Rad),Mathf.Cos(a*Mathf.Deg2Rad),0);
                float h=j%4==0?.668f:j%2==0?.397f:.251f;
                sun.Point(SunGold,d*(1.428f+h),j%4==0?.146f:.071f,h,.137f,V(0,0,-a));
                sun.Point(Cream,d*1.129f,.057f,.181f,.094f,V(0,0,-a));
                if(j%4==0)
                {
                    sun.Point(seven[j/4],d*1.533f,.117f,.185f,.17f,V(0,0,-a));
                    LightStar(b[3],P(a,2.01f),.3f,seven[j/4]);
                }
                float height=j%4==0?2.46f:j%2==0?1.69f:1.21f;
                Plume(b[4],a,17,.72f,10.84f,height,.314f,j%2==0?Scorch:SunGold,Cream);
                b[4].Point(Cream,P(a,5.19f,.133f),.065f,3.97f,.057f,V(88,a,0));
                b[4].Point(Scorch,P(a,11.69f,.34f),.075f,1.343f,.061f,V(72,a,0));
                Plume(b[6],a,11,12.5f,13.68f,.623f,.212f,SunGold,Cream,7);
            }
            for(int i=0;i<7;i++){
                float a=i*360f/7;
                Plume(b[3],a,47,2.09f,1.85f,.67f,.098f,Scorch,Cream);
                Plume(b[3],a,-39,2.31f,2.09f,-.63f,.061f,Light,White);
            }
            Sparks(b[5],93,1.24f,12.72f,4.06f,Dawn);
            Oval(b[6],Cream,13.88f,14,168);Oval(b[6],SunGold,13.08f,13.27f,168);
        }
    }
}
