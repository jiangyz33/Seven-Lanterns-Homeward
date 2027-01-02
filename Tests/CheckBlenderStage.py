"""Check packed Blender assets and composition in a fresh background process."""
from pathlib import Path
import sys
import csv
import bpy
import numpy as np
from mathutils import Vector


def verify(file, folder, pixels):
    bpy.ops.wm.open_mainfile(filepath=str(file), load_ui=True, use_scripts=False)
    scene=bpy.context.scene
    def check_view():
        current=bpy.context.scene
        viewport=next(area.spaces.active for area in bpy.context.window.screen.areas if area.type=='VIEW_3D')
        assert viewport.camera==current.camera and viewport.region_3d.view_perspective=='CAMERA'
        assert viewport.shading.type=='MATERIAL' and not viewport.overlay.show_overlays
    check_view()
    actors={o['key']:o for o in scene.objects if o.type=='EMPTY' and 'key' in o}
    print('STAGE IMAGES',[(im.name,bool(im.packed_file),list(im.size)) for im in bpy.data.images],flush=True)
    mats=[im for im in bpy.data.images if im.source=='FILE']
    assert len(actors)==38 and len(mats)==3
    assert all(im.packed_file and list(im.size)==[1254,1254] for im in mats)
    assert not bpy.data.libraries and not [x for x in bpy.data.texts if x.use_module]
    assert sum(len(a.children) for a in actors.values())==247
    assert sum(len(o.data.polygons) for a in actors.values() for o in a.children)==565956
    assert all(a.parent is None and all(abs(s-1)<1e-6 for s in a.scale)for a in actors.values())
    assert all(o.parent==a for a in actors.values() for o in a.children)
    assert all(abs(a.matrix_world[0][1])>.01 for a in actors.values())
    original=scene.camera
    ratio=scene.render.resolution_y/scene.render.resolution_x
    bpy.context.view_layer.update()
    def project(cam,v):
        local=cam.matrix_world.inverted()
        pt=local @ Vector(v)
        return np.array([.5+pt.x/cam.data.ortho_scale,.5-pt.y/(cam.data.ortho_scale*ratio)])
    def vertices(parent):
        acc=[]
        for obj in parent.children:
            points=np.empty(len(obj.data.vertices)*3,dtype=np.float32)
            obj.data.vertices.foreach_get('co',points)
            m=np.asarray(obj.matrix_world)
            acc.append(points.reshape((-1,3))@m[:3,:3].T+m[:3,3])
        return np.concatenate(acc)
    def project_all(cam,v):
        s=cam.data.ortho_scale
        m=np.asarray(cam.matrix_world.inverted())
        p=v@m[:3,:3].T+m[:3,3]
        return p[:,:2]/[s,-s*ratio]+.5
    pts={key:vertices(actor) for key,actor in actors.items()}
    result=[]
    boxes={}
    for key,actor in sorted(actors.items()):
        xyz=pts[key]
        u=project_all(original,xyz)
        lo=u.min(axis=0)
        hi=u.max(axis=0)
        assert np.min(lo)>.008 and np.max(hi)<.992,(key,lo,hi)
        tag=bpy.data.objects['No. '+key]
        centre=project(original,tag.location)
        b0=project(original,tag.location+Vector((-.78,0,.269)))
        b1=project(original,tag.location+Vector((.78,0,-.269)))
        assert min(b0)>0 and max(b1)<1
        boxes[key]=(lo,hi,b0,b1)
        base=bpy.data.objects['Slate '+key]
        above=xyz[:,2].min()-(base.location.z+.026)
        assert -.001 < above < 1.0,(key,above)
        if above<.025:
            tips=xyz[xyz[:,2]<xyz[:,2].min()+.034,:2]
            footprint=np.linalg.norm(tips-np.asarray(base.location)[:2],axis=1).max()
            if footprint>base.dimensions.x*.5:
                raise ValueError(('Foot outside plinth',key,footprint,base.dimensions.x*.5))
        result.append([key,len(actor.children),len(xyz),sum(len(m.data.polygons)for m in actor.children),
                       round(actor.rotation_euler.z*180/np.pi),round(above,5),*lo,*hi,*centre])
    for key,(lo,hi,_,_) in boxes.items():
        for k,(a,b,t0,t1) in boxes.items():
            if k!=key and np.all(lo<b) and np.all(hi>a):
                raise ValueError(('overlapping rectangles',key,k,lo,hi,a,b))
            assert not (np.all(lo<t1) and np.all(hi>t0)),(key,'plate of',k)
    with (folder/'Stage.csv').open('w',encoding='utf-8',newline='')as stream:
        w=csv.writer(stream,lineterminator='\n')
        w.writerow(['Key','Parts','Vertices','Triangles','Yaw','GapMetres','Left','Top','Right','Bottom','LabelX','LabelY'])
        w.writerows(result)
    turn=bpy.data.scenes.get('02 · 旋转台')
    assert turn and len(turn.timeline_markers)==38
    assert turn.frame_end==192*38 and turn.render.fps==24
    bpy.context.window.scene=turn
    turn.frame_set(1)
    check_view()
    cam=turn.camera.evaluated_get(bpy.context.evaluated_depsgraph_get())
    inv=np.asarray(cam.matrix_world.inverted())
    width=cam.data.ortho_scale
    height=width*turn.render.resolution_y/turn.render.resolution_x
    figures={obj['figure']: obj for obj in turn.objects if 'figure' in obj}
    assert figures.keys()==actors.keys()
    stats=[]
    for i,m in enumerate(sorted(turn.timeline_markers,key=lambda x:x.frame)):
        actor=bpy.data.objects.get(m.name)
        k=actor['key']
        inst=figures[k]
        assert m.frame==1+192*i
        family=inst.instance_collection
        assert family in tuple(actor.users_collection)
        v=(pts[k]-np.array(family.instance_offset))*inst.scale.x
        r=np.linalg.norm(v[:,:2],axis=1)
        z=v[:,2]+inst.location.z
        padX=.5-r.max()/width
        yp=(z*inv[1,2]+inv[1,3])/height+.5
        dr=r*np.linalg.norm(inv[1,:2])/height
        padTop=1-(yp+dr).max()
        padBottom=(yp-dr).min()
        assert min(padX,padTop,padBottom)>.06,(k,padX,padTop,padBottom)
        assert z.min()>.193
        stats.append((k,m.name,m.frame,m.frame+191,inst.scale.x,z.min(),padX,padTop,padBottom))
        curves={fc.data_path:fc for fc in inst.animation_data.action.fcurves}
        for f in range(1,turn.frame_end+1):
            vis=m.frame<=f<m.frame+192
            assert vis==(curves['hide_render'].evaluate(f)<.5)
            assert vis==(curves['hide_viewport'].evaluate(f)<.5)
            if vis:
                assert abs(curves['rotation_euler'].evaluate(f)+(f-m.frame)*np.pi/96)<1e-5
        turn.frame_set(m.frame)
        deps=bpy.context.evaluated_depsgraph_get()
        plinth=bpy.data.objects['Turntable support'].evaluated_get(deps)
        if z.min()<.25:
            assert r[z<.26].max()<=plinth.scale.x*1.85-.01,k
        assert plinth.scale.x*2.25<width*.47,k
        visible={x.object.original.name for x in deps.object_instances if x.is_instance and x.object.type=='MESH'}
        assert visible=={o.name for o in actor.children},('unexpected actor',k)
        active=[o for o in figures.values() if not o.evaluated_get(deps).hide_render and not o.evaluated_get(deps).hide_viewport]
        assert active==[inst],(k,m.frame,[o.name for o in active],inst.hide_viewport,inst.hide_render,inst.visible_get(),bpy.context.scene.name,turn.frame_current,inst.evaluated_get(deps).hide_render)

        if pixels and k in ('B1','B7','N6','S42','B2','B5','B3','N0'):
            offset={'B1':36,'B7':35,'S42':139,'N6':17,'B2':167,'B3':84,'B5':33,'N0':92}[k]
            turn.frame_set(m.frame+offset)
            turn.cycles.samples=5
            turn.render.resolution_percentage=100
            turn.render.resolution_x=pixels
            turn.render.resolution_y=round(pixels*9/16)
            turn.render.filepath=str(folder/(k+'.png'))
            bpy.ops.render.render(write_still=True)
    with (folder/'Turntable.csv').open('w',encoding='utf-8-sig',newline='')as stream:
        w=csv.writer(stream,lineterminator='\n')
        w.writerow(['Key','Figure','Start','End','Scale','Zmin','PadX','PadTop','PadBottom'])
        w.writerows(stats)
    print('STAGE SPIN PASS 38 actors 7296 frames min margin',min(min(s[6:]) for s in stats),flush=True)
    print('STAGE READBACK PASS actors=38 parts=247 triangles=565956 embedded=3',flush=True)


if __name__=='__main__':
    scene,folder,pixels=sys.argv[sys.argv.index('--')+1:]
    dest=Path(folder)
    dest.mkdir(exist_ok=True,parents=True)
    verify(Path(scene),dest,int(pixels))
