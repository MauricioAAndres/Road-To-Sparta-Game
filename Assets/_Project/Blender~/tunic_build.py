"""The hero's short tunic, sewn on the player's own model (incoming/jugador_rig.blend, left by hero_export.py): a loose
copy of the body's surface, draped over it as cloth with the arms down, as the body itself is bound (hero_export.py),
so in the game it hangs as it was draped. It tucks into the model's own belt; the skirt comes out from under it and goes out as
a grid of points, which the game moves as cloth (SkirtCloth).
    blender -b --python tunic_build.py -- <jugador_rig.blend> <body.json> <out tunic.json> [preview prefix]"""
import bpy, sys, json, math
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

a = sys.argv[sys.argv.index("--") + 1:]
bpy.ops.wm.open_mainfile(filepath=a[0])
out, prev = a[2], (a[3] if len(a) > 3 else None)
body = json.load(open(a[1]))
J = {n: Vector((-body["joints"][i * 3], -body["joints"][i * 3 + 2], body["joints"][i * 3 + 1])) for i, n in enumerate(body["jointNames"])}
ms = [o for o in bpy.data.objects if o.type == 'MESH']
low = [o for o in ms if o.data.uv_layers.get("bake")][0]; proxy = [o for o in ms if o != low][0]
for o in (low, proxy):
    for m in list(o.modifiers): o.modifiers.remove(m)
    mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
sc = bpy.context.scene
SOMA = ["Hips", "Spine1", "Spine2", "Chest", "Neck1", "Neck2", "Head", "Jaw", "LeftEye", "RightEye",
        "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand", "LeftHandThumbEnd", "LeftHandMiddleEnd",
        "RightShoulder", "RightArm", "RightForeArm", "RightHand", "RightHandThumbEnd", "RightHandMiddleEnd",
        "LeftLeg", "LeftShin", "LeftFoot", "LeftToeBase", "RightLeg", "RightShin", "RightFoot", "RightToeBase"]
NB = len(SOMA)
def step(e0, e1, x): t = np.clip((x - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t)
def verts(o): c = np.empty(len(o.data.vertices) * 3); o.data.vertices.foreach_get("co", c); return c.reshape(-1, 3)
def setv(o, c): o.data.vertices.foreach_set("co", c.ravel()); o.data.update()
def edges(o): e = np.empty(len(o.data.edges) * 2, int); o.data.edges.foreach_get("vertices", e); return e.reshape(-1, 2)
def activate(o):
    bpy.context.view_layer.objects.active = o
    for q in bpy.data.objects: q.select_set(q == o)
def smooth(X, E, k, times):
    d = np.zeros(len(X)); np.add.at(d, E.ravel(), 1); d = np.maximum(d, 1)[:, None]; k = np.asarray(k); k = k[:, None] if k.ndim else k
    for _ in range(times):
        s = np.zeros_like(X); np.add.at(s, E[:, 0], X[E[:, 1]]); np.add.at(s, E[:, 1], X[E[:, 0]]); X = X * (1 - k) + s / d * k
    return X
def group_weights(o):
    W = np.zeros((len(o.data.vertices), NB)); gi = {g.index: SOMA.index(g.name) for g in o.vertex_groups}
    for v in o.data.vertices:
        for g in v.groups: W[v.index, gi[g.group]] += g.weight
    return W / np.maximum(W.sum(1, keepdims=True), 1e-9)

# ---- measures (of the model, 1.11 tall)
BELT_LO, BELT_HI = 0.575, 0.645          # its belt
SLEEVE = 0.222                           # where the sleeves end, along the arm
HEM = 0.392
NECK = (0.073, 0.054, 0.027, 0.020)      # the neckline: half width, how far down in front, behind; the neck's middle's y
NECK_TOP = 0.955
TRIM = 0.021
def neck_d(p):   # outside the neckline (metres, roughly): a round scoop, seen from in front
    x, dz = p[:, 0], np.minimum(p[:, 2] - NECK_TOP, 0)
    b = NECK[1] + (NECK[2] - NECK[1]) * step(-0.005, 0.045, p[:, 1])
    r = np.sqrt((x / NECK[0]) ** 2 + (dz / b) ** 2)
    return (r - 1) * r / np.maximum(np.sqrt((x / NECK[0] ** 2) ** 2 + (dz / b ** 2) ** 2), 1e-6)

# ---- the cloth: the body's closed surface, its muscles smoothed away, let out, from under the belt to past the cuts
activate(proxy)
bpy.ops.object.duplicate(); g = bpy.context.object; g.name = "tunic"
c = verts(g)
def rested(o): q = np.empty(len(o.data.vertices) * 3); o.data.attributes["down"].data.foreach_get("vector", q); return q.reshape(-1, 3)
import bmesh
def drop(o, mask, tri=False):
    bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.verts[i] for i in np.nonzero(mask)[0]], context='VERTS')
    if tri: bmesh.ops.triangulate(bm, faces=bm.faces)
    bm.to_mesh(o.data); bm.free(); o.data.update()
