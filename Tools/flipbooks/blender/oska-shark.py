"""flip-oska-shark: the shark of water Oska's piece dives as (Dive, Presentation/Abilities/DiveShark.cs).

A shark built from cross sections, its nose down, its body running in a wave from the head to the tail. Twelve frames: it opens
its mouth and snaps on frame 5, opens again and snaps on frame 11, one bite for each gem. The water on it is High Tide's
(tide-surge.py), so the two Tide heroes share one sea, darker here.

    blender -b --python oska-shark.py -- render        python oska-shark.py pack
"""
import importlib.util, math, os, sys
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("surge", os.path.join(HERE, "tide-surge.py")); surge = importlib.util.module_from_spec(spec); spec.loader.exec_module(surge)
RAW = os.path.join(os.path.dirname(surge.RAW), "oska-shark")
OUT = os.path.join(HERE, "..", "..", "..", "Assets", "Heroes", "Resources", "VFX", "flip-oska-shark.png")
CELL, COLS, VIEW, N = (136, 256), 4, 4.9, 12
OPEN = [0.25, 0.6, 0.95, 1, 0.9, 0.0, 0.0, 0.45, 0.9, 1, 0.85, 0.0]
HINGE = 0.27


def line(u, pts):
    x, y = zip(*pts); return np.interp(u, x, y)


# x runs from the nose (0) to the root of the tail (1); z is up its back, y is its side
def back(u): return line(u, [(0, 0.03), (0.04, 0.14), (0.12, 0.27), (0.27, 0.42), (0.42, 0.47), (0.6, 0.36), (0.8, 0.17), (0.94, 0.075), (1, 0.08)])
def belly(u): return line(u, [(0, 0.03), (0.05, 0.09), (0.14, 0.18), (0.27, 0.34), (0.42, 0.42), (0.6, 0.31), (0.8, 0.13), (0.94, 0.065), (1, 0.07)])
def side(u): return line(u, [(0, 0.04), (0.05, 0.17), (0.14, 0.30), (0.27, 0.40), (0.42, 0.42), (0.6, 0.31), (0.8, 0.14), (0.94, 0.07), (1, 0.05)])
def mouth(u): return line(u, [(0, -0.02), (0.1, -0.04), (HINGE, -0.03)])
LONG = 3.35


def skin(us, a0, a1, n, flat=None):
    """Rows of a shell between two angles; flat: the height the shell is closed at (the roof or the floor of the mouth)."""
    V = []; F = []
    for u in us:
        for k in range(n + 1):
            t = a0 + (a1 - a0) * k / n; c, s = math.cos(t), math.sin(t); hz = back(u) if s > 0 else belly(u)
            y = side(u) * math.copysign(abs(c) ** 0.85, c); z = hz * math.copysign(abs(s) ** 0.9, s); V.append([u * LONG, y, z])
        if flat is not None:
            for k in range(n + 1): v = V[len(V) - (n + 1)]; V.append([v[0], -v[1] * 0 + V[len(V) - (n + 1)][1] * 0.86, flat(u)])
    w = (n + 1) * (2 if flat is not None else 1)
    for i in range(len(us) - 1):
        for k in range(w - 1):
            if flat is not None and k == n: continue
            F.append((i * w + k, i * w + k + 1, (i + 1) * w + k + 1, (i + 1) * w + k))
    return np.array(V), F


def fin(poly, thick, place):
    """A thin blade with a round front edge: the outline, its middle raised."""
    P = np.array(poly, float); mid = P.mean(0); n = len(P); V = []; F = []
    for y, k in ((-thick, 0.72), (0, 1.0), (thick, 0.72)):
        for p in P: q = mid + (p - mid) * k; V.append(place(q[0], y, q[1]))
    V.append(place(mid[0], -thick * 1.4, mid[1])); V.append(place(mid[0], thick * 1.4, mid[1]))
    for i in range(n):
        j = (i + 1) % n; F += [(i, j, n + j, n + i), (n + i, n + j, 2 * n + j, 2 * n + i), (3 * n, j, i), (3 * n + 1, 2 * n + i, 2 * n + j)]
    return np.array(V, float), F


def curve(pts, n=5):
    c = np.array(pts, float); o = []
    for i in range(len(c)):
        a, b, d, e = c[i - 1], c[i], c[(i + 1) % len(c)], c[(i + 2) % len(c)]
        for t in np.linspace(0, 1, n, endpoint=False): o.append(0.5 * ((2 * b) + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t * t + (3 * b - a - 3 * d + e) * t ** 3))
    return o


