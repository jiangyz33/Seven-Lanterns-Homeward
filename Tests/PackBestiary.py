"""Build the offline model viewer from the Unity editor's Studio plates.

No runtime asset is read from the web. The contact sheets and turntable use
the same 38 rig roots and the original, unquantized editor vertex streams.
"""
import argparse
from contextlib import contextmanager
from tempfile import TemporaryDirectory
import base64
import csv
import gzip
import hashlib
import io
import json
from pathlib import Path
import re
import subprocess as sp
import zipfile

HERE = Path(__file__).resolve().parent
ROOT = next(p.parent for p in [HERE, *HERE.parents] if (p.parent/'Assets/Dawn/World').is_dir())
STUDIO = ROOT/'Logs/Studio'
RECORD = ROOT/'Docs/工坊/原件'
CACHE = ROOT/'Logs/Bestiary'
OUT = ROOT/'Builds/七灯归途-守护者工坊.html'
VIEWS = (0, 36, 90, 138, 180)
ENCOUNTERS = ('StagReach', 'LionReach', 'FoxReach', 'Mirror', 'Miner', 'Knight', 'Gryphon', 'Dancer', 'Thunder', 'Armour', 'FencerEcho', 'DanceEcho', 'Falling', 'Sails', 'Beacon', 'Sunrise')
KINDS = ('old', 'new')
FOLDERS = ('Before', 'After')
MATERIALS = ('Imperial', 'Plumage', 'Ginkgo')
KEYS = ['B'+str(i) for i in range(1,8)]+['F'+str(i) for i in (1,2,3,4,5,7)]
KEYS += [f'S{i}{j}' for i in range(2,8) for j in range(3)]+[f'N{i}' for i in range(7)]
NIGHT = '衔火狐 风弦鸢 织潮伞 铜甲狮 镜刃蝶 催阵鼓 噬灯螭'.split()
CHAPTERS = '苔铃林庭 风蚀石峡 沉潮回廊 赤炉铸城 镜月行馆 雷冠高塔 归灯圣所'.split()
PLATES = [f'{k}_{v}_{side}' for k in KEYS for v in VIEWS for side in KINDS]
PLACES = [f'{k}_scene_{side}' for k in KEYS for side in KINDS]


def files():
    yield 'Bench.csv'
    for folder in FOLDERS:
        for table in ('Totals', 'Visibility', 'Parts'):
            yield f'{folder}/{table}.csv'
        for k in KEYS:
            yield f'{folder}/Original/{k}.bin'
    for label in PLATES:
        yield f'Gallery/{label}.jpg'
    yield 'Portraits/Cameras.csv'
    for label in PLACES:
        yield f'Portraits/{label}.jpg'


def archive(source, output):
    output.parent.mkdir(exist_ok=True, parents=True)
    with zipfile.ZipFile(output, 'x', compression=zipfile.ZIP_DEFLATED, compresslevel=6) as bundle:
        for name in files():
            bundle.write(source/name, name)
    with zipfile.ZipFile(output) as z:
        assert z.testzip() is None and z.namelist() == list(files())
        assert all(z.read(k) == (source/k).read_bytes() for k in files())


@contextmanager
def open_record(source):
    """Read either the committed Studio tree or a local Unity capture ZIP."""
    if not source.is_dir():
        with zipfile.ZipFile(source) as z:
            yield z
        return
    with TemporaryDirectory() as work:
        # The archive API is also used by the glTF exporter and evidence checks.
        path = Path(work)/'Studio.zip'
        with zipfile.ZipFile(path, 'x', compression=zipfile.ZIP_STORED) as z:
            for name in files():
                z.write(source/name, name)
        with zipfile.ZipFile(path) as z:
            yield z


def restore(source, output):
    with open_record(source) as z:
        assert set(z.namelist()) == set(files())
        assert z.testzip() is None
        for k in files():
            dest = output/k
            if dest.exists() and dest.read_bytes() != z.read(k):
                raise FileExistsError(f'Use a fresh --studio directory. {dest} differs from the archive.')
        for k in files():
            dest = output/k
            dest.parent.mkdir(parents=True, exist_ok=True)
            if not dest.exists():
                dest.write_bytes(z.read(k))


def convert(source, cache):
    # Same resolution and framing. Keep all the exported JPEGs in the record.
    cache.mkdir(exist_ok=True, parents=True)
    fileset = [source/'Gallery'/(p+'.jpg') for p in PLATES]
    fileset += [source/'Portraits'/(p+'.jpg') for p in PLACES]
    textures = [ROOT/'Assets/Dawn/Atelier/Painting'/(p+'.png') for p in MATERIALS]
    digest = hashlib.sha256(b'webp-90-95/1')
    for item in fileset + textures:
        digest.update(item.read_bytes())
    tag = cache/'source.sha256'
    if (not tag.exists() or tag.read_text() != digest.hexdigest()
            or len(list(cache.glob('photo*.webp'))) != len(fileset)
            or not all((cache/(name+'.webp')).is_file() for name in MATERIALS)):
        base = ['ffmpeg', '-nostdin', '-hide_banner', '-v', 'error', '-y']
        listing = cache/'still.ffconcat'
        def quote(path):
            return path.resolve().as_posix().replace("'", "'\\''")
        listing.write_text('ffconcat version 1.0\n'+''.join(
            "file '"+quote(p)+"'\nduration 1\n" for p in fileset), encoding='utf-8')
        sp.run([*base,'-f','concat','-safe','0','-i',str(listing),'-fps_mode','passthrough',
                '-c:v','libwebp','-q:v','90','-compression_level','4','-start_number','0',
                '-f','image2',str(cache/'photo%03d.webp')],check=True)
        for name, p in zip(MATERIALS,textures):
            sp.run([*base,'-i',str(p),'-c:v','libwebp','-q:v','95','-compression_level','6',
                    '-frames:v','1',str(cache/(name+'.webp'))],check=True)
        tag.write_text(digest.hexdigest(), encoding='ascii')
    for i, label in enumerate(PLATES+PLACES):
        yield label,(cache/f'photo{i:03d}.webp').read_bytes()
    for name in MATERIALS:
        yield name,(cache/(name+'.webp')).read_bytes()


