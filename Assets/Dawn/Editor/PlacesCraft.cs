using UnityEngine;
using UnityEngine.Rendering;

public static partial class Places
{
    const int Soot=0x1a2730, Ink=0x21373d, Slate=0x475759, Stone=0x728784, Clay=0x9b6c4c,
        Cedar=0x743e26, Beam=0x42281f, Rope=0xbf8d4c, Red=0xb43d20, Scarlet=0xe45423, Gold=0xe7ac4e,
        Brass=0xba7736, Cream=0xffe6a9, Leaf=0xb2bd48, Reed=0x85a441, Jade=0x43c991, Deep=0x114745,
        Turquoise=0x61f5cd, Blue=0x396667, Bark=0x3e3930, Pine=0x326752;
    static int WoodTone()=>Pick(0x71422b,0x824c2f,0x754730,0x8c5735,0x804d34);
    static int Green()=>Pick(0x235e48,0x1c5445,0x4f8244,0x4c893d,0x699a45);
    static int Honey()=>Pick(0xe18f27,0xedae38,0xb85d22,0xbc771d,0xecc148);
    static int Rock()=>Pick(0x475856,0x40575c,0x3a5052,0x385054,0x576666);
    static int Crawl()=>Pick(0x6c8139,0x4a693d,0x235443);
    static void SaveMesh(Transform root,Mesh mesh,bool glow){
        mesh=Forge.Save(mesh);
        var piece=Root(root,mesh.name).gameObject;
        piece.AddComponent<MeshFilter>().sharedMesh=mesh;
        var mr=piece.AddComponent<MeshRenderer>();
        mr.sharedMaterial=glow?Forge.glow:Forge.lit;
        mr.shadowCastingMode=ShadowCastingMode.Off;
        mr.receiveShadows=false;
        mr.lightProbeUsage=LightProbeUsage.Off;
        mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
    }
    static void Platform(Batch b,Vector3 top,float width,float depth,bool wood,bool border=false){
        b.Box(wood?Beam:Ink,top-Up*.19f,width,.32f,depth);
        b.Block(top-Up*.2f,P(width,.4f,depth));
        int n=Mathf.CeilToInt(depth/(wood?.36f:1.7f));
        int m=Mathf.CeilToInt(width/(wood?4.4f:2.1f));
        float h=depth/n,w=width/m;
        for(int i=0;i<n;i++){
            float x=-width*.5f;
            for(int j=0;j<m;j++){
                float right=j==m-1?width*.5f:(j+1)*w-width*.5f+((i%2==0?.11f:-.11f)+R(-.06f,.06f))*w;
                var pos=top+P((x+right)*.5f,-.041f,(i+.5f)*h-depth*.5f);
                b.grain=wood?Grain.Deck:Grain.Path;
                b.Box(wood?WoodTone():Rock(),pos,right-x-.014f,.08f,h-.015f);
                b.grain=Grain.Auto;
                if(wood&&i%3==1)for(int k=-1;k<=1;k+=2)b.Box(Brass,pos+P(k*((right-x)*.5f-.13f),.042f,0),.046f,.01f,.046f,45);
                x=right;
            }
        }
        if(border)for(int i=-1;i<=1;i+=2){
            b.Box(wood?Cedar:Stone,top+X*i*(width*.5f-.095f),.19f,.08f,depth);
            b.Box(wood?Cedar:Stone,top+Z*i*(depth*.5f-.095f),width,.08f,.19f);
        }
    }
    static void Rail(Batch b,Vector3 a,Vector3 z,bool wall=true,int color=Beam,float h=1){
        var vec=z-a;
        int n=Mathf.CeilToInt(vec.magnitude/2.25f);
        for(int i=0;i<=n;i++){
            Vector3 p=a+vec*(i/(float)n);
            b.Box(color,p+Up*.54f*h,.19f,1.1f*h,.19f);
            b.Box(Brass,p+Up*1.05f*h,.21f,.07f,.21f);
            b.Box(Ink,p+Up*1.12f*h,.25f,.06f,.25f);
        }
        for(int j=0;j<2;j++){
            float y=(.39f+.5f*j)*h;
            b.Bar(color,a+Up*y,z+Up*y,j==0?.09f:.14f);
        }
        if(wall)b.Block((a+z)*.5f+Up*1.4f,P(.19f,2.8f,vec.magnitude+.12f),Mathf.Atan2(vec.x,vec.z)*Mathf.Rad2Deg);
    }
    static void Fence(Batch b,float x1,float z1,float x2,float z2,float y=0) => Rail(b,P(x1,y,z1),P(x2,y,z2));
    static void Wall(Batch b,float x1,float z1,float x2,float z2,float y=0,float height=4){
        var v=P(x2-x1,0,z2-z1);
        b.Block(P((x1+x2)*.5f,y+height*.5f,(z1+z2)*.5f),P(.25f,height,v.magnitude+.12f),Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg);
    }
    static void Grass(Batch b,Vector3 p,float r,int n,bool floral=false){
        for(int i=0;i<n;i++){
            Vector3 dir=Turn(R(0,360)),a=p+dir*R(0,r);
            Vector3 side=Vector3.Cross(Up,dir)*R(.045f,.1f);
            float h=R(.13f,.45f);
            var tip=a+dir*h*.57f+Up*h;
            b.Tri(i%3==0?Leaf:Green(),a-side,a+side,tip,true);
            if(floral&&i%4==0)b.Stone(i%8==0?Cream:Gold,tip,.046f,.08f,.046f);
        }
    }
    static void Shrub(Batch b,Vector3 p,float size){
        b.Stone(Rock(),p,size,size*.89f,size,R(0,2));
        b.Stone(Green(),p+Up*size*.48f,size*.96f,size*.49f,size*.94f,R(0,2));
        for(int i=0;i<4;i++){
            Vector3 a=p+Turn(i*90+R(0,45))*size*.72f;
            b.Stone(Green(),a,size*.67f,R(.44f,.87f)*size,size*.7f);
            if(i==0)Grass(b,a+Up*size*.57f,size*.58f,10);
        }
    }
    static void Leaves(Batch b,Vector3 center,float width,float depth,int count,bool air=false){
        for(int i=0;i<count;i++){
            Vector3 p=center+P(R(-width,width),air?R(.25f,6):R(.012f,.022f),R(-depth,depth)),d=Turn(R(0,360))*R(.06f,.145f);
            Vector3 side=Vector3.Cross(d,Up)*.46f,mid=p+side;
            b.Quad(i%4==0?Leaf:Honey(),p+d,mid,p-d,p-side+(air?Up*.1f:Up*.003f),air);
        }
    }
    static void Vine(Batch b,Vector3 a,Vector3 z,bool flowering=false){
        int n=Mathf.Max(2,Mathf.CeilToInt((a-z).magnitude/.34f)); Vector3 prev=a;
        float sway=R(.09f,.37f);
        for(int i=1;i<=n;i++){
            Vector3 p=Vector3.Lerp(a,z,i/(float)n)+X*Mathf.Sin(i*.59f)*sway;
            b.Pipe(Deep,prev,p,.027f,.023f,4,false);
            var d=Turn(i*143);Vector3 edge=Vector3.Cross(Up,d)*.08f;
            b.Tri(flowering&&i%4==0?Gold:Green(),p+edge,p-edge,p+d*.22f-Up*.21f,true);
            prev=p;
        }
    }
    static void Tree(Batch b,Vector3 p,float height,float r,bool yellow=false,bool far=false){
        int bark=far?0x193938:Bark;
        float az=R(0,360);Vector3 side=Turn(az);
        var elbow=p+side*r*.66f+Up*height*.43f;var crook=elbow-side*r*1.18f+Up*height*.32f;
        b.Pipe(bark,p-Up,elbow,r*1.34f,r*.81f,8,false);
        b.Pipe(bark,elbow,crook,r*.84f,r*.47f,7,false);
        if(!far)for(int k=0;k<5;k++){
            Vector3 dir=Turn(az+k*72);
            var mid=p+dir*r*R(1.25f,1.85f)+Up*r*.29f;
            b.Pipe(bark,p+Up*r*2,mid,r*.52f,r*.4f,6,false);
            b.Pipe(bark,mid,p+dir*r*R(2.1f,3.9f)-Up*.11f,r*.41f,.04f,6,false);
        }
        int n=far?3:6;
        for(int k=0;k<n;k++){
            Vector3 start=k<2?elbow:crook;
            Vector3 dir=Turn(az+k*138);
            Vector3 mid=start+dir*height*R(.09f,.22f)+Up*height*R(.085f,.178f);
            Vector3 tip=mid+dir*height*R(.04f,.16f)+Up*height*R(.03f,.14f);
            b.Pipe(bark,start,mid,r*.47f,r*.27f,6,false);
            b.Pipe(bark,mid,tip,r*.28f,r*.074f,5,false);
            float size=height*R(.145f,.284f);
            // Preserve the old seed sequence: some branches share a batch
            // with the walkable sets and conditional garden state.
            int tint=yellow?Honey():far?Deep:Green();
            float tilt=R(0,2);
            DawnAtelier.Leaf(b.root,b.At(tip),size*bScale(b)*1.19f,yellow?1:0,far);
            b.Stone(tint,tip,size*.46f,size*.21f,size*.391f,tilt);
            if(far)continue;
            b.Stone(yellow?Honey():Green(),tip+P(size*.29f,size*.13f,size*.18f),size*.395f,size*.19f,size*.34f);
            b.Stone(yellow?Honey():Green(),tip+P(-size*.31f,size*.189f,-size*.11f),size*.291f,size*.20f,size*.306f);
            for(int j=0;j<13;j++){
                float s=R(.12f,.35f)*size*.36f;
                var a=tip+Turn(j*28f)*size*.83f;
                Vector3 d=Turn(j*137)*s;
                b.Tri(yellow?Honey():Green(),a+d,a-d,a-Vector3.Cross(Up,d)*.9f-Up*s*.63f,true);
            }
            if(k<2&&!yellow)Vine(b,mid,mid-Up*R(1.1f,3.4f));
        }
    }
    static void RopeCord(Batch b,Vector3 a,Vector3 z,float sag,bool tags=true){
        int n=Mathf.Max(6,Mathf.CeilToInt((z-a).magnitude/.38f));Vector3 prev=a;
        for(int i=1;i<=n;i++){
            float f=i/(float)n;Vector3 pt=Vector3.Lerp(a,z,f)-Up*4*sag*f*(1-f);
            b.Pipe(Rope,prev,pt,.035f,.035f,5,false);
            if(tags&&i%2==1){
                Vector3 d=(z-a).normalized*.066f;
                b.Quad(i%4==1?Cream:Scarlet,pt-d,pt+d,pt+1.55f*d-Up*.28f,pt-.45f*d-Up*.28f,true);
            }prev=pt;
        }
    }
    static void Light(Batch b,Batch g,Vector3 p,float size=1,bool hanging=false,bool active=true){
        b.Push(p,0,size);g.Push(p,0,size);
        int iron=active?Brass:Slate;
        if(!hanging){
            b.Drum(Slate,P(),.35f,.27f,.19f,6);b.Drum(Ink,Up*.19f,.154f,.11f,.49f,6);
            b.Drum(Slate,Up*.68f,.17f,.29f,.09f,6);
        }
        b.Drum(Ink,Up*.77f,.29f,.32f,.09f,8);
        b.Drum(iron,Up*.86f,.254f,.254f,.034f,8);
        g.grain=Grain.Paper;
        g.Drum(active?0xffc959:0x354546,Up*.894f,.235f,.235f,.456f,8);
        g.grain=Grain.Auto;
        for(int i=0;i<8;i++) b.Box(Ink,Turn(i*45)*.234f+Up*1.115f,.026f,.46f,.026f);
        b.Drum(iron,Up*1.35f,.28f,.28f,.057f,8);
        b.Drum(Ink,Up*1.4f,.405f,.084f,.214f,8);
        b.Stone(iron,Up*1.69f,.069f,.113f,.069f);
        if(hanging){
            b.Stone(Scarlet,Up*.66f,.07f,.12f,.07f);
            b.Drum(Red,Up*.27f,.064f,.022f,.33f,6);
        }
        b.Pop();g.Pop();
    }
    static void Bell(Batch b,Batch g,Vector3 p,float scale,bool lit=true){
        b.Push(p,0,scale);g.Push(p,0,scale);
        b.Drum(0x694623,Up*.05f,.58f,.465f,.31f,16);
        b.Drum(0x927448,Up*.36f,.47f,.39f,.61f,16);
        b.Drum(0x947644,Up*.97f,.39f,.255f,.21f,16);
        b.Drum(Brass,Up*1.18f,.27f,.14f,.11f);
        b.Ring(Brass,Up*1.32f,.115f,.035f,12,true);
        b.Drum(Brass,P(),.586f,.586f,.093f,16);
        b.Drum(Gold,Up*.205f,.537f,.537f,.025f,16);
        b.Drum(Gold,Up*.90f,.418f,.418f,.042f,16);
        b.Drum(Ink,Up*-.01f,.548f,.548f,.01f,16);
        for(int j=0;j<12;j++){
            Vector3 d=Turn(j*30);
            b.Stone(Brass,d*.433f+Up*.637f,.075f,.117f,.078f);
            if(j%3==0&&lit)g.Stone(Cream,d*.5f+Up*.64f,.04f,.069f,.04f);
        }
        b.Stone(Gold,Up*-.085f,.096f,.14f,.096f);
        b.Drum(Red,Up*-.55f,.067f,.031f,.395f,8);
        b.Pop();g.Pop();
    }
    // Layered eaves with ascending tips, tiled fascia and exposed red brackets.
    static void Roof(Batch b, Vector3 p,float w,float d,float rise,int tile=Ink) {
        b.Push(p);
        int n=10;
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<n;j++){
                float x=j*2f/n-1,t=(j+1)*2f/n-1;
                float a=rise*.34f*Mathf.Pow(x,6),c=rise*.34f*Mathf.Pow(t,6);
                var u=P(x*w*.5f,a,s*d*.5f);var v=P(t*w*.5f,c,s*d*.5f);
                var q=P(t*w*.43f,rise*.33f+c*.47f,s*d*.23f);
                var r=P(x*w*.43f,rise*.33f+a*.47f,s*d*.23f);
                var h=P(t*w*.311f,rise,0);var k=P(x*w*.311f,rise,0);
                b.grain=Grain.Roof;
                b.Quad(tile,u,v,q,r,true);b.Quad(tile,r,q,h,k,true);
                b.grain=Grain.Auto;
                b.Bar(Soot,u,v,.18f);b.Bar(Gold,u-Up*.105f,v-Up*.105f,.045f);
                b.Pipe(Blue,u,r,.039f,.04f,5,false);
                b.Pipe(Blue,r,k,.038f,.04f,5,false);
            }
            var l=P(w*.5f*s,.34f*rise,-d*.5f);
            var h1=P(w*.43f*s,.49f*rise,-d*.23f);
            var h2=P(h1.x,h1.y,-h1.z);var l2=P(l.x,l.y,-l.z);
            var h3=P(w*.311f*s,rise,0);
            b.grain=Grain.Roof;
            b.Quad(tile,l,l2,h2,h1,true);b.Tri(tile,h1,h2,h3,true);
            b.grain=Grain.Auto;
            b.Bar(Soot,l,l2,.18f);
            b.Bar(Gold,l-Up*.105f,l2-Up*.105f,.036f);
            b.Bar(Blue,h3,h3+P(.33f*s,.23f,0),.21f);
            for(int k=-1;k<=1;k+=2){
                Vector3 corner=P(l.x,l.y,l.z*k);
                b.Bar(Blue,corner,corner+P(s*.18f,.24f,-k*.17f),.13f);
                b.Stone(Gold,corner+P(s*.18f,.317f,-k*.17f),.067f,.137f,.067f);
            }
        }
        b.Box(Blue,Up*rise,w*.66f,.225f,.23f);
        b.Box(Cedar,Up*-.104f,w*.815f,.174f,d*.71f);
        b.Box(Red,Up*-.295f,w*.79f,.24f,d*.64f);
        b.Pop();
    }
    static void Gate(Batch b,Batch g,Vector3 p,float w,float height,bool lights=true){
        b.Push(p);g.Push(p);
        for(int s=-1;s<=1;s+=2){
            Vector3 x=X*w*s*.5f;
            b.Drum(Slate,x,.384f,.337f,.57f,8);
            b.Drum(Red,x+Up*.57f,.206f,.188f,height-.6f,10);
            b.Drum(Gold,x+Up*.58f,.24f,.24f,.071f,10);
            b.Drum(Beam,x+Up*(height-.77f),.245f,.245f,.49f,10);
            b.Box(Cedar,x+Up*(height-.44f),1.05f,.23f,.76f);
            b.Bar(Red,x+Up*(height-1.37f),x+P(-.73f*s,height-.58f,0),.157f);
            if(lights){
                var pt=x+P(.44f*s,height-2.15f,-.42f);
                Light(b,g,pt,.87f,true);b.Bar(Rope,pt+Up*1.44f,pt+Up*1.96f,.035f);
            }
            b.Block(x+Up*height*.5f,P(.45f,height,.45f));
        }
        b.Box(Red,Up*(height-.72f),w+1.89f,.26f,.32f);
        RopeCord(b,P(-w/2,height-.78f,-.18f),P(w/2,height-.78f,-.18f),.38f);
        Roof(b,Up*height,w+2.41f,2.18f,1.12f);g.Pop();b.Pop();
    }
}
