# Annoying Boss Punch - Procedural Boss Character Generator (v2, matched to the Boss Character design sheet)
# Run in Blender 3.6+ / 4.x: Scripting > Open > Run Script
# Creates a stylized, modular cartoon Boss in T-pose with a humanoid armature.
# Then saves a .blend file and exports an FBX beside the .blend file.

import bpy, math, os
from mathutils import Vector, Matrix, Euler

# ---------------- CONFIG ----------------
CHARACTER_NAME = "ABP_Boss"
EXPORT_FBX = True
SAVE_BLEND = True
# -----------------------------------------

# Clear scene
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
for datablocks in (bpy.data.meshes, bpy.data.curves, bpy.data.materials, bpy.data.armatures):
    pass

def mat(name, color, roughness=0.48, metallic=0.0):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1)
    m.use_nodes = True
    bs = m.node_tree.nodes.get("Principled BSDF")
    bs.inputs["Base Color"].default_value = (*color, 1)
    bs.inputs["Roughness"].default_value = roughness
    bs.inputs["Metallic"].default_value = metallic
    return m

# v2 colours, matched to the Boss Character design sheet (lemon yellow skin, grey puffy side hair)
YELLOW = mat("MAT_Skin_Yellow", (1.0, 0.88, 0.16), 0.35)
SKIN_LIGHT = mat("MAT_Skin_Highlight", (1.0, 0.64, 0.04), 0.35)
GREY = mat("MAT_Hair_Grey", (0.42, 0.44, 0.48), 0.7)
WHITE = mat("MAT_Shirt_White", (0.95, 0.96, 1.0), 0.55)
RED = mat("MAT_Tie_Red", (0.90, 0.06, 0.07), 0.4)
BLACK = mat("MAT_Trousers_Black", (0.035, 0.04, 0.05), 0.6)
SHOE = mat("MAT_Shoes_Dark", (0.02, 0.022, 0.03), 0.15)
BELT = mat("MAT_Belt", (0.015, 0.017, 0.02), 0.35)
BUCKLE = mat("MAT_Buckle_Silver", (0.62, 0.66, 0.70), 0.25, 0.8)
EYE_WHITE = mat("MAT_Eye_White", (1.0, 1.0, 1.0), 0.2)
EYE_BLACK = mat("MAT_Eye_Black", (0.012, 0.010, 0.010), 0.2)
MOUTH = mat("MAT_Mouth", (0.30, 0.015, 0.03), 0.5)
TONGUE = mat("MAT_Tongue", (0.95, 0.18, 0.22), 0.4)
TEETH = mat("MAT_Teeth", (1.0, 1.0, 0.97), 0.25)
BLUSH = mat("MAT_Cheek_Blush", (1.0, 0.55, 0.35), 0.45)

def smooth(obj):
    if obj.type == 'MESH':
        for p in obj.data.polygons: p.use_smooth = True
    return obj

def attach(obj, bone):
    bpy.context.view_layer.update()
    world = obj.matrix_world.copy()
    obj.parent = rig
    obj.parent_type = 'BONE'
    obj.parent_bone = bone
    obj.matrix_parent_inverse = Matrix.Identity(4)
    bpy.context.view_layer.update()
    obj.matrix_world = world   # keep the part exactly where it was modelled
    return obj

def finish(obj, name, material, bone=None, rot=None, scl=None):
    obj.name = name
    if material: obj.data.materials.append(material)
    smooth(obj)
    if rot:   # world-space tilt (degrees), applied before parenting
        obj.rotation_mode = 'XYZ'
        obj.rotation_euler = Euler([math.radians(a) for a in rot], 'XYZ')
    if scl:
        obj.scale = scl
    if bone: attach(obj, bone)
    return obj

def uv(name, loc, scale, material, bone=None, seg=32, rings=20, rot=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, location=loc)
    o = bpy.context.object
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(o, name, material, bone, rot)

def cube(name, loc, scale, material, bevel=0.08, bone=None, rot=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.object
    o.dimensions = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel:
        mod = o.modifiers.new("Soft cartoon edges", 'BEVEL')
        mod.width = bevel
        mod.segments = 3
        o.modifiers.new("Weighted corner normals", 'WEIGHTED_NORMAL')
    return finish(o, name, material, bone, rot)

def cyl_between(name, a, b, radius, material, bone=None, vertices=32, radius2=None):
    mid = (Vector(a) + Vector(b)) / 2
    direction = Vector(b) - Vector(a)
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=radius,
        radius2=radius if radius2 is None else radius2,
        depth=direction.length, location=mid)
    o = bpy.context.object
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = direction.to_track_quat('Z', 'Y')
    return finish(o, name, material, bone)

