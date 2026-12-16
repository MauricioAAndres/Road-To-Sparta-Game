"""Step 2: the skin's painted shading. Bakes the body's position, normal, ambient occlusion and curvature into its
UV space, then paints per texel (numpy): soft shadow in the hollows, light on the rounds, and the muscle lines a
painter would draw (pectorals, sternum, abdominals, the V of the hips). The result is near white with warm shadows:
in the game it multiplies the skin colour, so every skin tone gets it.
    blender -b --python body_step2.py -- <outdir> [size]"""
import bpy, sys, os, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import body_build as bb

args = sys.argv[sys.argv.index("--") + 1:]
out = args[0]; size = int(args[1]) if len(args) > 1 else 1024
os.makedirs(out, exist_ok=True)
bb.clear()
h, rig = bb.make_body()

sc = bpy.context.scene
sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"
sc.render.bake.margin = 6

def new_img(name, flt=True):
    return bpy.data.images.new(name, size, size, alpha=False, float_buffer=flt)

mat = bpy.data.materials.new("bake"); mat.use_nodes = True
h.data.materials.clear(); h.data.materials.append(mat)
for p in h.data.polygons: p.material_index = 0
nt = mat.node_tree; N = nt.nodes; L = nt.links
for n in list(N): N.remove(n)
outn = N.new("ShaderNodeOutputMaterial"); em = N.new("ShaderNodeEmission"); L.new(em.outputs[0], outn.inputs[0])
tex = N.new("ShaderNodeTexImage"); N.active = tex
tc = N.new("ShaderNodeTexCoord"); geo = N.new("ShaderNodeNewGeometry"); ao = N.new("ShaderNodeAmbientOcclusion")
ao.inputs["Distance"].default_value = 0.12; ao.samples = 16
comb = N.new("ShaderNodeCombineXYZ")
L.new(ao.outputs["AO"], comb.inputs[0]); L.new(geo.outputs["Pointiness"], comb.inputs[1])

def bake(name, socket, samples):
    img = new_img(name); tex.image = img
    for l in list(em.inputs[0].links): L.remove(l)
    L.new(socket, em.inputs[0])
    sc.cycles.samples = samples
    bpy.context.view_layer.objects.active = h
    for o in bpy.data.objects: o.select_set(o == h)
    bpy.ops.object.bake(type="EMIT")
    a = np.empty(size * size * 4, dtype=np.float32); img.pixels.foreach_get(a)
    return a.reshape(size, size, 4)[:, :, :3]

pos = bake("pos", tc.outputs["Object"], 1)
nor = bake("nor", tc.outputs["Normal"], 1)
aoc = bake("aoc", comb.outputs[0], 32)
cover = (np.abs(pos).sum(axis=2) > 1e-6)          # texels the body covers
print("BAKED", int(cover.sum()), "texels")

x, y, z = pos[..., 0], pos[..., 1], pos[..., 2]
ax = np.abs(x)
front = np.clip((-nor[..., 1] - 0.25) / 0.45, 0, 1)      # facing forward (-y)

def line(dist, w):                       # a soft groove: 1 on the line, 0 a few widths off it
    return np.exp(-(dist / w) ** 2)

def seg(px, pz, a, b):                   # distance in (|x|, z) to the segment a-b
    ab = np.subtract(b, a); t = np.clip(((px - a[0]) * ab[0] + (pz - a[1]) * ab[1]) / (ab @ ab), 0, 1)
    return np.hypot(px - (a[0] + ab[0] * t), pz - (a[1] + ab[1] * t))

# landmarks (metres, from the rig of this shape: pelvis 0.92, spine_03 1.14, clavicles 1.41)
PEC_LOW, PEC_W, ABS_TOP, NAVEL = 1.235, 0.165, 1.225, 1.035
d = np.zeros_like(x)
band = lambda lo, hi, f=0.012: np.clip((z - lo) / f, 0, 1) * np.clip((hi - z) / f, 0, 1)
# the pectorals' lower edge, rising to the armpit; the groove between them
t = np.clip((ax - 0.015) / (PEC_W - 0.015), 0, 1)
d = np.maximum(d, line(z - (PEC_LOW + 0.07 * t ** 2), 0.02) * (ax < PEC_W + 0.02) * 1.0)
d = np.maximum(d, line(ax, 0.016) * band(PEC_LOW - 0.01, 1.37) * 0.55)
# abdominals: the middle line, three rows across, the outer edges
d = np.maximum(d, line(ax, 0.012) * band(NAVEL - 0.02, ABS_TOP) * 0.7)
for zr in (1.098, 1.152, 1.198):
    d = np.maximum(d, line(z - zr - 0.006 * (ax / 0.07), 0.011) * np.clip((0.085 - ax) / 0.02, 0, 1) * 0.6)
