using TMPro;
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UdonSharpEditor;

public static partial class Forge
{
    static void NightCast(Quest q)
    {
        var w=Node("巡岸 · NightWatch").gameObject.AddUdonSharpComponent<NightWatch>();
        var v=Node("百相 · NightView").gameObject.AddUdonSharpComponent<NightView>();
        var b=Node("星屑 · LanternBook").gameObject.AddUdonSharpComponent<LanternBook>();
        q.watch=w;q.book=b;w.q=q;w.view=v;w.book=b;v.watch=w;v.q=q;b.q=q;b.watch=w;
        w.pier=new Vector3(1260f,0,20f);
        w.homes=new Vector3[35];w.bounds=new Vector3[35];
        w.formations=new int[35];w.requires=new int[35];w.expires=new int[35];
        w.encounters=new string[35];w.gongs=new Transform[7];w.beacons=new GameObject[7];
        b.trophies=new GameObject[7];
        // Rectangles are measured on the actual walk meshes. Y in bounds is
        // the approach margin, not the floor tolerance. The digits describe
        // each mask in arrival order, with the quarry first at a bounty.
        void Post(int c,int n,string title,int pack,float x,float y,float z,float dx,float dz,float near,int need,int gone)
        {
            int i=(c-1)*5+n;
            w.encounters[i]=title;w.formations[i]=pack;
            w.homes[i]=new Vector3(x+(c-1)*180,y,z);
            w.bounds[i]=new Vector3(dx,near,dz);w.requires[i]=need;w.expires[i]=gone;
        }
        // The lesson, the two shrine checkpoints and the tower stay quiet.
        Post(1,0,"藤影",1,-2.55f,0,67.9f,1.9f,1.62f,1.75f,0,2);
        Post(1,1,"西楼飞檐",21,-12.98f,0,73.33f,2.28f,2.04f,1.9f,2,16);
        Post(1,2,"桥头回声",112,-3.15f,0,84.91f,3.71f,2.66f,1.8f,16,65536);
        Post(1,3,"灯下根须",31,5.5f,-4,77.34f,2.79f,1.38f,2.6f,65536,2048);
        Post(1,4,"狐火借道",123,13.19f,0,98.28f,4.18f,2.12f,0,65536,0);
        Post(2,0,"背风哨",21,2.05f,0,17.15f,3.25f,2.12f,2,0,1);
        Post(2,1,"双鸢阵",221,0,0,26.6f,1.95f,2.7f,2.34f,1,2);
        Post(2,2,"云刃",51,-4.1f,0,41.5f,3.15f,1.51f,2.65f,1,2);
        Post(2,3,"镖局旧旗",421,-.26f,0,59.43f,2.65f,2.6f,2.45f,2,8);
        Post(2,4,"衔星归巢",2512,.84f,0,70.63f,4.57f,3.51f,0,8,0);
        Post(3,0,"打捞人",31,-1.7f,0,16.51f,3.27f,2.02f,2,0,1);
        Post(3,1,"迎潮",413,0,0,26.76f,3.22f,2.69f,1.8f,1,2);
        Post(3,2,"引流渠",231,2.94f,0,41.24f,3.41f,1.87f,2.2f,1,2);
        Post(3,3,"搁浅",652,-.29f,0,59.42f,2.66f,2.69f,2.9f,2,8);
        Post(3,4,"溺水的伞",3431,.7f,0,70.51f,4.4f,3.77f,0,8,0);
        Post(4,0,"熔铁",41,2.31f,0,16.61f,4.8f,2.12f,2,0,1);
        Post(4,1,"铆工班",614,0,0,25.31f,2.98f,2.5f,1.87f,1,2);
        Post(4,2,"鼓风口",412,-4.18f,0,41,3.32f,2.17f,2.62f,1,2);
        Post(4,3,"浇铸",1462,-.25f,0,59.65f,2.64f,2.73f,2.4f,2,8);
        Post(4,4,"吞炭镇炉",4623,1,0,70.32f,4.63f,3.86f,0,8,0);
        Post(5,0,"访客",51,-2.92f,0,15.27f,3.76f,3.05f,1.8f,0,1);
        Post(5,1,"两面",515,0,0,25.04f,3.44f,2.64f,2.14f,1,2);
        Post(5,2,"昨日之宴",355,3.01f,0,41.34f,4.93f,1.92f,2.86f,1,2);
        Post(5,3,"移花",2253,-.23f,0,59.34f,2.59f,2.6f,2.47f,2,8);
        Post(5,4,"双生落镜",5523,.48f,0,70,4.4f,3.35f,0,8,0);
        for(int i=25;i<30;i++)w.encounters[i]="";
        Post(7,0,"未寄的信",162,0,0,17,5.53f,2.86f,2,0,1);
        Post(7,1,"沉舱客",3461,0,0,25.4f,4.11f,2.94f,1.73f,1,2);
        Post(7,2,"守票人",6512,-.84f,0,37.51f,5.06f,2.18f,3.1f,1,2);
        Post(7,3,"最后的桨",4712,-.28f,0,59.53f,2.68f,2.58f,3.1f,2,8);
        Post(7,4,"百灯啖月",7563,.45f,0,70.72f,4.72f,3.44f,0,8,0);
        v.shores=new GameObject[3];v.boats=new Transform[3];v.nights=new Material[3];
        for(int i=0;i<3;i++)
        {
            var sky=Paint("Night "+i,"Dawn/Starfall");
            sky.SetFloat("_Shore",i);v.nights[i]=sky;
        }
        v.arena=Node("夜航 · 三渡").gameObject;
        v.arena.transform.position=w.pier;
        v.voice=v.gameObject.AddComponent<AudioSource>();v.voice.playOnAwake=false;
        v.voice.spatialBlend=0;v.voice.volume=.72f;
        PrepareJade();
    }
    static void CarveNight(Quest q)
    {
        var v=q.watch.view;
        Places.Night(q);
        FoeArt.Night(v);
        Actors(v);
        NightMusic(v);
        v.arena.SetActive(false);
    }
    static void Actors(NightView v)
    {
        var r=Node("星辉 · 映影",v.transform);
        v.roots=new Transform[5];v.rigs=new Transform[5];v.heads=new Transform[5];v.port=new Transform[5];
        v.starboard=new Transform[5];v.tails=new Transform[5];v.joints=new MeshFilter[25];v.circlets=new GameObject[5];
        v.clocks=new Transform[5];v.meters=new Transform[5];v.health=new Transform[5];v.stance=new Transform[5];v.banners=new TextMeshProUGUI[5];
        v.crests=new RawImage[5];v.ashes=new Transform[5];v.drifts=new Transform[5];v.amounts=new TextMeshProUGUI[5];
        v.markers=new Transform[5];v.cues=new MeshFilter[5];v.aura=new MeshFilter[5];v.timers=new MeshFilter[5];v.glows=new Transform[5];
        MeshFilter MeshOn(Transform t,Mesh m,bool actor=false)
        {
            var a=t.gameObject.AddComponent<MeshFilter>();a.sharedMesh=m;
            var b=t.gameObject.AddComponent<MeshRenderer>();
            b.sharedMaterials=actor?new[]{lit,glow}:new[]{glow};
            b.receiveShadows=false;b.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return a;
        }
        v.carrier=MeshOn(Node("金星 · 追星目标",r),v.targetStar).transform;
        v.carrier.gameObject.SetActive(false);
        v.badge=MeshOn(Node("金星 · 名牌",r),v.starBadge).transform;
        v.badge.gameObject.SetActive(false);
        Blade hero=v.q.blade;
        hero.pendants=new MeshFilter[4];hero.braids=new Transform[4];
        var braid=FoeArt.SilkCord();
        for(int j=0;j<4;j++)
        {
            var socket=Node("追星 · 佩饰",j==0?hero.hand:hero.companionArms[j-1].transform);
            socket.localScale=Vector3.one*.052f;
            hero.braids[j]=MeshOn(Node("攀绳",socket.parent),braid).transform;
            hero.braids[j].gameObject.SetActive(false);
            hero.pendants[j]=MeshOn(socket,hero.jewels[0]);socket.gameObject.SetActive(false);
        }
        var hanger=Node("追星 · 试挂",v.q.menu.transform);
        v.q.book.sample=MeshOn(hanger,hero.jewels[0]);
        hanger.localPosition=new Vector3(.793f,.244f,-.039f);
        hanger.localScale=Vector3.one*.154f;
        hanger.gameObject.SetActive(false);
        Transform Bar(Transform p,int y,string color)
        {
            var rect=Band(p,0,y,315,y==0?24:15,"091423");rect.GetComponent<Image>().material=ink;
            var fill=Band(rect,0,0,301,y==0?16:8,color);
            fill.GetComponent<Image>().material=ink;
            fill.pivot=new Vector2(0,.5f);fill.anchoredPosition=new Vector2(-150,0);
            return fill;
        }
        for(int j=0;j<5;j++)
        {
            var g=Node("面影 "+j,r);v.roots[j]=g;
            var a=Node("机芯",g);v.rigs[j]=a;
            var joints=new[]{a,v.heads[j]=Node("颔",a),v.port[j]=Node("左羽",a),v.starboard[j]=Node("右羽",a),v.tails[j]=Node("尾",a)};
            for(int m=0;m<5;m++)v.joints[j*5+m]=MeshOn(joints[m],v.bodies[m],true);
            var circlet=Node("悬赏 · 魁冠",a);MeshOn(circlet,v.signals[15]);v.circlets[j]=circlet.gameObject;
            if(j==0)
            {
                v.veil=MeshOn(Node("魁印",a),v.signals[23]);
                v.veil.gameObject.SetActive(false);
            }
            var shade=Node("影",g);MeshOn(shade,v.signals[16]);
            var meter=Sheet(g,"灯芯",520,180,.0028f,false);
            v.meters[j]=meter;
            v.health[j]=Bar(meter,0,"FF7C62");v.stance[j]=Bar(meter,-19,"FFCB64");
            v.clocks[j]=Bar(meter,-34,"91F5FA");
            v.clocks[j].parent.gameObject.SetActive(false);
            var caption=Band(meter,0,49,333,62,"0B1B32CD");caption.GetComponent<Image>().material=ink;
            v.banners[j]=Words(meter,"",29,47,278,55,41,"FFE8AB",false);
            v.crests[j]=Jade(meter,32,-139,49,55,false);
            var sign=Sheet(r,"击中",520,150,.0032f,false);
            v.amounts[j]=Words(sign,"",0,0,520,150,70,"FFE49F",false);
            v.amounts[j].gameObject.SetActive(false);
            v.markers[j]=Node("读招",r);
            v.cues[j]=MeshOn(v.markers[j],v.signals[0]);
            v.aura[j]=MeshOn(v.glows[j]=Node("飞星",v.markers[j]),v.signals[9]);
            var line=Node("回合针",v.markers[j]);line.localPosition=Vector3.up*.013f;
            v.timers[j]=MeshOn(line,v.signals[0]);
            var loose=Node("归屑",r);v.ashes[j]=loose;MeshOn(loose,v.signals[11]);
            v.drifts[j]=Node("散纸",loose);MeshOn(v.drifts[j],v.signals[17]);
            loose.gameObject.SetActive(false);v.markers[j].gameObject.SetActive(false);
            g.gameObject.SetActive(false);
        }
        var pet=Node("灯灵 · 同行",r);
        v.guide=pet;
        var pup=Node("旧器化形",pet);
        pup.localScale=Vector3.one*.279f;
        v.friendParts=new MeshFilter[5];
        for(int i=0;i<5;i++)v.friendParts[i]=MeshOn(i==0?pup:Node("灵"+i,pup),v.bodies[i],true);
        v.plumes=MeshOn(Node("金翎",pup),v.signals[26]).gameObject;
        v.starCrown=MeshOn(Node("星冠",pup),v.signals[27]).gameObject;
        v.halo=MeshOn(Node("百面星环",pup),v.signals[35]).gameObject;
        v.halo.transform.localPosition=Vector3.back*.28f;
        var reward=Node("百面星环 · 归舟",v.q.book.trophies[0].transform.parent);
        MeshOn(reward,v.signals[35]);
        reward.localPosition=new Vector3(0,1.243f,.21f);
        reward.localScale=Vector3.one*.443f;
        v.q.book.decoration=reward.gameObject;
        reward.gameObject.SetActive(false);
        v.beacons=new MeshFilter[3];
        for(int i=0;i<3;i++)
        {
            v.beacons[i]=MeshOn(Node("千灯课 "+i,r),v.signals[28]);
            v.beacons[i].gameObject.SetActive(false);
        }
        v.swell=MeshOn(Node("鲸歌 · 踏潮",r),v.signals[33]).transform;
        v.swell.gameObject.SetActive(false);
        v.wishBurst=MeshOn(Node("风灯 · 照破",r),v.signals[34]).transform;
        v.wishBurst.gameObject.SetActive(false);
        pet.gameObject.SetActive(false);
        v.tempest=MeshOn(Node("月下风暴",r),v.signals[12]);v.tempest.gameObject.SetActive(false);
        v.shower=Node("极意",r);v.flash=MeshOn(v.shower,v.flames[0]);
        v.shower.gameObject.SetActive(false);
        // Spectacle sits behind the HUD and fades at arm's length. Leave all
        // lethal footprints and their closing clocks solid, including the
        // concentric safe gaps and the eight-ray parry.
        Material mist=Paint("Mist","Dawn/Glimmer");
        Material spark=Paint("Spark","Dawn/Glimmer");
        spark.SetFloat("_Near",.14f);spark.SetFloat("_Far",1.42f);spark.SetFloat("_Density",.91f);
        void Soften(Transform t,Material material) {t.GetComponent<MeshRenderer>().sharedMaterial=material;}
        Soften(v.shower,mist);Soften(v.wishBurst,mist);
        Soften(v.carrier,spark);Soften(v.veil.transform,spark);
        foreach(var g in v.ashes)Soften(g,mist);
        foreach(var g in v.drifts)Soften(g,mist);
        foreach(var g in v.glows)Soften(g,spark);
    }
}
