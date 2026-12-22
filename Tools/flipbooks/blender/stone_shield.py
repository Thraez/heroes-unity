"""Orrin's sandstone shield: the painted tower shield he leans on, cut into blocks that crack, burst and come down.

Three pictures come from it. stone-shield: a row of two stills, whole and cracked with sunlight in the seams. flip-shield-fall:
it stands cracked, takes the blow and falls to pieces (Bullet rigid bodies), for his piece Cover. flip-shield-ram: seen
from the front it bursts outward on the boss, for Shield Bash.
sun-dent: a row of three stills, a crack struck into the shield he holds, with the sun in it.

    blender -b --factory-startup --python stone_shield.py -- <work folder> <raw painting follow-t1.png> [part ...]
    python stone_shield_pack.py <work folder> <Resources/VFX>
"""
import bpy, sys, os, math
import numpy as np
from mathutils import Euler, Matrix, Vector

ARGS = sys.argv[sys.argv.index("--") + 1:]
WORK, PAINT = ARGS[:2]
PARTS = ARGS[2:] or ["still", "fall", "ram", "dent"]
os.makedirs(WORK, exist_ok=True)
rng = np.random.default_rng(7)
TALL = 1.74                              # height of the shield; it is 1 wide


def painting():
    """The shield cut out of the painting, his hand painted away, and closed at the bottom with its own top edge turned round."""
    im = bpy.data.images.load(PAINT); w, h = im.size
    a = np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4)[::-1]
    a = a[980 + 24:1659, 490 + 27:490 + 343].copy()                       # 655 x 316
    pink = np.clip(np.minimum(a[..., 0], a[..., 2]) - a[..., 1] * 1.05, 0, 1); a[..., 2] -= pink * 1.1; a[..., 0] -= pink * 0.3; a[..., :3] = np.clip(a[..., :3], 0, 1)
    def stretch(x0, x1, t0, t1, y1):
        at = np.linspace(x0, x1, t1 - t0); lo = np.floor(at).astype(int); f = (at - lo)[None, :, None]
        a[:y1, t0:t1] = a[:y1, lo] * (1 - f) + a[:y1, np.minimum(lo + 1, a.shape[1] - 1)] * f
    left, right = a[:96, 72:118].copy(), a[:96, 250:270].copy()
    stretch(72, 118, 72, 182, 80); a[:80, 182:268] = np.repeat(np.repeat(right[:80], 5, 1)[:, :86], 1, 0)[:, ::1]
    # the seam of the two halves
    for x in range(172, 194):
        k = (x - 172) / 22; a[:80, x] = a[:80, 160] * (1 - k) + a[:80, 200] * k
    foot = a[:84][::-1].copy()
    a = np.concatenate([a[:548], foot], 0)                                  # 632 tall
    a[..., 3] = 1
    a[:9, 72:270, 3] = 0; a[-9:, 72:270, 3] = 0                               # over the bar, between the corners
    return a


def lit(name, colour=None, tex=None):
    """The painted colour, only shaded by the light: paint stays paint, and a turning block still catches it."""
    m = bpy.data.materials.new(name); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear()
    out = n.new("ShaderNodeOutputMaterial"); em = n.new("ShaderNodeEmission"); df = n.new("ShaderNodeBsdfDiffuse"); df.inputs["Color"].default_value = (0.8, 0.8, 0.8, 1)
    rgb = n.new("ShaderNodeShaderToRGB"); l.new(df.outputs[0], rgb.inputs[0])
    mul = n.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1
    l.new(rgb.outputs[0], mul.inputs[6])
    if tex is not None:
        t = n.new("ShaderNodeTexImage"); t.image = tex; l.new(t.outputs[0], mul.inputs[7])
        mix = n.new("ShaderNodeMixShader"); tr = n.new("ShaderNodeBsdfTransparent")
        l.new(t.outputs[1], mix.inputs[0]); l.new(tr.outputs[0], mix.inputs[1]); l.new(em.outputs[0], mix.inputs[2]); l.new(mix.outputs[0], out.inputs[0])
        m.surface_render_method = "DITHERED"
    else:
        # broken stone: rough patches of lighter and darker sand
        no = n.new("ShaderNodeTexNoise"); no.inputs["Scale"].default_value = 4; ra = n.new("ShaderNodeValToRGB"); l.new(no.outputs[0], ra.inputs[0])
        ra.color_ramp.elements[0].position = 0.42; ra.color_ramp.elements[0].color = (*[c * 0.74 for c in colour], 1); ra.color_ramp.elements[1].position = 0.56; ra.color_ramp.elements[1].color = (*colour, 1)
        l.new(ra.outputs[0], mul.inputs[7]); l.new(em.outputs[0], out.inputs[0])
    l.new(mul.outputs[2], em.inputs[0]); em.inputs[1].default_value = 1.0
    return m


