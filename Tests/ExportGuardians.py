"""Write editable glTF 2.0 models of the actors in Homeward, in their bind poses.

Run from the exported project: python -B Tests/ExportGuardians.py
Requires NumPy. The only input art comes from this project. No app or network.
"""
import argparse
import csv
import hashlib
import io
import json
import struct
import zipfile
from pathlib import Path

import numpy as np

ROOT = next(p for p in Path(__file__).resolve().parents if (p / 'Assets/Dawn/World').is_dir())
from PackBestiary import RECORD, open_record
SKINS = ROOT / 'Assets/Dawn/Atelier/Painting'
NIGHT = '衔火狐 风弦鸢 织潮伞 铜甲狮 镜刃蝶 催阵鼓 噬灯螭'.split()
SURFACES = ('Lacquer', 'Imperial', 'Plumage', 'Ginkgo', 'Sunlight')
NAME = '七灯归途-守护者全员.glb'
BAG = '七灯归途-守护者模型.zip'
REFLECT = np.diag([-1, 1, 1, 1]).astype('<f4')
ROW = [
    ['B'+str(i) for i in range(1,8)],
    ['S'+str(i)+'2' for i in range(2,8)],
    ['S'+str(i)+'0' for i in range(2,8)],
    ['S'+str(i)+'1' for i in range(2,8)],
    ['F'+str(i) for i in (1,2,3,4,5,7)],
    ['N'+str(i) for i in range(7)],
]
KEYS = [key for row in ROW for key in row]


def parse(payload):
    data = io.BytesIO(payload)
    def take(n):
        b = data.read(n)
        if n < 0 or len(b) != n:
            raise ValueError('Incomplete model record')
        return b
    def byte():
        return take(1)[0]
    def integer():
        return struct.unpack('<i',take(4))[0]
    def name():
        n = 0
        for shift in range(0,35,7):
            a = byte()
            n |= (a & 127) << shift
            if a < 128:
                return take(n).decode('utf-8')
        raise ValueError('Bad string size')
    def points(n,width=3,kind='<f4'):
        if not 0 <= n < 1000000:
            raise ValueError('Bad vertex or index count')
        t = np.dtype(kind)
        return np.frombuffer(take(n*width*t.itemsize),t).reshape((n,width))
    records = []
    for _ in range(integer()):
        kind, title = name(),name()
        matrix = points(4,4).T
        n = integer()
        p = points(n)
        normal = points(n)
        color = points(n,4,'u1')
        uv = points(n,2) if byte() else np.zeros((n,2),'<f4')
        ao = points(n,2) if byte() else np.zeros((n,2),'<f4')
        submeshes = integer()
        wind = points(n,4) if submeshes < 0 else None
        parts = []
        for _ in range(abs(submeshes)):
            material = name()
            tris = points(integer(),1,'<u2').reshape((-1,3))
            if not len(tris):
                continue
            if tris.max()>=n:
                raise ValueError('Index out of range')
            parts.append((material,tris))
        records.append((kind,title,matrix,p,normal,color,uv,ao,wind,parts))
    if data.read(1):
        raise ValueError('Unexpected data after the last mesh')
    return records


def categories(uv):
    v = uv[:,1]
    return np.select([v>5.5,v>3.5,v>1.5], [3,2,1], 0)


def palette(material, color, shade):
    # Convert the authored display palette to linear vertex colours.
    if 1<=material<=3:
        tint = np.ones((len(color),3))
    else:
        tint = color[:,:3].astype(float)/255
    if material==4:
        tint = np.minimum(1,tint*1.077 + [.048,.045,.035])
    else:
        ao = np.where(shade[:,1]>.5,shade[:,0],0)
        tint *= 1-ao[:,None]*np.array([.59,.56,.51])
    return np.clip(np.where(tint<=.04045,tint/12.92,((tint+.055)/1.055)**2.4),0,1)


def load(path):
    result = {}
    with open_record(path) as archive:
        with archive.open('After/Totals.csv') as f:
            totals = list(csv.DictReader(io.TextIOWrapper(f,encoding='utf-8-sig')))
        for row in totals:
            key = row['Key']
            raw = archive.read('After/Original/'+key+'.bin')
            row['Title'] = NIGHT[int(key[1:])] if key.startswith('N') else row['Title']
            items = [r for r in parse(raw) if not r[0].startswith('extra')]
            faces = sum(len(t) for part in items for _,t in part[-1])
            if faces+2*int(key=='B1' or key.startswith('F'))!=int(row['Triangles']):
                raise ValueError('Bad triangle total '+key)
            result[key] = (row,items)
    if set(result)!=set(KEYS) or len(result)!=38:
        raise ValueError('Expected all 38 forms')
    return result


def box(parts):
    q = np.concatenate([rec[3] @ rec[2][:3,:3].T + rec[2][:3,3] for rec in parts])
    # Unity and glTF share up and forward. Reflect the horizontal axis.
    q *= [-1,1,1]
    return q.min(axis=0),q.max(axis=0)


