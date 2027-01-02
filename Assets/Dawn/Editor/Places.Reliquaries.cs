using UnityEngine;
public static partial class Places
{
    static void Pearls(Ramble r)
    {
        var shore=r.land.transform;
        r.chests=new Transform[7];r.lids=new Transform[7];r.gems=new Transform[7];
        int[] gems={0x90ffdc,0xffce63,0x98ecff,0xffa065,0xebbdff,0xace6ff,0xffc561};
        for(int k=0;k<7;k++)
        {
            var p=Bank(Caches[k])+Up*.045f;
            var holder=Root(shore,"螺匣 · "+k,p,Mathf.Atan2(p.x,p.z)*Mathf.Rad2Deg);
            r.chests[k]=holder;
            var b=new Batch(holder);var g=Glow(b);
            b.Drum(0x3b5154,Up*-.283f,.92f,.76f,.37f,8);
            b.Drum(0x497c68,Up*.082f,.749f,.618f,.125f,8);
            b.Drum(Gold,Up*.185f,.646f,.65f,.033f,8);
            b.Push(Up*.257f);
            b.Box(0x232633,P(),1.32f,.12f,.78f);
            b.Box(0x893122,Up*.199f,1.22f,.36f,.69f);
            b.Box(Brass,Up*.378f,1.28f,.074f,.76f);
            b.Box(0x21343b,Up*.421f,1.14f,.04f,.599f);
            for(int s=-1;s<=1;s+=2)
            {
                b.Box(Ink,P(.484f*s,.248f,0),.115f,.436f,.761f);
                for(int i=0;i<3;i++)b.Stone(Gold,P(.484f*s,.077f+.134f*i,-.392f),.039f,.039f,.02f);
                b.Pipe(Gold,P(.43f*s,.287f,-.376f),P(.153f*s,.166f,-.376f),.02f);
            }
            b.Ring(Brass,P(0,.268f,-.392f),.148f,.023f,14,true);
            b.Pop();b.Flush();
            r.lids[k]=Root(holder,"铜贝",P(0,.679f,.344f));
            var cover=new Batch(r.lids[k]);
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/8,d=(i+1)*Mathf.PI/8;
                Vector3 end(float t)=>P(0,Mathf.Sin(t)*.324f,Mathf.Cos(t)*.361f-.353f);
                cover.Quad(i%2==0?0x31323f:0x265353,end(a)-X*.654f,end(a)+X*.654f,end(d)+X*.654f,end(d)-X*.654f,true);
                for(int s=-1;s<=1;s+=2){
                    cover.Tri(0x422b27,end(a)+X*.652f*s,end(d)+X*.652f*s,X*.652f*s-Z*.34f,true);
                    cover.Bar(Gold,end(a)+X*.519f*s,end(d)+X*.519f*s,.062f);
                }
                cover.Bar(Brass,end(a),end(d),.052f);
            }
            cover.Box(0x8e642c,P(0,.017f,-.706f),.165f,.206f,.081f);cover.Flush();
            r.gems[k]=Root(holder,"灯珠",P(0,.557f,-.42f));
            var jewel=new Batch(r.gems[k],true);
            jewel.Stone(gems[k],P(),.092f,.121f,.093f);jewel.Flush();
            Tag(g,840+k,P(0,.697f,0),P(1.572f,1.267f,1.04f),"螺匣");
        }
        r.lookouts=new Vector3[Vistas.Length];
        // Set arrivals beside the brass rings. Keep the centre of each view
        // clear of the post, chest and captions without steering the headset.
        var stops=new[]{P(0,5.062f,-45.74f),Bank(-49,25.68f),Bank(-4.21f,60.47f),Bank(59.88f,13.79f),Bank(-14.91f,9.02f)};
        r.landings=new Vector3[stops.Length];
        for(int i=0;i<stops.Length;i++)r.landings[i]=shore.TransformPoint(stops[i]+Up*.188f);
        var deck=new Batch(shore,"望景环");var light=Glow(deck);
        for(int i=0;i<Vistas.Length;i++)
        {
            var p=Bank(Vistas[i]);
            if(i==0)p.y=5.06f;
            if(i==4)p.y=3.121f;
            r.lookouts[i]=shore.TransformPoint(p);
            deck.Drum(Ink,p-Up*.45f,.31f,.24f,.639f,8);
            deck.Drum(Brass,p+Up*.19f,.202f,.097f,.574f);
            deck.Drum(Gold,p+Up*.736f,.293f,.255f,.049f);
            deck.Push(p,Mathf.Atan2(p.x,p.z)*Mathf.Rad2Deg);
            light.Push(p,Mathf.Atan2(p.x,p.z)*Mathf.Rad2Deg);
            deck.Ring(Brass,Up*1.21f,.45f,.031f,28,true);
            light.Ring(0xffcc7a,Up*1.21f,.401f,.016f,28,true);
            light.Stone(0x78fff2,Up*1.21f,.066f,.094f,.066f);
            deck.Pop();light.Pop();Tag(deck,850+i,p+Up*1.11f,P(1.12f,1.41f,1.05f),"望景");
        }
        deck.Flush();light.Flush();
    }
}
