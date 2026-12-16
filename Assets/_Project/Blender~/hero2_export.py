"""The player's own model (incoming/PLAYER1.glb: modelled with its arms down, in one closed piece, in its briefs only,
bald and shaven), for the game: thinned out (its head less than the rest), given the 30 SOMA joints where its own are,
skinned to them as it stands, its painted colours left as they came (the map only shrunk).
    blender -b --python hero2_export.py -- <in.glb> <out.json> <out_albedo.png> <tris> [preview prefix]"""
import bpy, sys, os, json, math
import numpy as np
from mathutils import Vector, Matrix, kdtree

args = sys.argv[sys.argv.index("--") + 1:]
src, out, out_png, TRIS = args[0], args[1], args[2], int(args[3])
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.import_scene.gltf(filepath=src)
mesh = [o for o in bpy.data.objects if o.type == 'MESH'][0]
def only(*obs):
    bpy.context.view_layer.objects.active = obs[-1]
    for o in bpy.data.objects: o.select_set(o in obs)
only(mesh); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
sc = bpy.context.scene
co = np.array([v.co[:] for v in mesh.data.vertices])
mesh.data.transform(Matrix.Translation((-(co[:, 0].max() + co[:, 0].min()) / 2, 0, -co[:, 2].min())))
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.remove_doubles(threshold=0.00002); bpy.ops.object.mode_set(mode='OBJECT')
me = mesh.data
if me.has_custom_normals: bpy.ops.mesh.customdata_custom_splitnormals_clear()
zs_ = [v.co.z for v in me.vertices]; neckZ = max(zs_) * 0.83
for head, n in ((False, TRIS * 0.7), (True, TRIS * 0.3)):     # (the head keeps more of them: it is what is seen close up)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_mode(type='FACE'); bpy.ops.mesh.select_all(action='DESELECT'); bpy.ops.object.mode_set(mode='OBJECT')
    for p in me.polygons: p.select = (min(me.vertices[i].co.z for i in p.vertices) > neckZ) == head
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.decimate(ratio=min(1.0, n / sum(p.select for p in me.polygons))); bpy.ops.object.mode_set(mode='OBJECT')
print('THINNED', len(me.vertices), 'points', len(me.polygons), 'faces')
# its colours: the base map, smaller
nd = [n for n in me.materials[0].node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0]
n_ = nd.inputs["Base Color"].links[0].from_node
while n_.type != 'TEX_IMAGE': n_ = [i for i in n_.inputs if i.links][0].links[0].from_node
img = n_.image; img.scale(2048, 2048); img.filepath_raw = out_png; img.file_format = 'PNG'; img.save()

# ---- the joints (Unity axes: x = -bx, y = bz, z = -by): the trunk's from the MPFB body's, scaled to this one
U = lambda v: [-v[0], v[2], -v[1]]
B = lambda u: Vector((-u[0], -u[2], u[1]))
co = np.array([v.co[:] for v in me.vertices])
TOP = float(co[:, 2].max()); SKULL = TOP; K = SKULL / 1.714
T = {"Hips": (0, .922, .003), "Spine1": (0, 1.009, -.028), "Spine2": (0, 1.079, -.019), "Chest": (0, 1.139, -.027),
     "Neck1": (0, 1.482, .011), "Head": (0, 1.583, .047), "HeadTop": (0, 1.725, .040), "Shoulder": (.023, 1.407, .023)}
J = {k: [v[0] * K, v[1] * K, v[2] * K] for k, v in T.items()}
# the head from its own chin (the beard's lowest point in front, where the face stands out of the neck) to the
# skull's top, its joints where the MPFB head has them along that height (this one's head is larger for its body)
front = []
for z in np.arange(SKULL - 0.26, SKULL, 0.005):
    s = co[(np.abs(co[:, 2] - z) < 0.003) & (np.abs(co[:, 0]) < 0.012)]
    if len(s): front.append((z, float(s[:, 1].min())))
neckFront = max(f for z, f in front if SKULL - 0.2 < z < SKULL - 0.13)
CHIN = min(z for z, f in front if z > SKULL - 0.2 and f < neckFront - 0.015 and
           all(g < neckFront - 0.01 for zz, g in front if z <= zz <= z + 0.03))
