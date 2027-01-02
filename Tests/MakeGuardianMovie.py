"""Cut the model turntable and the author's ClientSim reels at 30 fps.

Feed --forest the DawnPlay.FilmJourney directory, --patrol FilmIntro, --duels
FilmDuels and --keeper the final revision of FilmDuels with chapter 7 selected. The
numbers below are the edit decision list for this performance. For another
playthrough use the corresponding frames from its own frames.tsv.

--captains takes the FilmArsenal reel and uses CaptainMotion/ from the
Studio directory. These cuts start with a matched orbit and end with
the same character seen through the weapon of a different job.
"""
import argparse
import csv
import json
from pathlib import Path
import shutil
import subprocess as sp

HERE=Path(__file__).resolve().parent
ROOT=next(p.parent for p in [HERE,*HERE.parents] if (p.parent/'Assets/Dawn/World').is_dir())
WORLD=ROOT/'Assets/Dawn/World'
BUILD=ROOT/'Builds/七灯归途-守护者实录.mp4'
LABELS={
    'B1':('第一灯','鹿角与铜铃'),'B2':('第二灯','断翎与翼骨'),
    'B3':('第三灯','穹顶与垂须'),'B4':('第四灯','炉心与烟道'),
    'B5':('第五灯','瓷面与金扇'),'B6':('第六灯','残翼与雷纹'),
    'B7':('第七灯','斗笠与提灯'),'F3':('林庭','鹿纹与圆盾'),
    'F5':('林庭','甲片与獠牙'),'N6':('夜巡','龙须与鳞脊'),'N0':('夜巡','三尾与狐火'),
    'S22':('风蚀石峡','矿灯与晶簇'),'S32':('沉潮回廊','海螺与闸轮'),
    'S42':('赤炉铸城','重锤与背炉'),'S52':('镜月行馆','扇冠与双刃'),
    'S62':('雷冠高塔','雷羽与枪锋'),'S72':('归灯圣所','断笠与残灯')
}
TITLES={'N0':'衔火狐','N6':'噬灯螭'}
# name, source, first frame, frame count
SHOTS=[
    ('B1','studio',0,120),('B1','forest',865,45),('B1','forest',1386,75),
    ('F3','studio',0,60),('N6','studio',0,60),('N0','studio',0,60),('N0','patrol',286,60),
    ('B2','studio',0,120),('B2','duels',1012,120),
    ('B3','studio',0,120),('B3','duels',2354,120),
    ('B4','studio',0,108),('B4','duels',3584,36),('B4','duels',4018,72),
    ('B5','studio',0,108),('B5','duels',5426,108),
    ('B6','studio',0,108),('B6','duels',7858,54),('B6','duels',8142,54),
    ('B7','studio',0,108),('B7','keeper',2302,108)
]
CAPTAIN_MOVIE=ROOT/'Builds/七灯归途-六岸精英.mp4'
CAPTAIN_SHOTS=[]
WEAPONS=['芽纹剑','潮汐杖','炉心锤','回风环','雷索枪','照影弓']
for shore,start in enumerate((273,782,1078,1588,2415,3118),2):
    key=f'S{shore}2'
    CAPTAIN_SHOTS.extend([(key,'studio',0,108),(key,'captains',start,84)])
