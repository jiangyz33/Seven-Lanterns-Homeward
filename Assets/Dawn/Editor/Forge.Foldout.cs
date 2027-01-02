using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The page follows the bag at its right edge. It has no collider and never
// competes with the wrist ray, the world or the main menu's button plane.
public static partial class Forge
{
    static void AtlasFold(Quest q)
    {
        var r=q.ramble;
        var texture=LakeAtlas.Render(r,true);
        var page=Sheet(q.menu.transform,"云栖泽 · 折图",662,684,.00118f,true);
        page.GetComponent<Canvas>().sortingOrder=39;
        page.localRotation=Quaternion.Euler(0,27,0);
        page.localPosition=new Vector3(.987f,0,-.153f);
        r.chart=page.gameObject;
        Band(page,0,0,656,680,"102629FA");
        Band(page,0,0,646,670,"E3BD79");
        Band(page,0,0,642,666,"163234");
        ClothOn(page,texture,0,0,628,628);
        for(int s=-1;s<=1;s+=2){
            Band(page,0,316*s,632,2,"CE9F55");
            Band(page,316*s,0,2,630,"CE9F55");
            for(int t=-1;t<=1;t+=2)
            {
                Band(page,300*s,309*t,35,4,"FFDF95");
                Band(page,309*s,300*t,4,35,"FFDF95");
                Band(page,309*s,309*t,12,12,"FFDB88").localRotation=Quaternion.Euler(0,0,45);
            }
        }
        // Shape, number and colour distinguish lookout rings from hunts.
        Words(page,"N",270,277,48,40,28,"FFF1BA");
        Words(page,"▲",270,251,34,32,23,"FFF1BA");
        r.pins=new Transform[9];r.progress=new GameObject[9];
        for(int i=0;i<9;i++)
        {
            bool view=i<5;
            Vector3 point=(view?r.lookouts[i]:r.calls[i-5].position)-r.land.transform.position;
            float scale=628/(2*LakeAtlas.Extent);
            Vector2 anchor=new Vector2(point.x,point.z)*scale;
            if(i==6 || i==0){
                // A narrow leader preserves the real spot as the symbol moves
                // clear of its neighbour and of players arriving at the quay.
                Vector2 delta=i==6?new Vector2(27,21):new Vector2(21,10);
                Vector2 focus=anchor+delta*.5f;
                Band(page,focus.x,focus.y,delta.magnitude,3,view?"FFDE81":"FF8964").localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
                anchor+=delta;
            }
            var t=Rect("路标 "+i,page,anchor.x,anchor.y,47,47);
            r.pins[i]=t;
            string tone=view?"FFDE81":"FF8964";
            if(view){
                Words(t,"●",0,0,65,62,58,tone);
                Words(t,"●",0,0,54,54,48,"10262A");
            }else{
                Band(t,0,0,31,31,tone).localRotation=Quaternion.Euler(0,0,45);
                Band(t,0,0,26,26,"371E21").localRotation=Quaternion.Euler(0,0,45);
            }
            Words(t,view?(i+1).ToString():new[]{"A","B","C","D"}[i-5],0,0,38,33,25,"FFF7CD");
            r.progress[i]=Words(t,"◆",15,-14,24,26,19,"95FFDF").gameObject;
        }
        q.mapSignal=Rect("会合光标",page,0,0,48,48);
        for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
        {
            Band(q.mapSignal,x*17,z*22,13,4,"CBFFEF");
            Band(q.mapSignal,x*22,z*17,4,13,"CBFFEF");
        }
        q.mapSignal.gameObject.SetActive(false);
        q.companionPins=new Transform[4];
        for(int k=0;k<4;k++)
        {
            var friend=Rect("同桌 "+(k+1),page,0,0,32,32);
            Words(friend,"●",0,0,43,43,38,"1D162E");
            Words(friend,"●",0,0,41,41,33,"F9B5ED");
            Words(friend,(k+1).ToString(),0,0,31,31,20,"321D3B");
            q.companionPins[k]=friend;friend.gameObject.SetActive(false);
        }
        var needle=Rect("我在这里",page,0,0,35,35);
        r.needle=needle;
        Words(needle,"▲",0,0,49,52,42,"0A2B32");
        Words(needle,"▲",0,-2,45,46,29,"65FFFA");
        Words(needle,"·",0,-8,18,17,15,"16343A");
        r.chart.SetActive(false);
    }
}