hh = SKULL - CHIN
for k, frac, z in (("Neck1", -0.105, .011), ("Head", 0.377, .047), ("HeadTop", 1.0, .040)):
    J[k] = [0.0, CHIN + frac * hh, z * K]
J["Neck2"] = [(a + b) / 2 for a, b in zip(J["Neck1"], J["Head"])]
print("CHIN", round(CHIN, 4), "head", round(hh, 4), "neck front", round(neckFront, 3))

# the arms as it holds them: each joint in the middle of the slice across the arm there
def across(c, d, half):
    d = d / np.linalg.norm(d); q = co - c; t = q @ d; s = co[(np.abs(t) < 0.008) & (np.linalg.norm(q - np.outer(t, d), axis=1) < half)]
    f = np.array([0, 1.0, 0]); g = np.cross(d, f); g /= np.linalg.norm(g); f = np.cross(g, d)
    return c + sum(a * (((s - c) @ a).max() + ((s - c) @ a).min()) / 2 for a in (f, g))
sh, el, wr = np.array([0.132, 0.0, 0.893]), np.array([0.216, 0.0, 0.782]), np.array([0.303, 0.0, 0.648])
hand = co[(co[:, 0] > 0.28) & (co[:, 2] > 0.45)]; tipP = hand[np.argmin(hand[:, 2])]
for _ in range(4):
    el = across(el, wr - sh, 0.06); wr = across(wr, wr - el, 0.05)
mid_up = across((sh + el) / 2, el - sh, 0.06)
sh[1] = mid_up[1] + (mid_up[1] - el[1]) * 0.6
tipP = wr + (wr - el) / np.linalg.norm(wr - el) * float(np.linalg.norm(tipP - wr))
print("ARM shoulder", sh.round(3), "elbow", el.round(3), "wrist", wr.round(3), "tip", tipP.round(3))
lens = [float(np.linalg.norm(b - a)) for a, b in ((sh, el), (el, wr), (wr, tipP))]
xs = [sh[0], sh[0] + lens[0], sh[0] + lens[0] + lens[1], sh[0] + sum(lens)]
def leg_mid(z):
    s = co[(np.abs(co[:, 2] - z) < 0.008) & (co[:, 0] < -0.02) & (co[:, 0] > -0.2)]
    return float((s[:, 0].max() + s[:, 0].min()) / 2), float((s[:, 1].max() + s[:, 1].min()) / 2)
kneeZ, ankleZ = 0.318, 0.071 * K
kx, ky = leg_mid(kneeZ); fx, fy = leg_mid(ankleZ + 0.02); tx, _ = leg_mid(0.53)
toeY = float(co[(co[:, 2] < 0.05) & (co[:, 0] < -0.02)][:, 1].min())
DOWNJ = {}     # the arm's joints as it stands; in J they are straight out, as the game's skeleton rests
for side, sg in (("Left", 1), ("Right", -1)):   # (Blender +x is the body's left)
    J[side + "Shoulder"] = [-sg * J["Shoulder"][0], J["Shoulder"][1], J["Shoulder"][2]]
    for n, x, p in zip(("Arm", "ForeArm", "Hand", "HandMiddleEnd"), xs, (sh, el, wr, tipP)):
        J[side + n] = U((sg * x, sh[1], sh[2])); DOWNJ[side + n] = U((sg * p[0], p[1], p[2]))
    J[side + "Leg"] = U((sg * abs(tx) * 0.95, -0.003 * K, 0.905 * K))
    J[side + "Shin"] = U((sg * abs(kx), ky, kneeZ))
    J[side + "Foot"] = U((sg * abs(fx), fy, ankleZ))
    J[side + "ToeBase"] = U((sg * abs(fx), fy + (toeY - fy) * 0.62, 0.008))
    J[side + "ToeEnd"] = U((sg * abs(fx), toeY, 0.012))
del J["Shoulder"]

# ---- the hands: cut across where their fingers bend (the model has one long face to a finger), to be closed below
import bmesh
def hand_frame(sg):     # the wrist, along the fingers, towards the thumb, out of the palm
    w = np.array([sg * wr[0], wr[1], wr[2]]); e = np.array([sg * tipP[0], tipP[1], tipP[2]]) - w; e /= np.linalg.norm(e)
    f = np.array([0, -1.0, 0]); f -= e * (f @ e); f /= np.linalg.norm(f); p = np.cross(e, f) * sg; return w, e, f, p
