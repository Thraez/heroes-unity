"""Lio's briar (Longshot, Graft): two sheets out of the same canes, thorns and leaves.

flip-briar-arrow   an arrow of two twisted canes with a thorn for a head and leaves for feathers, flying to the right.
                   The canes wind round the shaft and the leaves flutter; a loop of 8, 2 x 4 cells of 240 x 80.
flip-briar-snap    canes whip in from outside, wind round a gem (its middle stays open), pull tight on frame 6 and burst
                   on frame 7: the pieces, thorns and leaves fly by their own speed, spin and weight. 16 frames, 4 x 4 of 224.

    blender -b --factory-startup --python briar.py -- [arrow] [snap]

Straight alpha. Raw frames: Documents/heroes-art-raw/vfx-3/briar-*."""
import bpy, sys, os, math, random
import numpy as np
from mathutils import Vector, Euler, Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import wren_kit as kit

TAU = 2 * math.pi
WANT = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["arrow", "snap"]
C = lambda *c: np.array(kit.lin(c))
DARK, MID, LIGHT, TIP = C(.13, .15, .05), C(.36, .50, .10), C(.76, .92, .28), C(.97, 1, .70)
WOOD = C(.36, .22, .11)


def start(w, h, view):
    s = kit.scene(max(w, h), view); s.render.resolution_x, s.render.resolution_y = w, h; s.eevee.taa_render_samples = 24
    s.world = bpy.data.worlds.new("w"); s.world.color = (.42, .42, .46)
    for way, power in (((-.5, .62, .75), 3.6), ((.9, -.35, .3), 1.0)):
        L = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); L.data.energy = power; L.data.angle = .06
        L.rotation_euler = Vector(way).to_track_quat("Z", "Y").to_euler(); s.collection.objects.link(L)
    return s


def paint(name, image=None):
    """The light on the shape in soft steps, times the painted colour; no gloss, so nothing looks like plastic."""
    m = bpy.data.materials.new(name); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear()
    out, em, df, rgb = (n.new("ShaderNode" + k) for k in ("OutputMaterial", "Emission", "BsdfDiffuse", "ShaderToRGB"))
    mul = n.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1
    l.new(df.outputs[0], rgb.inputs[0]); l.new(rgb.outputs[0], mul.inputs[6]); l.new(mul.outputs[2], em.inputs[0])
    if image is None: a = n.new("ShaderNodeAttribute"); a.attribute_name = "col"; l.new(a.outputs[0], mul.inputs[7]); l.new(em.outputs[0], out.inputs[0])
    else:
        t = n.new("ShaderNodeTexImage"); t.image = image; l.new(t.outputs[0], mul.inputs[7]); mix = n.new("ShaderNodeMixShader"); tr = n.new("ShaderNodeBsdfTransparent")
        l.new(t.outputs[1], mix.inputs[0]); l.new(tr.outputs[0], mix.inputs[1]); l.new(em.outputs[0], mix.inputs[2]); l.new(mix.outputs[0], out.inputs[0])
    return m


class Heap:
    """Collects painted shapes into one mesh a frame."""
    def __init__(s): s.v, s.f, s.c, s.n = [], [], [], 0
    def add(s, v, f, c):
        s.v.append(v); s.c.append(c); s.f += [tuple(i + s.n for i in q) for q in f]; s.n += len(v)
    def make(s, mat):
        if not s.v: return None
        me = bpy.data.meshes.new("heap"); me.from_pydata(np.concatenate(s.v).tolist(), [], s.f); me.materials.append(mat); c = np.concatenate(s.c)
        me.color_attributes.new("col", "FLOAT_COLOR", "POINT").data.foreach_set("color", np.concatenate([c, np.ones((len(c), 1))], 1).astype(np.float32).ravel())
        for p in me.polygons: p.use_smooth = True
        ob = bpy.data.objects.new("heap", me); bpy.context.collection.objects.link(ob); return ob


def frame(path):
    """Two sides across each point of a path (n x 3)."""
    t = np.gradient(path, axis=0); t /= np.maximum(1e-9, np.linalg.norm(t, axis=1))[:, None]
    a = np.cross(t, np.array([0, 0, 1.0])); a /= np.maximum(1e-6, np.linalg.norm(a, axis=1))[:, None]; return t, a, np.cross(t, a)


