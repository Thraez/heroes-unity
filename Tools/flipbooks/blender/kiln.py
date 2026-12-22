"""Vessa's kiln (Kiln Pressure): a small brick kiln like the one on her shoulder, with three fire doors one over the other
and an iron crown that opens. Rendered in parts, so the game can light each door by itself:

  0 to 3    the cold kiln, a cut-out: crown shut, a crack, half open, wide open
  4 to 7    the light of the bottom door alone, a loop of four, bright on nothing
  8 to 11   the middle door
  12 to 15  the top door
  16 to 19  the light out of the open crown, a loop of four

A light cell is the lit picture minus the cold one, so adding it on top gives the lit picture back.

    blender -b --python kiln.py -- [raw folder] [out folder]      renders and packs flip-kiln.png (5 x 4 cells of 144 x 184)
"""
import bpy, math, os, random, sys
import numpy as np
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
HERE = os.path.dirname(os.path.abspath(__file__))
RAW = args[0] if args else os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "vfx-3", "kiln")
OUT = os.path.abspath(args[1] if len(args) > 1 else os.path.join(HERE, "..", "..", "..", "Assets", "Heroes", "Resources", "VFX"))
os.makedirs(RAW, exist_ok=True)
W, H, SS, COLS, ROWS = 144, 184, 3, 5, 4
random.seed(7)

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.engine = "BLENDER_EEVEE"
sc.eevee.taa_render_samples = 24
sc.render.resolution_x, sc.render.resolution_y = W * SS, H * SS
sc.render.film_transparent = True
sc.view_settings.view_transform = "Standard"
sc.render.image_settings.color_mode = "RGBA"
sc.world = bpy.data.worlds.new("w"); sc.world.use_nodes = True
sc.world.node_tree.nodes["Background"].inputs[0].default_value = (0.20, 0.15, 0.24, 1)
sc.world.node_tree.nodes["Background"].inputs[1].default_value = 0.55


def mat(name, rough=0.8, metal=0.0, attr=False, col=(1, 1, 1), noise=6.0, dirt=0.45):
    """Painted look: the colour is broken up by soft noise and darkened in the hollows."""
    m = bpy.data.materials.new(name); m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    b = n["Principled BSDF"]; b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    if attr:
        c = n.new("ShaderNodeVertexColor"); c.layer_name = "Col"; src = c.outputs[0]
    else:
        c = n.new("ShaderNodeRGB"); c.outputs[0].default_value = (*col, 1); src = c.outputs[0]
    t = n.new("ShaderNodeTexNoise"); t.inputs["Scale"].default_value = noise; t.inputs["Detail"].default_value = 3
    r = n.new("ShaderNodeMapRange"); r.inputs[1].default_value = 0.35; r.inputs[2].default_value = 0.65; r.inputs[3].default_value = 1 - dirt; r.inputs[4].default_value = 1.25
    g = n.new("ShaderNodeTexCoord"); l.new(g.outputs["Object"], t.inputs["Vector"]); l.new(t.outputs[0], r.inputs[0])
    x = n.new("ShaderNodeMix"); x.data_type = "RGBA"; x.blend_type = "MULTIPLY"; x.inputs[0].default_value = 1
    l.new(src, x.inputs[6]); l.new(r.outputs[0], x.inputs[7]); l.new(x.outputs[2], b.inputs["Base Color"])
    return m


BRICK = mat("brick", 0.85, 0, True)
IRON = mat("iron", 0.45, 0.55, False, (0.085, 0.06, 0.065), 9)
GOLD = mat("gold", 0.35, 0.65, False, (0.85, 0.42, 0.11), 8, 0.3)
SOOT = mat("soot", 1, 0, False, (0.012, 0.006, 0.006))
INK = bpy.data.materials.new("ink"); INK.use_nodes = True
INK.node_tree.nodes.clear()
_e = INK.node_tree.nodes.new("ShaderNodeEmission"); _e.inputs[0].default_value = (0.012, 0.004, 0.008, 1)
_o = INK.node_tree.nodes.new("ShaderNodeOutputMaterial"); INK.node_tree.links.new(_e.outputs[0], _o.inputs[0])
INK.use_backface_culling = True