KNUCKLE = 0.036
bm = bmesh.new(); bm.from_mesh(me)
for sg in (1, -1):
    w, e, f, p = hand_frame(sg)
    for a_ in (0.010, 0.019, 0.028, KNUCKLE, 0.045, 0.054, 0.063, 0.072, 0.081, 0.089):
        fs = [q for q in bm.faces if all((np.array(v.co) - w) @ e > -0.012 and np.linalg.norm(np.array(v.co) - w) < 0.12 for v in q.verts)]
        geo = list({x for q in fs for x in (*q.verts, *q.edges, q)})
        bmesh.ops.bisect_plane(bm, geom=geo, dist=0.0004, plane_co=Vector(w + e * a_), plane_no=Vector(e))
bmesh.ops.triangulate(bm, faces=[q for q in bm.faces if len(q.verts) > 3])
bm.to_mesh(me); bm.free(); me.update()
for q in me.polygons: q.use_smooth = True
co = np.array([v.co[:] for v in me.vertices]); print("HANDS cut:", len(co), "points", len(me.polygons), "faces")

def closed(c, sg):      # the hand round a grip: the fingers wrapped on it, the thumb over them
    w, e, f, p = hand_frame(sg); r = c - w; A, Q, Z = r @ e, r @ f, r @ p
    near = (A > -0.02) & (np.linalg.norm(r, axis=1) < 0.12)
    mid = np.interp(A, [0.03, 0.05, 0.06, 0.07, 0.08, 0.1], [-0.0065, -0.002, 0.001, 0.006, 0.008, 0.008])     # (the fingers' own middle: they lean into the palm)
    R_ = 0.0258; zc = -0.0055 + R_; out = np.c_[A, Q, Z]
    # the thumb: whose axis it is nearer to, its own or the first finger's
    t0, t1 = np.array([0.002, 0.018, 0.011]), np.array([0.044, 0.030, 0.019]); d_ = (t1 - t0) / np.linalg.norm(t1 - t0)
    P3 = np.c_[A, Q, Z]; u = (P3 - t0) @ d_; side_ = P3 - t0 - np.outer(u, d_); dt = np.linalg.norm(side_, axis=1)
    df = np.hypot(Q - 0.020, Z + 0.005); th = near & (u > 0) & (dt < 0.0165) & (dt < df + 0.001)
    k = np.clip((A - KNUCKLE) / 0.059, 0, None) * 0.059 * 1.42 / R_; fin = near & (A > KNUCKLE) & ~th; dep = Z - mid
    rad = R_ - dep * np.where(dep > 0, 1.0, 0.9)
    out[fin, 0] = KNUCKLE + np.sin(k[fin]) * rad[fin]; out[fin, 2] = zc - np.cos(k[fin]) * rad[fin]
    # its way: up beside the grip, then over it and down on the fingers
    way = np.array([t0, [0.006, 0.0215, 0.028], [0.020, 0.016, 0.043], [0.040, 0.006, 0.0475], [0.052, -0.002, 0.043]]); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(way, axis=0), axis=1))]
    ul = float(u[th].max()) if th.any() else 1
    for i in np.nonzero(th)[0]:
        s_ = u[i] / ul * L[-1]; c_ = np.array([np.interp(s_, L, way[:, j]) for j in range(3)]); h = 0.006
        g = np.array([np.interp(min(s_ + h, L[-1]), L, way[:, j]) - np.interp(max(s_ - h, 0), L, way[:, j]) for j in range(3)]); g /= np.linalg.norm(g)
        M_ = np.array(Vector(d_).rotation_difference(Vector(g)).to_matrix()); q_ = c_ + M_ @ side_[i] * 0.92
        b_ = min(1, u[i] / 0.010); out[i] = P3[i] * (1 - b_) + q_ * b_
    res = c.copy(); mv = fin | th; res[mv] = w + out[mv, :1] * e + out[mv, 1:2] * f + out[mv, 2:] * p
    return res, mv, (KNUCKLE, zc)
