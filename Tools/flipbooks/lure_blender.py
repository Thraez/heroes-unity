"""The Cinder Swarm over the board (Lab 'lure'): the swarm itself, a square on fire and the square with water, made in Blender.

Three loops of 12 frames, seen from straight above. One unit is 100 px of the game, a square is 2 units wide and the picture 2.6, so
every loop is a frame round the gem and the gem's colour stays clear in the middle. Everything is flat painted shapes: moths circling on
their own tracks, tongues of flame in three colours, water with rings running in. Every movement turns a whole number of times, so the
last frame runs into the first.

    "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P lure_blender.py -- <frames folder>
    python lure_pack.py <frames folder>

Frames: 0 to 11 the swarm, 12 to 23 fire, 24 to 35 water. Presentation/Boss/LureFx.cs holds the same numbers.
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


# ---- the swarm: moths on tracks round the gem, each with a tail of light
rnd = random.Random(29)
moths = [dict(a=rnd.uniform(0, TAU), turns=rnd.choice((1, 1, 1, -1)), r=rnd.uniform(0.80, 1.08), wob=rnd.uniform(0.03, 0.12), w=rnd.choice((1, 2, 3)), ph=rnd.uniform(0, TAU), size=rnd.uniform(0.17, 0.30), flap=rnd.choice((3, 4)), z=i * 0.01) for i in range(26)]


def moth_at(m, t):
    a = m["a"] + TAU * m["turns"] * t; r = m["r"] + m["wob"] * math.sin(TAU * m["w"] * t + m["ph"]); return squircle(a, r, 3.2)


def swarm(t):
    for m in moths:
        at = moth_at(m, t); to = moth_at(m, t + 0.01); d = math.atan2(to[1] - at[1], to[0] - at[0]); s = m["size"]; z = m["z"]
        def P(x, y): return (at[0] + math.cos(d) * x - math.sin(d) * y, at[1] + math.sin(d) * x + math.cos(d) * y)
        # the tail: a streak that narrows along the track it came
        left, right = [], []
        for i in range(9):
            q = moth_at(m, t - 0.016 * i); q2 = moth_at(m, t - 0.016 * i - 0.004); e = math.atan2(q[1] - q2[1], q[0] - q2[0]); w = s * 0.24 * (1 - i / 8)
            left.append((q[0] - math.sin(e) * w, q[1] + math.cos(e) * w)); right.append((q[0] + math.sin(e) * w, q[1] - math.cos(e) * w))
        n = len(left); shape(left + right, z - 0.6, (0.86, 0.20, 0.03), [[i, i + 1, n + i + 1, n + i] for i in range(n - 1)])
        shape([left[0]] + [((l[0] * 2 + r[0]) / 3, (l[1] * 2 + r[1]) / 3) for l, r in zip(left[:6], right[:6])] + [((l[0] + r[0] * 2) / 3, (l[1] + r[1] * 2) / 3) for l, r in list(zip(left[:6], right[:6]))[::-1]], z - 0.55, (1.0, 0.55, 0.08))
        open_ = 0.35 + 0.65 * abs(math.cos(math.pi * m["flap"] * t + m["ph"]))
        for side in (1, -1):
            fore = [(0.32, 0), (0.42, 0.75), (0.05, 1.0), (-0.22, 0.45)]; hind = [(-0.05, 0.05), (-0.20, 0.62), (-0.62, 0.66), (-0.52, 0.14)]
            for k, (grow, c) in enumerate((((1.28), (0.30, 0.05, 0.03)), (1.0, (1.0, 0.42, 0.05)), (0.62, (1.0, 0.86, 0.36)))):
                for wing in (hind, fore):
                    mx = sum(p[0] for p in wing) / 4; my = sum(p[1] for p in wing) / 4
                    pts = [P(s * (mx + (x - mx) * grow), side * s * open_ * (my + (y - my) * grow)) for x, y in wing]; shape(pts if side > 0 else pts[::-1], z + 0.002 * k, c)
        shape([P(s * 0.55 * math.cos(u * TAU / 8), s * 0.15 * math.sin(u * TAU / 8)) for u in range(8)], z + 0.008, (1.0, 0.98, 0.82))


# ---- fire: tongues along the edges of the square, high at the foot, low at the sides
rnd = random.Random(7); tongues = []
for i in range(9): tongues.append(dict(x=-0.92 + i * 0.23 + rnd.uniform(-0.04, 0.04), y=-1.02, h=rnd.uniform(0.42, 0.66) * (1.25 if i in (0, 8) else 1), w=rnd.uniform(0.17, 0.23)))
for side in (-1, 1):
    for i in range(6): tongues.append(dict(x=side * rnd.uniform(0.93, 1.0), y=-0.72 + i * 0.30, h=rnd.uniform(0.40, 0.55), w=rnd.uniform(0.11, 0.15)))
for i in range(6): tongues.append(dict(x=-0.80 + i * 0.32, y=0.93, h=rnd.uniform(0.20, 0.32), w=rnd.uniform(0.12, 0.16)))
for g in tongues: g.update(p1=rnd.uniform(0, TAU), p2=rnd.uniform(0, TAU), p3=rnd.uniform(0, TAU), k=rnd.choice((1, 2)))


def fire(t):
    for j, g in enumerate(sorted(tongues, key=lambda q: -q["y"])):
        for k, (grow, tall, c) in enumerate(((1.0, 1.0, (0.80, 0.13, 0.02)), (0.70, 0.76, (1.0, 0.45, 0.04)), (0.38, 0.50, (1.0, 0.88, 0.40)))):
            h = g["h"] * tall * (1 + 0.28 * math.sin(TAU * g["k"] * t + g["p1"]) + 0.10 * math.sin(TAU * 3 * t + g["p2"])); left, right = [], []
            for i in range(11):
                q = i / 10; w = g["w"] * grow * (1 - q) ** 0.75 * (0.55 + 1.3 * q if q < 0.35 else 1.0)
                sway = 0.16 * q * q * math.sin(TAU * g["k"] * t + g["p3"] - 3.2 * q) + 0.05 * q * math.sin(TAU * 2 * t + g["p2"] - 6 * q)
                x = g["x"] + sway; y = g["y"] + h * q; left.append((x - w, y)); right.append((x + w, y))
            n = len(left); shape(left + right, j * 0.02 + k * 0.004, c, [[i, n + i, n + i + 1, i + 1] for i in range(n - 1)])
    # sparks that climb off the flames, one whole climb a loop
    r2 = random.Random(3)
    for i in range(12):
        p = (t + r2.random()) % 1; x = r2.uniform(-1.05, 1.05); y = -0.7 + 1.75 * p; s = 0.045 * (1 - p); x += 0.1 * math.sin(TAU * p + i)
        if abs(x) > 0.62 or p < 0.25: shape([(x - s, y), (x, y - s * 1.5), (x + s, y), (x, y + s * 1.5)], 1.2, (1.0, 0.72, 0.20))


# ---- water: a square pool round the gem, rings running in to the middle
def water(t):
    N = 72; A = [TAU * i / N for i in range(N)]
    def ring(r, amp=0.0, k=3, ph=0.0): return [squircle(a, r + amp * math.sin(k * a + TAU * t + ph) + amp * 0.6 * math.sin((k + 2) * a - TAU * t + ph), 6) for a in A]
    band(ring(1.02), ring(1.13), 0.0, (0.02, 0.10, 0.30)); band(ring(0.66, 0.02, 4), ring(1.05), 0.05, (0.05, 0.36, 0.78))
    band(ring(0.80, 0.03, 5, 1), ring(1.02), 0.06, (0.10, 0.56, 0.92))
    for q in range(3):
        p = (q / 3 + t / 3 * 1) % 1.0; r = 1.02 - 0.36 * p; w = 0.030 * math.sin(math.pi * min(1, p * 1.05)) + 0.004
        band(ring(r - w, 0.018, 5, q * 2), ring(r + w, 0.018, 5, q * 2), 0.1 + q * 0.01, (0.55, 0.93, 1.0))
    band(ring(1.02, 0.006, 4), ring(1.055, 0.006, 4), 0.2, (0.72, 0.97, 1.0))
    r2 = random.Random(5)
    for i in range(10):          # glints that open and close once a loop
        a = r2.uniform(0, TAU); s = 0.13 * max(0, math.sin(TAU * (t + r2.random()))); x, y = squircle(a, r2.uniform(0.76, 0.97), 6)
        if s > 0.01: shape([(x - s, y), (x - s * .16, y - s * .16), (x, y - s), (x + s * .16, y - s * .16), (x + s, y), (x + s * .16, y + s * .16), (x, y + s), (x - s * .16, y + s * .16)], 0.3, (1, 1, 1))


cam = bpy.data.cameras.new("cam"); cam.type = "ORTHO"; cam.ortho_scale = VIEW; co = bpy.data.objects.new("cam", cam); co.location = (0, 0, 6); scene.collection.objects.link(co); scene.camera = co
r = scene.render; r.engine = "CYCLES"; scene.cycles.samples = 8; scene.cycles.use_denoising = False; r.film_transparent = True; scene.cycles.max_bounces = 1
r.resolution_x = r.resolution_y = SIZE * 3; r.image_settings.file_format = "PNG"; r.image_settings.color_mode = "RGBA"; scene.view_settings.view_transform = "Standard"
part = os.environ.get("PART")
for i in range(LOOP * 3):
    if part is not None and i // LOOP != int(part): continue
    for o in made: bpy.data.objects.remove(o)
    made.clear(); (swarm, fire, water)[i // LOOP](i % LOOP / LOOP)
    r.filepath = os.path.join(OUT, "f%02d.png" % i); bpy.ops.render.render(write_still=True)