CAPTAIN_CUES=[
    (0.08,'GroveCue0',.18),(3.56,'Blade-ready-steel',.31),
    (3.72,'Blade-cut',.38),(4.50,'Blade-strike-steel',.39),
    (5.07,'Blade-sweep',.28),(5.67,'Blade-strike-steel',.34),
    (6.22,'Blade-strike-steel',.23),(7.12,'Blade-ready-tide',.28),
    (10.26,'Blade-strike-tide',.36),(10.95,'Blade-foam',.39),
    (11.30,'Blade-strike-tide',.44),(12.14,'Blade-strike-tide',.28),
    (12.84,'Blade-ready-hammer',.24),(16.76,'Blade-parry',.35),
    (17.43,'Blade-anvil',.33),(17.67,'Blade-strike-hammer',.37),
    (18.93,'Blade-strike-hammer',.31),(19.42,'Blade-ready-ring',.28),
    (23.11,'Blade-gale',.43),(23.37,'Blade-strike-ring',.31),
    (23.64,'Blade-strike-ring',.25),(24.30,'Blade-parry',.34),
    (24.99,'Blade-strike-ring',.36),(26.32,'Blade-ready-spear',.31),
    (29.49,'Blade-strike-spear',.38),(30.23,'Blade-parry',.31),
    (30.46,'Blade-ion',.31),(31.10,'Blade-strike-spear',.34),
    (31.77,'Blade-strike-spear',.21),(32.43,'Blade-ready-bow',.27),
    (35.70,'Blade-strike-bow',.38),(36.43,'Blade-parry',.29),
    (36.62,'Blade-string',.29),(36.72,'Blade-strike-bow',.32),
    (37.33,'Blade-string',.35),(37.46,'Blade-strike-bow',.37),(38.14,'NightCue1',.24)
]
# Sounds are the project's own baked instruments. This mix is not a
# recording of the user, their computer audio or a VRChat instance.
CUES=[
    (0.06,'Blade-ready-lantern',.26),(4.11,'Blade-ready-steel',.33),
    (5.20,'Blade-sweep',.30),(5.51,'Blade-strike-steel',.37),
    (6.57,'Blade-strike-steel',.39),(7.80,'Blade-strike-steel',.34),
    (8.04,'GroveCue0',.17),(10.03,'NightCue1',.21),(12.01,'Blade-bud',.19),
    (14.17,'Blade-cut',.43),(14.83,'Blade-parry',.35),(15.10,'Blade-gale',.22),
    (16,'Blade-ready-ring',.33),(20.23,'Blade-strike-ring',.36),(21.10,'Blade-gale',.28),
    (22.47,'Blade-parry',.42),(23.00,'Blade-strike-ring',.39),
    (24.06,'Blade-ready-tide',.46),(28.13,'Blade-foam',.38),(29.00,'Blade-strike-tide',.33),
    (29.83,'Blade-parry',.38),(31.83,'Blade-strike-tide',.32),
    (32.0,'Blade-ready-hammer',.36),(36.50,'Blade-sweep',.19),
    (37.37,'Blade-anvil',.29),(37.50,'Blade-strike-hammer',.38),(38.77,'Blade-parry',.33),
    (39.24,'Blade-ready-bow',.32),(42.93,'Blade-strike-bow',.33),(43.77,'Blade-string',.33),
    (45.53,'Blade-strike-bow',.37),(45.97,'Blade-parry',.33),(46.14,'Blade-string',.26),
    (46.44,'Blade-ready-spear',.39),(50.10,'Blade-strike-spear',.31),(50.93,'Blade-ion',.29),
    (51.57,'Blade-strike-spear',.31),(52.30,'Blade-strike-spear',.29),
    (52.77,'Blade-parry',.41),(53.10,'Blade-sweep',.24),
    (53.6,'Blade-ready-lantern',.39),(57.46,'Blade-daybreak',.32),
    (57.83,'Blade-strike-lantern',.34),(58.40,'Blade-strike-lantern',.23),
    (58.90,'KeeperNote4',.29),(59.33,'Blade-strike-lantern',.28),
    (59.77,'Blade-sweep',.19),(59.97,'Blade-parry',.37),(60.27,'Blade-strike-lantern',.21)
]
FF=['ffmpeg','-y','-hide_banner','-nostdin','-loglevel','error','-filter_complex_threads','4']
ENC=['-pix_fmt','yuv420p','-c:v','libx264','-preset','fast','-crf','16','-g','60','-threads','6',
     '-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709',
     '-video_track_timescale','30000']
