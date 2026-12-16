"""The player's own model (a sculpted, painted mesh made elsewhere: incoming/jugador.glb) for the game, in the same
JSON the MPFB body uses (body_step3_export.py): decimated, given the 30 SOMA joints (placed from the MPFB body's,
scaled to this one's proportions and its arms out in a T), skinned to them with Blender's automatic weights, its
painted colour map shrunk for the PS2 look. It comes with its own hair, beard, eyes and sandals.
    blender -b --python hero_export.py -- <in.glb> <out.json> <out_albedo.png> [tris]"""
import bpy, sys, os, json, math
import numpy as np
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
src, out, out_png = args[0], args[1], args[2]
TRIS = int(args[3]) if len(args) > 3 else 16000

for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.import_scene.gltf(filepath=src)
mesh = [o for o in bpy.data.objects if o.type == 'MESH'][0]
bpy.context.view_layer.objects.active = mesh
for o in bpy.data.objects: o.select_set(o == mesh)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
co = np.array([v.co[:] for v in mesh.data.vertices])
cx = (co[:, 0].max() + co[:, 0].min()) / 2
mesh.data.transform(__import__("mathutils").Matrix.Translation((-cx, 0, -co[:, 2].min())))
mesh.data.update()

# ---- welded first: the file has its points doubled along every cut of its painted map (hundreds), and thinned out
# like that each piece shrank from the next and left cracks
n0 = len(mesh.data.vertices)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.remove_doubles(threshold=0.00002); bpy.ops.object.mode_set(mode='OBJECT')
import bmesh
_bm = bmesh.new(); _bm.from_mesh(mesh.data)
print("WELDED", n0, "->", len(mesh.data.vertices), "open edges", sum(1 for e in _bm.edges if len(e.link_faces) == 1)); _bm.free()

# ---- its skin smoothed: the creases under the chest, down its middle and along the collarbones were cut as sharp steps,
# and thinned out they came out as saws. Only the skin (told by its colour), away from what it wears, the hands, the
# feet and the head; smoothed there and back (Taubin), so it does not shrink
def skin_smooth(o, times=160):
    m = o.data; n = len(m.vertices)
    c = np.empty(n * 3); m.vertices.foreach_get("co", c); c = c.reshape(-1, 3)
    e = np.empty(len(m.edges) * 2, int); m.edges.foreach_get("vertices", e); e = e.reshape(-1, 2)
    img = [q for q in bpy.data.images if q.size[0] > 8]; img = sorted(img, key=lambda q: -q.size[0])
    for mt in m.materials:
        for nd in mt.node_tree.nodes:
            if nd.type == 'BSDF_PRINCIPLED' and nd.inputs["Base Color"].links: src_n = nd.inputs["Base Color"].links[0].from_node; img = [src_n.image] if src_n.type == 'TEX_IMAGE' else img
    w, h = img[0].size; px_ = np.empty(w * h * 4, np.float32); img[0].pixels.foreach_get(px_); px_ = px_.reshape(h, w, 4)
    uv_ = np.empty(len(m.loops) * 2); m.uv_layers.active.data.foreach_get("uv", uv_); uv_ = uv_.reshape(-1, 2)
    lv = np.empty(len(m.loops), int); m.loops.foreach_get("vertex_index", lv)
    cl = px_[np.clip((uv_[:, 1] % 1 * h).astype(int), 0, h - 1), np.clip((uv_[:, 0] % 1 * w).astype(int), 0, w - 1), :3]
    skin = (cl[:, 0] > 0.42) & (cl[:, 1] > 0.3 * cl[:, 0]) & (cl[:, 1] < 0.9 * cl[:, 0])
    share = np.zeros(n); np.add.at(share, lv, skin); cnt = np.zeros(n); np.add.at(cnt, lv, 1); k = share / np.maximum(cnt, 1)
    d = np.zeros(n); np.add.at(d, e.ravel(), 1); d = np.maximum(d, 1)
    def mean(x):
        s = np.zeros_like(x); np.add.at(s, e[:, 0], x[e[:, 1]]); np.add.at(s, e[:, 1], x[e[:, 0]]); return s / (d[:, None] if x.ndim > 1 else d)
    for _ in range(4): k = mean(k)                      # (specks of shade in the skin filled in)
    k = ((k > 0.45) | ((np.abs(c[:, 0]) < 0.21) & (c[:, 2] > 0.68) & (c[:, 2] < 0.90))).astype(float)   # (the trunk and the upper arms: bare all over)
    for _ in range(6): k = np.minimum(k, mean(k))       # (and fading out toward what it wears)
    sm = lambda a, b, x: (lambda q: q * q * (3 - 2 * q))(np.clip((x - a) / (b - a), 0, 1))
    top = c[:, 2].max()
    k *= (1 - sm(top - 0.185, top - 0.165, c[:, 2])) * sm(0.10, 0.14, c[:, 2]) * (1 - sm(c[:, 0].max() - 0.10, c[:, 0].max() - 0.08, np.abs(c[:, 0])))
    k *= 1 - sm(0.895, 0.925, c[:, 2]) * (np.abs(c[:, 0]) < 0.07) * (c[:, 1] < 0.03)          # (not the throat: the chin is measured from it)
    k[(c[:, 2] > 0.57) & (c[:, 2] < 0.66) & (np.abs(c[:, 0]) < 0.2)] *= 0.3
    print("SKIN", int((k > 0.5).sum()), "of", n, "points smoothed"); c0 = c.copy()
    for _ in range(times):
        c = c + (mean(c) - c) * (0.6 * k)[:, None]
        c = c + (mean(c) - c) * (-0.62 * k)[:, None]
    print("SKIN moved most", round(float(np.linalg.norm(c - c0, axis=1).max()), 4))
    m.vertices.foreach_set("co", c.ravel()); m.update()
