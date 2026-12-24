"""Original talking Drake study. Blender 4.5; no purchased assets. Front is -Y."""
import bpy, math, os, sys, json
from mathutils import Vector
root = sys.argv[sys.argv.index('--')+1]
out = os.path.join(root, 'Assets/_Project/Art/Models/DrakeOriginal')
os.makedirs(out, exist_ok=True)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
parts=[]
def mat(name, color, rough=.5, metal=0):
    m=bpy.data.materials.new(name); m.diffuse_color=(*color,1); m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF'); p.inputs['Base Color'].default_value=(*color,1)
    p.inputs['Roughness'].default_value=rough; p.inputs['Metallic'].default_value=metal
    noise=m.node_tree.nodes.new('ShaderNodeTexNoise'); noise.inputs['Scale'].default_value=150
    bump=m.node_tree.nodes.new('ShaderNodeBump'); bump.inputs['Strength'].default_value=.12; bump.inputs['Distance'].default_value=.001
    m.node_tree.links.new(noise.outputs['Fac'],bump.inputs['Height']); m.node_tree.links.new(bump.outputs['Normal'],p.inputs['Normal'])
    return m
skin=mat('Piel',(.47,.25,.16),.48); cloth=mat('Jubon azul',(.025,.065,.09),.75)
leather=mat('Cuero',(.065,.025,.014),.42); gold=mat('Laton',(.52,.31,.09),.3,.7)
white=mat('Lino',(.72,.66,.51),.85); hair=mat('Cabello castano',(.055,.022,.012),.8)
lip=mat('Labios',(.33,.12,.09),.5); dark=mat('Cavidad oral',(.035,.008,.008),.9)
eye=mat('Esclerotica',(.7,.68,.6),.22); iris=mat('Iris',(.12,.22,.18),.2)
def ell(name,pos,scale,m,segments=48,rings=32):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments,ring_count=rings,location=pos)
    o=bpy.context.object; o.name=name; o.scale=scale; bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    o.data.materials.append(m)
    for p in o.data.polygons:p.use_smooth=True
    parts.append(o); return o
def link(name,a,b,r,m):
    a,b=Vector(a),Vector(b); o=ell(name,(a+b)/2,(r,r,(b-a).length/2+r*.2),m,32,20)
    o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler(); return o
for s in (-1,1):
    link('Calzas',(s*.09,0,.42),(s*.09,0,.99),.079,cloth)
    link('Bota',(s*.09,0,.08),(s*.09,0,.48),.069,leather)
    ell('Pie',(s*.09,-.06,.07),(.075,.15,.065),leather)
ell('Jubon',(0,0,1.17),(.235,.135,.32),cloth)
ell('Faldon',(0,.025,.98),(.24,.145,.17),cloth)
for s in (-1,1):
    link('Manga superior',(s*.2,0,1.38),(s*.29,-.015,1.13),.079,cloth)
    link('Manga inferior',(s*.29,-.015,1.13),(s*.32,-.07,.94),.057,cloth)
    ell('Puno',(s*.32,-.07,.95),(.065,.065,.035),white)
    ell('Mano',(s*.33,-.07,.87),(.045,.028,.072),skin)
    for f in range(4): link('Dedo',(s*(.302+f*.019),-.075,.85),(s*(.304+f*.019),-.085,.78+abs(f-1.5)*.009),.009,skin)
    link('Pulgar',(s*.3,-.075,.89),(s*.28,-.09,.84),.014,skin)
ell('Cinturon',(0,-.002,1.02),(.244,.15,.033),leather)
ell('Hebilla',(0,-.153,1.02),(.043,.008,.031),gold)
for z in [1.12,1.2,1.28,1.36]: ell('Boton',(0,-.137,z),(.012,.009,.012),gold,20,12)
link('Cuello',(0,0,1.42),(0,0,1.55),.061,skin)
for i in range(40):
    a=i*math.tau/40
    ell('Pliegue gorguera',(.105*math.cos(a),.09*math.sin(a),1.475),(.024,.025,.018),white,20,12)
# Sculpted continuous head surface, with cheekbones, chin and brow volumes.
head=ell('Rostro',(0,0,1.65),(.1,.09,.145),skin,96,64)
for v in head.data.vertices:
    x,y,z=v.co
    if y<0:
        v.co.y-=.012*math.exp(-((abs(x)-.055)/.025)**2-((z+.005)/.035)**2)
        v.co.y-=.012*math.exp(-(x/.07)**2-((z+.105)/.025)**2)
    if z<-.055:v.co.x*=.83
