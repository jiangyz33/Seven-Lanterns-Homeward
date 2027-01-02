using System.Collections.Generic;
using UnityEngine;

public static partial class Places
{
    // A single stereo-safe mesh for the source, ribbons and plunge pool.
    // Keep the gorge trail behind the veil clear at player height.
    static void Falls(Transform root,float[] width,float[] depth)
    {
        var stream=new Cliffwork();
        var uv=new List<Vector2>();
        int Point(Vector3 p,float x,float y,float id,float layer,float opacity)
        {
            uv.Add(new Vector2(x,y));
            return stream.Point(p,new Color(id,layer,.5f,opacity));
        }
        Vector3 pond=P(2,0,52.73f);
        int core=Point(Bank(pond)+Up*.124f,0,0,0,0,1);
        for(int j=1;j<=7;j++)
        {
            float ring=j/7f;
            for(int i=0;i<=57;i++)
            {
                float a=i*2*Mathf.PI/57;
                float x=ring*Mathf.Cos(a),z=ring*Mathf.Sin(a);
                float girth=.97f+.08f*Mathf.Sin(5*a)+.035f*Mathf.Sin(13*a);
                var p=Bank(pond+P(6.32f*x,0,3.025f*z)*girth);
                int n=Point(p+Up*.137f,x,z,0,0,1);
                if(i==0)continue;
                if(j==1)stream.Face(core,n,n-1);
                else stream.Quad(n-59,n-58,n,n-1);
            }
        }
        void Veil(float x,float z,float h,float w,float rush,float sweep,float id,float tier,float opacity,int count)
        {
            const int slices=26;
            for(int j=0;j<=slices;j++)
            {
                float u=j/(float)slices;
                for(int k=0;k<=count;k++)
                {
                    float s=k/(float)count,v=2*s-1;
                    float swell=1+(.071f+.33f*u)*u+.043f*Mathf.Sin(id*7+u*9);
                    float edge=x+w*.5f*v*swell;
                    float y=h-(h-1.26f)*u*u;
                    float wave=Mathf.Sin(x*3.41f+id*4.72f+u*5.13f);
                    float front=z+(1-u)*rush+.172f*wave;
                    float local=edge+sweep*u+.21f*Mathf.Cos(id*8+u*3.14f);
                    front+=Mathf.Cos(s*9.7f+u*7.4f)*.135f+v*v*.237f;
                    float y0=y+Mathf.Cos(local*3.41f)*.103f*(1-u);
                    int at=Point(P(local,y0,front),s,u,id,tier,opacity);
                    if(k>0 && j>0)stream.Quad(at-count-2,at-count-1,at,at-1);
                }
            }
        }
        // Broad sweeps behind a staggered lace edge. The rock lip breaks
        // the uniform top edge and allows skylight into the grotto.
        Veil(2.045f,53.21f,18.84f,7.99f,3.72f,-.16f,.04f,.21f,.91f,27);
        Veil(-.12f,52.85f,18.63f,4.29f,3.47f,.067f,.37f,.54f,.87f,12);
        Veil(4.33f,52.33f,19.4f,3.42f,3.69f,.21f,.77f,.49f,.76f,12);
        for(int i=0;i<width.Length;i++)
        {
            float x=-2.06f+i*.237f;
            float s=depth[i]-54.12f;
            float v=width[i];
            float head=18.37f+Mathf.Cos(i*1.57f)*.671f;
            if(i%4==0 || i%7==0)continue;
            Veil(x,52.92f-s*.873f,head,(.434f+.19f*(i%4))*v,3.52f+s,.49f*Mathf.Sin(i*.72f),i*.0284f,.87f,.73f,2);
        }
        Veil(-2.42f,51.62f,12.25f,1.523f,2.4f,1.13f,.32f,.41f,.83f,6);
        Veil(6.326f,51.19f,8.61f,1.184f,2.46f,-.608f,.91f,.47f,.786f,5);
        var water=new Mesh();
        water.SetVertices(stream.p);water.SetUVs(0,uv);water.SetColors(stream.c);water.SetTriangles(stream.ix,0);
        BasinMesh(root,"飞珠溅玉",water,cataract);

        var original=seed;
        seed=new System.Random(46103);
        var rock=new Cliffwork();
        var grass=new Batch(root,"飞瀑 · 苔叶");
        void Fronds(Vector3 center,float span,int kind=0)
        {
            for(int i=0;i<3;i++){
                var edge=center+Turn(77*i+23)*span*.4f;
                DawnAtelier.Leaf(grass.root,edge,span*(.54f+.19f*i),kind,true);
            }
        }
        for(int side=-1;side<=1;side+=2)
        {
            float brink=side<0?11.71f:8.15f;
            var ledge=P(2+side*5.31f,brink-4.46f,53.99f);
            Needle(rock,ledge,4.63f,2.18f,1.91f,62);
            for(int j=0;j<9;j++){
                float x=2+side*R(5.39f,6.61f);
                var p=P(x,brink*.57f,54.63f+R(-.62f,.38f));
                Needle(rock,p,brink*.5f+R(-.26f,.49f),R(1.2f,2.01f),R(.89f,1.76f),j+6);
                Fronds(p+P(.41f,brink*.46f,-.77f),R(.43f,1.16f));
            }
            for(int j=0;j<21;j++)
            {
                float y=2.71f+((j*7.6f)%12.71f);
                float room=6.5f;
                var pos=P(2+side*(room+.152f*y+R(-.91f,1.31f)),y,52.74f+R(-.68f,.81f)+.096f*y);
                float h=R(1.11f,2.85f);
                Needle(rock,pos-Up*h*.57f,h*1.21f,R(1.78f,2.61f),R(.89f,2.01f),j);
                Fronds(pos+P(.12f,.49f*h,-.91f),R(.73f,1.63f),j%7==2?1:0);
            }
            for(int i=0;i<14;i++){
                var p=Bank(pond+P(side*R(2.21f,6.39f),0,R(-1.89f,1.65f)));
                float h=R(.28f,1.25f);
                Needle(rock,p-Up*.02f,h,R(.39f,1.12f),R(.46f,.99f),i,false);
                if(i%2==1)Fronds(p+Up*h*.59f,R(.33f,.69f),i%3==1?1:0);
            }
        }
        for(int j=0;j<34;j++)
        {
            float x=-5.98f+.479f*j;
            float y=R(18.193f,20.69f);
            var p=P(x,y,54.68f+R(-.27f,.71f));
            Needle(rock,p-Up*1.13f,R(1.57f,2.73f),R(.89f,1.64f),R(.92f,1.73f),j);
            Fronds(p+P(.12f,.97f,-.99f),R(.76f,1.64f),j%6==3?1:0);
            if(j%3==1 || Mathf.Abs(x-2)>5)
            {
                Vector3 last=p-P(0,.19f,1.417f);
                for(int k=0;k<8;k++)
                {
                    var to=last+P(.106f*Mathf.Cos(j+k),-R(.274f,.618f),.174f);
                    grass.Pipe(0x3d5632,last,to,.061f-k*.005f,-1,5,false);
                    DawnAtelier.Leaf(grass.root,to,R(.218f,.471f),0,true);
                    last=to;
                }
            }
        }
        // A shaded back wall instead of a bright gap in the head of the fall.
        for(int j=0;j<11;j++){
            float x=-7.11f+j*1.83f;
            Needle(rock,P(x,1.84f,69.1f),R(17.86f,24.14f),4.36f,3.92f,j+13);
            var p=P(x,12.33f,65.31f);
            Fronds(p,R(1.15f,2.471f));
        }
        for(int side=-1;side<=1;side+=2)
        for(int k=0;k<4;k++)
        {
            // Set the hanging ledges into the cliff with a recessed spine.
            var p=P(2+side*(5.43f+k*.928f),.74f,55.27f-.46f*k);
            Needle(rock,p,18.75f-R(.123f,1.767f),2.91f,2.17f,k+9);
        }
        grass.Flush();
        rock.Pour(root,"断崖石脉",stonewash);
        seed=original;
    }
}