asmade = np.array([v.co[:] for v in mesh.data.vertices])   # (the chin is measured on it as it came)
skin_smooth(mesh)

# ---- fewer triangles (the colours are in the painted map, the shape can be coarse); the full one kept to bake from
hi = mesh.copy(); hi.data = mesh.data.copy(); bpy.context.scene.collection.objects.link(hi); hi.name = "hi"
tri0 = sum(len(p.vertices) - 2 for p in mesh.data.polygons)
# the head (from the neck up) apart and finer: it is what is seen close up
HEAD_TRIS = TRIS * 3 // 8
neckZ = float(np.array([v.co[:] for v in mesh.data.vertices])[:, 2].max()) - 0.19
bpy.context.view_layer.objects.active = mesh
for o in bpy.data.objects: o.select_set(o == mesh)
# (both in the one mesh, so they stay joined at the neck)
for head, n in ((False, TRIS - HEAD_TRIS), (True, HEAD_TRIS)):
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_mode(type='FACE'); bpy.ops.mesh.select_all(action='DESELECT'); bpy.ops.object.mode_set(mode='OBJECT')
    vs = mesh.data.vertices; t0 = 0
    for p in mesh.data.polygons:
        p.select = (min(vs[i].co.z for i in p.vertices) > neckZ) == head
        if p.select: t0 += len(p.vertices) - 2
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.decimate(ratio=min(1.0, n / t0)); bpy.ops.object.mode_set(mode='OBJECT')
    print("PART head" if head else "PART body", t0, "->", sum(len(p.vertices) - 2 for p in mesh.data.polygons if (min(mesh.data.vertices[i].co.z for i in p.vertices) > neckZ) == head))
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.quads_convert_to_tris(); bpy.ops.object.mode_set(mode='OBJECT')
me = mesh.data
print("DECIMATED", tri0, "->", sum(len(p.vertices) - 2 for p in me.polygons))

# ---- its colours baked from the full one onto a new, simple layout (the painted map is hundreds of small pieces;
# on the coarse mesh their edges took the colours round them, in spots)
old_uv = me.uv_layers.active.name
new_uv = me.uv_layers.new(name="bake"); me.uv_layers.active = new_uv
bpy.context.view_layer.objects.active = mesh
for o in bpy.data.objects: o.select_set(o == mesh)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.004)
bpy.ops.uv.pack_islands(margin=0.004)
bpy.ops.object.mode_set(mode='OBJECT')
SIZE = 2048
bake = bpy.data.images.new("hero_albedo", SIZE, SIZE, alpha=False)
mat = bpy.data.materials.new("bake"); mat.use_nodes = True
tex = mat.node_tree.nodes.new("ShaderNodeTexImage"); tex.image = bake; mat.node_tree.nodes.active = tex
me.materials.clear(); me.materials.append(mat)
sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = 4; sc.cycles.device = 'CPU'
sc.render.bake.use_pass_direct = False; sc.render.bake.use_pass_indirect = False; sc.render.bake.use_pass_color = True
sc.render.bake.use_selected_to_active = True; sc.render.bake.cage_extrusion = 0.006; sc.render.bake.max_ray_distance = 0.014   # (close: from further out the thighs behind the loincloth took its red)
sc.render.bake.margin = 6
for o in bpy.data.objects: o.select_set(o in (mesh, hi))
bpy.context.view_layer.objects.active = mesh
bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'})
me.uv_layers.remove(me.uv_layers[old_uv]); me.uv_layers.active = me.uv_layers["bake"]
bake.filepath_raw = out_png; bake.file_format = 'PNG'; bake.save()
print("BAKED", out_png)
bpy.data.objects.remove(hi, do_unlink=True)

# ---- the joints (Unity axes: x = -bx, y = bz, z = -by), from the MPFB body's scaled to this one: its skull top at
# 1.11 (the hair over it), its arms straight out, shorter, the hand's tip where the mesh's is
U = lambda v: [-v[0], v[2], -v[1]]
B = lambda u: Vector((-u[0], -u[2], u[1]))
co = np.array([v.co[:] for v in me.vertices])
TOP = float(co[:, 2].max())
SKULL = TOP - 0.014
K = SKULL / 1.714
T = {"Hips": (0, .922, .003), "Spine1": (0, 1.009, -.028), "Spine2": (0, 1.079, -.019), "Chest": (0, 1.139, -.027),
     "Neck1": (0, 1.482, .011), "Head": (0, 1.583, .047), "HeadTop": (0, 1.725, .040), "Shoulder": (.023, 1.407, .023)}
J = {k: [v[0] * K, v[1] * K, v[2] * K] for k, v in T.items()}
# the head from its own chin (the beard's lowest point in front, where the face stands out of the neck) to the
# skull's top, its joints where the MPFB head has them along that height (this one's head is larger for its body)
front = []
for z in np.arange(SKULL - 0.26, SKULL, 0.005):
    s = asmade[(np.abs(asmade[:, 2] - z) < 0.003) & (np.abs(asmade[:, 0]) < 0.012)]
    if len(s): front.append((z, float(s[:, 1].min())))
neckFront = max(f for z, f in front if SKULL - 0.2 < z < SKULL - 0.13)
CHIN = min(z for z, f in front if z > SKULL - 0.2 and f < neckFront - 0.015 and
           all(g < neckFront - 0.01 for zz, g in front if z <= zz <= z + 0.03))