MERGE_HEAD="""[Script Info]
ScriptType: v4.00+
PlayResX: 1920
PlayResY: 1080
ScaledBorderAndShadow: yes
WrapStyle: 2

[V4+ Styles]
Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding
Style: main,Lantern Script,43,&H00D8EEFF,&H000000FF,&H00132022,&H50121E20,0,0,0,0,100,100,2,0,1,0,0,5,0,0,0,1

[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
"""
def subtitles(work,i,title,source,code,v0,v1):
    rows=[MERGE_HEAD]
    def draw(text):
        rows.append('Dialogue: 0,0:00:00.00,0:00:06.00,main,,0,0,0,,'+text+'\n')
    def text(s,x,y,size,colour='D8EEFF',align=5,extra=''):
        draw(fr'{{\an{align}\pos({x},{y})\fs{size}\1c&H{colour}&{extra}}}'+s)
    def box(x,y,w,h,colour='8EC0EA',alpha='70'):
        draw(fr'{{\an7\pos({x},{y})\p1\1c&H{colour}&\1a&H{alpha}&}}m 0 0 l {w} 0 {w} {h} 0 {h}')
    chapter,part=LABELS[code]
    if source=='studio':
        for x in [52,1010]:
            box(x,90,858,1);box(x,995,858,1)
        box(959,115,2,853,alpha='AC')
        for y in [95,984]:
            draw(fr'{{\an7\pos(952,{y})\p1\1c&H8AC7F1&}}m 8 0 l 16 9 8 18 0 9')
        text('七 灯 归 途',52,47,33,'90C6EF',4)
        text(chapter+'    ·    '+title,960,47,50)
        text(part,1867,47,32,'BFCFCC',6)
        text('旧版    '+format(v0,',')+'  三角面',480,1037,36,'C7D1C5')
        text('新版    '+format(v1,',')+'  三角面',1440,1037,36,'8DCCFA')
    else:
        box(37,39,476 if source=='captains' else 444,65,'211A09','48')
        box(37,39,4,65,'85CAF5','00')
        heading='ClientSim  ·  '+title
        if source=='captains':heading='ClientSim  ·  '+WEAPONS[int(code[1])-2]+'  ／  '+title
        text(heading,58,71,29 if source=='captains' else 33,'D8EEFF',4,r'\bord0.8')
    name=f'caption{i:02d}.ass'
    (work/name).write_text(''.join(rows),encoding='utf-8-sig')
    return name

def load_metrics(studio, name):
    with (studio/name/'Totals.csv').open(encoding='utf-8-sig') as f:
        return {row['Key']:row for row in csv.DictReader(f)}


def command(args,work):
    sp.run([*FF,*args],cwd=work,check=True)


