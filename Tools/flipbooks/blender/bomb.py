"""Tamsin's round iron charge (Countdown) and the cord of Short Fuse, rendered in parts, so the game can lay them together:

  0          the bomb, a cut-out: iron ball, brass neck, a dark dial in a brass ring (the game writes the moves left on it)
  1, 2       the heat in its cracks alone, two beats, bright on nothing (the lit picture minus the cold one)
  3 to 8     the fuse alone, one to six parts long: two parts are one move, a red band every second part
  9 to 11    the spark at the lit end, bright on nothing
  12 to 15   Short Fuse: a ring of cord round a gem, whole, then burnt down to three quarters, a half and a quarter

    blender -b --python bomb.py -- [raw folder] [out folder]      renders and packs flip-bomb.png (4 x 4 cells of 160 x 192)
"""
import bpy, math, os, random, sys
import numpy as np
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
HERE = os.path.dirname(os.path.abspath(__file__))
RAW = args[0] if args else os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "vfx-3", "bomb")
OUT = os.path.abspath(args[1] if len(args) > 1 else os.path.join(HERE, "..", "..", "..", "Assets", "Heroes", "Resources", "VFX"))
os.makedirs(RAW, exist_ok=True)
W, H, SS, COLS, ROWS = 160, 192, 3, 4, 4
random.seed(5)

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.engine = "BLENDER_EEVEE"
sc.eevee.taa_render_samples = 24
sc.render.resolution_x, sc.render.resolution_y = W * SS, H * SS
sc.render.film_transparent = True
sc.view_settings.view_transform = "Standard"
sc.render.image_settings.color_mode = "RGBA"
sc.world = bpy.data.worlds.new("w"); sc.world.use_nodes = True
sc.world.node_tree.nodes["Background"].inputs[0].default_value = (0.22, 0.17, 0.27, 1)
sc.world.node_tree.nodes["Background"].inputs[1].default_value = 0.7


def mat(name, col, rough=0.8, metal=0.0, noise=6.0, dirt=0.45):
    """Painted look: the colour is broken up by soft noise."""
    m = bpy.data.materials.new(name); m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    b = n["Principled BSDF"]; b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    t = n.new("ShaderNodeTexNoise"); t.inputs["Scale"].default_value = noise; t.inputs["Detail"].default_value = 3
    r = n.new("ShaderNodeMapRange"); r.inputs[1].default_value = 0.35; r.inputs[2].default_value = 0.65; r.inputs[3].default_value = 1 - dirt; r.inputs[4].default_value = 1.3
    g = n.new("ShaderNodeTexCoord"); l.new(g.outputs["Object"], t.inputs["Vector"]); l.new(t.outputs[0], r.inputs[0])
    x = n.new("ShaderNodeMix"); x.data_type = "RGBA"; x.blend_type = "MULTIPLY"; x.inputs[0].default_value = 1
    x.inputs[6].default_value = (*col, 1); l.new(r.outputs[0], x.inputs[7]); l.new(x.outputs[2], b.inputs["Base Color"])
    return m


def light(name, col, power=1.0):
    m = bpy.data.materials.new(name); m.use_nodes = True; m.node_tree.nodes.clear()
    e = m.node_tree.nodes.new("ShaderNodeEmission"); e.inputs[0].default_value = (*col, 1); e.inputs[1].default_value = power
    o = m.node_tree.nodes.new("ShaderNodeOutputMaterial"); m.node_tree.links.new(e.outputs[0], o.inputs[0])
    return m


IRON = mat("iron", (0.115, 0.095, 0.125), 0.48, 0.35, 5, 0.5)
BRASS = mat("brass", (0.85, 0.44, 0.12), 0.35, 0.6, 8, 0.3)
FACE = mat("face", (0.030, 0.016, 0.018), 0.7, 0, 4, 0.3)
HEMP = mat("hemp", (0.74, 0.50, 0.24), 0.9, 0, 14, 0.35)
HEMP2 = mat("hemp2", (0.55, 0.33, 0.15), 0.9, 0, 14, 0.35)
RED = mat("red", (0.70, 0.045, 0.03), 0.6, 0, 9, 0.25)
CHAR = mat("char", (0.02, 0.012, 0.012), 1)
INK = light("ink", (0.012, 0.004, 0.008)); INK.use_backface_culling = True