def flat(name, colour, strength=1):
    m = bpy.data.materials.new(name); m.use_nodes = True; n = m.node_tree.nodes; n.clear()
    e = n.new("ShaderNodeEmission"); o = n.new("ShaderNodeOutputMaterial"); m.node_tree.links.new(e.outputs[0], o.inputs[0])
    e.inputs[0].default_value = (*colour, 1); e.inputs[1].default_value = strength; return m, e


bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
paint = painting(); PH, PW = paint.shape[:2]
tex = bpy.data.images.new("shield", PW, PH, alpha=True); tex.pixels = paint[::-1].ravel(); tex.pack()
sc.render.engine = "BLENDER_EEVEE"; sc.eevee.taa_render_samples = 16; sc.render.film_transparent = True
sc.view_settings.view_transform = "Standard"; sc.render.image_settings.color_mode = "RGBA"
sc.world = bpy.data.worlds.new("w"); sc.world.color = (0.52, 0.45, 0.42)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = "ORTHO"; cam.location = (0, 0, 9)
for name, way, power in (("key", (-0.5, 0.75, 0.9), 4.6), ("rim", (0.9, -0.2, 0.35), 1.5)):
    L = bpy.data.objects.new(name, bpy.data.lights.new(name, "SUN")); L.data.energy = power; L.data.angle = 0.1; L.data.use_shadow = name == "key"
    L.rotation_euler = Vector(way).to_track_quat("Z", "Y").to_euler(); sc.collection.objects.link(L)
face, stone = lit("face", tex=tex), lit("stone", (0.66, 0.36, 0.19))
sun, sun_e = flat("sun", (1, 0.62, 0.12))


def clip(poly, p, q):
    """The part of a polygon nearer to p than to q."""
    mid, way = (p + q) / 2, q - p; out = []
    for i in range(len(poly)):
        a, b = poly[i - 1], poly[i]; da, db = (a - mid) @ way, (b - mid) @ way
        if (da < 0) != (db < 0): out.append(a + (b - a) * da / (da - db))
        if db < 0: out.append(b)
    return out


W2, H2, DEEP = 0.5, TALL / 2, 0.15
edge = [np.array(p) for p in ((-W2, -H2 + 0.13), (-W2 + 0.11, -H2), (W2 - 0.11, -H2), (W2, -H2 + 0.13), (W2, H2 - 0.13), (W2 - 0.11, H2), (-W2 + 0.11, H2), (-W2, H2 - 0.13))]
seeds = [np.array((rng.uniform(-W2, W2), rng.uniform(-H2, H2)))]
while len(seeds) < 21:
    more = [np.array((rng.uniform(-W2, W2), rng.uniform(-H2, H2))) for _ in range(12)]
    seeds.append(max(more, key=lambda m: min(((m - s) ** 2 * (1.25, 1)).sum() for s in seeds)))

