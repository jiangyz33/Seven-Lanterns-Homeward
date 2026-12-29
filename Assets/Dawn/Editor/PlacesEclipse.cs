using UnityEngine;
using UnityEngine.Rendering;

// The last fight takes place on the original ferry deck. Each of its five
// distant sets adds a horizon, a stationary silhouette and one moving mesh.
// Nothing here creates a walk surface, a trigger, a light or a world camera.
public static partial class Places
{
    static readonly string[] eclipseNames={"守渡","逆潮","断帆","蚀月","归昼"};

    static void BuildEclipse(){
        if(chap!=7)return;
        var v=quest.v;
        v.eclipseActs=new GameObject[5];
        v.eclipseMotion=new Transform[5];
        var parent=Root(region,"守灯人 · 渡口五幕");
        // Draw after the skybox, with the ordinary opaque depth test, before
        // transparent attack particles. The gradient hides the old distant
        // gold disc from inside the fight without altering any other sky.
        var sky=new Material(Shader.Find("Dawn/Ink")){name="FerryHorizon",renderQueue=2510};
        sky.SetInt("_Depth",(int)CompareFunction.LessEqual);
        Forge.Asset(sky,"FerryHorizon");
        var previous=seed;
        for(int n=0;n<5;n++){
            seed=new System.Random(71019+n*173);
            var stage=Root(parent,eclipseNames[n]);
            var pivot=Root(stage,"流光");
            v.eclipseActs[n]=stage.gameObject;
            v.eclipseMotion[n]=pivot;
            FerryHorizon(stage,sky,n);
            var solid=new Batch(stage);
            var glow=Glow(solid);
            var motion=new Batch(pivot,true);
            switch(n){
                case 0:NightCrossing(solid,glow,motion);break;
                case 1:ReverseCurrent(solid,glow,motion);break;
                case 2:BrokenSails(solid,glow,motion);break;
                case 3:DarkMoon(solid,glow,motion);break;
                case 4:ReturningSun(solid,glow,motion);break;
            }
            solid.Flush();glow.Flush();motion.Flush();
            stage.gameObject.SetActive(false);
        }
        seed=previous;
    }

    // The horizon has a square section with rounded corners. Its northern
    // face sits behind the two real boats but in front of the usual sun.
    static void FerryHorizon(Transform parent,Material material,int act){
        const int segments=72;
        float[] y={-4,-.13f,.66f,1.48f,2.59f,4.11f,6.1f,8.46f,11.42f,15.47f,21,29,41,58,76};
        int[] water={0x162442,0x103a49,0x422338,0x160e29,0xcb7350};
        int[] edge={0x594461,0x42caba,0xe96042,0x813d6e,0xffdb85};
        int[] middle={0x132d56,0x0a5366,0x743049,0x2c163f,0xf29c61};
        int[] high={0x060c2a,0x071732,0x1a1433,0x060419,0x4484b6};
        int[] halo={0xfbd8a2,0x6becef,0xf87052,0xba71ea,0xffefa1};
        var vertices=new Vector3[segments*y.Length+1];
        var tint=new Color32[vertices.Length];
        var faces=new int[segments*((y.Length-1)*6+3)];
        int face=0;
        for(int r=0;r<y.Length;r++)for(int k=0;k<segments;k++){
            float angle=k*2*Mathf.PI/segments;
            float x=Mathf.Sin(angle),z=Mathf.Cos(angle);
            float scale=26.71f/Mathf.Pow(Mathf.Pow(x,8)+Mathf.Pow(z,8),.125f);
            int id=r*segments+k;
            var wp=P(x*scale,y[r],90+z*scale);
            vertices[id]=wp;
            float t=Mathf.Max(0,y[r]+.1f);
            Color horizon=Color.Lerp(Tint(edge[act]),Tint(middle[act]),Mathf.SmoothStep(0,1,t/(act==4?12.1f:8.14f)));
            Color sky=Color.Lerp(horizon,Tint(high[act]),Mathf.SmoothStep(0,1,(t-4.5f)/(act==4?25:18)));
            var center=P(0,act==4?6.4f:9.42f,116.6f);
            float d=(wp-center).sqrMagnitude;
            float glow=Mathf.Exp(-d/(act==4?211f:104f))*(act==3?.56f:act==4?.95f:.61f);
            tint[id]=Color.Lerp(Tint(water[act]),Color.Lerp(sky,Tint(halo[act]),glow),Mathf.Clamp01(t*.741f));
            int right=r*segments+(k+1)%segments;
            if(r>0){
                faces[face++]=id-segments;faces[face++]=id;faces[face++]=right;
                faces[face++]=id-segments;faces[face++]=right;faces[face++]=right-segments;
            }
            if(r==y.Length-1){
                faces[face++]=id;faces[face++]=vertices.Length-1;faces[face++]=right;
            }
        }
        vertices[vertices.Length-1]=P(0,79,90);
        tint[tint.Length-1]=Tint(high[act]);
        var mesh=new Mesh{name="潮天 · "+eclipseNames[act],vertices=vertices,colors32=tint,triangles=faces};
        var wall=Root(parent,"天幕").gameObject;
        wall.AddComponent<MeshFilter>().sharedMesh=Forge.Save(mesh);
        var draw=wall.AddComponent<MeshRenderer>();
        draw.sharedMaterial=material;
        draw.shadowCastingMode=ShadowCastingMode.Off;
        draw.receiveShadows=false;
        draw.lightProbeUsage=LightProbeUsage.Off;
        draw.reflectionProbeUsage=ReflectionProbeUsage.Off;
    }