# ---- the heat: thin cracks in the iron that glow
n, l = IRON.node_tree.nodes, IRON.node_tree.links
b = n["Principled BSDF"]; tc = n.new("ShaderNodeTexCoord"); wob = n.new("ShaderNodeTexNoise"); wob.inputs["Scale"].default_value = 4; wob.inputs["Detail"].default_value = 2
mx = n.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.inputs[0].default_value = 0.16
vo = n.new("ShaderNodeTexVoronoi"); vo.feature = "DISTANCE_TO_EDGE"; vo.inputs["Scale"].default_value = 2.9
heat = n.new("ShaderNodeValToRGB"); e = heat.color_ramp.elements
e[0].position = 0.0; e[0].color = (1, 0.62, 0.16, 1); e[1].position = 0.22; e[1].color = (0, 0, 0, 1)
for p, c in ((0.028, (1, 0.30, 0.03, 1)), (0.07, (0.55, 0.05, 0.005, 1)), (0.13, (0.16, 0.010, 0.001, 1))): q = e.new(p); q.color = c
beat = n.new("ShaderNodeTexNoise"); beat.noise_dimensions = "4D"; beat.inputs["Scale"].default_value = 2.2
br = n.new("ShaderNodeMapRange"); br.inputs[1].default_value = 0.36; br.inputs[2].default_value = 0.62; br.inputs[3].default_value = 0.5; br.inputs[4].default_value = 2.0
pw = n.new("ShaderNodeMath"); pw.operation = "MULTIPLY"; pw.inputs[1].default_value = 0
l.new(tc.outputs["Object"], wob.inputs["Vector"]); l.new(tc.outputs["Object"], mx.inputs[6]); l.new(wob.outputs[1], mx.inputs[7]); l.new(mx.outputs[2], vo.inputs["Vector"])
l.new(vo.outputs["Distance"], heat.inputs[0]); l.new(heat.outputs[0], b.inputs["Emission Color"])
l.new(tc.outputs["Object"], beat.inputs["Vector"]); l.new(beat.outputs[0], br.inputs[0]); l.new(br.outputs[0], pw.inputs[0]); l.new(pw.outputs[0], b.inputs["Emission Strength"])


def add(name, verts, faces, m, ink=0.012, smooth=True):
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); me.update()
    ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob); me.materials.append(m)
    for p in me.polygons: p.use_smooth = smooth
    if ink > 0:
        me.materials.append(INK)
        s = ob.modifiers.new("i", "SOLIDIFY"); s.thickness = ink; s.offset = 1; s.use_flip_normals = True; s.material_offset = 1; s.use_rim = False
    return ob


def lathe(name, prof, m, axis="z", seg=48, ink=0.016, at=(0, 0, 0)):
    """A profile (radius, height) turned round the z axis, or round y, facing the camera."""
    v, f = [], []; k = len(prof)
    for i in range(seg):
        a = math.tau * i / seg
        for R, z in prof:
            p = (R * math.cos(a), R * math.sin(a), z) if axis == "z" else (R * math.cos(a), -z, R * math.sin(a))
            v.append(tuple(p[q] + at[q] for q in range(3)))
    for i in range(seg):
        j = (i + 1) % seg
        for q in range(k - 1): f.append((i * k + q, j * k + q, j * k + q + 1, i * k + q + 1))
    return add(name, v, f, m, ink)


def ball(p, r, m, ink=0.010, seg=16):
    prof = [(max(1e-4, r * math.sin(t)), -r * math.cos(t)) for t in np.linspace(0, math.pi, seg)]
    return lathe("ball", prof, m, "z", seg * 2, ink, p)


