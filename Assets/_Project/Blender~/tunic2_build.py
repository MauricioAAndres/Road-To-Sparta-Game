"""The hero's clothes, made on the player's own model (incoming/player1_rig.blend, left by hero2_export.py, bare but for its
briefs): the short tunic, a loose copy of the body's surface draped over it as cloth as it stands (the pose it is bound in),
its skirt as a grid of points, which the game moves as cloth (SkirtCloth); and its gear, each a piece of its own: the belt,
the sandals with their laces, the bracer. They lie on the body's surface and carry its weights.
    blender -b --python tunic2_build.py -- <player1_rig.blend> <body.json> <out tunic.json> [preview prefix]"""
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
proxy = [o for o in ms if len(o.vertex_groups)][0]; low = [o for o in ms if o != proxy][0]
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

# the arms straight out, as the skeleton rests: where the cloth is measured and cut (the body stands with them down)
Jn = {n: np.array(J[n]) for n in J}; DJ = {n: np.array([-body["downJoints"][i * 3], -body["downJoints"][i * 3 + 2], body["downJoints"][i * 3 + 1]]) for i, n in enumerate(body["downNames"])}
OUT = {}
for s_ in ("Left", "Right"):
    ch = ["Arm", "ForeArm", "Hand", "HandMiddleEnd"]
    for q in range(3):     # (all of the arm by its upper half's turn: the sleeve's mouth is a straight cut across it)
        a_, b_ = DJ[s_ + ch[q]], DJ[s_ + ch[q + 1]]; ta, tb = Jn[s_ + ch[q]], Jn[s_ + ch[q + 1]]
        if q:
            OUT[SOMA.index(s_ + ch[q])] = OUT[SOMA.index(s_ + ch[0])]; continue
        OUT[SOMA.index(s_ + ch[q])] = (np.array(Vector(b_ - a_).rotation_difference(Vector(tb - ta)).to_matrix()), a_, ta)
def arms_out(c, W):
    r = c * (1 - W[:, list(OUT)].sum(1, keepdims=True))
    for b_, (M_, d_, t_) in OUT.items(): r += ((c - d_) @ M_.T + t_) * W[:, [b_]]
    return r
# ---- measures (of the model, 1.166 tall)
BELT_LO, BELT_HI = 0.664, 0.706          # the belt, at the waist
SLEEVE = 0.236                           # where the sleeves end, along the arm held out
HEM = 0.424
NECK = (0.066, 0.050, 0.020, 0.030)      # the neckline: half width, how far down in front, behind; the neck's middle's y
NECK_TOP = 0.978
TRIM = 0.026
up_ = lambda z: BELT_HI + (z - 0.645) * 0.871     # (heights over the belt, from the first model's)
def neck_d(p):   # outside the neckline (metres, roughly): a round scoop, seen from in front
    x, dz = p[:, 0], np.minimum(p[:, 2] - NECK_TOP, 0)
    b = NECK[1] + (NECK[2] - NECK[1]) * step(-0.005, 0.045, p[:, 1])
    r = np.sqrt((x / NECK[0]) ** 2 + (dz / b) ** 2)
    return (r - 1) * r / np.maximum(np.sqrt((x / NECK[0] ** 2) ** 2 + (dz / b ** 2) ** 2), 1e-6)

# ---- the cloth: the body's closed surface, its muscles smoothed away, let out, from under the belt to past the cuts
activate(proxy)
bpy.ops.object.duplicate(); g = bpy.context.object; g.name = "tunic"
c = verts(g)
import bmesh
def drop(o, mask, tri=False):
    bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.verts[i] for i in np.nonzero(mask)[0]], context='VERTS')
    if tri: bmesh.ops.triangulate(bm, faces=bm.faces)
    bm.to_mesh(o.data); bm.free(); o.data.update()
WG = group_weights(g); f_ = arms_out(c, WG)
cut = (c[:, 2] < BELT_LO + 0.004) & (np.abs(f_[:, 0]) < 0.16) | (np.abs(f_[:, 0]) > SLEEVE + 0.03) | (neck_d(f_) < -0.02) | (f_[:, 2] > NECK_TOP + 0.02)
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
c = verts(g).copy(); flat = arms_out(c, smooth(group_weights(g), E, 0.5, 4))     # as it stands, where it is sewn; and with the arms out, where it is measured and cut
posed = proxy
bv = BVHTree.FromObject(posed, bpy.context.evaluated_depsgraph_get())
# the waistline: the body's outline over the belt's height, its hollows drawn over; the belt goes round it, the cloth inside
def radius(z, th):
    d_ = Vector((math.cos(th), math.sin(th), 0)); h = bv.ray_cast(Vector((0, -0.002, z)) + d_ * 0.19, -d_)
    return 0.19 - h[3] if h[0] else 0.0
def ring(v, times):
    v = np.array(v)
    for _ in range(times): v = v * 0.5 + (np.roll(v, 1) + np.roll(v, -1)) * 0.25
    return v