def add(name, verts, faces, m, bevel=0.0, seg=2, ink=0.012, smooth=True, cols=None, parent=None):
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); me.update()
    if cols:
        a = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        for i, c in enumerate(cols): a.data[i].color = (*c, 1)
    ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob); me.materials.append(m)
    if parent: ob.parent = parent
    for p in me.polygons: p.use_smooth = smooth
    if bevel > 0:
        b = ob.modifiers.new("b", "BEVEL"); b.width = bevel; b.segments = seg; b.limit_method = "ANGLE"; b.harden_normals = False
    if ink > 0:
        me.materials.append(INK)
        s = ob.modifiers.new("i", "SOLIDIFY"); s.thickness = ink; s.offset = 1; s.use_flip_normals = True; s.material_offset = 1; s.use_rim = False
    return ob


def rad(z):
    """Outline of the kiln: a belly low down, drawn in at the shoulder."""
    t = z / 1.2
    return 0.47 + 0.055 * math.sin(math.pi * min(1, t * 1.25)) - 0.13 * max(0, t - 0.45) ** 1.5 * 2.2


DOORS = [(0.11, 0.205, 0.12), (0.50, 0.18, 0.105), (0.845, 0.15, 0.085)]   # foot z, half width, height of the straight part (the arch comes on top)


def inside(x, z, grow=0.0):
    for f, w, h in DOORS:
        w2 = w + grow
        if abs(x) < w2 and f - grow < z < f + h: return True
        if z >= f + h and x * x + (z - f - h) ** 2 < w2 * w2: return True
    return False


# ---- bricks, one by one
vs, fs, cs = [], [], []
rows, per = 13, 17
rh = 1.2 / rows
shades = [(0.27, 0.045, 0.028), (0.36, 0.068, 0.034), (0.20, 0.028, 0.026), (0.42, 0.105, 0.045), (0.30, 0.050, 0.038)]
for r in range(rows):
    z0, z1 = r * rh + 0.006, (r + 1) * rh - 0.006
    for k in range(per):
        a0 = (k + (r % 2) * 0.5) / per * math.tau + 0.013; a1 = a0 + math.tau / per - 0.026
        am = (a0 + a1) / 2; rm = rad((z0 + z1) / 2)
        if math.sin(am) < 0 and inside(rm * math.cos(am), (z0 + z1) / 2, 0.02): continue
        out = random.uniform(-0.012, 0.022); c = random.choice(shades); v = random.uniform(0.75, 1.2); c = tuple(x * v for x in c)
        b = len(vs)
        for z in (z0, z1):
            for a in (a0, am, a1):
                R = rad(z) + out; vs.append((R * math.cos(a), R * math.sin(a), z)); cs.append(c)
            for a in (a1, am, a0):
                R = rad(z) - 0.09; vs.append((R * math.cos(a), R * math.sin(a), z)); cs.append(c)
        fs += [tuple(b + i for i in (5, 4, 3, 2, 1, 0)), tuple(b + 6 + i for i in range(6))]
        for i in range(6): fs.append((b + i, b + (i + 1) % 6, b + 6 + (i + 1) % 6, b + 6 + i))
add("bricks", vs, fs, BRICK, 0.014, 2, 0.0, False, cs)


def lathe(name, prof, m, seg=48, ink=0.012, bevel=0.0, a0=0.0, a1=math.tau, cap=False):
    v, f = [], []; full = abs(a1 - a0 - math.tau) < 1e-4; n = seg if full else seg + 1
    for i in range(n):
        a = a0 + (a1 - a0) * i / seg
        for (R, z) in prof: v.append((R * math.cos(a), R * math.sin(a), z))
    k = len(prof)
    for i in range(seg):
        j = (i + 1) % n
        for q in range(k - 1): f.append((i * k + q, j * k + q, j * k + q + 1, i * k + q + 1))
    if cap: f.append(tuple(range(k))[::-1]); f.append(tuple((n - 1) * k + q for q in range(k)))
    return add(name, v, f, m, bevel, 2, ink)


