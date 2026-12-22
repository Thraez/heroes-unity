"""Linnea's five sheets: white and pink petals over deep green, all from one petal.

    bloom   flip-spring-bloom: frames 0 to 9 a bud opens into a flower, 10 to 19 its petals let go and fly (simulated)
    burst   flip-spring-burst: petals are drawn into a whirl, burst and drift down, for the hit on the boss (simulated)
    twig    flip-spring-twig: one board cell of a flowering twig that grows from left to right; the last frame joins itself
    seed    flip-seedpod: the closed pod, then it splits and sprouts
    petal   flip-tumble-petal: a loop of one petal turning over, for particles

    blender -b --factory-startup --python spring_petals.py -- <work folder> [names: only these]
    python spring_petals_pack.py <work folder> <Resources/VFX>
"""
import bpy, sys, os, math
import numpy as np
from mathutils import Euler, Matrix, Vector

ARGS = sys.argv[sys.argv.index("--") + 1:]
WORK, ONLY = ARGS[0], ARGS[1:]
rng = np.random.default_rng(5)

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.engine = "BLENDER_EEVEE"
sc.eevee.taa_render_samples = 16
sc.render.film_transparent = True
sc.view_settings.view_transform = "Standard"
sc.render.image_settings.color_mode = "RGBA"
sc.world = bpy.data.worlds.new("w"); sc.world.color = (0.42, 0.38, 0.46)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"; cam.location = (0, 0, 10)
for name, way, power in (("key", (-0.55, 0.8, 0.9), 2.5), ("rim", (0.9, -0.3, 0.3), 0.7)):
    L = bpy.data.objects.new(name, bpy.data.lights.new(name, "SUN")); L.data.energy = power * 1.25; L.data.use_shadow = name == "key"; L.data.angle = 0.15
    L.rotation_euler = Vector(way).to_track_quat("Z", "Y").to_euler(); sc.collection.objects.link(L)


# ---------------------------------------------------------------- paint

def picture(name, rgb):
    """A small painted texture, row 0 at the foot (v = 0); rgb as it looks on screen."""
    h, w, _ = rgb.shape; im = bpy.data.images.new(name, w, h); a = np.ones((h, w, 4), np.float32); a[..., :3] = np.clip(rgb, 0, 1); im.pixels = a.ravel(); im.pack(); return im


def mix(a, b, t): return np.asarray(a) * (1 - t[..., None]) + np.asarray(b) * t[..., None]