NR = 80; RT = [2 * math.pi * i / NR - math.pi for i in range(NR)]
LINE = np.max([[radius(z, th) for th in RT] for z in np.linspace(BELT_LO, BELT_HI, 5)], axis=0)
for _ in range(3): LINE = np.maximum(LINE, ring(LINE, 4))
LINE = ring(LINE, 3) + 0.0095
def line(th): return np.interp(np.asarray(th), RT + [math.pi], list(LINE) + [LINE[0]])
WAIST = BELT_HI + 0.010
pin = 1 - step(BELT_HI - 0.004, WAIST, c[:, 2])
lowv = (c[:, 2] < WAIST) & (np.abs(flat[:, 0]) < 0.16); th_ = np.arctan2(c[lowv, 1] + 0.002, c[lowv, 0]); wr = line(th_) - 0.002
c[lowv, 0], c[lowv, 1] = np.cos(th_) * wr, np.sin(th_) * wr - 0.002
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
ease = 0.003 + free * (0.007 + 0.009 * arm + 0.003 * step(up_(0.655), up_(0.685), c[:, 2]) * (1 - step(up_(0.74), up_(0.86), c[:, 2])))   # (most over the belt, where it falls in a pouch)
s = outside(s, ease); s = smooth(s, E, 0.5 * (1 - pin), 25); s = outside(s, ease * 0.8); s = smooth(s, E, 0.5 * (1 - pin), 6)
setv(g, s)
W = smooth(group_weights(g), E, 0.5, 12)
hip = 1 - step(BELT_HI + 0.005, BELT_HI + 0.095, flat[:, 2]); H = np.zeros(NB); H[0] = 1
W = W * (1 - hip[:, None]) + H * hip[:, None]; W /= W.sum(1, keepdims=True)

setv(g, s)
low.hide_render = True; low.hide_set(True)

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
kept = (prev or out) + "_drape.npy"; import os       # (the drape takes minutes: kept, and used again while what it started from is the same)
key = np.array([len(s), s.sum(), np.abs(s).sum(), pin.sum()]); d = None
if os.path.exists(kept):
    q_ = np.load(kept)
    if np.allclose(q_[:4], key, atol=1e-3): d = q_[4:].reshape(-1, 3); print("DRAPE kept")
if d is None:
    for f in range(1, 27):
        sc.frame_set(f); print("FRAME", f, flush=True) if f % 10 == 0 else None
    dg = bpy.context.evaluated_depsgraph_get(); ev = g.evaluated_get(dg); d = np.empty(len(ev.data.vertices) * 3); ev.data.vertices.foreach_get("co", d); d = d.reshape(-1, 3)
    np.save(kept, np.r_[key, d.ravel()])
print("DRAPED moved mean %.4f most %.4f z %.3f..%.3f" % (np.linalg.norm(d - verts(g), axis=1).mean(), np.linalg.norm(d - verts(g), axis=1).max(), d[:, 2].min(), d[:, 2].max()))
g.modifiers.remove(cl); d = smooth(d, E, 0.5, 5)
# pulled up out of the belt: it falls over it in a pouch, gathered in folds that die out up the chest
z0 = np.maximum(s[:, 2], flat[:, 2]); trunk = 1 - step(0.10, 0.17, np.maximum(0, np.abs(flat[:, 0]) - 0.02)) * step(up_(0.80), up_(0.86), z0)
pouch = step(WAIST - 0.012, WAIST + 0.016, z0) * (1 - step(up_(0.685), up_(0.80), z0)) * trunk
th_ = np.arctan2(d[:, 1], d[:, 0]); up = step(WAIST, WAIST + 0.03, z0) * (1 - step(up_(0.70), up_(0.87), z0)) * trunk
fold = 0.5 * np.sin(11 * th_ + 0.7 + 6 * (z0 - 0.72)) + 0.35 * np.sin(17 * th_ + 2.0 - 9 * (z0 - 0.72)) + 0.3 * np.sin(6 * th_ + 4.1)
# hung straight: from the chest and the shoulder blades to the belt, over the hollows between; the sleeves the same, from the
# shoulder's round to their mouths, not drawn in under it
def hang(tr, ang, t, r, t0, t1, floor, slope=None, NA=48, NT=40):
    A_ = ((ang / (2 * math.pi)) % 1 * NA).astype(int) % NA; K = np.clip(((t - t0) / (t1 - t0) * NT).astype(int), 0, NT - 1); R = np.zeros((NT, NA))
    np.maximum.at(R, (K[tr], A_[tr]), r[tr])
    for k in range(NT):      # (an angle with no cloth in it: its neighbours')
        have = np.nonzero(R[k] > 0)[0]
        if len(have): R[k] = np.interp(np.arange(NA), have, R[k][have], period=NA)
    if floor is not None: R[0] = floor((np.arange(NA) + 0.5) / NA * 2 * math.pi)
    for _ in range(2): R = np.maximum(R, np.array([ring(q, 2) for q in R]))
    if slope is not None:
        for k in range(1, NT): R[k] = np.maximum(R[k], R[k - 1] - slope * (t1 - t0) / NT)
    else:
        for a__ in range(NA):      # (the tightest line from the belt to the chest that stays outside)
            pts = []
            for k in range(NT):
                while len(pts) > 1 and (pts[-1][1] - pts[-2][1]) * (k - pts[-1][0]) <= (R[k, a__] - pts[-1][1]) * (pts[-1][0] - pts[-2][0]): pts.pop()
                pts.append((k, R[k, a__]))
            R[:, a__] = np.interp(np.arange(NT), [p[0] for p in pts], [p[1] for p in pts])
    for _ in range(2): R = np.array([ring(q, 1) for q in R])
    fa = (ang / (2 * math.pi)) % 1 * NA - 0.5; ft = np.clip((t - t0) / (t1 - t0) * NT - 0.5, 0, NT - 1.001)
    a0 = np.floor(fa).astype(int); wa = fa - a0; k0 = ft.astype(int); wt = ft - k0; a1 = (a0 + 1) % NA; a0 = a0 % NA
    return (R[k0, a0] * (1 - wa) + R[k0, a1] * wa) * (1 - wt) + (R[k0 + 1, a0] * (1 - wa) + R[k0 + 1, a1] * wa) * wt