cut = (c[:, 2] < BELT_LO + 0.02) | (np.abs(c[:, 0]) > SLEEVE + 0.03) | (neck_d(c) < -0.02) | (c[:, 2] > 0.955)
drop(g, cut, True)
# (the biggest piece only)
E = edges(g); n = len(g.data.vertices); lab = np.arange(n)
while True:
    o_ = lab.copy(); q = np.minimum(lab[E[:, 0]], lab[E[:, 1]]); np.minimum.at(lab, E[:, 0], q); np.minimum.at(lab, E[:, 1], q); lab = lab[lab]
    if (lab == o_).all(): break
u, cn = np.unique(lab, return_counts=True); big = u[np.argmax(cn)]
drop(g, lab != big)
print("CLOTH", len(g.data.vertices), "points")
E = edges(g)
flat = verts(g).copy(); c = rested(g).copy()     # with the arms out, where it is measured and cut; and down, where it is sewn
posed = proxy.copy(); posed.data = proxy.data.copy(); sc.collection.objects.link(posed); posed.name = "posed"; setv(posed, rested(proxy)); bpy.context.view_layer.update()
# (the model's belt is part of its surface: the cloth goes straight down inside it, as wide as the waist over it)
WAIST = BELT_HI + 0.017
pin = 1 - step(BELT_HI + 0.002, WAIST, c[:, 2])
src = np.array([[v.co.x, v.co.y, v.co.z] for v in proxy.data.vertices]); src = src[np.abs(src[:, 2] - WAIST) < 0.005]
sth = np.arctan2(src[:, 1], src[:, 0]); sr = np.hypot(src[:, 0], src[:, 1])
def waist(th): return np.array([sr[np.argsort(np.abs((sth - q + math.pi) % (2 * math.pi) - math.pi))[:4]].mean() for q in th])
lowv = c[:, 2] < WAIST; th_ = np.arctan2(c[lowv, 1], c[lowv, 0]); wr = waist(th_) + 0.004
c[lowv, 0], c[lowv, 1] = np.cos(th_) * wr, np.sin(th_) * wr
bv = BVHTree.FromObject(posed, bpy.context.evaluated_depsgraph_get())
edge = np.zeros(len(c)); fc = {}
for p in g.data.polygons:
    for k in p.edge_keys: fc[k] = fc.get(k, 0) + 1
for k, nf in fc.items():
    if nf == 1: edge[list(k)] = 1
s = smooth(c, E, 0.5 * (1 - edge) * (1 - pin) * (1 - 0.9 * step(0.15, 0.2, np.abs(flat[:, 0]))), 320)   # (its hollows filled: the chest, the spine, the waist)
s = smooth(s, E, 0.5 * (1 - edge) * (1 - pin), 30)
def outside(s, off):   # no point nearer the body than off
    for i in range(len(s)):
        if s[i][2] < WAIST: continue
        p, nn, _, d = bv.find_nearest(Vector(s[i])); h = (Vector(s[i]) - p).dot(nn); o = off[i]
        if h < o: s[i] = np.array(p + nn * o)
    return s
