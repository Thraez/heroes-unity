"""Thorne's bark plate: the painted plate of the bark ridge, cut into splinters that fly together, crack and burst.

Two sheets come from it. flip-bark-plate: frames 0 to 9 the splinters rise and lock into the plate, 10 to 23 it bursts.
bark-plate: one row of three stills at a finer size, whole, cracked and nearly gone, for the plate that stands on a hero.

    blender -b --factory-startup --python bark_plate.py -- <work folder> <folder of the painted art>
    python bark_pack.py <work folder> <Resources/VFX>
"""
import bpy, sys, os, math
import numpy as np
from mathutils import Euler, Matrix, Vector

WORK, ART = sys.argv[sys.argv.index("--") + 1:][:2]
os.makedirs(WORK, exist_ok=True)
rng = np.random.default_rng(11)

# the middle plate of the ridge, clockwise from its point, in pixels of the painting
CUT = [(629, 993), (612, 978), (590, 955), (565, 933), (540, 913), (517, 903), (514, 880), (503, 860), (488, 845), (465, 834), (440, 829), (420, 830), (402, 838),
       (397, 830), (397, 810), (402, 785), (412, 765), (425, 750), (438, 742), (446, 722), (462, 708), (478, 697), (478, 655), (530, 640), (535, 560), (680, 560), (685, 650),
       (715, 665), (727, 680), (735, 698), (745, 711), (772, 710), (783, 734), (795, 736), (806, 725), (822, 742), (836, 765), (846, 795), (850, 825), (848, 848), (843, 859), (830, 852),
       (800, 847), (775, 851), (755, 862), (735, 882), (722, 905), (718, 932), (700, 935), (680, 945), (655, 965), (638, 985)]
X0, Y0, PW, PH = 390, 560, 472, 440      # the crop
TALL = 1.28                              # the plate is painted lying back: stood up it is this much taller
STEP = 4                                 # painting pixels a grid square


def painting():
    im = bpy.data.images.load(os.path.join(ART, "chat-bark-ridge-clean.png"))
    w, h = im.size
    a = np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4)[::-1][Y0:Y0 + PH, X0:X0 + PW].copy()
    yy, xx = np.mgrid[0:PH, 0:PW]
    inside = np.zeros((PH, PW), bool)
    pts = [(x - X0, y - Y0) for x, y in CUT]
    for i in range(len(pts)):
        (ax, ay), (bx, by) = pts[i], pts[i - 1]
        with np.errstate(divide="ignore", invalid="ignore"):
            hit = ((ay > yy) != (by > yy)) & (xx < (bx - ax) * (yy - ay) / ((by - ay) or 1e-9) + ax)
        inside ^= hit
    a[..., 3] *= inside
    return a


def srgb_to_lin(c): return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


bpy.ops.wm.read_factory_settings(use_empty=True)
paint = painting()
tex = bpy.data.images.new("plate", PW, PH, alpha=True)
tex.pixels = paint[::-1].ravel(); tex.pack()
sc = bpy.context.scene
sc.render.engine = "BLENDER_EEVEE"
sc.eevee.taa_render_samples = 16
sc.render.film_transparent = True
sc.view_settings.view_transform = "Standard"
sc.render.image_settings.color_mode = "RGBA"
sc.world = bpy.data.worlds.new("w"); sc.world.color = (0.32, 0.30, 0.36)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"; cam.location = (0, 0, 6)
for name, way, power in (("key", (-0.5, 0.75, 0.9), 2.7), ("rim", (0.9, -0.2, 0.35), 0.9)):
    L = bpy.data.objects.new(name, bpy.data.lights.new(name, "SUN")); L.data.energy = power; L.data.angle = 0.1; L.data.use_shadow = name == "key"
    L.rotation_euler = Vector(way).to_track_quat("Z", "Y").to_euler(); sc.collection.objects.link(L)