ZT = up_(0.885); r_now = np.hypot(d[:, 0], d[:, 1]); inb = (np.abs(flat[:, 0]) < 0.115) & (z0 < ZT)
want = hang(inb, th_, z0, r_now, WAIST, ZT, lambda q: line((q + math.pi) % (2 * math.pi) - math.pi) + 0.004)
wt_ = step(WAIST, WAIST + 0.012, z0) * (1 - step(ZT - 0.03, ZT, z0)) * (1 - step(0.095, 0.135, np.abs(flat[:, 0])))
grow = (want - r_now) * wt_; grow = np.where(grow > 0, grow, grow * 0.8); d[:, 0] += np.cos(th_) * grow; d[:, 1] += np.sin(th_) * grow
for sd, sg in (("Left", 1), ("Right", -1)):
    a_, b_ = DJ[sd + "Arm"], DJ[sd + "ForeArm"]; ax_ = (b_ - a_) / np.linalg.norm(b_ - a_); q1 = np.cross(ax_, (0, 1, 0)); q1 /= np.linalg.norm(q1); q2 = np.cross(ax_, q1)
    rel = d - a_; t_ = rel @ ax_; x1, x2 = rel @ q1, rel @ q2; r_s = np.hypot(x1, x2); an_ = np.arctan2(x2, x1); on = flat[:, 0] * sg > 0.135
    T1 = SLEEVE + 0.03 - Jn[sd + "Arm"][0] * sg
    want = hang(on, an_, t_, r_s, 0.004, T1, None, 0.16)
    outw = 0.6 + 0.4 * np.clip((x1 * q1[0] + x2 * q2[0]) / np.maximum(r_s, 1e-6) * sg, -1, 1)      # (less towards his side)
    k_ = np.maximum(want - r_s, 0) * step(0.135, 0.165, flat[:, 0] * sg) * outw; m_ = k_ / np.maximum(r_s, 1e-6)
    d += (np.outer(x1, q1) + np.outer(x2, q2)) * m_[:, None]
d = smooth(d, E, 0.5 * (1 - edge) * step(WAIST, WAIST + 0.02, z0), 14)
th_ = np.arctan2(d[:, 1], d[:, 0])
o_ = 0.0065 * pouch * (1 + 0.5 * fold) + 0.0022 * up * fold
d[:, 0] += np.cos(th_) * o_; d[:, 1] += np.sin(th_) * o_; d[:, 2] -= 0.010 * pouch
d = smooth(d, E, 0.5, 2); setv(g, d)
# how far into a fold each point is: painted darker
sm = smooth(d, E, 0.5, 30); g.data.update()
N = np.empty(len(d) * 3); g.data.vertices.foreach_get("normal", N); N = N.reshape(-1, 3)
deep = ((sm - d) * N).sum(1); shade = np.clip(1 - np.clip(deep / 0.004, 0, 1) * 0.6, 0.4, 1)

