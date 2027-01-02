"""Cross-check the portable models against the Unity Studio records.

Run from the project with python -B Tests/CheckGuardianModels.py.
Uses NumPy and the reader in ExportGuardians.py. No Blender installation needed.
"""
from pathlib import Path
import argparse
import csv
import hashlib
import io
import json
import struct
import zipfile
import numpy as np

import ExportGuardians as source


def require(ok, message):
    if not ok:
        raise ValueError(message)


def unpack(data):
    magic,ver,total,length,t=struct.unpack_from('<4sIII4s',data)
    require((magic,ver,total,t)==(b'glTF',2,len(data),b'JSON'),'invalid GLB')
    spec=json.loads(data[20:20+length])
    n,kind=struct.unpack_from('<I4s',data,20+length)
    body=memoryview(data)[28+length:]
    require(kind==b'BIN\0' and len(body)==n==spec['buffers'][0]['byteLength'],'binary payload')
    require(all('uri' not in r for key in ('images','buffers') for r in spec.get(key,[])),'external URI')
    def block(i):
        view=spec['bufferViews'][i]
        start=view.get('byteOffset',0)
        return body[start:start+view['byteLength']]
    def attribute(i):
        a=spec['accessors'][i]
        dim={'SCALAR':1,'VEC2':2,'VEC3':3}[a['type']]
        result=np.frombuffer(block(a['bufferView']),dtype={5123:'<u2',5126:'<f4'}[a['componentType']])
        require(result.size==a['count']*dim and np.isfinite(result).all(),'attribute count')
        return result.reshape((a['count'],dim))
    for im in spec['images']:
        name=im['name']
        require(name in ['Ginkgo','Imperial','Plumage'] and im['mimeType']=='image/png','invalid surface')
        require((source.SKINS/(name+'.png')).read_bytes()==block(im['bufferView']),name+' texture mismatch')
    return spec,attribute


def sorted_faces(chunks):
    # Compare oriented triples of corners, independent of vertex and material ordering.
    a=np.concatenate(chunks).astype('<f4')
    a[a==0]=0
    a=np.ascontiguousarray(a.reshape((len(a),-1)))
    return np.sort(a.view('V'+str(a.strides[0])).ravel())


def check_mesh(record, node, spec, read):
    name=node['name']
    role,_,local,p,n,col,uv,shade,_,groups=record
    transform=np.array(node.get('matrix',np.eye(4))).reshape(4,4).T
    mirror=np.array([-1,1,1,1])
    require(np.array_equal(transform*mirror[None,:]*mirror[:,None],local),name+' local pivot')
    require(node['extras']['role']==role,name+' rig role')
    mesh=spec['meshes'][node['mesh']]
    expected=[]
    for material,tri in groups:
        layer=(uv[:,1]//2).astype('i4')
        if material=='Sunlight':
            layer.fill(4)
        require(layer.min()>=0 and layer.max()<=4,name+' unknown texture')
        # The chart suffix follows the V coordinate in the Unity shader.
        unwrapped=uv.copy()
        unwrapped[:,1]-=2*layer
        unwrapped[(layer==0)|(layer==4)]=0
        palette=np.empty((len(p),3),'<f4')
        for group in np.unique(layer):
            mask=layer==group
            palette[mask]=source.palette(int(group),col[mask],shade[mask])
        expected.append(np.c_[p,n,layer,unwrapped,palette][tri])
    decoded=[]
    seen=0
    for part in mesh['primitives']:
        tri=read(part['indices']).reshape((-1,3))
        # Undo reflection. Keep the orientation of the complete triangle.
        tri=tri[:,[0,2,1]]
        attr=part['attributes']
        positions=read(attr['POSITION'])*[-1,1,1]
        normals=read(attr['NORMAL'])*[-1,1,1]
        colors=read(attr['COLOR_0'])
        seen+=len(positions)
        mat=spec['materials'][part['material']]
        index=source.SURFACES.index(mat['name'])
        coords=np.zeros((len(positions),2),'<f4')
        if 1<=index<=3:
            tex=mat['pbrMetallicRoughness']['baseColorTexture']['index']
            require(spec['images'][spec['textures'][tex]['source']]['name']==mat['name'],name+' texture')
            coords[:]=read(attr['TEXCOORD_0'])
            coords[:,1]=1-coords[:,1]
        elif index==4:
            require('KHR_materials_unlit' in mat['extensions'],name+' unlit')
        decoded.append(np.c_[positions,normals,np.full(len(positions),index),coords,colors][tri])
    require(seen==len(p)-(90 if name=='B2_body' else 0),name+' vertex count')
    require(np.array_equal(sorted_faces(expected),sorted_faces(decoded)),name+' corners / winding')
    return seen,sum(len(d) for d in decoded)


def check_asset(data, actors, keys):
    spec,read=unpack(data)
    roots=spec['scenes'][0]['nodes']
    require(len(roots)==len(keys),'actor count')
    counts={}
    for i in roots:
        actor=spec['nodes'][i]
        k=actor['extras']['key']
        require(k in keys and k not in counts,k)
        if len(keys)==1:
            require('translation' not in actor,k+' shifted pivot')
        row,parts=actors[k]
        require(actor['name']==k+' · '+row['Title'],k+' name')
        children={spec['nodes'][j]['name']:spec['nodes'][j] for j in actor['children']}
        require(len(children)==len(parts)==len(actor['children']),k+' part count')
        vertices=faces=0
        for part in parts:
            n,t=check_mesh(part,children[k+'_'+part[0]],spec,read)
            vertices+=n
            faces+=t
        counts[k]=(len(parts),faces,vertices)
    require(len(spec['meshes'])==sum(x[0] for x in counts.values()),'extra geometry')
    return counts


def check(folder, record):
    actors=source.load(record)
    name=source.NAME
    bag=folder/source.BAG
    combined=check_asset((folder/name).read_bytes(),actors,set(actors))
    require(tuple(map(sum,zip(*combined.values())))==(247,565956,424531),'set totals')
    with zipfile.ZipFile(bag) as pack:
        listing=list(csv.DictReader(io.StringIO(pack.read('模型清单.csv').decode('utf-8-sig'))))
        require(len(listing)==38 and {r['Key'] for r in listing}==set(actors),'individual manifest')
        require(len(pack.namelist())==40 and not pack.testzip(),'archive CRC')
        for item in listing:
            key=item['Key']
            raw=pack.read(item['File'])
            require(hashlib.sha256(raw).hexdigest()==item['SHA256'],key+' SHA256')
            stats=check_asset(raw,actors,{key})
            require(stats[key]==combined[key]==tuple(int(item[k]) for k in ['Parts','Triangles','UsedVertices']),key+' counts')
    print('GUARDIAN MODELS PASS actors=38 files=39 parts=247 triangles=565956 corners=1697868 vertices=424531')


if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('--models',type=Path,default=source.ROOT/'Logs/GuardianModels')
    cli.add_argument('--record',type=Path,default=source.RECORD)
    args=cli.parse_args()
    check(args.models,args.record)
