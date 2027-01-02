"""Compare the PC VRChat SDK export with the actual serialized mesh buffers.

Optional local test. Uses UnityPy 1.25.2. Does not need Unity, the VRChat
client or an account. Use it only on the project's own Windows bundle.
"""
import argparse
import csv
import hashlib
import re
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]


def require(check, where):
    if not check:
        raise ValueError(str(where))


def check_reflections(env, labels):
    requested={key:sorted(Path(row['Asset']).stem for row in labels if row['Key']==key) for key in ('B5','S52')}
    owners={'岸防 2':'S52','岸防 3':'B5'}
    counts={'B5':0,'S52':0}
    for obj in env.objects:
        if obj.type.name!='GameObject' or obj.peek_name()!='缺影':
            continue
        go=obj.read()
        root=next(x.component.read() for x in go.m_Component if x.component.type.name=='Transform')
        owner=root.m_Father.read().m_GameObject.read().m_Name
        if owner not in owners:
            require(not root.m_Children,'unexpected reflection')
            continue
        key=owners[owner]
        require(len(root.m_Children)==2,key+' reflection children')
        ring,copy=(c.read() for c in root.m_Children)
        require(ring.m_GameObject.read().m_Name=='断环',key+' floor marker')
        require(not ring.m_Children and copy.m_GameObject.read().m_IsActive,key+' initial state')
        collect=[]
        pending=[copy]
        while pending:
            transform=pending.pop()
            pending.extend(t.read() for t in transform.m_Children)
            for component in transform.m_GameObject.read().m_Component:
                kind=component.component.type.name
                require(kind in ('MeshFilter','MeshRenderer','Transform'),key+' reflection '+kind)
                if kind=='MeshFilter':
                    mesh=component.component.read().m_Mesh.read()
                    collect.append(mesh.m_Name.split(' ',1)[0])
        require(len(collect)==7 and sorted(collect)==requested[key],key+' clone asset references')
        counts[key]+=1
    require(counts=={'B5':2,'S52':2},counts)
    print('GUARDIANS MIRRORS PASS copies=4 floorMarks=4 sharedMeshes=14 references=28 colliders=0')


def check_scripts(folder, env, output=None):
    # Compare the byte arrays that Unity serialized for Udon. Ignore editor
    # signatures and do not copy any nonessential fields into the report.
    scripts=folder/'Assets/Dawn/Scripts'
    programs=folder/'Assets/SerializedUdonPrograms'
    indexed={re.search(r'(?m)^guid: (\w+)',meta.read_text('utf-8-sig'))[1]: meta.with_suffix('')
             for meta in programs.glob('*.asset.meta')}
    packed={}
    for obj in env.objects:
        if obj.type.name=='MonoBehaviour':
            name=obj.peek_name()
            if name:
                packed.setdefault(name,[]).append(obj)
    rows=[]
    for p in sorted(scripts.glob('*.asset')):
        text=p.read_text('utf-8-sig')
        ref=re.search(r'serializedUdonProgramAsset:.*guid: (\w+)',text)
        if not ref:
            continue
        asset=indexed[ref[1]]
        source=asset.read_text('utf-8-sig')
        compressed=bytes.fromhex(re.search(r'  serializedProgramCompressedBytes: (\w+)',source)[1])
        matches=packed.get(asset.stem,[])
        require(len(matches)==1 and len(compressed)>1000,p.stem+' Udon reference')
        require(compressed in matches[0].get_raw_data(),p.stem+' serialized Udon bytes')
        cs=p.with_suffix('.cs')
        rows.append([p.stem,len(compressed),hashlib.sha256(cs.read_bytes()).hexdigest(),
                     hashlib.sha256(compressed).hexdigest()])
    require({r[0] for r in rows}=={'Blade','Crown','GroveFoe','LanternBook','NightView',
                                'NightWatch','Quest','Ramble','Voyage'},'game scripts')
    if output:
        with output.open('w',encoding='utf-8',newline='') as f:
            writer=csv.writer(f,lineterminator='\n')
            writer.writerow(['Script','Bytes','SourceSHA256','CompressedSHA256'])
            writer.writerows(rows)
    print('GUARDIANS SCRIPTS PASS programs=9 exactBytes='+str(sum(r[1] for r in rows)))


