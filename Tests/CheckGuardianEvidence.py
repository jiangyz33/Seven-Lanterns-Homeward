"""Cross-check the published comparison with its Unity meshes and capture logs.

Run python -B Tests/CheckGuardianEvidence.py. Uses Python 3.10 or later and
optionally ffprobe. This is a snapshot comparison, independent of the SDK.
"""
import struct
import base64
import gzip
import math
import csv
import hashlib
import io
import json
import re
import shutil
import statistics as stats
import subprocess
import zipfile
from collections import Counter
from pathlib import Path

from PackBestiary import (ENCOUNTERS, FOLDERS, KEYS, KINDS, MATERIALS, OUT, PLATES, PLACES,
                          RECORD, ROOT, files, open_record)

TABLES = ROOT / 'Docs' / '工坊'


def require(condition, where):
    if not condition:
        raise ValueError(str(where))


def rows(content):
    return list(csv.DictReader(io.StringIO(content.decode('utf-8-sig'))))


def table(name):
    return rows((TABLES / (name + '.csv')).read_bytes())


def captures(z):
    require(sorted(z.namelist()) == sorted(files()), 'unexpected comparison files')
    require(z.testzip() is None, 'damaged comparison zip')
    figures = {}
    parts = {}
    lamps = {}
    for folder in ('Before', 'After'):
        group = rows(z.read(folder+'/Totals.csv'))
        require(sorted(d['Key'] for d in group) == sorted(KEYS), folder)
        figures[folder] = group
        require(table(folder) == group, folder+' totals')
        pieces = rows(z.read(folder+'/Parts.csv'))
        require(len(pieces) == 254, folder+' parts')
        parts[folder] = pieces
        for d in group:
            key = d['Key']
            children = [part for part in pieces if part['Key'] == key]
            require(sum(len(p['Materials'].split('/')) for p in children) == int(d['Submeshes']), key)
            for field in ('Triangles', 'Vertices'):
                require(sum(int(p[field]) for p in children) == int(d[field]), (key, field))
            require(max(int(p['Vertices']) for p in children) < 65535, key)
        lamps[folder] = rows(z.read(folder+'/Visibility.csv'))
    manifest = table('Carvings')
    index = {d['Asset']: d for d in manifest}
    require(len(index) == len(manifest) == 247, 'mesh manifest')
    revised = 0
    for x, y in zip(parts['Before'], parts['After'], strict=True):
        same = ('Key', 'Part', 'LocalPosition', 'Asset', 'Materials')
        require(all(x[k] == y[k] for k in same), x['Asset'])
        changed = x['Triangles'] != y['Triangles']
        revised += int(changed)
        if y['Part'] == 'core':
            require(x == y, 'lamp geometry '+y['Key'])
        key = y['Asset']
        if key == 'Library/unity default resources':
            require(not changed and y['Part'].startswith('extra'), key)
            continue
        require(re.fullmatch(r'Assets/Dawn/World/Carving\d+\.asset', key), key)
        record = index[key]
        require(all(y[k] == record[k] for k in ('Key','Part','Triangles','Vertices')), key)
        require(int(changed) == int(record['Replaced']), 'revision '+key)
        require(hashlib.sha256((ROOT/key).read_bytes()).hexdigest() == record['SHA256'], key)
    require(revised == 192, 'revision count')
    for field, expected in [('Triangles',(142294,565970)), ('Vertices',(426868,424649)), ('Submeshes',(423,423))]:
        sums = tuple(sum(int(g[field]) for g in a) for a in figures.values())
        require(sums == expected, (field, sums))
    require(table('Bench') == rows(z.read('Bench.csv')), 'benchmark CSV')
    bench = table('Bench')
    require(len(bench) == 22 and len({t['Scene'] for t in bench}) == 11, 'render groups')
    for scene in {t['Scene'] for t in bench}:
        pair = [s for s in bench if s['Scene'] == scene]
        require({s['Variant'] for s in pair} == {'Before','After'}, scene)
        for sample in pair:
            points = [float(sample['Pass'+str(i)]) for i in range(1,34)]
            require(min(points)>0 and abs(stats.median(points)-float(sample['MedianMs'])) < .00011, scene)
    require([len(x) for x in lamps.values()] == [930,930], 'lamp positions')
    for x,y in zip(lamps['Before'], lamps['After'], strict=True):
        require(all(x[key] == y[key] for key in ['Key','Eye','Distance','Yaw']), x)
        for sample in (x,y):
            require(abs(100*int(sample['Seen'])/int(sample['Alone'])-float(sample['Percent']))<.006, sample)
    for label, mean, hidden in [('Before',81.58,42),('After',98.86,0)]:
        values = [float(x['Percent']) for x in lamps[label]]
        require(abs(stats.mean(values)-mean) < .006 and sum(v<1 for v in values)==hidden, label+' lamp visibility')
    print('GUARDIANS GEOMETRY PASS models=38 meshHashes=247 rebuilt=192 slots=423 renders=11 lampPairs=930')



def motion_fields(actor, tag, data, uv, count):
    offsets = struct.iter_unpack('<4f', data)
    weights = struct.iter_unpack('<2f', uv[1])
    cloth = struct.iter_unpack('<2f', uv[0] or bytes(8*count))
    key = actor+'.'+tag
    moving = hooks = 0
    require(len(data)==16*count and len(uv[1])==8*count, key+' channel size')
    for vector, (ao, rate), texture in zip(offsets, weights, cloth, strict=True):
        require(all(math.isfinite(f) for f in vector), key+' invalid vertex')
        if rate == 1:
            require(not any(vector), key+' unmarked travel')
            continue
        require((1.5<=rate<=8.99 or 11.5<=rate<=16 or 21.5<=rate<=26
                 or 31.5<=rate<=36 and abs(vector[0])<=.16), key+' angular speed')
        require(math.dist((ao,rate),texture)>.00099 and math.dist((ao,rate),vector[:2])>.00099, key+' alias')
        require(sum(v*v for v in vector)<1024 and sum(v*v for v in vector[:3]) < (20 if rate>10 else .049), key+' range')
        require((actor in ('N0','N6')) == (rate>=30), key+' tail rotations')
        hooks += int(10<rate<20)
        moving += 1
    return count, moving, hooks