blocks = []
for i, s in enumerate(seeds):
    poly = edge
    for j, q in enumerate(seeds):
        if j != i and len(poly) > 2: poly = clip(poly, s, q)
    if len(poly) < 3: continue
    poly = np.array(poly); mid = poly.mean(0); n = len(poly)
    back = mid + (poly - mid) * 0.86
    v = [(*(p - mid), DEEP / 2) for p in poly] + [(*(p - mid), -DEEP / 2) for p in back]
    f = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))] + [(k, k + n, (k + 1) % n + n, (k + 1) % n) for k in range(n)]
    me = bpy.data.meshes.new("b%d" % i); me.from_pydata([tuple(map(float, p)) for p in v], [], f); me.materials.append(face); me.materials.append(stone)
    uv = me.uv_layers.new()
    for p in me.polygons:
        p.material_index = 0 if p.index == 0 else 1
        for li in p.loop_indices:
            c = me.vertices[me.loops[li].vertex_index].co; uv.data[li].uv = (c.x + mid[0] + 0.5, (c.y + mid[1]) / TALL + 0.5)
    me.validate(); me.update()
    if me.polygons[0].normal.z < 0: me.flip_normals()
    ob = bpy.data.objects.new("b%d" % i, me); sc.collection.objects.link(ob)
    blocks.append(dict(ob=ob, home=np.array((*mid, 0.0)), a=rng.uniform(), b=rng.normal(), spin=rng.normal(0, 1, 3)))

# the sunlight in the seams is one sheet behind the blocks
gm = bpy.data.meshes.new("light"); gm.from_pydata([(p[0] * 0.93, p[1] * 0.95, -DEEP * 0.4) for p in edge], [], [tuple(range(len(edge)))]); gm.materials.append(sun)
light = bpy.data.objects.new("light", gm); sc.collection.objects.link(light)


# crumbs: small broken bits thrown with the blocks
crumbs = []
for i in range(34):
    c = [Vector([float(q) for q in rng.normal(0, 1, 3)]).normalized() * float(rng.uniform(0.7, 1.2)) for _ in range(7)]
    me = bpy.data.meshes.new("c%d" % i); me.from_pydata(c, [], []); ob = bpy.data.objects.new("c%d" % i, me); sc.collection.objects.link(ob); me.materials.append(stone)
    import bmesh
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.convex_hull(bm, input=bm.verts); bm.to_mesh(me); bm.free()
    crumbs.append(dict(ob=ob, home=np.array((rng.uniform(-0.45, 0.45), rng.uniform(-0.75, 0.75), 0.1)), a=rng.uniform(), b=rng.normal(), spin=rng.normal(0, 1, 3), big=rng.uniform(0.022, 0.062))); ob.hide_render = True


def put(b, at, turn=(0, 0, 0), size=1.0):
    b["ob"].hide_render = bool(size < 0.03)
    b["ob"].matrix_world = Matrix.Translation(Vector([float(q) for q in at])) @ Euler([float(q) for q in turn]).to_matrix().to_4x4() @ Matrix.Scale(max(float(size), 0.001), 4)


def glow(k, heat=0.0):
    light.hide_render = bool(k <= 0.01); sun_e.inputs[0].default_value = (1, 0.55 + 0.4 * heat, 0.10 + 0.55 * heat, 1); sun_e.inputs[1].default_value = k


def shoot(path, wide, w, h, y=0.0):
    cam.data.ortho_scale = wide * max(1, h / w); cam.location.y = y; sc.render.resolution_x, sc.render.resolution_y = w, h; sc.render.filepath = path; bpy.ops.render.render(write_still=True)


def cracked(gap, struck=(0.0, 0.12)):
    """Pushed in where the blow landed: the seams near it stand widest."""
    for b in blocks:
        h = b["home"]; d = math.hypot(h[0] - struck[0], h[1] - struck[1]); near = math.exp(-(d / 0.55) ** 2)
        put(b, h * (1 + gap * 0.5, 1 + gap * 0.35, 1), b["spin"] * gap * (0.9 * near + 0.2), 1 - gap * (0.35 + 0.75 * near))


if "still" in PARTS:
    glow(0)
    for b in blocks: put(b, b["home"])
    shoot(os.path.join(WORK, "still-0.png"), 1.04, 416, 720)
    cracked(0.055); glow(1.25, 0.25); shoot(os.path.join(WORK, "still-1.png"), 1.04, 416, 720)