# ---- the bomb
C, R = Vector((0, 0, -0.35)), 0.53
bomb = [ball(C, R, IRON, 0.020, 48)]
tilt = 0
bomb.append(lathe("neck", [(0.001, 0.0), (0.21, 0.0), (0.235, 0.03), (0.225, 0.08), (0.17, 0.10), (0.165, 0.17), (0.12, 0.19), (0.001, 0.19)], BRASS, "z", 32, 0.016, (0, 0, C.z + R - 0.045)))
bomb.append(lathe("ring", [(0.275, 0.0), (0.335, 0.0), (0.350, 0.035), (0.325, 0.07), (0.285, 0.07), (0.270, 0.035), (0.275, 0.0)], BRASS, "y", 48, 0.014, (0, -0.50, C.z)))
bomb.append(lathe("face", [(0.001, 0.035), (0.29, 0.02)], FACE, "y", 48, 0, (0, -0.51, C.z)))
for k in range(8):   # studs round the dial
    a = (k + 0.5) / 8 * math.tau; bomb.append(ball((0.305 * math.cos(a), -0.565, C.z + 0.305 * math.sin(a)), 0.024, IRON, 0.004, 8))
for k in range(12):   # ticks on its face
    a = k / 12 * math.tau; c, s = math.cos(a), math.sin(a); r0, r1, w = 0.232, 0.262, 0.010
    pts = [(r0, -w), (r1, -w), (r1, w), (r0, w)]
    bomb.append(add("tick", [(c * r - s * q, -0.56, C.z + s * r + c * q) for r, q in pts], [(0, 1, 2, 3)], BRASS, 0))

# ---- a cord: three strands laid round each other along a path
def frame(path):
    out = []
    for i, p in enumerate(path):
        d = (path[min(len(path) - 1, i + 1)] - path[max(0, i - 1)]).normalized(); out.append((p, d, Vector((0, -1, 0)).cross(d).normalized(), Vector((0, -1, 0))))
    return out


def cord(path, r, lay, burnt=True):
    """Its last few centimetres are charred: that end burns."""
    fr = frame(path); obs = []; seg = 8; s = [0]
    for i in range(1, len(path)): s.append(s[-1] + (path[i] - path[i - 1]).length)
    for k in range(3):
        v, f = [], []
        for i, (p, d, n1, n2) in enumerate(fr):
            a = s[i] / lay * math.tau + k * math.tau / 3; c = p + (n1 * math.cos(a) + n2 * math.sin(a)) * r * 0.52
            for q in range(seg): t = q / seg * math.tau; v.append(c + (n1 * math.cos(t) + n2 * math.sin(t)) * r * 0.60)
        for i in range(len(fr) - 1):
            for q in range(seg): f.append((i * seg + q, i * seg + (q + 1) % seg, (i + 1) * seg + (q + 1) % seg, (i + 1) * seg + q))
        obs.append(add("strand", v, f, HEMP if k else HEMP2, 0.014))
    if burnt:
        e = [i for i in range(len(path)) if s[-1] - s[i] < 0.075]; obs.append(tube(path[e[0]:], r * 1.08, CHAR))
    return obs


def tube(path, r, m, ink=0.012):
    seg = 12; v, f = [], []
    for p, d, n1, n2 in frame(path):
        for q in range(seg): t = q / seg * math.tau; v.append(p + (n1 * math.cos(t) + n2 * math.sin(t)) * r)
    for i in range(len(path) - 1):
        for q in range(seg): f.append((i * seg + q, i * seg + (q + 1) % seg, (i + 1) * seg + (q + 1) % seg, (i + 1) * seg + q))
    return add("tube", v, f, m, ink)


def spline(pts, n):
    out = []; P = [pts[0]] + pts + [pts[-1]]
    for i in range(1, len(P) - 2):
        for k in range(n):
            t = k / n; a, b_, c, d = P[i - 1], P[i], P[i + 1], P[i + 2]
            out.append(0.5 * (2 * b_ + (c - a) * t + (2 * a - 5 * b_ + 4 * c - d) * t * t + (3 * b_ - a - 3 * c + d) * t ** 3))
    return out + [pts[-1]]


def cut(path, share):
    s = [0]
    for i in range(1, len(path)): s.append(s[-1] + (path[i] - path[i - 1]).length)
    want = np.linspace(0, s[-1] * share, max(8, int(110 * share))); xs = [np.interp(want, s, [p[k] for p in path]) for k in range(3)]
    return [Vector((xs[0][i], xs[1][i], xs[2][i])) for i in range(len(want))]