hh = SKULL - CHIN
for k, frac, z in (("Neck1", -0.105, .011), ("Head", 0.377, .047), ("HeadTop", 1.0, .040)):
    J[k] = [0.0, CHIN + frac * hh, z * K]
J["Neck2"] = [(a + b) / 2 for a, b in zip(J["Neck1"], J["Head"])]
print("CHIN", round(CHIN, 4), "head", round(hh, 4), "neck front", round(neckFront, 3))
def mean_c(sel): return sel.mean(0) if len(sel) else None
# the arm's axis: middle of the slices through it
armZ = []
for x in np.linspace(0.2, 0.35, 6):
    s = co[(np.abs(co[:, 0] - x) < 0.006) & (co[:, 2] > 0.6)]
    if len(s): armZ.append(((s[:, 2].max() + s[:, 2].min()) / 2, (s[:, 1].max() + s[:, 1].min()) / 2))
az = float(np.mean([a for a, _ in armZ])); ay = float(np.mean([b for _, b in armZ]))
tip = float(co[:, 0].max())
armX = 0.212 * K
L = [0.252, 0.267, 0.2]; f = (tip - armX) / sum(L)
xs = [armX, armX + L[0] * f, armX + (L[0] + L[1]) * f, tip]
# the legs: straight down, each slice's middle
def leg_mid(z):
    s = co[(np.abs(co[:, 2] - z) < 0.006) & (co[:, 0] < -0.02)]
    return float((s[:, 0].max() + s[:, 0].min()) / 2), float((s[:, 1].max() + s[:, 1].min()) / 2)
kneeZ, ankleZ = 0.503 * K, 0.071 * K
kx, ky = leg_mid(kneeZ); fx, fy = leg_mid(ankleZ + 0.01)
toeY = float(co[(co[:, 2] < 0.05) & (co[:, 0] < -0.02)][:, 1].min())
for side, sg in (("Left", 1), ("Right", -1)):   # (Blender +x is the body's left)
    J[side + "Shoulder"] = [-sg * J["Shoulder"][0], J["Shoulder"][1], J["Shoulder"][2]]
    names = ["Arm", "ForeArm", "Hand", "HandMiddleEnd"]
    for n, x in zip(names, xs): J[side + n] = U((sg * x, ay, az))
    J[side + "Leg"] = U((sg * abs(kx) * 0.9, -0.003 * K, 0.917 * K))
    J[side + "Shin"] = U((sg * abs(kx), ky, kneeZ))
    J[side + "Foot"] = U((sg * abs(fx), fy, ankleZ))
    J[side + "ToeBase"] = U((sg * abs(fx), fy + (toeY - fy) * 0.62, 0.008))
    J[side + "ToeEnd"] = U((sg * abs(fx), toeY, 0.012))
del J["Shoulder"]
J["Hips"][1] = 0.922 * K
for k in J: J[k] = [round(float(x), 5) for x in J[k]]
print("ARM axis z", round(az, 3), "y", round(ay, 3), "tip", round(tip, 3), "knee x", round(kx, 3))

# ---- the skeleton, and the weights from it
SOMA = ["Hips", "Spine1", "Spine2", "Chest", "Neck1", "Neck2", "Head", "Jaw", "LeftEye", "RightEye",
        "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand", "LeftHandThumbEnd", "LeftHandMiddleEnd",
        "RightShoulder", "RightArm", "RightForeArm", "RightHand", "RightHandThumbEnd", "RightHandMiddleEnd",
        "LeftLeg", "LeftShin", "LeftFoot", "LeftToeBase", "RightLeg", "RightShin", "RightFoot", "RightToeBase"]
CHAIN = [("Hips", "Spine1", None), ("Spine1", "Spine2", "Hips"), ("Spine2", "Chest", "Spine1"), ("Chest", "Neck1", "Spine2"),
         ("Neck1", "Head", "Chest"), ("Head", "HeadTop", "Neck1")]
for s in ("Left", "Right"):
    CHAIN += [(s + "Shoulder", s + "Arm", "Chest"), (s + "Arm", s + "ForeArm", s + "Shoulder"), (s + "ForeArm", s + "Hand", s + "Arm"),
              (s + "Hand", s + "HandMiddleEnd", s + "ForeArm"), (s + "Leg", s + "Shin", "Hips"), (s + "Shin", s + "Foot", s + "Leg"),
              (s + "Foot", s + "ToeBase", s + "Shin"), (s + "ToeBase", s + "ToeEnd", s + "Foot")]
arm = bpy.data.armatures.new("rig"); rig = bpy.data.objects.new("rig", arm); bpy.context.scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT')
for name, to, parent in CHAIN:
    eb = arm.edit_bones.new(name); eb.head = B(J[name]); eb.tail = B(J[to])
    if parent: eb.parent = arm.edit_bones[parent]
