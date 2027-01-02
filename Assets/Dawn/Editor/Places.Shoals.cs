using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public static partial class Places
{
    // A single lake draw for all of the fish. The body taper, fins and
    // forked tail are modelled in 3D. The swimming axis follows the actual
    // tangent of each orbit, with a travelling wave towards the tail.
    static void Shoals(Transform root,bool lab)
    {
        seed=new System.Random(141043);
        var shader=Shader.Find("Dawn/Cloud carp");
        if(!shader || ShaderUtil.ShaderHasError(shader))throw new Exception("CLOUDSEA carp shader");
        var skin=new Material(shader){name="Cloud carp"};
        if(!lab)Forge.Asset(skin,skin.name);
        var v=new List<Vector3>();var tr=new List<int>();var tint=new List<Color32>();
        var area=new List<Vector4>();var clock=new List<Vector4>();
        int count=0;
        void Carp(Vector4 pool,Vector4 fish)
        {
            int hue=count%5;
            Color warm=Tint(hue==0?0xffcd44:hue==1?0xff5221:hue==2?0xf65412:hue==3?0x243549:0xff7017);
            Color pearl=Tint(hue==0?0xfff57e:hue==3?0xffad37:0xffefd6);
            int Add(Vector3 point,Color c)
            {
                area.Add(pool);clock.Add(fish);tint.Add(c);v.Add(point);return v.Count-1;
            }
            void Face(int a,int b,int c){tr.Add(a);tr.Add(b);tr.Add(c);}
            void Shape(Vector3 a,Vector3 b,Vector3 c,Color tint){Face(Add(a,tint),Add(b,tint),Add(c,tint));}
            var girth=new[]{.011f,.028f,.046f,.075f,.101f,.114f,.105f,.088f,.062f,.033f,.008f};
            for(int j=0;j<girth.Length;j++)for(int k=0;k<10;k++)
            {
                float z=-.413f+j*.081f,a=k*Mathf.PI*.2f;
                float wt=girth[j];
                float blot=Mathf.Sin(z*22f+hue+Mathf.Cos(a)*1.062f)+Mathf.Sin(a*3.08f+z*12.78f+hue*4.26f)*.417f;
                var band=Color.Lerp(pearl,warm,j<2?.28f:Ease(-.236f,.041f,blot));
                band*=.83f+.165f*Mathf.Cos(a);band.a=1;
                int index=Add(P(wt*Mathf.Sin(a),wt*1.126f*Mathf.Cos(a),z),band);
                if(j==0)continue;
                int other=k==9?index-9:index+1;
                Face(index-10,index,other);Face(other,other-10,index-10);
            }
            for(int side=-1;side<=1;side+=2)
            {
                var edge=P(.03f*side,.121f*side,-.623f);
                Shape(P(0,0,-.335f),P(.014f*side,.086f*side,-.471f),edge,pearl);
                Shape(P(0,0,-.335f),P(0,0,-.522f),edge,warm);
                Color fin=Color.Lerp(warm,pearl,.38f);fin.a=.5f;
                var rootFin=P(.077f*side,0,.157f);
                var tip=P(.217f*side,-.031f,-.035f);
                Shape(rootFin,P(.189f*side,-.014f,.083f),tip,fin);
                Shape(rootFin,P(.089f*side,-.061f,.01f),tip,fin);
                Shape(P(.053f*side,-.024f,-.153f),P(.109f*side,-.041f,-.276f),P(.026f*side,-.053f,-.232f),pearl);
                var eye=P(.068f*side,.038f,.245f);
                int top=Add(eye+Up*.016f,Tint(0x1e141d)),bottom=Add(eye-Up*.017f,Tint(0x30102c));
                for(int k=0;k<6;k++){
                    int a=Add(eye+Turn(k*60)*.017f,Tint(0x160c1b));
                    int b=Add(eye+Turn((k+1)*60)*.017f,Tint(0x1f1219));
                    Face(top,a,b);Face(bottom,b,a);
                }
            }
            Shape(P(0,.097f,.166f),P(0,.178f,-.03f),P(0,.064f,-.212f),warm);
            Shape(P(0,.178f,-.03f),P(0,.09f,-.237f),P(0,.064f,-.212f),pearl);
            count++;
        }
        void School(float x,float z,float rx,float rz,int size)
        {
            for(int i=0;i<size;i++)
            {
                var p=new Vector4(x+R(-.145f,.145f),z+R(-.144f,.144f),rx*(.38f+.61f*(i+1)/size),rz*R(.57f,1f));
                float scale=R(.52f,.89f);
                bool deep=true;
                for(int k=0;k<36;k++)
                {
                    float a=k*Mathf.PI/18f;
                    for(int j=-1;j<=1;j+=2)
                    {
                        float depth=Floor(p.x+(p.z+.27f*j)*Mathf.Cos(a),p.y+(p.w+.27f*j)*Mathf.Sin(a));
                        if(depth>-.382f)deep=false;
                    }
                }
                if(deep)Carp(p,new Vector4(R(.15f,.265f)*(i==size-1?-1:1),i*6.283f/size+R(.04f,.479f),scale,R(.213f,.29f)));
            }
        }
        School(3.68f,-21.64f,2.72f,1.15f,7);
        School(-30,-1.28f,1.48f,2.82f,5);
        School(15.4f,9.3f,2.21f,2.75f,6);
        School(-7.4f,21.73f,3.4f,1.25f,5);
        School(21.01f,-6.16f,2.31f,2.1f,4);
        if(count<12)throw new Exception("CLOUDSEA insufficient deep water for fish");
        var mesh=new Mesh();
        mesh.SetVertices(v);mesh.SetColors(tint);mesh.SetUVs(0,area);mesh.SetUVs(1,clock);mesh.SetTriangles(tr,0);
        BasinMesh(root,"锦鳞 · 入水",mesh,skin);
        mesh.bounds=new Bounds(P(-4,-.23f,0),P(64,1.1f,53));
        Debug.Log("CLOUDSEA FISH PASS swimmers="+count+" triangles="+(tr.Count/3)+" draws=1");
        ShoreDetails(root);
    }
    static void ShoreDetails(Transform root)
    {
        var b=new Batch(root,"潮痕 · 卵石");
        var reeds=new Cliffwork();
        for(int i=0;i<105;i++)
        {
            float x=R(-17.27f,16.86f),z=R(-27f,-22f);
            var p=Bank(x,z);
            if(p.y>.42f || p.y<-.23f)continue;
            float scale=R(.041f,.186f);
            for(int k=0;k<7;k++){
                var s=Turn(k*129.82f)*R(.04f,.551f);
                var at=Bank(x+s.x,z+s.z);
                var r=scale*R(.22f,1.37f);
                b.Stone(Pick(0x485858,0x6d7a79,0xb59b77,0x918068,0x59605d,0xcfb286),at-Up*r*.1f,r,.57f*r,.81f*r,k*17);
            }
            if(i%4!=1 || Mathf.Abs(x-2f)<2.26f)continue;
            for(int j=0;j<14;j++)Field(reeds,p+Turn(j*137)*.126f,R(.34f,.81f),j*137.9f,j%6==0,true);
        }
        b.Flush();reeds.Pour(root,"水畔荻",meadow);
    }
}
