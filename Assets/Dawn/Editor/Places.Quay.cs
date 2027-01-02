using UnityEngine;
using TMPro;

public static partial class Places
{
    // The centre and the lower steps are kept free of colliders and seats.
    // The landing at x=12 is deliberately flat for a native invite portal.
    static void Quay(Ramble lake)
    {
        var t=lake.land.transform;
        var b=new Batch(t,"云栖渡 · 水榭");var g=Glow(b);
        var p=P(0,5,-52);
        b.Box(Cedar,p-Up*.09f,31,.27f,13,0,true);
        b.grain=Grain.Deck;
        for(int j=-12;j<=12;j++)
            b.Box(WoodTone(),p+P(0,.046f,j*.518f),30.92f,.026f,.503f);
        b.grain=Grain.Auto;
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<3;j++)
            {
                var pillar=p+P(s*4.57f,0,-5.62f+j*5.59f);
                b.Drum(Red,pillar,.195f,.155f,4.51f,10);
                b.Block(pillar+Up*1.9f,P(.39f,3.8f,.39f));
                foreach(float y in new[]{.04f,.3f,3.86f,4.32f})b.Drum(Brass,pillar+Up*y,.23f,.23f,.081f);
                for(int dir=-1;dir<=1;dir+=2)b.Bar(Cedar,pillar+Up*3.41f,pillar+P(dir*1.2f,4.31f,0),.16f);
                b.Box(Soot,pillar+Up*4.46f,2.42f,.28f,.42f);
                Light(b,g,pillar+P(-s*.69f,1.67f,-.08f),1.46f,true);
                b.Pipe(Rope,pillar+P(-s*.69f,3.57f,-.08f),pillar+P(-s*.69f,4.41f,-.08f),.018f);
            }
            b.Box(Cedar,p+P(s*4.57f,4.18f,0),.34f,.32f,13.85f);
        }
        Roof(b,p+Up*4.52f,13,15,2.4f,0x225061);
        for(int j=0;j<3;j++)b.Box(Cedar,p+P(0,4.41f,-5.62f+j*5.59f),12.73f,.32f,.4f);
        lake.tables=new TextMeshProUGUI[6];BuildWicks(lake);
        for(int i=0;i<6;i++)
        {
            int s=i<3?-1:1;
            var desk=p+P(7.08f*s,.069f,4.36f-(i%3)*4.32f);
            var table=new Batch(Root(t,"候船桌 · "+(i+1),desk,s*90));
            table.Drum(Slate,P(),.81f,.72f,.13f,12);
            table.Drum(Red,Up*.12f,.532f,.39f,.6f,12);
            table.Drum(Brass,Up*.28f,.544f,.496f,.06f,12);
            table.Drum(Beam,Up*.727f,.97f,1,.13f,24);
            table.Drum(0x125455,Up*.86f,.94f,.94f,.038f,24);
            table.Ring(Gold,Up*.903f,.88f,.025f,24);
            table.Ring(Rope,Up*.903f,.52f,.025f,24);
            table.Block(Up*.46f,P(1.36f,.89f,1.36f));
            Dinghy(table,lake,i);
            Tag(table,830+i,Up*1.144f,P(1.9f,.77f,1.9f),"组队 "+(i+1));
            Forge.Sign(table.root,table.root.TransformPoint(P(0,1.894f,.15f)),(i+1)+" · 0/4",1.06f,s*90);
            lake.tables[i]=table.root.GetComponentInChildren<TextMeshProUGUI>(true);
            table.Flush();
        }
        var drop=p+P(12.23f,.075f,-1.28f);
        for(int i=0;i<4;i++){
            float a=45+i*90;
            b.Box(0xeaa444,drop+Turn(a)*2.37f,3.36f,.012f,.061f,a+90);
        }
        b.Ring(Brass,drop,1.906f,.017f,40);
        g.Ring(0xeac070,drop,.86f,.014f,24);
        var info=drop+P(-1.72f,0,3.25f);
        Light(b,g,info,1.25f);Tag(b,865,info+Up*1.13f,P(1.07f,1.67f,1.07f),"私人实例");
        var home=p+P(-3.27f,.06f,-.49f);
        Bell(b,g,home,.89f);
        Tag(b,800,home+Up*.72f,P(1.39f,1.412f,1.35f),"回驿");
        var sun=p+P(3.26f,.064f,-.49f);
        Light(b,g,sun,1.25f);Tag(b,855,sun+Up*1.29f,P(1,1.87f,1),"时辰");
        for(int s=-1;s<=1;s+=2)
        {
            Rail(b,p+P(s*3,0,-6.35f),p+P(s*15.1f,0,-6.35f),false);
            for(int j=0;j<5;j++)Light(b,g,p+P(s*(4+j*2.67f),.01f,-6.26f),.91f);
        }
        for(int j=0;j<3;j++){
            Vector3 at=p+P(-12.2f,0,-3.87f+j*4.08f);
            b.Box(Beam,at+Up*.44f,3.1f,.16f,.69f);
            for(int s=-1;s<=1;s+=2)b.Box(Red,at+P(1.2f*s,.22f,0),.21f,.431f,.56f);
            for(int k=0;k<3;k++)b.Box(k%2==1?0x28616b:0x922518,at+P(k-1,.544f,0),.72f,.096f,.585f);
        }
        b.Flush();g.Flush();
        lake.landing=t.TransformPoint(p+P(0,.175f,.44f));
    }

    static void DeltaDoor(Quest q)
    {
        // The bell, beginner post and old gates retain their sight lines.
        var b=new Batch(q.camp,"通往云栖泽");var g=Glow(b);
        var p=P(5.77f,0,.44f);
        b.Drum(0x28545a,p,.77f,.55f,.31f);
        b.Drum(Brass,p+Up*.31f,.57f,.631f,.08f);
        b.Drum(Ink,p+Up*.39f,.53f,.64f,.3f);
        b.Ring(Gold,p+Up*.718f,.681f,.049f,24);
        b.Ring(Brass,p+Up*.721f,.52f,.025f,24);
        b.Push(p,-45);g.Push(p,-45);
        for(int j=0;j<3;j++)
        {
            var x=P(.317f*(j-1),.68f,.065f*j);
            float h=j==1?.84f:.484f;
            b.Stone(0x24514a,x+Up*h*.43f,.178f,h*.72f,.172f);
            g.Stone(0xfca33f,x+Up*h*1.05f,.09f,.122f,.092f);
        }
        g.Ring(0x66eed8,P(0,1.256f,.145f),.593f,.025f,30,true);
        b.Pop();g.Pop();
        Forge.Sign(q.camp,p+Up*2.105f,"云栖泽",1.46f,51);
        Tag(b,74,p+Up*1.116f,P(1.562f,1.95f,1.42f),"漫游 · 组队");
        b.Flush();g.Flush();
    }
}