def catalog(studio):
    tables = []
    for folder in FOLDERS:
        with (studio/folder/'Totals.csv').open(encoding='utf-8-sig') as stream:
            table = {r['Key']: r for r in csv.DictReader(stream)}
        assert set(table)==set(KEYS)
        tables.append(table)
    prose = {}
    for row in (HERE/'Bestiary.txt').read_text(encoding='utf-8').splitlines():
        if row.strip():
            key, feature, line = row.split('|')
            prose[key] = (feature, line)
    assert set(prose)==set(KEYS)
    for key in KEYS:
        chapter = int(key[1])-1 if key[0] in 'BS' else 0 if key[0]=='F' else int(key[1])
        title = NIGHT[chapter] if key[0]=='N' else tables[1][key]['Title']
        def stat(field):
            return [int(t[key][field]) for t in tables]
        slots = stat('Submeshes')
        assert slots[0] == slots[1]
        yield dict(key=key, title=title, place=CHAPTERS[chapter], chapter=chapter+1,
                   feature=prose[key][0], line=prose[key][1], triangles=stat('Triangles'),
                   vertices=stat('Vertices'), slots=slots[1])


def typeface(chars):
    from fontTools import subset
    from fontTools.ttLib import TTFont
    library = ROOT/'Assets/Dawn/Editor/Typeset'
    font = TTFont(library/'LanternScript.ttf', recalcTimestamp=False)
    cutter = subset.Subsetter()
    cutter.populate(text=''.join(sorted(set(chars))))
    cutter.subset(font)
    for n in font['name'].names:
        if n.nameID in (1,2,3,4,6,16,17):
            n.string = ('Regular' if n.nameID in (2,17) else 'LanternFolio').encode(n.getEncoding())
    buf = io.BytesIO()
    font.flavor = 'woff'
    font.save(buf)
    return base64.b64encode(buf.getvalue()).decode(), (library/'OFL.txt').read_text('utf-8-sig')


def pack(studio, output, cache, preview=ROOT/'Docs'/'Preview'):
    items = list(catalog(studio))
    template = (HERE/'Bestiary.html').read_text('utf-8')
    css = (HERE/'Bestiary.css').read_text('utf-8')
    logic = (HERE/'Bestiary.js').read_text('utf-8')
    content = json.dumps(items,ensure_ascii=False,separators=(',',':'))
    glyphs = re.findall(r'[\u3000-\u30ff\u3400-\u9fff\uff00-\uffef]', content+template+logic+css)
    font,ofl = typeface(''.join(glyphs)+'0123456789')
    page = (template.replace('/*styles*/',css).replace('%%font%%',font)
            .replace('%%ofl%%',ofl).replace('/*logic*/',logic).replace('/*catalog*/',content))
    head, foot = page.split('<!--blocks-->')
    output.parent.mkdir(parents=True,exist_ok=True)
    size = dict(mesh=0,photos=0)
    with output.open('w',encoding='utf-8',newline='\n') as stream:
        def block(name,data,kind):
            size[kind] += len(data)
            stream.write('<script type="application/octet-stream" id="data-'+name+'">')
            stream.write(base64.b64encode(data).decode('ascii'))
            stream.write('</script>\n')
        stream.write(head)
        for k in KEYS:
            for folder, side in zip(FOLDERS,KINDS):
                data = (studio/folder/'Original'/(k+'.bin')).read_bytes()
                assert 4 <= int.from_bytes(data[0:4],'little') <= 24, k
                block(k+'_'+side,gzip.compress(data,compresslevel=6,mtime=0),'mesh')
        for k,data in convert(studio,cache):
            assert data[:4] == b'RIFF' and data[8:12] == b'WEBP',k
            block(k,data,'photos')
        for encounter in ENCOUNTERS:
            for side in ('Old','New'):
                stem = encounter + side
                data = (preview/(stem+'.jpg')).read_bytes()
                if not data.startswith(bytes.fromhex('ffd8ff')):
                    raise ValueError('JPEG required for '+stem)
                block('field-'+stem,data,'photos')
        stream.write(foot)
    print('BESTIARY PACK PASS',len(items),len(PLATES),len(PLACES),size,output.stat().st_size)


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--studio',type=Path,default=STUDIO)
    p.add_argument('--cache',type=Path,default=CACHE)
    p.add_argument('--output',type=Path,default=OUT)
    p.add_argument('--record',type=Path,default=RECORD)
    p.add_argument('--archive',action='store_true',help='store the raw Unity gallery, figures and CSVs')
    p.add_argument('--restore',action='store_true',help='restore snapshots to a clean studio directory')
    p.add_argument('--plates-only',action='store_true',help='only process the record')
    args = p.parse_args()
    if args.archive and args.restore:
        p.error('choose one of --archive and --restore')
    if args.archive and args.record == RECORD:
        args.record = ROOT/'Builds/Studio.zip'
    if args.restore:
        restore(args.record,args.studio)
    if args.archive:
        archive(args.studio,args.record)
    if not args.plates_only:
        if args.studio == STUDIO and not args.restore and not args.archive and args.record == RECORD:
            args.studio = RECORD
        if not (args.studio/'Bench.csv').exists() and args.record.is_file():
            restore(args.record,args.studio)
        pack(args.studio,args.output,args.cache)
