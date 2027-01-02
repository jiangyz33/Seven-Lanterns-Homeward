"""Assemble the imported glTF models for inspection in Blender 4.5.
Call from a fresh background process. Outputs a packed Blender file and a still.
Arguments after -- are source.glb output-directory width samples.
Scene 1 has metre-scale models. Scene 2 reuses their collections for 38 rotating portraits.
"""
import sys
from pathlib import Path
import math
import bpy
import bmesh
from mathutils import Vector
from math import pi, sin, cos, radians

BOSS = ['B'+str(i) for i in range(1,8)]
RANKS = [['F3']+['S%d2'%i for i in range(2,8)]+['F5'],
         ['F1']+['S%d0'%i for i in range(2,8)]+['F7'],
         ['F2']+['S%d1'%i for i in range(2,8)]+['F4']]
MASKS = ['N'+str(i) for i in range(7)]
ROWS = [BOSS,*RANKS,MASKS]
SCENES = ['01 · 七位首领','02 · 铠甲与重器','03 · 前锋','04 · 巡游','05 · 夜航']
LIFTS = {'B2':.33,'B3':.35,'B5':.14,'B6':.19,'F2':.26,'F4':.26,
         'S21':.63,'S31':.38,'S61':.47,'S71':.43,'N1':.62,'N2':.35,'N4':.43,'N5':.18,'N6':.31}
TURNS = {'B1':25,'B2':-7,'B3':14,'B4':-13,'B5':-14,'B6':-12,'B7':-21,
         'F5':-33,'S42':15,'S52':-8,'S62':-10,'N6':-32,'N1':10,'N3':8,'N0':25}
DARK = (.012,.029,.041)
GILT = (.67,.345,.099)
JADE = (.04,.30,.24)
FOG = (.042,.076,.086)

def collection(label,parent):
    x=bpy.data.collections.new(label)
    parent.children.link(x)
    return x


def moved(obj,container):
    for group in tuple(obj.users_collection):
        group.objects.unlink(obj)
    container.objects.link(obj)
    return obj


def material(label,rgb,metal=.0,rough=.45,light=0):
    m=bpy.data.materials.new(label)
    m.diffuse_color=(*rgb,1)
    m.use_nodes=True
    node=m.node_tree.nodes.get('Principled BSDF')
    node.inputs['Base Color'].default_value=(*rgb,1)
    node.inputs['Metallic'].default_value=metal
    node.inputs['Roughness'].default_value=rough
    if light:
        node.inputs['Emission Color'].default_value=(*rgb,1)
        node.inputs['Emission Strength'].default_value=light
    return m


def detail(container,obj,name,skin,edge=0):
    moved(obj,container)
    obj.name=name
    obj.data.materials.append(skin)
    if edge:
        mod=obj.modifiers.new('Edge','BEVEL')
        mod.width=edge
        mod.segments=3
        mod.harden_normals=True
        obj.modifiers.new('Surface','WEIGHTED_NORMAL')
    return obj


def block(container,name,p,d,skin,edge=.02):
    m=bpy.data.meshes.new(name)
    bm=bmesh.new()
    bmesh.ops.create_cube(bm,size=1)
    bm.to_mesh(m);bm.free()
    obj=bpy.data.objects.new(name,m)
    obj.location=p
    for v in obj.data.vertices:
        v.co=Vector((v.co.x*d[0],v.co.y*d[1],v.co.z*d[2]))
    return detail(container,obj,name,skin,edge)


def disc(container,name,p,r,h,skin,edge=.01):
    m=bpy.data.meshes.new(name)
    bm=bmesh.new()
    bmesh.ops.create_cone(bm,cap_ends=True,cap_tris=False,segments=72,radius1=r,radius2=r,depth=h)
    bm.to_mesh(m);bm.free()
    obj=bpy.data.objects.new(name,m)
    obj.location=p
    return detail(container,obj,name,skin,edge)


def label(container,text,p,skin,size):
    font=bpy.data.curves.new(text,'FONT')
    font.body=text
    font.align_x='CENTER'
    font.align_y='CENTER'
    font.extrude=.004
    font.bevel_depth=.0017
    font.size=size
    font.space_character=1.05
    obj=bpy.data.objects.new('No. '+text,font)
    container.objects.link(obj)
    obj.location=p
    obj.rotation_euler.x=pi/2
    obj.data.materials.append(skin)
    return obj


def aim(obj,eye,at):
    obj.location=Vector(eye)
    obj.rotation_euler=(Vector(at)-Vector(eye)).to_track_quat('-Z','Y').to_euler()


