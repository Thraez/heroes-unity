"""The squares of the Cinder Swarm's rule (Lab 'lure'): a square on fire and the square with water, made in Blender.

Four loops of 12 frames, seen from straight above. One unit is 100 px of the game, a square is 2 units wide and the picture 2.6.
Each square is two pictures with the gem between them, so the gem stands in the fire or floats in the pool and keeps its colour:
frames 0 to 11 fire behind the gem, 12 to 23 fire in front, 24 to 35 the pool, 36 to 47 the water in front. Every movement turns a
whole number of times, so the last frame runs into the first. The swarm itself is the painted moths, flown by the game.

    "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P lure_blender.py -- <frames folder>
    python lure_pack.py <frames folder>

Presentation/Boss/LureFx.cs holds the same numbers.
"""
import bpy, math, os, random, sys

OUT = os.path.abspath(sys.argv[sys.argv.index("--") + 1]); os.makedirs(OUT, exist_ok=True)
SIZE, VIEW, LOOP, TAU = 208, 2.6, 12, math.tau
bpy.ops.wm.read_factory_settings(use_empty=True); scene = bpy.context.scene
mats = {}


def mat(c):
    if c not in mats:
        m = bpy.data.materials.new("m"); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear()
        e = n.new("ShaderNodeEmission"); e.inputs[0].default_value = (*[x ** 2.2 for x in c[:3]], 1); o = n.new("ShaderNodeOutputMaterial")
        if len(c) > 3 and c[3] < 1:
            t = n.new("ShaderNodeBsdfTransparent"); x = n.new("ShaderNodeMixShader"); x.inputs[0].default_value = c[3]; l.new(t.outputs[0], x.inputs[1]); l.new(e.outputs[0], x.inputs[2]); l.new(x.outputs[0], o.inputs[0])
        else: l.new(e.outputs[0], o.inputs[0])
        mats[c] = m
    return mats[c]


made = []
def shape(pts, z, c, faces=None):
    me = bpy.data.meshes.new("s"); me.from_pydata([(x, y, z) for x, y in pts], [], faces or [list(range(len(pts)))]); me.materials.append(mat(c))
    o = bpy.data.objects.new("s", me); scene.collection.objects.link(o); made.append(o)


def band(inner, outer, z, c):
    n = len(inner); shape(inner + outer, z, c, [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)])


def squircle(a, r, p=5.0):
    """A point on a square with round corners, r from the middle to a side."""
    c, s = math.cos(a), math.sin(a); k = (abs(c) ** p + abs(s) ** p) ** (-1 / p); return (c * k * r, s * k * r)


# ---- fire: "back" stands behind the gem, tall all round it; "front" licks over the gem's foot only
def tongue(rnd, x, y, h, w): return dict(x=x, y=y, h=h, w=w, p1=rnd.uniform(0, TAU), p2=rnd.uniform(0, TAU), p3=rnd.uniform(0, TAU), k=rnd.choice((1, 2)))


rnd = random.Random(7); back, front = [], []
for i in range(7): back.append(tongue(rnd, -0.80 + i * 0.267 + rnd.uniform(-0.04, 0.04), 0.10, rnd.uniform(0.84, 1.08), rnd.uniform(0.20, 0.27)))
for side in (-1, 1):
    for i in range(6): back.append(tongue(rnd, side * rnd.uniform(0.84, 0.92), -0.80 + i * 0.27, rnd.uniform(0.50, 0.68), rnd.uniform(0.13, 0.18)))
for i in range(9): front.append(tongue(rnd, -0.86 + i * 0.215 + rnd.uniform(-0.03, 0.03), -0.95, (0.56 if i in (0, 8) else 0.44 if i in (1, 7) else 0.28) * rnd.uniform(0.9, 1.15), rnd.uniform(0.15, 0.20)))


def flames(tongues, t):
    for j, g in enumerate(sorted(tongues, key=lambda q: -q["y"])):
        for k, (grow, tall, c) in enumerate(((1.0, 1.0, (0.80, 0.13, 0.02)), (0.70, 0.76, (1.0, 0.45, 0.04)), (0.38, 0.50, (1.0, 0.88, 0.40)))):
            h = g["h"] * tall * (1 + 0.24 * math.sin(TAU * g["k"] * t + g["p1"]) + 0.08 * math.sin(TAU * 3 * t + g["p2"])); left, right = [], []
            for i in range(13):
                q = i / 12; w = g["w"] * grow * (math.sin(math.pi * min(1, 0.22 + q * 0.9)) ** 0.8 if q < 0.35 else (1 - q) ** 0.75 * 1.32)   # round at the foot, a point at the tip
                sway = 0.14 * q * q * math.sin(TAU * g["k"] * t + g["p3"] - 3.2 * q) + 0.04 * q * math.sin(TAU * 2 * t + g["p2"] - 6 * q)
                x = g["x"] + sway; y = g["y"] + h * q; left.append((x - w, y)); right.append((x + w, y))
            n = len(left); shape(left + right, j * 0.02 + k * 0.004, c, [[i, n + i, n + i + 1, i + 1] for i in range(n - 1)])


def disc(ring, z, c): shape(ring, z, c)