# ---- thinned out, cut along its edges
g.vertex_groups.clear()
at = g.data.attributes.new("shade", 'FLOAT', 'POINT'); at.data.foreach_set("value", shade)
hires = verts(g).copy(); HW, HS, HF = W.copy(), shade.copy(), flat.copy()
dm = g.modifiers.new("dec", "DECIMATE"); dm.ratio = min(1, 9500 / len(g.data.polygons)); vn = g.vertex_groups.new(name="thin"); nk_ = 1 - step(0.032, 0.05, neck_d(flat))     # (the neck keeps its fine mesh: its border follows a curve)
for i, w in enumerate(1 - nk_): vn.add([i], float(w), 'REPLACE')
dm.vertex_group = "thin"; activate(g); bpy.ops.object.modifier_apply(modifier="dec"); g.vertex_groups.clear()
from mathutils import kdtree
kd = kdtree.KDTree(len(hires))
for i, p in enumerate(hires): kd.insert(p, i)
kd.balance()
c = verts(g); idx = [kd.find_n(p, 4) for p in c]
def blend(X): return np.array([sum(X[i] / (dd + 1e-4) for _, i, dd in q) / sum(1 / (dd + 1e-4) for _, i, dd in q) for q in idx])
W, shade, flat = blend(HW), blend(HS), smooth(blend(HF), edges(g), 0.5, 4)
# the sleeves clear of the arm all round, more towards their mouths; the neck's border laid on the shoulders
slv = 0.005 + 0.011 * step(0.15, 0.21, np.abs(flat[:, 0])); col = 1 - step(0.0, 0.045, neck_d(flat))
for i in range(len(c)):
    if abs(flat[i, 0]) < 0.14 and col[i] <= 0: continue
    p, nn, _, d_ = bv.find_nearest(Vector(c[i])); h = (Vector(c[i]) - p).dot(nn)
    if abs(flat[i, 0]) >= 0.14 and h < slv[i]: c[i] = np.array(p + nn * slv[i])
    elif col[i] > 0: c[i] = c[i] * (1 - col[i]) + np.array(p + nn * 0.0045) * col[i]
setv(g, c); c = smooth(c, edges(g), 0.4 * (np.abs(flat[:, 0]) > 0.15), 2); c = smooth(c, edges(g), 0.5 * (1 - step(0.02, 0.05, neck_d(flat))), 12)
print("NECK", int((neck_d(flat) < 0.03).sum()), "points of", len(c))
for i in np.nonzero(neck_d(flat) < 0.05)[0]:      # (clear of the skin still)
    p, nn, _, d_ = bv.find_nearest(Vector(c[i])); h = (Vector(c[i]) - p).dot(nn)
    if h < 0.003: c[i] = np.array(p + nn * 0.003)
setv(g, c)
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
T, _ = clip(T, lambda p: neck_d(p)); T, _ = clip(T, lambda p: SLEEVE - np.abs(p[:, 0])); T, _ = clip(T, lambda p: np.where(np.abs(p[:, 0]) < 0.16, p[:, 2] - BELT_LO - 0.012, 1.0))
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
# (its keys by the length of its middle, not by the angle: the scoop in front is the longest part)
nf_ = np.array([p[4:7] for p in V]); mid_ = np.abs(neck_d(nf_) - TRIM * 0.45) < TRIM * 0.2; na_ = (np.arctan2(nf_[:, 1] - NECK[3], nf_[:, 0]) / (2 * math.pi)) % 1
bins = [np.array(V)[mid_ & ((na_ * 40).astype(int) == k), :3] for k in range(40)]; kk = [k for k in range(40) if len(bins[k])]
ring_ = np.array([bins[k].mean(0) for k in kk]); aa = np.array([na_[mid_ & ((na_ * 40).astype(int) == k)].mean() for k in kk]); sg_ = np.linalg.norm(np.roll(ring_, -1, 0) - ring_, axis=1); cum = np.r_[0, np.cumsum(sg_)]
NKEY = int(round(cum[-1] / 0.036)); print("NECK border", round(float(cum[-1]), 3), "keys", NKEY)
def nu(p): a__ = (math.atan2(p[1] - NECK[3], p[0]) / (2 * math.pi)) % 1; return float(np.interp(a__ if a__ >= aa[0] else a__ + 1, np.r_[aa, aa[0] + 1], cum / cum[-1])) % 1
band(neckT, nu, lambda p: nd(p) / (TRIM * 0.9), NKEY / 24, "n")   # (whole keys round: the border's material has 12 pairs to a turn)
for sg in (1, -1):
    ay, az = J["LeftArm"].y, J["LeftArm"].z
    band([t for t in slvT if VA[t[0], 4] * sg > 0], lambda p: (math.atan2(p[2] - az, (p[1] - ay) * sg) / (2 * math.pi)) % 1, lambda p: (SLEEVE - abs(p[0])) / TRIM, 5 / 12, "s%d" % sg)
print("TUNIC", len(P), "verts", len(TC), "cloth", len(TT), "border tris")