def breeze(measured):
    keys={'B1.head','B2.hem','B3.l','B3.r','B4.body','B5.hem','B6.body','B7.hem',
          'B7.l','F2.tuft','F4.tuft','N0.tail','N6.tail'}
    data = table('Breeze')
    require(len(data)==13 and set(measured)==keys=={t['Key']+'.'+t['Part'] for t in data}, 'travel groups')
    for t in data:
        key = t['Key']+'.'+t['Part']
        moving = measured[key]
        require(moving == tuple(int(t[q]) for q in ('Vertices','Moving','Hinges')), key+' travel totals')
        require(int(t['Frames'])==120 and int(t['Escaped'])==int(t['Switched'])==0, key+' support')
        require(0<float(t['MaxStep'])<=.025 and 0<float(t['MaxOffset'])<=.215, key+' distance')
        lower, upper = (.68,1.38) if key == 'B4.body' else (.802,1.21)
        if moving[1]==moving[2]:
            lower,upper = .99995,1.00005
        require(lower<=float(t['MinLengthRatio'])<=1<=float(t['MaxStretch'])<=upper, key+' extension')
    require([sum(a[i] for a in measured.values()) for i in range(3)]==[44051,20468,3049], 'travel budget')
    packed = table('Packed')
    assets = {Path(s['Asset']).stem:s for s in table('Carvings')}
    require(len(packed)==247 and {s['Mesh'] for s in packed}==set(assets), 'packed set')
    for t in packed:
        name = t['Mesh']
        key = t['Key']+'.'+t['Part']
        item = assets[name]
        require(all(t[f]==item[f] for f in ('Key','Part','Vertices','Triangles')), key+' payload')
        require(int(t['UV4'])==(4 if key in keys else 0), key+' motion arity')
        require(all(re.fullmatch('[a-f0-9]{64}',t[f]) for f in ('VertexSHA256','IndexSHA256')), key+' buffer signatures')
    require(sum(int(t['Slots']) for t in packed)==416, 'material total')
    print('GUARDIANS BREEZE PASS parts=13 streamed=44051 moving=20468 hooks=3049 samples=120 packed=247')


def still():
    data = table('Still')
    checks = {(x['Key'],x['Variant'],int(x['Yaw']),float(x['Time'])) for x in data}
    require(len(data)==456 and checks=={(k,v,y,t) for k in KEYS for v in FOLDERS
         for y in (36,141) for t in (.31,1.17,2.93)},'static captures')
    require(all(int(x['PixelsChanged'])==0 for x in data), 'stillness')
    for variant,parts in [('Before',254),('After',241)]:
        for yaw in (36,141):
            for sec in (.31,1.17,2.93):
                require(sum(int(x['Parts']) for x in data if x['Variant']==variant and
                    int(x['Yaw'])==yaw and float(x['Time'])==sec)==parts, 'stillness counts')
    before = table('StillBefore')
    require(len(before)==456, 'missing initial run')
    for old,new in zip(before,data,strict=True):
        require(all(old[k]==new[k] for k in ('Key','Variant','Parts','Yaw','Time')), old)
    changed = [s for s in before if int(s['PixelsChanged'])]
    require(len(changed)==138 and len({x['Key'] for x in changed})==23 and
            {x['Variant'] for x in changed}=={'Before'}, 'initial UV alias')
    require(sum(int(s['PixelsChanged']) for s in before)==2814380, 'alias count')
    print('GUARDIANS STILL PASS old=254 current=241 viewPairs=456 changed=0')


def stored_parts(z, variant, actor, parts, movement):
    """Read the BinaryWriter snapshots independently, including materials and every 16-bit index."""
    owner = variant+'/'+actor
    reader = io.BytesIO(z.read(variant+'/Original/'+actor+'.bin'))

    def block(n):
        require(0 <= n <= 2_500_000, 'block size '+owner)
        b = reader.read(n)
        require(len(b)==n, 'truncated stream '+owner)
        return b

    def integer():
        return struct.unpack('<i',block(4))[0]

    def name():
        length = 0
        for shift in range(0,35,7):
            part = block(1)[0]
            length |= (part & 127) << shift
            if part < 128:
                return block(length).decode('utf-8')
        raise ValueError('name length '+owner)

    records = [d for d in parts if d['Key']==actor]
    require(integer()==len(records),owner+' parts')
    for expected in records:
        tag, label = name(), name()
        require(tag==expected['Part'] and label,owner+' '+tag)
        basis = struct.unpack('<16f',block(64))
        require(all(math.isfinite(v) for v in basis),owner+' matrix')
        count = integer()
        require(3<=count<65535 and count==int(expected['Vertices']),owner+' vertices')
        positions, normals = block(12*count), block(12*count)
        colors = block(4*count)
        uv = [block(8*count) if block(1)[0] else b'' for _ in range(2)]
        for channel in (positions,normals,*uv):
            require(all(math.isfinite(t) for t, in struct.iter_unpack('<f',channel)),owner+' vertex stream')
        slots = expected['Materials'].split('/')
        slot_count = integer()
        require(abs(slot_count)==len(slots),owner+' material count')
        if slot_count < 0:
            require(variant=='After' and tag!='core', owner+' invalid motion')
            key = actor+'.'+tag
            require(key not in movement, key+' repeated')
            movement[key] = motion_fields(actor,tag,block(16*count),uv,count)
        n = 0
        for material in slots:
            require(name()==material,owner+' material')
            size = integer()
            require(0<=size<=250000 and size%3==0,owner+' index count')
            indices = block(size*2)
            require(all(index<count for index, in struct.iter_unpack('<H',indices)),owner+' index')
            n += size
        require(n==3*int(expected['Triangles']),owner+' triangles')
        yield tag, positions
    require(reader.read()==b'',owner+' trailing data')