d = np.maximum(d, line(ax - (0.08 - 0.012 * np.clip((ABS_TOP - z) / 0.2, 0, 1)), 0.014) * band(0.99, ABS_TOP) * 0.45)
# the V from the hips down to the groin
d = np.maximum(d, line(seg(ax, z, (0.10, 1.01), (0.035, 0.90)), 0.014) * 0.45)
d *= front * cover
# light on the muscles' rounds: the pectorals, the abdominal pads, the deltoids' fronts
hi = np.exp(-(((ax - 0.085) / 0.07) ** 2 + ((z - 1.30) / 0.05) ** 2)) * 0.9
for zr in (1.07, 1.125, 1.175, 1.215):
    hi = np.maximum(hi, np.exp(-(((ax - 0.038) / 0.03) ** 2 + ((z - zr) / 0.02) ** 2)) * 0.6)
hi *= front * cover

aoF = aoc[..., 0]; pt = aoc[..., 1]
v = np.interp(aoF, [0, 1], [0.62, 1.0])
v *= 1 + np.clip((pt - 0.5) * 4, -0.15, 0.1)         # hollows darker, rounds lighter
v *= (1 - 0.3 * d) * (1 + 0.07 * hi)                                      # the painted lines
# the throat: the high-res head's jaw shades it here, but the game cuts this head off and puts its own on
throat = np.clip((z - 1.47) / 0.04, 0, 1)
v = v + (np.maximum(v, 0.93) - v) * throat
k = np.clip((v - 0.45) / 0.55, 0, 1)[..., None]
shadow, light = np.array([0.66, 0.44, 0.38]), np.array([1.0, 0.98, 0.95])
col = shadow + (light - shadow) * k
col[~cover] = light

def save(name, rgb):
    img = bpy.data.images.new(name, size, size, alpha=False)
    a = np.ones((size, size, 4), dtype=np.float32); a[..., :3] = rgb
    img.pixels.foreach_set(a.ravel()); img.filepath_raw = os.path.join(out, name + ".png"); img.file_format = "PNG"; img.save()
    return img
shade = save("body_skin_shade", col)
tint = np.array([0.86, 0.6, 0.45])
prev = save("body_skin_preview", col * tint)

# ---- preview: the low-poly with the tinted texture, front / three-quarter / back
low = bb.make_low(h)
h.hide_render = True
pm = bpy.data.materials.new("prev"); pm.use_nodes = True
pt_ = pm.node_tree.nodes.new("ShaderNodeTexImage"); pt_.image = prev
pm.node_tree.links.new(pt_.outputs[0], pm.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
low.data.materials.clear(); low.data.materials.append(pm)
print("LOW faces", len(low.data.polygons))
sc.render.engine = "BLENDER_WORKBENCH"
sc.display.shading.light = "STUDIO"; sc.display.shading.color_type = "TEXTURE"
sc.render.resolution_x, sc.render.resolution_y = 800, 1100
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
hg = low.dimensions.z; cam.data.type = "ORTHO"; cam.data.ortho_scale = hg * 1.1
for name, yaw, zc, sc_ in (("front", 0, 0.5, 1.1), ("tq", 35, 0.5, 1.1), ("back", 180, 0.5, 1.1), ("torso", 0, 0.72, 0.45)):
    a = math.radians(yaw); cam.data.ortho_scale = hg * sc_
    cam.location = (10 * math.sin(a), -10 * math.cos(a), hg * zc); cam.rotation_euler = (math.radians(90), 0, a)
    sc.render.filepath = os.path.join(out, f"step2_{name}.png"); bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, "body_step2.blend"))
