using UnityEngine;

// Each of the six waiting tables has a scale model of the ferry. Seat lights
// are sixteen shared, prebuilt states, including the empty version. No runtime
// material clones, geometry generation, particles, or extra network variables.
public static partial class Places
{
    static void BuildWicks(Ramble r)
    {
        r.flotilla=new MeshFilter[6];r.fires=new Mesh[16];
        r.burgees=new GameObject[6];r.clasps=new GameObject[6];
        for(int code=0;code<16;code++)
        {
            int count=code==0?0:code<2?1:code<4?2:code<8?3:4;
            var batch=new Batch(r.land.transform,true);
            for(int n=0;n<4;n++)
            {
                Vector3 foot=Turn(n*90+45)*.718f+Up*.946f;
                bool ready=n==0||(code&(1<<(n-1)))!=0;
                // Empty seats retain a dim, cool reflection in the bronze cup.
                if(n>=count){batch.Drum(0x254754,foot,.091f,.077f,.012f,8);continue;}
                int hue=n==0?0xffb038:ready?0x51ecd5:0xea5135;
                batch.Drum(hue,foot,.063f,.098f,.04f,8);
                batch.Drum(hue,foot+Up*.04f,.099f,.087f,ready?.121f:.033f,8);
                float top=ready?.161f:.073f;
                batch.Drum(hue,foot+Up*top,.087f,.047f,.036f,8);
                if(ready)
                {
                    batch.Drum(0xfff0bf,foot+Up*.077f,.101f,.101f,.016f,8);
                    batch.Stone(0xffefbb,foot+Up*.248f,.032f,n==0?.085f:.051f,.032f);
                }
                if(n==0)for(int j=0;j<5;j++)
                {
                    Vector3 point=foot+Turn(j*72f)*.067f;
                    batch.Stone(Gold,point+Up*.181f,.021f,.06f,.021f);
                }
            }
            r.fires[code]=batch.BakedMesh("渡灯 "+code);
        }
    }
    static void Dinghy(Batch b,Ramble r,int number)
    {
        int[] silks={0xce432a,0x126d76,0xf5ac47,0x6d5090,0x207551,0x476eac};
        int hue=silks[number];
        for(int n=0;n<4;n++)
        {
            var stem=Turn(n*90+45)*.718f+Up*.903f;
            b.Drum(Brass,stem,.115f,.144f,.048f,10);
            b.Drum(Gold,stem+Up*.038f,.15f,.146f,.017f,10);
            for(int j=0;j<5;j++)
            {
                Vector3 dir=Turn(j*72+45);
                Vector3 side=Vector3.Cross(Up,dir)*.061f;
                Vector3 point=stem+dir*.133f+Up*.069f;
                b.Tri(Rope,point+side,point-side,point+dir*.045f+Up*.065f,true);
            }
        }
        // Cedar hull and gilded gunwales, with upswept ends at the bow.
        b.Push(Up*.949f,-14);
        Vector3 Hull(int j,int side,int level)
        {
            float t=(j-4)*.25f;
            float half=(1f-t*t)*.154f+.011f;
            float raise=.064f*t*t+(t>0?.015f*t:0);
            return P(t*(level==0?.418f:.508f),raise+level*.055f,side*(level==0?.5f:1)*half);
        }
        for(int j=0;j<8;j++)
        {
            for(int side=-1;side<=1;side+=2)
            {
                var a=Hull(j,side,0);var d=Hull(j+1,side,0);
                var e=Hull(j+1,side,1);var h=Hull(j,side,1);
                b.Quad(0x5f3222,a,d,e,h,true);
                b.Quad(hue,h,e,Hull(j+1,side,2),Hull(j,side,2),true);
                b.Bar(Gold,Hull(j,side,2),Hull(j+1,side,2),.015f);
                b.Bar(Brass,h,e,.01f);
            }
            b.Quad(Cedar,Hull(j,1,2),Hull(j+1,1,2),Hull(j+1,-1,2),Hull(j,-1,2),true);
        }
        b.Pipe(0x6f3722,P(-.05f,.11f,0),P(-.05f,.654f,0),.013f,.008f,7);
        b.Stone(Gold,P(-.05f,.664f,0),.024f,.035f,.024f);
        b.Pipe(Rope,P(-.47f,.197f,0),P(-.05f,.587f,0),.005f,-1,5);
        b.Pipe(Rope,P(.481f,.214f,0),P(-.05f,.614f,0),.005f,-1,5);
        b.Box(Cream,P(-.218f,.162f,0),.137f,.092f,.198f);
        for(int s=-1;s<=1;s+=2)
        {
            b.Quad(0x215465,P(-.316f,.204f,s*.136f),P(-.111f,.204f,s*.136f),
                P(-.111f,.258f,0),P(-.316f,.258f,0),true);
            for(int m=-1;m<=1;m++)b.Box(Beam,P(-.218f+.057f*m,.158f,s*.1f),.012f,.09f,.012f);
        }
        Vector3 Sail(int rib,float u)
        {
            float t=rib/5f;
            return P(-.073f+u*(.312f-.07f*t+.051f*Mathf.Sin(t*3.14f))-.027f*t*t,
                .202f+t*.391f+u*(.05f*t-.035f),.019f+.078f*Mathf.Sin(u*Mathf.PI)+.021f*Mathf.Sin(t*3.14f));
        }
        for(int j=0;j<6;j++)for(int k=0;k<5;k++)
        {
            float u=k*.2f,w=u+.2f;
            Vector3 a=Sail(j,u),c=Sail(j,w);
            b.Bar(j==0||j==5?Rope:Brass,a,c,.009f);
            if(j<5)b.Quad(j==4?Cream:hue,a,c,Sail(j+1,w),Sail(j+1,u),true);
        }
        for(int j=0;j<5;j++)
            for(int k=0;k<2;k++)b.Bar(Cream,Sail(j,k),Sail(j+1,k),.012f);
        b.Pop();
        var pennant=new Batch(b.root,"本桌 · 燕尾旗",true);
        pennant.Push(Up*.949f,-14);
        pennant.Quad(0x61f5cd,P(-.053f,.636f),P(-.223f,.65f,.028f),P(-.227f,.573f,.03f),P(-.053f,.574f),true);
        pennant.Tri(Cream,P(-.223f,.65f,.028f),P(-.35f,.67f,.011f),P(-.225f,.605f,.028f),true);
        pennant.Tri(Cream,P(-.225f,.605f,.028f),P(-.342f,.55f,.008f),P(-.227f,.573f,.03f),true);
        pennant.Pop();
        pennant.Ring(0x61f5cd,Up*.914f,.974f,.012f,32);
        pennant.Flush();r.burgees[number]=pennant.root.gameObject;r.burgees[number].SetActive(false);
        var pad=new Batch(b.root,"闭舱 · 铜锁",true);
        for(int i=-1;i<=1;i+=2)
        {
            var p=P(0,1.08f,i*.719f);
            pad.Ring(Gold,p+Up*.064f,.067f,.016f,12,true);
            pad.Box(0xf09842,p,.202f,.134f,.057f);
            pad.Box(Beam,p+Z*(i*.031f),.029f,.065f,.009f);
        }
        pad.Flush();r.clasps[number]=pad.root.gameObject;r.clasps[number].SetActive(false);
        var deck=Root(b.root,"桌灯");
        deck.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Forge.glow;
        var mr=deck.GetComponent<MeshRenderer>();
        mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows=false;
        mr.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
        mr.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
        r.flotilla[number]=deck.gameObject.AddComponent<MeshFilter>();
        r.flotilla[number].sharedMesh=r.fires[0];
    }
}