# ---- the skirt: rows of points from inside the belt down to the hem, out of it as wide as the hips, in soft folds
COLS, zs = 40, [0.695, 0.684, 0.672, 0.660, 0.648, 0.633, 0.615, 0.596, 0.574] + list(np.linspace(0.55, HEM + TRIM, 7)) + [HEM]
TH = [2 * math.pi * i / COLS for i in range(COLS)]   # 0: its right, a quarter on: the front (Unity +x, +z)
belt = line([(th + math.pi + math.pi) % (2 * math.pi) - math.pi for th in TH]) - 0.0045     # (its columns run from the body's right)
Sk = []; was = None
for r_, z in enumerate(zs):
    if z >= 0.660: rr = belt.copy()
    else:
        near = np.max([[radius(q, th + math.pi) for th in TH] for q in (z - 0.008, z, z + 0.008)], axis=0)
        for _ in range(3): near = np.maximum(near, ring(near, 2))      # (drawn over the body's hollows, not into them)
        rr = np.maximum(ring(near, 3) + (0.006 if z > 0.64 else 0.010 if z > 0.60 else 0.013), was + (zs[r_ - 1] - z) * 0.045)
        rr = ring(rr, 2)
    was = rr; amp = 0.0045 * float(step(0.64, 0.50, z))
    for i, th in enumerate(TH):
        w = math.sin(th * 8 + 0.6) + 0.45 * math.sin(th * 5 + 2.1); r = rr[i] + amp * w
        Sk.append((-math.cos(th) * r, -math.sin(th) * r - 0.002, z))

U = lambda p: [round(float(-p[0]), 5), round(float(p[2]), 5), round(float(-p[1]), 5)]
bi, bw = [], []
for w in WW:
    o = np.argsort(-w)[:4]; tt = w[o].sum(); bi += [int(x) for x in o]; bw += [round(float(w[x] / tt), 4) for x in o]
# which of the body's triangles it covers (not drawn under it)
BP = np.array(body["positions"]).reshape(-1, 3); BP = np.c_[-BP[:, 0], -BP[:, 2], BP[:, 1]]
BWt = np.zeros((len(BP), NB)); np.add.at(BWt, (np.repeat(np.arange(len(BP)), 4), np.array(body["bones"])), np.array(body["weights"]))
B = arms_out(BP, BWt)
inside = (B[:, 2] > 0.590) & (np.abs(B[:, 0]) < SLEEVE - 0.050) & (neck_d(B) > 0.020) & ((BP[:, 2] < NECK_TOP + 0.03) | (np.abs(B[:, 0]) > 0.09))
PV = verts(proxy)
bt = np.array(body["triangles"]).reshape(-1, 3); hidden = np.nonzero(inside[bt].all(1))[0]

# the thighs as the cloth meets them: round shapes from the hip to the knee, each slice's own middle and size
LEGC = []
for sd, sg in (("Left", 1), ("Right", -1)):
    hj, kj = Jn[sd + "Leg"], Jn[sd + "Shin"]; q_ = []
    for t_ in (0.06, 0.28, 0.52, 0.78, 1.0):
        c_ = hj + (kj - hj) * t_; s_ = PV[(np.abs(PV[:, 2] - c_[2]) < 0.008) & (PV[:, 0] * sg > 0.004) & (PV[:, 0] * sg < 0.19)]
        y0, y1, xo = np.percentile(s_[:, 1], 1), np.percentile(s_[:, 1], 99), (s_[:, 0] * sg).max()
        r_ = (y1 - y0) / 2; q_.append((sg * (xo - r_), (y0 + y1) / 2, c_[2], r_))     # (its outer side met, its depth whole)
    for a_, b_ in zip(q_, q_[1:]): LEGC += [a_, b_]
print("THIGHS", [[round(float(x), 3) for x in q] for q in LEGC[:8]])

# ---- the gear: pieces laid on the body, each with a thickness and the body's own weights under it
WPx = group_weights(proxy); PC = verts(proxy); pk = kdtree.KDTree(len(PC))
for i, p in enumerate(PC): pk.insert(p, i)
pk.balance()
GEAR = []
class Piece:
    def __init__(s, name): s.name, s.P, s.T, s.UV, s.SH, s.rigid = name, [], [], [], [], None; GEAR.append(s)
    def v(s, p, uv=(0, 0), sh=1.0): s.P.append(np.array(p, float)); s.UV.append(uv); s.SH.append(sh); return len(s.P) - 1
    def grid(s, G, uvs, sh, closed):      # rows of points: quads between them, outside to the left of row order (fixed below)
        n = len(G[0]); I = [[s.v(G[j][i % n], uvs(j, i), sh[j]) for i in range(n + (1 if closed else 0))] for j in range(len(G))]
        out_ = []
        for j in range(len(G) - 1):
            for i in range(len(I[0]) - 1):
                q = (I[j][i], I[j][i + 1], I[j + 1][i + 1], I[j + 1][i]); out_ += [(q[0], q[1], q[2]), (q[0], q[2], q[3])]
        return out_
    def add(s, tris, centre):             # wound so they face away from centre(point)
        for t_ in tris:
            a_, b_, c_ = (s.P[i] for i in t_); nn = np.cross(b_ - a_, c_ - a_)
            if np.linalg.norm(nn) < 1e-12: continue
            s.T.append(t_ if nn @ ((a_ + b_ + c_) / 3 - centre((a_ + b_ + c_) / 3)) > 0 else (t_[0], t_[2], t_[1]))