# mortar and soot inside
lathe("mortar", [(rad(z) - 0.03, z) for z in np.linspace(0, 1.2, 13)], SOOT, ink=0)
bpy.data.objects["mortar"].hide_render = True
lathe("back", [(0.001, 0.01), (0.20, 0.01), (0.20, 1.18)], SOOT, ink=0)


def band(z, h, m, out=0.03, name="band"):
    return lathe(name, [(rad(z) - 0.02, z), (rad(z) + out, z), (rad(z + h) + out, z + h), (rad(z + h) - 0.02, z + h)], m, ink=0.014, bevel=0.008)


band(-0.03, 0.085, IRON, 0.055, "plinth")
band(0.435, 0.05, IRON); band(0.785, 0.05, IRON); band(1.13, 0.075, IRON, 0.035)
# studs on the bands
def ball(p, r, m, ink=0.008):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=r, location=p); o = bpy.context.object
    o.data.materials.append(m); bpy.ops.object.shade_smooth(); return o
for z, d in ((0.46, 0.03), (0.81, 0.03), (1.168, 0.035)):
    for k in range(18):
        a = k / 18 * math.tau; R = rad(z) + d; ball((R * math.cos(a), R * math.sin(a), z), 0.019, GOLD)
for sx in (-1, 0, 1):
    a = -math.pi / 2 + sx * 0.85
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0.46 * math.cos(a), 0.46 * math.sin(a), -0.06), rotation=(0, 0, a)); o = bpy.context.object
    o.scale = (0.16, 0.16, 0.10); o.data.materials.append(IRON); b = o.modifiers.new("b", "BEVEL"); b.width = 0.02


# ---- doors: a gold arch, a sill, two iron bars, and the fire behind them
def sweep(path, w, m, name):
    """A square moulding along a path in the x z plane, laid on the kiln's front."""
    v, f = [], []; n = len(path)
    for i, (x, z) in enumerate(path):
        p0, p1 = path[max(0, i - 1)], path[min(n - 1, i + 1)]
        d = Vector((p1[0] - p0[0], p1[1] - p0[1])).normalized(); nx, nz = -d.y, d.x
        for (o, dep) in ((-w, 0.0), (-w, 0.075), (w, 0.075), (w, 0.0)):
            X, Z = x + nx * o, z + nz * o; R = rad(min(max(z, 0), 1.2))
            y = -math.sqrt(max(0.02, (R) ** 2 - min(abs(X), R * 0.95) ** 2))
            v.append((X, y - dep + 0.03, Z))
    for i in range(n - 1):
        for q in range(4): f.append((i * 4 + q, i * 4 + (q + 1) % 4, (i + 1) * 4 + (q + 1) % 4, (i + 1) * 4 + q))
    f += [(0, 1, 2, 3), tuple((n - 1) * 4 + q for q in (3, 2, 1, 0))]
    ob = add(name, v, f, m, 0.012, 2, 0.014)
    return ob


