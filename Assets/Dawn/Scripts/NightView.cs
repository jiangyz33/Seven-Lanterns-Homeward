using TMPro;
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

// Local presentation. No network ownership, combat state or hit decisions here.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class NightView : UdonSharpBehaviour
{
    public Quest q;
    public NightWatch watch;
    public GameObject arena;
    public GameObject[] shores;
    public Transform[] boats,roots,rigs,heads,port,starboard,tails,meters,health,stance,markers;
    public TextMeshProUGUI[] banners;
    public RawImage[] crests;
    public MeshFilter[] joints,cues,aura,timers;
    public Mesh[] bodies,signals,flames;
    public Mesh targetStar,starBadge;
    public GameObject[] circlets;
    public Transform[] glows;
    public Transform[] ashes,drifts;
    public TextMeshProUGUI[] amounts;
    public Transform shower;
    public MeshFilter flash;
    public Material[] nights;
    public AudioClip[] sounds,scores;
    public AudioSource voice;
    public MeshFilter tempest,veil;
    public Transform carrier,badge;
    public Transform[] clocks;
    private int oldSeal,lastBreak;
    private int[] previous=new int[5],action=new int[5];
    // Combat remains authoritative at the input stamp. Only the local
    // flinch, text and final paper burst wait for a projectile to arrive.
    private float[] arrive=new float[5];
    private float contactAt;
    private bool releaseQueued;
    public void Arrival(int mask,float flight)
    {
        contactAt=Time.time+Mathf.Clamp(flight,0,.36f);
        for(int i=0;i<5;i++)if((mask&(1<<i))!=0)arrive[i]=contactAt;
    }
    private float[] shake=new float[5],fall=new float[5];
    private Vector3[] rise=new Vector3[5];
    private int showRun=-1,seen=-1,lastTide=-1,district=-1;
    private float released=-5f,nextSound,nextDraw;
    private Vector3 eye,screenUp,screenRight,screenForward;

    private void Set(GameObject g,bool show)
    {
        if(g.activeSelf!=show)g.SetActive(show);
    }
    public void Land(bool on,int region)
    {
        Set(arena,on);
        if(!on){Hide();district=-1;return;}
        if(district==region)return;
        district=region;
        for(int i=0;i<3;i++)Set(shores[i],region==i);
        RenderSettings.skybox=nights[region];
        q.ambient.clip=scores[region];q.ambient.Play();
    }
    // One local guide. It never intercepts a ray, occupies an enemy slot,
    // emits a network event or competes with a boss telegraph.
    public GameObject halo;
    public MeshFilter[] beacons;
    public Transform swell,wishBurst;
    private int lastPuzzle=-1;
    private float glisten=-5;
    private void ClearPuzzle()
    {
        for(int i=0;i<3;i++)Set(beacons[i].gameObject,false);
        Set(swell.gameObject,false);Set(wishBurst.gameObject,false);
        glisten=-5;lastPuzzle=-1;
    }
    public void DrawPuzzle(double stamp,Vector3 eyes,float t)
    {
        int task=watch.Riddle();
        int items=task==3?3:task>0?1:0;
        for(int i=0;i<3;i++)
        {
            Set(beacons[i].gameObject,i<items);
            if(i>=items)continue;
            var point=watch.Beacon(i);
            int id=task==3?30+watch.Rune(i):task==2?29:28;
            if(beacons[i].sharedMesh!=signals[id])beacons[i].sharedMesh=signals[id];
            Vector3 front=eyes-point;
            front.y=0;
            if(front.sqrMagnitude<.001f)front=Vector3.back;
            Quaternion rot=task==2?Quaternion.identity:Quaternion.LookRotation(front,Vector3.up);
            if(task==2&&!q.lightFX)rot=Quaternion.Euler(0,-t*16,0);
            beacons[i].transform.SetPositionAndRotation(point,rot);
        }
        bool charging=task==2 && watch.chargeAt!=0;
        Set(swell.gameObject,charging);
        if(charging)
        {
            float f=1f-Mathf.Clamp01((float)DawnClock.Delta(watch.chargeAt,stamp)/.92f);
            swell.position=watch.Beacon(0);
            swell.localScale=Vector3.one*(.25f+f);
        }
        if(task==0 && watch.wonSeal==watch.spawn && lastPuzzle!=watch.spawn)
        {
            lastPuzzle=watch.spawn;glisten=t;
            int index=0;
            if(watch.District()==2)
            {
                if(watch.Rune(1)==watch.Answer())index=1;
                if(watch.Rune(2)==watch.Answer())index=2;
            }
            wishBurst.position=watch.Beacon(index);
            Set(wishBurst.gameObject,true);Sound(6,.49f);
        }
        if(!wishBurst.gameObject.activeSelf)return;
        float elapsed=(t-glisten)/.79f;
        if(elapsed>=1){Set(wishBurst.gameObject,false);return;}
        float k=1-Mathf.Pow(1-elapsed,3);
        float size=q.lightFX?.8f+1.41f*k:1.03f+5.65f*k;
        wishBurst.localScale=new Vector3(size,(1-k)*2.29f,size);
        wishBurst.localRotation=Quaternion.Euler(0,76*k,0);
    }
    public Transform guide;
    public MeshFilter[] friendParts;
    public GameObject plumes,starCrown;
    private int guest=-1,crown=-1,following=-1;
    private Vector3 nest,heading;
    private float nextTrail,nextGuest,petTime=-10f;
    private void Companion(float t)
    {
        if(t<nextGuest)return;
        int id=q.book.spirit-1;
        bool pause=id<0 || q.training || q.fight || q.dead || q.chapter==6 || q.menu.activeSelf ||
            q.blade.selecting || q.atNight&&watch.phase!=4 || q.playing&&watch.Seats()>0;
        if(pause)
        {
            Set(guide.gameObject,false);
            nextGuest=t+.18f;
            nextTrail=-1;
            return;
        }
        var local=Networking.LocalPlayer;
        if(!Utilities.IsValid(local))return;
        int k=q.book.Avatar(id);
        int stars=q.book.Rank(id);
        if(guest!=k || crown!=stars)
        {
            if(guest!=k)for(int j=0;j<5;j++)friendParts[j].sharedMesh=bodies[k*5+j];
            Set(plumes,stars>=3);Set(starCrown,stars>=4);
            guest=k;crown=stars;
        }
        Set(halo,q.book.colors!=0);
        bool simple=q.lightFX;
        nextGuest=t+(simple?.05f:.024f);
        Vector3 foot=local.GetPosition();
        var head=local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        Vector3 eyes=head.position;
        if(t>nextTrail)
        {
            nextTrail=t+.25f;
            following=q.playing && !q.atNight?watch.Trail(eyes):-1;
            Vector3 target=Vector3.zero;
            if(following>=0)
                target=following%5==4?watch.gongs[following/5].position:watch.homes[following]+Vector3.up*.8f;
            Vector3 front=head.rotation*Vector3.forward;
            front.y=0;
            front=front.sqrMagnitude<.01f?local.GetRotation()*Vector3.forward:front.normalized;
            float height=Mathf.Clamp(eyes.y-foot.y,.54f,2.4f);
            Vector3 offset=front*1.57f+Vector3.Cross(Vector3.up,front)*(q.blade.mainLeft?1:-1)*1.13f;
            Vector3 home=foot+Vector3.up*height*.58f;
            if(following>=0)
            {
                Vector3 path=target-home;path.y=0;
                if(path.sqrMagnitude>.36f)
                {
                    front=path.normalized;
                    offset=front*Mathf.Min(2.56f,path.magnitude*.81f)+Vector3.Cross(Vector3.up,front)*.37f;
                }
            }
            nest=home+offset;
            if(Physics.Linecast(eyes,nest,1,QueryTriggerInteraction.Ignore))nest=home+offset*.61f;
            if(Physics.Linecast(eyes,nest,1,QueryTriggerInteraction.Ignore))nest=eyes;
            heading=following>=0?front:-offset;
        }
        if((nest-eyes).sqrMagnitude<.74f || (nest-foot).sqrMagnitude>24f)
        {
            Set(guide.gameObject,false);return;
        }
        bool fresh=!guide.gameObject.activeSelf || (nest-guide.position).sqrMagnitude>15;
        Vector3 p=fresh?nest:Vector3.Lerp(guide.position,nest,.146f);
        if((p-eyes).sqrMagnitude<.71f){Set(guide.gameObject,false);return;}
        Set(guide.gameObject,true);
        guide.position=p;
        var face=Quaternion.LookRotation(heading,Vector3.up);
        guide.rotation=fresh?face:Quaternion.Slerp(guide.rotation,face,.166f);
        float idle=Mathf.Sin(t*3.31f);
        if(t>petTime+5.5f && local.IsUserInVR() &&
            ((local.GetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand).position-p).sqrMagnitude<.076f ||
             (local.GetTrackingData(VRCPlayerApi.TrackingDataType.RightHand).position-p).sqrMagnitude<.076f))
        {
            petTime=t;Sound(6,.27f);
        }
        float happy=Mathf.Sin(Mathf.Clamp01((t-petTime)/.92f)*Mathf.PI);
        var root=friendParts[0].transform;
        root.localPosition=new Vector3(0,.09f*idle+.32f*happy,0);
        root.localRotation=Quaternion.Euler(8*idle-32*happy,0,6*Mathf.Sin(t*2.13f));
        friendParts[1].transform.localRotation=Quaternion.Euler(8*Mathf.Cos(t*1.52f),17*Mathf.Sin(t*1.57f),7*idle);
        float flap=(k==1||k==4||k==6?30:11)*Mathf.Cos(t*7f);
        friendParts[2].transform.localRotation=Quaternion.Euler(0,3,-flap);
        friendParts[3].transform.localRotation=Quaternion.Euler(0,-3,flap);
        friendParts[4].transform.localRotation=k==2?Quaternion.Euler(0,t*65,0):Quaternion.Euler(5*idle,23*idle,0);
    }
    private void Update()
    {
        if(q.book.spirit>0 || guide.gameObject.activeSelf)Companion(Time.time);
        if(!q.atNight || district<0)return;
        float t=Time.time;
        var g=boats[district];
        float scale=district==1?.72f:1f;
        g.localRotation=Quaternion.Euler(0f,t*(district==0?3.7f:district==1?2.1f:-3f),Mathf.Sin(t*.53f)*2.25f);
        g.localPosition=Vector3.up*(Mathf.Sin(t*.61f)*.61f*scale);
    }
    private void Sound(int id,float volume)
    {
        if(Time.time<nextSound && id<5)return;
        voice.PlayOneShot(sounds[id],volume);
        nextSound=Time.time+.115f;
    }
    public void Hide()
    {
        for(int i=0;i<5;i++)
        {
            Set(roots[i].gameObject,false);
            Set(markers[i].gameObject,false);
            Set(ashes[i].gameObject,false);
            Set(amounts[i].gameObject,false);
        }
        Set(carrier.gameObject,false);Set(badge.gameObject,false);
        Set(shower.gameObject,false);Set(tempest.gameObject,false);
        ClearPuzzle();seen=-1;
    }
    private void Wake()
    {
        Hide();seen=watch.spawn;showRun=watch.epoch;
        lastTide=-1;released=-5f;contactAt=-5;releaseQueued=false;
        for(int p=0;p<5;p++)arrive[p]=-5;
        oldSeal=0;lastBreak=watch.cracked;
        Set(veil.gameObject,false);
        for(int i=0;i<watch.count;i++)
        {
            if(watch.life[i]<=0){previous[i]=0;continue;}
            Set(roots[i].gameObject,true);
            int k=watch.kind[i];
            float size=watch.champion==i?1.22f:1f;
            for(int part=0;part<5;part++)joints[i*5+part].sharedMesh=bodies[k*5+part];
            rigs[i].localScale=Vector3.one*size;
            tails[i].localScale=Vector3.one;
            Set(circlets[i],watch.champion==i);
            previous[i]=watch.life[i];action[i]=-1;
            shake[i]=-4;fall[i]=-4;
            health[i].localScale=new Vector3((float)previous[i]/watch.limit[i],1,1);
            stance[i].localScale=Vector3.one;
            q.book.Art(crests[i],32+k);
            roots[i].rotation=Quaternion.LookRotation(Vector3.back);
        }
        Sound(0,.51f);
    }
    private void Burst(int i,int value,float t)
    {
        int hp=watch.life[i];
        bool strong=value>=35 || watch.plan[i]==3;
        bool kill=hp<=0;
        shake[i]=t;
        if(kill)
        {
            Set(roots[i].gameObject,false);Set(markers[i].gameObject,false);
            fall[i]=t;
            Set(ashes[i].gameObject,true);
            ashes[i].position=roots[i].position+Vector3.up*watch.Height(i);
            rise[i]=ashes[i].position;
            if(!q.lightFX)q.blade.Echo(rise[i],watch.stage==1?3:watch.stage==0?5:7,
                i==watch.champion?23:10,true);
            Set(drifts[i].gameObject,!q.lightFX);
            Sound(4,.52f);
        }
        else
        {
            health[i].localScale=new Vector3((float)hp/watch.limit[i],1,1);
            if(value>0)Sound(strong?3:2,.32f);
        }
        TextMeshProUGUI amount=amounts[i];
        amount.text=value<0?"+"+(-value):kill?q.L("破  ")+value:strong?"◆ "+value:""+value;
        amount.color=value<0?new Color(.35f,1,.68f):kill?new Color(1,.78f,.24f):strong?new Color(1,.53f,.29f):new Color(1,.96f,.77f);
        Set(amount.gameObject,true);
    }
    public void Finish(int weapon,Vector3 p)
    {
        if((p-watch.focus).sqrMagnitude>280)p=watch.focus+Vector3.up*.8f;
        released=Mathf.Max(Time.time,contactAt);flash.sharedMesh=flames[weapon];shower.position=p;
        Set(shower.gameObject,false);releaseQueued=true;
    }
    private void Fall(int i,float time)
    {
        float t=time-shake[i];
        if(t<.82f && amounts[i].gameObject.activeSelf)
        {
            float u=t/.82f;
            Vector3 point=roots[i].position+Vector3.up*(watch.Height(i)+.37f+u*.97f)+Vector3.right*(.38f*Mathf.Sin(i*3.77f+t*3));
            var label=amounts[i].transform.parent;
            label.SetPositionAndRotation(point,Quaternion.LookRotation(point-eye,Vector3.up));
            float f=Mathf.Min(1f,(1-u)*5f)*(.95f+.5f*Mathf.Sin(Mathf.Min(1f,u*4f)*Mathf.PI));
            label.localScale=Vector3.one*(Mathf.Clamp(Vector3.Distance(eye,point),3.4f,13f)*.00072f*f);
        }
        else Set(amounts[i].gameObject,false);
        if(!ashes[i].gameObject.activeSelf)return;
        float v=(time-fall[i])/.84f;
        if(v>=1f){Set(ashes[i].gameObject,false);return;}
        var fragment=ashes[i];
        var end=eye+Vector3.down*.56f;
        if(Vector3.Distance(eye,rise[i])>.8f)end+= (rise[i]-eye).normalized*1.13f;
        else end=rise[i]+Vector3.down*.39f;
        if(q.lightFX)end=rise[i]+Vector3.up*.48f;
        fragment.position=Vector3.Lerp(rise[i],end,v*v*v)+Vector3.up*(Mathf.Sin(v*Mathf.PI)*.91f);
        fragment.localRotation=Quaternion.Euler(18,v*234,32);
        fragment.localScale=Vector3.one*(1-v);
        drifts[i].localScale=Vector3.one*(Mathf.Sin(v*Mathf.PI)*1.66f);
    }
    // Each signal mesh is baked in metres. Its local +Z is the attack axis.
    private void Signal(int i,int plan,float u,Vector3 at,Vector3 end)
    {
        bool shows=plan>=5 && u<1.12f;
        Set(markers[i].gameObject,shows);
        if(!shows)return;
        Vector3 d=end-at;
        bool centered=plan==7||plan==9||plan==18;
        bool strip=plan==5||plan==6||plan==12;
        Quaternion rotation=centered||d.sqrMagnitude<.0001f?Quaternion.identity:Quaternion.LookRotation(d,Vector3.up);
        var root=markers[i];
        root.SetPositionAndRotation((centered?end:at)+Vector3.up*(.041f+i*.0032f),rotation);
        root.localScale=strip?new Vector3(1,1,Mathf.Max(.026f,d.magnitude)):Vector3.one;
        var point=glows[i];
        float progress=Mathf.Clamp01(u);
        float height=plan==12?watch.Height(i):plan==6?.85f:1.86f;
        bool simple=plan==6||plan==12;
        point.localPosition=new Vector3(0,simple?height:height*(1-progress)+.21f,strip?progress:0);
        float z=strip?1/Mathf.Max(.026f,d.magnitude):1;
        float s=1.12f+.27f*Mathf.Sin(u*13);
        point.localScale=new Vector3(s,s,s*z);
        // Never shrink hollow rings or parallel lanes into their safe spaces.
        bool shrink=plan<14&&plan!=10&&plan!=12&&!q.lightFX;
        Set(timers[i].gameObject,shrink);
        if(!shrink)return;
        float k=1.01f-.68f*progress;
        if(strip)timers[i].transform.localScale=new Vector3(k,1,1);
        else timers[i].transform.localScale=Vector3.one*k;
    }
    // The mesh of a mask is hinged at one visual pivot. Limit its
    // apparent size at contact. This never moves its feet/aim anchors,
    // meters, attack markings or the player. Both eyes use one pose.
    private float NearSize(float size,float distance,float reach)
    {
        float clearance=(distance-.47f)/reach;
        if(clearance>=size+.18f)return size;
        float blend=Mathf.Max(0,1-Mathf.Abs(size-clearance)/.18f);
        return Mathf.Max(0,Mathf.Min(size,clearance)-.045f*blend*blend);
    }
    private void ClosePose(int i,int k,float size,bool seal)
    {
        var pivot=rigs[i];
        Vector3 gap=eye-pivot.position;
        float body=size;
        if(gap.sqrMagnitude<24.01f && size>0)
        {
            float d=gap.magnitude;
            float radius=seal||k==6?1.51f:k==0?1.38f:k==1?1.48f:k==2?1.11f:k==3?1.49f:k==4?1.41f:1.25f;
            // Ease the mask back along its viewing ray before folding it.
            // Its center projects to the same point in the player's view.
            float reach=size*radius+.47f;
            float delta=reach-d;
            if(delta>-.20f && d>.01f)
            {
                float soft=delta<.20f?(delta+.20f)*(delta+.20f)*1.25f:delta;
                float settle=Mathf.Min(.70f,soft*.77f)*Mathf.SmoothStep(0,1,d*.97f);
                settle*=Mathf.Clamp01(1.18f*(1-gap.y*gap.y/(d*d)));
                pivot.position+=gap*(-settle/d);
                d+=settle;
            }
            body=NearSize(size,d,radius);
            if(k==6)
            {
                // A long tail can pass the player when the dragon turns.
                // Only fold its rear extent when it points at the viewer.
                float tail=1;
                if(body>0 && d<4.7f)
                {
                    float rear=-Vector3.Dot(gap.normalized,tails[i].forward);
                    float radial=1.62f*Mathf.Sqrt(Mathf.Max(0,1-rear*rear));
                    float extent=Mathf.Min(2.89f,.012f+radial+2.69f*Mathf.Max(0,rear));
                    if(extent>1.51f)tail=Mathf.Min(1,NearSize(size,d,extent)/body);
                }
                tails[i].localScale=Vector3.one*tail;
            }
        }
        else if(k==6)tails[i].localScale=Vector3.one;
        pivot.localScale=Vector3.one*body;
    }
    private void Pose(int i,int k,int m,Vector3 pos,Vector3 a,Vector3 b,float t,float u,bool light)
    {
        float lift=watch.Height(i);
        float age=t-shake[i];
        float flinch=Mathf.Max(0,1-age*5.4f);
        float walk=m==2?1:0;
        float current=t*3.5f+2.2f*i;
        float swing=Mathf.Sin(current*1.61f);
        float hover=k==0||k==3?.032f:.116f;
        float charge=m>=5?Mathf.SmoothStep(0,1,u):0;
        float strike=m>=5&&u>.82f?Mathf.Sin(Mathf.Clamp01((u-.82f)/.42f)*Mathf.PI):0;
        float stretch=m==1?Mathf.Clamp01(u*2.2f):1;
        float scale=(i==watch.champion?1.22f:1)*stretch;
        float bob=hover*Mathf.Sin(current)+walk*.062f*Mathf.Sin(current*3);
        float tumble=m==3?.22f:0;
        Vector3 front=b-a;
        Quaternion facing=front.sqrMagnitude<.001f?roots[i].rotation:Quaternion.LookRotation(front,Vector3.up);
        if(m==2)facing=Quaternion.Slerp(roots[i].rotation,facing,.23f);
        roots[i].SetPositionAndRotation(pos,facing);
        rigs[i].localPosition=new Vector3(0,lift+bob+.22f*strike-.14f*charge-tumble-.085f*flinch,-.18f*flinch+.21f*strike);
        rigs[i].localRotation=Quaternion.Euler(-charge*18+strike*42+walk*8+65*tumble,0,4*swing+flinch*14);
        heads[i].localRotation=Quaternion.Euler(6*swing-7*strike+55*tumble,8*Mathf.Sin(current*.69f),3*Mathf.Sin(current*1.3f));
        float flap=k==1||k==4?38*Mathf.Sin(current*2.84f):k==6?18*swing:8*swing;
        if(k==0||k==3)
        {
            float pace=27*walk*Mathf.Sin(current*3.7f);
            port[i].localRotation=Quaternion.Euler(pace-55*strike,0,charge*19);
            starboard[i].localRotation=Quaternion.Euler(-pace-55*strike,0,-charge*19);
        }
        else
        {
            float open=flap+charge*21-62*strike;
            port[i].localRotation=Quaternion.Euler(8*swing+strike*48,charge*18,-open);
            starboard[i].localRotation=Quaternion.Euler(8*swing+strike*48,-charge*18,open);
        }
        tails[i].localRotation=k==2?Quaternion.Euler(0,t*74,0):Quaternion.Euler(9*swing,17*Mathf.Cos(current),3*swing);
        ClosePose(i,k,scale,i==0 && oldSeal>0);
        if(watch.champion==i)circlets[i].transform.localRotation=Quaternion.Euler(0,t*72,0);
        Vector3 label=pos+Vector3.up*(lift+(k==6?1.15f:k==1||k==4?.99f:k==5?1.05f:.93f)*scale+.24f);
        // At sword range the crest above the forehead can cross the objective
        // ribbon. Tuck it next to a shoulder, preserving world depth and easing
        // into that position. Never write the player's camera transform.
        var ray=label-eye;
        float distance=ray.magnitude;
        float z=Vector3.Dot(ray,screenForward);
        float size=Mathf.Clamp(distance*.00042f,.00243f,.00545f);
        if(z>.06f && distance<6.3f)
        {
            float near=Mathf.SmoothStep(0,1,Mathf.Clamp01((5.14f-distance)*.51f));
            float x=Vector3.Dot(ray,screenRight);
            float y=Vector3.Dot(ray,screenUp);
            float high=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.235f,.368f,y/z));
            float amount=high*Mathf.Max(near,Mathf.Clamp01((6.3f-distance)*.49f));
            if(amount>0)
            {
                float side=(i==0?q.blade.mainLeft:i%2==0)?1:-1;
                // Keep the shift continuous while the player turns.
                float centre=Mathf.Clamp01(1f-Mathf.Abs(x)/(z*.42f));
                float direction=Mathf.Clamp(x/z*4.8f+side*.92f,-1f,1f);
                float shift=direction*centre*z*.349f;
                label+=amount*(screenRight*shift-screenUp*Mathf.Clamp(y-z*.212f,0,1.42f));
            }
            size=Mathf.Min(size,Mathf.Max(.00106f,z*.000785f));
        }
        meters[i].SetPositionAndRotation(label,Quaternion.LookRotation(label-eye,Vector3.up));
        meters[i].localScale=Vector3.one*size;
        bool protectedBySeal=i==0 && oldSeal>0;
        float bar=protectedBySeal?(float)oldSeal/Mathf.Max(1,watch.sealLimit):(float)watch.poise[i]/watch.Guard(i);
        if(t>=arrive[i])stance[i].localScale=new Vector3(Mathf.Clamp01(bar),1,1);
        bool charging=m>=5 && u<=1;
        Set(clocks[i].parent.gameObject,charging);
        if(charging)clocks[i].localScale=new Vector3(Mathf.Clamp01(1-u),1,1);
        if(i==0)
        {
            Set(veil.gameObject,protectedBySeal);
            if(protectedBySeal)
            {
                int region=watch.District();
                if(veil.sharedMesh!=signals[23+region])veil.sharedMesh=signals[23+region];
                veil.transform.localRotation=Quaternion.Euler(0,light?0:t*(75+57*(1-bar)),0);
                veil.transform.localScale=Vector3.one*(light?1f:1+.052f*Mathf.Sin(t*7.6f));
            }
        }
    }

    private string Tell(int m)
    {
        if(m==3)return q.L("破 势");
        if(m==5)return q.L("扑袭");
        if(m==6)return q.L("穿风");
        if(m==7)return q.L("落潮");
        if(m==8)return q.L("重砸");
        if(m==9)return q.L("交叉");
        if(m==10)return q.L("贴近");
        if(m==11)return q.L("横扫");
        if(m==12)return q.L("打断");
        if(m==13)return q.L("吐焰");
        if(m==14)return q.L("三路狮袭");
        if(m==15)return q.L("双潮");
        if(m==16)return q.L("返潮");
        if(m==17)return q.L("三焰");
        if(m==18)return q.L("八芒");
        return "";
    }
    public void Draw(double now,Vector3 pos)
    {
        float t=Time.time;
        if(t<nextDraw)return;
        nextDraw=t+(q.lightFX?.033f:.015f);
        if(seen!=watch.spawn || showRun!=watch.epoch)Wake();
        screenForward=q.hud.forward;screenRight=q.hud.right;screenUp=q.hud.up;
        eye=q.hud.position-screenForward*1.8f;
        if(q.atNight&&q.procession)DrawPuzzle(now,eye,t);
        int hunted=watch.prey;
        bool mark=q.atNight && hunted>=0 && hunted<watch.count && watch.Alive(hunted);
        Set(carrier.gameObject,mark);Set(badge.gameObject,mark);
        if(mark)
        {
            Vector3 p=watch.Place(hunted,now);
            float wave=q.lightFX?0f:Mathf.Sin(t*4.8f);
            carrier.SetPositionAndRotation(p+Vector3.up*(.072f+.016f*wave),Quaternion.Euler(0,q.lightFX?0:t*34f,0));
        }
        for(int j=0;j<watch.count;j++)
        {
            int hp=watch.life[j];
            if(t<arrive[j] && hp<=0)
            {
                Set(markers[j].gameObject,false);
                Set(clocks[j].parent.gameObject,false);
                continue;
            }
            int loss=previous[j]-hp;
            // Keep the last displayed shield until the projectile lands. Advancing
            // this baseline on launch swallows shield-only floating numbers and
            // makes the shatter sound play ahead of the arrow or water bolt.
            bool landed=t>=arrive[j];
            bool shatter=j==0 && landed && lastBreak!=watch.cracked;
            bool ward=j==0 && watch.sealPower>0;
            if(j==0 && landed)
            {
                if(ward && oldSeal==0){Sound(8,.45f);q.Toast(watch.FormationName()+q.L("    ·    蓄力或弹反破印"));}
                if((ward||shatter) && oldSeal>watch.sealPower)loss+=oldSeal-watch.sealPower;
                if(shatter){
                    Sound(5,.59f);q.Toast(q.L("破印    ·    追击伤害提升"));
                    if(!q.lightFX && Utilities.IsValid(q.blade.breakSeal))
                    {
                        q.blade.breakSeal.transform.position=roots[j].position+Vector3.up*watch.Height(j);
                        q.blade.breakSeal.Emit(21);
                    }
                }
                oldSeal=watch.sealPower;lastBreak=watch.cracked;
            }
            if((loss!=0 || shatter) && landed)
            {
                Burst(j,loss,t);previous[j]=hp;
                if((ward||shatter) && hp>0)
                {
                    amounts[j].text=shatter?q.L("破 印"):q.L("护印  -")+loss;
                    amounts[j].color=new Color(1,.83f,.41f);
                }
            }
            Fall(j,t);
            if(hp<=0)continue;
            int k=watch.kind[j],m=watch.plan[j];
            if(action[j]!=watch.step[j])
            {
                action[j]=watch.step[j];
                string msg=Tell(m);
                banners[j].text=msg==""?watch.Name(j):msg;
                bool parry=m==5||m==6||m==9||m==11||m==14||m==18;
                banners[j].color=m<=4?new Color(.93f,.99f,.97f):parry?new Color(1,.8f,.25f):m==12?new Color(.44f,1,.63f):new Color(1,.45f,.33f);
                if(m>=5)
                {
                    int ink=m>=14?m+4:m-5;
                    cues[j].sharedMesh=signals[ink];timers[j].sharedMesh=signals[ink];
                    aura[j].sharedMesh=signals[parry?9:m==12?11:10];
                    Sound(parry?1:m==12?6:7,.4f);
                }
                if(m==3)Sound(3,.43f);
            }
            Vector3 a=watch.feet[j],b=watch.aim[j];
            float u=(float)DawnClock.Delta(now,watch.start[j])/watch.span[j];
            Pose(j,k,m,watch.Place(j,now),a,b,t,u,q.lightFX);
            if(mark && j==hunted)
            {
                var board=meters[j];
                float pulse=q.lightFX?1:1+.092f*Mathf.Sin(t*6.3f);
                badge.SetPositionAndRotation(board.TransformPoint(new Vector3(-247,21,-18)),board.rotation);
                badge.localScale=Vector3.one*(board.localScale.x*62f*pulse);
            }
            Signal(j,m,u,a,b);
        }
        float delta=t-released;
        if(delta>.58f)Set(shower.gameObject,false);
        else if(delta>=0)
        {
            if(releaseQueued){releaseQueued=false;Set(shower.gameObject,true);Sound(5,.65f);}
            float f=delta/.58f;
            shower.localScale=new Vector3(Mathf.Sin(f*1.8f)*2.66f,Mathf.Sin(f*Mathf.PI)*1.42f,Mathf.Sin(f*1.8f)*2.66f)*(q.lightFX?.58f:1f);
            shower.localRotation=Quaternion.Euler(0,f*155,0);
        }
        float due=(float)DawnClock.Delta(watch.storm,now);
        bool storm=watch.storm!=0 && due<1.66f && due>-.16f;
        Set(tempest.gameObject,storm);
        if(!storm)return;
        if(lastTide!=watch.tide)
        {
            lastTide=watch.tide;Sound(8,.69f);
            bool thunder=watch.omen==5;
            tempest.sharedMesh=signals[thunder?12:watch.shore==0 && watch.stage>=7?14:13];
            Vector3 f=watch.focus;
            tempest.transform.SetPositionAndRotation((thunder?watch.hazard:f)+Vector3.up*.069f,
                thunder?Quaternion.identity:Quaternion.LookRotation(Vector3.Cross(watch.hazard-f,Vector3.up),Vector3.up));
        }
        tempest.transform.localScale=new Vector3(1,due>0?.18f:1,1);
    }
}