def step(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


V, U = np.mgrid[0:1:128j, -1:1:128j]
veins = 0.5 + 0.5 * np.cos((U / (0.25 + 0.75 * V ** 0.6)) * 21)


def petal_paint(white, pink, heart, line):
    c = mix(white, pink, 0.85 * step(V, 0.62, 1.05) * (0.55 + 0.45 * np.abs(U)) + 0.10 * veins * step(V, 0.1, 0.5))
    c = mix(c, heart, (1 - step(V, 0.06, 0.52)) * 0.95)
    c = mix(c, pink, 0.35 * veins ** 4 * (1 - step(V, 0.3, 0.95)))
    return mix(c, line, step(np.abs(U), 0.86, 0.99) * 0.75 + step(V, 0.955, 1.0) * 0.6 * (np.abs(U) < 0.86))


def leaf_paint(dark, light, line):
    c = mix(dark, light, step(V, 0.1, 1.0) * 0.6 + 0.25 * (U < 0)); side = 0.5 + 0.5 * np.cos((V * 9 - np.abs(U) * 3) * 2 * np.pi)
    c = mix(c, light, 0.35 * side ** 5); c = mix(c, light, 0.8 * np.exp(-(U / 0.07) ** 2)); return mix(c, line, step(np.abs(U), 0.8, 0.98) * 0.8)


def paint(name, front, back=None, glow=0.0, flat=0.5):
    """The painted colour, only shaded by the light, so it stays paint. flat: how much of it the shade leaves alone."""
    m = bpy.data.materials.new(name); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear()
    out = n.new("ShaderNodeOutputMaterial"); em = n.new("ShaderNodeEmission"); l.new(em.outputs[0], out.inputs[0])
    df = n.new("ShaderNodeBsdfDiffuse"); df.inputs[0].default_value = (0.8, 0.8, 0.8, 1); rgb = n.new("ShaderNodeShaderToRGB"); l.new(df.outputs[0], rgb.inputs[0])
    lift = n.new("ShaderNodeMix"); lift.data_type = "RGBA"; lift.inputs[0].default_value = flat; l.new(rgb.outputs[0], lift.inputs[6]); lift.inputs[7].default_value = (1.0, 0.95, 0.98, 1)
    mul = n.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1; l.new(lift.outputs[2], mul.inputs[6])

    def col(c):
        if isinstance(c, np.ndarray): t = n.new("ShaderNodeTexImage"); t.image = picture(name, c); return t.outputs[0]
        k = n.new("ShaderNodeRGB"); k.outputs[0].default_value = (*[x ** 2.2 for x in c], 1); return k.outputs[0]
    if back is None: l.new(col(front), mul.inputs[7])
    else:
        geo = n.new("ShaderNodeNewGeometry"); two = n.new("ShaderNodeMix"); two.data_type = "RGBA"; l.new(geo.outputs["Backfacing"], two.inputs[0])
        l.new(col(front), two.inputs[6]); l.new(col(back), two.inputs[7]); l.new(two.outputs[2], mul.inputs[7])
    l.new(mul.outputs[2], em.inputs[0]); em.inputs[1].default_value = 1.0 + glow
    return m


WINE = (0.50, 0.10, 0.26)
PETAL = paint("petal", petal_paint((1.0, 0.95, 0.97), (0.98, 0.56, 0.72), (0.86, 0.20, 0.44), WINE), petal_paint((0.99, 0.80, 0.88), (0.95, 0.44, 0.64), (0.80, 0.20, 0.42), WINE))
LEAF = paint("leaf", leaf_paint((0.07, 0.36, 0.18), (0.45, 0.80, 0.32), (0.02, 0.12, 0.08)), leaf_paint((0.05, 0.22, 0.13), (0.22, 0.48, 0.22), (0.02, 0.12, 0.08)))
GOLD = paint("gold", (1.0, 0.78, 0.25), glow=0.1); HEART = paint("heart", (0.80, 0.17, 0.38))
BARK = paint("bark", (0.36, 0.22, 0.15)); STEM = paint("stem", (0.17, 0.42, 0.18))
POD = paint("pod", mix(mix((0.43, 0.25, 0.15), (0.74, 0.50, 0.28), step(V, 0.1, 0.9) * 0.8), (0.24, 0.11, 0.09), 0.55 * veins ** 3))
KERNEL = paint("kernel", (1.0, 0.62, 0.78), glow=0.25)

made = []


def add(name, verts, faces, uvs, mat, smooth=True):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(map(float, v)) for v in verts], [], faces); me.materials.append(mat)
    if uvs is not None:
        layer = me.uv_layers.new()
        for p in me.polygons:
            for li in p.loop_indices: layer.data[li].uv = uvs[me.loops[li].vertex_index]
    for p in me.polygons: p.use_smooth = smooth
    ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob); made.append(ob); return ob


def wipe():
    for ob in made:
        me = ob.data; bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)
    made.clear()


NU, NV = 11, 13


