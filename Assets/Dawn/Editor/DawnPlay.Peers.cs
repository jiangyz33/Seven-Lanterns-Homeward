using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.SDK3.ClientSim;

public static partial class DawnPlay
{
    // ClientSim creates real player objects, but does not transport packets
    // between headsets. Feed a decoded cosmetic sample to the receiver.
    public static void Peers()
    {
        SessionState.SetBool(Key+".pair",true);
        Run();
    }
    static VRCPlayerApi otherPlayer;
    static int peerStep,peerSlot;
    static void BeginPeerTest()
    {
        SessionState.EraseBool(Key+".pair");
        peerStep=0;Port(0,-5);
        ClientSimMain.SpawnRemotePlayer("DawnGuest");
        wait=Time.time+1.1f;
    }
    static void GiveLook(int look,int life)
    {
        Args(blade,"source",otherPlayer);
        Args(blade,"look",look|(230<<9));
        Args(blade,"life",life|(120<<8));
        Args(blade,"offset",Quaternion.identity);
        blade.RunProgram("__0_PeerGrip");
        peerSlot=System.Array.IndexOf(blade.GetProgramVariable<VRCPlayerApi[]>("peers"),otherPlayer);
        Assert(peerSlot>=0,"remote sample has no slot");
    }
    // Run only on a disposable ClientSim copy. Exercise the actual Udon
    // recipient, with a remote and a visitor from a different table.
    static void CheckSignals()
    {
        int self=player.playerId,guest=otherPlayer.playerId;
        var benches=quest.GetProgramVariable<int[]>("benches");
        benches[0]=self;benches[4]=guest;quest.SetProgramVariable("benches",benches);
        void Signal()
        {
            Args(quest,"fromId",guest);Args(quest,"k",1);Args(quest,"p",player.GetPosition());
            quest.RunProgram("__0_Signal");
        }
        var pins=quest.GetProgramVariable<Transform[]>("companionPins");
        var pulse=quest.GetProgramVariable<Transform>("mapSignal");
        void Persons(Vector3 home)
        {
            Args(quest,"home",home);quest.RunProgram("__0_PlotPals");
        }
        Persons(otherPlayer.GetPosition());
        Assert(!System.Array.Exists(pins,p=>p.gameObject.activeSelf),"peer visible outside one's table");
        Signal();
        Assert(quest.GetProgramVariable<float>("markerUntil")<=Time.time,"signal reached wrong table");
        benches[4]=0;benches[1]=guest;quest.SetProgramVariable("benches",benches);
        Signal();
        Assert(quest.GetProgramVariable<float>("markerUntil")>Time.time,"signal lost at same table");
        var home=otherPlayer.GetPosition()-new Vector3(4,0,-6);
        Persons(home);
        Assert(pins[1].gameObject.activeSelf && pulse.gameObject.activeSelf &&
            (pins[1].localPosition-new Vector3(4,-6,0)*(628f/168f)).sqrMagnitude<.001f,"teammate and ping on map");
        Persons(home+Vector3.right*1800);
        Assert(!pins[1].gameObject.activeSelf && !pulse.gameObject.activeSelf,"out-of-district marker");
        Debug.Log("PIER MAP PASS isolated=yes location=measured signal=yes outside=hidden");
        quest.SetProgramVariable("benches",new int[24]);
        Debug.Log("PIER SIGNAL PASS different=ignored crew=shown");
    }
    static void PeerStep()
    {
        if(peerStep++==0){
            var players=VRCPlayerApi.GetPlayers(new VRCPlayerApi[VRCPlayerApi.GetPlayerCount()]);
            foreach(var p in players)if(Utilities.IsValid(p) && !p.isLocal && p.displayName=="DawnGuest")otherPlayer=p;
            Assert(Utilities.IsValid(otherPlayer),"remote spawn");
            CheckSignals();
            quest.SetProgramVariable("ids",new[]{player.playerId,otherPlayer.playerId,0,0});
            GiveLook(8|32|64,78|65536|(5<<18));
            return;
        }
        var arm=blade.GetProgramVariable<MeshFilter[]>("companionArms")[peerSlot];
        var bar=blade.GetProgramVariable<Transform[]>("companionBars")[peerSlot];
        var shield=blade.GetProgramVariable<Transform[]>("companionGuards")[peerSlot];
        var fill=blade.GetProgramVariable<Image[]>("companionFill")[peerSlot];
        var readout=blade.GetProgramVariable<TextMeshProUGUI[]>("companionStatus")[peerSlot];
        var models=blade.GetProgramVariable<Mesh[]>("companionModels");
        if(peerStep==2){
            Assert(arm.gameObject.activeInHierarchy && arm.sharedMesh==models[7] && shield.gameObject.activeInHierarchy,"left sword + shield");
            var decoration=blade.GetProgramVariable<MeshFilter[]>("pendants")[peerSlot+1];
            Assert(decoration.gameObject.activeInHierarchy && decoration.sharedMesh==blade.GetProgramVariable<Mesh[]>("jewels")[4],"remote dragon");
            Assert(bar.gameObject.activeInHierarchy && readout.text.Contains("格挡") && Mathf.Abs(fill.transform.localScale.x-.65f)<.001f,"guard 78/120");
            GiveLook(31,26);
        }else if(peerStep==3){
            Assert(arm.sharedMesh==models[30] && blade.GetProgramVariable<GameObject[]>("companionStrings")[peerSlot].activeInHierarchy,"swap to bow");
            Assert(!blade.GetProgramVariable<MeshFilter[]>("pendants")[peerSlot+1].gameObject.activeSelf,"remote charm removed");
            Assert(!shield.gameObject.activeSelf && readout.text.Contains("26 / 120"),"drop shield and take damage");
            GiveLook(0,131072);
        }else if(peerStep==4){
            Assert(!arm.gameObject.activeSelf && bar.gameObject.activeInHierarchy && readout.text.Contains("倒地") && fill.transform.localScale.x==0f,"downed status");
            ClientSimMain.RemovePlayer(otherPlayer);
        }else if(peerStep==5){
            Assert(!arm.gameObject.activeSelf && !bar.gameObject.activeSelf && !shield.gameObject.activeSelf,"remote departed");
            quest.SetProgramVariable("ids",new int[4]);Port(-6,1);
        }else if(peerStep==6){
            // Simulate an unrelated active story snapshot only while tapping the
            // local exercise. It must neither consume nor change another round.
            var before=(int[])quest.GetProgramVariable<int[]>("rounds").Clone();
            quest.SetProgramVariable("journey",true);quest.SetProgramVariable("fight",true);
            quest.SetProgramVariable("chapter",6);
            Use(10);
            Assert(QI("trainer")==player.playerId && QI("practiceRound")==1 && QI("chapter")==6 &&
                quest.GetProgramVariable<bool>("journey") && quest.GetProgramVariable<bool>("fight"),"practice while other party fights");
            var after=quest.GetProgramVariable<int[]>("rounds");
            for(int j=0;j<before.Length;j++)Assert(before[j]==after[j],"exercise changed party enemy "+j);
            quest.SetProgramVariable("fight",false);quest.SetProgramVariable("journey",false);quest.SetProgramVariable("chapter",0);
            wait=Time.time+.92f;
        }else if(peerStep==7){
            Assert(quest.GetProgramVariable<bool>("training") && player.GetPosition().x< -10,"personal practice space");
            Port(1.98f,3.17f);wait=Time.time+.97f;
        }else{
            Assert(!quest.GetProgramVariable<bool>("training") && QI("trainer")==0,"leave practice");
            Debug.Log("PIER PRACTICE PASS sharedRounds=untouched activeFight=independent reset=local");
            End(true,"PEER ClientSim remote player, decoded samples, left sword + guard 78/120, bow 26/120, down, removal");
        }
    }
}