def joined(name, parts, bone):
    bpy.ops.object.select_all(action='DESELECT')
    for p in parts: p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    o = bpy.context.object
    o.name = name
    return attach(o, bone)

# Armature in humanoid T-pose, facing -Y, Z up. Stocky cartoon proportions (about 2.65 m, head ~40%).
bpy.ops.object.armature_add(enter_editmode=True, location=(0,0,0))
rig = bpy.context.object
rig.name = CHARACTER_NAME + "_Rig"
arm = rig.data
arm.name = CHARACTER_NAME + "_Armature"
eb = arm.edit_bones
root = eb[0]
root.name = "root"
root.head = (0,0,0.05); root.tail = (0,0,0.80)

def bone(name, head, tail, parent="root", connected=False):
    b = eb.new(name); b.head=head; b.tail=tail
    if parent: b.parent=eb[parent]
    b.use_connect=connected
    return b

SH = 1.45   # shoulder height
bone("pelvis",(0,0,0.86),(0,0,1.10))
bone("spine",(0,0,1.10),(0,0,1.38),"pelvis",True)
bone("chest",(0,0,1.38),(0,0,1.60),"spine",True)
bone("neck",(0,0,1.60),(0,0,1.72),"chest",True)
bone("head",(0,0,1.72),(0,0,2.50),"neck",True)
for side, s in (("L",1),("R",-1)):
    bone("upper_arm."+side,(s*0.42,0,SH),(s*0.78,0,SH),"chest")
    bone("forearm."+side,(s*0.78,0,SH),(s*1.07,0,SH),"upper_arm."+side,True)
    bone("hand."+side,(s*1.07,0,SH),(s*1.24,0,SH),"forearm."+side,True)
    bone("thigh."+side,(s*0.21,0,0.90),(s*0.22,0,0.50),"pelvis")
    bone("shin."+side,(s*0.22,0,0.50),(s*0.22,0,0.15),"thigh."+side,True)
    bone("foot."+side,(s*0.22,0,0.15),(s*0.22,-0.24,0.06),"shin."+side,True)

bpy.ops.object.mode_set(mode='OBJECT')
bpy.context.view_layer.update()
rig.show_in_front = True
rig.data.display_type = 'OCTAHEDRAL'

# ---------- Head: big bald egg with heavy jowls ----------
uv("Boss_Head",(0,0,2.12),(0.54,0.49,0.54),YELLOW,"head",48,32)
uv("Boss_Jowls",(0,-0.06,1.88),(0.51,0.43,0.33),YELLOW,"head",48,24)
for s in (-1,1):
    uv("Boss_Ear_"+str(s),(s*0.53,0.05,2.02),(0.07,0.12,0.15),YELLOW,"head")
# Grey puffy hair: metaball clouds round the sides and back of the head, converted to one smooth mesh
mb = bpy.data.metaballs.new("Hair_Meta")
mb.resolution = 0.035
mb.render_resolution = 0.035
mb.threshold = 0.6
i = 0
for z, R, angles, r in ((2.04, 0.55, range(-125, 126, 13), 0.27), (2.22, 0.50, range(-105, 106, 15), 0.23), (1.88, 0.50, range(-95, 96, 16), 0.22), (2.12, 0.60, range(-80, 81, 20), 0.20)):
    for a in angles:
        t = math.radians(a)
        el = mb.elements.new()
        el.co = (R*math.sin(t), R*math.cos(t), z + 0.025*((i*5) % 3 - 1))
        el.radius = r * (1.0 + 0.10 * ((i * 7) % 3 - 1))
        i += 1
hair_mb = bpy.data.objects.new("Hair_Meta_Obj", mb)
bpy.context.scene.collection.objects.link(hair_mb)
bpy.ops.object.select_all(action='DESELECT')
hair_mb.select_set(True)
bpy.context.view_layer.objects.active = hair_mb
bpy.ops.object.convert(target='MESH')
hair = bpy.context.object
hair.name = "Hair_Puffs"
hair.data.materials.clear()
hair.data.materials.append(GREY)
smooth(hair)
attach(hair, "head")