fires, lamps = [], []
for i, (f, w, h) in enumerate(DOORS):
    arch = [(-w, f)] + [(-w, f + h)] + [(w * math.cos(a), f + h + w * math.sin(a)) for a in np.linspace(math.pi, 0, 15)[1:-1]] + [(w, f + h), (w, f)]
    sweep(arch, 0.032, GOLD, "arch%d" % i)
    sweep([(-w - 0.05, f - 0.012), (0, f - 0.012), (w + 0.05, f - 0.012)], 0.026, IRON, "sill%d" % i)
    R = rad(f + h)
    for bx in (-0.36, 0.36):
        bpy.ops.mesh.primitive_cylinder_add(radius=0.014, depth=h + w * 0.93, location=(bx * w, -R + 0.03, f + (h + w * 0.93) / 2)); bpy.context.object.data.materials.append(IRON)
    # the fire itself: a curved sheet with a turning noise, hottest at the foot
    m = bpy.data.materials.new("fire%d" % i); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear()
    tc = n.new("ShaderNodeTexCoord"); mp = n.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (7.5, 7.5, 3.6)
    ns = n.new("ShaderNodeTexNoise"); ns.noise_dimensions = "4D"; ns.inputs["Scale"].default_value = 1.0; ns.inputs["Detail"].default_value = 2.5; ns.inputs["Distortion"].default_value = 1.2
    sp = n.new("ShaderNodeSeparateXYZ"); gr = n.new("ShaderNodeMapRange"); gr.inputs[1].default_value = f; gr.inputs[2].default_value = f + h + w; gr.inputs[3].default_value = 0.42; gr.inputs[4].default_value = -0.16
    ad = n.new("ShaderNodeMath"); ra = n.new("ShaderNodeValToRGB"); em = n.new("ShaderNodeEmission"); ou = n.new("ShaderNodeOutputMaterial")
    e = ra.color_ramp.elements; e[0].position = 0.30; e[0].color = (0.10, 0.006, 0.002, 1); e[1].position = 1.0; e[1].color = (1.0, 0.80, 0.30, 1)
    for p, c in ((0.42, (0.55, 0.03, 0.003, 1)), (0.56, (1.0, 0.13, 0.008, 1)), (0.76, (1.0, 0.36, 0.03, 1))): q = e.new(p); q.color = c
    l.new(tc.outputs["Object"], mp.inputs[0]); l.new(mp.outputs[0], ns.inputs["Vector"]); l.new(tc.outputs["Object"], sp.inputs[0]); l.new(sp.outputs[2], gr.inputs[0])
    l.new(ns.outputs[0], ad.inputs[0]); l.new(gr.outputs[0], ad.inputs[1]); l.new(ad.outputs[0], ra.inputs[0]); l.new(ra.outputs[0], em.inputs[0]); l.new(em.outputs[0], ou.inputs[0])
    v, fc = [], []; nx, nz = 12, 10
    for a in range(nx + 1):
        for b in range(nz + 1):
            x = -w * 1.05 + 2.1 * w * a / nx; z = f - 0.02 + (h + w + 0.03) * b / nz; v.append((x, -math.sqrt((R - 0.10) ** 2 - x * x), z))
    for a in range(nx):
        for b in range(nz): fc.append((a * (nz + 1) + b, (a + 1) * (nz + 1) + b, (a + 1) * (nz + 1) + b + 1, a * (nz + 1) + b + 1))
    sheet = add("fire%d" % i, v, fc, m, 0, 0, 0); fires.append((sheet, ns, mp, em))
    lt = []
    for (dy, dz, pw, rr) in ((-0.16, 0.02, 5.5, 0.10), (-0.42, -0.04, 7.0, 0.2)):
        d = bpy.data.lights.new("door%d" % i, "POINT"); d.color = (1, 0.36, 0.07); d.energy = pw; d.shadow_soft_size = rr
        o = bpy.data.objects.new("door%d" % i, d); o.location = (0, -R + dy, f + h * 0.8 + dz); sc.collection.objects.link(o); lt.append((o, pw))
    lamps.append(lt)

