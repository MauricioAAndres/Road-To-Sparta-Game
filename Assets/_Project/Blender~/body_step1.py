# Step 1 of the new body: an MPFB man shaped like the reference (lean, muscular, a V from the shoulders),
# in T-pose (game_engine rig), decimated to a game budget, rendered front and three-quarter.
#   blender -b --python body_step1.py -- <outdir> [faces]
import bpy, sys, os, json, importlib, math

def dyn(pkg, key):
    for m in list(sys.modules):
        if m.endswith(pkg):
            return getattr(importlib.import_module(m), key)
    raise ValueError(pkg)

HumanService = dyn("mpfb.services.humanservice", "HumanService")
TargetService = dyn("mpfb.services.targetservice", "TargetService")
RigService = dyn("mpfb.services.rigservice", "RigService")
LocationService = dyn("mpfb.services.locationservice", "LocationService")
Props = dyn("mpfb.entities.objectproperties", "HumanObjectProperties")

args = sys.argv[sys.argv.index("--") + 1:]
out = args[0]; faces = int(args[1]) if len(args) > 1 else 6000
os.makedirs(out, exist_ok=True)
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)

# ---- shape
TPOSE = False   # the game binds it arms down (its own rest); a T-pose stretched a web under the arms
MACRO = {"gender": 1.0, "age": 0.5, "muscle": 1.0, "weight": 0.62, "height": 0.5, "proportions": 0.5}
TARGETS = {
    "torso/torso-vshape-incr": 0.5,
    "torso/measure-shoulder-dist-incr": 0.5,
    "torso/torso-muscle-pectoral-incr": 0.5,
    "torso/measure-waist-circ-decr": 0.5,
    "legs/l-upperleg-muscle-incr": 0.3, "legs/r-upperleg-muscle-incr": 0.3,
    "stomach/stomach-pregnant-decr": 0.5,
    "arms/l-upperarm-muscle-incr": 0.5, "arms/r-upperarm-muscle-incr": 0.5,
    "arms/l-upperarm-shoulder-muscle-incr": 0.6, "arms/r-upperarm-shoulder-muscle-incr": 0.6,
    "arms/l-lowerarm-muscle-incr": 0.4, "arms/r-lowerarm-muscle-incr": 0.4,
    "neck/measure-neck-circ-incr": 0.3,
}
h = HumanService.create_human()
for k, v in MACRO.items(): Props.set_value(k, v, entity_reference=h)
TargetService.reapply_macro_details(h)
root = LocationService.get_mpfb_data("targets")
for t, w in TARGETS.items():
    TargetService.load_target(h, os.path.join(root, t + ".target.gz"), weight=w)

# ---- rig and T-pose
rig = HumanService.add_builtin_rig(h, "game_engine")
with open(os.path.join(LocationService.get_mpfb_data("poses"), "game_engine_fk", "t-pose.json")) as f:
    pose = json.load(f)
bpy.context.view_layer.objects.active = rig
rig.select_set(True)
bpy.ops.object.mode_set(mode="POSE")
if TPOSE: RigService.set_pose_from_dict(rig, pose)
bpy.ops.object.mode_set(mode="OBJECT")
print("RIG", rig.name, "bones", len(rig.data.bones), [b.name for b in rig.data.bones][:60])

# ---- decimate (look only for now; the export step will make the real low-poly)
dec = h.modifiers.new("decimate", "DECIMATE")
dec.ratio = min(1.0, faces / len(h.data.polygons))
dg = bpy.context.evaluated_depsgraph_get()
print("BODY", "faces", len(h.data.polygons), "->", len(h.evaluated_get(dg).data.polygons), "dims", tuple(round(d, 3) for d in h.dimensions))

# ---- render
sc = bpy.context.scene
sc.render.engine = "BLENDER_WORKBENCH"
sc.display.shading.light = "STUDIO"; sc.display.shading.color_type = "SINGLE"
sc.display.shading.single_color = (0.82, 0.56, 0.42)
sc.display.shading.show_cavity = True
sc.render.resolution_x, sc.render.resolution_y = 1100, 1100
sc.render.film_transparent = False
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
hgt = h.dimensions.z
cam.data.type = "ORTHO"; cam.data.ortho_scale = hgt * 1.12
for name, yaw in (("front", 0), ("tq", 35), ("side", 90)):
    a = math.radians(yaw)
    cam.location = (10 * math.sin(a), -10 * math.cos(a), hgt * 0.5)
    cam.rotation_euler = (math.radians(90), 0, a)
    sc.render.filepath = os.path.join(out, f"step1_{name}.png")
    bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, "step1.blend"))