    static Vector3 Meridian(float angle){
        float a=angle*Mathf.Deg2Rad;
        return P(Mathf.Cos(a),Mathf.Sin(a));
    }
    // Diamond stars are luminous but never use screen-space billboards.
    static void CompassStar(Batch g,Vector3 p,float radius,int hue,float angle=0){
        var a=Meridian(angle)*radius;var u=Meridian(angle+90)*radius;
        for(int s=-1;s<=1;s+=2){
            g.Tri(hue,p+a*.139f,p+u*s,p-a*.139f);
            g.Tri(hue,p+u*.136f,p+a*s*.693f,p-u*.136f);
        }
    }
    static void FarStars(Batch g,int color,int count){
        for(int k=0;k<count;k++){
            float a=R(-180,180);
            var d=Turn(a);
            var p=P(0,R(6.32f,33),90)+d*24.89f;
            float size=R(.025f,.113f);
            var horizontal=Vector3.Cross(d,Up);
            g.Quad(color,p+Up*size,p+horizontal*size*.66f,p-Up*size,p-horizontal*size*.66f);
        }
    }
    static void HorizonRanges(Batch g,int back,int front,float rise){
        for(int s=0;s<4;s++){
            g.Push(P(0,0,90),90*s);
            for(int layer=0;layer<2;layer++){
                var last=P(-25,-1,25.37f-.95f*layer);
                for(int i=1;i<=24;i++){
                    float x=50*i/24f-25;
                    float height=(.41f+.61f*Mathf.Abs(Mathf.Sin(1.634f*s+i*.351f+layer)))*R(.63f,1.293f);
                    float peak=height*rise*(layer==0?1:.58f);
                    if(s==0&&Mathf.Abs(x)<9)peak*=.36f;
                    var end=P(x,peak,last.z);
                    g.Quad(layer==0?back:front,last,end,P(x,-2.71f,last.z),P(last.x,-2.71f,last.z));
                    last=end;
                }
            }
            g.Pop();
        }
    }
    static void Wick(Batch g,Vector3 p,float r,int paper){
        g.Drum(0x743529,p-Up*r*.063f,r*.856f,r*.989f,.113f*r,6);
        g.Drum(paper,p,r,r*1.238f,2.198f*r,6);
        g.Drum(0xffd375,p+Up*r*2.198f,r*1.248f,r*1.244f,.099f*r,6);
        g.Drum(0xfff09b,p-Up*.413f*r,r*.061f,r*.307f,r*.481f,5);
    }
    static void NightCrossing(Batch b,Batch g,Batch flight){
        var moon=P(.4f,9.725f,115.786f);
        Disc(g,0xffdeb0,moon,5.241f,64);
        Inlay(g,0xffce78,moon-Z*.143f,5.533f,.049f,true,64);
        HorizonRanges(g,0x182847,0x09182b,3.28f);
        FarStars(g,0xffe3a1,161);
        for(int side=-1;side<=1;side+=2){
            float angle=side*90;
            b.Push(P(side*21.17f,-2.61f,91),angle,2.882f);
            g.Push(P(side*21.17f,-2.61f,91),angle,2.882f);
            Boat(b,g,P(),1);
            b.Pop();g.Pop();
            for(int i=0;i<4;i++){
                var a=P(side*(17.43f+.741f*i),6.71f+1.6f*i,78.571f+i*8.297f);
                var e=a+P(side*.661f,1.671f,8.315f);
                b.Bar(Beam,a-Up*(9.347f+i*1.59f),a+Up*.513f,.166f);
                for(int j=0;j<6;j++){
                    float t=j/6f,u=(j+1)/6f;
                    var start=Vector3.Lerp(a,e,t)-Up*Mathf.Sin(Mathf.PI*t)*1.821f;
                    var end=Vector3.Lerp(a,e,u)-Up*Mathf.Sin(Mathf.PI*u)*1.821f;
                    b.Bar(Brass,start,end,.043f);
                    if(j%2==1)Wick(g,start-Up*.659f,.306f,0xff9a3e);
                }
            }
            for(int i=0;i<24;i++){
                var p=P(side*R(16.14f,22.69f),R(2.9f,15.11f),R(76.7f,108.6f));
                if(i<12)p=P(side*R(5.76f,17.5f),R(4.47f,18.6f),R(107.63f,113.47f));
                Wick(flight,p,R(.148f,.426f),Pick(0xff8c39,0xffcc67,0xffae44));
            }
        }
    }