def lamp(container,name,eye,at,rgb,energy,diam):
    data=bpy.data.lights.new(name,'SUN')
    data.color=rgb
    data.energy=energy
    data.angle=radians(diam)
    obj=bpy.data.objects.new(name,data)
    container.objects.link(obj)
    aim(obj,eye,at)


def camera(container,name,eye,at,width):
    data=bpy.data.cameras.new(name)
    data.type='ORTHO'
    data.clip_end=350
    data.ortho_scale=width
    data.passepartout_alpha=.96
    obj=bpy.data.objects.new(name,data)
    container.objects.link(obj)
    aim(obj,eye,at)
    return obj


def spinning(main,actors,stone,trim,bronze,black,marble,shine):
    import numpy as np
    stage=bpy.data.scenes.new('02 · 旋转台')
    stage.world=main.world
    group=collection('展台 · Turntable',stage.collection)
    models=collection('逐件 · Figures',stage.collection)
    for o in main.objects:
        if o.type=='LIGHT':
            group.objects.link(o)
    focus=1.95
    angle=math.atan2(1.78,16)
    width=8.64
    cam=camera(group,'旋转台 · Camera',(0,-16,focus+1.78),(0,0,focus),width)
    stage.camera=cam
    stage.render.engine='CYCLES'
    stage.cycles.samples=main.cycles.samples
    stage.cycles.max_bounces=3
    stage.cycles.use_denoising=True
    stage.render.resolution_x=1920
    stage.render.resolution_y=1080
    stage.render.resolution_percentage=100
    stage.render.image_settings.file_format='PNG'
    stage.render.image_settings.color_mode='RGB'
    stage.render.filepath='//Turntable/'
    stage.view_settings.view_transform='AgX'
    stage.view_settings.look=main.view_settings.look
    stage.view_settings.exposure=main.view_settings.exposure
    stage.render.fps=24
    segment=192
    stage.frame_end=segment*38
    block(group,'Floor',(0,0,-.57),(48,27,1),marble)
    block(group,'Shade',(0,6.5,4),(32,.25,18),stone)
    for side in (-1,1):
        for x in [3.62,3.75,4.02]:
            block(group,'Screen',(side*x,6.28,5),(.028,.08,12),bronze,.006)
        x=side*3.68
        for z in [1.62,2.18,2.74]:
            gem=block(group,'Light',(x,6.10,z),(.17,.055,.17),shine,.012)
            gem.rotation_euler.y=pi/4
    plinth=bpy.data.objects.new('Turntable support',None)
    group.objects.link(plinth)
    plinth.empty_display_size=.15
    def plate(*args):
        obj=disc(group,*args)
        obj.parent=plinth
    plate('Step',(0,0,-.046),2.25,.115,bronze,.04)
    plate('Edge',(0,0,.023),2.177,.045,trim,.011)
    plate('Turntable',(0,0,.102),2.141,.118,black,.018)
    plate('Top',(0,0,.160),2.099,.031,bronze,.008)
    plate('Guard',(0,0,.176),2.046,.022,marble,.006)
    plate('Filament',(0,0,.185),1.872,.009,trim,.004)
    plate('Rest',(0,0,.190),1.85,.008,marble,.004)
    # Each instance references the corresponding editable collection from the gallery.
    # The local pivot of every child mesh stays unchanged.
    for i,key in enumerate(k for row in ROWS for k in row):
        start=1+i*segment
        actor=actors[key]
        family=actor.users_collection[0]
        pts=[]
        for o in actor.children:
            v=np.empty(len(o.data.vertices)*3,dtype=np.float32)
            o.data.vertices.foreach_get('co',v)
            m=np.asarray(o.matrix_world)
            pts.append(v.reshape((-1,3))@m[:3,:3].T+m[:3,3])
        v=np.concatenate(pts)
        lo=v.min(axis=0)
        hi=v.max(axis=0)
        mid=(lo+hi)/2
        # Centre the full swept volume, including asymmetric wings and blades.
        centroid=mid[:2].copy()
        for _ in range(40):
            dist=np.linalg.norm(v[:,:2]-centroid,axis=1)
            centroid+=(v[np.argmax(dist),:2]-centroid)/(_+6)
        radius=np.linalg.norm(v[:,:2]-centroid,axis=1).max()
        family.instance_offset=(*centroid,lo[2])
        obj=bpy.data.objects.new('台 · '+actor.name,None)
        models.objects.link(obj)
        obj.instance_type='COLLECTION'
        obj.instance_collection=family
        obj['figure']=key
        obj.empty_display_size=.26
        stage.timeline_markers.new(actor.name,frame=start)
        gap=.54 if key=='B2' else min(.34,LIFTS.get(key,0)*.88)
        obj.location=(0,0,.195+gap)
        # Leave headroom at all angles, not only when facing the lens.
        h=(v[:,2]-lo[2])*cos(angle)
        extent=np.linalg.norm(v[:,:2]-centroid,axis=1)*sin(angle)
        lift=(obj.location.z-focus)*cos(angle)
        factor=min((width*9/16*.419-lift)/(h+extent).max(),3.43/radius)
        if (h-extent).min()<0:
            factor=min(factor,(width*9/16*.431+lift)/(-(h-extent).min()))
        obj.scale=(factor,)*3
        contact=(v[:,2]-lo[2])*factor+obj.location.z<.26
        spread=1.
        if contact.any():
            foot=np.linalg.norm(v[contact,:2]-centroid,axis=1).max()*factor
            spread=max(1.,(foot+.07)/1.85)
        plinth.scale=(spread,spread,1)
        plinth.keyframe_insert(data_path='scale',frame=start)
        obj.rotation_euler.z=0
        obj.keyframe_insert(data_path='rotation_euler',index=2,frame=start)
        obj.rotation_euler.z=-2*pi
        obj.keyframe_insert(data_path='rotation_euler',index=2,frame=start+segment)
        for f,hidden in [(0,True),(start,False),(start+segment,True)]:
            obj.hide_render=hidden
            obj.hide_viewport=hidden
            for prop in ('hide_render','hide_viewport'):
                obj.keyframe_insert(data_path=prop,frame=f)
        for curve in obj.animation_data.action.fcurves:
            for pt in curve.keyframe_points:
                pt.interpolation='LINEAR' if curve.data_path=='rotation_euler' else 'CONSTANT'
    for curve in plinth.animation_data.action.fcurves:
        for pt in curve.keyframe_points:
            pt.interpolation='CONSTANT'
    stage.frame_set(1)