def cane(h, path, r, seed=0, woody=.35, na=14, lift=None, k=None):
    """A cane along a path with radius r at each point: ridges that wind round it, bark at the thick parts, green light on the ridges."""
    n = len(path); t, a, b = frame(path); an = np.linspace(0, TAU, na, endpoint=False)[None]; k = (np.linspace(0, 1, n) if k is None else k)[:, None]
    ridge = np.sin(3 * an + 26 * k + seed) * .6 + np.sin(5 * an - 41 * k + 2 * seed) * .4
    rr = np.asarray(r)[:, None] * (1 + .16 * ridge); v = path[:, None] + a[:, None] * (rr * np.cos(an))[..., None] + b[:, None] * (rr * np.sin(an))[..., None]
    q = np.clip(.5 + .5 * ridge, 0, 1)[..., None]; col = np.where(q < .5, DARK + (MID - DARK) * q * 2, MID + (LIGHT - MID) * (q * 2 - 1))
    w = woody * np.clip(.5 + .5 * np.sin(9 * k + seed), 0, 1)[..., None]; col = col * (1 - w) + (WOOD * (.5 + q)) * w
    if lift is not None: L = np.asarray(lift)[:, None, None]; col = col * (1 - L) + TIP * L
    i = np.arange(n * na).reshape(n, na); j = np.roll(i, -1, 1)
    h.add(v.reshape(-1, 3), np.stack([i[:-1], j[:-1], j[1:], i[1:]], -1).reshape(-1, 4).tolist(), col.reshape(-1, 3))


def thorn(h, at, way, size, fat=.24, bend=.22, side=None, ns=8, na=8, head=False):
    """A curved thorn: dark and woody at its foot, pale at the tip."""
    way = np.asarray(way, float); way /= np.linalg.norm(way); s = np.array([-way[1], way[0], 0]) if side is None else side
    k = np.linspace(0, 1, ns); path = np.asarray(at) + way * (size * k)[:, None] + s * (size * bend * k ** 2)[:, None]
    t, a, b = frame(path); r = size * fat * (1 - k) ** .8 * (np.clip(.35 + k / .16 * .65, 0, 1) if head else 1) + .001; an = np.linspace(0, TAU, na, endpoint=False)
    v = path[:, None] + a[:, None] * (r[:, None] * np.cos(an))[..., None] + b[:, None] * (r[:, None] * np.sin(an))[..., None]
    foot = MID if head else WOOD; c = np.where(k[:, None] < .4, foot + ((LIGHT if head else MID) - foot) * k[:, None] / .4, (LIGHT if head else MID) + (TIP - (LIGHT if head else MID)) * (k[:, None] - .4) / .6)
    i = np.arange(ns * na).reshape(ns, na); j = np.roll(i, -1, 1)
    h.add(v.reshape(-1, 3), np.stack([i[:-1], j[:-1], j[1:], i[1:]], -1).reshape(-1, 4).tolist(), np.repeat(c, na, 0))


class Leaves:
    """Painted leaves (grove-leaf.png) as cards bent along their middle."""
    def __init__(s): s.v, s.f, s.uv = [], [], []
    def add(s, at, way, up, size, cell, curl=.25):
        way = np.asarray(way, float); way /= np.linalg.norm(way); w = np.cross(up, way); w /= max(1e-6, np.linalg.norm(w)); up = np.cross(way, w); b = len(s.v)
        for i in range(5):
            q = i / 4
            for j in (-.5, 0, .5): s.v.append(np.asarray(at) + way * size * q + w * size * j + up * size * (curl * math.sin(math.pi * q) - .5 * curl * abs(j) * 2)); s.uv.append(((cell + q) / 4, .5 + j))
        for i in range(4):
            for j in range(2): k = b + i * 3 + j; s.f.append((k, k + 3, k + 4, k + 1))
    def make(s, mat):
        if not s.v: return None
        me = bpy.data.meshes.new("leaves"); me.from_pydata(np.array(s.v).tolist(), [], s.f); me.materials.append(mat); lay = me.uv_layers.new()
        for p in me.polygons:
            p.use_smooth = True
            for li in p.loop_indices: lay.data[li].uv = s.uv[me.loops[li].vertex_index]
        ob = bpy.data.objects.new("leaves", me); bpy.context.collection.objects.link(ob); return ob