if "ram" in PARTS:
    for f in range(10):
        t = (f + 0.3) / 24
        for b in crumbs:
            a = 2 * math.pi * b["a"]; out = 1 - math.exp(-t * 9); s = 0.12 + 0.55 * abs(b["b"]); at = b["home"] * 0.7 + np.array((math.cos(a) * s, math.sin(a) * s, 1)) * out; at[1] -= 2.6 * t * t
            put(b, at, b["spin"] * 9 * t, b["big"] * 1.9 * max(0, 1 - max(0, (f - 3) / 6)))
        for b in blocks:
            h = b["home"]; a = math.atan2(h[1] * 0.8, h[0] + 1e-6) + 0.12 * b["b"]; far = math.hypot(h[0], h[1] * 0.7)
            out = 1 - math.exp(-t * 7.5); s = 0.05 + 0.95 * b["a"] + 0.3 * far
            at = h * 1.03 + np.array((math.cos(a) * s * 1.05, math.sin(a) * s * 0.95, 0.9 + b["a"])) * out; at[1] -= 2.2 * t * t
            put(b, at, b["spin"] * (0.05 + 7 * t), (1 + 0.85 * (1 - b["a"]) * out) * max(0, 1 - max(0, (f - 3 - 2 * b["a"]) / 4.5)) ** 0.7)   # the ones that stay in the middle come at the viewer
        glow(1.8 if f == 0 else 0, 0.6)
        shoot(os.path.join(WORK, "ram-%02d.png" % f), 3.0, 648, 648, 0.02)
    for b in crumbs: b["ob"].hide_render = True

if "fall" in PARTS:
    # Bullet: the cracked blocks get the push of the blow, then only their weight and the ledge under them
    FPS, SUB = 24, 5
    bpy.ops.rigidbody.world_add(); rw = sc.rigidbody_world; rw.substeps_per_frame = 12; rw.solver_iterations = 20
    sc.render.fps = FPS * SUB; sc.gravity = (0, -30, 0)
    col = bpy.data.collections.new("bodies"); rw.collection = col
    fm = bpy.data.meshes.new("ledge"); fm.from_pydata([(-6, -H2, -6), (6, -H2, -6), (6, -H2, 6), (-6, -H2, 6), (-6, -H2 - 1, -6), (6, -H2 - 1, -6), (6, -H2 - 1, 6), (-6, -H2 - 1, 6)], [], [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)])
    fl = bpy.data.objects.new("ledge", fm); sc.collection.objects.link(fl); col.objects.link(fl); fl.hide_render = True
    fl.rigid_body.type = "PASSIVE"; fl.rigid_body.friction = 0.7; fl.rigid_body.restitution = 0.25
    cracked(0.055)
    for b in blocks:
        ob = b["ob"]; ob.hide_render = False; col.objects.link(ob); rb = ob.rigid_body; rb.mass = 1; rb.friction = 0.6; rb.restitution = 0.2; rb.collision_shape = "CONVEX_HULL"; rb.use_margin = True; rb.collision_margin = 0.002
        # a body carried along by keys for a moment keeps that speed when it is let go
        h = b["home"]; near = math.exp(-((h[0]) ** 2 + (h[1] - 0.12) ** 2) / 0.35)
        v = np.array((h[0] * 2.6 + 0.5 * b["b"], 0.9 * near + 0.9 * b["a"] - 0.5 * h[1], 2.2 * near + 0.8 * b["a"])); m = ob.matrix_world.copy(); size = m.to_scale(); at0, turn0 = m.to_translation(), np.array(m.to_euler())
        ob.rotation_mode = "XYZ"
        for f in (1, 5):
            dt = (f - 1) / sc.render.fps; ob.location = at0 + Vector([float(q * dt) for q in v]); ob.rotation_euler = [float(q) for q in turn0 + b["spin"] * 5.0 * dt]; ob.scale = size
            ob.keyframe_insert("location", frame=f); ob.keyframe_insert("rotation_euler", frame=f)
        rb.kinematic = True; rb.keyframe_insert("kinematic", frame=1); rb.keyframe_insert("kinematic", frame=5); rb.kinematic = False; rb.keyframe_insert("kinematic", frame=6)
    N = 13; rw.point_cache.frame_start = 1; rw.point_cache.frame_end = N * SUB + 2; sc.frame_end = N * SUB + 2
    want = {1 + SUB * f: f for f in range(N)}
    got = {}
    for fr in range(1, N * SUB + 2):
        sc.frame_set(fr)
        if fr in want: got[want[fr]] = [b["ob"].evaluated_get(bpy.context.evaluated_depsgraph_get()).matrix_world.copy() for b in blocks]
    sc.frame_set(1); bpy.ops.rigidbody.world_remove()
    for b in blocks: b["ob"].animation_data_clear()
    for f in range(12):
        for b, m in zip(blocks, got[f]):
            gone = max(0, 1 - max(0, (f - 7 - 1.5 * b["a"]) / 3.4)) ** 0.7
            gone *= min(1, max(0, (0.98 - m.translation.y) / 0.2))      # one thrown over the top edge is gone before it is cut off
            b["ob"].hide_render = bool(gone < 0.05); b["ob"].matrix_world = m @ Matrix.Scale(max(gone, 0.01), 4)
        t = f / 24
        for b in crumbs:
            at = b["home"] + np.array((b["home"][0] * 3 + 1.2 * b["b"], 1.6 * b["a"] + 1.0, 2)) * t; at[1] = max(-H2 + 0.03, at[1] - 13 * t * t)
            put(b, at, b["spin"] * 9 * t, 0 if f == 0 else b["big"] * max(0, 1 - max(0, (f - 5) / 5)))
        glow(1.5 if f == 0 else 0, 0.6); shoot(os.path.join(WORK, "fall-%02d.png" % f), 1.95, 528, 528, -0.02)