arm = step(0.13, 0.20, np.abs(flat[:, 0]))
free = 1 - pin
ease = 0.003 + free * (0.007 + 0.009 * arm + 0.011 * step(0.655, 0.685, c[:, 2]) * (1 - step(0.74, 0.86, c[:, 2])))   # (most over the belt, where it falls in a pouch)
s = outside(s, ease); s = smooth(s, E, 0.5 * (1 - pin), 25); s = outside(s, ease * 0.8); s = smooth(s, E, 0.5 * (1 - pin), 6)
setv(g, s)
W = smooth(group_weights(g), E, 0.5, 12)
hip = 1 - step(BELT_HI, BELT_HI + 0.05, flat[:, 2]); H = np.zeros(NB); H[0] = 1
W = W * (1 - hip[:, None]) + H * hip[:, None]; W /= W.sum(1, keepdims=True)

setv(g, s)
for o in (low, proxy): o.hide_render = True; o.hide_set(True)

# ---- draped
activate(posed); cm = posed.modifiers.new("col", "COLLISION"); posed.collision.thickness_outer = 0.004; posed.collision.cloth_friction = 12
activate(g)
vg = g.vertex_groups.new(name="pin")
for i, w in enumerate(pin):
    if w > 0.01: vg.add([i], float(w), 'REPLACE')
cl = g.modifiers.new("cloth", "CLOTH"); st = cl.settings
st.vertex_group_mass = "pin"; st.quality = 12; st.mass = 0.25; st.air_damping = 2.5
st.tension_stiffness = 25; st.compression_stiffness = 15; st.shear_stiffness = 8; st.bending_stiffness = 2.5
st.shrink_min = -0.06; st.shrink_max = -0.06     # (more cloth than body: what the folds are made of)
cs = cl.collision_settings; cs.collision_quality = 4; cs.distance_min = 0.004; cs.use_self_collision = True; cs.self_distance_min = 0.003
cl.point_cache.frame_end = 70
for f in range(1, 71):
    sc.frame_set(f)
dg = bpy.context.evaluated_depsgraph_get(); ev = g.evaluated_get(dg); d = np.empty(len(ev.data.vertices) * 3); ev.data.vertices.foreach_get("co", d); d = d.reshape(-1, 3)
print("DRAPED moved mean %.4f most %.4f z %.3f..%.3f" % (np.linalg.norm(d - verts(g), axis=1).mean(), np.linalg.norm(d - verts(g), axis=1).max(), d[:, 2].min(), d[:, 2].max()))
g.modifiers.remove(cl); d = smooth(d, E, 0.5, 5)
# pulled up out of the belt: it falls over it in a pouch, gathered in folds that die out up the chest
z0 = np.maximum(s[:, 2], flat[:, 2]); trunk = 1 - step(0.10, 0.17, np.maximum(0, np.abs(flat[:, 0]) - 0.02)) * step(0.80, 0.86, z0)
pouch = step(WAIST - 0.012, WAIST + 0.016, z0) * (1 - step(0.685, 0.80, z0)) * trunk
th_ = np.arctan2(d[:, 1], d[:, 0]); up = step(WAIST, WAIST + 0.03, z0) * (1 - step(0.70, 0.87, z0)) * trunk
fold = 0.5 * np.sin(11 * th_ + 0.7 + 6 * (z0 - 0.66)) + 0.35 * np.sin(17 * th_ + 2.0 - 9 * (z0 - 0.66)) + 0.3 * np.sin(6 * th_ + 4.1)
o_ = 0.015 * pouch * (1 + 0.35 * fold) + 0.0042 * up * fold
d[:, 0] += np.cos(th_) * o_; d[:, 1] += np.sin(th_) * o_; d[:, 2] -= 0.016 * pouch
d = smooth(d, E, 0.5, 2); setv(g, d)
# how far into a fold each point is: painted darker
sm = smooth(d, E, 0.5, 30); g.data.update()
N = np.empty(len(d) * 3); g.data.vertices.foreach_get("normal", N); N = N.reshape(-1, 3)
deep = ((sm - d) * N).sum(1); shade = np.clip(1 - np.clip(deep / 0.004, 0, 1) * 0.6, 0.4, 1)