def petal(long=1.0, wide=0.42, lean=0.0, curl=0.0, cup=9.0, notch=0.13, point=False, wave=0.0):
    """One petal from the origin, growing along +x and standing up toward +z by lean (radians); curl bends it on, cup is the
    radius it wraps round. point: a leaf's tip in place of a notched one."""
    verts, uvs = [], []; d = long / (NV - 1); x = z = 0.0; line = []
    for i in range(NV):
        v = i / (NV - 1); a = lean + curl * v; line.append((x, z, a)); x += math.cos(a) * d; z += math.sin(a) * d
    for i in range(NV):
        v = i / (NV - 1); cx, cz, a = line[i]
        w = wide * (math.sin(math.pi * v ** 0.8) ** 0.9 if point else (0.16 + 0.84 * math.sin(math.pi * min(1, v * 0.80 + 0.02)) ** 1.1) * (1 - 0.55 * max(0, (v - 0.80) / 0.20) ** 2.2))
        for j in range(NU):
            u = -1 + 2 * j / (NU - 1); s = u * w; back = 0 if point else notch * math.exp(-(u / 0.24) ** 2) * v ** 6 * long
            y = cup * math.sin(s / cup); up = cup * (1 - math.cos(s / cup)) + wave * math.sin(u * 5 + v * 4) * v * 0.05
            verts.append((cx - math.sin(a) * up - math.cos(a) * back, y, cz + math.cos(a) * up - math.sin(a) * back)); uvs.append((j / (NU - 1), v))
    faces = [(i * NU + j, (i + 1) * NU + j, (i + 1) * NU + j + 1, i * NU + j + 1) for i in range(NV - 1) for j in range(NU - 1)]
    return verts, faces, uvs


def ball(name, at, r, mat, squash=1.0):
    vs, fs = [], []; a, b = 16, 10
    for i in range(b + 1):
        for j in range(a):
            t, p = math.pi * i / b, 2 * math.pi * j / a; vs.append((at[0] + r * math.sin(t) * math.cos(p), at[1] + r * math.sin(t) * math.sin(p), at[2] + squash * r * math.cos(t)))
    for i in range(b):
        for j in range(a): fs.append((i * a + j, (i + 1) * a + j, (i + 1) * a + (j + 1) % a, i * a + (j + 1) % a))
    return add(name, vs, fs, None, mat)


def tube(name, pts, radii, mat, n=8):
    vs, fs = [], []; pts = [Vector(p) for p in pts]
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); a = d.cross(Vector((0, 0, 1))).normalized(); b = d.cross(a)
        for j in range(n): t = 2 * math.pi * j / n; vs.append(p + (a * math.cos(t) + b * math.sin(t)) * radii[i])
    for i in range(len(pts) - 1):
        for j in range(n): fs.append((i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j))
    return add(name, vs, fs, None, mat)


def place(ob, at=(0, 0, 0), turn=(0, 0, 0), size=1.0, base=None):
    m = Matrix.Translation(Vector(at)) @ Euler(turn).to_matrix().to_4x4() @ Matrix.Scale(max(size, 1e-3), 4)
    ob.matrix_world = base @ m if base is not None else m; return ob


def shot(folder, i, w, h, wide):
    """wide: world units across the cell. Rendered at twice the cell, so the pack has something to sharpen."""
    os.makedirs(os.path.join(WORK, folder), exist_ok=True)
    sc.render.resolution_x, sc.render.resolution_y = w * 2, h * 2; cam.data.ortho_scale = wide if w >= h else wide * h / w
    sc.render.filepath = os.path.join(WORK, folder, "%02d.png" % i); bpy.ops.render.render(write_still=True); wipe()


def ease(t): t = min(1, max(0, t)); return t * t * (3 - 2 * t)


def lerp(a, b, t): return a + (b - a) * t


# ---------------------------------------------------------------- the flower