if "dent" in PARTS:
    for b in blocks: b["ob"].hide_render = True
    light.hide_render = True
    layers = [flat("burnt", (0.10, 0.030, 0.008))[0], flat("ember", (1.0, 0.24, 0.012))[0], flat("gold", (1.0, 0.62, 0.09))[0], flat("white", (1.0, 0.95, 0.62))[0]]
    for k in range(3):
        r = np.random.default_rng(40 + k); made = []; rays = 6 + k % 2
        ways = [(2 * math.pi * (i + 0.28 * r.normal()) / rays + 0.5 * k, r.uniform(0.55, 1.0)) for i in range(rays)]
        zig = [[r.uniform(-0.16, 0.16) for _ in range(5)] for _ in ways]
        for li, (mat, fat, far, core) in enumerate(zip(layers, (0.115, 0.066, 0.038, 0.016), (1.0, 0.93, 0.80, 0.55), (0.30, 0.24, 0.17, 0.105))):
            v, f = [], []
            for (a, ln), z in zip(ways, zig):
                pts = [Vector((0, 0))]
                for q in range(1, 6): pts.append(Vector((math.cos(a + z[q - 1]), math.sin(a + z[q - 1]))) * (ln * far * q / 5))
                for q in range(5):
                    d = (pts[q + 1] - pts[q]).normalized(); p = Vector((-d.y, d.x)); w0, w1 = fat * (1 - q / 5) ** 0.8 + 0.004, fat * (1 - (q + 1) / 5) ** 0.8 + (0.004 if li < 2 else 0)
                    k0 = len(v); v += [(*(pts[q] + p * w0), li * 0.01), (*(pts[q] - p * w0), li * 0.01), (*(pts[q + 1] - p * w1), li * 0.01), (*(pts[q + 1] + p * w1), li * 0.01)]; f.append((k0, k0 + 1, k0 + 2, k0 + 3))
            k0 = len(v); rim = np.random.default_rng(90 + k); m = 11
            for q in range(m): a = 2 * math.pi * q / m; rr = core * rim.uniform(0.8, 1.25); v.append((math.cos(a) * rr, math.sin(a) * rr, li * 0.01 + 0.002))
            f.append(tuple(range(k0, k0 + m)))
            me = bpy.data.meshes.new("d"); me.from_pydata(v, [], f); me.materials.append(mat); ob = bpy.data.objects.new("d", me); sc.collection.objects.link(ob); made.append(ob)
        shoot(os.path.join(WORK, "dent-%d.png" % k), 2.1, 384, 384)
        for ob in made: bpy.data.objects.remove(ob)