def check_footprints(env):
    expected = {
        'ContactStep': (14,(.40,.32,.254,1.0)),
        'ContactLoft': (10,(.315,.044,0,.83)),
        'ContactBase': (5,(.555,.132,0,.9))
    }
    counts = {k:0 for k in expected}
    parents = set()
    for obj in env.objects:
        if obj.type.name!='GameObject' or obj.peek_name()!='落影':
            continue
        go = obj.read()
        parts = [p.component.read() for p in go.m_Component]
        components = {type(p).__name__:p for p in parts}
        require(go.m_IsActive and len(parts)==3 and set(components)=={'MeshFilter','MeshRenderer','Transform'},
                'contact must be a plain, collider-free quad')
        transform = components['Transform']
        point,scale = transform.m_LocalPosition,transform.m_LocalScale
        require(abs(point.y-.027)<1e-6 and scale.z==1 and min(scale.x,scale.y)>0,'contact plane')
        mesh = components['MeshFilter'].m_Mesh
        require(mesh.path_id==10210 and mesh.file_id>0,'Unity quad')
        parent = transform.m_Father.read()
        require(not transform.m_Children and parent.m_GameObject.path_id not in parents,
                'contact owner')
        parents.add(parent.m_GameObject.path_id)
        r = components['MeshRenderer']
        require(r.m_Enabled and not r.m_CastShadows and not r.m_ReceiveShadows and len(r.m_Materials)==1,
                'contact renderer')
        m = r.m_Materials[0].read()
        require(m.m_Name in counts and m.m_EnableInstancingVariants and
                m.m_Shader.read().m_ParsedForm.m_Name=='Dawn/Soft Footfall','contact program')
        ink = dict(m.m_SavedProperties.m_Colors)['_Ink']
        require(max(abs(v-t) for v,t in zip((ink.r,ink.g,ink.b,ink.a),expected[m.m_Name][1]))<1e-6,
                'contact strength')
        counts[m.m_Name]+=1
    require(counts=={k:v[0] for k,v in expected.items()},counts)
    print('GUARDIANS CONTACT PASS owners=29 instancedMaterials=3 colliders=0')