def spacing(figures):
    # Preserve all pivot matrices within a figure. Separate the six rows of
    # the combined display using real measured widths rather than a uniform grid.
    boxes = {k:box(parts) for k,(_,parts) in figures.items()}
    across = {}
    z = 0
    for row in ROW:
        start = min(boxes[k][0][2] for k in row)
        end = max(boxes[k][1][2] for k in row)
        x = 0
        for k in row:
            lo,hi = boxes[k]
            across[k] = np.array([x-lo[0],-lo[1],z-start],dtype=float)
            x += hi[0]-lo[0]+1.16
        for k in row:
            across[k][0] -= (x-1.16)/2
        z += end-start+1.65
    for k in across:
        across[k][2] -= (z-1.65)/2
    return across


class Writer:
    def __init__(self, name):
        self.buf = bytearray()
        self.spec = {
            'asset':{'version':'2.0', 'generator':'Seven Lanterns Homeward / Guardian Studio'},
            'scenes':[{'name':name, 'nodes':[]}], 'scene':0,
            'nodes':[], 'meshes':[], 'materials':[], 'buffers':[],
            'bufferViews':[], 'accessors':[],
            'samplers':[{'wrapS':33071,'wrapT':33071,'minFilter':9729,'magFilter':9729}],
            'images':[], 'textures':[]
        }
        self.mats = {}
        self.nverts = self.nfaces = self.nparts = 0

    def insert(self, group, data):
        index = len(self.spec[group])
        self.spec[group].append(data)
        return index

    def view(self, raw, target=None):
        self.buf.extend(bytes(-len(self.buf)%4))
        item = {'buffer':0, 'byteOffset':len(self.buf), 'byteLength':len(raw)}
        if target:
            item['target'] = target
        self.buf.extend(raw)
        return self.insert('bufferViews',item)

    def attribute(self, x, pos=False, index=False):
        if index:
            a = np.ascontiguousarray(x.reshape(-1), dtype='<u2')
        else:
            a = np.ascontiguousarray(x, dtype='<f4')
        if not len(a) or not np.all(np.isfinite(a)):
            raise ValueError('Empty or invalid attribute')
        block = self.view(a.tobytes(),34963 if index else 34962)
        entry = {'bufferView':block,'componentType':5123 if index else 5126,
                 'type':'SCALAR' if index else 'VEC'+str(a.shape[1]), 'count':len(a)}
        if pos:
            entry.update(min=a.min(axis=0).tolist(),max=a.max(axis=0).tolist())
        return self.insert('accessors',entry)

    def finish(self):
        self.buf.extend(bytes(-len(self.buf)%4))
        self.spec['buffers'] = [{'byteLength':len(self.buf)}]
        if not self.spec['images']:
            for field in ('images','textures','samplers'):
                del self.spec[field]
        text = json.dumps(self.spec,separators=(',',':'),ensure_ascii=False,allow_nan=False).encode()
        text += b' '*(-len(text)%4)
        total = 28+len(text)+len(self.buf)
        return (struct.pack('<4sIII4s',b'glTF',2,total,len(text),b'JSON')+text+
                struct.pack('<I4s',len(self.buf),b'BIN\0')+bytes(self.buf))

    def material(self, k):
        if k in self.mats:
            return self.mats[k]
        name = SURFACES[k]
        pbr = {'metallicFactor':[.12,.06,.17,.13,0][k],
               'roughnessFactor':[.495,.455,.43,.37,1][k]}
        item = {'name':name,'doubleSided':True,'pbrMetallicRoughness':pbr}
        if 1<=k<=3:
            image = self.view((SKINS/(name+'.png')).read_bytes())
            ref = self.insert('images',{'name':name,'mimeType':'image/png','bufferView':image})
            tex = self.insert('textures',{'sampler':0,'source':ref})
            pbr['baseColorTexture'] = {'index':tex}
        if k==4:
            self.spec['extensionsUsed'] = ['KHR_materials_unlit']
            item['extensions'] = {'KHR_materials_unlit':{}}
        self.mats[k] = self.insert('materials',item)
        return self.mats[k]

    def rig(self, key, title, parts, offset=None):
        children = []
        actor = {'name':key+' · '+title, 'children':children,'extras':{'key':key}}
        if offset is not None:
            actor['translation'] = offset.tolist()
        self.spec['scenes'][0]['nodes'].append(self.insert('nodes',actor))
        for role, label, local, p, n, color, uv, shade, _, sub in parts:
            name = key+'_'+role
            m = REFLECT @ local @ REFLECT
            node = {'name':name, 'extras':{'role':role,'source':label}}
            if not np.array_equal(m,np.eye(4)):
                node['matrix'] = m.T.flatten().tolist()
            classes = categories(uv)
            primitives = []
            unique = set()
            for mat,triangles in sub:
                if mat not in ('Cedar','Sunlight'):
                    raise ValueError('Unknown surface '+mat)
                # These models have no triangle straddling a fabric boundary
                # and no UV islands shared with an unlit surface.
                tags = classes[triangles]
                if np.any(tags!=tags[:,:1]) or (mat=='Sunlight' and np.any(tags)):
                    raise ValueError('Mixed material triangle in '+name)
                for layer in sorted(np.unique(tags)):
                    k = 4 if mat=='Sunlight' else int(layer)
                    # Mirroring the horizontal axis also reverses winding.
                    t = triangles[tags[:,0]==layer][:,[0,2,1]]
                    chosen, inv = np.unique(t.ravel(),return_inverse=True)
                    if not unique.isdisjoint(chosen.tolist()):
                        raise ValueError('Overlapping materials in '+name)
                    unique.update(chosen.tolist())
                    pos = p[chosen] * [-1,1,1]
                    normal = n[chosen] * [-1,1,1]
                    if np.max(np.abs(np.linalg.norm(normal,axis=1)-1))>.0001:
                        raise ValueError('Non-unit normal in '+name)
                    colors = palette(k,color[chosen],shade[chosen])
                    attr = {
                        'POSITION':self.attribute(pos,pos=True),
                        'NORMAL':self.attribute(normal),
                        'COLOR_0':self.attribute(colors)
                    }
                    if 1<=k<=3:
                        coords = uv[chosen].copy()
                        coords[:,1] = (1+2*k)-coords[:,1]
                        if coords.max()>1 or coords.min()<0:
                            raise ValueError('Invalid texture coordinates in '+name)
                        attr['TEXCOORD_0'] = self.attribute(coords)
                    primitives.append({'attributes':attr, 'indices':self.attribute(inv,index=True),
                                       'material':self.material(k)})
                    self.nfaces += len(t)
                    self.nverts += len(chosen)
            skipped = len(p)-len(unique)
            if skipped!=(90 if name=='B2_body' else 0):
                raise ValueError('Unexpected unused vertices '+name)
            node['mesh'] = self.insert('meshes',{'name':name,'primitives':primitives})
            children.append(self.insert('nodes',node))
            self.nparts += 1