def cast(c_, d_, reach=0.09):             # the body's surface out from c_ along d_, met from outside
    d_ = Vector(d_).normalized(); h = bv.ray_cast(Vector(c_) + d_ * reach, -d_, reach * 1.2)
    return np.array(h[0]) if h[0] else None
def strap(pc, centres, dirs, sides, half, thick=0.0034, closed=False, reach=0.09):
    """a ribbon: at each step the body met at both its edges and its middle, a thickness over it"""
    rows = [[], [], [], [], []]
    for c_, d_, w_ in zip(centres, dirs, sides):
        c_, d_, w_ = np.array(c_, float), np.array(d_, float), np.array(w_, float); d_ /= np.linalg.norm(d_); w_ /= np.linalg.norm(w_)
        e0, m_, e1 = (cast(c_ + w_ * k * half, d_, reach) for k in (-1, 0, 1))
        if m_ is None or e0 is None or e1 is None: continue
        rm = (m_ - c_) @ d_; r0, r1 = (max((e_ - c_) @ d_, rm - half * 0.9) for e_ in (e0, e1)); r0, r1 = min(r0, rm + half * 0.9), min(r1, rm + half * 0.9); rm = max(rm, (r0 + r1) / 2)
        for k, (w__, r_, o__) in enumerate(((-1, r0, -0.002), (-0.93, r0, thick * 0.8), (0, rm, thick), (0.93, r1, thick * 0.8), (1, r1, -0.002))): rows[k].append(c_ + w_ * half * w__ + d_ * (r_ + o__))
    n = len(rows[0]); L = np.r_[0, np.cumsum([np.linalg.norm(rows[2][i + 1] - rows[2][i]) for i in range(n - 1)])] if n > 1 else [0]
    if n < 2: return
    if closed: L = np.r_[L, L[-1] + np.linalg.norm(rows[2][0] - rows[2][-1])]
    tr_ = pc.grid(rows, lambda j, i: (float(L[i]) * 3.4, j * half * 1.7), [0.55, 0.95, 1.0, 0.95, 0.55], closed)
    mids = np.array(rows[2]); ds = np.array([np.array(d_, float) / np.linalg.norm(d_) for d_ in dirs])[:n] if n == len(dirs) else None
    cen_ = np.array([c_ for c_ in centres], float)
    pc.add(tr_, lambda p: p - (lambda i: np.array(dirs[i], float))(int(np.argmin(np.linalg.norm(cen_ + 0 - p, axis=1) if ds is None else np.linalg.norm(mids - p, axis=1)))))

# the belt: round the waistline, its edges rolled, a bronze plate in front
bl = Piece("belt"); bl.rigid = "Hips"
prof = [(BELT_LO + 0.002, -0.006, .5), (BELT_LO, 0.0015, .8), (BELT_LO + 0.003, 0.0045, 1), (BELT_LO + 0.008, 0.003, .85), ((BELT_LO + BELT_HI) / 2, 0.0036, 1), (BELT_HI - 0.008, 0.003, .85), (BELT_HI - 0.003, 0.0045, 1), (BELT_HI, 0.0015, .8), (BELT_HI - 0.002, -0.006, .5)]
BT = [2 * math.pi * i / 48 - math.pi for i in range(48)]; lr = line(BT)
G_ = [[(math.cos(th) * (lr[i] + o_), math.sin(th) * (lr[i] + o_) - 0.002, z) for i, th in enumerate(BT)] for z, o_, _ in prof]
zm = (BELT_LO + BELT_HI) / 2
bl.add(bl.grid([[np.array(p) for p in r_] for r_ in G_], lambda j, i: (i / 48 * 2.6, j * 0.02), [p[2] for p in prof], True), lambda p: np.array([p[0] * 0.8, p[1] * 0.8, zm]))
bk = Piece("buckle"); bk.rigid = "Hips"
def plate(hw, hh, o0, o1, n=20):     # a rounded plate lying on the belt's front
    def at(k, s_, o_):
        q = 2 * math.pi * k / n; cx, cz = (abs(math.cos(q)) ** 0.5 * math.copysign(1, math.cos(q)), abs(math.sin(q)) ** 0.5 * math.copysign(1, math.sin(q)))
        th = -math.pi / 2 + cx * hw * s_ / float(line([-math.pi / 2])[0]); r_ = float(line([th])[0]) + o_
        return np.array([math.cos(th) * r_, math.sin(th) * r_ - 0.002, zm + cz * hh * s_])
    rows = [[at(k, s_, o_) for k in range(n)] for s_, o_ in ((1, o0), (1, o1), (0.86, o1 + 0.0012), (0.74, o1 - 0.0008), (0.30, o1 - 0.0002), (0.24, o1 + 0.0026), (0.02, o1 + 0.0036))]
    bk.add(bk.grid(rows, lambda j, i: (i / n * 0.5, j * 0.05), [.6, .95, 1, .7, .85, 1, 1], True), lambda p: np.array([0, 0.05, zm]))
