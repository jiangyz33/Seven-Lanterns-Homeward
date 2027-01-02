"""Run using Blender --background --factory-startup --python VerifyBlender.py -- <glb-directory> <output>."""
import sys
import csv
import json
from pathlib import Path
import bpy
import numpy as np

def need(value,hint):
    if not value:
        raise ValueError(hint)


def validate(src,out):
    # Use the exported data buffers as the independent reference for Blender's axis conversion.
    import struct
    def read_glb(src):
        raw = src.read_bytes()
        magic,version,size,n,kind = struct.unpack_from('<4sIII4s',raw)
        need(magic==b'glTF' and version==2 and size==len(raw) and kind==b'JSON','invalid GLB')
        spec = json.loads(raw[20:20+n])
        start = 20+n+8
        def get(i):
            a=spec['accessors'][i]
            v=spec['bufferViews'][a['bufferView']]
            dtype={5123:'<u2',5126:'<f4'}[a['componentType']]
            width={'SCALAR':1,'VEC2':2,'VEC3':3}[a['type']]
            return np.frombuffer(raw,dtype,a['count']*width,offset=start+v['byteOffset']).reshape((-1,width))
        return spec,get
    data=[]
    # Map glTF (+Y up) into Blender (+Z up, -Y forward).
    basis=np.array([[1,0,0,0],[0,0,-1,0],[0,1,0,0],[0,0,0,1]],'f')
    files=sorted(src.glob('*.glb'))
    need(len(files)==39,'expected 38 models and one collection')
    for file in files:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=str(file),merge_vertices=False,import_shading='NORMALS')
        bpy.context.view_layer.update()
        spec,get=read_glb(file)
        models=spec['scenes'][0]['nodes']
        parts=[n for n in spec['nodes']if 'mesh' in n]
        entities=[o for o in bpy.context.scene.objects if o.type=='MESH']
        need(len(entities)==len(parts),file.name+' mesh count')
        need(all(not im.filepath or im.packed_file for im in bpy.data.images),'missing embedded texture')
        count=verts=uvs=0
        worst=0
        for n in parts:
            obj=bpy.data.objects.get(n['name'])
            need(obj and obj.type=='MESH' and obj.parent and obj.parent.type=='EMPTY',n['name'])
            matrix=np.asarray(n.get('matrix',np.eye(4))).reshape((4,4)).T
            diff=np.abs(np.asarray(obj.matrix_local)-basis@matrix@basis.T).max()
            need(diff<.00002,'pivot '+obj.name+' '+str(diff))
            worst=max(float(diff),worst)
            rawmesh=spec['meshes'][n['mesh']]
            expected=sum(len(get(p['indices']))//3 for p in rawmesh['primitives'])
            need(len(obj.data.polygons)==expected,'face count '+obj.name)
            need(all(len(p.vertices)==3 for p in obj.data.polygons),'non-triangle')
            need(bool(obj.data.color_attributes),'colour '+obj.name)
            need(len(obj.data.materials)==len(rawmesh['primitives']),'materials '+obj.name)
            for i,p in enumerate(rawmesh['primitives']):
                if 'TEXCOORD_0' not in p['attributes']:
                    continue
                mat=obj.data.materials[i]
                images=[node.image for node in mat.node_tree.nodes if node.type=='TEX_IMAGE' and node.image]
                need(len(images)==1 and list(images[0].size)==[1254,1254],'texture '+obj.name)
                need(len(obj.data.uv_layers)>0,'UV '+obj.name)
                # Map triangle corners, including seams, to the decoded original UVs.
                loops=np.empty(len(obj.data.loops)*2,dtype=np.float32)
                obj.data.uv_layers[0].data.foreach_get('uv',loops)
                table=loops.reshape((-1,2))
                corners=np.asarray([poly.loop_start for poly in obj.data.polygons if poly.material_index==i])
                indices=corners[:,None]+np.arange(3)
                values=table[indices.ravel()]
                inds=get(p['indices']).reshape(-1)
                target=get(p['attributes']['TEXCOORD_0'])[inds].copy()
                target[:,1]=1-target[:,1]
                need(len(target)==len(values) and np.abs(target-values).max()<.00001,'texture origin '+obj.name)
                uvs+=len(values)
            positions=np.concatenate([get(p['attributes']['POSITION']) for p in rawmesh['primitives']])@basis[:3,:3].T
            local=np.empty(len(obj.data.vertices)*3,dtype=np.float32)
            obj.data.vertices.foreach_get('co',local)
            local=local.reshape((-1,3))
            need(len(local)==len(positions),'vertex count '+obj.name)
            need(np.array_equal(np.sort(local,axis=0),np.sort(positions,axis=0)),'local dimensions '+obj.name)
            count+=expected;verts+=len(local)
        need(count>0 and uvs>0,'missing details')
        if len(models)>1:
            need(len(models)==38,'set count')
            # Check each model stands on z=0, with separated footprints.
            bounds=[]
            for idx in models:
                node=spec['nodes'][idx]
                actor=bpy.data.objects[node['name']]
                xyz=[]
                for obj in actor.children:
                    p=np.empty(len(obj.data.vertices)*3,dtype=np.float32)
                    obj.data.vertices.foreach_get('co',p)
                    m=np.asarray(obj.matrix_world)
                    xyz.append(p.reshape((-1,3))@m[:3,:3].T+m[:3,3])
                p=np.concatenate(xyz)
                lo,hi=p.min(axis=0),p.max(axis=0)
                need(abs(lo[2])<.002,'floor '+node['name']+' '+str(lo[2]))
                need(all(np.any(hi[:2]<a[:2]) or np.any(lo[:2]>b[:2])for a,b in bounds),'overlap '+node['name'])
                bounds.append((lo,hi))
        key='All' if len(models)>1 else spec['nodes'][models[0]]['extras']['key']
        data.append([key,len(models),len(parts),count,verts,uvs,f'{worst:.9f}'])
        print('BLENDER IMPORT',*data[-1],flush=True)
    merged=next(r for r in data if r[0]=='All')
    need(merged[1:5]==[38,247,565956,424531],'display totals')
    for i in range(1,6):
        need(sum(r[i]for r in data if r[0]!='All')==merged[i],'individual totals')
    with (out/'Blender.csv').open('w',newline='',encoding='utf-8')as f:
        w=csv.writer(f,lineterminator='\n')
        w.writerow(['Key','Actors','Parts','Triangles','UsedVertices','TextureCorners','MaxLocalMatrixDelta'])
        w.writerows(data)
    print('BLENDER PASS',bpy.app.version_string,'files=39 groups=38 pivots=247 triangles=565956 vertices=424531 floor=38 overlap=0',flush=True)


if __name__=='__main__':
    src,out=map(Path,sys.argv[sys.argv.index('--')+1:])
    out.mkdir(parents=True,exist_ok=True)
    validate(src,out)