def carry(z):
    movement = {}
    sleeves = {}
    for variant in FOLDERS:
        parts = rows(z.read(variant+'/Parts.csv'))
        for k in KEYS:
            for tag, pos in stored_parts(z,variant,k,parts,movement):
                if variant=='After' and k in ('F1','F3','F7') and tag=='limb0':
                    sleeves[k] = pos
    breeze(movement)
    still()
    updated = b''.join(sleeves[k] for k in ('F1','F3','F7'))
    earlier = gzip.decompress((TABLES/'Guard.xyz.gz').read_bytes())
    require(len(earlier)==len(updated)==8412*12,'forest arm vertex count')
    a = math.radians(-22)
    distances = []
    for (x,y,z0),new in zip(struct.iter_unpack('<3f',earlier),struct.iter_unpack('<3f',updated),strict=True):
        reference = (x*math.cos(a)+z0*math.sin(a),y,z0*math.cos(a)-x*math.sin(a))
        distances.append(math.dist(reference,new))
    require(max(distances)<.000001,'weapon rest transform')
    values = table('Carry')
    require([int(d['Unit']) for d in values]==[1,3,7,11,13],'forest and lake arms')
    for field,expected in [('StrikeSamples',2046),('RestSamples',85)]:
        require(sum(int(d[field]) for d in values)==expected,'weapon poses')
    for field in ('MaxDeltaMetres','MaxRestDeltaMetres'):
        require(all(0<=float(d[field])<.000001 for d in values),field)
    old = table('BeforeCarry')
    new = rows(z.read('After/Visibility.csv'))
    headings = ('Key','Eye','Distance','Yaw','Alone')
    for before,after in zip(old,new,strict=True):
        require(all(before[k]==after[k] for k in headings),'arm samples')
        if before['Key'] not in sleeves:
            require(before==after,'unexpected rest change '+before['Key'])
    for group,mean,hidden in ((old,87.638,6),(new,98.972,0)):
        focus = [float(d['Percent']) for d in group if d['Key'] in sleeves]
        require(len(focus)==90 and abs(stats.mean(focus)-mean)<.0007,'lamp coverage')
        require(sum(v<1 for v in focus)==hidden,'occluded arm lamps')
    print('GUARDIANS HANDS PASS binaries=76 sleeveVertices=8412 strikePoses=2046 rests=85 lampViews=90')


def charges():
    forms = {'S20','S22','S30','S50','S51','S62','S70','B2','B5','B6'}
    heights = {.72,1.05,1.6,1.755,2.05,2.45}
    poses = table('Charges')
    require(len(poses)==60 and {(r['Form'],float(r['Eye'])) for r in poses}==
            {(f,h) for f in forms for h in heights},'charge groups')
    for field,count in [('Probes',72900),('Reduced',39270),('Folded',1959),
                        ('Distant',9720),('OldIntrusions',21434),('NewIntrusions',0)]:
        require(sum(int(r[field]) for r in poses)==count,field)
    for r in poses:
        require(int(r['Probes'])==1215 and int(r['Distant'])==162,r)
        require(0<=int(r['Folded'])<=int(r['Reduced'])<=int(r['Probes'])-162,r)
        require(float(r['MinimumPlane'])>=.4749 and float(r['MaxPivotDrift'])<.000001,r)
    tests = table('Rush')
    require(Counter(d['Take'] for d in tests)==Counter(Duels=732,Thunder=497,Dance=34,Arsenal=144,Sword=126),
            'passing samples')
    index = {(r['Take'],r['Frame']):r for r in tests}
    require(len(index)==len(tests),'repeated frame')
    for sample in tests:
        size = float(sample['Scale'])
        before = float(sample['SurfaceBefore'])
        after = float(sample['SurfaceAfter'])
        require(0<=size<=1 and min(before,after)>=0,sample)
        if size==1:
            require(before==after,sample)
        elif size==0:
            # Mesh shrinks to its pivot, it contributes no visible surface in this frame.
            require(abs(after-float(sample['EyeToPivot']))<.0001,sample)
        if size>0:
            require(after>=.5199,sample)
        require(sample['Seat']==('2' if sample['Take'] in ('Arsenal','Sword') else '3'),sample)
    require(sum(float(d['Scale'])==0 for d in tests)==10,'collapsed suits')
    require(sum(float(d['Scale'])<1 for d in tests)==1029,'scaled suits')
    require(sum(float(d['SurfaceBefore'])<.3 for d in tests)==94,'near samples')
    require(min(float(d['SurfaceBefore']) for d in tests)==.00072,'initial proximity')
    require(min(float(d['SurfaceAfter']) for d in tests if float(d['Scale'])>0)==.52012,'protected proximity')
    # The complete combat window also includes approaches, ranged attacks and recovery.
    caps = table('Captains')
    require(Counter(d['Take'] for d in caps)==Counter(Arsenal=2691,Sword=2604),'encounter samples')
    seen = {}
    shared = 0
    other = []
    for d in caps:
        c = int(d['Chapter'])
        require(2<=c<=7 and int(d['HeroHP'])>0 and float(d['Surface'])>=0,d)
        require(int(d['Job'])==(0 if d['Take']=='Sword' else [0,2,3,1,5,4][c-2]),d)
        key = (d['Take'],c)
        if key in seen:
            prev = seen[key]
            require(int(d['Frame'])==int(prev['Frame'])+1 and int(d['EnemyHP'])<=int(prev['EnemyHP']),d)
            require(int(d['Attack'])>=int(prev['Attack']),d)
        seen[key] = d
        hit = index.get((d['Take'],d['Frame']))
        if hit:
            require(hit['SurfaceAfter']==d['Surface'] and hit['Job']==d['Job'] and hit['Chapter']==d['Chapter'],d)
            shared += 1
        elif float(d['Surface'])<.52:
            other.append((d['Take'],int(d['Frame']),float(d['Surface'])))
    require(shared==270 and len(seen)==12 and all(int(d['Attack'])>=10 for d in seen.values()),'capture matches')
    require(other==[('Arsenal',429,.39103)],'outside lunge: pick during a turn')
    print('GUARDIANS PASSAGE PASS forms=10 poses=72900 selected=1533 hidden=10 combat=5295 overlaps=270')