bpy.ops.object.mode_set(mode='OBJECT')
# (the mesh is many loose, crossing pieces, where Blender's heat finds no solution: the weights are worked out
# on a closed copy of it, remeshed from voxels, and carried over from the nearest point of that)
proxy = mesh.copy(); proxy.data = mesh.data.copy(); bpy.context.scene.collection.objects.link(proxy)
bpy.context.view_layer.objects.active = proxy
for o in bpy.data.objects: o.select_set(o == proxy)
rm = proxy.modifiers.new("rm", "REMESH"); rm.mode = 'VOXEL'; rm.voxel_size = 0.006
bpy.ops.object.modifier_apply(modifier=rm.name)
dp = proxy.modifiers.new("dec", "DECIMATE"); dp.ratio = min(1.0, 40000 / max(1, len(proxy.data.polygons)))
bpy.ops.object.modifier_apply(modifier=dp.name)
print("PROXY", len(proxy.data.vertices), "verts")
for o in bpy.data.objects: o.select_set(o in (proxy, rig))
bpy.context.view_layer.objects.active = rig
bpy.ops.object.parent_set(type='ARMATURE_AUTO')
print("PROXY unweighted", sum(1 for v in proxy.data.vertices if not any(g.weight > 0 for g in v.groups)))
# softened: the heat turns from one bone to the next in a couple of centimetres, and with the arms brought down from
# the T the shoulders folded in; most round them, a little everywhere
pm = proxy.data; nv = len(pm.vertices); ng = len(proxy.vertex_groups)
WP = np.zeros((nv, ng))
for v in pm.vertices:
    for g in v.groups: WP[v.index, g.group] = g.weight
WP /= np.maximum(WP.sum(1, keepdims=True), 1e-9)
ed = np.empty(len(pm.edges) * 2, int); pm.edges.foreach_get("vertices", ed); ed = ed.reshape(-1, 2)
pc = np.array([v.co[:] for v in pm.vertices]); deg = np.zeros(nv); np.add.at(deg, ed.ravel(), 1)
shoulder = np.exp(-((np.abs(pc[:, 0]) - armX) / 0.07) ** 2) * (pc[:, 2] > az - 0.16)
def soften(amount, times):
    global WP
    for _ in range(times):
        acc = np.zeros_like(WP); np.add.at(acc, ed[:, 0], WP[ed[:, 1]]); np.add.at(acc, ed[:, 1], WP[ed[:, 0]])
        k = (0.5 * amount)[:, None]; WP = WP * (1 - k) + acc / np.maximum(deg, 1)[:, None] * k
soften(np.ones(nv), 10); soften(shoulder, 70)
for g in proxy.vertex_groups:
    w = WP[:, g.index]
    for i in np.nonzero(w > 0.002)[0]: g.add([int(i)], float(w[i]), 'REPLACE')
    low = [int(i) for i in np.nonzero(w <= 0.002)[0]]
    if low: g.remove(low)
for g in proxy.vertex_groups: mesh.vertex_groups.new(name=g.name)
bpy.context.view_layer.objects.active = mesh
for o in bpy.data.objects: o.select_set(o == mesh)
dt = mesh.modifiers.new("dt", "DATA_TRANSFER"); dt.object = proxy; dt.use_vert_data = True
dt.data_types_verts = {'VGROUP_WEIGHTS'}; dt.vert_mapping = 'POLYINTERP_NEAREST'
dt.layers_vgroup_select_src = 'ALL'; dt.layers_vgroup_select_dst = 'NAME'
bpy.ops.object.modifier_apply(modifier=dt.name)
gi = {g.index: g.name for g in mesh.vertex_groups}
empty = sum(1 for v in me.vertices if not any(g.weight > 0 for g in v.groups))
print("WEIGHTS groups", len(gi), "unweighted verts", empty, "of", len(me.vertices))

# (unweighted points, where the heat found none: from the nearest weighted ones)
from mathutils import kdtree
wv = [v.index for v in me.vertices if any(g.weight > 0 for g in v.groups)]
kd = kdtree.KDTree(len(wv))
for k, i in enumerate(wv): kd.insert(me.vertices[i].co, k)
kd.balance()
W = []
for v in me.vertices:
    src_v = v if any(g.weight > 0 for g in v.groups) else me.vertices[wv[kd.find(v.co)[1]]]
    acc = {}
    for g in src_v.groups:
        if g.weight > 0: acc[SOMA.index(gi[g.group])] = acc.get(SOMA.index(gi[g.group]), 0) + g.weight
    top = sorted(acc.items(), key=lambda kv: -kv[1])[:4]
    tot = sum(w for _, w in top) or 1
    W.append([(s, w / tot) for s, w in top] or [(0, 1.0)])

# the head moves whole: from the chin up, and the beard hanging in front of the neck, all on the head bone (the
# heat left the jaw and the beard on the neck: the head turned from the mouth up); under it the neck blends into it
HEAD = SOMA.index("Head")
step = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(min(1, max(0, (x - a) / (b - a))))
def toward(i, bones, k):   # the point's weights, k of the way to these
    acc = {b: w * (1 - k) for b, w in W[i]}
    for b, w in bones: acc[b] = acc.get(b, 0) + w * k
    top = sorted(((b, w) for b, w in acc.items() if w > 0.001), key=lambda kv: -kv[1])[:4]; tot = sum(w for _, w in top)
    W[i] = [(b, w / tot) for b, w in top]
for v in me.vertices:
    x, y, z = v.co
    beard = y < neckFront - 0.02 and z >= CHIN - 0.006   # (its lowest point is the chin as measured: any lower is the chest)
    # (the neck only: the tops of the shoulders are as high, and stayed up with the head while the arms came down)
    k = 1.0 if beard else step(CHIN - 0.03, CHIN, z) * (1 - step(0.055, 0.085, abs(x)) * (z < CHIN + 0.02))
    if k > 0: toward(v.index, [(HEAD, 1.0)], k)