def flower(o, base, size=1.0, simple=False, loose=None):
    """o: 0 a closed bud, 1 wide open. loose(k): a world matrix for petal k once it has let go, or None."""
    k = 0
    for ring, (n, long, wide, turn) in enumerate(((5, 1.0, 0.50, 0.0), (5, 0.74, 0.40, math.pi / 5))):
        if simple and ring: break
        q = min(1, max(0, o * 1.18 - 0.18 * ring))                    # the inner ring follows the outer one
        for i in range(n):
            lean, curl = lerp(1.05, 0.16 + 0.24 * ring, q), lerp(1.25, 0.12 + 0.25 * ring - 0.25 * (1 - ring), q)
            p = petal(long * lerp(0.92, 1, q), wide * lerp(0.98, 1.06, q), lean, curl, lerp(0.36 - 0.06 * ring, 1.7, q ** 0.7), wave=q)
            ob = add("p", *p, PETAL); at = 2 * math.pi * i / n + turn + 0.25 * (1 - q) + 0.05 * math.sin(i * 7 + ring)
            free = loose(k) if loose else None
            if free is None: place(ob, (0.05 * math.cos(at), 0.05 * math.sin(at), 0.03 * ring + 0.012 * i), (0, 0, at), size, base)
            else: ob.matrix_world = free @ Matrix.Rotation(0, 4, "Z")
            k += 1
    if loose is None or loose(-1) is None:
        green = size if loose is None else size * loose(-2)
        for i in range(5):
            q = ease(o * 1.3); ob = add("s", *petal(lerp(0.72, 1.02, q), lerp(0.30, 0.21, q), lerp(0.80, -0.10, q), lerp(0.9, 0.1, q), lerp(0.4, 1.2, q), point=True), LEAF)
            at = 2 * math.pi * (i + 0.5) / 5; place(ob, (0, 0, -0.06), (0, 0, at), green, base)
        if o > 0.45 and green > 0.05:
            place(ball("h", (0, 0, 0.06), 0.13, HEART, 0.6), base=base, size=green)
            for i in range(11):
                a = i * 2.4; r = 0.10 + 0.19 * math.sqrt((i + 0.5) / 11) * ease((o - 0.4) / 0.6); place(ball("g", (r * math.cos(a), r * math.sin(a), 0.24 + 0.05 * math.sin(i * 5)), 0.036, GOLD), base=base, size=green)


def facing(o, spin=0.0, size=1.0, at=(0, 0, 0)):
    """The bud is seen a little from the side, the open flower turns its face to us."""
    return Matrix.Translation(Vector(at)) @ Euler((-lerp(0.95, 0.22, ease(o)), 0, 0)).to_matrix().to_4x4() @ Matrix.Rotation(spin, 4, "Z") @ Matrix.Scale(size, 4)


def bloom():
    for f in range(10):
        t = f / 9; o = 0.5 * t + 0.5 * ease(t); lift = lerp(-0.50, 0, ease(t))
        flower(o, facing(o, 0.7 * (1 - t), lerp(1.35, 1.0, t), (0, lift, 0))); shot("bloom", f, 136, 136, 2.75)
    # the petals let go one after the other: thrown out, turned by the wind, slowed by the air, falling
    n = 10; base = facing(1); start = []
    for k in range(n):
        ring, i = divmod(k, 5); a = 2 * math.pi * i / 5 + (math.pi / 5 if ring else 0); start.append(base @ Matrix.Translation(Vector((0.05 * math.cos(a), 0.05 * math.sin(a), 0.03 * ring))) @ Matrix.Rotation(a, 4, "Z"))
    pos = np.zeros((n, 3)); vel = np.zeros((n, 3)); rot = np.zeros((n, 3)); w = rng.normal(0, 1, (n, 3)) * (4.0, 4.0, 2.4); go = np.array([0.02 * (k * 3 % 5) + (0 if k < 5 else 0.05) for k in range(n)])
    for k in range(n):
        a = 2 * math.pi * (k % 5) / 5 + (math.pi / 5 if k > 4 else 0) - 0.0; vel[k] = (math.cos(a) * 2.7 - math.sin(a) * 1.4, math.sin(a) * 2.6 + math.cos(a) * 1.5 + 1.0, 0.6)
    vel *= rng.uniform(0.75, 1.25, (n, 1)); time = 0.0; dt = 1 / 240
    for f in range(10):
        while time < (f + 1) * 0.042:
            on = (time >= go)[:, None]; wind = np.stack([np.sin(3 * pos[:, 1] + time * 5), np.cos(3 * pos[:, 0] + time * 4) * 0.6, np.zeros(n)], 1)
            vel += on * dt * (-4.6 * vel + 3.0 * wind + np.array([0, -2.4, 0])); pos += on * dt * vel; rot += on * dt * w * 1.6; time += dt
        t = f / 9; shrink = lerp(1, 0.42, ease((t - 0.2) / 0.8))

        def loose(k, t=t, shrink=shrink):
            if k == -2: return 1 - ease(t * 1.5)
            if k < 0: return None if t < 0.66 else True
            m = start[k]; mid = m @ Vector((0.5 if k < 5 else 0.37, 0, 0.12))
            return Matrix.Translation(Vector(pos[k]) + mid) @ Euler(rot[k]).to_matrix().to_4x4() @ Matrix.Scale(shrink, 4) @ Matrix.Translation(-mid) @ m
        flower(1, base, loose=loose); shot("bloom", 10 + f, 136, 136, 2.75)