    // A curling breaker is a strip with a diminishing radius, picked out
    // by a second crest and airborne spray. All three layers stay offshore.
    static void Counterwave(Batch g,float x,float z,float size,int side){
        g.Push(P(x,0,z),0,size);
        var last=P(0,-2.42f);
        var rim=last+X*side*1.78f;
        for(int i=0;i<=35;i++){
            float t=i/35f;
            Vector3 d=Meridian(-75+432*t);
            d.x*=side;
            var point=P(0,4.891f)+d*(5.621f*(1-t)+.417f);
            var outer=point+d*((1-t)*1.798f+.048f);
            g.Quad(i<15?0x125066:0x19778c,last,point,outer,rim);
            g.Quad(0x69efde,rim-Z*.047f,outer-Z*.047f,
                Vector3.Lerp(outer,point,.113f)-Z*.047f,Vector3.Lerp(rim,last,.113f)-Z*.047f);
            if(i>5&&i<14){
                var s=outer+d*R(.278f,1.299f);
                g.Tri(0x98fff1,s,s+X*.16f,s+d*R(.38f,.866f));
            }
            last=point;rim=outer;
        }
        g.Pop();
    }
    static void ReverseCurrent(Batch b,Batch g,Batch wheel){
        FarStars(g,0x87fff2,139);
        HorizonRanges(g,0x135363,0x093449,2.1f);
        var center=P(0,10.06f,113.18f);
        wheel.root.localPosition=center;
        Disc(g,0x122a40,center+Z*.857f,9.025f,72);
        Disc(g,0x185265,center+Z*.783f,6.974f,64);
        Disc(g,0x113148,center+Z*.716f,4.732f,54);
        for(int j=0;j<4;j++){
            float r=6.881f+j*.94f;
            Inlay(g,j%2==0?0x70efe4:0xefbd65,center+Z*.33f,r,j==3?.138f:.079f,true,72);
        }
        for(int j=0;j<72;j++){
            Vector3 d=Meridian(5*j);
            g.Bar(j%3==0?Cream:0x5da29d,center+d*9.831f,center+d*(j%3==0?10.62f:10.091f),j%3==0?.106f:.051f);
        }
        for(int j=0;j<12;j++){
            var a=Meridian(30*j);
            var t=Meridian(30*j+90);
            var point=a*8.371f;
            wheel.Quad(0xd38849,point-a*.647f,point+t*.287f,point+a*.642f,point-t*.286f);
            wheel.Quad(Cream,point-Z*.057f-a*.309f,point-Z*.057f+t*.148f,
                point-Z*.057f+a*.309f,point-Z*.057f-t*.148f);
            var edge=Meridian(30*j+30);
            wheel.Bar(0x6cd6d9,a*6.541f,edge*6.541f,.043f);
            if(j%3==0){
                wheel.Tri(0x54a8ad,a*1.619f-t*.519f,a*6.29f,a*1.619f+t*.519f);
                wheel.Tri(0xa7f6ea,a*1.623f-Z*.046f,a*6.291f-Z*.046f,a*1.623f-Z*.046f+t*.518f);
            }
        }
        Inlay(wheel,0x8dfaec,P(),6.57f,.055f,true,48);
        Inlay(wheel,Gold,P(),4.334f,.07f,true,44);
        Inlay(wheel,Cream,P(),1.929f,.173f,true,32);
        CompassStar(wheel,-Z*.07f,1.694f,Cream,0);
        for(int s=-1;s<=1;s+=2){
            Counterwave(g,s*15.58f,109.239f,1.211f,s);
            Counterwave(g,s*10.669f,107.281f,.658f,s);
            g.Push(P(19.281f*s,0,90),90*s);
            Counterwave(g,4.11f,0,1.292f,s);
            Counterwave(g,-6.872f,1.593f,.947f,-s);
            g.Pop();
        }
    }