plate(0.024, 0.0235, 0.002, 0.0062)

# the sandals: a sole round the foot's outline, straps over it, laces crossing up the calf
def side_mid(sg, z, lo=0.02, hi=0.2):
    s_ = PC[(np.abs(PC[:, 2] - z) < 0.006) & (PC[:, 0] * sg > lo) & (PC[:, 0] * sg < hi)]
    return (s_[:, 0].max() + s_[:, 0].min()) / 2, (s_[:, 1].max() + s_[:, 1].min()) / 2
for sd, sg in (("Left", 1), ("Right", -1)):
    sn = Piece("sandal" + sd); F_ = Jn[sd + "Foot"]; fx, fy = F_[0], F_[1]
    ft = PC[(PC[:, 2] < 0.034) & (PC[:, 0] * sg > 0)]; toe = ft[:, 1].min(); heel = ft[:, 1].max()
    # the sole: the outline from the middle of the foot out, farthest in each direction, drawn round
    yc = (toe + heel) / 2; st_ = ft[np.abs(ft[:, 1] - yc) < 0.02]; xc = (st_[:, 0].max() + st_[:, 0].min()) / 2; m_ = np.array([xc, yc])
    n = 36; dv = np.array([[math.cos(2 * math.pi * k / n), math.sin(2 * math.pi * k / n)] for k in range(n)])
    sup = ((ft[:, :2] - m_) @ dv.T).max(0) + 0.0045      # (its hull, by the lines that hold it)
    out_ = [min(sup[j] / max(dv[k] @ dv[j], 1e-6) for j in range(n) if dv[k] @ dv[j] > 0.05) for k in range(n)]; out_ = np.maximum(ring(out_, 1), out_) + 0.0012
    R_ = [[np.array([*(m_ + dv[k] * out_[k] * s_), z]) for k in range(n)] for s_, z in ((0.6, 0.0006), (0.985, 0.0006), (1.0, 0.004), (0.99, 0.0105), (0.90, 0.0115))]
    sn.add(sn.grid(R_, lambda j, i: (i / n * 1.6, j * 0.02), [.4, .5, .7, .85, .6], True), lambda p: np.array([xc + (p[0] - xc) * 0.6, yc + (p[1] - yc) * 0.6, 0.005]))
    L_ = toe - fy          # (forwards: negative)
    def fx_at(y):
        s_ = PC[(np.abs(PC[:, 1] - y) < 0.006) & (PC[:, 2] < 0.03) & (PC[:, 0] * sg > 0)]; return (s_[:, 0].max() + s_[:, 0].min()) / 2
    A_ = np.linspace(-0.06, math.pi + 0.06, 15)
    def over(y0, y1, half):   # over the foot from one side of the sole to the other, from y0 to y1 along it
        ys = [fy + L_ * (y0 + (y1 - y0) * min(1, max(0, q / math.pi))) for q in A_]; cs = [(fx_at(y), y, 0.010) for y in ys]
        strap(sn, cs, [(math.cos(q), 0, math.sin(q)) for q in A_], [(0, 1, 0)] * len(A_), half, reach=0.075)
    over(0.70, 0.70, 0.0065); over(0.62, 0.36, 0.0048); over(0.36, 0.62, 0.0048)
    ph = np.linspace(0, 2 * math.pi, 25)[:-1]; az = 0.088; ax, ay = side_mid(sg, az)
    strap(sn, [(ax, ay, az)] * 24, [(math.cos(q), math.sin(q), 0) for q in ph], [(0, 0, 1)] * 24, 0.0058, closed=True)
    zs_ = np.linspace(0.010, az, 7)
    for d_, w_ in (((0, 1, 0), (1, 0, 0)), ((1, 0, 0), (0, 1, 0)), ((-1, 0, 0), (0, 1, 0))):
        strap(sn, [(ax, ay, z) for z in zs_], [d_] * 7, [w_] * 7, 0.0046)
    be = np.radians(np.linspace(32, -4, 7))     # up the instep, to the ankle's ring
    strap(sn, [(fx_at(fy + L_ * 0.42), ay + 0.012, 0.052 + 0.036 * k / 6) for k in range(7)], [(0, -math.cos(q), math.sin(q) * 0.2) for q in be], [(1, 0, 0)] * 7, 0.0046, reach=0.12)
    lc = Piece("laces" + sd); z0, z1, turn = az + 0.006, 0.262, 0.112
    for way in (1, -1):
        ts = np.linspace(0, 1, 44); cs, dd = [], []
        for q in ts:
            z = z0 + (z1 - z0) * q; mx, my = side_mid(sg, z); an = -math.pi / 2 + way * 2 * math.pi * (z - z0) / turn; cs.append((mx, my, z)); dd.append((math.cos(an), math.sin(an), 0))
        w_ = [np.cross(d_, np.array([-d_[1] * way, d_[0] * way, turn / (2 * math.pi * 0.034)])) for d_ in dd]
        strap(lc, cs, dd, w_, 0.0040, thick=0.0030 + 0.0008 * (way > 0))
    mx, my = side_mid(sg, z1)
    strap(lc, [(mx, my, z1)] * 24, [(math.cos(q), math.sin(q), 0) for q in ph], [(0, 0, 1)] * 24, 0.0056, thick=0.0042, closed=True)

