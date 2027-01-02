using System;
using System.IO;
using System.Text;
using UnityEngine;
using V = UnityEngine.Vector3;

// Editor camera only. For incoming night masks, draw their previous pose at
// this exact eye and animation tick into the same off-screen target. The next
// camera pass after restoration is the recorded ClientSim frame.
public static partial class DawnPlay
{
    static bool measureApproach;
    public static void FilmContact()
    {
        UnityEditor.SessionState.SetBool(Key+".maskContact",true);
        FilmNight();
    }
    // Recover the old visual center from the new distance on the same
    // head-to-pivot ray. Used only in the editor's paired camera renders.
    static float MaskDistance(float x,float cap,float horizontal)
    {
        float delta=cap+.47f-x;
        if(delta<=-.20f||x<=.01f)return x;
        float soft=delta<.20f?(delta+.20f)*(delta+.20f)*1.25f:delta;
        return x+Mathf.Min(.70f,soft*.77f)*Mathf.SmoothStep(0,1,x*.97f)*horizontal;
    }
    static V ReferenceCenter(V current,V tracked,float radius)
    {
        var ray=current-tracked;
        float d=ray.magnitude,l=0,h=d;
        if(d<.02f)return current;
        float weight=Mathf.Clamp01(1.18f*(1-ray.y*ray.y/(d*d)));
        for(int p=0;p<24;p++)
        {
            float x=(l+h)*.5f;
            if(MaskDistance(x,radius,weight)<d)l=x;else h=x;
        }
        return tracked+ray*(h/d);
    }
    // Distances use the actual triangles, including concave ornaments.
    // The supporting plane is a separate lower bound for both eyes.
    static float EdgeDistance2(V a,V b)
    {
        var u=b-a;
        float extent=u.sqrMagnitude;
        if(extent<1e-16f)return a.sqrMagnitude;
        return (a+u*Mathf.Clamp01(-V.Dot(a,u)/extent)).sqrMagnitude;
    }
    static float TriangleDistance2(V a,V b,V c)
    {
        V ab=b-a,ac=c-a;
        var n=V.Cross(ab,ac);
        float inv=n.sqrMagnitude;
        if(inv>1e-18f)
        {
            float u=V.Dot(V.Cross(-a,ac),n);
            float v=V.Dot(V.Cross(ab,-a),n);
            if(u>=0 && v>=0 && u+v<=inv)
            {
                float height=V.Dot(a,n);
                return height*height/inv;
            }
        }
        return Mathf.Min(EdgeDistance2(a,b),Mathf.Min(EdgeDistance2(b,c),EdgeDistance2(c,a)));
    }
    static Vector2 MaskSurface(Transform rig,V head)
    {
        V along=(rig.position-head).normalized;
        float limit=20,best=400;
        // Use the same actor-only surface as LanternStudio.Charges.
        var ground=rig.Find(LanternShade.Label);
        foreach(var f in rig.GetComponentsInChildren<MeshFilter>())
        {
            if(f.transform==ground)continue;
            var m=f.sharedMesh;
            if(!m)continue;
            var matrix=f.transform.localToWorldMatrix;
            var p=m.vertices;
            LanternStudio.Bend(m,p,Time.time);
            var triangles=m.triangles;
            var offset=(V)matrix.GetColumn(3)-head;
            for(int j=0;j<p.Length;j++)
            {
                p[j]=offset+matrix.MultiplyVector(p[j]);
                limit=Mathf.Min(limit,V.Dot(p[j],along));
            }
            for(int j=0;j<triangles.Length;j+=3)
            {
                int a=triangles[j],b=triangles[j+1],c=triangles[j+2];
                best=Mathf.Min(best,TriangleDistance2(p[a],p[b],p[c]));
            }
        }
        float distance=Mathf.Sqrt(best);
        if(distance+.0001f<limit)throw new InvalidDataException("Bad mask depth");
        return new Vector2(limit-.045f,distance);
    }
    static void CheckCrossing(int id)
    {
        if(step!=105 || !view || !watch || !stageCamera)return;
        var rigs=view.GetProgramVariable<Transform[]>("rigs");
        var tails=view.GetProgramVariable<Transform[]>("tails");
        var eye=stageCamera.transform.position;
        V tracked=view.GetProgramVariable<V>("eye");
        var s=new StringBuilder();
        int n=watch.GetProgramVariable<int>("count");
        var kind=watch.GetProgramVariable<int[]>("kind");
        var plans=watch.GetProgramVariable<int[]>("plan");
        var life=watch.GetProgramVariable<int[]>("life");
        int boss=watch.GetProgramVariable<int>("champion");
        string folder=Path.Combine(captureFolder,"Contacts");
        for(int j=0;j<n;j++)
        {
            var rig=rigs[j];var tail=tails[j];
            if(!rig.gameObject.activeInHierarchy||life[j]<=0||plans[j]==1)continue;
            float goal=boss==j?1.22f:1f;
            float dist=V.Distance(eye,rig.position);
            var initial=rig.localScale;var tip=tail.localScale;
            if(dist>5)continue;
            int k=kind[j];
            bool seal=j==0 && view.GetProgramVariable<int>("oldSeal")>0;
            float radius=seal||k==6?1.51f:k==0?1.38f:k==1?1.48f:k==2?1.11f:k==3?1.49f:k==4?1.41f:1.25f;
            var actual=rig.position;
            var prior=ReferenceCenter(actual,tracked,radius*goal);
            float shift=V.Distance(prior,actual);
            if(initial.x>=goal-.0001f && tip.x>=.9999f && shift<.0002f)continue;
            var after=MaskSurface(rig,eye);
            var before=Vector2.zero;
            Directory.CreateDirectory(folder);
            string name=Path.Combine(folder,id.ToString("D6")+"_"+j+".jpg");
            RenderTexture prev=RenderTexture.active;
            Texture2D tex=null;
            try{
                rig.position=prior;
                rig.localScale=V.one*goal;
                tail.localScale=V.one;
                before=MaskSurface(rig,eye);
                stageCamera.Render();
                RenderTexture.active=surface;
                tex=new Texture2D(surface.width,surface.height,TextureFormat.RGB24,false);
                tex.ReadPixels(new Rect(0,0,surface.width,surface.height),0,0);tex.Apply();
                File.WriteAllBytes(name,tex.EncodeToJPG(93));
            }
            finally{
                RenderTexture.active=prev;
                rig.position=actual;
                rig.localScale=initial;
                tail.localScale=tip;
                if(tex)UnityEngine.Object.Destroy(tex);
            }
            s.AppendLine(FormattableString.Invariant($"{id},{j},{kind[j]},{plans[j]},{V.Distance(prior,eye):F5},{goal:F5},{initial.x:F5},{tip.x:F5},{V.Distance(eye,tracked):F5},{shift:F5},{before.x:F5},{after.x:F5},{before.y:F5},{after.y:F5}"));
        }
        if(s.Length!=0)File.AppendAllText(Path.Combine(captureFolder,"contacts.csv"),s.ToString());
    }
}