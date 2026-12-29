using UnityEngine;
using UnityEditor;
using System;
using System.IO;

// Small, deterministic PCM library. All layers are baked offline, not synthesized by Udon.
public static partial class BladeArt
{
    const int Rate = 24000;
    static readonly string[] Names = {
        "sweep", "return", "cleave", "clang", "guard", "break", "parry",
        "mist", "afterimage", "bud", "cut", "hurt", "sip", "revenge",
        "gale","foam","anvil","string","ion","daybreak",
        "strike-steel","strike-ring","strike-tide","strike-hammer","strike-bow","strike-spear","strike-lantern",
        "ready-steel","ready-ring","ready-tide","ready-hammer","ready-bow","ready-spear","ready-lantern","spent"
    };
    static readonly float[] Lengths = {
        .28f,.33f,.40f,.46f,.30f,.57f,.92f,.37f,.72f,.50f,.81f,.35f,.87f,.48f,.64f,.68f,.71f,.52f,.45f,.89f,
        .31f,.35f,.417f,.59f,.25f,.29f,.53f,.38f,.39f,.44f,.42f,.37f,.30f,.49f,.193f
    };

    static double Note(double t, double hz, double decay, double sweep = 0)
    {
        return t <= 0 ? 0 : Math.Sin(2 * Math.PI * t * (hz + sweep * t * .5))
            * Math.Exp(-decay*t) * Math.Min(t * 1250, 1);
    }
    static double Puff(double t,double len)
    {
        if (t <= 0 || t >= len) return 0;
        double s=Math.Sin(Math.PI*t/len);
        return s*s;
    }
    static AudioClip[] MakeSfx()
    {
        var clips = new AudioClip[Names.Length];
        for (int id=0;id<clips.Length;id++)
        {
            var rng=new System.Random(id+737);
            var path="Assets/Dawn/World/Blade-"+Names[id]+".wav";
            int n = (int)(Lengths[id]*Rate);
            using (var file = new BinaryWriter(File.Create(path)))
            {
                file.Write(0x46464952); file.Write(36+n*2); file.Write(0x45564157);
                file.Write(0x20746d66); file.Write(16); file.Write((short)1); file.Write((short)1);
                file.Write(Rate);file.Write(Rate*2);file.Write((short)2);file.Write((short)16);
                file.Write(0x61746164);file.Write(n*2);
                double bass=0, grain=0;
                for(int j=0;j<n;j++)
                {
                    double t=j/(double)Rate, raw=rng.NextDouble()*2-1;
                    bass+=(raw-bass)*.05;
                    grain+=(raw-grain)*.35;
                    double air=(grain-bass)*1.25, grit=raw-grain, x;
                    switch(id)
                    {
                        case 0:case 1:case 2:
                            x=(air+1.8*bass+.19*Note(t,380-53*id,3,-960))*Puff(t,.21+.044*id)
                              +.11*Note(t-.1,1661-id*126,18); break;
                        case 3:
                            x=1.3*Note(t,202,34,-820)+.44*Note(t,1195,12)
                                +.28*Note(t,2243,22)+grit*Math.Exp(-t*48); break;
                        case 4:
                            x=Note(t,162,25,-365)+.7*Note(t,276,27)
                                +.26*Note(t,765,17)+air*Math.Exp(-t*13); break;
                        case 5:
                            x=Note(t,112,10,-102)+.36*Note(t,561,9,-437)
                                +air*Math.Exp(-t*8)+grit*Puff(t-.04,.12); break;
                        case 6: // Bright bell, two beating partials and a descending weight.
                            x=Note(t,281,22,-1020)+.49*Note(t,1318,5)+.27*Note(t,1322,7)
                                +.23*Note(t-.018,1951,8)+.23*Note(t-.056,2640,9)+grit*Math.Exp(-t*44);break;
                        case 7:
                            x=(air+.52*grit+.23*Note(t,730,3,-1740))*Puff(t,.35); break;
                        case 8:
                            x=.48*Note(t,988,8)+.25*Note(t-.064,1480,6)
                                +air*Puff(t,.25)+.4*Note(t,162,14,-160); break;
                        case 9:
                            x=.29*Note(t,661,9,160)+.28*Note(t-.05,831,8,150)
                                +.25*Note(t-.11,991,9)+air*Puff(t,.24)*.35;break;
                        case 10:
                            x=(air+.67*grit+2*bass)*Puff(t,.23)+Note(t-.097,165,15,-560)
                                +.53*Note(t-.11,882,8,-80)+.33*Note(t-.12,1321,8)
                                +.46*air*Puff(t-.19,.38);break;
                        case 11:
                            x=Note(t,86,14,-100)+.57*Note(t,163,19,-257)+1.8*bass*Puff(t,.23);break;
                        case 12:
                            x=.38*Note(t,660,8)+.4*Note(t-.09,831,7)+.39*Note(t-.19,990,7)
                                +.2*Note(t-.28,1320,7);break;
                        case 14:
                            x=.47*Note(t,782,8,1400)+.22*Note(t-.1,1401,7,-830)
                                +.78*air*Puff(t,.39)+.34*air*Puff(t-.33,.27);break;
                        case 15:
                            x=.38*Note(t,474,7,1824)+.35*Note(t-.08,664,10,1202)
                                +.39*Note(t-.18,992,7,244)+.61*air*Puff(t,.34);break;
                        case 16:
                            x=(air+2.1*bass+.23*Note(t,184,5,-432))*Puff(t,.262)
                                +.29*Note(t-.149,117,15,-216)+.61*bass*Puff(t-.147,.301);break;
                        case 17:
                            x=.56*Note(t,524,20,-499)+.47*Note(t,1047,16,-512)
                                +.23*Note(t,1557,17,-510)+.83*air*Puff(t,.155)
                                +.11*Note(t-.07,1934,8,630);break;
                        case 18:
                            x=(air+grit)*(.37+.46*Math.Sin(t*163))*(Puff(t,.13)+Puff(t-.1,.16))
                               +.73*Note(t,631,18,-1980)+.32*Note(t-.09,1126,13,-2697);break;
                        case 19:
                            x=.46*Note(t,495,5)+.31*Note(t-.05,660,6)+.23*Note(t-.10,825,6)
                                +.14*Note(t-.16,1321,8)+.17*air*Puff(t,.31);break;
                        // Transients start at the instant of visual contact.
                        // The ring and arrow use short attacks, the hammer
                        // has two separate layers for metal and loose stone.
                        case 20:
                            x=1.12*Note(t,211,27,-1259)+.49*Note(t,1748,18)
                               +.26*Note(t,2493,23)+1.37*grit*Math.Exp(-t*65);break;
                        case 21:
                            x=.75*Note(t,288,32,-730)+.51*Note(t,1044,14,-383)
                               +.36*Note(t-.022,1564,11)+air*Math.Exp(-21*t);break;
                        case 22:
                            x=.77*Note(t,207,19,367)+.41*Note(t,893,12,1859)
                               +.23*Note(t-.038,1366,15,-600)+1.61*air*Math.Exp(-t*29)
                               +grit*(Puff(t-.043,.064)+.47*Puff(t-.107,.066));break;
                        case 23:
                            x=1.43*Note(t,125,12,-331)+.78*Note(t,304,18,-516)
                               +.41*Note(t,1143,9)+.19*Note(t,2167,12)+1.47*grit*Math.Exp(-t*37)
                               +(.21*grit+1.98*bass)*Puff(t-.028,.215);break;
                        case 24:
                            x=.93*Note(t,336,36,-1217)+.33*Note(t,2132,20)
                               +.26*Note(t-.018,1099,21,240)+1.7*air*Math.Exp(-t*69)
                               +.17*Note(t-.027,286,44,-800);break;
                        case 25:
                            x=.83*Note(t,198,28,-522)+.45*Note(t,1238,19,-1521)
                               +1.17*grit*Math.Exp(-t*65)+.72*grit*(Puff(t-.032,.034)+Puff(t-.083,.031))
                               +.39*Note(t-.06,743,28,-3150);break;
                        case 26:
                            x=.88*Note(t,172,19,-225)+.36*Note(t,663,8)+.25*Note(t-.017,987,8)
                               +.21*Note(t-.071,1323,8)+.81*air*Math.Exp(-t*29);break;
                        case 27:case 28:case 29:case 30:case 31:case 32:case 33:
                            double hz=id==27?660:id==28?782:id==29?587:id==30?329:id==31?880:id==32?740:523;
                            x=.39*Note(t,hz,13,id==29?518:0)+.26*Note(t-.045,hz*1.5,10)
                               +.13*Note(t-.079,hz*2,12)+.26*air*Puff(t,.137);
                            if(id==30)x+=.37*Note(t,164,14);
                            if(id==32)x+=.34*grit*Puff(t-.037,.067);
                            if(id==33)x+=.17*Note(t-.109,hz*2.5,9);
                            break;
                        case 34:
                            x=.36*Note(t,306,25,-360)+.32*Note(t-.057,216,25,-440)+.29*air*Puff(t,.1);
                            break;
                        default:
                            x=air*Puff(t,.28)+.45*Note(t-.08,773,9,-638)+.31*Note(t-.13,1160,9)
                               +.7*Note(t-.11,173,20,-330); break;
                    }
                    file.Write((short)(26600*Math.Tanh(x)*Math.Min(1,(n-j)/450.0)));
                }
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            clips[id]=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (!clips[id]) throw new InvalidOperationException("Missing generated sword sound "+path);
        }
        return clips;
    }
}
