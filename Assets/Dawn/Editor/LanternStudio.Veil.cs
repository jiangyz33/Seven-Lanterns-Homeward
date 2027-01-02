using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Use the existing stereo-aware falloff for the sixteen flying sails and
// impact layers. Keep the 3D lantern and sun, range marks, shrinking clocks,
// warning spokes and every floor line on their original solid materials.
internal static partial class LanternSculpt
{
    internal static void AirLayers(Quest q,bool install)
    {
        var veil=q.watch.view.shower.GetComponent<MeshRenderer>().sharedMaterial;
        if(!veil||veil.shader.name!="Dawn/Glimmer"||veil.GetFloat("_Near")<.24f||veil.GetFloat("_Far")<2.4f)
            throw new InvalidDataException("Missing near-eye material");
        var bank=q.v.foes[3].finale;
        int fades=0,solid=0,changed=0;
        for(int group=0;group<7;group++)
        for(int j=1;j<8;j++)
        {
            var t=bank[group*8+j];
            var r=t.GetComponent<MeshRenderer>();
            var materials=r.sharedMaterials;
            if(materials.Length==0||materials.Length!=t.GetComponent<MeshFilter>().sharedMesh.subMeshCount)
                throw new InvalidDataException("Missing effect slot at "+t.name);
            bool fabric=(group==1&&(j==3||j==4)) || j==5 || j==6;
            if(fabric)
            {
                if(install && materials.Any(m=>m!=veil))
                {
                    r.sharedMaterials=materials.Select(m=>veil).ToArray();
                    EditorUtility.SetDirty(r);changed++;
                }
                if(r.sharedMaterials.Any(m=>m!=veil))throw new InvalidDataException("Opaque flare "+t.name);
                fades++;
            }
            else
            {
                if(materials.Any(m=>!m||m.shader.name!="Dawn/Painted Cedar"))
                    throw new InvalidDataException("Broken telegraph "+t.name);
                solid++;
            }
        }
        if(fades!=16||solid!=33)throw new InvalidDataException("Last keeper material counts");
        Debug.Log($"SCULPT VEIL PASS fade={fades} solid={solid} changed={changed}");
    }
}
internal static partial class LanternStudio
{
    public static void SetVeil()
    {
        var q=Open();
        LanternSculpt.AirLayers(q,true);
        LanternSculpt.AirLayers(q,false);
        if(!EditorSceneManager.SaveScene(q.gameObject.scene))throw new IOException("Scene save failed");
    }
}