def turned(v, at, deg):
    """Opens a jaw; the skin bends over a stretch of it, so there is no seam at the joint."""
    k = np.clip((at[0] + 0.06 * LONG - v[:, 0]) / (0.15 * LONG), 0, 1); k = k * k * (3 - 2 * k)
    a = np.radians(deg) * k; q = v.copy(); x, z = v[:, 0] - at[0], v[:, 2] - at[1]; q[:, 0] = at[0] + x * np.cos(a) - z * np.sin(a); q[:, 2] = at[1] + x * np.sin(a) + z * np.cos(a); return q


def parts(f):
    gape = OPEN[f]; hinge = (HINGE * LONG, -0.05); up, low = 13 * gape, -34 * gape; out = []
    body = skin(np.linspace(HINGE, 1, 30), 0, 2 * math.pi, 28); out.append(("sea", *body))
    us = np.linspace(0, HINGE + 0.02, 14)
    v, F = skin(us, -0.10, math.pi + 0.10, 18, mouth); out.append(("sea", turned(v, hinge, -up), F))
    lus = np.linspace(0.055, HINGE + 0.03, 12); v, F = skin(lus, math.pi + 0.06, 2 * math.pi - 0.06, 16, lambda u: mouth(u) - 0.035); out.append(("sea", turned(v, hinge, -low), F))
    v, F = skin(np.linspace(0.10, HINGE + 0.05, 8), 0, 2 * math.pi, 14); v = v * np.array([1, 0.80, 0.62]); out.append(("dark", v, F))   # the dark of its throat
    # teeth, two rows on each side
    for sgn in (-1, 1):
        for i in range(8):
            u = 0.035 + i * 0.026; y = sgn * side(u) * 0.86
            for jaw, way, ang in ((0, -1, -up), (1, 1, -low)):
                if jaw and u < 0.07: continue
                h = 0.15 - 0.006 * i; z0 = mouth(u) + (0.03 if jaw == 0 else -0.045); x = u * LONG; r = 0.042
                v = np.array([[x - r, y, z0], [x + r, y, z0], [x, y - sgn * r, z0], [x, y + sgn * r, z0], [x + 0.03, y, z0 + way * h]]); F = [(0, 2, 4), (2, 1, 4), (1, 3, 4), (3, 0, 4)]; out.append(("tooth", turned(v, hinge, ang), F))
    X = LONG
    out.append(("sea", *fin(curve([(0.40 * X, 0.36), (0.47 * X, 0.72), (0.555 * X, 0.98), (0.565 * X, 0.72), (0.60 * X, 0.30)]), 0.05, lambda x, y, z: (x, y, z))))   # on its back
    out.append(("sea", *fin(curve([(0.955 * X, 0.0), (1.03 * X, 0.42), (1.17 * X, 0.86), (1.11 * X, 0.36), (1.065 * X, 0.0), (1.09 * X, -0.28), (1.12 * X, -0.56), (1.0 * X, -0.26)]), 0.045, lambda x, y, z: (x, y, z))))   # its tail
    out.append(("sea", *fin(curve([(0.77 * X, 0.14), (0.80 * X, 0.26), (0.835 * X, 0.30), (0.84 * X, 0.10)]), 0.03, lambda x, y, z: (x, y, z))))
    for sgn in (-1, 1): out.append(("sea", *fin(curve([(0.33 * X, 0.0), (0.42 * X, 0.42), (0.54 * X, 0.86), (0.51 * X, 0.40), (0.47 * X, 0.0)]), 0.05, lambda x, y, z, s=sgn: (x, s * (0.34 + z * 0.62), -0.20 - z * 0.62 + y))))   # beside its chest
    out.append(("sea", *fin(curve([(0.68 * X, -0.18), (0.73 * X, -0.36), (0.79 * X, -0.42), (0.77 * X, -0.14)]), 0.03, lambda x, y, z: (x, y, z))))
    for i in range(4):   # gills
        x = (0.30 + 0.022 * i) * X; zs = np.linspace(-0.20, 0.13, 7); u = x / X; v = []
        for z in zs: y = -side(u) * math.sqrt(max(0, 1 - (z / back(u)) ** 2)) - 0.012; v += [[x + 0.03 * math.cos(z * 6), y, z], [x + 0.03 * math.cos(z * 6) + 0.030, y, z]]
        out.append(("dark", np.array(v), [(2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2) for k in range(6)]))
    a = np.linspace(0, 2 * math.pi, 14, endpoint=False); u = 0.135; ex, ez = u * X, 0.115
    ey = -side(u) * 0.93 - 0.02
    for col, r, dy in (("dark", 0.075, 0), ("eye", 0.050, -0.02)):
        v = np.array([[ex, ey + dy, ez]] + [[ex + r * 1.25 * math.cos(t), ey + dy, ez + r * math.sin(t) * (0.75 if math.sin(t) > 0 else 1)] for t in a]); out.append((col, turned(v, hinge, -up), [(0, 1 + k, 1 + (k + 1) % 14) for k in range(14)]))
    return out