# what it wears moves in one piece, told by its colour: the loincloth with the hips, lower down also with both thighs
# (each flap between them, not torn to the one it is nearest), the belt with the hips, the bracer with the forearm
px = np.array(bake.pixels[:]).reshape(SIZE, SIZE, 4); uvd = me.uv_layers.active.data
red = np.zeros(len(me.vertices), bool)
for l in me.loops:
    u = uvd[l.index].uv; c = px[min(SIZE - 1, int(u.y * SIZE)), min(SIZE - 1, int(u.x * SIZE)), :3]
    red[l.vertex_index] |= bool(c[0] > 0.2 and c[0] > 2.6 * c[1] and c[0] > 2.6 * c[2])
red &= np.array([0.38 < v.co.z < 0.6 for v in me.vertices])
E = np.array([e.vertices[:] for e in me.edges])
def grow(m):
    g = m.copy(); g[E[m[E[:, 0]], 1]] = True; g[E[m[E[:, 1]], 0]] = True; return g
cloth = grow(red)   # (and its hem, whose points took the skin's colour)
HIPS, LL, RL, FOREL, FORER = (SOMA.index(n) for n in ("Hips", "LeftLeg", "RightLeg", "LeftForeArm", "RightForeArm"))
for v in me.vertices:
    x, y, z = v.co
    if cloth[v.index]:
        k = 0.6 * step(0.56, 0.42, z); s = step(-0.06, 0.06, x)   # (Blender +x: its left)
        W[v.index] = [(HIPS, 1 - k), (LL, k * s), (RL, k * (1 - s))]
    # the belt, and the skin in it, with the hips; from just over it on, the spine as it was
    if z > 0.55 and z < 0.7 and abs(x) < 0.2: toward(v.index, [(HIPS, 1.0)], step(0.55, 0.575, z) * (1 - step(0.645, 0.70, z)))
    if z > 0.75 and x > xs[1] - 0.02: toward(v.index, [(FOREL, 1.0)], step(xs[1] - 0.01, xs[1] + 0.02, x) * (1 - step(xs[2] - 0.015, xs[2] + 0.01, x)))
# where the cloth meets the thighs, no tear: the few points round its edge shared out
near = cloth.copy()
for _ in range(2): near = grow(near)
near &= ~red
M4 = np.zeros((len(W), len(SOMA)))
for i, ws in enumerate(W):
    for b, w in ws: M4[i, b] += w
dg = np.zeros(len(W)); np.add.at(dg, E.ravel(), 1)
for _ in range(6):
    acc = np.zeros_like(M4); np.add.at(acc, E[:, 0], M4[E[:, 1]]); np.add.at(acc, E[:, 1], M4[E[:, 0]])
    M4[near] = 0.5 * M4[near] + 0.5 * (acc / np.maximum(dg, 1)[:, None])[near]
for i in np.nonzero(near)[0]:
    o = np.argsort(-M4[i])[:4]; tt = M4[i, o].sum(); W[i] = [(int(b), float(M4[i, b] / tt)) for b in o if M4[i, b] > 0.001]
print("WORN cloth", int(red.sum()), "with its hem", int(cloth.sum()), "round it", int(near.sum()))

# ---- the arms brought down. Skinned from the T, the shoulder folded like a hinge: a step over the arm and a flat top.
# So the body is bound with them down (as the MPFB one is): each point turned round the shoulder's middle by its share
# of the turn (it keeps its distance from it, so nothing caves in), then the shoulder modelled there, on the closed copy
DOWN = 64.0
def bend(c, w):   # w: how much of the arm each point is
    o = c.copy(); sg = np.sign(c[:, 0]); dx = np.abs(c[:, 0]) - armX; dz = c[:, 2] - az; t = np.radians(DOWN) * w
    o[:, 0] = sg * (armX + dx * np.cos(t) + dz * np.sin(t)); o[:, 2] = az + dz * np.cos(t) - dx * np.sin(t); return o
def npstep(a, b, x): q = np.clip((x - a) / (b - a), 0, 1); return q * q * (3 - 2 * q)
gn = [g.name for g in proxy.vertex_groups]; ARMS = ("Arm", "ForeArm", "Hand")
wa = sum(WP[:, gn.index(s + a)] for s in ("Left", "Right") for a in ARMS if s + a in gn) / np.maximum(WP.sum(1), 1e-9)
A0 = bend(pc, wa); Ap = A0.copy()
def relax(X, k, times):
    for _ in range(times):
        for f in (0.6, -0.62 if TAUBIN else 0):
            if f: s = np.zeros_like(X); np.add.at(s, ed[:, 0], X[ed[:, 1]]); np.add.at(s, ed[:, 1], X[ed[:, 0]]); X = X + (s / np.maximum(deg, 1)[:, None] - X) * (f * k)[:, None]
    return X
near_sh = np.exp(-(((np.abs(pc[:, 0]) - armX) / 0.055) ** 2 + ((pc[:, 2] - az) / 0.075) ** 2))
TAUBIN = False; Ap = relax(Ap, np.clip(near_sh * 1.2, 0, 1), 14)
def normals(X):
    proxy.data.vertices.foreach_set("co", X.ravel()); proxy.data.update(); q = np.empty(len(X) * 3); proxy.data.vertices.foreach_get("normal", q); return q.reshape(-1, 3)
