using UnityEngine;

public static partial class BladeArt
{
    static readonly int[] Heart={0x64ffd3,0x91eeac,0x66eeff,0xff953c,0xeee2ff,0x94aaff,0xffca64,0xfffba9,0xf87445};
    static readonly int[] Rim={Jade,Gold,0x4c8ad9,Rust,0xa28ade,0x745edd,Ember,0x64ffe2,Rust};

    // A tapering strip follows a helix instead of stretching a camera-facing
    // quad. Its local z is normalised to the distance swept by the projectile.
    static void Braid(Shape m,float a,float twist,float r0,float r1,float z0,float z1,
        float broad,int gold,int teal,int steps=16)
    {
        Vector3 last=default,edge=default,mid=default;
        for(int j=0;j<=steps;j++){
            float f=(float)j/steps, radius=Mathf.Lerp(r0,r1,f);
            float turn=a+twist*f,z=Mathf.Lerp(z0,z1,f);
            float w=Mathf.Sin(Mathf.PI*f)*broad;
            var p=At(radius,turn,z);
            var h=At(radius+w*.3f,turn,z+.11f*w);
            var q=At(radius+w,turn,z-.32f*w);
            if(j>0)
            {
                m.Quad(last,p,h,mid,gold);m.Quad(mid,h,p,last,gold);
                m.Quad(mid,h,q,edge,teal);m.Quad(edge,q,h,mid,teal);
            }
            last=p;edge=q;mid=h;
        }
    }
    static void Spark(Shape m,Vector3 p,float r,int color)
    {
        m.Leaf(p-P(0,r*1.5f),p+P(0,r*1.5f),r*.32f,r*.17f,Pearl,color);
        m.Leaf(p-P(r,0),p+P(r,0),r*.28f,r*.18f,color,Pearl);
    }
    static Mesh FocusShape(int id)
    {
        var m=new Shape();int c=Heart[id],e=Rim[id];
        if(id==0) // Three veins branch out along the sharpened edge.
        {
            for(int s=-1;s<=1;s+=2)
            for(int j=0;j<4;j++){
                float y=j*.117f-.218f;
                Vector3 p=P(.036f*s,y,-.014f);
                m.Leaf(p,p+P(s*(.088f-j*.015f),.139f,.03f),.016f,.009f,c,e);
                m.Rod(p,p+P(s*.052f,.148f,0),.004f,.001f,Sand,4);
            }
            Spark(m,P(0,.338f),.047f,c);
        }
        if(id==1)for(int j=0;j<5;j++){
            float a=72*j;
            Braid(m,a,89,.185f,.273f,.035f,-.043f,.021f,c,e);
            m.Leaf(At(.257f,a),At(.314f,a+21,.03f),.017f,.009f,Pearl,c);
        }
        if(id==2)for(int j=0;j<3;j++){
            Braid(m,j*120,207,.197f,.09f,-.148f,.167f,.023f,Foam,Tide);
            var p=At(.20f,j*120);
            m.Leaf(p-At(.04f,j*120+90),p+At(.061f,j*120+90),.019f,.018f,c,e);
        }
        if(id==3)for(int s=-1;s<=1;s+=2){
            for(int j=0;j<4;j++){
                Vector3 p=P(s*(.18f+j*.031f),.12f,-.131f);
                m.Leaf(p,p+P(s*.039f,.14f+.08f*Mathf.Sin(j*4),.11f),.019f,.021f,c,e);
                m.Rod(P(s*.225f,j*.074f-.159f,-.172f),p,.004f,.007f,Sand,4);
            }
            m.Rod(P(.304f*s,0,0),P(.32f*s,0,0),.145f,.12f,c);
        }
        if(id==4){ // Nocked arrow, with its origin on the centre of the bowstring.
            m.Rod(Vector3.zero,P(0,0,.756f),.007f,.011f,c);
            m.Rod(P(0,0,.673f),P(0,0,.825f),.022f,.001f,Pearl,5);
            for(int s=-1;s<=1;s+=2){
                m.Rod(P(.035f*s,0,.012f),P(0,0,.191f),.015f,.001f,e,4);
                Braid(m,s*90,295,.001f,.048f,.26f,.727f,.008f,Pearl,c);
            }
        }
        if(id==5)for(int j=0;j<3;j++){
            Vector3 p=P(0,-.25f);
            for(int i=0;i<8;i++)
            {
                var q=Quaternion.AngleAxis(j*120+22*i,Vector3.up)*P(i==7?0:.038f+.057f*(i%2),-.19f+i*.073f);
                m.Rod(p,q,.008f,.004f,i%2==0?c:Pearl,4);
                if(i==3)m.Rod(q,q+P(.073f,.048f,.08f),.004f,.001f,e,4);
                p=q;
            }
        }
        if(id==6)for(int i=0;i<7;i++){
            var p=Quaternion.Euler(0,i*360f/7,0)*P(.184f,.06f*Mathf.Cos(i*4));
            m.Rod(p-P(0,.029f),p+P(0,.024f),.015f,.024f,c,6);
            m.Rod(p-P(0,.032f),p-P(0,.095f),.007f,.001f,e,4);
            Spark(m,p+P(0,.043f),.021f,Sand);
        }
        if(id==8){ // Low focus, a broken red seal instead of a ready chime.
            for(int i=0;i<4;i++)m.Ring(Vector3.zero,.131f,.013f,i*90,i*90+76,c,10);
            m.Leaf(P(-.084f,-.084f),P(.084f,.084f),.018f,.015f,c,Sand);
        }
        return m.Mesh("蓄势"+id);
    }