# ---- thinned out, cut along its edges
g.vertex_groups.clear()
at = g.data.attributes.new("shade", 'FLOAT', 'POINT'); at.data.foreach_set("value", shade)
hires = verts(g).copy(); HW, HS, HF = W.copy(), shade.copy(), flat.copy()
dm = g.modifiers.new("dec", "DECIMATE"); dm.ratio = min(1, 6500 / len(g.data.polygons)); activate(g); bpy.ops.object.modifier_apply(modifier="dec")
from mathutils import kdtree
kd = kdtree.KDTree(len(hires))
for i, p in enumerate(hires): kd.insert(p, i)
kd.balance()
c = verts(g); idx = [kd.find_n(p, 4) for p in c]
def blend(X): return np.array([sum(X[i] / (dd + 1e-4) for _, i, dd in q) / sum(1 / (dd + 1e-4) for _, i, dd in q) for q in idx])
W, shade, flat = blend(HW), blend(HS), blend(HF)
g.data.calc_loop_triangles(); T = [tuple(l.vertices) for l in g.data.loop_triangles]
V = [tuple(x) for x in np.c_[c, shade, flat, W]]     # position, shade, position with the arms out, weights: cut together
def clip(T, F):   # what is left of the triangles where F > 0, and what is cut off
    keep, gone, mid = [], [], {}
    f = F(np.array(V)[:, 4:7])
    def cross(i, j):
        k = (min(i, j), max(i, j))
        if k not in mid:
            i, j = k; w = f[i] / (f[i] - f[j]); mid[k] = len(V); V.append(tuple(np.array(V[i]) * (1 - w) + np.array(V[j]) * w))
        return mid[k]
    for tr in T:
        a_, b_ = [], []
        for q in range(3):
            i, j = tr[q], tr[(q + 1) % 3]
            (a_ if f[i] > 0 else b_).append(i)
            if (f[i] > 0) != (f[j] > 0): m = cross(i, j); a_.append(m); b_.append(m)
        for pts, dst in ((a_, keep), (b_, gone)):
            for q in range(1, len(pts) - 1): dst.append((pts[0], pts[q], pts[q + 1]))
    return keep, gone
T, _ = clip(T, lambda p: neck_d(p)); T, _ = clip(T, lambda p: SLEEVE - np.abs(p[:, 0])); T, _ = clip(T, lambda p: p[:, 2] - 0.618)
T, neckT = clip(T, lambda p: neck_d(p) - TRIM * 0.9); T, slvT = clip(T, lambda p: SLEEVE - TRIM - np.abs(p[:, 0]))
VA = np.array(V)
P, UV, SH, WW, TC, TT = [], [], [], [], [], []
def add(key, i, uvv, off=0.0):
    if key not in add.k:
        add.k[key] = len(P); p = VA[i, :3]; P.append(p); UV.append(uvv); SH.append(VA[i, 3]); WW.append(VA[i, 7:])
    return add.k[key]
add.k = {}
for tr in T: TC.append([add(("c", i), i, (VA[i, 0] * 2.2, VA[i, 2] * 2.2)) for i in tr])
def band(tris, ang, v, keys, tag):
    for tr in tris:
        an = [ang(VA[i, 4:7]) for i in tr]
        an = [x + 1 if max(an) - x > 0.5 else x for x in an]   # (over the seam)
        TT.append([add((tag, i, round(x, 4)), i, (x * keys, v(VA[i, 4:7]))) for i, x in zip(tr, an)])
