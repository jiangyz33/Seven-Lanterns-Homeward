using System.Collections.Generic;
using UnityEngine;

public static partial class FoeArt
{
    // Lay textile on the moving carved pieces before saving, sharing their
    // existing renderers, pivots, animation and materials. No per-frame work.
    sealed partial class Carving
    {
        List<Vector2> weave;
        int loom=-1;
        int panels;
        bool insideOut;

        static Vector2 ThreadUV(int pattern,float x,float y)
        {
            // The 2 in the V coordinate distinguishes real fabric from an
            // absent UV channel. Keep a gutter either side at low mips.
            return new Vector2((pattern%2)*.5f+.008f+x*.484f,
                (pattern>=4?4f:2f)+(pattern%4<2?.5f:0)+.01f+.48f*y);
        }
        void Populate(int index)
        {
            if(weave==null)weave=new List<Vector2>(vertices.Count);
            while(weave.Count<index)weave.Add(Vector2.zero);
        }
        void SavePattern(Mesh m)
        {
            if(weave==null)return;
            Populate(vertices.Count);
            m.SetUVs(0,weave);
        }
        void Stitch(int design,Vector2 a,Vector2 b,Vector2 c)
        {
            Populate(vertices.Count-3);
            weave.Add(ThreadUV(design,a.x,a.y));
            weave.Add(ThreadUV(design,b.x,b.y));
            weave.Add(ThreadUV(design,c.x,c.y));
        }
        public void Pleat(int design,float a,float b)
        {
            Populate(vertices.Count-6);
            weave.Add(ThreadUV(design,a,0));weave.Add(ThreadUV(design,a,1));weave.Add(ThreadUV(design,b,1));
            weave.Add(ThreadUV(design,a,0));weave.Add(ThreadUV(design,b,1));weave.Add(ThreadUV(design,b,0));
        }
        void Silk(int design,int count,int i,float low,float high,bool second)
        {
            // No triangle crosses a texture seam. The full repeat wraps so
            // its center (e.g. a dragon) faces outward at the breast.
            float width=count/(float)panels;
            float a=Mathf.Repeat(i+Mathf.Floor(width*.5f),width)/width;
            float b=Mathf.Min(1,a+1/width);
            if(insideOut){low=1-low;high=1-high;}
            Stitch(design,new Vector2(a,low),new Vector2(b,second?high:low),new Vector2(second?a:b,high));
        }
        public void Armour(int design,int repeats,int tint,Vector3 at,int count,Vector3 rot,params Vector3[] rings)
        {
            if(count%repeats!=0)throw new System.ArgumentException("Incomplete brocade panel");
            loom=design;panels=repeats;insideOut=false;
            Lathe(tint,at,count,rot,rings);
            loom=-1;
        }
        public void Sleeve(int design,int repeat,int c,Vector3 shoulder,Vector3 wrist,float top,float bottom,int count)
        {
            loom=design;panels=repeat;insideOut=true;
            Bar(c,shoulder,wrist,top,bottom,count);
            loom=-1;insideOut=false;
        }
        // Three overlapping curved plates sweep around the shoulder. Their
        // skirts stay inside the brass rail and leave the breast lamp open.
        public void Pauldron(int side)
        {
            const int n=14;
            for(int band=0;band<3;band++)
            {
                Vector3 RimPoint(int j,int row)
                {
                    float u=j/(float)n;
                    float theta=.486f+u*1.329f+.042f*band;
                    float part=row*.5f;
                    float y=.641f-band*.179f-.255f*part-.074f*u+.061f*Mathf.Abs(2*u-1);
                    y-=.024f*(j%2)*part;
                    float r=Mathf.Sqrt(Mathf.Max(.018f,1-Mathf.Pow((y-.142f)/.865f,2)));
                    float lift=.036f+.048f*part+.008f*(2-band);
                    return V(side*(.812f*r+lift)*Mathf.Sin(theta),y,.429f+(.792f*r+lift)*Mathf.Cos(theta));
                }
                Vector2 UV(int j,int row)=>new Vector2(j/(float)n,.986f-(band+.44f*row)*.269f);
                for(int j=0;j<n;j++)
                {
                    for(int k=0;k<2;k++)
                    {
                        var a=RimPoint(j,k);var b=RimPoint(j+1,k);
                        var d=RimPoint(j,k+1);var c=RimPoint(j+1,k+1);
                        Tri(Pine,a,b,c);Stitch(6,UV(j,k),UV(j+1,k),UV(j+1,k+1));
                        Tri(Pine,a,c,d);Stitch(6,UV(j,k),UV(j+1,k+1),UV(j,k+1));
                    }
                    var p=RimPoint(j,2);var q=RimPoint(j+1,2);
                    var lip=Vector3.down*.019f;
                    Quad(Gold,p,q,q+lip,p+lip);
                }
            }
        }
        public void Quill(int design,int tint,Vector3 start,Vector3 end,float width,float ridge)
        {
            var tangent=end-start;
            var axis=Vector3.Cross(tangent.normalized,Vector3.forward).normalized;
            // An asymmetric leading edge, raised rachis and split vanes. The
            // original endpoints also delimit the herald's broken segments.
            Vector3 Point(int i,int j)
            {
                float t=i/14f,s=(j-2)*.5f;
                float shape=Mathf.Pow(Mathf.Max(.002f,Mathf.Sin(Mathf.PI*t)),.735f)*(1.157f-.386f*t);
                float notch=(i==4||i==9||i==11) && j==(i%2==0?0:4)?.33f:0;
                float lateral=(s*(1-notch)+.197f*t)*shape*width;
                float height=ridge*shape*(1-1.1f*Mathf.Abs(s))+.072f*shape;
                return start+t*tangent+axis*lateral+Vector3.forward*height;
            }
            Vector2 UV(int i,int j)=>new Vector2(j*.246f+.008f,1-i/14f);
            for(int i=0;i<14;i++)
            for(int j=0;j<4;j++)
            {
                Vector3 a=Point(i,j),b=Point(i,j+1),c=Point(i+1,j+1),d=Point(i+1,j);
                Tri(tint,a,b,c);Stitch(design,UV(i,j),UV(i,j+1),UV(i+1,j+1));
                Tri(tint,a,c,d);Stitch(design,UV(i,j),UV(i+1,j+1),UV(i+1,j));
            }
        }
        public void Mantle(int design,int tint,float radius,float length,float spread,int edging)
        {
            // Leave a long opening at the front. It keeps the puppet's gait
            // and the timing of the attack easy to read.
            const int n=32;
            Vector3 Fold(int i,float t)
            {
                float u=i/(float)n;
                float a=Mathf.Lerp(.22f+t*.388f,2*Mathf.PI-.22f-t*.388f,u);
                float r=radius+spread*t+Mathf.Sin(t*Mathf.PI)*.043f+
                    (i%2==0?.022f:-.013f)*(.52f+t*.66f);
                float z=Mathf.Cos(a);
                float hem=length*(.83f-.16f*z+.025f*Mathf.Sin(8*a));
                return V(Mathf.Sin(a)*r,-t*hem,z*r*.91f-.31f*t*t);
            }
            for(int j=0;j<4;j++)
            for(int i=0;i<n;i++)
            {
                float hi=j*.25f,lo=(j+1)*.25f;
                Vector3 a=Fold(i,lo),b=Fold(i+1,lo),c=Fold(i+1,hi),d=Fold(i,hi);
                float u=(i%8)*.125f;
                Tri(tint,a,b,c);
                Stitch(design,new Vector2(u,1-lo),new Vector2(u+.125f,1-lo),new Vector2(u+.125f,1-hi));
                Tri(tint,a,c,d);
                Stitch(design,new Vector2(u,1-lo),new Vector2(u+.125f,1-hi),new Vector2(u,1-hi));
                if(i==0)Bar(edging,a,d,.012f,-1,5);
                if(i==n-1)Bar(edging,b,c,.012f,-1,5);
                if(j==3)Bar(edging,a,b,.009f,-1,5);
            }
        }
    }
}