def twins():
    rows2 = table('Twins')
    targets = {('S32','S42'):(30.679,34.502),('S61','S71'):(0,40.630)}
    require(len(rows2)==288 and {(d['Left'],d['Right'],d['Stage'],int(d['Heading']),int(d['Pitch'])) for d in rows2}
            =={(a,b,k,y,p) for a,b in targets for k in FOLDERS for y in range(0,360,15) for p in (-18,0,18)},
            'cross-shore pairs')
    for d in rows2:
        one,two,both,total = (int(d[k]) for k in ('First','Second','Both','Union'))
        require(0<both<=min(one,two) and total==one+two-both,d)
        require(abs(100*(1-both/total)-float(d['DistinctPercent']))<.00006,d)
    for (a,b),values in targets.items():
        for f,expected in zip(FOLDERS,values):
            measured = [float(d['DistinctPercent']) for d in rows2 if d['Stage']==f and d['Left']==a and d['Right']==b]
            require(abs(stats.mean(measured)-expected)<.0006,'silhouette '+a+' '+b)
    print('GUARDIANS TWINS PASS crossShorePairs=2 headings=24 elevations=3 views=288')


def camera():
    proof = table('Melee')
    pose_records = {}
    with (TABLES/'poses.txt').open(encoding='utf-8-sig') as reader:
        for raw in reader:
            v = raw.strip().split()
            require(len(v)==148, 'pose format')
            if v[1] == '40':
                pose_records[v[0]] = v[2]
    require(len(proof)==683 and all(d['Move']==pose_records[d['Frame']] for d in proof), 'near encounter frames')
    require(sum(float(t['HeadOffset'])>.0001 for t in proof) == 162, 'moved head')
    for prefix,count,mean,rush in [('Old',76,85.59,50.454), ('New',0,99.34,99.035)]:
        read_area = lambda d: float(d[prefix+'Visible'])
        require(abs(stats.mean(map(read_area,proof))-mean) < .006, prefix)
        require(sum(int(d[prefix+'Blocked']) for d in proof) == count, prefix)
        charge = [read_area(d) for d in proof if d['Move']=='4']
        require(len(charge)==193 and abs(stats.mean(charge)-rush) < .0012, 'charge')
    eyes = table('EyeRoom')
    require(len(eyes)==24 and len({r['Eye'] for r in eyes})==6, 'heights')
    require(sum(int(s['Observations']) for s in eyes)==24192, 'camera positions')
    require(min(float(s['LowestMargin']) for s in eyes)==.5101, 'nearest airborne element')
    luma = table('Luma')
    require(len(luma) == 8987, 'duel frames')
    for take,start,total,flat,high,peak in [
            ('Before',10289,2986,20,38,224.574),
            ('Distance',58,3021,0,14,203.604),
            ('Veil',58,2980,0,12,178.56)]:
        clips = [d for d in luma if d['Take']==take]
        require([int(d['Frame']) for d in clips] == list(range(start,start+total)), take)
        require(sum(float(d['YLOW'])>145 for d in clips)==flat, take)
        require(sum(float(d['YAVG'])>172 for d in clips)==high, take)
        require(max(float(d['YAVG']) for d in clips)==peak, take)
    print('GUARDIANS CAMERA PASS stagPairs=683 chargePairs=193 finaleProbes=24192 recordedFrames=8987')


def embedded(z):
    # Check the model data actually embedded in the standalone book.
    page = OUT.read_bytes()
    found = set()
    model_refs = {key+'_'+side: folder+'/Original/'+key+'.bin'
                  for key in KEYS for side, folder in zip(KINDS,FOLDERS)}
    pictures = {'field-'+name+side: ROOT/'Docs'/'Preview'/(name+side+'.jpg')
                for name in ENCOUNTERS for side in ('Old','New')}
    pattern = br'<script type="application/octet-stream" id="data-([^"]+)">([^<]+)</script>'
    for m in re.finditer(pattern, page):
        name = m[1].decode('ascii')
        require(name not in found, name+' repeated in viewer')
        found.add(name)
        src = base64.b64decode(m[2], validate=True)
        if name in model_refs:
            require(gzip.decompress(src)==z.read(model_refs[name]),name+' mesh')
        elif name in pictures:
            require(src==pictures[name].read_bytes(),name+' photo')
        else:
            require(src[:4]==b'RIFF' and src[8:12]==b'WEBP',name+' webp')
    require(found == set(PLATES+PLACES+list(MATERIALS)) | set(pictures) | set(model_refs), 'embedded asset names')
    require(len(pictures)==32 and len(model_refs)==76 and len(PLATES)==380 and len(PLACES)==76, 'assets in book')
    print('GUARDIANS BOOK PASS models=76 fieldShots=32 gallery=380 locations=76 atlases=3')


def proximity():
    passing = table('Passing')
    require(len(passing)==21 and len({(d['Kind'],d['Champion'],d['Seal']) for d in passing})==21,'passing sets')
    for sample in passing:
        require(int(sample['Kind']) in range(7), 'mask ID')
        require((sample['Champion'],sample['Seal']) in [('False','False'),('True','False'),('True','True')], 'mask role')
        require(int(sample['Samples'])==2304 and int(sample['Far'])==288,'pose count')
        require(float(sample['MaxMove'])<=.7002 and float(sample['MaxAngularError'])<.0002, 'visual pivot')
        require(float(sample['MinimumBound'])>=.4248, 'eye bound')
    require(sum(int(s['Hidden']) for s in passing)==3504, 'collapsed meshes')
    contact = table('Contacts')
    require(len(contact)==len({(r['Frame'],r['Slot']) for r in contact})==80, 'crossing pairs')
    require(Counter(int(r['Kind']) for r in contact)==Counter({0:14,3:51,4:14,6:1}), 'sampled masks')
    for r in contact:
        require(0<=float(r['Retreat'])<=.7002 and 0<=float(r['Scale'])<=float(r['OriginalScale']),r)
        for variant in ('Before','After'):
            require(float(r['Plane'+variant])+.0449<=float(r['Surface'+variant]),r)
        require(float(r['SurfaceBefore'])<=float(r['SurfaceAfter']) and float(r['PlaneAfter'])>=.42,r)
    require([min(float(r['Surface'+variant]) for r in contact) for variant in ('Before','After')]==[.41160,.86040],
            'nearest triangle')
    print('GUARDIANS CLOSE PASS masks=7 poses=48384 collapsed=3504 distant=6048 contactPairs=80 nearest=0.41160/0.86040')