for k in J: J[k] = [round(float(x), 5) for x in J[k]]
tip = xs[-1]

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
JA = dict(J, **DOWNJ)   # (skinned as it stands)
for name, to, parent in CHAIN:
    eb = arm.edit_bones.new(name); eb.head = B(JA[name]); eb.tail = B(JA[to])
    if parent: eb.parent = arm.edit_bones[parent]
bpy.ops.object.mode_set(mode='OBJECT')

# the weights worked out on an even, closed copy of it and carried over
proxy = mesh.copy(); proxy.data = mesh.data.copy(); sc.collection.objects.link(proxy); only(proxy)
rm = proxy.modifiers.new("rm", "REMESH"); rm.mode = 'VOXEL'; rm.voxel_size = 0.005
bpy.ops.object.modifier_apply(modifier=rm.name)
only(proxy, rig); bpy.ops.object.parent_set(type='ARMATURE_AUTO')
pm = proxy.data; nv = len(pm.vertices); names = [g.name for g in proxy.vertex_groups]
WP = np.zeros((nv, len(SOMA)))
for v in pm.vertices:
    for g in v.groups: WP[v.index, SOMA.index(names[g.group])] = g.weight
print("PROXY", nv, "verts, unweighted", int((WP.sum(1) < 1e-6).sum()))
WP /= np.maximum(WP.sum(1, keepdims=True), 1e-9)
ed = np.empty(len(pm.edges) * 2, int); pm.edges.foreach_get("vertices", ed); ed = ed.reshape(-1, 2)
pc = np.array([v.co[:] for v in pm.vertices]); deg = np.zeros(nv); np.add.at(deg, ed.ravel(), 1)
def soften(k, times):
    global WP
    for _ in range(times):
        acc = np.zeros_like(WP); np.add.at(acc, ed[:, 0], WP[ed[:, 1]]); np.add.at(acc, ed[:, 1], WP[ed[:, 0]])
        q = (0.5 * k)[:, None]; WP = WP * (1 - q) + acc / np.maximum(deg, 1)[:, None] * q
P_ = np.abs(pc[:, 0]), pc[:, 2]
soften(np.ones(nv), 12)
soften(np.exp(-(((P_[0] - sh[0]) / 0.06) ** 2 + ((P_[1] - sh[2]) / 0.07) ** 2)), 60)
soften(np.exp(-((P_[1] - J["LeftLeg"][1] + 0.03) / 0.05) ** 2) * (P_[0] < 0.16), 40)
# the head moves whole, from the chin up, the beard with it; the neck's top blends into it
HEAD = SOMA.index("Head")
def st(a, b, x): q = np.clip((x - a) / (b - a), 0, 1); return q * q * (3 - 2 * q)
def headed(c, W):
    x, y, z = np.abs(c[:, 0]), c[:, 1], c[:, 2]
    beard = (y < neckFront - 0.02) & (z >= CHIN - 0.006)
    k = np.where(beard, 1.0, st(CHIN - 0.03, CHIN, z) * (1 - st(0.055, 0.085, x) * (z < CHIN + 0.02)))[:, None]
    o = np.zeros(len(SOMA)); o[HEAD] = 1; return W * (1 - k) + o * k
from mathutils.bvhtree import BVHTree
kd = kdtree.KDTree(nv)
for i, p in enumerate(pc): kd.insert(p, i)
kd.balance()
pn = np.empty(nv * 3); pm.vertices.foreach_get("normal", pn); pn = pn.reshape(-1, 3)
W = np.zeros((len(me.vertices), len(SOMA)))
for v in me.vertices:
    f = kd.find_n(v.co, 8); ix = np.array([q[1] for q in f]); d = np.array([q[2] for q in f])
    ws = 1 / (d + 5e-4) * (0.02 + np.clip(pn[ix] @ np.array(v.normal), 0, 1))     # (from the same side: not the arm from the ribs)
    W[v.index] = (WP[ix] * ws[:, None]).sum(0) / ws.sum()
W = headed(co, W); WP = headed(pc, WP)
for g in list(proxy.vertex_groups): proxy.vertex_groups.remove(g)
for b, nme in enumerate(SOMA):
    nz = np.nonzero(WP[:, b] > 0.002)[0]
    if len(nz):
        g = proxy.vertex_groups.new(name=nme)
        for i in nz: g.add([int(i)], float(WP[i, b]), 'REPLACE')