def export(record, folder, save_singles=True):
    figures = load(record)
    folder.mkdir(parents=True,exist_ok=True)
    where = spacing(figures)
    collection = Writer('七灯归途 · 守护者')
    listing = io.StringIO()
    detail = csv.writer(listing,lineterminator='\n')
    detail.writerow(['Key','Title','File','Parts','Triangles','UsedVertices','SHA256'])
    bag = folder/BAG
    combined = folder/NAME
    if combined.exists() or (save_singles and bag.exists()):
        raise FileExistsError('Choose a fresh --output directory.')
    for key in KEYS:
        row,parts = figures[key]
        collection.rig(key,row['Title'],parts,where[key])
    if (collection.nparts,collection.nfaces,collection.nverts)!=(247,565956,424531):
        raise ValueError('Combined mesh totals differ from the world')
    assembled = collection.finish()
    combined.write_bytes(assembled)
    del collection,assembled
    if save_singles:
        with zipfile.ZipFile(bag,'x',compression=zipfile.ZIP_DEFLATED,compresslevel=4) as z:
            def add(name,data):
                item = zipfile.ZipInfo(name)
                item.compress_type = zipfile.ZIP_DEFLATED
                z.writestr(item,data,compresslevel=4)
            for key in KEYS:
                row,parts = figures[key]
                model = Writer(row['Title'])
                model.rig(key,row['Title'],parts)
                raw = model.finish()
                filename = key+'_'+row['Title']+'.glb'
                add(filename,raw)
                detail.writerow([key,row['Title'],filename,model.nparts,model.nfaces,
                                 model.nverts,hashlib.sha256(raw).hexdigest()])
            add('模型清单.csv',listing.getvalue().encode('utf-8-sig'))
            add('先读我.txt',GUIDE.encode('utf-8-sig'))
        with zipfile.ZipFile(bag) as z:
            if z.testzip() or len(z.namelist())!=40:
                raise ValueError('Incomplete GLB pack')
    print('GUARDIANS GLB PASS models=38 parts=247 triangles=565956 usedVertices=424531 '
          f'combinedBytes={combined.stat().st_size} individual={int(save_singles)}')


GUIDE = """七灯归途 · 守护者分件模型

解压后选择一个 .glb，用 Blender 的「文件 → 导入 → glTF 2.0」打开。
每个文件包含一个角色。选角色名对应的父物体可以移动整套模型。
头、躯干、持械手和衣摆等部件保留各自的原始转轴。单位为米。
编号 B 是七位首领，F 是林庭与湖畔，S 是六境守卫，N 是夜航造型。

这是可编辑的静态模型。三套纹样按需嵌入文件，材质用标准贴图、顶点色与自发光近似。
Unity 的动态摆动、动作控制、战斗、脚下投影和场景光效保留在 VRChat 工程中。
不用将这些 GLB 放回 Unity 的 Assets 目录。主场景已使用对应网格。
模型清单列有三角面、实际引用的顶点数和每个文件的 SHA-256。
"""


if __name__=='__main__':
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--record',type=Path,default=RECORD)
    ap.add_argument('--output',type=Path,default=ROOT/'Logs/GuardianModels')
    ap.add_argument('--combined-only',action='store_true')
    args = ap.parse_args()
    export(args.record,args.output,not args.combined_only)