# ---------- Face (front is -Y) ----------
for s in (-1,1):
    uv("EyeWhite_"+str(s),(s*0.20,-0.40,2.20),(0.17,0.11,0.19),EYE_WHITE,"head")
    uv("Pupil_"+str(s),(s*0.17,-0.50,2.17),(0.072,0.03,0.088),EYE_BLACK,"head")
    uv("Pupil_Shine_"+str(s),(s*0.15,-0.525,2.20),(0.022,0.008,0.022),EYE_WHITE,"head",12,8)
    # Thick angled angry eyebrows, inner end low
    cube("AngryBrow_"+str(s),(s*0.20,-0.475,2.40),(0.35,0.14,0.12),EYE_BLACK,0.055,"head",(0,-s*24,0))
for s in (-1,1):
    uv("Cheek_Blush_"+str(s),(s*0.31,-0.385,2.00),(0.10,0.03,0.065),BLUSH,"head",24,12)
uv("Boss_Nose",(0,-0.535,2.07),(0.115,0.10,0.10),SKIN_LIGHT,"head")
# Wide shouting mouth: dark inside, upper teeth, tongue
uv("Open_Mouth",(0,-0.40,1.85),(0.29,0.12,0.18),MOUTH,"head")
cube("Teeth_Upper",(0,-0.49,1.925),(0.36,0.06,0.07),TEETH,0.025,"head")
cube("Teeth_Lower",(0,-0.485,1.735),(0.28,0.05,0.045),TEETH,0.02,"head")
uv("Tongue",(0,-0.47,1.80),(0.15,0.07,0.06),TONGUE,"head")

# ---------- Torso: chubby belly in a short-sleeve shirt ----------
uv("Boss_Belly",(0,-0.03,1.24),(0.50,0.43,0.42),WHITE,"spine",48,24)
uv("Boss_Chest",(0,0,1.45),(0.53,0.38,0.25),WHITE,"chest",48,24)
uv("Boss_Neck",(0,0,1.62),(0.22,0.20,0.10),YELLOW,"neck")
for s in (-1,1):
    cube("Collar_"+str(s),(s*0.14,-0.40,1.58),(0.22,0.06,0.13),WHITE,0.025,"chest",(0,s*28,0))
uv("Tie_Knot",(0,-0.43,1.53),(0.08,0.05,0.07),RED,"chest")
cube("Red_Tie",(0,-0.455,1.29),(0.15,0.045,0.44),RED,0.03,"spine",(-6,0,0))
cube("Tie_Tip",(0,-0.445,1.07),(0.105,0.045,0.105),RED,0.02,"spine",(0,45,0))
# Pockets / seams hint
cube("Shirt_Pocket_L",(0.25,-0.335,1.42),(0.14,0.02,0.12),WHITE,0.015,"chest")

# ---------- Belt, trousers ----------
uv("Boss_Pelvis",(0,0,0.93),(0.46,0.40,0.24),BLACK,"pelvis",48,24)
belt = cyl_between("Black_Belt",(0,-0.01,0.91),(0,-0.01,1.03),0.475,BELT,None,48)
belt.scale = (1.0, 0.88, 1.0)
attach(belt, "pelvis")
cube("Silver_Buckle",(0,-0.43,0.97),(0.21,0.04,0.14),BUCKLE,0.02,"pelvis")
cube("Buckle_Hole",(0,-0.45,0.97),(0.12,0.03,0.07),BELT,0.01,"pelvis")

# ---------- Arms in T-pose: short sleeves, chunky yellow arms, fists with thumbs ----------
for s, side in ((1,"L"),(-1,"R")):
    uv("Shirt_Sleeve_"+side,(s*0.52,0,SH),(0.23,0.23,0.23),WHITE,"upper_arm."+side)
    cyl_between("Shirt_Cuff_"+side,(s*0.56,0,SH),(s*0.70,0,SH),0.195,WHITE,"upper_arm."+side,32,0.185)
    cyl_between("UpperArm_"+side,(s*0.66,0,SH),(s*0.80,0,SH),0.15,YELLOW,"upper_arm."+side)
    uv("Elbow_"+side,(s*0.80,0,SH),(0.15,0.15,0.15),YELLOW,"forearm."+side)
    cyl_between("Forearm_"+side,(s*0.80,0,SH),(s*1.06,0,SH),0.15,YELLOW,"forearm."+side,32,0.16)
    uv("Fist_"+side,(s*1.17,-0.01,SH),(0.19,0.18,0.18),YELLOW,"hand."+side)
    uv("Fist_Thumb_"+side,(s*1.11,-0.16,SH+0.05),(0.08,0.07,0.085),YELLOW,"hand."+side)

