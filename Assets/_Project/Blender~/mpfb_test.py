# Test: an MPFB human (male, lean, muscular) in T-pose, rendered from the front. Run:
#   blender -b --factory-startup? (no: the MPFB extension must load) -> blender -b --python mpfb_test.py -- <out.png>
import bpy, sys, importlib, math

def dyn(pkg, key):
    for m in list(sys.modules):
        if m.endswith(pkg):
            return getattr(importlib.import_module(m), key)
    raise ValueError(pkg)

HumanService = dyn("mpfb.services.humanservice", "HumanService")
TargetService = dyn("mpfb.services.targetservice", "TargetService")
Props = dyn("mpfb.entities.objectproperties", "HumanObjectProperties")

out = sys.argv[sys.argv.index("--") + 1]
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)

h = HumanService.create_human()
for k, v in {"gender": 1.0, "age": 0.5, "muscle": 0.85, "weight": 0.35, "height": 0.6, "proportions": 0.8}.items():
    Props.set_value(k, v, entity_reference=h)
TargetService.reapply_macro_details(h)
me = h.data
print("HUMAN", h.name, "verts", len(me.vertices), "faces", len(me.polygons), "dims", tuple(round(d, 3) for d in h.dimensions))
print("PROPS", {k: Props.get_value(k, entity_reference=h) for k in ["gender", "muscle", "weight", "height"]})

sc = bpy.context.scene
sc.render.engine = "BLENDER_WORKBENCH"
sc.display.shading.light = "STUDIO"; sc.display.shading.color_type = "SINGLE"
sc.display.shading.single_color = (0.8, 0.55, 0.42)
sc.render.resolution_x, sc.render.resolution_y = 900, 1100
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
sc.collection.objects.link(cam); sc.camera = cam
hgt = h.dimensions.z
cam.data.type = "ORTHO"; cam.data.ortho_scale = hgt * 1.15
cam.location = (0, -10, hgt * 0.5); cam.rotation_euler = (math.radians(90), 0, 0)
sc.render.filepath = out
bpy.ops.render.render(write_still=True)