ax_, ay_, az_ = np.abs(Ap[:, 0]), Ap[:, 1] - ay, Ap[:, 2]
N_ = normals(Ap)
# the deltoid, round and fuller, running into the arm; the slope from the neck down to it
delt = np.exp(-(((ax_ - 0.158) / 0.030) ** 2 + ((az_ - 0.868) / 0.040) ** 2))
trap = np.exp(-(((ax_ - 0.092) / 0.026) ** 2 + ((az_ - 0.925) / 0.028) ** 2 + ((ay_ - 0.004) / 0.045) ** 2))
Ap = Ap + N_ * (0.007 * delt)[:, None]
Ap[:, 2] += 0.009 * trap - 0.006 * np.exp(-(((ax_ - 0.142) / 0.028) ** 2 + ((az_ - 0.925) / 0.03) ** 2))
TAUBIN = True; Ap = relax(Ap, np.clip(near_sh * 1.4, 0, 1), 25)
proxy.data.vertices.foreach_set("co", pc.ravel()); proxy.data.update()
at = proxy.data.attributes.new("down", 'FLOAT_VECTOR', 'POINT'); at.data.foreach_set("vector", Ap.ravel())
# the model itself: turned the same way, and moved as its nearest points of the closed copy were
kd2 = kdtree.KDTree(nv)
for i, p in enumerate(pc): kd2.insert(p, i)
kd2.balance()
ARMI = {SOMA.index(s + a) for s in ("Left", "Right") for a in ARMS}
lc = np.array([v.co[:] for v in me.vertices]); wl = np.zeros(len(lc)); dl = np.zeros_like(lc)
for i, p in enumerate(lc):
    q = kd2.find_n(p, 4); ws = np.array([1 / (x[2] + 1e-4) for x in q]); ws /= ws.sum(); ix = [x[1] for x in q]
    wl[i] = (wa[ix] * ws).sum(); dl[i] = ((Ap - A0)[ix] * ws[:, None]).sum(0)
LA = bend(lc, wl) + dl
# and its own skin evened out there: what thinning it out left jagged, and the armpit's fold
sk = np.zeros(len(lc)); sn = np.zeros(len(lc))
for l in me.loops:
    u = uvd[l.index].uv; c_ = px[min(SIZE - 1, int(u.y * SIZE)), min(SIZE - 1, int(u.x * SIZE)), :3]
    sn[l.vertex_index] += 1; sk[l.vertex_index] += c_[0] > 0.35 and 0.3 * c_[0] < c_[1] < 0.9 * c_[0]
sk = ((sk / np.maximum(sn, 1) > 0.6) | ((np.abs(lc[:, 0]) < 0.21) & (lc[:, 2] > 0.68) & (lc[:, 2] < 0.90))) & ~cloth
for _ in range(1):
    q = np.ones(len(sk), bool); q[E[~sk[E[:, 1]], 0]] = False; q[E[~sk[E[:, 0]], 1]] = False; sk &= q
fx_, fz_ = np.abs(lc[:, 0]), lc[:, 2]
ks = sk * npstep(0.15, 0.2, fz_) * (1 - npstep(tip - 0.10, tip - 0.08, fx_)) * (1 - npstep(CHIN - 0.04, CHIN - 0.02, fz_))
arm_pit = np.exp(-(((fx_ - 0.125) / 0.03) ** 2 + ((fz_ - 0.845) / 0.04) ** 2)) * sk
def evened(X, k, times, back):
    for _ in range(times):
        for f in (0.5, back):
            if f: s = np.zeros_like(X); np.add.at(s, E[:, 0], X[E[:, 1]]); np.add.at(s, E[:, 1], X[E[:, 0]]); X = X + (s / np.maximum(dg, 1)[:, None] - X) * (f * k)[:, None]
    return X
LA = evened(LA, np.minimum(1, arm_pit * 1.3), 10, 0); chest = np.exp(-((fx_ / 0.11) ** 4)) * (lc[:, 1] < 0.01) * npstep(0.60, 0.64, fz_) * (1 - npstep(0.87, 0.90, fz_))
ks *= (1 - 0.5 * chest) * (0.35 + 0.65 * npstep(0.58, 0.66, fz_))
LA = evened(LA, ks, 8, -0.46)
# its skin painted over, clean: each point's own colour evened with those round it (the map had specks and sawn edges
# along the creases), and soft shade where the body folds: under the chest, the belly's muscles, the spine, the armpits
col = np.zeros((len(lc), 3)); cn_ = np.zeros(len(lc))
for l in me.loops:
    u = uvd[l.index].uv; x0, y0 = int(u.x * SIZE), int(u.y * SIZE)
    q = px[max(0, y0 - 2):y0 + 3, max(0, x0 - 2):x0 + 3, :3].reshape(-1, 3); q = q[(q[:, 0] > 0.35) & (q[:, 1] > 0.3 * q[:, 0])]
    if len(q): col[l.vertex_index] += np.median(q, 0); cn_[l.vertex_index] += 1
has = sk & (cn_ > 0); ok = sk; col[has] /= cn_[has][:, None]
typ = np.median(col[has], 0); lum = col.sum(1) / typ.sum()
def among(X, m, times):   # evened with the neighbours in m only
    for _ in range(times):
        s = np.zeros_like(X); n_ = np.zeros(len(X)); a_, b_ = E[:, 0], E[:, 1]; j = m[a_] & m[b_]
        np.add.at(s, a_[j], X[b_[j]]); np.add.at(s, b_[j], X[a_[j]]); np.add.at(n_, a_[j], 1); np.add.at(n_, b_[j], 1)
        X = np.where((n_ > 0)[:, None], 0.5 * X + 0.5 * s / np.maximum(n_, 1)[:, None], X)
    return X