    // Silk panels bow away from each spar. A split in the lower seams
    // opens a negative space that reads even from the southern spawn.
    static void Wreck(Batch b,Batch g,Vector3 p,float yaw,float scale,int crimson){
        b.Push(p,yaw,scale);g.Push(p,yaw,scale);
        b.Bar(0x301c26,P(0,-2.9f),P(.875f,13.7f),.277f);
        b.Bar(0x361a23,P(.751f,13.386f),P(3.42f,15.201f),.237f);
        b.Bar(Brass,P(-4.016f,11.817f),P(3.741f,12.413f),.124f);
        for(int j=0;j<7;j++){
            float h=11.92f-j*1.23f;
            var a=P(-3.824f-.161f*j,h-.261f,-.307f);
            var z=P(3.579f+.127f*j,h+.357f,-.276f);
            b.Bar(Beam,a,z,.09f);
            for(int k=0;k<8;k++){
                if((j*11+k*7)%13==0 || (j>=4&&k==3))continue;
                float u=k*.125f,v=(k+1)*.125f;
                var start=Vector3.Lerp(a,z,u)-Z*Mathf.Sin(u*Mathf.PI)*.934f;
                var end=Vector3.Lerp(a,z,v)-Z*Mathf.Sin(v*Mathf.PI)*.934f;
                int col=j==1||j==5?0xffad63:crimson;
                if(j==6||(j>=3&&k==2))b.Tri(col,start,end,(start+end)*.5f+P(.672f,-R(1.14f,2.327f),-.345f));
                else b.Quad(col,start,end,end+P(.023f,-1.196f,.027f),start+P(-.018f,-1.203f,.025f));
            }
        }
        g.Tri(0xffad5c,P(2.88f,14.903f),P(1.832f,14.022f),P(-2.073f,14.477f));
        b.Bar(Brass,P(.791f,13.726f),P(-5.241f,1.101f),.058f);
        b.Bar(Brass,P(.791f,13.726f),P(3.118f,.41f),.058f);
        b.Pop();g.Pop();
    }
    static void BrokenSails(Batch b,Batch g,Batch silk){
        HorizonRanges(g,0x6a2438,0x301b36,3.29f);
        var sun=P(0,7.092f,115.313f);
        Disc(g,0xff7d39,sun,5.761f,60);
        for(int j=0;j<4;j++){
            var p=sun+P(-1.58f,2.78f*j-2.99f,-.147f);
            g.Tri(0x9e3231,p-X*6,p-X*6+Up*.52f,p+X*10);
        }
        for(int s=-1;s<=1;s+=2){
            Wreck(b,g,P(s*12.213f,-1.244f,109.977f),s*14,s==1?1.51f:1.227f,s==1?0xae2620:0xde4626);
            Wreck(b,g,P(s*21.544f,-.84f,95.173f),s*81,1.597f,0xca3428);
            Wreck(b,g,P(s*19.472f,-1.411f,80.363f),s*118,1.118f,0xbc352b);
            Wreck(b,g,P(s*8.761f,-.43f,68.633f),s*167,1.346f,0xd04c26);
            for(int j=0;j<28;j++){
                Vector3 a=P(R(7.96f,21.136f)*s,R(4.127f,21.672f),R(106.781f,109.1f));
                if(j>13)a=P(s*R(17.869f,21.17f),R(5.12f,18.842f),R(76,104));
                float r=R(.45f,1.76f);
                silk.Tri(Pick(0xff612a,0xffb047,0xf6db89),a,a+P(.18f,.241f,.079f)*r,a+P(-.715f,-.362f,.211f)*r);
            }
        }
    }