# ---------------------------------------------------------------- the burst on the boss

def burst():
    n = 96; leaf = np.arange(n) % 8 == 0; size = rng.uniform(0.17, 0.36, n); a = rng.uniform(0, 2 * np.pi, n); r = np.sqrt(rng.uniform(0.05, 1, n)) * 0.95 + 0.25
    pos = np.stack([np.cos(a) * r, np.sin(a) * r * 0.8, rng.normal(0, 0.3, n)], 1); vel = np.stack([-np.sin(a), np.cos(a), np.zeros(n)], 1) * 3.0
    rot = rng.uniform(0, 6.28, (n, 3)); w = rng.normal(0, 7, (n, 3)); born = rng.uniform(0, 0.07, n); time, dt, blown = 0.0, 1 / 480, False
    for f in range(12):
        while time < 0.045 + f * 0.046:
            d = pos[:, :2]; far = np.linalg.norm(d, axis=1)[:, None] + 1e-3; side = np.stack([-d[:, 1], d[:, 0]], 1) / far
            if time < 0.13: acc = np.concatenate([-d / far * 46 + side * 26 - vel[:, :2] * 3, -vel[:, 2:] * 3], 1)          # drawn in and round
            else:
                if not blown:
                    # it goes off: outward from the knot, keeping the turn
                    blown = True; b = np.arctan2(d[:, 1], d[:, 0]) + rng.normal(0, 0.5, n); v = rng.uniform(1.0, 10.0, n) ** 1.0; vel = np.stack([np.cos(b) * v - np.sin(b) * v * 0.35, np.sin(b) * v + np.cos(b) * v * 0.35 + 0.8, rng.normal(0, 1, n)], 1)
                curl = np.stack([np.sin(4 * pos[:, 1] + 1.3 * np.cos(3 * pos[:, 0]) + time * 6), np.cos(3.4 * pos[:, 0] + time * 5), np.zeros(n)], 1)
                acc = -5.6 * vel + 7 * curl + np.array([0, -2.6, 0])
            vel += acc * dt; pos += vel * dt; rot += w * dt * (0.5 + 0.5 * math.exp(-time)); time += dt
        t = f / 11
        for k in range(n):
            s = size[k] * ease((time - born[k]) / 0.05) * (1 - 0.72 * ease((t - 0.58 - 0.02 * (k % 9)) / 0.42)) * 1.25
            if s < 0.02: continue
            ob = add("b", *petal(1, 0.30 if leaf[k] else 0.46, 0.1, 0.5, 1.0, point=bool(leaf[k])), LEAF if leaf[k] else PETAL)
            place(ob, pos[k], rot[k], s)
        if t < 0.5:   # the flower in the middle of it, open for the blow
            o = ease((t - 0.02) / 0.22); flower(o, facing(o, 1.5 - 4 * t, lerp(0.15, 0.86, ease(t / 0.28)) * (1 - ease((t - 0.30) / 0.18))))
        shot("burst", f, 184, 184, 3.9)


# ---------------------------------------------------------------- the twig

