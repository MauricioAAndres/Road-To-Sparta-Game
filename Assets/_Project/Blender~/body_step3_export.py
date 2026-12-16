"""Step 3: export the low-poly body for the game, its head included (the game puts its hair, beard, brows and
helmets over it, round the head's shape it gets from here), decimates (the head less), maps MPFB's game_engine bones onto the 30 SOMA joints and writes a JSON the game reads from Resources:
positions/normals in Unity axes (x = -bx, y = bz, z = -by: facing +Z, its left on -X), UVs, 4 weights per vertex,
the joints as they sit in this mesh, and a few measures the fitting uses.
    blender -b --python body_step3_export.py -- <out.json> [faces] [head faces share]"""
import bpy, sys, os, json, shutil
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import body_build as bb

args = sys.argv[sys.argv.index("--") + 1:]
out = args[0]; faces = int(args[1]) if len(args) > 1 else 3300   # (the body's, the head's not counted)
HEAD_FACES = int(args[2]) if len(args) > 2 else 1700
bb.clear()
h, rig = bb.make_body()

SOMA = ["Hips", "Spine1", "Spine2", "Chest", "Neck1", "Neck2", "Head", "Jaw", "LeftEye", "RightEye",
        "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand", "LeftHandThumbEnd", "LeftHandMiddleEnd",
        "RightShoulder", "RightArm", "RightForeArm", "RightHand", "RightHandThumbEnd", "RightHandMiddleEnd",
        "LeftLeg", "LeftShin", "LeftFoot", "LeftToeBase", "RightLeg", "RightShin", "RightFoot", "RightToeBase"]
def soma_of(g):
    side = "Left" if g.endswith("_l") else "Right" if g.endswith("_r") else ""
    base = g[:-2] if side else g
    m = {"pelvis": "Hips", "spine_01": "Spine1", "spine_02": "Spine2", "spine_03": "Chest", "neck_01": "Neck1", "head": "Head",
         "clavicle": "Shoulder", "upperarm": "Arm", "lowerarm": "ForeArm", "hand": "Hand", "thigh": "Leg", "calf": "Shin",
         "foot": "Foot", "ball": "ToeBase", "Root": "Hips"}
    if base.split("_")[0] in ("index", "middle", "pinky", "ring", "thumb"): base = "hand"
    if base not in m: return None
    n = (side + m[base]) if side else m[base]
    return SOMA.index(n)

U = lambda v: [-v[0], v[2], -v[1]]
def head(b): return rig.matrix_world @ rig.data.bones[b].head_local
def tail(b): return rig.matrix_world @ rig.data.bones[b].tail_local

# ---- the whole body with its helpers (eyes, mouth joints), for the face's landmarks
import math, bmesh
from mathutils import Vector, kdtree
mask = h.modifiers.get("Hide helpers")
def coords():
    dg = bpy.context.evaluated_depsgraph_get()
    m = h.evaluated_get(dg).to_mesh()
    c = np.array([v.co[:] for v in m.vertices]); h.evaluated_get(dg).to_mesh_clear(); return c
mask.show_viewport = False
full = coords()
mask.show_viewport = True
def group_verts(name):
    gid = h.vertex_groups[name].index
    return [v.index for v in h.data.vertices if any(g.group == gid and g.weight > 0.5 for g in v.groups)]
LM = {}
for side, c in (("Left", "l"), ("Right", "r")):
    eye = full[group_verts("helper-" + c + "-eye")]
    ctr = full[group_verts("joint-" + c + "-eye")].mean(0)
    LM[side + "Eye"] = ctr
    LM[side + "EyeR"] = float(np.percentile(np.linalg.norm(eye - ctr, axis=1), 90))
LM["Mouth"] = full[group_verts("joint-mouth")].mean(0)
print("EYES", LM["LeftEye"], LM["LeftEyeR"], "MOUTH", LM["Mouth"])