def firebed(t):
    # burnt ground: a dark red square with embers in its cracks, so the gem stands on something dark
    A = [TAU * i / 48 for i in range(48)]
    disc([squircle(a, 0.95, 7) for a in A], -0.3, (0.20, 0.03, 0.02)); disc([squircle(a, 0.80 + 0.02 * math.sin(3 * a + TAU * t), 6) for a in A], -0.2, (0.10, 0.02, 0.03))
    flames(back, t)
    # the hollow the gem stands in: it hides the feet of the flames and keeps the gem's edge on something dark
    for r, z, c in ((0.70, 0.9, (0.45, 0.05, 0.02)), (0.665, 0.92, (0.13, 0.02, 0.03))): disc([(x * 1.0, y - 0.13) for x, y in (squircle(a, r + 0.02 * math.sin(4 * a + TAU * t) + 0.012 * math.sin(7 * a - TAU * t), 3.2) for a in A)], z, c)


def firefront(t):
    flames(front, t); r2 = random.Random(3)
    for i in range(12):          # sparks that climb off the flames, one whole climb a loop
        p = (t + r2.random()) % 1; x = r2.uniform(-0.98, 0.98); y = -0.7 + 1.75 * p; s = 0.05 * (1 - p); x += 0.08 * math.sin(TAU * p + i)
        if abs(x) > 0.66 or p < 0.2: shape([(x - s, y), (x, y - s * 1.5), (x + s, y), (x, y + s * 1.5)], 1.2, (1.0, 0.72, 0.20))


# ---- water: "pool" is a deep square pool the gem floats in, rings running in to the middle; "lip" is the water in front of the gem
def pool(t):
    N = 72; A = [TAU * i / N for i in range(N)]
    def ring(r, amp=0.0, k=3, ph=0.0): return [squircle(a, r + amp * math.sin(k * a + TAU * t + ph) + amp * 0.6 * math.sin((k + 2) * a - TAU * t + ph), 6.5) for a in A]
    disc(ring(0.965), 0.0, (0.02, 0.08, 0.24)); disc(ring(0.93), 0.02, (0.06, 0.46, 0.86)); disc(ring(0.80, 0.02, 4, 1), 0.03, (0.03, 0.24, 0.60)); disc(ring(0.66, 0.02, 5, 2), 0.04, (0.015, 0.11, 0.34))
    for q in range(3):
        p = (q / 3 + t / 3) % 1.0; r = 0.92 - 0.42 * p; w = 0.032 * math.sin(math.pi * min(1, p * 1.05)) + 0.003
        band(ring(r - w, 0.018, 5, q * 2), ring(r + w, 0.018, 5, q * 2), 0.1 + q * 0.01, (0.50, 0.90, 1.0))
    band(ring(0.90, 0.006, 4), ring(0.945, 0.006, 4), 0.2, (0.80, 0.98, 1.0))


def lip(t):
    n = 40; X = [-0.90 + 1.80 * i / n for i in range(n + 1)]
    def crest(x, up, ph): return -0.66 + up + 0.045 * math.sin(TAU * (x * 1.1 - t) + ph) + 0.025 * math.sin(TAU * (x * 2.2 + t) + ph) + 0.20 * abs(x) ** 3
    def low(x): return -0.93 + 0.10 * max(0, abs(x) - 0.76) / 0.14
    def strip(up, down, z, c):
        top = [(x, up(x)) for x in X]; bot = [(x, down(x)) for x in X]; m = n + 1
        shape(top + bot, z, c, [[i, m + i, m + i + 1, i + 1] for i in range(n)])
    strip(lambda x: crest(x, 0.0, 0), low, 0.3, (0.10, 0.56, 0.92, 0.82)); strip(lambda x: crest(x, -0.10, 1.6), low, 0.32, (0.04, 0.34, 0.74, 0.90))
    strip(lambda x: crest(x, 0.012, 0), lambda x: crest(x, -0.030, 0), 0.34, (0.85, 0.99, 1.0))
    r2 = random.Random(5)
    for i in range(9):           # glints that open and close once a loop
        a = r2.uniform(0, TAU); s = 0.13 * max(0, math.sin(TAU * (t + r2.random()))); x, y = squircle(a, r2.uniform(0.76, 0.88), 6)
        if s > 0.01: shape([(x - s, y), (x - s * .16, y - s * .16), (x, y - s), (x + s * .16, y - s * .16), (x + s, y), (x + s * .16, y + s * .16), (x, y + s), (x - s * .16, y + s * .16)], 0.5, (1, 1, 1))


cam = bpy.data.cameras.new("cam"); cam.type = "ORTHO"; cam.ortho_scale = VIEW; co = bpy.data.objects.new("cam", cam); co.location = (0, 0, 6); scene.collection.objects.link(co); scene.camera = co
r = scene.render; r.engine = "CYCLES"; scene.cycles.samples = 8; scene.cycles.use_denoising = False; r.film_transparent = True; scene.cycles.max_bounces = 1
r.resolution_x = r.resolution_y = SIZE * 3; r.image_settings.file_format = "PNG"; r.image_settings.color_mode = "RGBA"; scene.view_settings.view_transform = "Standard"
part = os.environ.get("PART")
for i in range(LOOP * 4):
    if part is not None and i // LOOP != int(part): continue
    for o in made: bpy.data.objects.remove(o)
    made.clear(); (firebed, firefront, pool, lip)[i // LOOP](i % LOOP / LOOP)
    r.filepath = os.path.join(OUT, "f%02d.png" % i); bpy.ops.render.render(write_still=True)