def distinction():
    data = table('Profiles')
    combinations = {(d['Stage'],d['Rank'],int(d['Heading']),int(d['Pitch'])) for d in data}
    means = [('S22',29.448,35.439),('S52',23.427,34.214),('S62',31.820,37.929),('S72',23.298,34.086)]
    require(len(data)==576 and combinations=={(s,k,y,a) for s in FOLDERS for k,_,_ in means
                                              for y in range(0,360,15) for a in (-18,0,18)},'outline groups')
    for d in data:
        soldier,leader,both,union = (int(d[k]) for k in ('Regular','Leader','Both','Union'))
        require(0<both<=min(soldier,leader) and union==soldier+leader-both, d)
        require(abs(100*(1-both/union)-float(d['DistinctPercent']))<.00006,d)
    for k,old,new in means:
        for s,mean in zip(FOLDERS,(old,new)):
            values=[float(d['DistinctPercent']) for d in data if d['Stage']==s and d['Rank']==k]
            require(abs(stats.mean(values)-mean)<.00061,'silhouette '+k)
    print('GUARDIANS PROFILES PASS rankPairs=4 headings=24 elevations=3 views=576')


def binocular():
    groups = {f'B{i}':[f'B{i}'] for i in range(1,8)}
    groups.update(Lake4=['F1','F2','F3','F5'],Pass3=['S60','S62','S61'],
                  Night5=['N0','N1','N3','N2','N4'],Dragon5=['N6']*5)
    figures = [{item['Key']: item for item in table(f)} for f in FOLDERS]
    for name,n,first,last,prefix in [('Bench',33,'SourceTris','UpgradeTris',''),
                                     ('Binocular',35,'OriginalTriangles','RevisedTriangles','Pair'),
                                     ('BenchLoaded',33,'SourceTris','UpgradeTris',''),
                                     ('BinocularLoaded',35,'OriginalTriangles','RevisedTriangles','Pair')]:
        results = table(name)
        require(len(results)==22 and {(s['Scene'],s['Variant']) for s in results}
                =={(k,f) for k in groups for f in FOLDERS},name+' scenes')
        for s in results:
            labels = groups[s['Scene']]
            for g,field in zip(figures,(first,last)):
                require(sum(int(g[k]['Triangles']) for k in labels)==int(s[field]),s['Scene']+' triangles')
                require(sum(int(g[k]['Submeshes']) for k in labels)==int(s['Slots']),s['Scene']+' submeshes')
            values = sorted(float(s['Pass'+str(i)]) for i in range(1,n+1))
            require(all(math.isfinite(x) and x>0 for x in values), 'timings')
            require(abs(stats.median(values)-float(s[prefix+'MedianMs']))<.00011, 'median '+name)
            require(abs(values[math.ceil(.95*n)-1]-float(s[prefix+'P95Ms']))<.00011, 'p95 '+name)
    print('GUARDIANS COST PASS scenes=11 groups=88 timingSamples=2992')



def photographs(z):
    records = rows(z.read('Portraits/Cameras.csv'))
    require(len(records)==38 and {r['Key'] for r in records}==set(KEYS), 'locations')
    for rec in records:
        f = [float(rec['Fwd'+c]) for c in 'XYZ']
        pos = [float(rec[c]) for c in 'XYZ']
        lens = [float(rec['Camera'+c]) for c in 'XYZ']
        require(abs(math.hypot(*f)-1)<.00002 and 41<=float(rec['Fov'])<=55,rec)
        delta = [a-b for a,b in zip(pos,lens)]
        require(1.0<math.hypot(*delta)<25 and sum(a*b for a,b in zip(delta,f))>0,rec)
    digests = set()
    for group, shots in [('Gallery',PLATES), ('Portraits',PLACES)]:
        for name in shots:
            raw = z.read(group+'/'+name+'.jpg')
            # JPEG SOI, baseline or progressive SOF with 1080x1080, EOI.
            require(raw.startswith(b'\xff\xd8') and raw.endswith(b'\xff\xd9') and
                    re.search(br'\xff[\xc0\xc2]\x00\x11\x08\x04\x38\x04\x38',raw[:4096]),name)
            digest = hashlib.sha256(raw).digest()
            require(digest not in digests,'duplicate shot '+name)
            digests.add(digest)
    print('GUARDIANS PLATES PASS cameras=38 dimensions=1080 pairs=228 unique=456')