def swim(v, f):
    """The wave that runs down its body, in the plane we look at; then its nose is turned down and it rolls a little to us."""
    u = v[:, 0] / LONG; ph = 2 * math.pi * f / N * 2; amp = 0.05 + 0.30 * np.clip(u - 0.15, 0, 2) ** 1.6; z = v[:, 2] + amp * np.sin(ph - u * 4.4); x = v[:, 0]
    roll = math.radians(-24); y, z = v[:, 1] * math.cos(roll) - z * math.sin(roll), v[:, 1] * math.sin(roll) + z * math.cos(roll)
    return np.stack([z, y, x], 1)   # screen right is its back, up is its tail


def flat_mat(name, col):
    import bpy
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); e = nt.nodes.new("ShaderNodeEmission"); e.inputs[0].default_value = (*col, 1); o = nt.nodes.new("ShaderNodeOutputMaterial"); nt.links.new(e.outputs[0], o.inputs[0]); return m


def spray(f):
    """Water torn off its fins, its tail and its sides: strings of drops that stay behind as it goes down."""
    rng = np.random.default_rng(4); V = []; F = []
    for i in range(46):
        root = [(0.545, 0.86, 0.0), (0.535, -0.62, -0.30), (0.535, -0.62, 0.30), (1.14, 0.74, 0), (1.10, -0.48, 0), (0.80, 0.24, 0)][i % 6] if i < 34 else (0.35 + 0.5 * rng.random(), (1 if rng.random() < 0.5 else -1) * 0.36, 0)
        born = rng.random() * N; age = ((f - born) % N) / N; speed = 0.8 + 1.1 * rng.random(); drift = rng.normal(0, 0.16); r = (0.034 + 0.04 * rng.random()) * (1 - age) ** 0.7 * (0.45 + min(1, age * 5) * 0.55)
        at = np.array([root[0] * LONG + 0.1 + age * speed, root[2] + drift * 0.3, root[1] + rng.normal(0, 0.05) + drift * age * 2.2]); n0 = len(V); long = 2.6 * (1 - 0.5 * age)
        for a in range(5):
            t = math.pi * a / 4
            for b in range(8): w = 2 * math.pi * b / 8; V.append(at + r * np.array([-math.cos(t) * long * (1.5 if a > 2 else 1), math.sin(t) * math.cos(w), math.sin(t) * math.sin(w)]))
        F += [(n0 + a * 8 + b, n0 + a * 8 + (b + 1) % 8, n0 + (a + 1) * 8 + (b + 1) % 8, n0 + (a + 1) * 8 + b) for a in range(4) for b in range(8)]
    return np.array(V), F


def tone(nt):
    """Her own sea: indigo on its back, pale under it, laid over the water's colours."""
    em = next(n for n in nt.nodes if n.bl_idname == "ShaderNodeEmission"); src = em.inputs[0].links[0].from_socket
    at = nt.nodes.new("ShaderNodeAttribute"); at.attribute_name = "belly"; r = nt.nodes.new("ShaderNodeValToRGB"); e = r.color_ramp.elements; e[0].position = 0.12; e[0].color = (0.32, 0.16, 0.34, 1); e[1].position = 0.78; e[1].color = (1.05, 1.08, 1.05, 1)
    m = r.color_ramp.elements.new(0.45); m.color = (0.50, 0.50, 0.68, 1)
    mul = nt.nodes.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"; mul.inputs["Factor"].default_value = 1; nt.links.new(at.outputs["Fac"], r.inputs[0]); nt.links.new(src, mul.inputs[6]); nt.links.new(r.outputs[0], mul.inputs[7])
    add = nt.nodes.new("ShaderNodeMix"); add.data_type = "RGBA"; add.blend_type = "ADD"; nt.links.new(at.outputs["Fac"], add.inputs["Factor"]); add.inputs[7].default_value = (0.03, 0.10, 0.12, 1); nt.links.new(mul.outputs[2], add.inputs[6]); nt.links.new(add.outputs[2], em.inputs[0])