# ---- the crown: two iron leaves that make a dome and swing out on their hinges
leaves = []
for s in (-1, 1):
    piv = bpy.data.objects.new("hinge", None); sc.collection.objects.link(piv); piv.location = (s * 0.33, 0, 1.2)
    a0, a1 = (-math.pi / 2, math.pi / 2) if s > 0 else (math.pi / 2, 3 * math.pi / 2)
    out = [(0.395 * math.cos(t) , 0.005 + 0.24 * math.sin(t)) for t in np.linspace(0, math.pi / 2 * 0.97, 9)]
    inn = [(R * 0.86, z * 0.84) for R, z in out[::-1]]
    d = lathe("leaf", out + inn + [out[0]], IRON, 20, 0.013, 0.0, a0, a1, False); d.parent = piv; d.location = (-s * 0.33, 0, 0)
    g = lathe("lip", [(0.38, -0.005), (0.43, -0.005), (0.43, 0.05), (0.38, 0.055), (0.38, -0.005)], GOLD, 20, 0.012, 0.0, a0, a1, True); g.parent = piv; g.location = (-s * 0.33, 0, 0)
    for t in (0.35, 0.95):   # gold ribs up the dome
        for fr in (-1,):
            pts = []
            for q in np.linspace(0, math.pi / 2 * 0.95, 8):
                aa = fr * math.pi / 2 + s * t; R = 0.405 * math.cos(q); pts.append((R * math.cos(aa), R * math.sin(aa), 0.01 + 0.25 * math.sin(q)))
            cu = bpy.data.curves.new("rib", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = 0.014; sp_ = cu.splines.new("POLY"); sp_.points.add(len(pts) - 1)
            for k, p in enumerate(pts): sp_.points[k].co = (*p, 1)
            o = bpy.data.objects.new("rib", cu); sc.collection.objects.link(o); cu.materials.append(GOLD); o.parent = piv; o.location = (-s * 0.33, 0, 0)
    leaves.append((piv, s))
knob = ball((0, 0, 1.47), 0.05, GOLD); knob.parent = leaves[1][0]; knob.location = (-0.33, 0, 0.265)

# fire standing in the open crown
m = fires[2][0].data.materials[0].copy(); mouth_noise = [n for n in m.node_tree.nodes if n.type == "TEX_NOISE"][0]
mouth_map = [n for n in m.node_tree.nodes if n.type == "MAPPING"][0]
[n for n in m.node_tree.nodes if n.type == "MAP_RANGE"][0].inputs[1].default_value = 1.12
[n for n in m.node_tree.nodes if n.type == "MAP_RANGE"][0].inputs[2].default_value = 1.62
[n for n in m.node_tree.nodes if n.type == "MAP_RANGE"][0].inputs[3].default_value = 0.42
tongue_v, tongue_f = [], []
for t, (x, y, w, h) in enumerate(((-0.17, -0.06, 0.12, 0.32), (0.02, -0.10, 0.17, 0.42), (0.19, -0.04, 0.11, 0.28), (-0.06, 0.05, 0.13, 0.36), (0.1, 0.06, 0.12, 0.38))):
    b = len(tongue_v)
    for i in range(9):
        q = i / 8; ww = w * (1 - q) ** 0.7 * (1 + 0.25 * math.sin(q * 5 + t)); sx = 0.05 * math.sin(q * 6 + t * 2)
        tongue_v += [(x + sx - ww, y, 1.14 + h * q), (x + sx, y - 0.03, 1.14 + h * q), (x + sx + ww, y, 1.14 + h * q)]
    for i in range(8):
        for k in range(2): tongue_f.append((b + i * 3 + k, b + i * 3 + k + 1, b + i * 3 + k + 4, b + i * 3 + k + 3))
mouth = add("mouth", tongue_v, tongue_f, m, 0, 0, 0)
ml = bpy.data.lights.new("mouth", "POINT"); ml.color = (1, 0.42, 0.10); ml.shadow_soft_size = 0.15; mlo = bpy.data.objects.new("mouth", ml); mlo.location = (0, -0.12, 1.42); sc.collection.objects.link(mlo)

# ---- light and camera: a warm key from the upper left, violet from behind on the right, as the figures are painted
def sun(rot, col, e):
    d = bpy.data.lights.new("sun", "SUN"); d.color = col; d.energy = e; d.angle = 0.15
    o = bpy.data.objects.new("sun", d); o.rotation_euler = [math.radians(x) for x in rot]; sc.collection.objects.link(o)
sun((48, 0, -38), (1, 0.86, 0.70), 3.4)
sun((-62, 0, 150 - 180), (0.62, 0.42, 1.0), 3.0)
cam = bpy.data.cameras.new("c"); cam.type = "ORTHO"; cam.ortho_scale = 1.92
co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co
tilt = math.radians(9); mid = Vector((0, 0, 0.745))
co.location = mid + Vector((0, -6 * math.cos(tilt), 6 * math.sin(tilt))); co.rotation_euler = (math.pi / 2 - tilt, 0, 0)
sc.render.use_freestyle = False


def shoot(name, door=-1, open_=0.0, step=0, fire=False):
    for i in range(3):
        on = i == door
        fires[i][3].inputs[1].default_value = 1.15 if on else 0.0
        for o, pw in lamps[i]: o.data.energy = pw * (1 + 0.10 * math.cos(step * math.pi / 2 + i)) if on else 0; o.hide_render = not on
        a = step / 4 * math.tau; fires[i][1].inputs["W"].default_value = 5 * i + 0.42 * math.cos(a); fires[i][2].inputs["Location"].default_value = (0.25 * math.sin(a), 0, 0.45 * math.sin(a))
    a = step / 4 * math.tau; mouth_noise.inputs["W"].default_value = 30 + 0.5 * math.cos(a); mouth_map.inputs["Location"].default_value = (0.3 * math.sin(a), 0, 0.5 * math.sin(a))
    mouth.hide_render = not fire; mlo.hide_render = not fire; ml.energy = 9 if fire else 0
    mouth.scale = (1 + 0.06 * math.sin(a), 1, 1 + 0.10 * math.cos(a)); mouth.location.z = 1.14 * (1 - mouth.scale.z)
    for piv, s in leaves: piv.rotation_euler = (0, s * math.radians(108) * open_, 0)
    path = os.path.join(RAW, name + ".png"); sc.render.filepath = path; bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(path); px = np.array(im.pixels[:], dtype=np.float32).reshape(H * SS, W * SS, 4)[::-1]; bpy.data.images.remove(im)
    return px   # sRGB values, straight alpha


def small(a): return a.reshape(H, SS, W, SS, -1).mean((1, 3))


cells = []
OPEN = (0.0, 0.16, 0.6, 1.0); cold = [shoot("cold%d" % i, open_=o) for i, o in enumerate(OPEN)]
for c in cold:
    pm = np.concatenate([c[..., :3] * c[..., 3:], c[..., 3:]], -1); s = small(pm); s[..., :3] /= np.maximum(s[..., 3:], 1e-4); cells.append(s)


def light(lit, base):
    d = np.clip(lit[..., :3] * lit[..., 3:] - base[..., :3] * base[..., 3:], 0, 1); s = small(d); a = s.max(-1, keepdims=True); a = np.where(a < 0.012, 0, a)
    return np.concatenate([s / np.maximum(a, 1e-4) * (a > 0), a], -1)


for d in range(3):
    for k in range(4): cells.append(light(shoot("door%d-%d" % (d, k), d, 0, k), cold[0]))
for k in range(4): cells.append(light(shoot("mouth-%d" % k, -1, 1, k, True), cold[3]))
sheet = np.zeros((ROWS * H, COLS * W, 4), np.float32)
for i, c in enumerate(cells): r, q = divmod(i, COLS); sheet[r * H:(r + 1) * H, q * W:(q + 1) * W] = c
im = bpy.data.images.new("sheet", COLS * W, ROWS * H, alpha=True); im.pixels = np.clip(sheet, 0, 1)[::-1].ravel(); im.filepath_raw = os.path.join(RAW, "sheet.png"); im.file_format = "PNG"; im.save()
im.filepath_raw = os.path.join(OUT, "flip-kiln.png"); im.save()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(RAW, "kiln.blend"))
print("flip-kiln %dx%d" % (COLS * W, ROWS * H))