def field_trials():
    variants = ['Earlier','Sculpted','Moving','Living']
    groups = {f'B{i}':[f'B{i}'] for i in range(1,8)}
    groups.update(Lake4=['F1','F3','F2','F5'],Pass3=['S60','S62','S61'],
                  Night5=['N0','N1','N3','N2','N4'],
                  Night14=['N'+s for s in '03504121462316'])
    figures = [{i['Key']: i for i in table(f)} for f in FOLDERS]
    base=groups.copy()
    for name in ('FieldLoaded',):
        groups=base.copy()
        results = table(name)
        require(len(results)==4*len(groups) and {(s['View'],s['Variant']) for s in results}
                =={(v,w) for v in groups for w in variants},name+' scenes')
        for s in results:
            view = s['View']
            labels = groups[view]
            bodies = figures[int(s['Variant']!='Earlier')]
            shadows = 0 if s['Variant']!='Living' or view in ('Lake4','B1') else len(labels)
            if view in ('Fencer3','Dancer3') and shadows:
                shadows=1
            require(int(s['Actors'])==len(labels) and int(s['Contacts'])==shadows,s)
            require(int(s['Triangles'])==sum(int(bodies[k]['Triangles']) for k in labels)+2*shadows,s)
            require(int(s['Slots'])==sum(int(bodies[k]['Submeshes']) for k in labels)+shadows,s)
            values = sorted(float(s['Pass'+str(i)]) for i in range(1,33))
            require(all(math.isfinite(x) and x>0 for x in values), 'field timings')
            require(abs(stats.median(values)-float(s['MedianMs']))<.00011 and
                    abs(values[30]-float(s['P95Ms']))<.00011, 'field median or P95 '+view)
        for view in groups:
            particles = {int(s['Particles']) for s in results if s['View']==view}
            require(len(particles)==1 and next(iter(particles))>0,'field weather '+view)
    floor = table('Footfall')
    keys = {s for s in KEYS if s[0] in 'SB' and s!='B1'} | {'Nslot'+str(i) for i in range(5)}
    require(len(floor)==29 and {r['Key'] for r in floor}==keys,'receivers')
    for r in floor:
        normal,half,folded,flat,hidden = [int(r[s]) for s in ['Normal','HalfFade','Folded','Collapsed','Hidden']]
        require(normal>3000 and hidden==0 and abs(float(r['RootY']))<.0001,r)
        if r['Key'][0]=='N':
            require(normal==half==folded==flat,r)
        else:
            require(normal*.2<half<normal*.84 and folded==flat==0,r)
    print('GUARDIANS FIELD PASS scenes=11 variants=4 samples=1408 contacts=29')


def living():
    # All samples from the two contiguous reels. Surface is the nearest
    # triangle in that frame. A zero scale removes the suit for one frame.
    contacts, rush = table('ActiveContacts'), table('ActiveRush')
    require(len(contacts)==109==len({(r['Frame'],r['Slot']) for r in contacts}), 'night paired frames')
    require(Counter(int(r['Kind']) for r in contacts)==Counter({0:12,3:78,4:2,6:17}), 'night assignments')
    require(min(float(r['SurfaceBefore']) for r in contacts)==.06012, 'night contact before')
    require(min(float(r['SurfaceAfter']) for r in contacts)==.72029, 'night contact after')
    for t in contacts:
        require(int(t['Frame'])<=3710 and 0<=float(t['Retreat'])<=.7 and
                0<float(t['Scale'])<=float(t['OriginalScale']) and
                float(t['SurfaceAfter'])>=float(t['SurfaceBefore']),t)
    require(len(rush)==len({t['Frame'] for t in rush})==677,'duel sample count')
    require(Counter(int(t['Chapter']) for t in rush)==Counter({2:34,5:34,6:492,7:117}),'duel assignments')
    for t in rush:
        require(int(t['Frame'])<=13158 and int(t['Seat'])==3, t)
        size = float(t['Scale'])
        before,after = float(t['SurfaceBefore']),float(t['SurfaceAfter'])
        require(0<=size<=1 and min(before,after)>=0, t)
        if size==1:
            require(before==after, t)
        if size==0:
            require(abs(float(t['EyeToPivot'])-after)<.0001, t)
        else:
            require(after>=.51999, t)
    require(sum(float(t['Scale'])<1 for t in rush)==474 and sum(float(t['Scale'])==0 for t in rush)==1,
            'duel adjusted')
    require(sum(float(t['SurfaceBefore'])<.3 for t in rush)==32 and
            min(float(t['SurfaceBefore']) for t in rush)==.00295 and
            min(float(t['SurfaceAfter']) for t in rush if float(t['Scale'])>0)==.52134, 'duel minima')
    print('GUARDIANS LIVE PASS night=109 min=.72029 duels=677 min=.52134 folded=1')



def reflections():
    poses = table('Mirrors')
    heights = [.72,1.05,1.60,1.755,2.05,2.45]
    parts = {(key,i,h) for key in ['S52','B5'] for i in [0,1] for h in heights}
    def ident(r):
        return (r['Key'],int(r['Copy']),float(r['Eye']))
    require(len(poses)==24 and {ident(r) for r in poses}==parts, 'mirror sampling')
    for r in poses:
        require(int(r['Probes'])==2052 and int(r['Distant'])==324 and int(r['FloorChecks'])==6156,r)
        require(float(r['MinClearance'])>.598 and not int(r['NowNear']),r)
        require(0<int(r['Folded'])<int(r['PriorNear']) and
                int(r['Folded'])+int(r['Reduced'])+int(r['Distant'])<=2052,r)
    require([sum(int(r[k]) for r in poses) for k in ['Probes','FloorChecks','PriorNear','Distant']]
            ==[49248,147744,21600,7776], 'mirror totals')
    gap=min(float(r['MinClearance']) for r in poses)
    require(gap==.657488,'mirror minimum')
    stereo=table('MirrorStereo')
    depths = [.38,.72,1.08,1.35,1.9,4.3]
    require(len(stereo)==288 and
            {(ident(r),float(r['Distance']),int(r['Side'])) for r in stereo}==
            {(part,d,s) for part in parts for d in depths for s in [-1,1]},'stereo rig')
    for r in stereo:
        d=float(r['Distance'])
        ratio=float(r['Scale'])
        require(0<=ratio<=1 and float(r['TrueDrift'])==float(r['FakeDrift'])==0,r)
        for key,size in [('Center',320*180),('Scene',640*360)]:
            a,b=int(r[key+'Before']),int(r[key+'After'])
            require(0<a<=size and 0<=b<=size,r)
            if d<.9:
                require(b==0 and ratio==0,r)
            if d==4.3:
                require(b==a and ratio==1,r)
        if d==1.08:
            require(int(r['CenterAfter'])==0,r)
    near=[r for r in stereo if float(r['Distance'])<.9]
    before=stats.mean(int(r['CenterBefore']) for r in near)/576
    require(len(near)==96 and round(before,2)==94.73,'stereo near')
    print(f'GUARDIANS MIRRORS PASS poses=49248 floor=147744 gap={gap} stereo=288 near=96 center={before:.2f}%/0%')