good = has & (lum > 0.8); col[ok & ~good] = typ   # (specks and painted lines: the shade below does their work)
col = among(col, ok, 14)
me.vertices.foreach_set("co", LA.ravel()); me.update(); nl = np.empty(len(LA) * 3); me.vertices.foreach_get("normal", nl); nl = nl.reshape(-1, 3)
me.vertices.foreach_set("co", lc.ravel()); me.update()
wide = among(LA, ok, 14); dp_ = ((wide - LA) * nl).sum(1)
fold_ = np.clip(dp_ / 0.0045, 0, 1) * ok * (1 - 0.8 * chest)
fold_ = among(fold_[:, None], ok, 2)[:, 0]
tone = np.array([0.30, 0.42, 0.46]); col = np.clip(col, 0, 1) * (1 - fold_[:, None] * tone)
inner = ok.astype(float); m_ = ok.copy()
for _ in range(3):
    q = m_.copy(); q[E[~m_[E[:, 1]], 0]] = False; q[E[~m_[E[:, 0]], 1]] = False; m_ = q; inner += m_
inner = np.clip((inner - 1) / 3, 0, 1) * npstep(0.14, 0.18, lc[:, 2]) * (1 - npstep(CHIN - 0.03, CHIN - 0.012, lc[:, 2])) * (1 - npstep(tip - 0.10, tip - 0.08, np.abs(lc[:, 0])))
# the chest and the belly drawn on in soft strokes (by where each point is with the arms out), as painted skins are
def drawn(p):
    x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]; g_ = lambda d, w: np.exp(-(d / w) ** 2); s_ = npstep
    zp = 0.7975 + np.where(x < 0.05, 0.008, 0.030) * ((x - 0.05) / 0.044) ** 2          # under the chest
    dz = z - zp; s = 0.42 * np.where(dz > 0, g_(dz, 0.004), g_(dz, 0.011)) * s_(0.0, 0.012, x) * (1 - s_(0.088, 0.106, x))
    s += 0.30 * g_(x, 0.0045) * s_(0.800, 0.815, z) * (1 - s_(0.87, 0.90, z))
    s += 0.24 * g_(x, 0.005) * s_(0.655, 0.675, z) * (1 - s_(0.755, 0.772, z))         # the belly: its middle, its sides, its rows
    s += 0.26 * g_(x - (0.041 + 0.06 * (z - 0.66)), 0.0075) * s_(0.64, 0.665, z) * (1 - s_(0.745, 0.765, z))
    s += 0.24 * g_(z - (0.772 - 0.014 * (x / 0.047) ** 2), 0.006) * (1 - s_(0.042, 0.058, x))
    for zr, w_ in ((0.738, 0.22), (0.704, 0.22)): s += w_ * g_(z - zr - 0.05 * x, 0.0055) * (1 - s_(0.036, 0.050, x))
    s += 0.45 * g_(np.hypot(x, (z - 0.669) * 0.8), 0.0042)
    s += 0.34 * g_(np.hypot(x - 0.066, z - 0.819), 0.0055)
    s *= (y < 0.012)
    return s + 0.22 * g_(x, 0.006) * (y > 0.03) * s_(0.66, 0.69, z) * (1 - s_(0.86, 0.90, z))      # (and the spine)
me.calc_loop_triangles(); new = px.copy(); painted = 0
for t_ in me.loop_triangles:
    iv = list(t_.vertices); k3 = inner[iv]
    if k3.max() <= 0: continue
    q = np.array([uvd[i].uv[:] for i in t_.loops]) * SIZE - 0.5
    x0, y0 = np.maximum(np.floor(q.min(0)).astype(int) - 2, 0); x1, y1 = np.minimum(np.ceil(q.max(0)).astype(int) + 3, SIZE)
    d_ = (q[1, 0] - q[0, 0]) * (q[2, 1] - q[0, 1]) - (q[2, 0] - q[0, 0]) * (q[1, 1] - q[0, 1])
    if abs(d_) < 1e-9: continue
    X_, Y_ = np.meshgrid(np.arange(x0, x1), np.arange(y0, y1))
    b1 = ((X_ - q[0, 0]) * (q[2, 1] - q[0, 1]) - (q[2, 0] - q[0, 0]) * (Y_ - q[0, 1])) / d_
    b2 = ((q[1, 0] - q[0, 0]) * (Y_ - q[0, 1]) - (X_ - q[0, 0]) * (q[1, 1] - q[0, 1])) / d_
    b0 = 1 - b1 - b2; pad = 1.5 * max(np.linalg.norm(q[1] - q[0]), np.linalg.norm(q[2] - q[0]), np.linalg.norm(q[2] - q[1])) / abs(d_)
    inn = (b0 > -pad) & (b1 > -pad) & (b2 > -pad)      # (a pixel and a half over its edges, so the islands' seams do not show)
    bc = np.clip(np.stack([b0, b1, b2], -1)[inn], 0, 1); bc /= bc.sum(1, keepdims=True)
    k_ = (bc @ k3)[:, None]; yy, xx = Y_[inn], X_[inn]
    new[yy, xx, :3] = px[yy, xx, :3] * (1 - k_) + (bc @ col[iv]) * (1 - drawn(bc @ lc[iv])[:, None] * np.array([0.75, 1.0, 1.08])) * k_; painted += 1
bake.pixels.foreach_set(new.astype(np.float32).ravel()); bake.update(); bake.save()
print("PAINTED", painted, "triangles of skin")
print("DOWN", DOWN, "deg; shoulders", round(float(np.abs(LA[(LA[:, 2] > 0.8), 0]).max()) * 2, 3), "wide")