    static Mesh WakeShape(int id)
    {
        var m=new Shape();int c=Heart[id],e=Rim[id];
        if(id==5) // Lightning travels as branching polylines along a shared root.
        {
            for(int i=0;i<3;i++){
                Vector3 p=Vector3.zero;
                for(int j=1;j<=13;j++){
                    Vector3 q=At(j==13?0:.089f+.038f*(j%3),j*66+120*i,j/13f);
                    m.Rod(p,q,.009f,.006f,j%2==0?c:Pearl,4);
                    if((j+i)%4==0){
                        Vector3 r=q+At(.24f,j*53,.038f);
                        m.Rod(q,r,.008f,.004f,c,4);
                        m.Rod(r,r+At(.15f,j*70,.074f),.005f,.001f,e,4);
                    }
                    p=q;
                }
            }
        }
        else
        {
            int n=id==2 ? 3:id==6?5:2;
            for(int j=0;j<n;j++){
                float a=360f*j/n;
                float r=id==1?.27f:id==3?.43f:id==4?.056f:.131f;
                float spin=id==1?117:id==2?285:id==3?51:id==4?158:235;
                Braid(m,a,spin,r,r*.35f,0,1,id==4?.021f:.042f,Pearl,c);
                Braid(m,a+21,spin*.91f,r*.77f,r*.42f,.08f,.97f,.016f,c,e,12);
                for(int k=0;k<5;k++){
                    float t=(k+1)/6f, angle=a+spin*t;
                    var p=At(r*(1.16f-t*.4f),angle,t);
                    m.Rod(p,p+At(.034f,angle,-.065f),.012f,.001f,j%2==0?c:e,4);
                }
            }
        }
        return m.Mesh("飞迹"+id);
    }

    // Contact flowers expand in the attack plane, with real depth extending
    // toward the camera. Their centre remains open to preserve enemy tells.
    static Mesh FlowerShape(int id)
    {
        var m=new Shape();int c=Heart[id],e=Rim[id];
        int count=id==0?4:id==1?5:id==2?6:id==3?8:id==4?2:id==5?5:id==6?7:8;
        for(int i=0;i<count;i++){
            float a=i*360f/count;
            if(id==0){
                m.Leaf(At(.073f,a),At(.61f,a+6,-.138f),.031f,.026f,Foam,c);
                m.Leaf(At(.132f,a+11),At(.417f,a+18,-.167f),.022f,.02f,Sand,Gold);
            }
            if(id==1)Braid(m,a,94,.158f,.437f,0,-.37f,.056f,c,Foam);
            if(id==2){
                var p=At(.17f,a);var q=At(.397f,a,-.393f);
                m.Rod(p,q,.066f,.001f,c,5);
                m.Rod(p,At(.44f,a+11,-.187f),.042f,.001f,Pearl,5);
                m.Rod(p,At(.285f,a-14,-.431f),.029f,.001f,Tide,4);
            }
            if(id==3){
                var p=At(.37f,a,-(i%3)*.112f);
                m.Rod(p,p+At(.134f,a,-.117f),.065f,.035f,e,4);
                m.Rod(p,p+At(.128f,a,-.149f),.049f,.003f,c,4);
                m.Rod(At(.12f,a+11),At(.725f,a+11,-.21f),.026f,.001f,Sand,4);
            }
            if(id==4){
                Braid(m,a,167,.24f,.42f,0,-.13f,.087f,Pearl,c,24);
                m.Leaf(At(.059f,a+45),At(.633f,a+45,-.12f),.016f,.021f,c,Pearl);
                m.Leaf(At(.044f,a-45),At(.63f,a-45,-.12f),.014f,.022f,Moon,e);
            }
            if(id==5){
                var p=At(.039f,a);
                for(int k=0;k<5;k++){
                    var q=At(.112f+.093f*k,a+22*(k%2),-.073f*k);
                    m.Rod(p,q,.023f-k*.004f,.021f-k*.004f,k%2==0?c:Pearl,4);
                    p=q;
                }
            }
            if(id==6){
                m.Leaf(At(.146f,a),At(.497f,a+28,-.211f),.054f,.026f,Sand,Ember);
                Spark(m,At(.55f,a+34),.054f,c);
            }
            if(id==7){
                m.Ring(At(0,0,-.131f),.48f,.012f,a,a+33,Foam,10);
                m.Leaf(At(.287f,a),At(i%2==0?.734f:.56f,a,-.101f),.027f,.02f,c,Pearl);
                m.Leaf(At(.356f,a+22),At(.577f,a+22,-.083f),.022f,.019f,Gold,Sand);
            }
            Spark(m,At(.348f,a+19,-.24f),.048f,c);
        }
        return m.Mesh("实击"+id);
    }
    static MeshFilter Socket(Transform parent,string name,Mesh initial)
    {
        var t=Piece(parent,name,initial,true);t.gameObject.SetActive(false);
        return t.GetComponent<MeshFilter>();
    }
    static void Depth(Blade b,Transform root)
    {
        b.petals=new Mesh[8];b.wakes=new Mesh[6];b.forms=new Mesh[8];
        for(int j=0;j<8;j++){
            b.petals[j]=FlowerShape(j);
            b.forms[j]=FocusShape(j==7?8:j);
            if(j<6)b.wakes[j]=WakeShape(j+1);
        }
        b.bloom=Socket(b.hand,"蓄势",b.forms[0]);
        b.pathsFX=new MeshFilter[4];b.impacts=new MeshFilter[4];
        for(int j=0;j<4;j++){
            b.pathsFX[j]=Socket(root,"尾流"+j,b.wakes[0]);
            b.impacts[j]=Socket(root,"实击"+j,b.petals[0]);
        }
        b.orbit=Socket(root,"灯阵",b.forms[6]);
        b.ripple=Socket(root,"回火",b.petals[6]);
    }
}
