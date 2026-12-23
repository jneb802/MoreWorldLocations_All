"""Turn the dwarf blacksmith FBX into a Unity Humanoid-ready model.

Run: Blender -b -P rest_pose_export.py -- <source fbx> <output fbx> <preview dir>

- Parents the hammer (Kolca_low.001) to the right-hand bone Wrist_r, keeping
  the place it has in the source pose, where the hand grips it.
- Clears the pose so the skeleton is back in the T-pose bind pose that the
  mesh is skinned in. Unity's Humanoid Avatar needs that T-pose.
- Writes the FBX and front/side previews of the rest pose.
"""
import bpy, sys, os, math, mathutils

argv = sys.argv[sys.argv.index("--") + 1:]
src, out_fbx, preview_dir = argv[0], argv[1], argv[2]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)

arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
body = next(o for o in bpy.data.objects if o.type == 'MESH' and o.name.startswith("Haldor"))
hammer = next(o for o in bpy.data.objects if o.type == 'MESH' and o.name.startswith("Kolca"))

posed = {pb.name: pb.matrix_basis.copy() for pb in arm.pose.bones}
moved = [n for n, m in posed.items() if not m == mathutils.Matrix.Identity(4)]
print("POSED_BONES", len(moved), moved)

# Parent the hammer to the hand bone while the hand is gripping it.
bpy.context.view_layer.update()
hammer_world = hammer.matrix_world.copy()
hammer.parent = arm
hammer.parent_type = 'BONE'
hammer.parent_bone = "Wrist_r"
bpy.context.view_layer.update()
hammer.matrix_world = hammer_world
bpy.context.view_layer.update()

# Back to the bind (rest) pose. The hammer follows the hand.
for pb in arm.pose.bones:
    pb.matrix_basis = mathutils.Matrix.Identity(4)
bpy.context.view_layer.update()

arm.name = "Armature"
body.name = "Blacksmith"
hammer.name = "Hammer"

os.makedirs(os.path.dirname(out_fbx), exist_ok=True)
bpy.ops.export_scene.fbx(
    filepath=out_fbx, use_selection=False, object_types={'ARMATURE', 'MESH'},
    apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
    add_leaf_bones=False, bake_anim=False, use_armature_deform_only=False,
    primary_bone_axis='Y', secondary_bone_axis='X', mesh_smooth_type='FACE')

# Previews of the rest pose.
os.makedirs(preview_dir, exist_ok=True)
sc = bpy.context.scene
sc.render.engine = 'BLENDER_WORKBENCH'
sc.display.shading.color_type = 'OBJECT'
body.color = (0.2, 0.6, 0.6, 1); hammer.color = (0.9, 0.5, 0.1, 1)
sc.render.resolution_x = 700; sc.render.resolution_y = 700
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'
pts = [o.matrix_world @ mathutils.Vector(c) for o in (body, hammer) for c in o.bound_box]
mn = mathutils.Vector([min(p[i] for p in pts) for i in range(3)])
mx = mathutils.Vector([max(p[i] for p in pts) for i in range(3)])
c = (mn + mx) / 2
cam.data.ortho_scale = max(mx - mn) * 1.15
for ang in (0, 90, 180, 270):
    a = math.radians(ang); r = 10
    cam.location = (c.x + r * math.sin(a), c.y - r * math.cos(a), c.z)
    cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(preview_dir, f"rest{ang}.png")
    bpy.ops.render.render(write_still=True)
print("HAMMER_PARENT", hammer.parent.name, hammer.parent_bone, "local", tuple(round(v, 4) for v in hammer.matrix_parent_inverse.translation))
print("BOUNDS", tuple(round(v, 3) for v in mn), tuple(round(v, 3) for v in mx))