def shoot(name, frames, cols, w, h, big, draw):
    """Renders every frame at big times the cell and packs it, with the alpha multiplied in while it is made smaller."""
    raw = os.path.join(kit.RAW, name); os.makedirs(raw, exist_ok=True); sc = bpy.context.scene; rows = -(-frames // cols); out = np.zeros((rows * h, cols * w, 4), np.float32)
    bark = paint("bark"); leaf = paint("leaf", bpy.data.images.load(os.path.abspath(os.path.join(kit.GAME, "grove-leaf.png"))))
    for f in range(frames):
        heap, lv = Heap(), Leaves(); draw(f, heap, lv); made = [heap.make(bark), lv.make(leaf)]
        sc.render.filepath = os.path.join(raw, "%02d.png" % f); bpy.ops.render.render(write_still=True)
        if f == frames // 3: bpy.ops.wm.save_as_mainfile(filepath=os.path.join(raw, name + ".blend"))
        for ob in made:
            if ob: bpy.data.objects.remove(ob)
        im = bpy.data.images.load(sc.render.filepath, check_existing=False); im.colorspace_settings.name = "Non-Color"; im.alpha_mode = "CHANNEL_PACKED"
        a = np.array(im.pixels[:], np.float32).reshape(h * big, w * big, 4)[::-1].copy(); bpy.data.images.remove(im); a[..., :3] *= a[..., 3:]
        y, x = divmod(f, cols); out[y * h:(y + 1) * h, x * w:(x + 1) * w] = a.reshape(h, big, w, big, 4).mean((1, 3))
    out[..., :3] = np.where(out[..., 3:] > .004, out[..., :3] / np.maximum(out[..., 3:], .004), 0)
    im = bpy.data.images.new(name, cols * w, rows * h, alpha=True); im.colorspace_settings.name = "Non-Color"; im.alpha_mode = "CHANNEL_PACKED"
    im.pixels.foreach_set(np.clip(out[::-1], 0, 1).ravel()); im.filepath_raw = os.path.join(kit.GAME, "flip-%s.png" % name); im.file_format = "PNG"; im.save()
    print("flip-%s %d x %d, %.2f MB" % (name, cols * w, rows * h, cols * w * rows * h / 1048576))


# ------------------------------------------------------------------ the arrow

def arrow(f, h, lv):
    q = f / 8; R = random.Random(5); n = 90; x = np.linspace(-1.05, .72, n); taper = np.clip((x + 1.05) / .12, .35, 1) * np.clip((.80 - x) / .25, .45, 1)
    for s in range(2):   # two canes: half a turn a loop, so the second one ends where the first began
        an = 5.2 * x + math.pi * (s - q); cane(h, np.stack([x, .052 * np.sin(an), .052 * np.cos(an)], 1), .062 * taper, 1, .3, lift=np.clip((x - .2) / .9, 0, .45))
    thorn(h, (.55, 0, 0), (1, 0, 0), .66, .22, 0, ns=20, na=4, head=True)                       # the head, and two barbs behind it
    for sd in (1, -1): thorn(h, (.70, sd * .06, .02), (-.75, sd * .55, .1), .34, .20, sd * .25)
    for i in range(6):                                                               # small thorns that go round with the canes
        px = -.62 + .22 * i; an = 5.2 * px + math.pi * (i % 2 - 2 * q) + .4; d = np.array([-.35, math.sin(an), math.cos(an)]); thorn(h, (px, .1 * math.sin(an), .1 * math.cos(an)), d, .15, .22)
    for i in range(6):                                                               # leaves for feathers: they flutter
        sd = 1 if i % 2 else -1; px = -.62 - .13 * (i // 2); wob = .22 * math.sin(TAU * q + 1.1 * i)
        lv.add((px, sd * .05, .06 + .01 * i), (-.80, sd * (.56 + wob), .15), (0, -.2 * sd, 1), .44 - .04 * (i // 2), i % 3, .2 + .2 * math.sin(TAU * q + i))


# ------------------------------------------------------------------ round the gem

R0 = random.Random(21)
CANES = [dict(a=TAU * i / 5 + R0.uniform(-.2, .2), turn=(1 if i % 5 != 3 else -1), long=R0.uniform(2.5, 3.3), r=(.70, .60, .76, .65, .55)[i], w=(.062, .050, .044, .054, .040)[i], late=.7 * (i % 3), s=1.7 * i) for i in range(5)]
CUT = 5   # pieces a cane breaks into


def round_gem(c, g, tight, n=110):
    """The path of a cane: from far outside, in on a spiral, and round. g: how much of it has grown. tight: 0 loose to 1."""
    k = np.linspace(0, 1, n) * g; an = c["a"] + c["turn"] * c["long"] * (k * 1.15)
    r = (c["r"] - .07 * tight) * (1 + 1.0 * np.maximum(0, .30 - k) ** 1.5 * 2.2 * (1 - .75 * tight)) + .075 * np.sin(3 * an + c["s"]) + .16 * (1 - tight) * np.maximum(0, k - g + .16) / .16
    return np.stack([r * np.cos(an), r * np.sin(an), .13 * np.sin(2.5 * an + c["s"])], 1), k


def parts(c, g, tight):
    """Everything on one cane, as (index of the point it sits on, how to draw it)."""
    path, k = round_gem(c, g, tight); n = len(path); t, a, b = frame(path); w = c["w"] * (.45 + .55 * min(1, g * 1.6)) * np.clip((g - k) / .20, .05, 1) * np.clip(k / .05 + .25, 0, 1)
    return path, k, t, a, b, w


def snap(f, h, lv):
    grow = [.16, .42, .68, .88, 1, 1, 1][f] if f < 7 else 1; tight = [0, 0, 0, .15, .45, .85, 1.15][f] if f < 7 else 1.15; T = (f - 6) / 22 if f >= 7 else 0; R = random.Random(4)
    for ci, c in enumerate(CANES):
        g = min(1, max(.05, grow - (.06 * c["late"] if f < 4 else 0))); path, k, t, a, b, w = parts(c, g, tight); n = len(path); pieces = [(0, n)] if f < 7 else [(n * i // CUT, n * (i + 1) // CUT + 1) for i in range(CUT)]
        for lo, hi in pieces:
            p = path[lo:hi]; mid = p.mean(0); u = R.random(), R.random(), R.random(), R.random()
            if f >= 7:   # each piece flies out by itself: fast first, then the air holds it and it falls
                out = mid / max(.01, np.linalg.norm(mid[:2])); v = out * (2.2 + 2.6 * u[0]) + np.array([(u[1] - .5) * 1.2, 1.0 * u[2], 0]); drag = (1 - math.exp(-4 * T)) / 4
                move = v * drag + np.array([0, -2.6 * T * T, 0]); rot = np.array(Euler(((u[1] - .5) * 9 * drag, (u[2] - .5) * 9 * drag, (u[3] - .5) * 26 * drag)).to_matrix()); size = max(.02, 1 - max(0, T - .10 - .08 * u[3]) / .24)
            else: move, rot, size = np.zeros(3), np.eye(3), 1.0
            put = lambda x: (np.asarray(x) - mid) @ rot.T * size + mid + move
            ww = w[lo:hi].copy() * size
            if f >= 7: e = np.linspace(0, 1, len(p)); ww *= np.clip(np.minimum(e, 1 - e) / .12 + .25, 0, 1)
            if size > .03: cane(h, put(p), ww, c["s"], .30, lift=np.clip((k[lo:hi] - g + .25) / .25, 0, 1) * (.8 if f < 6 else .25), k=k[lo:hi])
            for i in range(lo + (3 + 4 * ci) % 7, hi - 3, 9):   # thorns out, and every third one in at the gem
                if w[i] < .014: continue
                sd = -1 if (i // 9) % 3 == 0 else 1; o = path[i] / np.linalg.norm(path[i]); d = o * sd * .9 + t[i] * .45; s = .27 * min(1, w[i] / .036) * (.8 + .4 * ((i * 7) % 5) / 5) * (1.1 if f in (5, 6) else 1)
                if s * size > .02: thorn(h, put(path[i] + o * sd * w[i] * .7), rot @ d, s * size, .20, .25 * sd)
            for i in range(lo + (5 + 6 * ci) % 11, hi - 2, 31):
                gr = min(1, max(0, (g - k[i]) / .22)); s = (.27 + .05 * ((i * 3) % 4) / 4) * gr * size
                if s < .03: continue
                o = path[i] / np.linalg.norm(path[i]); d = o * .8 + t[i] * (.7 if i % 2 else -.5) + np.array([0, 0, .2]); lv.add(put(path[i] + np.array([0, 0, .05])), rot @ d, rot @ np.array([.1, .15, 1.0]), s, (i + ci) % 3, .3)
    if f >= 7:   # single leaves and thorns shaken off
        for i in range(16):
            an = R.uniform(0, TAU); sp = R.uniform(2.2, 5.6); drag = (1 - math.exp(-4 * T)) / 4; o = np.array([math.cos(an), math.sin(an), 0]); at = o * (.6 + sp * drag) + np.array([0, .9 * drag - 2.2 * T * T, .2]); s = R.uniform(.12, .24) * max(0, 1 - max(0, T - .2) / .22); ro = R.uniform(-9, 9) * drag * 3 + R.uniform(0, TAU)
            if s < .02: continue
            if i % 3: lv.add(at, (math.cos(ro), math.sin(ro), .2), (.6 * math.sin(3 * ro), .3, 1), s, i % 3, .3)
            else: thorn(h, at, (math.cos(ro), math.sin(ro), 0), s, .22)


if "arrow" in WANT: start(480, 160, 2.6); shoot("briar-arrow", 8, 2, 240, 80, 2, arrow)
if "snap" in WANT: start(448, 448, 2.75); shoot("briar-snap", 16, 4, 224, 224, 2, snap)
