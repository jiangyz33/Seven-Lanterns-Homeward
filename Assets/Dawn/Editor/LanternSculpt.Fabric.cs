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
        // Shell of revolution with one independently mapped repeat per
        // panel. Duplicate the paint seam, then share its normal explicitly.
        public void SilkTurn(int col,int design,int repeats,int perPanel,int rows,Func<float,float,V> surface,
            Func<float,float,int> pigment=null,bool closeA=false,bool closeB=false)
        {
            int[] left=null,previous=null;
            for(int panel=0;panel<repeats;panel++)
            {
                int[] old=null;
                var rim=new int[rows+1];var right=new int[rows+1];
                for(int i=0;i<=rows;i++)
                {
                    float t=(float)i/rows;
                    var ring=new int[perPanel+1];
                    for(int j=0;j<=perPanel;j++)
                    {
                        float u=j/(float)perPanel;
                        float a=(panel+u-.5f)*2*PI/repeats;
                        if(panel==repeats-1&&j==perPanel)a=-PI/repeats;
                        ring[j]=Put(pigment?.Invoke(t,a)??col,surface(t,a),Silk(design,u,t));
                    }
                    if(old!=null)Join(col,old,ring,false);
                    old=ring;rim[i]=ring[0];right[i]=ring[perPanel];
                }
                if(panel>0)Across(previous,rim);else left=rim;
                previous=right;
            }
            Across(previous,left);
            void Across(int[] a,int[] b)
            {
                for(int i=0;i<a.Length;i++)
                    normals[a[i]]=normals[b[i]]=normals[a[i]]+normals[b[i]];
            }
            if(closeA||closeB)
            {
                var ends=new[]{0f,1f};
                foreach(float t in ends)
                {
                    if(t==0&&!closeA||t==1&&!closeB)continue;
                    int count=repeats*perPanel;
                    V mean=O;int first=Count;
                    for(int i=0;i<count;i++)
                    {
                        V at=surface(t,(i/(float)perPanel-.5f)*2*PI/repeats);
                        mean+=at;Put(col,at);
                    }
                    int pole=Put(col,mean/count);
                    for(int j=0;j<count;j++)
                    {
                        int a=first+j,b=first+(j+1)%count;
                        if(t==0)Tri(col,pole,b,a);else Tri(col,pole,a,b);
                    }
                }
            }
        }
    }
}