# ---------- Legs, trousers and glossy shoes ----------
for s, side in ((1,"L"),(-1,"R")):
    uv("Trouser_Thigh_"+side,(s*0.22,0,0.70),(0.22,0.24,0.28),BLACK,"thigh."+side)
    cyl_between("Trouser_Shin_"+side,(s*0.22,0,0.58),(s*0.22,0,0.16),0.175,BLACK,"shin."+side,32,0.165)
    uv("Shoe_"+side,(s*0.22,-0.12,0.11),(0.20,0.32,0.13),SHOE,"foot."+side)
    uv("Shoe_Sole_"+side,(s*0.22,-0.12,0.035),(0.19,0.31,0.035),BELT,"foot."+side)

# Organize objects
collection = bpy.data.collections.new("BOSS_CHARACTER")
bpy.context.scene.collection.children.link(collection)
for obj in list(bpy.context.scene.objects):
    if obj != rig and obj.type == 'MESH':
        for c in list(obj.users_collection): c.objects.unlink(obj)
        collection.objects.link(obj)
for c in list(rig.users_collection):
    c.objects.unlink(rig)
collection.objects.link(rig)

# Camera, floor and lighting for a preview render
floor_mat = mat("MAT_Studio_Floor",(0.018,0.045,0.09))
cube("Preview_Floor",(0,0,-0.12),(200,200,0.15),floor_mat,0)
bpy.ops.object.camera_add(location=(4.2,-7.8,3.0))
cam=bpy.context.object
cam.name="Preview_Camera"
target=Vector((0,0,1.30))
cam.rotation_euler=(target-Vector(cam.location)).to_track_quat('-Z','Y').to_euler()
cam.data.lens=55
bpy.context.scene.camera=cam
def area(name, loc, energy, size, color):
    bpy.ops.object.light_add(type='AREA', location=loc)
    l=bpy.context.object; l.name=name; l.data.energy=energy; l.data.shape='DISK'; l.data.size=size; l.data.color=color
    l.rotation_euler=(Vector((0,0,1.3))-Vector(loc)).to_track_quat('-Z','Y').to_euler()
area("Key_Light",(4,-4,6),650,4,(0.72,0.85,1.0))
area("Fill_Light",(-4,-2,3.5),450,4,(1.0,0.72,0.42))
area("Rim_Light",(0,3,5),800,3,(0.25,0.55,1.0))

scene=bpy.context.scene
engines=[e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
scene.render.engine='BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in engines else 'BLENDER_EEVEE'
scene.render.resolution_x=1200; scene.render.resolution_y=1200; scene.render.resolution_percentage=100
scene.world.color=(0.12,0.12,0.12)
scene.view_settings.view_transform='Standard'
scene.view_settings.look='Medium High Contrast' if 'Medium High Contrast' in [x.name for x in bpy.context.scene.view_settings.bl_rna.properties['look'].enum_items] else 'None'
# Select rig for convenient inspection
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True); bpy.context.view_layer.objects.active=rig

# Save .blend and export FBX
import sys
argv = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
base = os.path.join(os.path.expanduser("~"), "AnnoyingBossPunch_Boss")
if argv:
    os.makedirs(argv[0], exist_ok=True)
    base = os.path.join(argv[0], "AnnoyingBossPunch_Boss")
elif bpy.data.filepath:
    base = os.path.splitext(bpy.data.filepath)[0] + "_Boss"
if SAVE_BLEND:
    bpy.ops.wm.save_as_mainfile(filepath=base + ".blend")
if EXPORT_FBX:
    bpy.ops.object.select_all(action='DESELECT')
    export_objs=[o for o in bpy.context.scene.objects if o == rig or (o.type == 'MESH' and o.parent == rig)]
    for o in export_objs: o.select_set(True)
    bpy.context.view_layer.objects.active=rig
    bpy.ops.export_scene.fbx(filepath=base + ".fbx", use_selection=True,
        object_types={'ARMATURE','MESH'}, add_leaf_bones=False,
        bake_anim=False, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y')
print("Boss character generated. Check output folder for .blend and .fbx.")