def live_checks():
    routes={'Arsenal':[0,2,3,1,5,4],'Sword':[0]*6}
    teams=set(routes)|{'Duels'}
    acts=table('LiveCaptains')
    runs=table('LiveRush')
    night=table('LiveContacts')
    masks=table('LiveMirrors')
    def key(r):
        return r['Take'],int(r['Frame'])
    require(len(acts)==len({key(r) for r in acts})==5149,'live captains')
    require({(r['Take'],int(r['Chapter']),int(r['Job'])) for r in acts}==
            {(t,i+2,v) for t,ids in routes.items() for i,v in enumerate(ids)},'captain jobs')
    require(all(float(r['Range'])>=0 and float(r['Surface'])>=0 and
                int(r['HeroHP'])>0 and int(r['EnemyHP'])>0 for r in acts),'live captain records')
    require(len(runs)==len({key(r) for r in runs})==838 and {r['Take'] for r in runs}==teams,'charge times')
    distances={key(r):r for r in acts}
    for r in runs:
        require(int(r['Seat'])==(3 if r['Take']=='Duels' else 2),r)
        size=float(r['Scale'])
        a,b=float(r['SurfaceBefore']),float(r['SurfaceAfter'])
        require(0<=size<=1 and min(a,b)>=0,r)
        if r['Take'] in routes:
            item=distances[key(r)]
            require(item['Chapter']==r['Chapter'] and abs(float(item['Surface'])-b)<.00021,r)
        if size==1:
            require(a==b,r)
        if size==0:
            require(abs(float(r['EyeToPivot'])-b)<.00011,r)
        else:
            require(b>=.51999,r)
    hidden={key(r) for r in runs if float(r['Scale'])==0}
    actMin=min(float(r['Surface']) for r in acts if key(r) not in hidden)
    require(actMin==.41997,'all visible poses')
    chargeMin=min(float(r['SurfaceAfter']) for r in runs if key(r) not in hidden)
    require(len(hidden)==5 and chargeMin==.52105 and
            sum(float(r['SurfaceBefore'])<.3 for r in runs)==49,'latest rush totals')
    require(len(night)==len({(r['Frame'],r['Slot']) for r in night})==68,'final night')
    for r in night:
        require(0<=float(r['Retreat'])<=.7002 and 0<float(r['Scale'])<=float(r['OriginalScale']),r)
        require(float(r['PlaneAfter'])>=.42 and float(r['SurfaceAfter'])>=float(r['SurfaceBefore']),r)
    require([min(float(r['Surface'+k]) for r in night) for k in ['Before','After']]
            ==[.01754,.84347],'final night distances')
    print(f'GUARDIANS FOOTAGE PASS captains={len(acts)} min={actMin} rush={len(runs)} min={chargeMin} hidden={len(hidden)} night=68')
    require({r['Take'] for r in masks}==teams and len(masks)==len({(key(r),r['Copy']) for r in masks}),
            'live reflections')
    require(len(masks)==len({key(r) for r in masks})*2,'both reflections per frame')
    # Echoes are already visible during the 34-frame staged approach.
    for t in routes:
        start=min(int(r['Frame']) for r in acts if r['Take']==t and r['Chapter']=='5')
        pending={int(r['Frame']) for r in masks if r['Take']==t and key(r) not in distances}
        require(pending==set(range(start-34,start)),'approach '+t)
    for r in masks:
        require(int(r['Copy']) in (0,1) and int(r['Seat'])==(3 if r['Take']=='Duels' else 2),r)
        require(0<=float(r['Angle'])<=180 and float(r['Horizontal'])>=0,r)
        require(float(r['TrueDrift'])==float(r['RingDrift'])==0,r)
        if key(r) in distances:
            require(distances[key(r)]['Chapter']=='5',r)
        size=float(r['Scale'])
        a,b=float(r['Before']),float(r['After'])
        require(0<=size<=1,r)
        if size<.99999:
            require(a>=0 and (b==-1 if size==0 else b>.598),r)
        else:
            require(a==b==-1,r)
    measured=[r for r in masks if float(r['Before'])>=0]
    off=sum(float(r['Scale'])==0 for r in measured)
    risk=sum(float(r['Before'])<.3 for r in measured)
    surface=min(float(r['After']) for r in measured if float(r['Scale'])>0)
    require((len(masks),len(measured),off,risk,surface)==(1324,255,145,147,.842493),'echo totals')
    print(f'GUARDIANS ECHO PASS pairs={len(masks)} adjusted={len(measured)} hidden={off} near={risk}/0 min={surface}')


