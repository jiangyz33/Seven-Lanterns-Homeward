using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// The low nibble of vertex alpha selects one surface within the combined
// architecture mesh. The high nibble carries local diffuse visibility. 255
// is reserved for untagged geometry (including moving weapons and puppets).
internal enum Grain : byte
{
    Deck, Lacquer, Bark, Roof, Wall, Path, Lichen, Basalt,
    Sandstone, Sand, Marble, Brass, Steel, Paper, Silk, Water, Auto
}

internal static class DawnSurfaces
{
    const int Edge=512;
    const string Art=DawnWeaveImport.Art;
    static readonly string[] maps={
        "hinoki_planks","lacquered_cherry_wood","bark_willow","grey_roof_tiles",
        "japanese_stone_wall","grey_stone_path","mossy_rock","dark_rock",
        "old_sandstone_02","coast_sand_01","marble_rock_01",
        "Metal042A","Metal009","Paper006","Fabric082A"
    };

    public static T Need<T>(string path) where T : Object
    {
        var o=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!o)throw new InvalidDataException("Missing "+path);
        return o;
    }
    static Color32[] Pixels(string stem)
    {
        var tex=Need<Texture2D>(stem+".jpg");
        if(!tex.isReadable || tex.width!=Edge || tex.height!=Edge)throw new InvalidDataException("Reimport "+stem);
        return tex.GetPixels32();
    }
    static byte Channel(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v),0,255);

    // Layer one is a neutral detail multiplier, layer two is tangent-space
    // normal X/Y, roughness and AO. All four channels are linear data. Bake
    // the DC offset out of the photos so painted trim keeps its authored hue.
    static void Slice(int slot,Texture2DArray pigment,Texture2DArray relief)
    {
        var name=maps[slot];
        var stem=DawnWeaveImport.Sources+name+"/"+name;
        bool cg=char.IsUpper(name[0]);
        var rgb=Pixels(stem+(cg?"_1K-JPG_Color":"_diff_1k"));
        var nrm=Pixels(stem+(cg?"_1K-JPG_NormalGL":"_nor_gl_1k"));
        var mask=Pixels(stem+(cg?"_1K-JPG_Roughness":"_arm_1k"));
        var ao=cg && File.Exists(stem+"_1K-JPG_AmbientOcclusion.jpg")?Pixels(stem+"_1K-JPG_AmbientOcclusion"):null;
        double inv=1d/rgb.Length,avg=0,sq=0;
        Vector3 baseColour=Vector3.zero;
        foreach(var c in rgb)
        {
            double l=(c.r+2*c.g+c.b)*.25;
            avg+=l*inv;sq+=l*l*inv;
            baseColour+=new Vector3(c.r,c.g,c.b)*(float)inv;
        }
        double sd=Math.Sqrt(Math.Max(1,sq-avg*avg));
        // Avoid harsh black seams in the arena while retaining knots and
        // veins. The modulation is designed to sit under combat markings.
        float contrast=new[]{22,18,26,24,20,21,27,16,20,19,17,13,11,13,14}[slot];
        float gain=Mathf.Min(3.8f,contrast/(float)sd);
        for(int i=0;i<rgb.Length;i++)
        {
            var c=rgb[i];
            float lum=(c.r+2*c.g+c.b)*.25f;
            float dl=lum-(float)avg;
            float l=128f+.88f*dl*gain;
            float tint=gain*.38f;
            rgb[i]=new Color32(Channel(l+(c.r-baseColour.x)*tint),Channel(l+(c.g-baseColour.y)*tint),Channel(l+(c.b-baseColour.z)*tint),255);
            nrm[i]=new Color32(nrm[i].r,nrm[i].g,cg?mask[i].r:mask[i].g,
                    !cg?mask[i].r:ao==null?(byte)255:ao[i].r);
        }
        Write(pigment,rgb,slot);
        Write(relief,nrm,slot);
    }
    static void Write(Texture2DArray dest,Color32[] pixels,int slice)
    {
        var page=new Texture2D(Edge,Edge,TextureFormat.RGBA32,true,true);
        try
        {
            page.SetPixels32(pixels);
            page.Apply(true,false);
            EditorUtility.CompressTexture(page,dest.format,TextureCompressionQuality.Normal);
            if(page.format!=dest.format || page.mipmapCount!=dest.mipmapCount)throw new InvalidDataException("Layer format");
            for(int mip=0;mip<dest.mipmapCount;mip++)
                dest.SetPixelData(page.GetPixelData<byte>(mip),mip,slice);
        }
        finally {Object.DestroyImmediate(page);}
    }

    static string SourceRevision()
    {
        StringBuilder s=new StringBuilder("cedar-4");
        foreach(string id in maps)
        {
            var files=Directory.GetFiles(DawnWeaveImport.Sources+id,"*.jpg");
            Array.Sort(files,StringComparer.Ordinal);
            foreach(var file in files)s.Append(AssetDatabase.GetAssetDependencyHash(file.Replace('\\','/')).ToString());
        }
        return Hash128.Compute(s.ToString()).ToString();
    }
    public static void Pack()
    {
        string rev=SourceRevision();
        Texture2DArray Map(TextureFormat f) => new Texture2DArray(Edge,Edge,maps.Length,f,true,true)
            {wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
        var a=Map(TextureFormat.DXT1);
        var b=Map(TextureFormat.DXT5);
        for(int i=0;i<maps.Length;i++) Slice(i,a,b);
        void Keep(Texture2DArray o,string name)
        {
            o.Apply(false,true);
            var file=Art+name+".asset";
            AssetDatabase.CreateAsset(o,file);
            var meta=AssetImporter.GetAtPath(file);
            meta.userData=rev;AssetDatabase.WriteImportSettingsIfDirty(file);
        }
        Keep(a,"Pigment");Keep(b,"Relief");
        AssetDatabase.SaveAssets();
        Debug.Log("WEAVE SURFACES "+maps.Length+" material sets, DXT1 + DXT5 arrays "+Edge+" x "+Edge);
    }

    public static void Bind()
    {
        var digest=SourceRevision();
        foreach(var file in new[]{"Pigment","Relief"})
        {
            var asset=AssetImporter.GetAtPath(Art+file+".asset");
            if(asset==null||asset.userData!=digest){Pack();break;}
        }
        foreach(var m in new[]{Forge.lit,Forge.glow})
        {
            m.SetTexture("_Pigment",Need<Texture2DArray>(Art+"Pigment.asset"));
            m.SetTexture("_Relief",Need<Texture2DArray>(Art+"Relief.asset"));
            EditorUtility.SetDirty(m);
        }
    }

    // Name actual materials while laying out the scenery. This fallback is
    // for the shared beam, stair, rope and metalwork primitives.
    public static Grain Timber(int c)
    {
        switch(c)
        {
            case 0x71422b:case 0x824c2f:case 0x754730:case 0x8c5735:case 0x804d34:return Grain.Deck;
            case 0x743e26:case 0x42281f:case 0xb43d20:case 0xe45423:case 0x3b2347:return Grain.Lacquer;
            case 0x193938:case 0x3e3930:return Grain.Bark;
            case 0x475856:case 0x40575c:case 0x3a5052:case 0x385054:case 0x576666:return Grain.Lichen;
            case 0xe7ac4e:case 0xba7736:case 0x694623:case 0x927448:case 0x947644:
            case 0xe6bd91:case 0x97dcca:case 0xaabcf8:case 0xffbf59:return Grain.Brass;
            case 0xffe6a9:return Grain.Paper;
            case 0x6c2320:case 0xbf8d4c:case 0xad3320:case 0x813464:return Grain.Silk;
            case 0x475759:case 0x728784:case 0x9b6c4c:return Grain.Marble;
            case 0x1a2730:case 0x21373d:case 0x32293a:case 0x153753:case 0x343e6a:return Grain.Steel;
        }
        int r=(c>>16)&255,g=(c>>8)&255,b=c&255;
        if(r>g*1.45f && r>b*1.25f)return Grain.Lacquer;
        if(g>r*1.22f && g>b*1.1f || r>b*1.75f && g>b*1.5f)return Grain.Paper;
        return Grain.Basalt;
    }
}