def twig():
    def line(x): return 0.040 * math.sin(2 * math.pi * x) + 0.012 * math.sin(4 * math.pi * x)
    leaves = [(0.08, 1, 0.09), (0.20, -1, 0.13), (0.42, 1, 0.09), (0.50, -1, 0.11), (0.60, 1, 0.13), (0.80, 1, 0.12), (0.88, -1, 0.08)]; flowers = [(0.29, -0.012, 0.088), (0.70, 0.015, 0.075)]
    for f in range(8):
        t = 1.0 if f == 7 else (f + 0.6) / 7; tip = 1.6 * t - 0.02      # past the end, so the last ones have time to open
        end = min(1.03, tip); xs = np.linspace(-0.03, end, 26)
        thin = [0.021 * min(1, (tip - x) * 7 + 0.12) for x in xs]; tube("t", [(x - 0.5, line(x), 0) for x in xs], thin, BARK)
        tube("v", [(x - 0.5, line(x) + 0.022 * math.sin(x * 2 * math.pi * 3), 0.022 * math.cos(x * 2 * math.pi * 3)) for x in xs], [0.55 * r for r in thin], STEM)
        for x, side, long in leaves:
            g = ease((tip - x) / 0.32)
            if g > 0.03: place(add("l", *petal(1, 0.30, 0.25, -0.4, 1.0, point=True), LEAF), (x - 0.5, line(x), 0.01), (0.25 * side, 0, side * lerp(0.2, 0.95, g)), long * g)
        for x, y, size in flowers:
            g = ease((tip - x - 0.08) / 0.42)
            if g > 0.03: flower(g, facing(g, x * 9, size * lerp(0.6, 1, g), (x - 0.5, line(x) + y, 0.08)), simple=False)
        shot("twig", f, 200, 56, 1.0)


# ---------------------------------------------------------------- the seed

def seed():
    for f in range(8):
        t = f / 7; split = ease(t * 2.2); up = ease((t - 0.12) / 0.75); foot = -0.24
        for side in (-1, 1):
            # half a pod: a shell wrapped round the kernel, it falls open to its side
            ob = add("pod", *petal(0.40, 0.17, 0.0, 0.0, 0.115, point=True), POD); m = Matrix.Translation(Vector((side * 0.0, foot - 0.12, 0.05))) @ Matrix.Rotation(math.pi / 2 - side * split * 0.85, 4, "Z") @ Matrix.Rotation(side * lerp(1.15, 1.0, split), 4, "X")
            ob.matrix_world = m
        place(ball("k", (0, 0, 0), 0.085, KERNEL, 1), (0, foot + 0.06, 0.02), size=lerp(1.0, 1.05, split))
        if up > 0.02:
            tube("s", [(0.02 * math.sin(q * 5), foot + 0.06 + 0.24 * up * q, 0.12) for q in np.linspace(0, 1, 9)], [0.022 * (1 - 0.35 * q) for q in np.linspace(0, 1, 9)], STEM)
            for side in (-1, 1):
                place(add("l", *petal(1, 0.27, 0.1, -0.25, 1.1, point=True), LEAF), (0, foot + 0.06 + 0.10 * up, 0.14), (0.35 * side, 0, math.pi / 2 - side * lerp(0.2, 1.24, up)), 0.56 * up)
            o = 0.42 * ease((t - 0.5) / 0.5); flower(o, facing(o, 0.4, 0.17 * ease((t - 0.25) / 0.6), (0, foot + 0.06 + 0.25 * up, 0.3)))
        shot("seed", f, 144, 96, lerp(0.95, 1.2, up))


def tumble():
    for f in range(16):
        t = 2 * math.pi * f / 16; ob = add("p", *petal(1, 0.46, 0.0, 0.55, 0.9), PETAL)
        ob.matrix_world = Euler((0.5 + 0.35 * math.sin(t), t, 0.5 * math.sin(t))).to_matrix().to_4x4() @ Matrix.Translation(Vector((-0.5, 0, -0.12))); shot("petal", f, 64, 64, 1.25)


for name, make in (("bloom", bloom), ("burst", burst), ("twig", twig), ("seed", seed), ("petal", tumble)):
    if not ONLY or name in ONLY: make()