def relics():
    # Reconstruct the mesh budgets from Unity's saved buffers, independent
    # of its editor or the shader used in the live comparison.
    totals={
        ('Lamp','Before'):(3264,1088,2,9,72217),
        ('Lamp','After'):(4160,4176,2,58,36020),
        ('Sun','Before'):(7704,2568,1,9,102380),
        ('Sun','After'):(5304,8224,1,129,9670)
    }
    world=ROOT/'Assets/Dawn/World'
    images=table('Relics')
    expected={(a,b,y,t) for a,b in totals for y in range(0,360,15) for t in (-42,-18,0,24)}
    require(len(images)==384 and {(r['Label'],r['Variant'],int(r['Yaw']),int(r['Elevation']))
                                   for r in images}==expected,'relic angles')
    with zipfile.ZipFile(TABLES/'Earlier.zip') as z:
        require(sorted(z.namelist())==['EarlierLamp.asset','EarlierSun.asset'],'retired meshes')
        for label,var in totals:
            key='Carving'+('1053' if label=='Lamp' else '1060')
            saved=z.read('Earlier'+label+'.asset') if var=='Before' else (world/(key+'.asset')).read_bytes()
            source=saved.decode('utf-8-sig')
            vertices=int(re.search(r'(?m)^    m_VertexCount: (\d+)',source)[1])
            sizes=[int(n) for n in re.findall(r'(?m)^    indexCount: (\d+)',source)]
            indices=bytes.fromhex(re.search(r'(?m)^  m_IndexBuffer: ([0-9a-f]+)',source)[1])
            require('m_Name: '+key in source and 'm_IndexFormat: 0' in source and sum(sizes)*2==len(indices),key)
            require(all(v<vertices for (v,) in struct.iter_unpack('<H',indices)),key+' bounds')
            metrics=totals[(label,var)]
            require((vertices,len(indices)//6,len(sizes))==metrics[:3],metrics)
            shots=[r for r in images if (r['Label'],r['Variant'])==(label,var)]
            require(round(stats.mean(int(r['Bright']) for r in shots))==metrics[-1],key+' luminous area')
            for r in shots:
                require(tuple(int(r[k]) for k in ['VertexCount','Triangles','Slots','Colors'])==metrics[:4],r)
                require(0<int(r['BrightCenter'])<=int(r['Center'])<=240*240,r)
                require(int(r['BrightCenter'])<=int(r['Bright'])<=int(r['Pixels'])<=800*800,r)
                require(0<=float(r['CenterMean'])<=255,r)
    limits=table('EyeRoom')
    require(len(limits)==24 and {(r['Move'],r['Reduced'],float(r['Eye'])) for r in limits}==
            {(i,k,h) for i in ('18','19') for k in ('True','False') for h in (.72,1.05,1.6,1.755,2.05,2.45)},
            'finale geometry groups')
    require(all(int(r['Observations'])==1008 and 0<float(r['PeakAngularRatio'])<.67 for r in limits)
            and sum(int(r['ReducedLayers']) for r in limits)==10894 and
            min(float(r['LowestMargin']) for r in limits)==.5101,'falling geometry')
    print('GUARDIANS RELIC PASS meshes=2 angles=192 pairs=192 positions=24192 nearest=.5101')
    # View 0 follows the player's gaze. 1 and 2 turn only the capture
    # camera to follow lamp 1 or 2. Confirm the denominator and threshold.
    sets={
        ('AtEye','Lamp'):(199,0,0,0,0,0,0),
        ('AtEye','Sun'):(102,33,2800025,1972824,246864,1170861,148378),
        ('LookUp','Lamp'):(252,252,9242152,3474664,1076324,3433592,1048520),
        ('LookUp','Sun'):(97,32,2760748,1943493,238936,1164031,141943)
    }
    for take in ('AtEye','LookUp'):
        frames=table(take)
        ids=[int(r['Frame']) for r in frames]
        require(ids==sorted(set(ids)) and len(ids)==(301 if take=='AtEye' else 349),take+' order')
        for label in ('Lamp','Sun'):
            all_frames=[r for r in frames if r['Type']==label]
            used=[r for r in all_frames if int(r['Changed'])>=200]
            for r in all_frames:
                require(0<float(r['Scale'])<=1 and int(r['Visible']) in ((1,2,3) if label=='Lamp' else (1,)),r)
                require(int(r.get('View',0)) in ((1,2) if take=='LookUp' and label=='Lamp' else (0,)),r)
                for suffix in '01':
                    require(0<=int(r['Center'+suffix])<=int(r['Bright'+suffix])<=int(r['Changed'])<=1920*1080,r)
                    require(220*int(r['Bright'+suffix])<=int(r['Luma'+suffix])<=255*int(r['Changed']),r)
            cols=['Changed','Bright0','Bright1','Center0','Center1']
            observed=(len(all_frames),len(used),*(sum(int(r[c]) for r in used) for c in cols))
            require(observed==sets[(take,label)],(take,label,observed))
    print('GUARDIANS GLARE PASS fullHD=650 selected=317 brightSun=1972824/246864 brightLamp=3474664/1076324')


def scripts():
    programs=ROOT/'Assets/SerializedUdonPrograms'
    code=ROOT/'Assets/Dawn/Scripts'
    index={re.search(r'(?m)^guid: (\w+)',p.read_text('utf-8-sig'))[1]:p.with_suffix('')
           for p in programs.glob('*.asset.meta')}
    builds=table('Programs')
    require(len(builds)==9 and {r['Script'] for r in builds}==
            {'Crown','Blade','GroveFoe','LanternBook','NightView','NightWatch','Quest','Ramble','Voyage'},
            'Udon script inventory')
    for record in builds:
        key=record['Script']
        text=(code/(key+'.asset')).read_text('utf-8-sig')
        ref=re.search(r'serializedUdonProgramAsset:.*guid: (\w+)',text)[1]
        compiled=index[ref].read_text('utf-8-sig')
        data=bytes.fromhex(re.search(r'  serializedProgramCompressedBytes: (\w+)',compiled)[1])
        require(hashlib.sha256((code/(key+'.cs')).read_bytes()).hexdigest()==record['SourceSHA256'],key+' source')
        require(len(data)==int(record['Bytes']) and hashlib.sha256(data).hexdigest()==record['CompressedSHA256'],
                key+' saved bytes')
    require(sum(int(r['Bytes']) for r in builds)==881930,'compiled byte count')
    print('GUARDIANS Udon PASS scripts=9 compressedBytes=881930')


def film(title,frames):
    path = ROOT / 'Docs/Preview' / {'守护者实录':'Guardians.mp4', '六岸精英':'Coast.mp4'}[title]
    require(path.stat().st_size > 20_000_000, 'contact movie size')
    if not shutil.which('ffprobe'):
        print('ffprobe not installed, skipping stream inspection')
        return
    values = json.loads(subprocess.check_output(
        ['ffprobe','-v','error','-show_streams','-of','json',str(path)]))
    v,a = values['streams']
    require((v['width'],v['height'],v['r_frame_rate'],v['nb_frames'])==(1920,1080,'30/1',str(frames)), 'movie '+title)
    require((a['codec_name'],a['channels'],a['sample_rate'])==('aac',2,'48000'), 'audio track')
    require(abs(float(a['duration'])-float(v['duration']))<.05, 'audio length')
    print(f'GUARDIANS REEL PASS 1920x1080 frames={frames} fps=30 audio=AAC-48000')


if __name__ == '__main__':
    with open_record(RECORD) as archive:
        captures(archive)
        photographs(archive)
        embedded(archive)
        carry(archive)
    camera()
    proximity()
    distinction()
    binocular()
    field_trials()
    charges()
    living()
    reflections()
    live_checks()
    relics()
    scripts()
    twins()
    film('守护者实录',1824)
    film('六岸精英',1152)
