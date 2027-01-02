using TMPro;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Persistence;

// Local wildlife and discoveries. Only the waiting tables use the instance
// manifest, so a live quest does not reserve a creature or loot in this area.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class Ramble : UdonSharpBehaviour
{
    public Quest q;
    public GameObject land,flurry,soundscape;
    public Transform[] chests,lids,gems,actors,heads,bodies,left,right,calls,circle,walkers;
    public GameObject[] cleared,crystal;
    public Material[] pigments;
    public Vector3[] meadows,lookouts,landings;
    public Vector3 landing;
    public AudioClip fiveViews;
    [HideInInspector] public bool performing;
    private float songEnd;
    private void ReturnSong()
    {
        performing=false;songEnd=0;
        if(q.ambient.clip!=fiveViews)return;
        q.ambient.Stop();q.ambient.clip=q.sounds[5];q.ambient.loop=true;q.ambient.Play();
    }
    public string RingWord()
    {
        if((record&3968)!=3968)return q.L("望景");
        return performing?q.L("停曲"):"♪ "+q.L("五景曲");
    }
    private void Listen()
    {
        if(performing){ReturnSong();return;}
        if(q.ambient.volume<=.001f || !Utilities.IsValid(fiveViews))return;
        q.ambient.Stop();q.ambient.clip=fiveViews;q.ambient.loop=false;
        q.ambient.Play();songEnd=Time.time+fiveViews.length;performing=true;
    }

    public TextMeshProUGUI[] tables;
    public MeshFilter[] flotilla;
    public Mesh[] fires;
    public GameObject[] burgees,clasps;
    // A four-seat table has one empty state, then 1, 2, 4 and 8 readiness
    // combinations. The captain always occupies the golden first seat.
    private readonly int[] deskSeen={-1,-1,-1,-1,-1,-1};
    private float nextTable;
    public void Tables(int[] people,int flags,int locks,int self)
    {
        if(Time.time<nextTable)return;
        nextTable=Time.time+.18f;
        Vector3 here=guest.GetPosition();
        for(int k=0;k<6;k++)
        {
            int count=0;
            bool mine=false;
            for(int j=0;j<4;j++)
            {
                int pid=people[4*k+j];
                if(pid>0)count++;
                if(pid==self)mine=true;
            }
            Table(k,count,(flags>>(k*4))&15,mine,(locks&(1<<k))!=0,here);
        }
    }
    private void Table(int k,int count,int flags,bool mine,bool locked,Vector3 here)
    {
        int head=count==0?0:1<<(count-1);
        int glow=count==0?0:head|((flags>>1)&(head-1));
        bool caption=!photo && (here-flotilla[k].transform.position).sqrMagnitude<144f;
        int key=glow+(mine?16:0)+(locked?32:0)+(caption?64:0);
        if(deskSeen[k]==key)return;
        deskSeen[k]=key;
        flotilla[k].sharedMesh=fires[glow];
        burgees[k].SetActive(mine);
        clasps[k].SetActive(locked);
        tables[k].gameObject.SetActive(caption);
        if(caption)tables[k].text=(mine?"◆ ":"")+(k+1)+" · "+count+"/4"+(locked?" ×":"");
    }
    public Transform burst,needle;
    public GameObject chart;
    public Transform[] pins;
    // Three silk lanterns per mesh. One position and timestamp per flight,
    // then the shader takes over. No transform sync or frame-by-frame RPC.
    public MeshRenderer[] lanterns;
    private int[] sender=new int[24];
    private float[] raised=new float[24];
    private int inSky;
    private float checkSky;
    private void SweepSky(bool all)
    {
        if(inSky==0 || !all && Time.time<checkSky)return;
        checkSky=Time.time+.4f;
        for(int j=0;j<lanterns.Length;j++)
        {
            if(sender[j]<=0 || !all && Time.time-raised[j]<22f)continue;
            lanterns[j].gameObject.SetActive(false);
            sender[j]=0;inSky--;
        }
    }
    public bool LightSky(int pid,Vector3 origin,float delay)
    {
        if(!q.roaming || pid<1 || !(delay>=0 && delay<=3.5f))return false;
        Vector3 p=origin-land.transform.position;
        if(!(Mathf.Abs(p.x)<81 && Mathf.Abs(p.z)<80 && p.y>-.2f && p.y<34))return false;
        int slot=-1;
        float oldest=Time.time+1;
        for(int i=0;i<lanterns.Length;i++)
        {
            if(sender[i]==pid && Time.time-raised[i]<7.72f)return false;
            if(sender[i]==0){slot=i;oldest=-10000;}
            else if(raised[i]<oldest){oldest=raised[i];slot=i;}
        }
        if(slot<0)return false;
        if(sender[slot]==0)inSky++;
        sender[slot]=pid;raised[slot]=Time.time-delay;
        var target=lanterns[slot];
        // Start outside the boathouse roof, the falls and the island pagoda.
        if(Mathf.Abs(p.x)<9 && p.z< -43)p.z=-43;
        if(Mathf.Abs(p.x)<12 && p.z>48)p.z=48;
        if(Mathf.Abs(p.x+10)<6 && Mathf.Abs(p.z-6)<6)p.z=0;
        Vector3 wind=new Vector3(-p.x,0,-p.z);
        if(wind.sqrMagnitude<.01f)wind=Vector3.forward;
        wind=wind.normalized;
        var spread=Vector3.Cross(Vector3.up,wind)*((pid*17%13-6)*.051f);
        target.transform.SetPositionAndRotation(land.transform.position+p+Vector3.up*1.975f+wind*2.86f+spread,Quaternion.LookRotation(wind+spread));
        var sheet=target.material;
        sheet.SetFloat("_Born",Time.timeSinceLevelLoad-delay);
        sheet.SetFloat("_Jade",pid%5);
        target.gameObject.SetActive(true);
        return true;
    }
    public GameObject[] progress;
    public string[] mapKeys={"A","B","C","D"};
    public void Plot(int button)
    {
        if(!Utilities.IsValid(guest))return;
        Vector3 here=guest.GetPosition()-land.transform.position;
        const float scale=628f/168f;
        needle.localPosition=new Vector3(here.x*scale,here.z*scale,0);
        needle.localRotation=Quaternion.Euler(0,0,-guest.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).rotation.eulerAngles.y);
        for(int j=0;j<9;j++)
        {
            bool discovered=(record&(1<<(j+7)))!=0;
            if(progress[j].activeSelf!=discovered)progress[j].SetActive(discovered);
            pins[j].localScale=button==(j<5?j+50:j+55)?Vector3.one*1.38f:Vector3.one;
        }
    }
    [HideInInspector] public int record,hunt=-1,cycle,life,poise,move=-1,epoch;
    [HideInInspector] public bool photo;
    private int nearest=-1,beat;
    private float armed,resolveAt,began,waitUntil,stun,burstTime=-2f,vfxAt,nextTick;
    private Vector3 start,aim,axis,safe;
    private float length;
    private int[] vitality={118,134,185,248};
    private int[] guard={42,49,67,88};
    private float[] hitHeight={1.08f,1.01f,.79f,1.36f};
    private string[] names={"踏叶客","睡莲妖","逐霞兽","山门将"};
    private string[] views={"渡口","花坡","水帘","松顶","灯心岛"};
    private string[] sky={"清晨","晚霞","月夜"};
    private VRCPlayerApi guest;
    private Quaternion[] headPose=new Quaternion[4],lPose=new Quaternion[4],rPose=new Quaternion[4];
    private Vector3[] rest=new Vector3[4];
    private int[] restTime=new int[4];
    private float[] appeared=new float[7];
    private int Bits(int bit,int n)
    {
        int size=0;
        for(int j=0;j<n;j++)if((record&(1<<(bit+j)))!=0)size++;
        return size;
    }
    public void Ready()
    {
        guest=Networking.LocalPlayer;
        if(PlayerData.HasKey(guest,"river.clouds"))record=PlayerData.GetInt(guest,"river.clouds")&65535;
        for(int i=0;i<4;i++)
        {
            rest[i]=bodies[i].localPosition;
            headPose[i]=heads[i].localRotation;lPose[i]=left[i].localRotation;rPose[i]=right[i].localRotation;
        }
        for(int i=0;i<7;i++)appeared[i]=-10f;
    }
    private string Add(int index,int points)
    {
        int flag=1<<index;
        if((record&flag)!=0)return "";
        record|=flag;PlayerData.SetInt("river.clouds",record);
        q.v.MeadowReward(points);q.Chime(4);
        return "   ·   "+q.v.gained;
    }
    public void Stage(bool on)
    {
        Silence();photo=false;nearest=-1;SweepSky(true);
        if(performing)ReturnSong();
        land.SetActive(on);
        if(!on){Hour(0);return;}
        safe=landing;Clockwork();
        for(int i=0;i<7;i++)
        {
            bool open=(record&(1<<i))!=0;
            gems[i].gameObject.SetActive(!open);
            lids[i].localRotation=Quaternion.Euler(open?105:0,0,0);
        }
        for(int j=0;j<4;j++)actors[j].gameObject.SetActive(false);
        flurry.SetActive(!q.lightFX);
        RenderSettings.skybox=q.v.dusk;
        Hour(cycle);
    }
    private void Clockwork()
    {
        for(int i=0;i<4;i++)
        {
            bool done=(record&(1<<(i+12)))!=0;
            crystal[i].SetActive(!done);cleared[i].SetActive(done);
        }
    }
    private void Hour(int k)
    {
        cycle=k%3;
        for(int i=0;i<pigments.Length;i++)pigments[i].SetFloat("_Hour",cycle);
    }
    public string Goal()
    {
        if(photo)return "";
        if(hunt>=0)return q.L(names[hunt])+"    ·    "+q.L("猎场");
        return q.L("云栖泽")+"     "+q.L("螺匣")+" "+Bits(0,7)+"/7     "+q.L("望景")+" "+Bits(7,5)+"/5     "+q.L("邀战")+" "+Bits(12,4)+"/4";
    }
    public string HourName(){return q.L(sky[cycle]);}
    public string Landmark(int index)
    {
        if(index<0||index>=5)return "";
        return ((record&(1<<(7+index)))!=0?"◆ ":"◇ ")+q.L(views[index]);
    }
    public string Beast(int i){return ((record&(1<<(i+12)))!=0?"◆ ":"◇ ")+q.L(names[i]);}
    public void Camera()
    {
        if(hunt>=0){q.Toast(q.L("先离开猎场"));return;}
        photo=!photo;
        if(!photo)q.Toast(q.L("界面已恢复"));
        if(photo)q.blade.HideGear();
    }
    public void Command(int code)
    {
        if(!q.roaming)return;
        if(code==855){Hour(cycle+1);q.Chime(0);q.Toast(HourName());return;}
        if(code==856){Camera();return;}
        if(hunt>=0){q.Toast(q.L("先离开猎场"));return;}
        if(code==857){q.Go(landing);return;}
        if(code>=840 && code<847)
        {
            int index=code-840;
            if((record&(1<<index))!=0){q.Toast(q.L("已收录"));return;}
            if((guest.GetPosition()-chests[index].position).sqrMagnitude>17.64f){q.Toast(q.L("再靠近些"));return;}
            string gained=Add(index,12);appeared[index]=Time.time;
            q.Toast(q.L("螺匣")+" "+Bits(0,7)+"/7"+gained);return;
        }
        if(code>=850 && code<=854)
        {
            int index=code-850;
            if((guest.GetPosition()-lookouts[index]).sqrMagnitude>25)return;
            string gained=Add(index+7,6);
            string caption=q.L(views[index])+"   ·   "+q.L("望景")+" "+Bits(7,5)+"/5"+gained;
            if((record&3968)==3968)
            {
                bool active=performing;Listen();
                caption+="    ·    "+(performing?"♪ "+q.L("五景曲"):active?q.L("停曲"):q.L("林声关闭"));
            }
            q.Toast(caption);return;
        }
        if(code>=870 && code<875)
        {
            int j=code-870;
            if((record&(1<<(7+j)))==0){q.Toast(q.L("先找到观景环"));return;}
            q.Go(landings[j]);return;
        }
        if(code>=860 && code<=863)
        {
            int id=code-860;
            if((guest.GetPosition()-calls[id].position).sqrMagnitude<25)StartHunt(id);
            return;
        }
    }

    private void CuesOff()
    {
        for(int j=0;j<circle.Length;j++)if(circle[j].gameObject.activeSelf)circle[j].gameObject.SetActive(false);
        move=-1;
    }
    private void Silence()
    {
        CuesOff();hunt=-1;
        burstTime=-2f;burst.gameObject.SetActive(false);
    }
    private void StartHunt(int k)
    {
        if(hunt>=0 || k<0 || k>=4)return;
        if(Time.time<restTime[k]){q.Toast(q.L("稍后再战"));return;}
        if(performing)ReturnSong();
        photo=false;hunt=k;epoch++;life=vitality[k];poise=guard[k];beat=0;
        actors[k].gameObject.SetActive(true);
        actors[k].position=meadows[k];
        waitUntil=Time.time+.86f;stun=0;armed=Time.time;
        q.blade.Restore(1f);
        q.Chime(0);q.Toast(q.L(names[k])+"   ·   "+q.L("走出金圈即可脱战"));
    }
    public bool CanHit(int k){return k==hunt && k>=0 && life>0;}
    public Vector3 Center(int k){return actors[k].position+Vector3.up*hitHeight[k];}
    private void Spark(Vector3 p)
    {
        burstTime=Time.time;
        burst.position=p+Vector3.up*.062f;
        burst.localScale=Vector3.one*.27f;
        burst.gameObject.SetActive(true);
    }
    public void Hit(int k,int damage,int stagger)
    {
        if(!CanHit(k))return;
        float now=Time.time;
        life=Mathf.Max(0,life-damage-(stun>now?damage/3:0));vfxAt=now;
        if(stun<=now)poise-=stagger;
        if(life==0)
        {
            string reward=Add(12+k,20);
            restTime[k]=Mathf.CeilToInt(now+12);
            var p=actors[k].position;
            Silence();Spark(p);actors[k].gameObject.SetActive(false);Clockwork();
            q.blade.Restore(1);q.Chime(1);
            q.Toast(q.L(names[k])+"    ·    "+q.L("讨伐完成")+reward);
        }
        else if(poise<=0)
        {
            CuesOff();stun=now+1.56f;poise=guard[k];waitUntil=stun+.19f;
            q.Chime(2);
        }
    }
    public string Threat()
    {
        if(hunt<0)return "";
        string warning=Time.time<stun?q.L("失衡"):move==0?q.L("横扫"):move==1?q.L("突刺"):move==2?q.L("落种"):move==3?q.L("空心震"):q.L("游走");
        return q.L(names[hunt])+"   "+life+" / "+vitality[hunt]+"    ·    "+warning;
    }
    public void Retreat()
    {
        Silence();q.blade.Restore(1f);q.Go(landing);q.Toast(q.L("从渡口重新出发"));
    }
    private Vector3 Flat(Vector3 v){v.y=0;return v;}
    private void Tell(int id,Vector3 target,float now)
    {
        int k=hunt;
        move=id;
        start=actors[k].position;aim=target;aim.y=start.y;
        axis=Flat(aim-start);
        if(axis.sqrMagnitude<.001f)axis=actors[k].forward;
        axis=axis.normalized;
        float span=(aim-start).magnitude;
        float windup=id==0?.82f:id==1?.994f:id==2?1.153f:1.07f;
        if(k==3)windup-=.151f;
        if(beat%3==2)windup+=.123f;
        length=id==0?3.31f:id==2?1.61f:id==3?3.65f:Mathf.Min(7.11f,span+1.15f);
        if(id==1)
        {
            aim=meadows[k]+Vector3.ClampMagnitude(start+axis*length-meadows[k],5.51f);
            axis=Flat(aim-start);length=axis.magnitude;axis=axis.normalized;
            if(length<.05f){move=-1;waitUntil=now+.29f;return;}
        }
        if(id==2)aim=meadows[k]+Vector3.ClampMagnitude(aim-meadows[k],5.53f);
        began=now;resolveAt=now+windup;
        actors[k].rotation=Quaternion.LookRotation(axis);
        var tell=circle[id];
        tell.SetPositionAndRotation((id==2?aim:start)+Vector3.up*.063f,Quaternion.LookRotation(axis));
        tell.localScale=id==1?new Vector3(.93f,1,length):Vector3.one*length;
        walkers[id].localScale=Vector3.one;tell.gameObject.SetActive(true);
        q.Chime(id>=2?2:0);beat++;
    }
    private void Resolve(Vector3 player,float now)
    {
        int k=hunt,id=move;
        Vector3 gap=Flat(player-start);
        float d=gap.magnitude;float dot=Vector3.Dot(axis,gap);
        bool landed=id==0?d<length && dot>=d*.34202f:
            id==1?dot>0 && dot<=length && (gap-axis*dot).sqrMagnitude<.8649f:
            id==2?Flat(player-aim).sqrMagnitude<length*length:d>1.35f && d<3.65f;
        if(id==1)actors[k].position=aim;
        CuesOff();
        waitUntil=now+(k==0?.932f:k==1?1.01f:k==2?.862f:.696f);
        Spark(id==1||id==2?aim:start);
        float late=now-resolveAt;
        if(!landed || late>.29f || Mathf.Abs(player.y-start.y)>1.47f)return;
        int result=q.blade.Receive(start,14+k*4+(id==3?7:0),id>=2,id==1 || id==3,late);
        if(result==2 && hunt==k)Hit(k,16,guard[k]);
    }
    private void Attack(Vector3 player,float now,float step)
    {
        int k=hunt;var body=actors[k];
        if(move>=0)
        {
            float u=Mathf.Clamp01((now-began)/(resolveAt-began));
            float scale=1f-u;
            walkers[move].localScale=move==1?new Vector3(scale,1,1):Vector3.one*scale;
            if(move==1)body.position=Vector3.Lerp(start,aim,Mathf.SmoothStep(0,1,(u-.74f)/.26f));
            if(now>=resolveAt)Resolve(player,now);
            return;
        }
        if(stun>now)return;
        Vector3 delta=Flat(player-body.position);
        float dist=delta.magnitude;
        var look=dist<.01f?body.forward:delta.normalized;
        body.rotation=Quaternion.LookRotation(look);
        if(now<waitUntil)
        {
            var stride=Vector3.Cross(Vector3.up,look)*(beat%2==0?1:-1)*.69f;
            var stepTo=body.position+(stride+look*(dist>3?2.15f:dist<1.55f?-1.31f:.16f))*step;
            body.position=meadows[k]+Vector3.ClampMagnitude(stepTo-meadows[k],5.23f);
            return;
        }
        int pattern=beat%4;
        int skill=k==0?(pattern==2?2:dist>3.117f?1:0):
            k==1?(dist<3.72f && pattern%2==1?3:2):
            k==2?(pattern==1?3:pattern==3 && dist<3.12f?0:1):
            (dist>3.56f?(pattern%2==0?1:2):pattern==1?1:pattern==2?3:0);
        Tell(skill,player,now);
    }

    private Quaternion Carry(int k,Quaternion cut,float swing)
    {
        if((k==0 || k==3) && swing>0)
            return cut*Quaternion.Euler(0,GroveFoe.CarryAngle*Mathf.SmoothStep(0,1,swing/.54f),0);
        return cut;
    }
    private void Model(int k,float t)
    {
        bool duel=hunt==k;
        bool down=duel && stun>t;
        float swing=duel&&move>=0?Mathf.Clamp01((t-began)/(resolveAt-began)):0;
        float sway=Mathf.Sin(t*(duel?8.43f:3.14f)+k);
        float hurt=duel?Mathf.Clamp01(1-(t-vfxAt)*5.1f):0;
        float tilt=duel?(down?36f:move==1?25f*swing:move==2?-12f*swing:-7f*swing):0;
        bodies[k].localPosition=rest[k]+Vector3.up*(.044f*sway-(down?.24f:0));
        bodies[k].localRotation=Quaternion.Euler(tilt-11f*hurt,move==0&&duel?Mathf.Sin(swing*4.38f)*64f:0,3*sway-17*hurt);
        heads[k].localRotation=headPose[k]*Quaternion.Euler(4*sway+8f*hurt,sway*8,0);
        if(k!=1){
            var cut=lPose[k]*Quaternion.Euler(17*sway-64*swing,0,9*sway);
            left[k].localRotation=Carry(k,cut,swing);
            right[k].localRotation=rPose[k]*Quaternion.Euler(-17*sway+46*swing,0,-9*sway);
        }
        if(!duel)
        {
            float a=t*(.26f+.02f*k)+k;
            var ray=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            actors[k].SetPositionAndRotation(meadows[k]+ray*1.64f,Quaternion.LookRotation(Vector3.Cross(ray,Vector3.up)));
        }
    }
    public void Travel(Vector3 pos)
    {
        float now=Time.time;
        if(!q.roaming || !Utilities.IsValid(guest))return;
        SweepSky(false);
        if(performing && (now>=songEnd || q.ambient.volume<.001f))ReturnSong();
        if(pos.y<-.21f || Mathf.Abs(pos.x-landing.x)>82 || Mathf.Abs(pos.z)>81)
        {
            Silence();q.Go(safe);q.blade.Restore(1);
            q.Toast(q.L("已返回岸边"));return;
        }
        if(pos.y>.68f && hunt<0 && guest.IsPlayerGrounded() && pos.y<26 && (pos-safe).sqrMagnitude>5.76f)
            safe=pos+Vector3.up*.12f;
        if(hunt>=0 && (pos-meadows[hunt]).sqrMagnitude>58.2f && now>armed+.86f)
        {
            Silence();q.blade.Restore(1);q.Toast(q.L("已脱战"));
        }
        int closest=-1;float best=576;
        for(int k=0;k<4;k++)
        {
            float d=(pos-meadows[k]).sqrMagnitude;
            if(d<best && now>=restTime[k]){closest=k;best=d;}
        }
        if(closest!=nearest)
        {
            if(nearest>=0)actors[nearest].gameObject.SetActive(false);
            nearest=closest;
            if(nearest>=0)actors[nearest].gameObject.SetActive(true);
        }
        for(int i=0;i<7;i++)
        {
            float t=now-appeared[i];
            if(t>1.52f || appeared[i]<0)continue;
            float u=Mathf.Clamp01(t*1.64f);
            lids[i].localRotation=Quaternion.Euler(105*Mathf.SmoothStep(0,1,u),0,0);
            gems[i].localPosition=new Vector3(0,.557f+1.21f*Mathf.Clamp01(t*.97f),-.42f*(1-u));
            gems[i].localScale=Vector3.one*(1+u)*Mathf.Clamp01((1.18f-t)*3.51f);
            if(t>1.18f){gems[i].gameObject.SetActive(false);appeared[i]=-10;}
        }
        if(flurry.activeSelf==q.lightFX)flurry.SetActive(!q.lightFX);
    }
    private void Update()
    {
        if(!q.roaming || !Utilities.IsValid(guest))return;
        float t=Time.time;
        if(burst.gameObject.activeSelf){
            float u=(t-burstTime)*3.74f;
            if(u>=1)burst.gameObject.SetActive(false);
            else burst.localScale=Vector3.one*(.27f+u*1.38f);
        }
        if(nearest<0 || t<nextTick)return;
        if(hunt>=0)Attack(guest.GetPosition(),t,Mathf.Min(.08f,Time.deltaTime));
        if(nearest>=0 && actors[nearest].gameObject.activeSelf)Model(nearest,t);
        nextTick=hunt>=0?0:t+.032f;
    }
}