# ---- split at UV seams
me.calc_loop_triangles(); uv = me.uv_layers.active.data
key = {}; P, UV, BI, BW, TR, SRC = [], [], [], [], [], []
for t in me.loop_triangles:
    for li in t.loops:
        vi = me.loops[li].vertex_index; u = uv[li].uv; k = (vi, round(u.x, 5), round(u.y, 5))
        if k not in key:
            key[k] = len(SRC); SRC.append(vi); P += [round(float(x), 5) for x in U(co[vi])]; UV += [round(u.x, 5), round(u.y, 5)]
            o = np.argsort(-W[vi])[:4]; w = np.where(W[vi, o] > 0.004, W[vi, o], 0); w /= w.sum()
            BI += [int(x) for x in o]; BW += [round(float(x), 4) for x in w]
        TR.append(key[k])
print("EXPORT", len(SRC), "verts", len(TR) // 3, "tris")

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
# the face's landmarks, where they are on it (the game's hair and beard are cut from its skin by them; "Mouth" is the
# nose's foot, as on the other body)
from mathutils.bvhtree import BVHTree
bvh = BVHTree.FromObject(mesh, bpy.context.evaluated_depsgraph_get())
def on_face(x, z):
    h = bvh.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0)))[0]; return [round(c, 5) for c in U(h)]
marks = {"LeftEye": on_face(.0206, 1.0917), "LeftBrow": on_face(.022, 1.0995), "RightEye": on_face(-.0206, 1.0917), "RightBrow": on_face(-.022, 1.0995),
         "LeftScar": on_face(.034, 1.085), "Mouth": on_face(.006, 1.0553)}
marks["Mouth"][0] = 0.0
print("MARKS", marks)
# what it wears (its briefs): apart from the skin, which takes the creator's tone
S_ = img.size[0]; px = np.array(img.pixels[:]).reshape(S_, S_, 4); uv2 = np.array(UV).reshape(-1, 2); tr = np.array(TR).reshape(-1, 3); Pz = np.array(P).reshape(-1, 3)[:, 1]
cen = uv2[tr].mean(1); cl = px[np.clip((cen[:, 1] % 1 * S_).astype(int), 0, S_ - 1), np.clip((cen[:, 0] % 1 * S_).astype(int), 0, S_ - 1), :3]; tz = Pz[tr].mean(1)
wear = (tz > 0.47) & (tz < 0.67) & (np.abs(np.array(P).reshape(-1, 3)[tr][:, :, 0]).max(1) < 0.16) & ((cl[:, 0] > 2.6 * cl[:, 1]) | (cl.max(1) < 0.3))
print("WEAR", int(wear.sum()), "triangles; skin's middle colour", np.median(cl[~wear], 0).round(3))
GRIP = {}
for sg, n_ in ((1, "Left"), (-1, "Right")):
    cc, mv, (ga, gz) = closed(co, sg); ids = [i for i, v_ in enumerate(SRC) if mv[v_]]
    GRIP["grip" + n_] = ids; GRIP["gripAt" + n_] = [round(float(x), 5) for i in ids for x in U(cc[SRC[i]])]