# the bracer, on the shield's forearm: a cuff of leather, its ends rolled, two thongs round it
br = Piece("bracer"); e_, w_ = DJ["LeftForeArm"], DJ["LeftHand"]; ax_ = (w_ - e_) / np.linalg.norm(w_ - e_); L_ = np.linalg.norm(w_ - e_)
u_ = np.cross(ax_, (0, 1, 0)); u_ /= np.linalg.norm(u_); v_ = np.cross(ax_, u_)
def fore(t_, n=20):
    c_ = e_ + ax_ * L_ * t_; hits = []
    for k in range(n):
        q = 2 * math.pi * k / n; d_ = u_ * math.cos(q) + v_ * math.sin(q); h = cast(c_, d_, 0.06); hits.append(np.linalg.norm(h - c_) if h is not None else np.nan)
    hits = np.array(hits); hits[np.isnan(hits)] = np.nanmean(hits); return c_, ring(hits, 1)
rows, shb = [], []
for t_, o_, s_ in ((0.335, -0.003, .5), (0.33, 0.0035, .8), (0.345, 0.0052, 1), (0.375, 0.0036, .85), (0.48, 0.0036, 1), (0.60, 0.0036, 1), (0.72, 0.0036, 1), (0.835, 0.0036, .85), (0.865, 0.0052, 1), (0.88, 0.0035, .8), (0.875, -0.003, .5)):
    c_, h_ = fore(t_); rows.append([c_ + (u_ * math.cos(2 * math.pi * k / 20) + v_ * math.sin(2 * math.pi * k / 20)) * (h_[k] + o_) for k in range(20)]); shb.append(s_)
br.add(br.grid(rows, lambda j, i: (i / 20 * 0.7, j * 0.05), shb, True), lambda p: e_ + ax_ * (ax_ @ (p - e_)))
gear = []
for g_ in GEAR:
    gb, gw = [], []
    for p in g_.P:
        if g_.rigid: ww = np.zeros(NB); ww[SOMA.index(g_.rigid)] = 1
        else: f__ = pk.find_n(p, 6); ww = sum(WPx[i] / (dd + 1e-3) for _, i, dd in f__); ww = ww / ww.sum()
        o = np.argsort(-ww)[:4]; tt = ww[o].sum(); gb += [int(x) for x in o]; gw += [round(float(ww[x] / tt), 4) for x in o]
    gear.append({"name": g_.name, "positions": [x for p in g_.P for x in U(p)], "uvs": [round(float(x), 4) for q in g_.UV for x in q], "shade": [round(float(x), 3) for x in g_.SH], "bones": gb, "weights": gw, "triangles": [int(i) for t_ in g_.T for i in t_]})
    print("GEAR", g_.name, len(g_.P), "verts", len(g_.T), "tris")
print("COVERS", len(hidden), "of", len(bt), "body triangles")
json.dump({"positions": [x for p in P for x in U(p)], "uvs": [round(float(x), 4) for q in UV for x in q], "shade": [round(float(x), 3) for x in SH],
           "bones": bi, "weights": bw, "triangles": [int(i) for t_ in TC for i in t_], "trim": [int(i) for t_ in TT for i in t_],
           "skirtCols": COLS, "skirtRows": len(zs), "skirtPinned": 4, "skirt": [x for p in Sk for x in U(p)], "hidden": [int(i) for i in hidden], "flaps": [], "tuck": [], "legs": [x for q in LEGC for x in U(q) + [round(float(q[3]), 5)]], "bodyPoints": len(BP), "gear": gear}, open(out, "w"), separators=(",", ":"))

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
    cam = bpy.data.cameras.new("c"); cam.type = 'ORTHO'; cam.ortho_scale = 1.22; co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co
    for g_ in GEAR: obj(g_.name, g_.P, g_.T, (.85, .6, .2, 1) if g_.name == "buckle" else (.22, .11, .05, 1))
    posed.hide_render = False
    for k, yaw in enumerate((0, 40, 90, 180)):
        r = math.radians(yaw); co.location = (4 * math.sin(r), -4 * math.cos(r), 0.57); co.rotation_euler = (math.pi / 2, 0, r)
        sc.render.filepath = "%s_%d.png" % (prev, k); bpy.ops.render.render(write_still=True)