# ---- split at UV seams
me.calc_loop_triangles()
uv = me.uv_layers.active.data
key = {}; P, UV, BI, BW, TR, REST = [], [], [], [], [], []
for t in me.loop_triangles:
    idx = []
    for li in t.loops:
        vi = me.loops[li].vertex_index; u = uv[li].uv
        k = (vi, round(u.x, 5), round(u.y, 5))
        if k not in key:
            key[k] = len(P) // 3; P += [round(float(x), 5) for x in U(LA[vi])]; REST += [float(x) for x in lc[vi]]; UV += [round(u.x, 5), round(u.y, 5)]
            ws = W[vi] + [(0, 0.0)] * (4 - len(W[vi]))
            BI += [s for s, _ in ws]; BW += [round(w, 4) for _, w in ws]
        idx.append(key[k])
    TR += idx
print("EXPORT", len(P) // 3, "verts", len(TR) // 3, "tris")

# ---- the head: chin to skull top, its middle front to back, an outline for helmets (as body_step3_export.py does)
Pu = np.array(P).reshape(-1, 3)
neck = Pu[np.abs(Pu[:, 1] - J["Neck2"][1]) < 0.006]
neckR = float(np.mean(np.abs(neck[:, 0]))) * 1.25 if len(neck) else 0.04
chinY = CHIN
Hd = Pu[Pu[:, 1] > chinY]
mid = Hd[np.abs(Hd[:, 1] - (chinY + 0.55 * (SKULL - chinY))) < 0.008]
axisZ = float((mid[:, 2].max() + mid[:, 2].min()) / 2)
ROWS, COLS = 16, 24
t = (Hd[:, 1] - chinY) / (SKULL - chinY); a = np.degrees(np.arctan2(Hd[:, 2] - axisZ, Hd[:, 0])) % 360; r = np.hypot(Hd[:, 0], Hd[:, 2] - axisZ)
env = np.zeros((ROWS, COLS))
for i in range(ROWS):
    for j in range(COLS):
        da = np.abs((a - j * 360 / COLS + 180) % 360 - 180)
        sel = (np.abs(t - i / (ROWS - 1)) < 0.6 / (ROWS - 1) + 0.01) & (da < 180 / COLS + 4)
        env[i, j] = np.percentile(r[sel], 90) if sel.sum() >= 2 else np.nan
for _ in range(COLS):
    for i in range(ROWS):
        for j in range(COLS):
            if np.isnan(env[i, j]):
                nb = [x for x in (env[i, (j - 1) % COLS], env[i, (j + 1) % COLS]) if not np.isnan(x)]
                if nb: env[i, j] = np.mean(nb)
env = np.nan_to_num(env, nan=0.03); env[ROWS - 1, :] = 0.0
# the face's landmarks, the MPFB head's moved onto this one (nothing is built on them: it has its own hair and beard)
MK = {"LeftEye": (-.031, 1.619, .126), "LeftBrow": (-.026, 1.635, .159), "RightEye": (.031, 1.619, .126), "RightBrow": (.026, 1.635, .159),
      "LeftScar": (-.05, 1.629, .147), "Mouth": (0, 1.584, .167)}
sy = (SKULL - chinY) / (1.71404 - 1.50427)
marks = {k: [v[0] * sy, chinY + (v[1] - 1.50427) * sy, axisZ + (v[2] - 0.05252) * sy] for k, v in MK.items()}
data = {"height": round(SKULL, 4), "neckR": round(neckR, 4), "ownHead": True, "armDown": DOWN, "jointNames": list(J.keys()),
        "joints": [c for k in J for c in J[k]], "positions": P, "uvs": UV, "bones": BI, "weights": BW, "triangles": TR,
        "headChinY": round(chinY, 5), "headTopY": round(SKULL, 5), "headAxisZ": round(axisZ, 5), "headRows": ROWS, "headCols": COLS,
        "headEnv": [round(float(x), 5) for x in env.flatten()], "markNames": list(marks.keys()), "marks": [round(c, 5) for k in marks for c in marks[k]]}
with open(out, "w") as fp: json.dump(data, fp, separators=(",", ":"))
print("WROTE", out, os.path.getsize(out), "bytes; height", round(SKULL, 4), "neckR", round(neckR, 4), "chin", round(chinY, 4))

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(src)), "jugador_rig.blend"))
np.save(os.path.join(os.path.dirname(os.path.abspath(src)), "hero_rest.npy"), np.array(REST).reshape(-1, 3))   # (each exported point with the arms out: for tunic_build.py)

if len(args) > 4:   # pictures of it
    me.vertices.foreach_set("co", LA.ravel()); me.update()
    for p in me.polygons: p.use_smooth = True
    for o in bpy.data.objects: o.hide_render = o != mesh
    sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'STUDIO'; sh.show_cavity = False
    sc.render.resolution_x = 700; sc.render.resolution_y = 800
    cam = bpy.data.cameras.new("c"); cam.type = 'ORTHO'; cam.ortho_scale = 0.8; co_ = bpy.data.objects.new("c", cam); sc.collection.objects.link(co_); sc.camera = co_
    for k, (yaw, ct) in enumerate(((0, 'TEXTURE'), (0, 'SINGLE'), (40, 'SINGLE'), (180, 'SINGLE'))):
        sh.color_type = ct; r = math.radians(yaw); co_.location = (4 * math.sin(r), -4 * math.cos(r), 0.70); co_.rotation_euler = (math.pi / 2, 0, r)
        sc.render.filepath = "%s_%d.png" % (args[4], k); bpy.ops.render.render(write_still=True)