ell('Nez',(0,-.09,1.655),(.023,.033,.044),skin)
ell('Pointe nez',(0,-.119,1.635),(.025,.022,.018),skin)
for s in (-1,1):
    ell('Oreille',(s*.101,0,1.65),(.019,.025,.039),skin)
    ell('Sourcil',(s*.042,-.079,1.705),(.035,.013,.009),hair)
    ell('Oeil',(s*.042,-.079,1.684),(.025,.016,.014),eye)
    ell('Iris',(s*.042,-.094,1.684),(.009,.003,.01),iris)
    ell('Pupille',(s*.042,-.097,1.684),(.004,.0015,.005),dark)
    lid=ell('Paupiere_'+str(s),(s*.042,-.083,1.697),(.027,.014,.007),skin)
    lid.shape_key_add(name='Basis'); k=lid.shape_key_add(name='BlinkLeft' if s<0 else 'BlinkRight')
    for v in k.data: v.co.z-=.023; v.co.y-=.008
ell('Bouche interieur',(0,-.09,1.595),(.035,.012,.018),dark)
for sign in (-1,1):
    mouth=ell('Levre_'+str(sign),(0,-.103,1.598+sign*.005),(.037,.014,.006),lip,64,24)
    mouth.shape_key_add(name='Basis')
    for name,width,opening,pucker in [('viseme_A',1,.018,0),('viseme_E',1.2,.008,0),('viseme_I',1.25,.005,0),('viseme_O',.65,.014,.012),('viseme_U',.55,.006,.018),('viseme_M',1,-.003,0),('viseme_F',1,.003,0),('jawOpen',1,.024,0)]:
        k=mouth.shape_key_add(name=name)
        for v in k.data: v.co.x*=width; v.co.z+=sign*opening; v.co.y-=pucker
    ell('Dents',(0,-.092,1.598+sign*.009),(.026,.006,.005),white)
ell('Langue',(0,-.087,1.58),(.022,.014,.004),lip)
for s in (-1,1):
    ell('Moustache',(s*.023,-.103,1.616),(.029,.015,.01),hair)
    link('Favori',(s*.084,-.018,1.675),(s*.072,-.055,1.575),.017,hair)
ell('Barbe',(0,-.058,1.55),(.053,.045,.039),hair)
ell('Cheveux',(0,.028,1.733),(.102,.082,.069),hair)
ell('Beret elisabethain',(0,.014,1.785),(.151,.12,.044),leather)
ell('Ornement',( -.075,-.095,1.785),(.023,.009,.021),gold)
# Original asset stays editable; facial channels are demonstrated, not audio-driven.
for o in parts:
    if not o.data.shape_keys:continue
    for index,k in enumerate(list(o.data.shape_keys.key_blocks)[1:]):
        k.value=0; k.keyframe_insert('value',frame=1)
        f=15+index*20; k.keyframe_insert('value',frame=f)
        k.value=1; k.keyframe_insert('value',frame=f+7)
        k.value=0; k.keyframe_insert('value',frame=f+14)
scene=bpy.context.scene; scene.frame_end=190; scene.render.fps=30; scene.frame_set(1)
# Hologram material, kept as a separate material for optional assignment.
holo=bpy.data.materials.new('Hologramme_Cyan'); holo.use_nodes=True
n=holo.node_tree.nodes; n.clear(); output=n.new('ShaderNodeOutputMaterial'); emission=n.new('ShaderNodeEmission')
emission.inputs[0].default_value=(.025,.5,.8,1); emission.inputs[1].default_value=1.5
fresnel=n.new('ShaderNodeLayerWeight'); transparent=n.new('ShaderNodeBsdfTransparent'); mix=n.new('ShaderNodeMixShader')
holo.node_tree.links.new(fresnel.outputs['Fresnel'],mix.inputs[0]); holo.node_tree.links.new(transparent.outputs[0],mix.inputs[1]); holo.node_tree.links.new(emission.outputs[0],mix.inputs[2]); holo.node_tree.links.new(mix.outputs[0],output.inputs[0])
holo.use_fake_user=True
scene.world.color=(.05,.05,.05)
def aim(o,p):o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
for loc,power,size in [((2,-3,4),650,3),((-2,-1,2),350,2),((0,2,3),850,2)]:
    bpy.ops.object.light_add(type='AREA',location=loc); o=bpy.context.object; o.data.energy=power;o.data.shape='DISK';o.data.size=size;aim(o,(0,0,1))
bpy.ops.object.camera_add(location=(2.1,-4,2.1)); cam=bpy.context.object;aim(cam,(0,0,1));cam.data.type='ORTHO';cam.data.ortho_scale=2.15;scene.camera=cam
scene.render.engine='CYCLES';scene.cycles.samples=24;scene.render.resolution_x=900;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'Drake_Original.blend'))
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=head
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'Drake_Original.fbx'),use_selection=True,object_types={'MESH'},use_mesh_modifiers=False,bake_anim=False,axis_forward='-Z',axis_up='Y',add_leaf_bones=False)
scene.render.filepath=os.path.join(out,'Drake_preview.png');bpy.ops.render.render(write_still=True)
for o in parts:
    o.data.materials.clear();o.data.materials.append(holo)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'Drake_Holograma.blend'))
scene.render.filepath=os.path.join(out,'Drake_holograma.png');bpy.ops.render.render(write_still=True)
print('DRAKE_DONE',out)