def edit(args):
    captains=bool(args.captains)
    shots=CAPTAIN_SHOTS if captains else SHOTS
    cues=CAPTAIN_CUES if captains else CUES
    motion='CaptainMotion' if captains else 'Motion'
    frames_required=1152 if captains else 1824
    duration=frames_required/30
    title='七灯归途 · 六岸精英' if captains else '七灯归途 · 守护者实录'
    work=(args.work or ROOT/('Logs/Studio/CaptainCut' if captains else 'Logs/Studio/Cut')).resolve()
    work.mkdir(exist_ok=True,parents=True)
    (work/'type').mkdir(exist_ok=True)
    shutil.copy2(ROOT/'Assets/Dawn/Editor/Typeset/LanternScript.ttf',work/'type'/'LanternScript.ttf')
    args.output=(args.output or (CAPTAIN_MOVIE if captains else BUILD)).resolve()
    args.output.parent.mkdir(parents=True,exist_ok=True)
    studio=args.studio.resolve()
    old,new=load_metrics(studio,'Before'),load_metrics(studio,'After')
    for variant,metrics in (('Before',old),('After',new)):
        record=ROOT/'Docs'/'工坊'/(variant+'.csv')
        if record.exists():
            with record.open(encoding='utf-8-sig') as f:
                released={r['Key']:r for r in csv.DictReader(f)}
            for actor in {shot[0] for shot in shots}:
                if any(released[actor][field]!=metrics[actor][field]
                       for field in ('Triangles','Vertices','Submeshes')):
                    raise ValueError(f'Outdated studio metrics for {variant} {actor}. Regenerate with LanternStudio.Reopen.')
    playlist=[]
    def clip(i,actor,source,first,n):
        title=TITLES.get(actor,new[actor]['Title'])
        caption=subtitles(work,i,title,source,actor,int(old[actor]['Triangles']),int(new[actor]['Triangles']))
        target=f'part{i:02d}.mp4'
        playlist.append("file '"+target+"'")
        if args.parts and i not in args.parts:return
        video=[]
        def frames(folder,stem,fmt,pad):
            for k in range(first,first+n):
                if not (folder/(stem+str(k).zfill(pad)+'.jpg')).is_file():
                    raise FileNotFoundError(f'{source} {actor} frame {k} in {folder}')
            video.extend(['-thread_queue_size','20','-framerate','30','-start_number',str(first),
                          '-i',folder/(stem+fmt+'.jpg')])
        labels='ass='+caption+':fontsdir=type'
        if source=='studio':
            for side in ('old','new'):
                frames(studio/motion/actor,side,'%04d',4)
            adjust=('scale=918:918:flags=lanczos:in_range=full:out_range=tv:'
                    'in_color_matrix=bt601:out_color_matrix=bt709,format=yuv420p,setsar=1,'
                    'pad=960:1080:20:80,fillborders=left=21:right=23:top=81:bottom=83:mode=smear')
            graph=f'[0:v]{adjust}[l];[1:v]{adjust}[r];[l][r]hstack=inputs=2,'+labels
        else:
            frames(getattr(args,source).resolve(),'','%06d',6)
            graph=('[0:v]scale=in_range=full:out_range=tv:in_color_matrix=bt601:out_color_matrix=bt709,'
                   'format=yuv420p,setsar=1,'+labels)
        if i==0:graph+=',fade=in:n=9'
        if i==len(shots)-1:graph+=f',fade=out:s={n-17}:n=17'
        command([*video,'-filter_complex',graph+'[scene]','-map','[scene]','-frames:v',str(n),'-an',*ENC,target],work)
        print(i,actor,source,first,n,flush=True)
    for i,shot in enumerate(shots):clip(i,*shot)
    if args.parts and not args.assemble:return
    (work/'edits.txt').write_text('\n'.join(playlist)+'\n',encoding='ascii')
    assert sum(row[-1] for row in shots)==frames_required
    command(['-f','concat','-safe','1','-i','edits.txt','-c','copy','picture.mp4'],work)
    if captains:
        inputs=['-i','picture.mp4','-i',WORLD/'NightShore1.wav']
        graph=['[1:a]aresample=48000,afade=t=in:d=0.16,volume=.86,pan=stereo|c0=c0|c1=c0[melody]']
        first_sound=2
    else:
        first_sound=3
        inputs=['-i','picture.mp4','-i',WORLD/'NightShore0.wav','-i',WORLD/'NightShore2.wav']
        graph=['[1:a]aresample=48000,afade=t=in:d=0.35,afade=t=out:st=31.85:d=0.15[m1]',
               '[2:a]aresample=48000,afade=t=in:d=0.065[m2]',
               '[m1][m2]concat=n=2:v=0:a=1,volume=.84,pan=stereo|c0=c0|c1=c0[melody]']
    links='[melody]'
    for i,(at,name,amount) in enumerate(cues):
        inputs.extend(['-i',WORLD/(name+'.wav')])
        node='sound'+str(i)
        gain=.88 if i%2==0 else 1
        graph.append(f'[{i+first_sound}:a]aresample=48000,volume={amount},pan=stereo|c0={gain}*c0|c1={1.88-gain}*c0,'
                     f'adelay={round(at*1000)}:all=1[{node}]')
        links+='['+node+']'
    graph.append(links+'amix=inputs='+str(len(cues)+1)+':duration=first:normalize=0,'
                 f'alimiter=limit=.87:attack=5:release=60:level=false:latency=true,afade=t=out:st={duration-1.2:.1f}:d=1.2[mix]')
    command([*inputs,'-filter_complex',';'.join(graph),'-map','0:v','-map','[mix]','-c:v','copy','-c:a','aac',
             '-b:a','192k','-ar','48000','-t',str(duration),'-movflags','+faststart',
             '-metadata','title='+title,args.output],work)
    data=json.loads(sp.check_output(['ffprobe','-v','error','-of','json','-show_streams',args.output]))
    v,a=data['streams']
    assert (v['width'],v['height'],v['codec_name'],v['pix_fmt'])==(1920,1080,'h264','yuv420p')
    assert v['nb_frames']==str(frames_required) and v['avg_frame_rate']=='30/1'
    assert a['sample_rate']=='48000' and a['channels']==2 and a['codec_name']=='aac'
    assert abs(float(a['duration'])-duration)<.06 and abs(float(v['duration'])-duration)<.03
    command(['-xerror','-i',args.output,'-f','null','-'],work)
    print(f'GUARDIAN MOVIE PASS 1920x1080 30p {frames_required} frames stereo',args.output.stat().st_size)


if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    for name in ('forest','duels','patrol','keeper','captains'):
        p.add_argument('--'+name,type=Path)
    p.add_argument('--studio',default=ROOT/'Logs/Studio',type=Path)
    p.add_argument('--work',type=Path)
    p.add_argument('--output',type=Path)
    p.add_argument('--parts',type=int,nargs='+',help='render only these zero-based shot indices')
    p.add_argument('--assemble',action='store_true',help='reuse remaining parts after a partial render')
    arguments=p.parse_args()
    if not arguments.captains and not all((arguments.duels,arguments.patrol,arguments.forest,arguments.keeper)):
        p.error('Provide --captains, or all four of --forest --patrol --duels --keeper.')
    edit(arguments)