nd = lambda p: float(neck_d(p[None, :3])[0])
band(neckT, lambda p: (math.atan2(p[1] - NECK[3], p[0]) / (2 * math.pi)) % 1, lambda p: nd(p) / (TRIM * 0.9), 4 / 7, "n")   # (whole keys round: the border's material has 7 to a turn)
for sg in (1, -1):
    ay, az = J["LeftArm"].y, J["LeftArm"].z
    band([t for t in slvT if VA[t[0], 4] * sg > 0], lambda p: (math.atan2(p[2] - az, (p[1] - ay) * sg) / (2 * math.pi)) % 1, lambda p: (SLEEVE - abs(p[0])) / TRIM, 2 / 7, "s%d" % sg)
print("TUNIC", len(P), "verts", len(TC), "cloth", len(TT), "border tris")

# ---- the skirt: rows of points from inside the belt down to the hem, out of it as wide as the hips, in soft folds
COLS, zs = 40, [0.632, 0.618, 0.605, 0.594, 0.578, 0.56, 0.54] + list(np.linspace(0.518, HEM + TRIM, 7)) + [HEM]
bp_ = BVHTree.FromObject(proxy, bpy.context.evaluated_depsgraph_get())
def radius(z, th):   # the body's outline there (the belt's, up at it), from outside
    d_ = Vector((-math.cos(th), -math.sin(th), 0)); h = bp_.ray_cast(Vector((0, -0.002, z)) + d_ * 0.175, -d_)
    return 0.175 - h[3] if h[0] else 0.0
TH = [2 * math.pi * i / COLS for i in range(COLS)]   # 0: its right, a quarter on: the front (Unity +x, +z)
def ring(v, times):
    v = np.array(v)
    for _ in range(times): v = v * 0.5 + (np.roll(v, 1) + np.roll(v, -1)) * 0.25
    return v
belt = np.min([ring([radius(z, th) for th in TH], 1) for z in (0.612, 0.62, 0.63)], axis=0)
Sk = []; was = None
for r_, z in enumerate(zs):
    if z > 0.60: rr = belt - 0.007
    else:
        near = np.max([[radius(q, th) for th in TH] for q in (z - 0.008, z, z + 0.008)], axis=0)
        for _ in range(3): near = np.maximum(near, ring(near, 2))      # (drawn over the body's hollows, not into them)
        rr = np.maximum(ring(near, 3) + (0.006 if z > 0.59 else 0.010 if z > 0.55 else 0.015), was + (zs[r_ - 1] - z) * 0.10)
        if z > 0.59: rr = np.minimum(rr, belt - 0.001)
        rr = ring(rr, 2)
    was = rr; amp = 0.0065 * float(step(0.575, 0.45, z))
    for i, th in enumerate(TH):
        w = math.sin(th * 8 + 0.6) + 0.45 * math.sin(th * 5 + 2.1); r = rr[i] + amp * w
        Sk.append((-math.cos(th) * r, -math.sin(th) * r - 0.002, z))

U = lambda p: [round(float(-p[0]), 5), round(float(p[2]), 5), round(float(-p[1]), 5)]
bi, bw = [], []
for w in WW:
    o = np.argsort(-w)[:4]; tt = w[o].sum(); bi += [int(x) for x in o]; bw += [round(float(w[x] / tt), 4) for x in o]
