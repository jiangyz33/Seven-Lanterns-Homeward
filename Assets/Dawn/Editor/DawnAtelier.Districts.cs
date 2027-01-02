using UnityEngine;

internal static partial class DawnAtelier
{
    static void Harbour(Room d)
    {
        d.Medallion(P(0,.022f,1.466f),.698f,2,true,0,0xc7a885);
        d.Bell(P(0,1.876f,6.17f),1.23f);
        d.Show(Basin,P(0,.318f,6.17f),.547f,29);
        d.Show(Katana,P(6.707f,1.379f,10.786f),1.743f,0,-1,90);
        d.Show(Katana,P(6.707f,1.124f,10.786f),1.625f,0,-1,90);
        d.Plaque(P(0,3.33f,3.674f),2.651f,.693f,0);
        d.Plaque(P(-1.37f,.02f,2.49f)+Quaternion.Euler(0,-19,0)*P(0,.736f,-.627f),1.32f,.368f,2,-19);
        d.Plaque(P(-3,.778f,2.966f),1.476f,.333f,3);
        d.Lintel(P(6.7f,.833f,10.84f),1.944f,.111f,2,0,0xe1b575);
        d.Cuff(P(0,.246f,6.17f),.954f,1.067f,.176f,2,0xeac595);
        for(int j=-1;j<=1;j++)
            d.Lintel(P(j*3.098f,4.111f,2.407f),3.096f,.371f,j==0?0:1,0,0xcdb795);
        for(int s=-1;s<=1;s+=2)
        {
            for(int j=0;j<6;j++)d.Edging(P(s*1.378f,.022f,-.149f+j*2.093f),2.093f,.228f,1,0xe2ac90);
            for(int i=0;i<5;i++)d.Cuff(P(s*4.38f,.286f,2.64f+i*2.31f),.2f,.2f,.19f,2,0xc7a674,16);
        }
        for(int s=-1;s<=1;s+=2)
        {
            d.Scroll(0,P(s*4.38f,3.965f,2.113f),3.36f,0,s>0);
            d.Scroll(0,P(s*4.38f,4.05f,12.24f),3.19f,180,s<0);
            d.Scroll(1,P(s*1.944f,4.21f,16.402f),2.85f,0,s>0);
            d.Show(Chandelier,P(s*2.43f,3.992f,4.95f),1.116f,18*s);
            d.Crown(1,P(s*5.1f,3.83f,19.51f),3.11f,10);
            d.Crown(0,P(s*12.55f,4.53f,17.92f),4.36f);
            d.Crown(2,P(s*16.78f,4.94f,1.56f),4.8f);
            d.Crown(3,P(s*17.38f,5.44f,10.17f),5.6f);
            for(int k=0;k<7;k++)d.Crown(k%3==0?1:0,P(s*(1.1f+k*2.17f),1.25f+.23f*(k%3),19.07f),1.54f,4);
            for(int k=0;k<3;k++)d.Show(Fern,P(s*(1.82f+k*2.1f),.36f,18.17f),.776f,53*k,k);
            // Inside the railing, a small, occupied tea alcove, away from
            // the long table and the entrance to the lesson.
            d.Show(Screen,P(s*4.098f,.162f,7.24f),1.98f,-s*90f);
        }
        d.Show(Table,P(3.391f,.004f,7.101f),.629f,90);
        d.Show(Vase,P(3.415f,.634f,7.281f),.405f,22);
        d.Crown(2,P(3.415f,.99f,7.281f),.353f,4);
        d.Show(Stool,P(3.36f,.005f,5.943f),.414f,0);
        d.Show(Stool,P(3.36f,.005f,8.291f),.414f,22);
        d.Show(Screen,P(-3.26f,.004f,11.52f),1.826f,-14);
    }
    static void Wood(Room d)
    {
        d.Plaque(P(0,3.838f,64.452f),2.662f,.609f,0);
        d.Medallion(P(15.67f,.963f,95.88f),.487f,0,true,16);
        d.Cuff(P(14,.037f,124.22f),1.263f,1.113f,.227f,0,0xffe6ab);
        for(int j=-1;j<=1;j++)
        {
            d.Lintel(P(j*2.3f,4.305f,64.073f),2.303f,.239f,0,0,0xd2cba8);
            d.Lintel(P(14+j*2.172f,4.747f,101.609f),2.174f,.246f,0,0,0xd9c49b);
        }
        for(int s=-1;s<=1;s+=2)
        {
            d.Scroll(1,P(s*2.68f,3.924f,64.329f),2.837f,0,s>0);
            d.Scroll(1,P(14+s*2.44f,4.372f,101.89f),3.12f,0,s>0);
            for(int j=0;j<6;j++)
            {
                float z=59.59f+j*1.43f;
                d.Crown(j==4?1:0,P(s*5.421f,.88f,z),1.248f,4);
                d.Show(Fern,P(s*(4.396f+.18f*(j%3)),.01f,z),.6f+.12f*(j%2),117*j,j);
            }
            d.Spray(1,P(3.04f*s,4.15f,64.51f),s>0?163:17,1.53f,.6f,.56f);
            for(int j=0;j<7;j++)
            {
                float z=74+j*7;
                d.Crown(j%3==2?1:0,P(s*(j<3?19:24),4.89f+.89f*(j%2),z),5.28f,7);
            }
            d.Crown(1,P(14+s*7.75f,5.48f,97.3f),4.92f,9);
            for(int k=0;k<5;k++)
            {
                var place=P(14+s*11.7f,1.22f+.31f*(k%2),104.7f+k*4.7f);
                d.Crown(k%3==1?1:0,place,2.194f,6);
                if(k%2==0)d.Show(Fern,place+P(-s*.71f,-1.17f),.87f,67*k,k);
            }
        }
        for(int j=0;j<=8;j++){
            var at=P(.44f+j*3.48f,4.94f+.2f*(j%3),127.61f);
            d.Crown(j%3==0?1:0,at,4.69f,9);
            d.Crown(j%3==1?1:0,at+Up*4.32f,5.372f,6);
        }
    }
    static void Road(Room d,int n)
    {
        d.Plaque(P(0,n==7?4.55f:4.393f,n==7?6.089f:6.149f),2.776f,.753f,n==2?3:n==3||n==6?2:n==4||n==7?1:0);
        d.Medallion(P(-3.5f,.995f,69),.522f,2,true,-22);
        if(n==2)
        {
            d.Show(Cliff,P(20.7f,-4.62f,32.54f),15.66f,269);
            d.Show(Canyon,P(-24.6f,-5.72f,24.75f),17.8f,87);
            d.Show(Cliff,P(-15.4f,-7.43f,119.87f),21.64f,3);
            d.Show(Canyon,P(24.061f,-5.37f,114.89f),16.8f,-37);
        }
        if(n==3)
        {
            d.Medallion(P(-19.67f,2.704f,46.878f),.629f,3);
            d.Show(Conch,P(-3.151f,.025f,68.143f),.182f,-29);
            d.Cuff(P(0,11.793f,108),3.307f,2.871f,3.631f,3);
        }
        if(n==4)
        {
            // The motif on the furnace is echoed on the valves below.
            d.Medallion(P(0,2.746f,106.444f),2.554f,6,false);
            d.Cuff(P(0,9.64f,113),4.037f,4.04f,.436f,2,0xf3c286,36);
        }
        if(n==5)d.Moon(P(0,10.22f,114.942f),8.873f,0xffd7c7);
        if(n==6)d.Moon(P(0,9,107.947f),2.293f,0xbcdbff);
        if(n==7)
        {
            d.Moon(P(0,10,117.916f),10.865f,0xffbb63);
            d.Sail(P(-6,-2.986f,112),3.94f,false);
            d.Sail(P(14,-2.629f,111),2.44f,true);
            for(int s=-1;s<=1;s+=2)
            {
                d.Sail(P(19*s,-2.878f,33),2.59f,s<0);
                d.Sail(P(21*s,-2.981f,74),3.619f,s>0);
            }
        }
        int design=n==2?1:n==3?3:n==4?2:n==5?0:n==6?3:2;
        for(int j=-1;j<=1;j++)
        {
            float w=n==7?3.758f:4.354f;
            d.Lintel(P(j*w,n==7?5.874f:5.436f,n==7?6.361f:6.411f),w+.002f,.407f,design,0,0xc0bbac);
            d.Lintel(P(j*2.896f,6.206f,75.571f),2.903f,.405f,design,0,0xbbaf9c);
            d.Lintel(P(j*2.896f,5.826f,62.571f),2.903f,.397f,design,0,0xc2b9a1);
        }
        if(n==5)for(int s=-1;s<=1;s+=2)
        {
            d.Lintel(P(4.98f*s,3.94f,5.339f),5.382f,.224f,1,0,0xb79ec9);
            d.Lintel(P(4.98f*s,.37f,5.339f),5.382f,.357f,0,0,0xb79ec9);
        }
        for(int s=-1;s<=1;s+=2)
        {
            if(n==4||n==6)
            {
                for(int j=0;j<(n==4?9:11);j++)
                {
                    if(n==4 && j==4 && s<0)continue;
                    float x=n==4?(j<6?11.49f:14.491f):(j<8?10.979f:14.121f)+((j==4||j==5)?3.369f:0);
                    var at=P(s*x,0,j*(n==4?12.51f:10.37f));
                    float r=n==4?.423f:.615f;
                    d.Cuff(at+Up*.39f,r,r*.992f,.746f,n==4?2:3,0xdeced1,16);
                    d.Cuff(at+Up*4.236f,r*.982f,r*.973f,.74f,n==4?2:3,0xdfd9ff,16);
                }
            }
            if(n==5)d.Scroll(5,P(2.945f*s,4.103f,5.233f),3.251f,0,s>0);
            else if(n==7)d.Scroll(7,P(3.67f*s,5.493f,6.191f),4.443f,0,s>0);
            else d.Scroll(n,P(5.45f*s,5.297f,6.243f),4.159f,0,s>0);
            d.Scroll(n,P(3.47f*s,6.156f,75.435f),4.527f,0,s>0);
            if(n==2){
                d.Scroll(n,P(3.47f*s,5.716f,62.421f),2.99f,0,s>0);
            }
            if(n==3){
                d.Show(Whale,P(s*5.52f,.002f,9.68f),1.431f,43*s+92);
                d.Show(Ray,P(s*6.81f,2.669f,15),1.289f,s*39+78);
                d.Crown(0,P(s*10.64f,.52f,16.9f),1.41f,5,.83f);
            }
            if(n==5){
                d.Show(Screen,P(5.84f*s,.005f,7.692f),2.056f,15*s);
                d.Show(Screen,P(7.677f*s,.006f,7.992f),2.046f,10*s);
                d.Show(Chandelier,P(2.364f*s,5.23f,6.83f),1.17f,12*s);
                for(int k=0;k<4;k++)d.Crown(2,P(11.51f*s,4.98f,k*7.443f),2.9f,6);
                d.Show(Table,P(7.09f*s,.009f,71.6f),.847f,0);
                d.Show(Stool,P(7.08f*s,.005f,70.06f),.536f,0);
                d.Show(Vase,P(7.09f*s,.858f,71.6f),.563f,32);
                d.Crown(2,P(7.09f*s,1.376f,71.6f),.63f,4);
            }
            if(n==7){
                d.Show(Chandelier,P(2.105f*s,5.671f,6.746f),1.23f,-12*s);
                d.Show(Screen,P(7.005f*s,.026f,1.37f),1.894f,90);
            }
        }
    }
    // These meshes live under the corresponding pocket room, sharing
    // its activation and never modifying any clue, switch or interaction.
    static void Secrets(Room d,int n)
    {
        int row=n==4?1:n==2||n==7?3:n==5?0:2;
        d.Plaque(P(0,2.92f,-1.563f),2.509f,.749f,row,180);
        d.Plaque(P(-2.5f,2.2f,-.516f),1.906f,.658f,row);
        d.Plaque(P(2.55f,2.2f,-.516f),1.936f,.668f,row);
        if(n==2)
        {
            d.Medallion(P(0,.018f,6.771f),1.198f,4,true,0,0xd0b69e);
            for(int j=0;j<3;j++)
            for(int k=-2;k<=2;k++)
            {
                Vector3 p=j==1?P(0,0,16):P(j==0?-8:8,0,4);
                float height=3+j*2-Mathf.Abs(k)*.51f;
                d.Cuff(p+P(.494f*k,height-1.047f),.235f,.235f,.688f,2,0xffeac1,16);
            }
        }
        if(n==3)
        {
            d.Medallion(P(0,.019f,7.203f),1.571f,5,true,0,0x9abdc2);
            for(int k=0;k<4;k++)
            {
                float x=(k-1.5f)*2.48f;
                d.Medallion(P(x,1.07f,3.056f),.151f,5,false);
                d.Plaque(P(x,1.97f,3.091f),1.804f,.624f,row);
            }
            for(int s=-1;s<=1;s+=2)
                d.Show(Conch,P(5.02f*s,.018f,10.586f),.355f,22*s+48);
        }
        if(n==4)
        {
            for(int k=0;k<4;k++)
            {
                var p=P(k<2?-4.9f:4.9f,0,k==0||k==3?5.55f:14.45f);
                d.Cuff(p+Up*.916f,1.131f,1.32f,.232f,2,0xffcb87,24);
                d.Cuff(p+Up*4.49f,1.162f,1.114f,.74f,2,0xffdaae,24);
                d.Medallion(p+P(0,.551f,-1.332f),.406f,6,false);
                d.Medallion(p+P(0,5.591f,-1.064f),.611f,6,false);
                d.Plaque(p+P(0,2.46f,-1.364f),1.337f,.6f,row);
            }
            d.Medallion(P(0,.018f,7.24f),1.43f,6,true,0,0xd9ae98);
        }
        if(n==5)
        {
            d.Moon(P(0,3.42f,15.883f),3.188f,0xffddd9);
            for(int s=-1;s<=1;s+=2)
            {
                d.Scroll(5,P(4.662f*s,6.614f,15.869f),5.44f,0,s>0);
                d.Show(Screen,P(6.935f*s,.002f,15.469f),2.784f,11*s);
                d.Show(Chandelier,P(3.891f*s,6.881f,8.264f),1.434f,0);
                for(int j=0;j<4;j++)
                {
                    var a=P(s*4.72f,.831f,2.83f+j*3.36f);
                    d.Lintel(a+P(0,0,-1.333f),2.668f,.205f,0,0,0xebd0af);
                    d.Lintel(a+P(-s*1.35f,0,0),2.635f,.208f,0,90*s,0xebd0af);
                    d.Cuff(a+Up*.132f,.748f,.801f,.101f,1,0xffe7da);
                }
            }
        }
        if(n==6)
        {
            d.Medallion(P(0,5.37f,14.052f),5.036f,7,false,0,0xaeaee6);
            for(int i=-1;i<=1;i++)
            {
                d.Medallion(P(i*7,1.5f,3.486f),.19f,7,false);
                d.Plaque(P(i*7,2.396f,3.56f),2.984f,i<1?.62f:.699f,2);
            }
        }
        if(n==7)
        {
            d.Lintel(P(0,11.73f,16.747f),9.348f,.146f,3);
            d.Lintel(P(0,3.31f,16.747f),9.348f,.146f,3);
            for(int s=-1;s<=1;s+=2)
            {
                d.Scroll(7,P(7.72f*s,5.731f,16.166f),4.569f,0,s>0);
                for(int k=0;k<5;k++)
                {
                    d.Edging(P(s*5.399f,.017f,6+k*2),2,.262f,3,0xf2d3a9);
                    d.Cuff(P(7.72f*s,1,k*3.471f-1),.175f,.175f,.534f,3,0xe4bb8d,12);
                }
            }
        }
    }
    static void Offshore(Room d,int night)
    {
        for(int j=0;j<6 && night==0;j++){
            var q=Quaternion.Euler(0,60*j,0);
            d.Crown(3,q*P(0,4.535f,19),4.96f,9);
            var t=Quaternion.Euler(0,60*j+30,0);
            for(int s=-1;s<=1;s+=2)d.Lintel(t*P(2.286f*s,6.198f,15.643f),4.579f,.521f,1,60*j+30,0xc99c88);
            for(int s=-1;s<=1;s+=2)d.Scroll(0,t*P(4.12f*s,5.436f,15.443f),3.684f,60*j+30,s>0);
        }
        if(night==1)for(int j=0;j<3;j++)
        {
            float a=17+360*j*4/11f;
            var q=Quaternion.Euler(0,a,0);
            d.Show(Whale,q*P(0,8.224f,22),2.72f,90+a);
            d.Show(Ray,q*P(6.36f,6.155f,20.31f),1.782f,114+a);
        }
        if(night==2)for(int j=0;j<4;j++)
        {
            var q=Quaternion.Euler(0,90*j,0);
            for(int s=-1;s<=1;s+=2)d.Scroll(7,q*P(4.46f*s,7.598f,21),5.272f,90*j,s>0);
        }
    }
}