GRIP["gripOut"] = [round(ga, 5), round(float(gz), 5)]
print("GRIP", len(GRIP["gripLeft"]), len(GRIP["gripRight"]), GRIP["gripOut"])
if len(args) > 4:      # the closed hand, from four sides, with a grip in it
    cc = closed(co, 1)[0]; w, e, f, p = hand_frame(1); hv = np.linalg.norm(co - w, axis=1) < 0.13
    hm = bpy.data.meshes.new("fist"); hm.from_pydata([tuple(x) for x in cc], [], [tuple(q.vertices) for q in me.polygons if all(hv[i] for i in q.vertices)]); ho = bpy.data.objects.new("fist", hm); sc.collection.objects.link(ho)
    hm.polygons.foreach_set("use_smooth", [True] * len(hm.polygons))
    bpy.ops.mesh.primitive_cube_add(size=1); cb = bpy.context.object; from mathutils import Matrix
    M4 = Matrix(np.c_[e * 0.028, p * 0.028, f * 0.16].tolist()).to_4x4(); M4.translation = Vector(w + e * ga + p * gz); cb.matrix_world = M4
    mt = bpy.data.materials.new("gr"); mt.diffuse_color = (.3, .12, .05, 1); cb.data.materials.append(mt)
    hid = [(o_, o_.hide_render) for o_ in bpy.data.objects]
    for o_ in bpy.data.objects: o_.hide_render = o_ not in (ho, cb)
    c2 = bpy.data.cameras.new("h"); c2.type = 'ORTHO'; c2.ortho_scale = 0.17; k2 = bpy.data.objects.new("h", c2); sc.collection.objects.link(k2); was_ = sc.camera; sc.camera = k2
    sc.render.engine = 'BLENDER_WORKBENCH'; sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'MATERIAL'; rx = sc.render.resolution_x, sc.render.resolution_y; sc.render.resolution_x = sc.render.resolution_y = 600
    for k_, v_ in enumerate((f, p, -p, (f + p) / 2 ** .5)):
        r_ = np.cross(-e, v_); M4 = Matrix(np.c_[r_, -e, v_].tolist()).to_4x4(); M4.translation = Vector(w + e * 0.03 + v_); k2.matrix_world = M4
        sc.render.filepath = args[4] + "fist%d.png" % k_; bpy.ops.render.render(write_still=True)
    for o_, h_ in hid: o_.hide_render = h_
    for o_ in (ho, cb, k2): bpy.data.objects.remove(o_)
    sc.camera = was_; sc.render.resolution_x, sc.render.resolution_y = rx
data = {"height": round(SKULL, 4), "neckR": round(neckR, 4), "ownHead": True, "ownHair": False, "wear": [int(k) for k in np.nonzero(wear)[0]], "jointNames": list(J.keys()),
        "joints": [c for k in J for c in J[k]], **GRIP, "downNames": list(DOWNJ.keys()), "downJoints": [round(float(c), 5) for k in DOWNJ for c in DOWNJ[k]],
        "positions": P, "uvs": UV, "bones": BI, "weights": BW, "triangles": TR,
        "headChinY": round(chinY, 5), "headTopY": round(SKULL, 5), "headAxisZ": round(axisZ, 5), "headRows": ROWS, "headCols": COLS,
        "headEnv": [round(float(x), 5) for x in env.flatten()], "markNames": list(marks.keys()), "marks": [round(c, 5) for k in marks for c in marks[k]]}
with open(out, "w") as fp: json.dump(data, fp, separators=(",", ":"))
print("WROTE", os.path.getsize(out), "bytes; height", round(SKULL, 4), "chin", round(chinY, 4))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(src)), "player1_rig.blend"))

if len(args) > 4:   # where the joints landed, seen through it
    proxy.hide_render = True; rig.hide_render = True
    for p in me.polygons: p.use_smooth = True
    for a, b, _ in CHAIN:
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.008, location=B(JA[a])); s = bpy.context.object
        m = bpy.data.materials.new(a); m.diffuse_color = (1, .9, 0, 1); s.data.materials.append(m)
    me.materials.clear(); m = bpy.data.materials.new("b"); m.diffuse_color = (.6, .4, .3, 1); me.materials.append(m)
    sc.render.engine = 'BLENDER_WORKBENCH'; sh_ = sc.display.shading; sh_.light = 'STUDIO'; sh_.color_type = 'MATERIAL'; sh_.show_xray = True; sh_.xray_alpha = 0.5
    sc.render.resolution_x = 700; sc.render.resolution_y = 800
    cam = bpy.data.cameras.new("c"); cam.type = 'ORTHO'; cam.ortho_scale = 1.22; c_ = bpy.data.objects.new("c", cam); sc.collection.objects.link(c_); sc.camera = c_
    for k, yaw in enumerate((0, 90)):
        r = math.radians(yaw); c_.location = (4 * math.sin(r), -4 * math.cos(r), 0.58); c_.rotation_euler = (math.pi / 2, 0, r)
        sc.render.filepath = "%s_%d.png" % (args[4], k); bpy.ops.render.render(write_still=True)