def lit(name, colour=None):
    """The painted colour, only shaded by the light: paint stays paint, and a turning splinter still catches it."""
    m = bpy.data.materials.new(name); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear()
    out = n.new("ShaderNodeOutputMaterial"); em = n.new("ShaderNodeEmission"); df = n.new("ShaderNodeBsdfDiffuse"); df.inputs["Color"].default_value = (0.8, 0.8, 0.8, 1)
    rgb = n.new("ShaderNodeShaderToRGB"); l.new(df.outputs[0], rgb.inputs[0])
    mul = n.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1
    l.new(rgb.outputs[0], mul.inputs[6])
    if colour is None:
        t = n.new("ShaderNodeTexImage"); t.image = tex; l.new(t.outputs[0], mul.inputs[7])
        mix = n.new("ShaderNodeMixShader"); tr = n.new("ShaderNodeBsdfTransparent")
        l.new(t.outputs[1], mix.inputs[0]); l.new(tr.outputs[0], mix.inputs[1]); l.new(em.outputs[0], mix.inputs[2]); l.new(mix.outputs[0], out.inputs[0])
        m.surface_render_method = "DITHERED"
    else:
        mul.inputs[7].default_value = (*colour, 1); l.new(em.outputs[0], out.inputs[0])
    l.new(mul.outputs[2], em.inputs[0]); em.inputs[1].default_value = 1.0
    return m


bark, wood = lit("bark"), lit("wood", (0.50, 0.27, 0.11))
sap = bpy.data.materials.new("sap"); sap.use_nodes = True; n = sap.node_tree.nodes; n.clear()
sap_e = n.new("ShaderNodeEmission"); o = n.new("ShaderNodeOutputMaterial"); sap.node_tree.links.new(sap_e.outputs[0], o.inputs[0])


def world(px, py):
    x = px / PW - 0.5; y = (0.62 - py / PH) * PH / PW * TALL
    return x, y, 0.16 * (1 - (2 * x) ** 2) + 0.05 * (1 - (2 * y) ** 2)      # it bulges toward the camera


