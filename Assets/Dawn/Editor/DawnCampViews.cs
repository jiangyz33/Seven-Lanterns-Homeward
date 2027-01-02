using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Edit-time views only. The reference camera, player spawn and saved scene
// are deliberately left alone.
internal static class DawnCampViews
{
    const string Approach="七灯归途/4  美术取景/余灯驿";
    const string Hearth="七灯归途/4  美术取景/钟下火塘";
    const string Tea="七灯归途/4  美术取景/茶席与折屏";
    const string Wheel="七灯归途/4  美术取景/舵轮嵌饰";

    [MenuItem(Approach,true), MenuItem(Hearth,true), MenuItem(Tea,true), MenuItem(Wheel,true)]
    static bool Available()=>!EditorApplication.isPlayingOrWillChangePlaymode &&
        SceneManager.GetActiveScene().path==Forge.Scene && SceneView.lastActiveSceneView!=null;

    static void Place(Vector3 eye,Vector3 at)
    {
        if(!Available())return;
        var view=SceneView.lastActiveSceneView;
        var diff=at-eye;
        var turn=Quaternion.LookRotation(diff,Vector3.up);
        // Calculate the framing with the user's existing field of view.
        view.LookAt(at,turn,4f,false,true);
        float size=4f*diff.magnitude/Mathf.Max(.1f,view.cameraDistance);
        view.LookAt(at,turn,size,false,true);
        view.Repaint();
    }

    [MenuItem(Approach,false,80)]
    static void Harbour()=>Place(new Vector3(-2.43f,1.72f,-4.82f),new Vector3(.61f,2.49f,6.1f));
    [MenuItem(Hearth,false,81)]
    static void Fire()=>Place(new Vector3(1.07f,1.23f,3.28f),new Vector3(0,1.19f,6.17f));
    [MenuItem(Tea,false,82)]
    static void StillLife()=>Place(new Vector3(.89f,1.41f,5.73f),new Vector3(3.76f,1.247f,7.44f));
    [MenuItem(Wheel,false,83)]
    static void Helm()=>Place(new Vector3(3.061f,1.643f,9.021f),new Vector3(3.609f,1.26f,10.62f));
}
