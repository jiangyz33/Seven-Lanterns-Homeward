using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal static partial class LanternSculpt
{
    sealed partial class Chisel
    {
        // A closed, pleated volume. The lining is offset from the face
        // and sewn to the cut edges so grazing angles still catch a rim.
        public void Brocade(int design,int panels,int cols,int rows,int face,int lining,int edge,
            Func<float,float,V> surface,Func<float,float,V> offset)
        {
            int width=panels*cols;
            int[,] outer=new int[width+1,rows+1],inner=new int[width+1,rows+1];
            for(int p=0;p<panels;p++)
            {
                int[] rim=new int[rows+1];
                for(int i=0;i<=cols;i++)for(int j=0;j<=rows;j++)
                {
                    int k=i+p*cols;
                    float u=k/(float)width,v=j/(float)rows;
                    V at=surface(u,v);
                    if(i==0&&p>0)rim[j]=outer[k,j];
                    outer[k,j]=Put(face,at,Silk(design,i/(float)cols,v));
                    if(p==0||i>0)inner[k,j]=Put(lining,at-offset(u,v));
                    if(j==0||i==0)continue;
                    Quad(face,outer[k-1,j-1],outer[k,j-1],outer[k,j],outer[k-1,j]);
                    Quad(lining,inner[k-1,j],inner[k,j],inner[k,j-1],inner[k-1,j-1]);
                }
                if(p>0)for(int j=0;j<=rows;j++)
                {
                    int a=rim[j],b=outer[p*cols,j];
                    normals[a]=normals[b]=normals[a]+normals[b];
                }
            }
            void Stitch(int i,int j,int a,int b)
            {
                Quad(edge,Put(edge,pos[outer[a,b]]),Put(edge,pos[outer[i,j]]),
                    Put(edge,pos[inner[i,j]]),Put(edge,pos[inner[a,b]]));
            }
            for(int i=0;i<width;i++){Stitch(i,0,i+1,0);Stitch(i+1,rows,i,rows);}
            for(int j=0;j<rows;j++){Stitch(width,j,width,j+1);Stitch(0,j+1,0,j);}
        }
    }

    static void Coat(Chisel g,bool final)
    {
        g.Clear();
        int design=final?3:2;int color=final?Scarlet:Violet;
        int dark=final?Bark:Dusk;
        float Dir(float u,float t)
        {
            float low=.216f+t*(final?.244f:.437f);
            return low+(2*PI-2*low)*u+.177f*t*t;
        }
        V Fold(float u,float v)
        {
            float t=1-v,a=Dir(u,t);
            float ripples=.77f*Sin(11*a-1.94f*t)+.23f*Sin(22*a-t);
            float r=(final?.455f:.409f)+(final?.366f:.509f)*t+(.025f+.046f*t)*ripples+.071f*Bulge(t);
            float z=Cos(a),hem=(final?1.164f:1.119f)*(.879f-.151f*z+.03f*Sin(8*a));
            return P(Sin(a)*r,-t*hem,z*r*.915f-.322f*t*t);
        }
        V Layer(float u,float v)=>Rad(Dir(u,1-v)*Rad2Deg,.036f);
        g.Brocade(design,4,16,10,color,dark,Gold,Fold,Layer);
        g.Sweep(Gold,5,64,t=>Fold(t,0),t=>.014f,Y);
        g.Sweep(final?Copper:Lilac,5,64,t=>Fold(t,.061f),t=>.009f,Y);
        for(int i=0;i<2;i++)
        {
            float s=i==0?-1:1;
            V A(float x,float y,float z)=>P(s*x,y,z);
            g.Sweep(Gold,6,10,t=>Fold(i,t),t=>.014f);
            for(int j=0;j<(final?4:3);j++)
            {
                V a=A(.149f+.096f*j,0,.272f-.146f*j);
                V b=A(.658f+.229f*j,-.38f,.286f-.233f*j);
                V end=final?A(.273f+.252f*j,-1.066f+.088f*j,.095f-.256f*j):
                    A(.431f+.527f*j,-1.051f+.19f*j,-.193f-.452f*j);
                g.Vane(j==1?Gold:color,a,b,end,final?.114f:.158f,.046f,Z,j%2==0?design:-1,
                    12,8,j==1?Champ:dark,.232f*s,.114f,48*s);
                if(!final||j%2==0)
                {
                    g.Arch(Gold,a+Z*.051f,b+Z*.063f,end,.015f,.006f,5,9);
                    g.Leaf(Champ,Gold,end+Y*.031f,end-Y*.131f,.046f,.034f,Z,0,5);
                }
            }
        }
        Drapery(g,0,final);
    }
    static void Mask(Chisel g,bool final)
    {
        int hair=final?0x281829:0x211630,shadow=final?Bark:Dusk;
        int glaze=final?Sun:0x1fb96de;
        g.Clear();
        float w=final?.263f:.336f,h=final?.318f:.43f;
        V pivot=final?P(0,-.032f,.122f):P(0,.076f,.145f);
        g.Egg(hair,final?P(0,.047f,-.043f):P(0,.164f,-.091f),
            final?P(.358f,.408f,.374f):P(.444f,.527f,.437f),20,11);
        // Sockets are part of the porcelain profile so the brow catches a
        // separate highlight from the cheekbones and the bridge of the nose.
        V Porcelain(float t,float a)
        {
            float yy=Sin(PI*(t-.5f));
            float ring=Cos(PI*(t-.5f));
            float x=w*Sin(a)*ring*(.963f+.159f*yy);
            float nose=Exp(-x*x*354)*Exp(-(yy+.229f)*(yy+.229f)*13)*.069f;
            float eye=Exp(-Pow(Abs(x)-w*.462f,2)*107)*Exp(-yy*yy*33)*.025f;
            float z=Cos(a)*ring*(final?.23f:.268f)+Max(0,Cos(a))*(nose-eye);
            return pivot+P(x,h*yy,z);
        }
        g.Rise(final?Cream:Snow,32,18,(j,a)=>Porcelain(j/18f,a),
            (j,a)=>Mix(final?Shell:0xb6bad3,final?Cream:Snow,.397f+.36f*Cos(a)+j*.017f));
        V lip=pivot+P(0,-.499f*h,final?.214f:.247f);
        g.Vane(final?Bronze:Rust,lip-X*.067f,lip-Y*.009f+Z*.008f,lip+X*.067f,.017f,.015f,Z,-1,6,6,Scarlet);
        V jewel=pivot+P(0,.127f,final?.212f:.254f);
        if(!final)
        {
            g.Leaf(Gold,Champ,jewel-Y*.083f,jewel+Y*.124f,.061f,.031f,Z,.066f,9,8);
            g.Leaf(glaze,Pearl,jewel-Y*.052f+Z*.048f,jewel+Y*.082f+Z*.048f,.031f,.021f,Z,.031f,8,8);
        }
        for(int i=-1;i<=1;i+=2)
        {
            float s=i;
            V A(float x,float y,float z)=>P(x*s,y,z);
            V a=pivot+A(w*.157f,-.021f,final?.225f:.267f);
            V b=pivot+A(w*.456f,-.021f,final?.221f:.248f);
            V c=pivot+A(w*.93f,.089f,final?.132f:.148f);
            g.Vane(hair,a,b+Y*.031f,c,.052f,.043f,Z,-1,10,8,Coal);
            g.Vane(glaze,a+Z*.03f,L(a,c,.483f)+Z*.137f,L(c,b,.137f)+Z*.032f,.018f,.014f,Z);
            g.Arch(final?Copper:Violet,a+Y*.064f,b+Y*.151f+Z*.025f,c+Y*.048f,.018f,.004f,6,8);
            g.Arch(final?Copper:Scarlet,b-Y*.065f,c-Y*.083f+Z*.052f,c,.009f,.003f);
            if(!final)g.Bead(glaze,b+A(w*.211f,-.074f,-.001f),.017f,6);
            // The two longer locks frame the jaw. Shorter overlapping ones
            // follow the nape instead of forming a single spherical hair cap.
            for(int j=0;j<5;j++)
            {
                float u=j*.25f;
                V from=A(w*.494f,.371f,.132f-.502f*u);
                var ctrl=A(w*1.892f,.278f,.221f-.829f*u);
                var to=A(w*(1.091f-.548f*u),-.383f-.146f*u,.194f-.734f*u);
                g.Vane(hair,from,ctrl,to,w*.355f,.064f,A(1,0,.32f),-1,10,8,j%2==1?shadow:final?Rust:Violet,.044f*s);
            }
            if(final)continue;
            V bun=A(.344f,.416f,-.168f);
            g.Egg(Violet,bun,P(.211f,.282f,.224f),14,8,P(0,0,-26*s));
            g.Hoop(Gold,bun+Z*.058f,P(.21f*s,.32f,1),.182f,.018f,20,6,1.196f);
            var stem=A(.491f,.539f,.012f);
            g.Rod(Gold,A(.096f,.374f,-.148f),A(.659f,.67f,-.082f),.022f);
            g.Leaf(glaze,Pearl,A(.592f,.609f,-.108f),A(.747f,.751f,-.069f),.062f,.06f,Z);
            Blossom(g,stem,.118f,glaze);
            g.Cord(Gold,.011f,5,stem,A(.553f,.312f,.046f),A(.526f,.156f,.081f));
            g.Bead(Champ,A(.526f,.156f,.081f),.035f,7);
            g.Leaf(glaze,Blush,A(.526f,.136f,.081f),A(.552f,-.047f,.093f),.036f,.034f,Z);
        }
    }

    static void Blossom(Chisel g,V at,float radius,int col)
    {
        for(int j=0;j<5;j++)
        {
            V end=at+Clock(j*72,radius);
            g.Vane(0x91466a,at,L(at,end,.614f)+Z*(radius*.387f),end,radius*.328f,radius*.196f,Z,
                -1,6,6,0xffd2cd);
        }
        g.Bead(col,at+Z*(radius*.261f),radius*.244f,7);
    }

    static void Jacket(Chisel g,bool final)
    {
        g.Clear();
        V[] profile=final?
            new[]{P(.462f,-.486f,.41f),P(.433f,-.219f,.362f),P(.383f,-.066f,.301f),
                P(.477f,.187f,.369f),P(.548f,.382f,.374f),P(.329f,.515f,.271f),P(.196f,.556f,.201f)}:
            new[]{P(.453f,-.366f,.341f),P(.349f,-.216f,.281f),P(.274f,-.067f,.253f),
                P(.405f,.203f,.329f),P(.469f,.38f,.329f),P(.333f,.471f,.246f),P(.172f,.528f,.191f)};
        int color=final?Scarlet:Violet;
        g.SilkTurn(color,final?3:2,2,16,14,(t,a)=>{
            V p=Through(t,profile);
            float f=1+.023f*Sin(9*a+t);
            return P(p.x*Sin(a)*f,p.y,p.z*Cos(a)*f);
        },null,true,true);
        g.Turn(final?Bark:Dusk,O,24,O,P(0,-.226f),P(final?.462f:.393f,-.225f,final?.405f:.318f),
            P(final?.443f:.356f,-.101f,final?.369f:.299f),P(0,-.099f));
        for(int j=0;j<2;j++)
            g.Hoop(j==0?Copper:Gold,Y*(-.225f+j*.107f),Y,final?.453f:.371f,.018f,28,6,.868f);
        g.Egg(final?Bark:Violet,Y*.488f,P(.336f,.121f,.281f),18,7);
        g.Hoop(Gold,Y*.547f,Y,.297f,.018f,24,6,.887f);
        for(int j=-1;j<=1;j+=2)
        {
            float s=j;
            V A(float x,float y,float z)=>P(s*x,y,z);
            V hip=A(.179f,-.266f,0),foot=A(final?.278f:.232f,final?-1.431f:-1.234f,.105f);
            V knee=A(.236f,-.699f,.066f);
            g.Sweep(final?Ink:Steel,12,10,t=>Mid(hip,knee,foot,t),
                t=>(.161f-.053f*t)*(1-.157f*Exp(-Pow((t-.513f)*12,2))));
            V toe=foot+Z*.179f;
            g.Egg(final?Bark:Dusk,foot,P(.139f,.166f,.246f),12,7,P(-12,0));
            g.Leaf(color,Champ,foot+Y*.093f,toe+Z*.126f+Y*.045f,.113f,.082f,Y,.061f);
            g.Hoop(Gold,foot+Y*.172f,Y,.114f,.018f,14,5);
            V a=A(.174f,.473f,.161f),b=A(.509f,.419f,.252f),c=A(.147f,-.114f,.343f);
            g.Vane(final?Scarlet:Violet,a,b,c,.089f,.096f,Z,-1,10,8,final?Rust:Lilac);
            g.Arch(Gold,a+Z*.066f,b+Z*.129f,c+Z*.026f,.021f,.013f);
        }
    }

    static void Grip(Chisel g,V palm,V axis,float w,int color)
    {
        V dir=axis.normalized,side=Axis(dir,Z);
        g.Egg(color,palm,new V(.81f,1,.88f)*w,10,6,Quaternion.FromToRotation(Y,dir).eulerAngles);
        for(int k=0;k<4;k++)
        {
            V p=palm+dir*((k-1.5f)*w*.422f)+Z*w*.461f;
            g.Arch(color,p-side*w*.464f,p+Z*w*.83f,p+side*w*.556f+Z*w*.123f,
                w*.246f,w*.167f,6,4);
        }
        g.Egg(color,palm+side*w*.615f+Z*w*.486f,new V(.334f,.623f,.402f)*w,8,5,
            Quaternion.FromToRotation(Y,dir+side*.416f).eulerAngles);
    }
    // Faceted bevels on the edges with a fuller and a luminous cutting line.
    static void Sabre(Chisel g,V guard,V tip,float wide,int light,float curve=0)
    {
        V forward=(tip-guard).normalized;
        V edge=Axis(forward,Z);
        V face=V.Cross(edge,forward).normalized;
        V Line(float t)=>L(guard,tip,t)+edge*(curve*Bulge(t));
        float W(float t)=>wide*(1+.103f*Sin(t*4*PI))*Pow(1-t,.348f);
        g.Rise(Silver,8,16,(j,a)=>{
            float t=j/16f;
            float h=Cos(a),w=Sin(a);
            return Line(t)+edge*(W(t)*w)+face*(wide*.39f*Pow(1-t,.32f)*h);
        },(j,a)=>Abs(Sin(a))>.94f?Snow:Abs(Sin(a))>.6f?Silver:Steel,null,false,true);
        g.Sweep(light,5,13,t=>Line(t)+edge*W(t),t=>wide*.119f*(1-t),Z);
        g.Vane(Gold,Line(.014f)+face*(wide*.32f),Line(.208f)+face*(wide*.56f),
            Line(.461f)+face*(wide*.29f),wide*.255f,wide*.097f,face,-1,8,6,Champ);
        g.Coin(Copper,guard,forward,wide*1.8f,wide*.356f,12);
        g.Hoop(Gold,guard+forward*wide*.34f,forward,wide*1.65f,wide*.178f,16,5);
    }
}