top = C.z + R + 0.12
FUSE = spline([Vector((x, 0, z)) for x, z in ((0, top - 0.02), (-0.09, top + 0.17), (0.02, top + 0.40), (0.30, top + 0.49), (0.55, top + 0.36), (0.63, top + 0.10), (0.56, top - 0.13))], 24)
fuses, tips = [], []
for k in range(1, 7):
    p = cut(FUSE, 0.13 + 0.87 * k / 6); obs = cord(p, 0.052, 0.20); tips.append(p[-1])
    for q in (2, 4):   # a red band where a move ends
        if k > q: c = cut(FUSE, 0.13 + 0.87 * q / 6)[-1]; i = min(range(len(p)), key=lambda i: (p[i] - c).length); obs.append(tube(p[max(0, i - 2):i + 3], 0.076, RED))
    fuses.append(obs)

A0 = 100
coils, ends = [], []
for span in (322, 240, 160, 80):
    path = [Vector((0.655 * math.cos(math.radians(A0 + a)), 0, 0.655 * math.sin(math.radians(A0 + a)))) for a in np.linspace(0, span, max(12, span // 2))]
    obs = cord(path, 0.058, 0.21); obs.append(tube(path[:4], 0.080, BRASS)); coils.append(obs); ends.append(A0 + span)

# ---- the spark: a white heart and thin streaks that fork
STREAK = light("streak", (1.0, 0.42, 0.07), 1.0); TIP = light("tip", (1.0, 0.72, 0.28), 1.0)
halo = bpy.data.materials.new("halo"); halo.use_nodes = True; hn, hl = halo.node_tree.nodes, halo.node_tree.links; hn.clear()
g = hn.new("ShaderNodeTexGradient"); g.gradient_type = "SPHERICAL"; co_ = hn.new("ShaderNodeTexCoord"); mp = hn.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (2.3, 2.3, 2.3)
cr = hn.new("ShaderNodeValToRGB"); e = cr.color_ramp.elements; e[0].position = 0; e[0].color = (0, 0, 0, 1); e[1].position = 0.80; e[1].color = (1, 0.86, 0.52, 1)
for p, c in ((0.28, (0.13, 0.016, 0.001, 1)), (0.52, (0.85, 0.20, 0.015, 1)), (0.68, (1, 0.50, 0.08, 1))): q = e.new(p); q.color = c
em = hn.new("ShaderNodeEmission"); ou = hn.new("ShaderNodeOutputMaterial"); hl.new(co_.outputs["Object"], mp.inputs[0]); hl.new(mp.outputs[0], g.inputs[0]); hl.new(g.outputs[1], cr.inputs[0]); hl.new(cr.outputs[0], em.inputs[0]); hl.new(em.outputs[0], ou.inputs[0])
BACK = light("back", (0, 0, 0))
sparks = []
for k in range(3):
    obs = [add("halo", [(-0.6, 0.1, -0.6), (0.6, 0.1, -0.6), (0.6, 0.1, 0.6), (-0.6, 0.1, 0.6)], [(0, 1, 2, 3)], halo, 0)]
    v, f, tv, tf = [], [], [], []
    def dart(vs, fs, x, z, a, ln, w):
        c, s = math.cos(a), math.sin(a); i = len(vs)
        vs += [(x - s * w * 0.3, 0, z + c * w * 0.3), (x + c * ln * 0.55 - s * w, 0, z + s * ln * 0.55 + c * w), (x + c * ln, 0, z + s * ln), (x + c * ln * 0.55 + s * w, 0, z + s * ln * 0.55 - c * w), (x + s * w * 0.3, 0, z - c * w * 0.3)]; fs.append((i, i + 1, i + 2, i + 3, i + 4))
    for i in range(23):
        a = (i + random.uniform(-0.4, 0.4)) / 23 * math.tau; ln = 0.22 + 0.5 * random.random() ** 1.6; dart(v, f, 0.05 * math.cos(a), 0.05 * math.sin(a), a, ln, 0.013)
        if ln > 0.44:
            x, z = (ln + 0.05) * math.cos(a), (ln + 0.05) * math.sin(a)
            for j in range(3): dart(tv, tf, x, z, a + (j - 1) * 0.9 + random.uniform(-0.3, 0.3), random.uniform(0.04, 0.12), 0.007)
    obs.append(add("streaks", v, f, STREAK, 0, False)); obs.append(add("tips", tv, tf, TIP, 0, False)); sparks.append(obs)

# ---- light and camera: a warm key from the upper left, violet from behind on the right, as the figures are painted
def sun(rot, col, e):
    d = bpy.data.lights.new("sun", "SUN"); d.color = col; d.energy = e; d.angle = 0.15
    o = bpy.data.objects.new("sun", d); o.rotation_euler = [math.radians(x) for x in rot]; sc.collection.objects.link(o)
sun((50, 0, -40), (1, 0.86, 0.70), 4.2)
sun((-62, 0, -30), (0.66, 0.42, 1.0), 5.0)
gl = bpy.data.lights.new("glow", "POINT"); gl.color = (1, 0.36, 0.07); gl.shadow_soft_size = 0.2; glo = bpy.data.objects.new("glow", gl); glo.location = (0, -0.85, C.z - 0.1); sc.collection.objects.link(glo)
cam = bpy.data.cameras.new("c"); cam.type = "ORTHO"; cam.ortho_scale = H / 100
co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co; co.location = (0, -6, 0); co.rotation_euler = (math.pi / 2, 0, 0)
groups = {"bomb": bomb}; groups.update({"fuse%d" % (i + 1): o for i, o in enumerate(fuses)}); groups.update({"coil%d" % i: o for i, o in enumerate(coils)}); groups.update({"spark%d" % i: o for i, o in enumerate(sparks)})


def shoot(name, show, hot=0.0, step=0):
    for k, obs in groups.items():
        for o in obs: o.hide_render = k != show
    pw.inputs[1].default_value = hot * 1.15; gl.energy = 9 * hot; glo.hide_render = hot <= 0; beat.inputs["W"].default_value = step * 1.7
    path = os.path.join(RAW, name + ".png"); sc.render.filepath = path; bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(path); px = np.array(im.pixels[:], np.float32).reshape(H * SS, W * SS, 4)[::-1]; bpy.data.images.remove(im)
    return px   # sRGB values, straight alpha


def small(a): return a.reshape(H, SS, W, SS, -1).mean((1, 3))
def solid(px):
    s = small(np.concatenate([px[..., :3] * px[..., 3:], px[..., 3:]], -1)); s[..., :3] /= np.maximum(s[..., 3:], 1e-4); return s
def bright(d):
    s = small(np.clip(d, 0, 1)); a = s.max(-1, keepdims=True); a = np.where(a < 0.012, 0, a); return np.concatenate([s / np.maximum(a, 1e-4) * (a > 0), a], -1)


cold = shoot("bomb", "bomb"); cells = [solid(cold)]
for k in range(2):
    lit = shoot("heat%d" % k, "bomb", 1, k); cells.append(bright(lit[..., :3] * lit[..., 3:] - cold[..., :3] * cold[..., 3:]))
for k in range(1, 7): cells.append(solid(shoot("fuse%d" % k, "fuse%d" % k)))
for k in range(3): s = shoot("spark%d" % k, "spark%d" % k); cells.append(bright(s[..., :3] * s[..., 3:]))
for k in range(4): cells.append(solid(shoot("coil%d" % k, "coil%d" % k)))
sheet = np.zeros((ROWS * H, COLS * W, 4), np.float32)
for i, c in enumerate(cells): r, q = divmod(i, COLS); sheet[r * H:(r + 1) * H, q * W:(q + 1) * W] = c
im = bpy.data.images.new("sheet", COLS * W, ROWS * H, alpha=True); im.pixels = np.clip(sheet, 0, 1)[::-1].ravel(); im.file_format = "PNG"
for p in (os.path.join(RAW, "sheet.png"), os.path.join(OUT, "flip-bomb.png")): im.filepath_raw = p; im.save()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(RAW, "bomb.blend"))
share = lambda x, z: "(%.3f, %.3f)" % (x / (W / 100) + 0.5, z / (H / 100) + 0.5)
print("dial", share(0, C.z), "neck", share(0, top)); print("tips", ", ".join(share(p.x, p.z) for p in tips)); print("ends", ends, "ring radius %.3f of the width" % (0.655 / (W / 100)))
