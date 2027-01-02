using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal static partial class LanternSculpt
{
    static void Shape(Figure item,Piece part,Chisel g)
    {
        string slot=part.kind;
        if(slot=="halo"){Nimbuses(g,item.key);return;}
        switch(item.key)
        {
            case "B1":Hart(g,slot);break;
            case "B2":Falcon(g,slot);break;
            case "B3":TideBell(g,slot);break;
            case "B4":Kiln(g,slot);break;
            case "B5":Dance(g,slot);break;
            case "B6":Thunder(g,slot);break;
            case "B7":Warden(g,slot);break;
            case "F1":case "F3":case "F7":Branch(g,slot,item.index);break;
            case "F2":case "F4":Sprout(g,slot,item.index==4);break;
            case "F5":Boar(g,slot);break;
            case "S20":case "S22":case "S32":case "S42":case "S50":
            case "S52":case "S60":case "S62":case "S70":case "S72":Patrol(g,slot,item);break;
            case "S21":Scout(g,slot);break;
            case "S30":Crab(g,slot);break;
            case "S31":Mist(g,slot);break;
            case "S40":CoalSprite(g,slot);break;
            case "S41":Turret(g,slot);break;
            case "S51":Hound(g,slot);break;
            case "S61":case "S71":Coil(g,slot,item.chapter==7);break;
            case "N0":Fox(g,slot);break;
            case "N1":Kite(g,slot);break;
            case "N2":Parasol(g,slot);break;
            case "N3":Lion(g,slot);break;
            case "N4":Butterfly(g,slot);break;
            case "N5":FestivalDrum(g,slot);break;
            case "N6":AzureDragon(g,slot);break;
            // work
        }
    }

    static bool Changes(Piece p)=>p.kind!="core"&&p.mesh.vertexCount>0&&
        !p.mesh.name.EndsWith(Mark,StringComparison.Ordinal)&&p.mesh.colors32.Length==p.mesh.vertexCount&&
        p.mesh.colors32[0].a>0&&p.mesh.colors32[0].a<16;
    internal static int ShapeAll(List<Figure> models,HashSet<string> pick,bool save)
    {
        int changed=0;
        var batch=new Dictionary<Mesh,Mesh>();
        foreach(var figure in models)
        {
            if(pick!=null&&!pick.Contains(figure.key))continue;
            foreach(var p in figure.parts)
            {
                if(!Changes(p)||p.kind=="halo"&&figure.key!="B5"&&figure.key!="B7")continue;
                var g=new Chisel(p);
                Shape(figure,p,g);
                Mesh dressed=g.Finish();
                if(save)
                {
                    var path=AssetDatabase.GetAssetPath(p.mesh);
                    if(!path.StartsWith("Assets/Dawn/World/Carving",StringComparison.Ordinal))
                        throw new InvalidDataException("Unexpected figure asset "+path);
                    batch.Add(p.mesh,dressed);
                }
                else p.mesh=dressed;
                changed++;
            }
        }
        foreach(var pair in batch)
        {
            EditorUtility.CopySerialized(pair.Value,pair.Key);
            EditorUtility.SetDirty(pair.Key);
            Object.DestroyImmediate(pair.Value);
        }
        return changed;
    }
    internal static void Apply(Quest q)
    {
        var figures=Models(q);
        int total=ShapeAll(figures,null,true);
        AirLayers(q,true);
        Debug.Log("SCULPT BAKE PASS figures="+figures.Count+" changed="+total+" triangles="+figures.Sum(i=>i.Faces()));
    }
}

internal static partial class LanternStudio
{
    public static void Preview()
    {
        var models=LanternSculpt.Models(Open());
        var file=Home+"Preview.txt";
        var request=File.Exists(file)?File.ReadAllLines(file):new[]{"Draft"};
        var keys=request.Length>1?new HashSet<string>(request.Skip(1)):null;
        int n=LanternSculpt.ShapeAll(models,keys,false);
        Debug.Log("SCULPT DRAFT pivots="+n);
        Plates(request[0],models,keys);
    }
    public static void Bake()
    {
        var q=Open();
        LanternSculpt.Apply(q);AssetDatabase.SaveAssets();
        if(LanternSculpt.ShapeAll(LanternSculpt.Models(q),null,true)!=0)
            throw new InvalidDataException("Sculpture is not idempotent.");
        Plates("After",LanternSculpt.Models(q),null);
    }
}