def assemble(src,out,pixels,samples):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.name='01 · 七灯归途 · 百相台'
    bpy.ops.import_scene.gltf(filepath=str(src),merge_vertices=False,import_shading='NORMALS')
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.update()
    actors={obj['key']:obj for obj in bpy.data.objects if obj.type=='EMPTY' and 'key' in obj}
    if set(actors)!={key for row in ROWS for key in row}:
        raise ValueError('Expected the combined GLB with all 38 guardians.')
    world=bpy.data.worlds.new('Indigo')
    world.use_nodes=True
    world.node_tree.nodes['Background'].inputs['Color'].default_value=(.38,.51,.64,1)
    world.node_tree.nodes['Background'].inputs['Strength'].default_value=.53
    scene.world=world
    crews=collection('守护者 · Guardians',scene.collection)
    mount=collection('展台 · Stands',scene.collection)
    lights=collection('灯光 · Lights',scene.collection)
    lenses=collection('相机 · Cameras',scene.collection)
    stone=material('Ink stone',DARK,.18,.412)
    trim=material('Burnished copper',GILT,.8,.28)
    bronze=material('Dark bronze',(.18,.083,.039),.67,.31)
    black=material('Pine enamel',(.011,.063,.062),.34,.29)
    marble=material('Blue slate',FOG,.06,.5)
    text=material('Engraved numbers',(.89,.723,.41),.32,.41,.46)
    shine=material('Lantern wick',(.99,.51,.16),.36,.34,.56)
    # +Z is up in Blender. All figures remain at the scale used in Unity.
    risers=[14.76,10.2,6.75,3.62,.0]
    levels=[11.5,5.8,.25,-5.3,-10.85]
    for row,keys in enumerate(ROWS):
        hall=collection(SCENES[row],crews)
        stands=collection(SCENES[row],mount)
        step=levels[row];z=risers[row];front=step-2.73
        height=z+1.8
        block(stands,'Tier '+str(row+1),(0,step,z-height/2),(65,5.58,height),stone,.05)
        block(stands,'Face',(0,front-.067,z-.54),(65,.087,1),black,.026)
        block(stands,'Cornice',(0,front-.139,z-.07),(65,.114,.075),trim,.015)
        block(stands,'Thread',(0,front-.118,z-.926),(65,.052,.029),bronze,.008)
        xs=[-20.67,-12.46,-5.13,.32,6.29,13.17,20.72] if row==0 else [
            (j-(len(keys)-1)/2)*(5.95 if len(keys)==8 else 6.75) for j in range(len(keys))]
        for j,(key,x) in enumerate(zip(keys,xs)):
            actor=actors[key]
            family=collection(actor.name,hall)
            moved(actor,family)
            for obj in actor.children:
                moved(obj,family)
            actor.rotation_mode='XYZ'
            actor.rotation_euler.z=radians(TURNS.get(key,(1 if x<0 else -1)*17))
            actor.location.x=x
            actor.location.y=step
            actor.location.z+=z+.246+LIFTS.get(key,0)
            r=2.24 if not row else 1.81
            disc(stands,'Foot '+key,(x,step,z+.09),r,.176,bronze,.031)
            disc(stands,'Rim '+key,(x,step,z+.18),r-.06,.056,trim,.011)
            disc(stands,'Slate '+key,(x,step,z+.219),r-.14,.052,marble,.012)
            block(stands,'Gilt tag '+key,(x,front-.139,z-.51),(1.66,.095,.646),bronze,.048)
            block(stands,'Number plate '+key,(x,front-.195,z-.51),(1.575,.032,.564),stone,.029)
            label(stands,key,(x,front-.22,z-.51),text,.462)
            for side in (-1,1):
                jewel=block(stands,'Dot '+key,(x+side*.657,front-.222,z-.51),(.069,.035,.069),shine,.012)
                jewel.rotation_euler.y=pi*.25
    block(mount,'Back wall',(0,19,14),(90,2,65),stone,.12)
    block(mount,'Floor',(0,-16,-1.812),(100,36,.1),marble)
    xs_wall=[-24.72,-16.81,-8.72,-2.32,3.30,9.8,16.95,24.58]
    for a,b in zip(xs_wall, xs_wall[1:]):
        x=(a+b)/2
        block(mount,'Niche',(x,17.88,18),(b-a-.08,.18,24),black,.048)
        block(mount,'Inset',(x,17.76,18),(b-a-.30,.11,23.8),stone,.042)
        for side in [-1,1]:
            block(mount,'Vertical inlay',(x+((b-a)/2-.255)*side,17.68,18),(.021,.034,24),bronze,.008)
    for coll in list(bpy.data.collections):
        if coll not in (lights,lenses) and not coll.children and not coll.objects:
            bpy.data.collections.remove(coll)
    lamp(lights,'Paper lantern',(-13,-12,24),(0,0,4),(1,.787,.542),3.65,15)
    lamp(lights,'Water light',(14,-5,11),(0,0,3),(.35,.662,1),1.8,24)
    lamp(lights,'Sky rim',(5,10,11),(0,0,5),(.95,.714,.395),4.18,17)
    cam=camera(lenses,'01 · 全员',(0,-78,27.72),(0,.32,9.11),50.3)
    scene.camera=cam
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=None
    scene.render.engine='CYCLES'
    scene.cycles.device='CPU'
    scene.cycles.samples=samples
    scene.cycles.use_denoising=True
    scene.cycles.max_bounces=3
    scene.cycles.diffuse_bounces=2
    scene.cycles.glossy_bounces=2
    scene.render.resolution_x=pixels
    scene.render.resolution_y=round(pixels*.571)
    scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG'
    scene.render.image_settings.color_mode='RGB'
    scene.view_settings.view_transform='AgX'
    scene.view_settings.look='AgX - Medium High Contrast'
    scene.view_settings.exposure=.68
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type!='VIEW_3D':
                continue
            for space in area.spaces:
                if space.type=='VIEW_3D':
                    space.overlay.show_overlays=False
                    space.region_3d.view_perspective='CAMERA'
                    space.region_3d.view_camera_zoom=8
                    space.shading.type='MATERIAL'
                    space.shading.studio_light='studio.exr'
    bpy.context.view_layer.update()
    scene.render.filepath='//GuardianGallery.png'
    spinning(scene,actors,stone,trim,bronze,black,marble,shine)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'七灯归途-百相台.blend'),compress=True)
    scene.render.filepath=str(out/'GuardianGallery.png')
    bpy.ops.render.render(write_still=True)
    print('STUDIO PASS',len(actors),len(bpy.data.images),flush=True)


if __name__=='__main__':
    source,output,width,samples = sys.argv[sys.argv.index('--')+1:]
    target=Path(output)
    target.mkdir(parents=True,exist_ok=True)
    if (target/'七灯归途-百相台.blend').exists() or (target/'GuardianGallery.png').exists():
        raise FileExistsError('Please use a fresh destination directory.')
    assemble(Path(source),target,int(width),int(samples))