# ---- the head editor's sliders: each between two ends made of MPFB targets (the middle is the head as modelled)
root = bb.LocationService.get_mpfb_data("targets")
def both(t, w): return {"l-" + t: w, "r-" + t: w}
MORPHS = {
    "FaceWidth":  ({"head/head-scale-horiz-decr": 0.7}, {"head/head-scale-horiz-incr": 0.7}),
    "FaceShape":  ({"head/head-oval": 0.8}, {"head/head-square": 0.8}),
    "Cheeks":     ({"head/head-fat-decr": 0.8}, {"head/head-fat-incr": 0.8}),
    "Cheekbones": ({"cheek/" + k: w for k, w in both("cheek-bones-decr", 1.0).items()}, {"cheek/" + k: w for k, w in both("cheek-bones-incr", 1.0).items()}),
    "Jaw":        ({"chin/chin-width-decr": 0.8, "chin/chin-bones-decr": 0.8}, {"chin/chin-width-incr": 0.8, "chin/chin-bones-incr": 0.8}),
    "Chin":       ({"chin/chin-prominent-decr": 1.0, "chin/chin-height-decr": 0.5}, {"chin/chin-prominent-incr": 1.0, "chin/chin-height-incr": 0.5}),
    "Nose":       ({"nose/nose-scale-depth-decr": 0.8, "nose/nose-volume-decr": 0.6, "nose/nose-scale-vert-decr": 0.4},
                   {"nose/nose-scale-depth-incr": 0.8, "nose/nose-volume-incr": 0.6, "nose/nose-scale-vert-incr": 0.4}),
    "NoseWidth":  ({"nose/nose-scale-horiz-decr": 1.0, "nose/nose-flaring-decr": 0.5}, {"nose/nose-scale-horiz-incr": 1.0, "nose/nose-flaring-incr": 0.5}),
    "Lips":       ({"mouth/mouth-upperlip-volume-decr": 1.0, "mouth/mouth-lowerlip-volume-decr": 1.0},
                   {"mouth/mouth-upperlip-volume-incr": 1.0, "mouth/mouth-lowerlip-volume-incr": 1.0}),
    "Ears":       ({"ears/" + k: w for k, w in both("ear-scale-decr", 1.0).items()}, {"ears/" + k: w for k, w in both("ear-scale-incr", 1.0).items()}),
}
def masked():
    dg = bpy.context.evaluated_depsgraph_get()
    m = h.evaluated_get(dg).to_mesh()
    c = np.array([v.co[:] for v in m.vertices]); h.evaluated_get(dg).to_mesh_clear(); return c
base = masked()
morph = {}
for name, ends in MORPHS.items():
    morph[name] = []
    for targets in ends:
        keys = []
        for t, w in targets.items():
            bb.TargetService.load_target(h, os.path.join(root, t + ".target.gz"), weight=w)
            keys.append(h.data.shape_keys.key_blocks[-1])
        morph[name].append(masked() - base)
        for k in keys: k.value = 0.0
    print("MORPH", name, round(float(np.abs(morph[name][0]).max()), 4), round(float(np.abs(morph[name][1]).max()), 4))