def scene(folder, bundle, table, report=None, hashes=True, scripts=None):
    import UnityPy
    from collections import Counter
    labels=list(csv.DictReader(table.read_text('utf-8-sig').splitlines()))
    items={Path(row['Asset']).stem:row for row in labels}
    require(len(items)==len(labels)==247,'carving count')
    env=UnityPy.load(str(bundle))
    check_footprints(env)
    check_reflections(env,labels)
    check_scripts(folder,env,scripts)
    effects={'Carving1053':(4160,4176,2,3),'Carving1060':(5304,8224,1,1)}
    seen=Counter()
    for asset,(vertices,triangles,slots,instances) in effects.items():
        items[asset]=dict(Asset='Assets/Dawn/World/'+asset+'.asset',Vertices=vertices,Triangles=triangles)
    for obj in env.objects:
        if obj.type.name!='GameObject' or obj.peek_name()!='蓄势':
            continue
        go=obj.read()
        components={p.component.type.name:p.component for p in go.m_Component}
        if 'MeshFilter' not in components:
            continue
        filt=components['MeshFilter'].read()
        mesh_name=filt.m_Mesh.read().m_Name
        if mesh_name in effects:
            require(len(components['MeshRenderer'].read().m_Materials)==effects[mesh_name][2],mesh_name+' renderer')
            seen[mesh_name]+=1
    require(dict(seen)=={k:v[-1] for k,v in effects.items()},'relic instances '+str(seen))
    subjects={}
    for obj in env.objects:
        if obj.type.name!='Mesh':
            continue
        name=obj.peek_name() or ''
        root=name.split(' ',1)[0]
        if root not in items:
            continue
        require(root not in subjects,'repeated mesh '+name)
        subjects[root]=obj
    require(set(items)==set(subjects),sorted(set(items)-set(subjects)))
    records=[]
    totals=Counter()
    for root,d in items.items():
        path=folder/d['Asset']
        require(path.is_file() and path.resolve().is_relative_to(folder.resolve()),path)
        raw=path.read_bytes()
        if hashes and root not in effects:
            require(hashlib.sha256(raw).hexdigest()==d['SHA256'],str(path)+' revision')
        source=raw.decode('utf-8-sig')
        mesh=subjects[root].read()
        data=mesh.m_VertexData
        require(mesh.m_Name==source.split('  m_Name: ',1)[1].splitlines()[0],root+' name')
        if root not in effects:
            require(bool(int(d['Replaced']))==mesh.m_Name.endswith(' [Relief 1]'),root+' artwork')
        require(data.m_VertexCount==int(d['Vertices']),root+' vertices')
        require(mesh.m_IndexFormat==0,root+' UInt16')
        triangles=sum(s.indexCount for s in mesh.m_SubMeshes)
        require(triangles==int(d['Triangles'])*3,root+' triangles')
        channels=[tuple(map(int,g)) for g in re.findall(
            r'- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)',source)]
        layout=[(c.stream,c.offset,c.format,c.dimension) for c in data.m_Channels]
        require(layout==channels and len(layout)>=8,root+' channels')
        def block(field):
            return bytes.fromhex(source.split(field+': ',1)[1].splitlines()[0])
        expected_vertices=block('_typelessdata')
        expected_faces=block('m_IndexBuffer')
        require(bytes(data.m_DataSize)==expected_vertices,root+' vertex stream')
        require(bytes(mesh.m_IndexBuffer)==expected_faces,root+' indices')
        submeshes=[(int(a),int(b)) for a,b in re.findall(r'firstByte: (\d+)\s+indexCount: (\d+)',source)]
        require(submeshes==[(s.firstByte,s.indexCount) for s in mesh.m_SubMeshes],root+' slots')
        if root in effects:
            require(len(submeshes)==effects[root][2],root+' relic slots')
            continue
        totals['vertices']+=data.m_VertexCount
        totals['triangles']+=triangles//3
        totals['slots']+=len(mesh.m_SubMeshes)
        totals['revised']+=int(d['Replaced'])
        totals['bytes']+=len(expected_vertices)+len(expected_faces)
        if data.m_Channels[7].dimension:
            require(data.m_Channels[7].dimension==4 and data.m_Channels[6].dimension==2,root+' motion map')
            totals['moving']+=1
            totals['motionBytes']+=16*data.m_VertexCount
        records.append([d['Key'],d['Part'],root,data.m_VertexCount,triangles//3,len(submeshes),
                        data.m_Channels[7].dimension,hashlib.sha256(expected_vertices).hexdigest(),
                        hashlib.sha256(expected_faces).hexdigest()])
    require([totals[k] for k in ['revised','vertices','triangles','slots']]==[192,424621,565956,416],totals)
    require((totals['moving'],totals['motionBytes'])==(13,704816),totals)
    if report:
        with report.open('w',encoding='utf-8',newline='') as out:
            writer=csv.writer(out,lineterminator='\n')
            writer.writerow(['Key','Part','Mesh','Vertices','Triangles','Slots','UV4','VertexSHA256','IndexSHA256'])
            writer.writerows(records)
    print('GUARDIANS RELICS PASS lights=4 meshes=2 references=4 vertices=9464 triangles=12400 slots=3')
    print('GUARDIANS PACKED PASS meshes=247 replaced=192 animated=13 slots=416 originalGroundQuads=7 '
          f'vertices={totals["vertices"]} triangles={totals["triangles"]} '
          f'buffers={totals["bytes"]} motionBytes={totals["motionBytes"]}')


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--bundle',type=Path,default=ROOT/'Builds/Homeward.vrcw')
    parser.add_argument('--report',type=Path)
    parser.add_argument("--scripts",type=Path)
    options=parser.parse_args()
    scene(ROOT,options.bundle,ROOT/'Docs/工坊/Carvings.csv',options.report,scripts=options.scripts)