    static void DarkMoon(Batch b,Batch g,Batch corona){
        FarStars(g,0xeac8ff,219);
        HorizonRanges(g,0x24102e,0x090b20,3.674f);
        var p=P(.783f,9.69f,113.323f);
        corona.root.localPosition=p;
        Disc(g,0x0d081e,p+Z*.481f,7.673f,84);
        Disc(g,0x020317,p+Z*.283f,7.314f,84);
        Inlay(g,0xff81d3,p+Z*.22f,7.939f,.243f,true,84);
        Inlay(g,0xffcce5,p+Z*.203f,7.786f,.091f,true,84);
        Inlay(g,0xc173ed,p+Z*.149f,8.242f,.048f,true,84);
        // The tiniest remaining shard of the moon is stationary. Only the
        // solar streamers and small satellite beads revolve.
        CompassStar(g,p+Meridian(39)*7.928f-Z*.24f,1.498f,0xffebef,39);
        for(int k=0;k<96;k++){
            float angle=k*3.75f;
            var d=Meridian(angle);
            var a=d*8.312f;
            float extent=(k%12==1?1.879f:.28f)+R(.13f,1.135f);
            corona.Tri(k%5==0?0xffb8ac:0xbc699e,a,Meridian(angle+.768f)*8.308f,a+d*extent);
            if(k%12==0){
                Inlay(corona,0xb177ce,P(),10.266f,.072f,true,7,angle,19.728f);
                CompassStar(corona,d*10.246f,.421f,Cream,angle);
            }
        }
        for(int side=-1;side<=1;side+=2){
            for(int k=0;k<3;k++){
                g.Push(P(20.677f*side,0,77.363f+k*12.756f),side*90);
                var eye=Up*(7.1f+Mathf.Abs(k-1)*2.163f);
                Inlay(g,0xc089d2,eye,3.34f,.122f,true,40,29,271);
                Inlay(g,0xe7bd81,eye,3.671f,.059f,true,28,74,192);
                CompassStar(g,eye+P(-.36f,.129f),1.038f,0xf9adcc,18*k);
                g.Pop();
            }
        }
    }

    static void DawnBird(Batch g,Vector3 p,float scale,float yaw){
        g.Push(p,yaw,scale);
        for(int s=-1;s<=1;s+=2){
            var wing=P(-.139f,.273f,s*.628f);
            var tip=P(-.682f,.477f,s*1.340f);
            g.Quad(0xffe0ae,P(.151f),wing,wing-X*.402f,P(-.351f,-.114f));
            g.Tri(0x783843,wing,tip,wing-X*.42f);
        }
        g.Tri(Cream,P(.799f,.081f),P(-.614f,.046f),P(-.194f,-.21f));
        g.Tri(0x492135,P(.531f,.112f),P(.518f,-.011f),P(1.048f,.018f));
        g.Pop();
    }
    static void ReturningSun(Batch b,Batch g,Batch cranes){
        var dawn=P(0,6.82f,115.45f);
        Disc(g,0xffefa8,dawn,6.424f,72);
        Inlay(g,0xffcd62,dawn-Z*.048f,6.712f,.084f,true,72);
        for(int j=0;j<19;j++){
            float angle=8.1f+j*9.115f;
            var a=Meridian(angle)*7.036f;
            g.Tri(j%2==0?0xffcb67:0xffe29f,dawn+a,dawn+Meridian(angle+1.41f)*7.036f,
                dawn+Meridian(angle+.706f)*(j%2==0?10.921f:8.487f));
        }
        HorizonRanges(g,0xb85a43,0x603242,4.81f);
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<4;j++){
                var p=P(21.148f*s,-2.461f,72.27f+j*10.62f);
                float size=1.52f+j*.327f;
                b.Push(p,90*s,size);g.Push(p,90*s,size);
                Boat(b,g,P(),1);
                for(int k=-1;k<=1;k+=2)Wick(g,P(.991f*k,.727f),.084f,0xffcb67);
                b.Pop();g.Pop();
            }
            for(int j=0;j<9;j++){
                var point=P(s*(2.631f+j*1.863f),10.86f+R(-1.4f,1.5f)+.317f*j,109.43f-R(0,2));
                DawnBird(cranes,point,R(.49f,1.018f),s==1?-49:-114);
            }
            // A low, thin edge of sunlight across the outside of the rails.
            for(int k=0;k<3;k++){
                var a=P(s*(16.3f+k*1.2f),-.521f,69);
                for(int j=0;j<12;j++){
                    var pos=a+Z*(2.791f*j)+X*R(-.452f,.533f);
                    g.Bar(0xffc75c,pos,pos+Z*R(.711f,2.343f),.069f);
                }
            }
            for(int j=0;j<24;j++){
                var pos=P(R(17.637f,22.77f)*s,R(1.686f,12.73f),R(72,108));
                var u=P(.29f,.111f,.14f)*R(.29f,1.218f);
                cranes.Tri(0xffdd68,pos,pos+u,pos+P(.063f,.129f,-.166f));
            }
        }
    }
}