# ---- a baked copy, decimated: the head kept finer
dg = bpy.context.evaluated_depsgraph_get()
me = bpy.data.meshes.new_from_object(h.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
low = bpy.data.objects.new("Body_Low", me); bpy.context.scene.collection.objects.link(low)
names = {g.index: g.name for g in h.vertex_groups}
for i, n in names.items():
    if low.vertex_groups.get(n) is None: low.vertex_groups.new(name=n)
gi = {g.name: g.index for g in low.vertex_groups}
hz = head("head").z
hb = np.array([v.co[:] for v in me.vertices])
wHead = np.zeros(len(me.vertices))
for v in me.vertices:
    for g in v.groups:
        if g.group == gi["head"]: wHead[v.index] = g.weight
# the head: everything the head bone moves, the jaw and chin too (they hang down to the neck's base)
keep = low.vertex_groups.new(name="keep_detail")
for v in me.vertices:
    if wHead[v.index] > 0.05 or v.co.z > hz: keep.add([v.index], 1.0, "REPLACE")

# ---- the head's shape for the hair, beard and helmets: its surface smoothed (no nose, lips or ears), as a radius
# round the head's upright axis by height (chin 0 .. crown 1) and angle (0 its right, 90 the front)
isH = (wHead > 0.5) | (hb[:, 2] > hz)
# (the nose, ears and lips left out: the vertices their MPFB targets move)
feat = np.zeros(len(base), bool)
for nm in ("Nose", "NoseWidth", "Lips", "Ears"):
    for dlt in morph[nm]: feat |= np.linalg.norm(dlt, axis=1) > 1.5e-3
for t in ("ears/l-ear-scale-incr", "ears/r-ear-scale-incr", "ears/l-ear-flap-incr", "ears/r-ear-flap-incr",
          "mouth/mouth-scale-horiz-incr", "mouth/mouth-scale-depth-incr", "mouth/mouth-upperlip-volume-incr", "mouth/mouth-lowerlip-volume-incr"):
    bb.TargetService.load_target(h, os.path.join(root, t + ".target.gz"), weight=1.0)
    feat |= np.linalg.norm(masked() - base, axis=1) > 2.5e-3
    h.data.shape_keys.key_blocks[-1].value = 0.0
print("FEATURES", int((feat & isH).sum()), "of", int(isH.sum()))
Hu = np.array([U(p) for p in hb[isH]])
Su = np.array([U(p) for p in hb[isH & ~feat]])
chinY = float(Hu[:, 1].min()); topY = float(Hu[:, 1].max())
mid = Su[np.abs(Su[:, 1] - (chinY + 0.55 * (topY - chinY))) < 0.01]
axisZ = float((mid[:, 2].max() + mid[:, 2].min()) / 2)
ROWS, COLS = 16, 24
def polar(P):
    t = (P[:, 1] - chinY) / (topY - chinY)
    a = np.degrees(np.arctan2(P[:, 2] - axisZ, P[:, 0])) % 360
    r = np.hypot(P[:, 0], P[:, 2] - axisZ)
    return t, a, r
ts, as_, rs = polar(Su)
outer = rs > 0.045   # (not the inside of the mouth or the nostrils)
ts, as_, rs = ts[outer], as_[outer], rs[outer]
env = np.full((ROWS, COLS), np.nan)
for i in range(ROWS):
    tt = i / (ROWS - 1)
    for j in range(COLS):
        aa = j * 360 / COLS
        da = np.abs((as_ - aa + 180) % 360 - 180)
        sel = (np.abs(ts - tt) < 0.5 / (ROWS - 1) + 0.01) & (da < 180 / COLS + 3)
        if sel.sum() >= 2: env[i, j] = np.percentile(rs[sel], 95 if tt < 0.5 else 100)   # (the skull: all of it under the hair)
for _ in range(COLS):   # empty cells (low at the back, where the neck is): from their neighbours
    for i in range(ROWS):
        for j in range(COLS):
            if np.isnan(env[i, j]):
                nb = [env[i, (j - 1) % COLS], env[i, (j + 1) % COLS]] + ([env[i + 1, j]] if i + 1 < ROWS else [])
                nb = [x for x in nb if not np.isnan(x)]
                if nb: env[i, j] = np.mean(nb)
env = np.nan_to_num(env, nan=0.05)
env[ROWS - 1, :] = 0.0   # (the crown: a point, the hair closes over it)
print("HEAD chin", chinY, "top", topY, "axisZ", axisZ, "env max", env.max())

# two passes, each with the other part locked (a vertex group locks what it holds): the body, then the head
bpy.context.view_layer.objects.active = low
for o in bpy.data.objects: o.select_set(o == low)
nHead = sum(1 for p in me.polygons if all(isH[i] or hb[i, 2] > hz for i in p.vertices))
for part, n_keep, n_part in (("body", nHead, faces), ("head", faces, HEAD_FACES)):
    d = low.modifiers.new("dec", "DECIMATE")
    d.ratio = min(1.0, (n_keep + n_part) / len(low.data.polygons))
    d.vertex_group = "keep_detail"; d.invert_vertex_group = part == "body"   # (inverted: what the group holds is kept)
    bpy.ops.object.modifier_apply(modifier=d.name)
    print("PASS", part, len(low.data.polygons), "faces")
me = low.data
me.calc_loop_triangles()
print("LOW", len(me.vertices), "verts", len(me.loop_triangles), "tris")

# ---- weights per mesh vertex
gmap = {g.index: soma_of(g.name) for g in low.vertex_groups}
W = []
for v in me.vertices:
    acc = {}
    for g in v.groups:
        s = gmap.get(g.group)
        if s is not None and g.weight > 0: acc[s] = acc.get(s, 0) + g.weight
    top = sorted(acc.items(), key=lambda kv: -kv[1])[:4]
    tot = sum(w for _, w in top) or 1
    W.append([(s, w / tot) for s, w in top] or [(0, 1.0)])

# ---- split at UV seams
uv = me.uv_layers.active.data
key = {}; P, UV, BI, BWt, T, SRC = [], [], [], [], [], []
for t in me.loop_triangles:
    idx = []
    for li in t.loops:
        vi = me.loops[li].vertex_index; u = uv[li].uv
        k = (vi, round(u.x, 5), round(u.y, 5))
        if k not in key:
            key[k] = len(P) // 3; P += U(me.vertices[vi].co); UV += [u.x, u.y]; SRC.append(vi)
            ws = W[vi] + [(0, 0.0)] * (4 - len(W[vi]))
            BI += [s for s, _ in ws]; BWt += [round(w, 4) for _, w in ws]
        idx.append(key[k])
    T += idx
print("EXPORT", len(P) // 3, "verts", len(T) // 3, "tris")

# ---- the joints as they sit in this mesh (Unity axes)
J = {"Hips": head("pelvis"), "Spine1": head("spine_01"), "Spine2": head("spine_02"), "Chest": head("spine_03"),
     "Neck1": head("neck_01"), "Head": head("head"), "HeadTop": tail("head")}
for s, c in (("Left", "l"), ("Right", "r")):
    J.update({s + "Shoulder": head("clavicle_" + c), s + "Arm": head("upperarm_" + c), s + "ForeArm": head("lowerarm_" + c),
              s + "Hand": head("hand_" + c), s + "HandMiddleEnd": tail("middle_03_" + c), s + "Leg": head("thigh_" + c),
              s + "Shin": head("calf_" + c), s + "Foot": head("foot_" + c), s + "ToeBase": head("ball_" + c), s + "ToeEnd": tail("ball_" + c)})
J = {k: [round(x, 5) for x in U(v)] for k, v in J.items()}
J["Neck2"] = [(a + b) / 2 for a, b in zip(J["Neck1"], J["Head"])]
# a few widths: the neck's radius half way up it, from the high-res body
co = np.array([v.co[:] for v in h.data.vertices])
nz = (head("neck_01").z + hz) / 2
ring = co[np.abs(co[:, 2] - nz) < 0.008]
ring = ring[np.hypot(ring[:, 0], ring[:, 1] - head("neck_01").y) < 0.09]
neckR = float(np.mean(np.hypot(ring[:, 0], ring[:, 1] - head("neck_01").y))) if len(ring) else 0.06
data = {"height": round(float(h.dimensions.z), 4), "neckR": round(neckR, 4), "jointNames": list(J.keys()),
        "joints": [c for k in J for c in J[k]], "positions": [round(x, 5) for x in P], "uvs": [round(x, 5) for x in UV],
        "bones": BI, "weights": BWt, "triangles": T}

# ---- the head's extras (Unity axes)
kd = kdtree.KDTree(len(base))
for i, p in enumerate(base): kd.insert(p, i)
kd.balance()
near = [kd.find(me.vertices[vi].co)[1] for vi in SRC]   # (each exported vertex's on the full mesh)
mIdx, mStart, mLo, mHi = [], [], [], []
for name in MORPHS:
    mStart.append(len(mIdx))
    lo, hi = morph[name]
    for e, bi in enumerate(near):
        if max(np.abs(lo[bi]).max(), np.abs(hi[bi]).max()) > 1e-5:
            mIdx.append(e); mLo += [round(x, 5) for x in U(lo[bi])]; mHi += [round(x, 5) for x in U(hi[bi])]
mStart.append(len(mIdx))
# the skull, for the hair's outline (the game works it out again on the head it makes): head, not nose, lips or ears
skull = [e for e, bi in enumerate(near) if isH[bi] and not feat[bi]]
def front_point(x0, y0, y1, dx=0.012):
    sel = Hu[(np.abs(Hu[:, 0] - x0) < dx) & (Hu[:, 1] > y0) & (Hu[:, 1] < y1)]
    return sel[np.argmax(sel[:, 2])].tolist()
marks = {}
for side in ("Left", "Right"):
    e = U(LM[side + "Eye"])
    marks[side + "Eye"] = [round(x, 5) for x in e]
    marks[side + "Brow"] = [round(x, 5) for x in front_point(e[0], e[1] + 0.014, e[1] + 0.032)]
# the scar's place: the skin by the outer corner of the left eye (its left is -x)
e = U(LM["LeftEye"])
marks["LeftScar"] = [round(x, 5) for x in front_point(e[0] - 0.02, e[1] - 0.006, e[1] + 0.01, 0.005)]
m = U(LM["Mouth"])
marks["Mouth"] = [round(x, 5) for x in front_point(m[0], m[1] - 0.005, m[1] + 0.005, 0.006)]
# the eyes: a low ball each, its front (the iris and pupil) dark, the rest white
EP, ET, ES = [], [], []
RINGS, SEGS = 16, 12   # (the front ring the pupil, 11 degrees round; the next two the brown iris, to 34: about the eye's opening tall, the white at its sides)
for side in ("Left", "Right"):
    # (a little forward of the socket's middle: the ball fills the opening between the lids, the white shows)
    c = np.array(U(LM[side + "Eye"])) + np.array([0.0, 0.0, 0.0013]); r = LM[side + "EyeR"]
    b0 = len(EP) // 3
    for i in range(RINGS + 1):
        ph = math.pi * i / RINGS
        for j in range(SEGS):
            th = 2 * math.pi * j / SEGS
            p = c + r * np.array([math.sin(ph) * math.cos(th), math.sin(ph) * math.sin(th), math.cos(ph)])
            EP += [round(float(x), 5) for x in p]
    for i in range(RINGS):
        for j in range(SEGS):
            a0 = b0 + i * SEGS + j; a1 = b0 + i * SEGS + (j + 1) % SEGS
            c0 = a0 + SEGS; c1 = a1 + SEGS
            dark = 1 if i == 0 else 2 if i <= 2 else 0
            ET += [a0, a1, c1, a0, c1, c0]; ES += [dark, dark]
# the landmarks move with the sliders too: each as the full mesh's vertex nearest it
markLo, markHi = [], []
for name in MORPHS:
    lo, hi = morph[name]
    for k in marks:
        x, y, z = marks[k]; bi = kd.find((-x, -z, y))[1]
        markLo += [round(v, 5) for v in U(lo[bi])]; markHi += [round(v, 5) for v in U(hi[bi])]
data.update({"headChinY": round(chinY, 5), "headTopY": round(topY, 5), "headAxisZ": round(axisZ, 5),
             "headRows": ROWS, "headCols": COLS, "headEnv": [round(float(x), 5) for x in env.flatten()],
             "markNames": list(marks.keys()), "marks": [c for k in marks for c in marks[k]],
             "eyePositions": EP, "eyeTriangles": ET, "eyeSubs": ES,
             "morphNames": list(MORPHS.keys()), "morphStart": mStart, "morphIdx": mIdx, "morphLo": mLo, "morphHi": mHi,
             "markLo": markLo, "markHi": markHi, "skullIdx": skull})
os.makedirs(os.path.dirname(out), exist_ok=True)
with open(out, "w") as f: json.dump(data, f, separators=(",", ":"))
print("WROTE", out, os.path.getsize(out), "bytes; neckR", round(neckR, 4), "height", data["height"])