# splinters: a grid square belongs to the nearest seed, and long in the grain (up and down)
gx, gy = np.meshgrid(np.arange(0, PW, STEP), np.arange(0, PH, STEP))
solid = paint[np.minimum(gy + STEP // 2, PH - 1), np.minimum(gx + STEP // 2, PW - 1), 3] > 0.35
cand = np.argwhere(solid & (gy > 80)); seeds = [cand[len(cand) // 2]]
while len(seeds) < 17:
    more = cand[rng.integers(len(cand), size=40)]
    d = [min(((m - s) ** 2 * (0.45, 1)).sum() for s in seeds) for m in more]; seeds.append(more[int(np.argmax(d))])
seeds = np.array(seeds)
jag = rng.normal(0, 1, (len(seeds), gx.shape[1])) * 14
gr, gc = np.mgrid[0:gx.shape[0], 0:gx.shape[1]]
d = np.stack([0.45 * (gr - s[0]) ** 2 + (gc - s[1]) ** 2 + jag[i][gc] for i, s in enumerate(seeds)])
own = d.argmin(0)

pieces = []
for i in range(len(seeds)):
    keep = np.argwhere(solid & (own == i))
    if len(keep) < 6: continue
    verts, faces, uvs, index = [], [], [], {}
    def vert(r, c):
        if (r, c) not in index:
            index[(r, c)] = len(verts); px, py = min(c * STEP, PW), min(r * STEP, PH); verts.append(world(px, py)); uvs.append((px / PW, 1 - py / PH))
        return index[(r, c)]
    for r, c in keep: faces.append((vert(r + 1, c), vert(r + 1, c + 1), vert(r, c + 1), vert(r, c)))
    v = np.array(verts); mid = v.mean(0)
    me = bpy.data.meshes.new("p%d" % i); me.from_pydata((v - mid).tolist(), [], faces); me.materials.append(bark); me.materials.append(wood)
    layer = me.uv_layers.new()
    for p in me.polygons:
        p.use_smooth = True
        for li in p.loop_indices: layer.data[li].uv = uvs[me.loops[li].vertex_index]
    ob = bpy.data.objects.new("p%d" % i, me); sc.collection.objects.link(ob)
    s = ob.modifiers.new("thick", "SOLIDIFY"); s.thickness = 0.055; s.offset = -1; s.material_offset_rim = 1; s.use_rim = True
    # the sap behind it stands out a little past the splinter, so light shows in the seams and never as a plate of its own
    wide = np.zeros(own.shape, bool); wide[tuple(keep.T)] = True; grown = wide.copy()
    for _ in range(2): grown = grown | np.roll(grown, 1, 0) | np.roll(grown, -1, 0) | np.roll(grown, 1, 1) | np.roll(grown, -1, 1)
    grown &= solid & (gy > 110); sv, sf = [], []
    for r, c in np.argwhere(grown):
        k = len(sv); sf.append((k, k + 1, k + 2, k + 3))
        for rr, cc in ((r + 1, c), (r + 1, c + 1), (r, c + 1), (r, c)):
            x, y, z = world(cc * STEP, rr * STEP); sv.append((x - mid[0], y - mid[1], z - mid[2] - 0.07))
    gm = bpy.data.meshes.new("sap%d" % i); gm.from_pydata([tuple(map(float, q)) for q in sv], [], sf); gm.materials.append(sap)
    halo = bpy.data.objects.new("sap%d" % i, gm); sc.collection.objects.link(halo); halo.parent = ob
    pieces.append(dict(halo=halo, ob=ob, home=mid, n=len(keep), spin=rng.normal(0, 1, 3), a=rng.uniform(), b=rng.normal()))

low, high = min(p["home"][1] for p in pieces), max(p["home"][1] for p in pieces)


def put(p, at, turn, size):
    p["ob"].hide_render = bool(size < 0.02)
    p["ob"].matrix_world = Matrix.Translation(Vector(at)) @ Euler(turn).to_matrix().to_4x4() @ Matrix.Scale(max(size, 0.001), 4)


def light(strength, dull=0.0):
    for p in pieces: p["halo"].hide_render = bool(strength <= 0.01 or p["ob"].hide_render)
    sap_e.inputs[0].default_value = (0.42 + 0.3 * dull, 1.0 - 0.55 * dull, 0.06, 1); sap_e.inputs[1].default_value = strength


def grow(t):
    """t 0 to 1: the splinters come up from below, the point first, and lock."""
    for p in pieces:
        h = (p["home"][1] - low) / (high - low); u = min(1, max(0, (t + 0.12 - 0.40 * h - 0.12 * p["a"]) / 0.44))
        e = 1 - (1 - u) ** 3; back = 1 + 0.10 * math.sin(math.pi * u) * u
        home = np.array(p["home"]); start = np.array([home[0] * 0.3 + 0.10 * p["b"], home[1] - 0.62, 0.35])
        put(p, start + (home - start) * e * back, p["spin"] * (0.7, 0.7, 1.2) * (1 - e), min(1, u * 3.2) ** 0.7)
    light(1.4 * (1 - max(0, (t - 0.72) / 0.26)))


GONE = sorted(range(len(pieces)), key=lambda i: -abs(pieces[i]["home"][0]) - 0.2 * pieces[i]["a"])[:3]


def crack(k):
    """k 0 whole, 1 cracked, 2 nearly gone: the splinters stand apart, turned a little, and at the end three are missing."""
    gap = (0, 0.05, 0.10)[k]
    for i, p in enumerate(pieces):
        home = np.array(p["home"]); at = home * (1 + gap, 1 + gap * 0.8, 1); at[1] -= gap * 0.3 * p["a"]
        put(p, at, p["spin"] * (0, 0.09, 0.24)[k], 0 if k == 2 and i in GONE else (1, 0.90, 0.80)[k])
    light((0, 1.5, 1.0)[k], (0, 0, 0.6)[k])


def burst(f):
    """f 0 to 13 frames of 1/20 s: thrown out and up, then they fall, tumble and are gone."""
    t = f / 20
    for i, p in enumerate(pieces):
        home = np.array(p["home"]) * 1.1; a = math.atan2(home[1] + 0.12, home[0] + 1e-6); s = 0.8 + 0.5 * p["a"]
        out = 1 - math.exp(-t * 4.5)                                         # the air takes the throw
        at = home + np.array([math.cos(a) * s * 0.42, math.sin(a) * s * 0.26 + 0.24, 0.4]) * out; at[1] -= 3.0 * t * t
        put(p, at, p["spin"] * (0.13 + 2.0 * t, 0.13 + 2.0 * t, 0.13 + 4.5 * t), max(0, 1 - max(0, (f - 5 - 3 * p["a"]) / 7)) ** 0.8)
    light(1.6 if f < 1 else 1.2 if f < 2 else 0, 0.1)


def shoot(path, wide, w, h, y):
    cam.data.ortho_scale = wide * max(1, h / w); cam.location.y = y; sc.render.resolution_x, sc.render.resolution_y = w, h; sc.render.filepath = path; bpy.ops.render.render(write_still=True)


for f in range(10): grow(f / 9 * 0.98 + 0.02 if f else 0.06); shoot(os.path.join(WORK, "flip-%02d.png" % f), 1.72, 480, 480, 0.0)
for f in range(14): burst(f + 0.6); shoot(os.path.join(WORK, "flip-%02d.png" % (10 + f)), 1.72, 480, 480, 0.0)
for k in range(3): crack(k); shoot(os.path.join(WORK, "still-%d.png" % k), 1.12, 504, 588, 0.07)
crack(0); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(WORK, "bark_plate.blend"))
