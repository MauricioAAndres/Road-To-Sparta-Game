"""The new body, built with MPFB (CC0 assets). Everything that shapes it is here, as numbers: change one, run again.
Used by the step scripts (blender -b --python <step>.py -- ...)."""
import bpy, sys, os, json, importlib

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

# ---- the shape (step 1, approved)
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
    "neck/measure-neck-circ-incr": 0.4,
    # the head: a little squarer, the jaw a little broader (the base one is narrow, its jaw pointed); the player's
    # own from here with the head editor's sliders (body_step3_export.py, MORPHS)
    # (the base face, after the reference picture: short and broad, a low heavy brow over the eyes, strong cheekbones,
    # a square jaw, a long straight nose, a small mouth, eyes open)
    "head/head-square": 0.5, "chin/chin-width-incr": 0.5, "chin/chin-prominent-incr": 0.2,
    "head/head-scale-vert-decr": 0.4, "head/head-scale-horiz-incr": 0.2,
    "eyebrows/eyebrows-trans-down": 0.5, "eyebrows/eyebrows-trans-forward": 0.6,
    "cheek/l-cheek-bones-incr": 0.4, "cheek/r-cheek-bones-incr": 0.4,
    "eyes/l-eye-height2-decr": 0.35, "eyes/r-eye-height2-decr": 0.35,   # (the upper lid low over the iris, as in the reference: wide open they stared)
    "eyes/l-eye-scale-decr": 0.4, "eyes/r-eye-scale-decr": 0.4,   # (smaller: they read big and staring)
    "nose/nose-scale-vert-incr": 0.3, "nose/nose-hump-decr": 0.3, "nose/nose-point-width-decr": 0.3, "nose/nose-nostrils-width-decr": 0.2,
    "mouth/mouth-scale-horiz-decr": 0.2,
}
LOW_FACES = 6000

def clear():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)

def make_body(rig_name="game_engine"):
    """The high-res body (shape keys live, editable) and its rig, arms down."""
    h = HumanService.create_human()
    for k, v in MACRO.items(): Props.set_value(k, v, entity_reference=h)
    TargetService.reapply_macro_details(h)
    root = LocationService.get_mpfb_data("targets")
    for t, w in TARGETS.items():
        TargetService.load_target(h, os.path.join(root, t + ".target.gz"), weight=w)
    rig = HumanService.add_builtin_rig(h, rig_name)
    h.name = "Body_High"
    return h, rig

def bone_head(rig, name):
    return rig.matrix_world @ rig.data.bones[name].head_local

def make_low(h, faces=LOW_FACES):
    """A low-poly copy: shape keys and modifiers baked in, decimated (its UVs kept, so the high one's textures fit)."""
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(h.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
    low = bpy.data.objects.new("Body_Low", me)
    bpy.context.scene.collection.objects.link(low)
    low.matrix_world = h.matrix_world
    # drop the hidden helper geometry (MPFB masks it with a modifier; new_from_object applied it)
    d = low.modifiers.new("decimate", "DECIMATE"); d.ratio = min(1.0, faces / max(1, len(me.polygons)))
    bpy.context.view_layer.objects.active = low
    bpy.ops.object.modifier_apply(modifier=d.name)
    bpy.ops.object.shade_smooth()
    return low