def render(frames):
    import bpy
    os.makedirs(os.path.join(RAW, "render"), exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE"; sc.render.film_transparent = True; sc.view_settings.view_transform = "Standard"; sc.render.image_settings.color_mode = "RGBA"; sc.eevee.taa_render_samples = 24
    sc.render.resolution_x, sc.render.resolution_y = CELL[0] * 2, CELL[1] * 2
    cam = bpy.data.cameras.new("cam"); cam.type = "ORTHO"; cam.ortho_scale = VIEW; co = bpy.data.objects.new("cam", cam); sc.collection.objects.link(co); sc.camera = co; co.location = (0.10, -8, 1.93); co.rotation_euler = (math.pi / 2, 0, 0)
    sea = surge.water(); nt = sea.node_tree; tone(nt); nt.nodes["flow"].inputs["Scale"].default_value = (4.6, 4.6, 0.8); nt.nodes["foamflow"].inputs["Scale"].default_value = (2.3, 2.3, 0.5)
    mats = dict(sea=sea, dark=flat_mat("dark", (0.004, 0.018, 0.10)), tooth=flat_mat("tooth", (0.92, 1, 1)), eye=flat_mat("eye", (0.55, 1, 0.95)))
    for f in frames:
        nt.nodes["flow"].inputs["Location"].default_value = (0, 0, -0.22 * f); nt.nodes["foamflow"].inputs["Location"].default_value = (0, 0, -0.16 * f); obs = []
        for i, (mat, v, F) in enumerate(parts(f) + [("drop", *spray(f))]):
            u = v[:, 0] / LONG; w = swim(np.asarray(v, float), f); drop = mat == "drop"; mat = "sea" if drop else mat; me = bpy.data.meshes.new("p"); me.from_pydata(w.tolist(), [], [tuple(int(j) for j in q) for q in F])
            if mat == "sea": me.shade_smooth()
            me.materials.append(mats[mat]); at = me.attributes.new("under", "FLOAT", "POINT")
            # foam on the tips of its fins and at the tail, where it tears the water
            foam = np.clip(0.62 - np.maximum((np.abs(v[:, 2]) - 0.45) / 0.55, (u - 0.66) / 0.55), 0.10, 0.55) if not drop else np.full(len(v), 0.05);
            bel = me.attributes.new("belly", "FLOAT", "POINT"); bel.data.foreach_set("value", (np.clip(0.5 - v[:, 2] / 0.62, 0, 1) if not drop else np.full(len(v), 0.7)).astype("f4"))
            at.data.foreach_set("value", foam.astype("f4"))
            o = bpy.data.objects.new("p", me); sc.collection.objects.link(o); obs.append(o)
        bpy.context.view_layer.update()
        for o in obs:   # every shell faces out
            bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode="OBJECT"); o.select_set(False)
        sc.render.filepath = os.path.join(RAW, "render", "%02d.png" % f); bpy.ops.render.render(write_still=True)
        for o in obs: me = o.data; bpy.data.objects.remove(o); bpy.data.meshes.remove(me)
        print("drawn", f)


def wet(f, im):
    """The outline runs like water: the picture is pulled about a little, more toward the tail, and thins out there."""
    from PIL import Image, ImageFilter
    W, H = im.size; rng = np.random.default_rng(9); a = np.asarray(im).astype("f4") / 255; pm = np.dstack([a[..., :3] * a[..., 3:], a[..., 3:]])
    def noise(sx, sy):
        t = rng.random((H // sy, W // sx + 3)).astype("f4"); big = np.asarray(Image.fromarray(np.vstack([t] * 3)).resize((W, H * 3), Image.BICUBIC))[H:2 * H]; return np.roll(big, -int(H * f / N), 0) - 0.5   # it closes on itself, so the roll has no seam
    y, x = np.mgrid[0:H, 0:W].astype("f4"); tail = 1 - y / H; amp = 1.2 + 5 * tail ** 1.5; sx = np.clip(x + noise(12, 18) * amp * 2, 0, W - 1.01); sy = np.clip(y + noise(14, 20) * amp * 2.4, 0, H - 1.01)
    x0, y0 = sx.astype(int), sy.astype(int); u, v = (sx - x0)[..., None], (sy - y0)[..., None]; q = (pm[y0, x0] * (1 - u) + pm[y0, x0 + 1] * u) * (1 - v) + (pm[y0 + 1, x0] * (1 - u) + pm[y0 + 1, x0 + 1] * u) * v
    edge = np.clip(np.minimum(y, H - 1 - y) / 8, 0, 1) * np.clip(np.minimum(x, W - 1 - x) / 5, 0, 1); q = q * (edge * (0.62 + 0.38 * np.clip((y / H) * 2.4, 0, 1)))[..., None]; al = q[..., 3:]; c = np.where(al > 0.003, q[..., :3] / np.maximum(al, 0.003), 0.6)
    return Image.fromarray((np.clip(np.dstack([c, al]), 0, 1) * 255 + 0.5).astype("u1"), "RGBA")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if args[0] == "render": render(range(N) if len(args) < 2 else [int(x) for x in args[1].split(",")])
    else: surge.lay([wet(f, surge.clean(os.path.join(RAW, "render", "%02d.png" % f), CELL, 0)) for f in range(N)], COLS, OUT, RAW)