# which of the body's triangles it covers (not drawn under it), and the loincloth's hanging flaps
import os
B = np.load(os.path.join(os.path.dirname(a[0]), "hero_rest.npy"))     # (the body's points with the arms out)
inside = (B[:, 2] > 0.665) & (B[:, 2] < 0.94) & (np.abs(B[:, 0]) < SLEEVE - 0.014) & (neck_d(B) > 0.022)
bt = np.array(body["triangles"]).reshape(-1, 3)
img = bpy.data.images.load(a[1].replace("hero_model.json", "hero_albedo.png")); S = img.size[0]
px = np.array(img.pixels[:]).reshape(S, S, 4); uv = np.array(body["uvs"]).reshape(-1, 2)
cen = uv[bt].mean(1); col = px[np.minimum((cen[:, 1] * S).astype(int), S - 1), np.minimum((cen[:, 0] * S).astype(int), S - 1)]
flap = (col[:, 0] > 0.2) & (col[:, 0] > 2.6 * col[:, 1]) & (B[bt][:, :, 2].max(1) < 0.52)
hidden = np.nonzero(inside[bt].all(1))[0]
flaps = np.nonzero(flap)[0]
# and the hips under the belt and the loincloth's wrap are drawn in, out of the skirt's way
red = np.zeros(len(B), bool); red[bt[(col[:, 0] > 0.2) & (col[:, 0] > 2.6 * col[:, 1])]] = True; red &= (B[:, 2] > 0.40) & (B[:, 2] < 0.608) & (np.abs(B[:, 0]) < 0.15)
hw = step(0.49, 0.53, B[:, 2]) * (B[:, 2] < 0.594) * (np.abs(B[:, 0]) < 0.15)
leather = np.zeros(len(B), bool); leather[bt[(col[:, 0] < 0.42) & (col[:, 0] < 2.4 * col[:, 1]) & (B[bt][:, :, 2].mean(1) > 0.565)]] = True   # (not the belt)
tuck = 1 - 0.2 * np.maximum(hw, red) * ~leather
print("COVERS", len(hidden), "of", len(bt), "body triangles; flaps", int(flap.sum()))
if len(tuck) * 3 != len(body["positions"]): raise SystemExit("the tunic is not for this body")
json.dump({"positions": [x for p in P for x in U(p)], "uvs": [round(float(x), 4) for q in UV for x in q], "shade": [round(float(x), 3) for x in SH],
           "bones": bi, "weights": bw, "triangles": [int(i) for t_ in TC for i in t_], "trim": [int(i) for t_ in TT for i in t_],
           "skirtCols": COLS, "skirtRows": len(zs), "skirtPinned": 4, "skirt": [x for p in Sk for x in U(p)], "hidden": [int(i) for i in hidden], "flaps": [int(i) for i in flaps], "tuck": [round(float(x), 3) for x in tuck]}, open(out, "w"), separators=(",", ":"))

if prev:
    def obj(name, V_, F_, colr):
        m = bpy.data.meshes.new(name); m.from_pydata([tuple(map(float, p)) for p in V_], [], F_); o = bpy.data.objects.new(name, m); sc.collection.objects.link(o)
        mt = bpy.data.materials.new(name); mt.diffuse_color = colr; m.materials.append(mt); m.polygons.foreach_set("use_smooth", [True] * len(m.polygons)); return o
    g.hide_render = True
    PP = np.array(P); WA = np.array(WW); D = PP
    obj("pc", D, TC, (.55, .04, .03, 1)); obj("pt", D, TT, (.6, .35, .12, 1))
    R_ = len(zs); obj("ps", Sk, [(j * COLS + i, j * COLS + (i + 1) % COLS, (j + 1) * COLS + (i + 1) % COLS, (j + 1) * COLS + i) for j in range(R_ - 1) for i in range(COLS)], (.55, .04, .03, 1))
    mt = bpy.data.materials.new("sk"); mt.diffuse_color = (.65, .45, .33, 1); posed.data.materials.clear(); posed.data.materials.append(mt)
    sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'MATERIAL'; sh.show_cavity = True
    sc.render.resolution_x = 700; sc.render.resolution_y = 900
    cam = bpy.data.cameras.new("c"); cam.type = 'ORTHO'; cam.ortho_scale = 0.85; co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co
    for k, yaw in enumerate((0, 40, 90, 180)):
        r = math.radians(yaw); co.location = (4 * math.sin(r), -4 * math.cos(r), 0.69); co.rotation_euler = (math.pi / 2, 0, r)
        sc.render.filepath = "%s_%d.png" % (prev, k); bpy.ops.render.render(write_still=True)
